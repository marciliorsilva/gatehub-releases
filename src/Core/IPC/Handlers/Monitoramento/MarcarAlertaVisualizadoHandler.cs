using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Monitoramento
{
    /// <summary>
    /// Handler para marcar alerta como visualizado
    /// </summary>
    public class MarcarAlertaVisualizadoHandler : IIPCHandler
    {
        private readonly ComandaMonitoramentoService _monitoramentoService;

        public string ActionName => IPCActions.MARCAR_ALERTA_VISUALIZADO;

        public MarcarAlertaVisualizadoHandler(ComandaMonitoramentoService monitoramentoService)
        {
            _monitoramentoService = monitoramentoService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;
                string alertaId = dataElement.GetProperty("alertaId").GetString()
                    ?? throw new ArgumentException("ID do alerta  obrigatrio");

                Console.WriteLine($"[MarcarAlertaVisualizadoHandler] Marcando alerta {alertaId} como visualizado...");

                bool sucesso = _monitoramentoService.MarcarComoVisualizado(alertaId);

                if (!sucesso)
                {
                    throw new InvalidOperationException("Alerta não encontrado");
                }

                Console.WriteLine($"[MarcarAlertaVisualizadoHandler] ? Alerta marcado como visualizado");

                return IPCResponse.CreateSuccess(
                    new { alertaId, visualizado = true },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MarcarAlertaVisualizadoHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId, "MARCAR_VISUALIZADO_ERROR");
            }
        }
    }
}
