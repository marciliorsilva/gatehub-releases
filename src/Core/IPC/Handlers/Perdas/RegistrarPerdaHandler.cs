using comandasXml.IPC;
using comandasXml.Services;
using comandasXml.Models;
using comandasXml.Models.Enums;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Perdas
{
    /// <summary>
    /// Handler para registrar nova perda/cancelamento
    /// </summary>
    public class RegistrarPerdaHandler : IIPCHandler
    {
        private readonly PerdaCancelamentoService _perdaService;

        public string ActionName => IPCActions.REGISTRAR_PERDA;

        public RegistrarPerdaHandler(PerdaCancelamentoService perdaService)
        {
            _perdaService = perdaService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;

                var dto = new CriarPerdaDto
                {
                    Tipo = (TipoPerda)dataElement.GetProperty("tipo").GetInt32(),
                    Motivo = dataElement.GetProperty("motivo").GetString() 
                        ?? throw new ArgumentException("Motivo  obrigatrio"),
                    Valor = dataElement.GetProperty("valor").GetDecimal(),
                    UsuarioId = dataElement.GetProperty("usuarioId").GetInt32()
                };

                // Campos opcionais
                if (dataElement.TryGetProperty("descricao", out var descricao))
                    dto.Descricao = descricao.GetString();

                if (dataElement.TryGetProperty("quantidade", out var quantidade))
                    dto.Quantidade = quantidade.GetInt32();

                if (dataElement.TryGetProperty("comandaId", out var comandaId))
                    dto.ComandaId = comandaId.GetInt32();

                if (dataElement.TryGetProperty("produtoId", out var produtoId))
                    dto.ProdutoId = produtoId.GetInt32();

                if (dataElement.TryGetProperty("nomeProduto", out var nomeProduto))
                    dto.NomeProduto = nomeProduto.GetString();

                if (dataElement.TryGetProperty("codigoProduto", out var codigoProduto))
                    dto.CodigoProduto = codigoProduto.GetString();

                if (dataElement.TryGetProperty("referenciaExterna", out var refExterna))
                    dto.ReferenciaExterna = refExterna.GetString();

                Console.WriteLine($"[RegistrarPerdaHandler] Registrando perda tipo {dto.Tipo}...");

                var registro = await _perdaService.RegistrarPerdaAsync(dto);

                Console.WriteLine($"[RegistrarPerdaHandler] ? Perda registrada ID {registro.Id}");

                return IPCResponse.CreateSuccess(
                    new
                    {
                        registro = MapearRegistro(registro),
                        mensagem = "Perda registrada com sucesso"
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegistrarPerdaHandler] ? Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId, "REGISTRAR_PERDA_ERROR");
            }
        }

        private object MapearRegistro(RegistroPerda r) => new
        {
            r.Id,
            Tipo = r.Tipo.ToString(),
            TipoCodigo = (int)r.Tipo,
            Status = r.Status.ToString(),
            StatusCodigo = (int)r.Status,
            r.Motivo,
            r.Descricao,
            r.Valor,
            r.Quantidade,
            r.ComandaId,
            r.NumeroComanda,
            r.ProdutoId,
            r.NomeProduto,
            r.CodigoProduto,
            r.UsuarioRegistroId,
            r.NomeUsuarioRegistro,
            r.CriadoEm,
            r.Turno
        };
    }
}
