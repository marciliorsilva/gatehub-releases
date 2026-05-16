using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Models.AccessControl;
using comandasXml.Services.AccessControl;

namespace comandasXml.IPC.Handlers.AccessControl
{
    /// <summary>
    /// Handler IPC: lê o status atual da controladora SEC via UDP.
    /// Ação: "ac-get-status"
    ///
    /// Payload esperado:
    /// {
    ///   "ipAddress": "192.168.1.100",
    ///   "udpPort": 4370,
    ///   "deviceAddress": 1   // opcional
    /// }
    /// </summary>
    public class GetTurnstileStatusHandler : IIPCHandler
    {
        private readonly TurnstileService _turnstileService;

        public string ActionName => "ac-get-status";

        public GetTurnstileStatusHandler(TurnstileService turnstileService)
        {
            _turnstileService = turnstileService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[GetTurnstileStatusHandler] Lendo status da controladora...");

                var config = ParseConfig(message);
                var status = await _turnstileService.GetStatusAsync(config);

                Console.WriteLine($"[GetTurnstileStatusHandler] Status: {status.ToSummary()}");

                return IPCResponse.CreateSuccess(new
                {
                    isValid = status.IsValid,
                    readAt = status.ReadAt,
                    funcao = status.Funcao,
                    relay1Active = status.Relay1Active,
                    relay2Active = status.Relay2Active,
                    led1On = status.Led1On,
                    led2On = status.Led2On,
                    led3On = status.Led3On,
                    button1Pressed = status.Button1Pressed,
                    button2Pressed = status.Button2Pressed,
                    tcp1Connected = status.Tcp1Connected,
                    tcp2Connected = status.Tcp2Connected,
                    // funcao 0x02 — monitor
                    ser1Ativo = status.Ser1Ativo,
                    ser2Ativo = status.Ser2Ativo,
                    rb0Ativo = status.Rb0Ativo,
                    rb1Ativo = status.Rb1Ativo,
                    rb2Ativo = status.Rb2Ativo,
                    rb3Ativo = status.Rb3Ativo,
                    rg6Ativo = status.Rg6Ativo,
                    tempoRele1 = status.TempoRele1,
                    tempoRele2 = status.TempoRele2,
                    // funcao 0x03 — IO
                    h2Ativo = status.H2Ativo,
                    h3Ativo = status.H3Ativo,
                    e0Ativo = status.E0Ativo,
                    e1Ativo = status.E1Ativo,
                    g4Ativo = status.G4Ativo,
                    g5Ativo = status.G5Ativo,
                    firmwareVersion = status.FirmwareVersion,
                    temperatureCelsius = status.TemperatureCelsius,
                    errorMessage = status.ErrorMessage,
                    rawHex = status.RawBytes.Length > 0
                        ? BitConverter.ToString(status.RawBytes).Replace("-", " ")
                        : null,
                    summary = status.ToSummary()
                }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetTurnstileStatusHandler] ✗ Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }

        private static TurnstileConfig ParseConfig(IPCMessage message)
        {
            var data = (JsonElement)message.Data!;

            // FIX C8: usar TryGetProperty para evitar KeyNotFoundException
            return new TurnstileConfig
            {
                IpAddress = data.TryGetProperty("ipAddress", out var ip) ? ip.GetString() ?? string.Empty : string.Empty,
                UdpPort = data.TryGetProperty("udpPort", out var udp) ? udp.GetInt32() : 2000,
                Tcp1Port = data.TryGetProperty("tcp1Port", out var tcp1) ? tcp1.GetInt32() : 2000,
                Tcp2Port = data.TryGetProperty("tcp2Port", out var tcp2) ? tcp2.GetInt32() : 2001,
                DeviceAddress = data.TryGetProperty("deviceAddress", out var addr) ? (byte)addr.GetInt32() : (byte)0x01,
                UdpTimeoutMs = data.TryGetProperty("udpTimeoutMs", out var t) ? t.GetInt32() : 3000
            };
        }
    }
}
