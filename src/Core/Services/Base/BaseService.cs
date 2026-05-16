using System.Data.SqlClient;
using comandasXml.Services.Exceptions;

namespace comandasXml.Services.Base
{
    /// <summary>
    /// Serviço base para operações de banco de dados.
    /// Fornece funcionalidades comuns para todos os serviços.
    /// </summary>
    public abstract class BaseService
    {
        /// <summary>
        /// Detecta SqlException causada por perda de conectividade de rede (erros efêmeros).
        /// Usado pelo circuit breaker do ComandaMonitoramentoService e pelo DatabaseHealthService.
        /// Codes: 64=network name, -2=timeout, 2/53/40=connection errors.
        /// </summary>
        protected internal static bool IsNetworkSqlException(Exception ex)
        {
            var sqlEx = ex as SqlException ?? ex.InnerException as SqlException;
            return sqlEx != null && sqlEx.Number is 64 or -2 or 2 or 40 or 53;
        }
        /// <summary>
        /// Retorna a connection string via DatabaseConnectionManager (singleton com cache).
        /// Lança DatabaseNotConfiguredException se nenhuma configuração válida for encontrada,
        /// garantindo que nunca tentemos conectar a um LocalDB inexistente.
        /// </summary>
        protected string GetConnectionString()
        {
            return DatabaseConnectionManager.Instance.GetConnectionString();
        }

        /// <summary>
        /// Cria uma nova conexão com o banco de dados.
        /// Propaga DatabaseNotConfiguredException para tratamento centralizado não IPCManager.
        /// </summary>
        protected async Task<SqlConnection> CreateConnectionAsync()
        {
            var connectionString = GetConnectionString();
            var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();
            return connection;
        }

        /// <summary>
        /// Executa uma query que retorna um valor escalar
        /// </summary>
        protected async Task<T?> ExecuteScalarAsync<T>(string sql, params SqlParameter[] parameters)
        {
            using var connection = await CreateConnectionAsync();
            using var command = new SqlCommand(sql, connection);

            if (parameters != null)
            {
                command.Parameters.AddRange(parameters);
            }

            var result = await command.ExecuteScalarAsync();

            if (result == null || result == DBNull.Value)
            {
                return default;
            }

            return (T)Convert.ChangeType(result, typeof(T));
        }

        /// <summary>
        /// Executa uma query que não retorna resultados
        /// </summary>
        protected async Task<int> ExecuteNonQueryAsync(string sql, params SqlParameter[] parameters)
        {
            using var connection = await CreateConnectionAsync();
            using var command = new SqlCommand(sql, connection);

            if (parameters != null)
            {
                command.Parameters.AddRange(parameters);
            }

            return await command.ExecuteNonQueryAsync();
        }

        /// <summary>
        /// Log padronizado
        /// </summary>
        protected void Log(string message)
        {
            LoggerService.Operational(GetType().Name, message);
        }

        /// <summary>
        /// Log de erro padronizado
        /// </summary>
        protected void LogError(string message, Exception? ex = null)
        {
            if (ex != null)
                LoggerService.Error(ex, $"[{GetType().Name}] {message}");
            else
                LoggerService.Error($"[{GetType().Name}] {message}");
        }

        /// <summary>
        /// Log de sucesso padronizado
        /// </summary>
        protected void LogSuccess(string message)
        {
            LoggerService.Operational(GetType().Name, message);
        }
    }
}
