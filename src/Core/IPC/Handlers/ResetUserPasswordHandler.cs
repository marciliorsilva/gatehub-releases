using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler: admin reseta a senha de um usuário, gerando uma senha temporária.
    /// A senha em claro é retornada ao admin para repasse.
    /// O usuário será forçado a trocar a senha no próximo login.
    /// </summary>
    public class ResetUserPasswordHandler : IIPCHandler
    {
        private readonly UserManagementService _userService;
        private readonly AuthenticationService _authService;
        private readonly AuditService _auditService;

        public string ActionName => IPCActions.RESET_USER_PASSWORD;

        public ResetUserPasswordHandler(DatabaseConfigService configService)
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

                string currentUsername = dataElement.GetProperty("currentUsername").GetString()!;
                string currentPassword = dataElement.GetProperty("currentPassword").GetString()!;
                int targetUserId       = dataElement.GetProperty("userId").GetInt32();

                // Autenticar quem está fazendo o reset
                var (authSuccess, authMessage, currentUser) = await _authService.AuthenticateAsync(
                    currentUsername, currentPassword);

                if (!authSuccess || currentUser == null)
                {
                    _auditService.LogUnauthorizedAccess(currentUsername, "RESET_USER_PASSWORD", "Usuário não autenticado");
                    return IPCResponse.CreateError("Usuário atual não autenticado", message.RequestId);
                }

                var result = await _userService.ResetUserPasswordAsync(currentUser, targetUserId);

                if (result.Success)
                {
                    _auditService.LogUserUpdate(
                        currentUser.Username,
                        $"userId={targetUserId}",
                        new Dictionary<string, object> { ["passwordReset"] = true },
                        success: true);

                    return IPCResponse.CreateSuccess(
                        new { tempPassword = result.Message },
                        message.RequestId);
                }
                else
                {
                    _auditService.LogUnauthorizedAccess(
                        currentUser.Username,
                        "RESET_USER_PASSWORD",
                        result.Message);

                    return IPCResponse.CreateError(result.Message, message.RequestId);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ResetUserPasswordHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError($"Erro ao resetar senha: {ex.Message}", message.RequestId);
            }
        }
    }
}
