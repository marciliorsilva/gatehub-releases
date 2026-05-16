using System.Data.SqlClient;
using System.Reflection;
using System.Diagnostics;
using comandasXml.Services;
using comandasXml.Services.Realtime;

namespace comandasXml.IPC.Handlers.Admin
{
    /// <summary>
    /// Diagnóstico operacional completo para ADMIN_MASTER.
    /// Agrega banco, XML, realtime, versão e licença em uma única chamada.
    /// Queries limitadas e timeout curto para não impactar operação em pico.
    /// </summary>
    public class GetDiagnosticInfoHandler : IIPCHandler
    {
        private readonly DatabaseConfigService _dbConfig;
        private readonly RealtimeCoordinator _realtime;

        public string ActionName => IPCActions.GET_DIAGNOSTIC_INFO;

        public GetDiagnosticInfoHandler(DatabaseConfigService dbConfig, RealtimeCoordinator realtime)
        {
            _dbConfig = dbConfig;
            _realtime = realtime;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            var db       = await CollectDbAsync();
            var xml      = await CollectXmlAsync();
            var realtime = CollectRealtime();
            var update   = CollectUpdate();
            var license  = await CollectLicenseAsync();

            return IPCResponse.CreateSuccess(new
            {
                collectedAt = DateTime.UtcNow,
                database    = db,
                xml,
                realtime,
                update,
                license,
            }, message.RequestId);
        }

        // ── Database ──────────────────────────────────────────────────────────────

        private async Task<object> CollectDbAsync()
        {
            var cfg = _dbConfig.GetDatabaseConfig();
            var masked = MaskConnectionString(cfg.ConnectionString);

            try
            {
                var sw = Stopwatch.StartNew();
                using var conn = new SqlConnection(
                    BuildTimeoutConnectionString(cfg.ConnectionString, 5));
                await conn.OpenAsync();
                sw.Stop();
                long latencyMs = sw.ElapsedMilliseconds;

                // Check migrations: key columns
                var migrations = await CheckMigrationsAsync(conn);

                // Duplicate active uses
                int duplicates = 0;
                using (var cmd = new SqlCommand(
                    "SELECT COUNT(*) FROM comanda_uso WHERE data_saida IS NULL " +
                    "GROUP BY comanda_id HAVING COUNT(*) > 1", conn))
                {
                    int rows = 0;
                    using var rdr = await cmd.ExecuteReaderAsync();
                    while (await rdr.ReadAsync()) rows++;
                    duplicates = rows;
                }

                // Unique index on comanda_uso
                bool hasUniqueIndex = false;
                using (var cmd = new SqlCommand(
                    "SELECT COUNT(*) FROM sys.indexes WHERE name='UX_ComandaUso_AtivoUnico'", conn))
                    hasUniqueIndex = (int)await cmd.ExecuteScalarAsync() > 0;

                return new
                {
                    status       = "ok",
                    latencyMs,
                    connectionString = masked,
                    migrations,
                    duplicateActiveUses = duplicates,
                    hasUniqueIndex,
                };
            }
            catch (Exception ex)
            {
                return new
                {
                    status           = "error",
                    error            = ex.Message,
                    connectionString = masked,
                };
            }
        }

        private static async Task<object> CheckMigrationsAsync(SqlConnection conn)
        {
            static async Task<bool> ColExists(SqlConnection c, string table, string col)
            {
                using var cmd = new SqlCommand(
                    "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS " +
                    "WHERE TABLE_NAME=@t AND COLUMN_NAME=@c", c);
                cmd.Parameters.AddWithValue("@t", table);
                cmd.Parameters.AddWithValue("@c", col);
                return (int)await cmd.ExecuteScalarAsync() > 0;
            }

            return new
            {
                passwordSalt           = await ColExists(conn, "Users", "PasswordSalt"),
                passwordHashVersion    = await ColExists(conn, "Users", "PasswordHashVersion"),
                comandaUsoStatus       = await ColExists(conn, "comanda_uso", "status"),
                comandaUsoTipoOrigem   = await ColExists(conn, "comanda_uso", "tipo_origem"),
                controladoraAcesso     = await TableExists(conn, "controladora_acesso"),
            };
        }

