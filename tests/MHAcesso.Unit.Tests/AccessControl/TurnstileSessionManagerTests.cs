using comandasXml.Services.AccessControl.Lab;

namespace MHControladoras.Unit.Tests.AccessControl;

/// <summary>
/// Testes unitários para TurnstileSessionManager.
///
/// Cenários testáveis sem hardware e sem refatoração de produção:
///   - StopAllAsync com dicionário vazio (retorno imediato)
///   - Construção com e sem BackendProcessor
///
/// Cenários que EXIGEM interface ITurnstileSession (não implementada):
///   - StopAllAsync: uma sessão trava, demais encerram (ver SKIPPED.md #5)
///   - StartAsync: valida parâmetros de IP/porta (requer hardware real ou mock de rede)
/// </summary>
public class TurnstileSessionManagerTests
{
    [Fact]
    public async Task StopAllAsync_SemSessoes_RetornaImediatamenteSemErro()
    {
        var manager = new TurnstileSessionManager();

        // Não deve lançar exceção nem ficar travado
        await manager.StopAllAsync().WaitAsync(TimeSpan.FromSeconds(3));
    }

    [Fact]
    public async Task StopAllAsync_SemSessoes_BackendProcessorNulo_SemErro()
    {
        var manager = new TurnstileSessionManager(backendXmlProcessor: null);

        await manager.StopAllAsync().WaitAsync(TimeSpan.FromSeconds(3));
    }

    [Fact]
    public async Task StopAllAsync_SemSessoes_BackendProcessorConfigurado_SemErro()
    {
        var manager = new TurnstileSessionManager(
            backendXmlProcessor: _ => Task.CompletedTask);

        await manager.StopAllAsync().WaitAsync(TimeSpan.FromSeconds(3));
    }

    [Fact]
    public async Task StopAsync_SessionIdInexistente_NaoLancaExcecao()
    {
        var manager = new TurnstileSessionManager();

        // StopAsync em ID inexistente deve ser no-op silencioso
        await manager.StopAsync("controllerId-inexistente").WaitAsync(TimeSpan.FromSeconds(3));
    }
}
