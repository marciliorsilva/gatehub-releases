using System.Net;
using System.Net.Sockets;
using System.Text;
using comandasXml.Models.AccessControl;
using comandasXml.Services.AccessControl.Lab;

namespace comandasXml.Services.AccessControl
{
    /// <summary>
    /// Cliente de comunicação de baixo nível com a controladora/placa SEC.
    ///
    /// PROTOCOLO REAL (referência: placa_tester.py):
    ///   - Header: 55 AA (não STX/ETX como suposto anteriormente)
    ///   - Sem checksum — o Python não usa checksum em nenhum comando
    ///   - Todos os comandos IO (relé, LED, keep-alive) vão por UDP
    ///   - Display vai por UDP (preparar + enviar)
    ///   - TCP é usado apenas para monitoramento de eventos (texto ASCII)
    ///   - Frame UDP: [0x55][0xAA][FUNC][LEN][DADOS...]
    ///
    /// Constantes de protocolo marcadas com SEC-PROTO para ajuste com hardware real.
    /// </summary>
    public class SecDeviceClient : IDisposable
    {
        // -----------------------------------------------------------------------
        // Constantes de protocolo SEC (55 AA)
        // Referência: placa_tester.py — PlacaSECClient
        // -----------------------------------------------------------------------

        private const byte PROTO_H1 = 0x55;    // Byte 0 de todo frame
        private const byte PROTO_H2 = 0xAA;    // Byte 1 de todo frame

        // Códigos de função (byte 2 do frame)
        private const byte FUNC_VERIFY      = 0x00; // SEC-PROTO: verificar conexão UDP
        private const byte FUNC_DISCONNECT  = 0x01; // SEC-PROTO: forçar desconexão TCP
        private const byte FUNC_MONITOR     = 0x02; // SEC-PROTO: solicitar status / iniciar monitoramento
        private const byte FUNC_IO          = 0x03; // SEC-PROTO: comando IO (relay, LED, keep-alive)
        private const byte FUNC_PREP_DISP   = 0x04; // SEC-PROTO: preparar display
        private const byte FUNC_DISPLAY     = 0x05; // SEC-PROTO: enviar texto para display

        // ACK curto que a placa envia antes do pacote detalhado
        // Python: "if resposta.dados == bytes([0x55, 0xAA, 0x00, 0x00]): continue"
        private static readonly byte[] SHORT_ACK = { 0x55, 0xAA, 0x00, 0x00 };

        // -----------------------------------------------------------------------

        private readonly string _ipAddress;
        private readonly int _udpPort;
        private readonly int _tcp1Port;
        private readonly int _tcp2Port;
        private readonly int _udpTimeoutMs;
        private readonly int _tcpTimeoutMs;

        // Lab Mode — null quando Lab Mode desativado (zero custo)
        private readonly TurnstileTraceService? _trace;

        private TcpClient? _tcp1Client;
        private NetworkStream? _tcp1Stream;
        private bool _tcp1Connected;

        private TcpClient? _tcp2Client;
        private NetworkStream? _tcp2Stream;
        private bool _tcp2Connected;

        private bool _disposed;

        public bool IsTcp1Connected => _tcp1Connected && _tcp1Stream != null && !_disposed;
        public bool IsTcp2Connected => _tcp2Connected && _tcp2Stream != null && !_disposed;

        public SecDeviceClient(
            string ipAddress,
            int udpPort,
            int tcp1Port,
            int tcp2Port,
            int udpTimeoutMs = 3000,
            int tcpTimeoutMs = 5000,
            TurnstileTraceService? traceService = null)
        {
            _ipAddress = ipAddress;
            _udpPort = udpPort;
            _tcp1Port = tcp1Port;
            _tcp2Port = tcp2Port;
            _udpTimeoutMs = udpTimeoutMs;
            _tcpTimeoutMs = tcpTimeoutMs;
            _trace = traceService;
        }

        // -----------------------------------------------------------------------
        // UDP — envio simples (fire-and-forget)
        // Referência Python: placa.send_udp(payload)
        // -----------------------------------------------------------------------

