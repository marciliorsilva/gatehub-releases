using comandasXml.IPC;
using comandasXml.Services;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler para provisionar banco de dados local completo
    /// </summary>
    public class ProvisionLocalDatabaseHandler : IIPCHandler
    {
        private readonly DatabaseProvisionService _provisionService;

        public string ActionName => IPCActions.PROVISION_LOCAL_DATABASE;

        public ProvisionLocalDatabaseHandler()
        {
            _provisionService = new DatabaseProvisionService();
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("\n===========================================");
                Console.WriteLine("PROVISIONANDO BANCO DE DADOS LOCAL");
                Console.WriteLine("===========================================\n");

                var (success, statusMessage) = await _provisionService.ProvisionDatabaseAsync();

                Console.WriteLine("\n===========================================");
                Console.WriteLine("PROVISIONAMENTO CONCLUÍDO");
                Console.WriteLine("===========================================");
                Console.WriteLine($"Status: {(success ? "? SUCESSO" : "? FALHA")}");
                Console.WriteLine($"Mensagem: {statusMessage}");
                Console.WriteLine("===========================================\n");

                if (success)
                {
                    // Obter informações do banco
                    var dbInfo = await _provisionService.GetDatabaseInfoAsync();

                    return IPCResponse.CreateSuccess(
                        new
                        {
                            message = statusMessage,
                            database = dbInfo != null ? new
                            {
                                name = dbInfo.DatabaseName,
                                instance = dbInfo.ServerInstance,
                                sizeMB = dbInfo.SizeMB,
                                userCount = dbInfo.UserCount,
                                comandaCount = dbInfo.ComandaCount
                            } : null
                        },
                        message.RequestId
                    );
                }
                else
                {
                    return IPCResponse.CreateError(statusMessage, message.RequestId);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n? ERRO DURANTE PROVISIONAMENTO: {ex.Message}\n");
                return IPCResponse.CreateError(
                    $"Erro ao provisionar banco: {ex.Message}",
                    message.RequestId
                );
            }
        }
    }
}

