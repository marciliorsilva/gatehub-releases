using comandasXml.IPC;
using comandasXml.Services.ComandaServices;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Comandas
{
    /// <summary>
    /// Handler para consultar comanda atravs de QR Code.
    /// Retorna informações da comanda e do QR Code associado.
    /// </summary>
    public class ConsultarComandaQrCodeHandler : IIPCHandler
    {
        private readonly ComandaQrCodeService _comandaQrCodeService;
        private readonly ComandaCoreService _comandaCoreService;

        public string ActionName => IPCActions.CONSULTAR_COMANDA_QRCODE;

        public ConsultarComandaQrCodeHandler(
            ComandaQrCodeService comandaQrCodeService,
            ComandaCoreService comandaCoreService)
        {
            _comandaQrCodeService = comandaQrCodeService;
            _comandaCoreService = comandaCoreService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;

                // Pode consultar por código único ou token de sessão
                string? codigoUnico = null;
                string? tokenSessao = null;

                if (dataElement.TryGetProperty("codigoUnico", out var codigoElement))
                {
                    codigoUnico = codigoElement.GetString();
                }

                if (dataElement.TryGetProperty("tokenSessao", out var tokenElement))
                {
                    tokenSessao = tokenElement.GetString();
                }

                if (string.IsNullOrEmpty(codigoUnico) && string.IsNullOrEmpty(tokenSessao))
                {
                    throw new ArgumentException("Informe o código do QR Code ou token de sessão");
                }

                Console.WriteLine($"[ConsultarComandaQrCodeHandler] Consultando QR Code...");

                // Buscar QR Code
                Models.QrCode? qrCode = null;

                if (!string.IsNullOrEmpty(codigoUnico))
                {
                    qrCode = await _comandaQrCodeService.ObterPorCodigoAsync(codigoUnico);
                }
                else if (!string.IsNullOrEmpty(tokenSessao))
                {
                    qrCode = await _comandaQrCodeService.ValidarTokenSessaoAsync(tokenSessao);
                }

                if (qrCode == null)
                {
                    throw new InvalidOperationException("QR Code não encontrado");
                }

                // Buscar comanda associada
                var comanda = await _comandaCoreService.ObterPorIdAsync(qrCode.ComandaId);

                // Verificar validade
                bool estaValido = qrCode.EstaValido();

                Console.WriteLine($"[ConsultarComandaQrCodeHandler] ? QR Code encontrado (vlido: {estaValido})");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        qrCode = new
                        {
                            qrCode.Id,
                            qrCode.CodigoUnico,
                            qrCode.UrlAcesso,
                            Tipo = qrCode.Tipo.ToString(),
                            qrCode.TokenSessao,
                            qrCode.ExpiraEm,
                            qrCode.UsoUnico,
                            qrCode.Ativo,
                            qrCode.TotalEscaneamentos,
                            qrCode.UltimoEscaneamento,
                            qrCode.ComandaId,
                            estaValido
                        },
                        comanda = comanda != null ? new
                        {
                            comanda.Id,
                            comanda.Numero,
                            comanda.StatusAtual,
                            comanda.ValorConsumo
                        } : null
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ConsultarComandaQrCodeHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId,
                    "CONSULTAR_QRCODE_ERROR"
                );
            }
        }
    }
}
