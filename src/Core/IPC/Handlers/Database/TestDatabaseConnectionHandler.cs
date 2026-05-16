using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Database
{
    public class TestDatabaseConnectionHandler : IIPCHandler
    {
        private readonly DatabaseConfigService _databaseConfigService;

        public string ActionName => "test-database-connection";

        public TestDatabaseConnectionHandler(DatabaseConfigService databaseConfigService)
        {
            _databaseConfigService = databaseConfigService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[TestDatabaseConnectionHandler] Testando conexão...");

                if (message.Data == null)
                {
                    return IPCResponse.CreateError("Dados inválidos", message.RequestId);
                }

                // Deserializar configuração
                var configElement = (JsonElement)message.Data;
                var config = new DatabaseConfig
                {
                    Type = configElement.TryGetProperty("type", out var typeElem)
                        ? typeElem.GetString() ?? "local"
                        : "local"
                };

                // Se for network, extrair configurações
                if (config.Type == "network")
                {
                    if (configElement.TryGetProperty("server", out var serverElem))
                        config.Server = serverElem.GetString() ?? string.Empty;

                    if (configElement.TryGetProperty("port", out var portElem))
                        config.Port = portElem.GetString();

                    if (configElement.TryGetProperty("database", out var dbElem))
                        config.Database = dbElem.GetString() ?? string.Empty;

                    if (configElement.TryGetProperty("username", out var userElem))
                        config.Username = userElem.GetString() ?? string.Empty;

                    if (configElement.TryGetProperty("password", out var passElem))
                        config.Password = passElem.GetString() ?? string.Empty;

                    if (configElement.TryGetProperty("integratedSecurity", out var intElem))
                        config.IntegratedSecurity = intElem.GetBoolean();
                }

                // Testar conexão
                bool success = await _databaseConfigService.TestConnectionAsync(config);

                Console.WriteLine($"[TestDatabaseConnectionHandler] ? Conexão testada: {success}");

                return IPCResponse.CreateSuccess(
                    new { 
                        success = true,
                        message = "Conexão testada com sucesso!" 
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TestDatabaseConnectionHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    $"Erro ao testar conexão: {ex.Message}",
                    message.RequestId
                );
            }
        }
    }
}

