using comandasXml.Services;

namespace comandasXml.IPC.Handlers.Startup
{
    /// <summary>
    /// Centraliza a decisão inicial da aplicação antes de permitir login.
    /// </summary>
    public class GetApplicationStartupStatusHandler : IIPCHandler
    {
        private readonly LicenseService _licenseService;
        private readonly DatabaseConfigService _databaseConfigService;
        private readonly DatabaseHealthService _databaseHealthService;

        public string ActionName => IPCActions.GET_APPLICATION_STARTUP_STATUS;

        public GetApplicationStartupStatusHandler(
            DatabaseConfigService databaseConfigService,
            DatabaseHealthService databaseHealthService)
        {
            _licenseService = new LicenseService();
            _databaseConfigService = databaseConfigService;
            _databaseHealthService = databaseHealthService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var license = await _licenseService.CheckLicenseAsync();
                var config = _databaseConfigService.GetDatabaseConfig();
                var setupCompleted = _databaseConfigService.IsSetupCompleted();
                var databaseConfigured = !string.IsNullOrWhiteSpace(config.ConnectionString);

                var databaseReachable = false;
                string? databaseState = null;
                string? databaseMessage = null;
                string? databaseTechnicalDetail = null;

                if (setupCompleted && databaseConfigured)
                {
                    var health = await _databaseHealthService.CheckAsync();
                    databaseReachable = health.IsHealthy;
                    databaseState = health.State.ToString();
                    databaseMessage = health.Message;
                    databaseTechnicalDetail = health.TechnicalDetail;
                }

                var nextScreen = ResolveNextScreen(
                    license.IsLicensed,
                    setupCompleted,
                    databaseConfigured);

                return IPCResponse.CreateSuccess(new
                {
                    licenseValid = license.IsLicensed,
                    licenseRequired = !license.IsLicensed,
                    licenseStatus = license.Status,
                    licenseMessage = license.Message,
                    databaseConfigured,
                    setupCompleted,
                    databaseReachable,
                    databaseState,
                    databaseMessage,
                    databaseTechnicalDetail,
                    nextScreen
                }, message.RequestId);
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[GetApplicationStartupStatusHandler] Erro inesperado");
                return IPCResponse.CreateError(
                    $"Erro ao verificar inicialização da aplicação: {ex.Message}",
                    message.RequestId);
            }
        }

        private static string ResolveNextScreen(
            bool licenseValid,
            bool setupCompleted,
            bool databaseConfigured)
        {
            if (!licenseValid)
            {
                return "license";
            }

            if (!setupCompleted || !databaseConfigured)
            {
                return "setupDatabase";
            }

            return "login";
        }
    }
}
