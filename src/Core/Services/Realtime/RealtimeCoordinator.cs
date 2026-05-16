using System.Collections.Concurrent;
using System.Text.Json;
using comandasXml.Models.Realtime;

namespace comandasXml.Services.Realtime
{
    public enum RealtimeRole { Disabled, Connecting, Reconnecting, Discovering, Server, Client, Error }

    /// <summary>How the coordinator selects its role on startup.</summary>
    public enum RealtimeStartMode
    {
        /// <summary>UDP discovery first; first machine becomes server.</summary>
        Auto,
        /// <summary>Always start as server without discovery.</summary>
        Server,
        /// <summary>Always connect to a fixed server; never promote to server.</summary>
        Client,
    }

    /// <summary>
    /// Orchestrates discovery, server/client role selection, message broadcasting, and automatic
    /// failover when the server machine goes offline.
    /// </summary>
    public class RealtimeCoordinator : IRealtimeNotificationService, IDisposable
    {
        private readonly RealtimeServer _server = new();
        private readonly RealtimeClient _client = new();
        private readonly RealtimeDiscoveryService _discovery = new();
        private readonly bool _enabled;
        private readonly RealtimeStartMode _startMode;
        private readonly string? _preferredServerHost;
        private readonly string _machineId;
        private readonly ConcurrentQueue<RealtimeLogEntry> _logs = new();
        private const int MaxLogs = 50;

        private static readonly JsonSerializerOptions _jsonOpts =
            new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        private static readonly JsonSerializerOptions _jsonReadOpts =
            new() { PropertyNameCaseInsensitive = true };

        private RealtimeRole _role = RealtimeRole.Disabled;
        private string? _serverAddress;
        private string? _serverIp;
        private int _serverPort;
        private DateTime? _connectedAt;
        private string? _lastError;
        private string? _suggestion;
        private int _sentCount;
        private int _receivedCount;
        private DateTime? _lastEventAt;
        private volatile bool _stopping;
        private readonly object _statusLock = new();

        /// <summary>
        /// Called by IPCManager to receive push-event JSON strings that must be forwarded to the
        /// WebView2 frontend.  Set before StartAsync so no early events are dropped.
        /// </summary>
        public Action<string>? PushEventCallback { get; set; }

        private readonly RealtimeHmacService _hmac = RealtimeHmacService.CreateFromConfig();

        public RealtimeCoordinator(
            bool enabled = true,
            RealtimeStartMode startMode = RealtimeStartMode.Auto,
            string? preferredServerHost = null)
        {
            _enabled = enabled;
            _startMode = startMode;
            _preferredServerHost = string.IsNullOrWhiteSpace(preferredServerHost) ? null : preferredServerHost;
            _machineId = Environment.MachineName;
            if (_enabled && _hmac.IsEnabled)
                LoggerService.Operational("Realtime", "HMAC habilitado — mensagens serão assinadas e verificadas");
        }

        public async Task StartAsync()
        {
            if (!_enabled)
            {
                AddLog("info", "Realtime desabilitado — ignorando inicializacao.");
                return;
            }

            _stopping = false;
            lock (_statusLock)
            {
                _role = RealtimeRole.Connecting;
                _lastError = null;
                _suggestion = null;
            }

            try
            {
                switch (_startMode)
                {
                    case RealtimeStartMode.Server:
                        AddLog("info", "Modo forçado SERVER — iniciando servidor sem discovery.");
                        await TryStartServerAsync(RealtimeServer.WsPort);
                        break;

                    case RealtimeStartMode.Client:
                        await StartAsFixedClientAsync();
                        break;

                    default: // Auto
                        await StartAutoAsync();
                        break;
                }
            }
            catch (Exception ex)
            {
                SetError(ex.Message, "Verifique os logs para mais detalhes.");
                FirePushEvent("realtimeStatusChanged", GetStatus());
            }
        }

