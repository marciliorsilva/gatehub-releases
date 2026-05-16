using comandasXml.IPC;
using comandasXml.Services;
using System.Text.Json;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler para processar login de usuários
    /// </summary>
    public class LoginHandler : IIPCHandler
    {
        private readonly AuthenticationService _authService;
        private readonly AuditService _auditService;

        public string ActionName => IPCActions.LOGIN;

        public LoginHandler(DatabaseConfigService configService)
        {
            _authService = new AuthenticationService(configService);
            _auditService = new AuditService();
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var dataElement = (JsonElement)message.Data!;
                
                string username = dataElement.GetProperty("username").GetString()!;
                string password = dataElement.GetProperty("password").GetString()!;

                // Autenticar
                var (success, authMessage, user) = await _authService.AuthenticateAsync(username, password);

                if (success && user != null)
                {
                    // Auditar login bem-sucedido
                    _auditService.LogSuccessfulLogin(user.Username, user.Role);

                    // Criar sessão backend
                    var session = IpcSessionManager.Instance.CreateSession(user);

                    // Retornar dados sanitizados (sem senha) + sessionId
                    return IPCResponse.CreateSuccess(
                        new
                        {
                            message    = authMessage,
                            user       = user.ToSafeObject(),
                            sessionId  = session.SessionId
                        },
                        message.RequestId
                    );
                }
                else
                {
                    // Auditar falha de login
                    _auditService.LogFailedLogin(username, authMessage);

                    return IPCResponse.CreateError(authMessage, message.RequestId);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[LoginHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError($"Erro ao processar login: {ex.Message}", message.RequestId);
            }
        }
    }
}

