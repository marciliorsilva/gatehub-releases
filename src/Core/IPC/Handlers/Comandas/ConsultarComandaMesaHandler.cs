using comandasXml.IPC;
using comandasXml.Services.ComandaServices;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Comandas
{
    /// <summary>
    /// Handler para consultar comanda atravs de mesa.
    /// Retorna informações da comanda e da mesa associada.
    /// </summary>
    public class ConsultarComandaMesaHandler : IIPCHandler
    {
        private readonly ComandaMesaService _comandaMesaService;
        private readonly ComandaCoreService _comandaCoreService;

        public string ActionName => IPCActions.CONSULTAR_COMANDA_MESA;

        public ConsultarComandaMesaHandler(
            ComandaMesaService comandaMesaService,
            ComandaCoreService comandaCoreService)
        {
            _comandaMesaService = comandaMesaService;
            _comandaCoreService = comandaCoreService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;

                // Pode consultar por número ou identificador
                int? numeroMesa = null;
                string? identificador = null;

                if (dataElement.TryGetProperty("numeroMesa", out var numeroElement))
                {
                    numeroMesa = numeroElement.GetInt32();
                }

                if (dataElement.TryGetProperty("identificador", out var identElement))
                {
                    identificador = identElement.GetString();
                }

                if (!numeroMesa.HasValue && string.IsNullOrEmpty(identificador))
                {
                    throw new ArgumentException("Informe o número da mesa ou identificador");
                }

                Console.WriteLine($"[ConsultarComandaMesaHandler] Consultando mesa...");

                // Buscar mesa
                var mesa = numeroMesa.HasValue
                    ? await _comandaMesaService.ObterPorNumeroAsync(numeroMesa.Value)
                    : await _comandaMesaService.ObterPorIdentificadorAsync(identificador!);

                if (mesa == null)
                {
                    throw new InvalidOperationException("Mesa não encontrada");
                }

                // Buscar comanda associada
                var comanda = await _comandaCoreService.ObterPorIdAsync(mesa.ComandaId);

                Console.WriteLine($"[ConsultarComandaMesaHandler] ? Mesa '{mesa.Identificador}' encontrada");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        mesa = new
                        {
                            mesa.Id,
                            mesa.Identificador,
                            mesa.NumeroMesa,
                            mesa.Setor,
                            mesa.Capacidade,
                            mesa.Ativa,
                            mesa.Reservada,
                            mesa.NomeReserva,
                            mesa.DataReserva,
                            mesa.ComandaId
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
                Console.WriteLine($"[ConsultarComandaMesaHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId,
                    "CONSULTAR_MESA_ERROR"
                );
            }
        }
    }
}
