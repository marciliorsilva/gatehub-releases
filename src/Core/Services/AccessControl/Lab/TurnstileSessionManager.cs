using System.Collections.Concurrent;
using comandasXml.Models.AccessControl;

namespace comandasXml.Services.AccessControl.Lab
{
    /// <summary>
    /// Gerencia múltiplas sessões de servidor em paralelo — uma por controladora.
    ///
    /// Cada controllerId possui sua própria TurnstileServerSession com:
    ///   - conexão TCP/UDP isolada
    ///   - buffer de trace isolado
    ///   - monitor de XML isolado
    ///
    /// Thread-safe: ConcurrentDictionary garante acesso seguro às sessões.
    /// Sessões criadas sob demanda; permanecem no dicionário após parar
    /// para preservar o último status conhecido.
    /// </summary>
    public class TurnstileSessionManager
    {
        private readonly ConcurrentDictionary<string, TurnstileServerSession> _sessions
            = new(StringComparer.OrdinalIgnoreCase);

        private readonly Func<XmlParseResult, Task>? _backendXmlProcessor;

        public TurnstileSessionManager(Func<XmlParseResult, Task>? backendXmlProcessor = null)
        {
            _backendXmlProcessor = backendXmlProcessor;
        }

        // ── Sessão ───────────────────────────────────────────────────────────────

        public async Task StartAsync(
            string controllerId,
            string ipAddress,
            int    udpPort,
            int    tcp1Port,
            int    tcp2Port,
            string? xmlFolderPath = null)
        {
            var session = _sessions.GetOrAdd(controllerId, id => new TurnstileServerSession(id));
            session.BackendXmlProcessor = _backendXmlProcessor;
            await session.StartAsync(ipAddress, udpPort, tcp1Port, tcp2Port, xmlFolderPath);
        }

        public async Task StopAsync(string controllerId)
        {
            if (_sessions.TryGetValue(controllerId, out var session))
                await session.StopAsync();
        }

        public async Task StopAllAsync()
        {
            var sessions = _sessions.ToArray();
            if (sessions.Length == 0)
            {
                LoggerService.Info("[TurnstileSessionManager] StopAllAsync: nenhuma sessao registrada.");
                return;
            }

            LoggerService.Info($"[TurnstileSessionManager] StopAllAsync: parando {sessions.Length} sessao(oes).");

            var stopTasks = sessions.Select(async pair =>
            {
                try
                {
                    LoggerService.Info($"[TurnstileSessionManager] Parando sessao controllerId={pair.Key}.");
                    await pair.Value.StopAsync();
                    LoggerService.Info($"[TurnstileSessionManager] Sessao parada controllerId={pair.Key}.");
                }
                catch (Exception ex)
                {
                    LoggerService.Error(ex, $"[TurnstileSessionManager] Erro ao parar sessao controllerId={pair.Key}.");
                }
            });

            await Task.WhenAll(stopTasks);

            LoggerService.Info("[TurnstileSessionManager] StopAllAsync concluido.");
        }

        public ServerSessionStatus GetStatus(string controllerId)
        {
            if (_sessions.TryGetValue(controllerId, out var session))
                return session.GetStatus();
            return new ServerSessionStatus { Running = false };
        }

        // ── Monitor XML ──────────────────────────────────────────────────────────

        public (IReadOnlyList<XmlServerEvent> Events, bool Active, string? FolderPath)
            GetXmlMonitorState(string controllerId)
        {
            if (_sessions.TryGetValue(controllerId, out var session))
                return session.GetXmlMonitorState();
            return (Array.Empty<XmlServerEvent>(), false, null);
        }

        public void ClearXmlMonitorEvents(string controllerId)
        {
            if (_sessions.TryGetValue(controllerId, out var session))
                session.ClearXmlMonitorEvents();
        }

        // ── Trace ────────────────────────────────────────────────────────────────

        public void EnableTrace(string controllerId)
        {
            _sessions.GetOrAdd(controllerId, id => new TurnstileServerSession(id))
                     .EnableTrace();
        }

        public void DisableTrace(string controllerId)
        {
            if (_sessions.TryGetValue(controllerId, out var session))
                session.DisableTrace();
        }

        public (bool Enabled, int Count, int MaxEvents) GetTraceStatus(string controllerId)
        {
            if (_sessions.TryGetValue(controllerId, out var session))
                return (session.IsTraceEnabled, session.TraceCount, session.TraceMaxEvents);
            return (false, 0, 500);
        }

        public IReadOnlyList<TurnstileTraceEvent> GetTraceEvents(
            string          controllerId,
            TraceProtocol?  filterProtocol  = null,
            TraceDirection? filterDirection = null,
            int?            limit           = null)
        {
            if (_sessions.TryGetValue(controllerId, out var session))
                return session.GetTraceEvents(filterProtocol, filterDirection, limit);
            return Array.Empty<TurnstileTraceEvent>();
        }

        public void ClearTraceEvents(string controllerId)
        {
            if (_sessions.TryGetValue(controllerId, out var session))
                session.ClearTraceEvents();
        }

        public void SetEventAccessStatus(string controllerId, long eventId, string status)
        {
            if (_sessions.TryGetValue(controllerId, out var session))
                session.SetEventAccessStatus(eventId, status);
        }

        // ── Controle de relé ─────────────────────────────────────────────────────

        public async Task SendRelayCommandAsync(
            string controllerId,
            int    relay,
            string action,
            int    tempoRelay = 0)
        {
            if (!_sessions.TryGetValue(controllerId, out var session))
                throw new InvalidOperationException($"Sessão não encontrada para controllerId '{controllerId}'.");
            await session.SendRelayCommandAsync(relay, action, tempoRelay);
        }

        // ── Diagnóstico da placa ─────────────────────────────────────────────────

        public async Task<BoardStatusResult> GetBoardStatusAsync(string controllerId, CancellationToken ct = default)
        {
            if (!_sessions.TryGetValue(controllerId, out var session))
                throw new InvalidOperationException($"Sessão não encontrada para controllerId '{controllerId}'.");
            return await session.GetBoardStatusAsync(ct);
        }
    }
}
