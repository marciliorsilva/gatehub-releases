using comandasXml.Models.AccessControl;
using comandasXml.Models.AccessControl.Enums;
using comandasXml.Services.AccessControl.Lab;

namespace comandasXml.Services.AccessControl
{
    /// <summary>
    /// Service de alto nível para operações com a controladora/placa SEC.
    ///
    /// ALINHAMENTO AO PYTHON (placa_tester.py):
    ///   - Teste de conexão UDP: VerifyConnectionAsync (55 AA 00 00)
    ///   - Leitura de status: RequestStatusAsync com retry/janela (55 AA 02 00)
    ///   - Relay/LED/keep-alive: UDP fire-and-forget via SendIoCommandAsync
    ///   - Display: UDP prepare (55 AA 04 01 01) + send (55 AA 05 20 + 32 bytes)
    ///   - TCP1/TCP2: apenas para monitoramento de eventos (ASCII)
    ///
    /// CICLO DE VIDA:
    ///   - Operações UDP (TestConnection, GetStatus, comandos) são stateless
    ///   - ConnectTcp1/2 para monitoramento persistente; DisconnectAsync para encerrar
    ///   - Fazer Dispose ao destruir
    /// </summary>
    public class TurnstileService : IDisposable
    {
        private SecDeviceClient? _client;
        private TurnstileConfig? _currentConfig;
        private bool _disposed;

        private readonly SemaphoreSlim _clientLock = new(1, 1);

        // Lab Mode — null quando desativado (zero custo em produção)
        private readonly TurnstileTraceService? _traceService;

        public TurnstileService(TurnstileTraceService? traceService = null)
        {
            _traceService = traceService;
        }

        // -----------------------------------------------------------------------
        // Teste de conexão
        // -----------------------------------------------------------------------

        /// <summary>
        /// Testa a conexão com a controladora via UDP (55 AA 00 00).
        /// Equivalente ao Python verificar_conexao().
        /// Não abre sessões TCP.
        /// </summary>
        public async Task<TurnstileConnectionResult> TestConnectionAsync(
            TurnstileConfig config,
            CancellationToken cancellationToken = default)
        {
            Console.WriteLine($"[TurnstileService] Testando conexão com {config.GetUdpEndpoint()}...");

            if (!config.IsValid())
                return TurnstileConnectionResult.CreateFailure("Configuração inválida — verifique IP e portas.");

            using var client = CreateClientFor(config);
            var opStart = DateTime.UtcNow;

            try
            {
                var start = DateTime.UtcNow;
                var udpResponse = await client.VerifyConnectionAsync(cancellationToken);
                var latency = (DateTime.UtcNow - start).TotalMilliseconds;

                if (!udpResponse.Success)
                {
                    Console.WriteLine($"[TurnstileService] UDP sem resposta: {udpResponse.ErrorMessage}");
                    _traceService?.Record(TraceDirection.Internal, TraceProtocol.None, null, "TestConnection",
                        success: false, errorMessage: udpResponse.ErrorMessage,
                        durationMs: (DateTime.UtcNow - opStart).TotalMilliseconds,
                        endpoint: config.GetUdpEndpoint());
                    return TurnstileConnectionResult.CreateFailure(
                        $"Controladora não respondeu via UDP: {udpResponse.ErrorMessage}",
                        $"Endpoint: {config.GetUdpEndpoint()}, Timeout: {config.UdpTimeoutMs}ms");
                }

                var status = SecStatusParser.Parse(udpResponse.Data);

                var result = TurnstileConnectionResult.CreateSuccess(
                    TurnstileConnectionState.UdpOnly,
                    udpResponse.LatencyMs,
                    status.IsValid ? status : null);

                result.UdpReachable = true;
                result.Message = status.IsValid
                    ? $"Controladora respondeu via UDP em {udpResponse.LatencyMs:F1}ms"
                    : $"Controladora respondeu via UDP, mas status não pôde ser interpretado: {status.ErrorMessage}";

                Console.WriteLine($"[TurnstileService] ✓ Conexão UDP OK — latência {udpResponse.LatencyMs:F1}ms");
                _traceService?.Record(TraceDirection.Internal, TraceProtocol.None, null, "TestConnection",
                    success: true, durationMs: (DateTime.UtcNow - opStart).TotalMilliseconds,
                    endpoint: config.GetUdpEndpoint());
                return result;
            }
            catch (OperationCanceledException)
            {
                return TurnstileConnectionResult.CreateFailure("Teste cancelado.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TurnstileService] ✗ Erro no teste de conexão: {ex.Message}");
                _traceService?.Record(TraceDirection.Internal, TraceProtocol.None, null, "TestConnection",
                    success: false, errorMessage: ex.Message,
                    durationMs: (DateTime.UtcNow - opStart).TotalMilliseconds,
                    endpoint: config.GetUdpEndpoint());
                return TurnstileConnectionResult.CreateFailure(
                    $"Erro durante teste de conexão: {ex.Message}", ex.ToString());
            }
        }

