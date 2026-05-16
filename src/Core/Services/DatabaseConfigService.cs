using System.Data.SqlClient;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço para gerenciar configuração do banco de dados
    /// </summary>
    public class DatabaseConfigService
    {
        private readonly string _appSettingsPath;
        private readonly string _configDirectory;

        public DatabaseConfigService()
        {
            // Usar %LOCALAPPDATA%\MHAcesso\ para configurações (pasta com permissão de escrita)
            _configDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MHAcesso"
            );

            // Criar pasta se não existir
            if (!Directory.Exists(_configDirectory))
            {
                Directory.CreateDirectory(_configDirectory);
                LoggerService.Info($"Pasta de configuração criada: {_configDirectory}");
            }

            _appSettingsPath = Path.Combine(_configDirectory, "appsettings.json");
            LoggerService.Debug($"DatabaseConfigService inicializado - Path: {_appSettingsPath}");
        }

        /// <summary>
        /// Obtém o caminho do arquivo de configuração
        /// </summary>
        public string ConfigFilePath => _appSettingsPath;

        /// <summary>
        /// Obtém a configuração atual do banco de dados
        /// </summary>
        public DatabaseConfig GetDatabaseConfig()
        {
            try
            {
                if (!File.Exists(_appSettingsPath))
                {
                    LoggerService.Warning("appsettings.json não encontrado, usando configuração padrão");
                    return GetDefaultConfig();
                }

                string json = File.ReadAllText(_appSettingsPath);
                using var document = JsonDocument.Parse(json);

                if (document.RootElement.TryGetProperty("Database", out var dbElement))
                {
                    var config = new DatabaseConfig
                    {
                        Type = dbElement.TryGetProperty("Type", out var typeElem) 
                            ? typeElem.GetString() ?? "local" 
                            : "local",
                        ConnectionString = dbElement.TryGetProperty("ConnectionString", out var connElem)
                            ? connElem.GetString() ?? string.Empty
                            : string.Empty
                    };

                    // Se for network, extrair detalhes
                    if (config.Type == "network" && !string.IsNullOrEmpty(config.ConnectionString))
                    {
                        ExtractNetworkConfigFromConnectionString(config);
                    }

                    LoggerService.Info($"Configuração de banco carregada: Type={config.Type}");
                    Console.WriteLine($"[DatabaseConfigService] Configuração carregada: Type={config.Type}");
                    return config;
                }

                return GetDefaultConfig();
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "Erro ao carregar configuração de banco");
                Console.WriteLine($"[DatabaseConfigService] Erro ao carregar configuração: {ex.Message}");
                return GetDefaultConfig();
            }
        }

        /// <summary>
        /// Retorna o modo de banco atualmente configurado para decisoes de bootstrap.
        /// </summary>
        public string GetDatabaseMode()
        {
            try
            {
                if (!File.Exists(_appSettingsPath))
                {
                    LoggerService.Info("[DatabaseConfigService] Modo de banco: NAO_CONFIGURADO (arquivo ausente)");
                    return "NAO_CONFIGURADO";
                }

                string json = File.ReadAllText(_appSettingsPath);
                using var document = JsonDocument.Parse(json);

                if (!document.RootElement.TryGetProperty("Database", out var dbElement))
                {
                    LoggerService.Info("[DatabaseConfigService] Modo de banco: NAO_CONFIGURADO (secao Database ausente)");
                    return "NAO_CONFIGURADO";
                }

                var setupCompleted = dbElement.TryGetProperty("SetupCompleted", out var setupElem) && setupElem.GetBoolean();
                var type = dbElement.TryGetProperty("Type", out var typeElem)
                    ? typeElem.GetString()
                    : null;
                var connectionString = dbElement.TryGetProperty("ConnectionString", out var connElem)
                    ? connElem.GetString()
                    : null;

                if (!setupCompleted || string.IsNullOrWhiteSpace(type) || string.IsNullOrWhiteSpace(connectionString))
                {
                    LoggerService.Info("[DatabaseConfigService] Modo de banco: NAO_CONFIGURADO (setup/config incompleto)");
                    return "NAO_CONFIGURADO";
                }

                if (string.Equals(type, "network", StringComparison.OrdinalIgnoreCase))
                {
                    LoggerService.Info("[DatabaseConfigService] Modo de banco: REDE");
                    return "REDE";
                }

                if (string.Equals(type, "local", StringComparison.OrdinalIgnoreCase))
                {
                    LoggerService.Info("[DatabaseConfigService] Modo de banco: LOCAL");
                    return "LOCAL";
                }

                LoggerService.Warning($"[DatabaseConfigService] Tipo de banco desconhecido: {type}. Tratando como NAO_CONFIGURADO.");
                return "NAO_CONFIGURADO";
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[DatabaseConfigService] Erro ao detectar modo de banco.");
                return "NAO_CONFIGURADO";
            }
        }

        /// <summary>
        /// Salva a configuração do banco de dados e invalida o cache do DatabaseConnectionManager.
        /// </summary>
        public void SaveDatabaseConfig(DatabaseConfig config, bool setupCompleted = false)
        {
            LoggerService.Info($"Salvando configuração de banco: Type={config.Type}, SetupCompleted={setupCompleted}");

            try
            {
                // Ler arquivo atual
                string json = File.Exists(_appSettingsPath)
                    ? File.ReadAllText(_appSettingsPath)
                    : "{}";

                using var document = JsonDocument.Parse(json);
                using var stream = new MemoryStream();
                using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });

                writer.WriteStartObject();

                // Copiar propriedades existentes (exceto Database)
                foreach (var property in document.RootElement.EnumerateObject())
                {
                    if (property.Name != "Database")
                    {
                        property.WriteTo(writer);
                    }
                }

                // Escrever configuração do banco
                writer.WritePropertyName("Database");
                writer.WriteStartObject();

                writer.WriteString("Type", config.Type);

                // Gerar connection string baseado não tipo
                string connectionString = config.Type == "local"
                    ? GetLocalConnectionString()
                    : BuildNetworkConnectionString(config);

                writer.WriteString("ConnectionString", connectionString);

                // Salvar flag de setup completo
                writer.WriteBoolean("SetupCompleted", setupCompleted);

                writer.WriteEndObject();
                writer.WriteEndObject();
                writer.Flush();

                // Salvar arquivo
                string newJson = System.Text.Encoding.UTF8.GetString(stream.ToArray());
                File.WriteAllText(_appSettingsPath, newJson);

                // Invalidar cache centralizado — próxima operação vai ler a nova config
                DatabaseConnectionManager.Instance.Invalidate();

                LoggerService.Info($"Configuração de banco salva com sucesso");
                Console.WriteLine($"[DatabaseConfigService] Configuração salva: Type={config.Type}, SetupCompleted={setupCompleted}");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "Erro ao salvar configuração de banco");
                Console.WriteLine($"[DatabaseConfigService] Erro ao salvar configuração: {ex.Message}");
                throw new Exception($"Erro ao salvar configuração: {ex.Message}");
            }
        }

        /// <summary>
        /// Verifica se o setup foi concluído (verificando appsettings.json)
        /// </summary>
        public bool IsSetupCompleted()
        {
            try
            {
                if (!File.Exists(_appSettingsPath))
                {
                    LoggerService.Debug("appsettings.json não encontrado - SetupCompleted=false");
                    Console.WriteLine("[DatabaseConfigService] appsettings.json não encontrado - SetupCompleted=false");
                    return false;
                }

                string json = File.ReadAllText(_appSettingsPath);
                using var document = JsonDocument.Parse(json);

                if (document.RootElement.TryGetProperty("Database", out var dbElement))
                {
                    if (dbElement.TryGetProperty("SetupCompleted", out var setupElem))
                    {
                        bool result = setupElem.GetBoolean();
                        LoggerService.Debug($"SetupCompleted={result}");
                        Console.WriteLine($"[DatabaseConfigService] SetupCompleted={result}");
                        return result;
                    }
                }

                LoggerService.Debug("SetupCompleted não encontrado - retornando false");
                Console.WriteLine("[DatabaseConfigService] SetupCompleted não encontrado - retornando false");
                return false;
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "Erro ao verificar SetupCompleted");
                Console.WriteLine($"[DatabaseConfigService] Erro ao verificar SetupCompleted: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Testa a conexão com o banco de dados
        /// </summary>
        public async Task<bool> TestConnectionAsync(DatabaseConfig config)
        {
            try
            {
                string connectionString = config.Type == "local"
                    ? GetLocalConnectionString()
                    : BuildNetworkConnectionString(config);

                LoggerService.LogDatabaseOperation("TEST_CONNECTION", MaskConnectionString(connectionString));
                Console.WriteLine($"[DatabaseConfigService] Testando conexão: {MaskConnectionString(connectionString)}");

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                LoggerService.Info("Teste de conexão bem-sucedido");
                Console.WriteLine("[DatabaseConfigService] ? Conexão bem-sucedida");
                return true;
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "Erro não teste de conexão");
                Console.WriteLine($"[DatabaseConfigService] ? Erro na conexão: {ex.Message}");
                throw new Exception($"Erro ao testar conexão: {ex.Message}");
            }
        }

        /// <summary>
        /// Configuração padrão quando nenhum arquivo existe ainda (não configurado).
        /// ConnectionString vazia — não presume LocalDB para evitar erros em máquinas sem LocalDB.
        /// </summary>
        private static DatabaseConfig GetDefaultConfig()
        {
            return new DatabaseConfig
            {
                Type = "local",
                ConnectionString = string.Empty  // vazio = não configurado
            };
        }

        /// <summary>
        /// Obtém connection string do LocalDB
        /// </summary>
        private string GetLocalConnectionString()
        {
            return "Server=(localdb)\\MSSQLLocalDB;Database=MHAcessoDB;Integrated Security=true;TrustServerCertificate=true;";
        }

        /// <summary>
        /// Constrói connection string para banco de rede
        /// </summary>
        private string BuildNetworkConnectionString(DatabaseConfig config)
        {
            ValidateNetworkConfig(config);

            // Se porta informada, incluir não DataSource
            string dataSource = string.IsNullOrEmpty(config.Port) 
                ? config.Server 
                : $"{config.Server},{config.Port}";

            var builder = new SqlConnectionStringBuilder
            {
                DataSource = dataSource,
                InitialCatalog = config.Database,
                IntegratedSecurity = config.IntegratedSecurity
            };

            if (!config.IntegratedSecurity)
            {
                builder.UserID = config.Username;
                builder.Password = config.Password;
            }

            // Configurações adicionais
            builder.ConnectTimeout = 15;
            builder.Encrypt = true;
            builder.TrustServerCertificate = true; // Permite certificados autoassinados

            return builder.ConnectionString;
        }

        public static void ValidateNetworkConfig(DatabaseConfig config)
        {
            if (string.IsNullOrWhiteSpace(config.Server) || string.IsNullOrWhiteSpace(config.Database))
            {
                throw new Exception("Servidor e banco de dados são obrigatórios");
            }

            if (config.Server.Contains('\r') || config.Server.Contains('\n'))
            {
                throw new Exception("Servidor do banco contém caracteres inválidos");
            }

            if (!Regex.IsMatch(config.Database.Trim(), "^[A-Za-z0-9_]{1,128}$"))
            {
                throw new Exception("Nome do banco deve conter apenas letras, números e underscore");
            }

            if (!string.IsNullOrWhiteSpace(config.Port))
            {
                if (!int.TryParse(config.Port, out var port) || port < 1 || port > 65535)
                {
                    throw new Exception("Porta do SQL Server deve estar entre 1 e 65535");
                }
            }

            if (!config.IntegratedSecurity)
            {
                if (string.IsNullOrWhiteSpace(config.Username) || string.IsNullOrEmpty(config.Password))
                {
                    throw new Exception("Usuário e senha são obrigatórios quando não usar autenticação integrada");
                }
            }
        }

        /// <summary>
        /// Extrai detalhes da connection string para config de rede
        /// </summary>
        private void ExtractNetworkConfigFromConnectionString(DatabaseConfig config)
        {
            try
            {
                var builder = new SqlConnectionStringBuilder(config.ConnectionString);
                config.Server = builder.DataSource;
                config.Database = builder.InitialCatalog;
                config.IntegratedSecurity = builder.IntegratedSecurity;
                
                if (!builder.IntegratedSecurity)
                {
                    config.Username = builder.UserID;
                    // Senha não é retornada por segurança
                }
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "Erro ao extrair config de connection string");
                Console.WriteLine($"[DatabaseConfigService] Erro ao extrair config: {ex.Message}");
            }
        }

        /// <summary>
        /// Mascara a connection string para log (oculta senha)
        /// </summary>
        private string MaskConnectionString(string connectionString)
        {
            try
            {
                var builder = new SqlConnectionStringBuilder(connectionString);
                if (!string.IsNullOrEmpty(builder.Password))
                {
                    builder.Password = "********";
                }
                return builder.ConnectionString;
            }
            catch
            {
                return connectionString;
            }
        }
    }

    /// <summary>
    /// Model de configuração do banco de dados
    /// </summary>
    public class DatabaseConfig
    {
        public string Type { get; set; } = "local"; // "local" ou "network"
        public string ConnectionString { get; set; } = string.Empty;

        // Propriedades para banco de rede
        public string Server { get; set; } = string.Empty;
        public string? Port { get; set; } = null; // Porta opcional (padrão: 1433)
        public string Database { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public bool IntegratedSecurity { get; set; } = false;
    }
}
