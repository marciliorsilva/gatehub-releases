using comandasXml.Models.AccessControl;
using comandasXml.Services.AccessControl.Lab;

namespace comandasXml.Services.AccessControl.Lab
{
    /// <summary>
    /// Sessão de servidor persistente para diagnóstico da placa SEC.
    ///
    /// Implementa o comportamento do método Python conectar_hold_watch:
    ///   - Conecta TCP1 + TCP2
    ///   - Loop: poll de leitura a cada ~200ms em ambos os canais
    ///   - Keep-alive UDP a cada 15s (comando IO com todos zeros)
    ///   - Todos os eventos gravados via TurnstileTraceService com force=true
    ///   - Shutdown limpo: desconecta TCP1 + TCP2 e loga evento de encerramento
    ///
    /// Singleton criado no IPCManager. Start/Stop são thread-safe.
    /// Opcionalmente gerencia um XmlMonitorService associado à sessão ativa.
    /// </summary>
    public class TurnstileServerSession
    {
        private readonly TurnstileTraceService _trace;

        public string ControllerId { get; }

        // Proteção de acesso concorrente ao estado de execução
        private readonly SemaphoreSlim _stateLock = new(1, 1);

        private volatile bool _isRunning = false;
        private CancellationTokenSource? _cts;
        private Task? _runTask;

        private DateTime? _connectedAt;
        private int _keepAliveCount = 0;
        private string? _currentIp;
        private int _currentUdp;
        private int _currentTcp1;
        private int _currentTcp2;
        private string? _lastError;

        // Monitor de XML (opcional — iniciado junto com o servidor se xmlFolderPath for fornecido)
        private XmlMonitorService? _xmlMonitor;
        private string? _xmlFolderPath;

        /// <summary>
        /// Callback para processar eventos XML externos diretamente no backend.
        /// Definido antes de StartAsync; propagado para o XmlMonitorService.
        /// </summary>
        public Func<XmlParseResult, Task>? BackendXmlProcessor { get; set; }

        // Configuração do loop
        private const int PollMs = 200;
        private const double KeepAliveIntervalSeconds = 15.0;

        public bool IsRunning => _isRunning;

        public TurnstileServerSession(string controllerId)
        {
            ControllerId = controllerId;
            _trace = new TurnstileTraceService();
        }

        // ── Trace forwarding ──────────────────────────────────────────────────────

        public void EnableTrace()  => _trace.Enable();
        public void DisableTrace() => _trace.Disable();
        public bool IsTraceEnabled  => _trace.IsEnabled;
        public int  TraceCount      => _trace.Count;
        public int  TraceMaxEvents  => _trace.MaxEvents;

        public IReadOnlyList<TurnstileTraceEvent> GetTraceEvents(
            TraceProtocol?  filterProtocol  = null,
            TraceDirection? filterDirection = null,
            int?            limit           = null)
            => _trace.GetEvents(filterProtocol, filterDirection, limit);

        public void ClearTraceEvents() => _trace.Clear();

        public void SetEventAccessStatus(long eventId, string status) =>
            _trace.SetAccessStatus(eventId, status);

        // -----------------------------------------------------------------------
        // Status
        // -----------------------------------------------------------------------

        public ServerSessionStatus GetStatus()
        {
            return new ServerSessionStatus
            {
                Running        = _isRunning,
                ConnectedAt    = _connectedAt?.ToString("O"),
                KeepAliveCount = _keepAliveCount,
                EventCount     = _trace.Count,
                IpAddress      = _currentIp,
                UdpPort        = _currentUdp,
                Tcp1Port       = _currentTcp1,
                Tcp2Port       = _currentTcp2,
                LastError      = _lastError,
            };
        }

        // -----------------------------------------------------------------------
        // Start
        // -----------------------------------------------------------------------

