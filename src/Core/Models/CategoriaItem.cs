namespace comandasXml.Models
{
    /// <summary>
    /// Modelo de Categoria de Item/Produto
    /// </summary>
    public class CategoriaItem
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string? Descricao { get; set; }
        public string? Icone { get; set; }
        public string? Cor { get; set; }
        public int Ordem { get; set; }
        public bool Ativo { get; set; } = true;
        public DateTime CriadoEm { get; set; } = DateTime.Now;
        public DateTime? AtualizadoEm { get; set; }
    }
}
