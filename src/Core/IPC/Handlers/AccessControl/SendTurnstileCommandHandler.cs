using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Models.AccessControl;
using comandasXml.Models.AccessControl.Enums;
using comandasXml.Services.AccessControl;

namespace comandasXml.IPC.Handlers.AccessControl
{
    /// <summary>
    /// Handler IPC: envia comandos para a controladora SEC (relé, LED, display).
    /// Ação: "ac-send-command"
    ///
    /// Payload esperado:
    /// {
    ///   "ipAddress": "192.168.1.100",
    ///   "udpPort": 4370,
    ///   "tcp1Port": 4000,
    ///   "tcp2Port": 4001,
    ///   "deviceAddress": 1,
    ///   "commandType": "relay" | "led" | "display",
    ///   "target": 1,           // relayNumber ou ledNumber
    ///   "action": "on" | "off" | "timed",
    ///   "durationMs": 500,     // apenas para ação "timed" em relé
    ///   "text": "Bem-vindo"    // apenas para commandType "display"
    /// }
    /// </summary>
    public class SendTurnstileCommandHandler : IIPCHandler
    {
        private readonly TurnstileService _turnstileService;

        public string ActionName => "ac-send-command";

        public SendTurnstileCommandHandler(TurnstileService turnstileService)
        {
            _turnstileService = turnstileService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[SendTurnstileCommandHandler] Recebendo comando...");

                var data = (JsonElement)message.Data!;
                var config = ParseConfig(data);
                var commandType = data.GetProperty("commandType").GetString()?.ToLowerInvariant() ?? string.Empty;

                Models.AccessControl.TurnstileCommandResult result = commandType switch
                {
                    "relay" => await HandleRelayAsync(config, data),
                    "led" => await HandleLedAsync(config, data),
                    "display" => await HandleDisplayAsync(config, data),
                    _ => throw new ArgumentException($"Tipo de comando desconhecido: '{commandType}'. Use: relay, led, display")
                };

                Console.WriteLine($"[SendTurnstileCommandHandler] Resultado: {result.Message}");

                return IPCResponse.CreateSuccess(new
                {
                    success = result.Success,
                    commandType = result.CommandType.ToString(),
                    commandDescription = result.CommandDescription,
                    ackReceived = result.AckReceived,
                    ackHex = result.AckBytes.Length > 0
                        ? BitConverter.ToString(result.AckBytes).Replace("-", " ")
                        : null,
                    latencyMs = result.LatencyMs,
                    message = result.Message,
                    errorDetails = result.ErrorDetails,
                    executedAt = result.ExecutedAt
                }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SendTurnstileCommandHandler] ✗ Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }

        private async Task<Models.AccessControl.TurnstileCommandResult> HandleRelayAsync(
            TurnstileConfig config, JsonElement data)
        {
            var target = data.TryGetProperty("target", out var t) ? t.GetInt32() : 1;
            var action = data.TryGetProperty("action", out var a) ? a.GetString() : "on";

            return action?.ToLowerInvariant() switch
            {
                "on" => await _turnstileService.TurnOnRelayAsync(config, target),
                "off" => await _turnstileService.TurnOffRelayAsync(config, target),
                "timed" => await _turnstileService.TimedRelayAsync(
                    config, target,
                    data.TryGetProperty("durationMs", out var d) ? d.GetInt32() : 500),
                _ => throw new ArgumentException($"Ação de relé inválida: '{action}'. Use: on, off, timed")
            };
        }

        private async Task<Models.AccessControl.TurnstileCommandResult> HandleLedAsync(
            TurnstileConfig config, JsonElement data)
        {
            var target = data.TryGetProperty("target", out var t) ? t.GetInt32() : 2;
            var action = data.TryGetProperty("action", out var a) ? a.GetString() : "on";

            return action?.ToLowerInvariant() switch
            {
                "on" => await _turnstileService.TurnOnLedAsync(config, target),
                "off" => await _turnstileService.TurnOffLedAsync(config, target),
                _ => throw new ArgumentException($"Ação de LED inválida: '{action}'. Use: on, off")
            };
        }

        private async Task<Models.AccessControl.TurnstileCommandResult> HandleDisplayAsync(
            TurnstileConfig config, JsonElement data)
        {
            var text = data.TryGetProperty("text", out var t) ? t.GetString() ?? string.Empty : string.Empty;
            return await _turnstileService.SendDisplayAsync(config, text);
        }

        // FIX C8: usar TryGetProperty para evitar KeyNotFoundException
        private static TurnstileConfig ParseConfig(JsonElement data) => new()
        {
            IpAddress = data.TryGetProperty("ipAddress", out var ip) ? ip.GetString() ?? string.Empty : string.Empty,
            UdpPort = data.TryGetProperty("udpPort", out var udp) ? udp.GetInt32() : 4370,
            Tcp1Port = data.TryGetProperty("tcp1Port", out var tcp1) ? tcp1.GetInt32() : 4000,
            Tcp2Port = data.TryGetProperty("tcp2Port", out var tcp2) ? tcp2.GetInt32() : 4001,
            DeviceAddress = data.TryGetProperty("deviceAddress", out var addr) ? (byte)addr.GetInt32() : (byte)0x01,
            TcpTimeoutMs = data.TryGetProperty("tcpTimeoutMs", out var t) ? t.GetInt32() : 5000
        };
    }
}
