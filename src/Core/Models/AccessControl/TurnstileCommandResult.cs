using comandasXml.Models.AccessControl.Enums;

namespace comandasXml.Models.AccessControl
{
    /// <summary>
    /// Resultado da execução de um comando enviado à controladora.
    /// Encapsula sucesso, ACK da placa e metadados do comando.
    /// </summary>
    public class TurnstileCommandResult
    {
        /// <summary>Indica se o comando foi enviado e confirmado com sucesso</summary>
        public bool Success { get; set; }

        /// <summary>Tipo do comando executado</summary>
        public TurnstileCommandType CommandType { get; set; }

        /// <summary>Descrição legível do comando executado</summary>
        public string CommandDescription { get; set; } = string.Empty;

        /// <summary>Bytes brutos do ACK recebido da placa (se houver)</summary>
        public byte[] AckBytes { get; set; } = Array.Empty<byte>();

        /// <summary>Indica se a placa retornou ACK positivo</summary>
        public bool AckReceived { get; set; }

        /// <summary>Latência do round-trip do comando em milissegundos</summary>
        public double? LatencyMs { get; set; }

        /// <summary>Mensagem descritiva do resultado</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Detalhes técnicos do erro para diagnóstico</summary>
        public string? ErrorDetails { get; set; }

        /// <summary>Timestamp da execução</summary>
        public DateTime ExecutedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Cria resultado de sucesso
        /// </summary>
        public static TurnstileCommandResult CreateSuccess(
            TurnstileCommandType type,
            string description,
            byte[]? ackBytes = null,
            double? latencyMs = null) => new()
        {
            Success = true,
            CommandType = type,
            CommandDescription = description,
            AckBytes = ackBytes ?? Array.Empty<byte>(),
            AckReceived = ackBytes?.Length > 0,
            LatencyMs = latencyMs,
            Message = $"Comando '{description}' executado com sucesso"
        };

        /// <summary>
        /// Cria resultado de falha
        /// </summary>
        public static TurnstileCommandResult CreateFailure(
            TurnstileCommandType type,
            string description,
            string errorMessage,
            string? details = null) => new()
        {
            Success = false,
            CommandType = type,
            CommandDescription = description,
            Message = errorMessage,
            ErrorDetails = details
        };
    }
}
