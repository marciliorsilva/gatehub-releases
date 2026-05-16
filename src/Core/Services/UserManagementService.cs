using System.Data.SqlClient;
using System.Globalization;
using System.Text;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço de gerenciamento de usuários
    /// </summary>
    public class UserManagementService
    {
        private readonly AuthorizationService _authService;
        private readonly DatabaseConfigService _configService;

        public UserManagementService(DatabaseConfigService configService)
        {
            _authService = new AuthorizationService();
            _configService = configService;
        }

        /// <summary>
        /// Resultado de operação de usuário
        /// </summary>
        public class UserOperationResult
        {
            public bool Success { get; set; }
            public string Message { get; set; } = string.Empty;
            public string? ErrorCode { get; set; }
            public UserInfo? User { get; set; }
        }

        /// <summary>
        /// Cria um novo usuário
        /// </summary>
        public async Task<UserOperationResult> CreateUserAsync(
            UserInfo currentUser,
            string username,
            string password,
            string fullName,
            string? email,
            string role,
            string? connectionString = null)
        {
            try
            {
                // Normalizar role para aceitar labels, valores com espaços ou acentos
                role = NormalizeRole(role);

                Console.WriteLine("\n==========================================");
                Console.WriteLine("USER MANAGEMENT SERVICE - CREATE USER");
                Console.WriteLine("==========================================");
                Console.WriteLine($"[UserMgmt] Tentativa de criação de usuário: {username} com role {role} por {currentUser.Username}");
                LoggerService.Info($"[UserManagementService] Criação de usuário: '{username}' role={role} solicitado por {currentUser.Username}");

                // Verificar autorização
                var authResult = _authService.CanCreateUser(currentUser, role);
                if (!authResult.IsAuthorized)
                {
                    Console.WriteLine($"[UserMgmt] ? Autorização negada: {authResult.ErrorMessage}");
                    Console.WriteLine("==========================================\n");
                    return new UserOperationResult
                    {
                        Success = false,
                        Message = authResult.ErrorMessage!,
                        ErrorCode = authResult.ErrorCode
                    };
                }

                Console.WriteLine("[UserMgmt] ? Autorização concedida");

                // Validar dados
                if (string.IsNullOrWhiteSpace(username) || username.Length < 3)
                {
                    Console.WriteLine("[UserMgmt] ? Username inválido");
                    Console.WriteLine("==========================================\n");
                    return new UserOperationResult
                    {
                        Success = false,
                        Message = "Nome de usuário deve ter não mínimo 3 caracteres",
                        ErrorCode = "INVALID_USERNAME"
                    };
                }

                if (string.IsNullOrWhiteSpace(password) || password.Length < 3)
                {
                    Console.WriteLine("[UserMgmt] ? Senha inválida");
                    Console.WriteLine("==========================================\n");
                    return new UserOperationResult
                    {
                        Success = false,
                        Message = "Senha deve ter não mínimo 3 caracteres",
                        ErrorCode = "INVALID_PASSWORD"
                    };
                }
                
                Console.WriteLine("[UserMgmt] ? Validações de dados OK");

                // Obter connection string
                if (string.IsNullOrEmpty(connectionString))
                {
                    connectionString = await GetStoredConnectionStringAsync();
                    if (string.IsNullOrEmpty(connectionString))
                    {
                        Console.WriteLine("[UserMgmt] ? Connection string não encontrada");
                        Console.WriteLine("==========================================\n");
                        return new UserOperationResult
                        {
                            Success = false,
                            Message = "Banco de dados não configurado",
                            ErrorCode = "DATABASE_NOT_CONFIGURED"
                        };
                    }
                }
                
                Console.WriteLine($"[UserMgmt] ? Connection string obtida: {connectionString.Substring(0, Math.Min(50, connectionString.Length))}...");

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();
                Console.WriteLine("[UserMgmt] ? Conexão com banco aberta");

                // Verificar se username já existe
                string checkSql = "SELECT COUNT(*) FROM Users WHERE Username = @Username";
                using (var checkCmd = new SqlCommand(checkSql, connection))
                {
                    checkCmd.Parameters.AddWithValue("@Username", username);
                    int count = (int)await checkCmd.ExecuteScalarAsync();

                    if (count > 0)
                    {
                        Console.WriteLine($"[UserMgmt] ? Username '{username}' já existe não banco");
                        Console.WriteLine("==========================================\n");
                        return new UserOperationResult
                        {
                            Success = false,
                            Message = "Nome de usuário já existe",
                            ErrorCode = "USERNAME_EXISTS"
                        };
                    }
                }
                
                Console.WriteLine($"[UserMgmt] ? Username '{username}' disponível");

                // Hash da senha (PBKDF2 v2)
                string salt = PasswordHashingService.GenerateSalt();
                string passwordHash = PasswordHashingService.ComputePbkdf2(password, salt);
                Console.WriteLine($"[UserMgmt] ? Hash da senha computado (PBKDF2)");

                // Inserir usuário
                string insertSql = @"
                    INSERT INTO Users (Username, PasswordHash, PasswordSalt, PasswordHashVersion, FullName, Email, Role, IsActive, CreatedAt, UpdatedAt)
                    OUTPUT INSERTED.Id, INSERTED.Username, INSERTED.FullName, INSERTED.Email, INSERTED.Role, INSERTED.IsActive, INSERTED.CreatedAt, INSERTED.LastLogin
                    VALUES (@Username, @PasswordHash, @PasswordSalt, @PasswordHashVersion, @FullName, @Email, @Role, 1, GETDATE(), GETDATE())";

                Console.WriteLine("[UserMgmt] Executando INSERT não banco...");
                Console.WriteLine($"[UserMgmt] SQL: {insertSql}");
                Console.WriteLine($"[UserMgmt] Parâmetros:");
                Console.WriteLine($"   @Username: {username}");
                Console.WriteLine($"   @FullName: {fullName}");
                Console.WriteLine($"   @Email: {email ?? "(NULL)"}");
                Console.WriteLine($"   @Role: {role}");

                using var insertCmd = new SqlCommand(insertSql, connection);
                insertCmd.Parameters.AddWithValue("@Username", username);
                insertCmd.Parameters.AddWithValue("@PasswordHash", passwordHash);
                insertCmd.Parameters.AddWithValue("@PasswordSalt", salt);
                insertCmd.Parameters.AddWithValue("@PasswordHashVersion", (int)PasswordHashVersion.Pbkdf2Sha256);
                insertCmd.Parameters.AddWithValue("@FullName", fullName);
                insertCmd.Parameters.AddWithValue("@Email", email ?? (object)DBNull.Value);
                insertCmd.Parameters.AddWithValue("@Role", role);

                using var reader = await insertCmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    var newUser = new UserInfo
                    {
                        Id = reader.GetInt32(0),
                        Username = reader.GetString(1),
                        FullName = reader.IsDBNull(2) ? null : reader.GetString(2),
                        Email = reader.IsDBNull(3) ? null : reader.GetString(3),
                        Role = reader.GetString(4),
                        IsActive = reader.GetBoolean(5),
                        CreatedAt = reader.GetDateTime(6),
                        LastLogin = reader.IsDBNull(7) ? null : reader.GetDateTime(7)
                    };

                    Console.WriteLine($"[UserMgmt] ? Usuário criado com sucesso!");
                    Console.WriteLine($"[UserMgmt] ID gerado: {newUser.Id}");
                    Console.WriteLine($"[UserMgmt] Username: {newUser.Username}");
                    Console.WriteLine("==========================================\n");
                    LoggerService.Info($"[UserManagementService] Usuário criado com sucesso: ID={newUser.Id}, Username='{newUser.Username}', Role={newUser.Role}");

                    return new UserOperationResult
                    {
                        Success = true,
                        Message = "Usuário criado com sucesso",
                        User = newUser
                    };
                }

                Console.WriteLine("[UserMgmt] ? INSERT executado mas nenhum registro retornado");
                Console.WriteLine("==========================================\n");
                return new UserOperationResult
                {
                    Success = false,
                    Message = "Erro ao criar usuário",
                    ErrorCode = "CREATE_FAILED"
                };
            }
            catch (SqlException ex) when (ex.Number == 2627) // Unique constraint violation
            {
                Console.WriteLine($"[UserMgmt] ? Violação de constraint SQL: {ex.Message}");
                Console.WriteLine("==========================================\n");
                LoggerService.Error(ex, $"[UserManagementService] Violação de constraint única ao criar usuário '{username}'");
                
                if (ex.Message.Contains("CK_AdminMaster_Unique"))
                {
                    return new UserOperationResult
                    {
                        Success = false,
                        Message = "Já existe um ADMIN_MASTER não sistema",
                        ErrorCode = "ADMIN_MASTER_ALREADY_EXISTS"
                    };
                }

                return new UserOperationResult
                {
                    Success = false,
                    Message = "Violação de constraint única",
                    ErrorCode = "CONSTRAINT_VIOLATION"
                };
            }
            catch (SqlException ex) when (ex.Number == 547) // Check constraint violation
            {
                Console.WriteLine($"[UserMgmt] ? Role inválida SQL: {ex.Message}");
                Console.WriteLine("==========================================\n");
                LoggerService.Error(ex, $"[UserManagementService] Role inválida ao criar usuário '{username}'");
                return new UserOperationResult
                {
                    Success = false,
                    Message = "Role inválida",
                    ErrorCode = "INVALID_ROLE"
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UserMgmt] ? EXCEÇÃO ao criar usuário:");
                Console.WriteLine($"   Tipo: {ex.GetType().Name}");
                Console.WriteLine($"   Message: {ex.Message}");
                Console.WriteLine($"   StackTrace: {ex.StackTrace}");
                Console.WriteLine("==========================================\n");
                LoggerService.Error(ex, $"[UserManagementService] Erro inesperado ao criar usuário '{username}'");
                return new UserOperationResult
                {
                    Success = false,
                    Message = $"Erro ao criar usuário: {ex.Message}",
                    ErrorCode = "INTERNAL_ERROR"
                };
            }
        }

        /// <summary>
        /// Lista todos os usuários (excluindo ADMIN_MASTER se não for o próprio)
        /// </summary>
        public async Task<(bool success, string message, List<UserInfo>? users)> ListUsersAsync(
            UserInfo currentUser,
            string? connectionString = null)
        {
            try
            {
                Console.WriteLine($"[UserMgmt] Listagem de usuários solicitada por {currentUser.Username}");

                // Verificar autorização
                var authResult = _authService.CanListUsers(currentUser);
                if (!authResult.IsAuthorized)
                {
                    Console.WriteLine($"[UserMgmt] Autorização negada: {authResult.ErrorMessage}");
                    return (false, authResult.ErrorMessage!, null);
                }

                // Obter connection string
                if (string.IsNullOrEmpty(connectionString))
                {
                    connectionString = await GetStoredConnectionStringAsync();
                    if (string.IsNullOrEmpty(connectionString))
                    {
                        return (false, "Banco de dados não configurado", null);
                    }
                }

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // IMPORTANTE: Excluir ADMIN_MASTER da listagem
                string sql = @"
                    SELECT Id, Username, FullName, Email, Role, IsActive, CreatedAt, LastLogin
                    FROM Users
                    WHERE Role != 'ADMIN_MASTER'
                    ORDER BY Role, Username";

                using var cmd = new SqlCommand(sql, connection);
                using var reader = await cmd.ExecuteReaderAsync();

                var users = new List<UserInfo>();
                while (await reader.ReadAsync())
                {
                    users.Add(new UserInfo
                    {
                        Id = reader.GetInt32(0),
                        Username = reader.GetString(1),
                        FullName = reader.IsDBNull(2) ? null : reader.GetString(2),
                        Email = reader.IsDBNull(3) ? null : reader.GetString(3),
                        Role = reader.GetString(4),
                        IsActive = reader.GetBoolean(5),
                        CreatedAt = reader.GetDateTime(6),
                        LastLogin = reader.IsDBNull(7) ? null : reader.GetDateTime(7)
                    });
                }

                Console.WriteLine($"[UserMgmt] {users.Count} usuários listados (ADMIN_MASTER excluído)");
                LoggerService.Info($"[UserManagementService] {users.Count} usuários listados por {currentUser.Username}");
                return (true, "Usuários listados com sucesso", users);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UserMgmt] Erro ao listar usuários: {ex.Message}");
                LoggerService.Error(ex, "[UserManagementService] Erro ao listar usuários");
                return (false, $"Erro ao listar usuários: {ex.Message}", null);
            }
        }

        /// <summary>
        /// Bloqueia/desbloqueia um usuário
        /// </summary>
        public async Task<UserOperationResult> ToggleUserStatusAsync(
            UserInfo currentUser,
            int targetUserId,
            bool isActive,
            string? connectionString = null)
        {
            try
            {
                Console.WriteLine($"[UserMgmt] Alteração de status solicitada por {currentUser.Username} para usuário ID {targetUserId}");

                // Obter connection string
                if (string.IsNullOrEmpty(connectionString))
                {
                    connectionString = await GetStoredConnectionStringAsync();
                    if (string.IsNullOrEmpty(connectionString))
                    {
                        return new UserOperationResult
                        {
                            Success = false,
                            Message = "Banco de dados não configurado",
                            ErrorCode = "DATABASE_NOT_CONFIGURED"
                        };
                    }
                }

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Buscar usuário alvo
                var targetUser = await GetUserByIdAsync(targetUserId, connection);
                if (targetUser == null)
                {
                    return new UserOperationResult
                    {
                        Success = false,
                        Message = "Usuário não encontrado",
                        ErrorCode = "USER_NOT_FOUND"
                    };
                }

                // Verificar autorização
                var authResult = _authService.CanToggleUserStatus(currentUser, targetUser);
                if (!authResult.IsAuthorized)
                {
                    Console.WriteLine($"[UserMgmt] Autorização negada: {authResult.ErrorMessage}");
                    return new UserOperationResult
                    {
                        Success = false,
                        Message = authResult.ErrorMessage!,
                        ErrorCode = authResult.ErrorCode
                    };
                }

                // Atualizar status
                string updateSql = @"
                    UPDATE Users 
                    SET IsActive = @IsActive, UpdatedAt = GETDATE()
                    WHERE Id = @Id";

                using var updateCmd = new SqlCommand(updateSql, connection);
                updateCmd.Parameters.AddWithValue("@IsActive", isActive);
                updateCmd.Parameters.AddWithValue("@Id", targetUserId);

                await updateCmd.ExecuteNonQueryAsync();

                Console.WriteLine($"[UserMgmt] Status do usuário {targetUserId} alterado para {(isActive ? "ativo" : "inativo")}");
                LoggerService.Info($"[UserManagementService] Status do usuário ID={targetUserId} alterado para {(isActive ? "ativo" : "inativo")} por {currentUser.Username}");

                targetUser.IsActive = isActive;

                return new UserOperationResult
                {
                    Success = true,
                    Message = $"Usuário {(isActive ? "ativado" : "bloqueado")} com sucesso",
                    User = targetUser
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UserMgmt] Erro ao alterar status: {ex.Message}");
                LoggerService.Error(ex, $"[UserManagementService] Erro ao alterar status do usuário ID={targetUserId}");
                return new UserOperationResult
                {
                    Success = false,
                    Message = $"Erro ao alterar status: {ex.Message}",
                    ErrorCode = "INTERNAL_ERROR"
                };
            }
        }

        /// <summary>
        /// Atualiza dados de um usuário
        /// </summary>
        public async Task<UserOperationResult> UpdateUserAsync(
            UserInfo currentUser,
            int targetUserId,
            string? fullName,
            string? email,
            string? role,
            string? connectionString = null)
        {
            try
            {
                Console.WriteLine($"[UserMgmt] Atualização de usuário solicitada por {currentUser.Username} para usuário ID {targetUserId}");

                // Obter connection string
                if (string.IsNullOrEmpty(connectionString))
                {
                    connectionString = await GetStoredConnectionStringAsync();
                    if (string.IsNullOrEmpty(connectionString))
                    {
                        return new UserOperationResult
                        {
                            Success = false,
                            Message = "Banco de dados não configurado",
                            ErrorCode = "DATABASE_NOT_CONFIGURED"
                        };
                    }
                }

                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Buscar usuário alvo
                var targetUser = await GetUserByIdAsync(targetUserId, connection);
                if (targetUser == null)
                {
                    return new UserOperationResult
                    {
                        Success = false,
                        Message = "Usuário não encontrado",
                        ErrorCode = "USER_NOT_FOUND"
                    };
                }

                // Verificar autorização para edição
                var authResult = _authService.CanEditUser(currentUser, targetUser);
                if (!authResult.IsAuthorized)
                {
                    Console.WriteLine($"[UserMgmt] Autorização negada: {authResult.ErrorMessage}");
                    return new UserOperationResult
                    {
                        Success = false,
                        Message = authResult.ErrorMessage!,
                        ErrorCode = authResult.ErrorCode
                    };
                }

                // Se a role está sendo alterada, verificar autorização adicional
                if (!string.IsNullOrEmpty(role) && role != targetUser.Role)
                {
                    var roleAuthResult = _authService.CanCreateUser(currentUser, role);
                    if (!roleAuthResult.IsAuthorized)
                    {
                        Console.WriteLine($"[UserMgmt] Autorização negada para alterar role: {roleAuthResult.ErrorMessage}");
                        return new UserOperationResult
                        {
                            Success = false,
                            Message = $"Você não tem permissão para alterar a role para {role}",
                            ErrorCode = roleAuthResult.ErrorCode
                        };
                    }
                }

                // Construir SQL de atualização dinâmico
                var updates = new List<string>();
                var parameters = new List<SqlParameter>();

                if (!string.IsNullOrEmpty(fullName))
                {
                    updates.Add("FullName = @FullName");
                    parameters.Add(new SqlParameter("@FullName", fullName));
                }

                if (email != null) // Permite limpar email passando string vazia
                {
                    updates.Add("Email = @Email");
                    parameters.Add(new SqlParameter("@Email", string.IsNullOrEmpty(email) ? (object)DBNull.Value : email));
                }

                if (!string.IsNullOrEmpty(role))
                {
                    updates.Add("Role = @Role");
                    parameters.Add(new SqlParameter("@Role", role));
                }

                if (updates.Count == 0)
                {
                    return new UserOperationResult
                    {
                        Success = false,
                        Message = "Nenhum campo para atualizar",
                        ErrorCode = "NO_UPDATES"
                    };
                }

                updates.Add("UpdatedAt = GETDATE()");

                string updateSql = $@"
                    UPDATE Users 
                    SET {string.Join(", ", updates)}
                    WHERE Id = @Id";

                using var updateCmd = new SqlCommand(updateSql, connection);
                parameters.ForEach(p => updateCmd.Parameters.Add(p));
                updateCmd.Parameters.AddWithValue("@Id", targetUserId);

                await updateCmd.ExecuteNonQueryAsync();

                Console.WriteLine($"[UserMgmt] Usuário {targetUserId} atualizado com sucesso");
                LoggerService.Info($"[UserManagementService] Usuário ID={targetUserId} atualizado com sucesso por {currentUser.Username}");

                // Buscar usuário atualizado
                var updatedUser = await GetUserByIdAsync(targetUserId, connection);

                return new UserOperationResult
                {
                    Success = true,
                    Message = "Usuário atualizado com sucesso",
                    User = updatedUser
                };
            }
            catch (SqlException ex) when (ex.Number == 547) // Check constraint violation
            {
                Console.WriteLine($"[UserMgmt] ? Role inválida: {ex.Message}");
                LoggerService.Error(ex, $"[UserManagementService] Role inválida ao atualizar usuário ID={targetUserId}");
                return new UserOperationResult
                {
                    Success = false,
                    Message = "Role inválida",
                    ErrorCode = "INVALID_ROLE"
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UserMgmt] Erro ao atualizar usuário: {ex.Message}");
                LoggerService.Error(ex, $"[UserManagementService] Erro ao atualizar usuário ID={targetUserId}");
                return new UserOperationResult
                {
                    Success = false,
                    Message = $"Erro ao atualizar usuário: {ex.Message}",
                    ErrorCode = "INTERNAL_ERROR"
                };
            }
        }

        /// <summary>
        /// Busca usuário por ID
        /// </summary>
        private async Task<UserInfo?> GetUserByIdAsync(int userId, SqlConnection connection)
        {
            string sql = @"
                SELECT Id, Username, FullName, Email, Role, IsActive, CreatedAt, LastLogin
                FROM Users
                WHERE Id = @Id";

            using var cmd = new SqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@Id", userId);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new UserInfo
                {
                    Id = reader.GetInt32(0),
                    Username = reader.GetString(1),
                    FullName = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Email = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Role = reader.GetString(4),
                    IsActive = reader.GetBoolean(5),
                    CreatedAt = reader.GetDateTime(6),
                    LastLogin = reader.IsDBNull(7) ? null : reader.GetDateTime(7)
                };
            }

            return null;
        }

        /// <summary>
        /// Obtém a connection string armazenada
        /// </summary>
        private async Task<string?> GetStoredConnectionStringAsync()
        {
            try
            {
                // Obter configuração do appsettings.json
                var config = _configService.GetDatabaseConfig();

                Console.WriteLine($"[UserMgmt] Tipo de banco configurado: {config.Type}");
                Console.WriteLine($"[UserMgmt] ConnectionString presente: {!string.IsNullOrEmpty(config.ConnectionString)}");

                if (!string.IsNullOrEmpty(config.ConnectionString))
                {
                    Console.WriteLine($"[UserMgmt] Usando connection string do appsettings.json");
                    return config.ConnectionString;
                }

                // Fallback para LocalDB
                Console.WriteLine($"[UserMgmt] Tentando LocalDB como fallback...");
                string localDbConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=MHAcessoDB;Integrated Security=true;TrustServerCertificate=true;";
                using var connection = new SqlConnection(localDbConnectionString);
                await connection.OpenAsync();
                connection.Close();
                return localDbConnectionString;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UserMgmt] Erro ao obter connection string: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Normaliza o valor de role fornecido, aceitando labels em português,
        /// removendo acentos, espaço/traços e mapeando para as constantes do sistema.
        /// </summary>
        private static string NormalizeRole(string? role)
        {
            if (string.IsNullOrWhiteSpace(role))
                return string.Empty;

            string cleaned = RemoveDiacritics(role).ToUpperInvariant();
            cleaned = cleaned.Replace('-', '_').Replace(' ', '_');

            if (cleaned.Contains("SAIDA"))
                return Constants.UserRoles.OPERADOR_SAIDA;
            if (cleaned.Contains("ENTRADA"))
                return Constants.UserRoles.OPERADOR_ENTRADA;
            if (cleaned.Contains("GERAL"))
                return Constants.UserRoles.OPERADOR_GERAL;
            if (cleaned.Contains("ADMIN_MASTER"))
                return Constants.UserRoles.ADMIN_MASTER;
            if (cleaned.Equals("ADMIN"))
                return Constants.UserRoles.ADMIN;

            return cleaned;
        }

        /// <summary>
        /// Gera uma senha temporária aleatória de 8 caracteres (letras + dígitos)
        /// e marca o usuário como PasswordResetRequired = 1.
        /// Retorna a senha em texto claro para o admin repassar ao usuário.
        /// </summary>
        public async Task<UserOperationResult> ResetUserPasswordAsync(
            UserInfo currentUser,
            int targetUserId,
            string? connectionString = null)
        {
            try
            {
                connectionString ??= DatabaseConnectionManager.Instance.GetConnectionString();
                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Verificar se target existe e não é ADMIN_MASTER
                string checkSql = "SELECT Id, Username, Role FROM Users WHERE Id = @Id";
                using var checkCmd = new SqlCommand(checkSql, connection);
                checkCmd.Parameters.AddWithValue("@Id", targetUserId);
                using var reader = await checkCmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    return new UserOperationResult { Success = false, Message = "Usuário não encontrado." };

                string targetRole = reader.GetString(reader.GetOrdinal("Role"));
                string targetUsername = reader.GetString(reader.GetOrdinal("Username"));
                reader.Close();

                if (targetRole == Constants.UserRoles.ADMIN_MASTER)
                    return new UserOperationResult { Success = false, Message = "Não é possível resetar a senha do ADMIN_MASTER por este fluxo." };

                // ADMIN pode resetar apenas operadores; ADMIN_MASTER pode resetar qualquer um
                if (!currentUser.IsAdminMaster && !currentUser.IsAdmin)
                    return new UserOperationResult { Success = false, Message = "Permissão insuficiente para resetar senhas." };

                if (currentUser.IsAdmin && !currentUser.IsAdminMaster
                    && targetRole == Constants.UserRoles.ADMIN)
                    return new UserOperationResult { Success = false, Message = "ADMIN não pode resetar a senha de outro ADMIN." };

                // Gerar senha temporária: 4 letras maiúsculas + 4 dígitos, embaralhadas
                string tempPassword = GenerateTempPassword();
                string tempSalt     = PasswordHashingService.GenerateSalt();
                string tempHash     = PasswordHashingService.ComputePbkdf2(tempPassword, tempSalt);

                string updateSql = @"
                    UPDATE Users
                    SET PasswordHash        = @Hash,
                        PasswordSalt        = @Salt,
                        PasswordHashVersion = @Version,
                        PasswordResetRequired = 1,
                        UpdatedAt = GETDATE()
                    WHERE Id = @Id";

                using var updateCmd = new SqlCommand(updateSql, connection);
                updateCmd.Parameters.AddWithValue("@Hash",    tempHash);
                updateCmd.Parameters.AddWithValue("@Salt",    tempSalt);
                updateCmd.Parameters.AddWithValue("@Version", (int)PasswordHashVersion.Pbkdf2Sha256);
                updateCmd.Parameters.AddWithValue("@Id",      targetUserId);
                await updateCmd.ExecuteNonQueryAsync();

                LoggerService.Info($"[UserManagementService] Senha resetada para '{targetUsername}' por '{currentUser.Username}'");

                return new UserOperationResult
                {
                    Success = true,
                    Message = tempPassword   // senha em claro retornada ao admin
                };
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[UserManagementService] Erro ao resetar senha");
                return new UserOperationResult { Success = false, Message = $"Erro ao resetar senha: {ex.Message}" };
            }
        }

        /// <summary>
        /// Permite ao próprio usuário (logado com senha temporária) definir uma nova senha.
        /// Limpa o flag PasswordResetRequired após a troca.
        /// </summary>
        public async Task<UserOperationResult> ChangePasswordAsync(
            string username,
            string currentPassword,
            string newPassword,
            string? connectionString = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
                    return new UserOperationResult { Success = false, Message = "A nova senha deve ter no mínimo 6 caracteres." };

                connectionString ??= DatabaseConnectionManager.Instance.GetConnectionString();
                using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Buscar hash/salt/version para validar senha atual (suporta v1 e v2)
                const string checkSql = @"
                    SELECT Id, PasswordHash, ISNULL(PasswordHashVersion, 1) AS Version, PasswordSalt
                    FROM Users WHERE Username = @Username AND IsActive = 1";
                using var checkCmd = new SqlCommand(checkSql, connection);
                checkCmd.Parameters.AddWithValue("@Username", username);
                using var checkReader = await checkCmd.ExecuteReaderAsync();
                if (!await checkReader.ReadAsync())
                    return new UserOperationResult { Success = false, Message = "Usuário não encontrado." };

                int    userId      = checkReader.GetInt32(0);
                string storedHash  = checkReader.GetString(1);
                int    version     = checkReader.GetInt32(2);
                string? storedSalt = checkReader.IsDBNull(3) ? null : checkReader.GetString(3);
                checkReader.Close();

                if (!PasswordHashingService.Verify(currentPassword, storedHash, storedSalt, version))
                    return new UserOperationResult { Success = false, Message = "Senha atual incorreta." };

                // Salvar nova senha com PBKDF2 v2
                string newSalt = PasswordHashingService.GenerateSalt();
                string newHash = PasswordHashingService.ComputePbkdf2(newPassword, newSalt);

                string updateSql = @"
                    UPDATE Users
                    SET PasswordHash        = @NewHash,
                        PasswordSalt        = @NewSalt,
                        PasswordHashVersion = @Version,
                        PasswordResetRequired = 0,
                        PasswordChangedAt   = GETDATE(),
                        UpdatedAt           = GETDATE()
                    WHERE Id = @Id";

                using var updateCmd = new SqlCommand(updateSql, connection);
                updateCmd.Parameters.AddWithValue("@NewHash", newHash);
                updateCmd.Parameters.AddWithValue("@NewSalt", newSalt);
                updateCmd.Parameters.AddWithValue("@Version", (int)PasswordHashVersion.Pbkdf2Sha256);
                updateCmd.Parameters.AddWithValue("@Id",      userId);
                await updateCmd.ExecuteNonQueryAsync();

                LoggerService.Info($"[UserManagementService] Senha alterada com sucesso para '{username}'");
                return new UserOperationResult { Success = true, Message = "Senha alterada com sucesso." };
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[UserManagementService] Erro ao alterar senha");
                return new UserOperationResult { Success = false, Message = $"Erro ao alterar senha: {ex.Message}" };
            }
        }

        /// <summary>
        /// Gera senha temporária: 4 letras maiúsculas + 4 dígitos embaralhados.
        /// </summary>
        private static string GenerateTempPassword()
        {
            const string letters = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string digits  = "23456789";
            var rng = System.Security.Cryptography.RandomNumberGenerator.Create();

            char[] chars = new char[8];
            byte[] buf = new byte[8];
            rng.GetBytes(buf);

            for (int i = 0; i < 4; i++)
                chars[i] = letters[buf[i] % letters.Length];
            for (int i = 4; i < 8; i++)
                chars[i] = digits[buf[i] % digits.Length];

            // Fisher-Yates shuffle
            rng.GetBytes(buf);
            for (int i = chars.Length - 1; i > 0; i--)
            {
                int j = buf[i] % (i + 1);
                (chars[i], chars[j]) = (chars[j], chars[i]);
            }

            return new string(chars);
        }

        private static string RemoveDiacritics(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text ?? string.Empty;

            var normalized = text.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var ch in normalized)
            {
                var uc = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (uc != UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}

