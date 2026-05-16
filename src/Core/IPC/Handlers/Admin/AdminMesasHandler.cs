using comandasXml.IPC;
using comandasXml.Services;
using System.Data.SqlClient;
using System.Text.Json;

namespace comandasXml.IPC.Handlers.Admin
{
    /// <summary>
    /// Handler para operacoes CRUD de Mesas
    /// </summary>
    public class AdminMesasHandler : IIPCHandler
    {
        public string ActionName => "admin-listar-mesas";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[AdminMesasHandler] Iniciando listagem de mesas...");
                var mesas = new List<object>();

                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();
                Console.WriteLine("[AdminMesasHandler] Conexao aberta com sucesso");

                // Query simplificada sem depender de comanda_uso
                string sql = @"
                    SELECT 
                        m.id,
                        m.numero_mesa AS numeroMesa,
                        m.identificador,
                        m.setor,
                        m.capacidade,
                        m.ativa,
                        m.reservada,
                        m.nome_reserva AS nomeReserva,
                        m.data_reserva AS dataReserva,
                        m.descricao,
                        m.posicao_x AS posicaoX,
                        m.posicao_y AS posicaoY,
                        m.criado_em AS criadoEm,
                        m.atualizado_em AS atualizadoEm
                    FROM mesa m
                    ORDER BY m.numero_mesa";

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
                    mesas.Add(new
                    {
                        id = reader.GetInt32(0),
                        numeroMesa = reader.GetInt32(1),
                        identificador = reader.IsDBNull(2) ? "" : reader.GetString(2),
                        setor = reader.IsDBNull(3) ? null : reader.GetString(3),
                        capacidade = reader.IsDBNull(4) ? 4 : reader.GetInt32(4),
                        ativa = GetBoolValue(5),
                        reservada = GetBoolValue(6),
                        nomeReserva = reader.IsDBNull(7) ? null : reader.GetString(7),
                        dataReserva = reader.IsDBNull(8) ? null : reader.GetDateTime(8).ToString("o"),
                        descricao = reader.IsDBNull(9) ? null : reader.GetString(9),
                        posicaoX = reader.IsDBNull(10) ? (int?)null : reader.GetInt32(10),
                        posicaoY = reader.IsDBNull(11) ? (int?)null : reader.GetInt32(11),
                        criadoEm = reader.GetDateTime(12).ToString("o"),
                        atualizadoEm = reader.IsDBNull(13) ? null : reader.GetDateTime(13).ToString("o"),
                        emUso = false
                    });
                }

                Console.WriteLine($"[AdminMesasHandler] Total de mesas encontradas: {mesas.Count}");
                return IPCResponse.CreateSuccess(new { mesas }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminMesasHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }

    public class AdminCriarMesaHandler : IIPCHandler
    {
        public string ActionName => "admin-criar-mesa";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[AdminCriarMesaHandler] Iniciando criacao de mesa...");
                var payload = (JsonElement)message.Data!;
                int numeroMesa = payload.GetProperty("numeroMesa").GetInt32();
                string identificador = payload.TryGetProperty("identificador", out var idProp) && idProp.ValueKind != JsonValueKind.Null 
                    ? idProp.GetString() ?? $"Mesa {numeroMesa}" 
                    : $"Mesa {numeroMesa}";
                string? setor = payload.TryGetProperty("setor", out var s) && s.ValueKind != JsonValueKind.Null ? s.GetString() : null;
                int capacidade = payload.TryGetProperty("capacidade", out var c) && c.ValueKind == JsonValueKind.Number ? c.GetInt32() : 4;
                string? descricao = payload.TryGetProperty("descricao", out var d) && d.ValueKind != JsonValueKind.Null ? d.GetString() : null;

                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();

                // Verificar se ja existe
                string checkSql = "SELECT COUNT(*) FROM mesa WHERE numero_mesa = @numero OR identificador = @identificador";
                using var checkCmd = new SqlCommand(checkSql, connection);
                checkCmd.Parameters.AddWithValue("@numero", numeroMesa);
                checkCmd.Parameters.AddWithValue("@identificador", identificador);
                var count = (int)await checkCmd.ExecuteScalarAsync();
                
