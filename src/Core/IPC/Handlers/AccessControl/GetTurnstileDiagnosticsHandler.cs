using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Models.AccessControl;
using comandasXml.Services.AccessControl;

namespace comandasXml.IPC.Handlers.AccessControl
{
    /// <summary>
    /// Handler IPC: executa diagnóstico completo de uma controladora.
    /// Ação: "ac-run-diagnostics"
    ///
    /// Payload esperado:
    /// {
    ///   "ipAddress": "192.168.1.100",
    ///   "udpPort": 4370,
    ///   "tcp1Port": 4000,
    ///   "tcp2Port": 4001,
    ///   "deviceAddress": 1
    /// }
    /// </summary>
    public class GetTurnstileDiagnosticsHandler : IIPCHandler
    {
        private readonly TurnstileDiagnosticsService _diagnosticsService;

        public string ActionName => "ac-run-diagnostics";

        public GetTurnstileDiagnosticsHandler(TurnstileDiagnosticsService diagnosticsService)
        {
            _diagnosticsService = diagnosticsService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[GetTurnstileDiagnosticsHandler] Executando diagnóstico...");

                var config = ParseConfig(message);
                var report = await _diagnosticsService.RunFullDiagnosticsAsync(config);

                Console.WriteLine($"[GetTurnstileDiagnosticsHandler] ✓ {report.GetSummary()}");

                return IPCResponse.CreateSuccess(new
                {
                    udpReachable = report.UdpReachable,
                    udpLatencyMs = report.UdpLatencyMs,
                    tcp1Reachable = report.Tcp1Reachable,
                    tcp2Reachable = report.Tcp2Reachable,
                    isFullyOperational = report.IsFullyOperational,
                    connectionTestMessage = report.ConnectionTestMessage,
                    durationMs = report.DurationMs,
                    startedAt = report.StartedAt,
                    finishedAt = report.FinishedAt,
                    summary = report.GetSummary(),
                    statusSnapshot = report.StatusSnapshot != null ? new
                    {
                        isValid = report.StatusSnapshot.IsValid,
                        funcao = report.StatusSnapshot.Funcao,
                        relay1Active = report.StatusSnapshot.Relay1Active,
                        relay2Active = report.StatusSnapshot.Relay2Active,
                        led1On = report.StatusSnapshot.Led1On,
                        led2On = report.StatusSnapshot.Led2On,
                        led3On = report.StatusSnapshot.Led3On,
                        button1Pressed = report.StatusSnapshot.Button1Pressed,
                        button2Pressed = report.StatusSnapshot.Button2Pressed,
                        tcp1Connected = report.StatusSnapshot.Tcp1Connected,
                        tcp2Connected = report.StatusSnapshot.Tcp2Connected,
                        // funcao 0x02 — monitor
                        ser1Ativo = report.StatusSnapshot.Ser1Ativo,
                        ser2Ativo = report.StatusSnapshot.Ser2Ativo,
                        rb0Ativo = report.StatusSnapshot.Rb0Ativo,
                        rb1Ativo = report.StatusSnapshot.Rb1Ativo,
                        rb2Ativo = report.StatusSnapshot.Rb2Ativo,
                        rb3Ativo = report.StatusSnapshot.Rb3Ativo,
                        rg6Ativo = report.StatusSnapshot.Rg6Ativo,
                        tempoRele1 = report.StatusSnapshot.TempoRele1,
                        tempoRele2 = report.StatusSnapshot.TempoRele2,
                        // funcao 0x03 — IO
                        h2Ativo = report.StatusSnapshot.H2Ativo,
                        h3Ativo = report.StatusSnapshot.H3Ativo,
                        e0Ativo = report.StatusSnapshot.E0Ativo,
                        e1Ativo = report.StatusSnapshot.E1Ativo,
                        g4Ativo = report.StatusSnapshot.G4Ativo,
                        g5Ativo = report.StatusSnapshot.G5Ativo,
                        firmwareVersion = report.StatusSnapshot.FirmwareVersion,
                        summary = report.StatusSnapshot.ToSummary()
                    } : null
                }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetTurnstileDiagnosticsHandler] ✗ Erro: {ex.Message}");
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
                UdpTimeoutMs = data.TryGetProperty("udpTimeoutMs", out var udpTo) ? udpTo.GetInt32() : 3000,
                TcpTimeoutMs = data.TryGetProperty("tcpTimeoutMs", out var tcpTo) ? tcpTo.GetInt32() : 5000
            };
        }
    }
}
