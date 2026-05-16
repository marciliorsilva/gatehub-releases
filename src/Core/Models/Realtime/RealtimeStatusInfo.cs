namespace comandasXml.Models.Realtime
{
    public class RealtimeStatusInfo
    {
        public bool Enabled { get; set; }
        public string Mode { get; set; } = "auto"; // "auto" | "server" | "client" | "disabled"
        public string Role { get; set; } = "disabled"; // "server" | "client" | "connecting" | "error" | "disabled"
        public string? LocalIp { get; set; }
        public int Port { get; set; }
        public string? ServerAddress { get; set; }
        public int ConnectedClients { get; set; }
        public DateTime? ConnectedAt { get; set; }
        public string? Error { get; set; }
        public string? Suggestion { get; set; }
        public int SentEventsCount { get; set; }
        public int ReceivedEventsCount { get; set; }
        public DateTime? LastEventAt { get; set; }
        public List<RealtimeLogEntry> RecentLogs { get; set; } = new();
    }
}
