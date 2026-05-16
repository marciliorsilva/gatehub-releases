using comandasXml.IPC;
using comandasXml.Services;
using comandasXml.Models;
using comandasXml.Models.Enums;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Perdas
{
    /// <summary>
    /// Handler para listar perdas com filtros
    /// </summary>
    public class ListarPerdasHandler : IIPCHandler
    {
        private readonly PerdaCancelamentoService _perdaService;

        public string ActionName => IPCActions.LISTAR_PERDAS;

        public ListarPerdasHandler(PerdaCancelamentoService perdaService)
        {
            _perdaService = perdaService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var filtro = new FiltroPerdas();

                if (message.Data != null)
                {
                    var dataElement = (JsonElement)message.Data;

                    if (dataElement.TryGetProperty("dataInicio", out var dataInicio))
                        filtro.DataInicio = dataInicio.GetDateTime();

                    if (dataElement.TryGetProperty("dataFim", out var dataFim))
                        filtro.DataFim = dataFim.GetDateTime();

                    if (dataElement.TryGetProperty("tipo", out var tipo))
                        filtro.Tipo = (TipoPerda)tipo.GetInt32();

                    if (dataElement.TryGetProperty("status", out var status))
                        filtro.Status = (StatusPerda)status.GetInt32();

                    if (dataElement.TryGetProperty("usuarioId", out var usuarioId))
                        filtro.UsuarioId = usuarioId.GetInt32();

                    if (dataElement.TryGetProperty("produtoId", out var produtoId))
                        filtro.ProdutoId = produtoId.GetInt32();

                    if (dataElement.TryGetProperty("comandaId", out var comandaId))
                        filtro.ComandaId = comandaId.GetInt32();

                    if (dataElement.TryGetProperty("valorMinimo", out var valorMin))
                        filtro.ValorMinimo = valorMin.GetDecimal();

                    if (dataElement.TryGetProperty("valorMaximo", out var valorMax))
                        filtro.ValorMaximo = valorMax.GetDecimal();

                    if (dataElement.TryGetProperty("turno", out var turno))
                        filtro.Turno = turno.GetString();

                    if (dataElement.TryGetProperty("pagina", out var pagina))
                        filtro.Pagina = pagina.GetInt32();

                    if (dataElement.TryGetProperty("itensPorPagina", out var itens))
                        filtro.ItensPorPagina = itens.GetInt32();
                }

                Console.WriteLine($"[ListarPerdasHandler] Listando perdas...");

                var resultado = await _perdaService.ListarAsync(filtro);

                Console.WriteLine($"[ListarPerdasHandler] ? {resultado.TotalRegistros} registros encontrados");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        registros = resultado.Registros.Select(r => new
                        {
                            r.Id,
                            Tipo = r.Tipo.ToString(),
                            TipoCodigo = (int)r.Tipo,
                            Status = r.Status.ToString(),
                            StatusCodigo = (int)r.Status,
                            r.Motivo,
                            r.Descricao,
                            r.Valor,
                            r.Quantidade,
                            r.ComandaId,
                            r.NumeroComanda,
                            r.ProdutoId,
                            r.NomeProduto,
                            r.CodigoProduto,
                            r.UsuarioRegistroId,
                            r.NomeUsuarioRegistro,
                            r.CriadoEm,
                            r.UsuarioAprovacaoId,
                            r.NomeUsuarioAprovacao,
                            r.ProcessadoEm,
                            r.JustificativaAprovacao,
                            r.Turno,
                            r.ReferenciaExterna
                        }),
                        resultado.TotalRegistros,
                        resultado.TotalPaginas,
                        resultado.PaginaAtual,
                        resultado.ValorTotalFiltrado
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ListarPerdasHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId, "LISTAR_PERDAS_ERROR");
            }
        }
    }
}
