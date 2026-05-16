using comandasXml.IPC;
using comandasXml.Services.ComandaServices;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Comandas
{
    /// <summary>
    /// Handler para listar cartões físicos em uso (bloqueados).
    /// Retorna cartões cujas comandas estão bloqueadas com informações adicionais.
    /// Pode filtrar por operador (usuarioId) para mostrar apenas os cartões bloqueados pelo operador logado.
    /// </summary>
    public class ListarCartoesEmUsoHandler : IIPCHandler
    {
        private readonly ComandaFisicaService _comandaFisicaService;

        public string ActionName => IPCActions.LISTAR_CARTOES_EM_USO;

        public ListarCartoesEmUsoHandler(ComandaFisicaService comandaFisicaService)
        {
            _comandaFisicaService = comandaFisicaService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                // Extrair parâmetro opcional usuarioId para filtrar apenas cartões do operador
                int? usuarioId = null;
                if (message.Data != null)
                {
                    var dataElement = (JsonElement)message.Data;
                    if (dataElement.TryGetProperty("usuarioId", out var usuarioIdElement) && 
                        usuarioIdElement.ValueKind == JsonValueKind.Number)
                    {
                        usuarioId = usuarioIdElement.GetInt32();
                    }
                }

                Console.WriteLine($"[ListarCartoesEmUsoHandler] Listando cartões em uso... (usuarioId: {usuarioId?.ToString() ?? "todos"})");

                var cartoes = await _comandaFisicaService.ListarEmUsoAsync(usuarioId);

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
                    TempoEmUsoMinutos = (int)(c.TempoEmUso?.TotalMinutes ?? 0)
                }).ToList();

                Console.WriteLine($"[ListarCartoesEmUsoHandler] ✓ {resultado.Count} cartões em uso");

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
                Console.WriteLine($"[ListarCartoesEmUsoHandler] ✗ Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId,
                    "LISTAR_CARTOES_EM_USO_ERROR"
                );
            }
        }
    }
}
