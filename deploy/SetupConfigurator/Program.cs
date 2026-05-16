using System.Windows.Forms;
using System.Text;
using SetupConfigurator;
using SetupConfigurator.Models;
using SetupConfigurator.Services;
using comandasXml.Services;

internal static class Program
{
    [STAThread]
    private static async Task Main(string[] args)
    {
        LoggerService.Initialize();

        try
        {
            var options = ParseArguments(args);

            if (options.LaunchWizard)
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                using var form = new SetupWizardForm(options.Request);
                Application.Run(form);
                Environment.ExitCode = form.Result?.ExitCode ?? 1;
                return;
            }

            var orchestrator = new SetupOrchestrator(message => Console.WriteLine(message));
            var result = await orchestrator.ExecuteAsync(options.Request);

            Console.WriteLine(result.Message);
            Environment.ExitCode = result.ExitCode;
        }
        catch (Exception ex)
        {
            LoggerService.Error(ex, "Erro fatal no SetupConfigurator");
            Console.Error.WriteLine($"Erro fatal: {ex.Message}");
            Environment.ExitCode = 99;
        }
        finally
        {
            LoggerService.Shutdown();
        }
    }

    private static ParsedOptions ParseArguments(string[] args)
    {
        string? mode = null;
        string databaseName = "MHControladorasDB";
        string? server = null;
        string? port = null;
        string? username = null;
        string? password = null;
        string? requestFile = null;
        bool forceReconfigure = false;
        bool launchWizard = args.Length == 0;

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            string NextValue()
            {
                if (i + 1 >= args.Length)
                {
                    throw new InvalidOperationException($"Valor ausente para {arg}.");
                }

                return args[++i];
            }

            switch (arg.ToLowerInvariant())
            {
                case "--wizard":
                    launchWizard = true;
                    break;
                case "--mode":
                    mode = NextValue();
                    break;
                case "--database":
                    databaseName = NextValue();
                    break;
                case "--server":
                    server = NextValue();
                    break;
                case "--port":
                    port = NextValue();
                    break;
                case "--user":
                    username = NextValue();
                    break;
                case "--password":
                    password = NextValue();
                    break;
                case "--request-file":
                    requestFile = NextValue();
                    break;
                case "--force-reconfigure":
                    forceReconfigure = true;
                    break;
            }
        }

        if (!string.IsNullOrWhiteSpace(requestFile))
        {
            return new ParsedOptions
            {
                LaunchWizard = false,
                Request = LoadRequestFromFile(requestFile)
            };
        }

        mode ??= "local";

        return new ParsedOptions
        {
            LaunchWizard = launchWizard,
            Request = new SetupRequest
            {
                Mode = mode,
                DatabaseName = databaseName,
                Server = server,
                Port = port,
                Username = username,
                Password = password,
                ForceReconfigure = forceReconfigure
            }
        };
    }

    private static SetupRequest LoadRequestFromFile(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Arquivo de requisição do setup não encontrado.", path);
        }

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rawLine in File.ReadAllLines(path, Encoding.UTF8))
        {
            if (string.IsNullOrWhiteSpace(rawLine))
            {
                continue;
            }

            var separatorIndex = rawLine.IndexOf('=');
            if (separatorIndex <= 0)
            {
                continue;
            }

            var key = rawLine[..separatorIndex].Trim();
            var encodedValue = rawLine[(separatorIndex + 1)..].Trim();
            values[key] = DecodeValue(encodedValue);
        }

        values.TryGetValue("ForceReconfigure", out var forceReconfigure);

        return new SetupRequest
        {
            Mode = GetOrDefault(values, "Mode", "local"),
            DatabaseName = GetOrDefault(values, "DatabaseName", "MHControladorasDB"),
            Server = GetOrNull(values, "Server"),
            Port = GetOrNull(values, "Port"),
            Username = GetOrNull(values, "Username"),
            Password = GetOrNull(values, "Password"),
            ForceReconfigure = string.Equals(forceReconfigure, "true", StringComparison.OrdinalIgnoreCase)
        };
    }

    private static string GetOrDefault(IReadOnlyDictionary<string, string> values, string key, string fallback)
    {
        if (values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        return fallback;
    }

    private static string? GetOrNull(IReadOnlyDictionary<string, string> values, string key)
    {
        return values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : null;
    }

    private static string DecodeValue(string encodedValue)
    {
        if (string.IsNullOrWhiteSpace(encodedValue))
        {
            return string.Empty;
        }

        return Encoding.UTF8.GetString(Convert.FromBase64String(encodedValue));
    }

    private sealed class ParsedOptions
    {
        public bool LaunchWizard { get; init; }
        public required SetupRequest Request { get; init; }
    }
}
