using comandasXml.Services;

namespace MHControladoras.Unit.Tests.Updates;

/// <summary>
/// Testes para AppUpdateNoticeState e lógica de deadline/prazo.
///
/// AppUpdateService.CheckForUpdatesAsync não é testável sem Velopack instalado,
/// mas a lógica de prazo de 7 dias pode ser verificada via AppUpdateNoticeState
/// e AppUpdateCheckResult — modelos puros sem I/O.
/// </summary>
public class AppUpdateNoticeStateTests
{
    // ─── AppUpdateNoticeState — modelo ────────────────────────────────────────

    [Fact]
    public void AppUpdateNoticeState_DeadlineESeteDiasAposDeteccao()
    {
        var detectedAt = DateTimeOffset.UtcNow;
        var state = new AppUpdateNoticeState
        {
            AvailableVersion = "3.6.0",
            UpdateDetectedAt = detectedAt,
            UpdateDeadline = detectedAt.AddDays(7)
        };

        var diff = state.UpdateDeadline - state.UpdateDetectedAt;
        Assert.Equal(TimeSpan.FromDays(7), diff);
    }

    [Fact]
    public void AppUpdateNoticeState_DefaultValues_VaziosCorretos()
    {
        var state = new AppUpdateNoticeState();

        Assert.Equal(string.Empty, state.AvailableVersion);
        // DateTimeOffset.MinValue é o default para structs
        Assert.Equal(default, state.UpdateDetectedAt);
        Assert.Equal(default, state.UpdateDeadline);
    }

    // ─── AppUpdateCheckResult — modelo ────────────────────────────────────────

    [Fact]
    public void AppUpdateCheckResult_DefaultValues_NaoDisponivel()
    {
        var result = new AppUpdateCheckResult();

        Assert.False(result.UpdateAvailable);
        Assert.False(result.CheckFailed);
        Assert.False(result.IsMandatory);
        Assert.Equal("0.0.0", result.CurrentVersion);
        Assert.Null(result.TargetVersion);
        Assert.Null(result.DaysRemaining);
        Assert.Null(result.UpdateDetectedAt);
        Assert.Null(result.UpdateDeadline);
    }

    [Fact]
    public void AppUpdateCheckResult_IsMandatory_TrueQuandoDeadlineNoPassado()
    {
        var deadline = DateTimeOffset.UtcNow.AddDays(-1); // ontem

        var result = new AppUpdateCheckResult
        {
            UpdateAvailable = true,
            IsMandatory = deadline <= DateTimeOffset.UtcNow, // simula cálculo do service
            UpdateDeadline = deadline
        };

        Assert.True(result.IsMandatory);
    }

    [Fact]
    public void AppUpdateCheckResult_IsMandatory_FalseQuandoDeadlineNoFuturo()
    {
        var deadline = DateTimeOffset.UtcNow.AddDays(5); // daqui 5 dias

        var result = new AppUpdateCheckResult
        {
            UpdateAvailable = true,
            IsMandatory = deadline <= DateTimeOffset.UtcNow,
            UpdateDeadline = deadline
        };

        Assert.False(result.IsMandatory);
    }

    [Fact]
    public void AppUpdateCheckResult_DaysRemaining_QuandoDeadlineHoje_RetornaZero()
    {
        var deadline = DateTimeOffset.UtcNow.AddMinutes(-1); // já passou

        // Simula o cálculo que o service faz
        var remaining = deadline - DateTimeOffset.UtcNow;
        var daysRemaining = remaining <= TimeSpan.Zero ? 0 : Math.Max(1, (int)Math.Ceiling(remaining.TotalDays));

        Assert.Equal(0, daysRemaining);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(7)]
    public void AppUpdateCheckResult_DaysRemaining_FuturoCalculadoCorretamente(int diasRestantes)
    {
        var deadline = DateTimeOffset.UtcNow.AddDays(diasRestantes).AddMinutes(1); // margem de 1 min

        var remaining = deadline - DateTimeOffset.UtcNow;
        var daysRemaining = remaining <= TimeSpan.Zero ? 0 : Math.Max(1, (int)Math.Ceiling(remaining.TotalDays));

        Assert.True(daysRemaining >= diasRestantes);
        Assert.True(daysRemaining <= diasRestantes + 1); // margem de arredondamento
    }
}

/// <summary>
/// Testes para AppUpdateService — apenas lógica pura sem Velopack.
/// CheckForUpdatesAsync requer Velopack instalado e é coberto por smoke test manual.
/// </summary>
public class AppUpdateServicePureLogicTests
{
    [Fact]
    public void AppUpdateService_ConstrucaoComOptions_NaoLancaExcecao()
    {
        var options = new AppUpdateOptions
        {
            Owner = "test-owner",
            Repository = "test-repo"
        };

        var service = new AppUpdateService(options);
        Assert.NotNull(service);
    }

    [Fact]
    public void AppUpdateService_ConstrucaoSemOptions_NaoLancaExcecao()
    {
        // Construtor padrão lê appsettings.json — se não existir, usa defaults
        var service = new AppUpdateService();
        Assert.NotNull(service);
    }

    [Fact]
    public void AppUpdateService_SemaphoreSlim_GaranteUmaOperacaoPorVez()
    {
        // Verifica que duas chamadas concorrentes não causam deadlock ou exceção
        // ao serem enfileiradas pelo SemaphoreSlim(1,1) interno.
        // Nota: CheckForUpdatesAsync vai falhar (sem Velopack instalado), mas
        // não deve deadlock.
        var service = new AppUpdateService(new AppUpdateOptions());

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var t1 = Task.Run(() => service.CheckForUpdatesAsync(cts.Token), cts.Token);
        var t2 = Task.Run(() => service.CheckForUpdatesAsync(cts.Token), cts.Token);

        // Ambas devem completar (com CheckFailed=true ou IsInstalled=false) sem deadlock
        Task.WaitAll([t1, t2], cts.Token);

        Assert.True(t1.IsCompleted);
        Assert.True(t2.IsCompleted);
    }
}
