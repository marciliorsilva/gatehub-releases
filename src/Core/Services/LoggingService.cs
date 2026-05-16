using System.Text;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço simples de logging para arquivo local
    /// </summary>
    public class LoggingService
    {
        private static readonly object _lock = new object();
        private static LoggingService? _instance;
        private readonly string _logFilePath;
        private readonly string _logDirectory;

        /// <summary>
        /// Instância singleton do LoggingService
        /// </summary>
        public static LoggingService Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        _instance ??= new LoggingService();
                    }
                }
                return _instance;
            }
        }

        private LoggingService()
        {
            // Definir diretório de logs em %AppData%\MHControladoras\Logs
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            _logDirectory = Path.Combine(appData, "MHControladoras", "Logs");

            // Criar diretório se não existir
            if (!Directory.Exists(_logDirectory))
            {
                Directory.CreateDirectory(_logDirectory);
            }

            // Nome do arquivo de log com data
            string logFileName = $"mhacesso_{DateTime.Now:yyyyMMdd}.log";
            _logFilePath = Path.Combine(_logDirectory, logFileName);

            // Limpa logs antigos ao inicializar (mantém últimos 2 dias)
            CleanOldLogs(2);
        }

        /// <summary>
        /// Registra uma mensagem de informação
        /// </summary>
        public void LogInfo(string message)
        {
            WriteLog("INFO", message);
        }

        /// <summary>
        /// Registra uma mensagem de aviso
        /// </summary>
        public void LogWarning(string message)
        {
            WriteLog("WARN", message);
        }

        /// <summary>
        /// Registra uma mensagem de erro
        /// </summary>
        public void LogError(string message, Exception? exception = null)
        {
            var sb = new StringBuilder();
            sb.Append(message);

            if (exception != null)
            {
                sb.AppendLine();
                sb.AppendLine($"Exception: {exception.GetType().Name}");
                sb.AppendLine($"Message: {exception.Message}");
                sb.AppendLine($"StackTrace: {exception.StackTrace}");

                if (exception.InnerException != null)
                {
                    sb.AppendLine($"InnerException: {exception.InnerException.Message}");
                }
            }

            WriteLog("ERROR", sb.ToString());
        }

        /// <summary>
        /// Registra início de uma operação
        /// </summary>
        public void LogOperationStart(string operationName)
        {
            WriteLog("START", $">>> {operationName}");
        }

        /// <summary>
        /// Registra fim de uma operação
        /// </summary>
        public void LogOperationEnd(string operationName, bool success)
        {
            string status = success ? "SUCCESS" : "FAILED";
            WriteLog("END", $"<<< {operationName} - {status}");
        }

        /// <summary>
        /// Registra detecção do LocalDB
        /// </summary>
        public void LogLocalDbDetection(bool isInstalled, string message)
        {
            string status = isInstalled ? "INSTALLED" : "NOT_INSTALLED";
            LogInfo($"[LocalDB Detection] {status} - {message}");
        }

        /// <summary>
        /// Registra início de instalação do LocalDB
        /// </summary>
        public void LogLocalDbInstallStart()
        {
            LogOperationStart("LocalDB Installation");
            LogInfo("[LocalDB Install] Iniciando instalação/inicialização do LocalDB");
        }

        /// <summary>
        /// Registra fim de instalação do LocalDB
        /// </summary>
        public void LogLocalDbInstallEnd(bool success, string message)
        {
            LogOperationEnd("LocalDB Installation", success);
            string level = success ? "INFO" : "ERROR";
            WriteLog(level, $"[LocalDB Install] {message}");
        }

        /// <summary>
        /// Registra criação de banco de dados
        /// </summary>
        public void LogDatabaseCreation(string databaseName, bool success, string message)
        {
            if (success)
            {
                LogInfo($"[Database Creation] Banco '{databaseName}' criado com sucesso");
                LogInfo($"[Database Creation] {message}");
            }
            else
            {
                LogError($"[Database Creation] Falha ao criar banco '{databaseName}': {message}");
            }
        }

        /// <summary>
        /// Registra provisionamento de banco
        /// </summary>
        public void LogDatabaseProvisionStart(string databaseName)
        {
            LogOperationStart($"Database Provision - {databaseName}");
            LogInfo($"[Database Provision] Iniciando provisionamento do banco '{databaseName}'");
        }

        /// <summary>
        /// Registra fim de provisionamento
        /// </summary>
        public void LogDatabaseProvisionEnd(string databaseName, bool success, string message)
        {
            LogOperationEnd($"Database Provision - {databaseName}", success);
            
            if (success)
            {
                LogInfo($"[Database Provision] Banco '{databaseName}' provisionado: {message}");
            }
            else
            {
                LogError($"[Database Provision] Falha não provisionamento de '{databaseName}': {message}");
            }
        }

        /// <summary>
        /// Escreve uma entrada no arquivo de log.
        /// Apenas entradas de nível ERROR são gravadas em disco.
        /// </summary>
        private void WriteLog(string level, string message)
        {
            // Apenas erros são gravados em arquivo — Info, Warn, Start, End são descartados
            if (level != "ERROR")
                return;

            try
            {
                lock (_lock)
                {
                    string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                    string logEntry = $"[{timestamp}] [{level}] {message}";

                    // Escrever no arquivo
                    File.AppendAllText(_logFilePath, logEntry + Environment.NewLine);

                    // Rotacionar logs se arquivo muito grande (> 10 MB)
                    RotateLogIfNeeded();
                }
            }
            catch (Exception ex)
            {
                // Se falhar ao escrever log, apenas imprimir no console
                Console.WriteLine($"ERRO AO ESCREVER LOG: {ex.Message}");
            }
        }

        /// <summary>
        /// Rotaciona arquivo de log se muito grande
        /// </summary>
        private void RotateLogIfNeeded()
        {
            try
            {
                var fileInfo = new FileInfo(_logFilePath);
                
                // Se arquivo > 10 MB, criar backup e começar novo
                if (fileInfo.Exists && fileInfo.Length > 10 * 1024 * 1024)
                {
                    string backupPath = _logFilePath.Replace(".log", $"_{DateTime.Now:HHmmss}.log");
                    File.Move(_logFilePath, backupPath);
                    
                    LogInfo($"Log rotacionado para: {Path.GetFileName(backupPath)}");
                }
            }
            catch
            {
                // Ignorar erros de rotação
            }
        }

        /// <summary>
        /// Limpa logs antigos. Por padrão mantém os últimos 30 dias.
        /// </summary>
        public void CleanOldLogs(int daysToKeep = 30)
        {
            try
            {
                var directory = new DirectoryInfo(_logDirectory);
                if (!directory.Exists) return;

                var cutoffDate = DateTime.Now.AddDays(-daysToKeep);

                foreach (var file in directory.GetFiles("mhacesso_*.log"))
                {
                    if (file.LastWriteTime < cutoffDate)
                    {
                        file.Delete();
                    }
                }
            }
            catch
            {
                // Ignorar erros de limpeza — não crítico
            }
        }

        /// <summary>
        /// Obtém o caminho do arquivo de log atual
        /// </summary>
        public string GetLogFilePath()
        {
            return _logFilePath;
        }

        /// <summary>
        /// Obtém o diretório de logs
        /// </summary>
        public string GetLogDirectory()
        {
            return _logDirectory;
        }
    }
}

