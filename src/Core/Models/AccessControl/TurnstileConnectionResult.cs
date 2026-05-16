using comandasXml.Models.AccessControl.Enums;

namespace comandasXml.Models.AccessControl
{
    /// <summary>
    /// Resultado de um teste de conexão com a controladora.
    /// Inclui informações sobre latência, disponibilidade de canais e mensagens diagnósticas.
    /// </summary>
    public class TurnstileConnectionResult
    {
        /// <summary>Indica se a conexão básica foi estabelecida com sucesso</summary>
        public bool Success { get; set; }

        /// <summary>Estado da conexão resultante do teste</summary>
        public TurnstileConnectionState State { get; set; } = TurnstileConnectionState.Disconnected;

        /// <summary>Latência da resposta UDP em milissegundos</summary>
        public double? UdpLatencyMs { get; set; }

        /// <summary>Indica se UDP respondeu no timeout configurado</summary>
        public bool UdpReachable { get; set; }

        /// <summary>Indica se TCP1 foi alcançável</summary>
        public bool Tcp1Reachable { get; set; }

        /// <summary>Indica se TCP2 foi alcançável</summary>
        public bool Tcp2Reachable { get; set; }

        /// <summary>Status lido durante o teste (null se não foi possível ler)</summary>
        public TurnstileStatus? StatusSnapshot { get; set; }

        /// <summary>Mensagem descritiva do resultado (sucesso ou erro)</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Detalhes técnicos do erro para diagnóstico</summary>
        public string? ErrorDetails { get; set; }

        /// <summary>Timestamp em que o teste foi realizado</summary>
        public DateTime TestedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Cria resultado de sucesso com estado e latência
        /// </summary>
        public static TurnstileConnectionResult CreateSuccess(
            TurnstileConnectionState state,
            double? udpLatencyMs = null,
            TurnstileStatus? status = null) => new()
        {
            Success = true,
            State = state,
            UdpReachable = true,
            UdpLatencyMs = udpLatencyMs,
            StatusSnapshot = status,
            Message = $"Conexão estabelecida — estado: {state}"
        };

        /// <summary>
        /// Cria resultado de falha com mensagem de erro
        /// </summary>
        public static TurnstileConnectionResult CreateFailure(string message, string? details = null) => new()
        {
            Success = false,
            State = TurnstileConnectionState.Disconnected,
            Message = message,
            ErrorDetails = details
        };
    }
}
