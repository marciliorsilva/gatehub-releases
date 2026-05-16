using System.Data.SqlClient;

namespace comandasXml.Services
{
    public class DatabaseProvisionService
    {
        private const string LocalDbInstance = "(localdb)\\MSSQLLocalDB";
        private const string DatabaseName = "MHControladorasDB";

        public async Task<(bool success, string message)> ProvisionDatabaseAsync()
        {
            try
            {
                LoggerService.Info($"[DatabaseProvisionService] Iniciando provisionamento do banco '{DatabaseName}'");

                var (exists, _) = await CheckDatabaseExistsAsync();

                if (exists)
                {
                    LoggerService.Info($"[DatabaseProvisionService] Banco '{DatabaseName}' já existe, verificando estrutura");
                    var (tablesOk, tablesMsg) = await CreateTablesAsync();
                    if (!tablesOk) return (false, $"Erro ao verificar tabelas: {tablesMsg}");
                    await EnsureDefaultDataAsync();
                    return (true, $"Banco '{DatabaseName}' já configurado e estrutura verificada");
                }

                LoggerService.Info($"[DatabaseProvisionService] Criando banco '{DatabaseName}'");
                var (createOk, createMsg) = await CreateDatabaseAsync();
                if (!createOk) return (false, $"Erro ao criar banco: {createMsg}");

                await Task.Delay(500);

                var (createTablesOk, createTablesMsg) = await CreateTablesAsync();
                if (!createTablesOk) return (false, $"Erro ao criar tabelas: {createTablesMsg}");

                await EnsureDefaultDataAsync();

                LoggerService.Info($"[DatabaseProvisionService] Banco '{DatabaseName}' provisionado com sucesso");
                return (true, $"Banco '{DatabaseName}' provisionado com sucesso");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, $"[DatabaseProvisionService] Erro durante provisionamento do banco '{DatabaseName}'");
                return (false, $"Erro no provisionamento: {ex.Message}");
            }
        }

        private async Task<(bool exists, string message)> CheckDatabaseExistsAsync()
        {
            try
            {
                string cs = $"Server={LocalDbInstance};Integrated Security=true;TrustServerCertificate=true;Connection Timeout=10;";
                using var connection = new SqlConnection(cs);
                await connection.OpenAsync();
                using var command = new SqlCommand(
                    "SELECT database_id FROM sys.databases WHERE name = @DatabaseName", connection);
                command.Parameters.AddWithValue("@DatabaseName", DatabaseName);
                var result = await command.ExecuteScalarAsync();
                bool exists = result != null;
                return (exists, exists ? "Banco existe" : "Banco não existe");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[DatabaseProvisionService] Erro ao verificar existência do banco");
                return (false, $"Erro ao verificar banco: {ex.Message}");
            }
        }

