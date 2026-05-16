using comandasXml.IPC;
using comandasXml.Services;
using comandasXml.Models;

namespace comandasXml.IPC.Handlers.Monitoramento
{
    /// <summary>
    /// Handler para obter estatsticas do monitoramento
    /// </summary>
    public class GetEstatisticasMonitoramentoHandler : IIPCHandler
    {
        private readonly ComandaMonitoramentoService _monitoramentoService;

        public string ActionName => IPCActions.GET_ESTATISTICAS_MONITORAMENTO;

        public GetEstatisticasMonitoramentoHandler(ComandaMonitoramentoService monitoramentoService)
        {
            _monitoramentoService = monitoramentoService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine($"[GetEstatisticasMonitoramentoHandler] Obtendo estatsticas...");

                // Forar verificação para ter dados atualizados
                var estatisticas = await _monitoramentoService.ForcarVerificacaoAsync();

                Console.WriteLine($"[GetEstatisticasMonitoramentoHandler] ? Estatsticas obtidas");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        estatisticas.TotalAlertas,
                        estatisticas.AlertasAtivos,
                        estatisticas.AlertasCriticos,
                        estatisticas.ComandasAbertas,
                        estatisticas.MesasOcupadas,
                        estatisticas.ValorTotalAberto,
                        estatisticas.OcupacaoPercentual,
                        estatisticas.UúltimaVerificacao
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetEstatisticasMonitoramentoHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId, "GET_ESTATISTICAS_ERROR");
            }
        }
    }
}
