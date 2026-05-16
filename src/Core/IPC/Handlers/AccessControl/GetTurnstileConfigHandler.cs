using System.Text.Json;
using comandasXml.IPC;

namespace comandasXml.IPC.Handlers.AccessControl
{
    /// <summary>
    /// Handler IPC: retorna configurações salvas das controladoras.
    /// Ação: "ac-get-configs"
    ///
    /// Payload (opcional):
    /// {
    ///   "id": 1   // omitir para listar todas
    /// }
    /// </summary>
    public class GetTurnstileConfigHandler : IIPCHandler
    {
        private readonly TurnstileConfigStore _configStore;

        public string ActionName => "ac-get-configs";

        public GetTurnstileConfigHandler(TurnstileConfigStore configStore)
        {
            _configStore = configStore;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[GetTurnstileConfigHandler] Carregando configurações...");

                int? id = null;
                if (message.Data is JsonElement data && data.TryGetProperty("id", out var idProp))
                    id = idProp.GetInt32();

                if (id.HasValue)
                {
                    var config = await _configStore.GetByIdAsync(id.Value);
                    if (config == null)
                        return IPCResponse.CreateError($"Configuração ID {id.Value} não encontrada.", message.RequestId);

                    return IPCResponse.CreateSuccess(new { config }, message.RequestId);
                }

                var configs = await _configStore.GetAllAsync();
                Console.WriteLine($"[GetTurnstileConfigHandler] ✓ {configs.Count} configurações carregadas");

                return IPCResponse.CreateSuccess(new { configs }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetTurnstileConfigHandler] ✗ Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }
}
