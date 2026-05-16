using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Comandas
{
    public class DeleteComandaHandler : IIPCHandler
    {
        private readonly ComandaService _comandaService;

        public string ActionName => "delete-comanda";

        public DeleteComandaHandler(ComandaService comandaService)
        {
            _comandaService = comandaService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;
                var id = dataElement.GetProperty("id").GetInt32();

                if (id <= 0)
                {
                    throw new Exception("ID da comanda inválido");
                }

                Console.WriteLine($"[DeleteComandaHandler] Deletando comanda ID {id}...");

                var success = await _comandaService.DeleteComandaAsync(id);

                Console.WriteLine($"[DeleteComandaHandler] ? Comanda ID {id} deletada");

                return IPCResponse.CreateSuccess(
                    new 
                    { 
                        success,
                        message = "Comanda deletada com sucesso"
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DeleteComandaHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId
                );
            }
        }
    }
}

