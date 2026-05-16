using System.Collections.Concurrent;
using comandasXml.Services;

namespace comandasXml.IPC
{
    /// <summary>
    /// Sessão ativa de um usuário autenticado.
    /// </summary>
    public sealed class IpcSession
    {
        public string    SessionId { get; init; } = string.Empty;
        public int       UserId    { get; init; }
        public string    Username  { get; init; } = string.Empty;
        public string    Role      { get; init; } = string.Empty;
        public DateTime  CreatedAt { get; init; } = DateTime.UtcNow;
        public DateTime  LastSeen  { get; set;  } = DateTime.UtcNow;

        public bool IsAdminMaster => Role == Constants.UserRoles.ADMIN_MASTER;
        public bool IsAdmin       => Role == Constants.UserRoles.ADMIN || IsAdminMaster;
    }

    /// <summary>
    /// Gerencia sessões autenticadas por usuário (uma por instância de app).
    /// Fase 2: modo observação — nega logicamente, mas só loga. Bloquear é opt-in via EnforceIpcAuthorization.
    /// </summary>
    public sealed class IpcSessionManager
    {
        public static readonly IpcSessionManager Instance = new();

        private readonly ConcurrentDictionary<string, IpcSession> _sessions = new();

        // Quando true, requests sem sessão válida ou role insuficiente são bloqueados.
        // Quando false (padrão), apenas loga a negação sem bloquear.
        public bool EnforceIpcAuthorization { get; set; } = false;

        // ---- Ciclo de vida de sessão ----

        public IpcSession CreateSession(UserInfo user)
        {
            var session = new IpcSession
            {
                SessionId = Guid.NewGuid().ToString("N"),
                UserId    = user.Id,
                Username  = user.Username,
                Role      = user.Role,
            };
            _sessions[session.SessionId] = session;
            LoggerService.Info($"[IpcSessionManager] Sessão criada — user={user.Username} role={user.Role} session={session.SessionId[..8]}…");
            return session;
        }

        public void RemoveSession(string sessionId)
        {
            if (_sessions.TryRemove(sessionId, out var s))
                LoggerService.Info($"[IpcSessionManager] Sessão removida — user={s.Username} session={sessionId[..8]}…");
        }

        public IpcSession? GetSession(string? sessionId)
        {
            if (string.IsNullOrEmpty(sessionId)) return null;
            if (_sessions.TryGetValue(sessionId, out var s))
            {
                s.LastSeen = DateTime.UtcNow;
                return s;
            }
            return null;
        }

        public void ClearAll() => _sessions.Clear();

        // ---- Autorização ----

        /// <summary>
        /// Valida se a sessão pode executar a action.
        /// Retorna (allowed=true) para actions públicas ou quando EnforceIpcAuthorization=false.
        /// Loga a negação em qualquer caso.
        /// </summary>
        public (bool allowed, string? reason) Authorize(string? sessionId, string action)
        {
            if (IsPublicAction(action))
                return (true, null);

            var session = GetSession(sessionId);

            if (session == null)
            {
                string reason = $"Sessão ausente/inválida para action protegida '{action}'";
                LoggerService.Warning($"[IpcSessionManager] AUTH_DENY — {reason}");
                return (EnforceIpcAuthorization ? false : true, reason);
            }

            if (!IsRoleAllowed(session.Role, action))
            {
                string reason = $"Role '{session.Role}' não autorizada para action '{action}'";
                LoggerService.Warning($"[IpcSessionManager] AUTH_DENY — user={session.Username} — {reason}");
                return (EnforceIpcAuthorization ? false : true, reason);
            }

            return (true, null);
        }

        // ---- Configuração de roles por action ----

        // Actions que não exigem sessão (startup, licença, setup, login, health básico)
        private static readonly HashSet<string> _publicActions = new(StringComparer.OrdinalIgnoreCase)
        {
            IPCActions.PING,
            IPCActions.GET_STATUS,
            IPCActions.GET_APPLICATION_STARTUP_STATUS,
            IPCActions.CHECK_LICENSE,
            IPCActions.ACTIVATE_LICENSE,
            IPCActions.LOGIN,
            IPCActions.LOGOUT,
            IPCActions.CHECK_LOCALDB,
            IPCActions.INSTALL_LOCALDB,
            IPCActions.INSTALL_LOCALDB_INTERACTIVE,
            IPCActions.CREATE_LOCAL_DATABASE,
            IPCActions.PROVISION_LOCAL_DATABASE,
            IPCActions.TEST_NETWORK_CONNECTION,
            IPCActions.CREATE_NETWORK_DATABASE,
            IPCActions.CHECK_STARTUP_DEPENDENCIES,
            IPCActions.ENSURE_STARTUP_DEPENDENCIES,
            // frontend log
            "frontendLog",
            // health
            "checkDatabaseHealth",
            "getDatabaseHealthStatus",
        };

        // Actions restritas a ADMIN ou ADMIN_MASTER
        private static readonly HashSet<string> _adminOnlyActions = new(StringComparer.OrdinalIgnoreCase)
        {
            IPCActions.CREATE_USER,
            IPCActions.LIST_USERS,
            IPCActions.TOGGLE_USER_STATUS,
            IPCActions.UPDATE_USER,
            IPCActions.DELETE_USER,
            IPCActions.RESET_USER_PASSWORD,
            IPCActions.GET_SYSTEM_LOGS,
            IPCActions.CLEAR_SYSTEM_LOGS,
            IPCActions.START_REALTIME,
            IPCActions.STOP_REALTIME,
            IPCActions.CHECK_APP_UPDATE,
            IPCActions.DOWNLOAD_APP_UPDATE,
            IPCActions.APPLY_APP_UPDATE,
            IPCActions.GET_DIAGNOSTIC_INFO,
        };

        private static bool IsPublicAction(string action) => _publicActions.Contains(action);

        private static bool IsRoleAllowed(string role, string action)
        {
            if (role == Constants.UserRoles.ADMIN_MASTER) return true;
            if (role == Constants.UserRoles.ADMIN && _adminOnlyActions.Contains(action)) return true;
            if (!_adminOnlyActions.Contains(action)) return true; // qualquer autenticado pode usar actions operacionais
            return false;
        }
    }
}
