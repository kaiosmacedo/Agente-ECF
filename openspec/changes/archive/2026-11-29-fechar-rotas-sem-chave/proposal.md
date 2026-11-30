# Proposal: Fechar as rotas sem chave

## Why

A auditoria do repositório público de 29/11/2026 achou, em produção, rotas que respondem sem nenhuma chave. `POST /documentos/{id}/desativar` desliga os manuais da base de conhecimento, e `GET /documentos` dá os identificadores: quem ler o código público tira os manuais do ar, e o agente para de responder pela API e pelo A2A. `/mcp` e `/consumo`, na Api.RAG, e `POST /perguntas`, na Api.Agente, que aciona o modelo pago, também abrem sem chave. O limite diário segura o custo, mas quem o esgota deixa o agente sem resposta no dia. Kaio Macedo decidiu, em 29/11/2026, fechar essas rotas agora, com o projeto congelado, e publicar a correção pelo CD.

## What Changes

- Na Api.RAG, todas as rotas, menos a saúde e o documento OpenAPI, passam a exigir a chave Bearer do serviço, lida de `CHAVE_DO_RAG`. Sem a chave configurada, ficam indisponíveis (HTTP 503), nunca abertas.
- A rota que desativa manuais passa a existir só quando ligada por configuração, como o envio de documentos (`Ingestao:EndpointHabilitado`, desligado por padrão).
- A Api.Agente envia a chave `CHAVE_DO_RAG` na chamada MCP ao serviço de conhecimento.
- `POST /perguntas` passa a exigir a mesma chave Bearer do A2A (`A2A_TOKEN`), e o documento OpenAPI declara o Bearer nela.
- Testes de cada cenário e atualização do guia de CI/CD, do contrato MCP e do roteiro.

## Capabilities

### New Capabilities

- `plataforma/chave-de-servico`: chave Bearer de serviço nas rotas que mudam ou consultam a base, no MCP, no consumo e nas perguntas, sem autenticação de usuário.

### Modified Capabilities

- Nenhuma. As specs vigentes dizem que a restrição por perfil entra na mudança 02; a chave de serviço não identifica usuário nem perfil e não muda esses requisitos.

## Esclarecimentos

| ID | Pergunta | Resposta | Fonte ou responsável | Data | Bloqueante |
| --- | --- | --- | --- | --- | --- |
| E01 | Fechar as rotas agora, com o projeto congelado? | Sim, pelo CD do GitHub, que publica no Vercel com os segredos que já existem. | Kaio Macedo | 2026-11-29 | Não |
| E02 | Exigir a chave ou desligar por configuração? | As duas coisas na desativação, que é destrutiva; a chave no restante da Api.RAG e no `POST /perguntas`. | Kaio Macedo (pedido da auditoria) | 2026-11-29 | Não |
| E03 | Qual chave no `POST /perguntas`? | A mesma do A2A (`A2A_TOKEN`), já configurada em produção, para não criar segredo novo na Api.Agente. | Decisão técnica, aceita por Kaio Macedo | 2026-11-29 | Não |
| E04 | Quem cria a chave `CHAVE_DO_RAG` em produção? | Kaio Macedo, nos dois projetos do Vercel, antes do deploy. O valor nunca vai para o repositório nem para a conversa. | Kaio Macedo | 2026-11-29 | Não |

## Fontes oficiais

Sem nova regra fiscal ou contábil. Fontes técnicas: [ASP.NET Core 10, middleware](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/?view=aspnetcore-10.0) e [RFC 6750, Bearer](https://www.rfc-editor.org/rfc/rfc6750), consultadas em 29/11/2026.

## Princípios e dependências

P12, P14, P15, P16 e P20; SQ-01, SQ-03, SQ-09 e SQ-12. A SQ-12 permite (MAY) publicar sem autenticação, então pôr a chave de serviço não exige emenda. Depende das mudanças 04, 05, 06 e 17 já em produção. Nenhuma DP resolvida; DP-09 (autenticação de usuário) segue aberta. Skills: `testes-agentes-ia` e `github-versionamento`.

## Fora do escopo

Autenticação de usuário, perfis e organizações (mudança 02, congelada), `POST /analises` e `GET /analises/{id}` (seção "Autenticação adiada" do roteiro), troca da chave do A2A, regras fiscais e LLM. Somente dados sintéticos nos testes.

## Impact

Middleware novo na Api.RAG, rotas de documentos, cliente MCP da Api.Agente, proteção do `POST /perguntas`, testes, `docs/ci-cd.md`, `docs/contratos/mcp-buscar-no-manual.md` e `docs/roteiro.md`. Variável nova `CHAVE_DO_RAG` nos dois serviços de produção. Sem pacote, banco ou contrato de resposta novos.
