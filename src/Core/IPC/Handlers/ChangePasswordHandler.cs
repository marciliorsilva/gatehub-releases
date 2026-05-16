using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler: usuário troca a própria senha (após reset forçado pelo admin).
    /// Limpa o flag PasswordResetRequired após a troca bem-sucedida.
    /// </summary>
    public class ChangePasswordHandler : IIPCHandler
    {
        private readonly UserManagementService _userService;
        private readonly AuditService _auditService;

        public string ActionName => IPCActions.CHANGE_PASSWORD;

        public ChangePasswordHandler(DatabaseConfigService configService)
        {
            _userService = new UserManagementService(configService);
            _auditService = new AuditService();
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;

                string username        = dataElement.GetProperty("username").GetString()!;
                string currentPassword = dataElement.GetProperty("currentPassword").GetString()!;
                string newPassword     = dataElement.GetProperty("newPassword").GetString()!;

                var result = await _userService.ChangePasswordAsync(username, currentPassword, newPassword);

                if (result.Success)
                {
                    _auditService.LogUserUpdate(
                        username,
                        username,
                        new Dictionary<string, object> { ["passwordChanged"] = true },
                        success: true);
                    return IPCResponse.CreateSuccess(new { message = result.Message }, message.RequestId);
                }
                else
                {
                    return IPCResponse.CreateError(result.Message, message.RequestId);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ChangePasswordHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError($"Erro ao alterar senha: {ex.Message}", message.RequestId);
            }
        }
    }
}
