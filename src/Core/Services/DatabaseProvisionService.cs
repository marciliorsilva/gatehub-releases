using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço para provisionamento e criação de banco de dados local
    /// </summary>
    public class DatabaseProvisionService
    {
        private const string LocalDbInstance = "(localdb)\\MSSQLLocalDB";
        private const string DatabaseName = "MHAcessoDB";
        private const string DefaultAdminUsername = "admin";
        private const string DefaultAdminPassword = "admin";

        /// <summary>
        /// Provisiona o banco de dados completo (criar banco, tabelas e dados iniciais)
        /// </summary>
        /// <returns>Tupla com sucesso e mensagem</returns>
        public async Task<(bool success, string message)> ProvisionDatabaseAsync()
        {
            try
            {
                LoggerService.Info($"[DatabaseProvisionService] Iniciando provisionamento do banco de dados '{DatabaseName}'");
                // Etapa 1: Verificar se banco já existe
                var (exists, checkMessage) = await CheckDatabaseExistsAsync();

                if (exists)
                {
                    Console.WriteLine($"Banco '{DatabaseName}' já existe");
                    LoggerService.Info($"[DatabaseProvisionService] Banco '{DatabaseName}' já existe, garantindo estrutura atualizada");

                    // Mesmo que o banco exista, rodar CreateTablesAsync é seguro:
                    // todas as tabelas usam IF NOT EXISTS e o bloco ELSE trata migrações.
                    var (tablesOk, tablesMsg) = await CreateTablesAsync();
                    if (!tablesOk)
                    {
                        return (false, $"Erro ao garantir tabelas: {tablesMsg}");
                    }

                    // Garantir que o usuário master existe (idempotente)
                    var (seedOk, seedMsg) = await EnsureMasterUserExistsAsync();
                    if (!seedOk)
                    {
                        return (false, $"Erro ao garantir usuário master: {seedMsg}");
                    }

                    return (true, $"Banco de dados '{DatabaseName}' já configurado e estrutura verificada");
                }

                // Etapa 2: Criar banco de dados
                Console.WriteLine($"Criando banco de dados '{DatabaseName}'...");
                var (createDbSuccess, createDbMessage) = await CreateDatabaseAsync();

                if (!createDbSuccess)
                {
                    return (false, $"Erro ao criar banco: {createDbMessage}");
                }

                Console.WriteLine("? Banco de dados criado");
                LoggerService.Info($"[DatabaseProvisionService] Banco de dados '{DatabaseName}' criado com sucesso");

                // Aguardar um pouco para o banco ser totalmente criado
                await Task.Delay(500);

                // Etapa 3: Criar tabelas
                Console.WriteLine("Criando tabelas...");
                var (createTablesSuccess, createTablesMessage) = await CreateTablesAsync();

                if (!createTablesSuccess)
                {
                    return (false, $"Erro ao criar tabelas: {createTablesMessage}");
                }

                Console.WriteLine("? Tabelas criadas");
                LoggerService.Info("[DatabaseProvisionService] Tabelas criadas com sucesso");

                // Etapa 4: Inserir dados iniciais
                Console.WriteLine("Inserindo dados iniciais...");
                var (seedSuccess, seedMessage) = await SeedInitialDataAsync();

                if (!seedSuccess)
                {
                    return (false, $"Erro ao inserir dados iniciais: {seedMessage}");
                }

                Console.WriteLine("? Dados iniciais inseridos");
                LoggerService.Info("[DatabaseProvisionService] Dados iniciais inseridos com sucesso");

                return (true, $"Banco de dados '{DatabaseName}' provisionado com sucesso");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? Erro durante provisionamento: {ex.Message}");
                LoggerService.Error(ex, $"[DatabaseProvisionService] Erro durante provisionamento do banco '{DatabaseName}'");
                return (false, $"Erro não provisionamento: {ex.Message}");
            }
        }

        /// <summary>
        /// Verifica se o banco de dados existe
        /// </summary>
        private async Task<(bool exists, string message)> CheckDatabaseExistsAsync()
        {
            try
            {
                // Conectar à instância master
                string connectionString = $"Server={LocalDbInstance};Integrated Security=true;TrustServerCertificate=true;Connection Timeout=10;";

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string checkSql = $@"
                    SELECT database_id 
                    FROM sys.databases 
                    WHERE name = @DatabaseName";

                using var command = new SqlCommand(checkSql, connection);
                command.Parameters.AddWithValue("@DatabaseName", DatabaseName);

                var result = await command.ExecuteScalarAsync();

                bool exists = result != null;
                return (exists, exists ? "Banco existe" : "Banco não existe");
            }
            catch (SqlException ex)
            {
                LoggerService.Error(ex, "[DatabaseProvisionService] Erro SQL ao verificar existência do banco");
                return (false, $"Erro SQL ao verificar banco: {ex.Message}");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[DatabaseProvisionService] Erro ao verificar existência do banco");
                return (false, $"Erro ao verificar banco: {ex.Message}");
            }
        }

        /// <summary>
        /// Cria o banco de dados
        /// </summary>
        private async Task<(bool success, string message)> CreateDatabaseAsync()
        {
            try
            {
                string connectionString = $"Server={LocalDbInstance};Integrated Security=true;TrustServerCertificate=true;Connection Timeout=30;";

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string createSql = $@"
                    CREATE DATABASE [{DatabaseName}]
                    ON PRIMARY (
                        NAME = N'{DatabaseName}',
                        FILENAME = N'{GetDatabaseFilePath()}',
                        SIZE = 8MB,
                        FILEGROWTH = 64MB
                    )
                    LOG ON (
                        NAME = N'{DatabaseName}_log',
                        FILENAME = N'{GetLogFilePath()}',
                        SIZE = 8MB,
                        FILEGROWTH = 64MB
                    )";

                using var command = new SqlCommand(createSql, connection);
                command.CommandTimeout = 60; // 1 minuto

                await command.ExecuteNonQueryAsync();

                return (true, "Banco criado");
            }
            catch (SqlException ex)
            {
                LoggerService.Error(ex, $"[DatabaseProvisionService] Erro SQL ao criar banco '{DatabaseName}'");
                return (false, $"Erro SQL: {ex.Message}");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, $"[DatabaseProvisionService] Erro ao criar banco '{DatabaseName}'");
                return (false, ex.Message);
            }
        }

        /// <summary>
        /// Cria as tabelas do sistema
        /// </summary>
        private async Task<(bool success, string message)> CreateTablesAsync()
        {
            try
            {
                string connectionString = $"Server={LocalDbInstance};Database={DatabaseName};Integrated Security=true;TrustServerCertificate=true;Connection Timeout=30;";

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Criar tabela Users
                string createUsersSql = @"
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
                            Role NVARCHAR(20) NOT NULL DEFAULT 'OPERADOR_SAIDA',
                            IsActive BIT DEFAULT 1,
                            CreatedAt DATETIME2 DEFAULT GETDATE(),
                            UpdatedAt DATETIME2 DEFAULT GETDATE(),
                            LastLogin DATETIME2 NULL,
                            PasswordResetRequired BIT NOT NULL DEFAULT 0,
                            CONSTRAINT CK_Role_Valid CHECK (Role IN ('ADMIN_MASTER', 'ADMIN', 'OPERADOR_SAIDA', 'OPERADOR_ENTRADA', 'OPERADOR_GERAL'))
                        );

                        -- Índices
                        CREATE INDEX IX_Users_Username ON Users(Username);
                        CREATE INDEX IX_Users_Email ON Users(Email);
                        CREATE INDEX IX_Users_Role ON Users(Role);

                        -- Constraint UNIQUE para garantir apenas um ADMIN_MASTER
                        CREATE UNIQUE INDEX IX_AdminMaster_Unique 
                        ON Users (Role) 
                        WHERE Role = 'ADMIN_MASTER';
                    END
                ";

                // Criar tabela Config
                string createConfigSql = @"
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
                    END
                ";

                // Criar tabela AppSettings
                string createAppSettingsSql = @"
                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AppSettings')
                    BEGIN
                        CREATE TABLE AppSettings (
                            Id INT PRIMARY KEY IDENTITY(1,1),
                            [Key] VARCHAR(100) NOT NULL UNIQUE,
                            [Value] VARCHAR(500) NOT NULL,
                            UpdatedAt DATETIME DEFAULT GETDATE()
                        );

                        CREATE INDEX IX_AppSettings_Key ON AppSettings([Key]);
                    END
                ";

                // Tabela de comandas (cadastro de comandas)
                string createComandaSql = @"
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
                    END
                    ELSE
                    BEGIN
                        -- Adicionar novas colunas se não existirem (migração)
                        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                                      WHERE TABLE_NAME = 'comanda' AND COLUMN_NAME = 'tipo_origem')
                        BEGIN
                            ALTER TABLE comanda ADD tipo_origem INT NOT NULL DEFAULT 1;
                            ALTER TABLE comanda ADD CONSTRAINT CK_Comanda_TipoOrigem CHECK (tipo_origem IN (1, 2, 3));
                        END

                        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                                      WHERE TABLE_NAME = 'comanda' AND COLUMN_NAME = 'origem_id')
                        BEGIN
                            ALTER TABLE comanda ADD origem_id INT NULL;
                        END

                        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                                      WHERE TABLE_NAME = 'comanda' AND COLUMN_NAME = 'ativo')
                        BEGIN
                            ALTER TABLE comanda ADD ativo BIT NOT NULL DEFAULT 1;
                        END

                        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                                      WHERE TABLE_NAME = 'comanda' AND COLUMN_NAME = 'criado_em')
                        BEGIN
                            ALTER TABLE comanda ADD criado_em DATETIME2 NOT NULL DEFAULT GETDATE();
                        END

                        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                                      WHERE TABLE_NAME = 'comanda' AND COLUMN_NAME = 'atualizado_em')
                        BEGIN
                            ALTER TABLE comanda ADD atualizado_em DATETIME2 NULL;
                        END
                    END
                ";

                // Tabela de uso de comandas (registro de entrada/saída)
                string createComandaUsoSql = @"
                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'comanda_uso')
                    BEGIN
                        CREATE TABLE comanda_uso (
                            id INT PRIMARY KEY IDENTITY(1,1),
                            comanda_id INT NOT NULL,
                            tipo_origem INT NOT NULL DEFAULT 1,
                            origem_id INT NULL,
                            usuario_entrada_id INT NOT NULL,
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
                    END
                    ELSE
                    BEGIN
                        -- Adicionar coluna valor_total se não existir
                        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                                      WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'valor_total')
                        BEGIN
                            ALTER TABLE comanda_uso ADD valor_total DECIMAL(10,2) NULL DEFAULT 0;
                        END
                        
                        -- Adicionar colunas de origem se não existirem
                        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                                      WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'tipo_origem')
                        BEGIN
                            ALTER TABLE comanda_uso ADD tipo_origem INT NOT NULL DEFAULT 1;
                        END
                        
                        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                                      WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'origem_id')
                        BEGIN
                            ALTER TABLE comanda_uso ADD origem_id INT NULL;
                        END
                        
                        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                                      WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'usuario_entrada_id')
                        BEGIN
                            ALTER TABLE comanda_uso ADD usuario_entrada_id INT NULL;
                        END
                        
                        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                                      WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'usuario_saida_id')
                        BEGIN
                            ALTER TABLE comanda_uso ADD usuario_saida_id INT NULL;
                        END
                        
                        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                                      WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'status')
                        BEGIN
                            ALTER TABLE comanda_uso ADD status NVARCHAR(20) NOT NULL DEFAULT 'ATIVO';
                        END
                        
                        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                                      WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'observacoes')
                        BEGIN
                            ALTER TABLE comanda_uso ADD observacoes NVARCHAR(500) NULL;
                        END
                    END
                ";

                // Tabela de eventos de comandas (histórico de bloqueios/liberações)
                string createComandaEventoSql = @"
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
                    END
                ";

                // ================================================================
                // TABELAS DE ORIGENS DE COMANDA (Cartão Físico, Mesa, QR Code)
                // ================================================================

                // Tabela de Cartões Físicos (origem tipo 1)
                string createCartaoFisicoSql = @"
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
                    END
                    ELSE
                    BEGIN
                        -- Migração: Adicionar coluna ativo se não existir
                        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                                      WHERE TABLE_NAME = 'cartao_fisico' AND COLUMN_NAME = 'ativo')
                        BEGIN
                            ALTER TABLE cartao_fisico ADD ativo BIT NOT NULL DEFAULT 1;
                        END
                        
                        -- Migração: Tornar comanda_id opcional
                        IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                                  WHERE TABLE_NAME = 'cartao_fisico' AND COLUMN_NAME = 'comanda_id' AND IS_NULLABLE = 'NO')
                        BEGIN
                            -- Remover FK primeiro
                            IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS 
                                      WHERE CONSTRAINT_NAME = 'FK_CartaoFisico_Comanda')
                            BEGIN
                                ALTER TABLE cartao_fisico DROP CONSTRAINT FK_CartaoFisico_Comanda;
                            END
                            -- Permitir NULL
                            ALTER TABLE cartao_fisico ALTER COLUMN comanda_id INT NULL;
                        END
                    END
                ";

                // Tabela de Mesas (origem tipo 2)
                string createMesaSql = @"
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
                    END
                    ELSE
                    BEGIN
                        -- Migração: Tornar comanda_id opcional em mesa
                        IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                                  WHERE TABLE_NAME = 'mesa' AND COLUMN_NAME = 'comanda_id' AND IS_NULLABLE = 'NO')
                        BEGIN
                            -- Remover FK primeiro
                            IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS 
                                      WHERE CONSTRAINT_NAME = 'FK_Mesa_Comanda')
                            BEGIN
                                ALTER TABLE mesa DROP CONSTRAINT FK_Mesa_Comanda;
                            END
                            -- Permitir NULL
                            ALTER TABLE mesa ALTER COLUMN comanda_id INT NULL;
                        END
                    END
                ";

                // Tabela de QR Codes (origem tipo 3)
                string createQrCodeSql = @"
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
                    END
                    ELSE
                    BEGIN
                        -- Migração: Tornar comanda_id opcional em qr_code
                        IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
                                  WHERE TABLE_NAME = 'qr_code' AND COLUMN_NAME = 'comanda_id' AND IS_NULLABLE = 'NO')
                        BEGIN
                            -- Remover FK primeiro
                            IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS 
                                      WHERE CONSTRAINT_NAME = 'FK_QrCode_Comanda')
                            BEGIN
                                ALTER TABLE qr_code DROP CONSTRAINT FK_QrCode_Comanda;
                            END
                            -- Permitir NULL
                            ALTER TABLE qr_code ALTER COLUMN comanda_id INT NULL;
                        END
                    END
                ";

                // ================================================================
                // TABELA DE PERDAS E CANCELAMENTOS
                // ================================================================
                string createRegistroPerdaSql = @"
                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'registro_perda')
                    BEGIN
                        CREATE TABLE registro_perda (
                            id INT IDENTITY(1,1) PRIMARY KEY,
                            
                            -- Tipo e status
                            tipo INT NOT NULL,
                            status INT NOT NULL DEFAULT 1,
                            
                            -- Motivo obrigatório
                            motivo NVARCHAR(500) NOT NULL,
                            descricao NVARCHAR(1000) NULL,
                            
                            -- Valores
                            valor DECIMAL(10,2) NOT NULL,
                            quantidade INT NOT NULL DEFAULT 1,
                            
                            -- Referências
                            comanda_id INT NULL,
                            numero_comanda INT NULL,
                            produto_id INT NULL,
                            nome_produto NVARCHAR(200) NULL,
                            codigo_produto NVARCHAR(50) NULL,
                            
                            -- Auditoria - Registro
                            usuario_registro_id INT NOT NULL,
                            nome_usuario_registro NVARCHAR(100) NULL,
                            criado_em DATETIME NOT NULL DEFAULT GETDATE(),
                            
                            -- Auditoria - Aprovação
                            usuario_aprovacao_id INT NULL,
                            nome_usuario_aprovacao NVARCHAR(100) NULL,
                            processado_em DATETIME NULL,
                            justificativa_aprovacao NVARCHAR(500) NULL,
                            
                            -- Contexto
                            turno NVARCHAR(20) NULL,
                            referencia_externa NVARCHAR(100) NULL,
                            
                            CONSTRAINT FK_RegistroPerda_Comanda FOREIGN KEY (comanda_id) 
                                REFERENCES comanda(id) ON DELETE SET NULL,
                            CONSTRAINT FK_RegistroPerda_UsuarioRegistro FOREIGN KEY (usuario_registro_id) 
                                REFERENCES Users(Id),
                            CONSTRAINT FK_RegistroPerda_UsuarioAprovacao FOREIGN KEY (usuario_aprovacao_id) 
                                REFERENCES Users(Id)
                        );

                        -- Índices para performance
                        CREATE INDEX IX_RegistroPerda_Tipo ON registro_perda(tipo);
                        CREATE INDEX IX_RegistroPerda_Status ON registro_perda(status);
                        CREATE INDEX IX_RegistroPerda_CriadoEm ON registro_perda(criado_em DESC);
                        CREATE INDEX IX_RegistroPerda_UsuarioRegistro ON registro_perda(usuario_registro_id);
                        CREATE INDEX IX_RegistroPerda_Produto ON registro_perda(produto_id) WHERE produto_id IS NOT NULL;
                        CREATE INDEX IX_RegistroPerda_Comanda ON registro_perda(comanda_id) WHERE comanda_id IS NOT NULL;
                        CREATE INDEX IX_RegistroPerda_PeriodoTipo ON registro_perda(criado_em, tipo, status);
                    END
                ";

                // ================================================================
                // TABELA DE ITENS CONSUMIDOS DA COMANDA
                // ================================================================
                string createComandaItemSql = @"
                    IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'comanda_item')
                    BEGIN
                        CREATE TABLE comanda_item (
                            id INT IDENTITY(1,1) PRIMARY KEY,

                            -- Referências obrigatórias
                            comanda_id INT NOT NULL,
                            comanda_uso_id INT NOT NULL,
                            produto_id INT NOT NULL,

                            -- Dados do produto (snapshot não momento do lançamento)
                            codigo_produto NVARCHAR(50) NOT NULL,
                            nome_produto NVARCHAR(200) NOT NULL,

                            -- Valores
                            quantidade INT NOT NULL DEFAULT 1,
                            valor_unitario DECIMAL(10,2) NOT NULL,
                            valor_total AS (quantidade * valor_unitario) PERSISTED,

                            -- Desconto (opcional)
                            desconto_percentual DECIMAL(5,2) NULL DEFAULT 0,
                            desconto_valor DECIMAL(10,2) NULL DEFAULT 0,
                            valor_final AS ((quantidade * valor_unitario) - ISNULL(desconto_valor, 0)) PERSISTED,

                            -- Observações
                            observacao NVARCHAR(500) NULL,

                            -- Auditoria
                            operador_id INT NOT NULL,
                            nome_operador NVARCHAR(100) NULL,
                            criado_em DATETIME2 NOT NULL DEFAULT GETDATE(),

                            -- Cancelamento
                            cancelado BIT NOT NULL DEFAULT 0,
                            cancelado_em DATETIME2 NULL,
                            cancelado_por_id INT NULL,
                            motivo_cancelamento NVARCHAR(500) NULL,

                            -- Constraints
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

                        -- Índices para performance
                        CREATE INDEX IX_ComandaItem_ComandaId ON comanda_item(comanda_id);
                        CREATE INDEX IX_ComandaItem_ComandaUsoId ON comanda_item(comanda_uso_id);
                        CREATE INDEX IX_ComandaItem_ProdutoId ON comanda_item(produto_id);
                        CREATE INDEX IX_ComandaItem_CriadoEm ON comanda_item(criado_em DESC);
                        CREATE INDEX IX_ComandaItem_OperadorId ON comanda_item(operador_id);
                        CREATE INDEX IX_ComandaItem_Cancelado ON comanda_item(cancelado);
                        CREATE INDEX IX_ComandaItem_ComandaNaoCancelado ON comanda_item(comanda_id, cancelado) WHERE cancelado = 0;
                    END
                ";

                // ================================================================
                // TABELA DE CATEGORIAS DE ITENS
                // ================================================================
                string createCategoriaItemSql = @"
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
                    END
                ";

                // ================================================================
                // TABELA DE ITENS/PRODUTOS DO CARDAPIO
                // ================================================================
                string createItemSql = @"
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
                    END
                ";

                // Executar criação de tabelas na ordem correta
                using (var command = new SqlCommand(createUsersSql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                    Console.WriteLine("[DatabaseProvisionService] ? Tabela Users verificada/criada");
                }

                // Migração: Atualizar roles antigas para novas nomenclaturas
                await MigrarRolesUsuariosAsync(connection);

                using (var command = new SqlCommand(createConfigSql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                    Console.WriteLine("[DatabaseProvisionService] ? Tabela Config verificada/criada");
                }

                using (var command = new SqlCommand(createAppSettingsSql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                    Console.WriteLine("[DatabaseProvisionService] ? Tabela AppSettings verificada/criada");
                }

                using (var command = new SqlCommand(createComandaSql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                    Console.WriteLine("[DatabaseProvisionService] ? Tabela comanda verificada/criada");
                }

                using (var command = new SqlCommand(createComandaUsoSql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                    Console.WriteLine("[DatabaseProvisionService] ? Tabela comanda_uso verificada/criada");
                }

                using (var command = new SqlCommand(createComandaEventoSql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                    Console.WriteLine("[DatabaseProvisionService] ✓ Tabela comanda_evento verificada/criada");
                }

                // Criar tabelas de origens de comanda
                using (var command = new SqlCommand(createCartaoFisicoSql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                    Console.WriteLine("[DatabaseProvisionService] ✓ Tabela cartao_fisico verificada/criada");
                }

                using (var command = new SqlCommand(createMesaSql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                    Console.WriteLine("[DatabaseProvisionService] ✓ Tabela mesa verificada/criada");
                }

                using (var command = new SqlCommand(createQrCodeSql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                    Console.WriteLine("[DatabaseProvisionService] ✓ Tabela qr_code verificada/criada");
                }

                // Criar tabela de perdas e cancelamentos
                using (var command = new SqlCommand(createRegistroPerdaSql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                    Console.WriteLine("[DatabaseProvisionService] ✓ Tabela registro_perda verificada/criada");
                }

                // Criar tabela de itens consumidos
                using (var command = new SqlCommand(createComandaItemSql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                    Console.WriteLine("[DatabaseProvisionService] ✓ Tabela comanda_item verificada/criada");
                }

                // Criar tabela de categorias de itens (antes da tabela item por causa da FK)
                using (var command = new SqlCommand(createCategoriaItemSql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                    Console.WriteLine("[DatabaseProvisionService] ✓ Tabela categoria_item verificada/criada");
                }

                // Criar tabela de itens/produtos
                using (var command = new SqlCommand(createItemSql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                    Console.WriteLine("[DatabaseProvisionService] ✓ Tabela item verificada/criada");
                }

                // Criar tabela de controladoras de acesso (módulo AccessControl)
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
                    END
                ";
                using (var command = new SqlCommand(createControladoraAcessoSql, connection))
                {
                    await command.ExecuteNonQueryAsync();
                    Console.WriteLine("[DatabaseProvisionService] ✓ Tabela controladora_acesso verificada/criada");
                }

                // Migrar comandas existentes para cartao_fisico (se houver)
                await MigrarComandasParaCartaoFisicoAsync(connection);

                return (true, "Tabelas criadas");
            }
            catch (SqlException ex)
            {
                Console.WriteLine($"[DatabaseProvisionService] ? Erro SQL ao criar tabelas: {ex.Message}");
                LoggerService.Error(ex, "[DatabaseProvisionService] Erro SQL ao criar tabelas do banco");
                return (false, $"Erro SQL ao criar tabelas: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DatabaseProvisionService] ? Erro ao criar tabelas: {ex.Message}");
                LoggerService.Error(ex, "[DatabaseProvisionService] Erro ao criar tabelas do banco");
                return (false, $"Erro ao criar tabelas: {ex.Message}");
            }
        }

        /// <summary>
        /// Insere dados iniciais não banco
        /// </summary>
        private async Task<(bool success, string message)> SeedInitialDataAsync()
        {
            try
            {
                string connectionString = $"Server={LocalDbInstance};Database={DatabaseName};Integrated Security=true;TrustServerCertificate=true;Connection Timeout=30;";

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Hash forte (PBKDF2 v2) da senha "admin123"
                string masterSalt = PasswordHashingService.GenerateSalt();
                string passwordHash = PasswordHashingService.ComputePbkdf2("admin123", masterSalt);

                // Inserir usuário master (ADMIN_MASTER) apenas se não existir
                string insertMasterSql = @"
                    IF NOT EXISTS (SELECT 1 FROM Users WHERE Username = @Username)
                    BEGIN
                        INSERT INTO Users (Username, PasswordHash, PasswordSalt, PasswordHashVersion, FullName, Email, Role, IsActive)
                        VALUES (@Username, @PasswordHash, @PasswordSalt, @PasswordHashVersion, @FullName, @Email, @Role, 1)
                    END";

                using var command = new SqlCommand(insertMasterSql, connection);
                command.Parameters.AddWithValue("@Username", "master");
                command.Parameters.AddWithValue("@PasswordHash", passwordHash);
                command.Parameters.AddWithValue("@PasswordSalt", masterSalt);
                command.Parameters.AddWithValue("@PasswordHashVersion", (int)PasswordHashVersion.Pbkdf2Sha256);
                command.Parameters.AddWithValue("@FullName", "Administrador Master");
                command.Parameters.AddWithValue("@Email", "master@mhacesso.com");
                command.Parameters.AddWithValue("@Role", "ADMIN_MASTER");

                await command.ExecuteNonQueryAsync();

                Console.WriteLine("? Usuário master (ADMIN_MASTER) garantido");

                // Inserir configurações padrão apenas se não existirem
                string insertConfigSql = @"
                    IF NOT EXISTS (SELECT 1 FROM Config WHERE ConfigKey = @Key1)
                        INSERT INTO Config (ConfigKey, ConfigValue, Description) VALUES (@Key1, @Value1, @Desc1);
                    IF NOT EXISTS (SELECT 1 FROM Config WHERE ConfigKey = @Key2)
                        INSERT INTO Config (ConfigKey, ConfigValue, Description) VALUES (@Key2, @Value2, @Desc2);
                    IF NOT EXISTS (SELECT 1 FROM Config WHERE ConfigKey = @Key3)
                        INSERT INTO Config (ConfigKey, ConfigValue, Description) VALUES (@Key3, @Value3, @Desc3);";

                using var configCommand = new SqlCommand(insertConfigSql, connection);
                configCommand.Parameters.AddWithValue("@Key1", "SystemVersion");
                configCommand.Parameters.AddWithValue("@Value1", "1.0.0");
                configCommand.Parameters.AddWithValue("@Desc1", "Versão do sistema");

                configCommand.Parameters.AddWithValue("@Key2", "DatabaseType");
                configCommand.Parameters.AddWithValue("@Value2", "local");
                configCommand.Parameters.AddWithValue("@Desc2", "Tipo de banco de dados");

                configCommand.Parameters.AddWithValue("@Key3", "SetupCompleted");
                configCommand.Parameters.AddWithValue("@Value3", DateTime.UtcNow.ToString("o"));
                configCommand.Parameters.AddWithValue("@Desc3", "Data de conclusão do setup");

                await configCommand.ExecuteNonQueryAsync();

                Console.WriteLine("? Configurações padrão garantidas");

                // Inserir setting inicial para pasta XML (se não existir)
                string insertXmlPathSql = @"
                    IF NOT EXISTS (SELECT 1 FROM AppSettings WHERE [Key] = 'CAMINHO_PASTA_XML')
                    BEGIN
                        INSERT INTO AppSettings ([Key], [Value], UpdatedAt)
                        VALUES ('CAMINHO_PASTA_XML', '', GETDATE())
                    END";

                using var xmlPathCommand = new SqlCommand(insertXmlPathSql, connection);
                await xmlPathCommand.ExecuteNonQueryAsync();

                Console.WriteLine("? Setting CAMINHO_PASTA_XML inicializado");

                // Novos settings de controle de integração XML
                string insertXmlFlagsSQL = @"
                    IF NOT EXISTS (SELECT 1 FROM AppSettings WHERE [Key] = 'ENABLE_XML_FOLDER_MONITORING')
                        INSERT INTO AppSettings ([Key], [Value], UpdatedAt) VALUES ('ENABLE_XML_FOLDER_MONITORING', 'true', GETDATE());
                    IF NOT EXISTS (SELECT 1 FROM AppSettings WHERE [Key] = 'ENABLE_TERMINAL_XML_EXPORT')
                        INSERT INTO AppSettings ([Key], [Value], UpdatedAt) VALUES ('ENABLE_TERMINAL_XML_EXPORT', 'true', GETDATE());";

                using var xmlFlagsCommand = new SqlCommand(insertXmlFlagsSQL, connection);
                await xmlFlagsCommand.ExecuteNonQueryAsync();

                Console.WriteLine("? Settings ENABLE_XML_FOLDER_MONITORING e ENABLE_TERMINAL_XML_EXPORT inicializados");

                return (true, "Dados iniciais inseridos");
                    }
                    catch (SqlException ex)
                    {
                        LoggerService.Error(ex, "[DatabaseProvisionService] Erro SQL ao inserir dados iniciais");
                        return (false, $"Erro SQL ao inserir dados: {ex.Message}");
                    }
                    catch (Exception ex)
                    {
                        LoggerService.Error(ex, "[DatabaseProvisionService] Erro ao inserir dados iniciais");
                        return (false, $"Erro ao inserir dados: {ex.Message}");
                    }
                }

        /// <summary>
        /// Garante que o usuário master existe no banco (idempotente — seguro chamar em reinstalação).
        /// </summary>
        private async Task<(bool success, string message)> EnsureMasterUserExistsAsync()
        {
            try
            {
                string connectionString = $"Server={LocalDbInstance};Database={DatabaseName};Integrated Security=true;TrustServerCertificate=true;Connection Timeout=30;";

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string ensureSalt = PasswordHashingService.GenerateSalt();
                string passwordHash = PasswordHashingService.ComputePbkdf2("admin123", ensureSalt);

                string sql = @"
                    IF NOT EXISTS (SELECT 1 FROM Users WHERE Username = 'master')
                    BEGIN
                        INSERT INTO Users (Username, PasswordHash, PasswordSalt, PasswordHashVersion, FullName, Email, Role, IsActive)
                        VALUES ('master', @PasswordHash, @PasswordSalt, @PasswordHashVersion, 'Administrador Master', 'master@mhacesso.com', 'ADMIN_MASTER', 1)
                    END

                    IF NOT EXISTS (SELECT 1 FROM Config WHERE ConfigKey = 'SystemVersion')
                        INSERT INTO Config (ConfigKey, ConfigValue, Description) VALUES ('SystemVersion', '1.0.0', 'Versão do sistema');
                    IF NOT EXISTS (SELECT 1 FROM Config WHERE ConfigKey = 'DatabaseType')
                        INSERT INTO Config (ConfigKey, ConfigValue, Description) VALUES ('DatabaseType', 'local', 'Tipo de banco de dados');
                    IF NOT EXISTS (SELECT 1 FROM Config WHERE ConfigKey = 'SetupCompleted')
                        INSERT INTO Config (ConfigKey, ConfigValue, Description) VALUES ('SetupCompleted', @SetupDate, 'Data de conclusão do setup');

                    IF NOT EXISTS (SELECT 1 FROM AppSettings WHERE [Key] = 'CAMINHO_PASTA_XML')
                        INSERT INTO AppSettings ([Key], [Value], UpdatedAt) VALUES ('CAMINHO_PASTA_XML', '', GETDATE());
                    IF NOT EXISTS (SELECT 1 FROM AppSettings WHERE [Key] = 'ENABLE_XML_FOLDER_MONITORING')
                        INSERT INTO AppSettings ([Key], [Value], UpdatedAt) VALUES ('ENABLE_XML_FOLDER_MONITORING', 'true', GETDATE());
                    IF NOT EXISTS (SELECT 1 FROM AppSettings WHERE [Key] = 'ENABLE_TERMINAL_XML_EXPORT')
                        INSERT INTO AppSettings ([Key], [Value], UpdatedAt) VALUES ('ENABLE_TERMINAL_XML_EXPORT', 'true', GETDATE());";

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@PasswordHash", passwordHash);
                command.Parameters.AddWithValue("@PasswordSalt", ensureSalt);
                command.Parameters.AddWithValue("@PasswordHashVersion", (int)PasswordHashVersion.Pbkdf2Sha256);
                command.Parameters.AddWithValue("@SetupDate", DateTime.UtcNow.ToString("o"));

                await command.ExecuteNonQueryAsync();

                LoggerService.Info("[DatabaseProvisionService] Usuário master e dados iniciais garantidos (idempotente)");
                return (true, "Dados iniciais garantidos");
            }
            catch (SqlException ex)
            {
                LoggerService.Error(ex, "[DatabaseProvisionService] Erro SQL ao garantir dados iniciais");
                return (false, $"Erro SQL: {ex.Message}");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[DatabaseProvisionService] Erro ao garantir dados iniciais");
                return (false, ex.Message);
            }
        }

                /// <summary>
                /// Migra roles de usuários (LIBERADOR -> OPERADOR_SAIDA, BLOQUEADOR -> OPERADOR_ENTRADA)
                /// e atualiza CHECK constraint para aceitar novas roles
                /// </summary>
                private async Task MigrarRolesUsuariosAsync(SqlConnection connection)
                {
                    try
                    {
                        // 1. Primeiro, verificar se a migração já foi feita
                        string checkMigrationSql = @"
                            SELECT COUNT(*) FROM Users 
                            WHERE Role IN ('LIBERADOR', 'BLOQUEADOR')";

                        using var checkCommand = new SqlCommand(checkMigrationSql, connection);
                        var count = (int)await checkCommand.ExecuteScalarAsync();

                        if (count == 0)
                        {
                            Console.WriteLine("[DatabaseProvisionService] ✓ Roles de usuários já migradas");

                            // Verificar se precisa atualizar o CHECK constraint
                            await AtualizarCheckConstraintRolesAsync(connection);
                            return;
                        }

                        Console.WriteLine($"[DatabaseProvisionService] → Migrando {count} usuários com roles antigas...");

                        // 2. Atualizar CHECK constraint para aceitar novas e antigas roles temporariamente
                        await AtualizarCheckConstraintRolesAsync(connection);

                        // 3. Migrar LIBERADOR -> OPERADOR_SAIDA
                        string migrateLiberadorSql = @"
                            UPDATE Users SET Role = 'OPERADOR_SAIDA', UpdatedAt = GETDATE()
                            WHERE Role = 'LIBERADOR'";

                        using var migrateLiberadorCmd = new SqlCommand(migrateLiberadorSql, connection);
                        var liberadoresMigrados = await migrateLiberadorCmd.ExecuteNonQueryAsync();
                        if (liberadoresMigrados > 0)
                            Console.WriteLine($"[DatabaseProvisionService] ✓ {liberadoresMigrados} LIBERADOR(es) migrado(s) para OPERADOR_SAIDA");

                        // 4. Migrar BLOQUEADOR -> OPERADOR_ENTRADA
                        string migrateBloqueadorSql = @"
                            UPDATE Users SET Role = 'OPERADOR_ENTRADA', UpdatedAt = GETDATE()
                            WHERE Role = 'BLOQUEADOR'";

                        using var migrateBloqueadorCmd = new SqlCommand(migrateBloqueadorSql, connection);
                        var bloqueadoresMigrados = await migrateBloqueadorCmd.ExecuteNonQueryAsync();
                        if (bloqueadoresMigrados > 0)
                            Console.WriteLine($"[DatabaseProvisionService] ✓ {bloqueadoresMigrados} BLOQUEADOR(es) migrado(s) para OPERADOR_ENTRADA");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[DatabaseProvisionService] ⚠ Erro na migração de roles (não crítico): {ex.Message}");
                        LoggerService.Warning($"[DatabaseProvisionService] Erro na migração de roles (não crítico): {ex.Message}");
                    }
                }

                /// <summary>
                /// Atualiza o CHECK constraint da coluna Role para aceitar novas nomenclaturas
                /// </summary>
                private async Task AtualizarCheckConstraintRolesAsync(SqlConnection connection)
                {
                    try
                    {
                        // Verificar se o constraint já tem as novas roles
                        string checkConstraintSql = @"
                            SELECT OBJECT_DEFINITION(OBJECT_ID('CK_Role_Valid'))";

                        using var checkCmd = new SqlCommand(checkConstraintSql, connection);
                        var constraintDef = await checkCmd.ExecuteScalarAsync() as string;

                        if (constraintDef != null && constraintDef.Contains("OPERADOR_GERAL"))
                        {
                            Console.WriteLine("[DatabaseProvisionService] ✓ CHECK constraint já atualizado");
                            return;
                        }

                        // Remover constraint antigo e adicionar novo
                        string updateConstraintSql = @"
                            -- Remover constraint antigo se existir
                            IF EXISTS (SELECT * FROM sys.check_constraints WHERE name = 'CK_Role_Valid')
                            BEGIN
                                ALTER TABLE Users DROP CONSTRAINT CK_Role_Valid;
                            END

                            -- Adicionar constraint com todas as roles (antigas para migração e novas)
                            ALTER TABLE Users ADD CONSTRAINT CK_Role_Valid 
                            CHECK (Role IN ('ADMIN_MASTER', 'ADMIN', 'OPERADOR_SAIDA', 'OPERADOR_ENTRADA', 'OPERADOR_GERAL', 'LIBERADOR', 'BLOQUEADOR'));
                        ";

                        using var updateCmd = new SqlCommand(updateConstraintSql, connection);
                        await updateCmd.ExecuteNonQueryAsync();
                        Console.WriteLine("[DatabaseProvisionService] ✓ CHECK constraint atualizado para novas roles");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[DatabaseProvisionService] ⚠ Erro ao atualizar CHECK constraint: {ex.Message}");
                    }
                }

                /// <summary>
                /// Migra comandas existentes para a tabela cartao_fisico (relacionamento 1:1)
                /// </summary>
                private async Task MigrarComandasParaCartaoFisicoAsync(SqlConnection connection)
                {
                    try
                    {
                        // Verificar se há comandas sem cartão físico associado
                        string checkSql = @"
                            SELECT COUNT(*) 
                            FROM comanda c
                            WHERE NOT EXISTS (
                                SELECT 1 FROM cartao_fisico cf WHERE cf.comanda_id = c.id
                            )";

                        using var checkCommand = new SqlCommand(checkSql, connection);
                        var count = (int)await checkCommand.ExecuteScalarAsync();

                        if (count == 0)
                        {
                            Console.WriteLine("[DatabaseProvisionService] ✓ Nenhuma comanda para migrar");
                            return;
                        }

                        // Migrar comandas para cartao_fisico
                        string migrateSql = @"
                            INSERT INTO cartao_fisico (numero_cartao, codigo_barras, comanda_id, disponivel)
                            SELECT 
                                c.numero,
                                'MHA' + RIGHT('000' + CAST(c.numero AS VARCHAR(3)), 3),
                                c.id,
                                1
                            FROM comanda c
                            WHERE NOT EXISTS (
                                SELECT 1 FROM cartao_fisico cf WHERE cf.comanda_id = c.id
                            )";

                        using var migrateCommand = new SqlCommand(migrateSql, connection);
                        var rowsAffected = await migrateCommand.ExecuteNonQueryAsync();

                        Console.WriteLine($"[DatabaseProvisionService] ✓ {rowsAffected} cartões físicos criados para comandas existentes");

                        // Atualizar origem_id nas comandas migradas
                        string updateOrigemSql = @"
                            UPDATE c
                            SET 
                                c.origem_id = cf.id,
                                c.tipo_origem = 1
                            FROM comanda c
                            INNER JOIN cartao_fisico cf ON c.id = cf.comanda_id
                            WHERE c.origem_id IS NULL";

                        using var updateCommand = new SqlCommand(updateOrigemSql, connection);
                        var updatedRows = await updateCommand.ExecuteNonQueryAsync();

                        Console.WriteLine($"[DatabaseProvisionService] ✓ {updatedRows} comandas atualizadas com origem_id");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[DatabaseProvisionService] ⚠ Erro na migração (não crítico): {ex.Message}");
                        LoggerService.Warning($"[DatabaseProvisionService] Erro na migração de cartões físicos (não crítico): {ex.Message}");
                        // Não propaga erro - migração é opcional para bancos existentes
                    }
                }

        /// <summary>
        /// Valida se a estrutura do banco está completa
        /// </summary>
        private async Task<(bool isValid, string message)> ValidateDatabaseStructureAsync()
        {
            try
            {
                string connectionString = $"Server={LocalDbInstance};Database={DatabaseName};Integrated Security=true;TrustServerCertificate=true;Connection Timeout=10;";

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Verificar se todas as tabelas necessárias existem (incluindo novas tabelas de origens, perdas e itens)
                string checkTablesSql = @"
                    SELECT COUNT(*) 
                    FROM INFORMATION_SCHEMA.TABLES 
                    WHERE TABLE_TYPE = 'BASE TABLE' 
                    AND TABLE_NAME IN ('Users', 'Config', 'AppSettings', 'comanda', 'comanda_uso', 'comanda_evento', 'cartao_fisico', 'mesa', 'qr_code', 'registro_perda', 'comanda_item')";

                using var command = new SqlCommand(checkTablesSql, connection);
                var tableCount = (int)await command.ExecuteScalarAsync();

                // Mínimo de 6 tabelas (as antigas), ideal 11 (com as novas incluindo perdas e itens)
                if (tableCount < 6)
                {
                    return (false, $"Apenas {tableCount} de 11 tabelas encontradas");
                }

                // Verificar se tabela Users tem campo Role
                string checkRoleColumnSql = @"
                    SELECT COUNT(*) 
                    FROM INFORMATION_SCHEMA.COLUMNS 
                    WHERE TABLE_NAME = 'Users' 
                    AND COLUMN_NAME = 'Role'";

                using var roleCommand = new SqlCommand(checkRoleColumnSql, connection);
                var roleCount = (int)await roleCommand.ExecuteScalarAsync();

                if (roleCount == 0)
                {
                    return (false, "Tabela Users não tem campo Role - estrutura desatualizada");
                }

                // Verificar se usuário master (ADMIN_MASTER) existe
                string checkMasterSql = @"
                    SELECT COUNT(*) 
                    FROM Users 
                    WHERE Username = 'master' AND Role = 'ADMIN_MASTER'";

                using var masterCommand = new SqlCommand(checkMasterSql, connection);
                var masterCount = (int)await masterCommand.ExecuteScalarAsync();

                if (masterCount == 0)
                {
                    return (false, "Usuário master (ADMIN_MASTER) não encontrado");
                }

                return (true, "Estrutura válida");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[DatabaseProvisionService] Erro ao validar estrutura do banco");
                return (false, $"Erro na validação: {ex.Message}");
            }
        }

        /// <summary>
        /// Computa hash simples da senha usando SHA256
        /// </summary>
        private string ComputeSimpleHash(string password)
        {
            using var sha256 = SHA256.Create();
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }

        /// <summary>
        /// Obtém o caminho do arquivo de dados do banco
        /// </summary>
        private string GetDatabaseFilePath()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string dbPath = Path.Combine(localAppData, "Microsoft", "Microsoft SQL Server Local DB", "Instances", "MSSQLLocalDB");
            
            if (!Directory.Exists(dbPath))
            {
                Directory.CreateDirectory(dbPath);
            }

            return Path.Combine(dbPath, $"{DatabaseName}.mdf");
        }

        /// <summary>
        /// Obtém o caminho do arquivo de log do banco
        /// </summary>
        private string GetLogFilePath()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string dbPath = Path.Combine(localAppData, "Microsoft", "Microsoft SQL Server Local DB", "Instances", "MSSQLLocalDB");
            
            if (!Directory.Exists(dbPath))
            {
                Directory.CreateDirectory(dbPath);
            }

            return Path.Combine(dbPath, $"{DatabaseName}_log.ldf");
        }

        /// <summary>
        /// Testa a conexão com o banco de dados
        /// </summary>
        public async Task<(bool success, string message)> TestConnectionAsync()
        {
            try
            {
                string connectionString = $"Server={LocalDbInstance};Database={DatabaseName};Integrated Security=true;TrustServerCertificate=true;Connection Timeout=10;";

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Executar query simples
                using var command = new SqlCommand("SELECT @@VERSION", connection);
                var version = await command.ExecuteScalarAsync();

                return (true, "Conexão bem-sucedida");
            }
            catch (SqlException ex)
            {
                LoggerService.Error(ex, "[DatabaseProvisionService] Erro SQL ao testar conexão com o banco");
                return (false, $"Erro SQL: {ex.Message}");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[DatabaseProvisionService] Erro ao testar conexão com o banco");
                return (false, $"Erro: {ex.Message}");
            }
        }

        /// <summary>
        /// Obtém informações sobre o banco de dados
        /// </summary>
        public async Task<DatabaseInfo?> GetDatabaseInfoAsync()
        {
            try
            {
                string connectionString = $"Server={LocalDbInstance};Database={DatabaseName};Integrated Security=true;TrustServerCertificate=true;Connection Timeout=10;";

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                var info = new DatabaseInfo
                {
                    DatabaseName = DatabaseName,
                    ServerInstance = LocalDbInstance
                };

                // Obter tamanho do banco
                string sizeSql = @"
                    SELECT 
                        SUM(size * 8.0 / 1024) AS SizeMB
                    FROM sys.master_files
                    WHERE database_id = DB_ID(@DatabaseName)";

                using var sizeCommand = new SqlCommand(sizeSql, connection);
                sizeCommand.Parameters.AddWithValue("@DatabaseName", DatabaseName);
                var sizeMB = await sizeCommand.ExecuteScalarAsync();
                info.SizeMB = sizeMB != null && sizeMB != DBNull.Value ? Convert.ToDouble(sizeMB) : 0;

                // Contar usuários
                using var userCountCommand = new SqlCommand("SELECT COUNT(*) FROM Users", connection);
                info.UserCount = (int)await userCountCommand.ExecuteScalarAsync();

                // Contar comandas (usar nova tabela comanda)
                using var comandaCountCommand = new SqlCommand("SELECT COUNT(*) FROM comanda", connection);
                info.ComandaCount = (int)await comandaCountCommand.ExecuteScalarAsync();

                return info;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro ao obter informações: {ex.Message}");
                LoggerService.Error(ex, "[DatabaseProvisionService] Erro ao obter informações do banco de dados");
                return null;
            }
        }

        /// <summary>
        /// Executa migrações de startup: atualiza CHECK constraint de roles se necessário.
        /// Deve ser chamado automaticamente na inicialização da aplicação.
        /// </summary>
        /// <summary>
        /// Migração: adiciona colunas PasswordResetRequired e PasswordChangedAt à tabela Users
        /// se ainda não existirem (seguro para bancos anteriores à v2.9.1).
        /// </summary>
        private async Task MigrarPasswordResetAsync(SqlConnection connection)
        {
            try
            {
                string sql = @"
                    IF NOT EXISTS (
                        SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                        WHERE TABLE_NAME = 'Users' AND COLUMN_NAME = 'PasswordResetRequired'
                    )
                    BEGIN
                        ALTER TABLE Users ADD PasswordResetRequired BIT NOT NULL DEFAULT 0;
                        PRINT 'Coluna PasswordResetRequired adicionada à tabela Users';
                    END

                    IF NOT EXISTS (
                        SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                        WHERE TABLE_NAME = 'Users' AND COLUMN_NAME = 'PasswordChangedAt'
                    )
                    BEGIN
                        ALTER TABLE Users ADD PasswordChangedAt DATETIME2 NULL;
                        PRINT 'Coluna PasswordChangedAt adicionada à tabela Users';
                    END";

                using var cmd = new SqlCommand(sql, connection);
                await cmd.ExecuteNonQueryAsync();
                Console.WriteLine("[DatabaseProvisionService] Migração PasswordReset: OK");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DatabaseProvisionService] ⚠ Erro migração PasswordReset: {ex.Message}");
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
                        PRINT 'Tabela controladora_acesso criada';
                    END";
                using var cmd = new SqlCommand(sql, connection);
                await cmd.ExecuteNonQueryAsync();
                Console.WriteLine("[DatabaseProvisionService] Migração controladora_acesso: OK");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DatabaseProvisionService] ⚠ Erro migração controladora_acesso: {ex.Message}");
            }
        }

        public async Task RunStartupMigrationsAsync(string connectionString)
        {
            try
            {
                Console.WriteLine("[DatabaseProvisionService] Verificando migrações de startup...");
                LoggerService.Info("[DatabaseProvisionService] Iniciando verificação de migrações de startup");
                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();
                await AtualizarCheckConstraintRolesAsync(connection);
                await MigrarRolesUsuariosAsync(connection);
                await MigrarPasswordResetAsync(connection);
                await MigrarControladoraAcessoAsync(connection);
                await EnsureDefaultSettingsAsync(connection);
                await MigrarColunasComandaUsoAsync(connection);
                await MigrarIndiceUnicoComandaUsoAsync(connection);
                await MigrarColunasPasswordHashAsync(connection);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DatabaseProvisionService] ⚠ Erro em migrações de startup (não crítico): {ex.Message}");
                LoggerService.Warning($"[DatabaseProvisionService] Erro em migrações de startup (não crítico): {ex.Message}");
            }
        }

        private async Task MigrarColunasComandaUsoAsync(SqlConnection connection)
        {
            try
            {
                const string sql = @"
                    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS
                                  WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'valor_total')
                        ALTER TABLE comanda_uso ADD valor_total DECIMAL(10,2) NULL DEFAULT 0;

                    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS
                                  WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'tipo_origem')
                        ALTER TABLE comanda_uso ADD tipo_origem INT NOT NULL DEFAULT 1;

                    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS
                                  WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'origem_id')
                        ALTER TABLE comanda_uso ADD origem_id INT NULL;

                    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS
                                  WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'usuario_entrada_id')
                        ALTER TABLE comanda_uso ADD usuario_entrada_id INT NULL;

                    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS
                                  WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'usuario_saida_id')
                        ALTER TABLE comanda_uso ADD usuario_saida_id INT NULL;

                    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS
                                  WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'status')
                        ALTER TABLE comanda_uso ADD status NVARCHAR(20) NOT NULL DEFAULT 'ATIVO';

                    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS
                                  WHERE TABLE_NAME = 'comanda_uso' AND COLUMN_NAME = 'observacoes')
                        ALTER TABLE comanda_uso ADD observacoes NVARCHAR(500) NULL;";
                using var cmd = new SqlCommand(sql, connection);
                await cmd.ExecuteNonQueryAsync();
                Console.WriteLine("[DatabaseProvisionService] ✓ Colunas comanda_uso verificadas/migradas");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DatabaseProvisionService] ⚠ Erro ao migrar colunas comanda_uso: {ex.Message}");
                LoggerService.Warning($"[DatabaseProvisionService] Erro ao migrar colunas comanda_uso: {ex.Message}");
            }
        }

        private async Task MigrarIndiceUnicoComandaUsoAsync(SqlConnection connection)
        {
            try
            {
                const string sql = @"
                    IF NOT EXISTS (
                        SELECT 1 FROM sys.indexes
                        WHERE name = 'UX_ComandaUso_AtivoUnico'
                          AND object_id = OBJECT_ID('comanda_uso'))
                        CREATE UNIQUE INDEX UX_ComandaUso_AtivoUnico
                            ON comanda_uso (comanda_id)
                            WHERE data_saida IS NULL;";
                using var cmd = new SqlCommand(sql, connection);
                await cmd.ExecuteNonQueryAsync();
                Console.WriteLine("[DatabaseProvisionService] ✓ Índice UX_ComandaUso_AtivoUnico verificado");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DatabaseProvisionService] ⚠ Erro ao criar índice único comanda_uso: {ex.Message}");
                LoggerService.Warning($"[DatabaseProvisionService] Erro ao criar UX_ComandaUso_AtivoUnico: {ex.Message}");
            }
        }

        private async Task MigrarColunasPasswordHashAsync(SqlConnection connection)
        {
            try
            {
                const string sql = @"
                    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'PasswordHashVersion')
                        ALTER TABLE Users ADD PasswordHashVersion INT NOT NULL DEFAULT 1;

                    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'PasswordSalt')
                        ALTER TABLE Users ADD PasswordSalt NVARCHAR(128) NULL;";

                using var cmd = new SqlCommand(sql, connection);
                await cmd.ExecuteNonQueryAsync();
                Console.WriteLine("[DatabaseProvisionService] ✓ Colunas PasswordHashVersion/PasswordSalt verificadas");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DatabaseProvisionService] ⚠ Erro ao migrar colunas de senha: {ex.Message}");
                LoggerService.Warning($"[DatabaseProvisionService] Erro ao migrar colunas PasswordHash: {ex.Message}");
            }
        }

        private async Task EnsureDefaultSettingsAsync(SqlConnection connection)
        {
            try
            {
                string sql = @"
                    IF NOT EXISTS (SELECT 1 FROM AppSettings WHERE [Key] = 'ENABLE_XML_FOLDER_MONITORING')
                        INSERT INTO AppSettings ([Key], [Value], UpdatedAt) VALUES ('ENABLE_XML_FOLDER_MONITORING', 'true', GETDATE());
                    IF NOT EXISTS (SELECT 1 FROM AppSettings WHERE [Key] = 'ENABLE_TERMINAL_XML_EXPORT')
                        INSERT INTO AppSettings ([Key], [Value], UpdatedAt) VALUES ('ENABLE_TERMINAL_XML_EXPORT', 'true', GETDATE());";
                using var cmd = new SqlCommand(sql, connection);
                await cmd.ExecuteNonQueryAsync();
                Console.WriteLine("[DatabaseProvisionService] ✓ Settings padrão verificados/inseridos");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DatabaseProvisionService] ⚠ Erro ao garantir settings padrão: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Informações sobre o banco de dados
    /// </summary>
    public class DatabaseInfo
    {
        public string DatabaseName { get; set; } = string.Empty;
        public string ServerInstance { get; set; } = string.Empty;
        public double SizeMB { get; set; }
        public int UserCount { get; set; }
        public int ComandaCount { get; set; }
    }
}