        private async Task StartAutoAsync()
        {
            AddLog("info", "Modo AUTO — transmitindo discovery na rede...");
            var found = await _discovery.DiscoverServerAsync(RealtimeServer.WsPort, TimeSpan.FromSeconds(2));

            if (found.HasValue)
            {
                var (ip, port) = found.Value;
                AddLog("info", $"Servidor encontrado em {ip}:{port} — conectando...");
                bool ok = await _client.ConnectAsync(ip, port);
                if (ok)
                {
                    SubscribeClientEvents();
                    lock (_statusLock)
                    {
                        _role = RealtimeRole.Client;
                        _serverIp = ip;
                        _serverPort = port;
                        _serverAddress = $"{ip}:{port}";
                        _connectedAt = DateTime.UtcNow;
                    }
                    AddLog("info", $"Conectado ao servidor {_serverAddress}. Papel: CLIENT.");
                    Console.WriteLine($"[RealtimeCoordinator] Role=CLIENT, server={_serverAddress}");
                    FirePushEvent("realtimeStatusChanged", GetStatus());
                    return;
                }
                AddLog("error", $"Falha ao conectar em {ip}:{port} — tentando iniciar como servidor.");
            }
            else
            {
                AddLog("info", "Nenhum servidor encontrado na rede — tentando iniciar como servidor.");
            }

            await TryStartServerAsync(RealtimeServer.WsPort);
        }

        private async Task StartAsFixedClientAsync()
        {
            if (string.IsNullOrWhiteSpace(_preferredServerHost))
            {
                SetError("Modo CLIENT requer ServerHost configurado.", "Configure Realtime.ServerHost em appsettings.json.");
                FirePushEvent("realtimeStatusChanged", GetStatus());
                return;
            }

            AddLog("info", $"Modo CLIENT fixo — conectando a {_preferredServerHost}:{RealtimeServer.WsPort}...");
            bool ok = await _client.ConnectAsync(_preferredServerHost, RealtimeServer.WsPort);
            if (ok)
            {
                SubscribeClientEvents();
                lock (_statusLock)
                {
                    _role = RealtimeRole.Client;
                    _serverIp = _preferredServerHost;
                    _serverPort = RealtimeServer.WsPort;
                    _serverAddress = $"{_preferredServerHost}:{RealtimeServer.WsPort}";
                    _connectedAt = DateTime.UtcNow;
                }
                AddLog("info", $"Conectado ao servidor fixo {_serverAddress}. Papel: CLIENT.");
                Console.WriteLine($"[RealtimeCoordinator] Role=CLIENT (fixed), server={_serverAddress}");
                FirePushEvent("realtimeStatusChanged", GetStatus());
            }
            else
            {
                SetError($"Não foi possível conectar ao servidor fixo {_preferredServerHost}:{RealtimeServer.WsPort}.",
                         "Verifique se o servidor está rodando e se o IP/host está correto.");
                AddLog("error", $"Falha ao conectar ao servidor fixo {_preferredServerHost}.");
                FirePushEvent("realtimeStatusChanged", GetStatus());
            }
        }

        private async Task TryStartServerAsync(int port)
        {
            try
            {
                _server.MessageReceivedFromClient += OnServerReceivedFromClient;
                await _server.StartAsync(port);
                _discovery.StartResponder(port);
                lock (_statusLock)
                {
                    _role = RealtimeRole.Server;
                    _connectedAt = DateTime.UtcNow;
                    _serverAddress = $"{RealtimeDiscoveryService.GetLocalIpAddress()}:{port}";
                    _serverIp = null;
                }
                AddLog("info", $"Servidor Kestrel iniciado em {_serverAddress}. Papel: SERVER.");
                Console.WriteLine($"[RealtimeCoordinator] Role=SERVER on {_serverAddress}");
                FirePushEvent("realtimeStatusChanged", GetStatus());
            }
            catch (Exception ex)
            {
                var isBusy = ex.Message.Contains("address already in use", StringComparison.OrdinalIgnoreCase)
                          || ex.Message.Contains("Only one usage", StringComparison.OrdinalIgnoreCase)
                          || ex.Message.Contains("EADDRINUSE", StringComparison.OrdinalIgnoreCase)
                          || (ex.InnerException?.Message.Contains("10048") == true);

                var friendlyError = isBusy
                    ? $"Porta {port} já está em uso por outro processo"
                    : $"Não foi possível iniciar o servidor na porta {port}: {ex.Message}";

                var suggestion = isBusy
                    ? $"Verifique se outra instância do sistema está rodando ou use 'netstat -ano | findstr :{port}' para identificar o processo"
                    : "A feature continuará funcionando em modo offline (polling normal)";

                SetError(friendlyError, suggestion);
                AddLog("error", $"Falha ao iniciar servidor: {friendlyError}");
                LoggerService.Warning($"[Realtime] {friendlyError}");
                Console.WriteLine($"[RealtimeCoordinator] ⚠ {friendlyError}");
                FirePushEvent("realtimeStatusChanged", GetStatus());
            }
        }

