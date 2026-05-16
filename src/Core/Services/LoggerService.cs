using Serilog;
using Serilog.Events;
using System.Runtime.CompilerServices;

namespace comandasXml.Services
{
    public static class LoggerService
    {
        private static ILogger? _logger;
        private static ILogger? _opLogger;  // log operacional separado (Info+)
        private static readonly object _lock = new();
        private static bool _isInitialized = false;

        public static void Initialize()
        {
            if (_isInitialized) return;
            lock (_lock)
            {
                if (_isInitialized) return;
                try
                {
                    string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                    string logsPath = Path.Combine(appDataPath, "MHControladoras", "logs");
                    if (!Directory.Exists(logsPath)) Directory.CreateDirectory(logsPath);

                    // Log de erros — retém 2 dias
                    _logger = new LoggerConfiguration()
                        .MinimumLevel.Error()
                        .Enrich.WithThreadId()
                        .Enrich.WithMachineName()
                        .Enrich.FromLogContext()
                        .WriteTo.File(
                            path: Path.Combine(logsPath, "error-.txt"),
                            rollingInterval: RollingInterval.Day,
                            fileSizeLimitBytes: 10 * 1024 * 1024,
                            retainedFileCountLimit: 2,
                            retainedFileTimeLimit: TimeSpan.FromDays(2),
                            rollOnFileSizeLimit: true,
                            outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] [{ThreadId}] {Message:lj}{NewLine}{Exception}",
                            shared: true)
                        .CreateLogger();

                    // Log operacional — Information e acima, categorias de negócio; retém 2 dias
                    _opLogger = new LoggerConfiguration()
                        .MinimumLevel.Information()
                        .Enrich.WithMachineName()
                        .WriteTo.File(
                            path: Path.Combine(logsPath, "operational-.txt"),
                            rollingInterval: RollingInterval.Day,
                            fileSizeLimitBytes: 5 * 1024 * 1024,
                            retainedFileCountLimit: 2,
                            retainedFileTimeLimit: TimeSpan.FromDays(2),
                            rollOnFileSizeLimit: true,
                            outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] [{Category}] {Message:lj}{NewLine}",
                            shared: true)
                        .CreateLogger();

                    _isInitialized = true;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[CRITICAL] Falha ao inicializar logger: {ex.Message}");
                    _logger = new LoggerConfiguration().WriteTo.Console().CreateLogger();
                    _opLogger = _logger;
                    _isInitialized = true;
                }
            }
        }

        public static void Info(string message, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "")
        {
            EnsureInitialized();
            _logger?.Information("[{Class}.{Member}] {Message}", Path.GetFileNameWithoutExtension(sourceFilePath), memberName, message);
        }

        public static void Warning(string message, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "")
        {
            EnsureInitialized();
            _logger?.Warning("[{Class}.{Member}] {Message}", Path.GetFileNameWithoutExtension(sourceFilePath), memberName, message);
        }

        public static void Error(string message, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "")
        {
            EnsureInitialized();
            _logger?.Error("[{Class}.{Member}] {Message}", Path.GetFileNameWithoutExtension(sourceFilePath), memberName, message);
        }

        public static void Error(Exception ex, string message, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "")
        {
            EnsureInitialized();
            _logger?.Error(ex, "[{Class}.{Member}] {Message}", Path.GetFileNameWithoutExtension(sourceFilePath), memberName, message);
        }

        public static void Debug(string message, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "")
        {
            EnsureInitialized();
            _logger?.Debug("[{Class}.{Member}] {Message}", Path.GetFileNameWithoutExtension(sourceFilePath), memberName, message);
        }

        public static void LogDatabaseOperation(string operation, string details, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "")
        {
            EnsureInitialized();
            _logger?.Information("[{Class}.{Member}] [DB:{Operation}] {Details}", Path.GetFileNameWithoutExtension(sourceFilePath), memberName, operation, details);
        }

        public static void LogFromFrontend(string level, string message, string? source = null, string? stackTrace = null)
        {
            EnsureInitialized();
            string ctx = string.IsNullOrEmpty(source) ? "Frontend" : $"Frontend.{source}";
            message = RedactSensitiveText(message);
            stackTrace = string.IsNullOrWhiteSpace(stackTrace) ? stackTrace : RedactSensitiveText(stackTrace);
            switch (level.ToLower())
            {
                case "error": _logger?.Error("[{Context}] {Message} {Stack}", ctx, message, stackTrace ?? ""); break;
                case "warning": case "warn": _logger?.Warning("[{Context}] {Message}", ctx, message); break;
                case "debug": _logger?.Debug("[{Context}] {Message}", ctx, message); break;
                default: _logger?.Information("[{Context}] {Message}", ctx, message); break;
            }
        }

        public static void LogIpcEvent(string action, string direction, object? data = null, [CallerMemberName] string memberName = "", [CallerFilePath] string sourceFilePath = "")
        {
            EnsureInitialized();
            _logger?.Information("[{Class}.{Member}] [IPC:{Direction}] {Action}", Path.GetFileNameWithoutExtension(sourceFilePath), memberName, direction, action);
        }

        public static void LogAuthEvent(string eventType, string username, bool success, string? details = null)
        {
            EnsureInitialized();
            string masked = MaskUsername(username);
            if (success) _logger?.Information("[Auth] {Event} - User: {User} - OK {Details}", eventType, masked, details ?? "");
            else _logger?.Warning("[Auth] {Event} - User: {User} - FAIL {Details}", eventType, masked, details ?? "");
        }

        public static void LogUnhandledException(Exception ex, string source)
        {
            EnsureInitialized();
            _logger?.Fatal(ex, "[UNHANDLED] Source: {Source}", source);
        }

        /// <summary>
        /// Grava evento operacional com categoria. Categorias recomendadas:
        /// IPC, Banco, Comanda, XML, Hardware, Realtime, Update, Licenca, Auth
        /// </summary>
        public static void Operational(string category, string message, string? correlationId = null)
        {
            EnsureInitialized();
            string msg = correlationId != null ? $"[cid:{correlationId}] {message}" : message;
            _opLogger?.ForContext("Category", category).Information("{Message}", msg);
        }

        public static void Shutdown()
        {
            (_logger as IDisposable)?.Dispose();
            (_opLogger as IDisposable)?.Dispose();
            _isInitialized = false;
        }

        private static void EnsureInitialized() { if (!_isInitialized) Initialize(); }

        private static string MaskUsername(string u) => string.IsNullOrEmpty(u) || u.Length <= 2 ? u : u[0] + new string('*', u.Length - 2) + u[^1];

        private static string RedactSensitiveText(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;

            var result = value;
            var sensitiveKeys = new[]
            {
                "password",
                "senha",
                "connectionString",
                "token",
                "serial",
                "GitHubAccessToken",
                "AccessToken"
            };

            foreach (var key in sensitiveKeys)
            {
                result = System.Text.RegularExpressions.Regex.Replace(
                    result,
                    $"(\"?{System.Text.RegularExpressions.Regex.Escape(key)}\"?\\s*[:=]\\s*)(\"[^\"]*\"|[^,;\\s}}]+)",
                    $"$1\"********\"",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            }

            return result;
        }
    }
}
