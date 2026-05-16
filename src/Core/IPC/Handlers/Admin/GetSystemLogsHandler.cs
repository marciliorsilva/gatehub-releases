using System.Text.Json;
using System.Text.RegularExpressions;
using comandasXml.IPC;

namespace comandasXml.IPC.Handlers.Admin
{
    public class GetSystemLogsHandler : IIPCHandler
    {
        public string ActionName => "getSystemLogs";

        private const int MaxLinesPerFile = 10_000;

        // Serilog error: "2026-04-23 18:55:58.144 [ERR] [22] ..."
        private static readonly Regex _serilogStart =
            new(@"^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3}) \[(\w+)\] \[(\d+)\] (.+)$",
                RegexOptions.Compiled);

        // Serilog operational: "2026-04-27 10:30:00.123 [INF] [Category] message"
        private static readonly Regex _operationalStart =
            new(@"^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3}) \[(\w+)\] \[([^\]]+)\] (.+)$",
                RegexOptions.Compiled);

        // LoggingService: "[2026-04-16 01:11:19.897] [ERROR] ..."
        private static readonly Regex _simpleStart =
            new(@"^\[(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3})\] \[(\w+)\] (.+)$",
                RegexOptions.Compiled);

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var data = message.Data != null ? (JsonElement)message.Data : default;
                int maxEntries = 500;
                string? filterLevel = null;
                string? filterDate = null;

                if (data.ValueKind == JsonValueKind.Object)
                {
                    if (data.TryGetProperty("maxEntries", out var maxEl) && maxEl.ValueKind == JsonValueKind.Number)
                        maxEntries = maxEl.GetInt32();
                    if (data.TryGetProperty("filterLevel", out var lvlEl) && lvlEl.ValueKind == JsonValueKind.String)
                        filterLevel = lvlEl.GetString();
                    if (data.TryGetProperty("filterDate", out var dtEl) && dtEl.ValueKind == JsonValueKind.String)
                        filterDate = dtEl.GetString();
                }

                var allEntries = new List<LogEntry>();
                var logFiles = new List<string>();

                // Serilog — %LOCALAPPDATA%\MHAcesso\logs\
                string serilogDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "MHAcesso", "logs");

                if (Directory.Exists(serilogDir))
                {
                    foreach (var file in Directory.GetFiles(serilogDir, "error-*.txt")
                                                   .OrderByDescending(f => f))
                    {
                        logFiles.Add(Path.GetFileName(file));
                        allEntries.AddRange(ParseSerilogFile(file));
                    }

                    foreach (var file in Directory.GetFiles(serilogDir, "operational-*.txt")
                                                   .OrderByDescending(f => f))
                    {
                        logFiles.Add(Path.GetFileName(file));
                        allEntries.AddRange(ParseOperationalLogFile(file));
                    }
                }

                // LoggingService — %APPDATA%\MHAcesso\Logs\mhacesso_*.log
                string simpleDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MHAcesso", "Logs");

                if (Directory.Exists(simpleDir))
                {
                    foreach (var file in Directory.GetFiles(simpleDir, "mhacesso_*.log")
                                                   .OrderByDescending(f => f))
                    {
                        logFiles.Add(Path.GetFileName(file));
                        allEntries.AddRange(ParseSimpleLogFile(file));
                    }
                }

                // Filtrar por nível se solicitado
                if (!string.IsNullOrWhiteSpace(filterLevel))
                    allEntries = allEntries
                        .Where(e => e.Level.Equals(filterLevel, StringComparison.OrdinalIgnoreCase))
                        .ToList();

                // Filtrar por data (yyyy-MM-dd)
                if (!string.IsNullOrWhiteSpace(filterDate))
                    allEntries = allEntries
                        .Where(e => e.Timestamp.StartsWith(filterDate!))
                        .ToList();

                // Ordenar mais recentes primeiro e limitar
                var sorted = allEntries
                    .OrderByDescending(e => e.Timestamp)
                    .Take(maxEntries)
                    .ToList();

