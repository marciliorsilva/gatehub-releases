using System.Data.SqlClient;
using System.Diagnostics;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço para gerenciar configuração e criação de banco de dados
    /// </summary>
    public class DatabaseService
    {
        private const string LocalDbInstance = "(localdb)\\MSSQLLocalDB";
        private const string DatabaseName = "MHAcessoDB";
        private readonly LocalDbDetectionService _localDbDetectionService = new();

        /// <summary>
        /// Verifica se o LocalDB está instalado e acessível
        /// </summary>
        public async Task<(bool isInstalled, string message)> CheckLocalDbAsync()
        {
            LoggerService.Info("Verificando instalação do LocalDB");

            try
            {
                var executablePath = EnsureSqlLocalDbExecutableAvailable();
                if (string.IsNullOrWhiteSpace(executablePath))
                {
                    LoggerService.Warning("SqlLocalDB.exe não encontrado");
                    return (false, "SqlLocalDB.exe não encontrado");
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
                    LoggerService.Warning("SqlLocalDB.exe não encontrado");
                    return (false, "SqlLocalDB.exe não encontrado");
                }

                await process.WaitForExitAsync();
                string output = await process.StandardOutput.ReadToEndAsync();
                string error = await process.StandardError.ReadToEndAsync();

                if (process.ExitCode == 0 && output.Contains("MSSQLLocalDB"))
                {
                    LoggerService.Info("LocalDB está instalado e acessível");
                    return (true, "LocalDB instalado e acessível");
                }

                LoggerService.Warning("LocalDB não está configurado corretamente");
                return (false, "LocalDB não está configurado corretamente");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "Erro ao verificar LocalDB");
                return (false, $"Erro ao verificar LocalDB: {ex.Message}");
            }
        }

        /// <summary>
        /// Instala ou inicializa a instância do LocalDB
        /// </summary>
        public async Task<(bool success, string message)> InstallLocalDbAsync()
        {
            LoggerService.Info("Iniciando instalação/inicialização do LocalDB");

            try
            {
                var executablePath = EnsureSqlLocalDbExecutableAvailable(waitForInstaller: true);
                if (string.IsNullOrWhiteSpace(executablePath))
                {
                    LoggerService.Error("Não foi possível localizar SqlLocalDB.exe após aguardar a instalação");
                    return (false, "SqlLocalDB.exe não foi localizado após a instalação do LocalDB");
                }

                // Criar instância MSSQLLocalDB se não existir
                var createInfo = new ProcessStartInfo
                {
                    FileName = executablePath,
                    Arguments = "create MSSQLLocalDB -s",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var createProcess = Process.Start(createInfo);
                if (createProcess == null)
                {
                    LoggerService.Error("Não foi possível iniciar SqlLocalDB.exe");
                    return (false, "Não foi possível iniciar SqlLocalDB.exe");
                }

                await createProcess.WaitForExitAsync();
                string output = await createProcess.StandardOutput.ReadToEndAsync();
                string error = await createProcess.StandardError.ReadToEndAsync();

                // Verificar se já existe ou foi criado com sucesso
                if (createProcess.ExitCode == 0 || error.Contains("already exists"))
                {
                    // Tentar iniciar a instância
                    var startInfo = new ProcessStartInfo
                    {
                        FileName = executablePath,
                        Arguments = "start MSSQLLocalDB",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };

                    using var startProcess = Process.Start(startInfo);
                    if (startProcess != null)
                    {
                        await startProcess.WaitForExitAsync();

                        if (startProcess.ExitCode == 0)
                        {
                            LoggerService.Info("LocalDB inicializado com sucesso");
                            return (true, "LocalDB inicializado com sucesso");
                        }
                    }
                }

                LoggerService.Error($"Erro ao inicializar LocalDB: {error}");
                return (false, $"Erro ao inicializar LocalDB: {error}");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "Erro ao instalar LocalDB");
                return (false, $"Erro ao instalar LocalDB: {ex.Message}");
            }
        }

        private string? EnsureSqlLocalDbExecutableAvailable(bool waitForInstaller = false)
        {
            var executablePath = _localDbDetectionService.TryGetExecutablePath(forceRefresh: true);
            if (!string.IsNullOrWhiteSpace(executablePath))
            {
                return executablePath;
            }

            if (waitForInstaller)
            {
                LoggerService.Info("Aguardando SqlLocalDB.exe ficar disponível após a instalação");
                if (_localDbDetectionService.WaitForExecutableAvailability(TimeSpan.FromSeconds(20)))
                {
                    return _localDbDetectionService.TryGetExecutablePath(forceRefresh: true) ?? _localDbDetectionService.SqlLocalDbExecutable;
                }
            }

            return _localDbDetectionService.IsSqlLocalDbExecutableAvailable()
                ? _localDbDetectionService.SqlLocalDbExecutable
                : null;
        }

        /// <summary>
        /// Cria o banco de dados local
        /// </summary>
        public async Task<(bool success, string message)> CreateLocalDatabaseAsync()
        {
            LoggerService.Info($"Criando banco de dados local: {DatabaseName}");

            try
            {
                // Connection string para a instância master
                string connectionString = $"Server={LocalDbInstance};Integrated Security=true;TrustServerCertificate=true;";

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                LoggerService.LogDatabaseOperation("CONNECT", $"Conectado ao LocalDB: {LocalDbInstance}");

                // Verificar se o banco já existe
                string checkDbSql = $@"
                    SELECT database_id 
                    FROM sys.databases 
                    WHERE name = '{DatabaseName}'";

                using var checkCmd = new SqlCommand(checkDbSql, connection);
                var exists = await checkCmd.ExecuteScalarAsync();

                if (exists != null)
                {
                    LoggerService.Info($"Banco de dados '{DatabaseName}' já existe");
                    return (true, $"Banco de dados '{DatabaseName}' já existe");
                }

                // Criar banco de dados
                string createDbSql = $@"
                    CREATE DATABASE [{DatabaseName}]";

                LoggerService.LogDatabaseOperation("CREATE DATABASE", createDbSql);
                using var createCmd = new SqlCommand(createDbSql, connection);
                await createCmd.ExecuteNonQueryAsync();

                // Aguardar um pouco para o banco ser criado
                await Task.Delay(500);

                // Criar tabelas básicas
                await CreateTablesAsync();

                LoggerService.Info($"Banco de dados '{DatabaseName}' criado com sucesso");
                return (true, $"Banco de dados '{DatabaseName}' criado com sucesso");
            }
            catch (SqlException ex)
            {
                LoggerService.Error(ex, $"Erro SQL ao criar banco: {ex.Message}");
                return (false, $"Erro SQL ao criar banco: {ex.Message}");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "Erro ao criar banco de dados");
                return (false, $"Erro ao criar banco de dados: {ex.Message}");
            }
        }

        /// <summary>
        /// Testa conexão com banco SQL Server em rede
        /// </summary>
        public async Task<(bool success, string message, string? details)> TestNetworkConnectionAsync(
            string server,
            string? port,
            string database, 
            string user, 
            string password)
        {
            var config = new DatabaseConfig
            {
                Type = "network",
                Server = server,
                Port = port,
                Database = database,
                Username = user,
                Password = password,
                IntegratedSecurity = false
            };
            DatabaseConfigService.ValidateNetworkConfig(config);

            // Se porta informada, incluir não servidor
            string dataSource = string.IsNullOrEmpty(port) ? server : $"{server},{port}";

            LoggerService.Info($"Testando conexão SQL Server - Servidor: {dataSource}, Banco: {database}");

            Console.WriteLine("\n============================================");
            Console.WriteLine("  TESTE DE CONEXÃO SQL SERVER (REDE)");
            Console.WriteLine("============================================");
            Console.WriteLine($"  Servidor: {dataSource}");
            Console.WriteLine($"  Banco: {database}");
            Console.WriteLine($"  Usuário: {user}");
            Console.WriteLine("============================================\n");

            try
            {
                var builder = new SqlConnectionStringBuilder
                {
                    DataSource = dataSource,
                    InitialCatalog = "master",
                    UserID = user,
                    Password = password,
                    Encrypt = true,
                    TrustServerCertificate = true,
                    ConnectTimeout = 60
                };
                string connectionString = builder.ConnectionString;

                LoggerService.LogDatabaseOperation("CONNECT", $"Tentando conexão: Server={dataSource};Database=master;User Id={user};...");
                Console.WriteLine($"[SQL] Tentando conexão com: Server={dataSource};Database=master;User Id={user};...");

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                LoggerService.Info("Conexão SQL Server estabelecida com sucesso");
                Console.WriteLine("[SQL] ? Conexão estabelecida com sucesso!");

                // Testar permissões
                string testSql = "SELECT SUSER_NAME()";
                using var cmd = new SqlCommand(testSql, connection);
                var userName = await cmd.ExecuteScalarAsync();

                Console.WriteLine($"[SQL] ? Autenticado como: {userName}");
                Console.WriteLine("============================================\n");

                return (true, $"Conexão bem-sucedida como {userName}", null);
            }
            catch (SqlException ex)
            {
                LoggerService.Error(ex, $"Erro de conexão SQL Server - Erro #{ex.Number}");

                Console.WriteLine("\n[SQL] ? ERRO DE CONEXÃO SQL SERVER");
                Console.WriteLine($"[SQL]   Número do erro: {ex.Number}");
                Console.WriteLine($"[SQL]   Mensagem: {ex.Message}");
                Console.WriteLine($"[SQL]   Servidor: {server}");
                Console.WriteLine($"[SQL]   Estado: {ex.State}");
                Console.WriteLine($"[SQL]   Classe: {ex.Class}");
                Console.WriteLine($"[SQL]   Procedimento: {ex.Procedure}");
                Console.WriteLine($"[SQL]   Linha: {ex.LineNumber}");

                if (ex.InnerException != null)
                {
                    Console.WriteLine($"[SQL]   InnerException: {ex.InnerException.Message}");
                }

                Console.WriteLine("============================================\n");

                string details = ex.Number switch
                {
                    -1 => $"Servidor inacessível ou firewall bloqueando. Verifique se o SQL Server está rodando e acessível em '{server}'",
                    -2 => $"Timeout ao conectar. O servidor '{server}' está demorando para responder",
                    53 => $"Servidor não encontrado. Verifique se '{server}' está correto e acessível na rede",
                    18456 => $"Usuário '{user}' ou senha incorretos. Verifique as credenciais",
                    4060 => "Banco de dados não encontrado ou sem permissão de acesso",
                    233 => "Conexão fechada pelo servidor. Verifique se conexões remotas estão habilitadas",
                    10054 => "Conexão foi fechada forçadamente pelo host remoto",
                    10061 => $"Conexão recusada. Verifique se o SQL Server está aceitando conexões TCP/IP em '{server}'",
                    _ => $"Erro SQL #{ex.Number}: {ex.Message}"
                };

                return (false, "Falha na conexão", details);
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "Erro geral na conexão SQL Server");

                Console.WriteLine("\n[SQL] ? ERRO GERAL NA CONEXÃO");
                Console.WriteLine($"[SQL]   Tipo: {ex.GetType().Name}");
                Console.WriteLine($"[SQL]   Mensagem: {ex.Message}");
                Console.WriteLine($"[SQL]   StackTrace: {ex.StackTrace}");

                if (ex.InnerException != null)
                {
                    Console.WriteLine($"[SQL]   InnerException: {ex.InnerException.Message}");
                }

                Console.WriteLine("============================================\n");

                return (false, "Erro ao conectar", ex.Message);
            }
        }

        /// <summary>
        /// Cria banco de dados em SQL Server de rede
        /// </summary>
        public async Task<(bool success, string message)> CreateNetworkDatabaseAsync(
            string server,
            string? port,
            string database,
            string user,
            string password)
        {
            try
            {
                var config = new DatabaseConfig
                {
                    Type = "network",
                    Server = server,
                    Port = port,
                    Database = database,
                    Username = user,
                    Password = password,
                    IntegratedSecurity = false
                };
                DatabaseConfigService.ValidateNetworkConfig(config);

                // Se porta informada, incluir não servidor
                string dataSource = string.IsNullOrEmpty(port) ? server : $"{server},{port}";
                var builder = new SqlConnectionStringBuilder
                {
                    DataSource = dataSource,
                    InitialCatalog = "master",
                    UserID = user,
                    Password = password,
                    Encrypt = true,
                    TrustServerCertificate = true
                };
                string connectionString = builder.ConnectionString;

                LoggerService.Info($"Criando banco de dados em rede: {database} não servidor {dataSource}");

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Verificar se banco já existe
                string checkSql = @"
                    SELECT database_id 
                    FROM sys.databases 
                    WHERE name = @DatabaseName";

                using var checkCmd = new SqlCommand(checkSql, connection);
                checkCmd.Parameters.AddWithValue("@DatabaseName", database);
                var exists = await checkCmd.ExecuteScalarAsync();

                if (exists != null)
                {
                    LoggerService.Info($"Banco '{database}' já existe não servidor '{server}'");
                    // Mesmo que já exista, criar tabelas se não existirem
                    await CreateTablesAsync(server, port, database, user, password);
                    return (true, $"Banco '{database}' já existe não servidor '{server}'");
                }

                // Criar banco
                string createSql = $"CREATE DATABASE [{database}]";
                LoggerService.LogDatabaseOperation("CREATE DATABASE", createSql);
                using var createCmd = new SqlCommand(createSql, connection);
                await createCmd.ExecuteNonQueryAsync();

                await Task.Delay(500);

                // Criar tabelas
                await CreateTablesAsync(server, port, database, user, password);

                LoggerService.Info($"Banco '{database}' criado com sucesso não servidor '{server}'");
                return (true, $"Banco '{database}' criado com sucesso não servidor '{server}'");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, $"Erro ao criar banco em rede: {ex.Message}");
                return (false, $"Erro ao criar banco: {ex.Message}");
            }
        }

        /// <summary>
        /// Cria as tabelas básicas do sistema (LocalDB)
        /// </summary>
        private async Task CreateTablesAsync()
        {
            LoggerService.Info("Criando tabelas não LocalDB");
            string connectionString = $"Server={LocalDbInstance};Database={DatabaseName};Integrated Security=true;TrustServerCertificate=true;";
            await CreateTablesInternalAsync(connectionString);
        }

        /// <summary>
        /// Cria as tabelas básicas do sistema (Network)
        /// </summary>
        private async Task CreateTablesAsync(string server, string? port, string database, string user, string password)
        {
            LoggerService.Info($"Criando tabelas não banco de rede: {database}");
            // Se porta informada, incluir não servidor
            string dataSource = string.IsNullOrEmpty(port) ? server : $"{server},{port}";
            var builder = new SqlConnectionStringBuilder
            {
                DataSource = dataSource,
                InitialCatalog = database,
                UserID = user,
                Password = password,
                Encrypt = true,
                TrustServerCertificate = true
            };
            string connectionString = builder.ConnectionString;
            await CreateTablesInternalAsync(connectionString);
        }

        /// <summary>
        /// Cria as tabelas não banco especificado (estrutura completa igual ao setup local)
        /// </summary>
        private async Task CreateTablesInternalAsync(string connectionString)
        {
            LoggerService.Debug("Iniciando criação de tabelas internas");

            using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            // ================================================================
            // TABELA DE USUÁRIOS
            // ================================================================
            string createUsersTable = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
                BEGIN
                    CREATE TABLE Users (
                        Id INT PRIMARY KEY IDENTITY(1,1),
                        Username NVARCHAR(50) NOT NULL UNIQUE,
                        PasswordHash NVARCHAR(256) NOT NULL,
                        PasswordSalt NVARCHAR(128) NULL,
                        PasswordHashVersion INT NOT NULL DEFAULT 1,
                        FullName NVARCHAR(100),
                        Email NVARCHAR(100),
                        Role NVARCHAR(20) NOT NULL DEFAULT 'LIBERADOR',
                        IsActive BIT DEFAULT 1,
                        CreatedAt DATETIME2 DEFAULT GETDATE(),
                        UpdatedAt DATETIME2 DEFAULT GETDATE(),
                        LastLogin DATETIME2 NULL,
                        PasswordResetRequired BIT NOT NULL DEFAULT 0,
                        CONSTRAINT CK_Role_Valid CHECK (Role IN ('ADMIN_MASTER', 'ADMIN', 'OPERADOR_SAIDA', 'OPERADOR_ENTRADA', 'OPERADOR_GERAL', 'LIBERADOR', 'BLOQUEADOR'))
                    );

                    CREATE INDEX IX_Users_Username ON Users(Username);
                    CREATE INDEX IX_Users_Email ON Users(Email);
                    CREATE INDEX IX_Users_Role ON Users(Role);
                    
                    CREATE UNIQUE INDEX IX_AdminMaster_Unique 
                    ON Users (Role) 
                    WHERE Role = 'ADMIN_MASTER';
                END";

            // ================================================================
            // TABELA DE CONFIGURAÇÕES
            // ================================================================
            string createConfigTable = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Config')
                BEGIN
                    CREATE TABLE Config (
                        Id INT PRIMARY KEY IDENTITY(1,1),
                        ConfigKey NVARCHAR(100) NOT NULL UNIQUE,
                        ConfigValue NVARCHAR(MAX),
                        Description NVARCHAR(500),
                        CreatedAt DATETIME2 DEFAULT GETDATE(),
                        UpdatedAt DATETIME2 DEFAULT GETDATE()
                    );

                    CREATE INDEX IX_Config_Key ON Config(ConfigKey);
                END";

            // ================================================================
            // TABELA DE APP SETTINGS
            // ================================================================
            string createAppSettingsTable = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AppSettings')
                BEGIN
                    CREATE TABLE AppSettings (
                        Id INT PRIMARY KEY IDENTITY(1,1),
                        [Key] VARCHAR(100) NOT NULL UNIQUE,
                        [Value] VARCHAR(500) NOT NULL,
                        UpdatedAt DATETIME DEFAULT GETDATE()
                    );

                    CREATE INDEX IX_AppSettings_Key ON AppSettings([Key]);
                END";

            // ================================================================
            // TABELA DE COMANDAS (COMPLETA)
            // ================================================================
            string createComandaTable = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'comanda')
                BEGIN
                    CREATE TABLE comanda (
                        id INT PRIMARY KEY IDENTITY(1,1),
                        numero INT NOT NULL UNIQUE,
                        status_atual NVARCHAR(20) NOT NULL DEFAULT 'LIBERADA',
                        tipo_origem INT NOT NULL DEFAULT 1,
                        origem_id INT NULL,
                        ativo BIT NOT NULL DEFAULT 1,
                        criado_em DATETIME2 NOT NULL DEFAULT GETDATE(),
                        atualizado_em DATETIME2 NULL,
                        CONSTRAINT CK_Comanda_Status CHECK (status_atual IN ('LIBERADA', 'BLOQUEADA')),
                        CONSTRAINT CK_Comanda_TipoOrigem CHECK (tipo_origem IN (1, 2, 3))
                    );

                    CREATE INDEX IX_Comanda_Numero ON comanda(numero);
                    CREATE INDEX IX_Comanda_Status ON comanda(status_atual);
                    CREATE INDEX IX_Comanda_TipoOrigem ON comanda(tipo_origem);
                    CREATE INDEX IX_Comanda_Ativo ON comanda(ativo);
                END";

            // ================================================================
            // TABELA DE USO DE COMANDAS (COMPLETA)
            // ================================================================
            string createComandaUsoTable = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'comanda_uso')
                BEGIN
                    CREATE TABLE comanda_uso (
                        id INT PRIMARY KEY IDENTITY(1,1),
                        comanda_id INT NOT NULL,
                        tipo_origem INT NOT NULL DEFAULT 1,
                        origem_id INT NULL,
                        usuario_entrada_id INT NULL,
                        usuario_saida_id INT NULL,
                        data_entrada DATETIME2 NOT NULL DEFAULT GETDATE(),
                        data_saida DATETIME2 NULL,
                        valor_total DECIMAL(10,2) NULL DEFAULT 0,
                        status NVARCHAR(20) NOT NULL DEFAULT 'ATIVO',
                        observacoes NVARCHAR(500) NULL,
                        CONSTRAINT CK_ComandaUso_Status CHECK (status IN ('ATIVO', 'FINALIZADO', 'CANCELADO')),
                        CONSTRAINT CK_ComandaUso_TipoOrigem CHECK (tipo_origem IN (1, 2, 3)),
                        FOREIGN KEY (comanda_id) REFERENCES comanda(id) ON DELETE CASCADE,
                        FOREIGN KEY (usuario_entrada_id) REFERENCES Users(Id),
                        FOREIGN KEY (usuario_saida_id) REFERENCES Users(Id)
                    );

                    CREATE INDEX IX_ComandaUso_ComandaId ON comanda_uso(comanda_id);
                    CREATE INDEX IX_ComandaUso_DataEntrada ON comanda_uso(data_entrada);
                    CREATE INDEX IX_ComandaUso_TipoOrigem ON comanda_uso(tipo_origem);
                    CREATE INDEX IX_ComandaUso_OrigemId ON comanda_uso(origem_id);
                    CREATE INDEX IX_ComandaUso_Status ON comanda_uso(status);
                    CREATE UNIQUE INDEX UX_ComandaUso_AtivoUnico ON comanda_uso (comanda_id) WHERE data_saida IS NULL;
                END
                ELSE
                BEGIN
                    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'tipo_origem')
                        ALTER TABLE comanda_uso ADD tipo_origem INT NOT NULL DEFAULT 1;
                    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'origem_id')
                        ALTER TABLE comanda_uso ADD origem_id INT NULL;
                    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'usuario_entrada_id')
                        ALTER TABLE comanda_uso ADD usuario_entrada_id INT NULL;
                    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'usuario_saida_id')
                        ALTER TABLE comanda_uso ADD usuario_saida_id INT NULL;
                    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'status')
                        ALTER TABLE comanda_uso ADD status NVARCHAR(20) NOT NULL DEFAULT 'ATIVO';
                    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'observacoes')
                        ALTER TABLE comanda_uso ADD observacoes NVARCHAR(500) NULL;
                    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'valor_total')
                        ALTER TABLE comanda_uso ADD valor_total DECIMAL(10,2) NULL DEFAULT 0;

                    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'UX_ComandaUso_AtivoUnico' AND object_id = OBJECT_ID('comanda_uso'))
                        CREATE UNIQUE INDEX UX_ComandaUso_AtivoUnico ON comanda_uso (comanda_id) WHERE data_saida IS NULL;
                END";

            // ================================================================
            // TABELA DE EVENTOS DE COMANDAS
            // ================================================================
            string createComandaEventoTable = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'comanda_evento')
                BEGIN
                    CREATE TABLE comanda_evento (
                        id INT PRIMARY KEY IDENTITY(1,1),
                        comanda_id INT NOT NULL,
                        uso_id INT NULL,
                        acao NVARCHAR(20) NOT NULL,
                        usuario_id INT NOT NULL,
                        data_evento DATETIME2 NOT NULL DEFAULT GETDATE(),
                        CONSTRAINT CK_ComandaEvento_Acao CHECK (acao IN ('BLOQUEADA', 'LIBERADA')),
                        FOREIGN KEY (comanda_id) REFERENCES comanda(id) ON DELETE CASCADE,
                        FOREIGN KEY (uso_id) REFERENCES comanda_uso(id),
                        FOREIGN KEY (usuario_id) REFERENCES Users(Id)
                    );

                    CREATE INDEX IX_ComandaEvento_ComandaId ON comanda_evento(comanda_id);
                    CREATE INDEX IX_ComandaEvento_UsoId ON comanda_evento(uso_id);
                    CREATE INDEX IX_ComandaEvento_UsuarioId ON comanda_evento(usuario_id);
                    CREATE INDEX IX_ComandaEvento_DataEvento ON comanda_evento(data_evento);
                END";

            // ================================================================
            // TABELA DE CARTÕES FÍSICOS (ORIGEM TIPO 1)
            // ================================================================
            string createCartaoFisicoTable = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'cartao_fisico')
                BEGIN
                    CREATE TABLE cartao_fisico (
                        id INT PRIMARY KEY IDENTITY(1,1),
                        numero_cartao INT NOT NULL,
                        codigo_barras VARCHAR(20) NOT NULL,
                        descricao NVARCHAR(200) NULL,
                        disponivel BIT NOT NULL DEFAULT 1,
                        ativo BIT NOT NULL DEFAULT 1,
                        observacoes NVARCHAR(500) NULL,
                        comanda_id INT NOT NULL,
                        criado_em DATETIME2 NOT NULL DEFAULT GETDATE(),
                        atualizado_em DATETIME2 NULL,
                        CONSTRAINT UQ_CartaoFisico_Numero UNIQUE (numero_cartao),
                        CONSTRAINT UQ_CartaoFisico_CodigoBarras UNIQUE (codigo_barras),
                        CONSTRAINT FK_CartaoFisico_Comanda FOREIGN KEY (comanda_id) 
                            REFERENCES comanda(id) ON DELETE CASCADE
                    );

                    CREATE INDEX IX_CartaoFisico_Numero ON cartao_fisico(numero_cartao);
                    CREATE INDEX IX_CartaoFisico_CodigoBarras ON cartao_fisico(codigo_barras);
                    CREATE INDEX IX_CartaoFisico_ComandaId ON cartao_fisico(comanda_id);
                    CREATE INDEX IX_CartaoFisico_Disponivel ON cartao_fisico(disponivel);
                END";

            // ================================================================
            // TABELA DE MESAS (ORIGEM TIPO 2)
            // ================================================================
            string createMesaTable = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'mesa')
                BEGIN
                    CREATE TABLE mesa (
                        id INT PRIMARY KEY IDENTITY(1,1),
                        identificador NVARCHAR(20) NOT NULL,
                        numero_mesa INT NOT NULL,
                        setor NVARCHAR(50) NULL,
                        capacidade INT NOT NULL DEFAULT 4,
                        ativa BIT NOT NULL DEFAULT 1,
                        reservada BIT NOT NULL DEFAULT 0,
                        nome_reserva NVARCHAR(100) NULL,
                        data_reserva DATETIME2 NULL,
                        descricao NVARCHAR(200) NULL,
                        posicao_x INT NULL,
                        posicao_y INT NULL,
                        comanda_id INT NOT NULL,
                        criado_em DATETIME2 NOT NULL DEFAULT GETDATE(),
                        atualizado_em DATETIME2 NULL,
                        CONSTRAINT UQ_Mesa_Identificador UNIQUE (identificador),
                        CONSTRAINT FK_Mesa_Comanda FOREIGN KEY (comanda_id) 
                            REFERENCES comanda(id) ON DELETE CASCADE,
                        CONSTRAINT CK_Mesa_Capacidade CHECK (capacidade > 0 AND capacidade <= 50)
                    );

                    CREATE INDEX IX_Mesa_Identificador ON mesa(identificador);
                    CREATE INDEX IX_Mesa_NumeroMesa ON mesa(numero_mesa);
                    CREATE INDEX IX_Mesa_Setor ON mesa(setor);
                    CREATE INDEX IX_Mesa_ComandaId ON mesa(comanda_id);
                    CREATE INDEX IX_Mesa_Ativa ON mesa(ativa);
                    CREATE INDEX IX_Mesa_Reservada ON mesa(reservada);
                END";

            // ================================================================
            // TABELA DE QR CODES (ORIGEM TIPO 3)
            // ================================================================
            string createQrCodeTable = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'qr_code')
                BEGIN
                    CREATE TABLE qr_code (
                        id INT PRIMARY KEY IDENTITY(1,1),
                        codigo_unico VARCHAR(50) NOT NULL,
                        token_sessao VARCHAR(50) NULL,
                        tipo INT NOT NULL DEFAULT 2,
                        mesa_id INT NULL,
                        url_acesso NVARCHAR(500) NULL,
                        expira_em DATETIME2 NULL,
                        uúltimo_escaneamento DATETIME2 NULL,
                        total_escaneamentos INT NOT NULL DEFAULT 0,
                        ativo BIT NOT NULL DEFAULT 1,
                        uso_unico BIT NOT NULL DEFAULT 0,
                        descricao NVARCHAR(200) NULL,
                        comanda_id INT NOT NULL,
                        criado_em DATETIME2 NOT NULL DEFAULT GETDATE(),
                        CONSTRAINT UQ_QrCode_CodigoUnico UNIQUE (codigo_unico),
                        CONSTRAINT FK_QrCode_Comanda FOREIGN KEY (comanda_id) 
                            REFERENCES comanda(id) ON DELETE CASCADE,
                        CONSTRAINT FK_QrCode_Mesa FOREIGN KEY (mesa_id) 
                            REFERENCES mesa(id),
                        CONSTRAINT CK_QrCode_Tipo CHECK (tipo IN (1, 2))
                    );

                    CREATE INDEX IX_QrCode_CodigoUnico ON qr_code(codigo_unico);
                    CREATE INDEX IX_QrCode_ComandaId ON qr_code(comanda_id);
                    CREATE INDEX IX_QrCode_MesaId ON qr_code(mesa_id);
                    CREATE INDEX IX_QrCode_Ativo ON qr_code(ativo);
                    CREATE INDEX IX_QrCode_Tipo ON qr_code(tipo);
                END";

            // ================================================================
            // TABELA DE PERDAS E CANCELAMENTOS
            // ================================================================
            string createRegistroPerdaTable = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'registro_perda')
                BEGIN
                    CREATE TABLE registro_perda (
                        id INT IDENTITY(1,1) PRIMARY KEY,
                        tipo INT NOT NULL,
                        status INT NOT NULL DEFAULT 1,
                        motivo NVARCHAR(500) NOT NULL,
                        descricao NVARCHAR(1000) NULL,
                        valor DECIMAL(10,2) NOT NULL,
                        quantidade INT NOT NULL DEFAULT 1,
                        comanda_id INT NULL,
                        numero_comanda INT NULL,
                        produto_id INT NULL,
                        nome_produto NVARCHAR(200) NULL,
                        codigo_produto NVARCHAR(50) NULL,
                        usuario_registro_id INT NOT NULL,
                        nome_usuario_registro NVARCHAR(100) NULL,
                        criado_em DATETIME NOT NULL DEFAULT GETDATE(),
                        usuario_aprovacao_id INT NULL,
                        nome_usuario_aprovacao NVARCHAR(100) NULL,
                        processado_em DATETIME NULL,
                        justificativa_aprovacao NVARCHAR(500) NULL,
                        turno NVARCHAR(20) NULL,
                        referencia_externa NVARCHAR(100) NULL,
                        CONSTRAINT FK_RegistroPerda_Comanda FOREIGN KEY (comanda_id) 
                            REFERENCES comanda(id) ON DELETE SET NULL,
                        CONSTRAINT FK_RegistroPerda_UsuarioRegistro FOREIGN KEY (usuario_registro_id) 
                            REFERENCES Users(Id),
                        CONSTRAINT FK_RegistroPerda_UsuarioAprovacao FOREIGN KEY (usuario_aprovacao_id) 
                            REFERENCES Users(Id)
                    );

                    CREATE INDEX IX_RegistroPerda_Tipo ON registro_perda(tipo);
                    CREATE INDEX IX_RegistroPerda_Status ON registro_perda(status);
                    CREATE INDEX IX_RegistroPerda_CriadoEm ON registro_perda(criado_em DESC);
                    CREATE INDEX IX_RegistroPerda_UsuarioRegistro ON registro_perda(usuario_registro_id);
                    CREATE INDEX IX_RegistroPerda_Produto ON registro_perda(produto_id) WHERE produto_id IS NOT NULL;
                    CREATE INDEX IX_RegistroPerda_Comanda ON registro_perda(comanda_id) WHERE comanda_id IS NOT NULL;
                    CREATE INDEX IX_RegistroPerda_PeriodoTipo ON registro_perda(criado_em, tipo, status);
                END";

            // ================================================================
            // TABELA DE ITENS CONSUMIDOS DA COMANDA
            // ================================================================
            string createComandaItemTable = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'comanda_item')
                BEGIN
                    CREATE TABLE comanda_item (
                        id INT IDENTITY(1,1) PRIMARY KEY,
                        comanda_id INT NOT NULL,
                        comanda_uso_id INT NOT NULL,
                        produto_id INT NOT NULL,
                        codigo_produto NVARCHAR(50) NOT NULL,
                        nome_produto NVARCHAR(200) NOT NULL,
                        quantidade INT NOT NULL DEFAULT 1,
                        valor_unitario DECIMAL(10,2) NOT NULL,
                        valor_total AS (quantidade * valor_unitario) PERSISTED,
                        desconto_percentual DECIMAL(5,2) NULL DEFAULT 0,
                        desconto_valor DECIMAL(10,2) NULL DEFAULT 0,
                        valor_final AS ((quantidade * valor_unitario) - ISNULL(desconto_valor, 0)) PERSISTED,
                        observacao NVARCHAR(500) NULL,
                        operador_id INT NOT NULL,
                        nome_operador NVARCHAR(100) NULL,
                        criado_em DATETIME2 NOT NULL DEFAULT GETDATE(),
                        cancelado BIT NOT NULL DEFAULT 0,
                        cancelado_em DATETIME2 NULL,
                        cancelado_por_id INT NULL,
                        motivo_cancelamento NVARCHAR(500) NULL,
                        CONSTRAINT FK_ComandaItem_Comanda FOREIGN KEY (comanda_id)
                            REFERENCES comanda(id) ON DELETE CASCADE,
                        CONSTRAINT FK_ComandaItem_ComandaUso FOREIGN KEY (comanda_uso_id)
                            REFERENCES comanda_uso(id),
                        CONSTRAINT FK_ComandaItem_Operador FOREIGN KEY (operador_id)
                            REFERENCES Users(Id),
                        CONSTRAINT FK_ComandaItem_CanceladoPor FOREIGN KEY (cancelado_por_id)
                            REFERENCES Users(Id),
                        CONSTRAINT CK_ComandaItem_Quantidade CHECK (quantidade > 0),
                        CONSTRAINT CK_ComandaItem_ValorUnitario CHECK (valor_unitario >= 0)
                    );

                    CREATE INDEX IX_ComandaItem_ComandaId ON comanda_item(comanda_id);
                    CREATE INDEX IX_ComandaItem_ComandaUsoId ON comanda_item(comanda_uso_id);
                    CREATE INDEX IX_ComandaItem_ProdutoId ON comanda_item(produto_id);
                    CREATE INDEX IX_ComandaItem_CriadoEm ON comanda_item(criado_em DESC);
                    CREATE INDEX IX_ComandaItem_OperadorId ON comanda_item(operador_id);
                    CREATE INDEX IX_ComandaItem_Cancelado ON comanda_item(cancelado);
                    CREATE INDEX IX_ComandaItem_ComandaNaoCancelado ON comanda_item(comanda_id, cancelado) WHERE cancelado = 0;
                END";

            // ================================================================
            // TABELA DE CATEGORIAS DE ITENS
            // ================================================================
            string createCategoriaItemTable = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'categoria_item')
                BEGIN
                    CREATE TABLE categoria_item (
                        id INT IDENTITY(1,1) PRIMARY KEY,
                        nome NVARCHAR(100) NOT NULL,
                        descricao NVARCHAR(500) NULL,
                        icone NVARCHAR(50) NULL,
                        cor NVARCHAR(20) NULL,
                        ordem INT NOT NULL DEFAULT 0,
                        ativo BIT NOT NULL DEFAULT 1,
                        criado_em DATETIME2 NOT NULL DEFAULT GETDATE(),
                        atualizado_em DATETIME2 NULL,
                        CONSTRAINT UQ_CategoriaItem_Nome UNIQUE (nome)
                    );

                    CREATE INDEX IX_CategoriaItem_Nome ON categoria_item(nome);
                    CREATE INDEX IX_CategoriaItem_Ordem ON categoria_item(ordem);
                    CREATE INDEX IX_CategoriaItem_Ativo ON categoria_item(ativo);
                END";

            // ================================================================
            // TABELA DE ITENS/PRODUTOS DO CARDAPIO
            // ================================================================
            string createItemTable = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'item')
                BEGIN
                    CREATE TABLE item (
                        id INT IDENTITY(1,1) PRIMARY KEY,
                        codigo NVARCHAR(50) NOT NULL,
                        nome NVARCHAR(200) NOT NULL,
                        descricao NVARCHAR(500) NULL,
                        categoria_id INT NULL,
                        preco DECIMAL(10,2) NOT NULL,
                        preco_promocional DECIMAL(10,2) NULL,
                        unidade NVARCHAR(10) NOT NULL DEFAULT 'UN',
                        estoque INT NULL,
                        estoque_minimo INT NULL,
                        codigo_barras NVARCHAR(50) NULL,
                        imagem_url NVARCHAR(500) NULL,
                        ordem INT NOT NULL DEFAULT 0,
                        ativo BIT NOT NULL DEFAULT 1,
                        disponivel BIT NOT NULL DEFAULT 1,
                        criado_em DATETIME2 NOT NULL DEFAULT GETDATE(),
                        atualizado_em DATETIME2 NULL,
                        CONSTRAINT UQ_Item_Codigo UNIQUE (codigo),
                        CONSTRAINT FK_Item_Categoria FOREIGN KEY (categoria_id) 
                            REFERENCES categoria_item(id) ON DELETE SET NULL,
                        CONSTRAINT CK_Item_Preco CHECK (preco >= 0)
                    );

                    CREATE INDEX IX_Item_Codigo ON item(codigo);
                    CREATE INDEX IX_Item_Nome ON item(nome);
                    CREATE INDEX IX_Item_CategoriaId ON item(categoria_id);
                    CREATE INDEX IX_Item_Ordem ON item(ordem);
                    CREATE INDEX IX_Item_Ativo ON item(ativo);
                    CREATE INDEX IX_Item_Disponivel ON item(disponivel);
                    CREATE INDEX IX_Item_CodigoBarras ON item(codigo_barras);
                END";

            try
            {
                // Criar tabela Users
                using (var cmd = new SqlCommand(createUsersTable, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[Database] ? Tabela Users verificada/criada");
                }

                // Criar tabela Config
                using (var cmd = new SqlCommand(createConfigTable, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[Database] ? Tabela Config verificada/criada");
                }

                // Criar tabela AppSettings
                using (var cmd = new SqlCommand(createAppSettingsTable, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[Database] ? Tabela AppSettings verificada/criada");
                }

                // Criar tabela comanda
                using (var cmd = new SqlCommand(createComandaTable, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[Database] ? Tabela comanda verificada/criada");
                }

                // Criar tabela comanda_uso
                using (var cmd = new SqlCommand(createComandaUsoTable, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[Database] ? Tabela comanda_uso verificada/criada");
                }

                // Criar tabela comanda_evento
                using (var cmd = new SqlCommand(createComandaEventoTable, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[Database] ? Tabela comanda_evento verificada/criada");
                }

                // Criar tabela cartao_fisico
                using (var cmd = new SqlCommand(createCartaoFisicoTable, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[Database] ? Tabela cartao_fisico verificada/criada");
                }

                // Criar tabela mesa
                using (var cmd = new SqlCommand(createMesaTable, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[Database] ? Tabela mesa verificada/criada");
                }

                // Criar tabela qr_code
                using (var cmd = new SqlCommand(createQrCodeTable, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[Database] ? Tabela qr_code verificada/criada");
                }

                // Criar tabela registro_perda
                using (var cmd = new SqlCommand(createRegistroPerdaTable, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[Database] ? Tabela registro_perda verificada/criada");
                }

                // Criar tabela comanda_item
                using (var cmd = new SqlCommand(createComandaItemTable, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[Database] ? Tabela comanda_item verificada/criada");
                }

                // Criar tabela categoria_item
                using (var cmd = new SqlCommand(createCategoriaItemTable, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[Database] ? Tabela categoria_item verificada/criada");
                }

                // Criar tabela item
                using (var cmd = new SqlCommand(createItemTable, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[Database] ? Tabela item verificada/criada");
                }

                // Criar tabela controladora_acesso
                string createControladoraAcessoSql = @"
                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'controladora_acesso')
                    BEGIN
                        CREATE TABLE controladora_acesso (
                            id NVARCHAR(50) NOT NULL PRIMARY KEY,
                            descricao NVARCHAR(200) NOT NULL,
                            ip NVARCHAR(50) NOT NULL,
                            porta_udp INT NOT NULL DEFAULT 2000,
                            porta_tcp1 INT NOT NULL DEFAULT 2000,
                            porta_tcp2 INT NOT NULL DEFAULT 2001,
                            leitora NVARCHAR(100) NOT NULL DEFAULT 'LEITOR_CARTAO',
                            tipo_acesso NVARCHAR(50) NOT NULL DEFAULT 'ENTRADA',
                            relay_acesso NVARCHAR(100) NOT NULL DEFAULT '',
                            relay_retroacesso NVARCHAR(100) NOT NULL DEFAULT '',
                            tempo_relay_segundos INT NOT NULL DEFAULT 3,
                            ativo BIT NOT NULL DEFAULT 1,
                            criado_em DATETIME2 NOT NULL DEFAULT GETDATE(),
                            atualizado_em DATETIME2 NULL
                        );
                        CREATE INDEX IX_ControladoraAcesso_Ip ON controladora_acesso(ip);
                        CREATE INDEX IX_ControladoraAcesso_Ativo ON controladora_acesso(ativo);
                    END";
                using (var cmd = new SqlCommand(createControladoraAcessoSql, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[Database] ✓ Tabela controladora_acesso verificada/criada");
                }

                // Migração: adiciona PasswordResetRequired se a tabela Users já existia sem ela
                string migratePasswordResetSql = @"
                    IF EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
                       AND NOT EXISTS (
                           SELECT * FROM sys.columns
                           WHERE object_id = OBJECT_ID('Users') AND name = 'PasswordResetRequired'
                       )
                    BEGIN
                        ALTER TABLE Users ADD PasswordResetRequired BIT NOT NULL DEFAULT 0;
                        PRINT 'Coluna PasswordResetRequired adicionada à tabela Users';
                    END";
                using (var cmd = new SqlCommand(migratePasswordResetSql, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                    Console.WriteLine("[Database] ✓ Migração PasswordResetRequired verificada");
                }

                // Inserir usuário ADMIN_MASTER padrão (se não existir)
                string checkMasterSql = "SELECT COUNT(*) FROM Users WHERE Username = 'master'";
                using (var checkCmd = new SqlCommand(checkMasterSql, connection))
                {
                    var count = (int)await checkCmd.ExecuteScalarAsync();
                    if (count == 0)
                    {
                        string dbSalt = PasswordHashingService.GenerateSalt();
                        string passwordHash = PasswordHashingService.ComputePbkdf2("admin123", dbSalt);

                        string insertMasterSql = @"
                            INSERT INTO Users (Username, PasswordHash, PasswordSalt, PasswordHashVersion, FullName, Email, Role, IsActive)
                            VALUES (@Username, @PasswordHash, @PasswordSalt, @PasswordHashVersion, @FullName, @Email, @Role, 1)";

                        using var insertCmd = new SqlCommand(insertMasterSql, connection);
                        insertCmd.Parameters.AddWithValue("@Username", "master");
                        insertCmd.Parameters.AddWithValue("@PasswordHash", passwordHash);
                        insertCmd.Parameters.AddWithValue("@PasswordSalt", dbSalt);
                        insertCmd.Parameters.AddWithValue("@PasswordHashVersion", (int)PasswordHashVersion.Pbkdf2Sha256);
                        insertCmd.Parameters.AddWithValue("@FullName", "Administrador Master");
                        insertCmd.Parameters.AddWithValue("@Email", "master@mhacesso.com");
                        insertCmd.Parameters.AddWithValue("@Role", "ADMIN_MASTER");
                        await insertCmd.ExecuteNonQueryAsync();
                        Console.WriteLine("[Database] ? Usuário ADMIN_MASTER criado: master / admin123");
                    }
                    else
                    {
                        Console.WriteLine("[Database] ? Usuário ADMIN_MASTER já existe");
                    }
                }

                // Inserir configurações iniciais (se não existirem)
                string checkConfigSql = "SELECT COUNT(*) FROM Config WHERE ConfigKey = 'SystemVersion'";
                using (var checkCmd = new SqlCommand(checkConfigSql, connection))
                {
                    var count = (int)await checkCmd.ExecuteScalarAsync();
                    if (count == 0)
                    {
                        string insertConfigSql = @"
                            INSERT INTO Config (ConfigKey, ConfigValue, Description)
                            VALUES 
                                ('SystemVersion', '2.6.0', 'Versão do sistema'),
                                ('DatabaseType', 'network', 'Tipo de banco de dados'),
                                ('SetupCompleted', @SetupDate, 'Data de conclusão do setup')";

                        using var insertCmd = new SqlCommand(insertConfigSql, connection);
                        insertCmd.Parameters.AddWithValue("@SetupDate", DateTime.UtcNow.ToString("o"));
                        await insertCmd.ExecuteNonQueryAsync();
                        Console.WriteLine("[Database] ? Configurações iniciais inseridas");
                    }
                    else
                    {
                        Console.WriteLine("[Database] ? Configurações já existem");
                    }
                }

                // Inserir setting inicial para pasta XML (se não existir)
                string checkXmlPathSql = "SELECT COUNT(*) FROM AppSettings WHERE [Key] = 'CAMINHO_PASTA_XML'";
                using (var checkCmd = new SqlCommand(checkXmlPathSql, connection))
                {
                    var count = (int)await checkCmd.ExecuteScalarAsync();
                    if (count == 0)
                    {
                        string insertXmlPathSql = @"
                            INSERT INTO AppSettings ([Key], [Value], UpdatedAt)
                            VALUES ('CAMINHO_PASTA_XML', '', GETDATE())";

                        using var insertCmd = new SqlCommand(insertXmlPathSql, connection);
                        await insertCmd.ExecuteNonQueryAsync();
                        Console.WriteLine("[Database] ? Setting CAMINHO_PASTA_XML inicializado");
                    }
                }

                Console.WriteLine("[Database] ? Todas as tabelas verificadas/criadas com sucesso");
            }
            catch (SqlException ex)
            {
                Console.WriteLine($"[Database] ? Erro ao criar tabelas: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Computa hash da senha usando SHA256
        /// </summary>
        private string ComputePasswordHash(string password)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            byte[] bytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }
    }
}
