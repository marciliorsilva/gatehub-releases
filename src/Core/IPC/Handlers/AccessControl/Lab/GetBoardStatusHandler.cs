using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services.AccessControl.Lab;

namespace comandasXml.IPC.Handlers.AccessControl.Lab
{
    /// <summary>
    /// Handler IPC: executa diagnóstico completo da placa SEC via protocolo UDP oficial.
    /// Ação: "ac-get-board-status"
    ///
    /// Payload: { controllerId: string }
    /// Resposta: BoardStatusResult serializado (TCP, relés, LEDs, entradas, hex técnico)
    /// </summary>
    public class GetBoardStatusHandler : IIPCHandler
    {
        private readonly TurnstileSessionManager _manager;

        public string ActionName => "ac-get-board-status";

        public GetBoardStatusHandler(TurnstileSessionManager manager)
        {
            _manager = manager;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            string? controllerId = null;

            if (message.Data is JsonElement el && el.ValueKind == JsonValueKind.Object)
                if (el.TryGetProperty("controllerId", out var cid) && cid.ValueKind == JsonValueKind.String)
                    controllerId = cid.GetString();

            if (string.IsNullOrWhiteSpace(controllerId))
                return IPCResponse.CreateError("controllerId é obrigatório.", message.RequestId);

            try
            {
                var result = await _manager.GetBoardStatusAsync(controllerId);
                return IPCResponse.CreateSuccess(result, message.RequestId);
            }
            catch (InvalidOperationException ex)
            {
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
            catch (Exception ex)
            {
                return IPCResponse.CreateError($"Erro ao consultar estado da placa: {ex.Message}", message.RequestId);
            }
        }
    }
}
