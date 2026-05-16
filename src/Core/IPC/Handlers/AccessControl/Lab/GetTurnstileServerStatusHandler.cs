using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services.AccessControl.Lab;

namespace comandasXml.IPC.Handlers.AccessControl.Lab
{
    /// <summary>
    /// Handler IPC: retorna o status atual da sessão de uma controladora.
    /// Ação: "ac-server-status"
    ///
    /// Payload: { controllerId: string }
    /// Resposta: { running, connectedAt?, keepAliveCount, eventCount, ipAddress?, udpPort, tcp1Port, tcp2Port }
    /// </summary>
    public class GetTurnstileServerStatusHandler : IIPCHandler
    {
        private readonly TurnstileSessionManager _manager;

        public string ActionName => "ac-server-status";

        public GetTurnstileServerStatusHandler(TurnstileSessionManager manager)
        {
            _manager = manager;
        }

        public Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            string? controllerId = null;

            if (message.Data is JsonElement el && el.ValueKind == JsonValueKind.Object)
                if (el.TryGetProperty("controllerId", out var cid) && cid.ValueKind == JsonValueKind.String)
                    controllerId = cid.GetString();

            if (string.IsNullOrWhiteSpace(controllerId))
                return Task.FromResult(IPCResponse.CreateError("controllerId é obrigatório.", message.RequestId));

            var status = _manager.GetStatus(controllerId);

            return Task.FromResult(IPCResponse.CreateSuccess(new
            {
                running        = status.Running,
                connectedAt    = status.ConnectedAt,
                keepAliveCount = status.KeepAliveCount,
                eventCount     = status.EventCount,
                ipAddress      = status.IpAddress,
                udpPort        = status.UdpPort,
                tcp1Port       = status.Tcp1Port,
                tcp2Port       = status.Tcp2Port,
                lastError      = status.LastError,
            }, message.RequestId));
        }
    }
}
