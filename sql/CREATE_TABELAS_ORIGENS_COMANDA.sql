-- ============================================================================
-- SCRIPT: Criação de Tabelas para Múltiplas Origens de Comanda
-- Versão: 1.1
-- Data: Janeiro 2025
-- Descrição: Adiciona suporte a CartaoFisico, Mesa e QrCode como origens
-- 
-- NOTA: Este script é executado automaticamente pelo DatabaseProvisionService
--       durante o setup do sistema. Use este arquivo apenas para referência
--       ou execução manual em bancos existentes.
-- ============================================================================

-- ============================================================================
-- PARTE 1: ALTERAÇÕES NA TABELA COMANDA EXISTENTE
-- ============================================================================

-- Adicionar novas colunas na tabela comanda
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'comanda' AND COLUMN_NAME = 'tipo_origem')
BEGIN
    ALTER TABLE comanda ADD tipo_origem INT NOT NULL DEFAULT 1;
    PRINT '? Coluna tipo_origem adicionada à tabela comanda';
END

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'comanda' AND COLUMN_NAME = 'origem_id')
BEGIN
    ALTER TABLE comanda ADD origem_id INT NULL;
    PRINT '? Coluna origem_id adicionada à tabela comanda';
END

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'comanda' AND COLUMN_NAME = 'atualizado_em')
BEGIN
    ALTER TABLE comanda ADD atualizado_em DATETIME2 NULL;
    PRINT '? Coluna atualizado_em adicionada à tabela comanda';
END

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'comanda' AND COLUMN_NAME = 'ativo')
BEGIN
    ALTER TABLE comanda ADD ativo BIT NOT NULL DEFAULT 1;
    PRINT '? Coluna ativo adicionada à tabela comanda';
END

-- Adicionar constraint de validação para tipo_origem
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE name = 'CK_Comanda_TipoOrigem')
BEGIN
    ALTER TABLE comanda ADD CONSTRAINT CK_Comanda_TipoOrigem 
        CHECK (tipo_origem IN (1, 2, 3));
    PRINT '? Constraint CK_Comanda_TipoOrigem criada';
END

-- Índice para tipo_origem
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Comanda_TipoOrigem')
BEGIN
    CREATE INDEX IX_Comanda_TipoOrigem ON comanda(tipo_origem);
    PRINT '? Índice IX_Comanda_TipoOrigem criado';
END

GO

-- ============================================================================
-- PARTE 2: TABELA CARTAO_FISICO
-- ============================================================================

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'cartao_fisico')
BEGIN
    CREATE TABLE cartao_fisico (
        id INT PRIMARY KEY IDENTITY(1,1),
        
        -- Identificação do cartão
        numero_cartao INT NOT NULL,
        codigo_barras VARCHAR(20) NOT NULL,
        
        -- Metadados
        descricao NVARCHAR(200) NULL,
        disponivel BIT NOT NULL DEFAULT 1,
        observacoes NVARCHAR(500) NULL,
        
        -- Relacionamento 1:1 com Comanda
        comanda_id INT NOT NULL,
        
        -- Auditoria
        criado_em DATETIME2 NOT NULL DEFAULT GETDATE(),
        atualizado_em DATETIME2 NULL,
        
        -- Constraints
        CONSTRAINT UQ_CartaoFisico_Numero UNIQUE (numero_cartao),
        CONSTRAINT UQ_CartaoFisico_CodigoBarras UNIQUE (codigo_barras),
        CONSTRAINT FK_CartaoFisico_Comanda FOREIGN KEY (comanda_id) 
            REFERENCES comanda(id) ON DELETE CASCADE
    );

    -- Índices
    CREATE INDEX IX_CartaoFisico_Numero ON cartao_fisico(numero_cartao);
    CREATE INDEX IX_CartaoFisico_CodigoBarras ON cartao_fisico(codigo_barras);
    CREATE INDEX IX_CartaoFisico_ComandaId ON cartao_fisico(comanda_id);
    CREATE INDEX IX_CartaoFisico_Disponivel ON cartao_fisico(disponivel);

    PRINT '? Tabela cartao_fisico criada com sucesso';
END
ELSE
BEGIN
    PRINT '? Tabela cartao_fisico já existe';
END

GO

