using comandasXml.IPC;
using comandasXml.Services;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler para instalar/inicializar LocalDB.
    /// </summary>
    public class InstallLocalDbHandler : IIPCHandler
    {
        private readonly DependencyService _dependencyService;
        private readonly LocalDbDetectionService _detectionService;
        private readonly LoggingService _logger;

        public string ActionName => IPCActions.INSTALL_LOCALDB;

        public InstallLocalDbHandler()
        {
            _dependencyService = new DependencyService();
            _detectionService = new LocalDbDetectionService();
            _logger = LoggingService.Instance;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                _logger.LogLocalDbInstallStart();
                Console.WriteLine("\n===========================================");
                Console.WriteLine("INSTALANDO/INICIALIZANDO LOCALDB");
                Console.WriteLine("===========================================");

                if (_detectionService.IsLocalDbInstalled())
                {
                    Console.WriteLine("LocalDB ja esta instalado e configurado");
                    Console.WriteLine("===========================================\n");

                    _logger.LogInfo("[LocalDB Install] LocalDB ja estava instalado");
                    _logger.LogLocalDbInstallEnd(true, "LocalDB ja instalado");

                    return IPCResponse.CreateSuccess(
                        new
                        {
                            installed = true,
                            message = "LocalDB ja esta instalado e funcionando corretamente."
                        },
                        message.RequestId
                    );
                }

                _logger.LogInfo("[LocalDB Install] Instalando SQL LocalDB quando necessario");
                await _dependencyService.EnsureSqlLocalDbAsync();

                await Task.Delay(2000);
                _detectionService.ResetCache();

                if (!_detectionService.IsLocalDbInstalled())
                {
                    _logger.LogWarning("[LocalDB Install] Instalacao executada mas validacao falhou");
                    _logger.LogLocalDbInstallEnd(false, "Validacao falhou apos instalacao");

                    return IPCResponse.CreateError(
                        "A instalacao foi executada, mas nao foi possivel validar o LocalDB. Pode ser necessario reiniciar o computador.",
                        message.RequestId
                    );
                }

                var instances = _detectionService.GetInstalledInstances();
                var finalMessage = $"LocalDB instalado e validado com sucesso. Instancias: {string.Join(", ", instances)}";

                Console.WriteLine(finalMessage);
                Console.WriteLine("===========================================\n");

                _logger.LogLocalDbInstallEnd(true, finalMessage);

                return IPCResponse.CreateSuccess(
                    new
                    {
                        installed = true,
                        message = finalMessage
                    },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro durante instalacao: {ex.Message}");
                Console.WriteLine("===========================================\n");

                _logger.LogError("[LocalDB Install] Erro durante instalacao", ex);
                _logger.LogLocalDbInstallEnd(false, $"Excecao: {ex.Message}");

                return IPCResponse.CreateError(
                    $"Erro ao instalar LocalDB: {ex.Message}. Tente executar a aplicacao como administrador.",
                    message.RequestId
                );
            }
        }
    }
}
