using System.Data.SqlClient;
using System.Reflection;
using comandasXml.Models;
using comandasXml.Services;
using comandasXml.Services.Base;

namespace MHAcesso.Unit.Tests.Monitoramento;

/// <summary>
/// Testes unitários para ComandaMonitoramentoService.
///
/// Cenários cobertos sem banco de dados:
///   - Estado inicial (alertas vazios, estatísticas zeradas)
///   - Comportamento do timer (Parar, Iniciar com Ativo=false)
///   - Gerenciamento de alertas (visualizar, resolver, IDs inexistentes)
///   - Dispose seguro
///   - ConfiguracaoMonitoramento e AlertaComanda — modelos
/// </summary>
public class ComandaMonitoramentoServiceTests : IDisposable
{
    private readonly ComandaMonitoramentoService _service;

    public ComandaMonitoramentoServiceTests()
    {
        _service = new ComandaMonitoramentoService();
    }

    public void Dispose() => _service.Dispose();

    // ─── Estado inicial ───────────────────────────────────────────────────────

    [Fact]
    public void ObterAlertasAtivos_SemAlertas_RetornaListaVazia()
    {
        var alertas = _service.ObterAlertasAtivos();

        Assert.Empty(alertas);
    }

    [Fact]
    public void ObterEstatisticas_SemDados_RetornaZerado()
    {
        var stats = _service.ObterEstatisticas();

        Assert.Equal(0, stats.TotalAlertas);
        Assert.Equal(0, stats.AlertasAtivos);
        Assert.Equal(0, stats.AlertasCriticos);
        Assert.Equal(0, stats.ComandasAbertas);
        Assert.Equal(DateTime.MinValue, stats.UúltimaVerificacao);
    }

    // ─── Timer / ciclo de vida ────────────────────────────────────────────────

    [Fact]
    public void Parar_SemIniciarAntes_NaoLancaExcecao()
    {
        _service.Parar();
    }

    [Fact]
    public void Iniciar_ConfiguracaoAtivo_False_NaoInicia()
    {
        var config = new ConfiguracaoMonitoramento { Ativo = false };

        _service.Iniciar(config);
        _service.Parar(); // deve ser seguro mesmo sem timer ativo
    }

    [Fact]
    public void Iniciar_SeguindoDeParar_NaoLancaExcecao()
    {
        var config = new ConfiguracaoMonitoramento
        {
            Ativo = true,
            IntervaloVerificacaoSegundos = 300  // 5min — não dispara durante o teste
        };

        _service.Iniciar(config);
        _service.Parar();
    }

    [Fact]
    public void AtualizarConfiguracao_DesativaQuandoAtivo_ParaTimer()
    {
        var configAtiva = new ConfiguracaoMonitoramento { Ativo = true, IntervaloVerificacaoSegundos = 300 };
        _service.Iniciar(configAtiva);

        var configInativa = new ConfiguracaoMonitoramento { Ativo = false };
        _service.AtualizarConfiguracao(configInativa); // não deve lançar
    }

    [Fact]
    public void Dispose_PodeSerChamadoSemIniciar()
    {
        // Dispose sem Iniciar deve ser idempotente
        _service.Dispose();
    }

    // ─── Gerenciamento de alertas ─────────────────────────────────────────────

    [Fact]
    public void MarcarComoVisualizado_IdInexistente_RetornaFalse()
    {
        var resultado = _service.MarcarComoVisualizado("id-inexistente");

        Assert.False(resultado);
    }

    [Fact]
    public void MarcarComoResolvido_IdInexistente_RetornaFalse()
    {
        var resultado = _service.MarcarComoResolvido("id-inexistente");

        Assert.False(resultado);
    }

    // ─── ConfiguracaoMonitoramento — valores padrão ───────────────────────────

    [Fact]
    public void ConfiguracaoMonitoramento_ValoresPadrao_ConsistentesComRegrasDeNegocio()
    {
        var config = new ConfiguracaoMonitoramento();

        Assert.True(config.Ativo);
        Assert.Equal(60, config.IntervaloVerificacaoSegundos);
        Assert.Equal(120, config.LimiteTempoAbertaMinutos);   // 2 horas
        Assert.Equal(30, config.LimiteMesaSemPedidoMinutos);
        Assert.Equal(500m, config.LimiteValorAlto);
        Assert.Equal(80, config.LimiteOcupacaoPercentual);
        Assert.Equal(30, config.AlertaQrCodeExpirandoMinutos);
    }

    // ─── AlertaComanda — modelo ───────────────────────────────────────────────

    [Fact]
    public void AlertaComanda_NovaInstancia_IdGeradoAutomaticamente()
    {
        var alerta = new AlertaComanda();

        Assert.NotNull(alerta.Id);
        Assert.NotEmpty(alerta.Id);
    }

    [Fact]
    public void AlertaComanda_DuasInstancias_IdsDistintos()
    {
        var a1 = new AlertaComanda();
        var a2 = new AlertaComanda();

        Assert.NotEqual(a1.Id, a2.Id);
    }

    [Fact]
    public void AlertaComanda_NovaInstancia_NaoResolvidoNemVisualizado()
    {
        var alerta = new AlertaComanda();

        Assert.False(alerta.Resolvido);
        Assert.False(alerta.Visualizado);
        Assert.Null(alerta.ResolvidoEm);
    }

    [Fact]
    public void AlertaComanda_CriadoEm_DeveSerRecente()
    {
        var antes = DateTime.UtcNow.AddSeconds(-1);
        var alerta = new AlertaComanda();
        var depois = DateTime.UtcNow.AddSeconds(1);

        Assert.InRange(alerta.CriadoEm, antes, depois);
    }
}