        /// <summary>
        /// Inicia a sessão de servidor com os parâmetros de conexão fornecidos.
        /// Ativa o Lab Mode automaticamente para capturar todos os eventos.
        /// Se xmlFolderPath for informado, inicia o XmlMonitorService associado.
        /// </summary>
        public async Task StartAsync(
            string ipAddress,
            int udpPort,
            int tcp1Port,
            int tcp2Port,
            string? xmlFolderPath = null)
        {
            await _stateLock.WaitAsync();
            try
            {
                if (_isRunning)
                    throw new InvalidOperationException("Sessão já está em execução.");

                _currentIp   = ipAddress;
                _currentUdp  = udpPort;
                _currentTcp1 = tcp1Port;
                _currentTcp2 = tcp2Port;
                _keepAliveCount = 0;
                _connectedAt = DateTime.UtcNow;
                _lastError = null;

                // Garante que o Lab Mode esteja ativo para capturar todos os eventos da sessão
                if (!_trace.IsEnabled)
                    _trace.Enable();

                _cts = new CancellationTokenSource();
                _isRunning = true;

                _trace.Record(TraceDirection.Internal, TraceProtocol.None, null,
                    "ServerSession:Start",
                    endpoint: $"{ipAddress} udp={udpPort} tcp1={tcp1Port} tcp2={tcp2Port}",
                    force: true);

                // Inicia o monitor de XML se o caminho foi fornecido
                if (!string.IsNullOrWhiteSpace(xmlFolderPath))
                {
                    _xmlFolderPath = xmlFolderPath;
                    _xmlMonitor    = new XmlMonitorService(xmlFolderPath)
                    {
                        BackendProcessor = BackendXmlProcessor,
                    };
                    _xmlMonitor.Start();

                    _trace.Record(TraceDirection.Internal, TraceProtocol.None, null,
                        "XmlMonitor:Started",
                        endpoint: xmlFolderPath,
                        force: true);
                }
                else
                {
                    _xmlFolderPath = null;
                    _xmlMonitor    = null;
                }

                // Inicia o loop em background — detached (fire-and-forget controlado)
                _runTask = Task.Run(() => RunLoopAsync(ipAddress, udpPort, tcp1Port, tcp2Port, _cts.Token));
            }
            finally
            {
                _stateLock.Release();
            }
        }

        // -----------------------------------------------------------------------
        // Stop
        // -----------------------------------------------------------------------

        /// <summary>
        /// Para a sessão de servidor de forma limpa.
        /// Aguarda o loop encerrar (máximo 5s) antes de retornar.
        /// </summary>
        public async Task StopAsync()
        {
            await _stateLock.WaitAsync();
            try
            {
                if (!_isRunning)
                    return;

                _cts?.Cancel();
                _isRunning = false; // Marca como parado imediatamente — desbloqueia guards de edição/exclusão
            }
            finally
            {
                _stateLock.Release();
            }

            // Aguarda o loop encerrar fora do lock (cleanup das conexões TCP)
            if (_runTask != null)
            {
                try
                {
                    await _runTask.WaitAsync(TimeSpan.FromSeconds(5));
                }
                catch (TimeoutException)
                {
                    Console.WriteLine("[TurnstileServerSession] Loop não encerrou em 5s — forçando.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[TurnstileServerSession] Erro ao aguardar encerramento: {ex.Message}");
                }
            }

            // Para o monitor de XML após o loop encerrar
            if (_xmlMonitor != null)
            {
                _xmlMonitor.Stop();
                _xmlMonitor    = null;
                _xmlFolderPath = null;
            }
        }

        // -----------------------------------------------------------------------
        // Loop principal (background)
        // -----------------------------------------------------------------------

