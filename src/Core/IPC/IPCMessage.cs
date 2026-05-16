using System.Text.Json.Serialization;

namespace comandasXml.IPC
{
    /// <summary>
    /// Representa uma mensagem IPC recebida do frontend
    /// </summary>
    public class IPCMessage
    {
        [JsonPropertyName("action")]
        public string Action { get; set; } = string.Empty;

        [JsonPropertyName("data")]
        public object? Data { get; set; }

        [JsonPropertyName("requestId")]
        public string? RequestId { get; set; }

        /// <summary>
        /// ID de sessão emitido pelo backend após login bem-sucedido.
        /// Enviado em todas as mensagens subsequentes pelo frontend.
        /// Ausente em actions públicas (login, licença, setup).
        /// </summary>
        [JsonPropertyName("sessionId")]
        public string? SessionId { get; set; }
    }

    /// <summary>
    /// Representa uma resposta IPC enviada para o frontend
    /// </summary>
    public class IPCResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("data")]
        public object? Data { get; set; }

        [JsonPropertyName("error")]
        public string? Error { get; set; }

        [JsonPropertyName("errorCode")]
        public string? ErrorCode { get; set; }

        [JsonPropertyName("requestId")]
        public string? RequestId { get; set; }

        public static IPCResponse CreateSuccess(object? data = null, string? requestId = null)
        {
            return new IPCResponse
            {
                Success = true,
                Data = data,
                RequestId = requestId
            };
        }

        public static IPCResponse CreateError(string error, string? requestId = null, string? errorCode = null)
        {
            return new IPCResponse
            {
                Success = false,
                Error = error,
                ErrorCode = errorCode,
                RequestId = requestId
            };
        }
    }
}

