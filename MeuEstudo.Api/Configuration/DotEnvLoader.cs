namespace MeuEstudo.Api.Configuration;

/// <summary>
/// Carrega o arquivo <c>.env</c> da raiz do repositório quando a API roda em
/// Development, permitindo executá-la pela IDE sem depender de
/// <c>set -a; source .env; set +a</c> no shell. Em Production nada é lido: as
/// variáveis vêm do secret manager da plataforma. Variáveis já definidas no
/// processo sempre têm precedência sobre o arquivo.
/// </summary>
public static class DotEnvLoader
{
    private const string NomeArquivo = ".env";
    private const string AmbienteDesenvolvimento = "Development";
    private const string AmbienteProducao = "Production";

    /// <summary>
    /// Procura o <c>.env</c> a partir do diretório atual e do diretório do
    /// binário (subindo pelos pais) e carrega o primeiro encontrado.
    /// </summary>
    public static void CarregarSeDesenvolvimento()
    {
        if (!EstaEmDesenvolvimento())
            return;

        var caminho = LocalizarArquivo();
        if (caminho is not null)
            Carregar(caminho);
    }

    /// <summary>
    /// Lê o arquivo e define as variáveis de ambiente que ainda não existem no
    /// processo. Linhas em branco, comentários e linhas sem <c>=</c> são ignoradas.
    /// </summary>
    public static void Carregar(string caminho)
    {
        foreach (var linha in File.ReadLines(caminho))
        {
            if (!TentarInterpretar(linha, out var chave, out var valor))
                continue;

            if (Environment.GetEnvironmentVariable(chave) is null)
                Environment.SetEnvironmentVariable(chave, valor);
        }
    }

    private static bool EstaEmDesenvolvimento()
    {
        var ambiente = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
            ?? AmbienteProducao;

        return string.Equals(ambiente, AmbienteDesenvolvimento, StringComparison.OrdinalIgnoreCase);
    }

    private static string? LocalizarArquivo()
    {
        foreach (var inicio in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            for (var diretorio = new DirectoryInfo(inicio);
                 diretorio is not null;
                 diretorio = diretorio.Parent)
            {
                var candidato = Path.Combine(diretorio.FullName, NomeArquivo);
                if (File.Exists(candidato))
                    return candidato;
            }
        }

        return null;
    }

    private static bool TentarInterpretar(string linha, out string chave, out string valor)
    {
        chave = valor = string.Empty;

        var conteudo = linha.Trim();
        if (conteudo.Length == 0 || conteudo.StartsWith('#'))
            return false;

        if (conteudo.StartsWith("export ", StringComparison.Ordinal))
            conteudo = conteudo["export ".Length..].TrimStart();

        var separador = conteudo.IndexOf('=');
        if (separador <= 0)
            return false;

        chave = conteudo[..separador].Trim();
        valor = RemoverAspas(conteudo[(separador + 1)..].Trim());

        return chave.Length > 0;
    }

    private static string RemoverAspas(string valor)
    {
        if (valor.Length < 2)
            return valor;

        var delimitador = valor[0];
        return (delimitador == '\'' || delimitador == '"') && valor[^1] == delimitador
            ? valor[1..^1]
            : valor;
    }
}
