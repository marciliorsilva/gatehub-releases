using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Updates
{
    public sealed class ApplyAppUpdateHandler : IIPCHandler
    {
        private readonly AppUpdateService _appUpdateService;
        private readonly Func<Task> _prepareForExitAsync;

        public ApplyAppUpdateHandler(AppUpdateService appUpdateService, Func<Task> prepareForExitAsync)
        {
            _appUpdateService = appUpdateService;
            _prepareForExitAsync = prepareForExitAsync;
        }

        public string ActionName => IPCActions.APPLY_APP_UPDATE;

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            if (!IsAdminMaster(message.Data))
            {
                return IPCResponse.CreateError("Apenas ADMIN_MASTER pode aplicar atualizacoes.", message.RequestId, "ACCESS_DENIED");
            }

            var started = await _appUpdateService.ApplyUpdateAndRestartAsync(_prepareForExitAsync);
            if (!started)
            {
                return IPCResponse.CreateError("Nenhuma atualizacao pendente para aplicar.", message.RequestId, "UPDATE_APPLY_FAILED");
            }

            return IPCResponse.CreateSuccess(new
            {
                started = true,
                message = "Aplicacao da atualizacao iniciada."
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