        private async Task<(bool success, string message)> CreateDatabaseAsync()
        {
            try
            {
                string cs = $"Server={LocalDbInstance};Integrated Security=true;TrustServerCertificate=true;Connection Timeout=30;";
                using var connection = new SqlConnection(cs);
                await connection.OpenAsync();

                string sql = $@"
                    CREATE DATABASE [{DatabaseName}]
                    ON PRIMARY (
                        NAME = N'{DatabaseName}',
                        FILENAME = N'{GetDatabaseFilePath()}',
                        SIZE = 8MB, FILEGROWTH = 64MB
                    )
                    LOG ON (
                        NAME = N'{DatabaseName}_log',
                        FILENAME = N'{GetLogFilePath()}',
                        SIZE = 8MB, FILEGROWTH = 64MB
                    )";

                using var command = new SqlCommand(sql, connection);
                command.CommandTimeout = 60;
                await command.ExecuteNonQueryAsync();
                return (true, "Banco criado");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, $"[DatabaseProvisionService] Erro ao criar banco '{DatabaseName}'");
                return (false, ex.Message);
            }
        }

        private async Task<(bool success, string message)> CreateTablesAsync()
        {
            try
            {
                string cs = $"Server={LocalDbInstance};Database={DatabaseName};Integrated Security=true;TrustServerCertificate=true;Connection Timeout=30;";
                using var connection = new SqlConnection(cs);
                await connection.OpenAsync();

                // Config — chave/valor genérico (tipo, setup, versão)
                string createConfigSql = @"
                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Config')
                    BEGIN
                        CREATE TABLE Config (
                            Id        INT           PRIMARY KEY IDENTITY(1,1),
                            ConfigKey NVARCHAR(100) NOT NULL UNIQUE,
                            ConfigValue NVARCHAR(MAX) NULL,
                            Description NVARCHAR(500) NULL,
                            CreatedAt DATETIME2 DEFAULT GETDATE(),
                            UpdatedAt DATETIME2 DEFAULT GETDATE()
                        );
                        CREATE INDEX IX_Config_Key ON Config(ConfigKey);
                    END";

                // AppSettings — configurações de runtime (pasta XML, flags)
                string createAppSettingsSql = @"
                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AppSettings')
                    BEGIN
                        CREATE TABLE AppSettings (
                            Id        INT          PRIMARY KEY IDENTITY(1,1),
                            [Key]     VARCHAR(100) NOT NULL UNIQUE,
                            [Value]   VARCHAR(500) NOT NULL,
                            UpdatedAt DATETIME     DEFAULT GETDATE()
                        );
                        CREATE INDEX IX_AppSettings_Key ON AppSettings([Key]);
                    END";

                // controladora_acesso — tabela principal do produto
                string createControladoraSql = @"
                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'controladora_acesso')
                    BEGIN
                        CREATE TABLE controladora_acesso (
                            id                   NVARCHAR(50)  NOT NULL PRIMARY KEY,
                            descricao            NVARCHAR(200) NOT NULL,
                            ip                   NVARCHAR(50)  NOT NULL,
                            porta_udp            INT           NOT NULL DEFAULT 2000,
                            porta_tcp1           INT           NOT NULL DEFAULT 2000,
                            porta_tcp2           INT           NOT NULL DEFAULT 2001,
                            leitora              NVARCHAR(100) NOT NULL DEFAULT 'LEITOR_CARTAO',
                            tipo_acesso          NVARCHAR(50)  NOT NULL DEFAULT 'ENTRADA',
                            relay_acesso         NVARCHAR(100) NOT NULL DEFAULT '',
                            relay_retroacesso    NVARCHAR(100) NOT NULL DEFAULT '',
                            tempo_relay_segundos INT           NOT NULL DEFAULT 3,
                            ativo                BIT           NOT NULL DEFAULT 1,
                            criado_em            DATETIME2     NOT NULL DEFAULT GETDATE(),
                            atualizado_em        DATETIME2     NULL
                        );
                        CREATE INDEX IX_ControladoraAcesso_Ip    ON controladora_acesso(ip);
                        CREATE INDEX IX_ControladoraAcesso_Ativo ON controladora_acesso(ativo);
                    END";

                // xml_eventos_log — histórico de eventos XML sem depender de tabelas de comanda
                string createXmlLogSql = @"
                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'xml_eventos_log')
                    BEGIN
                        CREATE TABLE xml_eventos_log (
                            id               INT           NOT NULL IDENTITY PRIMARY KEY,
                            numero_comanda   NVARCHAR(20)  NOT NULL,
                            status_recebido  NVARCHAR(50)  NOT NULL,
                            controladora_id  NVARCHAR(50)  NULL,
                            relay_acionado   BIT           NOT NULL DEFAULT 0,
                            timestamp        DATETIME2     NOT NULL DEFAULT GETDATE(),
                            raw_xml          NVARCHAR(MAX) NULL
                        );
                        CREATE INDEX IX_XmlEventosLog_Timestamp       ON xml_eventos_log(timestamp DESC);
                        CREATE INDEX IX_XmlEventosLog_NumeroComanda    ON xml_eventos_log(numero_comanda);
                        CREATE INDEX IX_XmlEventosLog_ControladoraId   ON xml_eventos_log(controladora_id);
                    END";

                foreach (var sql in new[] { createConfigSql, createAppSettingsSql, createControladoraSql, createXmlLogSql })
                {
                    using var cmd = new SqlCommand(sql, connection);
                    await cmd.ExecuteNonQueryAsync();
                }

                LoggerService.Info("[DatabaseProvisionService] Tabelas verificadas/criadas: Config, AppSettings, controladora_acesso, xml_eventos_log");
                return (true, "Tabelas criadas");
            }
            catch (SqlException ex)
            {
                LoggerService.Error(ex, "[DatabaseProvisionService] Erro SQL ao criar tabelas");
                return (false, $"Erro SQL ao criar tabelas: {ex.Message}");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[DatabaseProvisionService] Erro ao criar tabelas");
                return (false, $"Erro ao criar tabelas: {ex.Message}");
            }
        }

        private async Task EnsureDefaultDataAsync()
        {
            try
            {
                string cs = $"Server={LocalDbInstance};Database={DatabaseName};Integrated Security=true;TrustServerCertificate=true;Connection Timeout=30;";
                using var connection = new SqlConnection(cs);
                await connection.OpenAsync();
                await EnsureDefaultSettingsAsync(connection);
                await EnsureDefaultConfigAsync(connection);
                LoggerService.Info("[DatabaseProvisionService] Dados padrão garantidos");
            }
            catch (Exception ex)
            {
                LoggerService.Warning($"[DatabaseProvisionService] Erro ao garantir dados padrão (não crítico): {ex.Message}");
            }
        }

        private async Task EnsureDefaultSettingsAsync(SqlConnection connection)
        {
            try
            {
                string sql = @"
                    IF NOT EXISTS (SELECT 1 FROM AppSettings WHERE [Key] = 'CAMINHO_PASTA_XML')
                        INSERT INTO AppSettings ([Key], [Value], UpdatedAt) VALUES ('CAMINHO_PASTA_XML', '', GETDATE());
                    IF NOT EXISTS (SELECT 1 FROM AppSettings WHERE [Key] = 'ENABLE_XML_FOLDER_MONITORING')
                        INSERT INTO AppSettings ([Key], [Value], UpdatedAt) VALUES ('ENABLE_XML_FOLDER_MONITORING', 'true', GETDATE());
                    IF NOT EXISTS (SELECT 1 FROM AppSettings WHERE [Key] = 'ENABLE_TERMINAL_XML_EXPORT')
                        INSERT INTO AppSettings ([Key], [Value], UpdatedAt) VALUES ('ENABLE_TERMINAL_XML_EXPORT', 'true', GETDATE());";
                using var cmd = new SqlCommand(sql, connection);
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                LoggerService.Warning($"[DatabaseProvisionService] Erro ao garantir AppSettings padrão: {ex.Message}");
            }
        }

        private async Task EnsureDefaultConfigAsync(SqlConnection connection)
        {
            try
            {
                string sql = @"
                    IF NOT EXISTS (SELECT 1 FROM Config WHERE ConfigKey = 'SystemVersion')
                        INSERT INTO Config (ConfigKey, ConfigValue, Description) VALUES ('SystemVersion', '1.0.0', 'Versão do sistema');
                    IF NOT EXISTS (SELECT 1 FROM Config WHERE ConfigKey = 'DatabaseType')
                        INSERT INTO Config (ConfigKey, ConfigValue, Description) VALUES ('DatabaseType', 'local', 'Tipo de banco de dados');
                    IF NOT EXISTS (SELECT 1 FROM Config WHERE ConfigKey = 'SetupCompleted')
                        INSERT INTO Config (ConfigKey, ConfigValue, Description) VALUES ('SetupCompleted', @SetupDate, 'Data de conclusão do setup');";
                using var cmd = new SqlCommand(sql, connection);
                cmd.Parameters.AddWithValue("@SetupDate", DateTime.UtcNow.ToString("o"));
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                LoggerService.Warning($"[DatabaseProvisionService] Erro ao garantir Config padrão: {ex.Message}");
            }
        }

        private async Task MigrarControladoraAcessoAsync(SqlConnection connection)
        {
            try
            {
                string sql = @"
                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'controladora_acesso')
                    BEGIN
                        CREATE TABLE controladora_acesso (
                            id                   NVARCHAR(50)  NOT NULL PRIMARY KEY,
                            descricao            NVARCHAR(200) NOT NULL,
                            ip                   NVARCHAR(50)  NOT NULL,
                            porta_udp            INT           NOT NULL DEFAULT 2000,
                            porta_tcp1           INT           NOT NULL DEFAULT 2000,
                            porta_tcp2           INT           NOT NULL DEFAULT 2001,
                            leitora              NVARCHAR(100) NOT NULL DEFAULT 'LEITOR_CARTAO',
                            tipo_acesso          NVARCHAR(50)  NOT NULL DEFAULT 'ENTRADA',
                            relay_acesso         NVARCHAR(100) NOT NULL DEFAULT '',
                            relay_retroacesso    NVARCHAR(100) NOT NULL DEFAULT '',
                            tempo_relay_segundos INT           NOT NULL DEFAULT 3,
                            ativo                BIT           NOT NULL DEFAULT 1,
                            criado_em            DATETIME2     NOT NULL DEFAULT GETDATE(),
                            atualizado_em        DATETIME2     NULL
                        );
                        CREATE INDEX IX_ControladoraAcesso_Ip    ON controladora_acesso(ip);
                        CREATE INDEX IX_ControladoraAcesso_Ativo ON controladora_acesso(ativo);
                    END

                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'xml_eventos_log')
                    BEGIN
                        CREATE TABLE xml_eventos_log (
                            id               INT           NOT NULL IDENTITY PRIMARY KEY,
                            numero_comanda   NVARCHAR(20)  NOT NULL,
                            status_recebido  NVARCHAR(50)  NOT NULL,
                            controladora_id  NVARCHAR(50)  NULL,
                            relay_acionado   BIT           NOT NULL DEFAULT 0,
                            timestamp        DATETIME2     NOT NULL DEFAULT GETDATE(),
                            raw_xml          NVARCHAR(MAX) NULL
                        );
                        CREATE INDEX IX_XmlEventosLog_Timestamp     ON xml_eventos_log(timestamp DESC);
                        CREATE INDEX IX_XmlEventosLog_NumeroComanda  ON xml_eventos_log(numero_comanda);
                        CREATE INDEX IX_XmlEventosLog_ControladoraId ON xml_eventos_log(controladora_id);
                    END";
                using var cmd = new SqlCommand(sql, connection);
                await cmd.ExecuteNonQueryAsync();
                LoggerService.Info("[DatabaseProvisionService] Migração controladora_acesso/xml_eventos_log: OK");
            }
            catch (Exception ex)
            {
                LoggerService.Warning($"[DatabaseProvisionService] Erro migração controladora_acesso (não crítico): {ex.Message}");
            }
        }

        public async Task RunStartupMigrationsAsync(string connectionString)
        {
            try
            {
                LoggerService.Info("[DatabaseProvisionService] Verificando migrações de startup");
                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();
                await MigrarControladoraAcessoAsync(connection);
                await EnsureDefaultSettingsAsync(connection);
            }
            catch (Exception ex)
            {
                LoggerService.Warning($"[DatabaseProvisionService] Erro em migrações de startup (não crítico): {ex.Message}");
            }
        }

        public async Task<(bool success, string message)> TestConnectionAsync()
        {
            try
            {
                string cs = $"Server={LocalDbInstance};Database={DatabaseName};Integrated Security=true;TrustServerCertificate=true;Connection Timeout=10;";
                using var connection = new SqlConnection(cs);
                await connection.OpenAsync();
                using var command = new SqlCommand("SELECT @@VERSION", connection);
                await command.ExecuteScalarAsync();
                return (true, "Conexão bem-sucedida");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[DatabaseProvisionService] Erro ao testar conexão com o banco");
                return (false, $"Erro: {ex.Message}");
            }
        }

        public async Task<DatabaseInfo?> GetDatabaseInfoAsync()
        {
            try
            {
                string cs = $"Server={LocalDbInstance};Database={DatabaseName};Integrated Security=true;TrustServerCertificate=true;Connection Timeout=10;";
                using var connection = new SqlConnection(cs);
                await connection.OpenAsync();

                var info = new DatabaseInfo
                {
                    DatabaseName = DatabaseName,
                    ServerInstance = LocalDbInstance
                };

                string sizeSql = @"
                    SELECT SUM(size * 8.0 / 1024) AS SizeMB
                    FROM sys.master_files
                    WHERE database_id = DB_ID(@DatabaseName)";
                using var sizeCommand = new SqlCommand(sizeSql, connection);
                sizeCommand.Parameters.AddWithValue("@DatabaseName", DatabaseName);
                var sizeMB = await sizeCommand.ExecuteScalarAsync();
                info.SizeMB = sizeMB != null && sizeMB != DBNull.Value ? Convert.ToDouble(sizeMB) : 0;

                using var controladoraCountCommand = new SqlCommand(
                    "SELECT COUNT(*) FROM controladora_acesso WHERE ativo = 1", connection);
                info.ControladoraCount = (int)await controladoraCountCommand.ExecuteScalarAsync();

                return info;
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[DatabaseProvisionService] Erro ao obter informações do banco");
                return null;
            }
        }

        private string GetDatabaseFilePath()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string dbPath = Path.Combine(localAppData, "Microsoft", "Microsoft SQL Server Local DB", "Instances", "MSSQLLocalDB");
            Directory.CreateDirectory(dbPath);
            return Path.Combine(dbPath, $"{DatabaseName}.mdf");
        }

        private string GetLogFilePath()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string dbPath = Path.Combine(localAppData, "Microsoft", "Microsoft SQL Server Local DB", "Instances", "MSSQLLocalDB");
            Directory.CreateDirectory(dbPath);
            return Path.Combine(dbPath, $"{DatabaseName}_log.ldf");
        }
    }

    public class DatabaseInfo
    {
        public string DatabaseName { get; set; } = string.Empty;
        public string ServerInstance { get; set; } = string.Empty;
        public double SizeMB { get; set; }
        public int ControladoraCount { get; set; }
    }
}
