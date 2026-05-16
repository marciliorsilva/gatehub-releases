using System;

namespace comandasXml.Models
{
    /// <summary>
    /// Entidade que representa um Cartão Físico de comanda.
    /// O cartão físico  o método tradicional de identificao do cliente,
    /// onde ele recebe um cartão numerado na entrada do estabelecimento.
    /// </summary>
    /// <remarks>
    /// Regras de Negócio:
    /// 1. O código de barras  gerado automaticamente a partir do número
    /// 2. O cartão pode ser reutilizado aps liberao da comanda
    /// 3. O status do cartão segue o status da comanda associada
    /// 4. Histrico de uso  mantido na tabela comanda_uso
    /// </remarks>
    public class CartaoFisico
    {
        /// <summary>
        /// ID único do cartão não banco de dados
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Número impresso não cartão físico (0-999).
        /// Deve ser único entre todos os cartões.
        /// </summary>
        public int NumeroCartao { get; set; }

        /// <summary>
        /// Código de barras do cartão.
        /// Formato padro: prefixo + número formatado.
        /// Exemplo: "MHA001" para cartão 1.
        /// </summary>
        public string CodigoBarras { get; set; } = string.Empty;

        /// <summary>
        /// Descrio opcional do cartão (cor, material, etc.)
        /// </summary>
        public string? Descricao { get; set; }

        /// <summary>
        /// Indica se o cartão est fisicamente disponível.
        /// FALSE se o cartão foi perdido, danificado ou aposentado.
        /// </summary>
        public bool Disponivel { get; set; } = true;

        /// <summary>
        /// Data de criação do registro
        /// </summary>
        public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Data da última atualização
        /// </summary>
        public DateTime? AtualizadoEm { get; set; }

        /// <summary>
        /// Observaes sobre o cartão (ex: "Cartão substitudo em 01/2025")
        /// </summary>
        public string? Observacoes { get; set; }

        // ===== RELACIONAMENTOS =====

        /// <summary>
        /// ID da comanda associada (relacionamento 1:1)
        /// </summary>
        public int ComandaId { get; set; }

        /// <summary>
        /// Comanda associada a este carto
        /// </summary>
        public Comanda? Comanda { get; set; }

        // ===== MTODOS DE DOMNIO =====

        /// <summary>
        /// Gera o código de barras padro baseado não número do carto
        /// </summary>
        public static string GerarCodigoBarras(int numeroCartao)
        {
            return $"MHA{numeroCartao:D3}";
        }

        /// <summary>
        /// Valida se o número do cartão est não range permitido
        /// </summary>
        public static bool ValidarNumero(int numero)
        {
            return numero >= 0 && numero <= 999;
        }

        /// <summary>
        /// Marca o cartão como indisponível (perdido, danificado, etc.)
        /// </summary>
        public void MarcarIndisponivel(string motivo)
        {
            Disponivel = false;
            Observacoes = $"[{DateTime.Now:dd/MM/yyyy}] {motivo}";
            AtualizadoEm = DateTime.UtcNow;
        }

        /// <summary>
        /// Restaura a disponibilidade do carto
        /// </summary>
        public void RestaurarDisponibilidade()
        {
            Disponivel = true;
            Observacoes = $"[{DateTime.Now:dd/MM/yyyy}] Cartão restaurado";
            AtualizadoEm = DateTime.UtcNow;
        }
    }

    /// <summary>
    /// DTO para representar um cartão físico (bloqueado ou liberado)
    /// </summary>
    public class CartaoEmUso
    {
        public int Id { get; set; }
        public int NumeroCartao { get; set; }
        public string CodigoBarras { get; set; } = string.Empty;
        public string? Descricao { get; set; }
        public int ComandaId { get; set; }
        public decimal ValorConsumo { get; set; }
        public DateTime? HoraBloqueio { get; set; }
        public string? BloqueadoPor { get; set; }

        /// <summary>
        /// Status da comanda: BLOQUEADA ou LIBERADA
        /// </summary>
        public string Status { get; set; } = "LIBERADA";

        /// <summary>
        /// Calcula o tempo decorrido desde o bloqueio
        /// </summary>
        public TimeSpan? TempoEmUso => HoraBloqueio.HasValue 
            ? DateTime.Now - HoraBloqueio.Value 
            : null;
    }
}
