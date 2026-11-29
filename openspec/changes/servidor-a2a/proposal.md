# Proposal: Servidor A2A para o orquestrador

> **Estado:** especificação aprovada por Kaio Macedo em 2026-10-29 (roteiro, mudança 13; PR #4) e revista em 2026-11-05 com as skills de integração. Kaio Macedo pediu a implementação, aprovou a emenda v2.0.0 da constitution (PR #8) e decidiu protocolo, rede e autenticação em 2026-11-05.

## Why

O Agente-ECF é um dos agentes do orquestrador, que o aciona por A2A (constitution, 1.1). As skills `orquestrador-a2a-contrato`, `orquestrador-a2a-implementacao` e `orquestrador-cors-rest-a2a` padronizaram essa integração para todos os agentes: protocolo, contrato de negócio, cartão, CORS e conectividade. Fazer a integração primeiro, como esqueleto, permite que o orquestrador alcance o agente desde já e que as próximas mudanças preencham a análise sem alterar o contrato.

## What Changes

- Publica o cartão do agente em `/.well-known/agent-card.json`, com a skill `analisar_documentos`.
- Atende `SendMessage`, `GetTask` e `CancelTask` no endpoint `/a2a` (A2A v1.0, JSON-RPC).
- Recebe `SolicitacaoAnaliseOrquestrador` e devolve `ResultadoAnaliseOrquestrador`, com validação, correlação e erros controlados.
- Enquanto a análise não existir, responde com status `parcial`, declara as validações não realizadas e registra tamanho e hash de cada documento. Nunca declara conformidade.
- Configura CORS com a política `OrquestradorBrowser` e o arquivo `compose.yaml` para a rede `orquestrador_network`.
- Aceita o orquestrador sem credencial: a integração não usa token (SQ-12).

## Capabilities

### New Capabilities
- `integracao/servidor-a2a`: exposição do Agente-ECF a outros agentes, a começar pelo orquestrador, pelo protocolo A2A.
- `integracao/contrato-orquestrador`: contrato do orquestrador v1.0, validação, correlação e tratamento de erros.
- `integracao/cors`: origens de navegador autorizadas e independência das chamadas entre servidores.

### Modified Capabilities
- Nenhuma.

## Esclarecimentos

| ID | Pergunta | Resposta | Fonte ou responsável | Data | Bloqueante |
| --- | --- | --- | --- | --- | --- |
| E01 | Qual versão do protocolo A2A e qual SDK o orquestrador usa? | A2A v1.0 com JSON-RPC, padronizado por Kaio Macedo. O servidor usa o SDK oficial `A2A.AspNetCore` 1.0.0-preview4. | Kaio Macedo | 2026-11-05 | Não |
| E02 | Quais capacidades expor no início: só analisar e consultar, ou também conversar (DP-16)? | Só a skill `analisar_documentos`, com o resultado na própria resposta. Sem consulta nem conversa. | `orquestrador-a2a-implementacao`, RF01 | 2026-11-05 | Não |
| E03 | O orquestrador precisa de streaming ou notificações de andamento? | Não: `streaming` e `pushNotifications` são `false` no cartão do perfil de referência. | `orquestrador-a2a-contrato`, exemplos | 2026-11-05 | Não |
| E04 | Que cabeçalho de correlação o orquestrador envia (pendência E06 da fundação)? | O contrato correlaciona por `idExecucao` e `idSolicitacao`; a skill pede propagar `traceId` e request ID em cabeçalhos, sem fixar o nome. O serviço mantém `X-Correlation-Id` e registra os dois identificadores. | `orquestrador-a2a-implementacao` | 2026-11-05 | Não |
| E05 | O cliente do orquestrador fala v0.3? O projeto de referência referencia `Microsoft.Agents.AI.A2A` 1.27.0-preview, que traz o SDK `A2A` 1.0.0-preview3 (protocolo v1.0), e a skill fixava v0.3.x. | Padronizar em v1.0, compatível com o pacote do orquestrador. | Kaio Macedo | 2026-11-05 | Não |
| E06 | Há frontend do orquestrador que chame o agente pelo navegador? | Não encontrado no projeto de referência. `Cors:AllowedOrigins` fica vazio até existir uma origem real. | Kaio Macedo confirma | 2026-11-05 | Não |
| E07 | Qual o limite de tamanho dos documentos e o que o Vercel aceita no corpo da requisição? | Limite configurável, com padrão de 10 MiB até DP-05 ser resolvida na mudança 07. Medido em produção em 2026-11-05: o Vercel aceitou corpo de 4,4 MB e recusou o de 4,6 MB com HTTP 413 (`FUNCTION_PAYLOAD_TOO_LARGE`), antes de chegar ao serviço. | Mudança 07; verificação da tarefa 7.3 | 2026-11-05 | Não para o esqueleto; sim para arquivos reais |
| E08 | Em que rede o orquestrador alcança o agente? A skill usa `agentes-network`; o compose de projeto de referência usa `orquestrador_network`, e a API dela roda fora dele. | `orquestrador_network`, cujo nome real no Docker é `orquestrador_network`. | Kaio Macedo | 2026-11-05 | Não |
| E09 | Como a organização chega, se o contrato não tem esse campo? | Valor padrão configurado (mudança 03, E07), até haver necessidade de isolar clientes. | Kaio Macedo | 2026-11-05 | Não |
| E10 | Que perfil A2A o orquestrador usa? | A2A 0.3.0, JSON-RPC 2.0, `message/send`, `tasks/get` e `tasks/cancel`, com o cartão em 0.3.0 (skill `orquestrador-a2a-autenticacao` e código do orquestrador, inspecionados em 2026-11-10). Kaio Macedo decidiu seguir a skill: o agente atende 0.3.0 e v1.0 no mesmo endpoint. | Kaio Macedo | 2026-11-10 | Não |
| E11 | Como o orquestrador se autentica no agente? | Chave Bearer compartilhada, na variável `A2A_TOKEN`, no cartão e no RPC. Kaio Macedo cadastra o valor no Vercel (SQ-03); o repositório só tem o nome da variável. | Kaio Macedo | 2026-11-10 | Não |
| E12 | Como o agente entra no catálogo do orquestrador? | Quem mantém o orquestrador inclui o objeto de cadastro de `docs/contratos/orquestrador-a2a.md` em `A2A:Agents`; a chave não registra o agente sozinha. Resolvida: em 2026-11-12, o orquestrador chamou o agente com pergunta e com ECF sintética. | Kaio Macedo, com quem mantém o orquestrador | 2026-11-10 | Não (resolvida em 2026-11-12) |

## Fontes oficiais

| Documento | Emissor | Versão | Localização |
| --- | --- | --- | --- |
| [Especificação A2A](https://a2a-protocol.org/v1.0.0/specification/) | Projeto A2A | 1.0 | Seção 3 (operações), 4 (dados), 8 (cartão) e 9 (JSON-RPC) |
| Contrato do orquestrador | Pacote de integração do orquestrador | 1.0 | `docs/contratos/orquestrador-a2a.md` |

Sem regras de domínio fiscal.

## Princípios, decisões e dependências

- **Princípios:** P03, P05, P07, P08, P10, P13, P16, P19; RA-07; GD-01, GD-06; SQ-04, SQ-05, SQ-07, SQ-12, SQ-13.
- **Decisões pendentes:** resolve DP-16 no arquivamento (autenticação do A2A fica em DP-09, adiada pela SQ-12); DP-05 continua pendente na mudança 07.
- **Depende de:** 01 `fundacao-solucao`. A análise completa chega com as mudanças 03 a 10. A credencial fica adiada (SQ-12; `docs/roteiro.md`).
- **Skills:** `orquestrador-a2a-contrato`, `orquestrador-a2a-implementacao`, `orquestrador-cors-rest-a2a`, `vercel-dotnet-pgvector-atlas`, `testes-agentes-ia`, `github-versionamento`.

## Fora do escopo

- Capacidades não especificadas no cartão do agente.
- Cliente A2A, registry, despacho e agregação: são do orquestrador.
- Cliente A2A do Agente-ECF para chamar outros agentes (RF05).
- Validações da ECF, persistência e análise com LLM (mudanças 03 a 10).
- Autenticação (mudança 02).

## Impact

- Novo pacote `A2A.AspNetCore` na Api.Agente; novos endpoints `/.well-known/agent-card.json` e `/a2a`, públicos enquanto valer a SQ-12.
- Novos arquivos `compose.yaml`, `docs/contratos/orquestrador-a2a.md` e `docs/contratos/agent-card.json`.

## Aprovação

Especificação aprovada por Kaio Macedo em 2026-10-29 (PR #4); revisão e implementação pedidas por ele em 2026-11-05, com as skills de integração.
