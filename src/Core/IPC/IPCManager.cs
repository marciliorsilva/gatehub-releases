using Microsoft.Web.WebView2.Core;
using comandasXml.IPC.Handlers;
using comandasXml.IPC.Handlers.Comandas;
using comandasXml.IPC.Handlers.AppSettings;
using comandasXml.IPC.Handlers.Monitoramento;
using comandasXml.IPC.Handlers.Perdas;
using comandasXml.IPC.Handlers.Admin;
using comandasXml.IPC.Handlers.License;
using comandasXml.IPC.Handlers.AccessControl;
using comandasXml.IPC.Handlers.AccessControl.Lab;
using comandasXml.IPC.Handlers.Startup;
using comandasXml.IPC.Handlers.Updates;
using comandasXml.IPC.Handlers.Realtime;
using comandasXml.Services.AccessControl;
using comandasXml.Services;
using comandasXml.Services.Exceptions;
using comandasXml.Services.AccessControl.Lab;
using comandasXml.Services.Realtime;
using System.Text.Json;

namespace comandasXml.IPC
{
    /// <summary>
    /// Gerenciador de comunicação IPC entre WebView2 e backend .NET
    /// </summary>
    public class IPCManager
    {
        private readonly Dictionary<string, IIPCHandler> _handlers;
        private CoreWebView2? _webView;
        private readonly ComandaMonitoramentoService _monitoramentoService;
        private readonly NotificacaoRealtimeService _notificacaoService;
        private readonly PerdaCancelamentoService _perdaService;
        private readonly DatabaseConfigService _configService;
        private readonly RealtimeCoordinator _realtimeCoordinator;
        private TurnstileSessionManager? _turnstileSessionManager;
        private bool _isPreparingForExit;
        private int _uiThreadId;

        // Fila de respostas pendentes para serem enviadas na UI thread
        private readonly System.Collections.Concurrent.ConcurrentQueue<IPCResponse> _pendingResponses = new();
        // Fila de eventos push do realtime (JSON pré-serializado)
        private readonly System.Collections.Concurrent.ConcurrentQueue<string> _pendingPushEvents = new();
        private System.Threading.Timer? _responseTimer;
        private readonly object _timerLock = new();

        public IPCManager()
        {
            _handlers = new Dictionary<string, IIPCHandler>();

            // Inicializar serviço de configuração de banco de dados
            _configService = new DatabaseConfigService();

            // Inicializar serviço de monitoramento
            _monitoramentoService = new ComandaMonitoramentoService();
            _notificacaoService = new NotificacaoRealtimeService(_monitoramentoService);

            // Inicializar serviço de perdas
            _perdaService = new PerdaCancelamentoService();

            // Inicializar coordenador realtime LAN. Habilitado por padrão (modo auto);
            // polling continua como fallback quando desconectado.
            var (rtEnabled, rtMode, rtServerHost) = ReadRealtimeConfig();
            _realtimeCoordinator = new RealtimeCoordinator(enabled: rtEnabled, startMode: rtMode, preferredServerHost: rtServerHost);
            _realtimeCoordinator.PushEventCallback = EnqueuePushEvent;
            _ = _realtimeCoordinator.StartAsync();

            RegisterDefaultHandlers();

            LoggerService.Info($"IPCManager criado com {_handlers.Count} handlers");

            // Executar migrações de startup em background (atualiza CHECK constraint de roles)
            _ = RunStartupMigrationsAsync();
        }

        private async Task RunStartupMigrationsAsync()
        {
            try
            {
                // Só executar migrações quando o setup foi concluído e há banco configurado.
                // Não usar LocalDB como fallback — se não houver config, pular silenciosamente.
                if (!_configService.IsSetupCompleted())
                {
                    Console.WriteLine("[IPCManager] Setup não concluído — migrações de startup ignoradas.");
                    return;
                }

                string connectionString;
                try
                {
                    connectionString = Services.DatabaseConnectionManager.Instance.GetConnectionString();
                }
                catch (Services.Exceptions.DatabaseNotConfiguredException)
                {
                    Console.WriteLine("[IPCManager] Banco não configurado — migrações de startup ignoradas.");
                    return;
                }

                var provisionService = new Services.DatabaseProvisionService();
                await provisionService.RunStartupMigrationsAsync(connectionString);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[IPCManager] ⚠ Erro em migrações de startup: {ex.Message}");
            }
        }

