using System.Reflection;
using System.Text;
using comandasXml.Services.AccessControl.Lab;

namespace MHControladoras.Unit.Tests.XmlMonitor;

/// <summary>
/// Testes unitários para XmlMonitorService.
///
/// Estratégia: cada teste cria sua própria pasta temporária (isolamento total) e
/// invoca ScanFolderAsync via reflexão para controle preciso sem depender do
/// FileSystemWatcher ou do timer periódico.
///
/// BackendProcessor é um Func<XmlParseResult, Task> injetável diretamente na
/// propriedade pública — nenhum mock de framework necessário.
///
/// Atenção ao timing: BackendProcessor é chamado em Task.Run (fire-and-forget).
/// Testes que verificam se foi chamado usam TaskCompletionSource com timeout de 5s.
/// Testes que verificam apenas eventos/arquivos não precisam aguardar (AddEvent é
/// chamado sincronamente antes do fire-and-forget).
/// </summary>
public class XmlMonitorServiceTests : IAsyncLifetime
{
    private string _folderPath = "";
    private XmlMonitorService? _monitor;

    public Task InitializeAsync()
    {
        _folderPath = Path.Combine(Path.GetTempPath(), "MHControladorasMonitorTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folderPath);
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        _monitor?.Dispose();
        try { Directory.Delete(_folderPath, recursive: true); } catch { }
        return Task.CompletedTask;
    }

    private XmlMonitorService CreateMonitor()
    {
        _monitor = new XmlMonitorService(_folderPath);
        return _monitor;
    }

    // Invoca o método privado ScanFolderAsync diretamente sem depender de timers
    private static async Task ScanAsync(XmlMonitorService monitor)
    {
        var method = typeof(XmlMonitorService)
            .GetMethod("ScanFolderAsync", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("Método ScanFolderAsync não encontrado via reflexão.");
        await (Task)method.Invoke(monitor, null)!;
    }

    private static string BuildXml(string comandaId, string evento, string? origem = null)
    {
        var origemAttr = origem != null ? $" ORIGEM=\"{origem}\"" : "";
        return $"<DATAPACKET Version=\"2.0\"><ROWDATA>" +
               $"<ROW ID_COMANDA=\"{comandaId}\" EVENTO=\"{evento}\"{origemAttr} /></ROWDATA></DATAPACKET>";
    }

    private string WriteXml(string content, string? name = null)
    {
        var path = Path.Combine(_folderPath, name ?? $"{Guid.NewGuid():N}.xml");
        File.WriteAllText(path, content, Encoding.UTF8);
        return path;
    }

    // ── Processamento bem-sucedido ────────────────────────────────────────────

    [Fact]
    public async Task Scan_ArquivoValido_EventoRegistradoComSuccess()
    {
        var monitor = CreateMonitor();
        WriteXml(BuildXml("031", "C"));

        await ScanAsync(monitor);

        var events = monitor.GetEvents();
        Assert.Single(events);
        Assert.True(events[0].Success);
        Assert.Equal("031", events[0].ComandaId);
    }

    [Fact]
    public async Task Scan_ArquivoValido_ArquivoExcluidoAposProcessamento()
    {
        var monitor = CreateMonitor();
        var path = WriteXml(BuildXml("010", "L"));

        await ScanAsync(monitor);

        Assert.False(File.Exists(path));
    }

    [Fact]
    public async Task Scan_ArquivoValido_BackendProcessorChamado()
    {
        var monitor = CreateMonitor();
        var tcs = new TaskCompletionSource();
        monitor.BackendProcessor = _ => { tcs.TrySetResult(); return Task.CompletedTask; };

        WriteXml(BuildXml("031", "C"));
        await ScanAsync(monitor);

        // BackendProcessor é fire-and-forget — aguarda com timeout
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    // ── XML interno (ORIGEM=INTERNA) ──────────────────────────────────────────

    [Fact]
    public async Task Scan_ArquivoInterno_BackendProcessorNaoChamado()
    {
        var monitor = CreateMonitor();
        var backendCalled = false;
        monitor.BackendProcessor = _ => { backendCalled = true; return Task.CompletedTask; };

        WriteXml(BuildXml("015", "L", origem: "INTERNA"));
        await ScanAsync(monitor);

        // Pequena espera para garantir que task.Run teve tempo de executar (não deveria)
        await Task.Delay(200);
        Assert.False(backendCalled);
    }

    [Fact]
    public async Task Scan_ArquivoInterno_EventoIgnoradoRegistrado()
    {
        var monitor = CreateMonitor();
        WriteXml(BuildXml("015", "L", origem: "INTERNA"));

        await ScanAsync(monitor);

        var events = monitor.GetEvents();
        Assert.Single(events);
        Assert.Equal("ignorado", events[0].EventoText);
        Assert.True(events[0].Success);
    }

    [Fact]
    public async Task Scan_ArquivoInterno_ArquivoExcluido()
    {
        var monitor = CreateMonitor();
        var path = WriteXml(BuildXml("015", "L", origem: "INTERNA"));

        await ScanAsync(monitor);

        Assert.False(File.Exists(path));
    }

    // ── Arquivo inválido / erro de parse ──────────────────────────────────────

    [Fact]
    public async Task Scan_ArquivoMalformado_EventoDeErroRegistrado()
    {
        var monitor = CreateMonitor();
        WriteXml("not valid xml");

        await ScanAsync(monitor);

        var events = monitor.GetEvents();
        Assert.Single(events);
        Assert.False(events[0].Success);
        Assert.Equal("erro", events[0].EventoText);
    }

    [Fact]
    public async Task Scan_ArquivoMalformado_ArquivoMantidoParaCorrecaoManual()
    {
        var monitor = CreateMonitor();
        var path = WriteXml("not valid xml");

        await ScanAsync(monitor);

        Assert.True(File.Exists(path));
    }

    // ── Múltiplos arquivos ────────────────────────────────────────────────────

    [Fact]
    public async Task Scan_SeisArquivos_TodosProcessados()
    {
        var monitor = CreateMonitor();
        var count = 0;
        var tcs = new TaskCompletionSource();
        monitor.BackendProcessor = _ =>
        {
            if (Interlocked.Increment(ref count) == 6) tcs.TrySetResult();
            return Task.CompletedTask;
        };

        for (int i = 0; i < 6; i++)
            WriteXml(BuildXml($"{i:D3}", "C"));

        await ScanAsync(monitor);
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(6, count);
    }

    [Fact]
    public async Task Scan_SemArquivos_NenhumEventoRegistrado()
    {
        var monitor = CreateMonitor();

        await ScanAsync(monitor);

        Assert.Empty(monitor.GetEvents());
    }

    // ── BackendProcessor com falha ────────────────────────────────────────────

    [Fact]
    public async Task Scan_BackendProcessorLancaExcecao_EventoAindaRegistrado()
    {
        // BackendProcessor falha não deve apagar o evento XML já registrado
        var monitor = CreateMonitor();
        monitor.BackendProcessor = _ => throw new InvalidOperationException("erro simulado no backend");

        WriteXml(BuildXml("020", "L"));
        await ScanAsync(monitor); // não deve propagar exceção do BackendProcessor

        var events = monitor.GetEvents();
        Assert.Single(events);
        Assert.True(events[0].Success); // XML parseado com sucesso; falha é só no backend
    }

    // ── Ordenação e controle de eventos ──────────────────────────────────────

    [Fact]
    public async Task GetEvents_MaisRecenteVemPrimeiro()
    {
        var monitor = CreateMonitor();

        WriteXml(BuildXml("001", "C"), "primeiro.xml");
        await ScanAsync(monitor);

        WriteXml(BuildXml("002", "L"), "segundo.xml");
        await ScanAsync(monitor);

        var events = monitor.GetEvents();
        Assert.Equal(2, events.Count);
        Assert.Equal("002", events[0].ComandaId); // mais recente primeiro
        Assert.Equal("001", events[1].ComandaId);
    }

    [Fact]
    public async Task Clear_RemoveTodosOsEventos()
    {
        var monitor = CreateMonitor();
        WriteXml(BuildXml("001", "C"));
        await ScanAsync(monitor);
        Assert.NotEmpty(monitor.GetEvents());

        monitor.Clear();

        Assert.Empty(monitor.GetEvents());
    }

    // ── Concorrência: guard de processamento ─────────────────────────────────

    [Fact]
    public async Task Scan_MesmoArquivoEmDoisScans_ProcessadoApenasUmaVez()
    {
        var monitor = CreateMonitor();
        var count = 0;
        var tcs = new TaskCompletionSource();
        monitor.BackendProcessor = _ =>
        {
            Interlocked.Increment(ref count);
            tcs.TrySetResult();
            return Task.CompletedTask;
        };

        WriteXml(BuildXml("001", "C"), "comanda_001.xml");

        // Primeiro scan: processa e exclui o arquivo
        await ScanAsync(monitor);
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Segundo scan: pasta vazia, nada a processar
        await ScanAsync(monitor);

        Assert.Equal(1, count);
    }
}
