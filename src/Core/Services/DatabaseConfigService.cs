using System.Data.SqlClient;
using System.Text.Json;

namespace comandasXml.Services
{
    public class DatabaseConfigService
    {
        private readonly string _appSettingsPath;
        private readonly string _configDirectory;

        private const string LocalConnectionString =
            "Server=(localdb)\\MSSQLLocalDB;Database=MHControladorasDB;Integrated Security=true;TrustServerCertificate=true;";

        public DatabaseConfigService()
        {
            _configDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MHControladoras"
            );

            Directory.CreateDirectory(_configDirectory);
            _appSettingsPath = Path.Combine(_configDirectory, "appsettings.json");
            LoggerService.Debug($"DatabaseConfigService inicializado - Path: {_appSettingsPath}");
        }

        public string ConfigFilePath => _appSettingsPath;

        public DatabaseConfig GetDatabaseConfig()
        {
            try
            {
                if (!File.Exists(_appSettingsPath))
                    return GetDefaultConfig();

                string json = File.ReadAllText(_appSettingsPath);
                using var document = JsonDocument.Parse(json);

                if (document.RootElement.TryGetProperty("Database", out var dbElement))
                {
                    return new DatabaseConfig
                    {
                        Type = "local",
                        ConnectionString = dbElement.TryGetProperty("ConnectionString", out var connElem)
                            ? connElem.GetString() ?? string.Empty
                            : string.Empty
                    };
                }

                return GetDefaultConfig();
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "Erro ao carregar configuração de banco");
                return GetDefaultConfig();
            }
        }

        public string GetDatabaseMode()
        {
            try
            {
                if (!File.Exists(_appSettingsPath))
                    return "NAO_CONFIGURADO";

                string json = File.ReadAllText(_appSettingsPath);
                using var document = JsonDocument.Parse(json);

                if (!document.RootElement.TryGetProperty("Database", out var dbElement))
                    return "NAO_CONFIGURADO";

                var setupCompleted = dbElement.TryGetProperty("SetupCompleted", out var setupElem) && setupElem.GetBoolean();
                var connectionString = dbElement.TryGetProperty("ConnectionString", out var connElem)
                    ? connElem.GetString()
                    : null;

                if (!setupCompleted || string.IsNullOrWhiteSpace(connectionString))
                    return "NAO_CONFIGURADO";

                LoggerService.Info("[DatabaseConfigService] Modo de banco: LOCAL");
                return "LOCAL";
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[DatabaseConfigService] Erro ao detectar modo de banco.");
                return "NAO_CONFIGURADO";
            }
        }

        public void SaveDatabaseConfig(DatabaseConfig config, bool setupCompleted = false)
        {
            LoggerService.Info($"Salvando configuração de banco: Type=local, SetupCompleted={setupCompleted}");

            try
            {
                string json = File.Exists(_appSettingsPath)
                    ? File.ReadAllText(_appSettingsPath)
                    : "{}";

                using var document = JsonDocument.Parse(json);
                using var stream = new MemoryStream();
                using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });

                writer.WriteStartObject();
                foreach (var property in document.RootElement.EnumerateObject())
                {
                    if (property.Name != "Database")
                        property.WriteTo(writer);
                }

                writer.WritePropertyName("Database");
                writer.WriteStartObject();
                writer.WriteString("Type", "local");
                writer.WriteString("ConnectionString", LocalConnectionString);
                writer.WriteBoolean("SetupCompleted", setupCompleted);
                writer.WriteEndObject();
                writer.WriteEndObject();
                writer.Flush();

                File.WriteAllText(_appSettingsPath, System.Text.Encoding.UTF8.GetString(stream.ToArray()));
                DatabaseConnectionManager.Instance.Invalidate();

                LoggerService.Info("Configuração de banco salva com sucesso");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "Erro ao salvar configuração de banco");
                throw new Exception($"Erro ao salvar configuração: {ex.Message}");
            }
        }

        public bool IsSetupCompleted()
        {
            try
            {
                if (!File.Exists(_appSettingsPath)) return false;

                string json = File.ReadAllText(_appSettingsPath);
                using var document = JsonDocument.Parse(json);

                if (document.RootElement.TryGetProperty("Database", out var dbElement))
                {
                    if (dbElement.TryGetProperty("SetupCompleted", out var setupElem))
                        return setupElem.GetBoolean();
                }

                return false;
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "Erro ao verificar SetupCompleted");
                return false;
            }
        }

        public async Task<bool> TestConnectionAsync(DatabaseConfig config)
        {
            try
            {
                using var connection = new SqlConnection(LocalConnectionString);
                await connection.OpenAsync();
                return true;
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "Erro no teste de conexão");
                throw new Exception($"Erro ao testar conexão: {ex.Message}");
            }
        }

        private static DatabaseConfig GetDefaultConfig() =>
            new DatabaseConfig { Type = "local", ConnectionString = string.Empty };
    }

    public class DatabaseConfig
    {
        public string Type { get; set; } = "local";
        public string ConnectionString { get; set; } = string.Empty;

        // Network properties mantidos para compatibilidade com handlers existentes
        public string Server { get; set; } = string.Empty;
        public string? Port { get; set; } = null;
        public string Database { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public bool IntegratedSecurity { get; set; } = false;
    }
}
