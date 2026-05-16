using System.Data.SqlClient;
using comandasXml.Models;

namespace comandasXml.Services
{
    /// <summary>
    /// Verifica a disponibilidade e integridade do banco de dados em 4 camadas:
    ///   1. Configuração — connection string presente?
    ///   2. Conectividade — servidor acessível? (com timeout e classificação de erro)
    ///   3. Existência do banco — InitialCatalog existe?
    ///   4. Esquema — tabelas obrigatórias presentes?
    /// </summary>
    public class DatabaseHealthService
    {
        /// <summary>
        /// Tabelas que DEVEM existir para a aplicação funcionar corretamente.
        /// </summary>
        private static readonly string[] RequiredTables =
        {
            "Users",
            "Config",
            "AppSettings",
            "comanda",
            "comanda_uso",
            "comanda_evento",
            "cartao_fisico",
            "mesa",
            "qr_code",
            "registro_perda",
            "categoria_item",
            "item"
        };

        /// <summary>
        /// Timeout exclusivo para a verificação de saúde (mais curto que o de produção).
        /// </summary>
        private const int HealthCheckConnectTimeoutSeconds = 8;

        private readonly DatabaseConfigService _configService;

        public DatabaseHealthService(DatabaseConfigService configService)
        {
            _configService = configService;
        }

        /// <summary>
        /// Executa a verificação completa das 4 camadas e retorna o resultado classificado.
        /// </summary>
        public async Task<DatabaseHealthResult> CheckAsync()
        {
            Console.WriteLine("[DatabaseHealthService] Iniciando verificação de saúde do banco...");

            // ── Camada 1: Configuração ──────────────────────────────────────────────
            var config = _configService.GetDatabaseConfig();

            if (string.IsNullOrWhiteSpace(config.ConnectionString))
            {
                Console.WriteLine("[DatabaseHealthService] Camada 1 FALHOU: connection string ausente.");
                return new DatabaseHealthResult
                {
                    State = DatabaseHealthState.MissingConfiguration,
                    Message = "Banco de dados não configurado. Execute o assistente de configuração."
                };
            }

            // ── Camada 2: Conectividade ─────────────────────────────────────────────
            // Aplicar timeout reduzido para health check
            string healthConnString;
            try
            {
                var builder = new SqlConnectionStringBuilder(config.ConnectionString)
                {
                    ConnectTimeout = HealthCheckConnectTimeoutSeconds
                };
                healthConnString = builder.ConnectionString;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DatabaseHealthService] Connection string inválida: {ex.Message}");
                return new DatabaseHealthResult
                {
                    State = DatabaseHealthState.MissingConfiguration,
                    Message = "Connection string inválida ou corrompida.",
                    TechnicalDetail = ex.Message
                };
            }

            SqlConnection connection;
            try
            {
                connection = new SqlConnection(healthConnString);
                await connection.OpenAsync();
                Console.WriteLine("[DatabaseHealthService] Camada 2 OK: conexão estabelecida.");
            }
            catch (SqlException ex)
            {
                Console.WriteLine($"[DatabaseHealthService] Camada 2/3 FALHOU: SqlException #{ex.Number}: {ex.Message}");
                return ClassifySqlException(ex);
            }
            catch (TaskCanceledException)
            {
                Console.WriteLine("[DatabaseHealthService] Camada 2 FALHOU: timeout.");
                return new DatabaseHealthResult
                {
                    State = DatabaseHealthState.Timeout,
                    Message = $"Tempo esgotado ao conectar ao banco de dados ({HealthCheckConnectTimeoutSeconds}s).",
                    TechnicalDetail = "Connect timeout exceeded"
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DatabaseHealthService] Camada 2 FALHOU: {ex.Message}");
                return new DatabaseHealthResult
                {
                    State = DatabaseHealthState.Unavailable,
                    Message = "Não foi possível conectar ao banco de dados.",
                    TechnicalDetail = ex.Message
                };
            }

