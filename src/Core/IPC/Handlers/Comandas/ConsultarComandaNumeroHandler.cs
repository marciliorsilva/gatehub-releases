using comandasXml.IPC;
using comandasXml.Services.ComandaServices;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Comandas
{
    /// <summary>
    /// Handler para consultar comanda diretamente pelo número.
    /// Usado não terminal de saída para buscar comanda pelo número digitado.
    /// </summary>
    public class ConsultarComandaNumeroHandler : IIPCHandler
    {
        private readonly ComandaCoreService _comandaCoreService;

        public string ActionName => IPCActions.CONSULTAR_COMANDA_NUMERO;

        public ConsultarComandaNumeroHandler(ComandaCoreService comandaCoreService)
        {
            _comandaCoreService = comandaCoreService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;

                // Parâmetro obrigatório: número da comanda
                if (!dataElement.TryGetProperty("numeroComanda", out var numeroElement))
                {
                    throw new ArgumentException("Informe o número da comanda");
                }

                int numeroComanda = numeroElement.GetInt32();

                Console.WriteLine($"[ConsultarComandaNumeroHandler] Consultando comanda #{numeroComanda:D3}...");

                // Buscar comanda pelo número
                var comanda = await _comandaCoreService.ObterPorNumeroAsync(numeroComanda);

                if (comanda == null)
                {
                    Console.WriteLine($"[ConsultarComandaNumeroHandler] ! Comanda #{numeroComanda:D3} não encontrada");
                    return IPCResponse.CreateError(
                        $"Comanda #{numeroComanda:D3} não encontrada",
                        message.RequestId,
                        "COMANDA_NAO_ENCONTRADA"
                    );
                }

                Console.WriteLine($"[ConsultarComandaNumeroHandler] OK Comanda #{numeroComanda:D3} encontrada - Status: {comanda.StatusAtual}");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        comanda = new
                        {
                            comanda.Id,
                            comanda.Numero,
                            comanda.StatusAtual,
                            comanda.TipoOrigem,
                            comanda.OrigemId,
                            comanda.ValorConsumo,
                            comanda.Ativo,
                            comanda.CriadoEm,
                            comanda.AtualizadoEm
                        },
                        jaLiberada = comanda.StatusAtual == "LIBERADA",
                        mensagem = comanda.StatusAtual == "LIBERADA"
                            ? $"A comanda #{numeroComanda:D3} já está liberada"
                            : $"Comanda #{numeroComanda:D3} encontrada - Em uso"
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ConsultarComandaNumeroHandler] ERRO: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId,
                    "CONSULTAR_COMANDA_ERROR"
                );
            }
        }
    }
}