        // -----------------------------------------------------------------------
        // Leitura de status
        // -----------------------------------------------------------------------

        /// <summary>
        /// Lê o status atual da controladora via UDP com múltiplas tentativas.
        /// Implementa a lógica de ler_status() do Python (retry + janela de escuta + ignora ACK curto).
        /// </summary>
        public async Task<TurnstileStatus> GetStatusAsync(
            TurnstileConfig config,
            CancellationToken cancellationToken = default)
        {
            Console.WriteLine($"[TurnstileService] Lendo status de {config.GetUdpEndpoint()}...");

            if (!config.IsValid())
                return TurnstileStatus.CreateInvalid("Configuração inválida.");

            using var client = CreateClientFor(config);
            var opStart = DateTime.UtcNow;

            try
            {
                var udpResponse = await client.RequestStatusAsync(
                    tentativas: 3,
                    janelaMsEscuta: 2000,
                    cancellationToken: cancellationToken);

                if (!udpResponse.Success)
                {
                    _traceService?.Record(TraceDirection.Internal, TraceProtocol.None, null, "GetStatus",
                        success: false, errorMessage: udpResponse.ErrorMessage,
                        durationMs: (DateTime.UtcNow - opStart).TotalMilliseconds,
                        endpoint: config.GetUdpEndpoint());
                    return TurnstileStatus.CreateInvalid($"Sem resposta UDP: {udpResponse.ErrorMessage}");
                }

                var status = SecStatusParser.Parse(udpResponse.Data);
                Console.WriteLine($"[TurnstileService] Status: {status.ToSummary()}");
                _traceService?.Record(TraceDirection.Internal, TraceProtocol.None, null, "GetStatus",
                    success: status.IsValid,
                    errorMessage: status.IsValid ? null : status.ErrorMessage,
                    durationMs: (DateTime.UtcNow - opStart).TotalMilliseconds,
                    endpoint: config.GetUdpEndpoint());
                return status;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TurnstileService] ✗ Erro ao ler status: {ex.Message}");
                _traceService?.Record(TraceDirection.Internal, TraceProtocol.None, null, "GetStatus",
                    success: false, errorMessage: ex.Message,
                    durationMs: (DateTime.UtcNow - opStart).TotalMilliseconds,
                    endpoint: config.GetUdpEndpoint());
                return TurnstileStatus.CreateInvalid($"Erro ao ler status: {ex.Message}");
            }
        }

        // -----------------------------------------------------------------------
        // Sessões TCP — apenas para monitoramento
        // -----------------------------------------------------------------------

        /// <summary>
        /// Abre sessão TCP1 (monitoramento/comandos texto).
        /// Python: placa.conectar_tcp1()
        /// </summary>
        public async Task ConnectTcp1Async(
            TurnstileConfig config,
            CancellationToken cancellationToken = default)
        {
            Console.WriteLine($"[TurnstileService] Conectando TCP1 em {config.GetTcp1Endpoint()}...");

            await _clientLock.WaitAsync(cancellationToken);
            try
            {
                EnsureClientForConfig(config);
                await _client!.ConnectTcp1Async(cancellationToken);
                Console.WriteLine("[TurnstileService] ✓ TCP1 conectado");
            }
            finally { _clientLock.Release(); }
        }

