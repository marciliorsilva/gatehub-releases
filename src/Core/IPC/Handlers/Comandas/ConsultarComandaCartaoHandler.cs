using comandasXml.IPC;
using comandasXml.Services.ComandaServices;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Comandas
{
    /// <summary>
    /// Handler para consultar comanda atravs de cartão físico.
    /// Retorna informações da comanda e do cartão associado.
    /// </summary>
    public class ConsultarComandaCartaoHandler : IIPCHandler
    {
        private readonly ComandaFisicaService _comandaFisicaService;
        private readonly ComandaCoreService _comandaCoreService;

        public string ActionName => IPCActions.CONSULTAR_COMANDA_CARTÃO;

        public ConsultarComandaCartaoHandler(
            ComandaFisicaService comandaFisicaService,
            ComandaCoreService comandaCoreService)
        {
            _comandaFisicaService = comandaFisicaService;
            _comandaCoreService = comandaCoreService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine($"[ConsultarComandaCartaoHandler] ========================================");
                Console.WriteLine($"[ConsultarComandaCartaoHandler] Handler chamado!");
                Console.WriteLine($"[ConsultarComandaCartaoHandler] RequestId: {message.RequestId}");
                Console.WriteLine($"[ConsultarComandaCartaoHandler] Data: {message.Data}");

                var dataElement = (JsonElement)message.Data!;

                // Pode consultar por número ou código de barras
                int? numeroCartao = null;
                string? codigoBarras = null;

                if (dataElement.TryGetProperty("numeroCartao", out var numeroElement))
                {
                    numeroCartao = numeroElement.GetInt32();
                    Console.WriteLine($"[ConsultarComandaCartaoHandler] numeroCartao extrado: {numeroCartao}");
                }

                if (dataElement.TryGetProperty("codigoBarras", out var codigoElement))
                {
                    codigoBarras = codigoElement.GetString();
                    Console.WriteLine($"[ConsultarComandaCartaoHandler] codigoBarras extrado: {codigoBarras}");
                }

                if (!numeroCartao.HasValue && string.IsNullOrEmpty(codigoBarras))
                {
                    throw new ArgumentException("Informe o número do cartão ou código de barras");
                }

                Console.WriteLine($"[ConsultarComandaCartaoHandler] Consultando cartão #{numeroCartao} não BANCO DE DADOS...");

                // Buscar carto
                var cartao = numeroCartao.HasValue
                    ? await _comandaFisicaService.ObterPorNumeroAsync(numeroCartao.Value)
                    : await _comandaFisicaService.ObterPorCodigoBarrasAsync(codigoBarras!);

                Console.WriteLine($"[ConsultarComandaCartaoHandler] Resultado da consulta: {(cartao != null ? $"Cartão ID={cartao.Id}" : "NULL")}");

                if (cartao == null)
                {
                    var cartaoInfo = numeroCartao.HasValue ? $"#{numeroCartao.Value:D3}" : codigoBarras;
                    Console.WriteLine($"[ConsultarComandaCartaoHandler] ? Cartão {cartaoInfo} NO ENCONTRADO não banco!");
                    Console.WriteLine($"[ConsultarComandaCartaoHandler] Retornando ERRO...");
                    return IPCResponse.CreateError(
                        $"Cartão {cartaoInfo} não encontrado",
                        message.RequestId,
                        "CARTÃO_NAO_ENCONTRADO"
                    );
                }

                // Buscar comanda associada
                Console.WriteLine($"[ConsultarComandaCartaoHandler] Buscando comanda ID={cartao.ComandaId}...");
                var comanda = await _comandaCoreService.ObterPorIdAsync(cartao.ComandaId);
                Console.WriteLine($"[ConsultarComandaCartaoHandler] Comanda encontrada: {(comanda != null ? $"Status={comanda.StatusAtual}" : "NULL")}");

                // Verificar status da comanda
                bool jaLiberada = comanda?.StatusAtual == "LIBERADA";
                string mensagem = jaLiberada
                    ? $"O cartão #{cartao.NumeroCartao:D3} já está liberado"
                    : $"Cartão #{cartao.NumeroCartao:D3} encontrado - Em uso";

                Console.WriteLine($"[ConsultarComandaCartaoHandler] ? Cartão #{cartao.NumeroCartao:D3} - jaLiberada: {jaLiberada}");
                Console.WriteLine($"[ConsultarComandaCartaoHandler] Retornando SUCESSO...");
                Console.WriteLine($"[ConsultarComandaCartaoHandler] ========================================");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        cartao = new
                        {
                            cartao.Id,
                            cartao.NumeroCartao,
                            cartao.CodigoBarras,
                            cartao.Descricao,
                            cartao.Disponivel,
                            cartao.ComandaId
                        },
                        comanda = comanda != null ? new
                        {
                            comanda.Id,
                            comanda.Numero,
                            comanda.StatusAtual,
                            comanda.ValorConsumo,
                            comanda.CriadoEm,
                            comanda.AtualizadoEm
                        } : null,
                        jaLiberada,
                        mensagem
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ConsultarComandaCartaoHandler] ERRO: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId,
                    "CONSULTAR_CARTÃO_ERROR"
                );
            }
        }
    }
}