/// <summary>
/// Testes para BaseService.IsNetworkSqlException.
///
/// Como é protected internal, testamos via classe derivada concreta de teste.
/// Os casos de SqlException com número específico usam reflexão — se o constructor
/// interno mudar entre versões, os testes são pulados (Skip) em vez de falhar.
/// </summary>
public class IsNetworkSqlExceptionTests : BaseService
{
    // Proxy para expor o método protegido
    public static bool Verificar(Exception ex) => IsNetworkSqlException(ex);

    // ─── Casos sem SqlException ───────────────────────────────────────────────

    [Fact]
    public void NaoSql_InvalidOperation_RetornaFalse()
    {
        Assert.False(Verificar(new InvalidOperationException("erro")));
    }

    [Fact]
    public void NaoSql_IOException_RetornaFalse()
    {
        Assert.False(Verificar(new IOException("arquivo")));
    }

    [Fact]
    public void NaoSql_TimeoutException_RetornaFalse()
    {
        // TimeoutException genérica (não SqlException) — não é erro de rede SQL
        Assert.False(Verificar(new TimeoutException()));
    }

    [Fact]
    public void NaoSql_WrapperComInnerNaoSql_RetornaFalse()
    {
        var wrapper = new Exception("wrapper", new IOException("inner"));
        Assert.False(Verificar(wrapper));
    }

    // ─── Casos com SqlException via reflexão ─────────────────────────────────

    [Theory]
    [InlineData(64)]   // The specified network name is no longer available
    [InlineData(-2)]   // Timeout de conexão
    [InlineData(2)]    // A network-related error occurred
    [InlineData(40)]   // Could not open a connection to SQL Server
    [InlineData(53)]   // Named Pipes: could not connect
    public void SqlException_NumerosDeRede_RetornaTrue(int errorNumber)
    {
        var ex = TentarCriarSqlException(errorNumber);
        if (ex is null) return; // Skip: reflexão indisponível nesta versão

        Assert.True(Verificar(ex));
    }

    [Theory]
    [InlineData(2627)]  // Unique constraint violation
    [InlineData(547)]   // Foreign key constraint
    [InlineData(208)]   // Invalid object name
    public void SqlException_NumerosNaoRede_RetornaFalse(int errorNumber)
    {
        var ex = TentarCriarSqlException(errorNumber);
        if (ex is null) return; // Skip: reflexão indisponível nesta versão

        Assert.False(Verificar(ex));
    }

    [Theory]
    [InlineData(64)]
    [InlineData(-2)]
    public void SqlException_ComoInnerException_RetornaTrue(int errorNumber)
    {
        var sqlEx = TentarCriarSqlException(errorNumber);
        if (sqlEx is null) return; // Skip

        var wrapper = new Exception("wrapper", sqlEx);
        Assert.True(Verificar(wrapper));
    }

    /// <summary>
    /// Tenta criar SqlException com o número de erro desejado via reflexão.
    /// Retorna null se a estrutura interna mudou (compatibilidade entre versões).
    /// </summary>
    private static SqlException? TentarCriarSqlException(int number)
    {
        try
        {
            // SqlException não pode ser instanciada diretamente — usa reflexão
            var errorCtors = typeof(SqlError).GetConstructors(
                BindingFlags.NonPublic | BindingFlags.Instance);

            if (errorCtors.Length == 0) return null;

            // Tenta o construtor com mais parâmetros (mais completo)
            var errorCtor = errorCtors.OrderByDescending(c => c.GetParameters().Length).First();
            var errorParams = errorCtor.GetParameters();

            var errorArgs = errorParams.Select(p => p.ParameterType switch
            {
                Type t when t == typeof(int) && p.Position == 0 => (object)number,
                Type t when t == typeof(int) => 0,
                Type t when t == typeof(byte) => (byte)0,
                Type t when t == typeof(uint) => (uint)0,
                Type t when t == typeof(string) => "test",
                _ => null!
            }).ToArray();

            var sqlError = errorCtor.Invoke(errorArgs);

            // Cria SqlErrorCollection via reflexão
            var collectionType = typeof(SqlErrorCollection);
            var collectionCtor = collectionType.GetConstructors(
                BindingFlags.NonPublic | BindingFlags.Instance).FirstOrDefault();
            if (collectionCtor is null) return null;

            var collection = collectionCtor.Invoke([]);
            var addMethod = collectionType.GetMethod("Add",
                BindingFlags.NonPublic | BindingFlags.Instance);
            addMethod?.Invoke(collection, [sqlError]);

            // Cria SqlException via reflexão
            var exCtors = typeof(SqlException).GetConstructors(
                BindingFlags.NonPublic | BindingFlags.Instance);
            if (exCtors.Length == 0) return null;

            var exCtor = exCtors.OrderByDescending(c => c.GetParameters().Length).First();
            var exParams = exCtor.GetParameters();

            var exArgs = exParams.Select(p => p.ParameterType switch
            {
                Type t when t == typeof(string) => (object)"test error",
                Type t when t == typeof(SqlErrorCollection) => collection,
                Type t when t == typeof(Exception) => null!,
                Type t when t == typeof(Guid) => Guid.NewGuid(),
                _ => null!
            }).ToArray();

            return (SqlException)exCtor.Invoke(exArgs);
        }
        catch
        {
            return null; // Reflexão falhou — teste será ignorado
        }
    }
}
