namespace comandasXml.Models.Realtime
{
    public class RealtimeMessage
    {
        public string   Type      { get; set; } = "";
        public object?  Payload   { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string   SenderId  { get; set; } = "";

        // Campos opcionais de autenticação HMAC (ausentes = HMAC desabilitado nesta instalação)
        public string?  Nonce     { get; set; }
        public string?  Hmac      { get; set; }
    }

    public class ComandaStatusChangedPayload
    {
        public int ComandaId { get; set; }
        public int NumeroComanda { get; set; }
        public string NewStatus { get; set; } = "";
        public string Origin { get; set; } = "";
        public string CorrelationId { get; set; } = "";
        public string MachineName { get; set; } = "";
    }
}