        private static async Task<bool> TableExists(SqlConnection conn, string table)
        {
            using var cmd = new SqlCommand(
                "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME=@t", conn);
            cmd.Parameters.AddWithValue("@t", table);
            return (int)await cmd.ExecuteScalarAsync() > 0;
        }

        private static string BuildTimeoutConnectionString(string cs, int timeoutSeconds)
        {
            if (string.IsNullOrWhiteSpace(cs)) return cs;
            var builder = new System.Data.SqlClient.SqlConnectionStringBuilder(cs)
            {
                ConnectTimeout = timeoutSeconds,
            };
            return builder.ConnectionString;
        }

        private static string MaskConnectionString(string? cs)
        {
            if (string.IsNullOrWhiteSpace(cs)) return "(não configurado)";
            try
            {
                var b = new System.Data.SqlClient.SqlConnectionStringBuilder(cs);
                if (!string.IsNullOrEmpty(b.Password)) b.Password = "***";
                return b.ConnectionString;
            }
            catch
            {
                return "(inválido)";
            }
        }

        // ── XML ───────────────────────────────────────────────────────────────────

        private static async Task<object> CollectXmlAsync()
        {
            try
            {
                var svc = new AppSettingsService();
                var (ok, folder, _) = await svc.GetXmlFolderPathAsync();
                if (!ok || string.IsNullOrWhiteSpace(folder))
                    return new { configured = false };

                bool exists = Directory.Exists(folder);
                DateTime? lastWrite = null;
                int fileCount = 0;

                if (exists)
                {
                    try
                    {
                        var files = Directory.GetFiles(folder, "*.xml", SearchOption.TopDirectoryOnly);
                        fileCount = files.Length;
                        if (files.Length > 0)
                            lastWrite = files.Select(f => File.GetLastWriteTimeUtc(f)).Max();
                    }
                    catch { }
                }

                return new
                {
                    configured  = true,
                    folder,
                    folderExists = exists,
                    xmlFileCount = fileCount,
                    lastWriteUtc = lastWrite,
                };
            }
            catch (Exception ex)
            {
                return new { configured = false, error = ex.Message };
            }
        }

        // ── Realtime ─────────────────────────────────────────────────────────────

        private object CollectRealtime()
        {
            try
            {
                var s = _realtime.GetStatus();
                return new
                {
                    enabled         = s.Enabled,
                    mode            = s.Mode,
                    role            = s.Role,
                    serverAddress   = s.ServerAddress,
                    connectedClients = s.ConnectedClients,
                    connectedAt     = s.ConnectedAt,
                    sentCount       = s.SentEventsCount,
                    receivedCount   = s.ReceivedEventsCount,
                    lastEventAt     = s.LastEventAt,
                    error           = s.Error,
                };
            }
            catch (Exception ex)
            {
                return new { error = ex.Message };
            }
        }

        // ── Update / version ─────────────────────────────────────────────────────

        private static object CollectUpdate()
        {
            try
            {
                var asm     = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
                var version = asm.GetName().Version?.ToString() ?? "?";
                var infoVer = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
                                ?.InformationalVersion ?? version;
                return new { version = infoVer, assemblyVersion = version };
            }
            catch (Exception ex)
            {
                return new { error = ex.Message };
            }
        }

        // ── License ───────────────────────────────────────────────────────────────

        private static async Task<object> CollectLicenseAsync()
        {
            try
            {
                var svc    = new LicenseService();
                var result = await svc.CheckLicenseAsync();
                return new
                {
                    isLicensed       = result.IsLicensed,
                    status           = result.Status,
                    expirationDate   = result.LicenseData?.ExpirationDate,
                    offlineGraceDays = result.LicenseData?.OfflineGraceDays ?? 7,
                    blocked          = result.LicenseData?.Blocked ?? false,
                };
            }
            catch (Exception ex)
            {
                return new { error = ex.Message };
            }
        }
    }
}
