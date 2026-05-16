using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler para criar novo usuário
    /// </summary>
    public class CreateUserHandler : IIPCHandler
    {
        private readonly UserManagementService _userService;
        private readonly AuthenticationService _authService;
        private readonly AuditService _auditService;

        public string ActionName => IPCActions.CREATE_USER;

        public CreateUserHandler(DatabaseConfigService configService)
        {
            _userService = new UserManagementService(configService);
            _authService = new AuthenticationService(configService);
            _auditService = new AuditService();
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("\n==========================================");
                Console.WriteLine("CREATE USER HANDLER - INICIADO");
                Console.WriteLine("==========================================");
                Console.WriteLine($"RequestId: {message.RequestId}");
                Console.WriteLine($"Data recebido: {message.Data}");
                
                var dataElement = (JsonElement)message.Data!;

                // Extrair token/sessão do usuário atual (simplificado - usar username por enquanto)
                string currentUsername = dataElement.GetProperty("currentUsername").GetString()!;
                string currentPassword = dataElement.GetProperty("currentPassword").GetString()!;
                
                Console.WriteLine($"Usuário atual: {currentUsername}");
                Console.WriteLine("Autenticando usuário atual...");

                // Autenticar usuário atual
                var (authSuccess, authMessage, currentUser) = await _authService.AuthenticateAsync(
                    currentUsername,
                    currentPassword
                );

                if (!authSuccess || currentUser == null)
                {
                    Console.WriteLine($"? Autenticação falhou: {authMessage}");
                    // Auditar tentativa não autorizada
                    _auditService.LogUnauthorizedAccess(currentUsername, "CREATE_USER", "Usuário não autenticado");
                    return IPCResponse.CreateError("Usuário atual não autenticado", message.RequestId);
                }
                
                Console.WriteLine($"? Autenticação bem-sucedida! Role: {currentUser.Role}");

                // Extrair dados do novo usuário
                string username = dataElement.GetProperty("username").GetString()!;
                string password = dataElement.GetProperty("password").GetString()!;
                string fullName = dataElement.GetProperty("fullName").GetString()!;
                string? email = dataElement.TryGetProperty("email", out var emailElement) 
                    ? emailElement.GetString() 
                    : null;
                string role = dataElement.GetProperty("role").GetString()!;
                
                Console.WriteLine("\nDados do novo usuário:");
                Console.WriteLine($"  Username: {username}");
                Console.WriteLine($"  FullName: {fullName}");
                Console.WriteLine($"  Email: {email ?? "(vazio)"}");
                Console.WriteLine($"  Role: {role}");
                Console.WriteLine("\nChamando UserManagementService.CreateUserAsync...");

                // Criar usuário
                var result = await _userService.CreateUserAsync(
                    currentUser,
                    username,
                    password,
                    fullName,
                    email,
                    role
                );

                Console.WriteLine($"\nResultado do CreateUserAsync:");
                Console.WriteLine($"  Success: {result.Success}");
                Console.WriteLine($"  Message: {result.Message}");
                if (result.ErrorCode != null)
                {
                    Console.WriteLine($"  ErrorCode: {result.ErrorCode}");
                }
                if (result.User != null)
                {
                    Console.WriteLine($"  User ID criado: {result.User.Id}");
                    Console.WriteLine($"  Username criado: {result.User.Username}");
                }

                // Auditar operação
                _auditService.LogUserCreation(
                    currentUser.Username,
                    username,
                    role,
                    result.Success,
                    result.Success ? null : result.Message
                );

                if (result.Success && result.User != null)
                {
                    Console.WriteLine("? Usuário criado com sucesso!");
                    Console.WriteLine("==========================================\n");
                    
                    // Retornar dados sanitizados (sem senha)
                    return IPCResponse.CreateSuccess(
                        new
                        {
                            message = result.Message,
                            user = result.User.ToSafeObject() // Usar método seguro
                        },
                        message.RequestId
                    );
                }
                else
                {
                    Console.WriteLine($"? Falha ao criar usuário: {result.Message}");
                    Console.WriteLine("==========================================\n");
                    
                    return IPCResponse.CreateError(
                        result.Message, 
                        message.RequestId,
                        result.ErrorCode
                    );
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n? EXCEÇÃO NO CREATE USER HANDLER:");
                Console.WriteLine($"   Message: {ex.Message}");
                Console.WriteLine($"   StackTrace: {ex.StackTrace}");
                Console.WriteLine("==========================================\n");
                
                return IPCResponse.CreateError($"Erro ao criar usuário: {ex.Message}", message.RequestId);
            }
        }
    }
}

