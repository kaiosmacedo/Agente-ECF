using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Primitives;

namespace Api.Agente.Infraestrutura.Integracao;

/// <summary>
/// Chave Bearer compartilhada do orquestrador no cartão e no RPC do A2A (REQ-A2A-003, REQ-A2A-010) e no <c>POST /perguntas</c>, que aciona o modelo pago (REQ-CHAVE-004). Sem a chave
/// configurada, essas rotas ficam indisponíveis, nunca abertas. O valor da chave não aparece em log, resposta nem cartão
/// (SQ-03).
/// </summary>
internal sealed partial class AutenticacaoDoOrquestrador(RequestDelegate proximo, IConfiguration configuracao, ILogger<AutenticacaoDoOrquestrador> logger)
{
    /// <summary>Nome da variável, o mesmo que o orquestrador usa como referência da credencial de saída.</summary>
    public const string VariavelDaChave = "A2A_TOKEN";

    private const string Esquema = "Bearer ";

    /// <summary>Rota REST das perguntas, que chama o modelo pago (REQ-CHAVE-004).</summary>
    public const string RotaDasPerguntas = "/perguntas";

    /// <summary>O cartão (também servido em <c>/</c> pelo pacote de compatibilidade), o RPC e as perguntas.</summary>
    public static bool Protegido(PathString caminho) =>
        caminho == "/"
        || caminho.StartsWithSegments(AgenteA2A.Rota)
        || caminho.StartsWithSegments(AgenteA2A.CaminhoDoCartao)
        || caminho.StartsWithSegments(RotaDasPerguntas);

    public async Task InvokeAsync(HttpContext contexto)
    {
        // O preflight de CORS não traz credencial; a política OrquestradorBrowser responde antes (SQ-13).
        if (HttpMethods.IsOptions(contexto.Request.Method))
        {
            await proximo(contexto);
            return;
        }

        var esperada = configuracao[VariavelDaChave];
        if (string.IsNullOrWhiteSpace(esperada))
        {
            LogIndisponivel(logger, contexto.Request.Path);
            await Responder(contexto, StatusCodes.Status503ServiceUnavailable, "integracao_indisponivel", "A integração está indisponível: a credencial do serviço não está configurada.");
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
    /// Um único cabeçalho <c>Bearer</c> com a chave exata, sem normalizar maiúsculas. Os dois lados passam por SHA-256 antes
    /// da comparação em tempo constante, que assim não revela nem o tamanho da chave.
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

    [LoggerMessage(EventId = 210, Level = LogLevel.Warning, Message = "Chamada recusada em {Caminho}: credencial ausente ou inválida")]
    private static partial void LogRecusada(ILogger logger, string caminho);

    [LoggerMessage(EventId = 211, Level = LogLevel.Error, Message = "Integração indisponível em {Caminho}: a variável A2A_TOKEN não está configurada")]
    private static partial void LogIndisponivel(ILogger logger, string caminho);
}
