using comandasXml.IPC;
using comandasXml.Services;

namespace comandasXml.IPC.Handlers.Database
{
    public class GetDatabaseConfigHandler : IIPCHandler
    {
        private readonly DatabaseConfigService _databaseConfigService;

        public string ActionName => "get-database-config";

        public GetDatabaseConfigHandler(DatabaseConfigService databaseConfigService)
        {
            _databaseConfigService = databaseConfigService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[GetDatabaseConfigHandler] Buscando configuração do banco...");

                var config = _databaseConfigService.GetDatabaseConfig();

                Console.WriteLine($"[GetDatabaseConfigHandler] ? Configuração obtida: Type={config.Type}");

                return IPCResponse.CreateSuccess(
                    new { config },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetDatabaseConfigHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId
                );
            }
        }
    }
}

