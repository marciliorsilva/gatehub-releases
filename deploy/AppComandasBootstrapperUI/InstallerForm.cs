using System;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Microsoft.Tools.WindowsInstallerXml.Bootstrapper;

namespace AppComandasBootstrapperUI
{
    internal sealed class InstallerForm : Form
    {
        private static readonly Color BackgroundColor = Color.FromArgb(250, 250, 250);
        private static readonly Color CardColor = Color.White;
        private static readonly Color NeutralButtonColor = Color.FromArgb(234, 234, 234);
        private static readonly Color PrimaryColor = Color.FromArgb(242, 183, 5);
        private static readonly Color HeaderColor = Color.FromArgb(51, 51, 51);
        private static readonly Color BorderColor = Color.FromArgb(207, 207, 207);
        private static readonly Color TextColor = Color.FromArgb(51, 51, 51);
        private static readonly Color MutedTextColor = Color.FromArgb(102, 102, 102);
        private static readonly Color SoftInfoColor = Color.FromArgb(255, 248, 225);

        private readonly ManagedBootstrapperApplication _bootstrapper;
        private readonly LaunchAction _initialAction;
        private RadioButton _localRadioButton;
        private RadioButton _networkRadioButton;
        private TextBox _databaseNameTextBox;
        private TextBox _serverTextBox;
        private TextBox _portTextBox;
        private TextBox _userTextBox;
        private TextBox _passwordTextBox;
        private CheckBox _forceReconfigureCheckBox;
        private ProgressBar _progressBar;
        private Label _statusLabel;
        private Label _packageLabel;
        private Label _policyNoticeLabel;
        private Button _primaryButton;
        private Button _cancelButton;
        private Panel _configurationScrollPanel;
        private TableLayoutPanel _configurationContentLayout;
        private TableLayoutPanel _networkFieldsPanel;
        private Control _serverFieldPanel;
        private Control _portFieldPanel;
        private Control _userFieldPanel;
        private Control _passwordFieldPanel;
        private Label _localInfoLabel;
        private Button _testConnectionButton;
        private Label _testConnectionFeedbackLabel;
        private bool _updatingDatabaseMode;
        private bool _networkFieldsStacked;
        private bool _allowClose;
        private Panel _installContentPanel;
        private Panel _maintenancePanel;
        private RadioButton _repairRadioButton;
        private RadioButton _removeRadioButton;
        private bool _isMaintenanceMode;

        public InstallerForm(ManagedBootstrapperApplication bootstrapper, LaunchAction initialAction)
        {
            _bootstrapper = bootstrapper;
            _initialAction = initialAction;

            Text = "MH Acesso - Sistemas de comandas";
            Icon = LoadApplicationIcon();
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            MinimizeBox = true;
            BackColor = BackgroundColor;
            ClientSize = new Size(1000, 720);
            MinimumSize = new Size(940, 680);

            Controls.Add(BuildRootLayout());

            FormClosing += OnFormClosing;
            Resize += OnFormResize;
            UpdateModeState();

            if (initialAction == LaunchAction.Uninstall)
            {
                Text = "MH Acesso - Desinstalador";
            }
        }

        public void InitializeForAction(LaunchAction action, bool isInstalled = false)
        {
            InvokeIfRequired(delegate
            {
                if (action == LaunchAction.Install && isInstalled)
                {
                    _isMaintenanceMode = true;
                    _installContentPanel.Visible = false;
                    _maintenancePanel.Visible = true;
                    _primaryButton.Text = "Confirmar";
                    _primaryButton.Enabled = true;
                    return;
                }

                var uninstallMode = action == LaunchAction.Uninstall;
                _primaryButton.Text = uninstallMode ? "Remover" : "Continuar";
                _databaseNameTextBox.Enabled = !uninstallMode;
                _localRadioButton.Enabled = !uninstallMode;
                _networkRadioButton.Enabled = !uninstallMode;
                _forceReconfigureCheckBox.Enabled = !uninstallMode;
                _primaryButton.Enabled = true;
                UpdateModeState();
            });
        }

        public void SetBusyState(bool busy, string statusText)
        {
            InvokeIfRequired(delegate
            {
                _statusLabel.Text = statusText;
                if (!_allowClose)
                {
                    _primaryButton.Enabled = !busy;
                    _cancelButton.Enabled = !busy;
                }
            });
        }