                if (count > 0)
                    return IPCResponse.CreateError($"Mesa #{numeroMesa} ou identificador '{identificador}' ja existe", message.RequestId);

                // Verificar se comanda_id  obrigatrio
                string checkComandaIdSql = @"
                    SELECT IS_NULLABLE FROM INFORMATION_SCHEMA.COLUMNS 
                    WHERE TABLE_NAME = 'mesa' AND COLUMN_NAME = 'comanda_id'";
                using var checkComandaIdCmd = new SqlCommand(checkComandaIdSql, connection);
                var isNullable = await checkComandaIdCmd.ExecuteScalarAsync();
                bool comandaIdRequired = isNullable != null && isNullable.ToString() == "NO";

                int mesaId;
                
                if (comandaIdRequired)
                {
                    Console.WriteLine("[AdminCriarMesaHandler] comanda_id  obrigatrio, criando comanda primeiro...");
                    
                    // Obter prximo número de comanda disponível (evitar duplicatas)
                    string getNextNumeroSql = "SELECT ISNULL(MAX(numero), 0) + 1 FROM comanda";
                    using var getNextNumeroCmd = new SqlCommand(getNextNumeroSql, connection);
                    int proximoNumero = (int)await getNextNumeroCmd.ExecuteScalarAsync();
                    
                    // Criar comanda primeiro (tipo_origem: 1=CARTÃO, 2=MESA, 3=QRCODE)
                    // Usar número nico: 2000 + numeroMesa para mesas (evitar conflito com cartões)
                    int numeroComanda = 2000 + numeroMesa;
                    
                    // Verificar se já existe comanda com esse número
                    string checkComandaSql = "SELECT COUNT(*) FROM comanda WHERE numero = @numero";
                    using var checkComandaCmd = new SqlCommand(checkComandaSql, connection);
                    checkComandaCmd.Parameters.AddWithValue("@numero", numeroComanda);
                    var comandaExists = (int)await checkComandaCmd.ExecuteScalarAsync() > 0;
                    
                    if (comandaExists)
                    {
                        // Se existe, usar o prximo número disponível
                        numeroComanda = proximoNumero;
                    }
                    
                    string createComandaSql = @"
                        INSERT INTO comanda (numero, status_atual, tipo_origem, origem_id, criado_em)
                        OUTPUT INSERTED.id
                        VALUES (@numero, 'LIBERADA', 2, 0, GETDATE())";
                    using var createComandaCmd = new SqlCommand(createComandaSql, connection);
                    createComandaCmd.Parameters.AddWithValue("@numero", numeroComanda);
                    var comandaId = (int)await createComandaCmd.ExecuteScalarAsync();
                    
                    Console.WriteLine($"[AdminCriarMesaHandler] Comanda #{numeroComanda} criada com id={comandaId}");

                    // Inserir mesa com comanda_id
                    string insertSql = @"
                        INSERT INTO mesa (numero_mesa, identificador, setor, capacidade, descricao, ativa, reservada, comanda_id, criado_em)
                        OUTPUT INSERTED.id
                        VALUES (@numero, @identificador, @setor, @capacidade, @descricao, 1, 0, @comandaId, GETDATE())";

                    using var insertCmd = new SqlCommand(insertSql, connection);
                    insertCmd.Parameters.AddWithValue("@numero", numeroMesa);
                    insertCmd.Parameters.AddWithValue("@identificador", identificador);
                    insertCmd.Parameters.AddWithValue("@setor", (object?)setor ?? DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@capacidade", capacidade);
                    insertCmd.Parameters.AddWithValue("@descricao", (object?)descricao ?? DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@comandaId", comandaId);

                    mesaId = (int)await insertCmd.ExecuteScalarAsync();

                    // Atualizar origem_id na comanda
                    string updateComandaSql = "UPDATE comanda SET origem_id = @origemId WHERE id = @comandaId";
                    using var updateComandaCmd = new SqlCommand(updateComandaSql, connection);
                    updateComandaCmd.Parameters.AddWithValue("@origemId", mesaId);
                    updateComandaCmd.Parameters.AddWithValue("@comandaId", comandaId);
                    await updateComandaCmd.ExecuteNonQueryAsync();
                }
                else
                {
                    // comanda_id  opcional
                    string insertSql = @"
                        INSERT INTO mesa (numero_mesa, identificador, setor, capacidade, descricao, ativa, reservada, criado_em)
                        OUTPUT INSERTED.id
                        VALUES (@numero, @identificador, @setor, @capacidade, @descricao, 1, 0, GETDATE())";

                    using var insertCmd = new SqlCommand(insertSql, connection);
                    insertCmd.Parameters.AddWithValue("@numero", numeroMesa);
                    insertCmd.Parameters.AddWithValue("@identificador", identificador);
                    insertCmd.Parameters.AddWithValue("@setor", (object?)setor ?? DBNull.Value);
                    insertCmd.Parameters.AddWithValue("@capacidade", capacidade);
                    insertCmd.Parameters.AddWithValue("@descricao", (object?)descricao ?? DBNull.Value);

                    mesaId = (int)await insertCmd.ExecuteScalarAsync();
                }

                var mesa = new
                {
                    id = mesaId,
                    numeroMesa,
                    identificador,
                    setor,
                    capacidade,
                    descricao,
                    ativa = true,
                    reservada = false,
                    criadoEm = DateTime.Now.ToString("o"),
                    emUso = false
                };

                Console.WriteLine($"[AdminCriarMesaHandler] Mesa #{numeroMesa} criada com sucesso (id={mesaId})");
                return IPCResponse.CreateSuccess(new { mesa }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminCriarMesaHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }

    public class AdminAtualizarMesaHandler : IIPCHandler
    {
        public string ActionName => "admin-atualizar-mesa";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var payload = (JsonElement)message.Data!;
                int id = payload.GetProperty("id").GetInt32();

                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();

                var updates = new List<string>();
                var parameters = new List<SqlParameter> { new SqlParameter("@id", id) };

                if (payload.TryGetProperty("identificador", out var ident))
                {
                    updates.Add("identificador = @identificador");
                    parameters.Add(new SqlParameter("@identificador", ident.GetString()));
                }
                if (payload.TryGetProperty("setor", out var setor))
                {
                    updates.Add("setor = @setor");
                    parameters.Add(new SqlParameter("@setor", (object?)setor.GetString() ?? DBNull.Value));
                }
                if (payload.TryGetProperty("capacidade", out var cap))
                {
                    updates.Add("capacidade = @capacidade");
                    parameters.Add(new SqlParameter("@capacidade", cap.GetInt32()));
                }
                if (payload.TryGetProperty("descricao", out var desc))
                {
                    updates.Add("descricao = @descricao");
                    parameters.Add(new SqlParameter("@descricao", (object?)desc.GetString() ?? DBNull.Value));
                }

                if (updates.Count == 0)
                    return IPCResponse.CreateError("Nenhum campo para atualizar", message.RequestId);

                updates.Add("atualizado_em = GETDATE()");

                string updateSql = $"UPDATE mesa SET {string.Join(", ", updates)} WHERE id = @id";
                using var updateCmd = new SqlCommand(updateSql, connection);
                updateCmd.Parameters.AddRange(parameters.ToArray());
                await updateCmd.ExecuteNonQueryAsync();

                // Buscar mesa atualizada
                string selectSql = @"
                    SELECT id, numero_mesa, identificador, setor, capacidade, ativa, reservada, descricao, criado_em, atualizado_em
                    FROM mesa WHERE id = @id";

                using var selectCmd = new SqlCommand(selectSql, connection);
                selectCmd.Parameters.AddWithValue("@id", id);
                using var reader = await selectCmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    var mesa = new
                    {
                        id = reader.GetInt32(0),
                        numeroMesa = reader.GetInt32(1),
                        identificador = reader.GetString(2),
                        setor = reader.IsDBNull(3) ? null : reader.GetString(3),
                        capacidade = reader.GetInt32(4),
                        ativa = reader.GetBoolean(5),
                        reservada = reader.GetBoolean(6),
                        descricao = reader.IsDBNull(7) ? null : reader.GetString(7),
                        criadoEm = reader.GetDateTime(8).ToString("o"),
                        atualizadoEm = reader.IsDBNull(9) ? null : reader.GetDateTime(9).ToString("o")
                    };
                    return IPCResponse.CreateSuccess(new { mesa }, message.RequestId);
                }

                return IPCResponse.CreateError("Mesa nao encontrada", message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminAtualizarMesaHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }


    public class AdminReservarMesaHandler : IIPCHandler
    {
        public string ActionName => "admin-reservar-mesa";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var payload = (JsonElement)message.Data!;
                int id = payload.GetProperty("id").GetInt32();
                string nomeCliente = payload.GetProperty("nomeCliente").GetString() ?? "";
                string? dataReservaStr = payload.TryGetProperty("dataReserva", out var dr) ? dr.GetString() : null;
                DateTime? dataReserva = string.IsNullOrEmpty(dataReservaStr) ? null : DateTime.Parse(dataReservaStr);

                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();

                string updateSql = @"
                    UPDATE mesa 
                    SET reservada = 1, 
                        nome_reserva = @nome, 
                        data_reserva = @data,
                        atualizado_em = GETDATE()
                    WHERE id = @id";

                using var updateCmd = new SqlCommand(updateSql, connection);
                updateCmd.Parameters.AddWithValue("@id", id);
                updateCmd.Parameters.AddWithValue("@nome", nomeCliente);
                updateCmd.Parameters.AddWithValue("@data", (object?)dataReserva ?? DBNull.Value);
                await updateCmd.ExecuteNonQueryAsync();

                // Buscar mesa atualizada
                string selectSql = @"
                    SELECT id, numero_mesa, identificador, setor, capacidade, ativa, reservada, 
                           nome_reserva, data_reserva, descricao, criado_em, atualizado_em
                    FROM mesa WHERE id = @id";

                using var selectCmd = new SqlCommand(selectSql, connection);
                selectCmd.Parameters.AddWithValue("@id", id);
                using var reader = await selectCmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    var mesa = new
                    {
                        id = reader.GetInt32(0),
                        numeroMesa = reader.GetInt32(1),
                        identificador = reader.GetString(2),
                        setor = reader.IsDBNull(3) ? null : reader.GetString(3),
                        capacidade = reader.GetInt32(4),
                        ativa = reader.GetBoolean(5),
                        reservada = reader.GetBoolean(6),
                        nomeReserva = reader.IsDBNull(7) ? null : reader.GetString(7),
                        dataReserva = reader.IsDBNull(8) ? null : reader.GetDateTime(8).ToString("o"),
                        descricao = reader.IsDBNull(9) ? null : reader.GetString(9),
                        criadoEm = reader.GetDateTime(10).ToString("o"),
                        atualizadoEm = reader.IsDBNull(11) ? null : reader.GetDateTime(11).ToString("o")
                    };
                    return IPCResponse.CreateSuccess(new { mesa }, message.RequestId);
                }

                return IPCResponse.CreateError("Mesa nao encontrada", message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminReservarMesaHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }

    public class AdminCancelarReservaMesaHandler : IIPCHandler
    {
        public string ActionName => "admin-cancelar-reserva-mesa";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var payload = (JsonElement)message.Data!;
                int id = payload.GetProperty("id").GetInt32();

                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();

                string updateSql = @"
                    UPDATE mesa
                    SET reservada = 0, 
                        nome_reserva = NULL, 
                        data_reserva = NULL,
                        atualizado_em = GETDATE()
                    WHERE id = @id";

                using var updateCmd = new SqlCommand(updateSql, connection);
                updateCmd.Parameters.AddWithValue("@id", id);
                await updateCmd.ExecuteNonQueryAsync();

                // Buscar mesa atualizada
                string selectSql = @"
                    SELECT id, numero_mesa, identificador, setor, capacidade, ativa, reservada, descricao, criado_em, atualizado_em
                    FROM mesa WHERE id = @id";

                using var selectCmd = new SqlCommand(selectSql, connection);
                selectCmd.Parameters.AddWithValue("@id", id);
                using var reader = await selectCmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    var mesa = new
                    {
                        id = reader.GetInt32(0),
                        numeroMesa = reader.GetInt32(1),
                        identificador = reader.GetString(2),
                        setor = reader.IsDBNull(3) ? null : reader.GetString(3),
                        capacidade = reader.GetInt32(4),
                        ativa = reader.GetBoolean(5),
                        reservada = reader.GetBoolean(6),
                        descricao = reader.IsDBNull(7) ? null : reader.GetString(7),
                        criadoEm = reader.GetDateTime(8).ToString("o"),
                        atualizadoEm = reader.IsDBNull(9) ? null : reader.GetDateTime(9).ToString("o")
                    };
                    return IPCResponse.CreateSuccess(new { mesa }, message.RequestId);
                }

                return IPCResponse.CreateError("Mesa nao encontrada", message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminCancelarReservaMesaHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }

    public class AdminAlternarMesaHandler : IIPCHandler
    {
        public string ActionName => "admin-alternar-mesa";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var payload = (JsonElement)message.Data!;
                int id = payload.GetProperty("id").GetInt32();

                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();

                string updateSql = @"
                    UPDATE mesa
                    SET ativa = CASE WHEN ativa = 1 THEN 0 ELSE 1 END,
                        atualizado_em = GETDATE()
                    WHERE id = @id";

                using var updateCmd = new SqlCommand(updateSql, connection);
                updateCmd.Parameters.AddWithValue("@id", id);
                await updateCmd.ExecuteNonQueryAsync();

                // Buscar mesa atualizada
                string selectSql = @"
                    SELECT id, numero_mesa, identificador, setor, capacidade, ativa, reservada, descricao, criado_em, atualizado_em
                    FROM mesa WHERE id = @id";

                using var selectCmd = new SqlCommand(selectSql, connection);
                selectCmd.Parameters.AddWithValue("@id", id);
                using var reader = await selectCmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    var mesa = new
                    {
                        id = reader.GetInt32(0),
                        numeroMesa = reader.GetInt32(1),
                        identificador = reader.GetString(2),
                        setor = reader.IsDBNull(3) ? null : reader.GetString(3),
                        capacidade = reader.GetInt32(4),
                        ativa = reader.GetBoolean(5),
                        reservada = reader.GetBoolean(6),
                        descricao = reader.IsDBNull(7) ? null : reader.GetString(7),
                        criadoEm = reader.GetDateTime(8).ToString("o"),
                        atualizadoEm = reader.IsDBNull(9) ? null : reader.GetDateTime(9).ToString("o")
                    };
                    return IPCResponse.CreateSuccess(new { mesa }, message.RequestId);
                }

                return IPCResponse.CreateError("Mesa nao encontrada", message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminAlternarMesaHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }

    public class AdminDeletarMesaHandler : IIPCHandler
    {
        public string ActionName => "admin-deletar-mesa";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var payload = (JsonElement)message.Data!;
                int id = payload.GetProperty("id").GetInt32();

                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();

                // Verificar se esta em uso
                string checkSql = @"
                    SELECT COUNT(*) FROM comanda_uso 
                    WHERE tipo_origem = 'MESA' AND origem_id = @id AND data_saida IS NULL";
                using var checkCmd = new SqlCommand(checkSql, connection);
                checkCmd.Parameters.AddWithValue("@id", id);
                var emUso = (int)await checkCmd.ExecuteScalarAsync() > 0;

                if (emUso)
                    return IPCResponse.CreateError("Nao e possivel deletar mesa em uso", message.RequestId);

                string deleteSql = "DELETE FROM mesa WHERE id = @id";
                using var deleteCmd = new SqlCommand(deleteSql, connection);
                deleteCmd.Parameters.AddWithValue("@id", id);
                await deleteCmd.ExecuteNonQueryAsync();

                return IPCResponse.CreateSuccess(new { success = true }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminDeletarMesaHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }

    public class AdminListarSetoresHandler : IIPCHandler
    {
        public string ActionName => "admin-listar-setores";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var setores = new List<string>();

                using var connection = new SqlConnection(DatabaseConnectionManager.Instance.GetConnectionString());
                await connection.OpenAsync();

                string sql = "SELECT DISTINCT setor FROM mesa WHERE setor IS NOT NULL ORDER BY setor";
                using var command = new SqlCommand(sql, connection);
                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    setores.Add(reader.GetString(0));
                }

                return IPCResponse.CreateSuccess(new { setores }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AdminListarSetoresHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }
}
