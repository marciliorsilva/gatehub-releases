using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Updates
{
    public sealed class CheckAppUpdateHandler : IIPCHandler
    {
        private readonly AppUpdateService _appUpdateService;

        public CheckAppUpdateHandler(AppUpdateService appUpdateService)
        {
            _appUpdateService = appUpdateService;
        }

        public string ActionName => IPCActions.CHECK_APP_UPDATE;

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            if (!IsAdminMaster(message.Data))
            {
                return IPCResponse.CreateError("Apenas ADMIN_MASTER pode verificar atualizacoes.", message.RequestId, "ACCESS_DENIED");
            }

            var result = await _appUpdateService.CheckForUpdatesAsync();
            return IPCResponse.CreateSuccess(result, message.RequestId);
        }

        private static bool IsAdminMaster(object? data)
        {
            if (data is JsonElement element &&
                element.ValueKind == JsonValueKind.Object &&
                element.TryGetProperty("role", out var role))
            {
                return string.Equals(role.GetString(), "ADMIN_MASTER", StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }
    }
}
