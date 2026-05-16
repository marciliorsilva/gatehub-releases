using comandasXml.IPC;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler para a ação "ping"
    /// Responde com um simples "pong" para verificar conectividade
    /// </summary>
    public class PingHandler : IIPCHandler
    {
        public string ActionName => "ping";

        public Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            // Extrair timestamp enviado pelo frontend (se existir)
            var timestamp = message.Data?.ToString();

            var responseData = new
            {
                message = "pong",
                serverTime = DateTime.Now.ToString("o"),
                receivedTimestamp = timestamp,
                latency = timestamp != null ? CalculateLatency(timestamp) : null
            };

            var response = IPCResponse.CreateSuccess(responseData, message.RequestId);
            return Task.FromResult(response);
        }

        private string? CalculateLatency(string clientTimestamp)
        {
            try
            {
                if (DateTime.TryParse(clientTimestamp, out DateTime sentTime))
                {
                    var latency = DateTime.Now - sentTime;
                    return $"{latency.TotalMilliseconds:F2}ms";
                }
            }
            catch
            {
                // Ignorar erros de parsing
            }

            return null;
        }
    }
}

