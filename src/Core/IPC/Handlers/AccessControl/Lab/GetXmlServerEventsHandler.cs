using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services.AccessControl.Lab;

namespace comandasXml.IPC.Handlers.AccessControl.Lab
{
    /// <summary>
    /// Handler IPC: retorna os eventos de XML processados pelo monitor ativo.
    /// Ação: "ac-xml-get-events"
    ///
    /// Payload: { controllerId: string }
    /// Resposta: { events: XmlServerEvent[], monitorActive: bool, folderPath: string? }
    /// </summary>
    public class GetXmlServerEventsHandler : IIPCHandler
    {
        private readonly TurnstileSessionManager _manager;

        public string ActionName => "ac-xml-get-events";

        public GetXmlServerEventsHandler(TurnstileSessionManager manager)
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

                var (events, active, folderPath) = _manager.GetXmlMonitorState(controllerId);

                var mapped = events.Select(e => new
                {
                    id           = e.Id,
                    timestamp    = e.Timestamp.ToString("O"),
                    fileName     = e.FileName,
                    comandaId    = e.ComandaId,
                    evento       = e.Evento,
                    eventoText   = e.EventoText,
                    message      = e.Message,
                    success      = e.Success,
                    errorMessage = e.ErrorMessage,
                }).ToList();

                return Task.FromResult(IPCResponse.CreateSuccess(new
                {
                    events        = mapped,
                    monitorActive = active,
                    folderPath    = folderPath,
                }, message.RequestId));
            }
            catch (Exception ex)
            {
                return Task.FromResult(IPCResponse.CreateError(ex.Message, message.RequestId));
            }
        }
    }
}
