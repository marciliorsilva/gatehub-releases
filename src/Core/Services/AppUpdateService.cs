using System.Reflection;
using System.Text.Json;
using Velopack;
using Velopack.Sources;

namespace comandasXml.Services
{
    public sealed class AppUpdateOptions
    {
        public string Owner { get; set; } = "marciliorsilva";
        public string Repository { get; set; } = "mh-acesso-releases";
        public string? RepositoryUrl { get; set; }
        public string AccessToken { get; set; } = string.Empty;
        public bool IncludePrerelease { get; set; } = false;
        public string? Channel { get; set; }

        public string GetRepositoryUrl()
        {
            var configuredUrl = RepositoryUrl?.Trim();
            if (!string.IsNullOrWhiteSpace(configuredUrl))
            {
                return configuredUrl.EndsWith(".git", StringComparison.OrdinalIgnoreCase)
                    ? configuredUrl[..^4]
                    : configuredUrl;
            }

            var owner = string.IsNullOrWhiteSpace(Owner) ? "marciliorsilva" : Owner.Trim();
            var repository = string.IsNullOrWhiteSpace(Repository) ? "mh-acesso-releases" : Repository.Trim();
            repository = repository.EndsWith(".git", StringComparison.OrdinalIgnoreCase)
                ? repository[..^4]
                : repository;

            return $"https://github.com/{owner}/{repository}";
        }
    }

    public sealed class AppUpdateCheckResult
    {
        public bool IsInstalled { get; init; }
        public bool UpdateAvailable { get; init; }
        public bool CheckFailed { get; init; }
        public string CurrentVersion { get; init; } = "0.0.0";
        public string? TargetVersion { get; init; }
        public string? PackageFileName { get; init; }
        public long? PackageSizeBytes { get; init; }
        public string? ReleaseNotesMarkdown { get; init; }
        public DateTimeOffset? UpdateDetectedAt { get; init; }
        public DateTimeOffset? UpdateDeadline { get; init; }
        public bool IsMandatory { get; init; }
        public int? DaysRemaining { get; init; }
        public string SourceUrl { get; init; } = string.Empty;
        public string Message { get; init; } = string.Empty;
    }

    public sealed class AppUpdateNoticeState
    {
        public string AvailableVersion { get; set; } = string.Empty;
        public DateTimeOffset UpdateDetectedAt { get; set; }
        public DateTimeOffset UpdateDeadline { get; set; }
    }

    /// <summary>
    /// Integração base com Velopack. Este serviço não roda atualização automática.
    /// Chamadas de download/aplicação devem ser acionadas explicitamente pela UI ou por fluxo futuro.
    /// </summary>
    public sealed class AppUpdateService
    {
        private readonly AppUpdateOptions _options;
        private readonly SemaphoreSlim _operationLock = new(1, 1);
        private UpdateInfo? _lastUpdateInfo;
        private static readonly TimeSpan MandatoryGracePeriod = TimeSpan.FromDays(7);

        public AppUpdateService()
            : this(LoadOptions())
        {
        }

        public AppUpdateService(AppUpdateOptions options)
        {
            _options = options;
        }

