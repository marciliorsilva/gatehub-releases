namespace comandasXml.Models
{
    /// <summary>
    /// Modelo de Item/Produto do cardapio
    /// </summary>
    public class Item
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public string? Descricao { get; set; }
        public int? CategoriaId { get; set; }
        public string? CategoriaNome { get; set; }
        public decimal Preco { get; set; }
        public decimal? PrecoPromocional { get; set; }
        public string Unidade { get; set; } = "UN";
        public int? Estoque { get; set; }
        public int? EstoqueMinimo { get; set; }
        public string? CodigoBarras { get; set; }
        public string? ImagemUrl { get; set; }
        public int Ordem { get; set; }
        public bool Ativo { get; set; } = true;
        public bool Disponivel { get; set; } = true;
        public DateTime CriadoEm { get; set; } = DateTime.Now;
        public DateTime? AtualizadoEm { get; set; }
    }
}
