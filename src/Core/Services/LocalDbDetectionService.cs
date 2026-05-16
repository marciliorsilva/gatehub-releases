using System.Diagnostics;

namespace comandasXml.Services
{
    /// <summary>
    /// Servico para detectar a instalacao do SQL Server LocalDB.
    /// </summary>
    public class LocalDbDetectionService
    {
        private const string DefaultInstanceName = "MSSQLLocalDB";
        private static string? _cachedExecutablePath;

        private static readonly string[] KnownExecutableRelativePaths =
        {
            Path.Combine("Microsoft SQL Server", "160", "LocalDB", "Binn", "SqlLocalDB.exe"),
            Path.Combine("Microsoft SQL Server", "160", "Tools", "Binn", "SqlLocalDB.exe"),
            Path.Combine("Microsoft SQL Server", "150", "LocalDB", "Binn", "SqlLocalDB.exe"),
            Path.Combine("Microsoft SQL Server", "150", "Tools", "Binn", "SqlLocalDB.exe"),
            Path.Combine("Microsoft SQL Server", "140", "LocalDB", "Binn", "SqlLocalDB.exe"),
            Path.Combine("Microsoft SQL Server", "140", "Tools", "Binn", "SqlLocalDB.exe"),
            Path.Combine("Microsoft SQL Server", "130", "LocalDB", "Binn", "SqlLocalDB.exe"),
            Path.Combine("Microsoft SQL Server", "130", "Tools", "Binn", "SqlLocalDB.exe"),
            Path.Combine("Microsoft SQL Server", "120", "LocalDB", "Binn", "SqlLocalDB.exe"),
            Path.Combine("Microsoft SQL Server", "120", "Tools", "Binn", "SqlLocalDB.exe"),
            Path.Combine("Microsoft SQL Server", "110", "LocalDB", "Binn", "SqlLocalDB.exe"),
            Path.Combine("Microsoft SQL Server", "110", "Tools", "Binn", "SqlLocalDB.exe")
        };

        public string SqlLocalDbExecutable
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(_cachedExecutablePath) && File.Exists(_cachedExecutablePath))
                {
                    return _cachedExecutablePath;
                }

