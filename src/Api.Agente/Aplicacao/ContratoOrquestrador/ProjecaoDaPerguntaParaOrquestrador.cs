using Api.Agente.Aplicacao.Perguntas;

namespace Api.Agente.Aplicacao.ContratoOrquestrador;

/// <summary>
/// Projeta a resposta de uma pergunta no contrato do orquestrador v1.0, sem campo novo (RA-07; mudança 17, D7): a resposta vai em
/// <c>analise</c>, as fontes e as observações em <c>observacoes</c>, e <c>achados</c> vai vazio.
/// </summary>
internal static class ProjecaoDaPerguntaParaOrquestrador
{
    public static ResultadoAnaliseOrquestrador Projetar(SolicitacaoAnaliseOrquestrador solicitacao, RespostaDaPergunta resposta) => new(
        ContratoOrquestradorV1.Versao,
        solicitacao.IdExecucao!,
        solicitacao.IdSolicitacao!,
        ContratoOrquestradorV1.Agente,
        resposta.Status,
        resposta.Resposta,
        [],
        resposta.Observacoes,
        resposta.Erro is { } erro ? new ErroOrquestrador(erro.Codigo, erro.Mensagem) : null,
        resposta.IdPergunta.ToString());
}
