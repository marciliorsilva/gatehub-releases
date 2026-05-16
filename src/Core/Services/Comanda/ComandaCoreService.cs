using System.Data;
using System.Data.SqlClient;
using comandasXml.Models.Enums;
using comandasXml.Services.Base;

namespace comandasXml.Services.ComandaServices
{
    /// <summary>
    /// Serviço central para gerenciamento de comandas.
    /// Fornece operações base que so reutilizadas pelos serviços específicos de origem.
    /// </summary>
    public class ComandaCoreService : BaseService
    {
        private readonly ComandaEventoService _comandaEventoService;
        private readonly ComandaUsoService _comandaUsoService;

        public ComandaCoreService(
            ComandaEventoService comandaEventoService,
            ComandaUsoService comandaUsoService)
        {
            _comandaEventoService = comandaEventoService;
            _comandaUsoService = comandaUsoService;
        }

        // ===== VALIDAÇÕES =====

        /// <summary>
        /// Valida se o número da comanda est não range permitido (0-999)
        /// </summary>
        public void ValidarNumero(int numero)
        {
            if (numero < 0 || numero > 999)
            {
                throw new ArgumentException("Número da comanda deve estar entre 0 e 999");
            }
        }

        /// <summary>
        /// Verifica se o número da comanda já existe
        /// </summary>
        public async Task<bool> NumeroExisteAsync(int numero)
        {
            string sql = "SELECT COUNT(*) FROM comanda WHERE numero = @numero";
            var count = await ExecuteScalarAsync<int>(sql, new SqlParameter("@numero", numero));
            return count > 0;
        }

        /// <summary>
        /// Verifica se a comanda existe pelo ID
        /// </summary>
        public async Task<bool> ExisteAsync(int comandaId)
        {
            string sql = "SELECT COUNT(*) FROM comanda WHERE id = @id";
            var count = await ExecuteScalarAsync<int>(sql, new SqlParameter("@id", comandaId));
            return count > 0;
        }

        /// <summary>
        /// Valida se a comanda pode ter uma origem associada
        /// (não pode ter outra origem ativa)
        /// </summary>
        public async Task ValidarOrigemUnicaAsync(int comandaId, TipoOrigemComanda tipoOrigem)
        {
            using var connection = await CreateConnectionAsync();

            // Verificar se já existe origem do mesmo tipo
            string tableName = tipoOrigem switch
            {
                TipoOrigemComanda.CartaoFisico => "cartao_fisico",
                TipoOrigemComanda.Mesa => "mesa",
                TipoOrigemComanda.QrCode => "qr_code",
                _ => throw new ArgumentException($"Tipo de origem inválido: {tipoOrigem}")
            };

            string sql = $"SELECT COUNT(*) FROM {tableName} WHERE comanda_id = @comandaId";
            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@comandaId", comandaId);
            
            var count = (int)await command.ExecuteScalarAsync();
            
            if (count > 0)
            {
                throw new InvalidOperationException(
                    $"Comanda #{comandaId} já possui uma origem do tipo {tipoOrigem}");
            }
        }

        /// <summary>
        /// Verifica se a comanda est disponível para bloqueio
        /// </summary>
        public async Task<bool> EstaDisponivelAsync(int comandaId)
        {
            string sql = "SELECT status_atual FROM comanda WHERE id = @id";
            var status = await ExecuteScalarAsync<string>(sql, new SqlParameter("@id", comandaId));
            return status == "LIBERADA";
        }

        /// <summary>
        /// Verifica se a comanda está em uso (bloqueada)
        /// </summary>
        public async Task<bool> EstaEmUsoAsync(int comandaId)
        {
            string sql = "SELECT status_atual FROM comanda WHERE id = @id";
            var status = await ExecuteScalarAsync<string>(sql, new SqlParameter("@id", comandaId));
            return status == "BLOQUEADA";
        }

        // ===== OPERAÇÕES DE COMANDA =====

        /// <summary>
        /// Obtém uma comanda pelo ID
        /// </summary>
        public async Task<Models.Comanda?> ObterPorIdAsync(int comandaId)
        {
            using var connection = await CreateConnectionAsync();

            string sql = @"
                SELECT 
                    c.id, 
                    c.numero, 
                    c.status_atual,
                    c.tipo_origem,
                    c.origem_id,
                    c.ativo,
                    c.criado_em,
                    c.atualizado_em,
                    cu.valor_total AS valor_consumo
                FROM comanda c
                LEFT JOIN (
                    SELECT comanda_id, valor_total,
                           ROW_NUMBER() OVER (PARTITION BY comanda_id ORDER BY id DESC) as rn
                    FROM comanda_uso
                    WHERE data_saida IS NULL
                ) cu ON c.id = cu.comanda_id AND cu.rn = 1
                WHERE c.id = @id";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@id", comandaId);
            
