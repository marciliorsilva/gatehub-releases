using comandasXml.IPC;
using comandasXml.Services.ComandaServices;

namespace comandasXml.IPC.Handlers.Comandas
{
    /// <summary>
    /// Handler para listar todas as comandas (bloqueadas e liberadas).
    /// Retorna comandas ordenadas por número.
    /// </summary>
    public class ListarTodasComandasHandler : IIPCHandler
    {
        private readonly ComandaFisicaService _comandaFisicaService;

        public string ActionName => "listarTodasComandas";

        public ListarTodasComandasHandler(ComandaFisicaService comandaFisicaService)
        {
            _comandaFisicaService = comandaFisicaService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine($"[ListarTodasComandasHandler] Listando todas as comandas...");

                var cartoes = await _comandaFisicaService.ListarTodasAsync();

                var resultado = cartoes.Select(c => new
                {
                    c.Id,
                    c.NumeroCartao,
                    c.CodigoBarras,
                    c.Descricao,
                    c.ComandaId,
                    c.ValorConsumo,
                    c.HoraBloqueio,
                    c.BloqueadoPor,
                    c.Status,
                    TempoEmUsoMinutos = (int)(c.TempoEmUso?.TotalMinutes ?? 0)
                }).ToList();

                Console.WriteLine($"[ListarTodasComandasHandler] ✓ {resultado.Count} comandas listadas");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        comandas = resultado,
                        total = resultado.Count,
                        bloqueadas = resultado.Count(c => c.Status == "BLOQUEADA"),
                        liberadas = resultado.Count(c => c.Status == "LIBERADA")
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ListarTodasComandasHandler] ✗ Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId,
                    "LISTAR_TODAS_COMANDAS_ERROR"
                );
            }
        }
    }
}
