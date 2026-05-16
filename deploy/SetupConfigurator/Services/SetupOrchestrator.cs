using comandasXml.Services;
using SetupConfigurator.Models;

namespace SetupConfigurator.Services;

public sealed class SetupOrchestrator
{
    private readonly DatabaseConfigService _configService = new();
    private readonly DatabaseProvisionService _provisionService = new();
    private readonly DatabaseService _databaseService = new();
    private readonly LocalDbDetectionService _localDbDetection = new();
    private readonly LocalDbInstallService _localDbInstall = new();
    private readonly Action<string>? _statusCallback;

    public SetupOrchestrator(Action<string>? statusCallback = null)
    {
        _statusCallback = statusCallback;
    }

    public async Task<SetupResult> ExecuteAsync(SetupRequest request)
    {
        if (_configService.IsSetupCompleted() && !request.ForceReconfigure)
        {
            Log("[SetupConfigurator] Já existe uma configuração concluída. Mantendo configuração atual.");
            return SetupResult.Ok("Configuração existente mantida.");
        }

        if (string.Equals(request.Mode, "local", StringComparison.OrdinalIgnoreCase))
        {
            return await ConfigureLocalAsync(request);
        }

        if (string.Equals(request.Mode, "network", StringComparison.OrdinalIgnoreCase))
        {
            return await ConfigureNetworkAsync(request);
        }

        return SetupResult.Fail("Modo invalido. Use --mode local ou --mode network.", 2);
    }

    private async Task<SetupResult> ConfigureLocalAsync(SetupRequest request)
    {
        Log("[SetupConfigurator] Iniciando configuração local...");

        if (!_localDbDetection.IsLocalDbInstalled())
        {
            Log("[SetupConfigurator] LocalDB não detectado. Tentando instalar/inicializar...");

            if (_localDbInstall.IsInstallerAvailable())
            {
                var (installSuccess, installMessage) = await _localDbInstall.InstallLocalDbAsync();
                if (!installSuccess)
                {
                    return SetupResult.Fail($"Falha ao instalar LocalDB: {installMessage}", 10);
                }
            }
            else
            {
                var (initSuccess, initMessage) = await _databaseService.InstallLocalDbAsync();
                if (!initSuccess)
                {
                    return SetupResult.Fail($"LocalDB não está disponível: {initMessage}", 11);
                }
            }
        }

        if (!_localDbDetection.IsLocalDbInstalled())
        {
            Log("[SetupConfigurator] Aguardando a disponibilização do SqlLocalDB.exe...");
            _localDbDetection.WaitForExecutableAvailability(TimeSpan.FromSeconds(20));
        }

        if (!_localDbDetection.IsLocalDbInstalled())
        {
            var detectedPath = _localDbDetection.TryGetExecutablePath(forceRefresh: true) ?? "não localizado";
            return SetupResult.Fail($"LocalDB ainda não está disponível após a tentativa de configuração. SqlLocalDB.exe: {detectedPath}", 12);
        }

        Log("[SetupConfigurator] Provisionando banco local e tabelas...");
        var (success, message) = await _provisionService.ProvisionDatabaseAsync();
        if (!success)
        {
            return SetupResult.Fail($"Falha ao provisionar banco local: {message}", 13);
        }

        var databaseName = string.IsNullOrWhiteSpace(request.DatabaseName)
            ? "MHControladorasDB"
            : request.DatabaseName.Trim();

        var config = new DatabaseConfig
        {
            Type = "local",
            Server = "(localdb)\\MSSQLLocalDB",
            Database = databaseName,
            IntegratedSecurity = true
        };

        _configService.SaveDatabaseConfig(config, setupCompleted: true);
        Log("[SetupConfigurator] Configuração local salva com sucesso.");
        return SetupResult.Ok("Configuração local concluída com sucesso.");
    }

    private async Task<SetupResult> ConfigureNetworkAsync(SetupRequest request)
    {
        Log("[SetupConfigurator] Iniciando configuração de rede...");

        if (string.IsNullOrWhiteSpace(request.Server) ||
            string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return SetupResult.Fail("Servidor, usuário e senha são obrigatórios no modo de rede.", 20);
        }

        var databaseName = string.IsNullOrWhiteSpace(request.DatabaseName)
            ? "MHControladorasDB"
            : request.DatabaseName.Trim();

        var (testSuccess, testMessage, testDetails) = await _databaseService.TestNetworkConnectionAsync(
            request.Server.Trim(),
            string.IsNullOrWhiteSpace(request.Port) ? null : request.Port.Trim(),
            databaseName,
            request.Username.Trim(),
            request.Password);

        if (!testSuccess)
        {
            var details = string.IsNullOrWhiteSpace(testDetails) ? testMessage : testDetails;
            return SetupResult.Fail($"Falha no teste de conexão: {details}", 21);
        }

        Log("[SetupConfigurator] Conexão validada. Criando banco e tabelas...");
        var (createSuccess, createMessage) = await _databaseService.CreateNetworkDatabaseAsync(
            request.Server.Trim(),
            string.IsNullOrWhiteSpace(request.Port) ? null : request.Port.Trim(),
            databaseName,
            request.Username.Trim(),
            request.Password);

        if (!createSuccess)
        {
            return SetupResult.Fail($"Falha ao criar banco de rede: {createMessage}", 22);
        }

        var config = new DatabaseConfig
        {
            Type = "network",
            Server = request.Server.Trim(),
            Port = string.IsNullOrWhiteSpace(request.Port) ? null : request.Port.Trim(),
            Database = databaseName,
            Username = request.Username.Trim(),
            Password = request.Password,
            IntegratedSecurity = false
        };

        _configService.SaveDatabaseConfig(config, setupCompleted: true);
        Log("[SetupConfigurator] Configuração de rede salva com sucesso.");
        return SetupResult.Ok("Configuração de rede concluída com sucesso.");
    }

    private void Log(string message)
    {
        _statusCallback?.Invoke(message);
        Console.WriteLine(message);
    }
}
