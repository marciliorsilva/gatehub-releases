using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services;

namespace comandasXml.IPC.Handlers.AppSettings
{
    /// <summary>
    /// Handler para atualizar uma configuração (AppSetting)
    /// </summary>
    public class UpdateAppSettingHandler : IIPCHandler
    {
        private readonly AppSettingsService _appSettingsService;

        public UpdateAppSettingHandler(AppSettingsService appSettingsService)
        {
            _appSettingsService = appSettingsService;
        }

        public string ActionName => "update-app-setting";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine($"[UpdateAppSettingHandler] Mensagem recebida");
                Console.WriteLine($"[UpdateAppSettingHandler] Data type: {message.Data?.GetType().Name}");
                Console.WriteLine($"[UpdateAppSettingHandler] Data value: {message.Data}");

                // message.Data já é um JsonElement quando vem do IPCManager
                if (message.Data == null)
                {
                    return IPCResponse.CreateError("Dados não informados", message.RequestId);
                }

                JsonElement dataElement;
                
                // Se já for JsonElement, usar diretamente
                if (message.Data is JsonElement element)
                {
                    dataElement = element;
                }
                else
                {
                    // Caso contrário, tentar converter
                    var dataJson = message.Data.ToString() ?? "{}";
                    dataElement = JsonSerializer.Deserialize<JsonElement>(dataJson);
                }

                // Extrair key e value do JsonElement
                if (!dataElement.TryGetProperty("key", out var keyElement))
                {
                    return IPCResponse.CreateError("Key não informada não payload", message.RequestId);
                }

                string key = keyElement.GetString() ?? string.Empty;
                
                if (string.IsNullOrWhiteSpace(key))
                {
                    return IPCResponse.CreateError("Key está vazia", message.RequestId);
                }

                string value = string.Empty;
                if (dataElement.TryGetProperty("value", out var valueElement))
                {
                    value = valueElement.GetString() ?? string.Empty;
                }

                Console.WriteLine($"[UpdateAppSettingHandler] Atualizando setting: {key} = {value}");

                var (success, msg) = await _appSettingsService.UpdateSettingAsync(key, value);

                if (!success)
                {
                    Console.WriteLine($"[UpdateAppSettingHandler] Erro ao atualizar: {msg}");
                    return IPCResponse.CreateError(msg, message.RequestId);
                }

                Console.WriteLine($"[UpdateAppSettingHandler] Setting atualizado: {key}");

                return IPCResponse.CreateSuccess(new
                {
                    key = key,
                    value = value,
                    message = msg
                }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UpdateAppSettingHandler] Erro: {ex.Message}");
                Console.WriteLine($"[UpdateAppSettingHandler] Stack: {ex.StackTrace}");
                return IPCResponse.CreateError($"Erro ao atualizar configuração: {ex.Message}", message.RequestId);
            }
        }

        private class UpdateRequest
        {
            public string Key { get; set; } = string.Empty;
            public string? Value { get; set; }
        }
    }
}

