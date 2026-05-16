using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Tools.WindowsInstallerXml.Bootstrapper;

[assembly: BootstrapperApplication(typeof(AppComandasBootstrapperUI.ManagedBootstrapperApplication))]

namespace AppComandasBootstrapperUI
{
    public sealed class ManagedBootstrapperApplication : BootstrapperApplication
    {
        private InstallerForm _form;
        private int _exitCode;
        private string _requestFilePath;
        private bool _mainApplicationInstalled;
        private string _blockedInstallReason;

        protected override void Run()
        {
            DetectComplete += OnDetectComplete;
            DetectPackageComplete += OnDetectPackageComplete;
            DetectRelatedBundle += OnDetectRelatedBundle;
            DetectRelatedMsiPackage += OnDetectRelatedMsiPackage;
            PlanComplete += OnPlanComplete;
            ApplyComplete += OnApplyComplete;
            ExecutePackageBegin += OnExecutePackageBegin;
            ExecuteProgress += OnExecuteProgress;
            Progress += OnProgress;
            Error += OnError;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            _form = new InstallerForm(this, Command.Action);
            _form.SetBusyState(true, "Verificando requisitos e preparando o instalador...");

            Engine.Detect();
            Application.Run(_form);

            CleanupRequestFile();
            Engine.Quit(_exitCode);
        }

        internal void BeginInstall(DatabaseSetupOptions options)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(_blockedInstallReason))
                {
                    _form.ShowError(_blockedInstallReason);
                    return;
                }

                _requestFilePath = WriteRequestFile(options);