        /// <summary>
        /// Envia um payload UDP sem aguardar resposta.
        /// Equivalente ao Python send_udp() — usado para comandos IO, keep-alive e display.
        /// </summary>
        public async Task SendUdpCommandAsync(byte[] payload, CancellationToken cancellationToken = default,
            string operation = "UdpFireAndForget")
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SecDeviceClient));

            using var udpClient = new UdpClient();
            try
            {
                var endpoint = ParseEndpoint(_ipAddress, _udpPort);
                var start = DateTime.UtcNow;
                await udpClient.SendAsync(payload, payload.Length, endpoint)
                    .WaitAsync(TimeSpan.FromMilliseconds(_udpTimeoutMs), cancellationToken);
                var latency = (DateTime.UtcNow - start).TotalMilliseconds;
                _trace?.Record(TraceDirection.Send, TraceProtocol.UDP, payload, operation,
                    durationMs: latency, endpoint: $"{_ipAddress}:{_udpPort}");
            }
            catch (FormatException ex)
            {
                _trace?.Record(TraceDirection.Send, TraceProtocol.UDP, payload, operation,
                    success: false, errorMessage: $"IP inválido: {_ipAddress}", endpoint: $"{_ipAddress}:{_udpPort}");
                throw new InvalidOperationException($"Endereço IP inválido: '{_ipAddress}'", ex);
            }
        }

        // -----------------------------------------------------------------------
        // UDP — envio e espera de resposta
        // Referência Python: placa.send_and_recv_udp(payload)
        // -----------------------------------------------------------------------

        /// <summary>
        /// Envia um payload UDP e aguarda uma única resposta.
        /// Equivalente ao Python send_and_recv_udp() — usado para verificar conexão.
        /// </summary>
        public async Task<UdpResponse> SendUdpAsync(byte[] payload, CancellationToken cancellationToken = default,
            string operation = "UdpSendRecv")
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SecDeviceClient));

            var startTime = DateTime.UtcNow;
            using var udpClient = new UdpClient();

            try
            {
                var endpoint = ParseEndpoint(_ipAddress, _udpPort);

                await udpClient.SendAsync(payload, payload.Length, endpoint)
                    .WaitAsync(TimeSpan.FromMilliseconds(_udpTimeoutMs), cancellationToken);
                _trace?.Record(TraceDirection.Send, TraceProtocol.UDP, payload, operation,
                    endpoint: $"{_ipAddress}:{_udpPort}");

                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(_udpTimeoutMs);

                var result = await udpClient.ReceiveAsync(cts.Token);
                var latency = (DateTime.UtcNow - startTime).TotalMilliseconds;

                _trace?.Record(TraceDirection.Receive, TraceProtocol.UDP, result.Buffer, operation,
                    durationMs: latency, endpoint: result.RemoteEndPoint.ToString());

                return UdpResponse.CreateSuccess(result.Buffer, latency, result.RemoteEndPoint.ToString());
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                var msg = $"Timeout UDP após {_udpTimeoutMs}ms — {_ipAddress}:{_udpPort}";
                _trace?.Record(TraceDirection.Receive, TraceProtocol.UDP, null, operation,
                    success: false, errorMessage: msg,
                    durationMs: (DateTime.UtcNow - startTime).TotalMilliseconds,
                    endpoint: $"{_ipAddress}:{_udpPort}");
                return UdpResponse.CreateFailure(msg);
            }
            catch (OperationCanceledException)
            {
                return UdpResponse.CreateFailure("Operação cancelada.");
            }
            catch (SocketException ex)
            {
                var msg = $"Erro de socket UDP: {ex.Message} (código {ex.SocketErrorCode})";
                _trace?.Record(TraceDirection.Receive, TraceProtocol.UDP, null, operation,
                    success: false, errorMessage: msg, endpoint: $"{_ipAddress}:{_udpPort}");
                return UdpResponse.CreateFailure(msg);
            }
            catch (Exception ex)
            {
                _trace?.Record(TraceDirection.Receive, TraceProtocol.UDP, null, operation,
                    success: false, errorMessage: ex.Message, endpoint: $"{_ipAddress}:{_udpPort}");
                return UdpResponse.CreateFailure($"Erro inesperado UDP: {ex.Message}");
            }
        }

        // -----------------------------------------------------------------------
        // Verificação de conexão
        // Referência Python: placa.verificar_conexao() → send_and_recv_udp([0x55,0xAA,0x00,0x00])
        // -----------------------------------------------------------------------

        /// <summary>
        /// Verifica se a placa responde via UDP.
        /// Envia [55 AA 00 00] e aguarda resposta com funcao 0x00 (TCP status).
        /// </summary>
        public async Task<UdpResponse> VerifyConnectionAsync(CancellationToken cancellationToken = default)
        {
            // SEC-PROTO: Python usa bytes([0x55, 0xAA, 0x00, 0x00])
            var payload = new byte[] { PROTO_H1, PROTO_H2, FUNC_VERIFY, 0x00 };
            return await SendUdpAsync(payload, cancellationToken, operation: "VerifyConnection");
        }

        // -----------------------------------------------------------------------
        // Leitura de status com retry e janela de escuta
        // Referência Python: placa.ler_status(tentativas=3, janela_escuta=2.0)
        // -----------------------------------------------------------------------

        /// <summary>
        /// Solicita status da placa via UDP com múltiplas tentativas e janela de escuta.
        ///
        /// Implementa exatamente a lógica do Python ler_status():
        ///   1. Envia [55 AA 02 00] (monitoramento)
        ///   2. Escuta por janela_escuta ms
        ///   3. Ignora ACK curto [55 AA 00 00] — aguarda pacote detalhado
        ///   4. Repete até `tentativas` vezes se necessário
        /// </summary>
        public async Task<UdpResponse> RequestStatusAsync(
            int tentativas = 3,
            int janelaMsEscuta = 2000,
            CancellationToken cancellationToken = default)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SecDeviceClient));

            // SEC-PROTO: Python usa bytes([0x55, 0xAA, 0x02, 0x00]) para solicitar status
            var requestPayload = new byte[] { PROTO_H1, PROTO_H2, FUNC_MONITOR, 0x00 };

            string? ultimoErro = null;
            byte[]? ultimosDados = null;

            using var udpClient = new UdpClient();

            IPEndPoint endpoint;
            try
            {
                endpoint = ParseEndpoint(_ipAddress, _udpPort);
            }
            catch (FormatException)
            {
                return UdpResponse.CreateFailure($"Endereço IP inválido: '{_ipAddress}'");
            }

            for (int tentativa = 0; tentativa < tentativas; tentativa++)
            {
                if (cancellationToken.IsCancellationRequested)
                    return UdpResponse.CreateFailure("Operação cancelada.");

                try
                {
                    await udpClient.SendAsync(requestPayload, requestPayload.Length, endpoint)
                        .WaitAsync(TimeSpan.FromMilliseconds(_udpTimeoutMs), cancellationToken);
                    _trace?.Record(TraceDirection.Send, TraceProtocol.UDP, requestPayload,
                        $"StatusRequest(t{tentativa + 1}/{tentativas})",
                        endpoint: $"{_ipAddress}:{_udpPort}");
                }
                catch (Exception ex)
                {
                    ultimoErro = $"Erro ao enviar request: {ex.Message}";
                    _trace?.Record(TraceDirection.Send, TraceProtocol.UDP, requestPayload,
                        $"StatusRequest(t{tentativa + 1}/{tentativas})",
                        success: false, errorMessage: ultimoErro, endpoint: $"{_ipAddress}:{_udpPort}");
                    continue;
                }

                var startTime = DateTime.UtcNow;
                var deadline = DateTime.UtcNow.AddMilliseconds(janelaMsEscuta);

                // Janela de escuta: aguarda pacote detalhado, ignora ACK curto
                while (DateTime.UtcNow < deadline && !cancellationToken.IsCancellationRequested)
                {
                    var remaining = (int)(deadline - DateTime.UtcNow).TotalMilliseconds;
                    if (remaining <= 0) break;

                    try
                    {
                        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                        cts.CancelAfter(remaining);

                        var result = await udpClient.ReceiveAsync(cts.Token);
                        ultimosDados = result.Buffer;
                        var latency = (DateTime.UtcNow - startTime).TotalMilliseconds;

                        // Python: ignora ACK curto [55 AA 00 00], continua aguardando
                        if (result.Buffer.SequenceEqual(SHORT_ACK))
                        {
                            ultimoErro = "ACK curto recebido; aguardando pacote detalhado.";
                            Console.WriteLine($"[SecDeviceClient] ACK curto recebido, aguardando status...");
                            _trace?.Record(TraceDirection.Receive, TraceProtocol.UDP, result.Buffer,
                                "StatusAckShort", durationMs: latency, endpoint: result.RemoteEndPoint.ToString());
                            continue;
                        }

                        _trace?.Record(TraceDirection.Receive, TraceProtocol.UDP, result.Buffer,
                            "StatusResponse", durationMs: latency, endpoint: result.RemoteEndPoint.ToString());

                        return UdpResponse.CreateSuccess(result.Buffer, latency, result.RemoteEndPoint.ToString());
                    }
                    catch (OperationCanceledException)
                    {
                        // Janela expirou — tenta próxima tentativa
                        break;
                    }
                    catch (SocketException ex)
                    {
                        ultimoErro = $"Erro de socket: {ex.Message}";
                        break;
                    }
                }

                Console.WriteLine($"[SecDeviceClient] Tentativa {tentativa + 1}/{tentativas} falhou: {ultimoErro}");
            }

            var detalhe = ultimosDados != null
                ? $" Último pacote: {SecStatusParser.FormatHex(ultimosDados)}"
                : string.Empty;

            return UdpResponse.CreateFailure(
                $"Não foi possível obter status após {tentativas} tentativa(s).{detalhe}");
        }

        // -----------------------------------------------------------------------
        // Monitoramento UDP (fire-and-forget)
        // Referência Python: placa.iniciar_monitoramento() → send_udp([0x55,0xAA,0x02,0x00])
        // -----------------------------------------------------------------------

        /// <summary>
        /// Envia comando de início de monitoramento UDP (fire-and-forget).
        /// Após envio, a placa começa a enviar pacotes de status periodicamente.
        /// </summary>
        public async Task InitMonitoringAsync(CancellationToken cancellationToken = default)
        {
            var payload = new byte[] { PROTO_H1, PROTO_H2, FUNC_MONITOR, 0x00 };
            await SendUdpCommandAsync(payload, cancellationToken, operation: "InitMonitoring");
        }

        // -----------------------------------------------------------------------
        // Comandos IO (relay, LED) — TODOS via UDP fire-and-forget
        // Referência Python: placa.comando_io(b0, b1, b2, b3, tempo_rele1, tempo_rele2)
        // -----------------------------------------------------------------------

        /// <summary>
        /// Envia um comando IO genérico via UDP.
        /// Equivalente ao Python comando_io(b0, b1, b2, b3, tempo_rele1, tempo_rele2).
        ///
        /// Python: payload = [0x55,0xAA,0x03,0x06, b0,b1,b2,b3, tempo_rele1,tempo_rele2]
        /// </summary>
        public async Task SendIoCommandAsync(
            byte b0 = 0, byte b1 = 0, byte b2 = 0, byte b3 = 0,
            byte tempoRele1 = 0, byte tempoRele2 = 0,
            CancellationToken cancellationToken = default,
            string operation = "IoCommand")
        {
            // SEC-PROTO: Python — bytes([0x55,0xAA,0x03,0x06, b0,b1,b2,b3,t1,t2])
            var payload = BuildIoCommandPayload(b0, b1, b2, b3, tempoRele1, tempoRele2);
            await SendUdpCommandAsync(payload, cancellationToken, operation: operation);
        }

        // -----------------------------------------------------------------------
        // Keep-alive via UDP
        // Referência Python: placa.comando_io(b0=0,b1=0,b2=0,b3=0)
        // -----------------------------------------------------------------------

        /// <summary>
        /// Envia keep-alive via UDP para manter a placa ativa.
        /// Python usa um comando IO com todos os bytes em zero.
        /// </summary>
        public async Task<bool> SendKeepAliveAsync(CancellationToken cancellationToken = default)
        {
            if (_disposed) return false;

            try
            {
                await SendIoCommandAsync(cancellationToken: cancellationToken);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SecDeviceClient] Erro keep-alive: {ex.Message}");
                return false;
            }
        }

        // -----------------------------------------------------------------------
        // Display via UDP
        // Referência Python: placa.preparar_display() + placa.enviar_display(l1, l2)
        // -----------------------------------------------------------------------

        /// <summary>
        /// Prepara o display para receber dados.
        /// Python: send_udp([0x55, 0xAA, 0x04, 0x01, 0x01])
        /// </summary>
        public async Task PrepareDisplayAsync(CancellationToken cancellationToken = default)
        {
            // SEC-PROTO: Python usa bytes([0x55, 0xAA, 0x04, 0x01, 0x01])
            var payload = new byte[] { PROTO_H1, PROTO_H2, FUNC_PREP_DISP, 0x01, 0x01 };
            await SendUdpCommandAsync(payload, cancellationToken, operation: "PrepareDisplay");
        }

        /// <summary>
        /// Envia texto para exibição no display (2 linhas de 16 caracteres cada).
        /// Envia automaticamente o prepare antes do texto.
        ///
        /// Python: preparar_display() + enviar_display(linha1, linha2)
        /// Frame: [0x55,0xAA,0x05,0x20] + 32 bytes ASCII (linha1 ljust(16) + linha2 ljust(16))
        /// </summary>
        public async Task SendDisplayAsync(string line1, string line2, CancellationToken cancellationToken = default)
        {
            await PrepareDisplayAsync(cancellationToken);

            var payload = BuildDisplayPayload(line1, line2);
            await SendUdpCommandAsync(payload, cancellationToken, operation: "SendDisplay");
        }

        // -----------------------------------------------------------------------
        // Forçar desconexão TCP (UDP command)
        // Referência Python: placa.forcar_desconexao_tcp1/2()
        // -----------------------------------------------------------------------

        /// <summary>
        /// Força desconexão do TCP1 via UDP.
        /// Python: send_udp([0x55, 0xAA, 0x01, 0x01, 0x01])
        /// </summary>
        public async Task ForceDisconnectTcp1Async(CancellationToken cancellationToken = default)
        {
            // SEC-PROTO: Python usa bytes([0x55, 0xAA, 0x01, 0x01, 0x01])
            var payload = new byte[] { PROTO_H1, PROTO_H2, FUNC_DISCONNECT, 0x01, 0x01 };
            await SendUdpCommandAsync(payload, cancellationToken, operation: "ForceDisconnectTCP1");
        }

        /// <summary>
        /// Força desconexão do TCP2 via UDP.
        /// Python: send_udp([0x55, 0xAA, 0x01, 0x01, 0x02])
        /// </summary>
        public async Task ForceDisconnectTcp2Async(CancellationToken cancellationToken = default)
        {
            // SEC-PROTO: Python usa bytes([0x55, 0xAA, 0x01, 0x01, 0x02])
            var payload = new byte[] { PROTO_H1, PROTO_H2, FUNC_DISCONNECT, 0x01, 0x02 };
            await SendUdpCommandAsync(payload, cancellationToken, operation: "ForceDisconnectTCP2");
        }

        // -----------------------------------------------------------------------
        // TCP1 — Canal de Comandos / Monitoramento
        // Referência Python: placa.conectar_tcp1() / placa.enviar_tcp1() / placa.fechar_tcp1()
        // -----------------------------------------------------------------------

        /// <summary>
        /// Abre conexão TCP1. Encerra conexão anterior antes de reconectar.
        /// </summary>
        public async Task ConnectTcp1Async(CancellationToken cancellationToken = default)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SecDeviceClient));

            await DisconnectTcp1Async();

            var newClient = new TcpClient();
            newClient.ReceiveTimeout = _tcpTimeoutMs;
            newClient.SendTimeout = _tcpTimeoutMs;

            try
            {
                await newClient
                    .ConnectAsync(_ipAddress, _tcp1Port, cancellationToken)
                    .AsTask()
                    .WaitAsync(TimeSpan.FromMilliseconds(_tcpTimeoutMs), cancellationToken);

                _tcp1Client = newClient;
                _tcp1Stream = _tcp1Client.GetStream();
                _tcp1Connected = true;

                Console.WriteLine($"[SecDeviceClient] TCP1 conectado em {_ipAddress}:{_tcp1Port}");
                _trace?.Record(TraceDirection.Internal, TraceProtocol.TCP1, null, "Tcp1Connect",
                    endpoint: $"{_ipAddress}:{_tcp1Port}");
            }
            catch
            {
                newClient.Dispose();
                _tcp1Connected = false;
                throw;
            }
        }

        /// <summary>
        /// Envia bytes ASCII pelo TCP1 (fire-and-forget, sem espera de resposta).
        /// Equivalente ao Python enviar_tcp1(texto).
        /// </summary>
        public async Task SendTcp1Async(byte[] payload, CancellationToken cancellationToken = default)
        {
            if (!IsTcp1Connected)
                throw new InvalidOperationException("TCP1 não conectado.");

            try
            {
                var start = DateTime.UtcNow;
                await _tcp1Stream!.WriteAsync(payload, 0, payload.Length, cancellationToken)
                    .WaitAsync(TimeSpan.FromMilliseconds(_tcpTimeoutMs), cancellationToken);
                _trace?.Record(TraceDirection.Send, TraceProtocol.TCP1, payload, "Tcp1Send",
                    durationMs: (DateTime.UtcNow - start).TotalMilliseconds,
                    endpoint: $"{_ipAddress}:{_tcp1Port}");
            }
            catch (Exception ex)
            {
                _trace?.Record(TraceDirection.Send, TraceProtocol.TCP1, payload, "Tcp1Send",
                    success: false, errorMessage: ex.Message, endpoint: $"{_ipAddress}:{_tcp1Port}");
                await InvalidateTcp1Async();
                throw;
            }
        }

        /// <summary>
        /// Recebe bytes do TCP1 (single read, como Python receber_tcp1).
        /// </summary>
        public async Task<byte[]> ReceiveTcp1Async(CancellationToken cancellationToken = default)
        {
            if (!IsTcp1Connected)
                throw new InvalidOperationException("TCP1 não conectado.");

            var buffer = new byte[4096];
            var start = DateTime.UtcNow;
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(_tcpTimeoutMs);

                var bytesRead = await _tcp1Stream!.ReadAsync(buffer, 0, buffer.Length, cts.Token);
                if (bytesRead == 0)
                    throw new IOException("TCP1 encerrado pelo peer.");

                var data = buffer.Take(bytesRead).ToArray();
                _trace?.Record(TraceDirection.Receive, TraceProtocol.TCP1, data, "Tcp1Recv",
                    durationMs: (DateTime.UtcNow - start).TotalMilliseconds,
                    endpoint: $"{_ipAddress}:{_tcp1Port}");
                return data;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return Array.Empty<byte>(); // Timeout = sem dados disponíveis
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _trace?.Record(TraceDirection.Receive, TraceProtocol.TCP1, null, "Tcp1Recv",
                    success: false, errorMessage: ex.Message, endpoint: $"{_ipAddress}:{_tcp1Port}");
                await InvalidateTcp1Async();
                throw;
            }
        }

        /// <summary>
        /// Polling de leitura TCP1 com timeout curto (não invalida a conexão no timeout).
        /// Usado pela TurnstileServerSession para poll não-blocante de ~200ms.
        /// Retorna array vazio em timeout — a sessão mantém o controle do ciclo de vida.
        /// </summary>
        public async Task<byte[]> ReceiveTcp1PollAsync(int pollMs, CancellationToken cancellationToken = default)
        {
            if (!IsTcp1Connected)
                return Array.Empty<byte>();

            var buffer = new byte[4096];
            var start = DateTime.UtcNow;
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(pollMs);

                var bytesRead = await _tcp1Stream!.ReadAsync(buffer, 0, buffer.Length, cts.Token);
                if (bytesRead == 0)
                {
                    // Peer fechou conexão — sinaliza para a sessão
                    _tcp1Connected = false;
                    return Array.Empty<byte>();
                }

                var data = buffer.Take(bytesRead).ToArray();
                _trace?.Record(TraceDirection.Receive, TraceProtocol.TCP1, data, "Tcp1Poll",
                    durationMs: (DateTime.UtcNow - start).TotalMilliseconds,
                    endpoint: $"{_ipAddress}:{_tcp1Port}",
                    force: true);
                return data;
            }
            catch (OperationCanceledException)
            {
                // Timeout do poll ou cancelamento externo — não invalida a conexão
                return Array.Empty<byte>();
            }
            catch (Exception ex)
            {
                // Erro real de socket — marca desconectado para que a sessão possa detectar
                _tcp1Connected = false;
                _trace?.Record(TraceDirection.Receive, TraceProtocol.TCP1, null, "Tcp1Poll",
                    success: false, errorMessage: ex.Message,
                    endpoint: $"{_ipAddress}:{_tcp1Port}",
                    force: true);
                return Array.Empty<byte>();
            }
        }

        /// <summary>
        /// Polling de leitura TCP2 com timeout curto (não invalida a conexão no timeout).
        /// Usado pela TurnstileServerSession para poll não-blocante de ~200ms.
        /// </summary>
        public async Task<byte[]> ReceiveTcp2PollAsync(int pollMs, CancellationToken cancellationToken = default)
        {
            if (!IsTcp2Connected)
                return Array.Empty<byte>();

            var buffer = new byte[4096];
            var start = DateTime.UtcNow;
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(pollMs);

                var bytesRead = await _tcp2Stream!.ReadAsync(buffer, 0, buffer.Length, cts.Token);
                if (bytesRead == 0)
                {
                    _tcp2Connected = false;
                    return Array.Empty<byte>();
                }

                var data = buffer.Take(bytesRead).ToArray();
                _trace?.Record(TraceDirection.Receive, TraceProtocol.TCP2, data, "Tcp2Poll",
                    durationMs: (DateTime.UtcNow - start).TotalMilliseconds,
                    endpoint: $"{_ipAddress}:{_tcp2Port}",
                    force: true);
                return data;
            }
            catch (OperationCanceledException)
            {
                return Array.Empty<byte>();
            }
            catch (Exception ex)
            {
                _tcp2Connected = false;
                _trace?.Record(TraceDirection.Receive, TraceProtocol.TCP2, null, "Tcp2Poll",
                    success: false, errorMessage: ex.Message,
                    endpoint: $"{_ipAddress}:{_tcp2Port}",
                    force: true);
                return Array.Empty<byte>();
            }
        }

        /// <summary>
        /// Encerra a conexão TCP1 de forma limpa.
        /// </summary>
        public async Task DisconnectTcp1Async()
        {
            _tcp1Connected = false;

            if (_tcp1Stream != null)
            {
                try { await _tcp1Stream.DisposeAsync(); } catch { }
                _tcp1Stream = null;
            }

            if (_tcp1Client != null)
            {
                try { _tcp1Client.Close(); _tcp1Client.Dispose(); } catch { }
                _tcp1Client = null;
            }
        }

        // -----------------------------------------------------------------------
        // TCP2 — Canal de Monitoramento de Eventos
        // -----------------------------------------------------------------------

        /// <summary>
        /// Abre conexão TCP2.
        /// </summary>
        public async Task ConnectTcp2Async(CancellationToken cancellationToken = default)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SecDeviceClient));

            await DisconnectTcp2Async();

            var newClient = new TcpClient();
            newClient.ReceiveTimeout = _tcpTimeoutMs;
            newClient.SendTimeout = _tcpTimeoutMs;

            try
            {
                await newClient
                    .ConnectAsync(_ipAddress, _tcp2Port, cancellationToken)
                    .AsTask()
                    .WaitAsync(TimeSpan.FromMilliseconds(_tcpTimeoutMs), cancellationToken);

                _tcp2Client = newClient;
                _tcp2Stream = _tcp2Client.GetStream();
                _tcp2Connected = true;

                Console.WriteLine($"[SecDeviceClient] TCP2 conectado em {_ipAddress}:{_tcp2Port}");
                _trace?.Record(TraceDirection.Internal, TraceProtocol.TCP2, null, "Tcp2Connect",
                    endpoint: $"{_ipAddress}:{_tcp2Port}");
            }
            catch
            {
                newClient.Dispose();
                _tcp2Connected = false;
                throw;
            }
        }

        /// <summary>
        /// Recebe bytes do TCP2 (single read, como Python receber_tcp2).
        /// </summary>
        public async Task<byte[]> ReceiveTcp2Async(CancellationToken cancellationToken = default)
        {
            if (!IsTcp2Connected)
                throw new InvalidOperationException("TCP2 não conectado.");

            var buffer = new byte[4096];
            var start = DateTime.UtcNow;
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(_tcpTimeoutMs);

                var bytesRead = await _tcp2Stream!.ReadAsync(buffer, 0, buffer.Length, cts.Token);
                if (bytesRead == 0)
                    throw new IOException("TCP2 encerrado pelo peer.");

                var data = buffer.Take(bytesRead).ToArray();
                _trace?.Record(TraceDirection.Receive, TraceProtocol.TCP2, data, "Tcp2Recv",
                    durationMs: (DateTime.UtcNow - start).TotalMilliseconds,
                    endpoint: $"{_ipAddress}:{_tcp2Port}");
                return data;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return Array.Empty<byte>();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _trace?.Record(TraceDirection.Receive, TraceProtocol.TCP2, null, "Tcp2Recv",
                    success: false, errorMessage: ex.Message, endpoint: $"{_ipAddress}:{_tcp2Port}");
                await InvalidateTcp2Async();
                throw;
            }
        }

        /// <summary>
        /// Encerra a conexão TCP2 de forma limpa.
        /// </summary>
        public async Task DisconnectTcp2Async()
        {
            _tcp2Connected = false;

            if (_tcp2Stream != null)
            {
                try { await _tcp2Stream.DisposeAsync(); } catch { }
                _tcp2Stream = null;
            }

            if (_tcp2Client != null)
            {
                try { _tcp2Client.Close(); _tcp2Client.Dispose(); } catch { }
                _tcp2Client = null;
            }
        }

        // -----------------------------------------------------------------------
        // Builders de payload — APENAS UDP 55 AA
        // -----------------------------------------------------------------------

        /// <summary>
        /// Monta payload de comando IO.
        /// Python: bytes([0x55,0xAA,0x03,0x06, b0,b1,b2,b3, tempo_rele1, tempo_rele2])
        /// </summary>
        public static byte[] BuildIoCommandPayload(
            byte b0 = 0, byte b1 = 0, byte b2 = 0, byte b3 = 0,
            byte tempoRele1 = 0, byte tempoRele2 = 0)
        {
            // SEC-PROTO: estrutura confirmada pelo Python
            return new byte[]
            {
                PROTO_H1, PROTO_H2, FUNC_IO, 0x06,
                b0, b1, b2, b3,
                tempoRele1, tempoRele2
            };
        }

        /// <summary>
        /// Monta payload para envio de display (2 linhas de 16 chars, 32 bytes total).
        /// Python: [0x55,0xAA,0x05,0x20] + (linha1[:16].ljust(16) + linha2[:16].ljust(16)).encode("ascii")
        /// </summary>
        public static byte[] BuildDisplayPayload(string line1, string line2)
        {
            // SEC-PROTO: Python usa 2 linhas de 16 chars, padding com espaços
            var safeL1 = (line1 ?? string.Empty).Length > 16
                ? (line1!)[..16]
                : (line1 ?? string.Empty).PadRight(16);
            var safeL2 = (line2 ?? string.Empty).Length > 16
                ? (line2!)[..16]
                : (line2 ?? string.Empty).PadRight(16);

            var textBytes = Encoding.ASCII.GetBytes(safeL1 + safeL2); // 32 bytes

            var result = new byte[4 + textBytes.Length];
            result[0] = PROTO_H1;
            result[1] = PROTO_H2;
            result[2] = FUNC_DISPLAY;
            result[3] = 0x20; // 32 bytes de dados
            Array.Copy(textBytes, 0, result, 4, textBytes.Length);
            return result;
        }

        // -----------------------------------------------------------------------
        // Helpers internos
        // -----------------------------------------------------------------------

        private static IPEndPoint ParseEndpoint(string ip, int port)
        {
            return new IPEndPoint(IPAddress.Parse(ip), port);
        }

        private async Task InvalidateTcp1Async()
        {
            _tcp1Connected = false;
            if (_tcp1Stream != null) { try { await _tcp1Stream.DisposeAsync(); } catch { } _tcp1Stream = null; }
            if (_tcp1Client != null) { try { _tcp1Client.Dispose(); } catch { } _tcp1Client = null; }
        }

        private async Task InvalidateTcp2Async()
        {
            _tcp2Connected = false;
            if (_tcp2Stream != null) { try { await _tcp2Stream.DisposeAsync(); } catch { } _tcp2Stream = null; }
            if (_tcp2Client != null) { try { _tcp2Client.Dispose(); } catch { } _tcp2Client = null; }
        }

        // -----------------------------------------------------------------------
        // IDisposable
        // -----------------------------------------------------------------------

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _tcp1Connected = false;
            _tcp2Connected = false;

            if (_tcp1Stream != null) { try { _tcp1Stream.Dispose(); } catch { } _tcp1Stream = null; }
            if (_tcp1Client != null) { try { _tcp1Client.Dispose(); } catch { } _tcp1Client = null; }
            if (_tcp2Stream != null) { try { _tcp2Stream.Dispose(); } catch { } _tcp2Stream = null; }
            if (_tcp2Client != null) { try { _tcp2Client.Dispose(); } catch { } _tcp2Client = null; }
        }
    }
}
