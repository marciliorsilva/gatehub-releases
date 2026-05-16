using System.Diagnostics;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço para instalar o SQL Server Express LocalDB sob demanda
    /// </summary>
    public class LocalDbInstallService
    {
        private const string InstallerDirectory = "scripts";
        private const string InstallerMsiName = "SqlLocalDB.msi";
        private const string InstallerExeName = "SqlLocalDB.exe";
        private const int InstallTimeoutMinutes = 15; // 15 minutos para instalação

        /// <summary>
        /// Instala o SQL Server LocalDB usando o instalador MSI ou EXE
        /// </summary>
        /// <returns>Tupla com sucesso e mensagem descritiva</returns>
        public (bool success, string message) InstallLocalDb()
        {
            try
            {
                // Localizar instalador
                var (installerPath, installerType) = FindInstaller();

                if (string.IsNullOrEmpty(installerPath))
                {
                    return (false, "Instalador do LocalDB não encontrado na pasta scripts/");
                }

                Console.WriteLine($"Instalador encontrado: {installerPath}");
                LoggerService.Info($"[LocalDbInstallService] Instalador LocalDB encontrado: {installerPath} (tipo: {installerType})");

                // Preparar processo de instalação
                var startInfo = new ProcessStartInfo
                {
                    FileName = installerPath,
                    UseShellExecute = true, // Necessário para elevação de privilégio
                    Verb = "runas", // Solicita elevação (UAC)
                    WindowStyle = ProcessWindowStyle.Normal, // Mostrar janela de instalação
                    CreateNoWindow = false
                };

                // Iniciar instalação
                Console.WriteLine("Iniciando instalação do LocalDB...");
                Console.WriteLine("ATENÇÃO: Uma janela UAC será exibida solicitando permissões de administrador.");
                LoggerService.Info("[LocalDbInstallService] Iniciando instalação do SQL Server LocalDB (requer elevação UAC)");

                Process? process = null;

                try
                {
                    process = Process.Start(startInfo);

                    if (process == null)
                    {
                        return (false, "Não foi possível iniciar o instalador");
                    }

                    Console.WriteLine($"Processo de instalação iniciado (PID: {process.Id})");
                    Console.WriteLine("Aguardando conclusão da instalação...");
                    LoggerService.Info($"[LocalDbInstallService] Processo de instalação iniciado com PID: {process.Id}");

                    // Aguardar término da instalação (com timeout)
                    int timeoutMs = InstallTimeoutMinutes * 60 * 1000;
                    bool completed = process.WaitForExit(timeoutMs);

                    if (!completed)
                    {
                        Console.WriteLine("?? Timeout na instalação");
                        LoggerService.Warning($"[LocalDbInstallService] Timeout na instalação do LocalDB após {InstallTimeoutMinutes} minutos");
                        return (false, $"Instalação excedeu o tempo limite de {InstallTimeoutMinutes} minutos");
                    }

                    // Verificar código de saída
                    int exitCode = process.ExitCode;
                    Console.WriteLine($"Instalação concluída com código de saída: {exitCode}");

                    if (exitCode == 0)
                    {
                        LoggerService.Info("[LocalDbInstallService] LocalDB instalado com sucesso (exit code 0)");
                        return (true, "LocalDB instalado com sucesso");
                    }
                    else if (exitCode == 1602)
                    {
                        // Usuário cancelou a instalação
                        LoggerService.Warning("[LocalDbInstallService] Instalação do LocalDB cancelada pelo usuário (exit code 1602)");
                        return (false, "Instalação cancelada pelo usuário");
                    }
                    else if (exitCode == 1638)
                    {
                        // Já instalado
                        LoggerService.Info("[LocalDbInstallService] LocalDB já estava instalado (exit code 1638)");
                        return (true, "LocalDB já está instalado");
                    }
                    else if (exitCode == 1641 || exitCode == 3010)
                    {
                        // Requer reinicialização
                        LoggerService.Info($"[LocalDbInstallService] LocalDB instalado com sucesso, reinicialização necessária (exit code {exitCode})");
                        return (true, "LocalDB instalado com sucesso. Reinicialização do sistema pode ser necessária.");
                    }
                    else
                    {
                        LoggerService.Warning($"[LocalDbInstallService] Instalação do LocalDB falhou com código de erro: {exitCode}");
                        return (false, $"Instalação falhou com código de erro: {exitCode}");
                    }
                }
                finally
                {
                    process?.Dispose();
                }
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                // Usuário recusou elevação UAC ou erro ao iniciar processo
                if (ex.NativeErrorCode == 1223) // ERROR_CANCELLED
                {
                    LoggerService.Warning("[LocalDbInstallService] Elevação de privilégio UAC negada pelo usuário (ERROR_CANCELLED)");
                    return (false, "Elevação de privilégio negada. A instalação requer permissões de administrador.");
                }
                else
                {
                    LoggerService.Error(ex, "[LocalDbInstallService] Erro Win32 ao executar instalador do LocalDB");
                    return (false, $"Erro ao executar instalador: {ex.Message}");
                }
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[LocalDbInstallService] Erro inesperado durante instalação do LocalDB");
                return (false, $"Erro durante instalação: {ex.Message}");
            }
        }

        /// <summary>
        /// Instala o LocalDB de forma assíncrona
        /// </summary>
        public async Task<(bool success, string message)> InstallLocalDbAsync()
        {
            return await Task.Run(() => InstallLocalDb());
        }

        /// <summary>
        /// Localiza o instalador do LocalDB na pasta scripts/
        /// </summary>
        /// <returns>Tupla com caminho do instalador e tipo (msi/exe)</returns>
        private (string? path, string? type) FindInstaller()
        {
            try
            {
                // Obter diretório base da aplicação
                string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
                string scriptsPath = Path.Combine(baseDirectory, InstallerDirectory);

                if (!Directory.Exists(scriptsPath))
                {
                    Console.WriteLine($"?? Diretório scripts não encontrado: {scriptsPath}");
                    return (null, null);
                }

                // Procurar por MSI primeiro
                string msiPath = Path.Combine(scriptsPath, InstallerMsiName);
                if (File.Exists(msiPath))
                {
                    return (msiPath, "msi");
                }

                // Procurar por EXE
                string exePath = Path.Combine(scriptsPath, InstallerExeName);
                if (File.Exists(exePath))
                {
                    return (exePath, "exe");
                }

                // Procurar por qualquer arquivo MSI
                var msiFiles = Directory.GetFiles(scriptsPath, "*.msi");
                if (msiFiles.Length > 0)
                {
                    Console.WriteLine($"Arquivo MSI alternativo encontrado: {msiFiles[0]}");
                    return (msiFiles[0], "msi");
                }

                // Procurar por qualquer arquivo EXE
                var exeFiles = Directory.GetFiles(scriptsPath, "SqlLocalDB*.exe");
                if (exeFiles.Length > 0)
                {
                    Console.WriteLine($"Arquivo EXE alternativo encontrado: {exeFiles[0]}");
                    return (exeFiles[0], "exe");
                }

                return (null, null);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? Erro ao procurar instalador: {ex.Message}");
                LoggerService.Error(ex, "[LocalDbInstallService] Erro ao procurar instalador do LocalDB na pasta scripts");
                return (null, null);
            }
        }

        /// <summary>
        /// Verifica se o instalador está disponível
        /// </summary>
        /// <returns>true se o instalador existir, false caso contrário</returns>
        public bool IsInstallerAvailable()
        {
            var (installerPath, _) = FindInstaller();
            return !string.IsNullOrEmpty(installerPath);
        }

        /// <summary>
        /// Obtém o caminho do instalador se disponível
        /// </summary>
        /// <returns>Caminho completo do instalador ou null</returns>
        public string? GetInstallerPath()
        {
            var (installerPath, _) = FindInstaller();
            return installerPath;
        }

        /// <summary>
        /// Obtém informações sobre o instalador disponível
        /// </summary>
        /// <returns>Informações do instalador ou null se não encontrado</returns>
        public InstallerInfo? GetInstallerInfo()
        {
            var (installerPath, installerType) = FindInstaller();

            if (string.IsNullOrEmpty(installerPath) || string.IsNullOrEmpty(installerType))
            {
                return null;
            }

            try
            {
                var fileInfo = new FileInfo(installerPath);

                return new InstallerInfo
                {
                    FullPath = installerPath,
                    FileName = fileInfo.Name,
                    Type = installerType,
                    SizeMB = fileInfo.Length / (1024.0 * 1024.0),
                    Exists = fileInfo.Exists
                };
            }
            catch
            {
                return null;
            }
        }
    }

    /// <summary>
    /// Informações sobre o instalador do LocalDB
    /// </summary>
    public class InstallerInfo
    {
        public string FullPath { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // "msi" ou "exe"
        public double SizeMB { get; set; }
        public bool Exists { get; set; }
    }
}