        private async Task RunLoopAsync(
            string ipAddress, int udpPort, int tcp1Port, int tcp2Port,
            CancellationToken ct)
        {
            using var client = new SecDeviceClient(
                ipAddress, udpPort, tcp1Port, tcp2Port,
                udpTimeoutMs: 3000, tcpTimeoutMs: 5000,
                traceService: _trace);

            try
            {
                // ── Fase 1: conectar TCP1 + TCP2 ──
                _trace.Record(TraceDirection.Internal, TraceProtocol.TCP1, null,
                    "ServerSession:ConnectingTcp1",
                    endpoint: $"{ipAddress}:{tcp1Port}",
                    force: true);

                await client.ConnectTcp1Async(ct);

                _trace.Record(TraceDirection.Internal, TraceProtocol.TCP2, null,
                    "ServerSession:ConnectingTcp2",
                    endpoint: $"{ipAddress}:{tcp2Port}",
                    force: true);

                await client.ConnectTcp2Async(ct);

                _trace.Record(TraceDirection.Internal, TraceProtocol.None, null,
                    "ServerSession:Connected",
                    endpoint: $"{ipAddress} tcp1:{tcp1Port} tcp2:{tcp2Port}",
                    force: true);

                Console.WriteLine($"[TurnstileServerSession] Conectado: {ipAddress} tcp1:{tcp1Port} tcp2:{tcp2Port}");

                var lastKeepAlive = DateTime.UtcNow;

                // ── Fase 2: loop de polling ──
                while (!ct.IsCancellationRequested)
                {
                    // Keep-alive UDP a cada KeepAliveIntervalSeconds
                    var now = DateTime.UtcNow;
                    if ((now - lastKeepAlive).TotalSeconds >= KeepAliveIntervalSeconds)
                    {
                        try
                        {
                            _trace.Record(TraceDirection.Internal, TraceProtocol.UDP, null,
                                "ServerSession:KeepAlive",
                                endpoint: $"{ipAddress}:{udpPort}",
                                force: true);

                            await client.SendIoCommandAsync(cancellationToken: ct, operation: "KeepAlive");
                            _keepAliveCount++;
                            lastKeepAlive = DateTime.UtcNow;
                        }
                        catch (Exception ex)
                        {
                            _trace.Record(TraceDirection.Internal, TraceProtocol.UDP, null,
                                "ServerSession:KeepAliveError",
                                success: false, errorMessage: ex.Message,
                                endpoint: $"{ipAddress}:{udpPort}",
                                force: true);
                        }
                    }

                    // Poll TCP1
                    var data1 = await client.ReceiveTcp1PollAsync(PollMs, ct);
                    // (já registrado pelo client com force=true se houver dados)

                    if (!client.IsTcp1Connected)
                    {
                        _trace.Record(TraceDirection.Internal, TraceProtocol.TCP1, null,
                            "ServerSession:Tcp1Disconnected",
                            success: false, errorMessage: "Peer fechou TCP1",
                            endpoint: $"{ipAddress}:{tcp1Port}",
                            force: true);

                        // Tenta reconectar
                        await TryReconnectTcp1Async(client, ipAddress, tcp1Port, ct);
                    }

                    // Poll TCP2
                    var data2 = await client.ReceiveTcp2PollAsync(PollMs, ct);

                    if (!client.IsTcp2Connected)
                    {
                        _trace.Record(TraceDirection.Internal, TraceProtocol.TCP2, null,
                            "ServerSession:Tcp2Disconnected",
                            success: false, errorMessage: "Peer fechou TCP2",
                            endpoint: $"{ipAddress}:{tcp2Port}",
                            force: true);

                        await TryReconnectTcp2Async(client, ipAddress, tcp2Port, ct);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Encerramento normal via StopAsync
            }
            catch (Exception ex)
            {
                _lastError = ex.Message;
                _trace.Record(TraceDirection.Internal, TraceProtocol.None, null,
                    "ServerSession:FatalError",
                    success: false, errorMessage: ex.Message,
                    force: true);
                Console.WriteLine($"[TurnstileServerSession] Erro fatal no loop: {ex.Message}");
            }
            finally
            {
                // ── Fase 3: desconexão limpa ──
                try { await client.DisconnectTcp1Async(); } catch { }
                try { await client.DisconnectTcp2Async(); } catch { }

                _trace.Record(TraceDirection.Internal, TraceProtocol.None, null,
                    "ServerSession:Stopped",
                    endpoint: $"{ipAddress}",
                    force: true);

                _isRunning = false;
                _connectedAt = null;

                Console.WriteLine("[TurnstileServerSession] Sessão encerrada.");
            }
        }

        // -----------------------------------------------------------------------
        // Reconexão
        // -----------------------------------------------------------------------

        private static async Task TryReconnectTcp1Async(SecDeviceClient client, string ip, int port, CancellationToken ct)
        {
            try
            {
                await Task.Delay(1000, ct);
                await client.ConnectTcp1Async(ct);
                Console.WriteLine($"[TurnstileServerSession] TCP1 reconectado em {ip}:{port}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TurnstileServerSession] Falha ao reconectar TCP1: {ex.Message}");
            }
        }

        private static async Task TryReconnectTcp2Async(SecDeviceClient client, string ip, int port, CancellationToken ct)
        {
            try
            {
                await Task.Delay(1000, ct);
                await client.ConnectTcp2Async(ct);
                Console.WriteLine($"[TurnstileServerSession] TCP2 reconectado em {ip}:{port}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TurnstileServerSession] Falha ao reconectar TCP2: {ex.Message}");
            }
        }

        // -----------------------------------------------------------------------
        // XML Monitor — acesso público para handlers IPC
        // -----------------------------------------------------------------------

        /// <summary>
        /// Retorna o estado atual do monitor de XML:
        ///   - lista de eventos (pode ser vazia)
        ///   - flag indicando se o monitor está ativo
        ///   - caminho da pasta monitorada (null se inativo)
        /// </summary>
        public (IReadOnlyList<XmlServerEvent> Events, bool Active, string? FolderPath) GetXmlMonitorState()
        {
            var monitor = _xmlMonitor;
            if (monitor == null)
                return (Array.Empty<XmlServerEvent>(), false, null);

            return (monitor.GetEvents(), true, _xmlFolderPath);
        }

        /// <summary>Limpa os eventos XML da memória. No-op se o monitor não estiver ativo.</summary>
        public void ClearXmlMonitorEvents()
        {
            _xmlMonitor?.Clear();
        }

        // -----------------------------------------------------------------------
        // Controle de relé (UDP fire-and-forget)
        // -----------------------------------------------------------------------

        /// <summary>
        /// Envia um comando de relé via UDP.
        /// Protocolo idêntico ao placa_tester.py: [0x55,0xAA,0x03,0x06,b0,b1,b2,b3,t1,t2]
        ///
        /// relay  : 1 ou 2
        /// action : "on" | "off" | "pulse"
        /// tempoRelay : tempo em segundos (relevante apenas para "pulse", máx 255)
        /// </summary>
        public async Task SendRelayCommandAsync(int relay, string action, int tempoRelay = 0)
        {
            if (!_isRunning || string.IsNullOrEmpty(_currentIp))
                throw new InvalidOperationException("Servidor não está em execução para esta controladora.");

            byte b0         = 0;
            byte tempoRele1 = 0;
            byte tempoRele2 = 0;

            switch (relay, action.ToLowerInvariant())
            {
                case (1, "on"):    b0 = 0x02; break;
                case (1, "off"):   b0 = 0x01; break;
                case (1, "pulse"): b0 = 0x06; tempoRele1 = (byte)Math.Clamp(tempoRelay, 0, 255); break;
                case (2, "on"):    b0 = 0x10; break;
                case (2, "off"):   b0 = 0x08; break;
                case (2, "pulse"): b0 = 0x30; tempoRele2 = (byte)Math.Clamp(tempoRelay, 0, 255); break;
                default:
                    throw new ArgumentException($"Combinação inválida: relay={relay}, action={action}");
            }

            var opName = $"Relay{relay}_{char.ToUpper(action[0])}{action[1..]}";

            _trace.Record(TraceDirection.Send, TraceProtocol.UDP, null,
                opName,
                endpoint: $"{_currentIp}:{_currentUdp}",
                force: true);

            using var client = new SecDeviceClient(
                _currentIp, _currentUdp, _currentTcp1, _currentTcp2,
                udpTimeoutMs: 3000, tcpTimeoutMs: 5000,
                traceService: _trace);

            await client.SendIoCommandAsync(
                b0: b0, tempoRele1: tempoRele1, tempoRele2: tempoRele2,
                operation: opName);
        }

        // -----------------------------------------------------------------------
        // Diagnóstico: estado completo da placa (sob demanda)
        // -----------------------------------------------------------------------

        /// <summary>
        /// Consulta o estado completo da placa via dois comandos UDP:
        ///   1. VERIFY  (55 AA 00 00) → status das conexões TCP
        ///   2. MONITOR (55 AA 02 00) → estado dos relés, LEDs, entradas, temporizadores
        ///
        /// Cria cliente UDP temporário independente do loop principal.
        /// </summary>
        public async Task<BoardStatusResult> GetBoardStatusAsync(CancellationToken ct = default)
        {
            if (!_isRunning || string.IsNullOrEmpty(_currentIp))
                throw new InvalidOperationException("Sessão não está em execução para esta controladora.");

            var result = new BoardStatusResult { ReadAt = DateTime.UtcNow };

            var tcpRequestPayload = new byte[] { 0x55, 0xAA, 0x00, 0x00 };
            var ioRequestPayload  = new byte[] { 0x55, 0xAA, 0x02, 0x00 };
            result.TcpRequestHex = SecStatusParser.FormatHex(tcpRequestPayload);
            result.IoRequestHex  = SecStatusParser.FormatHex(ioRequestPayload);

            using var client = new SecDeviceClient(
                _currentIp, _currentUdp, _currentTcp1, _currentTcp2,
                udpTimeoutMs: 3000, tcpTimeoutMs: 5000,
                traceService: _trace);

            // ── 1. TCP Status ────────────────────────────────────────────────────
            _trace.Record(TraceDirection.Internal, TraceProtocol.UDP, null,
                "BoardStatus:TcpQuery",
                endpoint: $"{_currentIp}:{_currentUdp}",
                force: true);

            var tcpResp = await client.VerifyConnectionAsync(ct);
            result.TcpResponseHex = tcpResp.Success
                ? SecStatusParser.FormatHex(tcpResp.Data)
                : $"(falha: {tcpResp.ErrorMessage})";

            if (tcpResp.Success && tcpResp.Data.Length >= 5)
            {
                var tcpStatus = SecStatusParser.Parse(tcpResp.Data);
                result.Tcp1Connected = tcpStatus.Tcp1Connected;
                result.Tcp2Connected = tcpStatus.Tcp2Connected;
            }
            else if (!tcpResp.Success)
            {
                _trace.Record(TraceDirection.Internal, TraceProtocol.UDP, null,
                    "BoardStatus:TcpQueryFailed",
                    success: false, errorMessage: tcpResp.ErrorMessage,
                    endpoint: $"{_currentIp}:{_currentUdp}",
                    force: true);
            }

            // ── 2. I/O Status ────────────────────────────────────────────────────
            _trace.Record(TraceDirection.Internal, TraceProtocol.UDP, null,
                "BoardStatus:IoQuery",
                endpoint: $"{_currentIp}:{_currentUdp}",
                force: true);

            var ioResp = await client.RequestStatusAsync(tentativas: 3, janelaMsEscuta: 2000, cancellationToken: ct);
            result.IoResponseHex = ioResp.Success
                ? SecStatusParser.FormatHex(ioResp.Data)
                : $"(falha: {ioResp.ErrorMessage})";

            if (ioResp.Success && ioResp.Data.Length >= 5)
            {
                var ioStatus = SecStatusParser.Parse(ioResp.Data);

                // Relés
                result.Relay1On = ioStatus.Relay1Active;
                result.Relay2On = ioStatus.Relay2Active;
                result.Relay1RemainingTime = ioStatus.TempoRele1;
                result.Relay2RemainingTime = ioStatus.TempoRele2;

                // B0 raw para extrair bits adicionais não mapeados pelo parser base
                // Offset 5 para FUNC_MONITOR (0x02)
                if (ioResp.Data.Length > 5)
                {
                    var b0 = ioResp.Data[5];
                    // bit0(LSB)=relay1, bit1=relay1_timed, bit2=relay2, bit3=relay2_timed
                    // bit4=LED0, bit5=LED1, bit6=LED2, bit7(MSB)=LED3
                    result.Relay1Timed = (b0 & 0x02) != 0;
                    result.Relay2Timed = (b0 & 0x08) != 0;
                    result.Led0On      = (b0 & 0x10) != 0;
                    result.Led1On      = (b0 & 0x20) != 0;
                    result.Led2On      = (b0 & 0x40) != 0;
                    result.Led3On      = (b0 & 0x80) != 0;
                }

                // Entradas B2 (lógica invertida: 0=ativo/fechado)
                result.Button1Active = ioStatus.Rg6Ativo;   // bit0 de B2
                result.Button2Active = ioStatus.Rb3Ativo;   // bit1 de B2
                result.Button3Active = ioStatus.Rb2Ativo;   // bit2 de B2
                result.Button4Active = ioStatus.Rb1Ativo;   // bit3 de B2
                result.Button5Active = ioStatus.Rb0Ativo;   // bit4 de B2
                result.Button6Active = ioStatus.Ser1Ativo;  // bit5 de B2

                result.Success = true;

                _trace.Record(TraceDirection.Internal, TraceProtocol.None, null,
                    "BoardStatus:Complete",
                    endpoint: _currentIp,
                    force: true);
            }
            else
            {
                result.Success      = false;
                result.ErrorMessage = ioResp.ErrorMessage ?? "Sem resposta de I/O da placa";

                _trace.Record(TraceDirection.Internal, TraceProtocol.UDP, null,
                    "BoardStatus:IoQueryFailed",
                    success: false, errorMessage: result.ErrorMessage,
                    endpoint: $"{_currentIp}:{_currentUdp}",
                    force: true);
            }

            return result;
        }
    }

    /// <summary>DTO de status da sessão de servidor — serializado pelo IPC handler.</summary>
    public class ServerSessionStatus
    {
        public bool Running         { get; init; }
        public string? ConnectedAt  { get; init; }
        public int KeepAliveCount   { get; init; }
        public int EventCount       { get; init; }
        public string? IpAddress    { get; init; }
        public int UdpPort          { get; init; }
        public int Tcp1Port         { get; init; }
        public int Tcp2Port         { get; init; }
        public string? LastError    { get; init; }
    }
}
