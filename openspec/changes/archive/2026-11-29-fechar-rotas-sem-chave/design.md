# Design: Chave de serviço nas rotas abertas

## Context

A Api.Agente já exige a chave Bearer do A2A no cartão e no RPC, com o middleware `AutenticacaoDoOrquestrador`: comparação em tempo constante, HTTP 401 sem chave válida e HTTP 503 sem chave configurada. A Api.RAG não tinha nenhuma chave. A auditoria de 29/11/2026 mostrou que a produção aceitava `POST /documentos/{id}/desativar` sem chave. O envio de documentos já só existia ligado por configuração (`Ingestao:EndpointHabilitado`), porque aciona provedor pago.

## Decisions

1. **Api.RAG fechada por padrão.** Um middleware `ChaveDoServico`, registrado logo depois da correlação, protege todas as rotas, menos `/health` e `/openapi`. Fechar por padrão evita que uma rota nova nasça aberta. A chave vem de `CHAVE_DO_RAG`, uma variável só, com o mesmo nome nos dois serviços, para o cadastro no Vercel ser simples.
2. **Desativação só por configuração.** A rota que desativa manuais passa para dentro do mesmo `if` do envio. Em produção a flag fica desligada, porque a ingestão roda fora do Vercel (`--ingerir`), e então a rota some, mesmo que a chave vaze.
3. **A mesma regra de comparação.** O `ChaveDoServico` repete a validação do A2A (um único cabeçalho, esquema `Bearer` sem diferenciar maiúsculas, chave exata, SHA-256 dos dois lados e `FixedTimeEquals`). Os serviços não podem se referenciar (P15, REQ-QUALIDADE-004), então a função é repetida, e não compartilhada.
4. **Cliente MCP com a chave.** `ClienteMcpDoManual` lê `CHAVE_DO_RAG` da configuração e envia `Authorization: Bearer` junto com a correlação. Sem a chave configurada, a chamada sai sem o cabeçalho, a Api.RAG responde 503, e o cliente segue a regra de hoje: repete duas vezes e devolve falha técnica, sem quebrar a análise (REQ-CONSULTA-003).
5. **`POST /perguntas` com a chave do A2A.** `AutenticacaoDoOrquestrador.Protegido` passa a incluir `/perguntas`. Assim não nasce um segredo novo na Api.Agente, e o Swagger já ganha o botão de autorizar nessa rota, porque o documento declara o Bearer pelas mesmas rotas protegidas. As mensagens do middleware deixam de citar só o A2A.
6. **Ordem em produção.** Kaio Macedo cadastra `CHAVE_DO_RAG` nos dois projetos do Vercel (Production) antes do merge. O CD publica os dois serviços, e a conferência é feita só lendo: `/health/live` 200, `/consumo` e `/documentos` 401 sem chave e `POST /perguntas` 401 sem chave.

Sem ADR novo: a chave de serviço segue o padrão já aceito do A2A (SQ-12, exceção da chave compartilhada) e não decide a DP-09. Sem pacote novo. Nenhum parâmetro ajustável muda.

## Verificação da constitution

| Princípio | Situação | Evidência ou justificativa |
| --- | --- | --- |
| P01 | Não se aplica | Nenhuma regra fiscal. |
| P02 | Não se aplica | Validadores intocados. |
| P03 | Atende | O fluxo de nove etapas não muda; a consulta ao manual segue igual com a chave. |
| P04 | Não se aplica | Categorias de resultado intocadas. |
| P05 | Não se aplica | Veredito intocado. |
| P06 | Não se aplica | Referências intocadas. |
| P07 | Não se aplica | Sem mudança no LLM. |
| P08 | Não se aplica | Limitações intocadas. |
| P09 | Não se aplica | Revisão humana intocada. |
| P10 | Não se aplica | Conteúdo dos arquivos intocado. |
| P11 | Não se aplica | Recuperação intocada. |
| P12 | Atende | Contrato OpenAPI declara o Bearer em `POST /perguntas`; contrato MCP documenta o cabeçalho. |
| P13 | Não se aplica | Metadados intocados. |
| P14 | Atende | A chave autentica o serviço; a seleção de ferramenta continua sem conceder autorização. |
| P15 | Atende | A chamada entre os serviços segue só por MCP, agora autenticada (RA-03). |
| P16 | Atende | Middleware na infraestrutura de cada serviço; domínio e aplicação intocados. |
| P17 | Atende | Menos chamadas pagas sem controle; o registro de consumo segue igual. |
| P18 | Não se aplica | Sem memória. |
| P19 | Não se aplica | Persistência intocada. |
| P20 | Atende | Mudança validada antes do merge, com tarefas ligadas aos requisitos e cenários testados. |

## Skills

- `testes-agentes-ia`: testes HTTP em memória para cada cenário, sem rede e com dados sintéticos.
- `github-versionamento`: branch `feat/fechar-rotas-sem-chave`, PR com os checks `OpenSpec` e `.NET` e merge pela delegação da seção 6.6.
