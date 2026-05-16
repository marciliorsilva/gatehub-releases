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

        // MH Controladoras não tem autenticação — todas as actions são públicas
        private static bool IsPublicAction(string action) => true;

        private static bool IsRoleAllowed(string role, string action) => true;
    }
}
