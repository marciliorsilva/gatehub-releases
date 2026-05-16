using System.Diagnostics;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;

namespace comandasXml.Services
{
    public sealed record DependencyProgress(string Message, int? Percent = null);

    public sealed class StartupDependencyResult
    {
        public string DatabaseMode { get; init; } = "NAO_CONFIGURADO";
        public bool LocalDbRequired { get; init; }
        public bool LocalDbInstalled { get; init; }
        public bool Success { get; init; } = true;
        public bool CanContinue { get; init; } = true;
        public string Message { get; init; } = string.Empty;
    }

    public sealed class DependencyOptions
    {
        public string WebView2InstallerFileName { get; set; } = "MicrosoftEdgeWebview2Setup.exe";
        public string SqlLocalDbInstallerFileName { get; set; } = "SqlLocalDB.msi";
        public string? WebView2BootstrapperUrl { get; set; } = "https://go.microsoft.com/fwlink/p/?LinkId=2124703";
        public string? SqlLocalDbInstallerUrl { get; set; }
        public string LocalDbInstanceName { get; set; } = "MSSQLLocalDB";
    }

    public sealed class DependencyService
    {
        private readonly DependencyOptions _options;
        private readonly DatabaseConfigService _databaseConfigService;

        public DependencyService()
            : this(LoadOptions(), new DatabaseConfigService())
        {
        }

        public DependencyService(DependencyOptions options)
            : this(options, new DatabaseConfigService())
        {
        }

        public DependencyService(DependencyOptions options, DatabaseConfigService databaseConfigService)
        {
            _options = options;
            _databaseConfigService = databaseConfigService;
        }

