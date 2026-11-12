using Api.Agente.Endpoints;
using Api.Agente.Infraestrutura.Configuracao;
using Api.Agente.Infraestrutura.Conhecimento;
using Api.Agente.Infraestrutura.Cors;
using Api.Agente.Infraestrutura.Hospedagem;
using Api.Agente.Infraestrutura.Integracao;
using Api.Agente.Infraestrutura.Observabilidade;
using Api.Agente.Infraestrutura.Perguntas;
using Api.Agente.Infraestrutura.Persistencia;
using Api.Agente.Infraestrutura.Recepcao;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls(EnderecoDeEscuta.Resolver(builder.Configuration["PORT"]));
builder.Services.AdicionarOpcoesValidadas<OpcoesObservabilidade>(builder.Configuration, OpcoesObservabilidade.Secao);
builder.AdicionarObservabilidade(IdentidadeServico.De("Api.Agente", typeof(Program).Assembly));
builder.Services.AddHealthChecks();
builder.Services.AdicionarCorsOrquestrador(builder.Configuration);
builder.Services.AdicionarRecepcao(builder.Configuration);
builder.Services.AdicionarServidorA2A(builder.Configuration);
builder.Services.AdicionarPersistencia(builder.Configuration);
builder.Services.AdicionarConsultaAoManual(builder.Configuration);
builder.Services.AdicionarPerguntas(builder.Configuration);
builder.Services.AdicionarDocumentacao();

var app = builder.Build();

// O CD aplica as migrações antes do deploy; o serviço nunca as aplica ao iniciar.
if (args.Contains("--migrar"))
{
    await app.Services.GetRequiredService<Migrador>().AplicarAsync(CancellationToken.None);
    return;
}

app.UseMiddleware<CorrelacaoMiddleware>();
app.UsarCorsOrquestrador();
app.UsarAutenticacaoDoOrquestrador();
app.MapearSaude();
app.MapearA2A();
app.MapearAnalises();
app.MapearPerguntas();
app.UsarDocumentacao();

await app.RunAsync();

/// <summary>Ponto de entrada, exposto para os testes HTTP em memória.</summary>
public partial class Program;
