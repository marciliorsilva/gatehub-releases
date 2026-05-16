using comandasXml.IPC;
using comandasXml.Services;

namespace comandasXml.IPC.Handlers.Config
{
    /// <summary>
    /// Handler para resetar o sistema completamente para nova configuração de banco
    /// </summary>
    public class ResetForNewSetupHandler : IIPCHandler
    {
        private readonly ConfigResetService _configResetService;

        public string ActionName => "reset-for-new-setup";

        public ResetForNewSetupHandler(ConfigResetService configResetService)
        {
            _configResetService = configResetService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[ResetForNewSetupHandler] ========================================");
                Console.WriteLine("[ResetForNewSetupHandler] RESET COMPLETO PARA NOVA CONFIGURAÇÃO");
                Console.WriteLine("[ResetForNewSetupHandler] ========================================");

                // Executar reset completo
                var (success, resultMessage) = await _configResetService.ResetForNewSetupAsync();

                if (!success)
                {
                    Console.WriteLine($"[ResetForNewSetupHandler] ✗ Erro não reset: {resultMessage}");
                    return IPCResponse.CreateError(resultMessage, message.RequestId);
                }

                Console.WriteLine($"[ResetForNewSetupHandler] ✓ Reset concluído: {resultMessage}");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        message = resultMessage,
                        resetCompleted = true
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ResetForNewSetupHandler] ✗ Exceção: {ex.Message}");
                return IPCResponse.CreateError($"Erro ao resetar sistema: {ex.Message}", message.RequestId);
            }
        }
    }
}
