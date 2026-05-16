namespace comandasXml.Models.Realtime
{
    public class RealtimeLogEntry
    {
        public DateTime Timestamp { get; set; }
        public string Level { get; set; } = "info"; // "info" | "event" | "error"
        public string Message { get; set; } = "";
    }
}