                Engine.StringVariables["DatabaseMode"] = options.Mode;
                Engine.StringVariables["DatabaseName"] = options.DatabaseName;
                Engine.StringVariables["DatabaseServer"] = options.Server ?? string.Empty;
                Engine.StringVariables["DatabasePort"] = options.Port ?? string.Empty;
                Engine.StringVariables["DatabaseUser"] = options.Username ?? string.Empty;
                Engine.StringVariables["DatabaseSetupRequestFile"] = _requestFilePath;
                Engine.NumericVariables["InstallLocalDB"] = string.Equals(options.Mode, "local", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
                Engine.NumericVariables["RunDatabaseSetup"] = 1;

                _form.SetBusyState(true, "Estamos preparando sua aplicação...");
                Engine.Plan(LaunchAction.Install);
            }
            catch (Exception ex)
            {
                _form.ShowError("Não foi possível iniciar a instalação.\r\n\r\n" + ex.Message);
            }
        }

        internal void BeginRepair()
        {
            try
            {
                // Reparo atualiza arquivos sem reconfigurar banco ou licença
                Engine.NumericVariables["RunDatabaseSetup"] = 0;
                Engine.NumericVariables["InstallLocalDB"] = 0;

                _form.SetBusyState(true, "Estamos atualizando a aplicação...");
                Engine.Plan(LaunchAction.Repair);
            }
            catch (Exception ex)
            {
                _form.ShowError("Não foi possível iniciar a atualização.\r\n\r\n" + ex.Message);
            }
        }

        internal void BeginUninstall()
        {
            try
            {
                Engine.NumericVariables["RunDatabaseSetup"] = 0;
                Engine.NumericVariables["InstallLocalDB"] = 0;

                _form.SetBusyState(true, "Estamos preparando a remoção da aplicação...");
                Engine.Plan(LaunchAction.Uninstall);
            }
            catch (Exception ex)
            {
                _form.ShowError("Não foi possível iniciar a desinstalação.\r\n\r\n" + ex.Message);
            }
        }

        private void OnDetectComplete(object sender, DetectCompleteEventArgs e)
        {
            if (e.Status < 0)
            {
                _exitCode = e.Status;
                _form.ShowError("Falha ao verificar o estado do instalador. Código: " + e.Status);
                return;
            }

            _form.InitializeForAction(Command.Action, _mainApplicationInstalled);
            ApplyLocalLicensePolicyNotice();
            _form.SetBusyState(false, string.IsNullOrWhiteSpace(_blockedInstallReason) ? "Tudo pronto para começar." : "Atualização bloqueada pela licença.");
        }

        private void OnDetectPackageComplete(object sender, DetectPackageCompleteEventArgs e)
        {
            // Exact version installed (same EXE re-run)
            if (string.Equals(e.PackageId, "MainApplication", StringComparison.OrdinalIgnoreCase)
                && e.State != PackageState.Absent)
            {
                _mainApplicationInstalled = true;
            }
        }

        private void OnDetectRelatedBundle(object sender, DetectRelatedBundleEventArgs e)
        {
            // Any previous version of this bundle is installed → app is present
            _mainApplicationInstalled = true;
        }

        private void OnDetectRelatedMsiPackage(object sender, DetectRelatedMsiPackageEventArgs e)
        {
            // Previous MSI version detected via UpgradeCode (e.g. 3.2.0 when running 3.2.1)
            if (string.Equals(e.PackageId, "MainApplication", StringComparison.OrdinalIgnoreCase))
            {
                _mainApplicationInstalled = true;
            }
        }

        private void OnPlanComplete(object sender, PlanCompleteEventArgs e)
        {
            if (e.Status < 0)
            {
                _exitCode = e.Status;
                _form.SetBusyState(false, "Não foi possível preparar a operação.");
                _form.ShowError("Falha ao preparar a operação. Código: " + e.Status);
                return;
            }

            var planMessage = Command.Action == LaunchAction.Uninstall
                ? "Remoção em andamento..."
                : Command.Action == LaunchAction.Repair
                    ? "Atualização em andamento..."
                    : "Instalação em andamento...";
            _form.SetBusyState(true, planMessage);
            Engine.Apply(_form.Handle);
        }

        private void OnApplyComplete(object sender, ApplyCompleteEventArgs e)
        {
            _exitCode = e.Status;
            var success = e.Status >= 0;
            var restartRequired = e.Restart == ApplyRestart.RestartRequired || e.Restart == ApplyRestart.RestartInitiated;

            if (success && Command.Action == LaunchAction.Uninstall)
            {
                DeleteUserDatabaseConfiguration();
            }

            var message = success
                ? Command.Action == LaunchAction.Uninstall
                    ? "Aplicação removida com sucesso."
                    : Command.Action == LaunchAction.Repair
                        ? "Aplicação atualizada com sucesso."
                        : "Instalação concluída com sucesso."
                : "A operação terminou com falha. Código: " + e.Status;

            _form.ShowCompletion(message, success, restartRequired);
        }

        private void OnExecutePackageBegin(object sender, ExecutePackageBeginEventArgs e)
        {
            _form.SetCurrentPackage(GetFriendlyPackageMessage(e.PackageId));
        }

        private void OnExecuteProgress(object sender, ExecuteProgressEventArgs e)
        {
            _form.SetCurrentPackage(GetFriendlyPackageMessage(e.PackageId));
            _form.SetProgress(e.OverallPercentage);
        }

        private void OnProgress(object sender, ProgressEventArgs e)
        {
            _form.SetProgress(e.OverallPercentage);
        }

        private void OnError(object sender, Microsoft.Tools.WindowsInstallerXml.Bootstrapper.ErrorEventArgs e)
        {
            _form.SetCurrentPackage("Encontramos um problema durante o processo. Estamos encerrando com segurança.");
        }

        private void ApplyLocalLicensePolicyNotice()
        {
            if (!_mainApplicationInstalled || Command.Action == LaunchAction.Uninstall)
            {
                return;
            }

            var snapshot = TryLoadLocalLicenseSnapshot();
            if (snapshot?.UpdatePolicy == null)
            {
                _form.SetInstallationPolicyNotice(
                    "Instalação existente detectada.",
                    "Não foi possível confirmar a política local de atualização. A instalação continuará no modo compatível.",
                    false);
                return;
            }

            var policy = snapshot.UpdatePolicy;
            if (!policy.Allowed)
            {
                _blockedInstallReason = "Esta licença não está autorizada a atualizar a aplicação nesta máquina. Entre em contato com o suporte para regularizar a licença antes de prosseguir.";
                _form.SetInstallationPolicyNotice(
                    "Atualização indisponível para esta licença.",
                    _blockedInstallReason,
                    true);
                return;
            }

            if (policy.UpdateRequired)
            {
                _form.SetInstallationPolicyNotice(
                    "Atualização obrigatória detectada.",
                    BuildUpdatePolicyMessage(policy, "Esta instalação está abaixo da versão mínima suportada e pode ser atualizada com esta licença."),
                    false);
                return;
            }

            _form.SetInstallationPolicyNotice(
                "Licença validada para atualização.",
                BuildUpdatePolicyMessage(policy, "A licença atual está apta a manter esta instalação dentro da política de versões."),
                false);
        }

        private static string BuildUpdatePolicyMessage(LocalLicenseUpdatePolicy policy, string prefix)
        {
            var details = new StringBuilder(prefix);

            if (!string.IsNullOrWhiteSpace(policy.CurrentVersion))
            {
                details.Append(" Versão atual: ").Append(policy.CurrentVersion).Append('.');
            }

            if (!string.IsNullOrWhiteSpace(policy.LatestVersion))
            {
                details.Append(" Última liberada: ").Append(policy.LatestVersion).Append('.');
            }

            if (!string.IsNullOrWhiteSpace(policy.MinimumSupportedVersion))
            {
                details.Append(" Mínima suportada: ").Append(policy.MinimumSupportedVersion).Append('.');
            }

            return details.ToString();
        }

        private string GetFriendlyPackageMessage(string packageId)
        {
            var uninstalling = Command.Action == LaunchAction.Uninstall;

            if (uninstalling)
            {
                return packageId switch
                {
                    "MainApplication" => "Removendo arquivos da aplicação...",
                    "DatabaseSetupConfigurator" => "Limpando configurações temporárias...",
                    _ => "Remoção em andamento..."
                };
            }

            return packageId switch
            {
                "DotNetRuntime8" => "Preparando componentes necessários...",
                "WebView2Runtime" => "Preparando a interface da aplicação...",
                "SqlLocalDB" => "Preparando o banco de dados local...",
                "MainApplication" => "Copiando arquivos da aplicação...",
                "DatabaseSetupConfigurator" => "Finalizando configuração, quase pronto!",
                _ => "Instalação em andamento..."
            };
        }

        private void DeleteUserDatabaseConfiguration()
        {
            try
            {
                var configPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "MHControladoras",
                    "appsettings.json");

                if (File.Exists(configPath))
                {
                    File.Delete(configPath);
                }
            }
            catch
            {
            }
        }

        private string WriteRequestFile(DatabaseSetupOptions options)
        {
            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MHControladoras",
                "InstallerState");

            Directory.CreateDirectory(directory);

            var path = Path.Combine(directory, "database-setup.request");
            File.WriteAllLines(path, new[]
            {
                "Mode=" + Encode(options.Mode),
                "DatabaseName=" + Encode(options.DatabaseName),
                "Server=" + Encode(options.Server ?? string.Empty),
                "Port=" + Encode(options.Port ?? string.Empty),
                "Username=" + Encode(options.Username ?? string.Empty),
                "Password=" + Encode(options.Password ?? string.Empty),
                "ForceReconfigure=" + Encode(options.ForceReconfigure ? "true" : "false")
            }, Encoding.UTF8);

            return path;
        }

        private void CleanupRequestFile()
        {
            if (string.IsNullOrWhiteSpace(_requestFilePath))
            {
                return;
            }

            try
            {
                if (File.Exists(_requestFilePath))
                {
                    File.Delete(_requestFilePath);
                }
            }
            catch
            {
            }
        }

        private static LocalLicenseSnapshot TryLoadLocalLicenseSnapshot()
        {
            try
            {
                var path = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "MHControladoras",
                    "license.json");

                if (!File.Exists(path))
                {
                    return null;
                }

                var rawJson = File.ReadAllText(path);
                var serializer = new JavaScriptSerializer();
                var envelope = serializer.Deserialize<ProtectedLicenseEnvelope>(rawJson);
                if (envelope?.Protected != true || string.IsNullOrWhiteSpace(envelope.Data))
                {
                    return null;
                }

                var protectedBytes = Convert.FromBase64String(envelope.Data);
                var plainBytes = ProtectedData.Unprotect(
                    protectedBytes,
                    Encoding.UTF8.GetBytes("MHControladoras.License.v1"),
                    DataProtectionScope.CurrentUser);

                var plainJson = Encoding.UTF8.GetString(plainBytes);
                return serializer.Deserialize<LocalLicenseSnapshot>(plainJson);
            }
            catch
            {
                return null;
            }
        }

        private static string Encode(string value)
        {
            var bytes = Encoding.UTF8.GetBytes(value ?? string.Empty);
            return Convert.ToBase64String(bytes);
        }
    }

    internal sealed class ProtectedLicenseEnvelope
    {
        public bool Protected { get; set; }

        public int Version { get; set; }

        public string Data { get; set; }
    }

    internal sealed class LocalLicenseSnapshot
    {
        public LocalLicenseUpdatePolicy UpdatePolicy { get; set; }
    }

    internal sealed class LocalLicenseUpdatePolicy
    {
        public bool Allowed { get; set; }

        public string CurrentVersion { get; set; }

        public string LatestVersion { get; set; }

        public string MinimumSupportedVersion { get; set; }

        public bool UpdateAvailable { get; set; }

        public bool UpdateRequired { get; set; }
    }

    public sealed class DatabaseSetupOptions
    {
        public string Mode { get; set; } = "local";
        public string DatabaseName { get; set; } = "MHControladorasDB";
        public string Server { get; set; }
        public string Port { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public bool ForceReconfigure { get; set; }
    }
}
