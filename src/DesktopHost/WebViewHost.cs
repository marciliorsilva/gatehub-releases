using Microsoft.Web.WebView2.Core;
using comandasXml.IPC;
using comandasXml.Services;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace comandasXml
{
    /// <summary>
    /// Classe responsável por hospedar e gerenciar o WebView2 em uma janela Win32
    /// </summary>
    public class WebViewHost
    {
        // ============================================
        // CONFIGURAÇÃO DE AMBIENTE
        // ============================================
        
        /// <summary>
        /// Define o modo de carregamento do frontend
        /// true = Modo Desenvolvimento (http://localhost:5173)
        /// false = Modo Produo (ui/dist/index.html)
        /// </summary>
        private const bool USE_DEV_SERVER = false;
        
        /// <summary>
        /// Define se DevTools (F12) estar habilitado
        /// true = Desenvolvimento (permitir debug)
        /// false = Produo (desabilitar para usurio final)
        /// </summary>
        private const bool ENABLE_DEVTOOLS = false;
        
        /// <summary>
        /// URL do servidor de desenvolvimento Vite
        /// </summary>
        private const string DEV_SERVER_URL = "http://localhost:5173";
        
        /// <summary>
        /// <summary>
        /// Caminho relativo para o frontend. Pode apontar para a pasta de produo (ui/dist)
        /// ou diretamente para a pasta de desenvolvimento `ui/` na raiz do projeto.
        /// </summary>
        private const string PRODUCTION_BUILD_PATH = "ui";

        // ============================================
        // Win32 IMPORTS
        // ============================================
        
        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetWindowText(IntPtr hWnd, string lpString);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const string AppWindowTitle = "MH Acesso - Sistema de Comandas";

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;

            public int Width => Right - Left;
            public int Height => Bottom - Top;
        }

        // ============================================
        // FIELDS
        // ============================================
        
        private IntPtr _parentHwnd;
        private CoreWebView2Environment? _environment;
        private CoreWebView2Controller? _controller;
        private CoreWebView2? _webView;
        private IPCManager? _ipcManager;
        private CancellationTokenSource? _titleSyncCancellation;
        private bool _isDisposed = false;

        /// <summary>
        /// Obtém a instncia do CoreWebView2 aps inicialização
        /// </summary>
        public CoreWebView2? WebView => _webView;

        /// <summary>
        /// Obtém a instância do IPCManager após inicialização
        /// </summary>
        public IPCManager? IPCManager => _ipcManager;

        /// <summary>
        /// Indica se o WebView2 foi inicializado com sucesso
        /// </summary>
        public bool IsInitialized => _webView != null && _controller != null;

        // ============================================
        // INITIALIZATION
        // ============================================
        
        /// <summary>
        /// Inicializa o WebView2 de forma assncrona
        /// </summary>
        /// <param name="parentHwnd">Handle da janela pai Win32</param>
        public async Task InitializeAsync(IntPtr parentHwnd)
        {
            _parentHwnd = parentHwnd;

            try
            {
                Console.WriteLine("===========================================");
                Console.WriteLine("INICIALIZANDO WEBVIEW2");
                Console.WriteLine("===========================================");
                Console.WriteLine($"Parent HWND: {parentHwnd}");
                
                // Usar pasta específica do usurio ao invs de Temp
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string userDataFolder = Path.Combine(appData, "MHControladoras", "WebView2Data");
                
                // Criar pasta se não existir
                if (!Directory.Exists(userDataFolder))
                {
                    Directory.CreateDirectory(userDataFolder);
                    Console.WriteLine($"Criado UserDataFolder: {userDataFolder}");
                }
                else
                {
                    Console.WriteLine($"UserDataFolder: {userDataFolder}");
                }
                
                // Tentar criar ambiente com opes explcitas
                Console.WriteLine("\nCriando CoreWebView2Environment...");

                var options = new CoreWebView2EnvironmentOptions();
                // Em produção, não usar --disable-web-security (apenas desabilitar cache)
                // Em dev (USE_DEV_SERVER=true) o arquivo local é carregado via HTTP, então sem necessidade da flag
                options.AdditionalBrowserArguments = USE_DEV_SERVER
                    ? "--disable-web-security --allow-file-access-from-files --disable-cache --disk-cache-size=0"
                    : "--disable-cache --disk-cache-size=0";

                _environment = await CoreWebView2Environment.CreateAsync(
                    browserExecutableFolder: null, // Usar verso instalada
                    userDataFolder: userDataFolder,
                    options: options);
                
                Console.WriteLine("? Environment criado com sucesso");
                Console.WriteLine($"   Browser Version: {_environment.BrowserVersionString}");

                // Criar controlador
                Console.WriteLine("\nCriando CoreWebView2Controller...");
                _controller = await _environment.CreateCoreWebView2ControllerAsync(parentHwnd);
                Console.WriteLine("? Controller criado com sucesso");

                // Obter instncia do WebView2
                _webView = _controller.CoreWebView2;
                Console.WriteLine("? CoreWebView2 obtido com sucesso");
                SetParentWindowTitle();

                // IMPORTANTE: Tornar o controller visvel ANTES de configurar
                _controller.IsVisible = true;
                Console.WriteLine("? Controller tornado visvel");

                // Configurar o WebView2 para ocupar toda a rea da janela
                Console.WriteLine("\nConfigurando bounds...");
                ResizeWebView();

                // Configurações iniciais
                Console.WriteLine("Configurando settings...");
                _webView.Settings.IsStatusBarEnabled = false;
                _webView.Settings.AreDefaultContextMenusEnabled = ENABLE_DEVTOOLS; // Menu de contexto apenas em dev
                _webView.Settings.IsZoomControlEnabled = false; // Desabilitar zoom
                _webView.Settings.AreDevToolsEnabled = ENABLE_DEVTOOLS; // Controlar DevTools
                // Desabilitar atalhos de teclado do navegador (F3=Find, F5=Reload, ESC=Stop, etc.)
                // para que os atalhos de teclado do React (F2, F3, ESC) funcionem sem interferência
                _webView.Settings.AreBrowserAcceleratorKeysEnabled = false;
                
                Console.WriteLine($"? Settings configurados (DevTools: {(ENABLE_DEVTOOLS ? "Habilitado" : "Desabilitado")}, Menu Contexto: {(ENABLE_DEVTOOLS ? "Habilitado" : "Desabilitado")})");

                // Desabilitar atalhos de teclado do DevTools se estiver em produo
                if (!ENABLE_DEVTOOLS)
                {
                    _controller.AcceleratorKeyPressed += (s, e) =>
                    {
                        // Bloquear F12, Ctrl+Shift+I, Ctrl+Shift+J, Ctrl+Shift+C
                        var key = e.VirtualKey;
                        
                        bool isF12 = key == 123; // F12
                        bool isCtrlShiftI = key == 73 && e.KeyEventKind == CoreWebView2KeyEventKind.KeyDown && 
                                          (System.Windows.Forms.Control.ModifierKeys & System.Windows.Forms.Keys.Control) != 0 &&
                                          (System.Windows.Forms.Control.ModifierKeys & System.Windows.Forms.Keys.Shift) != 0;
                        bool isCtrlShiftJ = key == 74 && e.KeyEventKind == CoreWebView2KeyEventKind.KeyDown &&
                                          (System.Windows.Forms.Control.ModifierKeys & System.Windows.Forms.Keys.Control) != 0 &&
                                          (System.Windows.Forms.Control.ModifierKeys & System.Windows.Forms.Keys.Shift) != 0;
                        bool isCtrlShiftC = key == 67 && e.KeyEventKind == CoreWebView2KeyEventKind.KeyDown &&
                                          (System.Windows.Forms.Control.ModifierKeys & System.Windows.Forms.Keys.Control) != 0 &&
                                          (System.Windows.Forms.Control.ModifierKeys & System.Windows.Forms.Keys.Shift) != 0;
                        
                        if (isF12 || isCtrlShiftI || isCtrlShiftJ || isCtrlShiftC)
                        {
                            e.Handled = true;
                            Console.WriteLine($"? Tentativa de abrir DevTools bloqueada (Key: {key})");
                        }
                    };
                    
                    Console.WriteLine("? Atalhos de DevTools bloqueados");
                }
                
                // Adicionar handlers de eventos para debug
                _webView.NavigationStarting += (s, e) =>
                {
                    Console.WriteLine($"?? NavigationStarting: {e.Uri}");
                };

                _webView.NavigationCompleted += (s, e) =>
                {
                    if (e.IsSuccess)
                    {
                        Console.WriteLine($"? NavigationCompleted: Sucesso!");
                        _ = EnsureWindowTitleAsync();
                    }
                    else
                    {
                        Console.WriteLine($"? NavigationCompleted: Falhou - {e.WebErrorStatus}");
                    }
                };

                _webView.ContentLoading += (s, e) =>
                {
                    SetParentWindowTitle();
                    Console.WriteLine("?? ContentLoading...");
                };

                _webView.DocumentTitleChanged += (s, e) =>
                {
                    SetParentWindowTitle();
                };

                // Inicializar IPC Manager
                Console.WriteLine("\nInicializando IPC Manager...");
                _ipcManager = new IPCManager();
                _ipcManager.Initialize(_webView);
                Console.WriteLine("? IPC Manager inicializado");

                // TESTE: Enviar mensagem de teste do backend para frontend
                Console.WriteLine("\n===========================================");
                Console.WriteLine("TESTE IPC - Backend ? Frontend");
                Console.WriteLine("===========================================");
                Console.WriteLine("Enviando mensagem de teste para o frontend...");
                
                try
                {
                    var testMessage = new
                    {
                        type = "backendReady",
                        message = "Backend IPC est pronto para receber mensagens",
                        timestamp = DateTime.Now.ToString("O")
                    };
                    
                    string json = System.Text.Json.JsonSerializer.Serialize(testMessage);
                    _webView.PostWebMessageAsJson(json);
                    Console.WriteLine("? Mensagem de teste enviada para frontend");
                    Console.WriteLine($"   Contedo: {json}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"? Erro ao enviar mensagem de teste: {ex.Message}");
                }
                Console.WriteLine("===========================================\n");

                // Carregar aplicao frontend
                Console.WriteLine("\nCarregando frontend...");
                await LoadFrontendAsync();

                Console.WriteLine("\n===========================================");
                Console.WriteLine("? WEBVIEW2 INICIALIZADO COM SUCESSO!");
                Console.WriteLine("===========================================\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine("\n===========================================");
                Console.WriteLine("? ERRO AO INICIALIZAR WEBVIEW2");
                Console.WriteLine("===========================================");
                Console.WriteLine($"Tipo: {ex.GetType().Name}");
                Console.WriteLine($"Mensagem: {ex.Message}");
                Console.WriteLine($"HRESULT: {ex.HResult:X8}");
                
                if (ex.HResult == unchecked((int)0x80070002))
                {
                    Console.WriteLine("\n??  Erro: Arquivo não encontrado");
                    Console.WriteLine("   Possveis causas:");
                    Console.WriteLine("   1. WebView2 Runtime corrompido");
                    Console.WriteLine("   2. Reinstale: winget install Microsoft.EdgeWebView2Runtime");
                }
                else if (ex.HResult == unchecked((int)0x8007000E))
                {
                    Console.WriteLine("\n??  Erro: Memria insuficiente ou recurso em uso");
                }
                
                Console.WriteLine($"\nStackTrace:\n{ex.StackTrace}");
                
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"\nInnerException: {ex.InnerException.Message}");
                }
                
                Console.WriteLine("===========================================\n");
                throw;
            }
        }

        // ============================================
        // FRONTEND LOADING
        // ============================================
        
        /// <summary>
        /// Carrega o frontend React baseado na configuração
        /// </summary>
        private async Task LoadFrontendAsync()
        {
            if (_webView == null)
                return;

            if (USE_DEV_SERVER)
            {
                await LoadDevelopmentServerAsync();
            }
            else
            {
                await LoadProductionBuildAsync();
            }
        }

        /// <summary>
        /// Carrega o servidor de desenvolvimento Vite
        /// </summary>
        private Task LoadDevelopmentServerAsync()
        {
            if (_webView == null)
                return Task.CompletedTask;

            Console.WriteLine("===========================================");
            Console.WriteLine("MODO: DESENVOLVIMENTO");
            Console.WriteLine($"URL: {DEV_SERVER_URL}");
            Console.WriteLine("===========================================");
            Console.WriteLine("Certifique-se que o servidor Vite est rodando:");
            Console.WriteLine("  cd ui");
            Console.WriteLine("  npm run dev");
            Console.WriteLine("===========================================\n");

            SetParentWindowTitle();
            _webView.Navigate(DEV_SERVER_URL);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Carrega o build de produo do React
        /// </summary>
        private async Task LoadProductionBuildAsync()
        {
            if (_webView == null)
            {
                Console.WriteLine("? ERRO: WebView não inicializado");
                return;
            }

            string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            // Primeiro, tente localizar o build em <baseDirectory>/ui/dist
            string distPath = Path.Combine(baseDirectory, PRODUCTION_BUILD_PATH, "dist");
            string indexPathDist = Path.Combine(distPath, "index.html");

            // Se não existir, tente usar diretamente a pasta ui/ na raiz do projeto
            string uiFolderPath = Path.Combine(baseDirectory, PRODUCTION_BUILD_PATH);
            string indexPathUi = Path.Combine(uiFolderPath, "index.html");

            Console.WriteLine("===========================================");
            Console.WriteLine("CARREGANDO APLICAO REACT");
            Console.WriteLine($"BaseDirectory: {baseDirectory}");
            Console.WriteLine($"Procurando frontend em: {distPath} (dist) e em {uiFolderPath} (ui)");
            Console.WriteLine($"Index (dist): {indexPathDist} exists={File.Exists(indexPathDist)}");
            Console.WriteLine($"Index (ui): {indexPathUi} exists={File.Exists(indexPathUi)}");
            Console.WriteLine("===========================================\n");

            // Preferir o build em dist, mas se não existir, aceitar a pasta ui/ (til durante desenvolvimento)
            bool useDist = Directory.Exists(distPath) && File.Exists(indexPathDist);
            bool useUiFolder = Directory.Exists(uiFolderPath) && File.Exists(indexPathUi);

            if (!useDist && !useUiFolder)
            {
                Console.WriteLine("? ERRO CRTICO: Build não encontrado nem em 'ui/dist' nem em 'ui/'!");
                Console.WriteLine($"   Procurado em: {distPath} e em: {uiFolderPath}");
                await LoadErrorPageAsync("Build Não Encontrado", 
                    $"O build do frontend não foi encontrado em:<br><code>{distPath}</code> nem em:<br><code>{uiFolderPath}</code>",
                    new[] {
                        "Execute <code>cd ui && npm run build</code> ou gere os arquivos estticos na pasta ui/",
                        "Verifique se a pasta dist foi criada",
                        "Rebuilde o projeto .NET: <code>dotnet build</code>"
                    });
                return;
            }

            try
            {
                // Configurar o ambiente para suportar UTF-8
                _webView.Settings.IsWebMessageEnabled = true;
                
                // Usar SetVirtualHostNameToFolderMapping para melhor compatibilidade
                Console.WriteLine("Configurando Virtual Host Mapping...");
                // Mapear para a pasta dist quando disponível, caso contrrio mapear para a pasta ui/
                string mappingFolder = useDist ? distPath : uiFolderPath;
                _webView.SetVirtualHostNameToFolderMapping(
                    "app.local",
                    mappingFolder,
                    CoreWebView2HostResourceAccessKind.Allow
                );

                // Interceptar requisi??es para adicionar charset UTF-8 nos headers
                _webView.AddWebResourceRequestedFilter("https://app.local/*", CoreWebView2WebResourceContext.All);
                _webView.WebResourceRequested += (s, e) =>
                {
                    // Log da requisição
                    Console.WriteLine($"[WebResource] {e.Request.Method} {e.Request.Uri}");
                    
                    // Se for HTML, JS ou CSS, adicionar charset UTF-8
                    var deferral = e.GetDeferral();
                    
                    try
                    {
                        var uri = e.Request.Uri;
                        
                        // Determinar Content-Type baseado na extenso
                        string? contentType = null;
                        if (uri.EndsWith(".html") || uri.EndsWith(".htm"))
                        {
                            contentType = "text/html; charset=utf-8";
                        }
                        else if (uri.EndsWith(".js") || uri.EndsWith(".mjs"))
                        {
                            contentType = "application/javascript; charset=utf-8";
                        }
                        else if (uri.EndsWith(".css"))
                        {
                            contentType = "text/css; charset=utf-8";
                        }
                        else if (uri.EndsWith(".json"))
                        {
                            contentType = "application/json; charset=utf-8";
                        }
                        
                        // Se precisar adicionar charset, interceptar a resposta
                        if (contentType != null && e.Response == null)
                        {
                            // Obter o caminho do arquivo local
                            var localPath = uri.Replace("https://app.local/", "");
                            var filePath = Path.Combine(mappingFolder, localPath);
                            
                            if (File.Exists(filePath))
                            {
                                // Ler arquivo como UTF-8
                                var content = File.ReadAllText(filePath, System.Text.Encoding.UTF8);
                                var bytes = System.Text.Encoding.UTF8.GetBytes(content);
                                var stream = new MemoryStream(bytes);
                                
                                // Criar resposta customizada com Content-Type correto
                                var environment = _environment;
                                if (environment != null)
                                {
                                    e.Response = environment.CreateWebResourceResponse(
                                        stream,
                                        200,
                                        "OK",
                                        $"Content-Type: {contentType}\r\nCache-Control: no-cache"
                                    );
                                    
                                    Console.WriteLine($"  ? Servindo com {contentType}: {localPath}");
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"  ? Erro ao processar recurso: {ex.Message}");
                    }
                    finally
                    {
                        deferral.Complete();
                    }
                };

                // Varivel para rastrear estado da navegao
                bool navigationCompleted = false;
                bool navigationFailed = false;
                string? errorStatus = null;

                // Handler de sucesso/erro de navegao
                EventHandler<CoreWebView2NavigationCompletedEventArgs> navigationHandler = null!;
                navigationHandler = (s, e) =>
                {
                    navigationCompleted = true;
                    
                    if (!e.IsSuccess)
                    {
                        navigationFailed = true;
                        errorStatus = e.WebErrorStatus.ToString();
                        Console.WriteLine($"? Navegao FALHOU: {e.WebErrorStatus}");
                    }
                    else
                    {
                        Console.WriteLine($"? Navegao COMPLETADA com sucesso!");
                    }
                    
                    // Remover handler aps uso
                    _webView.NavigationCompleted -= navigationHandler;
                };

                _webView.NavigationCompleted += navigationHandler;

                string virtualUri = "https://app.local/index.html";
                
                Console.WriteLine("===========================================");
                Console.WriteLine("MODO: PRODUO");
                Console.WriteLine($"Build encontrado: {distPath}");
                Console.WriteLine($"Usando Virtual Host: {virtualUri}");
                Console.WriteLine($"UTF-8 Encoding: Habilitado");
                Console.WriteLine("===========================================");
                Console.WriteLine("Navegando para o build...\n");

                SetParentWindowTitle();
                _ = EnsureWindowTitleAsync();
                _webView.Navigate(virtualUri);

                // Aguardar navegao completar (máximo 15 segundos)
                int attempts = 0;
                int maxAttempts = 150; // 15 segundos (100ms * 150)
                
                while (!navigationCompleted && attempts < maxAttempts)
                {
                    await Task.Delay(100);
                    attempts++;
                    
                    // Log de progresso a cada 5 segundos
                    if (attempts % 50 == 0)
                    {
                        Console.WriteLine($"? Aguardando navegao completar... ({attempts / 10}s)");
                    }
                }

                // Verificar resultado
                if (!navigationCompleted)
                {
                    Console.WriteLine("?? TIMEOUT: Navegao não completou em 15 segundos");
                    await LoadErrorPageAsync(
                        "Timeout ao Carregar",
                        "A aplicao não carregou dentro do tempo esperado (15 segundos).",
                        new[] {
                            "Verifique se o build est corrompido",
                            "Tente rebuildar: <code>cd ui && npm run build</code>",
                            "Limpe o cache: <code>Remove-Item -Recurse $env:LOCALAPPDATA\\ProjetoTelasMordenas</code>",
                            "Reinicie o computador se o problema persistir"
                        });
                }
                else if (navigationFailed)
                {
                    Console.WriteLine($"? ERRO: Navegao falhou com status: {errorStatus}");
                    await LoadErrorPageAsync(
                        "Erro ao Carregar Aplicao",
                        $"A navegao falhou com erro: <strong>{errorStatus}</strong>",
                        new[] {
                            "Verifique se o build está atualizado",
                            "Tente recompilar: <code>cd ui && npm run build</code>",
                            "Limpe o cache do WebView2",
                            $"Código do erro: {errorStatus}"
                        });
                }
                else
                {
                    // Navegao bem-sucedida - verificar se não est em about:blank
                    await Task.Delay(500); // Pequeno delay para JS inicializar
                    
                    try
                    {
                        var currentUri = await _webView.ExecuteScriptAsync("window.location.href");
                        Console.WriteLine($"?? URL atual: {currentUri}");
                        
                        if (currentUri.Contains("about:blank"))
                        {
                            Console.WriteLine("?? AVISO: Página est em about:blank aps navegao bem-sucedida");
                            await LoadErrorPageAsync(
                                "Página em Branco",
                                "A navegao completou mas a página permaneceu em branco.",
                                new[] {
                                    "O JavaScript pode ter falhado ao carregar",
                                    "Abra DevTools (F12) e verifique erros não console",
                                    "Tente rebuildar: <code>cd ui && npm run build</code>",
                                    "Verifique se h erros não build do React"
                                });
                        }
                        else
                        {
                            Console.WriteLine("? Aplicao carregada com sucesso!");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"?? Erro ao verificar URL: {ex.Message}");
                        // Não bloqueia - pode ser que o JS ainda não tenha inicializado
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"? ERRO CRTICO ao configurar navegao: {ex.Message}");
                Console.WriteLine($"   StackTrace: {ex.StackTrace}");
                
                await LoadErrorPageAsync(
                    "Erro de Configuração",
                    $"Falha crítica ao configurar o WebView2:<br><code>{ex.Message}</code>",
                    new[] {
                        "Reinstale o WebView2 Runtime",
                        "Execute: <code>winget install --force Microsoft.EdgeWebView2Runtime</code>",
                        "Verifique permisses de arquivo",
                        $"Tipo de erro: {ex.GetType().Name}"
                    });
            }
        }

        /// <summary>
        /// Handler para debug de requisies web
        /// </summary>
        private void OnWebResourceRequested(object? sender, CoreWebView2WebResourceRequestedEventArgs args)
        {
            var uri = args.Request.Uri;
            if (uri.Contains("app.local"))
            {
                Console.WriteLine($"[WebResource] {args.Request.Method} {uri}");
            }
        }

        /// <summary>
        /// Carrega uma página de erro visual quando algo falha
        /// </summary>
        private Task LoadErrorPageAsync(string title, string message, string[] suggestions)
        {
            if (_webView == null)
                return Task.CompletedTask;

            string suggestionsHtml = string.Join("", suggestions.Select((s, i) => 
                $"<div class='suggestion'><strong>{i + 1}.</strong> {s}</div>"));

            string html = $@"
<!DOCTYPE html>
<html lang='pt-BR'>
<head>
    <meta charset='utf-8'>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
    <title>Erro - MH ACESSO</title>
    <style>
        * {{
            margin: 0;
            padding: 0;
            box-sizing: border-box;
        }}
        body {{
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            min-height: 100vh;
            display: flex;
            align-items: center;
            justify-content: center;
            padding: 20px;
        }}
        .container {{
            background: rgba(255, 255, 255, 0.98);
            max-width: 700px;
            width: 100%;
            border-radius: 20px;
            box-shadow: 0 20px 60px rgba(0, 0, 0, 0.3);
            overflow: hidden;
            animation: slideUp 0.5s ease-out;
        }}
        @keyframes slideUp {{
            from {{
                opacity: 0;
                transform: translateY(30px);
            }}
            to {{
                opacity: 1;
                transform: translateY(0);
            }}
        }}
        .header {{
            background: linear-gradient(135deg, #f5c400 0%, #d97706 100%);
            padding: 40px 30px;
            text-align: center;
            color: white;
        }}
        .icon {{
            font-size: 64px;
            margin-bottom: 20px;
            animation: bounce 1s ease infinite;
        }}
        @keyframes bounce {{
            0%, 100% {{ transform: translateY(0); }}
            50% {{ transform: translateY(-10px); }}
        }}
        .header h1 {{
            font-size: 28px;
            font-weight: 700;
            margin-bottom: 10px;
        }}
        .content {{
            padding: 40px 30px;
            color: #1f2937;
        }}
        .message {{
            font-size: 16px;
            line-height: 1.6;
            margin-bottom: 30px;
            color: #4b5563;
        }}
        .suggestions {{
            background: #f9fafb;
            border-left: 4px solid #f5c400;
            padding: 20px;
            border-radius: 8px;
            margin-bottom: 30px;
        }}
        .suggestions h3 {{
            font-size: 18px;
            margin-bottom: 15px;
            color: #1f2937;
        }}
        .suggestion {{
            padding: 12px 0;
            border-bottom: 1px solid #e5e7eb;
            line-height: 1.5;
            color: #374151;
        }}
        .suggestion:last-child {{
            border-bottom: none;
        }}
        .suggestion strong {{
            color: #f5c400;
            margin-right: 8px;
        }}
        code {{
            background: #1f2937;
            color: #f5c400;
            padding: 3px 8px;
            border-radius: 4px;
            font-family: 'Courier New', monospace;
            font-size: 14px;
        }}
        .actions {{
            display: flex;
            margin-top: 30px;
        }}
        .btn {{
            flex: 1;
            padding: 14px 24px;
            border: none;
            border-radius: 10px;
            font-size: 15px;
            font-weight: 600;
            cursor: pointer;
            transition: all 0.3s ease;
            text-align: center;
        }}
        .btn-secondary {{
            background: white;
            color: #1f2937;
            border: 2px solid #e5e7eb;
        }}
        .btn-secondary:hover {{
            border-color: #f5c400;
            color: #f5c400;
        }}
        .footer {{
            text-align: center;
            padding: 20px;
            background: #f9fafb;
            color: #6b7280;
            font-size: 13px;
        }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <div class='icon'>??</div>
            <h1>{title}</h1>
        </div>
        
        <div class='content'>
            <div class='message'>
                {message}
            </div>
            
            <div class='suggestions'>
                <h3>?? Possveis Solues:</h3>
                {suggestionsHtml}
            </div>

            <div class='actions'>
                <button class='btn btn-secondary' onclick='reloadApp()'>
                    ?? Recarregar Página
                </button>
            </div>
        </div>
        
        <div class='footer'>
            MH ACESSO v1.0.0 | Desenvolvido com ??
        </div>
    </div>

    <script>
        function reloadApp() {{
            console.log('?? Recarregando aplicao...');
            // Tentar navegar para o app
            window.location.href = 'https://app.local/index.html';
            
            // Se não funcionar em 2 segundos, recarregar a página
            setTimeout(function() {{
                if (window.location.href.includes('about:blank') || 
                    window.location.href.includes('data:text/html')) {{
                    window.location.reload();
                }}
            }}, 2000);
        }}
        
        function showDevTools() {{
            alert('Pressione F12 para abrir o DevTools e inspecionar erros não console.\\n\\nDica: Procure por erros em vermelho na aba Console.');
        }}
        
        // Log não console para debug
        console.error('=== ERRO DE CARREGAMENTO ===');
        console.error('Ttulo:', '{title}');
        console.error('Mensagem:', '{message.Replace("'", "\\'")}');
        console.error('Timestamp:', new Date().toISOString());
        console.error('URL atual:', window.location.href);
        
        // Tentar detectar WebView2
        if (window.chrome && window.chrome.webview) {{
            console.log('? WebView2 detectado');
        }} else {{
            console.warn('? WebView2 não detectado - rodando em navegador?');
        }}
    </script>
</body>
</html>";

            Console.WriteLine($"?? Carregando página de erro: {title}");
            _webView.NavigateToString(html);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Carrega uma página HTML de fallback quando o build não  encontrado
        /// </summary>
        private Task LoadFallbackPageAsync()
        {
            return LoadErrorPageAsync(
                "Build do Frontend Não Encontrado",
                "O build de produo do React não foi encontrado na pasta esperada.",
                new[] {
                    "Navegue at a pasta do projeto",
                    "Execute: <code>cd ui</code>",
                    "Execute: <code>npm run build</code>",
                    "Rebuilde o .NET: <code>dotnet build</code>",
                    "Reinicie a aplicao"
                });
        }

        // ============================================
        // WINDOW MANAGEMENT
        // ============================================
        
        /// <summary>
        /// Controla a visibilidade do controller sem destruí-lo.
        /// Deve ser chamado ao esconder/restaurar a janela pai para evitar
        /// que o WebView2 crie uma janela flutuante separada.
        /// </summary>
        /// <summary>
        /// Atualiza o handle pai caso o HWND tenha sido recriado (safety net).
        /// Necessário se WinForms chamar RecreateHandle() por qualquer motivo.
        /// </summary>
        public void UpdateParentHwnd(IntPtr newHwnd)
        {
            if (_parentHwnd == newHwnd) return;
            Console.WriteLine($"[WebViewHost] UpdateParentHwnd: 0x{_parentHwnd:X} → 0x{newHwnd:X}");
            _parentHwnd = newHwnd;
        }

        public void SetVisible(bool visible)
        {
            if (_isDisposed || _controller == null) return;
            if (!visible)
            {
                // Cancela loops de sincronização de título para não manter tasks
                // ativas enquanto o form está oculto.
                _titleSyncCancellation?.Cancel();
            }
            try
            {
                _controller.IsVisible = visible;
                if (visible) ResizeWebView();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WebViewHost] SetVisible({visible}) ignorado — controller inválido: {ex.Message}");
            }
        }

        /// <summary>
        /// Redimensiona o WebView2 para ocupar toda a área cliente da janela
        /// </summary>
        public void ResizeWebView()
        {
            if (_isDisposed || _controller == null || _parentHwnd == IntPtr.Zero)
                return;
            try
            {
                // Ignorar resize enquanto o form estiver minimizado (rect retorna 0×0),
                // evitando colapsar o WebView2 durante a transição para a bandeja.
                if (GetClientRect(_parentHwnd, out RECT rect) && rect.Width > 0 && rect.Height > 0)
                    _controller.Bounds = new System.Drawing.Rectangle(0, 0, rect.Width, rect.Height);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WebViewHost] ResizeWebView ignorado — controller inválido: {ex.Message}");
            }
        }

        private void SetParentWindowTitle()
        {
            var targetHwnd = Process.GetProcessById(Environment.ProcessId).MainWindowHandle;
            if (targetHwnd == IntPtr.Zero)
            {
                targetHwnd = ResolveVisibleWindowHandle();
            }

            if (targetHwnd != IntPtr.Zero)
            {
                SetWindowText(targetHwnd, AppWindowTitle);
            }
        }

        private IntPtr ResolveVisibleWindowHandle()
        {
            IntPtr resolvedHandle = IntPtr.Zero;
            var currentProcessId = (uint)Environment.ProcessId;

            EnumWindows((candidateHandle, _) =>
            {
                GetWindowThreadProcessId(candidateHandle, out uint windowProcessId);
                if (windowProcessId == currentProcessId && IsWindowVisible(candidateHandle))
                {
                    resolvedHandle = candidateHandle;
                    return false;
                }

                return true;
            }, IntPtr.Zero);

            return resolvedHandle != IntPtr.Zero ? resolvedHandle : _parentHwnd;
        }

        /// <summary>
        /// Reaplica o título em pequena janela de tempo para neutralizar sobrescritas
        /// tardias do WebView2/host em cenários de Debug.
        /// </summary>
        private async Task EnsureWindowTitleAsync()
        {
            _titleSyncCancellation?.Cancel();
            _titleSyncCancellation?.Dispose();
            _titleSyncCancellation = new CancellationTokenSource();
            var token = _titleSyncCancellation.Token;

            try
            {
                for (var i = 0; i < 60; i++)
                {
                    SetParentWindowTitle();
                    await Task.Delay(250, token);
                }
            }
            catch (TaskCanceledException)
            {
                // Ignorado: uma navegação mais nova assumiu a sincronização do título.
            }
        }

        /// <summary>
        /// Navega para uma URL específica
        /// </summary>
        public void Navigate(string url)
        {
            if (_webView != null)
            {
                SetParentWindowTitle();
                _webView.Navigate(url);
            }
        }

        /// <summary>
        /// Fora um refresh/reload da página atual
        /// </summary>
        public void Reload()
        {
            if (_webView != null)
            {
                _ = EnsureWindowTitleAsync();
                _webView.Reload();
            }
        }

        /// <summary>
        /// Tenta recarregar a aplicao principal
        /// </summary>
        public async Task RetryLoadApplicationAsync()
        {
            if (_webView != null)
            {
                Console.WriteLine("?? Tentando recarregar aplicao...");
                await LoadProductionBuildAsync();
            }
        }

        /// <summary>
        /// Executa JavaScript não contexto do WebView2
        /// </summary>
        public async Task<string> ExecuteScriptAsync(string script)
        {
            if (_webView != null)
            {
                return await _webView.ExecuteScriptAsync(script);
            }
            return string.Empty;
        }

        // ============================================
        // CLEANUP
        // ============================================

        public async Task PrepareForApplicationExitAsync(ApplicationExitReason reason)
        {
            if (_ipcManager == null)
            {
                LoggerService.Info($"[WebViewHost] Nenhum IPCManager para preparar encerramento. Reason={reason}");
                return;
            }

            LoggerService.Info($"[WebViewHost] Preparando encerramento real. Reason={reason}");
            await _ipcManager.PrepareForApplicationExitAsync(reason);
        }
        
        /// <summary>
        /// Libera recursos do WebView2
        /// </summary>
        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;

            _titleSyncCancellation?.Cancel();
            _titleSyncCancellation?.Dispose();
            _titleSyncCancellation = null;

            _ipcManager?.Dispose();
            try { _controller?.Close(); } catch { }
            _controller = null;
            _webView = null;
            _environment = null;
        }
    }
}
