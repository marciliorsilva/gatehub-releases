using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler para testar conexão com SQL Server em rede
    /// </summary>
    public class TestNetworkConnectionHandler : IIPCHandler
    {
        private readonly DatabaseService _databaseService;

        public string ActionName => IPCActions.TEST_NETWORK_CONNECTION;

        public TestNetworkConnectionHandler()
        {
            _databaseService = new DatabaseService();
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

                Console.WriteLine($"[TestNetworkConnection] Testando: {server}{(string.IsNullOrEmpty(port) ? "" : $":{port}")} / {database} / {user}");

                var (success, statusMessage, details) = await _databaseService.TestNetworkConnectionAsync(
                    server, port, database, user, password
                );

                if (success)
                {
                    Console.WriteLine($"[TestNetworkConnection] ✓ Sucesso: {statusMessage}");
                    return IPCResponse.CreateSuccess(
                        new
                        {
                            message = statusMessage,
                            details
                        },
                        message.RequestId
                    );
                }
                else
                {
                    Console.WriteLine($"[TestNetworkConnection] ✗ Falha: {statusMessage}");
                    Console.WriteLine($"[TestNetworkConnection]   Detalhes: {details}");

                    // Retornar erro com detalhes completos para o frontend
                    return new IPCResponse
                    {
                        Success = false,
                        Error = statusMessage,
                        Data = new { details },  // Incluir detalhes não campo data
                        RequestId = message.RequestId
                    };
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TestNetworkConnection] ✗ Exceção: {ex.Message}");
                Console.WriteLine($"[TestNetworkConnection]   StackTrace: {ex.StackTrace}");
                return IPCResponse.CreateError($"Erro ao testar conexão: {ex.Message}", message.RequestId);
            }
        }
    }
}

