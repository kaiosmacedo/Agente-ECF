using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Api.Agente.Aplicacao.Execucoes;
using Api.Agente.Dominio.Execucoes;

namespace Api.Agente.Aplicacao.ContratoOrquestrador;

/// <summary>Requisição do contrato do orquestrador v1.0. Tudo é anulável porque vem de fora e passa pelo validador.</summary>
internal sealed record SolicitacaoAnaliseOrquestrador(
    string? VersaoContrato,
    string? IdExecucao,
    string? IdSolicitacao,
    UsuarioOrquestrador? Usuario,
    string? Pergunta,
    IReadOnlyList<DocumentoOrquestrador>? Documentos,
    ContextoOrquestrador? Contexto);

internal sealed record UsuarioOrquestrador(string? Nome);

internal sealed record DocumentoOrquestrador(string? IdDocumento, string? Nome, string? Tipo, string? Texto);

internal sealed record ContextoOrquestrador(string? Idioma, string? Instrucoes);

/// <summary>Resposta do contrato do orquestrador v1.0, preenchida somente pelo sistema (P13).</summary>
internal sealed record ResultadoAnaliseOrquestrador(
    string VersaoContrato,
    string IdExecucao,
    string IdSolicitacao,
    AgenteOrquestrador Agente,
    string Status,
    string Analise,
    IReadOnlyList<AchadoOrquestrador> Achados,
    IReadOnlyList<string> Observacoes,
    ErroOrquestrador? Erro,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? IdExecucaoAgente = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? RevisaoHumana = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Veredito = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ResumoDosAchados? ResumoAchados = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<ItemNaoVerificado>? NaoVerificados = null);

internal sealed record AgenteOrquestrador(string IdAgente, string Nome);

internal sealed record AchadoOrquestrador(
    string IdAchado,
    string Descricao,
    IReadOnlyList<string> IdDocumentos,
    IReadOnlyList<string> Evidencias,
    string? Severidade,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Categoria = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Origem = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Regra = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Classe = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<RegistroEnvolvido>? Registros = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Orientacao = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] FonteDoAchado? Fonte = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<TrechoConsultado>? TrechosDoManual = null);

internal sealed record ErroOrquestrador(string Codigo, string Mensagem);

/// <summary>Valores fixados pelo contrato do orquestrador v1.0.</summary>
internal static class ContratoOrquestradorV1
{
    public const string Versao = "1.0";

    public const string StatusConcluido = "concluido";
    public const string StatusParcial = "parcial";
    public const string StatusErro = "erro";

    public static AgenteOrquestrador Agente { get; } = new("agente-ecf", "Agente ECF");

    /// <summary>Nomes em camelCase, iguais aos do contrato, sem escapar acentos no texto JSON.</summary>
    public static JsonSerializerOptions Json { get; } = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };
}