        public bool IsWebView2Installed()
        {
            try
            {
                var version = CoreWebView2Environment.GetAvailableBrowserVersionString();
                var installed = !string.IsNullOrWhiteSpace(version);
                LoggerService.Info($"[Dependencies] WebView2 instalado: {installed}. Version={version ?? "n/a"}");
                return installed;
            }
            catch (Exception ex)
            {
                LoggerService.Info($"[Dependencies] WebView2 nao detectado: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> IsSqlLocalDbInstalledAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var executable = FindSqlLocalDbExecutable();
                if (string.IsNullOrWhiteSpace(executable))
                {
                    LoggerService.Info("[Dependencies] SqlLocalDB.exe nao encontrado.");
                    return false;
                }

                var result = await RunProcessAsync(executable, "info", TimeSpan.FromSeconds(20), cancellationToken).ConfigureAwait(false);
                var installed = result.ExitCode == 0;
                LoggerService.Info($"[Dependencies] SQL LocalDB instalado: {installed}. ExitCode={result.ExitCode}");
                return installed;
            }
            catch (Exception ex)
            {
                LoggerService.Info($"[Dependencies] SQL LocalDB nao detectado: {ex.Message}");
                return false;
            }
        }

        public async Task InstallWebView2Async()
        {
            if (IsWebView2Installed())
            {
                LoggerService.Info("[Dependencies] WebView2 ja instalado. Instalacao ignorada.");
                return;
            }

            var installer = await ResolveInstallerAsync(
                _options.WebView2InstallerFileName,
                _options.WebView2BootstrapperUrl,
                CancellationToken.None);

            LoggerService.Info($"[Dependencies] Instalando WebView2 via {installer}");
            var result = await RunProcessAsync(installer, "/silent /install", TimeSpan.FromMinutes(15), CancellationToken.None);
            if (result.ExitCode != 0)
            {
                throw new InvalidOperationException($"Instalacao do WebView2 falhou. ExitCode={result.ExitCode}. {result.Error}");
            }

            if (!IsWebView2Installed())
            {
                throw new InvalidOperationException("WebView2 nao foi detectado apos a instalacao.");
            }
        }

        public async Task InstallSqlLocalDbAsync()
        {
            if (await IsSqlLocalDbInstalledAsync().ConfigureAwait(false))
            {
                LoggerService.Info("[Dependencies] SQL LocalDB ja instalado. Instalacao ignorada.");
                await EnsureSqlLocalDbInstanceAsync(CancellationToken.None);
                return;
            }

            var installer = await ResolveInstallerAsync(
                _options.SqlLocalDbInstallerFileName,
                _options.SqlLocalDbInstallerUrl,
                CancellationToken.None);

            LoggerService.Info($"[Dependencies] Instalando SQL LocalDB via {installer}");
            var result = await RunProcessAsync(
                "msiexec.exe",
                $"/i \"{installer}\" /qn IACCEPTSQLLOCALDBLICENSETERMS=YES",
                TimeSpan.FromMinutes(10),
                CancellationToken.None);

            if (result.ExitCode != 0 && result.ExitCode != 3010)
            {
                throw new InvalidOperationException($"Instalacao do SQL LocalDB falhou. ExitCode={result.ExitCode}. {result.Error}");
            }

            if (!await IsSqlLocalDbInstalledAsync().ConfigureAwait(false))
            {
                throw new InvalidOperationException("SQL LocalDB nao foi detectado apos a instalacao.");
            }

            await EnsureSqlLocalDbInstanceAsync(CancellationToken.None);
        }

        public async Task EnsureWebView2Async(CancellationToken cancellationToken = default)
        {
            LoggerService.Info("[Dependencies] Pre-check WebView2 iniciado.");
            cancellationToken.ThrowIfCancellationRequested();

            if (IsWebView2Installed())
            {
                LoggerService.Info("[Dependencies] Pre-check WebView2 concluido: runtime ja instalado.");
                return;
            }

            await InstallWebView2Async();
            LoggerService.Info("[Dependencies] Pre-check WebView2 concluido: runtime instalado.");
        }

        public async Task EnsureSqlLocalDbAsync(CancellationToken cancellationToken = default)
        {
            LoggerService.Info("[Dependencies] Verificacao SQL LocalDB iniciada.");
            cancellationToken.ThrowIfCancellationRequested();

            if (!await IsSqlLocalDbInstalledAsync(cancellationToken).ConfigureAwait(false))
            {
                await InstallSqlLocalDbAsync();
            }
            else
            {
                await EnsureSqlLocalDbInstanceAsync(cancellationToken);
            }

            LoggerService.Info("[Dependencies] Verificacao SQL LocalDB concluida.");
        }

        public async Task<StartupDependencyResult> CheckStartupDependenciesAsync(CancellationToken cancellationToken = default)
        {
            var mode = _databaseConfigService.GetDatabaseMode();
            LoggerService.Info($"[Dependencies] Check contextual de startup. DatabaseMode={mode}");

            if (mode == "REDE")
            {
                LoggerService.Info("[Dependencies] Modo rede detectado, ignorando LocalDB.");
                return new StartupDependencyResult
                {
                    DatabaseMode = mode,
                    LocalDbRequired = false,
                    LocalDbInstalled = false,
                    Success = true,
                    CanContinue = true,
                    Message = "Modo rede detectado, ignorando LocalDB."
                };
            }

            if (mode == "NAO_CONFIGURADO")
            {
                LoggerService.Info("[Dependencies] Banco não configurado — verificação de LocalDB adiada para o setup.");
                return new StartupDependencyResult
                {
                    DatabaseMode = mode,
                    LocalDbRequired = false,
                    LocalDbInstalled = false,
                    Success = true,
                    CanContinue = true,
                    Message = "Banco não configurado — prosseguindo para setup."
                };
            }

            var installed = await IsSqlLocalDbInstalledAsync(cancellationToken).ConfigureAwait(false);
            return new StartupDependencyResult
            {
                DatabaseMode = mode,
                LocalDbRequired = true,
                LocalDbInstalled = installed,
                Success = installed,
                CanContinue = true,
                Message = installed
                    ? "Ambiente local validado."
                    : "SQL LocalDB nao encontrado."
            };
        }

        public async Task<StartupDependencyResult> EnsureStartupDependenciesAsync(CancellationToken cancellationToken = default)
        {
            var mode = _databaseConfigService.GetDatabaseMode();
            LoggerService.Info($"[Dependencies] Ensure contextual de startup iniciado. DatabaseMode={mode}");

            if (mode == "REDE")
            {
                LoggerService.Info("[Dependencies] Modo rede detectado, ignorando LocalDB.");
                return new StartupDependencyResult
                {
                    DatabaseMode = mode,
                    LocalDbRequired = false,
                    LocalDbInstalled = false,
                    Success = true,
                    CanContinue = true,
                    Message = "Modo rede detectado, ignorando LocalDB."
                };
            }

            if (mode == "NAO_CONFIGURADO")
            {
                LoggerService.Info("[Dependencies] Banco não configurado — LocalDB será verificado durante o setup.");
                return new StartupDependencyResult
                {
                    DatabaseMode = mode,
                    LocalDbRequired = false,
                    LocalDbInstalled = false,
                    Success = true,
                    CanContinue = true,
                    Message = "Banco não configurado — prosseguindo para setup."
                };
            }

            if (await IsSqlLocalDbInstalledAsync(cancellationToken).ConfigureAwait(false))
            {
                await EnsureSqlLocalDbInstanceAsync(cancellationToken);
                return new StartupDependencyResult
                {
                    DatabaseMode = mode,
                    LocalDbRequired = true,
                    LocalDbInstalled = true,
                    Success = true,
                    CanContinue = true,
                    Message = "Ambiente local validado."
                };
            }

            try
            {
                LoggerService.Info($"[Dependencies] LocalDB requerido para modo {mode}. Tentando instalar.");
                await InstallSqlLocalDbAsync();
                return new StartupDependencyResult
                {
                    DatabaseMode = mode,
                    LocalDbRequired = true,
                    LocalDbInstalled = true,
                    Success = true,
                    CanContinue = true,
                    Message = "SQL LocalDB instalado e validado."
                };
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, $"[Dependencies] Falha nao bloqueante ao validar/instalar LocalDB. DatabaseMode={mode}");
                return new StartupDependencyResult
                {
                    DatabaseMode = mode,
                    LocalDbRequired = true,
                    LocalDbInstalled = false,
                    Success = false,
                    CanContinue = true,
                    Message = "Nao foi possivel validar o ambiente local. O sistema continuara utilizando a configuracao atual."
                };
            }
        }

