namespace comandasXml.Models.AccessControl
{
    /// <summary>
    /// Encapsula a resposta bruta de uma operação UDP com a controladora.
    /// Mantém os bytes originais para parsing posterior e metadados de diagnóstico.
    /// </summary>
    public class UdpResponse
    {
        /// <summary>Indica se a resposta foi recebida dentro do timeout</summary>
        public bool Success { get; set; }

        /// <summary>Bytes recebidos na resposta UDP (vazio se não houve resposta)</summary>
        public byte[] Data { get; set; } = Array.Empty<byte>();

        /// <summary>Latência da operação em milissegundos</summary>
        public double LatencyMs { get; set; }

        /// <summary>Endereço remoto que respondeu</summary>
        public string? RemoteEndpoint { get; set; }

        /// <summary>Timestamp da resposta</summary>
        public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;

        /// <summary>Mensagem de erro caso Success seja false</summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Cria uma resposta bem-sucedida com os dados recebidos
        /// </summary>
        public static UdpResponse CreateSuccess(byte[] data, double latencyMs, string? remoteEndpoint = null) => new()
        {
            Success = true,
            Data = data,
            LatencyMs = latencyMs,
            RemoteEndpoint = remoteEndpoint
        };

        /// <summary>
        /// Cria uma resposta de falha
        /// </summary>
        public static UdpResponse CreateFailure(string errorMessage) => new()
        {
            Success = false,
            ErrorMessage = errorMessage
        };

        /// <summary>
        /// Retorna os bytes como string hexadecimal para log/diagnóstico
        /// </summary>
        public string ToHexString() =>
            Data.Length > 0 ? BitConverter.ToString(Data).Replace("-", " ") : "(vazio)";
    }
}
