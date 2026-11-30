## 1. Chave e testes

Skill: testes-agentes-ia

- [x] 1.1 Validar este change em modo estrito (P20).
- [x] 1.2 Middleware `ChaveDoServico` na Api.RAG, fechado por padrão, com 401, 503 e sem a chave em log; testes de rota sem chave, chave errada, chave certa e vazamento (REQ-CHAVE-001).
- [x] 1.3 Saúde e documento OpenAPI sem chave; serviço indisponível sem chave configurada; testes (REQ-CHAVE-002).
- [x] 1.4 Desativação só com `Ingestao:EndpointHabilitado`; teste da rota desligada e ajuste do teste de administração, que liga a flag (REQ-CHAVE-003; REQ-BASE-003).
- [x] 1.5 Cliente MCP da Api.Agente com o cabeçalho Bearer; testes com e sem a chave configurada; cliente das duas instâncias com a chave (REQ-CHAVE-001; REQ-CONSULTA-003).
- [x] 1.6 `POST /perguntas` atrás da chave do A2A, com o Bearer no documento OpenAPI; testes de 401, 503 e do documento (REQ-CHAVE-004; REQ-PERGUNTA-008).
- [x] 1.7 Executar formatação, build e testes .NET e conferir que o REST de análises segue sem chave (REQ-CHAVE-001 a 004).

## 2. Documentação e publicação

Skill: github-versionamento

- [x] 2.1 Atualizar `docs/ci-cd.md` (variável `CHAVE_DO_RAG`), `docs/contratos/mcp-buscar-no-manual.md` (cabeçalho Bearer) e `docs/roteiro.md` (prefixo `REQ-CHAVE` e estado) (REQ-CHAVE-001).
- [x] 2.2 Kaio Macedo cadastra `CHAVE_DO_RAG` nos dois projetos do Vercel antes do merge (REQ-CHAVE-001, REQ-CHAVE-002). Cadastrada por ele em 2026-11-29, como Secret no ambiente Production de `agente-ecf-rag` e `agente-ecf-agente`, antes do merge.
- [x] 2.3 Publicar o PR, mesclar só com os checks obrigatórios verdes e conferir em produção, só lendo, a saúde e os 401 sem chave (REQ-CHAVE-001 a 004). PR #71, mesclado pela delegação (6.6) em 2026-11-29 (`2d8539c`), com os checks `OpenSpec` e `.NET` verdes; a primeira execução falhou no teste REQ-CONFIG-002, que passou a aceitar o motivo da falha também pelo log. Publicado em produção no mesmo dia. Conferido sem chave em 2026-11-29: `GET /consumo`, `GET /documentos`, `POST /documentos/{id}/desativar` e `POST /perguntas` com 401, `POST /mcp` com 401 e `WWW-Authenticate: Bearer`, e `/health/live` com 200 nos dois serviços. Ponta a ponta, sem chave: `POST /analises` com a ECF sintética `01-valor-fora-da-lista.txt` teve a etapa 5 concluída, o que mostra a chave no MCP. Até a publicação, regras temporárias no Firewall do Vercel bloquearam as três rotas; depois foram desligadas.
- [x] 2.4 Atualizar a documentação do projeto com o estado entregue (DoD-18). Roteiro e documentação do projeto atualizados em 2026-11-29.

## 3. Definition of Done

- [x] 3.1 Conferir a Definition of Done da seção 7 da constitution (DoD-01 a DoD-21) e arquivar a mudança com `openspec archive fechar-rotas-sem-chave --yes` depois da conferência em produção. Conferida em 2026-11-29: DoD-01 a 04 (spec com cenários, sem esclarecimento bloqueante, design com a verificação da constitution, tarefas ligadas aos requisitos); DoD-05 (testes de arquitetura aprovados); DoD-07 (OpenAPI e contrato MCP atualizados); DoD-08 (chaves só em variável); DoD-09, 10 e 14 (cada cenário com teste, CI verde); DoD-13 (`openspec validate --strict`); DoD-15 (chave fora de logs e respostas, testado); DoD-17 (só dados sintéticos); DoD-18 (documentação); DoD-19 (sem desvio); DoD-20 (revisão pela delegação, registrada no PR); DoD-21 (este arquivamento). Não se aplicam: DoD-06, 11, 12 e 16.
