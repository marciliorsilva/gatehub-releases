using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services;
using comandasXml.Services.AccessControl.Lab;

namespace comandasXml.IPC.Handlers.AccessControl.Lab
{
    /// <summary>
    /// Handler IPC: inicia a sessão de servidor persistente para uma controladora.
    /// Ação: "ac-server-start"
    ///
    /// Payload: { controllerId: string, ipAddress: string, udpPort: number, tcp1Port: number, tcp2Port: number }
    /// Resposta: ServerSessionStatus
    /// </summary>
    public class StartTurnstileServerHandler : IIPCHandler
    {
        private readonly TurnstileSessionManager _manager;
        private readonly AppSettingsService      _appSettings;

        public string ActionName => "ac-server-start";

        public StartTurnstileServerHandler(TurnstileSessionManager manager, AppSettingsService appSettings)
        {
            _manager     = manager;
            _appSettings = appSettings;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                string? controllerId = null;
                string  ipAddress    = "192.168.25.180";
                int     udpPort      = 2000;
                int     tcp1Port     = 2000;
                int     tcp2Port     = 2001;

                if (message.Data is JsonElement el && el.ValueKind == JsonValueKind.Object)
                {
                    if (el.TryGetProperty("controllerId", out var cid) && cid.ValueKind == JsonValueKind.String)
                        controllerId = cid.GetString();
                    if (el.TryGetProperty("ipAddress",   out var ip)  && ip.ValueKind  == JsonValueKind.String)
                        ipAddress = ip.GetString()!;
                    if (el.TryGetProperty("udpPort",     out var udp) && udp.ValueKind == JsonValueKind.Number)
                        udpPort = udp.GetInt32();
                    if (el.TryGetProperty("tcp1Port",    out var t1)  && t1.ValueKind  == JsonValueKind.Number)
                        tcp1Port = t1.GetInt32();
                    if (el.TryGetProperty("tcp2Port",    out var t2)  && t2.ValueKind  == JsonValueKind.Number)
                        tcp2Port = t2.GetInt32();
                }

                if (string.IsNullOrWhiteSpace(controllerId))
                    return IPCResponse.CreateError("controllerId é obrigatório.", message.RequestId);

                string? xmlFolderPath = null;
                try
                {
                    bool monitoringEnabled = await _appSettings.GetEnableXmlFolderMonitoringAsync();
                    if (monitoringEnabled)
                    {
                        var (ok, path, _) = await _appSettings.GetXmlFolderPathAsync();
                        if (ok && !string.IsNullOrWhiteSpace(path))
                            xmlFolderPath = path;
                    }
                }
                catch { }

                await _manager.StartAsync(controllerId, ipAddress, udpPort, tcp1Port, tcp2Port, xmlFolderPath);

                var status = _manager.GetStatus(controllerId);
                return IPCResponse.CreateSuccess(new
                {
                    running        = status.Running,
                    connectedAt    = status.ConnectedAt,
                    keepAliveCount = status.KeepAliveCount,
                    eventCount     = status.EventCount,
                    ipAddress      = status.IpAddress,
                    udpPort        = status.UdpPort,
                    tcp1Port       = status.Tcp1Port,
                    tcp2Port       = status.Tcp2Port,
                }, message.RequestId);
            }
            catch (Exception ex)
            {
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }
}