        public async Task StopAsync()
        {
            _stopping = true;
            _server.MessageReceivedFromClient -= OnServerReceivedFromClient;
            UnsubscribeClientEvents();
            _discovery.StopResponder();
            await _server.StopAsync();
            await _client.DisconnectAsync();
            lock (_statusLock)
            {
                _role = RealtimeRole.Disabled;
                _connectedAt = null;
            }
            AddLog("info", "Coordinator parado.");
            Console.WriteLine("[RealtimeCoordinator] Stopped.");
            FirePushEvent("realtimeStatusChanged", GetStatus());
        }

        // ── Failover ──────────────────────────────────────────────────────────────

        private void SubscribeClientEvents()
        {
            _client.MessageReceived += OnClientMessageReceived;
            _client.Disconnected += OnClientDisconnected;
        }

        private void UnsubscribeClientEvents()
        {
            _client.MessageReceived -= OnClientMessageReceived;
            _client.Disconnected -= OnClientDisconnected;
        }

        private void OnClientDisconnected()
        {
            RealtimeRole currentRole;
            lock (_statusLock) { currentRole = _role; }
            if (_stopping || currentRole != RealtimeRole.Client) return;
            _ = HandleClientDisconnectedAsync();
        }

        private async Task HandleClientDisconnectedAsync()
        {
            UnsubscribeClientEvents();
            lock (_statusLock)
            {
                _connectedAt = null;
                _serverAddress = null;
            }

            // Phase 1: try to reconnect to the same server
            lock (_statusLock) { _role = RealtimeRole.Reconnecting; }
            AddLog("info", "Conexão com servidor perdida — tentando reconectar...");
            FirePushEvent("realtimeStatusChanged", GetStatus());

            string? serverIp;
            int serverPort;
            lock (_statusLock) { serverIp = _serverIp; serverPort = _serverPort; }

            if (serverIp != null)
            {
                for (int attempt = 1; attempt <= 3 && !_stopping; attempt++)
                {
                    await Task.Delay(3000);
                    if (_stopping) return;
                    AddLog("info", $"Reconexão {attempt}/3 para {serverIp}:{serverPort}...");
                    bool ok = await _client.ConnectAsync(serverIp, serverPort);
                    if (ok)
                    {
                        SubscribeClientEvents();
                        lock (_statusLock)
                        {
                            _role = RealtimeRole.Client;
                            _serverAddress = $"{_serverIp}:{_serverPort}";
                            _connectedAt = DateTime.UtcNow;
                        }
                        AddLog("info", $"Reconectado ao servidor {_serverAddress}.");
                        Console.WriteLine($"[RealtimeCoordinator] Failover: reconnected to {_serverAddress}");
                        FirePushEvent("realtimeStatusChanged", GetStatus());
                        return;
                    }
                }
            }

            if (_stopping) return;

            // Phase 2: discover whether a new server was elected
            lock (_statusLock) { _role = RealtimeRole.Discovering; }
            AddLog("info", "Servidor não responde — buscando novo servidor na rede...");
            FirePushEvent("realtimeStatusChanged", GetStatus());

            var found = await _discovery.DiscoverServerAsync(RealtimeServer.WsPort, TimeSpan.FromSeconds(3));
            if (_stopping) return;

            if (found.HasValue)
            {
                var (newIp, newPort) = found.Value;
                AddLog("info", $"Novo servidor encontrado em {newIp}:{newPort} — conectando...");
                bool ok = await _client.ConnectAsync(newIp, newPort);
                if (ok && !_stopping)
                {
                    SubscribeClientEvents();
                    lock (_statusLock)
                    {
                        _role = RealtimeRole.Client;
                        _serverIp = newIp;
                        _serverPort = newPort;
                        _serverAddress = $"{newIp}:{newPort}";
                        _connectedAt = DateTime.UtcNow;
                    }
                    AddLog("info", $"Conectado ao novo servidor {_serverAddress}. Papel: CLIENT.");
                    Console.WriteLine($"[RealtimeCoordinator] Failover: Role=CLIENT (new server) {_serverAddress}");
                    FirePushEvent("realtimeStatusChanged", GetStatus());
                    return;
                }
            }

            if (_stopping) return;

            // Phase 3: no server on the network — promote or stay in client mode
            if (_startMode == RealtimeStartMode.Client)
            {
                // Fixed-client mode: never promote to server; remain in error state
                SetError($"Servidor fixo indisponível — sem promoção a servidor (modo CLIENT).",
                         "Verifique se o servidor configurado em ServerHost está rodando.");
                AddLog("error", "Modo CLIENT fixo — não promovendo a servidor.");
                FirePushEvent("realtimeStatusChanged", GetStatus());
                return;
            }

            AddLog("info", "Nenhum servidor na rede — esta máquina assumirá o papel de servidor.");
            Console.WriteLine("[RealtimeCoordinator] Failover: promoting to SERVER.");
            lock (_statusLock) { _serverIp = null; }
            await TryStartServerAsync(RealtimeServer.WsPort);
        }

