using comandasXml.IPC;
using comandasXml.Services.ComandaServices;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Comandas
{
    /// <summary>
    /// Handler para abrir/bloquear comanda atravs de QR Code.
    /// Recebe o código único do QR Code e bloqueia a comanda associada.
    /// </summary>
    public class AbrirComandaQrCodeHandler : IIPCHandler
    {
        private readonly ComandaQrCodeService _comandaQrCodeService;

        public string ActionName => IPCActions.ABRIR_COMANDA_QRCODE;

        public AbrirComandaQrCodeHandler(ComandaQrCodeService comandaQrCodeService)
        {
            _comandaQrCodeService = comandaQrCodeService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;

                // Parmetros obrigatrios
                string codigoUnico = dataElement.GetProperty("codigoUnico").GetString()
                    ?? throw new ArgumentException("Código do QR Code  obrigatrio");
                int usuarioId = dataElement.GetProperty("usuarioId").GetInt32();

                if (string.IsNullOrWhiteSpace(codigoUnico))
                {
                    throw new ArgumentException("Código do QR Code não pode ser vazio");
                }

                if (usuarioId <= 0)
                {
                    throw new ArgumentException("ID do usurio inválido");
                }

                Console.WriteLine($"[AbrirComandaQrCodeHandler] Abrindo comanda pelo QR Code...");

                // Bloquear comanda atravs do QR Code
                var usoId = await _comandaQrCodeService.BloquearPorQrCodeAsync(codigoUnico, usuarioId);

                // Obter informações do QR Code para retornar
                var qrCode = await _comandaQrCodeService.ObterPorCodigoAsync(codigoUnico);

                Console.WriteLine($"[AbrirComandaQrCodeHandler] ? Comanda aberta - Uso ID: {usoId}");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        usoId,
                        qrCode = new
                        {
                            qrCode!.Id,
                            qrCode.CodigoUnico,
                            qrCode.UrlAcesso,
                            qrCode.Tipo,
                            qrCode.ComandaId,
                            qrCode.TotalEscaneamentos
                        },
                        mensagem = "Comanda aberta com sucesso via QR Code"
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AbrirComandaQrCodeHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId,
                    "ABRIR_QRCODE_ERROR"
                );
            }
        }
    }
}
