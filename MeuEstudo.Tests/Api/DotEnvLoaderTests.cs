using MeuEstudo.Api.Configuration;

namespace MeuEstudo.Tests.Api;

public sealed class DotEnvLoaderTests : IDisposable
{
    private readonly string _diretorio =
        Path.Combine(Path.GetTempPath(), $"dotenv-{Guid.NewGuid():N}");

    private readonly List<string> _variaveis = [];

    public DotEnvLoaderTests()
    {
        Directory.CreateDirectory(_diretorio);
    }

    public void Dispose()
    {
        foreach (var variavel in _variaveis)
            Environment.SetEnvironmentVariable(variavel, null);

        Directory.Delete(_diretorio, recursive: true);
    }

    private string CriarArquivo(params string[] linhas)
    {
        var caminho = Path.Combine(_diretorio, ".env");
        File.WriteAllLines(caminho, linhas);
        return caminho;
    }

    private string NomeUnico()
    {
        var nome = $"MEUESTUDO_TESTE_{Guid.NewGuid():N}".ToUpperInvariant();
        _variaveis.Add(nome);
        return nome;
    }

    [Fact]
    public void Carregar_DefineVariaveisDoArquivo()
    {
        var chave = NomeUnico();
        var caminho = CriarArquivo($"{chave}=valor-de-teste");

        DotEnvLoader.Carregar(caminho);

        Assert.Equal("valor-de-teste", Environment.GetEnvironmentVariable(chave));
    }

    [Fact]
    public void Carregar_RemoveAspasESpacesExternos()
    {
        var comAspasSimples = NomeUnico();
        var comAspasDuplas = NomeUnico();
        var caminho = CriarArquivo(
            $"{comAspasSimples}='valor com espacos'",
            $"{comAspasDuplas}=\"outro valor\"");

        DotEnvLoader.Carregar(caminho);

        Assert.Equal("valor com espacos", Environment.GetEnvironmentVariable(comAspasSimples));
        Assert.Equal("outro valor", Environment.GetEnvironmentVariable(comAspasDuplas));
    }

    [Fact]
    public void Carregar_NaoSobrescreveVariavelJaDefinida()
    {
        var chave = NomeUnico();
        Environment.SetEnvironmentVariable(chave, "valor-real-do-ambiente");
        var caminho = CriarArquivo($"{chave}=valor-do-arquivo");

        DotEnvLoader.Carregar(caminho);

        Assert.Equal("valor-real-do-ambiente", Environment.GetEnvironmentVariable(chave));
    }

    [Fact]
    public void Carregar_IgnoraComentariosLinhasVaziasEInvalidas()
    {
        var chave = NomeUnico();
        var caminho = CriarArquivo(
            "# comentario",
            "",
            "   ",
            "linha-sem-sinal-de-igual",
            $"  export {chave}  =  valor-apos-export  ");

        DotEnvLoader.Carregar(caminho);

        Assert.Equal("valor-apos-export", Environment.GetEnvironmentVariable(chave));
        Assert.Null(Environment.GetEnvironmentVariable("linha-sem-sinal-de-igual"));
        Assert.Null(Environment.GetEnvironmentVariable("# comentario"));
    }
}
