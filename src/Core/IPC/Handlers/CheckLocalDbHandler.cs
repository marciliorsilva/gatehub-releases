using comandasXml.IPC;
using comandasXml.Services;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler para verificar se LocalDB está instalado
    /// </summary>
    public class CheckLocalDbHandler : IIPCHandler
    {
        private readonly LocalDbDetectionService _detectionService;
        private readonly LoggingService _logger;

        public string ActionName => IPCActions.CHECK_LOCALDB;

        public CheckLocalDbHandler()
        {
            _detectionService = new LocalDbDetectionService();
            _logger = LoggingService.Instance;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                _logger.LogOperationStart("Check LocalDB");
                Console.WriteLine("\n===========================================");
                Console.WriteLine("VERIFICANDO INSTALAÇÃO DO LOCALDB");
                Console.WriteLine("===========================================");

                // Obter informações detalhadas
                var (isInstalled, version, exePath, instances) = _detectionService.GetDetailedInfo();

                Console.WriteLine($"Executável: {exePath}");
                Console.WriteLine($"Versão: {version}");
                Console.WriteLine($"Instalado: {isInstalled}");

                string statusMessage;
                if (isInstalled)
                {
                    statusMessage = $"LocalDB instalado. Versão: {version}. Instâncias: {string.Join(", ", instances)}";
                    
                    Console.WriteLine("? LocalDB está instalado");
                    Console.WriteLine($"   Versão: {version}");
                    Console.WriteLine($"   Caminho: {exePath}");
                    Console.WriteLine($"   Instâncias: {string.Join(", ", instances)}");
                    
                    _logger.LogLocalDbDetection(true, statusMessage);
                }
                else
                {
                    // Verificar se executável existe
                    bool exeExists = _detectionService.IsSqlLocalDbExecutableAvailable();
                    
                    if (exeExists)
                    {
                        statusMessage = $"LocalDB instalado ({version}) mas instância MSSQLLocalDB não foi criada. Execute a instalação.";
                        Console.WriteLine("?? LocalDB instalado mas instância não criada");
                        Console.WriteLine($"   Versão: {version}");
                        Console.WriteLine($"   Caminho: {exePath}");
                        _logger.LogLocalDbDetection(false, "Executável existe mas instância MSSQLLocalDB não criada");
                    }
                    else
                    {
                        statusMessage = "LocalDB não está instalado não sistema. É necessário instalar o SQL Server Express LocalDB.";
                        Console.WriteLine("? LocalDB não está instalado");
                        Console.WriteLine("   Executável SqlLocalDB.exe não encontrado");
                        _logger.LogLocalDbDetection(false, "LocalDB não instalado não sistema");
                    }
                }

                Console.WriteLine("===========================================\n");
                _logger.LogOperationEnd("Check LocalDB", true);

                return IPCResponse.CreateSuccess(
                    new
                    {
                        installed = isInstalled,
                        message = statusMessage,
                        details = new
                        {
                            version = version,
                            exePath = exePath,
                            instances = instances
                        }
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? Erro ao verificar LocalDB: {ex.Message}\n");
                _logger.LogError("Erro ao verificar LocalDB", ex);
                _logger.LogOperationEnd("Check LocalDB", false);
                
                return IPCResponse.CreateError(
                    "Erro ao verificar LocalDB. Verifique se você tem permissões adequadas.",
                    message.RequestId
                );
            }
        }
    }
}