-- ============================================================================
-- PARTE 3: TABELA MESA
-- ============================================================================

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'mesa')
BEGIN
    CREATE TABLE mesa (
        id INT PRIMARY KEY IDENTITY(1,1),
        
        -- Identificação da mesa
        identificador NVARCHAR(20) NOT NULL,
        numero_mesa INT NOT NULL,
        setor NVARCHAR(50) NULL,
        
        -- Capacidade e status
        capacidade INT NOT NULL DEFAULT 4,
        ativa BIT NOT NULL DEFAULT 1,
        
        -- Reserva
        reservada BIT NOT NULL DEFAULT 0,
        nome_reserva NVARCHAR(100) NULL,
        data_reserva DATETIME2 NULL,
        
        -- Layout visual
        descricao NVARCHAR(200) NULL,
        posicao_x INT NULL,
        posicao_y INT NULL,
        
        -- Relacionamento 1:1 com Comanda
        comanda_id INT NOT NULL,
        
        -- Auditoria
        criado_em DATETIME2 NOT NULL DEFAULT GETDATE(),
        atualizado_em DATETIME2 NULL,
        
        -- Constraints
        CONSTRAINT UQ_Mesa_Identificador UNIQUE (identificador),
        CONSTRAINT FK_Mesa_Comanda FOREIGN KEY (comanda_id) 
            REFERENCES comanda(id) ON DELETE CASCADE,
        CONSTRAINT CK_Mesa_Capacidade CHECK (capacidade > 0 AND capacidade <= 50)
    );

    -- Índices
    CREATE INDEX IX_Mesa_Identificador ON mesa(identificador);
    CREATE INDEX IX_Mesa_NumeroMesa ON mesa(numero_mesa);
    CREATE INDEX IX_Mesa_Setor ON mesa(setor);
    CREATE INDEX IX_Mesa_ComandaId ON mesa(comanda_id);
    CREATE INDEX IX_Mesa_Ativa ON mesa(ativa);
    CREATE INDEX IX_Mesa_Reservada ON mesa(reservada);

    PRINT '? Tabela mesa criada com sucesso';
END
ELSE
BEGIN
    PRINT '? Tabela mesa já existe';
END

GO

-- ============================================================================
-- PARTE 4: TABELA QR_CODE
-- ============================================================================

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'qr_code')
BEGIN
    CREATE TABLE qr_code (
        id INT PRIMARY KEY IDENTITY(1,1),
        
        -- Identificação do QR Code
        codigo_unico VARCHAR(50) NOT NULL,
        token_sessao VARCHAR(50) NULL,
        
        -- Tipo e vínculo
        tipo INT NOT NULL DEFAULT 2,  -- 1=Fixo, 2=Avulso
        mesa_id INT NULL,
        url_acesso NVARCHAR(500) NULL,
        
        -- Validade e uso
        expira_em DATETIME2 NULL,
        ultimo_escaneamento DATETIME2 NULL,
        total_escaneamentos INT NOT NULL DEFAULT 0,
        ativo BIT NOT NULL DEFAULT 1,
        uso_unico BIT NOT NULL DEFAULT 0,
        
        -- Metadados
        descricao NVARCHAR(200) NULL,
        
        -- Relacionamento 1:1 com Comanda
        comanda_id INT NOT NULL,
        
        -- Auditoria
        criado_em DATETIME2 NOT NULL DEFAULT GETDATE(),
        
        -- Constraints
        CONSTRAINT UQ_QrCode_CodigoUnico UNIQUE (codigo_unico),
        CONSTRAINT FK_QrCode_Comanda FOREIGN KEY (comanda_id) 
            REFERENCES comanda(id) ON DELETE CASCADE,
        CONSTRAINT FK_QrCode_Mesa FOREIGN KEY (mesa_id) 
            REFERENCES mesa(id),
        CONSTRAINT CK_QrCode_Tipo CHECK (tipo IN (1, 2))
    );

    -- Índices
    CREATE INDEX IX_QrCode_CodigoUnico ON qr_code(codigo_unico);
    CREATE INDEX IX_QrCode_TokenSessao ON qr_code(token_sessao) WHERE token_sessao IS NOT NULL;
    CREATE INDEX IX_QrCode_ComandaId ON qr_code(comanda_id);
    CREATE INDEX IX_QrCode_MesaId ON qr_code(mesa_id) WHERE mesa_id IS NOT NULL;
    CREATE INDEX IX_QrCode_Ativo ON qr_code(ativo);
    CREATE INDEX IX_QrCode_Tipo ON qr_code(tipo);

    PRINT '? Tabela qr_code criada com sucesso';
END
ELSE
BEGIN
    PRINT '? Tabela qr_code já existe';
END

GO

-- ============================================================================
-- PARTE 5: MIGRAÇÃO DE DADOS EXISTENTES
-- ============================================================================

-- Migrar comandas existentes para cartao_fisico
PRINT '';
PRINT '=== Migrando comandas existentes para cartao_fisico ===';

DECLARE @MigrationCount INT = 0;

-- Inserir registro em cartao_fisico para cada comanda que não tem
INSERT INTO cartao_fisico (numero_cartao, codigo_barras, comanda_id, disponivel)
SELECT 
    c.numero,
    'MHA' + RIGHT('000' + CAST(c.numero AS VARCHAR(3)), 3),
    c.id,
    1
FROM comanda c
WHERE NOT EXISTS (
    SELECT 1 FROM cartao_fisico cf WHERE cf.comanda_id = c.id
);

SET @MigrationCount = @@ROWCOUNT;
PRINT CONCAT('? ', @MigrationCount, ' cartões físicos criados para comandas existentes');

