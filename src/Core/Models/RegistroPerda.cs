using comandasXml.Models.Enums;

namespace comandasXml.Models
{
    /// <summary>
    /// Representa um registro de perda ou cancelamento não sistema.
    /// Todo cancelamento/perda exige motivo e  auditado.
    /// </summary>
    public class RegistroPerda
    {
        /// <summary>
        /// ID único do registro
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Tipo da perda/cancelamento
        /// </summary>
        public TipoPerda Tipo { get; set; }

        /// <summary>
        /// Status do registro
        /// </summary>
        public StatusPerda Status { get; set; } = StatusPerda.Pendente;

        /// <summary>
        /// Motivo obrigatrio da perda/cancelamento
        /// </summary>
        public string Motivo { get; set; } = string.Empty;

        /// <summary>
        /// Descrio detalhada (opcional)
        /// </summary>
        public string? Descricao { get; set; }

        /// <summary>
        /// Valor da perda em reais
        /// </summary>
        public decimal Valor { get; set; }

        /// <summary>
        /// Quantidade afetada (para itens)
        /// </summary>
        public int Quantidade { get; set; } = 1;

        /// <summary>
        /// ID da comanda relacionada (se aplicvel)
        /// </summary>
        public int? ComandaId { get; set; }

        /// <summary>
        /// Número da comanda (para referncia)
        /// </summary>
        public int? NumeroComanda { get; set; }

        /// <summary>
        /// ID do produto relacionado (se aplicvel)
        /// </summary>
        public int? ProdutoId { get; set; }

        /// <summary>
        /// Nome do produto (para referncia)
        /// </summary>
        public string? NomeProduto { get; set; }

        /// <summary>
        /// Código do produto (para referncia)
        /// </summary>
        public string? CodigoProduto { get; set; }

        /// <summary>
        /// ID do usurio que registrou a perda
        /// </summary>
        public int UsuarioRegistroId { get; set; }

        /// <summary>
        /// Nome do usurio que registrou (para referncia)
        /// </summary>
        public string? NomeUsuarioRegistro { get; set; }

        /// <summary>
        /// ID do usurio que aprovou/rejeitou (se aplicvel)
        /// </summary>
        public int? UsuarioAprovacaoId { get; set; }

        /// <summary>
        /// Nome do usurio que aprovou (para referncia)
        /// </summary>
        public string? NomeUsuarioAprovacao { get; set; }

        /// <summary>
        /// Data/hora do registro
        /// </summary>
        public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Data/hora da aprovao/rejeio
        /// </summary>
        public DateTime? ProcessadoEm { get; set; }

        /// <summary>
        /// Justificativa da aprovao/rejeio
        /// </summary>
        public string? JustificativaAprovacao { get; set; }

        /// <summary>
        /// Turno em que ocorreu
        /// </summary>
        public string? Turno { get; set; }

        /// <summary>
        /// Referncia externa (número de cupom, etc)
        /// </summary>
        public string? ReferenciaExterna { get; set; }
    }

    /// <summary>
    /// DTO para criação de nova perda
    /// </summary>
    public class CriarPerdaDto
    {
        public TipoPerda Tipo { get; set; }
        public string Motivo { get; set; } = string.Empty;
        public string? Descricao { get; set; }
        public decimal Valor { get; set; }
        public int Quantidade { get; set; } = 1;
        public int? ComandaId { get; set; }
        public int? ProdutoId { get; set; }
        public string? NomeProduto { get; set; }
        public string? CodigoProduto { get; set; }
        public int UsuarioId { get; set; }
        public string? ReferenciaExterna { get; set; }
    }

    /// <summary>
    /// Mtricas de perdas para o dashboard
    /// </summary>
    public class MetricasPerdas
    {
        // Totais gerais
        public decimal TotalPerdasHoje { get; set; }
        public decimal TotalPerdasSemana { get; set; }
        public decimal TotalPerdasMes { get; set; }
        public decimal TotalPerdasAno { get; set; }
        public int QuantidadePerdasHoje { get; set; }
        public int QuantidadePerdasMes { get; set; }

        // Percentuais
        public decimal PercentualPerdasFaturamento { get; set; }
        public decimal VariacaoMesAnterior { get; set; }

        // Por tipo
        public List<PerdaPorTipo> PerdasPorTipo { get; set; } = new();

        // Por operador
        public List<PerdaPorOperador> PerdasPorOperador { get; set; } = new();

        // Por produto (top 10)
        public List<PerdaPorProduto> TopProdutosPerda { get; set; } = new();

        // Por período (últimos 30 dias)
        public List<PerdaPorDia> PerdasPorDia { get; set; } = new();

        // Por turno
        public List<PerdaPorTurno> PerdasPorTurno { get; set; } = new();

        // Estatsticas adicionais
        public decimal TicketMedioPerda { get; set; }
        public int PendenteAprovacao { get; set; }
    }

    /// <summary>
    /// Perda agrupada por tipo
    /// </summary>
    public class PerdaPorTipo
    {
        public TipoPerda Tipo { get; set; }
        public string NomeTipo { get; set; } = string.Empty;
        public decimal ValorTotal { get; set; }
        public int Quantidade { get; set; }
        public decimal Percentual { get; set; }
    }

    /// <summary>
    /// Perda agrupada por operador
    /// </summary>
    public class PerdaPorOperador
    {
        public int UsuarioId { get; set; }
        public string NomeUsuario { get; set; } = string.Empty;
        public decimal ValorTotal { get; set; }
        public int Quantidade { get; set; }
        public decimal Percentual { get; set; }
    }

    /// <summary>
    /// Perda agrupada por produto
    /// </summary>
    public class PerdaPorProduto
    {
        public int? ProdutoId { get; set; }
        public string NomeProduto { get; set; } = string.Empty;
        public string? CodigoProduto { get; set; }
        public decimal ValorTotal { get; set; }
        public int Quantidade { get; set; }
        public int Ocorrencias { get; set; }
    }

    /// <summary>
    /// Perda por dia
    /// </summary>
    public class PerdaPorDia
    {
        public DateTime Data { get; set; }
        public string DiaSemana { get; set; } = string.Empty;
        public decimal ValorTotal { get; set; }
        public int Quantidade { get; set; }
    }

    /// <summary>
    /// Perda por turno
    /// </summary>
    public class PerdaPorTurno
    {
        public string Turno { get; set; } = string.Empty;
        public decimal ValorTotal { get; set; }
        public int Quantidade { get; set; }
        public decimal Percentual { get; set; }
    }

    /// <summary>
    /// Filtros para consulta de perdas
    /// </summary>
    public class FiltroPerdas
    {
        public DateTime? DataInicio { get; set; }
        public DateTime? DataFim { get; set; }
        public TipoPerda? Tipo { get; set; }
        public StatusPerda? Status { get; set; }
        public int? UsuarioId { get; set; }
        public int? ProdutoId { get; set; }
        public int? ComandaId { get; set; }
        public decimal? ValorMinimo { get; set; }
        public decimal? ValorMaximo { get; set; }
        public string? Turno { get; set; }
        public int Pagina { get; set; } = 1;
        public int ItensPorPagina { get; set; } = 50;
    }

    /// <summary>
    /// Resultado paginado de perdas
    /// </summary>
    public class ResultadoPerdas
    {
        public List<RegistroPerda> Registros { get; set; } = new();
        public int TotalRegistros { get; set; }
        public int TotalPaginas { get; set; }
        public int PaginaAtual { get; set; }
        public decimal ValorTotalFiltrado { get; set; }
    }
}
