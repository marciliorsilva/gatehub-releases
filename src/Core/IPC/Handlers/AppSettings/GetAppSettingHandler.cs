using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services;

namespace comandasXml.IPC.Handlers.AppSettings
{
    /// <summary>
    /// Handler para obter uma configuração (AppSetting)
    /// </summary>
    public class GetAppSettingHandler : IIPCHandler
    {
        private readonly AppSettingsService _appSettingsService;

        public GetAppSettingHandler(AppSettingsService appSettingsService)
        {
            _appSettingsService = appSettingsService;
        }

        public string ActionName => "get-app-setting";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine($"[GetAppSettingHandler] Mensagem recebida");
                Console.WriteLine($"[GetAppSettingHandler] Data type: {message.Data?.GetType().Name}");

                if (message.Data == null)
                {
                    return IPCResponse.CreateError("Dados não informados", message.RequestId);
                }

                string key;

                // Se Data é um JsonElement com propriedade "key"
                if (message.Data is JsonElement element && element.ValueKind == JsonValueKind.Object)
                {
                    if (element.TryGetProperty("key", out var keyElement))
                    {
                        key = keyElement.GetString() ?? string.Empty;
                    }
                    else
                    {
                        return IPCResponse.CreateError("Key não encontrada não payload", message.RequestId);
                    }
                }
                else
                {
                    // Caso contrário, assume que Data é a key diretamente (para compatibilidade)
                    key = message.Data.ToString() ?? string.Empty;
                }

                if (string.IsNullOrWhiteSpace(key))
                {
                    return IPCResponse.CreateError("Key está vazia", message.RequestId);
                }

                Console.WriteLine($"[GetAppSettingHandler] Buscando setting: {key}");

                var (success, value, msg) = await _appSettingsService.GetSettingAsync(key);

                if (!success)
                {
                    Console.WriteLine($"[GetAppSettingHandler] Setting não encontrado: {msg}");
                    return IPCResponse.CreateError(msg, message.RequestId);
                }

                Console.WriteLine($"[GetAppSettingHandler] Setting encontrado: {key} = {value}");

                return IPCResponse.CreateSuccess(new
                {
                    key = key,
                    value = value ?? string.Empty
                }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetAppSettingHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError($"Erro ao buscar configuração: {ex.Message}", message.RequestId);
            }
        }
    }
}

