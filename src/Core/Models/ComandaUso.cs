using System;

namespace comandasXml.Models
{
    /// <summary>
    /// Model para registro de uso de comanda (entrada/sada de cliente)
    /// </summary>
    public class ComandaUso
    {
        /// <summary>
        /// ID do registro de uso
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// ID da comanda referenciada
        /// </summary>
        public int ComandaId { get; set; }

        /// <summary>
        /// Data e hora de entrada (bloqueio)
        /// </summary>
        public DateTime DataEntrada { get; set; }

        /// <summary>
        /// Data e hora de sada (liberao) - NULL se ainda ativo
        /// </summary>
        public DateTime? DataSaida { get; set; }

        /// <summary>
        /// Valor total do consumo registrado
        /// </summary>
        public decimal? ValorTotal { get; set; }

        /// <summary>
        /// Construtor padro
        /// </summary>
        public ComandaUso()
        {
            DataEntrada = DateTime.Now;
            ValorTotal = 0;
        }

        /// <summary>
        /// Construtor com parmetros
        /// </summary>
        public ComandaUso(int comandaId, decimal? valorTotal = 0)
        {
            ComandaId = comandaId;
            DataEntrada = DateTime.Now;
            ValorTotal = valorTotal ?? 0;
        }

        /// <summary>
        /// Indica se o uso ainda está ativo (no finalizado)
        /// </summary>
        public bool IsAtivo => DataSaida == null;

        /// <summary>
        /// Calcula durao do uso em minutos
        /// </summary>
        public int? DuracaoMinutos
        {
            get
            {
                var dataFim = DataSaida ?? DateTime.Now;
                return (int)(dataFim - DataEntrada).TotalMinutes;
            }
        }
    }
}
