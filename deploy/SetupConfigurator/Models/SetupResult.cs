namespace SetupConfigurator.Models;

public sealed class SetupResult
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public int ExitCode { get; init; }

    public static SetupResult Ok(string message) => new()
    {
        Success = true,
        Message = message,
        ExitCode = 0
    };

    public static SetupResult Fail(string message, int exitCode = 1) => new()
    {
        Success = false,
        Message = message,
        ExitCode = exitCode
    };
}
