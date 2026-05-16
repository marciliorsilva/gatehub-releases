using System.Data.SqlClient;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço de autenticação de usuários
    /// </summary>
    public class AuthenticationService
    {
        private readonly DatabaseConfigService _configService;

        public AuthenticationService(DatabaseConfigService configService)
        {
            _configService = configService;
        }

        /// <summary>
        /// Autentica um usuário. Suporta hash v1 (SHA256) e v2 (PBKDF2).
        /// Após login com hash v1 bem-sucedido, atualiza automaticamente para v2.
        /// </summary>
        public async Task<(bool success, string message, UserInfo? user)> AuthenticateAsync(
            string username,
            string password,
            string? connectionString = null)
        {
            try
            {
                LoggerService.LogAuthEvent("LOGIN_ATTEMPT", username, true, "Tentativa de login iniciada");

                if (string.IsNullOrEmpty(connectionString))
                {
                    connectionString = await GetStoredConnectionStringAsync();
                    if (string.IsNullOrEmpty(connectionString))
                        return (false, "Banco de dados não configurado. Execute o setup primeiro.", null);
                }

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Buscar usuário pelo username (sem filtrar pelo hash — suporta v1 e v2)
                const string sql = @"
                    SELECT
                        Id, Username, FullName, Email, Role, IsActive,
                        CreatedAt, LastLogin,
                        ISNULL(PasswordResetRequired, 0) AS PasswordResetRequired,
                        PasswordHash,
                        ISNULL(PasswordHashVersion, 1) AS PasswordHashVersion,
                        PasswordSalt
                    FROM Users
                    WHERE Username = @Username";

                using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@Username", username);

                using var reader = await command.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                {
                    LoggerService.Warning($"Falha de login: usuário não encontrado — {username}");
                    return (false, "Usuário ou senha incorretos", null);
                }

                bool isActive = reader.GetBoolean(reader.GetOrdinal("IsActive"));
                if (!isActive)
                {
                    LoggerService.Warning($"Falha de login: usuário {username} inativo");
                    return (false, "Usuário inativo. Contate o administrador.", null);
                }

                string storedHash    = reader.GetString(reader.GetOrdinal("PasswordHash"));
                int    hashVersion   = reader.GetInt32(reader.GetOrdinal("PasswordHashVersion"));
                string? storedSalt   = reader.IsDBNull(reader.GetOrdinal("PasswordSalt"))
                                           ? null
                                           : reader.GetString(reader.GetOrdinal("PasswordSalt"));

                if (!PasswordHashingService.Verify(password, storedHash, storedSalt, hashVersion))
                {
                    LoggerService.Warning($"Falha de login: senha incorreta para {username}");
                    return (false, "Usuário ou senha incorretos", null);
                }

                var user = new UserInfo
                {
                    Id                    = reader.GetInt32(reader.GetOrdinal("Id")),
                    Username              = reader.GetString(reader.GetOrdinal("Username")),
                    FullName              = reader.IsDBNull(reader.GetOrdinal("FullName")) ? null : reader.GetString(reader.GetOrdinal("FullName")),
                    Email                 = reader.IsDBNull(reader.GetOrdinal("Email"))    ? null : reader.GetString(reader.GetOrdinal("Email")),
                    Role                  = reader.GetString(reader.GetOrdinal("Role")),
                    IsActive              = isActive,
                    CreatedAt             = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
                    LastLogin             = reader.IsDBNull(reader.GetOrdinal("LastLogin")) ? null : reader.GetDateTime(reader.GetOrdinal("LastLogin")),
                    PasswordResetRequired = reader.GetBoolean(reader.GetOrdinal("PasswordResetRequired"))
                };

                reader.Close();

                // Atualizar LastLogin
                await UpdateLastLoginAsync(connection, user.Id);

                // Migrar hash legado → PBKDF2 de forma transparente
                if (hashVersion == (int)PasswordHashVersion.Sha256)
                    await UpgradePasswordHashAsync(connection, user.Id, password);

                LoggerService.LogAuthEvent("LOGIN_SUCCESS", username, true, $"ID: {user.Id}, Role: {user.Role}");
                LoggerService.Operational("Auth", $"Login bem-sucedido — userId={user.Id} role={user.Role}");
                return (true, "Autenticação bem-sucedida", user);
            }
            catch (SqlException ex)
            {
                LoggerService.Error(ex, $"Erro SQL na autenticação do usuário {username}");
                return (false, $"Erro ao conectar ao banco de dados: {ex.Message}", null);
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, $"Erro na autenticação do usuário {username}");
                return (false, $"Erro na autenticação: {ex.Message}", null);
            }
        }

        /// <summary>
        /// Atualiza PasswordHash de v1 (SHA256) para v2 (PBKDF2) sem interromper o login.
        /// </summary>
        private static async Task UpgradePasswordHashAsync(SqlConnection connection, int userId, string password)
        {
            try
            {
                string salt    = PasswordHashingService.GenerateSalt();
                string newHash = PasswordHashingService.ComputePbkdf2(password, salt);

                const string sql = @"
                    UPDATE Users
                    SET PasswordHash        = @Hash,
                        PasswordSalt        = @Salt,
                        PasswordHashVersion = @Version,
                        UpdatedAt           = GETDATE()
                    WHERE Id = @Id";

                using var cmd = new SqlCommand(sql, connection);
                cmd.Parameters.AddWithValue("@Hash",    newHash);
                cmd.Parameters.AddWithValue("@Salt",    salt);
                cmd.Parameters.AddWithValue("@Version", (int)PasswordHashVersion.Pbkdf2Sha256);
                cmd.Parameters.AddWithValue("@Id",      userId);
                await cmd.ExecuteNonQueryAsync();

                LoggerService.Info($"[AuthenticationService] Hash de senha atualizado para PBKDF2 — userId={userId}");
            }
            catch (Exception ex)
            {
                // Não falha o login se a atualização do hash não funcionar
                LoggerService.Warning($"[AuthenticationService] Falha ao atualizar hash de senha: {ex.Message}");
            }
        }

        private static async Task UpdateLastLoginAsync(SqlConnection connection, int userId)
        {
            try
            {
                const string updateSql = @"UPDATE Users SET LastLogin = GETDATE(), UpdatedAt = GETDATE() WHERE Id = @UserId";
                using var command = new SqlCommand(updateSql, connection);
                command.Parameters.AddWithValue("@UserId", userId);
                await command.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                LoggerService.Warning($"Erro ao atualizar LastLogin: {ex.Message}");
            }
        }

        private async Task<string?> GetStoredConnectionStringAsync()
        {
            try
            {
                var config = _configService.GetDatabaseConfig();
                if (!string.IsNullOrEmpty(config.ConnectionString))
                    return config.ConnectionString;

                string localDbConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=MHAcessoDB;Integrated Security=true;TrustServerCertificate=true;";
                using var connection = new SqlConnection(localDbConnectionString);
                await connection.OpenAsync();
                connection.Close();
                return localDbConnectionString;
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "Erro ao obter connection string para autenticação");
                return null;
            }
        }

        public bool ValidateUsername(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return false;
            if (username.Length < 3 || username.Length > 50) return false;
            return username.All(c => char.IsLetterOrDigit(c) || c == '_');
        }

        public bool ValidatePassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password)) return false;
            return password.Length >= 3;
        }
    }

    /// <summary>
    /// Informações do usuário autenticado.
    /// NUNCA retorna senha ou hash de senha.
    /// </summary>
    public class UserInfo
    {
        public int       Id                    { get; set; }
        public string    Username              { get; set; } = string.Empty;
        public string?   FullName              { get; set; }
        public string?   Email                 { get; set; }
        public string    Role                  { get; set; } = string.Empty;
        public bool      IsActive              { get; set; }
        public DateTime  CreatedAt             { get; set; }
        public DateTime? LastLogin             { get; set; }
        public bool      PasswordResetRequired { get; set; }

        public bool IsAdminMaster    => Role == Constants.UserRoles.ADMIN_MASTER;
        public bool IsAdmin          => Role == Constants.UserRoles.ADMIN || IsAdminMaster;
        public bool IsOperadorSaida  => Role == Constants.UserRoles.OPERADOR_SAIDA;
        public bool IsOperadorEntrada => Role == Constants.UserRoles.OPERADOR_ENTRADA;
        public bool IsOperadorGeral  => Role == Constants.UserRoles.OPERADOR_GERAL;

        public object ToSafeObject() => new
        {
            id                    = Id,
            username              = Username,
            fullName              = FullName,
            email                 = Email,
            role                  = Role,
            isActive              = IsActive,
            isAdminMaster         = IsAdminMaster,
            isAdmin               = IsAdmin,
            isOperadorSaida       = IsOperadorSaida,
            isOperadorEntrada     = IsOperadorEntrada,
            isOperadorGeral       = IsOperadorGeral,
            createdAt             = CreatedAt.ToString("o"),
            lastLogin             = LastLogin?.ToString("o"),
            passwordResetRequired = PasswordResetRequired
        };
    }
}
