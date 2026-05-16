using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services.AccessControl.Lab;

namespace comandasXml.IPC.Handlers.AccessControl.Lab
{
    /// <summary>
    /// Handler IPC: ativa o Lab Mode de diagnóstico para uma controladora.
    /// Ação: "ac-lab-enable"
    ///
    /// Payload: { controllerId: string }
    /// Resposta: { enabled: true, eventCount: N, maxEvents: N }
    /// </summary>
    public class EnableLabModeHandler : IIPCHandler
    {
        private readonly TurnstileSessionManager _manager;

        public string ActionName => "ac-lab-enable";

        public EnableLabModeHandler(TurnstileSessionManager manager)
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

            _manager.EnableTrace(controllerId);
            var (_, count, maxEvents) = _manager.GetTraceStatus(controllerId);

            return Task.FromResult(IPCResponse.CreateSuccess(new
            {
                enabled    = true,
                eventCount = count,
                maxEvents  = maxEvents,
                message    = "Lab Mode ativado. Captura de pacotes iniciada.",
            }, message.RequestId));
        }
    }
}