        // ── Notification ─────────────────────────────────────────────────────────

        public void NotifyComandaStatusChanged(int comandaId, int numeroComanda, string newStatus, string origin)
        {
            if (_role != RealtimeRole.Server && _role != RealtimeRole.Client) return;

            var correlationId = Guid.NewGuid().ToString("N")[..8];
            var msg = new RealtimeMessage
            {
                Type = "ComandaStatusChanged",
                Payload = new ComandaStatusChangedPayload
                {
                    ComandaId     = comandaId,
                    NumeroComanda = numeroComanda,
                    NewStatus     = newStatus,
                    Origin        = origin,
                    CorrelationId = correlationId,
                    MachineName   = _machineId
                },
                SenderId = _machineId
            };

            _hmac.Sign(msg);  // no-op se HMAC desabilitado

            Interlocked.Increment(ref _sentCount);
            lock (_statusLock) { _lastEventAt = DateTime.UtcNow; }

            var numStr = numeroComanda > 0 ? $"#{numeroComanda:D3}" : $"id={comandaId}";
            AddLog("sent", $"Enviado: Comanda {numStr} {newStatus}");

            _ = DispatchAsync(msg);

            FirePushEvent("realtimeStatusChanged", GetStatus());
        }

        // ── Server side: client sent a message to the server ─────────────────────────

        private void OnServerReceivedFromClient(string clientId, RealtimeMessage msg)
        {
            var (hmacOk, hmacReason) = _hmac.Verify(msg);
            if (!hmacOk)
            {
                AddLog("error", $"Mensagem rejeitada de cliente {clientId}: {hmacReason}");
                LoggerService.Warning($"[Realtime] Mensagem rejeitada (HMAC) de {clientId}: {hmacReason}");
                return;
            }

            Interlocked.Increment(ref _receivedCount);
            lock (_statusLock) { _lastEventAt = DateTime.UtcNow; }

            if (msg.Type == "ComandaStatusChanged")
            {
                var payload = ParseComandaPayload(msg.Payload);
                if (payload != null)
                {
                    var numStr = payload.NumeroComanda > 0 ? $"#{payload.NumeroComanda:D3}" : $"id={payload.ComandaId}";
                    AddLog("received", $"Recebido: Comanda {numStr} {payload.NewStatus} de {msg.SenderId}");
                    FirePushEvent("realtimeComandaStatusChanged", payload);
                }
                else
                {
                    AddLog("received", $"Recebido: {msg.Type} de {msg.SenderId}");
                }
            }
            else
            {
                AddLog("received", $"Recebido: {msg.Type} de {msg.SenderId}");
            }

            FirePushEvent("realtimeStatusChanged", GetStatus());
        }

        // ── Client side: server forwarded a message to this client ───────────────────