        private static (bool Enabled, Services.Realtime.RealtimeStartMode Mode, string? ServerHost) ReadRealtimeConfig()
        {
            try
            {
                var configPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "MHAcesso",
                    "appsettings.json");

                if (!File.Exists(configPath))
                    return (true, Services.Realtime.RealtimeStartMode.Auto, null);

                using var document = JsonDocument.Parse(File.ReadAllText(configPath));
                if (!document.RootElement.TryGetProperty("Realtime", out var rt))
                    return (true, Services.Realtime.RealtimeStartMode.Auto, null);

                // Default to true when key is absent (new installations and legacy configs)
                bool enabled = !rt.TryGetProperty("Enabled", out var ev)
                    || ev.ValueKind == JsonValueKind.True
                    || (ev.ValueKind != JsonValueKind.False);

                var mode = Services.Realtime.RealtimeStartMode.Auto;
                if (rt.TryGetProperty("Mode", out var mv) && mv.ValueKind == JsonValueKind.String)
                {
                    mode = mv.GetString()?.ToLowerInvariant() switch
                    {
                        "server" => Services.Realtime.RealtimeStartMode.Server,
                        "client" => Services.Realtime.RealtimeStartMode.Client,
                        _        => Services.Realtime.RealtimeStartMode.Auto,
                    };
                }

                string? serverHost = null;
                if (rt.TryGetProperty("ServerHost", out var sh) && sh.ValueKind == JsonValueKind.String)
                    serverHost = sh.GetString();

                return (enabled, mode, serverHost);
            }
            catch (Exception ex)
            {
                LoggerService.Warning($"[Realtime] Erro ao ler configuração. Mantendo desabilitado: {ex.Message}");
            }

            return (false, Services.Realtime.RealtimeStartMode.Auto, null);
        }

