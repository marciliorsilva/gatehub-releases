using comandasXml.Services;

namespace comandasXml.IPC.Handlers.Admin
{
    /// <summary>
    /// Apaga todos os arquivos de log (Serilog + LoggingService) desta máquina.
    /// ADMIN_MASTER apenas — proteção via IpcSessionManager.
    /// </summary>
    public class ClearSystemLogsHandler : IIPCHandler
    {
        public string ActionName => "clearSystemLogs";

        public Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            int deleted = 0;
            var errors = new List<string>();

            void DeleteFiles(string dir, string pattern)
            {
                if (!Directory.Exists(dir)) return;
                foreach (var file in Directory.GetFiles(dir, pattern))
                {
                    try
                    {
                        File.Delete(file);
                        deleted++;
                    }
                    catch (Exception ex)
                    {
                        errors.Add($"{Path.GetFileName(file)}: {ex.Message}");
                    }
                }
            }

            string serilogDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MHAcesso", "logs");

            DeleteFiles(serilogDir, "error-*.txt");
            DeleteFiles(serilogDir, "operational-*.txt");

            DeleteFiles(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MHAcesso", "Logs"),
                "*.log");

            LoggerService.Operational("SystemLogs", $"Logs apagados: {deleted} arquivo(s).");

            return Task.FromResult(IPCResponse.CreateSuccess(new
            {
                deleted,
                errors,
            }, message.RequestId));
        }
    }
}
