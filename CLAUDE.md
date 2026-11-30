# Agente-ECF — instruções para agentes

- Este repositório é um portfólio: explica a estrutura e roda o CI. Ele não publica nada e não tem ligação com nenhum serviço no ar nem com outro repositório, em nenhum sentido. Não acrescente workflow de entrega, configuração de hospedagem, script de publicação, endereço, nome de projeto, time ou banco de produção.
- Leia `openspec/constitution.md` antes de especificar, planejar, implementar ou revisar. Ela prevalece sobre qualquer outro artefato do projeto.
- O trabalho segue o fluxo SDD com OpenSpec (`/opsx:new`, `/opsx:continue`, `/opsx:apply`, `/opsx:verify`, `/opsx:archive`). Não implemente funcionalidade sem mudança aprovada (P20).
- Não invente leiautes, registros, regras fiscais, schemas ou critérios de conformidade (P01). Sem fonte oficial, registre o esclarecimento ou a decisão pendente.
- Decisões pendentes estão na seção 9 da constitution e não são requisitos aprovados; as resolvidas ficam em 9.1.
- A primeira versão não tem autenticação de usuário (SQ-12), e a mudança 02 está congelada. As exceções são chaves de serviço, que não identificam usuário: o A2A e o `POST /perguntas` exigem a chave Bearer compartilhada (`A2A_TOKEN`), e a Api.RAG exige `CHAVE_DO_RAG` (mudança `fechar-rotas-sem-chave`). Não exija outra autenticação nas demais mudanças; registre o que ficar adiado em `docs/roteiro.md`. O protocolo é A2A v1.0, com o 0.3.0 no mesmo endpoint, e a rede, `orquestrador_network`.
- Use `/opsx:new` e `/opsx:continue` (um artefato por vez) para que os esclarecimentos venham antes do `design.md`.
- Commits, branches e PRs seguem a skill `github-versionamento` (seção 6.8 da constitution).
- Os planos citam as skills de apoio usadas no desenvolvimento; só `github-versionamento` está em `.claude/skills/`. As demais ficam fora deste repositório, e os nomes servem de registro.
- O merge de PRs está delegado ao assistente (6.6), sempre com os checks `OpenSpec` e `.NET` verdes.
- Em revisões, cite o identificador violado (Pxx, RA-xx, GD-xx, SQ-xx, DoD-xx).
- Escreva artefatos em português; mantenha os cabeçalhos do OpenSpec e as palavras-chave normativas em inglês (MUST/SHALL, MUST NOT/SHALL NOT, MAY), como na constitution.
