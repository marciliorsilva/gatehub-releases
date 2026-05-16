using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services.AccessControl.Lab;

namespace comandasXml.IPC.Handlers.AccessControl.Lab
{
    /// <summary>
    /// Handler IPC: limpa os eventos de XML da memória do monitor.
    /// Ação: "ac-xml-clear-events"
    ///
    /// Payload: { controllerId: string }
    /// Resposta: { cleared: true }
    /// </summary>
    public class ClearXmlServerEventsHandler : IIPCHandler
    {
        private readonly TurnstileSessionManager _manager;

        public string ActionName => "ac-xml-clear-events";

        public ClearXmlServerEventsHandler(TurnstileSessionManager manager)
        {
            _manager = manager;
        }

        public Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                string? controllerId = null;

                if (message.Data is JsonElement el && el.ValueKind == JsonValueKind.Object)
                    if (el.TryGetProperty("controllerId", out var cid) && cid.ValueKind == JsonValueKind.String)
                        controllerId = cid.GetString();

                if (string.IsNullOrWhiteSpace(controllerId))
                    return Task.FromResult(IPCResponse.CreateError("controllerId é obrigatório.", message.RequestId));

                _manager.ClearXmlMonitorEvents(controllerId);
                return Task.FromResult(IPCResponse.CreateSuccess(new { cleared = true }, message.RequestId));
            }
            catch (Exception ex)
            {
                return Task.FromResult(IPCResponse.CreateError(ex.Message, message.RequestId));
            }
        }
    }
}