        /// <summary>
        /// Registra os handlers padrão da aplicação
        /// </summary>
        private void RegisterDefaultHandlers()
        {
            var databaseConfigService = new Services.DatabaseConfigService();
            var databaseHealthService = new Services.DatabaseHealthService(databaseConfigService);
            var dependencyService = new DependencyService();

            // Handlers de licenciamento
            RegisterHandler(new CheckLicenseHandler());
            RegisterHandler(new ActivateLicenseHandler());

            // Handlers de sistema
            var appUpdateService = new AppUpdateService();
            RegisterHandler(new GetStatusHandler());
            RegisterHandler(new PingHandler());
            RegisterHandler(new GetApplicationStartupStatusHandler(databaseConfigService, databaseHealthService));
            RegisterHandler(new CheckStartupDependenciesHandler(dependencyService));
            RegisterHandler(new EnsureStartupDependenciesHandler(dependencyService));
            RegisterHandler(new CheckAppUpdateHandler(appUpdateService));
            RegisterHandler(new DownloadAppUpdateHandler(appUpdateService));
            RegisterHandler(new ApplyAppUpdateHandler(
                appUpdateService,
                () => PrepareForApplicationExitAsync(ApplicationExitReason.FutureUpdate)));
            RegisterHandler(new TestIpcHandler()); // Handler de teste
            RegisterHandler(new CloseApplicationHandler()); // Fechar aplicação

            // Handlers de banco de dados
            RegisterHandler(new CheckLocalDbHandler());
            RegisterHandler(new InstallLocalDbHandler());
            RegisterHandler(new InstallLocalDbInteractiveHandler());
            RegisterHandler(new CreateLocalDatabaseHandler());
            RegisterHandler(new ProvisionLocalDatabaseHandler());
            RegisterHandler(new TestNetworkConnectionHandler());
            RegisterHandler(new CreateNetworkDatabaseHandler());

            // Handlers de autenticação (passando configService para acesso à connection string)
            RegisterHandler(new LoginHandler(_configService));

            // Handlers de gerenciamento de usuários
            RegisterHandler(new CreateUserHandler(_configService));
            RegisterHandler(new ListUsersHandler(_configService));
            RegisterHandler(new ToggleUserStatusHandler(_configService));
            RegisterHandler(new UpdateUserHandler(_configService));
            RegisterHandler(new ResetUserPasswordHandler(_configService));
            RegisterHandler(new ChangePasswordHandler(_configService));

            // Handlers de comandas
            var appSettingsService = new Services.AppSettingsService();
            var xmlGeneratorService = new Services.XmlGeneratorService();
            var comandaEventoService = new Services.ComandaEventoService();
            var comandaUsoService = new Services.ComandaUsoService();
            var comandaService = new Services.ComandaService(appSettingsService, xmlGeneratorService, comandaEventoService, comandaUsoService);
            
            // Serviços para terminais
            var comandaCoreService = new Services.ComandaServices.ComandaCoreService(comandaEventoService, comandaUsoService);
            var comandaFisicaService = new Services.ComandaServices.ComandaFisicaService(comandaCoreService);
            var comandaMesaService = new Services.ComandaServices.ComandaMesaService(comandaCoreService);
            var comandaQrCodeService = new Services.ComandaServices.ComandaQrCodeService(comandaCoreService);
            
            RegisterHandler(new Handlers.Comandas.ListComandasHandler(comandaService));
            RegisterHandler(new Handlers.Comandas.CreateComandaHandler(comandaService));
            RegisterHandler(new Handlers.Comandas.CreateComandaRangeHandler(comandaService));
            RegisterHandler(new Handlers.Comandas.UpdateComandaHandler(comandaService));
            RegisterHandler(new Handlers.Comandas.DeleteComandaHandler(comandaService));
            RegisterHandler(new Handlers.Comandas.SaveComandaXmlHandler(xmlGeneratorService, appSettingsService, comandaFisicaService));

            // Handlers de Terminal de Entrada
            RegisterHandler(new Handlers.Comandas.AbrirComandaCartaoHandler(comandaFisicaService, appSettingsService, _realtimeCoordinator));
            RegisterHandler(new Handlers.Comandas.AbrirComandaMesaHandler(comandaMesaService));
            RegisterHandler(new Handlers.Comandas.AbrirComandaQrCodeHandler(comandaQrCodeService));
            RegisterHandler(new Handlers.Comandas.ListarCartoesDisponiveisHandler(comandaFisicaService));
            RegisterHandler(new Handlers.Comandas.ListarCartoesEmUsoHandler(comandaFisicaService));
            RegisterHandler(new Handlers.Comandas.ListarTodasComandasHandler(comandaFisicaService));
            RegisterHandler(new Handlers.Comandas.ListarMesasDisponiveisHandler(comandaMesaService));

            // Handlers de Terminal de Saída
            RegisterHandler(new Handlers.Comandas.FecharComandaHandler(comandaCoreService, comandaFisicaService, comandaMesaService, comandaQrCodeService, _realtimeCoordinator));
            RegisterHandler(new Handlers.Comandas.ConsultarComandaNumeroHandler(comandaCoreService));
            RegisterHandler(new Handlers.Comandas.ConsultarComandaCartaoHandler(comandaFisicaService, comandaCoreService));
            RegisterHandler(new Handlers.Comandas.ConsultarComandaMesaHandler(comandaMesaService, comandaCoreService));
            RegisterHandler(new Handlers.Comandas.ConsultarComandaQrCodeHandler(comandaQrCodeService, comandaCoreService));

            // Handlers de configurações (AppSettings)
            RegisterHandler(new Handlers.AppSettings.GetAppSettingHandler(appSettingsService));
            RegisterHandler(new Handlers.AppSettings.UpdateAppSettingHandler(appSettingsService));
            RegisterHandler(new Handlers.AppSettings.SelectFolderHandler());

            // Handlers de dashboard
            var dashboardService = new Services.DashboardService();
            RegisterHandler(new Handlers.Dashboard.GetDashboardMetricsHandler(dashboardService));
            RegisterHandler(new Handlers.Dashboard.GetDashboardHeatmapHandler(dashboardService));

            // Handlers de configuração de banco de dados
            RegisterHandler(new Handlers.Database.GetDatabaseConfigHandler(databaseConfigService));
            RegisterHandler(new Handlers.Database.SaveDatabaseConfigHandler(databaseConfigService));
            RegisterHandler(new Handlers.Database.TestDatabaseConnectionHandler(databaseConfigService));
            RegisterHandler(new Handlers.Database.CheckSetupCompletedHandler(databaseConfigService));

            // Handler de saúde do banco de dados (verificação em 4 camadas)
            RegisterHandler(new Handlers.Database.CheckDatabaseHealthHandler(databaseHealthService));

            // Handlers de reset de configurações
            var configResetService = new Services.ConfigResetService();
            RegisterHandler(new Handlers.Config.ResetConfigurationsHandler(configResetService));
            RegisterHandler(new Handlers.Config.ResetForNewSetupHandler(configResetService));

            // Handlers de monitoramento
            RegisterHandler(new GetAlertasAtivosHandler(_monitoramentoService));
            RegisterHandler(new GetEstatisticasMonitoramentoHandler(_monitoramentoService));
            RegisterHandler(new MarcarAlertaVisualizadoHandler(_monitoramentoService));
            RegisterHandler(new MarcarAlertaResolvidoHandler(_monitoramentoService));
            RegisterHandler(new AtualizarConfigMonitoramentoHandler(_monitoramentoService));

            // Handlers de perdas e cancelamentos
            RegisterHandler(new RegistrarPerdaHandler(_perdaService));
            RegisterHandler(new ListarPerdasHandler(_perdaService));
            RegisterHandler(new ProcessarPerdaHandler(_perdaService));
            RegisterHandler(new GetMetricasPerdasHandler(_perdaService));
            RegisterHandler(new GetTiposPerdasHandler());

            // Handlers de administracao - Cartoes
            RegisterHandler(new AdminCartoesHandler());
            RegisterHandler(new AdminCriarCartaoHandler(databaseConfigService));
            RegisterHandler(new AdminCriarCartoesLoteHandler(databaseConfigService));
            RegisterHandler(new AdminAlternarCartaoHandler());
            RegisterHandler(new AdminDeletarCartaoHandler());
            RegisterHandler(new AdminDeletarTodosCartoesHandler());

            // Handlers de administracao - Mesas
            RegisterHandler(new AdminMesasHandler());
            RegisterHandler(new AdminCriarMesaHandler());
            RegisterHandler(new AdminAtualizarMesaHandler());
            RegisterHandler(new AdminReservarMesaHandler());
            RegisterHandler(new AdminCancelarReservaMesaHandler());
            RegisterHandler(new AdminAlternarMesaHandler());
            RegisterHandler(new AdminDeletarMesaHandler());
            RegisterHandler(new AdminListarSetoresHandler());

            // Handlers de administracao - QR Codes
            RegisterHandler(new AdminQrCodesHandler());
            RegisterHandler(new AdminCriarQrCodeHandler());
            RegisterHandler(new AdminAlternarQrCodeHandler());
            RegisterHandler(new AdminDeletarQrCodeHandler());
            RegisterHandler(new AdminGerarQrCodeLoteHandler());
            RegisterHandler(new Handlers.Admin.GetSystemLogsHandler());
            RegisterHandler(new Handlers.Admin.ClearSystemLogsHandler());

            // Handlers Realtime LAN (experimental)
            RegisterHandler(new GetRealtimeStatusHandler(_realtimeCoordinator));
            RegisterHandler(new StartRealtimeHandler(_realtimeCoordinator));
            RegisterHandler(new StopRealtimeHandler(_realtimeCoordinator));

            // Diagnóstico operacional (ADMIN_MASTER)
            RegisterHandler(new Handlers.Admin.GetDiagnosticInfoHandler(databaseConfigService, _realtimeCoordinator));

            // ---------------------------------------------------------------
            // Módulo AccessControl — Comunicação com Controladora/Catraca SEC
            // Isolado do fluxo principal. Não possui dependência obrigatória.
            // ---------------------------------------------------------------
            RegisterAccessControlHandlers();
        }