        /// <summary>
        /// Abre sessão TCP2 (monitoramento de eventos).
        /// Python: placa.conectar_tcp2()
        /// </summary>
        public async Task ConnectTcp2Async(
            TurnstileConfig config,
            CancellationToken cancellationToken = default)
        {
            Console.WriteLine($"[TurnstileService] Conectando TCP2 em {config.GetTcp2Endpoint()}...");

            await _clientLock.WaitAsync(cancellationToken);
            try
            {
                EnsureClientForConfig(config);
                await _client!.ConnectTcp2Async(cancellationToken);
                Console.WriteLine("[TurnstileService] ✓ TCP2 conectado");
            }
            finally { _clientLock.Release(); }
        }

        /// <summary>
        /// Encerra todas as sessões TCP abertas.
        /// Python: placa.fechar_tcp1() + placa.fechar_tcp2()
        /// </summary>
        public async Task DisconnectAsync()
        {
            await _clientLock.WaitAsync();
            try
            {
                if (_client == null) return;
                Console.WriteLine("[TurnstileService] Desconectando sessões TCP...");
                await _client.DisconnectTcp1Async();
                await _client.DisconnectTcp2Async();
                _client.Dispose();
                _client = null;
                _currentConfig = null;
                Console.WriteLine("[TurnstileService] Desconectado.");
            }
            finally { _clientLock.Release(); }
        }

        /// <summary>
        /// Envia comando de início de monitoramento UDP.
        /// Python: placa.iniciar_monitoramento() → send_udp([55 AA 02 00])
        /// </summary>
        public async Task InitMonitoringAsync(
            TurnstileConfig config,
            CancellationToken cancellationToken = default)
        {
            Console.WriteLine($"[TurnstileService] Iniciando monitoramento UDP em {config.GetUdpEndpoint()}...");
            using var client = CreateClientFor(config);
            await client.InitMonitoringAsync(cancellationToken);
        }

        // -----------------------------------------------------------------------
        // Comandos Relay — TODOS via UDP
        // Referência Python: placa.ligar_rele1/2(), placa.desligar_rele1/2(), placa.temporizar_rele1/2()
        // -----------------------------------------------------------------------

        /// <summary>Liga o relé especificado via UDP.</summary>
        public async Task<TurnstileCommandResult> TurnOnRelayAsync(
            TurnstileConfig config, int relayNumber,
            CancellationToken cancellationToken = default)
        {
            return await SendRelayCommandAsync(config, relayNumber, RelayAction.TurnOn, 0, cancellationToken);
        }

        /// <summary>Desliga o relé especificado via UDP.</summary>
        public async Task<TurnstileCommandResult> TurnOffRelayAsync(
            TurnstileConfig config, int relayNumber,
            CancellationToken cancellationToken = default)
        {
            return await SendRelayCommandAsync(config, relayNumber, RelayAction.TurnOff, 0, cancellationToken);
        }

        /// <summary>
        /// Liga o relé por um tempo determinado (0-255 ticks de hardware) via UDP.
        /// Python: placa.temporizar_rele1/2(tempo) — tempo é 1 byte (0-255).
        /// </summary>
        public async Task<TurnstileCommandResult> TimedRelayAsync(
            TurnstileConfig config, int relayNumber, int durationTicks,
            CancellationToken cancellationToken = default)
        {
            if (durationTicks < 0 || durationTicks > 255)
                return TurnstileCommandResult.CreateFailure(
                    TurnstileCommandType.Relay,
                    $"Relé {relayNumber} temporizado",
                    $"Duração inválida: {durationTicks} (aceito: 0–255 ticks de hardware)");

            return await SendRelayCommandAsync(config, relayNumber, RelayAction.Timed, (byte)durationTicks, cancellationToken);
        }

