using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services.AccessControl.Lab;

namespace comandasXml.IPC.Handlers.AccessControl.Lab
{
    /// <summary>
    /// Handler IPC: desativa o Lab Mode de diagnóstico para uma controladora.
    /// Ação: "ac-lab-disable"
    ///
    /// Payload: { controllerId: string }
    /// Resposta: { enabled: false, eventCount: N, maxEvents: N }
    /// </summary>
    public class DisableLabModeHandler : IIPCHandler
    {
        private readonly TurnstileSessionManager _manager;

        public string ActionName => "ac-lab-disable";

        public DisableLabModeHandler(TurnstileSessionManager manager)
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

            _manager.DisableTrace(controllerId);
            var (_, count, maxEvents) = _manager.GetTraceStatus(controllerId);

            return Task.FromResult(IPCResponse.CreateSuccess(new
            {
                enabled    = false,
                eventCount = count,
                maxEvents  = maxEvents,
                message    = "Lab Mode desativado. Buffer preservado.",
            }, message.RequestId));
        }
    }
}
