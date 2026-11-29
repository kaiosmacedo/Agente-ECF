using Api.RAG.Aplicacao.Consumo;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Api.RAG.Tests.Infra;

/// <summary>Serviço em memória com captura de logs e ajustes por teste.</summary>
internal sealed class FabricaApi(string? conexaoReal = null) : WebApplicationFactory<Program>
{
    /// <summary>Chave sintética do serviço nos testes; os clientes criados pela fábrica já a enviam (REQ-CHAVE-001).</summary>
    public const string ChaveDeTeste = "chave-sintetica-de-teste-do-rag";

    private readonly List<Action<IWebHostBuilder>> ajustes = [];

    public ProvedorDeLogEmMemoria Logs { get; } = new();

    public FabricaApi Com(Action<IWebHostBuilder> ajuste)
    {
        ajustes.Add(ajuste);
        return this;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Conhecimento", conexaoReal ?? "Host=banco-de-teste-nao-usado");
        builder.UseSetting("CHAVE_DO_RAG", ChaveDeTeste);
        if (conexaoReal is null)
        {
            builder.ConfigureTestServices(servicos => servicos.AddSingleton<IRepositorioDeConsumo>(new RepositorioDeConsumoEmMemoria()));
        }

        builder.ConfigureLogging(logging => logging.AddProvider(Logs));
        foreach (var ajuste in ajustes)
        {
            ajuste(builder);
        }
    }

    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", ChaveDeTeste);
    }
}
