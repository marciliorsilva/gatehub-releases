using comandasXml.IPC;
using comandasXml.Services.ComandaServices;

namespace comandasXml.IPC.Handlers.Comandas
{
    /// <summary>
    /// Handler para listar mesas disponveis.
    /// Retorna mesas ativas que não esto em uso.
    /// </summary>
    public class ListarMesasDisponiveisHandler : IIPCHandler
    {
        private readonly ComandaMesaService _comandaMesaService;

        public string ActionName => IPCActions.LISTAR_MESAS_DISPONIVEIS;

        public ListarMesasDisponiveisHandler(ComandaMesaService comandaMesaService)
        {
            _comandaMesaService = comandaMesaService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine($"[ListarMesasDisponiveisHandler] Listando mesas disponveis...");

                var mesas = await _comandaMesaService.ListarDisponiveisAsync();

                var resultado = mesas.Select(m => new
                {
                    m.Id,
                    m.Identificador,
                    m.NumeroMesa,
                    m.Setor,
                    m.Capacidade,
                    m.Descricao,
                    m.ComandaId
                }).ToList();

                Console.WriteLine($"[ListarMesasDisponiveisHandler] ? {resultado.Count} mesas disponveis");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        mesas = resultado,
                        total = resultado.Count
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ListarMesasDisponiveisHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId,
                    "LISTAR_MESAS_ERROR"
                );
            }
        }
    }
}
