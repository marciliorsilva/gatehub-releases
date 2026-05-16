using System.Drawing;
using System.Windows.Forms;
using comandasXml.Services;
using SetupConfigurator.Models;
using SetupConfigurator.Services;

namespace SetupConfigurator;

public sealed class SetupWizardForm : Form
{
    private readonly RadioButton _localModeRadio;
    private readonly RadioButton _networkModeRadio;
    private readonly TextBox _databaseNameTextBox;
    private readonly TextBox _serverTextBox;
    private readonly TextBox _portTextBox;
    private readonly TextBox _userTextBox;
    private readonly TextBox _passwordTextBox;
    private readonly CheckBox _forceReconfigureCheckBox;
    private readonly TextBox _statusTextBox;
    private readonly Button _executeButton;
    private readonly Button _cancelButton;
    private readonly GroupBox _networkGroupBox;

    public SetupResult? Result { get; private set; }

    public SetupWizardForm(SetupRequest defaults)
    {
        Text = "Configuração inicial do banco de dados";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.FromArgb(246, 244, 240);
        ClientSize = new Size(760, 620);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 1,
            RowCount = 6
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);

        var headerLabel = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold),
            ForeColor = Color.FromArgb(32, 48, 43),
            Text = "Escolha como deseja configurar o banco de dados"
        };
        root.Controls.Add(headerLabel);

        var descriptionLabel = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Margin = new Padding(0, 8, 0, 12),
            ForeColor = Color.FromArgb(72, 82, 78),
            Text = "Use banco local para preparar o LocalDB nesta máquina, ou banco em rede para conectar a um SQL Server existente."
        };
        root.Controls.Add(descriptionLabel);

        var modeGroup = new GroupBox
        {
            Text = "Modo de configuração",
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(12)
        };
        var modeLayout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };
        _localModeRadio = new RadioButton { AutoSize = true, Text = "Banco local (SQL Server LocalDB)", Checked = !string.Equals(defaults.Mode, "network", StringComparison.OrdinalIgnoreCase) };
        _networkModeRadio = new RadioButton { AutoSize = true, Text = "Banco em rede (SQL Server)", Checked = string.Equals(defaults.Mode, "network", StringComparison.OrdinalIgnoreCase) };
        _localModeRadio.CheckedChanged += (_, _) => UpdateModeState();
        _networkModeRadio.CheckedChanged += (_, _) => UpdateModeState();
        modeLayout.Controls.Add(_localModeRadio);
        modeLayout.Controls.Add(_networkModeRadio);
        modeGroup.Controls.Add(modeLayout);
        root.Controls.Add(modeGroup);

        var databasePanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            Margin = new Padding(0, 12, 0, 0)
        };
        databasePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        databasePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        databasePanel.Controls.Add(new Label { Text = "Nome do banco", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 8, 6) }, 0, 0);
        _databaseNameTextBox = new TextBox { Dock = DockStyle.Fill, Text = string.IsNullOrWhiteSpace(defaults.DatabaseName) ? "MHControladorasDB" : defaults.DatabaseName };
        databasePanel.Controls.Add(_databaseNameTextBox, 1, 0);
        root.Controls.Add(databasePanel);

        _networkGroupBox = new GroupBox
        {
            Text = "Conexão com SQL Server",
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(12),
            Margin = new Padding(0, 12, 0, 0)
        };
        var networkLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 2
        };
        networkLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        networkLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _serverTextBox = AddLabeledTextBox(networkLayout, 0, "Servidor", defaults.Server);
        _portTextBox = AddLabeledTextBox(networkLayout, 1, "Porta", string.IsNullOrWhiteSpace(defaults.Port) ? "1433" : defaults.Port);
        _userTextBox = AddLabeledTextBox(networkLayout, 2, "Usuário", defaults.Username);
        _passwordTextBox = AddLabeledTextBox(networkLayout, 3, "Senha", defaults.Password, true);

        _networkGroupBox.Controls.Add(networkLayout);
        root.Controls.Add(_networkGroupBox);

        _forceReconfigureCheckBox = new CheckBox
        {
            AutoSize = true,
            Margin = new Padding(0, 12, 0, 0),
            Text = "Forçar reconfiguração mesmo que o setup já tenha sido concluído",
            Checked = defaults.ForceReconfigure
        };
        root.Controls.Add(_forceReconfigureCheckBox);

        _statusTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            ReadOnly = true,
            BackColor = Color.White,
            Margin = new Padding(0, 12, 0, 0)
        };
        root.Controls.Add(_statusTextBox);

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Margin = new Padding(0, 12, 0, 0)
        };
        _executeButton = CreateButton("Configurar", true);
        _cancelButton = CreateButton("Cancelar", false);
        _executeButton.Click += ExecuteButtonOnClick;
        _cancelButton.Click += (_, _) => Close();
        buttonPanel.Controls.Add(_executeButton);
        buttonPanel.Controls.Add(_cancelButton);
        root.Controls.Add(buttonPanel);

        Load += (_, _) => InitializeState();
    }

    private static Button CreateButton(string text, bool primary)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            Padding = new Padding(12, 6, 12, 6),
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Color.FromArgb(39, 89, 73) : Color.FromArgb(232, 230, 225),
            ForeColor = primary ? Color.White : Color.FromArgb(32, 48, 43)
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private void InitializeState()
    {
        try
        {
            var configService = new DatabaseConfigService();
            if (configService.IsSetupCompleted())
            {
                AppendStatus("Uma configuração anterior já foi detectada. Se quiser sobrescrever, marque a opção de reconfiguração.");
            }
        }
        catch (Exception ex)
        {
            AppendStatus($"Não foi possível verificar a configuração atual: {ex.Message}");
        }

        UpdateModeState();
    }

    private static TextBox AddLabeledTextBox(TableLayoutPanel layout, int row, string label, string? value, bool usePasswordChar = false)
    {
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label
        {
            Text = label,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 6, 8, 6)
        }, 0, row);

        var textBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Text = value ?? string.Empty,
            UseSystemPasswordChar = usePasswordChar
        };
        layout.Controls.Add(textBox, 1, row);
        return textBox;
    }

    private void UpdateModeState()
    {
        _networkGroupBox.Enabled = _networkModeRadio.Checked;
    }

    private async void ExecuteButtonOnClick(object? sender, EventArgs e)
    {
        if (_networkModeRadio.Checked && string.IsNullOrWhiteSpace(_serverTextBox.Text))
        {
            MessageBox.Show(this, "Informe o servidor SQL para continuar.", "Servidor obrigatório", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _serverTextBox.Focus();
            return;
        }

        if (_networkModeRadio.Checked && string.IsNullOrWhiteSpace(_userTextBox.Text))
        {
            MessageBox.Show(this, "Informe o usuário SQL para continuar.", "Usuário obrigatório", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _userTextBox.Focus();
            return;
        }

        if (_networkModeRadio.Checked && string.IsNullOrWhiteSpace(_passwordTextBox.Text))
        {
            MessageBox.Show(this, "Informe a senha SQL para continuar.", "Senha obrigatória", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _passwordTextBox.Focus();
            return;
        }

        ToggleBusyState(true);
        _statusTextBox.Clear();
        AppendStatus("Iniciando configuração...");

        var request = new SetupRequest
        {
            Mode = _networkModeRadio.Checked ? "network" : "local",
            DatabaseName = string.IsNullOrWhiteSpace(_databaseNameTextBox.Text) ? "MHControladorasDB" : _databaseNameTextBox.Text.Trim(),
            Server = string.IsNullOrWhiteSpace(_serverTextBox.Text) ? null : _serverTextBox.Text.Trim(),
            Port = string.IsNullOrWhiteSpace(_portTextBox.Text) ? null : _portTextBox.Text.Trim(),
            Username = string.IsNullOrWhiteSpace(_userTextBox.Text) ? null : _userTextBox.Text.Trim(),
            Password = string.IsNullOrWhiteSpace(_passwordTextBox.Text) ? null : _passwordTextBox.Text,
            ForceReconfigure = _forceReconfigureCheckBox.Checked
        };

        try
        {
            var orchestrator = new SetupOrchestrator(AppendStatus);
            var result = await orchestrator.ExecuteAsync(request);
            Result = result;
            AppendStatus(result.Message);

            if (result.Success)
            {
                MessageBox.Show(this, result.Message, "Configuração concluída", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
                return;
            }

            MessageBox.Show(this, result.Message, "Falha na configuração", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            Result = SetupResult.Fail($"Erro inesperado: {ex.Message}", 99);
            AppendStatus(Result.Message);
            MessageBox.Show(this, Result.Message, "Erro inesperado", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            ToggleBusyState(false);
        }
    }

    private void ToggleBusyState(bool isBusy)
    {
        _executeButton.Enabled = !isBusy;
        _cancelButton.Enabled = !isBusy;
        _localModeRadio.Enabled = !isBusy;
        _networkModeRadio.Enabled = !isBusy;
        _databaseNameTextBox.Enabled = !isBusy;
        _serverTextBox.Enabled = !isBusy;
        _portTextBox.Enabled = !isBusy;
        _userTextBox.Enabled = !isBusy;
        _passwordTextBox.Enabled = !isBusy;
        _forceReconfigureCheckBox.Enabled = !isBusy;
        UseWaitCursor = isBusy;
    }

    private void AppendStatus(string message)
    {
        if (InvokeRequired)
        {
            BeginInvoke(new Action<string>(AppendStatus), message);
            return;
        }

        var prefix = DateTime.Now.ToString("HH:mm:ss");
        _statusTextBox.AppendText($"[{prefix}] {message}{Environment.NewLine}");
    }
}
