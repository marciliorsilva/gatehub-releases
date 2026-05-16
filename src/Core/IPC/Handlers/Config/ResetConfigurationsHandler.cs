using comandasXml.IPC;
using comandasXml.Services;

namespace comandasXml.IPC.Handlers.Config
{
    /// <summary>
    /// Handler para resetar configurações da aplicao
    /// </summary>
    public class ResetConfigurationsHandler : IIPCHandler
    {
        private readonly ConfigResetService _configResetService;

        public string ActionName => "reset-configurations";

        public ResetConfigurationsHandler(ConfigResetService configResetService)
        {
            _configResetService = configResetService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[ResetConfigurationsHandler] Iniciando reset de configurações...");

                // Obter estatsticas antes do reset
                var stats = await _configResetService.GetResetStatisticsAsync();

                if (stats != null)
                {
                    Console.WriteLine($"[ResetConfigurationsHandler] Estatsticas:");
                    Console.WriteLine($"  - Config: {stats.ConfigCount} itens");
                    Console.WriteLine($"  - AppSettings: {stats.AppSettingsCount} itens");
                    Console.WriteLine($"  - Usurios: {stats.UsersCount} (mantidos)");
                    Console.WriteLine($"  - Comandas: {stats.ComandasCount} (mantidas)");
                }

                // Executar reset
                var (success, resultMessage) = await _configResetService.ResetConfigurationsAsync();

                if (!success)
                {
                    Console.WriteLine($"[ResetConfigurationsHandler] ? Erro não reset: {resultMessage}");
                    return IPCResponse.CreateError(resultMessage, message.RequestId);
                }

                Console.WriteLine($"[ResetConfigurationsHandler] ? Reset concludo: {resultMessage}");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        message = resultMessage,
                        statistics = stats
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ResetConfigurationsHandler] ? Exceo: {ex.Message}");
                return IPCResponse.CreateError(
                    $"Erro ao resetar configurações: {ex.Message}",
                    message.RequestId
                );
            }
        }
    }
}
