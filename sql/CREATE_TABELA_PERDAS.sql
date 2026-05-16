-- =============================================
-- Script de criação da tabela de Perdas e Cancelamentos
-- MH Acesso - Sistema de Comandas
-- 
-- NOTA: Esta tabela é criada automaticamente pelo
-- DatabaseProvisionService.cs (setup local) e
-- DatabaseService.cs (setup de rede)
-- =============================================

-- Tabela principal de registro de perdas
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'registro_perda')
BEGIN
    CREATE TABLE registro_perda (
        id INT IDENTITY(1,1) PRIMARY KEY,
        
        -- Tipo e status
        tipo INT NOT NULL,                          -- TipoPerda enum
        status INT NOT NULL DEFAULT 1,              -- StatusPerda enum (1=Pendente)
        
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
        
        -- Foreign keys
        CONSTRAINT FK_registro_perda_comanda FOREIGN KEY (comanda_id) 
            REFERENCES comanda(id) ON DELETE SET NULL,
        CONSTRAINT FK_registro_perda_usuario_registro FOREIGN KEY (usuario_registro_id) 
            REFERENCES usuarios(id),
        CONSTRAINT FK_registro_perda_usuario_aprovacao FOREIGN KEY (usuario_aprovacao_id) 
            REFERENCES usuarios(id)
    );

    PRINT 'Tabela registro_perda criada com sucesso';
END
ELSE
BEGIN
    PRINT 'Tabela registro_perda já existe';
END
GO

-- Índices para performance
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_registro_perda_tipo')
BEGIN
    CREATE INDEX IX_registro_perda_tipo ON registro_perda(tipo);
    PRINT 'Índice IX_registro_perda_tipo criado';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_registro_perda_status')
BEGIN
    CREATE INDEX IX_registro_perda_status ON registro_perda(status);
    PRINT 'Índice IX_registro_perda_status criado';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_registro_perda_criado_em')
BEGIN
    CREATE INDEX IX_registro_perda_criado_em ON registro_perda(criado_em DESC);
    PRINT 'Índice IX_registro_perda_criado_em criado';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_registro_perda_usuario_registro')
BEGIN
    CREATE INDEX IX_registro_perda_usuario_registro ON registro_perda(usuario_registro_id);
    PRINT 'Índice IX_registro_perda_usuario_registro criado';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_registro_perda_produto')
BEGIN
    CREATE INDEX IX_registro_perda_produto ON registro_perda(produto_id) WHERE produto_id IS NOT NULL;
    PRINT 'Índice IX_registro_perda_produto criado';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_registro_perda_comanda')
BEGIN
    CREATE INDEX IX_registro_perda_comanda ON registro_perda(comanda_id) WHERE comanda_id IS NOT NULL;
    PRINT 'Índice IX_registro_perda_comanda criado';
END
GO

-- Índice composto para relatórios por período
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_registro_perda_periodo_tipo')
BEGIN
    CREATE INDEX IX_registro_perda_periodo_tipo ON registro_perda(criado_em, tipo, status) 
        INCLUDE (valor, quantidade);
    PRINT 'Índice IX_registro_perda_periodo_tipo criado';
END
GO

-- =============================================
-- Views para métricas
-- =============================================

-- View: Perdas do dia atual
IF EXISTS (SELECT * FROM sys.views WHERE name = 'vw_perdas_hoje')
    DROP VIEW vw_perdas_hoje;
GO

CREATE VIEW vw_perdas_hoje AS
SELECT 
    rp.*,
    CASE rp.tipo
        WHEN 1 THEN 'Cancelamento Comanda'
        WHEN 2 THEN 'Cancelamento Item'
        WHEN 3 THEN 'Produto Estragado'
        WHEN 4 THEN 'Produto Quebrado'
        WHEN 5 THEN 'Devolução Cliente'
        WHEN 6 THEN 'Erro Operacional'
        WHEN 7 THEN 'Desconto'
        WHEN 8 THEN 'Cortesia'
        ELSE 'Outros'
    END AS tipo_descricao,
    CASE rp.status
        WHEN 1 THEN 'Pendente'
        WHEN 2 THEN 'Aprovado'
        WHEN 3 THEN 'Rejeitado'
        WHEN 4 THEN 'Processado'
        ELSE 'Desconhecido'
    END AS status_descricao
FROM registro_perda rp
WHERE CAST(rp.criado_em AS DATE) = CAST(GETDATE() AS DATE);
GO

PRINT 'View vw_perdas_hoje criada';
GO

-- View: Resumo de perdas por tipo (mês atual)
IF EXISTS (SELECT * FROM sys.views WHERE name = 'vw_perdas_por_tipo_mes')
    DROP VIEW vw_perdas_por_tipo_mes;
GO

