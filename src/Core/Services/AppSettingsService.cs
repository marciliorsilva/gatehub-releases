using System.Data.SqlClient;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço para gerenciar configurações da aplicação com cache em memória
    /// </summary>
    public class AppSettingsService
    {
        private readonly Dictionary<string, string> _cache;
        private readonly SemaphoreSlim _cacheLock;

        public AppSettingsService()
        {
            _cache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            _cacheLock = new SemaphoreSlim(1, 1);
        }

        /// <summary>
        /// Obt??m um setting do banco (com cache)
        /// </summary>
        public async Task<(bool success, string? value, string message)> GetSettingAsync(string key)
        {
            try
            {
                bool alwaysReadFromDatabase =
                    key.Equals("CAMINHO_PASTA_XML",               StringComparison.OrdinalIgnoreCase) ||
                    key.Equals("ENABLE_XML_FOLDER_MONITORING",    StringComparison.OrdinalIgnoreCase) ||
                    key.Equals("ENABLE_TERMINAL_XML_EXPORT",      StringComparison.OrdinalIgnoreCase);

                // Verificar cache primeiro
                if (!alwaysReadFromDatabase)
                {
                    await _cacheLock.WaitAsync();
                    try
                    {
                        if (_cache.TryGetValue(key, out var cachedValue))
                        {
                            Console.WriteLine($"[AppSettingsService] Cache hit: {key}");
                            LoggerService.Debug($"[AppSettingsService] Cache hit para chave: {key}");
                            return (true, cachedValue, "Setting obtido do cache");
                        }
                    }
                    finally
                    {
                        _cacheLock.Release();
                    }
                }

                // Se não está não cache, buscar do banco
                string sql = "SELECT [Value] FROM AppSettings WHERE [Key] = @Key";

                string connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();
                
                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@Key", key);

                var result = await command.ExecuteScalarAsync();

                if (result == null || result == DBNull.Value)
                {
                    return (false, null, $"Setting '{key}' não encontrado");
                }

                string value = result.ToString() ?? string.Empty;

                // Atualizar cache
                await _cacheLock.WaitAsync();
                try
                {
                    _cache[key] = value;
                }
                finally
                {
                    _cacheLock.Release();
                }

                Console.WriteLine($"[AppSettingsService] Setting '{key}' carregado do banco");
                LoggerService.Debug(alwaysReadFromDatabase
                    ? $"[AppSettingsService] Setting '{key}' carregado do banco com sincronização imediata entre máquinas"
                    : $"[AppSettingsService] Setting '{key}' carregado do banco e adicionado ao cache");
                return (true, value, "Setting obtido");
            }
            catch (SqlException ex)
            {
                Console.WriteLine($"[AppSettingsService] Erro SQL ao buscar setting: {ex.Message}");
                LoggerService.Error(ex, $"[AppSettingsService] Erro SQL ao buscar setting '{key}'");
                return (false, null, $"Erro ao buscar setting: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AppSettingsService] Erro ao buscar setting: {ex.Message}");
                LoggerService.Error(ex, $"[AppSettingsService] Erro ao buscar setting '{key}'");
                return (false, null, $"Erro: {ex.Message}");
            }
        }

        /// <summary>
        /// Atualiza um setting não banco e não cache
        /// </summary>
        public async Task<(bool success, string message)> UpdateSettingAsync(string key, string value)
        {
            try
            {
                // Validar dados
                if (string.IsNullOrWhiteSpace(key))
                {
                    return (false, "Key não pode ser vazio");
                }

                if (value == null)
                {
                    value = string.Empty;
                }

                // Validar caminho se for CAMINHO_PASTA_XML
                if (key.Equals("CAMINHO_PASTA_XML", StringComparison.OrdinalIgnoreCase))
                {
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        var (isValid, validationMessage) = ValidateFolderPath(value);
                        if (!isValid)
                        {
                            return (false, validationMessage);
                        }
                    }
                }

                // Atualizar não banco
                string sql = @"
                    UPDATE AppSettings 
                    SET [Value] = @Value, UpdatedAt = GETDATE() 
                    WHERE [Key] = @Key";

                string connectionString = DatabaseConnectionManager.Instance.GetConnectionString();
                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();
                
                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@Key", key);
                command.Parameters.AddWithValue("@Value", value);

                int rowsAffected = await command.ExecuteNonQueryAsync();

                if (rowsAffected == 0)
                {
                    return (false, $"Setting '{key}' não encontrado");
                }

                // Atualizar cache
                await _cacheLock.WaitAsync();
                try
                {
                    _cache[key] = value;
                }
                finally
                {
                    _cacheLock.Release();
                }

                Console.WriteLine($"[AppSettingsService] Setting '{key}' atualizado");
                LoggerService.Debug($"[AppSettingsService] Setting '{key}' atualizado não banco e cache");
                return (true, "Setting atualizado com sucesso");
            }
            catch (SqlException ex)
            {
                Console.WriteLine($"[AppSettingsService] Erro SQL ao atualizar setting: {ex.Message}");
                LoggerService.Error(ex, $"[AppSettingsService] Erro SQL ao atualizar setting '{key}'");
                return (false, $"Erro ao atualizar setting: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AppSettingsService] Erro ao atualizar setting: {ex.Message}");
                LoggerService.Error(ex, $"[AppSettingsService] Erro ao atualizar setting '{key}'");
                return (false, $"Erro: {ex.Message}");
            }
        }

        /// <summary>
        /// Valida se o caminho da pasta existe e é acessível
        /// </summary>
        private (bool isValid, string message) ValidateFolderPath(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path))
                {
                    return (false, "Caminho não pode ser vazio");
                }

                // Verificar se é um caminho de rede ou local válido
                if (!path.StartsWith(@"\\") && !Path.IsPathRooted(path))
                {
                    return (false, "Caminho inválido. Use um caminho absoluto (ex: C:\\Pasta ou \\\\Servidor\\Pasta)");
                }

                // Verificar se a pasta existe
                if (!Directory.Exists(path))
                {
                    return (false, "Pasta não encontrada. Verifique se o caminho está correto e acessível.");
                }

                // Testar permissão de escrita
                string testFile = Path.Combine(path, $"test_{Guid.NewGuid()}.tmp");
                try
                {
                    File.WriteAllText(testFile, "test");
                    File.Delete(testFile);
                }
                catch (UnauthorizedAccessException)
                {
                    return (false, "Sem permissão de escrita na pasta. Verifique as permissões.");
                }
                catch (Exception ex)
                {
                    return (false, $"Erro ao testar escrita na pasta: {ex.Message}");
                }

                return (true, "Caminho válido e acessível");
            }
            catch (Exception ex)
            {
                return (false, $"Erro ao validar caminho: {ex.Message}");
            }
        }

        /// <summary>
        /// Limpa o cache de configurações
        /// </summary>
        public async Task ClearCacheAsync()
        {
            await _cacheLock.WaitAsync();
            try
            {
                _cache.Clear();
                Console.WriteLine("[AppSettingsService] Cache limpo");
                LoggerService.Debug("[AppSettingsService] Cache de configurações limpo");
            }
            finally
            {
                _cacheLock.Release();
            }
        }

        /// <summary>
        /// Obtém o caminho da pasta XML (método específico)
        /// </summary>
        public async Task<(bool success, string? path, string message)> GetXmlFolderPathAsync()
        {
            return await GetSettingAsync("CAMINHO_PASTA_XML");
        }

        /// <summary>
        /// Atualiza o caminho da pasta XML (método específico)
        /// </summary>
        public async Task<(bool success, string message)> UpdateXmlFolderPathAsync(string path)
        {
            return await UpdateSettingAsync("CAMINHO_PASTA_XML", path);
        }

        /// <summary>
        /// Retorna true se o monitoramento de pasta XML está habilitado (padrão: true).
        /// </summary>
        public async Task<bool> GetEnableXmlFolderMonitoringAsync()
        {
            var (ok, value, _) = await GetSettingAsync("ENABLE_XML_FOLDER_MONITORING");
            if (!ok || string.IsNullOrWhiteSpace(value)) return true;
            return !string.Equals(value.Trim(), "false", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Retorna true se a exportação de XML pelos terminais está habilitada (padrão: true).
        /// </summary>
        public async Task<bool> GetEnableTerminalXmlExportAsync()
        {
            var (ok, value, _) = await GetSettingAsync("ENABLE_TERMINAL_XML_EXPORT");
            if (!ok || string.IsNullOrWhiteSpace(value)) return true;
            return !string.Equals(value.Trim(), "false", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Valida a configuração da pasta XML
        /// Verifica se está configurada, se existe e se tem permissão de escrita
        /// </summary>
        public async Task<(bool isValid, string message)> ValidateXmlFolderConfigurationAsync()
        {
            try
            {
                // 1. Obter configuração
                var (success, path, message) = await GetXmlFolderPathAsync();

                if (!success || string.IsNullOrWhiteSpace(path))
                {
                    return (false, "A pasta de rede para XMLs não está configurada. Contate o Administrador para configurar.");
                }

                // 2. Validar caminho
                var (isValid, validationMessage) = ValidateFolderPath(path);

                if (!isValid)
                {
                    return (false, $"Configuração de pasta XML inválida: {validationMessage}. Contate o Administrador.");
                }

                return (true, "Pasta XML configurada e válida");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[AppSettingsService] Erro ao validar configuração XML: {ex.Message}");
                LoggerService.Error(ex, "[AppSettingsService] Erro ao validar configuração da pasta XML");
                return (false, "Erro ao verificar configuração da pasta XML. Contate o Administrador.");
            }
        }
    }
}

