# plataforma/chave-de-servico Specification

## Purpose
Fechar com uma chave Bearer de serviço as rotas que mudam ou consultam a base de conhecimento, o MCP, o consumo e as perguntas, sem autenticação de usuário (SQ-12), para que ninguém de fora desligue os manuais ou esgote o limite diário.

## Requirements

### Requirement: REQ-CHAVE-001 Chave do serviço de conhecimento
A Api.RAG SHALL exigir, em todas as rotas menos a saúde e o documento OpenAPI, um único cabeçalho `Authorization: Bearer` com a chave exata lida de `CHAVE_DO_RAG`, comparada em tempo constante, e responder HTTP 401 com `WWW-Authenticate: Bearer` e o código `nao_autorizado` sem ela. A Api.Agente SHALL enviar essa chave na chamada MCP. O valor da chave MUST NOT aparecer em código, logs ou respostas (SQ-03).

#### Scenario: Chamada sem chave
- **WHEN** um cliente chama `GET /consumo`, `GET /documentos`, `POST /documentos/{id}/desativar` ou `POST /mcp` sem o cabeçalho
- **THEN** recebe HTTP 401 com `WWW-Authenticate: Bearer` e o código `nao_autorizado`

#### Scenario: Chave errada
- **WHEN** o cabeçalho traz `Bearer chave-errada`, a chave com outras maiúsculas, outro esquema ou só o valor
- **THEN** recebe HTTP 401

#### Scenario: Chave certa
- **WHEN** um cliente chama `GET /consumo` com a chave configurada
- **THEN** recebe HTTP 200 com os totais

#### Scenario: Agente chama o MCP com a chave
- **GIVEN** `CHAVE_DO_RAG` configurada na Api.Agente com o valor sintético `chave-sintetica-de-teste-do-rag`
- **WHEN** a Api.Agente consulta o manual
- **THEN** a chamada MCP chega com `Authorization: Bearer chave-sintetica-de-teste-do-rag`

#### Scenario: A chave não vaza
- **WHEN** chamadas com a chave certa e com `Bearer chave-errada` são feitas
- **THEN** nenhuma resposta nem log contém a chave certa nem a errada

### Requirement: REQ-CHAVE-002 Sem chave configurada, indisponível
Sem `CHAVE_DO_RAG` configurada, ou com o valor em branco, as rotas protegidas da Api.RAG SHALL responder HTTP 503, nunca abertas, e a saúde e o documento OpenAPI SHALL continuar respondendo sem chave.

#### Scenario: Chave ausente no serviço
- **GIVEN** `CHAVE_DO_RAG` vazia ou só com espaços
- **WHEN** um cliente chama `GET /consumo` ou `POST /mcp`
- **THEN** recebe HTTP 503
- **AND** `GET /health/live` responde HTTP 200

#### Scenario: Saúde e documento sem chave
- **WHEN** um cliente sem cabeçalho chama `GET /health/live` ou `GET /openapi/v1.json`
- **THEN** recebe HTTP 200

### Requirement: REQ-CHAVE-003 Desativação só ligada por configuração
A rota `POST /documentos/{id}/desativar` SHALL existir só quando `Ingestao:EndpointHabilitado` for `true`, como o envio de documentos. Desligada, que é o padrão, MUST NOT aparecer no documento OpenAPI.

#### Scenario: Desativação desligada
- **GIVEN** a configuração padrão
- **WHEN** um cliente com a chave chama `POST /documentos/{id}/desativar`
- **THEN** recebe HTTP 404
- **AND** o documento OpenAPI não cita `/desativar`

#### Scenario: Desativação ligada
- **GIVEN** `Ingestao:EndpointHabilitado` igual a `true` e um documento sintético vigente
- **WHEN** um cliente com a chave chama `POST /documentos/{id}/desativar`
- **THEN** recebe HTTP 204, e o documento fica `desativado`, sem ser excluído

### Requirement: REQ-CHAVE-004 Perguntas com a chave do A2A
O `POST /perguntas` da Api.Agente SHALL exigir a mesma chave Bearer do A2A (`A2A_TOKEN`), com as mesmas regras de comparação, HTTP 401 sem chave válida e HTTP 503 sem chave configurada. O documento OpenAPI SHALL declarar o Bearer nessa rota.

#### Scenario: Pergunta sem chave
- **WHEN** um cliente chama `POST /perguntas` sem o cabeçalho ou com `Bearer chave-errada`
- **THEN** recebe HTTP 401 com `WWW-Authenticate: Bearer`

#### Scenario: Pergunta sem chave configurada
- **GIVEN** `A2A_TOKEN` vazia ou só com espaços
- **WHEN** um cliente chama `POST /perguntas`
- **THEN** recebe HTTP 503

#### Scenario: Documento declara o Bearer
- **WHEN** o cliente pede `GET /openapi/v1.json`
- **THEN** a operação `POST /perguntas` tem o requisito de segurança Bearer
- **AND** `POST /analises` continua sem ele