        public Task EnsureDependenciesAsync()
        {
            return EnsureDependenciesAsync(null, CancellationToken.None);
        }

        public async Task EnsureDependenciesAsync(
            IProgress<DependencyProgress>? progress,
            CancellationToken cancellationToken = default)
        {
            progress?.Report(new DependencyProgress("Verificando componentes...", 10));
            LoggerService.Info("[Dependencies] Verificacao de dependencias iniciada.");

            if (!IsWebView2Installed())
            {
                progress?.Report(new DependencyProgress("Instalando WebView2...", 35));
                await InstallWebView2Async();
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (!await IsSqlLocalDbInstalledAsync(cancellationToken).ConfigureAwait(false))
            {
                progress?.Report(new DependencyProgress("Instalando banco de dados...", 65));
                await InstallSqlLocalDbAsync();
            }
            else
            {
                progress?.Report(new DependencyProgress("Preparando banco de dados local...", 75));
                await EnsureSqlLocalDbInstanceAsync(cancellationToken);
            }

            progress?.Report(new DependencyProgress("Ambiente pronto.", 100));
            LoggerService.Info("[Dependencies] Verificacao de dependencias concluida.");
        }

        private async Task EnsureSqlLocalDbInstanceAsync(CancellationToken cancellationToken)
        {
            var executable = FindSqlLocalDbExecutable();
            if (string.IsNullOrWhiteSpace(executable))
            {
                throw new InvalidOperationException("SqlLocalDB.exe nao foi encontrado apos a instalacao.");
            }

            var instanceName = string.IsNullOrWhiteSpace(_options.LocalDbInstanceName)
                ? "MSSQLLocalDB"
                : _options.LocalDbInstanceName.Trim();

            var info = await RunProcessAsync(executable, $"info \"{instanceName}\"", TimeSpan.FromSeconds(20), cancellationToken);
            if (info.ExitCode != 0)
            {
                LoggerService.Info($"[Dependencies] Criando instancia LocalDB {instanceName}.");
                var create = await RunProcessAsync(executable, $"create \"{instanceName}\"", TimeSpan.FromSeconds(60), cancellationToken);
                if (create.ExitCode != 0)
                {
                    throw new InvalidOperationException($"Falha ao criar instancia LocalDB {instanceName}. ExitCode={create.ExitCode}. {create.Error}");
                }
            }

            var start = await RunProcessAsync(executable, $"start \"{instanceName}\"", TimeSpan.FromSeconds(60), cancellationToken);
            if (start.ExitCode != 0 && !start.Output.Contains("is already started", StringComparison.OrdinalIgnoreCase))
            {
                LoggerService.Info($"[Dependencies] Start LocalDB retornou ExitCode={start.ExitCode}. Output={start.Output}. Error={start.Error}");
            }
        }

        private async Task<string> ResolveInstallerAsync(
            string fileName,
            string? downloadUrl,
            CancellationToken cancellationToken)
        {
            foreach (var candidate in GetInstallerCandidates(fileName))
            {
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            if (string.IsNullOrWhiteSpace(downloadUrl))
            {
                throw new FileNotFoundException(
                    $"Instalador {fileName} nao encontrado. Coloque o arquivo em resources/installers ou configure uma URL de download.");
            }

            var cacheDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MHControladoras",
                "Installers");
            Directory.CreateDirectory(cacheDir);

            var destination = Path.Combine(cacheDir, fileName);
            LoggerService.Info($"[Dependencies] Baixando {fileName} de {downloadUrl}");

            using var httpClient = new HttpClient();
            using var response = await httpClient.GetAsync(downloadUrl, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using var fileStream = File.Create(destination);
            await stream.CopyToAsync(fileStream, cancellationToken);

            return destination;
        }

        private static IEnumerable<string> GetInstallerCandidates(string fileName)
        {
            var baseDir = AppContext.BaseDirectory;
            var currentDir = Directory.GetCurrentDirectory();

            yield return Path.Combine(baseDir, "resources", "installers", fileName);
            yield return Path.Combine(baseDir, "installers", fileName);
            yield return Path.Combine(baseDir, fileName);
            yield return Path.Combine(currentDir, "resources", "installers", fileName);
            yield return Path.Combine(currentDir, "deploy", "AppComandasBootstrapper", "Packages", fileName);
            yield return Path.Combine(currentDir, "scripts", fileName);
        }

        private static DependencyOptions LoadOptions()
        {
            var options = new DependencyOptions();
            var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (!File.Exists(path))
            {
                return options;
            }

            try
            {
                using var document = JsonDocument.Parse(File.ReadAllText(path));
                if (!document.RootElement.TryGetProperty("Dependencies", out var dependencies))
                {
                    return options;
                }

                if (dependencies.TryGetProperty("WebView2InstallerFileName", out var webViewFileName))
                    options.WebView2InstallerFileName = webViewFileName.GetString() ?? options.WebView2InstallerFileName;

                if (dependencies.TryGetProperty("SqlLocalDbInstallerFileName", out var sqlFileName))
                    options.SqlLocalDbInstallerFileName = sqlFileName.GetString() ?? options.SqlLocalDbInstallerFileName;

                if (dependencies.TryGetProperty("WebView2BootstrapperUrl", out var webViewUrl))
                    options.WebView2BootstrapperUrl = webViewUrl.GetString();

                if (dependencies.TryGetProperty("SqlLocalDbInstallerUrl", out var sqlUrl))
                    options.SqlLocalDbInstallerUrl = sqlUrl.GetString();

                if (dependencies.TryGetProperty("LocalDbInstanceName", out var instanceName))
                    options.LocalDbInstanceName = instanceName.GetString() ?? options.LocalDbInstanceName;
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[Dependencies] Falha ao carregar configuracao de dependencias.");
            }

            return options;
        }

        private static string? FindSqlLocalDbExecutable()
        {
            var candidates = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft SQL Server", "170", "Tools", "Binn", "SqlLocalDB.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft SQL Server", "160", "Tools", "Binn", "SqlLocalDB.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft SQL Server", "150", "Tools", "Binn", "SqlLocalDB.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft SQL Server", "140", "Tools", "Binn", "SqlLocalDB.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft SQL Server", "170", "Tools", "Binn", "SqlLocalDB.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft SQL Server", "160", "Tools", "Binn", "SqlLocalDB.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft SQL Server", "150", "Tools", "Binn", "SqlLocalDB.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft SQL Server", "140", "Tools", "Binn", "SqlLocalDB.exe")
            };

            foreach (var candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return "sqllocaldb.exe";
        }

        private static async Task<ProcessResult> RunProcessAsync(
            string fileName,
            string arguments,
            TimeSpan timeout,
            CancellationToken cancellationToken)
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                },
                EnableRaisingEvents = true
            };

            process.Start();

            var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
            var waitTask = process.WaitForExitAsync(cancellationToken);
            var completed = await Task.WhenAny(waitTask, Task.Delay(timeout, cancellationToken));

            if (completed != waitTask)
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch
                {
                    // processo pode ter encerrado entre o timeout e o kill
                }

                throw new TimeoutException($"Timeout ao executar {fileName} {arguments}");
            }

            return new ProcessResult(
                process.ExitCode,
                await outputTask,
                await errorTask);
        }

        private sealed record ProcessResult(int ExitCode, string Output, string Error);
    }
}
