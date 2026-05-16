using comandasXml.IPC;
using comandasXml.Services;

namespace comandasXml.IPC.Handlers.Database
{
    /// <summary>
    /// Handler para verificar se o setup foi concluído (verifica appsettings.json)
    /// </summary>
    public class CheckSetupCompletedHandler : IIPCHandler
    {
        private readonly DatabaseConfigService _configService;

        public string ActionName => "check-setup-completed";

        public CheckSetupCompletedHandler(DatabaseConfigService databaseConfigService)
        {
            _configService = databaseConfigService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[CheckSetupCompletedHandler] Verificando se setup foi concluído...");

                bool isCompleted = _configService.IsSetupCompleted();
                var config = _configService.GetDatabaseConfig();

                Console.WriteLine($"[CheckSetupCompletedHandler] SetupCompleted={isCompleted}, Type={config.Type}");

                return IPCResponse.CreateSuccess(
                    new 
                    { 
                        setupCompleted = isCompleted,
                        databaseType = config.Type,
                        hasConnectionString = !string.IsNullOrEmpty(config.ConnectionString)
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CheckSetupCompletedHandler] ✗ Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId
                );
            }
        }
    }
}