-- Atualizar origem_id nas comandas migradas
UPDATE c
SET 
    c.origem_id = cf.id,
    c.tipo_origem = 1  -- CartaoFisico
FROM comanda c
INNER JOIN cartao_fisico cf ON c.id = cf.comanda_id
WHERE c.origem_id IS NULL;

SET @MigrationCount = @@ROWCOUNT;
PRINT CONCAT('? ', @MigrationCount, ' comandas atualizadas com origem_id');

GO

-- ============================================================================
-- PARTE 6: VIEWS ÚTEIS
-- ============================================================================

-- View: Comandas com informação de origem
IF EXISTS (SELECT * FROM sys.views WHERE name = 'vw_comanda_origem')
    DROP VIEW vw_comanda_origem;
GO

CREATE VIEW vw_comanda_origem AS
SELECT 
    c.id,
    c.numero,
    c.status_atual,
    c.tipo_origem,
    CASE c.tipo_origem
        WHEN 1 THEN 'Cartão Físico'
        WHEN 2 THEN 'Mesa'
        WHEN 3 THEN 'QR Code'
    END AS tipo_origem_descricao,
    c.origem_id,
    -- Cartão Físico
    cf.codigo_barras AS cartao_codigo_barras,
    cf.disponivel AS cartao_disponivel,
    -- Mesa
    m.identificador AS mesa_identificador,
    m.setor AS mesa_setor,
    m.capacidade AS mesa_capacidade,
    m.reservada AS mesa_reservada,
    -- QR Code
    qr.codigo_unico AS qr_codigo,
    qr.ativo AS qr_ativo,
    qr.tipo AS qr_tipo,
    -- Uso atual
    cu.valor_total AS valor_consumo,
    cu.data_entrada
FROM comanda c
LEFT JOIN cartao_fisico cf ON c.tipo_origem = 1 AND c.origem_id = cf.id
LEFT JOIN mesa m ON c.tipo_origem = 2 AND c.origem_id = m.id
LEFT JOIN qr_code qr ON c.tipo_origem = 3 AND c.origem_id = qr.id
LEFT JOIN (
    SELECT comanda_id, valor_total, data_entrada,
           ROW_NUMBER() OVER (PARTITION BY comanda_id ORDER BY id DESC) as rn
    FROM comanda_uso
    WHERE data_saida IS NULL
) cu ON c.id = cu.comanda_id AND cu.rn = 1;

GO

PRINT '? View vw_comanda_origem criada';

-- ============================================================================
-- PARTE 7: STORED PROCEDURES
-- ============================================================================

-- Procedure: Buscar comanda por origem
IF EXISTS (SELECT * FROM sys.procedures WHERE name = 'sp_buscar_comanda_por_origem')
    DROP PROCEDURE sp_buscar_comanda_por_origem;
GO

CREATE PROCEDURE sp_buscar_comanda_por_origem
    @TipoOrigem INT,
    @Identificador NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;

    IF @TipoOrigem = 1 -- Cartão Físico
    BEGIN
        SELECT c.*, cf.codigo_barras, cf.disponivel
        FROM comanda c
        INNER JOIN cartao_fisico cf ON c.id = cf.comanda_id
        WHERE cf.numero_cartao = TRY_CAST(@Identificador AS INT)
           OR cf.codigo_barras = @Identificador;
    END
    ELSE IF @TipoOrigem = 2 -- Mesa
    BEGIN
        SELECT c.*, m.identificador, m.setor, m.capacidade
        FROM comanda c
        INNER JOIN mesa m ON c.id = m.comanda_id
        WHERE m.identificador = @Identificador
           OR m.numero_mesa = TRY_CAST(@Identificador AS INT);
    END
    ELSE IF @TipoOrigem = 3 -- QR Code
    BEGIN
        SELECT c.*, qr.codigo_unico, qr.token_sessao, qr.ativo
        FROM comanda c
        INNER JOIN qr_code qr ON c.id = qr.comanda_id
        WHERE qr.codigo_unico = @Identificador
           OR qr.token_sessao = @Identificador;
    END
END

GO

PRINT '? Procedure sp_buscar_comanda_por_origem criada';

-- ============================================================================
-- RESUMO FINAL
-- ============================================================================

PRINT '';
PRINT '============================================================';
PRINT '  MIGRAÇÃO CONCLUÍDA COM SUCESSO!';
PRINT '============================================================';
PRINT '';
PRINT '  Tabelas criadas/atualizadas:';
PRINT '    ? comanda (novas colunas)';
PRINT '    ? cartao_fisico';
PRINT '    ? mesa';
PRINT '    ? qr_code';
PRINT '';
PRINT '  Views criadas:';
PRINT '    ? vw_comanda_origem';
PRINT '';
PRINT '  Procedures criadas:';
PRINT '    ? sp_buscar_comanda_por_origem';
PRINT '';
PRINT '============================================================';

GO
