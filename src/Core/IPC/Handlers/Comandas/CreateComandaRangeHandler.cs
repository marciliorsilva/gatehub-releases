using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Comandas
{
    public class CreateComandaRangeHandler : IIPCHandler
    {
        private readonly ComandaService _comandaService;

        public string ActionName => "create-comanda-range";

        public CreateComandaRangeHandler(ComandaService comandaService)
        {
            _comandaService = comandaService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;
                var inicio = dataElement.GetProperty("inicio").GetInt32();
                var fim = dataElement.GetProperty("fim").GetInt32();

                if (inicio <= 0 || fim <= 0)
                {
                    throw new Exception("Números devem ser maiores que zero");
                }

                if (inicio >= fim)
                {
                    throw new Exception("Número inicial deve ser menor que o final");
                }

                Console.WriteLine($"[CreateComandaRangeHandler] Criando range de comandas {inicio} a {fim}...");

                var comandas = await _comandaService.CreateComandaRangeAsync(inicio, fim);

                Console.WriteLine($"[CreateComandaRangeHandler] ? {comandas.Count} comandas criadas");

                return IPCResponse.CreateSuccess(
                    new 
                    { 
                        comandas,
                        total = comandas.Count,
                        message = $"{comandas.Count} comandas criadas com sucesso"
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CreateComandaRangeHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId
                );
            }
        }
    }
}