        public void SetCurrentPackage(string message)
        {
            InvokeIfRequired(delegate
            {
                _packageLabel.Text = message;
            });
        }

        public void SetProgress(int value)
        {
            InvokeIfRequired(delegate
            {
                var bounded = Math.Max(0, Math.Min(100, value));
                _progressBar.Value = bounded;
            });
        }

        public void ShowCompletion(string message, bool success, bool restartRequired)
        {
            InvokeIfRequired(delegate
            {
                _allowClose = true;
                _primaryButton.Enabled = false;
                _cancelButton.Enabled = true;
                _cancelButton.Text = "Concluir";
                _statusLabel.Text = success ? "Processo concluído." : "Processo encerrado com falha.";
                _packageLabel.Text = restartRequired ? "Uma reinicialização pode ser necessária para concluir a operação." : message;

                MessageBox.Show(
                    this,
                    restartRequired ? message + "\r\n\r\nUma reinicialização pode ser necessária." : message,
                    success ? "Instalador" : "Falha na instalação",
                    MessageBoxButtons.OK,
                    success ? MessageBoxIcon.Information : MessageBoxIcon.Error);

                Close();
            });
        }

        public void ShowError(string message)
        {
            InvokeIfRequired(delegate
            {
                _statusLabel.Text = "Erro no instalador.";
                _packageLabel.Text = string.Empty;
                _primaryButton.Enabled = true;
                _cancelButton.Enabled = true;

                MessageBox.Show(this, message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            });
        }

        public void SetInstallationPolicyNotice(string title, string message, bool blocking)
        {
            InvokeIfRequired(delegate
            {
                if (_policyNoticeLabel == null)
                {
                    return;
                }

                _policyNoticeLabel.Text = string.IsNullOrWhiteSpace(message) ? string.Empty : $"{title} {message}".Trim();
                _policyNoticeLabel.Visible = !string.IsNullOrWhiteSpace(_policyNoticeLabel.Text);
                _policyNoticeLabel.ForeColor = blocking ? Color.FromArgb(180, 38, 38) : Color.FromArgb(116, 76, 5);
                _policyNoticeLabel.BackColor = blocking ? Color.FromArgb(255, 235, 238) : SoftInfoColor;
            });
        }

        private Control BuildRootLayout()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = BackgroundColor,
                ColumnCount = 1,
                RowCount = 3
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 12F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 134F));

