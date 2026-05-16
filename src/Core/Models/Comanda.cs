using comandasXml.Models.Enums;
using System;

namespace comandasXml.Models
{
    /// <summary>
    /// Entidade principal de Comanda.
    /// Representa uma comanda não sistema, independente de sua origem.
    /// A comanda pode estar associada a uma origem específica (CartaoFisico, Mesa ou QrCode).
    /// </summary>
    /// <remarks>
    /// Regras de Negócio:
    /// 1. Uma comanda s pode ter UMA origem ativa por vez
    /// 2. O tipo de origem  definido não momento da criação e pode ser alterado
    /// 3. A comanda mantm seu ID independente da origem
    /// 4. O número da comanda  único e usado para identificao visual
    /// 5. O status controla se a comanda está em uso (BLOQUEADA) ou disponível (LIBERADA)
    /// </remarks>
    public class Comanda
    {
        /// <summary>
        /// ID único da comanda não banco de dados
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Número visual da comanda (0-999).
        /// Usado para identificao rpida pelo operador.
        /// </summary>
        public int Numero { get; set; }

        /// <summary>
        /// Status atual da comanda: LIBERADA ou BLOQUEADA
        /// </summary>
        public string StatusAtual { get; set; } = "LIBERADA";

        /// <summary>
        /// Tipo de origem da comanda.
        /// Define como o cliente est identificado.
        /// </summary>
        public TipoOrigemComanda TipoOrigem { get; set; } = TipoOrigemComanda.CartaoFisico;

        /// <summary>
        /// ID da origem específica (CartaoFisico, Mesa ou QrCode).
        /// Relacionamento 1:1 com a tabela de origem correspondente.
        /// NULL se a comanda não tiver origem ativa.
        /// </summary>
        public int? OrigemId { get; set; }

        /// <summary>
        /// Data e hora de criação da comanda
        /// </summary>
        public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Data e hora da última atualização
        /// </summary>
        public DateTime? AtualizadoEm { get; set; }

        /// <summary>
        /// Valor atual de consumo (para uso ativo)
        /// </summary>
        public decimal? ValorConsumo { get; set; }

        /// <summary>
        /// Indica se a comanda est ativa não sistema
        /// </summary>
        public bool Ativo { get; set; } = true;

        // ===== PROPRIEDADES DE NAVEGAO (Relacionamento 1:1) =====

        /// <summary>
        /// Cartão físico associado (quando TipoOrigem = CartaoFisico)
        /// </summary>
        public CartaoFisico? CartaoFisico { get; set; }

        /// <summary>
        /// Mesa associada (quando TipoOrigem = Mesa)
        /// </summary>
        public Mesa? Mesa { get; set; }

        /// <summary>
        /// QR Code associado (quando TipoOrigem = QrCode)
        /// </summary>
        public QrCode? QrCode { get; set; }

        // ===== PROPRIEDADES DE EXIBIO (Informações do último evento) =====

        /// <summary>
        /// Nome do último usurio que operou a comanda
        /// </summary>
        public string? UúltimoUsuario { get; set; }

        /// <summary>
        /// última ao realizada (BLOQUEADA ou LIBERADA)
        /// </summary>
        public string? UúltimaAcao { get; set; }

        /// <summary>
        /// Data/hora do último evento
        /// </summary>
        public DateTime? UúltimaDataEvento { get; set; }

        // ===== MTODOS DE DOMNIO =====

        /// <summary>
        /// Verifica se a comanda est disponível para uso
        /// </summary>
        public bool EstaDisponivel() => StatusAtual == "LIBERADA";

        /// <summary>
        /// Verifica se a comanda está em uso por um cliente
        /// </summary>
        public bool EstaEmUso() => StatusAtual == "BLOQUEADA";

        /// <summary>
        /// Retorna a identificao visual da origem
        /// </summary>
        public string ObterIdentificacaoOrigem()
        {
            return TipoOrigem switch
            {
                TipoOrigemComanda.CartaoFisico => $"Cartão #{Numero:D3}",
                TipoOrigemComanda.Mesa => Mesa?.Identificador ?? $"Mesa #{Numero:D3}",
                TipoOrigemComanda.QrCode => QrCode?.CodigoUnico ?? $"QR #{Numero:D3}",
                _ => $"#{Numero:D3}"
            };
        }

        /// <summary>
        /// Valida se a origem est corretamente configurada
        /// </summary>
        public bool ValidarOrigem()
        {
            return TipoOrigem switch
            {
                TipoOrigemComanda.CartaoFisico => CartaoFisico != null || OrigemId.HasValue,
                TipoOrigemComanda.Mesa => Mesa != null || OrigemId.HasValue,
                TipoOrigemComanda.QrCode => QrCode != null || OrigemId.HasValue,
                _ => false
            };
        }
    }
}