        /// <summary>
        /// Registra handlers do módulo de controle de acesso (catraca SEC).
        /// Mantido separado para facilitar remoção ou desabilitação futura.
        /// </summary>
        private void RegisterAccessControlHandlers()
        {
            try
            {
                var configStore = new TurnstileConfigStore();

                // Functional services use their own trace service (not per-session Lab trace)
                var traceService      = new TurnstileTraceService();
                var turnstileService  = new TurnstileService(traceService);
                var diagnosticsService = new TurnstileDiagnosticsService(turnstileService);

                // Handlers funcionais existentes
                RegisterHandler(new GetTurnstileConfigHandler(configStore));
                RegisterHandler(new SaveTurnstileConfigHandler(configStore));
                RegisterHandler(new TestTurnstileConnectionHandler(turnstileService));
                RegisterHandler(new GetTurnstileStatusHandler(turnstileService));
                RegisterHandler(new SendTurnstileCommandHandler(turnstileService));
                RegisterHandler(new GetTurnstileDiagnosticsHandler(diagnosticsService));

                // Gerenciador de múltiplas sessões — injeta processador backend de XML
                // para que eventos externos atualizem o banco sem depender de aba aberta.
                var xmlStatusService = new Services.AccessControl.Lab.XmlComandaStatusService();
                _turnstileSessionManager = new TurnstileSessionManager(xmlStatusService.ProcessExternalEventAsync);
                var sessionManager = _turnstileSessionManager;
                var acAppSettings  = new Services.AppSettingsService();

                // Lab Mode — handlers por controladora
                RegisterHandler(new EnableLabModeHandler(sessionManager));
                RegisterHandler(new DisableLabModeHandler(sessionManager));
                RegisterHandler(new GetLabStatusHandler(sessionManager));
                RegisterHandler(new ClearTraceEventsHandler(sessionManager));
                RegisterHandler(new GetTraceEventsHandler(sessionManager));
                RegisterHandler(new SetEventAccessStatusHandler(sessionManager));

                // Servidor persistente — conectar_hold_watch (multi-sessão)
                RegisterHandler(new StartTurnstileServerHandler(sessionManager, acAppSettings));
                RegisterHandler(new StopTurnstileServerHandler(sessionManager));
                RegisterHandler(new GetTurnstileServerStatusHandler(sessionManager));

                // Servidor persistente — controle de relé
                RegisterHandler(new SendRelayCommandHandler(sessionManager));

                // Diagnóstico da placa (verificação sob demanda)
                RegisterHandler(new GetBoardStatusHandler(sessionManager));

                // Monitor de XML por controladora
                RegisterHandler(new GetXmlServerEventsHandler(sessionManager));
                RegisterHandler(new ClearXmlServerEventsHandler(sessionManager));

                // CRUD de controladoras (persistência em banco)
                var controladoraService = new ControladoraAcessoService();
                RegisterHandler(new ListControladorasHandler(controladoraService));
                RegisterHandler(new CreateControladoraHandler(controladoraService));
                RegisterHandler(new UpdateControladoraHandler(controladoraService, sessionManager));
                RegisterHandler(new DeleteControladoraHandler(controladoraService, sessionManager));

                // Integração de negócio: auto-registro e atualização de status via XML
                // Cria instâncias próprias para o módulo AccessControl (independentes das do fluxo principal)
                var acComandaEventoService = new Services.ComandaEventoService();
                var acComandaUsoService    = new Services.ComandaUsoService();
                var acComandaCoreService   = new Services.ComandaServices.ComandaCoreService(acComandaEventoService, acComandaUsoService);
                var acComandaFisicaService = new Services.ComandaServices.ComandaFisicaService(acComandaCoreService);
                RegisterHandler(new ProcessComandaReadHandler(acComandaFisicaService));
                RegisterHandler(new UpdateXmlComandaStatusHandler());

                LoggerService.Info("[AccessControl] 24 handlers registrados (6 funcionais + 5 Lab + 4 Servidor + 1 Diagnóstico + 2 XML + 4 CRUD + 2 negócio) — multi-sessão.");
            }
            catch (Exception ex)
            {
                // Falha no módulo AccessControl não deve impedir a inicialização do sistema principal
                Console.WriteLine($"[IPCManager] ⚠ Erro ao registrar handlers AccessControl: {ex.Message}");
                LoggerService.Warning($"[AccessControl] Handlers não registrados: {ex.Message}");
            }
        }