CREATE VIEW vw_perdas_por_tipo_mes AS
SELECT 
    tipo,
    CASE tipo
        WHEN 1 THEN 'Cancelamento Comanda'
        WHEN 2 THEN 'Cancelamento Item'
        WHEN 3 THEN 'Produto Estragado'
        WHEN 4 THEN 'Produto Quebrado'
        WHEN 5 THEN 'Devolução Cliente'
        WHEN 6 THEN 'Erro Operacional'
        WHEN 7 THEN 'Desconto'
        WHEN 8 THEN 'Cortesia'
        ELSE 'Outros'
    END AS tipo_descricao,
    COUNT(*) AS quantidade,
    SUM(valor) AS valor_total,
    AVG(valor) AS valor_medio
FROM registro_perda
WHERE YEAR(criado_em) = YEAR(GETDATE())
  AND MONTH(criado_em) = MONTH(GETDATE())
  AND status IN (2, 4) -- Aprovado ou Processado
GROUP BY tipo;
GO

PRINT 'View vw_perdas_por_tipo_mes criada';
GO

-- View: Resumo de perdas por operador (mês atual)
IF EXISTS (SELECT * FROM sys.views WHERE name = 'vw_perdas_por_operador_mes')
    DROP VIEW vw_perdas_por_operador_mes;
GO

CREATE VIEW vw_perdas_por_operador_mes AS
SELECT 
    usuario_registro_id,
    nome_usuario_registro,
    COUNT(*) AS quantidade,
    SUM(valor) AS valor_total,
    AVG(valor) AS valor_medio
FROM registro_perda
WHERE YEAR(criado_em) = YEAR(GETDATE())
  AND MONTH(criado_em) = MONTH(GETDATE())
  AND status IN (2, 4) -- Aprovado ou Processado
GROUP BY usuario_registro_id, nome_usuario_registro;
GO

PRINT 'View vw_perdas_por_operador_mes criada';
GO

-- =============================================
-- Stored Procedure para relatório de perdas
-- =============================================

IF EXISTS (SELECT * FROM sys.procedures WHERE name = 'sp_relatorio_perdas')
    DROP PROCEDURE sp_relatorio_perdas;
GO

CREATE PROCEDURE sp_relatorio_perdas
    @DataInicio DATE = NULL,
    @DataFim DATE = NULL,
    @Tipo INT = NULL,
    @Status INT = NULL,
    @UsuarioId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    -- Defaults para período
    IF @DataInicio IS NULL SET @DataInicio = DATEADD(DAY, -30, GETDATE());
    IF @DataFim IS NULL SET @DataFim = GETDATE();
    
    -- Resultado principal
    SELECT 
        rp.*,
        CASE rp.tipo
            WHEN 1 THEN 'Cancelamento Comanda'
            WHEN 2 THEN 'Cancelamento Item'
            WHEN 3 THEN 'Produto Estragado'
            WHEN 4 THEN 'Produto Quebrado'
            WHEN 5 THEN 'Devolução Cliente'
            WHEN 6 THEN 'Erro Operacional'
            WHEN 7 THEN 'Desconto'
            WHEN 8 THEN 'Cortesia'
            ELSE 'Outros'
        END AS tipo_descricao,
        CASE rp.status
            WHEN 1 THEN 'Pendente'
            WHEN 2 THEN 'Aprovado'
            WHEN 3 THEN 'Rejeitado'
            WHEN 4 THEN 'Processado'
            ELSE 'Desconhecido'
        END AS status_descricao
    FROM registro_perda rp
    WHERE CAST(rp.criado_em AS DATE) BETWEEN @DataInicio AND @DataFim
      AND (@Tipo IS NULL OR rp.tipo = @Tipo)
      AND (@Status IS NULL OR rp.status = @Status)
      AND (@UsuarioId IS NULL OR rp.usuario_registro_id = @UsuarioId)
    ORDER BY rp.criado_em DESC;
    
    -- Resumo
    SELECT 
        COUNT(*) AS total_registros,
        SUM(valor) AS valor_total,
        AVG(valor) AS valor_medio,
        COUNT(CASE WHEN status = 1 THEN 1 END) AS pendentes,
        COUNT(CASE WHEN status = 2 THEN 1 END) AS aprovados,
        COUNT(CASE WHEN status = 3 THEN 1 END) AS rejeitados
    FROM registro_perda rp
    WHERE CAST(rp.criado_em AS DATE) BETWEEN @DataInicio AND @DataFim
      AND (@Tipo IS NULL OR rp.tipo = @Tipo)
      AND (@Status IS NULL OR rp.status = @Status)
      AND (@UsuarioId IS NULL OR rp.usuario_registro_id = @UsuarioId);
END
GO

PRINT 'Stored Procedure sp_relatorio_perdas criada';
GO

PRINT '=== Script de Perdas e Cancelamentos executado com sucesso ===';
