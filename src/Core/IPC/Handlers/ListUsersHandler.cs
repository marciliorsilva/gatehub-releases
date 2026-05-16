using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler para listar usuários
    /// </summary>
    public class ListUsersHandler : IIPCHandler
    {
        private readonly UserManagementService _userService;
        private readonly AuthenticationService _authService;
        private readonly AuditService _auditService;

        public string ActionName => IPCActions.LIST_USERS;

        public ListUsersHandler(DatabaseConfigService configService)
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
                    // Auditar tentativa não autorizada
                    _auditService.LogUnauthorizedAccess(currentUsername, "LIST_USERS", "Usuário não autenticado");
                    return IPCResponse.CreateError("Usuário atual não autenticado", message.RequestId);
                }

                // Listar usuários
                var (success, statusMessage, users) = await _userService.ListUsersAsync(currentUser);

                if (!success)
                {
                    // Auditar tentativa não autorizada
                    _auditService.LogUnauthorizedAccess(currentUser.Username, "LIST_USERS", statusMessage);
                }

                if (success && users != null)
                {
                    // Retornar dados sanitizados (sem senhas)
                    return IPCResponse.CreateSuccess(
                        new
                        {
                            message = statusMessage,
                            users = users.Select(u => u.ToSafeObject()).ToList() // Usar método seguro
                        },
                        message.RequestId
                    );
                }
                else
                {
                    return IPCResponse.CreateError(statusMessage, message.RequestId);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ListUsersHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError($"Erro ao listar usuários: {ex.Message}", message.RequestId);
            }
        }
    }
}

