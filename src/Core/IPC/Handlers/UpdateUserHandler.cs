using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler para atualizar dados de usuário
    /// </summary>
    public class UpdateUserHandler : IIPCHandler
    {
        private readonly UserManagementService _userService;
        private readonly AuthenticationService _authService;
        private readonly AuditService _auditService;

        public string ActionName => IPCActions.UPDATE_USER;

        public UpdateUserHandler(DatabaseConfigService configService)
        {
            _userService = new UserManagementService(configService);
            _authService = new AuthenticationService(configService);
            _auditService = new AuditService();
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;

                // Autenticar usuário atual
                string currentUsername = dataElement.GetProperty("currentUsername").GetString()!;
                string currentPassword = dataElement.GetProperty("currentPassword").GetString()!;

                var (authSuccess, authMessage, currentUser) = await _authService.AuthenticateAsync(
                    currentUsername,
                    currentPassword
                );

                if (!authSuccess || currentUser == null)
                {
                    _auditService.LogUnauthorizedAccess(currentUsername, "UPDATE_USER", "Usuário não autenticado");
                    return IPCResponse.CreateError("Usuário atual não autenticado", message.RequestId);
                }

                // Extrair dados da atualização
                int targetUserId = dataElement.GetProperty("userId").GetInt32();
                
                // Campos opcionais
                string? fullName = dataElement.TryGetProperty("fullName", out var fnElement) 
                    ? fnElement.GetString() 
                    : null;
                string? email = dataElement.TryGetProperty("email", out var emailElement) 
                    ? emailElement.GetString() 
                    : null;
                string? role = dataElement.TryGetProperty("role", out var roleElement) 
                    ? roleElement.GetString() 
                    : null;

                // Atualizar usuário
                var result = await _userService.UpdateUserAsync(
                    currentUser,
                    targetUserId,
                    fullName,
                    email,
                    role
                );

                // Auditar operação
                if (result.User != null)
                {
                    var changes = new Dictionary<string, object>();
                    if (fullName != null) changes["fullName"] = fullName;
                    if (email != null) changes["email"] = email;
                    if (role != null) changes["role"] = role;

                    _auditService.LogUserUpdate(
                        currentUser.Username,
                        result.User.Username,
                        changes,
                        result.Success,
                        result.Success ? null : result.Message
                    );
                }

                if (result.Success && result.User != null)
                {
                    // Retornar dados sanitizados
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
                    return IPCResponse.CreateError(
                        result.Message,
                        message.RequestId,
                        result.ErrorCode
                    );
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UpdateUserHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError($"Erro ao atualizar usuário: {ex.Message}", message.RequestId);
            }
        }
    }
}