        private void OnClientMessageReceived(RealtimeMessage msg)
        {
            var (hmacOk, hmacReason) = _hmac.Verify(msg);
            if (!hmacOk)
            {
                AddLog("error", $"Mensagem rejeitada do servidor: {hmacReason}");
                LoggerService.Warning($"[Realtime] Mensagem rejeitada (HMAC) do servidor: {hmacReason}");
                return;
            }

            Interlocked.Increment(ref _receivedCount);
            lock (_statusLock) { _lastEventAt = DateTime.UtcNow; }

            if (msg.Type == "ComandaStatusChanged")
            {
                var payload = ParseComandaPayload(msg.Payload);
                if (payload != null)
                {
                    var numStr = payload.NumeroComanda > 0 ? $"#{payload.NumeroComanda:D3}" : $"id={payload.ComandaId}";
                    AddLog("received", $"Recebido: Comanda {numStr} {payload.NewStatus} de {msg.SenderId}");
                    FirePushEvent("realtimeComandaStatusChanged", payload);
                }
                else
                {
                    AddLog("received", $"Recebido: {msg.Type} de {msg.SenderId}");
                }
            }
            else
            {
                AddLog("received", $"Recebido: {msg.Type} de {msg.SenderId}");
            }

            FirePushEvent("realtimeStatusChanged", GetStatus());
        }

        // ── Helpers ──────────────────────────────────────────────────────────────────

        private Task DispatchAsync(RealtimeMessage msg) => _role switch
        {
            RealtimeRole.Server => _server.BroadcastAsync(msg),
            RealtimeRole.Client => _client.SendAsync(msg),
            _ => Task.CompletedTask
        };

        private ComandaStatusChangedPayload? ParseComandaPayload(object? rawPayload)
        {
            if (rawPayload == null) return null;
            try
            {
                var json = JsonSerializer.Serialize(rawPayload, _jsonOpts);
                return JsonSerializer.Deserialize<ComandaStatusChangedPayload>(json, _jsonReadOpts);
            }
            catch { return null; }
        }

        private void FirePushEvent(string type, object data)
        {
            try
            {
                var json = JsonSerializer.Serialize(new { type, data }, _jsonOpts);
                PushEventCallback?.Invoke(json);
            }
            catch { }
        }

        public RealtimeStatusInfo GetStatus()
        {
            lock (_statusLock)
            {
                return new RealtimeStatusInfo
                {
                    Enabled          = _enabled,
                    Mode             = _startMode switch
                    {
                        RealtimeStartMode.Server => "server",
                        RealtimeStartMode.Client => "client",
                        _                        => "auto",
                    },
                    Role             = _role switch
                    {
                        RealtimeRole.Server       => "server",
                        RealtimeRole.Client       => "client",
                        RealtimeRole.Connecting   => "connecting",
                        RealtimeRole.Reconnecting => "reconnecting",
                        RealtimeRole.Discovering  => "discovering",
                        RealtimeRole.Error        => "error",
                        _                         => "disabled"
                    },
                    LocalIp             = RealtimeDiscoveryService.GetLocalIpAddress(),
                    Port                = RealtimeServer.WsPort,
                    ServerAddress       = _serverAddress,
                    ConnectedClients    = _role == RealtimeRole.Server ? _server.ClientCount : 0,
                    ConnectedAt         = _connectedAt,
                    Error               = _lastError,
                    Suggestion          = _suggestion,
                    SentEventsCount     = _sentCount,
                    ReceivedEventsCount = _receivedCount,
                    LastEventAt         = _lastEventAt,
                    RecentLogs          = _logs.TakeLast(20).ToList()
                };
            }
        }

        private void SetError(string error, string? suggestion = null)
        {
            lock (_statusLock)
            {
                _role = RealtimeRole.Error;
                _lastError = error;
                _suggestion = suggestion;
            }
        }

        private void AddLog(string level, string message)
        {
            _logs.Enqueue(new RealtimeLogEntry
            {
                Timestamp = DateTime.Now,
                Level = level,
                Message = message
            });
            while (_logs.Count > MaxLogs)
                _logs.TryDequeue(out _);
        }

        public void Dispose() => StopAsync().GetAwaiter().GetResult();
    }
}
