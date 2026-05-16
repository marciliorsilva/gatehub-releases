using comandasXml.IPC;
using comandasXml.Services;

namespace comandasXml.IPC.Handlers.Comandas
{
    public class ListComandasHandler : IIPCHandler
    {
        private readonly ComandaService _comandaService;

        public string ActionName => "list-comandas";

        public ListComandasHandler(ComandaService comandaService)
        {
            _comandaService = comandaService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine($"[ListComandasHandler] Listando comandas...");

                var comandas = await _comandaService.ListComandasAsync();

                Console.WriteLine($"[ListComandasHandler] ? {comandas.Count} comandas encontradas");
                
                if (comandas.Count > 0)
                {
                    var primeira = comandas[0];
                    Console.WriteLine($"[ListComandasHandler] Primeira comanda - Id: {primeira.Id}, Numero: {primeira.Numero}, Status: {primeira.StatusAtual}");
                }

                return IPCResponse.CreateSuccess(
                    new { comandas },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ListComandasHandler] ? Erro: {ex.Message}");
                Console.WriteLine($"[ListComandasHandler] StackTrace: {ex.StackTrace}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId
                );
            }
        }
    }
}

