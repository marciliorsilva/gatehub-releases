using System.Data;
using System.Data.SqlClient;
using System.Text.Json;
using comandasXml.Models;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço para gerenciar uso de comandas (entrada/saída)
    /// </summary>
    public class ComandaUsoService
    {
        /// <summary>
        /// Inicia um novo uso de comanda (cliente entra)
        /// </summary>
        /// <param name="comandaId">ID da comanda</param>
        /// <param name="valorTotal">Valor total do consumo (opcional, padrão 0)</param>
        public async Task<(bool success, int usoId, string message)> IniciarUsoAsync(int comandaId, decimal? valorTotal = 0)
        {
            try
            {
                LoggerService.Info($"[ComandaUsoService] Iniciando uso para comanda {comandaId}, valor inicial: R$ {valorTotal ?? 0:F2}");
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();
                using var tx = connection.BeginTransaction(IsolationLevel.Serializable);

                try
                {
                    // SELECT com range lock Serializable — impede inserção concorrente entre o check e o INSERT
                    string checkSql = @"
                        SELECT COUNT(*)
                        FROM comanda_uso
                        WHERE comanda_id = @comandaId
                          AND data_saida IS NULL";

                    using var checkCommand = new SqlCommand(checkSql, connection, tx);
                    checkCommand.Parameters.AddWithValue("@comandaId", comandaId);
                    var usoAtivoCount = (int)await checkCommand.ExecuteScalarAsync();

                    if (usoAtivoCount > 0)
                    {
                        tx.Rollback();
                        return (false, 0, "Já existe um uso ativo para esta comanda");
                    }

                    string insertSql = @"
                        INSERT INTO comanda_uso (comanda_id, data_entrada, data_saida, valor_total)
                        VALUES (@comandaId, GETDATE(), NULL, @valorTotal);
                        SELECT CAST(SCOPE_IDENTITY() as int);";

                    using var insertCommand = new SqlCommand(insertSql, connection, tx);
                    insertCommand.Parameters.AddWithValue("@comandaId", comandaId);
                    insertCommand.Parameters.AddWithValue("@valorTotal", (object?)valorTotal ?? DBNull.Value);

                    var usoId = (int)await insertCommand.ExecuteScalarAsync();
                    tx.Commit();

                    Console.WriteLine($"[ComandaUsoService] ✓ Uso iniciado: Comanda {comandaId}, Uso ID {usoId}, Valor: R$ {valorTotal ?? 0:F2}");
                    LoggerService.Info($"[ComandaUsoService] Uso iniciado com sucesso: Comanda={comandaId}, UsoID={usoId}");
                    return (true, usoId, "Uso iniciado com sucesso");
                }
                catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
                {
                    tx.Rollback();
                    return (false, 0, "Já existe um uso ativo para esta comanda");
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ComandaUsoService] ✗ Erro ao iniciar uso: {ex.Message}");
                LoggerService.Error(ex, $"[ComandaUsoService] Erro ao iniciar uso para comanda {comandaId}");
                return (false, 0, $"Erro ao iniciar uso: {ex.Message}");
            }
        }

        /// <summary>
        /// Finaliza um uso de comanda (cliente sai)
        /// </summary>
        /// <param name="comandaId">ID da comanda</param>
        /// <param name="valorTotal">Valor total do consumo (atualiza se fornecido)</param>
        public async Task<(bool success, string message)> FinalizarUsoAsync(int comandaId, decimal? valorTotal = null)
        {
            try
            {
                LoggerService.Info($"[ComandaUsoService] Finalizando uso para comanda {comandaId}, valor: R$ {valorTotal ?? 0:F2}");
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // UPDATE direto com UPDLOCK — elimina a janela de race condition do SELECT+UPDATE
                string updateSql = valorTotal.HasValue
                    ? @"UPDATE comanda_uso WITH (UPDLOCK, ROWLOCK)
                        SET data_saida = GETDATE(), status = 'FINALIZADO', valor_total = @valorTotal
                        WHERE comanda_id = @comandaId AND data_saida IS NULL"
                    : @"UPDATE comanda_uso WITH (UPDLOCK, ROWLOCK)
                        SET data_saida = GETDATE(), status = 'FINALIZADO'
                        WHERE comanda_id = @comandaId AND data_saida IS NULL";

                using var updateCommand = new SqlCommand(updateSql, connection);
                updateCommand.Parameters.AddWithValue("@comandaId", comandaId);
                if (valorTotal.HasValue)
                    updateCommand.Parameters.AddWithValue("@valorTotal", valorTotal.Value);

                int rowsAffected = await updateCommand.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                    return (false, "Nenhum uso ativo encontrado para esta comanda");

                Console.WriteLine($"[ComandaUsoService] ✓ Uso finalizado: Comanda {comandaId}, Valor: R$ {valorTotal ?? 0:F2}");
                LoggerService.Info($"[ComandaUsoService] Uso finalizado com sucesso: Comanda={comandaId}");
                return (true, "Uso finalizado com sucesso");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ComandaUsoService] ✗ Erro ao finalizar uso: {ex.Message}");
                LoggerService.Error(ex, $"[ComandaUsoService] Erro ao finalizar uso para comanda {comandaId}");
                return (false, $"Erro ao finalizar uso: {ex.Message}");
            }
        }

        /// <summary>
        /// Atualiza o valor total de um uso ativo
        /// </summary>
        /// <param name="comandaId">ID da comanda</param>
        /// <param name="valorTotal">Novo valor total</param>
        public async Task<(bool success, string message)> UpdateValorUsoAsync(int comandaId, decimal valorTotal)
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // UPDATE direto com UPDLOCK — elimina a janela de race condition do SELECT+UPDATE
                string updateSql = @"
                    UPDATE comanda_uso WITH (UPDLOCK, ROWLOCK)
                    SET valor_total = @valorTotal
                    WHERE comanda_id = @comandaId
                      AND data_saida IS NULL";

                using var updateCommand = new SqlCommand(updateSql, connection);
                updateCommand.Parameters.AddWithValue("@comandaId", comandaId);
                updateCommand.Parameters.AddWithValue("@valorTotal", valorTotal);

                int rowsAffected = await updateCommand.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                    return (false, "Nenhum uso ativo encontrado para esta comanda");

                Console.WriteLine($"[ComandaUsoService] ✓ Valor atualizado: Comanda {comandaId}, Novo Valor: R$ {valorTotal:F2}");
                return (true, "Valor atualizado com sucesso");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ComandaUsoService] ✗ Erro ao atualizar valor: {ex.Message}");
                LoggerService.Error(ex, $"[ComandaUsoService] Erro ao atualizar valor do uso para comanda {comandaId}");
                return (false, $"Erro ao atualizar valor: {ex.Message}");
            }
        }

        /// <summary>
        /// Obtém o uso ativo de uma comanda (sem data_saida)
        /// </summary>
        public async Task<ComandaUso?> GetUsoAtivoAsync(int comandaId)
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string sql = @"
                    SELECT id, comanda_id, data_entrada, data_saida, valor_total
                    FROM comanda_uso
                    WHERE comanda_id = @comandaId
                    AND data_saida IS NULL
                    ORDER BY data_entrada DESC";

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@comandaId", comandaId);

                using var reader = await command.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    return new ComandaUso
                    {
                        Id = reader.GetInt32(0),
                        ComandaId = reader.GetInt32(1),
                        DataEntrada = reader.GetDateTime(2),
                        DataSaida = reader.IsDBNull(3) ? null : reader.GetDateTime(3),
                        ValorTotal = reader.IsDBNull(4) ? 0 : reader.GetDecimal(4)
                    };
                }

                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ComandaUsoService] Erro ao obter uso ativo: {ex.Message}");
                LoggerService.Error(ex, $"[ComandaUsoService] Erro ao obter uso ativo da comanda {comandaId}");
                return null;
            }
        }

        /// <summary>
        /// Obtém histórico de usos de uma comanda
        /// </summary>
        public async Task<List<ComandaUso>> GetHistoricoUsosAsync(int comandaId)
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
                var usos = new List<ComandaUso>();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string sql = @"
                    SELECT id, comanda_id, data_entrada, data_saida, valor_total
                    FROM comanda_uso
                    WHERE comanda_id = @comandaId
                    ORDER BY data_entrada DESC";

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@comandaId", comandaId);

                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    usos.Add(new ComandaUso
                    {
                        Id = reader.GetInt32(0),
                        ComandaId = reader.GetInt32(1),
                        DataEntrada = reader.GetDateTime(2),
                        DataSaida = reader.IsDBNull(3) ? null : reader.GetDateTime(3),
                        ValorTotal = reader.IsDBNull(4) ? 0 : reader.GetDecimal(4)
                    });
                }

                return usos;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ComandaUsoService] Erro ao obter histórico de usos: {ex.Message}");
                LoggerService.Error(ex, $"[ComandaUsoService] Erro ao obter histórico de usos da comanda {comandaId}");
                return new List<ComandaUso>();
            }
        }

        // ===== MÉTODOS SIMPLIFICADOS PARA INTEGRAÇÃO =====

        /// <summary>
        /// Inicia um uso e retorna apenas o ID (para uso pelo ComandaCoreService)
        /// </summary>
        public async Task<int> IniciarUsoSimplificadoAsync(int comandaId)
        {
            var (success, usoId, message) = await IniciarUsoAsync(comandaId, 0);
            
            if (!success)
            {
                throw new InvalidOperationException(message);
            }

            return usoId;
        }

        /// <summary>
        /// Finaliza um uso e retorna o ID do uso (para uso pelo ComandaCoreService)
        /// </summary>
        public async Task<int> FinalizarUsoSimplificadoAsync(int comandaId, decimal valorConsumo)
        {
            var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
            using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            // UPDATE atômico com OUTPUT — retorna o ID sem SELECT separado
            string sql = @"
                UPDATE comanda_uso WITH (UPDLOCK, ROWLOCK)
                SET    data_saida  = GETDATE(),
                       status      = 'FINALIZADO',
                       valor_total = @valorConsumo
                OUTPUT DELETED.id
                WHERE  comanda_id = @comandaId
                  AND  data_saida IS NULL";

            using var cmd = new SqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@comandaId", comandaId);
            cmd.Parameters.AddWithValue("@valorConsumo", valorConsumo);

            var result = await cmd.ExecuteScalarAsync();
            if (result == null || result == DBNull.Value)
                throw new InvalidOperationException("Nenhum uso ativo encontrado para esta comanda");

            return Convert.ToInt32(result);
        }
    }
}



