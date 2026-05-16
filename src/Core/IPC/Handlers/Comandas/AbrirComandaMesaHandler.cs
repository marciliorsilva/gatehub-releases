using comandasXml.IPC;
using comandasXml.Services.ComandaServices;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Comandas
{
    /// <summary>
    /// Handler para abrir/bloquear comanda atravs de mesa.
    /// Recebe o número da mesa e bloqueia a comanda associada.
    /// </summary>
    public class AbrirComandaMesaHandler : IIPCHandler
    {
        private readonly ComandaMesaService _comandaMesaService;

        public string ActionName => IPCActions.ABRIR_COMANDA_MESA;

        public AbrirComandaMesaHandler(ComandaMesaService comandaMesaService)
        {
            _comandaMesaService = comandaMesaService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;

                // Parmetros obrigatrios
                int numeroMesa = dataElement.GetProperty("numeroMesa").GetInt32();
                int usuarioId = dataElement.GetProperty("usuarioId").GetInt32();

                if (numeroMesa < 0 || numeroMesa > 999)
                {
                    throw new ArgumentException("Número da mesa deve estar entre 0 e 999");
                }

                if (usuarioId <= 0)
                {
                    throw new ArgumentException("ID do usurio inválido");
                }

                Console.WriteLine($"[AbrirComandaMesaHandler] Abrindo comanda pela mesa #{numeroMesa}...");

                // Bloquear comanda atravs da mesa
                var usoId = await _comandaMesaService.BloquearPorMesaAsync(numeroMesa, usuarioId);

                // Obter informações da mesa para retornar
                var mesa = await _comandaMesaService.ObterPorNumeroAsync(numeroMesa);

                Console.WriteLine($"[AbrirComandaMesaHandler] ? Comanda aberta - Uso ID: {usoId}");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        usoId,
                        mesa = new
                        {
                            mesa!.Id,
                            mesa.Identificador,
                            mesa.NumeroMesa,
                            mesa.Setor,
                            mesa.Capacidade,
                            mesa.ComandaId
                        },
                        mensagem = $"Comanda da mesa '{mesa.Identificador}' aberta com sucesso"
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AbrirComandaMesaHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId,
                    "ABRIR_MESA_ERROR"
                );
            }
        }
    }
}
