using comandasXml.IPC;
using comandasXml.Services;
using System.Data.SqlClient;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Admin
{
    /// <summary>
    /// Handler para operacoes CRUD de QR Codes
    /// </summary>
    public class AdminQrCodesHandler : IIPCHandler
    {
        public string ActionName => "admin-listar-qrcodes";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[AdminQrCodesHandler] Iniciando listagem de QR Codes...");
                var qrCodes = new List<object>();

                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();
                Console.WriteLine("[AdminQrCodesHandler] Conexao aberta com sucesso");

                string sql = @"
                    SELECT 
                        q.id,
                        q.codigo_unico AS codigoUnico,
                        q.token_sessao AS tokenSessao,
                        q.tipo,
                        q.mesa_id AS mesaId,
                        q.url_acesso AS urlAcesso,
                        q.expira_em AS expiraEm,
                        q.uúltimo_escaneamento AS uúltimoEscaneamento,
                        q.total_escaneamentos AS totalEscaneamentos,
                        q.ativo,
                        q.uso_unico AS usoUnico,
                        q.descricao,
                        q.criado_em AS criadoEm,
                        m.identificador AS mesaIdentificador
                    FROM qr_code q
                    LEFT JOIN mesa m ON m.id = q.mesa_id
                    ORDER BY q.criado_em DESC";

                using var command = new SqlCommand(sql, connection);
                using var reader = await command.ExecuteReaderAsync();

                // Helper para converter INT ou BIT para bool
                bool GetBoolValue(int index)
                {
                    if (reader.IsDBNull(index)) return false;
                    var value = reader.GetValue(index);
                    if (value is bool b) return b;
                    if (value is int i) return i != 0;
                    if (value is short s) return s != 0;
                    if (value is byte bt) return bt != 0;
                    return Convert.ToBoolean(value);
                }

                while (await reader.ReadAsync())
                {
                    qrCodes.Add(new
                    {
                        id = reader.GetInt32(0),
                        codigoUnico = reader.IsDBNull(1) ? "" : reader.GetString(1),
                        tokenSessao = reader.IsDBNull(2) ? null : reader.GetString(2),
                        tipo = reader.IsDBNull(3) ? 2 : reader.GetInt32(3),
                        tipoDescricao = reader.IsDBNull(3) ? "AVULSO" : (reader.GetInt32(3) == 1 ? "MESA" : "AVULSO"),
                        mesaId = reader.IsDBNull(4) ? (int?)null : reader.GetInt32(4),
                        urlAcesso = reader.IsDBNull(5) ? null : reader.GetString(5),
                        expiraEm = reader.IsDBNull(6) ? null : reader.GetDateTime(6).ToString("o"),
                        uúltimoEscaneamento = reader.IsDBNull(7) ? null : reader.GetDateTime(7).ToString("o"),
                        totalEscaneamentos = reader.IsDBNull(8) ? 0 : reader.GetInt32(8),
                        ativo = GetBoolValue(9),
                        usoUnico = GetBoolValue(10),
                        descricao = reader.IsDBNull(11) ? null : reader.GetString(11),
                        criadoEm = reader.GetDateTime(12).ToString("o"),
                        mesaIdentificador = reader.IsDBNull(13) ? null : reader.GetString(13),
                        emUso = false
                    });
                }

                Console.WriteLine($"[AdminQrCodesHandler] Total de QR Codes encontrados: {qrCodes.Count}");
                return IPCResponse.CreateSuccess(new { qrCodes }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminQrCodesHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }

    public class AdminCriarQrCodeHandler : IIPCHandler
    {
        public string ActionName => "admin-criar-qrcode";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[AdminCriarQrCodeHandler] Iniciando criacao de QR Code...");
                var payload = (JsonElement)message.Data!;

                // Tipo: 1 = MESA, 2 = AVULSO
                int tipo = payload.TryGetProperty("tipo", out var t) && t.ValueKind == JsonValueKind.Number ? t.GetInt32() : 2;
                int? mesaId = payload.TryGetProperty("mesaId", out var m) && m.ValueKind == JsonValueKind.Number ? m.GetInt32() : null;
                string? descricao = payload.TryGetProperty("descricao", out var d) && d.ValueKind != JsonValueKind.Null ? d.GetString() : null;
                bool usoUnico = payload.TryGetProperty("usoUnico", out var u) && u.ValueKind == JsonValueKind.True;
                string? expiraEmStr = payload.TryGetProperty("expiraEm", out var e) && e.ValueKind != JsonValueKind.Null ? e.GetString() : null;
                DateTime? expiraEm = string.IsNullOrEmpty(expiraEmStr) ? null : DateTime.Parse(expiraEmStr);

                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();

                // Gerar código nico
                string codigoUnico = $"QR-{Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper()}";
                string tokenSessao = Guid.NewGuid().ToString("N").Substring(0, 16).ToUpper();

                // Verificar se comanda_id  obrigatrio
                string checkComandaIdSql = @"
                    SELECT IS_NULLABLE FROM INFORMATION_SCHEMA.COLUMNS 
                    WHERE TABLE_NAME = 'qr_code' AND COLUMN_NAME = 'comanda_id'";
                using var checkComandaIdCmd = new SqlCommand(checkComandaIdSql, connection);
                var isNullable = await checkComandaIdCmd.ExecuteScalarAsync();
                bool comandaIdRequired = isNullable != null && isNullable.ToString() == "NO";

                int qrCodeId;
                
                if (comandaIdRequired)
                {
                    Console.WriteLine("[AdminCriarQrCodeHandler] comanda_id  obrigatrio, criando comanda primeiro...");
                    
                    // Obter prximo número de comanda disponível
                    string getNextNumeroSql = "SELECT ISNULL(MAX(numero), 0) + 1 FROM comanda";
                    using var getNextNumeroCmd = new SqlCommand(getNextNumeroSql, connection);
                    int proximoNumero = (int)await getNextNumeroCmd.ExecuteScalarAsync();
                    
                    // Usar número nico: 3000 + proximoNumero para QR Codes
                    int numeroComanda = 3000 + proximoNumero;
                    
                    // Criar comanda primeiro (tipo_origem: 1=CARTÃO, 2=MESA, 3=QRCODE)
                    string createComandaSql = @"
                        INSERT INTO comanda (numero, status_atual, tipo_origem, origem_id, criado_em)
                        OUTPUT INSERTED.id
                        VALUES (@numero, 'LIBERADA', 3, 0, GETDATE())";
                    using var createComandaCmd = new SqlCommand(createComandaSql, connection);
                    createComandaCmd.Parameters.AddWithValue("@numero", numeroComanda);
                    var comandaId = (int)await createComandaCmd.ExecuteScalarAsync();
                    
                    Console.WriteLine($"[AdminCriarQrCodeHandler] Comanda #{numeroComanda} criada com id={comandaId}");

                    // Inserir QR Code com comanda_id
                    string insertSql = @"
                        INSERT INTO qr_code (codigo_unico, token_sessao, tipo, mesa_id, descricao, uso_unico, expira_em, ativo, comanda_id, criado_em)
                        OUTPUT INSERTED.id
                        VALUES (@codigoUnico, @tokenSessao, @tipo, @mesaId, @descricao, @usoUnico, @expiraEm, 1, @comandaId, GETDATE())";

                    using var insertCmd = new SqlCommand(insertSql, connection);
                    insertCmd.Parameters.AddWithValue("@codigoUnico", codigoUnico);
                    insertCmd.Parameters.AddWithValue("@tokenSessao", tokenSessao);
                    insertCmd.Parameters.AddWithValue("@tipo", tipo);
                    insertCmd.Parameters.AddWithValue("@mesaId", (object?)mesaId ?? DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@descricao", (object?)descricao ?? DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@usoUnico", usoUnico);
                    insertCmd.Parameters.AddWithValue("@expiraEm", (object?)expiraEm ?? DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@comandaId", comandaId);

                    qrCodeId = (int)await insertCmd.ExecuteScalarAsync();

                    // Atualizar origem_id na comanda
                    string updateComandaSql = "UPDATE comanda SET origem_id = @origemId WHERE id = @comandaId";
                    using var updateComandaCmd = new SqlCommand(updateComandaSql, connection);
                    updateComandaCmd.Parameters.AddWithValue("@origemId", qrCodeId);
                    updateComandaCmd.Parameters.AddWithValue("@comandaId", comandaId);
                    await updateComandaCmd.ExecuteNonQueryAsync();
                }
                else
                {
                    // comanda_id  opcional
                    string insertSql = @"
                        INSERT INTO qr_code (codigo_unico, token_sessao, tipo, mesa_id, descricao, uso_unico, expira_em, ativo, criado_em)
                        OUTPUT INSERTED.id
                        VALUES (@codigoUnico, @tokenSessao, @tipo, @mesaId, @descricao, @usoUnico, @expiraEm, 1, GETDATE())";

                    using var insertCmd = new SqlCommand(insertSql, connection);
                    insertCmd.Parameters.AddWithValue("@codigoUnico", codigoUnico);
                    insertCmd.Parameters.AddWithValue("@tokenSessao", tokenSessao);
                    insertCmd.Parameters.AddWithValue("@tipo", tipo);
                    insertCmd.Parameters.AddWithValue("@mesaId", (object?)mesaId ?? DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@descricao", (object?)descricao ?? DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@usoUnico", usoUnico);
                    insertCmd.Parameters.AddWithValue("@expiraEm", (object?)expiraEm ?? DBNull.Value);

                    qrCodeId = (int)await insertCmd.ExecuteScalarAsync();
                }

                var qrCode = new
                {
                    id = qrCodeId,
                    codigoUnico,
                    tokenSessao,
                    tipo,
                    tipoDescricao = tipo == 1 ? "MESA" : "AVULSO",
                    mesaId,
                    descricao,
                    usoUnico,
                    expiraEm = expiraEm?.ToString("o"),
                    ativo = true,
                    totalEscaneamentos = 0,
                    criadoEm = DateTime.Now.ToString("o"),
                    emUso = false
                };

                Console.WriteLine($"[AdminCriarQrCodeHandler] QR Code '{codigoUnico}' criado com sucesso (id={qrCodeId})");
                return IPCResponse.CreateSuccess(new { qrCode }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminCriarQrCodeHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }

    public class AdminAlternarQrCodeHandler : IIPCHandler
    {
        public string ActionName => "admin-alternar-qrcode";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var payload = (JsonElement)message.Data!;
                int id = payload.GetProperty("id").GetInt32();

                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();

                string updateSql = @"
                    UPDATE qr_code
                    SET ativo = CASE WHEN ativo = 1 THEN 0 ELSE 1 END
                    WHERE id = @id";

                using var updateCmd = new SqlCommand(updateSql, connection);
                updateCmd.Parameters.AddWithValue("@id", id);
                await updateCmd.ExecuteNonQueryAsync();

                // Buscar QR Code atualizado
                string selectSql = @"
                    SELECT id, codigo_unico, ativo, tipo, descricao, criado_em
                    FROM qr_code WHERE id = @id";

                using var selectCmd = new SqlCommand(selectSql, connection);
                selectCmd.Parameters.AddWithValue("@id", id);
                using var reader = await selectCmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    // Helper para converter INT ou BIT para bool
                    bool GetBoolValue(int index)
                    {
                        if (reader.IsDBNull(index)) return false;
                        var value = reader.GetValue(index);
                        if (value is bool b) return b;
                        if (value is int i) return i != 0;
                        if (value is short s) return s != 0;
                        if (value is byte bt) return bt != 0;
                        return Convert.ToBoolean(value);
                    }

                    var qrCode = new
                    {
                        id = reader.GetInt32(0),
                        codigoUnico = reader.IsDBNull(1) ? "" : reader.GetString(1),
                        ativo = GetBoolValue(2),
                        tipo = reader.IsDBNull(3) ? 2 : reader.GetInt32(3),
                        descricao = reader.IsDBNull(4) ? null : reader.GetString(4),
                        criadoEm = reader.GetDateTime(5).ToString("o")
                    };
                    return IPCResponse.CreateSuccess(new { qrCode }, message.RequestId);
                }

                return IPCResponse.CreateError("QR Code nao encontrado", message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminAlternarQrCodeHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }

    public class AdminDeletarQrCodeHandler : IIPCHandler
    {
        public string ActionName => "admin-deletar-qrcode";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var payload = (JsonElement)message.Data!;
                int id = payload.GetProperty("id").GetInt32();

                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();

                string deleteSql = "DELETE FROM qr_code WHERE id = @id";
                using var deleteCmd = new SqlCommand(deleteSql, connection);
                deleteCmd.Parameters.AddWithValue("@id", id);
                await deleteCmd.ExecuteNonQueryAsync();

                return IPCResponse.CreateSuccess(new { success = true }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminDeletarQrCodeHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }

    public class AdminGerarQrCodeLoteHandler : IIPCHandler
    {
        public string ActionName => "admin-gerar-qrcodes-lote";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[AdminGerarQrCodeLoteHandler] Iniciando geracao em lote...");
                var payload = (JsonElement)message.Data!;

                int quantidade = payload.GetProperty("quantidade").GetInt32();
                int tipo = payload.TryGetProperty("tipo", out var t) && t.ValueKind == JsonValueKind.Number ? t.GetInt32() : 2;
                string? prefixoDescricao = payload.TryGetProperty("prefixoDescricao", out var p) && p.ValueKind != JsonValueKind.Null ? p.GetString() : null;

                if (quantidade <= 0 || quantidade > 50)
                    return IPCResponse.CreateError("Quantidade deve ser entre 1 e 50", message.RequestId);

                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();

                // Verificar se comanda_id  obrigatrio
                string checkComandaIdSql = @"
                    SELECT IS_NULLABLE FROM INFORMATION_SCHEMA.COLUMNS
                    WHERE TABLE_NAME = 'qr_code' AND COLUMN_NAME = 'comanda_id'";
                using var checkComandaIdCmd = new SqlCommand(checkComandaIdSql, connection);
                var isNullable = await checkComandaIdCmd.ExecuteScalarAsync();
                bool comandaIdRequired = isNullable != null && isNullable.ToString() == "NO";

                var qrCodesCriados = new List<object>();

                for (int i = 0; i < quantidade; i++)
                {
                    string codigoUnico = $"QR-{Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper()}";
                    string tokenSessao = Guid.NewGuid().ToString("N").Substring(0, 16).ToUpper();
                    string descricao = string.IsNullOrEmpty(prefixoDescricao) ? $"QR Code #{i + 1}" : $"{prefixoDescricao} #{i + 1}";
                    
                    int qrCodeId;

                    if (comandaIdRequired)
                    {
                        // Obter prximo número de comanda
                        string getNextNumeroSql = "SELECT ISNULL(MAX(numero), 0) + 1 FROM comanda";
                        using var getNextNumeroCmd = new SqlCommand(getNextNumeroSql, connection);
                        int proximoNumero = (int)await getNextNumeroCmd.ExecuteScalarAsync();
                        int numeroComanda = 3000 + proximoNumero;

                        // Criar comanda
                        string createComandaSql = @"
                            INSERT INTO comanda (numero, status_atual, tipo_origem, origem_id, criado_em)
                            OUTPUT INSERTED.id
                            VALUES (@numero, 'LIBERADA', 3, 0, GETDATE())";
                        using var createComandaCmd = new SqlCommand(createComandaSql, connection);
                        createComandaCmd.Parameters.AddWithValue("@numero", numeroComanda);
                        var comandaId = (int)await createComandaCmd.ExecuteScalarAsync();

                        // Inserir QR Code
                        string insertSql = @"
                            INSERT INTO qr_code (codigo_unico, token_sessao, tipo, descricao, ativo, comanda_id, criado_em)
                            OUTPUT INSERTED.id
                            VALUES (@codigoUnico, @tokenSessao, @tipo, @descricao, 1, @comandaId, GETDATE())";

                        using var insertCmd = new SqlCommand(insertSql, connection);
                        insertCmd.Parameters.AddWithValue("@codigoUnico", codigoUnico);
                        insertCmd.Parameters.AddWithValue("@tokenSessao", tokenSessao);
                        insertCmd.Parameters.AddWithValue("@tipo", tipo);
                        insertCmd.Parameters.AddWithValue("@descricao", descricao);
                        insertCmd.Parameters.AddWithValue("@comandaId", comandaId);

                        qrCodeId = (int)await insertCmd.ExecuteScalarAsync();

                        // Atualizar origem_id
                        string updateComandaSql = "UPDATE comanda SET origem_id = @origemId WHERE id = @comandaId";
                        using var updateComandaCmd = new SqlCommand(updateComandaSql, connection);
                        updateComandaCmd.Parameters.AddWithValue("@origemId", qrCodeId);
                        updateComandaCmd.Parameters.AddWithValue("@comandaId", comandaId);
                        await updateComandaCmd.ExecuteNonQueryAsync();
                    }
                    else
                    {
                        string insertSql = @"
                            INSERT INTO qr_code (codigo_unico, token_sessao, tipo, descricao, ativo, criado_em)
                            OUTPUT INSERTED.id
                            VALUES (@codigoUnico, @tokenSessao, @tipo, @descricao, 1, GETDATE())";

                        using var insertCmd = new SqlCommand(insertSql, connection);
                        insertCmd.Parameters.AddWithValue("@codigoUnico", codigoUnico);
                        insertCmd.Parameters.AddWithValue("@tokenSessao", tokenSessao);
                        insertCmd.Parameters.AddWithValue("@tipo", tipo);
                        insertCmd.Parameters.AddWithValue("@descricao", descricao);

                        qrCodeId = (int)await insertCmd.ExecuteScalarAsync();
                    }

                    qrCodesCriados.Add(new
                    {
                        id = qrCodeId,
                        codigoUnico,
                        tipo,
                        tipoDescricao = tipo == 1 ? "MESA" : "AVULSO",
                        descricao,
                        ativo = true
                    });
                }

                Console.WriteLine($"[AdminGerarQrCodeLoteHandler] {qrCodesCriados.Count} QR Codes criados");
                return IPCResponse.CreateSuccess(new { 
                    total = qrCodesCriados.Count, 
                    qrCodes = qrCodesCriados 
                }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminGerarQrCodeLoteHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }
}
