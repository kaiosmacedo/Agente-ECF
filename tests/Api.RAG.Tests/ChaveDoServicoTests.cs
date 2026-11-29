using System.Net;
using Api.RAG.Infraestrutura.Seguranca;
using Api.RAG.Tests.Infra;
using Microsoft.AspNetCore.Hosting;

namespace Api.RAG.Tests;

/// <summary>
/// Chave do serviço em todas as rotas da Api.RAG, menos a saúde e o documento OpenAPI (mudança
/// <c>fechar-rotas-sem-chave</c>, REQ-CHAVE-001 a 003). Sem banco: a recusa acontece antes de qualquer consulta.
/// </summary>
public sealed class ChaveDoServicoTests
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    private static HttpClient SemChave(FabricaApi fabrica)
    {
        var cliente = fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = null;
        return cliente;
    }

    private static async Task<HttpResponseMessage> Enviar(HttpClient cliente, string metodo, string caminho)
    {
        using var pedido = new HttpRequestMessage(new HttpMethod(metodo), new Uri(caminho, UriKind.Relative));
        return await cliente.SendAsync(pedido, Cancelamento);
    }

    public static TheoryData<string, string> RotasProtegidas => new()
    {
        { "GET", "/consumo" },
        { "GET", "/documentos" },
        { "GET", $"/documentos/{Guid.Empty}" },
        { "POST", $"/documentos/{Guid.Empty}/desativar" },
        { "POST", "/mcp" },
    };

    [Theory(DisplayName = "REQ-CHAVE-001 Sem a chave, as rotas da base, do consumo e do MCP respondem 401")]
    [MemberData(nameof(RotasProtegidas))]
    public async Task SemChaveRespondeNaoAutorizado(string metodo, string caminho)
    {
        using var fabrica = new FabricaApi();
        using var cliente = SemChave(fabrica);

        using var resposta = await Enviar(cliente, metodo, caminho);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Contains("Bearer", resposta.Headers.WwwAuthenticate.ToString(), StringComparison.Ordinal);
        Assert.Contains("nao_autorizado", await resposta.Content.ReadAsStringAsync(Cancelamento), StringComparison.Ordinal);
    }

    [Theory(DisplayName = "REQ-CHAVE-001 Só um cabeçalho Bearer com a chave exata vale")]
    [InlineData("Bearer chave-errada")]
    [InlineData("Bearer CHAVE-SINTETICA-DE-TESTE-DO-RAG")]
    [InlineData("Basic chave-sintetica-de-teste-do-rag")]
    [InlineData("chave-sintetica-de-teste-do-rag")]
    [InlineData("Bearer ")]
    public async Task ChaveErrada(string cabecalho)
    {
        using var fabrica = new FabricaApi();
        using var cliente = SemChave(fabrica);
        cliente.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", cabecalho);

        using var resposta = await cliente.GetAsync(new Uri("/consumo", UriKind.Relative), Cancelamento);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact(DisplayName = "REQ-CHAVE-001 Com a chave certa, a consulta de consumo responde")]
    public async Task ChaveCerta()
    {
        using var fabrica = new FabricaApi();

        using var resposta = await fabrica.CreateClient().GetAsync(new Uri("/consumo", UriKind.Relative), Cancelamento);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Theory(DisplayName = "REQ-CHAVE-002 A saúde e o documento OpenAPI seguem sem chave")]
    [InlineData("/health/live")]
    [InlineData("/openapi/v1.json")]
    public async Task RotasLivres(string caminho)
    {
        using var fabrica = new FabricaApi();
        using var cliente = SemChave(fabrica);

        using var resposta = await cliente.GetAsync(new Uri(caminho, UriKind.Relative), Cancelamento);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Theory(DisplayName = "REQ-CHAVE-002 Sem a chave configurada, as rotas ficam indisponíveis, nunca abertas")]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SemChaveConfigurada(string configurada)
    {
        using var fabrica = new FabricaApi().Com(builder => builder.UseSetting(ChaveDoServico.VariavelDaChave, configurada));
        using var cliente = fabrica.CreateClient();

        using var consumo = await cliente.GetAsync(new Uri("/consumo", UriKind.Relative), Cancelamento);
        using var mcp = await Enviar(cliente, "POST", "/mcp");
        using var saude = await cliente.GetAsync(new Uri("/health/live", UriKind.Relative), Cancelamento);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, consumo.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, mcp.StatusCode);
        Assert.Equal(HttpStatusCode.OK, saude.StatusCode);
    }

    [Fact(DisplayName = "REQ-CHAVE-003 Sem ligar por configuração, a rota que desativa manuais não existe, nem com a chave")]
    public async Task DesativarDesligado()
    {
        using var fabrica = new FabricaApi();
        using var cliente = fabrica.CreateClient();

        using var resposta = await Enviar(cliente, "POST", $"/documentos/{Guid.NewGuid()}/desativar");
        var documento = await cliente.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), Cancelamento);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.DoesNotContain("/desativar", documento, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "SQ-03 A chave do serviço não aparece em log nem em resposta")]
    public async Task ChaveNaoVaza()
    {
        using var fabrica = new FabricaApi();
        using var errada = SemChave(fabrica);
        errada.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", "Bearer chave-errada");

        using var recusada = await errada.GetAsync(new Uri("/consumo", UriKind.Relative), Cancelamento);
        var respostas = new[]
        {
            await recusada.Content.ReadAsStringAsync(Cancelamento),
            await fabrica.CreateClient().GetStringAsync(new Uri("/consumo", UriKind.Relative), Cancelamento),
            await fabrica.CreateClient().GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), Cancelamento),
        };

        Assert.DoesNotContain(respostas, corpo => corpo.Contains(FabricaApi.ChaveDeTeste, StringComparison.Ordinal));
        Assert.DoesNotContain(fabrica.Logs.Registros, registro => registro.TextoCompleto.Contains(FabricaApi.ChaveDeTeste, StringComparison.Ordinal));
        Assert.DoesNotContain(fabrica.Logs.Registros, registro => registro.TextoCompleto.Contains("chave-errada", StringComparison.Ordinal));
    }
}
