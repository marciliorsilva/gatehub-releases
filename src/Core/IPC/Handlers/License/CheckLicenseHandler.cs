using comandasXml.Services;

namespace comandasXml.IPC.Handlers.License
{
    /// <summary>
    /// Verifica o status atual da licença.
    /// Tenta validar remotamente; em caso de falha de rede, aplica grace period local.
    /// </summary>
    public class CheckLicenseHandler : IIPCHandler
    {
        private readonly LicenseService _licenseService;

        public string ActionName => IPCActions.CHECK_LICENSE;

        public CheckLicenseHandler()
        {
            _licenseService = new LicenseService();
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var result = await _licenseService.CheckLicenseAsync();

                return IPCResponse.CreateSuccess(new
                {
                    isLicensed     = result.IsLicensed,
                    status         = result.Status,
                    message        = result.Message,
                    machineId      = _licenseService.GetMachineId(),
                    serial         = result.LicenseData?.Serial,
                    expirationDate = result.LicenseData?.ExpirationDate,
                    dashboardEnabled = result.LicenseData?.DashboardEnabled ?? false,
                    blocked = result.LicenseData?.Blocked ?? false,
                    offlineGraceDays = result.LicenseData?.OfflineGraceDays ?? 7,
                    entitlements = result.LicenseData?.Entitlements,
                    updatePolicy = result.LicenseData?.UpdatePolicy
                }, message.RequestId);
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[CheckLicenseHandler] Erro inesperado");
                return IPCResponse.CreateError(
                    $"Erro ao verificar licença: {ex.Message}", message.RequestId);
            }
        }
    }
}
