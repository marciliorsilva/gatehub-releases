using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services.AccessControl.Lab;

namespace comandasXml.IPC.Handlers.AccessControl.Lab
{
    /// <summary>
    /// Handler IPC: persiste o status de acesso de um evento de trace no buffer do backend.
    /// Ação: "ac-lab-set-event-status"
    ///
    /// Payload:
    /// {
    ///   controllerId:  string,
    ///   traceEventId:  number,
    ///   accessStatus:  "LIBERADA" | "BLOQUEADA"
    /// }
    ///
    /// Permite que o frontend armazene o status determinado em tempo real junto ao
    /// TraceEvent correspondente, garantindo que navegações futuras restaurem o
    /// estado correto sem novas consultas ao banco.
    /// </summary>
    public class SetEventAccessStatusHandler : IIPCHandler
    {
        private readonly TurnstileSessionManager _manager;

        public string ActionName => "ac-lab-set-event-status";

        public SetEventAccessStatusHandler(TurnstileSessionManager manager)
        {
            _manager = manager;
        }

        public Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            string? controllerId = null;
            long    traceEventId = 0;
            string? accessStatus = null;

            if (message.Data is JsonElement data)
            {
                if (data.TryGetProperty("controllerId", out var cid) && cid.ValueKind == JsonValueKind.String)
                    controllerId = cid.GetString();

                if (data.TryGetProperty("traceEventId", out var tid))
                    traceEventId = tid.GetInt64();

                if (data.TryGetProperty("accessStatus", out var st) && st.ValueKind == JsonValueKind.String)
                    accessStatus = st.GetString();
            }

            if (string.IsNullOrWhiteSpace(controllerId))
                return Task.FromResult(IPCResponse.CreateError("controllerId é obrigatório.", message.RequestId));

            if (string.IsNullOrWhiteSpace(accessStatus))
                return Task.FromResult(IPCResponse.CreateError("accessStatus é obrigatório.", message.RequestId));

            _manager.SetEventAccessStatus(controllerId, traceEventId, accessStatus);

            return Task.FromResult(IPCResponse.CreateSuccess(new { ok = true }, message.RequestId));
        }
    }
}
