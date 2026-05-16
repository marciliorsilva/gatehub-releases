using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services.AccessControl.Lab;

namespace comandasXml.IPC.Handlers.AccessControl.Lab
{
    /// <summary>
    /// Handler IPC: limpa o buffer de eventos de trace de uma controladora.
    /// Ação: "ac-lab-clear"
    ///
    /// Payload: { controllerId: string }
    /// Resposta: { cleared: true, eventCount: 0 }
    /// </summary>
    public class ClearTraceEventsHandler : IIPCHandler
    {
        private readonly TurnstileSessionManager _manager;

        public string ActionName => "ac-lab-clear";

        public ClearTraceEventsHandler(TurnstileSessionManager manager)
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

            _manager.ClearTraceEvents(controllerId);

            return Task.FromResult(IPCResponse.CreateSuccess(new
            {
                cleared    = true,
                eventCount = 0,
            }, message.RequestId));
        }
    }
}
