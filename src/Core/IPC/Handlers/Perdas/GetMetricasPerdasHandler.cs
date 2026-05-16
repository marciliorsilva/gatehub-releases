using comandasXml.IPC;
using comandasXml.Services;

namespace comandasXml.IPC.Handlers.Perdas
{
    /// <summary>
    /// Handler para obter mtricas de perdas para o dashboard
    /// </summary>
    public class GetMetricasPerdasHandler : IIPCHandler
    {
        private readonly PerdaCancelamentoService _perdaService;

        public string ActionName => IPCActions.GET_METRICAS_PERDAS;

        public GetMetricasPerdasHandler(PerdaCancelamentoService perdaService)
        {
            _perdaService = perdaService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine($"[GetMetricasPerdasHandler] Obtendo mtricas de perdas...");

                var metricas = await _perdaService.ObterMetricasAsync();

                Console.WriteLine($"[GetMetricasPerdasHandler] ? Mtricas obtidas");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        // Totais gerais
                        metricas.TotalPerdasHoje,
                        metricas.TotalPerdasSemana,
                        metricas.TotalPerdasMes,
                        metricas.TotalPerdasAno,
                        metricas.QuantidadePerdasHoje,
                        metricas.QuantidadePerdasMes,

                        // Percentuais
                        metricas.PercentualPerdasFaturamento,
                        metricas.VariacaoMesAnterior,
                        metricas.TicketMedioPerda,

                        // Pendentes
                        metricas.PendenteAprovacao,

                        // Por tipo
                        perdasPorTipo = metricas.PerdasPorTipo.Select(p => new
                        {
                            Tipo = p.Tipo.ToString(),
                            TipoCodigo = (int)p.Tipo,
                            p.NomeTipo,
                            p.ValorTotal,
                            p.Quantidade,
                            p.Percentual
                        }),

                        // Por operador
                        perdasPorOperador = metricas.PerdasPorOperador.Select(p => new
                        {
                            p.UsuarioId,
                            p.NomeUsuario,
                            p.ValorTotal,
                            p.Quantidade,
                            p.Percentual
                        }),

                        // Top produtos
                        topProdutosPerda = metricas.TopProdutosPerda.Select(p => new
                        {
                            p.ProdutoId,
                            p.NomeProduto,
                            p.CodigoProduto,
                            p.ValorTotal,
                            p.Quantidade,
                            p.Ocorrencias
                        }),

                        // Por dia (últimos 30 dias)
                        perdasPorDia = metricas.PerdasPorDia.Select(p => new
                        {
                            Data = p.Data.ToString("yyyy-MM-dd"),
                            p.DiaSemana,
                            p.ValorTotal,
                            p.Quantidade
                        }),

                        // Por turno
                        perdasPorTurno = metricas.PerdasPorTurno.Select(p => new
                        {
                            p.Turno,
                            p.ValorTotal,
                            p.Quantidade,
                            p.Percentual
                        })
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetMetricasPerdasHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId, "GET_METRICAS_PERDAS_ERROR");
            }
        }
    }
}
