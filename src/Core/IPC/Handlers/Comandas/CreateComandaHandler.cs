using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Comandas
{
    public class CreateComandaHandler : IIPCHandler
    {
        private readonly ComandaService _comandaService;

        public string ActionName => "create-comanda";

        public CreateComandaHandler(ComandaService comandaService)
        {
            _comandaService = comandaService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;
                var numero = dataElement.GetProperty("numero").GetInt32();

                if (numero <= 0)
                {
                    throw new Exception("Número da comanda deve ser maior que zero");
                }

                Console.WriteLine($"[CreateComandaHandler] Criando comanda #{numero}...");

                var comanda = await _comandaService.CreateComandaAsync(numero);

                Console.WriteLine($"[CreateComandaHandler] ? Comanda #{numero} criada com ID {comanda.Id}");

                return IPCResponse.CreateSuccess(
                    new { comanda },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CreateComandaHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId
                );
            }
        }
    }
}