        /// <summary>
        /// Registra um handler customizado
        /// </summary>
        public void RegisterHandler(IIPCHandler handler)
        {
            _handlers[handler.ActionName] = handler;
            Console.WriteLine($"Handler registrado: {handler.ActionName}");
        }

        /// <summary>
        /// Inicializa o IPC com a instância do WebView2
        /// </summary>
        public void Initialize(CoreWebView2 webView)
        {
            _webView = webView;

            // Capturar ID da thread UI para marshaling
            _uiThreadId = Environment.CurrentManagedThreadId;

            LoggerService.Info($"IPCManager inicializado - UI Thread: {_uiThreadId}");

            // Registrar evento de recebimento de mensagens
            _webView.WebMessageReceived += OnWebMessageReceived;

            // Conectar serviço de notificações em tempo real
            _notificacaoService.Conectar(webView);

            // Iniciar monitoramento em background
            _monitoramentoService.Iniciar();

            // Iniciar timer para processar respostas pendentes na UI thread
            // O timer usa callback que será chamado em thread pool, mas verificamos e usamos PostMessage
            StartResponseProcessor();

            Console.WriteLine("===========================================");
            Console.WriteLine("IPC MANAGER - INICIALIZAÇÃO");
            Console.WriteLine("===========================================");
            Console.WriteLine($"IPC Manager inicializado com {_handlers.Count} handlers");
            Console.WriteLine($"Event WebMessageReceived conectado com sucesso");
            Console.WriteLine($"Serviço de monitoramento iniciado");
            Console.WriteLine("\nHandlers Registrados:");
            foreach (var handler in _handlers)
            {
                Console.WriteLine($"  - {handler.Key}");
            }
            Console.WriteLine("===========================================\n");
        }

        // Win32 API para postar mensagem para a janela
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        private const uint WM_USER = 0x0400;
        private const uint WM_APP = 0x8000;
        private const uint WM_PROCESS_IPC_RESPONSE = WM_APP + 100;

        private static IntPtr _mainWindowHandle = IntPtr.Zero;

        /// <summary>
        /// Define o handle da janela principal para posting de mensagens
        /// </summary>
        public static void SetMainWindowHandle(IntPtr hwnd)
        {
            _mainWindowHandle = hwnd;
            LoggerService.Info($"[IPC] Main window handle definido: {hwnd}");
        }

        /// <summary>
        /// Inicia o processador de respostas pendentes
        /// </summary>
        private void StartResponseProcessor()
        {
            // Timer que verifica a fila periodicamente (10ms)
            _responseTimer = new System.Threading.Timer(
                ProcessPendingResponsesCallback, 
                null, 
                TimeSpan.FromMilliseconds(10), 
                TimeSpan.FromMilliseconds(10)
            );
            LoggerService.Debug("[IPC] Timer de processamento de respostas iniciado");
        }

        /// <summary>
        /// Callback do timer - posta mensagem para a janela principal processar na UI thread
        /// </summary>
        private void ProcessPendingResponsesCallback(object? state)
        {
            if (_pendingResponses.IsEmpty) return;

            // Postar mensagem para a janela principal para processar na UI thread
            if (_mainWindowHandle != IntPtr.Zero)
            {
                PostMessage(_mainWindowHandle, WM_PROCESS_IPC_RESPONSE, IntPtr.Zero, IntPtr.Zero);
            }
        }

        /// <summary>
        /// Enfileira um evento push do realtime para ser enviado ao frontend na UI thread.
        /// Thread-safe — pode ser chamado de qualquer thread.
        /// </summary>
        private void EnqueuePushEvent(string eventJson)
        {
            _pendingPushEvents.Enqueue(eventJson);
            if (_mainWindowHandle != IntPtr.Zero)
                PostMessage(_mainWindowHandle, WM_PROCESS_IPC_RESPONSE, IntPtr.Zero, IntPtr.Zero);
        }

        /// <summary>
        /// Processa respostas e eventos push pendentes - DEVE ser chamado da UI thread
        /// </summary>
        public void ProcessPendingResponses()
        {
            if (Environment.CurrentManagedThreadId != _uiThreadId)
            {
                LoggerService.Warning($"[IPC] ProcessPendingResponses chamado de thread errada: {Environment.CurrentManagedThreadId}");
                return;
            }

            while (_pendingResponses.TryDequeue(out var response))
            {
                try
                {
                    SendResponseOnUIThread(response);
                }
                catch (Exception ex)
                {
                    LoggerService.Error(ex, $"[IPC] Erro ao processar resposta pendente: {response.RequestId}");
                }
            }

            while (_pendingPushEvents.TryDequeue(out var pushJson))
            {
                try
                {
                    if (_webView == null) break;
                    var escaped = pushJson.Replace("\\", "\\\\").Replace("\"", "\\\"");
                    _webView.ExecuteScriptAsync($"window.handleRealtimePush(\"{escaped}\")");
                }
                catch { }
            }
        }