                _cachedExecutablePath = FindSqlLocalDbExecutable();
                return _cachedExecutablePath;
            }
        }

        public void ResetCache()
        {
            _cachedExecutablePath = null;
        }

        public string? TryGetExecutablePath(bool forceRefresh = false)
        {
            if (forceRefresh)
            {
                ResetCache();
            }

            var executablePath = SqlLocalDbExecutable;
            if (string.Equals(executablePath, "SqlLocalDB.exe", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return File.Exists(executablePath) ? executablePath : null;
        }

        public bool WaitForExecutableAvailability(TimeSpan timeout, TimeSpan? pollInterval = null)
        {
            var interval = pollInterval ?? TimeSpan.FromSeconds(2);
            var startedAt = DateTime.UtcNow;

            while (DateTime.UtcNow - startedAt < timeout)
            {
                ResetCache();
                if (IsSqlLocalDbExecutableAvailable())
                {
                    return true;
                }

                Thread.Sleep(interval);
            }

            return false;
        }

        private string FindSqlLocalDbExecutable()
        {
            Console.WriteLine("[LocalDB Detection] Buscando SqlLocalDB.exe...");
            LoggerService.Debug("[LocalDbDetectionService] Iniciando busca pelo SqlLocalDB.exe");

            var basePaths = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            }
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

            foreach (var basePath in basePaths)
            {
                foreach (var relativePath in KnownExecutableRelativePaths)
                {
                    var candidate = Path.Combine(basePath, relativePath);
                    LoggerService.Debug($"[LocalDbDetectionService] Testando caminho do SqlLocalDB.exe: {candidate}");
                    if (File.Exists(candidate))
                    {
                        LoggerService.Debug($"[LocalDbDetectionService] SqlLocalDB.exe encontrado em caminho conhecido: {candidate}");
                        return candidate;
                    }
                }
            }

            var whereResolved = ResolveFromWhere();
            if (!string.IsNullOrWhiteSpace(whereResolved))
            {
                LoggerService.Debug($"[LocalDbDetectionService] SqlLocalDB.exe encontrado via where.exe: {whereResolved}");
                return whereResolved;
            }

            foreach (var basePath in basePaths)
            {
                var sqlServerRoot = Path.Combine(basePath, "Microsoft SQL Server");
                if (!Directory.Exists(sqlServerRoot))
                {
                    continue;
                }

                var recursiveMatch = SearchRecursively(sqlServerRoot, "SqlLocalDB.exe", maxDepth: 6);
                if (!string.IsNullOrWhiteSpace(recursiveMatch))
                {
                    LoggerService.Debug($"[LocalDbDetectionService] SqlLocalDB.exe encontrado recursivamente: {recursiveMatch}");
                    return recursiveMatch;
                }
            }

            LoggerService.Warning("[LocalDbDetectionService] SqlLocalDB.exe nao encontrado em nenhum local padrao; usando fallback de PATH");
            return "SqlLocalDB.exe";
        }

        private string? ResolveFromWhere()
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "where.exe",
                    Arguments = "SqlLocalDB.exe",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = Process.Start(startInfo);
                if (process == null)
                {
                    return null;
                }

                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    return null;
                }

                var candidates = process.StandardOutput.ReadToEnd()
                    .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

                return candidates.FirstOrDefault(File.Exists);
            }
            catch
            {
                return null;
            }
        }

        private string? SearchRecursively(string directory, string fileName, int maxDepth, int currentDepth = 0)
        {
            if (currentDepth > maxDepth)
            {
                return null;
            }

            try
            {
                var files = Directory.GetFiles(directory, fileName, SearchOption.TopDirectoryOnly);
                if (files.Length > 0)
                {
                    return files[0];
                }

                foreach (var subdirectory in Directory.GetDirectories(directory))
                {
                    var result = SearchRecursively(subdirectory, fileName, maxDepth, currentDepth + 1);
                    if (!string.IsNullOrWhiteSpace(result))
                    {
                        return result;
                    }
                }
            }
            catch
            {
            }

            return null;
        }

        public bool IsSqlLocalDbExecutableAvailable()
        {
            try
            {
                var executablePath = SqlLocalDbExecutable;
                if (!string.Equals(executablePath, "SqlLocalDB.exe", StringComparison.OrdinalIgnoreCase) &&
                    !File.Exists(executablePath))
                {
                    LoggerService.Warning($"[LocalDbDetectionService] Executavel SqlLocalDB.exe nao encontrado em: {executablePath}");
                    return false;
                }

                var startInfo = new ProcessStartInfo
                {
                    FileName = executablePath,
                    Arguments = "info",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = Process.Start(startInfo);
                if (process == null)
                {
                    LoggerService.Warning("[LocalDbDetectionService] Nao foi possivel iniciar o processo SqlLocalDB.exe para verificacao");
                    return false;
                }

                process.WaitForExit();
                return process.ExitCode == 0;
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[LocalDbDetectionService] Erro ao verificar disponibilidade do SqlLocalDB.exe");
                return false;
            }
        }

        public bool IsLocalDbInstalled()
        {
            try
            {
                if (!IsSqlLocalDbExecutableAvailable())
                {
                    LoggerService.Warning("[LocalDbDetectionService] Verificacao de instalacao falhou: SqlLocalDB.exe nao disponivel");
                    return false;
                }

                return GetInstalledInstances().Contains(DefaultInstanceName, StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[LocalDbDetectionService] Erro ao verificar instalacao do LocalDB");
                return false;
            }
        }

        public List<string> GetInstalledInstances()
        {
            var instances = new List<string>();

            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = SqlLocalDbExecutable,
                    Arguments = "info",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = Process.Start(startInfo);
                if (process == null)
                {
                    LoggerService.Warning("[LocalDbDetectionService] Nao foi possivel iniciar processo para listar instancias LocalDB");
                    return instances;
                }

                process.WaitForExit();

                if (process.ExitCode != 0)
                {
                    return instances;
                }

                var lines = process.StandardOutput.ReadToEnd()
                    .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

                foreach (var line in lines)
                {
                    var value = line.Trim();
                    if (string.IsNullOrWhiteSpace(value) || value.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    instances.Add(value);
                }
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[LocalDbDetectionService] Excecao ao listar instancias LocalDB");
            }

            return instances;
        }

        public (bool isInstalled, string version, string path, List<string> instances) GetDetailedInfo()
        {
            var executablePath = SqlLocalDbExecutable;
            var instances = GetInstalledInstances();
            var version = "Desconhecida";

            if (!string.Equals(executablePath, "SqlLocalDB.exe", StringComparison.OrdinalIgnoreCase))
            {
                var versionMatch = System.Text.RegularExpressions.Regex.Match(executablePath, @"\\(\d{3})\\");
                if (versionMatch.Success)
                {
                    version = versionMatch.Groups[1].Value switch
                    {
                        "160" => "SQL Server 2022 (16.0)",
                        "150" => "SQL Server 2019 (15.0)",
                        "140" => "SQL Server 2017 (14.0)",
                        "130" => "SQL Server 2016 (13.0)",
                        "120" => "SQL Server 2014 (12.0)",
                        "110" => "SQL Server 2012 (11.0)",
                        _ => $"Versao {versionMatch.Groups[1].Value}"
                    };
                }
            }

            return (IsLocalDbInstalled(), version, executablePath, instances);
        }
    }
}
