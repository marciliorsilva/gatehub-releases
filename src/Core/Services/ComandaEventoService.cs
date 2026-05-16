using System.Data.SqlClient;
using System.Text.Json;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço para gerenciar eventos de comandas (bloqueios/liberações)
    /// </summary>
    public class ComandaEventoService
    {
        /// <summary>
        /// Registra um evento de comanda
        /// </summary>
        /// <param name="comandaId">ID da comanda</param>
        /// <param name="usoId">ID do uso (opcional, quando relacionado a um uso específico)</param>
        /// <param name="acao">Ação: BLOQUEADA ou LIBERADA</param>
        /// <param name="usuarioId">ID do usuário que realizou a ação</param>
        public async Task<(bool success, int eventoId, string message)> RegisterEventoAsync(int comandaId, int? usoId, string acao, int usuarioId)
        {
            try
            {
                LoggerService.Info($"[ComandaEventoService] Registrando evento: Comanda {comandaId}, Ação '{acao}', Usuário {usuarioId}");
                // Validar ação
                if (acao != "BLOQUEADA" && acao != "LIBERADA")
                {
                    return (false, 0, "Ação inválida. Use 'BLOQUEADA' ou 'LIBERADA'");
                }

                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string insertSql = @"
                    INSERT INTO comanda_evento (comanda_id, uso_id, acao, usuario_id, data_evento)
                    VALUES (@comandaId, @usoId, @acao, @usuarioId, GETDATE());
                    SELECT CAST(SCOPE_IDENTITY() as int);";

                using var command = new SqlCommand(insertSql, connection);
                command.Parameters.AddWithValue("@comandaId", comandaId);
                command.Parameters.AddWithValue("@usoId", (object?)usoId ?? DBNull.Value);
                command.Parameters.AddWithValue("@acao", acao);
                command.Parameters.AddWithValue("@usuarioId", usuarioId);

                var eventoId = (int)await command.ExecuteScalarAsync();

                Console.WriteLine($"[ComandaEventoService] ? Evento registrado: Comanda {comandaId}, Ação {acao}, Usuário {usuarioId}, ID {eventoId}");
                LoggerService.Info($"[ComandaEventoService] Evento registrado com sucesso: ID={eventoId}, Comanda={comandaId}, Ação={acao}");
                return (true, eventoId, "Evento registrado com sucesso");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ComandaEventoService] ? Erro ao registrar evento: {ex.Message}");
                LoggerService.Error(ex, $"[ComandaEventoService] Erro ao registrar evento para Comanda={comandaId}, Ação={acao}");
                return (false, 0, $"Erro ao registrar evento: {ex.Message}");
            }
        }

        /// <summary>
        /// Obtém o úúltimo evento de uma comanda
        /// </summary>
        public async Task<ComandaEvento?> GetUúltimoEventoAsync(int comandaId)
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string sql = @"
                    SELECT TOP 1 
                        ce.id, 
                        ce.comanda_id, 
                        ce.uso_id, 
                        ce.acao, 
                        ce.usuario_id, 
                        ce.data_evento,
                        u.Username,
                        u.FullName
                    FROM comanda_evento ce
                    INNER JOIN Users u ON ce.usuario_id = u.Id
                    WHERE ce.comanda_id = @comandaId
                    ORDER BY ce.data_evento DESC";

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@comandaId", comandaId);

                using var reader = await command.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    return new ComandaEvento
                    {
                        Id = reader.GetInt32(0),
                        ComandaId = reader.GetInt32(1),
                        UsoId = reader.IsDBNull(2) ? null : reader.GetInt32(2),
                        Acao = reader.GetString(3),
                        UsuarioId = reader.GetInt32(4),
                        DataEvento = reader.GetDateTime(5),
                        Username = reader.GetString(6),
                        FullName = reader.IsDBNull(7) ? null : reader.GetString(7)
                    };
                }

                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ComandaEventoService] Erro ao obter úúltimo evento: {ex.Message}");
                LoggerService.Error(ex, $"[ComandaEventoService] Erro ao obter úúltimo evento da comanda {comandaId}");
                return null;
            }
        }

        /// <summary>
        /// Obtém histórico de eventos de uma comanda
        /// </summary>
        public async Task<List<ComandaEvento>> GetHistoricoEventosAsync(int comandaId)
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
                var eventos = new List<ComandaEvento>();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                string sql = @"
                    SELECT 
                        ce.id, 
                        ce.comanda_id, 
                        ce.uso_id, 
                        ce.acao, 
                        ce.usuario_id, 
                        ce.data_evento,
                        u.Username,
                        u.FullName
                    FROM comanda_evento ce
                    INNER JOIN Users u ON ce.usuario_id = u.Id
                    WHERE ce.comanda_id = @comandaId
                    ORDER BY ce.data_evento DESC";

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@comandaId", comandaId);

                using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    eventos.Add(new ComandaEvento
                    {
                        Id = reader.GetInt32(0),
                        ComandaId = reader.GetInt32(1),
                        UsoId = reader.IsDBNull(2) ? null : reader.GetInt32(2),
                        Acao = reader.GetString(3),
                        UsuarioId = reader.GetInt32(4),
                        DataEvento = reader.GetDateTime(5),
                        Username = reader.GetString(6),
                        FullName = reader.IsDBNull(7) ? null : reader.GetString(7)
                    });
                }

                return eventos;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ComandaEventoService] Erro ao obter histórico: {ex.Message}");
                LoggerService.Error(ex, $"[ComandaEventoService] Erro ao obter histórico de eventos da comanda {comandaId}");
                return new List<ComandaEvento>();
            }
        }

        // ===== MÉTODOS SIMPLIFICADOS PARA INTEGRAÇÃO =====

        /// <summary>
        /// Registra um evento e lança exceção em caso de falha (para uso pelo ComandaCoreService)
        /// </summary>
        public async Task RegistrarEventoAsync(int comandaId, int usoId, string acao, int usuarioId)
        {
            var (success, eventoId, message) = await RegisterEventoAsync(comandaId, usoId, acao, usuarioId);
            
            if (!success)
            {
                throw new InvalidOperationException(message);
            }
        }
    }

    /// <summary>
    /// Modelo de evento de comanda
    /// </summary>
    public class ComandaEvento
    {
        public int Id { get; set; }
        public int ComandaId { get; set; }
        public int? UsoId { get; set; }
        public string Acao { get; set; } = string.Empty;
        public int UsuarioId { get; set; }
        public DateTime DataEvento { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? FullName { get; set; }
    }
}



