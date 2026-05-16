using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Updates
{
    public sealed class DownloadAppUpdateHandler : IIPCHandler
    {
        private readonly AppUpdateService _appUpdateService;

        public DownloadAppUpdateHandler(AppUpdateService appUpdateService)
        {
            _appUpdateService = appUpdateService;
        }

        public string ActionName => IPCActions.DOWNLOAD_APP_UPDATE;

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            if (!IsAdminMaster(message.Data))
            {
                return IPCResponse.CreateError("Apenas ADMIN_MASTER pode baixar atualizacoes.", message.RequestId, "ACCESS_DENIED");
            }

            var downloaded = await _appUpdateService.DownloadUpdateAsync();
            if (!downloaded)
            {
                return IPCResponse.CreateError("Nenhuma atualizacao foi baixada.", message.RequestId, "UPDATE_DOWNLOAD_FAILED");
            }

            return IPCResponse.CreateSuccess(new
            {
                downloaded = true,
                message = "Atualizacao baixada. Reinicio necessario para aplicar."
            }, message.RequestId);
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
