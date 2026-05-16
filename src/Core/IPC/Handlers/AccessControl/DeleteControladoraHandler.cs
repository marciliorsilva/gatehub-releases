using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services.AccessControl;
using comandasXml.Services.AccessControl.Lab;

namespace comandasXml.IPC.Handlers.AccessControl
{
    public class DeleteControladoraHandler : IIPCHandler
    {
        private readonly ControladoraAcessoService _service;
        private readonly TurnstileSessionManager   _sessionManager;

        public string ActionName => "ac-controladora-delete";

        public DeleteControladoraHandler(ControladoraAcessoService service, TurnstileSessionManager sessionManager)
        {
            _service        = service;
            _sessionManager = sessionManager;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                string? id = null;
                if (message.Data is JsonElement el && el.ValueKind == JsonValueKind.Object)
                    if (el.TryGetProperty("id", out var idProp) && idProp.ValueKind == JsonValueKind.String)
                        id = idProp.GetString();

                if (string.IsNullOrWhiteSpace(id))
                    return IPCResponse.CreateError("id é obrigatório.", message.RequestId);

                // Bloquear exclusão se o servidor estiver ativo
                var status = _sessionManager.GetStatus(id);
                if (status.Running)
                    return IPCResponse.CreateError(
                        "Não é possível excluir uma controladora com servidor ativo. Pare o servidor antes de excluir.",
                        message.RequestId);

                var deleted = await _service.DeleteAsync(id);
                if (!deleted)
                    return IPCResponse.CreateError("Controladora não encontrada.", message.RequestId);

                return IPCResponse.CreateSuccess(new { id, deleted = true }, message.RequestId);
            }
            catch (Exception ex)
            {
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }
}
