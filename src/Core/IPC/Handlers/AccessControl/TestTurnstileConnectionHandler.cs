using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Models.AccessControl;
using comandasXml.Services.AccessControl;

namespace comandasXml.IPC.Handlers.AccessControl
{
    /// <summary>
    /// Handler IPC: testa conexão UDP com uma controladora SEC.
    /// Ação: "ac-test-connection"
    ///
    /// Payload esperado:
    /// {
    ///   "ipAddress": "192.168.1.100",
    ///   "udpPort": 4370,
    ///   "tcp1Port": 4000,
    ///   "tcp2Port": 4001,
    ///   "deviceAddress": 1   // opcional, padrão 1
    /// }
    /// </summary>
    public class TestTurnstileConnectionHandler : IIPCHandler
    {
        private readonly TurnstileService _turnstileService;

        public string ActionName => "ac-test-connection";

        public TestTurnstileConnectionHandler(TurnstileService turnstileService)
        {
            _turnstileService = turnstileService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[TestTurnstileConnectionHandler] Iniciando teste de conexão...");

                var config = ParseConfig(message);

                var result = await _turnstileService.TestConnectionAsync(config);

                Console.WriteLine($"[TestTurnstileConnectionHandler] Resultado: {result.Message}");

                return IPCResponse.CreateSuccess(new
                {
                    success = result.Success,
                    state = result.State.ToString(),
                    udpReachable = result.UdpReachable,
                    tcp1Reachable = result.Tcp1Reachable,
                    tcp2Reachable = result.Tcp2Reachable,
                    udpLatencyMs = result.UdpLatencyMs,
                    message = result.Message,
                    errorDetails = result.ErrorDetails,
                    statusSnapshot = result.StatusSnapshot != null ? new
                    {
                        isValid = result.StatusSnapshot.IsValid,
                        relay1Active = result.StatusSnapshot.Relay1Active,
                        relay2Active = result.StatusSnapshot.Relay2Active,
                        led1On = result.StatusSnapshot.Led1On,
                        led2On = result.StatusSnapshot.Led2On,
                        led3On = result.StatusSnapshot.Led3On,
                        tcp1Connected = result.StatusSnapshot.Tcp1Connected,
                        tcp2Connected = result.StatusSnapshot.Tcp2Connected,
                        firmwareVersion = result.StatusSnapshot.FirmwareVersion,
                        rawHex = result.StatusSnapshot.RawBytes.Length > 0
                            ? BitConverter.ToString(result.StatusSnapshot.RawBytes).Replace("-", " ")
                            : null
                    } : null,
                    testedAt = result.TestedAt
                }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TestTurnstileConnectionHandler] ✗ Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }

        private static TurnstileConfig ParseConfig(IPCMessage message)
        {
            var data = (JsonElement)message.Data!;

            // FIX C8: GetProperty lança KeyNotFoundException se "ipAddress" ausente no payload.
            // TryGetProperty retorna string vazia — IsValid() rejeitará depois com mensagem clara.
            return new TurnstileConfig
            {
                IpAddress = data.TryGetProperty("ipAddress", out var ip) ? ip.GetString() ?? string.Empty : string.Empty,
                UdpPort = data.TryGetProperty("udpPort", out var udp) ? udp.GetInt32() : 4370,
                Tcp1Port = data.TryGetProperty("tcp1Port", out var tcp1) ? tcp1.GetInt32() : 4000,
                Tcp2Port = data.TryGetProperty("tcp2Port", out var tcp2) ? tcp2.GetInt32() : 4001,
                DeviceAddress = data.TryGetProperty("deviceAddress", out var addr) ? (byte)addr.GetInt32() : (byte)0x01,
                UdpTimeoutMs = data.TryGetProperty("udpTimeoutMs", out var udpTo) ? udpTo.GetInt32() : 3000,
                TcpTimeoutMs = data.TryGetProperty("tcpTimeoutMs", out var tcpTo) ? tcpTo.GetInt32() : 5000
            };
        }
    }
}
