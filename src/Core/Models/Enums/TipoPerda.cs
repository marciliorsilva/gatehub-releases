namespace comandasXml.Models.Enums
{
    /// <summary>
    /// Tipos de perda/cancelamento
    /// </summary>
    public enum TipoPerda
    {
        /// <summary>
        /// Cancelamento de comanda inteira
        /// </summary>
        CancelamentoComanda = 1,

        /// <summary>
        /// Cancelamento de item específico
        /// </summary>
        CancelamentoItem = 2,

        /// <summary>
        /// Perda por produto estragado/vencido
        /// </summary>
        ProdutoEstragado = 3,

        /// <summary>
        /// Perda por quebra de produto
        /// </summary>
        ProdutoQuebrado = 4,

        /// <summary>
        /// Devoluo do cliente
        /// </summary>
        DevolucaoCliente = 5,

        /// <summary>
        /// Erro operacional
        /// </summary>
        ErroOperacional = 6,

        /// <summary>
        /// Desconto concedido
        /// </summary>
        Desconto = 7,

        /// <summary>
        /// Cortesia concedida
        /// </summary>
        Cortesia = 8,

        /// <summary>
        /// Outros tipos de perda
        /// </summary>
        Outros = 99
    }

    /// <summary>
    /// Status da perda/cancelamento
    /// </summary>
    public enum StatusPerda
    {
        /// <summary>
        /// Pendente de aprovao
        /// </summary>
        Pendente = 1,

        /// <summary>
        /// Aprovado pelo supervisor
        /// </summary>
        Aprovado = 2,

        /// <summary>
        /// Rejeitado pelo supervisor
        /// </summary>
        Rejeitado = 3,

        /// <summary>
        /// Processado e contabilizado
        /// </summary>
        Processado = 4
    }
}
