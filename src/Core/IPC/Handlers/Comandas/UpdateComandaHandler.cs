using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Comandas
{
    public class UpdateComandaHandler : IIPCHandler
    {
        private readonly ComandaService _comandaService;

        public string ActionName => "update-comanda";

        public UpdateComandaHandler(ComandaService comandaService)
        {
            _comandaService = comandaService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;
                var id = dataElement.GetProperty("id").GetInt32();
                
                int? numero = null;
                if (dataElement.TryGetProperty("numero", out var numeroElement))
                {
                    numero = numeroElement.GetInt32();
                }

                string? statusAtual = null;
                if (dataElement.TryGetProperty("statusAtual", out var statusElement))
                {
                    statusAtual = statusElement.GetString();
                }

                // Extrair usuarioId do contexto (opcional, mas recomendado para mudanças de status)
                int? usuarioId = null;
                if (dataElement.TryGetProperty("usuarioId", out var usuarioIdElement))
                {
                    usuarioId = usuarioIdElement.GetInt32();
                }

                // Extrair valorConsumo (opcional)
                decimal? valorConsumo = null;
                if (dataElement.TryGetProperty("valorConsumo", out var valorConsumoElement))
                {
                    valorConsumo = valorConsumoElement.GetDecimal();
                }

                if (id <= 0)
                {
                    throw new Exception("ID da comanda inválido");
                }

                Console.WriteLine($"[UpdateComandaHandler] Atualizando comanda ID {id}...");
                if (usuarioId.HasValue)
                {
                    Console.WriteLine($"[UpdateComandaHandler] Usuário ID {usuarioId.Value} realizando ação");
                }
                if (valorConsumo.HasValue)
                {
                    Console.WriteLine($"[UpdateComandaHandler] Valor do consumo: R$ {valorConsumo.Value:F2}");
                }

                var comanda = await _comandaService.UpdateComandaAsync(id, numero, statusAtual, usuarioId, valorConsumo);

                Console.WriteLine($"[UpdateComandaHandler] ? Comanda ID {id} atualizada");

                return IPCResponse.CreateSuccess(
                    new { comanda },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UpdateComandaHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId
                );
            }
        }
    }
}

