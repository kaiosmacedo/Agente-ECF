using A2A;
using A2A.AspNetCore;
using Api.Agente.Aplicacao.ContratoOrquestrador;
using Api.Agente.Infraestrutura.Configuracao;
using Api.Agente.Infraestrutura.Observabilidade;
using Api.Agente.Infraestrutura.Perguntas;
using Microsoft.Extensions.Options;

namespace Api.Agente.Infraestrutura.Integracao;

/// <summary>Registro do servidor A2A e do serviço de aplicação que ele usa.</summary>
internal static class ServidorA2A
{
    public static IServiceCollection AdicionarServidorA2A(this IServiceCollection servicos, IConfiguration configuracao)
    {
        servicos.AdicionarOpcoesValidadas<OpcoesA2A>(configuracao, OpcoesA2A.Secao);
        servicos.AddHttpContextAccessor();
        servicos.AddSingleton(TimeProvider.System);
        servicos.AddSingleton<ITaskStore, ArmazemDeTarefas>();

        // O SDK lê as capacidades deste cartão; o endereço real vem das opções validadas, abaixo.
        servicos.AddA2AAgent<AgenteA2A>(AgenteA2A.Cartao(new OpcoesA2A().UrlPublica));
        servicos.AddSingleton(provedor => AgenteA2A.Cartao(
            provedor.GetRequiredService<IOptions<OpcoesA2A>>().Value.UrlPublica,
            provedor.GetService<IOptions<OpcoesDasPerguntas>>()?.Value.Habilitada ?? false));
        return servicos;
    }

    /// <summary>
    /// Bearer do orquestrador só nas rotas do A2A e nas perguntas, depois do CORS, para o preflight passar (REQ-A2A-010;
    /// REQ-CHAVE-004; SQ-13).
    /// </summary>
    public static WebApplication UsarAutenticacaoDoOrquestrador(this WebApplication app)
    {
        app.UseWhen(contexto => AutenticacaoDoOrquestrador.Protegido(contexto.Request.Path), ramo => ramo.UseMiddleware<AutenticacaoDoOrquestrador>());
        return app;
    }
}
