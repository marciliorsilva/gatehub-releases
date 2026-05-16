using comandasXml.IPC;
using comandasXml.Models;
using comandasXml.Services;
using comandasXml.Services.ComandaServices;
using comandasXml.Services.Realtime;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Comandas
{
    /// <summary>
    /// Handler para fechar/liberar comanda.
    /// Suporta fechamento por diferentes origens (cartão, mesa, QR Code) ou diretamente pelo ID.
    /// </summary>
    public class FecharComandaHandler : IIPCHandler
    {
        private readonly ComandaCoreService _comandaCoreService;
        private readonly ComandaFisicaService _comandaFisicaService;
        private readonly ComandaMesaService _comandaMesaService;
        private readonly ComandaQrCodeService _comandaQrCodeService;
        private readonly IRealtimeNotificationService _realtimeService;

        public string ActionName => IPCActions.FECHAR_COMANDA;

        public FecharComandaHandler(
            ComandaCoreService comandaCoreService,
            ComandaFisicaService comandaFisicaService,
            ComandaMesaService comandaMesaService,
            ComandaQrCodeService comandaQrCodeService,
            IRealtimeNotificationService? realtimeService = null)
        {
            _comandaCoreService = comandaCoreService;
            _comandaFisicaService = comandaFisicaService;
            _comandaMesaService = comandaMesaService;
            _comandaQrCodeService = comandaQrCodeService;
            _realtimeService = realtimeService ?? new NullRealtimeNotificationService();
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;

                // Parmetros obrigatrios
                int usuarioId = dataElement.GetProperty("usuarioId").GetInt32();

                if (usuarioId <= 0)
                {
                    throw new ArgumentException("ID do usurio inválido");
                }

                // Valor do consumo (opcional, padro 0)
                decimal valorConsumo = 0;
                if (dataElement.TryGetProperty("valorConsumo", out var valorElement))
                {
                    valorConsumo = valorElement.GetDecimal();
                }

                // Identificar o tipo de origem para fechamento
                string tipoOrigem = "id"; // padro
                if (dataElement.TryGetProperty("tipoOrigem", out var tipoElement))
                {
                    tipoOrigem = tipoElement.GetString()?.ToLower() ?? "id";
                }

                Console.WriteLine($"[FecharComandaHandler] Verificando comanda por {tipoOrigem}...");

                string mensagem;
                int comandaId;
                int numeroEvento = 0; // número visível (cartao/mesa) para o log realtime

                // Obter comandaId baseado não tipo de origem para verificar status
                switch (tipoOrigem)
                {
                    case "cartao":
                        int numeroCartao = dataElement.GetProperty("numeroCartao").GetInt32();
                        numeroEvento = numeroCartao;
                        var cartao = await _comandaFisicaService.ObterPorNumeroAsync(numeroCartao);
                        if (cartao == null)
                            throw new InvalidOperationException($"Cartão #{numeroCartao:D3} não encontrado");
                        comandaId = cartao.ComandaId;

                        try
                        {
                            await _comandaFisicaService.LiberarPorCartaoAsync(numeroCartao, usuarioId, valorConsumo);
                            mensagem = $"Comanda do cartão #{numeroCartao:D3} fechada com sucesso";
                        }
                        catch (InvalidOperationException ex) when (JaEstaLiberada(ex.Message))
                        {
                            return RespostaJaLiberada(comandaId, message.RequestId, $"A comanda do cartão #{numeroCartao:D3} já está liberada");
                        }
                        break;

                    case "mesa":
                        int numeroMesa = dataElement.GetProperty("numeroMesa").GetInt32();
                        numeroEvento = numeroMesa;
                        var mesa = await _comandaMesaService.ObterPorNumeroAsync(numeroMesa);
                        if (mesa == null)
                            throw new InvalidOperationException($"Mesa #{numeroMesa} não encontrada");
                        comandaId = mesa.ComandaId;

                        try
                        {
                            await _comandaMesaService.LiberarPorMesaAsync(numeroMesa, usuarioId, valorConsumo);
                            mensagem = $"Comanda da mesa '{mesa.Identificador}' fechada com sucesso";
                        }
                        catch (InvalidOperationException ex) when (JaEstaLiberada(ex.Message))
                        {
                            return RespostaJaLiberada(comandaId, message.RequestId, $"A comanda da mesa '{mesa.Identificador}' já está liberada");
                        }
                        break;

                    case "qrcode":
                        string codigoUnico = dataElement.GetProperty("codigoUnico").GetString()
                            ?? throw new ArgumentException("Código do QR Code é obrigatório");
                        var qrCode = await _comandaQrCodeService.ObterPorCodigoAsync(codigoUnico);
                        if (qrCode == null)
                            throw new InvalidOperationException($"QR Code '{codigoUnico}' não encontrado");
                        comandaId = qrCode.ComandaId;

                        try
                        {
                            await _comandaQrCodeService.LiberarPorQrCodeAsync(codigoUnico, usuarioId, valorConsumo);
                            mensagem = "Comanda fechada com sucesso via QR Code";
                        }
                        catch (InvalidOperationException ex) when (JaEstaLiberada(ex.Message))
                        {
                            return RespostaJaLiberada(comandaId, message.RequestId, "A comanda do QR Code já está liberada");
                        }
                        break;

                    case "id":
                    default:
                        comandaId = dataElement.GetProperty("comandaId").GetInt32();

                        try
                        {
                            await _comandaCoreService.LiberarAsync(comandaId, usuarioId, valorConsumo);
                            mensagem = $"Comanda #{comandaId} fechada com sucesso";
                        }
                        catch (InvalidOperationException ex) when (JaEstaLiberada(ex.Message))
                        {
                            return RespostaJaLiberada(comandaId, message.RequestId, $"A comanda #{comandaId} já está liberada");
                        }
                        break;
                }

                Console.WriteLine($"[FecharComandaHandler] OK {mensagem} - Valor: R$ {valorConsumo:F2}");
                LoggerService.Operational("Terminal", $"Liberação: comanda {comandaId} via {tipoOrigem} pelo usuário {usuarioId} (R$ {valorConsumo:F2})");

                // Notificar demais maquinas na rede (fire-and-forget, experimental)
                _realtimeService.NotifyComandaStatusChanged(comandaId, numeroEvento, "LIBERADA", tipoOrigem);

                return IPCResponse.CreateSuccess(
                    new
                    {
                        comandaId,
                        jaLiberada = false,
                        valorConsumo,
                        mensagem
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FecharComandaHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId,
                    "FECHAR_COMANDA_ERROR"
                );
            }
        }

        private static bool JaEstaLiberada(string mensagemErro) =>
            mensagemErro.Contains("não está em uso", StringComparison.OrdinalIgnoreCase) ||
            mensagemErro.Contains("nao esta em uso", StringComparison.OrdinalIgnoreCase) ||
            mensagemErro.Contains("já está liberada", StringComparison.OrdinalIgnoreCase);

        private static IPCResponse RespostaJaLiberada(int comandaId, string requestId, string mensagem)
        {
            Console.WriteLine($"[FecharComandaHandler] Comanda {comandaId} já estava liberada por outra estação.");
            return IPCResponse.CreateSuccess(
                new { comandaId, jaLiberada = true, mensagem },
                requestId
            );
        }
    }
}
