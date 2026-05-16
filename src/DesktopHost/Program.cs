using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using comandasXml.Services;
using Velopack;

namespace comandasXml;

[StructLayout(LayoutKind.Sequential)]
public struct COLORREF
{
    public uint Value;

    public COLORREF(byte r, byte g, byte b)
    {
        Value = ((uint)r) | (((uint)g) << 8) | (((uint)b) << 16);
    }
}

internal static class Program
{
    private const uint WM_APP = 0x8000;
    private const uint WM_PROCESS_IPC_RESPONSE = WM_APP + 100;

    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_CAPTION_COLOR = 35;
    private const int DWMWA_TEXT_COLOR = 36;

    private static readonly string AppTitle = "MH Acesso - Sistema de Comandas";
    private static WebViewHost?       _webViewHost;
    private static NotifyIcon?        _trayIcon;
    private static ContextMenuStrip?  _trayMenu;
    private static bool               _isRealClose  = false;
    private static bool               _trayTipShown = false;
    private static bool               _shutdownInProgress = false;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref COLORREF attrValue, int attrSize);

    [DllImport("user32.dll")]
    private static extern IntPtr FindWindow(string? lpClassName, string lpWindowName);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    private const int SW_RESTORE       = 9;
    private const int GWL_EXSTYLE      = -20;
    private const int WS_EX_APPWINDOW  = 0x00040000;
    private const int WS_EX_TOOLWINDOW = 0x00000080;

    private sealed class MainForm : Form
    {
        public WebViewHost? Host { get; set; }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_PROCESS_IPC_RESPONSE)
            {
                Host?.IPCManager?.ProcessPendingResponses();
                return;
            }

            base.WndProc(ref m);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            // Sincroniza IsVisible do WebView2 com o estado da janela conforme
            // recomendação da documentação do WebView2: IsVisible=false quando
            // minimizado evita renderização desnecessária; IsVisible=true ao
            // restaurar garante que o conteúdo seja exibido corretamente.
            if (WindowState == FormWindowState.Minimized)
                Host?.SetVisible(false);
            else
                Host?.SetVisible(true); // SetVisible(true) já chama ResizeWebView internamente
        }
    }

    [STAThread]
    private static void Main(string[] args)
    {
        VelopackApp.Build()
            .SetAutoApplyOnStartup(false)
            .OnAfterInstallFastCallback(_ => RestoreLicenseBackupIfNeeded())
            .OnBeforeUninstallFastCallback(_ => CleanupOnUninstall())
            .Run();

        // Garante que apenas uma instância da aplicação seja aberta
        using var mutex = new Mutex(true, "Global\\MHAcesso_Comandas_SingleInstance", out bool isNewInstance);
        if (!isNewInstance)
        {
            var existingWindow = FindWindow(null, "MH Acesso - Sistema de Comandas");
            if (existingWindow != IntPtr.Zero)
            {
                ShowWindow(existingWindow, SW_RESTORE);
                SetForegroundWindow(existingWindow);
            }
            return;
        }

        LoggerService.Initialize();
        BackupLicenseFiles();

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            var ex = e.ExceptionObject as Exception ?? new Exception("Unknown exception");
            LoggerService.LogUnhandledException(ex, "AppDomain.UnhandledException");
        };

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            LoggerService.LogUnhandledException(e.Exception, "TaskScheduler.UnobservedTaskException");
            e.SetObserved();
        };

        try
        {
            LoggerService.Info("===========================================");
            LoggerService.Info("MH ACESSO - SISTEMA DE COMANDAS - INICIANDO");
            LoggerService.Info("===========================================");

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            var form = new MainForm
            {
                Text = AppTitle,
                StartPosition = FormStartPosition.CenterScreen,
                WindowState = FormWindowState.Maximized,
                BackColor = Color.White,
                MinimumSize = new Size(1024, 720)
            };

            var icon = LoadApplicationIcon();
            if (icon != null)
            {
                form.Icon = icon;
            }

            SetupTrayIcon(form, icon);

            form.HandleCreated += (_, _) =>
            {
                Console.WriteLine($"[Tray] HandleCreated — novo Handle: 0x{form.Handle:X}");
                comandasXml.IPC.IPCManager.SetMainWindowHandle(form.Handle);
                ApplyWindowTheme(form.Handle);
                // Ressincroniza _parentHwnd no WebViewHost caso o HWND tenha sido recriado.
                _webViewHost?.UpdateParentHwnd(form.Handle);
            };

            form.Shown += async (_, _) =>
            {
                if (_webViewHost != null)
                {
                    return;
                }

                try
                {
                    await EnsureWebView2BeforeReactAsync(form);

                    _webViewHost = new WebViewHost();
                    form.Host = _webViewHost;

                    await _webViewHost.InitializeAsync(form.Handle);

                    form.Text = AppTitle;
                    ApplyWindowTheme(form.Handle);
                    form.BeginInvoke(() => form.Text = AppTitle);
                }
                catch (Exception ex)
                {
                    LoggerService.Error(ex, "Falha na inicialização do WebView2");
                    MessageBox.Show(
                        $"Não foi possível iniciar a aplicação.\n\n{ex.Message}",
                        AppTitle,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    _isRealClose = true;
                    form.Close();
                }
            };

            form.FormClosing += (_, e) =>
            {
                if (!_isRealClose)
                {
                    e.Cancel = true;
                    // Usar SetWindowLong direto para ocultar da taskbar SEM recriar o HWND.
                    // form.ShowInTaskbar chama RecreateHandle() internamente, destruindo o
                    // HWND ao qual o CoreWebView2Controller está vinculado — isso causa a
                    // tela branca na restauração.
                    Console.WriteLine($"[Tray] Minimizando para bandeja — Handle: 0x{form.Handle:X}");
                    SetTaskbarVisibility(form.Handle, visible: false);
                    form.WindowState = FormWindowState.Minimized;
                    Console.WriteLine($"[Tray] Minimizado. WebView2 IsInitialized={_webViewHost?.IsInitialized}");
                    if (!_trayTipShown)
                    {
                        _trayTipShown = true;
                        _trayIcon?.ShowBalloonTip(
                            3000,
                            AppTitle,
                            "A aplicação continuará em execução na bandeja do sistema.",
                            ToolTipIcon.Info);
                    }
                }
            };

            form.FormClosed += (_, _) =>
            {
                _trayMenu?.Dispose();
                _trayMenu = null;
                _trayIcon?.Dispose();
                _trayIcon = null;
                _webViewHost?.Dispose();
                _webViewHost = null;
            };

            Application.Run(form);
        }
        catch (Exception ex)
        {
            LoggerService.Error(ex, "Erro fatal na aplicação");
            throw;
        }
        finally
        {
            LoggerService.Info("Aplicação encerrada");
            LoggerService.Shutdown();
        }
    }

    private static async Task EnsureWebView2BeforeReactAsync(Form owner)
    {
        var dependencyService = new DependencyService();

        LoggerService.Info("[Dependencies] Pre-check nativo do WebView2 iniciado.");
        if (dependencyService.IsWebView2Installed())
        {
            LoggerService.Info("[Dependencies] WebView2 ja instalado. UI React sera carregada sem fallback nativo.");
            return;
        }

        while (true)
        {
            using var bootstrapForm = new DependencyBootstrapForm();

            try
            {
                owner.Enabled = false;
                bootstrapForm.Show(owner);
                bootstrapForm.UpdateProgress("Instalando componente necessario para abrir o sistema...", 25);

                await dependencyService.EnsureWebView2Async();

                bootstrapForm.UpdateProgress("Componente instalado. Abrindo sistema...", 100);
                await Task.Delay(250);
                owner.Enabled = true;
                bootstrapForm.Close();
                return;
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, "[Dependencies] Falha ao preparar ambiente.");
                owner.Enabled = true;
                bootstrapForm.Close();

                var result = MessageBox.Show(
                    "Nao foi possivel instalar o componente necessario para abrir o sistema.\n\n" +
                    $"{ex.Message}\n\n" +
                    "Clique em Tentar novamente para repetir a verificacao ou Cancelar para fechar.",
                    AppTitle,
                    MessageBoxButtons.RetryCancel,
                    MessageBoxIcon.Error);

                if (result != DialogResult.Retry)
                {
                    throw;
                }
            }
        }
    }

    private static void SetupTrayIcon(Form form, Icon? icon)
    {
        _trayIcon = new NotifyIcon
        {
            Icon    = icon ?? SystemIcons.Application,
            Text    = AppTitle,
            Visible = true,
        };

        _trayMenu = new ContextMenuStrip();
        _trayMenu.Items.Add("Abrir", null, (_, _) => RestoreWindow(form));
        _trayMenu.Items.Add(new ToolStripSeparator());
        _trayMenu.Items.Add("Encerrar", null, async (_, _) =>
        {
            await RequestRealShutdownAsync(form, ApplicationExitReason.UserExit);
        });

        _trayIcon.ContextMenuStrip = _trayMenu;
        _trayIcon.MouseDoubleClick += (_, _) => RestoreWindow(form);
    }

    private static async Task RequestRealShutdownAsync(Form form, ApplicationExitReason reason)
    {
        if (_shutdownInProgress)
        {
            LoggerService.Info($"[Shutdown] Encerramento real ja em andamento. Reason={reason}");
            return;
        }

        _shutdownInProgress = true;
        SetTrayMenuEnabled(false);

        try
        {
            LoggerService.Info($"[Shutdown] Encerramento real solicitado. Reason={reason}");

            await ApplicationShutdownService.PrepareForApplicationExitAsync(
                reason,
                () => _webViewHost?.PrepareForApplicationExitAsync(reason) ?? Task.CompletedTask);

            _isRealClose = true;

            if (!form.IsDisposed)
            {
                form.Close();
            }
        }
        catch (Exception ex)
        {
            LoggerService.Error(ex, $"[Shutdown] Erro no encerramento real. Reason={reason}");
            _isRealClose = true;
            if (!form.IsDisposed)
            {
                form.Close();
            }
        }
    }

    private static void SetTrayMenuEnabled(bool enabled)
    {
        if (_trayMenu == null) return;

        foreach (ToolStripItem item in _trayMenu.Items)
        {
            item.Enabled = enabled;
        }
    }

    private static void RestoreWindow(Form form)
    {
        if (_shutdownInProgress)
        {
            LoggerService.Info("[Tray] Restauracao ignorada: encerramento real em andamento.");
            return;
        }

        Console.WriteLine($"[Tray] Restaurando janela — Handle: 0x{form.Handle:X}");
        // Restaurar primeiro, depois recolocar na taskbar.
        // A ordem importa: window deve estar visível antes de SetWindowLong
        // para que o shell atualize o botão da taskbar corretamente.
        form.WindowState = FormWindowState.Maximized;
        SetTaskbarVisibility(form.Handle, visible: true);
        form.BringToFront();
        form.Activate();
        // Forçar resize via BeginInvoke garante que o WebView2 recebe as
        // dimensões corretas DEPOIS que o message loop processou o WM_SIZE.
        form.BeginInvoke(() =>
        {
            Console.WriteLine($"[Tray] BeginInvoke resize — IsInitialized={_webViewHost?.IsInitialized}");
            _webViewHost?.ResizeWebView();
        });
    }

    // Altera visibilidade na taskbar via Win32 sem recriar o HWND.
    // WS_EX_TOOLWINDOW esconde da taskbar; WS_EX_APPWINDOW mostra.
    private static void SetTaskbarVisibility(IntPtr hWnd, bool visible)
    {
        int style = GetWindowLong(hWnd, GWL_EXSTYLE);
        style = visible
            ? (style & ~WS_EX_TOOLWINDOW) | WS_EX_APPWINDOW
            : (style | WS_EX_TOOLWINDOW) & ~WS_EX_APPWINDOW;
        SetWindowLong(hWnd, GWL_EXSTYLE, style);
        Console.WriteLine($"[Tray] SetTaskbarVisibility({visible}) — ExStyle: 0x{style:X}");
    }

    private static void ApplyWindowTheme(IntPtr hWnd)
    {
        try
        {
            var captionColor = new COLORREF(30, 41, 59); // #1E293B
            DwmSetWindowAttribute(hWnd, DWMWA_CAPTION_COLOR, ref captionColor, Marshal.SizeOf<COLORREF>());

            var textColor = new COLORREF(255, 255, 255);
            DwmSetWindowAttribute(hWnd, DWMWA_TEXT_COLOR, ref textColor, Marshal.SizeOf<COLORREF>());

            int darkMode = 1;
            DwmSetWindowAttribute(hWnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Não foi possível aplicar o tema da janela: {ex.Message}");
        }
    }

    // Diretório seguro para backup — %AppData%\MHAcesso\backup\
    // O Velopack gerencia %LocalAppData%\MHAcesso\ e pode apagá-la durante
    // repair/reinstall. %AppData% (roaming) nunca é tocado pelo Velopack.
    private static readonly string LicenseBackupDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MHAcesso", "backup");

    private static readonly string[] LicenseFileNames = ["license.json", "license.dpapi", "machine.id"];

    private static void BackupLicenseFiles()
    {
        var appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MHAcesso");
        try
        {
            Directory.CreateDirectory(LicenseBackupDir);
            foreach (var file in LicenseFileNames)
            {
                var source = Path.Combine(appDataDir, file);
                if (File.Exists(source))
                    File.Copy(source, Path.Combine(LicenseBackupDir, file), overwrite: true);
            }
        }
        catch { }
    }

    private static void RestoreLicenseBackupIfNeeded()
    {
        if (!Directory.Exists(LicenseBackupDir))
            return;

        var appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MHAcesso");
        try
        {
            Directory.CreateDirectory(appDataDir);
            foreach (var file in LicenseFileNames)
            {
                var backup = Path.Combine(LicenseBackupDir, file);
                var target = Path.Combine(appDataDir, file);
                if (File.Exists(backup) && !File.Exists(target))
                    File.Copy(backup, target);
            }
        }
        catch { }
    }

    private static void CleanupOnUninstall()
    {
        // Arquivos preservados intencionalmente: license.json, license.dpapi, machine.id
        // Esses arquivos permitem reativação sem redigitar a licença após reinstalação.
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        var mhAcessoDir = Path.Combine(localAppData, "MHAcesso");

        // Subdiretórios e arquivos que podem ser removidos com segurança
        var itemsToDelete = new[]
        {
            Path.Combine(mhAcessoDir, "logs"),
            Path.Combine(mhAcessoDir, "Logs"),
            Path.Combine(mhAcessoDir, "Installers"),
            Path.Combine(mhAcessoDir, "WebView2Data"),
            Path.Combine(mhAcessoDir, "appsettings.json"),
            Path.Combine(mhAcessoDir, "access-control-configs.json"),
            // Legacy: diretório antigo ComandasXml (versões anteriores a 3.5.4)
            Path.Combine(localAppData, "ComandasXml"),
            // Legacy: logs do LoggingService em %AppData%
            Path.Combine(appData, "MHAcesso", "Logs"),
        };

        foreach (var item in itemsToDelete)
        {
            try
            {
                if (Directory.Exists(item))
                    Directory.Delete(item, recursive: true);
                else if (File.Exists(item))
                    File.Delete(item);
            }
            catch { }
        }

        // Remove %AppData%\MHAcesso se ficou vazio
        try
        {
            var appDataMhAcesso = Path.Combine(appData, "MHAcesso");
            if (Directory.Exists(appDataMhAcesso) && !Directory.EnumerateFileSystemEntries(appDataMhAcesso).Any())
                Directory.Delete(appDataMhAcesso);
        }
        catch { }

        // Remove %LocalAppData%\MHAcesso se ficou vazio (license e machine.id foram mantidos → NÃO remove)
        try
        {
            if (Directory.Exists(mhAcessoDir) && !Directory.EnumerateFileSystemEntries(mhAcessoDir).Any())
                Directory.Delete(mhAcessoDir);
        }
        catch { }
    }

    private static Icon? LoadApplicationIcon()
    {
        try
        {
            var exeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (exeIcon != null)
            {
                return exeIcon;
            }
        }
        catch
        {
            // fallback abaixo
        }

        var baseDir = AppContext.BaseDirectory;
        var candidates = new[]
        {
            Path.Combine(baseDir, "wwwroot", "icon-comanda.ico"),
            Path.Combine(baseDir, "ui", "dist", "icon-comanda.ico"),
            Path.Combine(baseDir, "icon-comanda.ico"),
            Path.Combine(AppContext.BaseDirectory, "deploy", "AppComandasInstaller", "SourceFiles", "Icons", "app-icon.ico")
        };

        foreach (var candidate in candidates)
        {
            if (!File.Exists(candidate))
            {
                continue;
            }

            try
            {
                return new Icon(candidate);
            }
            catch
            {
                // tenta o próximo
            }
        }

        return null;
    }
}
