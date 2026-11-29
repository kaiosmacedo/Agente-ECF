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
- [ ] 2.2 Kaio Macedo cadastra `CHAVE_DO_RAG` nos dois projetos do Vercel antes do merge (REQ-CHAVE-001, REQ-CHAVE-002).
- [ ] 2.3 Publicar o PR, mesclar só com os checks obrigatórios verdes e conferir em produção, só lendo, a saúde e os 401 sem chave (REQ-CHAVE-001 a 004).
- [ ] 2.4 Atualizar a documentação do projeto com o estado entregue (DoD-18).

## 3. Definition of Done

- [ ] 3.1 Conferir a Definition of Done da seção 7 da constitution (DoD-01 a DoD-21) e arquivar a mudança com `openspec archive fechar-rotas-sem-chave --yes` depois da conferência em produção.
