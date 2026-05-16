using comandasXml.IPC;
using comandasXml.Services;

namespace comandasXml.IPC.Handlers.Database
{
    /// <summary>
    /// Executa a verificação de saúde do banco de dados (4 camadas) e retorna
    /// o estado classificado para o frontend React.
    ///
    /// Action: "check-database-health"
    /// </summary>
    public class CheckDatabaseHealthHandler : IIPCHandler
    {
        private readonly DatabaseHealthService _healthService;

        public string ActionName => "check-database-health";

        public CheckDatabaseHealthHandler(DatabaseHealthService healthService)
        {
            _healthService = healthService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[CheckDatabaseHealthHandler] Verificando saúde do banco de dados...");

                var result = await _healthService.CheckAsync();

                Console.WriteLine($"[CheckDatabaseHealthHandler] Estado: {result.State} | Saudável: {result.IsHealthy}");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        state = result.State.ToString(),
                        isHealthy = result.IsHealthy,
                        message = result.Message,
                        technicalDetail = result.TechnicalDetail,
                        missingTables = result.MissingTables,
                        comandaUsoActiveUniqueIndexExists = result.ComandaUsoActiveUniqueIndexExists,
                        duplicateActiveComandaUsos = result.DuplicateActiveComandaUsos
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CheckDatabaseHealthHandler] Erro inesperado: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }
}