            using var reader = await command.ExecuteReaderAsync();
            
            if (await reader.ReadAsync())
            {
                return MapComandaFromReader(reader);
            }

            return null;
        }

        /// <summary>
        /// Obtém uma comanda pelo número
        /// </summary>
        public async Task<Models.Comanda?> ObterPorNumeroAsync(int numero)
        {
            using var connection = await CreateConnectionAsync();

            string sql = @"
                SELECT 
                    c.id, 
                    c.numero, 
                    c.status_atual,
                    c.tipo_origem,
                    c.origem_id,
                    c.ativo,
                    c.criado_em,
                    c.atualizado_em,
                    cu.valor_total AS valor_consumo
                FROM comanda c
                LEFT JOIN (
                    SELECT comanda_id, valor_total,
                           ROW_NUMBER() OVER (PARTITION BY comanda_id ORDER BY id DESC) as rn
                    FROM comanda_uso
                    WHERE data_saida IS NULL
                ) cu ON c.id = cu.comanda_id AND cu.rn = 1
                WHERE c.numero = @numero";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@numero", numero);
            
            using var reader = await command.ExecuteReaderAsync();
            
            if (await reader.ReadAsync())
            {
                return MapComandaFromReader(reader);
            }

            return null;
        }

        /// <summary>
        /// Cria uma nova comanda (sem origem específica)
        /// </summary>
        public async Task<Models.Comanda> CriarAsync(int numero, TipoOrigemComanda tipoOrigem = TipoOrigemComanda.CartaoFisico)
        {
            LoggerService.Info($"[ComandaCoreService] Criando comanda número {numero} com origem {tipoOrigem}");
            ValidarNumero(numero);

            if (await NumeroExisteAsync(numero))
            {
                throw new InvalidOperationException($"Comanda #{numero:D3} já existe");
            }

            using var connection = await CreateConnectionAsync();

            string sql = @"
                INSERT INTO comanda (numero, status_atual, tipo_origem, ativo, criado_em)
                VALUES (@numero, 'LIBERADA', @tipoOrigem, 1, GETDATE());
                SELECT CAST(SCOPE_IDENTITY() as int);";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@numero", numero);
            command.Parameters.AddWithValue("@tipoOrigem", (int)tipoOrigem);

            var id = (int)await command.ExecuteScalarAsync();

            LogSuccess($"Comanda #{numero:D3} criada com ID {id}");

            return new Models.Comanda
            {
                Id = id,
                Numero = numero,
                StatusAtual = "LIBERADA",
                TipoOrigem = tipoOrigem,
                Ativo = true,
                CriadoEm = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Atualiza a origem da comanda
        /// </summary>
        public async Task AtualizarOrigemAsync(int comandaId, TipoOrigemComanda tipoOrigem, int origemId)
        {
            string sql = @"
                UPDATE comanda 
                SET tipo_origem = @tipoOrigem, 
                    origem_id = @origemId,
                    atualizado_em = GETDATE()
                WHERE id = @comandaId";

            await ExecuteNonQueryAsync(sql,
                new SqlParameter("@tipoOrigem", (int)tipoOrigem),
                new SqlParameter("@origemId", origemId),
                new SqlParameter("@comandaId", comandaId));

            LogSuccess($"Comanda {comandaId} atualizada com origem {tipoOrigem} (ID: {origemId})");
        }

        /// <summary>
        /// Bloqueia a comanda (cliente entra)
        /// </summary>
        public async Task<int> BloquearAsync(int comandaId, int usuarioId)
        {
            LoggerService.Info($"[ComandaCoreService] Bloqueando comanda {comandaId} pelo usuário {usuarioId}");

            using var connection = await CreateConnectionAsync();
            using var tx = connection.BeginTransaction(IsolationLevel.Serializable);

            int usoId;
            try
            {
                // UPDATE atômico: só aplica se comanda estiver LIBERADA — elimina race condition
                string updateSql = @"
                    UPDATE comanda WITH (UPDLOCK)
                    SET    status_atual  = 'BLOQUEADA',
                           atualizado_em = GETDATE()
                    WHERE  id          = @comandaId
                      AND  status_atual = 'LIBERADA'";

                using var updateCmd = new SqlCommand(updateSql, connection, tx);
                updateCmd.Parameters.AddWithValue("@comandaId", comandaId);
                int rows = await updateCmd.ExecuteNonQueryAsync();

                if (rows == 0)
                    throw new InvalidOperationException("Comanda não está disponível para bloqueio");

                // INSERT comanda_uso na mesma transação — atômico com o UPDATE acima
                string insertSql = @"
                    INSERT INTO comanda_uso (comanda_id, data_entrada, data_saida, valor_total)
                    VALUES (@comandaId, GETDATE(), NULL, 0);
                    SELECT CAST(SCOPE_IDENTITY() as int);";

                using var insertCmd = new SqlCommand(insertSql, connection, tx);
                insertCmd.Parameters.AddWithValue("@comandaId", comandaId);
                usoId = (int)await insertCmd.ExecuteScalarAsync();

                tx.Commit();
            }
            catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
            {
                tx.Rollback();
                throw new InvalidOperationException("Comanda já está em uso por outra estação.", ex);
            }
            catch
            {
                tx.Rollback();
                throw;
            }

            await _comandaEventoService.RegistrarEventoAsync(comandaId, usoId, "BLOQUEADA", usuarioId);
            LogSuccess($"Comanda {comandaId} bloqueada pelo usuário {usuarioId}");
            return usoId;
        }

        /// <summary>
        /// Libera a comanda (cliente sai)
        /// </summary>
        public async Task LiberarAsync(int comandaId, int usuarioId, decimal valorConsumo = 0)
        {
            LoggerService.Info($"[ComandaCoreService] Liberando comanda {comandaId} pelo usuário {usuarioId}, valor=R${valorConsumo:F2}");

            using var connection = await CreateConnectionAsync();
            using var tx = connection.BeginTransaction(IsolationLevel.Serializable);

            int usoId;
            try
            {
                // UPDATE atômico: só aplica se comanda estiver BLOQUEADA — elimina race condition
                string updateComandaSql = @"
                    UPDATE comanda WITH (UPDLOCK)
                    SET    status_atual  = 'LIBERADA',
                           atualizado_em = GETDATE()
                    WHERE  id          = @comandaId
                      AND  status_atual = 'BLOQUEADA'";

                using var updateCmd = new SqlCommand(updateComandaSql, connection, tx);
                updateCmd.Parameters.AddWithValue("@comandaId", comandaId);
                int rows = await updateCmd.ExecuteNonQueryAsync();

                if (rows == 0)
                    throw new InvalidOperationException("Comanda não está em uso");

                // SELECT uso ativo com UPDLOCK para impedir finalização concorrente
                string selectUsoSql = @"
                    SELECT id
                    FROM comanda_uso WITH (UPDLOCK)
                    WHERE comanda_id = @comandaId
                      AND data_saida IS NULL";

                using var selectCmd = new SqlCommand(selectUsoSql, connection, tx);
                selectCmd.Parameters.AddWithValue("@comandaId", comandaId);
                var usoIdObj = await selectCmd.ExecuteScalarAsync();

                if (usoIdObj == null || usoIdObj == DBNull.Value)
                    throw new InvalidOperationException("Nenhum uso ativo encontrado para esta comanda");

                usoId = Convert.ToInt32(usoIdObj);

                // Finaliza uso na mesma transação
                string finalizarSql = @"
                    UPDATE comanda_uso
                    SET    data_saida  = GETDATE(),
                           status      = 'FINALIZADO',
                           valor_total = @valorConsumo
                    WHERE  id = @usoId";

                using var finalizarCmd = new SqlCommand(finalizarSql, connection, tx);
                finalizarCmd.Parameters.AddWithValue("@usoId", usoId);
                finalizarCmd.Parameters.AddWithValue("@valorConsumo", valorConsumo);
                await finalizarCmd.ExecuteNonQueryAsync();

                tx.Commit();
            }
            catch
            {
                tx.Rollback();
                throw;
            }

            await _comandaEventoService.RegistrarEventoAsync(comandaId, usoId, "LIBERADA", usuarioId);
            LogSuccess($"Comanda {comandaId} liberada pelo usuário {usuarioId} (R$ {valorConsumo:F2})");
        }

        /// <summary>
        /// Lista todas as comandas ativas
        /// </summary>
        public async Task<List<Models.Comanda>> ListarAtivasAsync()
        {
            var comandas = new List<Models.Comanda>();
            
            using var connection = await CreateConnectionAsync();

            string sql = @"
                SELECT 
                    c.id, 
                    c.numero, 
                    c.status_atual,
                    c.tipo_origem,
                    c.origem_id,
                    c.ativo,
                    c.criado_em,
                    c.atualizado_em,
                    cu.valor_total AS valor_consumo
                FROM comanda c
                LEFT JOIN (
                    SELECT comanda_id, valor_total,
                           ROW_NUMBER() OVER (PARTITION BY comanda_id ORDER BY id DESC) as rn
                    FROM comanda_uso
                    WHERE data_saida IS NULL
                ) cu ON c.id = cu.comanda_id AND cu.rn = 1
                WHERE c.ativo = 1
                ORDER BY c.numero";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                comandas.Add(MapComandaFromReader(reader));
            }

            Log($"Listadas {comandas.Count} comandas ativas");
            return comandas;
        }

        /// <summary>
        /// Lista comandas por tipo de origem
        /// </summary>
        public async Task<List<Models.Comanda>> ListarPorOrigemAsync(TipoOrigemComanda tipoOrigem)
        {
            var comandas = new List<Models.Comanda>();
            
            using var connection = await CreateConnectionAsync();

            string sql = @"
                SELECT 
                    c.id, 
                    c.numero, 
                    c.status_atual,
                    c.tipo_origem,
                    c.origem_id,
                    c.ativo,
                    c.criado_em,
                    c.atualizado_em,
                    cu.valor_total AS valor_consumo
                FROM comanda c
                LEFT JOIN (
                    SELECT comanda_id, valor_total,
                           ROW_NUMBER() OVER (PARTITION BY comanda_id ORDER BY id DESC) as rn
                    FROM comanda_uso
                    WHERE data_saida IS NULL
                ) cu ON c.id = cu.comanda_id AND cu.rn = 1
                WHERE c.ativo = 1 AND c.tipo_origem = @tipoOrigem
                ORDER BY c.numero";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@tipoOrigem", (int)tipoOrigem);
            
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                comandas.Add(MapComandaFromReader(reader));
            }

            Log($"Listadas {comandas.Count} comandas do tipo {tipoOrigem}");
            return comandas;
        }

        /// <summary>
        /// Desativa uma comanda (soft delete)
        /// </summary>
        public async Task DesativarAsync(int comandaId)
        {
            LoggerService.Info($"[ComandaCoreService] Desativando comanda {comandaId}");
            if (await EstaEmUsoAsync(comandaId))
            {
                throw new InvalidOperationException("No  possvel desativar comanda em uso");
            }

            string sql = @"
                UPDATE comanda 
                SET ativo = 0, atualizado_em = GETDATE()
                WHERE id = @comandaId";

            await ExecuteNonQueryAsync(sql, new SqlParameter("@comandaId", comandaId));

            LogSuccess($"Comanda {comandaId} desativada");
        }

        /// <summary>
        /// Reativa uma comanda
        /// </summary>
        public async Task ReativarAsync(int comandaId)
        {
            string sql = @"
                UPDATE comanda 
                SET ativo = 1, atualizado_em = GETDATE()
                WHERE id = @comandaId";

            await ExecuteNonQueryAsync(sql, new SqlParameter("@comandaId", comandaId));

            LogSuccess($"Comanda {comandaId} reativada");
        }

        // ===== HELPERS =====

        /// <summary>
        /// Mapeia um SqlDataReader para o modelo Comanda
        /// </summary>
        private Models.Comanda MapComandaFromReader(SqlDataReader reader)
        {
            return new Models.Comanda
            {
                Id = reader.GetInt32(reader.GetOrdinal("id")),
                Numero = reader.GetInt32(reader.GetOrdinal("numero")),
                StatusAtual = reader.GetString(reader.GetOrdinal("status_atual")),
                TipoOrigem = (TipoOrigemComanda)reader.GetInt32(reader.GetOrdinal("tipo_origem")),
                OrigemId = reader.IsDBNull(reader.GetOrdinal("origem_id")) 
                    ? null 
                    : reader.GetInt32(reader.GetOrdinal("origem_id")),
                Ativo = reader.GetBoolean(reader.GetOrdinal("ativo")),
                CriadoEm = reader.GetDateTime(reader.GetOrdinal("criado_em")),
                AtualizadoEm = reader.IsDBNull(reader.GetOrdinal("atualizado_em")) 
                    ? null 
                    : reader.GetDateTime(reader.GetOrdinal("atualizado_em")),
                ValorConsumo = reader.IsDBNull(reader.GetOrdinal("valor_consumo")) 
                    ? null 
                    : reader.GetDecimal(reader.GetOrdinal("valor_consumo"))
            };
        }
    }
}
