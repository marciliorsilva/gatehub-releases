using comandasXml.IPC;
using comandasXml.Models;
using comandasXml.Services.ComandaServices;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Comandas
{
    /// <summary>
    /// Handler para vincular uma origem (cartão, mesa ou QR Code) a uma comanda existente.
    /// Permite associar diferentes tipos de identificao  comanda.
    /// </summary>
    public class VincularOrigemHandler : IIPCHandler
    {
        private readonly ComandaCoreService _comandaCoreService;
        private readonly ComandaFisicaService _comandaFisicaService;
        private readonly ComandaMesaService _comandaMesaService;
        private readonly ComandaQrCodeService _comandaQrCodeService;

        public string ActionName => IPCActions.VINCULAR_ORIGEM;

        public VincularOrigemHandler(
            ComandaCoreService comandaCoreService,
            ComandaFisicaService comandaFisicaService,
            ComandaMesaService comandaMesaService,
            ComandaQrCodeService comandaQrCodeService)
        {
            _comandaCoreService = comandaCoreService;
            _comandaFisicaService = comandaFisicaService;
            _comandaMesaService = comandaMesaService;
            _comandaQrCodeService = comandaQrCodeService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;

                // Parmetros obrigatrios
                int comandaId = dataElement.GetProperty("comandaId").GetInt32();
                string tipoOrigem = dataElement.GetProperty("tipoOrigem").GetString()?.ToLower()
                    ?? throw new ArgumentException("Tipo de origem  obrigatrio");

                if (comandaId <= 0)
                {
                    throw new ArgumentException("ID da comanda inválido");
                }

                Console.WriteLine($"[VincularOrigemHandler] Vinculando origem '{tipoOrigem}'  comanda {comandaId}...");

                object resultado;
                string mensagem;

                switch (tipoOrigem)
                {
                    case "cartao":
                        int numeroCartao = dataElement.GetProperty("numeroCartao").GetInt32();
                        
                        string? descricaoCartao = null;
                        if (dataElement.TryGetProperty("descricao", out var descCartaoElement))
                        {
                            descricaoCartao = descCartaoElement.GetString();
                        }

                        var cartao = await _comandaFisicaService.CriarCartaoAsync(comandaId, numeroCartao, descricaoCartao);
                        
                        resultado = new
                        {
                            tipo = "cartao",
                            cartao = new
                            {
                                cartao.Id,
                                cartao.NumeroCartao,
                                cartao.CodigoBarras,
                                cartao.ComandaId
                            }
                        };
                        mensagem = $"Cartão #{numeroCartao:D3} vinculado  comanda {comandaId}";
                        break;

                    case "mesa":
                        int numeroMesa = dataElement.GetProperty("numeroMesa").GetInt32();
                        
                        string? identificador = null;
                        if (dataElement.TryGetProperty("identificador", out var identElement))
                        {
                            identificador = identElement.GetString();
                        }

                        string? setor = null;
                        if (dataElement.TryGetProperty("setor", out var setorElement))
                        {
                            setor = setorElement.GetString();
                        }

                        int capacidade = 4;
                        if (dataElement.TryGetProperty("capacidade", out var capElement))
                        {
                            capacidade = capElement.GetInt32();
                        }

                        string? descricaoMesa = null;
                        if (dataElement.TryGetProperty("descricao", out var descMesaElement))
                        {
                            descricaoMesa = descMesaElement.GetString();
                        }

                        var mesa = await _comandaMesaService.CriarMesaAsync(
                            comandaId, numeroMesa, identificador, setor, capacidade, descricaoMesa);
                        
                        resultado = new
                        {
                            tipo = "mesa",
                            mesa = new
                            {
                                mesa.Id,
                                mesa.Identificador,
                                mesa.NumeroMesa,
                                mesa.Setor,
                                mesa.Capacidade,
                                mesa.ComandaId
                            }
                        };
                        mensagem = $"Mesa '{mesa.Identificador}' vinculada  comanda {comandaId}";
                        break;

                    case "qrcode":
                        TipoQrCode tipoQrCode = TipoQrCode.Avulso;
                        if (dataElement.TryGetProperty("tipoQrCode", out var tipoQrElement))
                        {
                            var tipoQrStr = tipoQrElement.GetString()?.ToLower();
                            tipoQrCode = tipoQrStr == "fixo" ? TipoQrCode.Fixo : TipoQrCode.Avulso;
                        }

                        int? mesaId = null;
                        if (dataElement.TryGetProperty("mesaId", out var mesaIdElement))
                        {
                            mesaId = mesaIdElement.GetInt32();
                        }

                        DateTime? expiraEm = null;
                        if (dataElement.TryGetProperty("expiraEm", out var expiraElement))
                        {
                            expiraEm = expiraElement.GetDateTime();
                        }

                        bool usoUnico = false;
                        if (dataElement.TryGetProperty("usoUnico", out var usoUnicoElement))
                        {
                            usoUnico = usoUnicoElement.GetBoolean();
                        }

                        string? descricaoQr = null;
                        if (dataElement.TryGetProperty("descricao", out var descQrElement))
                        {
                            descricaoQr = descQrElement.GetString();
                        }

                        var qrCode = await _comandaQrCodeService.CriarQrCodeAsync(
                            comandaId, tipoQrCode, mesaId, expiraEm, usoUnico, descricaoQr);
                        
                        resultado = new
                        {
                            tipo = "qrcode",
                            qrCode = new
                            {
                                qrCode.Id,
                                qrCode.CodigoUnico,
                                qrCode.UrlAcesso,
                                Tipo = qrCode.Tipo.ToString(),
                                qrCode.ExpiraEm,
                                qrCode.UsoUnico,
                                qrCode.ComandaId
                            }
                        };
                        mensagem = $"QR Code vinculado  comanda {comandaId}";
                        break;

                    default:
                        throw new ArgumentException($"Tipo de origem '{tipoOrigem}' não suportado. Use: cartao, mesa ou qrcode");
                }

                Console.WriteLine($"[VincularOrigemHandler] ? {mensagem}");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        comandaId,
                        origem = resultado,
                        mensagem
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[VincularOrigemHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId,
                    "VINCULAR_ORIGEM_ERROR"
                );
            }
        }
    }
}
