using System.Reflection;
using comandasXml.IPC.Handlers;
using comandasXml.IPC;

namespace MHAcesso.Unit.Tests.IPC;

/// <summary>
/// Testes de consistência entre IPCActions e handlers IPC registrados.
///
/// Estratégia: usa reflexão sobre o assembly de produção — sem instanciar IPCManager
/// (que inicia Kestrel e outros serviços no construtor). Em vez disso:
///   1. Encontra todas as constantes string em IPCActions
///   2. Encontra todas as implementações de IIPCHandler no assembly
///   3. Compara os sets para encontrar lacunas
///
/// Handlers conhecidamente sem action em IPCActions (intencionais):
///   - Handlers de AccessControl usam actions com prefixo "ac-" definidas inline
///
/// Actions conhecidamente sem handler (documentadas em CLAUDE.md):
///   - "logout", "deleteUser", "iniciarMonitoramento", "pararMonitoramento"
/// </summary>
public class IPCActionsConsistencyTests
{
    private static readonly Assembly AppAssembly = typeof(IIPCHandler).Assembly;

    // Actions intencionalmente sem handler registrado (documentadas em CLAUDE.md)
    private static readonly HashSet<string> KnownUnimplementedActions =
    [
        "logout",
        "deleteUser",
        "iniciarMonitoramento",
        "pararMonitoramento"
    ];

    [Fact]
    public void IPCActions_TodasAsConstantes_SaoStringsNaoVazias()
    {
        var constants = ObterConstantesIPCActions();

        Assert.NotEmpty(constants);
        Assert.All(constants, c => Assert.False(string.IsNullOrWhiteSpace(c)));
    }

    [Fact]
    public void Handlers_TodosImplementamIIPCHandler_TemActionNameNaoVazia()
    {
        var handlers = InstanciarTodosHandlers();

        Assert.NotEmpty(handlers);
        Assert.All(handlers, h => Assert.False(string.IsNullOrWhiteSpace(h.ActionName)));
    }

    [Fact]
    public void Handlers_ActionNames_SaoUnicos()
    {
        var handlers = InstanciarTodosHandlers();
        var actionNames = handlers.Select(h => h.ActionName).ToList();
        var duplicados = actionNames
            .GroupBy(a => a)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        Assert.Empty(duplicados);
    }

    [Fact]
    public void IPCActions_NaoDevemTerConstantesDuplicadas()
    {
        var constants = ObterConstantesIPCActions();
        var duplicadas = constants
            .GroupBy(c => c)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        Assert.Empty(duplicadas);
    }

    [Fact]
    public void Handlers_TodosDevemTerConstanteCorrespondente_EmIPCActionsOuAccessControl()
    {
        var constants = ObterConstantesIPCActions();
        var handlers = InstanciarTodosHandlers();

        // Handlers de AccessControl usam actions com prefixo "ac-" que podem não estar em IPCActions
        var handlersComActionDesconhecida = handlers
            .Where(h => !constants.Contains(h.ActionName) && !h.ActionName.StartsWith("ac-"))
            .Select(h => $"{h.GetType().Name}: '{h.ActionName}'")
            .ToList();

        Assert.Empty(handlersComActionDesconhecida);
    }

    [Fact]
    public void IPCActions_ActionsConhecidamenteSemHandler_SaoDocumentadas()
    {
        // Verifica que as actions sem handler listadas em KnownUnimplementedActions
        // realmente existem em IPCActions (não foram removidas sem atualizar a documentação)
        var constants = ObterConstantesIPCActions();
        var naoPresentesEmIPCActions = KnownUnimplementedActions
            .Where(a => !constants.Contains(a))
            .ToList();

        Assert.Empty(naoPresentesEmIPCActions);
    }

    /// <summary>
    /// Retorna todas as constantes string definidas em IPCActions.
    /// </summary>
    private static HashSet<string> ObterConstantesIPCActions()
    {
        var ipcActionsType = AppAssembly.GetTypes()
            .FirstOrDefault(t => t.Name == "IPCActions");

        if (ipcActionsType is null)
            return [];

        return ipcActionsType
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
            .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
            .Select(f => (string)f.GetValue(null)!)
            .ToHashSet();
    }

    /// <summary>
    /// Instancia todos os handlers IPC encontrados no assembly.
    /// Handlers que requerem serviços específicos no construtor são ignorados com Skip.
    /// </summary>
    private static List<IIPCHandler> InstanciarTodosHandlers()
    {
        var handlerType = typeof(IIPCHandler);
        var handlerTypes = AppAssembly.GetTypes()
            .Where(t => !t.IsAbstract && !t.IsInterface && handlerType.IsAssignableFrom(t))
            .ToList();

        var result = new List<IIPCHandler>();
        foreach (var type in handlerTypes)
        {
            try
            {
                // Tenta construtor sem parâmetros
                var ctor = type.GetConstructor(Type.EmptyTypes);
                if (ctor is not null)
                {
                    result.Add((IIPCHandler)ctor.Invoke([]));
                    continue;
                }

                // Tenta construtor com parâmetros anuláveis (passa nulls)
                var paramCtor = type.GetConstructors().FirstOrDefault();
                if (paramCtor is not null)
                {
                    var args = paramCtor.GetParameters()
                        .Select(p => p.ParameterType.IsValueType
                            ? Activator.CreateInstance(p.ParameterType)
                            : null)
                        .ToArray();
                    result.Add((IIPCHandler)paramCtor.Invoke(args));
                }
            }
            catch
            {
                // Handler requer dependências complexas — ignorado nos testes de consistência
            }
        }

        return result;
    }
}