            // ── Camadas 3 e 4: Existência + Esquema ────────────────────────────────
            using (connection)
            {
                try
                {
                    var missingTables = await CheckRequiredTablesAsync(connection);

                    if (missingTables.Count > 0)
                    {
                        Console.WriteLine($"[DatabaseHealthService] Camada 4 FALHOU: {missingTables.Count} tabela(s) ausente(s).");
                        return new DatabaseHealthResult
                        {
                            State = DatabaseHealthState.SchemaInvalid,
                            Message = "Esquema do banco de dados incompleto. O banco pode precisar ser recriado.",
                            MissingTables = missingTables,
                            TechnicalDetail = $"Tabelas ausentes: {string.Join(", ", missingTables)}"
                        };
                    }

                    var indexExists = await CheckComandaUsoActiveUniqueIndexAsync(connection);
                    var duplicateActiveUsages = await CheckDuplicateActiveComandaUsosAsync(connection);

                    if (!indexExists || duplicateActiveUsages.Count > 0)
                    {
                        Console.WriteLine("[DatabaseHealthService] Camada 4 FALHOU: integridade de comanda_uso degradada.");
                        return new DatabaseHealthResult
                        {
                            State = DatabaseHealthState.Degraded,
                            Message = duplicateActiveUsages.Count > 0
                                ? "Banco possui comandas com mais de um uso ativo. Corrija antes de operar em múltiplas máquinas."
                                : "Índice único de uso ativo da comanda não encontrado. Execute as migrações antes de operar em múltiplas máquinas.",
                            TechnicalDetail = duplicateActiveUsages.Count > 0
                                ? $"Duplicidades em comanda_uso: {duplicateActiveUsages.Count} caso(s) retornado(s)"
                                : "Índice UX_ComandaUso_AtivoUnico ausente",
                            ComandaUsoActiveUniqueIndexExists = indexExists,
                            DuplicateActiveComandaUsos = duplicateActiveUsages
                        };
                    }

                    Console.WriteLine("[DatabaseHealthService] Verificação concluída: banco saudável.");
                    return new DatabaseHealthResult
                    {
                        State = DatabaseHealthState.Healthy,
                        Message = "Banco de dados disponível e íntegro.",
                        ComandaUsoActiveUniqueIndexExists = indexExists,
                        DuplicateActiveComandaUsos = duplicateActiveUsages
                    };
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[DatabaseHealthService] Camada 4 FALHOU: {ex.Message}");
                    return new DatabaseHealthResult
                    {
                        State = DatabaseHealthState.UnknownError,
                        Message = "Erro ao verificar estrutura do banco de dados.",
                        TechnicalDetail = ex.Message
                    };
                }
            }
        }

        // ── Helpers ────────────────────────────────────────────────────────────────

        private static async Task<bool> CheckComandaUsoActiveUniqueIndexAsync(SqlConnection connection)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                SELECT COUNT(1)
                FROM sys.indexes
                WHERE name = 'UX_ComandaUso_AtivoUnico'
                  AND object_id = OBJECT_ID('comanda_uso')";

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(result) > 0;
        }

        private static async Task<List<ComandaUsoDuplicateInfo>> CheckDuplicateActiveComandaUsosAsync(SqlConnection connection)
        {
            var duplicates = new List<ComandaUsoDuplicateInfo>();

            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                SELECT TOP (20) comanda_id, COUNT(*) AS total
                FROM comanda_uso
                WHERE data_saida IS NULL
                GROUP BY comanda_id
                HAVING COUNT(*) > 1
                ORDER BY total DESC, comanda_id";

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                duplicates.Add(new ComandaUsoDuplicateInfo
                {
                    ComandaId = reader.GetInt32(0),
                    Total = reader.GetInt32(1)
                });
            }

            return duplicates;
        }

        private static DatabaseHealthResult ClassifySqlException(SqlException ex)
        {
            // Números relevantes de SqlException:
            //   -2      → timeout de conexão
            //   2, 53   → servidor não encontrado / erro de rede
            //   18456   → login falhou (credenciais inválidas)
            //   4060    → banco não existe no servidor
            //   233     → servidor encerrou conexão (sem suporte a named pipes / SSL)

            return ex.Number switch
            {
                -2 => new DatabaseHealthResult
                {
                    State = DatabaseHealthState.Timeout,
                    Message = "Tempo esgotado ao tentar conectar ao banco de dados.",
                    TechnicalDetail = ex.Message
                },
                18456 => new DatabaseHealthResult
                {
                    State = DatabaseHealthState.InvalidCredentials,
                    Message = "Usuário ou senha inválidos para o banco de dados.",
                    TechnicalDetail = ex.Message
                },
                4060 => new DatabaseHealthResult
                {
                    State = DatabaseHealthState.DatabaseNotFound,
                    Message = "O banco de dados especificado não foi encontrado no servidor.",
                    TechnicalDetail = ex.Message
                },
                _ when (ex.Number == 2 || ex.Number == 53 ||
                         ex.Message.Contains("network", StringComparison.OrdinalIgnoreCase) ||
                         ex.Message.Contains("server", StringComparison.OrdinalIgnoreCase)) =>
                    new DatabaseHealthResult
                    {
                        State = DatabaseHealthState.Unavailable,
                        Message = "Servidor de banco de dados inacessível.",
                        TechnicalDetail = $"SQL Error {ex.Number}: {ex.Message}"
                    },
                _ => new DatabaseHealthResult
                {
                    State = DatabaseHealthState.UnknownError,
                    Message = "Erro ao conectar ao banco de dados.",
                    TechnicalDetail = $"SQL Error {ex.Number}: {ex.Message}"
                }
            };
        }

        private static async Task<List<string>> CheckRequiredTablesAsync(SqlConnection connection)
        {
            var existingTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                SELECT TABLE_NAME
                FROM INFORMATION_SCHEMA.TABLES
                WHERE TABLE_TYPE = 'BASE TABLE'";

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                existingTables.Add(reader.GetString(0));
            }

            return RequiredTables
                .Where(t => !existingTables.Contains(t))
                .ToList();
        }
    }
}
