using comandasXml.IPC;
using comandasXml.Services;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler para instalar LocalDB de forma interativa (com UI)
    /// </summary>
    public class InstallLocalDbInteractiveHandler : IIPCHandler
    {
        private readonly LocalDbInstallService _installService;

        public string ActionName => IPCActions.INSTALL_LOCALDB_INTERACTIVE;

        public InstallLocalDbInteractiveHandler()
        {
            _installService = new LocalDbInstallService();
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                // Verificar se instalador está disponível
                if (!_installService.IsInstallerAvailable())
                {
                    return IPCResponse.CreateError(
                        "Instalador do LocalDB não encontrado na pasta scripts/. " +
                        "Por favor, baixe o instalador do SQL Server Express LocalDB.",
                        message.RequestId
                    );
                }

                // Obter informações do instalador
                var installerInfo = _installService.GetInstallerInfo();
                
                Console.WriteLine("\n===========================================");
                Console.WriteLine("INICIANDO INSTALAÇÃO DO LOCALDB");
                Console.WriteLine("===========================================");
                Console.WriteLine($"Instalador: {installerInfo?.FileName}");
                Console.WriteLine($"Tipo: {installerInfo?.Type?.ToUpper()}");
                Console.WriteLine($"Tamanho: {installerInfo?.SizeMB:F2} MB");
                Console.WriteLine("===========================================\n");

                // Executar instalação (síncrona mas em task para não bloquear)
                var (success, statusMessage) = await _installService.InstallLocalDbAsync();

                Console.WriteLine("\n===========================================");
                Console.WriteLine("INSTALAÇÃO CONCLUÍDA");
                Console.WriteLine("===========================================");
                Console.WriteLine($"Status: {(success ? "? SUCESSO" : "? FALHA")}");
                Console.WriteLine($"Mensagem: {statusMessage}");
                Console.WriteLine("===========================================\n");

                if (success)
                {
                    return IPCResponse.CreateSuccess(
                        new
                        {
                            message = statusMessage,
                            installer = new
                            {
                                fileName = installerInfo?.FileName,
                                type = installerInfo?.Type,
                                sizeMB = installerInfo?.SizeMB
                            }
                        },
                        message.RequestId
                    );
                }
                else
                {
                    return IPCResponse.CreateError(statusMessage, message.RequestId);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n? ERRO DURANTE INSTALAÇÃO: {ex.Message}\n");
                return IPCResponse.CreateError(
                    $"Erro ao instalar LocalDB: {ex.Message}",
                    message.RequestId
                );
            }
        }
    }
}

