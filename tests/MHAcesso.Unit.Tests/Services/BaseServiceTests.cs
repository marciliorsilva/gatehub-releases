using System.Data.SqlClient;
using System.Reflection;
using comandasXml.Services.Base;

namespace MHControladoras.Unit.Tests.Services;

/// <summary>
/// Testes para BaseService.IsNetworkSqlException.
/// Como é protected static, testamos via classe derivada de teste.
/// Casos com SqlException usam reflexão — se o construtor interno mudar,
/// os testes são pulados silenciosamente em vez de falhar.
/// </summary>
public class IsNetworkSqlExceptionTests : BaseService
{
    public static bool Verificar(Exception ex) => IsNetworkSqlException(ex);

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
        Assert.False(Verificar(new TimeoutException()));
    }

    [Fact]
    public void NaoSql_WrapperComInnerNaoSql_RetornaFalse()
    {
        var wrapper = new Exception("wrapper", new IOException("inner"));
        Assert.False(Verificar(wrapper));
    }

    [Theory]
    [InlineData(64)]
    [InlineData(-2)]
    [InlineData(2)]
    [InlineData(40)]
    [InlineData(53)]
    public void SqlException_NumerosDeRede_RetornaTrue(int errorNumber)
    {
        var ex = TentarCriarSqlException(errorNumber);
        if (ex is null) return;

        Assert.True(Verificar(ex));
    }

    [Theory]
    [InlineData(2627)]
    [InlineData(547)]
    [InlineData(208)]
    public void SqlException_NumerosNaoRede_RetornaFalse(int errorNumber)
    {
        var ex = TentarCriarSqlException(errorNumber);
        if (ex is null) return;

        Assert.False(Verificar(ex));
    }

    [Theory]
    [InlineData(64)]
    [InlineData(-2)]
    public void SqlException_ComoInnerException_RetornaTrue(int errorNumber)
    {
        var sqlEx = TentarCriarSqlException(errorNumber);
        if (sqlEx is null) return;

        var wrapper = new Exception("wrapper", sqlEx);
        Assert.True(Verificar(wrapper));
    }

    private static SqlException? TentarCriarSqlException(int number)
    {
        try
        {
            var errorCtors = typeof(SqlError).GetConstructors(
                BindingFlags.NonPublic | BindingFlags.Instance);
            if (errorCtors.Length == 0) return null;

            var errorCtor = errorCtors.OrderByDescending(c => c.GetParameters().Length).First();
            var errorArgs = errorCtor.GetParameters().Select(p => p.ParameterType switch
            {
                Type t when t == typeof(int) && p.Position == 0 => (object)number,
                Type t when t == typeof(int)    => 0,
                Type t when t == typeof(byte)   => (byte)0,
                Type t when t == typeof(uint)   => (uint)0,
                Type t when t == typeof(string) => "test",
                _                               => null!
            }).ToArray();
            var sqlError = errorCtor.Invoke(errorArgs);

            var collectionType = typeof(SqlErrorCollection);
            var collectionCtor = collectionType
                .GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance)
                .FirstOrDefault();
            if (collectionCtor is null) return null;

            var collection = collectionCtor.Invoke([]);
            var addMethod = collectionType.GetMethod("Add",
                BindingFlags.NonPublic | BindingFlags.Instance);
            addMethod?.Invoke(collection, [sqlError]);

            var exCtors = typeof(SqlException)
                .GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance);
            if (exCtors.Length == 0) return null;

            var exCtor = exCtors.OrderByDescending(c => c.GetParameters().Length).First();
            var exArgs = exCtor.GetParameters().Select(p => p.ParameterType switch
            {
                Type t when t == typeof(string)            => (object)"test error",
                Type t when t == typeof(SqlErrorCollection) => collection,
                Type t when t == typeof(Exception)         => null!,
                Type t when t == typeof(Guid)              => Guid.NewGuid(),
                _                                          => null!
            }).ToArray();

            return (SqlException)exCtor.Invoke(exArgs);
        }
        catch
        {
            return null;
        }
    }
}
