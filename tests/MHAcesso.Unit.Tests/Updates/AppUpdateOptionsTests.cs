using comandasXml.Services;

namespace MHControladoras.Unit.Tests.Updates;

/// <summary>
/// Testes unitários para AppUpdateOptions.GetRepositoryUrl().
/// Método puro de construção de URL — sem I/O, sem rede, sem mocks.
/// Cobre: valores padrão, customização, remoção de sufixo .git,
/// RepositoryUrl explícita, trimming de espaços e fallbacks.
/// </summary>
public class AppUpdateOptionsTests
{
    [Fact]
    public void GetRepositoryUrl_ValoresPadrao_RetornaUrlGithubMhAcesso()
    {
        var opts = new AppUpdateOptions();

        var url = opts.GetRepositoryUrl();

        Assert.Equal("https://github.com/marciliorsilva/mh-acesso-releases", url);
    }

    [Fact]
    public void GetRepositoryUrl_OwnerERepoPersonalizados_RetornaUrlCorreta()
    {
        var opts = new AppUpdateOptions { Owner = "minha-org", Repository = "meu-app" };

        var url = opts.GetRepositoryUrl();

        Assert.Equal("https://github.com/minha-org/meu-app", url);
    }

    [Fact]
    public void GetRepositoryUrl_RepoComSufixoGit_SufixoRemovido()
    {
        var opts = new AppUpdateOptions { Owner = "owner", Repository = "repo.git" };

        var url = opts.GetRepositoryUrl();

        Assert.Equal("https://github.com/owner/repo", url);
        Assert.DoesNotContain(".git", url);
    }

    [Fact]
    public void GetRepositoryUrl_RepositoryUrlExplicitaConfigurada_UsaUrlDiretamente()
    {
        var opts = new AppUpdateOptions
        {
            RepositoryUrl = "https://meu-servidor.interno/releases"
        };

        var url = opts.GetRepositoryUrl();

        Assert.Equal("https://meu-servidor.interno/releases", url);
    }

    [Fact]
    public void GetRepositoryUrl_RepositoryUrlExplicitaComSufixoGit_SufixoRemovido()
    {
        var opts = new AppUpdateOptions { RepositoryUrl = "https://github.com/org/repo.git" };

        var url = opts.GetRepositoryUrl();

        Assert.Equal("https://github.com/org/repo", url);
        Assert.DoesNotContain(".git", url);
    }

    [Fact]
    public void GetRepositoryUrl_OwnerVazio_UsaDefaultMarciliorsilva()
    {
        var opts = new AppUpdateOptions { Owner = "", Repository = "meu-app" };

        var url = opts.GetRepositoryUrl();

        Assert.StartsWith("https://github.com/marciliorsilva/", url);
    }

    [Fact]
    public void GetRepositoryUrl_RepoVazio_UsaDefaultMhAcessoReleases()
    {
        var opts = new AppUpdateOptions { Owner = "minha-org", Repository = "" };

        var url = opts.GetRepositoryUrl();

        Assert.EndsWith("/mh-acesso-releases", url);
    }

    [Theory]
    [InlineData("  https://github.com/org/repo  ")]
    [InlineData("https://github.com/org/repo")]
    public void GetRepositoryUrl_RepositoryUrlComEspacos_Trimmed(string repositoryUrl)
    {
        var opts = new AppUpdateOptions { RepositoryUrl = repositoryUrl };

        var url = opts.GetRepositoryUrl();

        Assert.Equal("https://github.com/org/repo", url);
    }

    [Fact]
    public void GetRepositoryUrl_OwnerComEspacos_Trimmed()
    {
        var opts = new AppUpdateOptions { Owner = "  minha-org  ", Repository = "app" };

        var url = opts.GetRepositoryUrl();

        Assert.Contains("/minha-org/", url);
        Assert.DoesNotContain("  ", url);
    }
}
