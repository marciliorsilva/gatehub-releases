using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace comandasXml.Services.Realtime
{
    /// <summary>
    /// Assina e verifica mensagens realtime com HMAC-SHA256.
    /// Proteção contra replay via timestamp + nonce.
    /// Desabilitado quando SharedSecret está vazio (backward compatible).
    /// </summary>
    public sealed class RealtimeHmacService
    {
        // Janela de tolerância para clock skew entre máquinas
        private const int ToleranceSeconds = 30;

        private readonly string? _sharedSecret;

        public bool IsEnabled => !string.IsNullOrEmpty(_sharedSecret);

        public RealtimeHmacService(string? sharedSecret)
        {
            _sharedSecret = sharedSecret;
        }

        // ---- Assinatura ----

        /// <summary>
        /// Adiciona Nonce, Timestamp e Hmac ao message. Retorna o mesmo objeto.
        /// Se não habilitado, retorna sem modificar.
        /// </summary>
        public Models.Realtime.RealtimeMessage Sign(Models.Realtime.RealtimeMessage msg)
        {
            if (!IsEnabled) return msg;

            msg.Nonce     = Guid.NewGuid().ToString("N");
            msg.Timestamp = DateTime.UtcNow;
            msg.Hmac      = ComputeHmac(msg);
            return msg;
        }

        // ---- Verificação ----

        /// <summary>
        /// Verifica autenticidade e freshness de uma mensagem recebida.
        /// Se não habilitado, aceita sempre. Se habilitado e inválido, rejeita.
        /// </summary>
        public (bool valid, string? reason) Verify(Models.Realtime.RealtimeMessage msg)
        {
            if (!IsEnabled) return (true, null);

            if (string.IsNullOrEmpty(msg.Hmac))
                return (false, "Mensagem sem HMAC — verifique se todas as máquinas têm o mesmo segredo configurado");

            // Verificar freshness
            var age = Math.Abs((DateTime.UtcNow - msg.Timestamp).TotalSeconds);
            if (age > ToleranceSeconds)
                return (false, $"Mensagem expirada — diferença de relógio {age:F0}s (max {ToleranceSeconds}s)");

            // Verificar assinatura (sem expor secret no log)
            string expectedHmac = msg.Hmac;
            msg.Hmac = null; // remove do cálculo
            string computed = ComputeHmac(msg);
            msg.Hmac = expectedHmac; // restaura

            bool match = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computed),
                Encoding.UTF8.GetBytes(expectedHmac));

            return match ? (true, null) : (false, "Assinatura HMAC inválida");
        }

        // ---- Interno ----

        private string ComputeHmac(Models.Realtime.RealtimeMessage msg)
        {
            // Canonicalizar: type + senderId + timestamp (ISO8601) + nonce + payload serializado
            string payload = JsonSerializer.Serialize(msg.Payload ?? (object)"");
            string material = $"{msg.Type}|{msg.SenderId}|{msg.Timestamp:O}|{msg.Nonce}|{payload}";

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_sharedSecret!));
            byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(material));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        // ---- Factory ----

        /// <summary>
        /// Cria o serviço lendo o segredo do appsettings.json de MHAcesso.
        /// Se não configurado, retorna instância desabilitada.
        /// </summary>
        public static RealtimeHmacService CreateFromConfig()
        {
            try
            {
                string configPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "MHAcesso", "appsettings.json");

                if (!File.Exists(configPath)) return new RealtimeHmacService(null);

                using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(configPath));
                if (doc.RootElement.TryGetProperty("Realtime", out var rt)
                    && rt.TryGetProperty("SharedSecret", out var ss)
                    && ss.ValueKind == System.Text.Json.JsonValueKind.String)
                {
                    string? secret = ss.GetString();
                    return new RealtimeHmacService(string.IsNullOrWhiteSpace(secret) ? null : secret);
                }
            }
            catch (Exception ex)
            {
                LoggerService.Warning($"[RealtimeHmac] Erro ao ler segredo: {ex.Message}");
            }
            return new RealtimeHmacService(null);
        }
    }
}
