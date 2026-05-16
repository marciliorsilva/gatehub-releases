using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Perdas
{
    /// <summary>
    /// Handler para aprovar ou rejeitar perda
    /// </summary>
    public class ProcessarPerdaHandler : IIPCHandler
    {
        private readonly PerdaCancelamentoService _perdaService;

        public string ActionName => IPCActions.PROCESSAR_PERDA;

        public ProcessarPerdaHandler(PerdaCancelamentoService perdaService)
        {
            _perdaService = perdaService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;

                int id = dataElement.GetProperty("id").GetInt32();
                int usuarioId = dataElement.GetProperty("usuarioId").GetInt32();
                string acao = dataElement.GetProperty("acao").GetString()?.ToLower() 
                    ?? throw new ArgumentException("Ao  obrigatria (aprovar/rejeitar)");

                string? justificativa = null;
                if (dataElement.TryGetProperty("justificativa", out var just))
                    justificativa = just.GetString();

                Console.WriteLine($"[ProcessarPerdaHandler] {acao} perda ID {id}...");

                object registro;
                string mensagem;

                if (acao == "aprovar")
                {
                    var r = await _perdaService.AprovarAsync(id, usuarioId, justificativa);
                    registro = MapearRegistro(r);
                    mensagem = "Perda aprovada com sucesso";
                }
                else if (acao == "rejeitar")
                {
                    if (string.IsNullOrWhiteSpace(justificativa))
                        throw new ArgumentException("Justificativa  obrigatria para rejeitar");

                    var r = await _perdaService.RejeitarAsync(id, usuarioId, justificativa);
                    registro = MapearRegistro(r);
                    mensagem = "Perda rejeitada";
                }
                else
                {
                    throw new ArgumentException($"Ao '{acao}' invlida. Use 'aprovar' ou 'rejeitar'");
                }

                Console.WriteLine($"[ProcessarPerdaHandler] ? Perda {id} {acao}da");

                return IPCResponse.CreateSuccess(
                    new { registro, mensagem },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ProcessarPerdaHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId, "PROCESSAR_PERDA_ERROR");
            }
        }

        private object MapearRegistro(Models.RegistroPerda r) => new
        {
            r.Id,
            Tipo = r.Tipo.ToString(),
            Status = r.Status.ToString(),
            r.Motivo,
            r.Valor,
            r.UsuarioAprovacaoId,
            r.NomeUsuarioAprovacao,
            r.ProcessadoEm,
            r.JustificativaAprovacao
        };
    }
}
