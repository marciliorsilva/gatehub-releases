using comandasXml.IPC;
using comandasXml.Services.ComandaServices;

namespace comandasXml.IPC.Handlers.Comandas
{
    /// <summary>
    /// Handler para listar cartões físicos disponveis.
    /// Retorna cartões que não esto em uso (comanda liberada).
    /// </summary>
    public class ListarCartoesDisponiveisHandler : IIPCHandler
    {
        private readonly ComandaFisicaService _comandaFisicaService;

        public string ActionName => IPCActions.LISTAR_CARTOES_DISPONIVEIS;

        public ListarCartoesDisponiveisHandler(ComandaFisicaService comandaFisicaService)
        {
            _comandaFisicaService = comandaFisicaService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine($"[ListarCartoesDisponiveisHandler] Listando cartões disponveis...");

                var cartoes = await _comandaFisicaService.ListarDisponiveisAsync();

                var resultado = cartoes.Select(c => new
                {
                    c.Id,
                    c.NumeroCartao,
                    c.CodigoBarras,
                    c.Descricao,
                    c.ComandaId
                }).ToList();

                Console.WriteLine($"[ListarCartoesDisponiveisHandler] ? {resultado.Count} cartões disponveis");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        cartoes = resultado,
                        total = resultado.Count
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ListarCartoesDisponiveisHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId,
                    "LISTAR_CARTOES_ERROR"
                );
            }
        }
    }
}