        public async Task<AppUpdateCheckResult> CheckForUpdatesAsync(CancellationToken cancellationToken = default)
        {
            await _operationLock.WaitAsync(cancellationToken);
            try
            {
                var manager = CreateUpdateManager();
                var sourceUrl = _options.GetRepositoryUrl();
                var currentVersion = manager.CurrentVersion?.ToString() ?? GetAssemblyVersion();

                if (!manager.IsInstalled)
                {
                    _lastUpdateInfo = null;
                    ClearNoticeState();
                    return new AppUpdateCheckResult
                    {
                        IsInstalled = false,
                        UpdateAvailable = false,
                        CurrentVersion = currentVersion,
                        SourceUrl = sourceUrl,
                        Message = "Aplicação não está instalada via Velopack; checagem remota ignorada."
                    };
                }

                LoggerService.Info($"[AppUpdate] Checando updates em {sourceUrl}.");
                var updateInfo = await manager.CheckForUpdatesAsync();
                _lastUpdateInfo = updateInfo;

                if (updateInfo == null)
                {
                    ClearNoticeState();
                    return new AppUpdateCheckResult
                    {
                        IsInstalled = true,
                        UpdateAvailable = false,
                        CurrentVersion = currentVersion,
                        SourceUrl = sourceUrl,
                        Message = "Nenhuma atualização disponível."
                    };
                }

                var target = updateInfo.TargetFullRelease;
                var targetVersion = target.Version?.ToString();
                var noticeState = RegisterNoticeState(targetVersion);
                return new AppUpdateCheckResult
                {
                    IsInstalled = true,
                    UpdateAvailable = true,
                    CurrentVersion = currentVersion,
                    TargetVersion = targetVersion,
                    PackageFileName = target.FileName,
                    PackageSizeBytes = target.Size,
                    ReleaseNotesMarkdown = target.NotesMarkdown,
                    UpdateDetectedAt = noticeState?.UpdateDetectedAt,
                    UpdateDeadline = noticeState?.UpdateDeadline,
                    IsMandatory = noticeState?.UpdateDeadline <= DateTimeOffset.UtcNow,
                    DaysRemaining = CalculateDaysRemaining(noticeState),
                    SourceUrl = sourceUrl,
                    Message = "Atualização disponível."
                };
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("VelopackLocator"))
            {
                // App rodando fora de instalação Velopack (dev/debug). Não é erro — log como Info.
                LoggerService.Info("[AppUpdate] Velopack não inicializado (modo dev/não instalado). Checagem ignorada.");
                return new AppUpdateCheckResult
                {
                    IsInstalled = false,
                    UpdateAvailable = false,
                    CheckFailed = false,
                    CurrentVersion = GetAssemblyVersion(),
                    SourceUrl = _options.GetRepositoryUrl(),
                    Message = "Aplicação não está instalada via Velopack."
                };
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[AppUpdate] Erro ao checar atualização.");
                var noticeState = LoadNoticeState();
                return new AppUpdateCheckResult
                {
                    IsInstalled = true,
                    UpdateAvailable = noticeState != null,
                    CheckFailed = true,
                    CurrentVersion = GetAssemblyVersion(),
                    TargetVersion = noticeState?.AvailableVersion,
                    UpdateDetectedAt = noticeState?.UpdateDetectedAt,
                    UpdateDeadline = noticeState?.UpdateDeadline,
                    IsMandatory = false,
                    DaysRemaining = CalculateDaysRemaining(noticeState),
                    SourceUrl = _options.GetRepositoryUrl(),
                    Message = "Não foi possível verificar atualizações agora. Verifique sua conexão e tente novamente."
                };
            }
            finally
            {
                _operationLock.Release();
            }
        }

        public async Task<bool> DownloadUpdateAsync(
            Action<int>? progress = null,
            CancellationToken cancellationToken = default)
        {
            await _operationLock.WaitAsync(cancellationToken);
            try
            {
                var manager = CreateUpdateManager();
                if (!manager.IsInstalled)
                {
                    LoggerService.Info("[AppUpdate] Download ignorado: aplicação não instalada via Velopack.");
                    return false;
                }

                var updateInfo = _lastUpdateInfo ?? await manager.CheckForUpdatesAsync();
                if (updateInfo == null)
                {
                    LoggerService.Info("[AppUpdate] Download ignorado: nenhuma atualização disponível.");
                    return false;
                }

                LoggerService.Info($"[AppUpdate] Baixando update {updateInfo.TargetFullRelease.Version}.");
                await manager.DownloadUpdatesAsync(updateInfo, progress, cancellationToken);
                _lastUpdateInfo = updateInfo;
                return true;
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[AppUpdate] Erro ao baixar atualização.");
                return false;
            }
            finally
            {
                _operationLock.Release();
            }
        }

        public async Task<bool> ApplyUpdateAndRestartAsync(
            Func<Task>? prepareForExitAsync = null,
            string[]? restartArgs = null,
            CancellationToken cancellationToken = default)
        {
            await _operationLock.WaitAsync(cancellationToken);
            try
            {
                var manager = CreateUpdateManager();
                if (!manager.IsInstalled)
                {
                    LoggerService.Info("[AppUpdate] Aplicação de update ignorada: aplicação não instalada via Velopack.");
                    return false;
                }

                var updateToApply = manager.UpdatePendingRestart ?? _lastUpdateInfo?.TargetFullRelease;
                if (updateToApply == null)
                {
                    LoggerService.Info("[AppUpdate] Nenhum update pendente para aplicar.");
                    return false;
                }

                if (prepareForExitAsync != null)
                {
                    await prepareForExitAsync();
                }

                LoggerService.Info($"[AppUpdate] Iniciando aplicação de update {updateToApply.Version}.");
                await manager.WaitExitThenApplyUpdatesAsync(updateToApply, silent: false, restart: true, restartArgs: restartArgs);
                Environment.Exit(0);
                return true;
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[AppUpdate] Erro ao aplicar atualização.");
                return false;
            }
            finally
            {
                _operationLock.Release();
            }
        }

