namespace MHControladoras.Unit.Tests.Helpers;

/// <summary>
/// Cria uma pasta temporária exclusiva por instância de teste e a remove ao final.
/// Use como IClassFixture para compartilhar uma pasta entre testes da mesma classe,
/// ou instancie diretamente em IAsyncLifetime para isolamento por teste.
/// </summary>
public sealed class TempFolderFixture : IDisposable
{
    public string FolderPath { get; } =
        Path.Combine(Path.GetTempPath(), "MHControladorasTests", Guid.NewGuid().ToString("N"));

    public TempFolderFixture()
    {
        Directory.CreateDirectory(FolderPath);
    }

    public string WriteText(string content, string? fileName = null)
    {
        var path = Path.Combine(FolderPath, fileName ?? $"{Guid.NewGuid():N}.xml");
        File.WriteAllText(path, content, System.Text.Encoding.UTF8);
        return path;
    }

    public string WriteBytes(byte[] bytes, string? fileName = null)
    {
        var path = Path.Combine(FolderPath, fileName ?? $"{Guid.NewGuid():N}.xml");
        File.WriteAllBytes(path, bytes);
        return path;
    }

    public void Dispose()
    {
        try { Directory.Delete(FolderPath, recursive: true); }
        catch { /* best effort */ }
    }
}
