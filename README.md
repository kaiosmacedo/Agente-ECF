# Agente-ECF

*[Read in English](README.en.md)*

Agente de IA que confere arquivos da **Escrituração Contábil Fiscal (ECF)** do SPED. Ele reconhece o arquivo, identifica o leiaute e valida a estrutura registro a registro contra o manual oficial. Depois, devolve um veredito com o que corrigir, com evidências e com a página do manual de cada regra. Também responde perguntas sobre a ECF só com os trechos dos manuais oficiais, citando a fonte e sem declarar conformidade.

> Projeto de portfólio de Kaio Macedo, da área contábil e fiscal. Todos os dados do repositório são sintéticos: as ECF de teste usam o CNPJ e o CPF de exemplo dos manuais.

## Demonstração ao vivo

<p align="center">
  <a href="https://agente-ecf-agente.vercel.app/swagger">
    <img src="assets/agente-ecf.png" alt="A ECF entra no agente pelo REST ou pelo A2A; o agente busca os manuais oficiais por MCP (RAG com PgVector) e responde HTTP 201 com o veredito recusado, o achado EST-CAMPO-006 na linha 1 e a página do manual, 63" width="100%" />
  </a>
</p>

A API está no ar, e a análise abre sem chave. Abra o [Swagger](https://agente-ecf-agente.vercel.app/swagger), escolha `POST /analises` → `Try it out` e envie a ECF sintética [`01-valor-fora-da-lista.txt`](tests/Api.Agente.Tests/Dados/ecf/gabarito/01-valor-fora-da-lista.txt). Em cerca de cinco segundos vem a resposta da imagem: HTTP 201, veredito `recusado`, o achado `EST-CAMPO-006` na linha 1 e a página do manual que o fundamenta. Os outros exemplos e os resultados esperados estão em [docs/demonstracao-ecf.md](docs/demonstracao-ecf.md).

> A demonstração é pública e guarda as análises que recebe: envie só arquivos sintéticos. O `POST /perguntas` e o A2A pedem chave e ficam fora dela.

## O que ele faz

- **Recepção e leiaute:** recebe a ECF pelo REST (`POST /analises`) ou pelo A2A, reconhece o arquivo, identifica a versão do leiaute e recusa o que não é ECF.
- **Validação estrutural do leiaute 12:** confere registro, campo, tipo, tamanho, lista de valores, hierarquia, ocorrência e as contagens de encerramento, com um catálogo gerado a partir do manual (`docs/catalogo/`). Com erro impeditivo, o veredito é `recusado`, com o que corrigir. Sem ele, o veredito é `parcial`, e a resposta declara o que não foi verificado.
- **Classificação e veredito:** separa as regras em impeditivas, graves e em observação, com critérios rastreáveis (`docs/classificacao-das-regras.md`).
- **Consulta ao manual (RAG):** os manuais dos leiautes 7 a 12 ficam numa base PostgreSQL com PgVector, e o agente busca os trechos por MCP.
- **Perguntas sobre a ECF:** responde só com os trechos dos manuais e cita a página.
- **Integração A2A:** cartão do agente e JSON-RPC nas versões 1.0 e 0.3.0 do protocolo A2A, para ser chamado por um orquestrador de agentes (`docs/contratos/orquestrador-a2a.md`).

## Arquitetura

| Serviço | Papel |
| --- | --- |
| **Api.Agente** | Conduz a análise em nove etapas, expõe o REST (`/analises`, `/perguntas` e o Swagger em `/swagger`) e o A2A (`/.well-known/agent-card.json` e `/a2a`) e registra as execuções no PostgreSQL. |
| **Api.RAG** | Base de conhecimento dos manuais oficiais: ingestão de PDF, trechos e embeddings em PostgreSQL com PgVector, e busca por MCP em `/mcp`. |

Os dois serviços são .NET 10 (ASP.NET Core) em contêiner, no ar no Vercel. A produção é publicada por um pipeline privado, a cada merge e com aprovação do responsável; aqui, o GitHub Actions roda só o CI, e o CD (`cd.yml`) fica desligado. O ADR 0002 registra a decisão original, de publicar pelo GitHub. Têm logs em JSON, correlação por `X-Correlation-Id`, traces e métricas com OpenTelemetry e verificação de saúde. Eles conversam só por MCP, e cada um é dono dos seus dados.

O `POST /perguntas`, o A2A e as rotas da Api.RAG exigem chave Bearer de serviço. Esta versão não tem autenticação de usuário (regra SQ-12 da constitution), por isso os serviços recebem só dados sintéticos ou anonimizados.

## Como o projeto é feito

- **Especificação antes do código, com OpenSpec:** a [constitution](openspec/constitution.md) define os princípios e os critérios obrigatórios. Cada mudança tem proposta, especificação com requisitos e cenários, esclarecimentos, plano técnico e tarefas, todos validados em modo estrito (`openspec/`).
- **Só fontes oficiais:** nenhum leiaute, regra ou critério é inventado (princípio P01). Cada regra cita o manual, a versão e a página (`docs/fontes-oficiais.md`).
- **Decisões registradas:** os ADRs ficam em `docs/adr/`, e o roteiro das mudanças, em `docs/roteiro.md`.
- **Qualidade:** testes xUnit (HTTP em memória, PostgreSQL em contêiner, contrato, arquitetura e logs), formatação e avisos tratados como erro, e CI no GitHub Actions com os checks `OpenSpec` e `.NET`.

## Estrutura

| Caminho | Conteúdo |
| --- | --- |
| `src/Api.Agente/`, `src/Api.RAG/` | Serviços ASP.NET Core (.NET 10), um projeto por serviço, com as pastas `Endpoints`, `Aplicacao`, `Dominio` e `Infraestrutura` (ADR 0001). Cada um tem `Dockerfile` e `vercel.json`. |
| `tests/Api.Agente.Tests/`, `tests/Api.RAG.Tests/` | Testes xUnit: HTTP em memória, PostgreSQL em contêiner, logs, configuração e regras de arquitetura. |
| `openspec/constitution.md` | Princípios, restrições e critérios obrigatórios: a fonte normativa do projeto. |
| `openspec/specs/`, `openspec/changes/` | Especificações vigentes, por capacidade, e as mudanças (as concluídas ficam em `changes/archive/`). |
| `docs/roteiro.md` | Roteiro das mudanças: ordem, dependências, decisões pendentes e prefixos de requisito. |
| `docs/adr/` | Decisões arquiteturais. |
| `docs/catalogo/`, `docs/fontes-oficiais.md`, `docs/fontes/` | Catálogo do leiaute 12 e as fontes oficiais da ECF, com versão e hash de cada arquivo. |
| `docs/classificacao-das-regras.md`, `docs/pesquisa/` | Critérios de gravidade e a pesquisa que os fundamenta. |
| `docs/avaliacao/` | Perguntas e resultados da avaliação da recuperação e das respostas. |
| `docs/contratos/` | Contratos: A2A, resultado da análise, ferramenta MCP e cartão do agente. |
| `docs/ci-cd.md` | CI, configuração do Vercel e rollback. O CD pelo GitHub descrito ali está desligado. |
| `.github/` | CI (`workflows/ci.yml`), CD (`workflows/cd.yml`, desligado por padrão no repositório público), teste de contêineres, modelo de PR e Dependabot. |
| `compose.yaml` | Api.Agente com o banco local das execuções, na rede `orquestrador_network`. |
| `.claude/` | Comandos e skills do OpenSpec e as skills `github-versionamento` e `vercel-dotnet-pgvector-atlas`. |

## Build e testes

Requer o SDK do .NET 10 e o Docker, usado pelos testes de banco. Na raiz:

```bash
dotnet build Agente-ECF.slnx -c Release
```

```bash
dotnet test --solution Agente-ECF.slnx -c Release
```

A Api.Agente precisa de um banco. Por isso, o jeito mais simples de executá-la é o compose, que sobe o PostgreSQL local e aplica as migrações. Ela fica em `http://localhost:8085`:

```bash
docker compose up --build agente-ecf
```

Para analisar uma ECF, envie o arquivo em `POST /analises`, em `multipart/form-data`, na parte `arquivo`. O resultado fica em `GET /analises/{id}` (`docs/contratos/envelope-resultado.md`). A API REST está descrita em `/openapi/v1.json`, e a página do Swagger fica em `/swagger`. Para testar pelo Swagger, abra `POST /analises`, clique em `Try it out`, escolha a ECF no campo **arquivo** e execute. Os exemplos sintéticos e os resultados esperados estão em [docs/demonstracao-ecf.md](docs/demonstracao-ecf.md).

Com `dotnet run`, a Api.Agente escuta em `http://localhost:8080`, desde que `ConnectionStrings__Execucoes` esteja definida, e a Api.RAG escuta em `http://localhost:8081` (perfil local). Em contêiner, a porta vem de `PORT`, com 8080 como padrão. Os outros comandos de verificação estão em `docs/ci-cd.md`.

## Fluxo de trabalho

constitution → especificação → esclarecimentos → plano técnico → tarefas → implementação → validação

```bash
openspec list
```

No Claude Code, uma mudança começa com `/opsx:new <id>` e avança um artefato por vez com `/opsx:continue`, para os esclarecimentos virem antes do plano técnico. A implementação usa `/opsx:apply`, a conferência usa `/opsx:verify`, e o encerramento, `/opsx:archive`. Cada mudança tem a sua branch `feat/<id>` e entra na `main` por PR. Antes de concluir, valide os artefatos:

```bash
openspec validate --strict
```