        private UpdateManager CreateUpdateManager()
        {
            var source = new GithubSource(
                _options.GetRepositoryUrl(),
                _options.AccessToken,
                _options.IncludePrerelease);

            var options = new UpdateOptions();
            if (!string.IsNullOrWhiteSpace(_options.Channel))
            {
                options.ExplicitChannel = _options.Channel;
            }

            return new UpdateManager(source, options);
        }

        private static AppUpdateOptions LoadOptions()
        {
            var options = new AppUpdateOptions();
            var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (!File.Exists(path))
            {
                return options;
            }

            try
            {
                using var document = JsonDocument.Parse(File.ReadAllText(path));
                if (!document.RootElement.TryGetProperty("Updates", out var updates))
                {
                    return options;
                }

                if (updates.TryGetProperty("GitHubOwner", out var owner))
                    options.Owner = owner.GetString() ?? options.Owner;

                if (updates.TryGetProperty("GitHubRepository", out var repository))
                    options.Repository = repository.GetString() ?? options.Repository;

                if (updates.TryGetProperty("GitHubRepositoryUrl", out var repositoryUrl))
                    options.RepositoryUrl = repositoryUrl.GetString();

                if (updates.TryGetProperty("GitHubAccessToken", out var token))
                    options.AccessToken = token.GetString() ?? string.Empty;

                if (updates.TryGetProperty("IncludePrerelease", out var prerelease))
                    options.IncludePrerelease = prerelease.GetBoolean();

                if (updates.TryGetProperty("Channel", out var channel))
                    options.Channel = channel.GetString();
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[AppUpdate] Erro ao carregar configuração de update. Usando defaults.");
            }

            return options;
        }

        private static string GetAssemblyVersion()
        {
            var asm = Assembly.GetExecutingAssembly();
            var informational = asm
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
                ?.InformationalVersion;

            if (!string.IsNullOrWhiteSpace(informational))
            {
                var plusIdx = informational.IndexOf('+');
                return plusIdx >= 0 ? informational[..plusIdx] : informational;
            }

            return asm.GetName().Version?.ToString(3) ?? "0.0.0";
        }

        private static AppUpdateNoticeState? RegisterNoticeState(string? availableVersion)
        {
            if (string.IsNullOrWhiteSpace(availableVersion))
            {
                return null;
            }

            var existing = LoadNoticeState();
            if (existing != null &&
                string.Equals(existing.AvailableVersion, availableVersion, StringComparison.OrdinalIgnoreCase))
            {
                return existing;
            }

            var detectedAt = DateTimeOffset.UtcNow;
            var state = new AppUpdateNoticeState
            {
                AvailableVersion = availableVersion,
                UpdateDetectedAt = detectedAt,
                UpdateDeadline = detectedAt.Add(MandatoryGracePeriod)
            };

            SaveNoticeState(state);
            LoggerService.Info($"[AppUpdate] Nova versão detectada: {availableVersion}. Deadline={state.UpdateDeadline:O}");
            return state;
        }

        private static int? CalculateDaysRemaining(AppUpdateNoticeState? state)
        {
            if (state == null)
            {
                return null;
            }

            var remaining = state.UpdateDeadline - DateTimeOffset.UtcNow;
            if (remaining <= TimeSpan.Zero)
            {
                return 0;
            }

            return Math.Max(1, (int)Math.Ceiling(remaining.TotalDays));
        }

        private static AppUpdateNoticeState? LoadNoticeState()
        {
            var path = GetNoticeStatePath();
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                var state = JsonSerializer.Deserialize<AppUpdateNoticeState>(File.ReadAllText(path));
                return string.IsNullOrWhiteSpace(state?.AvailableVersion) ? null : state;
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[AppUpdate] Erro ao carregar estado local de aviso de update.");
                return null;
            }
        }

        private static void SaveNoticeState(AppUpdateNoticeState state)
        {
            var path = GetNoticeStatePath();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var json = JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json);
        }

        private static void ClearNoticeState()
        {
            var path = GetNoticeStatePath();
            if (!File.Exists(path))
            {
                return;
            }

            try
            {
                File.Delete(path);
                LoggerService.Info("[AppUpdate] Estado local de aviso de update removido.");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[AppUpdate] Erro ao remover estado local de aviso de update.");
            }
        }

        private static string GetNoticeStatePath()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MHControladoras",
                "updates",
                "update-notice.json");
        }
    }
}
