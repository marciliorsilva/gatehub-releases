using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler para criar banco de dados em SQL Server de rede
    /// </summary>
    public class CreateNetworkDatabaseHandler : IIPCHandler
    {
        private readonly DatabaseService _databaseService;
        private readonly DatabaseConfigService _configService;

        public string ActionName => IPCActions.CREATE_NETWORK_DATABASE;

        public CreateNetworkDatabaseHandler()
        {
            _databaseService = new DatabaseService();
            _configService = new DatabaseConfigService();
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                // Extrair dados da mensagem
                var dataElement = (JsonElement)message.Data!;
                string server = dataElement.GetProperty("servidor").GetString()!;
                string? port = dataElement.TryGetProperty("porta", out var portElement) ? portElement.GetString() : null;
                string database = dataElement.GetProperty("banco").GetString()!;
                string user = dataElement.GetProperty("usuario").GetString()!;
                string password = dataElement.GetProperty("senha").GetString()!;

                Console.WriteLine($"[CreateNetworkDatabase] Criando banco: {database} não servidor {server}{(string.IsNullOrEmpty(port) ? "" : $":{port}")}");

                var (success, statusMessage) = await _databaseService.CreateNetworkDatabaseAsync(
                    server, port, database, user, password
                );

                if (success)
                {
                    // Salvar configuração não appsettings.json com SetupCompleted = true
                    Console.WriteLine("[CreateNetworkDatabase] Salvando configuração não appsettings.json...");

                    var config = new DatabaseConfig
                    {
                        Type = "network",
                        Server = server,
                        Port = port,
                        Database = database,
                        Username = user,
                        Password = password,
                        IntegratedSecurity = false
                    };

                    _configService.SaveDatabaseConfig(config, setupCompleted: true);

                    Console.WriteLine("[CreateNetworkDatabase] ✓ Configuração salva com SetupCompleted=true");

                    return IPCResponse.CreateSuccess(
                        new
                        {
                            message = statusMessage,
                            database = new
                            {
                                name = database,
                                instance = server,
                                sizeMB = 0,
                                userCount = 0,
                                comandaCount = 0
                            }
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
                Console.WriteLine($"[CreateNetworkDatabase] ✗ Erro: {ex.Message}");
                return IPCResponse.CreateError($"Erro ao criar banco em rede: {ex.Message}", message.RequestId);
            }
        }
    }
}