        private async Task<TurnstileCommandResult> SendRelayCommandAsync(
            TurnstileConfig config, int relayNumber, RelayAction action, byte duration,
            CancellationToken cancellationToken)
        {
            var description = $"Relé {relayNumber} — {action}" + (duration > 0 ? $" ({duration} ticks)" : "");
            Console.WriteLine($"[TurnstileService] Enviando comando: {description}");

            if (relayNumber < 1 || relayNumber > 2)
                return TurnstileCommandResult.CreateFailure(
                    TurnstileCommandType.Relay, description,
                    "Número de relé inválido (aceito: 1 ou 2)");

            try
            {
                // Python:
                //   ligar_rele1:     b0=0x02
                //   desligar_rele1:  b0=0x01
                //   temporizar_rele1: b0=0x06, tempo_rele1=tempo
                //   ligar_rele2:     b0=0x10
                //   desligar_rele2:  b0=0x08
                //   temporizar_rele2: b0=0x30, tempo_rele2=tempo
                byte b0; byte tempoRele1 = 0, tempoRele2 = 0;

                if (relayNumber == 1)
                {
                    b0 = action switch
                    {
                        RelayAction.TurnOn  => 0x02,
                        RelayAction.TurnOff => 0x01,
                        RelayAction.Timed   => 0x06,
                        _ => 0x02
                    };
                    tempoRele1 = duration;
                }
                else // relay 2
                {
                    b0 = action switch
                    {
                        RelayAction.TurnOn  => 0x10,
                        RelayAction.TurnOff => 0x08,
                        RelayAction.Timed   => 0x30,
                        _ => 0x10
                    };
                    tempoRele2 = duration;
                }

                using var client = CreateClientFor(config);
                var start = DateTime.UtcNow;
                var opName = $"Relay{relayNumber}_{action}";
                await client.SendIoCommandAsync(b0: b0, tempoRele1: tempoRele1, tempoRele2: tempoRele2,
                    cancellationToken: cancellationToken, operation: opName);
                var latency = (DateTime.UtcNow - start).TotalMilliseconds;

                Console.WriteLine($"[TurnstileService] ✓ {description} enviado via UDP ({latency:F1}ms)");
                return TurnstileCommandResult.CreateSuccess(TurnstileCommandType.Relay, description, null, latency);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TurnstileService] ✗ Erro comando relé: {ex.Message}");
                return TurnstileCommandResult.CreateFailure(TurnstileCommandType.Relay, description, ex.Message, ex.ToString());
            }
        }

        // -----------------------------------------------------------------------
        // Comandos LED — TODOS via UDP
        // Referência Python: placa.ligar_led2/3(), placa.desligar_led2/3()
        // -----------------------------------------------------------------------

        /// <summary>Liga o LED especificado via UDP.</summary>
        public async Task<TurnstileCommandResult> TurnOnLedAsync(
            TurnstileConfig config, int ledNumber,
            CancellationToken cancellationToken = default)
        {
            return await SendLedCommandAsync(config, ledNumber, LedAction.TurnOn, cancellationToken);
        }

        /// <summary>Desliga o LED especificado via UDP.</summary>
        public async Task<TurnstileCommandResult> TurnOffLedAsync(
            TurnstileConfig config, int ledNumber,
            CancellationToken cancellationToken = default)
        {
            return await SendLedCommandAsync(config, ledNumber, LedAction.TurnOff, cancellationToken);
        }

        private async Task<TurnstileCommandResult> SendLedCommandAsync(
            TurnstileConfig config, int ledNumber, LedAction action,
            CancellationToken cancellationToken)
        {
            var description = $"LED {ledNumber} — {action}";
            Console.WriteLine($"[TurnstileService] Enviando comando: {description}");

            if (ledNumber < 2 || ledNumber > 3)
                return TurnstileCommandResult.CreateFailure(
                    TurnstileCommandType.Led, description,
                    "Número de LED inválido (aceito: 2 ou 3)");

            try
            {
                // Python:
                //   ligar_led2:    b0=0x80
                //   desligar_led2: b0=0x40
                //   ligar_led3:    b1=0x02
                //   desligar_led3: b1=0x01
                byte b0 = 0, b1 = 0;

                if (ledNumber == 2)
                    b0 = action == LedAction.TurnOn ? (byte)0x80 : (byte)0x40;
                else // LED 3
                    b1 = action == LedAction.TurnOn ? (byte)0x02 : (byte)0x01;

                using var client = CreateClientFor(config);
                var start = DateTime.UtcNow;
                var opName = $"Led{ledNumber}_{action}";
                await client.SendIoCommandAsync(b0: b0, b1: b1, cancellationToken: cancellationToken, operation: opName);
                var latency = (DateTime.UtcNow - start).TotalMilliseconds;

                Console.WriteLine($"[TurnstileService] ✓ {description} enviado via UDP ({latency:F1}ms)");
                return TurnstileCommandResult.CreateSuccess(TurnstileCommandType.Led, description, null, latency);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TurnstileService] ✗ Erro comando LED: {ex.Message}");
                return TurnstileCommandResult.CreateFailure(TurnstileCommandType.Led, description, ex.Message, ex.ToString());
            }
        }

        // -----------------------------------------------------------------------
        // Display — via UDP
        // Referência Python: placa.preparar_display() + placa.enviar_display(linha1, linha2)
        // -----------------------------------------------------------------------

        /// <summary>
        /// Envia texto para exibição no display via UDP.
        /// O texto é distribuído em 2 linhas de 16 chars (32 bytes total).
        /// Python: preparar_display() + enviar_display(linha1, linha2)
        /// </summary>
        public async Task<TurnstileCommandResult> SendDisplayAsync(
            TurnstileConfig config, string text,
            CancellationToken cancellationToken = default)
        {
            var description = $"Display: \"{text}\"";
            Console.WriteLine($"[TurnstileService] Enviando comando: {description}");

            try
            {
                // Distribui texto em 2 linhas de 16 chars (como Python)
                var line1 = text?.Length > 0 ? text[..Math.Min(16, text.Length)] : string.Empty;
                var line2 = text?.Length > 16 ? text[16..Math.Min(32, text.Length)] : string.Empty;

                using var client = CreateClientFor(config);
                var start = DateTime.UtcNow;
                await client.SendDisplayAsync(line1, line2, cancellationToken);
                var latency = (DateTime.UtcNow - start).TotalMilliseconds;

                Console.WriteLine($"[TurnstileService] ✓ {description} enviado via UDP ({latency:F1}ms)");
                return TurnstileCommandResult.CreateSuccess(TurnstileCommandType.Display, description, null, latency);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TurnstileService] ✗ Erro comando display: {ex.Message}");
                return TurnstileCommandResult.CreateFailure(TurnstileCommandType.Display, description, ex.Message, ex.ToString());
            }
        }

        // -----------------------------------------------------------------------
        // Keep-alive — via UDP
        // Referência Python: placa.comando_io(b0=0,b1=0,b2=0,b3=0)
        // -----------------------------------------------------------------------

        /// <summary>
        /// Envia keep-alive via UDP (comando IO zero).
        /// Python: comando_io(b0=0, b1=0, b2=0, b3=0)
        /// </summary>
        public async Task<bool> SendKeepAliveAsync(CancellationToken cancellationToken = default)
        {
            await _clientLock.WaitAsync(cancellationToken);
            try
            {
                if (_client == null) return false;
                return await _client.SendKeepAliveAsync(cancellationToken);
            }
            finally { _clientLock.Release(); }
        }

        // -----------------------------------------------------------------------
        // Helpers internos
        // -----------------------------------------------------------------------

        private SecDeviceClient CreateClientFor(TurnstileConfig config) =>
            new SecDeviceClient(
                config.IpAddress,
                config.UdpPort,
                config.Tcp1Port,
                config.Tcp2Port,
                config.UdpTimeoutMs,
                config.TcpTimeoutMs,
                _traceService);

        /// <summary>
        /// Garante que existe um cliente ativo para a config informada.
        /// Chamado sempre dentro do _clientLock.
        /// </summary>
        private void EnsureClientForConfig(TurnstileConfig config)
        {
            bool configChanged = _currentConfig == null
                || _currentConfig.IpAddress != config.IpAddress
                || _currentConfig.Tcp1Port != config.Tcp1Port
                || _currentConfig.Tcp2Port != config.Tcp2Port;

            if (configChanged)
            {
                _client?.Dispose();
                _client = null;
                _client = CreateClientFor(config);
                _currentConfig = config;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _client?.Dispose();
            _clientLock.Dispose();
        }
    }
}
