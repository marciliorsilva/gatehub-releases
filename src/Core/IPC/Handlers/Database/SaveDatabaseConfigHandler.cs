using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Database
{
    public class SaveDatabaseConfigHandler : IIPCHandler
    {
        private readonly DatabaseConfigService _databaseConfigService;

        public string ActionName => "save-database-config";

        public SaveDatabaseConfigHandler(DatabaseConfigService databaseConfigService)
        {
            _databaseConfigService = databaseConfigService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[SaveDatabaseConfigHandler] Salvando configuração do banco...");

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

                // Salvar configuração
                _databaseConfigService.SaveDatabaseConfig(config);

                Console.WriteLine($"[SaveDatabaseConfigHandler] ? Configuração salva: Type={config.Type}");

                return IPCResponse.CreateSuccess(
                    new { message = "Configuração salva com sucesso. Reinicie a aplicação para aplicar." },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SaveDatabaseConfigHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId
                );
            }
        }
    }
}

