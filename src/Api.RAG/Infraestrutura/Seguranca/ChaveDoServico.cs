using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Primitives;

namespace Api.RAG.Infraestrutura.Seguranca;

/// <summary>
/// Chave Bearer do serviço em todas as rotas da Api.RAG, menos a saúde e o documento OpenAPI (mudança
/// <c>fechar-rotas-sem-chave</c>, REQ-CHAVE-001 e REQ-CHAVE-002). Sem a chave configurada, as rotas ficam
/// indisponíveis, nunca abertas. O valor da chave não aparece em log nem em resposta (SQ-03).
/// </summary>
internal sealed partial class ChaveDoServico(RequestDelegate proximo, IConfiguration configuracao, ILogger<ChaveDoServico> logger)
{
    /// <summary>Variável com a chave; o agente lê a mesma para chamar o <c>/mcp</c>.</summary>
    public const string VariavelDaChave = "CHAVE_DO_RAG";

    private const string Esquema = "Bearer ";

    /// <summary>Só a saúde, que não expõe dados (saude-servicos), e o documento OpenAPI ficam sem chave.</summary>
    public static bool Livre(PathString caminho) =>
        caminho.StartsWithSegments("/health") || caminho.StartsWithSegments("/openapi");

    public async Task InvokeAsync(HttpContext contexto)
    {
        var esperada = configuracao[VariavelDaChave];
        if (string.IsNullOrWhiteSpace(esperada))
        {
            LogIndisponivel(logger, contexto.Request.Path);
            await Responder(contexto, StatusCodes.Status503ServiceUnavailable, "servico_indisponivel", "O serviço está indisponível: a credencial do serviço não está configurada.");
            return;
        }

        if (!Valida(contexto.Request.Headers.Authorization, esperada))
        {
            LogRecusada(logger, contexto.Request.Path);
            contexto.Response.Headers.WWWAuthenticate = "Bearer";
            await Responder(contexto, StatusCodes.Status401Unauthorized, "nao_autorizado", "Credencial ausente ou inválida.");
            return;
        }

        await proximo(contexto);
    }

    /// <summary>
    /// Um único cabeçalho <c>Bearer</c> com a chave exata. Os dois lados passam por SHA-256 antes da comparação em tempo
    /// constante, que assim não revela nem o tamanho da chave (a mesma regra do A2A do agente).
    /// </summary>
    public static bool Valida(StringValues cabecalhos, string esperada)
    {
        if (cabecalhos.Count != 1 || cabecalhos[0] is not { } valor || !valor.StartsWith(Esquema, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var recebida = valor[Esquema.Length..];
        return recebida.Length > 0 && CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(recebida)),
            SHA256.HashData(Encoding.UTF8.GetBytes(esperada)));
    }

    private static Task Responder(HttpContext contexto, int status, string codigo, string mensagem)
    {
        contexto.Response.StatusCode = status;
        contexto.Response.ContentType = "application/json; charset=utf-8";
        return contexto.Response.WriteAsync(JsonSerializer.Serialize(new { erro = new { codigo, mensagem } }));
    }

    [LoggerMessage(EventId = 40, Level = LogLevel.Warning, Message = "Chamada recusada em {Caminho}: credencial ausente ou inválida")]
    private static partial void LogRecusada(ILogger logger, string caminho);

    [LoggerMessage(EventId = 41, Level = LogLevel.Error, Message = "Serviço indisponível em {Caminho}: a variável CHAVE_DO_RAG não está configurada")]
    private static partial void LogIndisponivel(ILogger logger, string caminho);
}

/// <summary>Registro do middleware da chave.</summary>
internal static class RegistroDaChave
{
    public static WebApplication UsarChaveDoServico(this WebApplication app)
    {
        app.UseWhen(contexto => !ChaveDoServico.Livre(contexto.Request.Path), ramo => ramo.UseMiddleware<ChaveDoServico>());
        return app;
    }
}
