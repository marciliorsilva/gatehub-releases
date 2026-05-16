namespace comandasXml.Models
{
    /// <summary>
    /// Tipos de alertas do sistema de monitoramento
    /// </summary>
    public enum TipoAlerta
    {
        /// <summary>
        /// Comanda aberta por muito tempo
        /// </summary>
        ComandaAbertaMuitoTempo = 1,

        /// <summary>
        /// Mesa sem pedido (sem consumo registrado)
        /// </summary>
        MesaSemPedido = 2,

        /// <summary>
        /// Comanda com valor alto aberta
        /// </summary>
        ComandaValorAlto = 3,

        /// <summary>
        /// QR Code expirado ou prximo de expirar
        /// </summary>
        QrCodeExpirando = 4,

        /// <summary>
        /// Muitas comandas bloqueadas simultaneamente
        /// </summary>
        AltaOcupacao = 5
    }

    /// <summary>
    /// Nveis de severidade do alerta
    /// </summary>
    public enum SeveridadeAlerta
    {
        /// <summary>
        /// Informativo - não requer ao imediata
        /// </summary>
        Info = 1,

        /// <summary>
        /// Ateno - requer monitoramento
        /// </summary>
        Atencao = 2,

        /// <summary>
        /// Alerta - requer ao em breve
        /// </summary>
        Alerta = 3,

        /// <summary>
        /// Crítico - requer ao imediata
        /// </summary>
        Critico = 4
    }

    /// <summary>
    /// Representa um alerta gerado pelo sistema de monitoramento
    /// </summary>
    public class AlertaComanda
    {
        /// <summary>
        /// Identificador único do alerta
        /// </summary>
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];

        /// <summary>
        /// Tipo do alerta
        /// </summary>
        public TipoAlerta Tipo { get; set; }

        /// <summary>
        /// Severidade do alerta
        /// </summary>
        public SeveridadeAlerta Severidade { get; set; }

        /// <summary>
        /// Ttulo curto do alerta
        /// </summary>
        public string Titulo { get; set; } = string.Empty;

        /// <summary>
        /// Mensagem detalhada do alerta
        /// </summary>
        public string Mensagem { get; set; } = string.Empty;

        /// <summary>
        /// ID da comanda relacionada (se aplicvel)
        /// </summary>
        public int? ComandaId { get; set; }

        /// <summary>
        /// Número da comanda (para exibio)
        /// </summary>
        public int? NumeroComanda { get; set; }

        /// <summary>
        /// ID da mesa relacionada (se aplicvel)
        /// </summary>
        public int? MesaId { get; set; }

        /// <summary>
        /// Identificador da mesa (para exibio)
        /// </summary>
        public string? IdentificadorMesa { get; set; }

        /// <summary>
        /// Valor monetrio relacionado (se aplicvel)
        /// </summary>
        public decimal? Valor { get; set; }

        /// <summary>
        /// Tempo decorrido em minutos (se aplicvel)
        /// </summary>
        public int? TempoMinutos { get; set; }

        /// <summary>
        /// Data/hora de geração do alerta
        /// </summary>
        public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indica se o alerta foi visualizado
        /// </summary>
        public bool Visualizado { get; set; } = false;

        /// <summary>
        /// Indica se o alerta foi resolvido
        /// </summary>
        public bool Resolvido { get; set; } = false;

        /// <summary>
        /// Data/hora de resolução
        /// </summary>
        public DateTime? ResolvidoEm { get; set; }
    }

    /// <summary>
    /// Configurações do serviço de monitoramento
    /// </summary>
    public class ConfiguracaoMonitoramento
    {
        /// <summary>
        /// Intervalo de verificação em segundos (padro: 60)
        /// </summary>
        public int IntervaloVerificacaoSegundos { get; set; } = 60;

        /// <summary>
        /// Tempo em minutos para considerar comanda aberta por muito tempo (padro: 120 = 2h)
        /// </summary>
        public int LimiteTempoAbertaMinutos { get; set; } = 120;

        /// <summary>
        /// Tempo em minutos para alertar mesa sem pedido (padro: 30)
        /// </summary>
        public int LimiteMesaSemPedidoMinutos { get; set; } = 30;

        /// <summary>
        /// Valor em reais para considerar comanda com valor alto (padro: 500)
        /// </summary>
        public decimal LimiteValorAlto { get; set; } = 500m;

        /// <summary>
        /// Percentual de ocupao para alertar alta ocupao (padro: 80%)
        /// </summary>
        public int LimiteOcupacaoPercentual { get; set; } = 80;

        /// <summary>
        /// Minutos antes da expirao do QR Code para alertar (padro: 30)
        /// </summary>
        public int AlertaQrCodeExpirandoMinutos { get; set; } = 30;

        /// <summary>
        /// Ativa/desativa o monitoramento
        /// </summary>
        public bool Ativo { get; set; } = true;
    }

    /// <summary>
    /// Estatsticas do monitoramento
    /// </summary>
    public class EstatisticasMonitoramento
    {
        public int TotalAlertas { get; set; }
        public int AlertasAtivos { get; set; }
        public int AlertasCriticos { get; set; }
        public int ComandasAbertas { get; set; }
        public int MesasOcupadas { get; set; }
        public decimal ValorTotalAberto { get; set; }
        public double OcupacaoPercentual { get; set; }
        public DateTime UúltimaVerificacao { get; set; }
    }
}
