using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services.AccessControl.Lab;

namespace comandasXml.IPC.Handlers.AccessControl.Lab
{
    /// <summary>
    /// Handler IPC: para a sessão de servidor de uma controladora.
    /// Ação: "ac-server-stop"
    ///
    /// Payload: { controllerId: string }
    /// Resposta: ServerSessionStatus
    /// </summary>
    public class StopTurnstileServerHandler : IIPCHandler
    {
        private readonly TurnstileSessionManager _manager;

        public string ActionName => "ac-server-stop";

        public StopTurnstileServerHandler(TurnstileSessionManager manager)
        {
            _manager = manager;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                string? controllerId = null;

                if (message.Data is JsonElement el && el.ValueKind == JsonValueKind.Object)
                    if (el.TryGetProperty("controllerId", out var cid) && cid.ValueKind == JsonValueKind.String)
                        controllerId = cid.GetString();

                if (string.IsNullOrWhiteSpace(controllerId))
                    return IPCResponse.CreateError("controllerId é obrigatório.", message.RequestId);

                await _manager.StopAsync(controllerId);

                var status = _manager.GetStatus(controllerId);
                return IPCResponse.CreateSuccess(new
                {
                    running        = status.Running,
                    connectedAt    = status.ConnectedAt,
                    keepAliveCount = status.KeepAliveCount,
                    eventCount     = status.EventCount,
                }, message.RequestId);
            }
            catch (Exception ex)
            {
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }
}