        /// <summary>
        /// Envia resposta diretamente (DEVE ser chamado da UI thread)
        /// </summary>
        private void SendResponseOnUIThread(IPCResponse response)
        {
            if (_webView == null)
            {
                LoggerService.Error("[IPC] _webView é null em SendResponseOnUIThread");
                return;
            }

            try
            {
                // Usar JavaScriptEncoder para escape seguro
                var encoderOptions = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    WriteIndented = false,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };

                string json = JsonSerializer.Serialize(response, encoderOptions);
                string escapedJson = json.Replace("\\", "\\\\").Replace("\"", "\\\"");
                string script = $"window.handleIPCResponse(\"{escapedJson}\")";

                // Executar de forma síncrona para evitar problemas de thread
                _webView.ExecuteScriptAsync(script).ContinueWith(t =>
                {
                    if (t.IsFaulted)
                    {
                        LoggerService.Error(t.Exception, $"[IPC] ExecuteScriptAsync falhou: {response.RequestId}");
                    }
                    else
                    {
                        LoggerService.Info($"[IPC:SEND] Resposta enviada via fila - RequestId: {response.RequestId}");
                    }
                });
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, $"[IPC] Erro em SendResponseOnUIThread: {response.RequestId}");
            }
        }

        /// <summary>
        /// Processa mensagens recebidas do frontend
        /// </summary>
        private async void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            string? messageJson = null;
            string? action = null;
            string? requestId = null;

            try
            {
                // Obter JSON da mensagem
                messageJson = e.WebMessageAsJson;
                LoggerService.Debug($"[IPC] WebMessageReceived - Raw JSON recebido (length: {messageJson?.Length ?? 0})");

                // Deserializar mensagem
                var message = JsonSerializer.Deserialize<IPCMessage>(messageJson ?? "{}");
                action = message?.Action;
                requestId = message?.RequestId;

                // Verificar se é um log do frontend
                if (message?.Action == "frontend-log")
                {
                    ProcessFrontendLog(message);
                    return;
                }

                LoggerService.Info($"[IPC:RECEIVED] Action: {action} | RequestId: {requestId} | Thread: {Environment.CurrentManagedThreadId}");

                Console.WriteLine($"[IPC] Mensagem recebida: Action={action}, RequestId={requestId}, Length={messageJson?.Length ?? 0}");

                if (message == null || string.IsNullOrEmpty(message.Action))
                {
                    LoggerService.Warning("[IPC] Mensagem inválida: action não especificado");
                    Console.WriteLine("? ERRO: Mensagem inválida (action não especificado)");
                    await SendErrorAsync("Mensagem inválida: action não especificado", null);
                    return;
                }

                Console.WriteLine($"Action: {message.Action}");
                Console.WriteLine($"RequestId: {message.RequestId}");
                Console.WriteLine($"Data: {SanitizeForConsole(message.Data)}");

                // Verificar autorização por sessão (modo observação por padrão)
                var (authAllowed, authReason) = IpcSessionManager.Instance.Authorize(message.SessionId, message.Action);
                if (!authAllowed)
                {
                    LoggerService.Warning($"[IPC] Acesso bloqueado — action='{action}' reason='{authReason}'");
                    var deniedResponse = IPCResponse.CreateError(
                        "Acesso negado: " + authReason,
                        requestId,
                        "AUTH_DENIED"
                    );
                    await SendResponseAsync(deniedResponse);
                    return;
                }

                // Buscar handler correspondente
                if (_handlers.TryGetValue(message.Action, out var handler))
                {
                    LoggerService.Debug($"[IPC] Handler encontrado: {handler.GetType().Name} para action '{action}'");
                    Console.WriteLine($"? Handler encontrado: {handler.GetType().Name}");
                    Console.WriteLine("Executando handler...");

                    // Processar mensagem com o handler
                    var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                    IPCResponse response;
                    try
                    {
                        response = await handler.HandleAsync(message);
                    }
                    catch (DatabaseNotConfiguredException dbEx)
                    {
                        // Banco não configurado: retornar erro amigável sem stack trace técnico
                        stopwatch.Stop();
                        LoggerService.Warning($"[IPC] Banco não configurado para action '{action}': {dbEx.Message}");
                        response = IPCResponse.CreateError(
                            dbEx.Message,
                            requestId,
                            "DB_NOT_CONFIGURED"
                        );
                        await SendResponseAsync(response);
                        return;
                    }
                    stopwatch.Stop();

                    LoggerService.Info($"[IPC] Handler {handler.GetType().Name} executado em {stopwatch.ElapsedMilliseconds}ms - Success: {response.Success} - RequestId: {requestId}");

                    if (stopwatch.ElapsedMilliseconds > 500)
                        LoggerService.Warning($"[IPC] Handler lento: action='{action}' demorou {stopwatch.ElapsedMilliseconds}ms (threshold=500ms)");

                    if (!response.Success)
                    {
                        LoggerService.Warning($"[IPC] Handler retornou erro: {response.Error}");
                    }

                    Console.WriteLine($"? Handler executado com sucesso");
                    Console.WriteLine($"Response Success: {response.Success}");

                    await SendResponseAsync(response);
                }
                else
                {
                    // Handler não encontrado
                    LoggerService.Error($"[IPC] Handler NÃO encontrado para action '{message.Action}'");
                    Console.WriteLine($"? ERRO: Handler não encontrado para action '{message.Action}'");
                    Console.WriteLine($"Handlers disponíveis: {string.Join(", ", _handlers.Keys)}");
                    await SendErrorAsync($"Action '{message.Action}' não reconhecido", message.RequestId);
                }

                Console.WriteLine("???????????????????????????????????????????\n");
            }
            catch (JsonException ex)
            {
                LoggerService.Error(ex, $"[IPC] ERRO ao deserializar JSON - Action: {action} | RequestId: {requestId}");
                LoggerService.Error($"[IPC] JSON invalido recebido - Length: {messageJson?.Length ?? 0}");
                Console.WriteLine($"? Erro ao deserializar mensagem: {ex.Message}");
                await SendErrorAsync($"Formato JSON inválido: {ex.Message}", requestId);
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, $"[IPC] ERRO CRÍTICO ao processar mensagem - Action: {action} | RequestId: {requestId}");
                LoggerService.Error($"[IPC] StackTrace: {ex.StackTrace}");
                Console.WriteLine($"? Erro ao processar mensagem IPC: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");
                await SendErrorAsync($"Erro interno: {ex.Message}", requestId);
            }
        }

        /// <summary>
        /// Processa logs recebidos do frontend (React)
        /// </summary>
        private void ProcessFrontendLog(IPCMessage message)
        {
            try
            {
                if (message.Data == null) return;

                var logData = JsonSerializer.Deserialize<FrontendLogData>(message.Data.ToString() ?? "{}");
                if (logData == null) return;

                LoggerService.LogFromFrontend(
                    logData.Level ?? "info",
                    logData.Message ?? "No message",
                    logData.Source,
                    logData.StackTrace
                );
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "Erro ao processar log do frontend");
            }
        }

        private static string SanitizeForConsole(object? data)
        {
            if (data == null) return "(null)";

            try
            {
                var json = data.ToString();
                if (string.IsNullOrWhiteSpace(json)) return "(empty)";

                using var document = JsonDocument.Parse(json);
                var redacted = RedactJsonElement(document.RootElement);
                return JsonSerializer.Serialize(redacted);
            }
            catch
            {
                return "[payload_sanitization_failed]";
            }
        }

        private static object? RedactJsonElement(JsonElement element)
        {
            return element.ValueKind switch
            {
                JsonValueKind.Object => element.EnumerateObject().ToDictionary(
                    property => property.Name,
                    property => IsSensitiveField(property.Name)
                        ? (object?)"********"
                        : RedactJsonElement(property.Value),
                    StringComparer.OrdinalIgnoreCase),
                JsonValueKind.Array => element.EnumerateArray().Select(RedactJsonElement).ToList(),
                JsonValueKind.String => element.GetString(),
                JsonValueKind.Number => element.TryGetInt64(out var longValue)
                    ? longValue
                    : element.TryGetDouble(out var doubleValue) ? doubleValue : element.GetRawText(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                JsonValueKind.Null => null,
                _ => element.GetRawText()
            };
        }

        private static bool IsSensitiveField(string name)
        {
            var normalized = name.ToLowerInvariant();
            return normalized.Contains("password")
                || normalized.Contains("senha")
                || normalized.Contains("token")
                || normalized.Contains("serial")
                || normalized.Contains("connectionstring")
                || normalized.Contains("access_token")
                || normalized.Contains("githubaccesstoken");
        }

        /// <summary>
        /// Classe para deserializar dados de log do frontend
        /// </summary>
        private class FrontendLogData
        {
            public string? Level { get; set; }
            public string? Message { get; set; }
            public string? Source { get; set; }
            public string? StackTrace { get; set; }
        }

        /// <summary>
        /// Envia uma resposta para o frontend (thread-safe)
        /// </summary>
        private async Task SendResponseAsync(IPCResponse response)
        {
            if (_webView == null)
            {
                LoggerService.Error("[IPC:SEND] _webView é null! Não é possível enviar resposta.");
                return;
            }

            try
            {
                LoggerService.Info($"[IPC:SEND] Preparando envio - RequestId: {response.RequestId} | Success: {response.Success} | Thread: {Environment.CurrentManagedThreadId}");

                Console.WriteLine("\n============================================");
                Console.WriteLine("      ENVIANDO RESPOSTA IPC");
                Console.WriteLine("============================================");
                Console.WriteLine($"RequestId: {response.RequestId}");
                Console.WriteLine($"Success: {response.Success}");
                Console.WriteLine($"Thread atual: {Environment.CurrentManagedThreadId}, UI Thread: {_uiThreadId}");

                // Serializar com encoder seguro para JavaScript (UnsafeRelaxedJsonEscaping evita escape desnecessário de caracteres como '<', '>')
                var encoderOptions = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    WriteIndented = false,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };

                string safeJson = JsonSerializer.Serialize(response, encoderOptions);
                LoggerService.Debug($"[IPC:SEND] JSON serializado - Length: {safeJson.Length}");

                // Escapar aspas duplas para uso dentro de string JavaScript
                string escapedJson = safeJson.Replace("\\", "\\\\").Replace("\"", "\\\"");

                string script = $"window.handleIPCResponse(\"{escapedJson}\")";

                // Verificar se estamos na thread UI
                if (Environment.CurrentManagedThreadId == _uiThreadId)
                {
                    // Já estamos na thread UI - executar diretamente
                    LoggerService.Debug($"[IPC:SEND] Na thread UI ({_uiThreadId}), executando ExecuteScriptAsync");
                    try
                    {
                        var result = await _webView.ExecuteScriptAsync(script);
                        Console.WriteLine($"✓ Script executado com sucesso (thread UI)");
                        LoggerService.Info($"[IPC:SEND] ExecuteScriptAsync OK - RequestId: {response.RequestId} - Result: {result}");
                    }
                    catch (Exception ex)
                    {
                        LoggerService.Error(ex, $"[IPC:SEND] ExecuteScriptAsync FALHOU na thread UI - RequestId: {response.RequestId}");
                        throw;
                    }
                }
                else
                {
                    // Estamos em outra thread - enfileirar para processar na UI thread
                    LoggerService.Warning($"[IPC:SEND] Thread {Environment.CurrentManagedThreadId} != UI Thread {_uiThreadId} - Enfileirando resposta");

                    _pendingResponses.Enqueue(response);
                    LoggerService.Info($"[IPC:SEND] Resposta enfileirada - RequestId: {response.RequestId} - Queue size: {_pendingResponses.Count}");

                    // Forçar processamento postando mensagem para janela principal
                    if (_mainWindowHandle != IntPtr.Zero)
                    {
                        PostMessage(_mainWindowHandle, WM_PROCESS_IPC_RESPONSE, IntPtr.Zero, IntPtr.Zero);
                    }

                    Console.WriteLine($"✓ Resposta enfileirada para UI thread");
                }

                Console.WriteLine("============================================\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ ERRO CRÍTICO ao enviar resposta IPC: {ex.Message}");
                LoggerService.Error(ex, $"[IPC:SEND] ERRO CRÍTICO - RequestId: {response.RequestId} - Message: {ex.Message}");
                LoggerService.Error($"[IPC:SEND] StackTrace: {ex.StackTrace}");
            }
        }

        /// <summary>
        /// Envia uma resposta de erro para o frontend
        /// </summary>
        private async Task SendErrorAsync(string errorMessage, string? requestId)
        {
            LoggerService.Warning($"[IPC:ERROR] Enviando erro para frontend - RequestId: {requestId} - Error: {errorMessage}");
            var response = IPCResponse.CreateError(errorMessage, requestId);
            await SendResponseAsync(response);
        }

        /// <summary>
        /// Para todos os servicos de runtime antes de um encerramento real.
        /// Usado pelo tray e, futuramente, pelo fluxo de update online.
        /// </summary>
        public async Task PrepareForApplicationExitAsync(ApplicationExitReason reason)
        {
            if (_isPreparingForExit)
            {
                LoggerService.Info($"[IPC] PrepareForApplicationExitAsync ignorado: shutdown ja em andamento. Reason={reason}");
                return;
            }

            _isPreparingForExit = true;
            LoggerService.Info($"[IPC] Preparando encerramento real. Reason={reason}");

            try
            {
                try
                {
                    _monitoramentoService.Parar();
                    LoggerService.Info("[IPC] Monitoramento de comandas parado.");
                }
                catch (Exception ex)
                {
                    LoggerService.Error(ex, "[IPC] Erro ao parar monitoramento de comandas.");
                }

                try
                {
                    _notificacaoService.Desconectar();
                    LoggerService.Info("[IPC] Notificacoes realtime desconectadas.");
                }
                catch (Exception ex)
                {
                    LoggerService.Error(ex, "[IPC] Erro ao desconectar notificacoes realtime.");
                }

                try
                {
                    await _realtimeCoordinator.StopAsync();
                    LoggerService.Info("[IPC] Realtime coordinator parado.");
                }
                catch (Exception ex)
                {
                    LoggerService.Error(ex, "[IPC] Erro ao parar realtime coordinator.");
                }

                if (_turnstileSessionManager != null)
                {
                    await _turnstileSessionManager.StopAllAsync();
                }
                else
                {
                    LoggerService.Info("[IPC] Nenhum TurnstileSessionManager registrado para shutdown.");
                }
            }
            finally
            {
                LoggerService.Info($"[IPC] Preparacao de encerramento concluida. Reason={reason}");
            }
        }

        /// <summary>
        /// Remove o listener de mensagens
        /// </summary>
        public void Dispose()
        {
            LoggerService.Info("[IPC] Disposing IPCManager...");

            // Parar timer
            _responseTimer?.Dispose();
            _responseTimer = null;

            try
            {
                _monitoramentoService.Parar();
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[IPC] Erro ao parar monitoramento durante Dispose.");
            }

            try
            {
                _notificacaoService.Dispose();
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[IPC] Erro ao descartar notificacoes durante Dispose.");
            }

            try
            {
                _realtimeCoordinator.Dispose();
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[IPC] Erro ao descartar realtime coordinator durante Dispose.");
            }

            if (_webView != null)
            {
                _webView.WebMessageReceived -= OnWebMessageReceived;
                _webView = null;
                LoggerService.Info("[IPC] IPCManager disposed");
            }
        }
    }
}
