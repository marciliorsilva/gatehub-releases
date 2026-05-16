using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services.AccessControl.Lab;

namespace comandasXml.IPC.Handlers.AccessControl.Lab
{
    /// <summary>
    /// Handler IPC: retorna os eventos de trace de uma controladora.
    /// Ação: "ac-lab-get-events"
    ///
    /// Payload:
    /// {
    ///   controllerId: string,
    ///   protocol?:   "UDP" | "TCP1" | "TCP2" | "None",
    ///   direction?:  "Send" | "Receive" | "Internal",
    ///   limit?:      number  (default 200)
    /// }
    /// </summary>
    public class GetTraceEventsHandler : IIPCHandler
    {
        private readonly TurnstileSessionManager _manager;

        public string ActionName => "ac-lab-get-events";

        public GetTraceEventsHandler(TurnstileSessionManager manager)
        {
            _manager = manager;
        }

        public Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            string?         controllerId    = null;
            TraceProtocol?  filterProtocol  = null;
            TraceDirection? filterDirection = null;
            int limit = 200;

            if (message.Data is JsonElement data)
            {
                if (data.TryGetProperty("controllerId", out var cid) && cid.ValueKind == JsonValueKind.String)
                    controllerId = cid.GetString();

                if (data.TryGetProperty("protocol", out var proto))
                    if (Enum.TryParse<TraceProtocol>(proto.GetString(), ignoreCase: true, out var pv))
                        filterProtocol = pv;

                if (data.TryGetProperty("direction", out var dir))
                    if (Enum.TryParse<TraceDirection>(dir.GetString(), ignoreCase: true, out var dv))
                        filterDirection = dv;

                if (data.TryGetProperty("limit", out var lim))
                    limit = lim.GetInt32();
            }

            if (string.IsNullOrWhiteSpace(controllerId))
                return Task.FromResult(IPCResponse.CreateError("controllerId é obrigatório.", message.RequestId));

            var events = _manager.GetTraceEvents(controllerId, filterProtocol, filterDirection, limit);
            var (isEnabled, totalCount, maxEvents) = _manager.GetTraceStatus(controllerId);

            var serialized = events.Select(e => new
            {
                id           = e.Id,
                timestamp    = e.Timestamp.ToString("o"),
                direction    = e.Direction.ToString(),
                protocol     = e.Protocol.ToString(),
                payloadHex   = e.PayloadHex,
                payloadText  = e.PayloadText,
                payloadSize  = e.PayloadSize,
                durationMs   = e.DurationMs,
                operation    = e.Operation,
                success      = e.Success,
                errorMessage = e.ErrorMessage,
                endpoint     = e.Endpoint,
                accessStatus = e.AccessStatus,
            }).ToArray();

            return Task.FromResult(IPCResponse.CreateSuccess(new
            {
                isEnabled  = isEnabled,
                totalCount = totalCount,
                maxEvents  = maxEvents,
                events     = serialized,
            }, message.RequestId));
        }
    }
}
