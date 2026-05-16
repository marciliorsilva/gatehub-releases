using System.Text.Json;
using comandasXml.Services.Exceptions;

namespace comandasXml.Services
{
    /// <summary>
    /// Singleton thread-safe que mantém a connection string em memória.
    /// Elimina leituras redundantes do disco a cada operação de banco e serve como
    /// ponto úúnico de configuração para todos os serviços que herdam BaseService.
    ///
    /// Uso:
    ///   string cs = DatabaseConnectionManager.Instance.GetConnectionString();
    ///
    /// Quando a configuração muda (SaveDatabaseConfig), chamar:
    ///   DatabaseConnectionManager.Instance.Invalidate();
    /// </summary>
    public sealed class DatabaseConnectionManager
    {
        // ── Singleton ──────────────────────────────────────────────────────────
        private static readonly Lazy<DatabaseConnectionManager> _lazy =
            new(() => new DatabaseConnectionManager(), LazyThreadSafetyMode.ExecutionAndPublication);

        public static DatabaseConnectionManager Instance => _lazy.Value;

        // ── Estado interno ─────────────────────────────────────────────────────
        private readonly ReaderWriterLockSlim _rwLock = new(LockRecursionPolicy.NoRecursion);
        private string? _cachedConnectionString;

        private DatabaseConnectionManager() { }

        // ── API pública ────────────────────────────────────────────────────────

        /// <summary>
        /// Retorna a connection string em cache.
        /// Na primeira chamada (ou após Invalidate) lê do disco.
        /// Lança DatabaseNotConfiguredException se nenhuma config válida for encontrada.
        /// </summary>
        public string GetConnectionString()
        {
            // Leitura rápida com lock compartilhado
            _rwLock.EnterReadLock();
            try
            {
                if (_cachedConnectionString != null)
                    return _cachedConnectionString;
            }
            finally
            {
                _rwLock.ExitReadLock();
            }

            // Cache vazio — carregar do disco com lock exclusivo
            _rwLock.EnterWriteLock();
            try
            {
                // Double-check após obter write lock
                if (_cachedConnectionString != null)
                    return _cachedConnectionString;

                _cachedConnectionString = LoadFromDisk();
                Console.WriteLine("[DatabaseConnectionManager] Connection string carregada e armazenada em cache.");
                LoggerService.Debug("[DatabaseConnectionManager] Connection string carregada do disco e armazenada em cache");
                return _cachedConnectionString;
            }
            finally
            {
                _rwLock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Invalida o cache. Deve ser chamado sempre que DatabaseConfigService.SaveDatabaseConfig() for invocado.
        /// A próxima chamada a GetConnectionString() vai reler o arquivo atualizado.
        /// </summary>
        public void Invalidate()
        {
            _rwLock.EnterWriteLock();
            try
            {
                _cachedConnectionString = null;
                Console.WriteLine("[DatabaseConnectionManager] Cache invalidado — será relido na próxima operação.");
                LoggerService.Debug("[DatabaseConnectionManager] Cache de connection string invalidado");
            }
            finally
            {
                _rwLock.ExitWriteLock();
            }
        }

        // ── Leitura do arquivo ─────────────────────────────────────────────────

        /// <summary>
        /// Lê a connection string do arquivo de configuração.
        /// Busca em dois locais em ordem de prioridade:
        ///   1) %LOCALAPPDATA%\MHControladoras\appsettings.json  (configuração do usuário)
        ///   2) &lt;exe_dir&gt;\appsettings.json                    (fallback dev / CI)
        /// </summary>
        private static string LoadFromDisk()
        {
            string localAppData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MHControladoras", "appsettings.json");

            string exeDir = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");

            foreach (string candidatePath in new[] { localAppData, exeDir })
            {
                if (!File.Exists(candidatePath))
                    continue;

                try
                {
                    string json = File.ReadAllText(candidatePath);
                    using var doc = JsonDocument.Parse(json);

                    if (doc.RootElement.TryGetProperty("Database", out var dbElem) &&
                        dbElem.TryGetProperty("ConnectionString", out var csElem))
                    {
                        string? cs = csElem.GetString();
                        if (!string.IsNullOrWhiteSpace(cs))
                        {
                            Console.WriteLine($"[DatabaseConnectionManager] ConnectionString lida de: {candidatePath}");
                            LoggerService.Debug($"[DatabaseConnectionManager] ConnectionString lida de: {candidatePath}");
                            return cs;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[DatabaseConnectionManager] Erro ao ler {candidatePath}: {ex.Message}");
                    LoggerService.Error(ex, $"[DatabaseConnectionManager] Erro ao ler arquivo de configuração: {candidatePath}");
                }
            }

            Console.WriteLine("[DatabaseConnectionManager] ⚠ Nenhuma configuração válida encontrada.");
            LoggerService.Warning("[DatabaseConnectionManager] Nenhuma configuração de banco de dados válida encontrada em nenhum local de busca");
            throw new DatabaseNotConfiguredException();
        }
    }
}
