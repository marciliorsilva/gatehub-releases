namespace SetupConfigurator.Models;

public sealed class SetupRequest
{
    public string Mode { get; init; } = string.Empty;
    public string DatabaseName { get; init; } = "MHAcessoDB";
    public string? Server { get; init; }
    public string? Port { get; init; }
    public string? Username { get; init; }
    public string? Password { get; init; }
    public bool ForceReconfigure { get; init; }
}
