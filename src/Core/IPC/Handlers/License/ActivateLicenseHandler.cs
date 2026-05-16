using System.Text.Json;
using comandasXml.Services;

namespace comandasXml.IPC.Handlers.License
{
    /// <summary>
    /// Ativa uma licença pelo serial informado pelo usuário.
    /// Chama a API remota e persiste o token no AppData em caso de sucesso.
    /// </summary>
    public class ActivateLicenseHandler : IIPCHandler
    {
        private readonly LicenseService _licenseService;

        public string ActionName => IPCActions.ACTIVATE_LICENSE;

        public ActivateLicenseHandler()
        {
            _licenseService = new LicenseService();
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;
                var serial = dataElement.GetProperty("serial").GetString() ?? string.Empty;

                var result = await _licenseService.ActivateAsync(serial);

                if (result.Success)
                {
                    return IPCResponse.CreateSuccess(new
                    {
                        success        = true,
                        serial         = result.LicenseData?.Serial,
                        machineId      = result.LicenseData?.MachineId,
                        expirationDate = result.LicenseData?.ExpirationDate,
                        dashboardEnabled = result.LicenseData?.DashboardEnabled ?? false,
                        blocked = result.LicenseData?.Blocked ?? false,
                        offlineGraceDays = result.LicenseData?.OfflineGraceDays ?? 7,
                        entitlements = result.LicenseData?.Entitlements,
                        updatePolicy = result.LicenseData?.UpdatePolicy
                    }, message.RequestId);
                }

                return IPCResponse.CreateError(
                    result.Message ?? "Erro ao ativar licença.", message.RequestId);
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[ActivateLicenseHandler] Erro inesperado");
                return IPCResponse.CreateError(
                    $"Erro inesperado ao ativar licença: {ex.Message}", message.RequestId);
            }
        }
    }
}