            root.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = HeaderColor }, 0, 0);
            root.Controls.Add(BuildContentArea(), 0, 1);
            root.Controls.Add(BuildFooter(), 0, 2);

            return root;
        }

        private Control BuildContentArea()
        {
            var host = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = BackgroundColor
            };

            _installContentPanel = BuildInstallContentPanel();
            _maintenancePanel = BuildMaintenancePanelView();
            _maintenancePanel.Visible = false;

            host.Controls.Add(_installContentPanel);
            host.Controls.Add(_maintenancePanel);
            return host;
        }

        private Panel BuildInstallContentPanel()
        {
            var outer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = BackgroundColor,
                Padding = new Padding(28, 24, 28, 12)
            };

            var card = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = CardColor,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(38, 30, 38, 24)
            };
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            card.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));

            card.Controls.Add(CreateHeaderTitle(), 0, 0);
            card.Controls.Add(CreateHeaderDescription(), 0, 1);
            card.Controls.Add(BuildCardsLayout(), 0, 2);
            card.Controls.Add(BuildReconfigureRow(), 0, 3);

            outer.Controls.Add(card);
            return outer;
        }

        private Panel BuildMaintenancePanelView()
        {
            var outer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = BackgroundColor,
                Padding = new Padding(28, 24, 28, 12)
            };

            var card = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = CardColor,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(38, 30, 38, 24)
            };
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            card.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            card.Controls.Add(new Label
            {
                Text = "Manutenção da aplicação",
                Dock = DockStyle.Fill,
                AutoSize = false,
                Font = new Font("Segoe UI Semibold", 19F, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = TextColor,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);

            card.Controls.Add(new Label
            {
                Text = "A aplicação já está instalada. Selecione a operação desejada para continuar.",
                Dock = DockStyle.Fill,
                AutoSize = false,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = MutedTextColor,
                TextAlign = ContentAlignment.TopLeft
            }, 0, 1);

            card.Controls.Add(BuildMaintenanceOptionsLayout(), 0, 2);

            outer.Controls.Add(card);
            return outer;
        }

        private Control BuildMaintenanceOptionsLayout()
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = CardColor,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 16, 0, 0)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            _repairRadioButton = new RadioButton { Checked = true, AutoSize = true };
            _removeRadioButton = new RadioButton { AutoSize = true };

            var repairCard = CreateMaintenanceOptionCard(
                _repairRadioButton,
                "Reparar / Atualizar",
                "Atualiza os arquivos sem alterar o banco de dados ou a licença.");

            var removeCard = CreateMaintenanceOptionCard(
                _removeRadioButton,
                "Remover aplicação",
                "Remove completamente a aplicação. Os dados do banco não são apagados.");

            repairCard.Margin = new Padding(0, 0, 12, 0);
            removeCard.Margin = new Padding(12, 0, 0, 0);

            layout.Controls.Add(repairCard, 0, 0);
            layout.Controls.Add(removeCard, 1, 0);

            return layout;
        }

        private static Control CreateMaintenanceOptionCard(RadioButton radioButton, string title, string description)
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = CardColor,
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand,
                Padding = new Padding(20, 16, 20, 16)
            };

            var content = CreateRadioOption(radioButton, title, description);
            content.Dock = DockStyle.Fill;
            card.Controls.Add(content);
            return card;
        }

        private Control CreateHeaderTitle()
        {
            return new Label
            {
                Text = "Configuração do banco de dados",
                Dock = DockStyle.Fill,
                AutoSize = false,
                Font = new Font("Segoe UI Semibold", 19F, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = TextColor,
                TextAlign = ContentAlignment.MiddleLeft
            };
        }

        private Control CreateHeaderDescription()
        {
            return new Label
            {
                Text = "Configure como o sistema irá se conectar ao banco de dados. Essa etapa é necessária para o funcionamento da aplicação.",
                Dock = DockStyle.Fill,
                AutoSize = false,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = MutedTextColor,
                TextAlign = ContentAlignment.TopLeft
            };
        }

        private Control BuildCardsLayout()
        {
            var cards = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = CardColor,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 8, 0, 6)
            };
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));

            var typeCard = BuildDatabaseTypeCard();
            var configCard = BuildConfigurationCard();
            typeCard.Margin = new Padding(0, 0, 12, 0);
            configCard.Margin = new Padding(12, 0, 0, 0);

            cards.Controls.Add(typeCard, 0, 0);
            cards.Controls.Add(configCard, 1, 0);

            return cards;
        }

        private Control BuildDatabaseTypeCard()
        {
            var card = CreateSectionCard("Tipo de banco");

            var content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = CardColor,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(24, 20, 24, 20)
            };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 76F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 76F));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));

            _localRadioButton = new RadioButton { Checked = true, AutoSize = true };
            _networkRadioButton = new RadioButton { AutoSize = true };
            _localRadioButton.CheckedChanged += OnModeChanged;
            _networkRadioButton.CheckedChanged += OnModeChanged;

            content.Controls.Add(CreateRadioOption(_localRadioButton, "Banco local (recomendado)", "Ideal para uso neste computador"), 0, 0);
            content.Controls.Add(CreateRadioOption(_networkRadioButton, "Banco em rede", "Para conectar em um servidor SQL"), 0, 1);
            content.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = CardColor }, 0, 2);
            content.Controls.Add(new Label
            {
                Text = "Escolha a opção que representa onde o banco de dados será utilizado.",
                Dock = DockStyle.Fill,
                AutoSize = false,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = MutedTextColor,
                TextAlign = ContentAlignment.BottomLeft
            }, 0, 3);

            card.Controls.Add(content, 0, 1);
            return card;
        }

        private Control BuildConfigurationCard()
        {
            var card = CreateSectionCard("Configuração");

            _configurationContentLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                BackColor = CardColor,
                ColumnCount = 1,
                RowCount = 7,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(24, 20, 24, 20)
            };

            // As linhas do TableLayoutPanel são alteradas em UpdateModeState().
            // Isso colapsa os campos de rede no modo local sem deixar área vazia e sem sobrepor controles.
            // O layout fica dentro de um Panel com AutoScroll para que cards estreitos/baixos exibam os campos sem cortes.
            _configurationContentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
            _configurationContentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            _configurationContentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            _configurationContentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 132F));
            _configurationContentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            _configurationContentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
            _configurationContentLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 1F));

            var databaseField = BuildTextBoxField("Nome do banco", out _databaseNameTextBox, "MHControladorasDB", false);
            var databaseHint = new Label
            {
                Text = "Ex.: Nome interno do sistema",
                Dock = DockStyle.Fill,
                AutoSize = false,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = MutedTextColor,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _localInfoLabel = new Label
            {
                Text = "Nenhuma configuração adicional necessária.",
                Dock = DockStyle.Fill,
                AutoSize = false,
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = TextColor,
                BackColor = SoftInfoColor,
                Padding = new Padding(12, 0, 12, 0),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _policyNoticeLabel = new Label
            {
                Text = string.Empty,
                Dock = DockStyle.Fill,
                AutoSize = false,
                Visible = false,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = Color.FromArgb(116, 76, 5),
                BackColor = SoftInfoColor,
                Padding = new Padding(12, 0, 12, 0),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _networkFieldsPanel = BuildNetworkFieldsPanel();
            var testConnectionPanel = BuildTestConnectionPanel();

            _configurationContentLayout.Controls.Add(databaseField, 0, 0);
            _configurationContentLayout.Controls.Add(databaseHint, 0, 1);
            _configurationContentLayout.Controls.Add(_localInfoLabel, 0, 2);
            _configurationContentLayout.Controls.Add(_networkFieldsPanel, 0, 3);
            _configurationContentLayout.Controls.Add(testConnectionPanel, 0, 4);
            _configurationContentLayout.Controls.Add(_policyNoticeLabel, 0, 5);
            _configurationContentLayout.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = CardColor }, 0, 6);

            _configurationScrollPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = CardColor,
                AutoScroll = true
            };
            _configurationScrollPanel.Resize += OnConfigurationScrollPanelResize;
            _configurationScrollPanel.Controls.Add(_configurationContentLayout);

            card.Controls.Add(_configurationScrollPanel, 0, 1);
            return card;
        }

        private TableLayoutPanel BuildNetworkFieldsPanel()
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = CardColor,
                ColumnCount = 2,
                RowCount = 3,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0, 8, 0, 0),
                Margin = new Padding(0)
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 1F));

            _serverFieldPanel = BuildTextBoxField("Servidor", out _serverTextBox, string.Empty, false);
            _portFieldPanel = BuildTextBoxField("Porta", out _portTextBox, "1433", false);
            _userFieldPanel = BuildTextBoxField("Usuário", out _userTextBox, string.Empty, false);
            _passwordFieldPanel = BuildTextBoxField("Senha", out _passwordTextBox, string.Empty, true);

            _serverFieldPanel.Margin = new Padding(0, 0, 10, 12);
            _portFieldPanel.Margin = new Padding(10, 0, 0, 12);
            _userFieldPanel.Margin = new Padding(0, 0, 10, 0);
            _passwordFieldPanel.Margin = new Padding(10, 0, 0, 0);

            panel.Controls.Add(_serverFieldPanel, 0, 0);
            panel.Controls.Add(_portFieldPanel, 1, 0);
            panel.Controls.Add(_userFieldPanel, 0, 1);
            panel.Controls.Add(_passwordFieldPanel, 1, 1);

            return panel;
        }

        private Control BuildTestConnectionPanel()
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = CardColor,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 10, 0, 0)
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            _testConnectionButton = CreateButton("Testar conexão", primary: false);
            _testConnectionButton.Size = new Size(128, 32);
            _testConnectionButton.Margin = new Padding(0, 0, 12, 0);
            _testConnectionButton.Click += OnTestConnectionClick;

            _testConnectionFeedbackLabel = new Label
            {
                Text = string.Empty,
                Dock = DockStyle.Fill,
                AutoSize = false,
                Font = new Font("Segoe UI", 8.8F, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = MutedTextColor,
                TextAlign = ContentAlignment.MiddleLeft
            };

            panel.Controls.Add(_testConnectionButton, 0, 0);
            panel.Controls.Add(_testConnectionFeedbackLabel, 1, 0);

            return panel;
        }

        private Control BuildReconfigureRow()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = CardColor,
                Padding = new Padding(0, 18, 0, 0)
            };

            _forceReconfigureCheckBox = new CheckBox
            {
                Text = "Refazer configuração do banco (se já existir)",
                AutoSize = true,
                Dock = DockStyle.Left,
                BackColor = CardColor,
                ForeColor = TextColor,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point)
            };

            panel.Controls.Add(_forceReconfigureCheckBox);
            return panel;
        }

        private Control BuildFooter()
        {
            var footerOuter = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = BackgroundColor,
                Padding = new Padding(28, 6, 28, 36)
            };

            var footer = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = BackgroundColor,
                ColumnCount = 2,
                RowCount = 2
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 256F));
            footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));

            var statusLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = BackgroundColor,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0, 0, 18, 0)
            };
            statusLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            statusLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));

            _statusLabel = new Label
            {
                Text = "Tudo pronto para começar.",
                Dock = DockStyle.Fill,
                AutoSize = false,
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = TextColor,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _packageLabel = new Label
            {
                Text = string.Empty,
                Dock = DockStyle.Fill,
                AutoSize = false,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = MutedTextColor,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _progressBar = new ProgressBar
            {
                Dock = DockStyle.Fill,
                Style = ProgressBarStyle.Continuous,
                Margin = new Padding(0, 6, 18, 10)
            };

            statusLayout.Controls.Add(_statusLabel, 0, 0);
            statusLayout.Controls.Add(_packageLabel, 0, 1);

            var buttonsPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = BackgroundColor,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(0, 0, 0, 8)
            };

            _primaryButton = CreateButton("Continuar", primary: true);
            _primaryButton.Enabled = false;
            _primaryButton.Click += OnPrimaryButtonClick;

            _cancelButton = CreateButton("Cancelar", primary: false);
            _cancelButton.Click += OnCancelButtonClick;

            buttonsPanel.Controls.Add(_primaryButton);
            buttonsPanel.Controls.Add(_cancelButton);

            footer.Controls.Add(statusLayout, 0, 0);
            footer.SetColumnSpan(statusLayout, 2);
            footer.Controls.Add(_progressBar, 0, 1);
            footer.Controls.Add(buttonsPanel, 1, 1);
            footerOuter.Controls.Add(footer);

            return footerOuter;
        }

        private static TableLayoutPanel CreateSectionCard(string title)
        {
            var card = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = CardColor,
                BorderStyle = BorderStyle.FixedSingle,
                ColumnCount = 1,
                RowCount = 2
            };
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
            card.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = CardColor,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(24, 0, 24, 0)
            };
            header.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            header.RowStyles.Add(new RowStyle(SizeType.Absolute, 1F));
            header.Controls.Add(new Label
            {
                Text = title,
                Dock = DockStyle.Fill,
                AutoSize = false,
                Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = TextColor,
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, 0);
            header.Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = BorderColor }, 0, 1);

            card.Controls.Add(header, 0, 0);
            return card;
        }

        private static Control CreateRadioOption(RadioButton radioButton, string title, string description)
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = CardColor,
                ColumnCount = 2,
                RowCount = 2,
                Padding = new Padding(0, 4, 0, 4),
                Cursor = Cursors.Hand
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 28F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            radioButton.Dock = DockStyle.Fill;
            radioButton.Margin = new Padding(0, 3, 0, 0);
            radioButton.Text = string.Empty;

            var titleLabel = new Label
            {
                Text = title,
                Dock = DockStyle.Fill,
                AutoSize = false,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = TextColor,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand
            };

            var descriptionLabel = new Label
            {
                Text = description,
                Dock = DockStyle.Fill,
                AutoSize = false,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = MutedTextColor,
                TextAlign = ContentAlignment.TopLeft,
                Cursor = Cursors.Hand
            };

            EventHandler selectOption = delegate { radioButton.Checked = true; };
            layout.Click += selectOption;
            titleLabel.Click += selectOption;
            descriptionLabel.Click += selectOption;

            layout.Controls.Add(radioButton, 0, 0);
            layout.SetRowSpan(radioButton, 2);
            layout.Controls.Add(titleLabel, 1, 0);
            layout.Controls.Add(descriptionLabel, 1, 1);

            return layout;
        }

        private static Control BuildTextBoxField(string labelText, out TextBox textBox, string defaultValue, bool password)
        {
            var field = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = CardColor,
                ColumnCount = 1,
                RowCount = 2,
                AutoSize = false,
                Margin = new Padding(0)
            };
            field.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            field.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));

            var label = new Label
            {
                Text = labelText,
                Dock = DockStyle.Fill,
                AutoSize = false,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = TextColor,
                TextAlign = ContentAlignment.MiddleLeft
            };

            textBox = new TextBox
            {
                Dock = DockStyle.Fill,
                Text = defaultValue,
                UseSystemPasswordChar = password,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point),
                Margin = new Padding(0, 0, 0, 0)
            };

            field.Controls.Add(label, 0, 0);
            field.Controls.Add(textBox, 0, 1);

            return field;
        }

        private static Button CreateButton(string text, bool primary)
        {
            var button = new Button
            {
                Text = text,
                Size = new Size(112, 34),
                Margin = new Padding(8, 0, 0, 0),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold, GraphicsUnit.Point),
                BackColor = primary ? PrimaryColor : NeutralButtonColor,
                ForeColor = TextColor
            };

            button.FlatAppearance.BorderColor = primary ? PrimaryColor : BorderColor;
            button.FlatAppearance.BorderSize = 1;
            return button;
        }

        private void OnModeChanged(object sender, EventArgs e)
        {
            if (_updatingDatabaseMode)
            {
                return;
            }

            try
            {
                _updatingDatabaseMode = true;

                if (ReferenceEquals(sender, _localRadioButton) && _localRadioButton.Checked)
                {
                    _networkRadioButton.Checked = false;
                }
                else if (ReferenceEquals(sender, _networkRadioButton) && _networkRadioButton.Checked)
                {
                    _localRadioButton.Checked = false;
                }

                if (!_localRadioButton.Checked && !_networkRadioButton.Checked)
                {
                    _localRadioButton.Checked = true;
                }
            }
            finally
            {
                _updatingDatabaseMode = false;
            }

            UpdateModeState();
        }

        private void OnFormResize(object sender, EventArgs e)
        {
            ReflowNetworkFields();
            UpdateConfigurationScrollLayout();
        }

        private void OnConfigurationScrollPanelResize(object sender, EventArgs e)
        {
            ReflowNetworkFields();
            UpdateConfigurationScrollLayout();
        }

        private void OnPrimaryButtonClick(object sender, EventArgs e)
        {
            if (_isMaintenanceMode)
            {
                if (_removeRadioButton.Checked)
                    _bootstrapper.BeginUninstall();
                else
                    _bootstrapper.BeginRepair();
                return;
            }

            if (_initialAction == LaunchAction.Uninstall)
            {
                _bootstrapper.BeginUninstall();
                return;
            }

            if (_networkRadioButton.Checked &&
                (string.IsNullOrWhiteSpace(_serverTextBox.Text) ||
                 string.IsNullOrWhiteSpace(_userTextBox.Text) ||
                 string.IsNullOrWhiteSpace(_passwordTextBox.Text)))
            {
                ShowError("Preencha servidor, usuário e senha para o banco em rede.");
                return;
            }

            _bootstrapper.BeginInstall(new DatabaseSetupOptions
            {
                Mode = _localRadioButton.Checked ? "local" : "network",
                DatabaseName = string.IsNullOrWhiteSpace(_databaseNameTextBox.Text) ? "MHControladorasDB" : _databaseNameTextBox.Text.Trim(),
                Server = _serverTextBox.Text.Trim(),
                Port = _portTextBox.Text.Trim(),
                Username = _userTextBox.Text.Trim(),
                Password = _passwordTextBox.Text,
                ForceReconfigure = _forceReconfigureCheckBox.Checked
            });
        }

        private void OnCancelButtonClick(object sender, EventArgs e)
        {
            Close();
        }

        private void OnTestConnectionClick(object sender, EventArgs e)
        {
            if (!_networkRadioButton.Checked)
            {
                SetTestConnectionFeedback("O teste está disponível apenas para banco em rede.", false);
                return;
            }

            if (string.IsNullOrWhiteSpace(_serverTextBox.Text) ||
                string.IsNullOrWhiteSpace(_userTextBox.Text) ||
                string.IsNullOrWhiteSpace(_passwordTextBox.Text))
            {
                SetTestConnectionFeedback("Preencha servidor, usuário e senha antes de testar.", false);
                return;
            }

            try
            {
                UseWaitCursor = true;
                _testConnectionButton.Enabled = false;
                SetTestConnectionFeedback("Testando a conexão com o SQL Server...", true, MutedTextColor);

                var dataSource = string.IsNullOrWhiteSpace(_portTextBox.Text)
                    ? _serverTextBox.Text.Trim()
                    : _serverTextBox.Text.Trim() + "," + _portTextBox.Text.Trim();

                var connectionString = new SqlConnectionStringBuilder
                {
                    DataSource = dataSource,
                    InitialCatalog = "master",
                    UserID = _userTextBox.Text.Trim(),
                    Password = _passwordTextBox.Text,
                    IntegratedSecurity = false,
                    ConnectTimeout = 5,
                    Encrypt = false,
                    TrustServerCertificate = true,
                    PersistSecurityInfo = false
                }.ConnectionString;

                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                }

                SetTestConnectionFeedback("Conexão com o SQL Server realizada com sucesso.", true);
            }
            catch (Exception ex)
            {
                SetTestConnectionFeedback("Não foi possível conectar: " + ex.Message, false);
            }
            finally
            {
                UseWaitCursor = false;
                _testConnectionButton.Enabled = _networkRadioButton.Checked;
            }
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_allowClose && !_cancelButton.Enabled)
            {
                e.Cancel = true;
            }
        }

        private void UpdateModeState()
        {
            var networkMode = _networkRadioButton.Checked;
            ReflowNetworkFields();

            // O container de rede fica em uma linha própria do TableLayoutPanel.
            // No modo local a linha recebe altura zero, evitando sobreposição e espaços "fantasmas".
            _localInfoLabel.Visible = !networkMode;
            _networkFieldsPanel.Visible = networkMode;
            _networkFieldsPanel.Enabled = networkMode && _networkRadioButton.Enabled;
            _testConnectionButton.Visible = networkMode;
            _testConnectionButton.Enabled = networkMode && _networkRadioButton.Enabled;
            _testConnectionFeedbackLabel.Visible = networkMode;
            if (!networkMode)
            {
                _testConnectionFeedbackLabel.Text = string.Empty;
            }
            _configurationContentLayout.RowStyles[2].Height = networkMode ? 0F : 48F;
            _configurationContentLayout.RowStyles[3].Height = networkMode ? (_networkFieldsStacked ? 252F : 132F) : 0F;
            _configurationContentLayout.RowStyles[4].Height = networkMode ? 42F : 0F;
            UpdateConfigurationScrollLayout();

            foreach (Control control in _networkFieldsPanel.Controls)
            {
                control.Enabled = networkMode && _networkRadioButton.Enabled;
            }
        }

        private void ReflowNetworkFields()
        {
            if (_networkFieldsPanel == null)
            {
                return;
            }

            // Quando o card fica estreito, os campos deixam de disputar duas colunas.
            // A troca para uma coluna evita sobreposição e faz os inputs acompanharem a largura disponível.
            var availableWidth = _configurationScrollPanel?.ClientSize.Width ?? _networkFieldsPanel.Width;
            availableWidth -= _configurationContentLayout?.Padding.Horizontal ?? 0;
            var shouldStack = availableWidth > 0 && availableWidth < 430;
            if (shouldStack == _networkFieldsStacked)
            {
                return;
            }

            _networkFieldsStacked = shouldStack;
            _networkFieldsPanel.SuspendLayout();
            try
            {
                _networkFieldsPanel.Controls.Clear();
                _networkFieldsPanel.ColumnStyles.Clear();
                _networkFieldsPanel.RowStyles.Clear();

                if (shouldStack)
                {
                    _networkFieldsPanel.ColumnCount = 1;
                    _networkFieldsPanel.RowCount = 4;
                    _networkFieldsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                    _networkFieldsPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
                    _networkFieldsPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
                    _networkFieldsPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
                    _networkFieldsPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));

                    _serverFieldPanel.Margin = new Padding(0, 0, 0, 8);
                    _portFieldPanel.Margin = new Padding(0, 0, 0, 8);
                    _userFieldPanel.Margin = new Padding(0, 0, 0, 8);
                    _passwordFieldPanel.Margin = new Padding(0);

                    _networkFieldsPanel.Controls.Add(_serverFieldPanel, 0, 0);
                    _networkFieldsPanel.Controls.Add(_portFieldPanel, 0, 1);
                    _networkFieldsPanel.Controls.Add(_userFieldPanel, 0, 2);
                    _networkFieldsPanel.Controls.Add(_passwordFieldPanel, 0, 3);
                }
                else
                {
                    _networkFieldsPanel.ColumnCount = 2;
                    _networkFieldsPanel.RowCount = 3;
                    _networkFieldsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                    _networkFieldsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                    _networkFieldsPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
                    _networkFieldsPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
                    _networkFieldsPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 1F));

                    _serverFieldPanel.Margin = new Padding(0, 0, 10, 12);
                    _portFieldPanel.Margin = new Padding(10, 0, 0, 12);
                    _userFieldPanel.Margin = new Padding(0, 0, 10, 0);
                    _passwordFieldPanel.Margin = new Padding(10, 0, 0, 0);

                    _networkFieldsPanel.Controls.Add(_serverFieldPanel, 0, 0);
                    _networkFieldsPanel.Controls.Add(_portFieldPanel, 1, 0);
                    _networkFieldsPanel.Controls.Add(_userFieldPanel, 0, 1);
                    _networkFieldsPanel.Controls.Add(_passwordFieldPanel, 1, 1);
                }
            }
            finally
            {
                _networkFieldsPanel.ResumeLayout(true);
            }

            if (_networkRadioButton != null && _networkRadioButton.Checked && _configurationContentLayout != null)
            {
                _configurationContentLayout.RowStyles[3].Height = shouldStack ? 252F : 132F;
            }
        }

        private void UpdateConfigurationScrollLayout()
        {
            if (_configurationScrollPanel == null || _configurationContentLayout == null)
            {
                return;
            }

            var scrollBarAllowance = _configurationScrollPanel.VerticalScroll.Visible
                ? SystemInformation.VerticalScrollBarWidth
                : 0;
            var availableWidth = Math.Max(
                260,
                _configurationScrollPanel.ClientSize.Width - scrollBarAllowance);

            var networkMode = _networkRadioButton != null && _networkRadioButton.Checked;
            var networkHeight = networkMode ? (_networkFieldsStacked ? 252 : 132) : 0;
            var testConnectionHeight = networkMode ? 42 : 0;
            var localInfoHeight = networkMode ? 0 : 48;
            var contentHeight =
                _configurationContentLayout.Padding.Vertical +
                58 +
                24 +
                localInfoHeight +
                networkHeight +
                testConnectionHeight +
                1;

            _configurationContentLayout.Width = availableWidth;
            _configurationContentLayout.Height = contentHeight;
            _configurationContentLayout.MinimumSize = new Size(availableWidth, contentHeight);
            _configurationScrollPanel.AutoScrollMinSize = new Size(availableWidth, contentHeight);
            _configurationContentLayout.PerformLayout();
        }

        private void SetTestConnectionFeedback(string message, bool success)
        {
            SetTestConnectionFeedback(
                message,
                success,
                success ? Color.FromArgb(34, 139, 94) : Color.FromArgb(184, 28, 28));
        }

        private void SetTestConnectionFeedback(string message, bool success, Color color)
        {
            _testConnectionFeedbackLabel.Text = message;
            _testConnectionFeedbackLabel.ForeColor = color;
        }

        private static Icon LoadApplicationIcon()
        {
            var assembly = typeof(InstallerForm).Assembly;
            using (var stream = assembly.GetManifestResourceStream("AppComandasBootstrapperUI.app-icon.ico"))
            {
                if (stream != null)
                {
                    return new Icon(stream);
                }
            }

            var fallbackPaths = new[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app-icon.ico"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "app-icon.ico")
            };

            foreach (var path in fallbackPaths)
            {
                if (File.Exists(path))
                {
                    return new Icon(path);
                }
            }

            return SystemIcons.Application;
        }

        private void InvokeIfRequired(MethodInvoker action)
        {
            if (InvokeRequired)
            {
                BeginInvoke(action);
                return;
            }

            action();
        }
    }
}
