using comandasXml.IPC;
using comandasXml.Services;
using comandasXml.Models;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Monitoramento
{
    /// <summary>
    /// Handler para obter alertas ativos do monitoramento
    /// </summary>
    public class GetAlertasAtivosHandler : IIPCHandler
    {
        private readonly ComandaMonitoramentoService _monitoramentoService;

        public string ActionName => IPCActions.GET_ALERTAS_ATIVOS;

        public GetAlertasAtivosHandler(ComandaMonitoramentoService monitoramentoService)
        {
            _monitoramentoService = monitoramentoService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine($"[GetAlertasAtivosHandler] Obtendo alertas ativos...");

                var alertas = _monitoramentoService.ObterAlertasAtivos();

                var resultado = alertas.Select(a => new
                {
                    a.Id,
                    Tipo = a.Tipo.ToString(),
                    Severidade = a.Severidade.ToString(),
                    a.Titulo,
                    a.Mensagem,
                    a.ComandaId,
                    a.NumeroComanda,
                    a.MesaId,
                    a.IdentificadorMesa,
                    a.Valor,
                    a.TempoMinutos,
                    a.CriadoEm,
                    a.Visualizado
                }).ToList();

                Console.WriteLine($"[GetAlertasAtivosHandler] ? {resultado.Count} alertas ativos");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        alertas = resultado,
                        total = resultado.Count
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetAlertasAtivosHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId, "GET_ALERTAS_ERROR");
            }
        }
    }
}
