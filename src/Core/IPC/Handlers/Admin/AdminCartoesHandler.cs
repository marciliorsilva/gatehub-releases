using comandasXml.IPC;
using comandasXml.Services;
using System.Data.SqlClient;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Admin
{
    internal static class AdminCartoesSchema
    {
        public const int AdminCartaoLimit = 150;

        public static async Task EnsureAtivoColumnAsync(SqlConnection connection)
        {
            string checkAtivoSql = @"
                SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_NAME = 'cartao_fisico' AND COLUMN_NAME = 'ativo'";
            using var checkAtivoCmd = new SqlCommand(checkAtivoSql, connection);
            var hasAtivoColumn = (int)await checkAtivoCmd.ExecuteScalarAsync() > 0;

            if (hasAtivoColumn)
            {
                return;
            }

            string addAtivoSql = @"
                ALTER TABLE cartao_fisico ADD ativo BIT NOT NULL DEFAULT 1";
            using var addAtivoCmd = new SqlCommand(addAtivoSql, connection);
            await addAtivoCmd.ExecuteNonQueryAsync();
        }

        public static async Task<int> CountActiveCartoesAsync(SqlConnection connection)
        {
            string checkAtivoSql = @"
                SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_NAME = 'cartao_fisico' AND COLUMN_NAME = 'ativo'";
            using var checkAtivoCmd = new SqlCommand(checkAtivoSql, connection);
            bool hasAtivoColumn = (int)await checkAtivoCmd.ExecuteScalarAsync() > 0;

            string countSql = hasAtivoColumn
                ? "SELECT COUNT(*) FROM cartao_fisico WHERE ativo = 1"
                : "SELECT COUNT(*) FROM cartao_fisico";
            using var countCmd = new SqlCommand(countSql, connection);
            return (int)await countCmd.ExecuteScalarAsync();
        }
    }

    /// <summary>
    /// Handler para operacoes CRUD de Cartoes Fisicos
    /// </summary>
    public class AdminCartoesHandler : IIPCHandler
    {
        public string ActionName => "admin-listar-cartoes";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[AdminCartoesHandler] Iniciando listagem de cartoes...");
                var cartoes = new List<object>();
                
                var connString = DatabaseConnectionManager.Instance.GetConnectionString();
                Console.WriteLine($"[AdminCartoesHandler] ConnectionString: {connString.Substring(0, Math.Min(50, connString.Length))}...");
                
                using var connection = new SqlConnection(connString);
                await connection.OpenAsync();
                Console.WriteLine("[AdminCartoesHandler] Conexao aberta com sucesso");

                // Verificar se a coluna ativo existe
                string checkColumnSql = @"
                    SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS 
                    WHERE TABLE_NAME = 'cartao_fisico' AND COLUMN_NAME = 'ativo'";
                using var checkCmd = new SqlCommand(checkColumnSql, connection);
                bool hasAtivoColumn = (int)await checkCmd.ExecuteScalarAsync() > 0;
                Console.WriteLine($"[AdminCartoesHandler] Coluna 'ativo' existe: {hasAtivoColumn}");

                string sql = hasAtivoColumn 
                    ? @"
                        SELECT 
                            cf.id,
                            cf.numero_cartao AS numeroCartao,
                            cf.codigo_barras AS codigoBarras,
                            cf.descricao,
                            cf.disponivel,
                            cf.ativo,
                            cf.criado_em AS criadoEm,
                            cf.atualizado_em AS atualizadoEm,
                            CASE WHEN EXISTS (
                                SELECT 1 FROM comanda c 
                                WHERE cf.comanda_id = c.id 
                                AND c.status_atual = 'BLOQUEADA'
                            ) THEN 1 ELSE 0 END AS emUso
                        FROM cartao_fisico cf
                        WHERE cf.ativo = 1
                        ORDER BY cf.numero_cartao"
                    : @"
                        SELECT 
                            cf.id,
                            cf.numero_cartao AS numeroCartao,
                            cf.codigo_barras AS codigoBarras,
                            cf.descricao,
                            cf.disponivel,
                            1 AS ativo,
                            cf.criado_em AS criadoEm,
                            cf.atualizado_em AS atualizadoEm,
                            CASE WHEN EXISTS (
                                SELECT 1 FROM comanda c 
                                WHERE cf.comanda_id = c.id 
                                AND c.status_atual = 'BLOQUEADA'
                            ) THEN 1 ELSE 0 END AS emUso
                        FROM cartao_fisico cf
                        ORDER BY cf.numero_cartao";

                using var command = new SqlCommand(sql, connection);
                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    // Helper para converter INT ou BIT para bool
                    bool GetBoolValue(int index)
                    {
                        if (reader.IsDBNull(index)) return true;
                        var value = reader.GetValue(index);
                        if (value is bool b) return b;
                        if (value is int i) return i != 0;
                        if (value is short s) return s != 0;
                        if (value is byte bt) return bt != 0;
                        return Convert.ToBoolean(value);
                    }

                    cartoes.Add(new
                    {
                        id = reader.GetInt32(0),
                        numeroCartao = reader.GetInt32(1),
                        codigoBarras = reader.IsDBNull(2) ? "" : reader.GetString(2),
                        descricao = reader.IsDBNull(3) ? null : reader.GetString(3),
                        disponivel = GetBoolValue(4),
                        ativo = GetBoolValue(5),
                        criadoEm = reader.GetDateTime(6).ToString("o"),
                        atualizadoEm = reader.IsDBNull(7) ? null : reader.GetDateTime(7).ToString("o"),
                        emUso = GetBoolValue(8)
                    });
                }
                
                Console.WriteLine($"[AdminCartoesHandler] Total de cartoes encontrados: {cartoes.Count}");

                return IPCResponse.CreateSuccess(new { cartoes }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminCartoesHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }

    public class AdminCriarCartaoHandler : IIPCHandler
    {
        private readonly AuthenticationService _authService;
        public string ActionName => "admin-criar-cartao";

        public AdminCriarCartaoHandler(DatabaseConfigService configService)
        {
            _authService = new AuthenticationService(configService);
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var payload = (JsonElement)message.Data!;
                int numeroCartao = payload.GetProperty("numeroCartao").GetInt32();
                string? descricao = payload.TryGetProperty("descricao", out var d) ? d.GetString() : null;
                string? currentUsername = payload.TryGetProperty("currentUsername", out var cu) ? cu.GetString() : null;
                string? currentPassword = payload.TryGetProperty("currentPassword", out var cp) ? cp.GetString() : null;

                if (string.IsNullOrWhiteSpace(currentUsername) || string.IsNullOrWhiteSpace(currentPassword))
                    return IPCResponse.CreateError("Usuário atual não autenticado para criar cartões.", message.RequestId);

                var (authSuccess, authMessage, currentUser) = await _authService.AuthenticateAsync(currentUsername, currentPassword);
                if (!authSuccess || currentUser == null)
                    return IPCResponse.CreateError(authMessage, message.RequestId);

                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();

                // Verificar se a coluna ativo existe
                string checkAtivoSql = @"
                    SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS 
                    WHERE TABLE_NAME = 'cartao_fisico' AND COLUMN_NAME = 'ativo'";
                using var checkAtivoCmd = new SqlCommand(checkAtivoSql, connection);
                bool hasAtivoColumn = (int)await checkAtivoCmd.ExecuteScalarAsync() > 0;

                // Verificar se ja existe. Se o cartao foi excluido logicamente, reativamos para
                // manter historico/metricas e permitir recriacao pelo administrador.
                string checkSql = hasAtivoColumn
                    ? "SELECT TOP 1 id, ativo FROM cartao_fisico WHERE numero_cartao = @numero"
                    : "SELECT TOP 1 id, 1 AS ativo FROM cartao_fisico WHERE numero_cartao = @numero";
                using var checkCmd = new SqlCommand(checkSql, connection);
                checkCmd.Parameters.AddWithValue("@numero", numeroCartao);
                using var existingReader = await checkCmd.ExecuteReaderAsync();
                if (await existingReader.ReadAsync())
                {
                    var existingId = existingReader.GetInt32(0);
                    var existingAtivo = existingReader.GetBoolean(1);
                    await existingReader.CloseAsync();

                    if (hasAtivoColumn && !existingAtivo)
                    {
                        var activeCartoes = await AdminCartoesSchema.CountActiveCartoesAsync(connection);
                        if (!currentUser.IsAdminMaster && activeCartoes + 1 > AdminCartoesSchema.AdminCartaoLimit)
                        {
                            return IPCResponse.CreateError(
                                $"O usuário admin pode manter no máximo {AdminCartoesSchema.AdminCartaoLimit} cartões físicos ativos. Entre em contato com o suporte para ampliar esse limite.",
                                message.RequestId);
                        }

                        string reactivateSql = @"
                            UPDATE cartao_fisico
                            SET ativo = 1,
                                disponivel = 1,
                                descricao = @descricao,
                                atualizado_em = GETDATE()
                            WHERE id = @id";
                        using var reactivateCmd = new SqlCommand(reactivateSql, connection);
                        reactivateCmd.Parameters.AddWithValue("@id", existingId);
                        reactivateCmd.Parameters.AddWithValue("@descricao", (object?)descricao ?? DBNull.Value);
                        await reactivateCmd.ExecuteNonQueryAsync();

                        return IPCResponse.CreateSuccess(new {
                            cartao = new {
                                id = existingId,
                                numeroCartao,
                                codigoBarras = $"MHA{numeroCartao:D3}",
                                descricao,
                                disponivel = true,
                                ativo = true,
                                criadoEm = DateTime.Now.ToString("o"),
                                emUso = false
                            }
                        }, message.RequestId);
                    }

                    return IPCResponse.CreateError($"Cartao #{numeroCartao} ja existe", message.RequestId);
                }
                await existingReader.CloseAsync();

                var currentActiveCartoes = await AdminCartoesSchema.CountActiveCartoesAsync(connection);
                if (!currentUser.IsAdminMaster && currentActiveCartoes + 1 > AdminCartoesSchema.AdminCartaoLimit)
                {
                    return IPCResponse.CreateError(
                        $"O usuário admin pode manter no máximo {AdminCartoesSchema.AdminCartaoLimit} cartões físicos ativos. Entre em contato com o suporte para ampliar esse limite.",
                        message.RequestId);
                }

                // Verificar se comanda_id  obrigatrio
                string checkComandaIdSql = @"
                    SELECT IS_NULLABLE FROM INFORMATION_SCHEMA.COLUMNS 
                    WHERE TABLE_NAME = 'cartao_fisico' AND COLUMN_NAME = 'comanda_id'";
                using var checkComandaIdCmd = new SqlCommand(checkComandaIdSql, connection);
                var isNullable = await checkComandaIdCmd.ExecuteScalarAsync();
                bool comandaIdRequired = isNullable != null && isNullable.ToString() == "NO";

                // Inserir
                string codigoBarras = $"MHA{numeroCartao:D3}";
                string insertSql;
                
                if (comandaIdRequired)
                {
                    // Precisa criar uma comanda primeiro ou usar uma existente
                    // Criar comanda (tipo_origem: 1=CARTÃO, 2=MESA, 3=QRCODE)
                    string createComandaSql = @"
                        INSERT INTO comanda (numero, status_atual, tipo_origem, origem_id, criado_em)
                        OUTPUT INSERTED.id
                        VALUES (@numero, 'LIBERADA', 1, 0, GETDATE())";
                    using var createComandaCmd = new SqlCommand(createComandaSql, connection);
                    createComandaCmd.Parameters.AddWithValue("@numero", numeroCartao);
                    var comandaId = (int)await createComandaCmd.ExecuteScalarAsync();

                    insertSql = hasAtivoColumn
                        ? @"INSERT INTO cartao_fisico (numero_cartao, codigo_barras, descricao, disponivel, ativo, comanda_id, criado_em)
                            OUTPUT INSERTED.id
                            VALUES (@numero, @codigo, @descricao, 1, 1, @comandaId, GETDATE())"
                        : @"INSERT INTO cartao_fisico (numero_cartao, codigo_barras, descricao, disponivel, comanda_id, criado_em)
                            OUTPUT INSERTED.id
                            VALUES (@numero, @codigo, @descricao, 1, @comandaId, GETDATE())";

                    using var insertCmd = new SqlCommand(insertSql, connection);
                    insertCmd.Parameters.AddWithValue("@numero", numeroCartao);
                    insertCmd.Parameters.AddWithValue("@codigo", codigoBarras);
                    insertCmd.Parameters.AddWithValue("@descricao", (object?)descricao ?? DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@comandaId", comandaId);

                    var id = (int)await insertCmd.ExecuteScalarAsync();

                    // Atualizar origem_id na comanda
                    string updateComandaSql = "UPDATE comanda SET origem_id = @origemId WHERE id = @comandaId";
                    using var updateComandaCmd = new SqlCommand(updateComandaSql, connection);
                    updateComandaCmd.Parameters.AddWithValue("@origemId", id);
                    updateComandaCmd.Parameters.AddWithValue("@comandaId", comandaId);
                    await updateComandaCmd.ExecuteNonQueryAsync();

                    return IPCResponse.CreateSuccess(new { 
                        cartao = new {
                            id,
                            numeroCartao,
                            codigoBarras,
                            descricao,
                            disponivel = true,
                            ativo = true,
                            criadoEm = DateTime.Now.ToString("o"),
                            emUso = false
                        }
                    }, message.RequestId);
                }
                else
                {
                    // comanda_id  opcional
                    insertSql = hasAtivoColumn
                        ? @"INSERT INTO cartao_fisico (numero_cartao, codigo_barras, descricao, disponivel, ativo, criado_em)
                            OUTPUT INSERTED.id
                            VALUES (@numero, @codigo, @descricao, 1, 1, GETDATE())"
                        : @"INSERT INTO cartao_fisico (numero_cartao, codigo_barras, descricao, disponivel, criado_em)
                            OUTPUT INSERTED.id
                            VALUES (@numero, @codigo, @descricao, 1, GETDATE())";

                    using var insertCmd = new SqlCommand(insertSql, connection);
                    insertCmd.Parameters.AddWithValue("@numero", numeroCartao);
                    insertCmd.Parameters.AddWithValue("@codigo", codigoBarras);
                    insertCmd.Parameters.AddWithValue("@descricao", (object?)descricao ?? DBNull.Value);

                    var id = (int)await insertCmd.ExecuteScalarAsync();

                    return IPCResponse.CreateSuccess(new { 
                        cartao = new {
                            id,
                            numeroCartao,
                            codigoBarras,
                            descricao,
                            disponivel = true,
                            ativo = true,
                            criadoEm = DateTime.Now.ToString("o"),
                            emUso = false
                        }
                    }, message.RequestId);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminCriarCartaoHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }

    public class AdminCriarCartoesLoteHandler : IIPCHandler
    {
        private readonly AuthenticationService _authService;
        public string ActionName => "admin-criar-cartoes-lote";

        public AdminCriarCartoesLoteHandler(DatabaseConfigService configService)
        {
            _authService = new AuthenticationService(configService);
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var payload = (JsonElement)message.Data!;
                int inicio = payload.GetProperty("inicio").GetInt32();
                int fim = payload.GetProperty("fim").GetInt32();
                string? prefixo = payload.TryGetProperty("prefixoDescricao", out var p) ? p.GetString() : null;
                string? currentUsername = payload.TryGetProperty("currentUsername", out var cu) ? cu.GetString() : null;
                string? currentPassword = payload.TryGetProperty("currentPassword", out var cp) ? cp.GetString() : null;

                if (inicio > fim)
                    return IPCResponse.CreateError("Inicio deve ser menor que fim", message.RequestId);

                if (fim - inicio > 100)
                    return IPCResponse.CreateError("Maximo de 100 cartoes por lote", message.RequestId);

                if (string.IsNullOrWhiteSpace(currentUsername) || string.IsNullOrWhiteSpace(currentPassword))
                    return IPCResponse.CreateError("Usuário atual não autenticado para criar cartões.", message.RequestId);

                var (authSuccess, authMessage, currentUser) = await _authService.AuthenticateAsync(currentUsername, currentPassword);
                if (!authSuccess || currentUser == null)
                    return IPCResponse.CreateError(authMessage, message.RequestId);

                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();

                // Verificar se a coluna ativo existe
                string checkAtivoSql = @"
                    SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS 
                    WHERE TABLE_NAME = 'cartao_fisico' AND COLUMN_NAME = 'ativo'";
                using var checkAtivoCmd = new SqlCommand(checkAtivoSql, connection);
                bool hasAtivoColumn = (int)await checkAtivoCmd.ExecuteScalarAsync() > 0;

                // Verificar se comanda_id  obrigatrio
                string checkComandaIdSql = @"
                    SELECT IS_NULLABLE FROM INFORMATION_SCHEMA.COLUMNS 
                    WHERE TABLE_NAME = 'cartao_fisico' AND COLUMN_NAME = 'comanda_id'";
                using var checkComandaIdCmd = new SqlCommand(checkComandaIdSql, connection);
                var isNullable = await checkComandaIdCmd.ExecuteScalarAsync();
                bool comandaIdRequired = isNullable != null && isNullable.ToString() == "NO";

                var cartoesCriados = new List<object>();
                int cartoesIgnorados = 0;
                if (!currentUser.IsAdminMaster)
                {
                    var activeCartoes = await AdminCartoesSchema.CountActiveCartoesAsync(connection);
                    var numeros = Enumerable.Range(inicio, fim - inicio + 1).ToList();
                    var placeholders = string.Join(", ", numeros.Select((_, index) => $"@numero{index}"));
                    string projectedSql = hasAtivoColumn
                        ? $@"SELECT numero_cartao, ativo FROM cartao_fisico WHERE numero_cartao IN ({placeholders})"
                        : $@"SELECT numero_cartao, CAST(1 AS bit) AS ativo FROM cartao_fisico WHERE numero_cartao IN ({placeholders})";

                    using var projectedCmd = new SqlCommand(projectedSql, connection);
                    for (int index = 0; index < numeros.Count; index++)
                    {
                        projectedCmd.Parameters.AddWithValue($"@numero{index}", numeros[index]);
                    }

                    var existingNumbers = new Dictionary<int, bool>();
                    using (var projectedReader = await projectedCmd.ExecuteReaderAsync())
                    {
                        while (await projectedReader.ReadAsync())
                        {
                            existingNumbers[projectedReader.GetInt32(0)] = projectedReader.GetBoolean(1);
                        }
                    }

                    var additionalActiveNeeded = numeros.Count(numero => !existingNumbers.TryGetValue(numero, out var ativo) || !ativo);
                    if (activeCartoes + additionalActiveNeeded > AdminCartoesSchema.AdminCartaoLimit)
                    {
                        return IPCResponse.CreateError(
                            $"O usuário admin pode manter no máximo {AdminCartoesSchema.AdminCartaoLimit} cartões físicos ativos. Reduza o lote ou entre em contato com o suporte para ampliar esse limite.",
                            message.RequestId);
                    }
                }

                for (int num = inicio; num <= fim; num++)
                {
                    // Verificar se existe. Cartoes inativos sao reativados para preservar historico.
                    string checkSql = hasAtivoColumn
                        ? "SELECT TOP 1 id, ativo FROM cartao_fisico WHERE numero_cartao = @numero"
                        : "SELECT TOP 1 id, 1 AS ativo FROM cartao_fisico WHERE numero_cartao = @numero";
                    using var checkCmd = new SqlCommand(checkSql, connection);
                    checkCmd.Parameters.AddWithValue("@numero", num);
                    string codigoBarras = $"MHA{num:D3}";
                    string descricao = string.IsNullOrEmpty(prefixo) ? $"Cartao {num:D3}" : $"{prefixo} {num:D3}";
                    using var existingReader = await checkCmd.ExecuteReaderAsync();
                    if (await existingReader.ReadAsync())
                    {
                        var existingId = existingReader.GetInt32(0);
                        var existingAtivo = existingReader.GetBoolean(1);
                        await existingReader.CloseAsync();

                        if (!hasAtivoColumn || existingAtivo)
                        {
                            cartoesIgnorados++;
                            continue;
                        }

                        string reactivateSql = @"
                            UPDATE cartao_fisico
                            SET ativo = 1,
                                disponivel = 1,
                                descricao = @descricao,
                                atualizado_em = GETDATE()
                            WHERE id = @id";
                        using var reactivateCmd = new SqlCommand(reactivateSql, connection);
                        reactivateCmd.Parameters.AddWithValue("@id", existingId);
                        reactivateCmd.Parameters.AddWithValue("@descricao", descricao);
                        await reactivateCmd.ExecuteNonQueryAsync();

                        cartoesCriados.Add(new
                        {
                            id = existingId,
                            numeroCartao = num,
                            codigoBarras,
                            descricao,
                            disponivel = true,
                            ativo = true
                        });

                        continue;
                    }
                    await existingReader.CloseAsync();

                    int? comandaId = null;

                    // Se comanda_id  obrigatrio, criar uma comanda primeiro
                    if (comandaIdRequired)
                    {
                        // tipo_origem: 1=CARTÃO, 2=MESA, 3=QRCODE
                        string createComandaSql = @"
                            INSERT INTO comanda (numero, status_atual, tipo_origem, origem_id, criado_em)
                            OUTPUT INSERTED.id
                            VALUES (@numero, 'LIBERADA', 1, 0, GETDATE())";
                        using var createComandaCmd = new SqlCommand(createComandaSql, connection);
                        createComandaCmd.Parameters.AddWithValue("@numero", num);
                        comandaId = (int)await createComandaCmd.ExecuteScalarAsync();
                    }

                    string insertSql;
                    if (comandaIdRequired)
                    {
                        insertSql = hasAtivoColumn
                            ? @"INSERT INTO cartao_fisico (numero_cartao, codigo_barras, descricao, disponivel, ativo, comanda_id, criado_em)
                                OUTPUT INSERTED.id
                                VALUES (@numero, @codigo, @descricao, 1, 1, @comandaId, GETDATE())"
                            : @"INSERT INTO cartao_fisico (numero_cartao, codigo_barras, descricao, disponivel, comanda_id, criado_em)
                                OUTPUT INSERTED.id
                                VALUES (@numero, @codigo, @descricao, 1, @comandaId, GETDATE())";
                    }
                    else
                    {
                        insertSql = hasAtivoColumn
                            ? @"INSERT INTO cartao_fisico (numero_cartao, codigo_barras, descricao, disponivel, ativo, criado_em)
                                OUTPUT INSERTED.id
                                VALUES (@numero, @codigo, @descricao, 1, 1, GETDATE())"
                            : @"INSERT INTO cartao_fisico (numero_cartao, codigo_barras, descricao, disponivel, criado_em)
                                OUTPUT INSERTED.id
                                VALUES (@numero, @codigo, @descricao, 1, GETDATE())";
                    }

                    using var insertCmd = new SqlCommand(insertSql, connection);
                    insertCmd.Parameters.AddWithValue("@numero", num);
                    insertCmd.Parameters.AddWithValue("@codigo", codigoBarras);
                    insertCmd.Parameters.AddWithValue("@descricao", descricao);
                    if (comandaIdRequired && comandaId.HasValue)
                    {
                        insertCmd.Parameters.AddWithValue("@comandaId", comandaId.Value);
                    }

                    var id = (int)await insertCmd.ExecuteScalarAsync();

                    // Atualizar origem_id na comanda se foi criada
                    if (comandaIdRequired && comandaId.HasValue)
                    {
                        string updateComandaSql = "UPDATE comanda SET origem_id = @origemId WHERE id = @comandaId";
                        using var updateComandaCmd = new SqlCommand(updateComandaSql, connection);
                        updateComandaCmd.Parameters.AddWithValue("@origemId", id);
                        updateComandaCmd.Parameters.AddWithValue("@comandaId", comandaId.Value);
                        await updateComandaCmd.ExecuteNonQueryAsync();
                    }

                    cartoesCriados.Add(new
                    {
                        id,
                        numeroCartao = num,
                        codigoBarras,
                        descricao,
                        disponivel = true,
                        ativo = true
                    });
                }

                if (cartoesCriados.Count == 0)
                {
                    var mensagem = cartoesIgnorados > 0
                        ? "Nenhum cartão novo foi criado. Os números informados já estão cadastrados e ativos."
                        : "Nenhum cartão foi criado para o intervalo informado.";
                    return IPCResponse.CreateError(mensagem, message.RequestId);
                }

                return IPCResponse.CreateSuccess(new { 
                    total = cartoesCriados.Count, 
                    ignorados = cartoesIgnorados,
                    cartoes = cartoesCriados 
                }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminCriarCartoesLoteHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }

    public class AdminAlternarCartaoHandler : IIPCHandler
    {
        public string ActionName => "admin-alternar-cartao";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var payload = (JsonElement)message.Data!;
                int id = payload.GetProperty("id").GetInt32();

                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();

                // Verificar se a coluna ativo existe
                string checkAtivoSql = @"
                    SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS 
                    WHERE TABLE_NAME = 'cartao_fisico' AND COLUMN_NAME = 'ativo'";
                using var checkAtivoCmd = new SqlCommand(checkAtivoSql, connection);
                bool hasAtivoColumn = (int)await checkAtivoCmd.ExecuteScalarAsync() > 0;

                if (hasAtivoColumn)
                {
                    string updateSql = @"
                        UPDATE cartao_fisico 
                        SET disponivel = CASE WHEN ativo = 1 THEN 0 ELSE 1 END,
                            ativo = CASE WHEN ativo = 1 THEN 0 ELSE 1 END,
                            atualizado_em = GETDATE()
                        WHERE id = @id";

                    using var updateCmd = new SqlCommand(updateSql, connection);
                    updateCmd.Parameters.AddWithValue("@id", id);
                    await updateCmd.ExecuteNonQueryAsync();
                }
                else
                {
                    // Se não tem ativo, alternar disponivel
                    string updateSql = @"
                        UPDATE cartao_fisico 
                        SET disponivel = CASE WHEN disponivel = 1 THEN 0 ELSE 1 END,
                            atualizado_em = GETDATE()
                        WHERE id = @id";

                    using var updateCmd = new SqlCommand(updateSql, connection);
                    updateCmd.Parameters.AddWithValue("@id", id);
                    await updateCmd.ExecuteNonQueryAsync();
                }

                // Buscar cartao atualizado
                string selectSql = hasAtivoColumn
                    ? @"SELECT id, numero_cartao, codigo_barras, descricao, disponivel, ativo, criado_em, atualizado_em
                        FROM cartao_fisico WHERE id = @id"
                    : @"SELECT id, numero_cartao, codigo_barras, descricao, disponivel, 1 as ativo, criado_em, atualizado_em
                        FROM cartao_fisico WHERE id = @id";

                using var selectCmd = new SqlCommand(selectSql, connection);
                selectCmd.Parameters.AddWithValue("@id", id);
                using var reader = await selectCmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    var cartao = new
                    {
                        id = reader.GetInt32(0),
                        numeroCartao = reader.GetInt32(1),
                        codigoBarras = reader.IsDBNull(2) ? "" : reader.GetString(2),
                        descricao = reader.IsDBNull(3) ? null : reader.GetString(3),
                        disponivel = reader.GetBoolean(4),
                        ativo = hasAtivoColumn ? reader.GetBoolean(5) : reader.GetBoolean(4),
                        criadoEm = reader.GetDateTime(6).ToString("o"),
                        atualizadoEm = reader.IsDBNull(7) ? null : reader.GetDateTime(7).ToString("o")
                    };
                    return IPCResponse.CreateSuccess(new { cartao }, message.RequestId);
                }

                return IPCResponse.CreateError("Cartao nao encontrado", message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminAlternarCartaoHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }

    public class AdminDeletarCartaoHandler : IIPCHandler
    {
        public string ActionName => "admin-deletar-cartao";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var payload = (JsonElement)message.Data!;
                int id = payload.GetProperty("id").GetInt32();

                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();
                await AdminCartoesSchema.EnsureAtivoColumnAsync(connection);

                // Exclusao logica: preserva historico e metricas do dashboard.
                string checkSql = @"
                    SELECT COUNT(*)
                    FROM cartao_fisico cf
                    INNER JOIN comanda c ON cf.comanda_id = c.id
                    WHERE cf.id = @id AND c.status_atual = 'BLOQUEADA'";
                using var checkCmd = new SqlCommand(checkSql, connection);
                checkCmd.Parameters.AddWithValue("@id", id);
                var emUso = (int)await checkCmd.ExecuteScalarAsync() > 0;

                if (emUso)
                    return IPCResponse.CreateError("Nao e possivel excluir cartao em uso. Libere a comanda antes.", message.RequestId);

                string deleteSql = @"
                    UPDATE cartao_fisico
                    SET ativo = 0,
                        disponivel = 0,
                        atualizado_em = GETDATE()
                    WHERE id = @id";
                using var deleteCmd = new SqlCommand(deleteSql, connection);
                deleteCmd.Parameters.AddWithValue("@id", id);
                var affected = await deleteCmd.ExecuteNonQueryAsync();

                return IPCResponse.CreateSuccess(new { success = affected > 0, preservaMetricas = true }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminDeletarCartaoHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }

    public class AdminDeletarTodosCartoesHandler : IIPCHandler
    {
        public string ActionName => "admin-deletar-todos-cartoes";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();
                await AdminCartoesSchema.EnsureAtivoColumnAsync(connection);

                string emUsoSql = @"
                    SELECT COUNT(*)
                    FROM cartao_fisico cf
                    INNER JOIN comanda c ON cf.comanda_id = c.id
                    WHERE cf.ativo = 1 AND c.status_atual = 'BLOQUEADA'";
                using var emUsoCmd = new SqlCommand(emUsoSql, connection);
                var emUso = (int)await emUsoCmd.ExecuteScalarAsync();

                if (emUso > 0)
                {
                    return IPCResponse.CreateError(
                        $"Existem {emUso} cartao(oes) em uso. Libere as comandas antes de excluir todos.",
                        message.RequestId);
                }

                string deleteSql = @"
                    UPDATE cartao_fisico
                    SET ativo = 0,
                        disponivel = 0,
                        atualizado_em = GETDATE()
                    WHERE ativo = 1";
                using var deleteCmd = new SqlCommand(deleteSql, connection);
                var total = await deleteCmd.ExecuteNonQueryAsync();

                return IPCResponse.CreateSuccess(new { success = true, total, preservaMetricas = true }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminDeletarTodosCartoesHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }
}
