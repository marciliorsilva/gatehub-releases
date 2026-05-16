using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Monitoramento
{
    /// <summary>
    /// Handler para marcar alerta como resolvido
    /// </summary>
    public class MarcarAlertaResolvidoHandler : IIPCHandler
    {
        private readonly ComandaMonitoramentoService _monitoramentoService;

        public string ActionName => IPCActions.MARCAR_ALERTA_RESOLVIDO;

        public MarcarAlertaResolvidoHandler(ComandaMonitoramentoService monitoramentoService)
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

                Console.WriteLine($"[MarcarAlertaResolvidoHandler] Marcando alerta {alertaId} como resolvido...");

                bool sucesso = _monitoramentoService.MarcarComoResolvido(alertaId);

                if (!sucesso)
                {
                    throw new InvalidOperationException("Alerta não encontrado");
                }

                Console.WriteLine($"[MarcarAlertaResolvidoHandler] ? Alerta resolvido");

                return IPCResponse.CreateSuccess(
                    new { alertaId, resolvido = true },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MarcarAlertaResolvidoHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId, "MARCAR_RESOLVIDO_ERROR");
            }
        }
    }
}
