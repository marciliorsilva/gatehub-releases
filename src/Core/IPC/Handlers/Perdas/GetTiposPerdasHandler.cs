using comandasXml.IPC;
using comandasXml.Services;
using comandasXml.Models.Enums;

namespace comandasXml.IPC.Handlers.Perdas
{
    /// <summary>
    /// Handler para obter tipos de perda disponveis
    /// </summary>
    public class GetTiposPerdasHandler : IIPCHandler
    {
        public string ActionName => IPCActions.GET_TIPOS_PERDAS;

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var tipos = new[]
                {
                    new { Codigo = (int)TipoPerda.CancelamentoComanda, Nome = "Cancelamento de Comanda", Descricao = "Cancelamento total de uma comanda" },
                    new { Codigo = (int)TipoPerda.CancelamentoItem, Nome = "Cancelamento de Item", Descricao = "Cancelamento de item específico" },
                    new { Codigo = (int)TipoPerda.ProdutoEstragado, Nome = "Produto Estragado", Descricao = "Produto vencido ou imprprio" },
                    new { Codigo = (int)TipoPerda.ProdutoQuebrado, Nome = "Produto Quebrado", Descricao = "Quebra ou dano físico" },
                    new { Codigo = (int)TipoPerda.DevolucaoCliente, Nome = "Devoluo do Cliente", Descricao = "Devoluo solicitada pelo cliente" },
                    new { Codigo = (int)TipoPerda.ErroOperacional, Nome = "Erro Operacional", Descricao = "Erro não preparo ou entrega" },
                    new { Codigo = (int)TipoPerda.Desconto, Nome = "Desconto Concedido", Descricao = "Desconto aplicado na conta" },
                    new { Codigo = (int)TipoPerda.Cortesia, Nome = "Cortesia", Descricao = "Produto oferecido como cortesia" },
                    new { Codigo = (int)TipoPerda.Outros, Nome = "Outros", Descricao = "Outros motivos" }
                };

                return IPCResponse.CreateSuccess(new { tipos }, message.RequestId);
            }
            catch (Exception ex)
            {
                return IPCResponse.CreateError(ex.Message, message.RequestId, "GET_TIPOS_ERROR");
            }
        }
    }
}
