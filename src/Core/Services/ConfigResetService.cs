using System.Data.SqlClient;
using System.Text.Json;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço para resetar configurações da aplicação
    /// </summary>
    public class ConfigResetService
    {
        /// <summary>
        /// Reseta todas as configurações da aplicação
        /// Mantém: usuários, comandas, histórico de eventos
        /// Remove: configurações de pasta XML, configurações customizadas
        /// </summary>
        public async Task<(bool success, string message)> ResetConfigurationsAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // 1. Limpar tabela AppSettings (configurações de pasta XML, etc)
                string deleteAppSettingsSql = "DELETE FROM AppSettings";
                using var deleteAppSettingsCmd = new SqlCommand(deleteAppSettingsSql, connection);
                var appSettingsDeleted = await deleteAppSettingsCmd.ExecuteNonQueryAsync();

                Console.WriteLine($"[ConfigResetService] ? {appSettingsDeleted} configurações removidas de AppSettings");

                // 2. Limpar tabela Config (configurações gerais)
                string deleteConfigSql = "DELETE FROM Config";
                using var deleteConfigCmd = new SqlCommand(deleteConfigSql, connection);
                var configDeleted = await deleteConfigCmd.ExecuteNonQueryAsync();

                Console.WriteLine($"[ConfigResetService] ? {configDeleted} configurações removidas de Config");

                // 3. Reinserir configurações padrão na tabela Config
                string insertDefaultConfigSql = @"
                    INSERT INTO Config (ConfigKey, ConfigValue, Description)
                    VALUES 
                        ('SystemVersion', '2.6.0', 'Versão do sistema'),
                        ('DatabaseType', 'local', 'Tipo de banco de dados'),
                        ('SetupCompleted', @completedDate, 'Data de conclusão do setup')";

                using var insertConfigCmd = new SqlCommand(insertDefaultConfigSql, connection);
                insertConfigCmd.Parameters.AddWithValue("@completedDate", DateTime.UtcNow.ToString("o"));
                await insertConfigCmd.ExecuteNonQueryAsync();

                Console.WriteLine($"[ConfigResetService] ? Configurações padrão reinseridas");

                // 4. Reinserir setting padrão para pasta XML (vazio)
                string insertXmlPathSql = @"
                    INSERT INTO AppSettings ([Key], [Value], UpdatedAt)
                    VALUES ('CAMINHO_PASTA_XML', '', GETDATE())";

                using var insertXmlPathCmd = new SqlCommand(insertXmlPathSql, connection);
                await insertXmlPathCmd.ExecuteNonQueryAsync();

                Console.WriteLine($"[ConfigResetService] ? Setting CAMINHO_PASTA_XML reinicializado");

                return (true, "Configurações resetadas com sucesso");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ConfigResetService] ? Erro ao resetar configurações: {ex.Message}");
                return (false, $"Erro ao resetar configurações: {ex.Message}");
            }
        }

        /// <summary>
        /// Reseta apenas a configuração de pasta XML
        /// </summary>
        public async Task<(bool success, string message)> ResetXmlFolderConfigAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Atualizar para vazio
                string updateSql = @"
                    UPDATE AppSettings 
                    SET [Value] = '', UpdatedAt = GETDATE() 
                    WHERE [Key] = 'CAMINHO_PASTA_XML'";

                using var updateCmd = new SqlCommand(updateSql, connection);
                var rowsAffected = await updateCmd.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                {
                    // Se não existe, inserir
                    string insertSql = @"
                        INSERT INTO AppSettings ([Key], [Value], UpdatedAt)
                        VALUES ('CAMINHO_PASTA_XML', '', GETDATE())";

                    using var insertCmd = new SqlCommand(insertSql, connection);
                    await insertCmd.ExecuteNonQueryAsync();
                }

                Console.WriteLine($"[ConfigResetService] ? Pasta XML resetada");

                return (true, "Configuração de pasta XML resetada");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ConfigResetService] ? Erro ao resetar pasta XML: {ex.Message}");
                return (false, $"Erro ao resetar pasta XML: {ex.Message}");
            }
        }

        /// <summary>
        /// Obtém estatísticas do banco antes do reset (para informar usuário)
        /// </summary>
        public async Task<ResetStatistics?> GetResetStatisticsAsync()
        {
            try
            {
                var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                var stats = new ResetStatistics();

                // Contar configurações
                string countConfigSql = "SELECT COUNT(*) FROM Config";
                using var countConfigCmd = new SqlCommand(countConfigSql, connection);
                stats.ConfigCount = (int)await countConfigCmd.ExecuteScalarAsync();

                // Contar settings
                string countAppSettingsSql = "SELECT COUNT(*) FROM AppSettings";
                using var countAppSettingsCmd = new SqlCommand(countAppSettingsSql, connection);
                stats.AppSettingsCount = (int)await countAppSettingsCmd.ExecuteScalarAsync();

                // Contar usuários (não será deletado)
                string countUsersSql = "SELECT COUNT(*) FROM Users";
                using var countUsersCmd = new SqlCommand(countUsersSql, connection);
                stats.UsersCount = (int)await countUsersCmd.ExecuteScalarAsync();

                // Contar comandas (não será deletado)
                string countComandasSql = "SELECT COUNT(*) FROM comanda";
                using var countComandasCmd = new SqlCommand(countComandasSql, connection);
                stats.ComandasCount = (int)await countComandasCmd.ExecuteScalarAsync();

                return stats;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ConfigResetService] Erro ao obter estatísticas: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Reseta o arquivo appsettings.json para permitir nova configuração de banco
        /// </summary>
        public void ResetAppSettings()
        {
            try
            {
                string appSettingsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");

                Console.WriteLine($"[ConfigResetService] Resetando appsettings.json em: {appSettingsPath}");

                // Criar appsettings.json vazio/padrão
                var defaultSettings = new
                {
                    Database = new
                    {
                        Type = "",
                        ConnectionString = "",
                        SetupCompleted = false
                    }
                };

                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(defaultSettings, options);
                File.WriteAllText(appSettingsPath, json);

                Console.WriteLine("[ConfigResetService] ? appsettings.json resetado com SetupCompleted=false");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ConfigResetService] ? Erro ao resetar appsettings.json: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Reset completo do sistema para permitir nova configuração de banco
        /// </summary>
        public async Task<(bool success, string message)> ResetForNewSetupAsync()
        {
            try
            {
                Console.WriteLine("[ConfigResetService] ========================================");
                Console.WriteLine("[ConfigResetService] INICIANDO RESET COMPLETO DO SISTEMA");
                Console.WriteLine("[ConfigResetService] ========================================");

                // 1. Resetar appsettings.json (SetupCompleted = false)
                ResetAppSettings();

                // 2. Tentar limpar tabelas do banco (se existir conexão)
                try
                {
                    var connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
                    if (!string.IsNullOrEmpty(connectionString))
                    {
                        using var connection = new SqlConnection(connectionString);
                        await connection.OpenAsync();

                        // Limpar Config
                        using var deleteConfigCmd = new SqlCommand("DELETE FROM Config", connection);
                        await deleteConfigCmd.ExecuteNonQueryAsync();

                        // Limpar AppSettings
                        using var deleteAppSettingsCmd = new SqlCommand("DELETE FROM AppSettings", connection);
                        await deleteAppSettingsCmd.ExecuteNonQueryAsync();

                        Console.WriteLine("[ConfigResetService] ? Tabelas Config e AppSettings limpas");
                    }
                }
                catch (Exception dbEx)
                {
                    // Não é erro crítico - o banco pode não existir ainda
                    Console.WriteLine($"[ConfigResetService] ?? Não foi possível limpar banco (esperado se não configurado): {dbEx.Message}");
                }

                Console.WriteLine("[ConfigResetService] ========================================");
                Console.WriteLine("[ConfigResetService] RESET COMPLETO FINALIZADO");
                Console.WriteLine("[ConfigResetService] ========================================");

                return (true, "Sistema resetado para nova configuração");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ConfigResetService] ? Erro não reset completo: {ex.Message}");
                return (false, $"Erro não reset: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Estatísticas do banco antes do reset
    /// </summary>
    public class ResetStatistics
    {
        public int ConfigCount { get; set; }
        public int AppSettingsCount { get; set; }
        public int UsersCount { get; set; }
        public int ComandasCount { get; set; }
    }
}
