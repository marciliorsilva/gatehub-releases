using comandasXml.IPC;
using comandasXml.Services;
using comandasXml.Services.ComandaServices;
using comandasXml.Services.Realtime;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Comandas
{
    public class AbrirComandaCartaoHandler : IIPCHandler
    {
        private readonly ComandaFisicaService _comandaFisicaService;
        private readonly AppSettingsService _appSettingsService;
        private readonly IRealtimeNotificationService _realtimeService;

        public string ActionName => IPCActions.ABRIR_COMANDA_CARTÃO;

        public AbrirComandaCartaoHandler(
            ComandaFisicaService comandaFisicaService,
            AppSettingsService appSettingsService,
            IRealtimeNotificationService? realtimeService = null)
        {
            _comandaFisicaService = comandaFisicaService;
            _appSettingsService = appSettingsService;
            _realtimeService = realtimeService ?? new NullRealtimeNotificationService();
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;

                int numeroCartao = dataElement.GetProperty("numeroCartao").GetInt32();
                int usuarioId = dataElement.GetProperty("usuarioId").GetInt32();

                if (numeroCartao < 0 || numeroCartao > 999)
                    throw new ArgumentException("Numero do cartao deve estar entre 0 e 999");

                if (usuarioId <= 0)
                    throw new ArgumentException("ID do usuario invalido");

                Console.WriteLine($"[AbrirComandaCartaoHandler] Abrindo comanda pelo cartao #{numeroCartao:D3}...");

                // Verificar se pasta XML está configurada antes de registrar no banco
                var (xmlConfigSuccess, pastaXmlVerif, _) = await _appSettingsService.GetXmlFolderPathAsync();
                if (!xmlConfigSuccess || string.IsNullOrWhiteSpace(pastaXmlVerif))
                {
                    Console.WriteLine($"[AbrirComandaCartaoHandler] Pasta XML nao configurada. Operacao bloqueada.");
                    return IPCResponse.CreateError(
                        "A pasta de rede para salvar os XMLs nao esta configurada. Entre em contato com o Administrador.",
                        message.RequestId,
                        "XML_PATH_NOT_CONFIGURED"
                    );
                }

                var usoId = await _comandaFisicaService.BloquearPorCartaoAsync(numeroCartao, usuarioId);
                var cartao = await _comandaFisicaService.ObterPorNumeroAsync(numeroCartao);

                Console.WriteLine($"[AbrirComandaCartaoHandler] Comanda aberta - Uso ID: {usoId}");
                LoggerService.Operational("Terminal", $"Bloqueio: cartão #{numeroCartao:D3} pelo usuário {usuarioId} (usoId={usoId})");

                _realtimeService.NotifyComandaStatusChanged(cartao!.ComandaId, numeroCartao, "BLOQUEADA", "cartao");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        usoId,
                        cartao = new
                        {
                            cartao!.Id,
                            cartao.NumeroCartao,
                            cartao.CodigoBarras,
                            cartao.ComandaId
                        },
                        mensagem = $"Comanda do cartao #{numeroCartao:D3} aberta com sucesso"
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AbrirComandaCartaoHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId,
                    "ABRIR_CARTÃO_ERROR"
                );
            }
        }
    }
}