                return IPCResponse.CreateSuccess(new
                {
                    entries = sorted,
                    totalEntries = allEntries.Count,
                    logFiles = logFiles.Distinct().ToList(),
                    serilogDirectory = serilogDir,
                    simpleDirectory = simpleDir,
                }, message.RequestId);
            }
            catch (Exception ex)
            {
                return IPCResponse.CreateError(
                    "Erro ao ler logs: " + ex.Message,
                    message.RequestId,
                    "GET_SYSTEM_LOGS_ERROR");
            }
        }

        private static IEnumerable<LogEntry> ParseSerilogFile(string path)
        {
            var entries = new List<LogEntry>();
            if (!File.Exists(path)) return entries;

            try
            {
                var lines = File.ReadLines(path).TakeLast(MaxLinesPerFile).ToArray();
                LogEntry? current = null;
                var stackBuilder = new System.Text.StringBuilder();

                foreach (var line in lines)
                {
                    var match = _serilogStart.Match(line);
                    if (match.Success)
                    {
                        if (current != null)
                        {
                            current.StackTrace = stackBuilder.ToString().Trim();
                            entries.Add(current);
                        }

                        string rawMessage = match.Groups[4].Value;
                        // "[ClassName.Method] actual message" ou só "message"
                        string source = "";
                        string msg = rawMessage;
                        var srcMatch = Regex.Match(rawMessage, @"^\[([^\]]+)\]\s*(.+)$");
                        if (srcMatch.Success)
                        {
                            source = srcMatch.Groups[1].Value;
                            msg = srcMatch.Groups[2].Value;
                        }

                        current = new LogEntry
                        {
                            Timestamp = match.Groups[1].Value,
                            Level = NormalizeLevel(match.Groups[2].Value),
                            ThreadId = match.Groups[3].Value,
                            Source = source,
                            Message = msg,
                            LogFile = Path.GetFileName(path),
                        };
                        stackBuilder.Clear();
                    }
                    else if (current != null && !string.IsNullOrWhiteSpace(line))
                    {
                        stackBuilder.AppendLine(line);
                    }
                }

                if (current != null)
                {
                    current.StackTrace = stackBuilder.ToString().Trim();
                    entries.Add(current);
                }
            }
            catch { /* arquivo bloqueado ou ilegível — ignorar */ }

            return entries;
        }

        private static IEnumerable<LogEntry> ParseOperationalLogFile(string path)
        {
            var entries = new List<LogEntry>();
            if (!File.Exists(path)) return entries;

            try
            {
                var lines = File.ReadLines(path).TakeLast(MaxLinesPerFile).ToArray();
                foreach (var line in lines)
                {
                    var match = _operationalStart.Match(line);
                    if (!match.Success) continue;

                    entries.Add(new LogEntry
                    {
                        Timestamp = match.Groups[1].Value,
                        Level = NormalizeLevel(match.Groups[2].Value),
                        Source = match.Groups[3].Value,
                        Message = match.Groups[4].Value,
                        LogFile = Path.GetFileName(path),
                    });
                }
            }
            catch { }

            return entries;
        }

        private static IEnumerable<LogEntry> ParseSimpleLogFile(string path)
        {
            var entries = new List<LogEntry>();
            if (!File.Exists(path)) return entries;

            try
            {
                var lines = File.ReadLines(path).TakeLast(MaxLinesPerFile).ToArray();
                LogEntry? current = null;
                var extraBuilder = new System.Text.StringBuilder();

                foreach (var line in lines)
                {
                    var match = _simpleStart.Match(line);
                    if (match.Success)
                    {
                        if (current != null)
                        {
                            current.StackTrace = extraBuilder.ToString().Trim();
                            entries.Add(current);
                        }

                        current = new LogEntry
                        {
                            Timestamp = match.Groups[1].Value,
                            Level = NormalizeLevel(match.Groups[2].Value),
                            Message = match.Groups[3].Value,
                            LogFile = Path.GetFileName(path),
                        };
                        extraBuilder.Clear();
                    }
                    else if (current != null && !string.IsNullOrWhiteSpace(line))
                    {
                        extraBuilder.AppendLine(line);
                    }
                }

                if (current != null)
                {
                    current.StackTrace = extraBuilder.ToString().Trim();
                    entries.Add(current);
                }
            }
            catch { }

            return entries;
        }

        private static string NormalizeLevel(string raw) => raw.ToUpper() switch
        {
            "ERR" or "ERROR" => "ERR",
            "WRN" or "WARN" or "WARNING" => "WRN",
            "INF" or "INFO" => "INF",
            "DBG" or "DEBUG" => "DBG",
            "FTL" or "FATAL" => "FTL",
            _ => raw.ToUpper()
        };

        private class LogEntry
        {
            public string Timestamp { get; set; } = "";
            public string Level { get; set; } = "";
            public string ThreadId { get; set; } = "";
            public string Source { get; set; } = "";
            public string Message { get; set; } = "";
            public string StackTrace { get; set; } = "";
            public string LogFile { get; set; } = "";
        }
    }
}
