using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler para bloquear/desbloquear usuário
    /// </summary>
    public class ToggleUserStatusHandler : IIPCHandler
    {
        private readonly UserManagementService _userService;
        private readonly AuthenticationService _authService;
        private readonly AuditService _auditService;

        public string ActionName => IPCActions.TOGGLE_USER_STATUS;

        public ToggleUserStatusHandler(DatabaseConfigService configService)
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
                    _auditService.LogUnauthorizedAccess(currentUsername, "TOGGLE_USER_STATUS", "Usuário não autenticado");
                    return IPCResponse.CreateError("Usuário atual não autenticado", message.RequestId);
                }

                // Extrair dados
                int userId = dataElement.GetProperty("userId").GetInt32();
                bool isActive = dataElement.GetProperty("isActive").GetBoolean();

                // Alterar status
                var result = await _userService.ToggleUserStatusAsync(
                    currentUser,
                    userId,
                    isActive
                );

                // Auditar operação
                if (result.User != null)
                {
                    _auditService.LogUserStatusChange(
                        currentUser.Username,
                        result.User.Username,
                        isActive,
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
                Console.WriteLine($"[ToggleUserStatusHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError($"Erro ao alterar status: {ex.Message}", message.RequestId);
            }
        }
    }
}

