# Agente-ECF

*[Leia em português](README.md)*

An AI agent that checks **ECF (Escrituração Contábil Fiscal)** files, the Brazilian corporate income tax bookkeeping filed through SPED. It recognizes the file, identifies the layout version and validates the structure record by record against the official manual. Then it returns a verdict with what to fix, with evidence and the manual page behind each rule. It also answers questions about the ECF using only passages from the official manuals, citing the source and never declaring compliance.

> Portfolio project by Kaio Macedo, who works in accounting and tax. All data in this repository is synthetic: the test ECF files use the sample CNPJ and CPF from the manuals.

## Live demo

<p align="center">
  <a href="https://agente-ecf-agente.vercel.app/swagger">
    <img src="assets/agente-ecf.png" alt="An ECF file goes into the agent by REST or A2A; the agent searches the official manuals over MCP (RAG on PgVector) and answers HTTP 201 with the verdict recusado, the finding EST-CAMPO-006 on line 1 and the manual page, 63" width="100%" />
  </a>
</p>

The API is live, and the analysis needs no key. Open the [Swagger](https://agente-ecf-agente.vercel.app/swagger), pick `POST /analises` → `Try it out` and send the synthetic ECF [`01-valor-fora-da-lista.txt`](tests/Api.Agente.Tests/Dados/ecf/gabarito/01-valor-fora-da-lista.txt). In about five seconds you get the answer in the picture: HTTP 201, the verdict `recusado` (rejected), the finding `EST-CAMPO-006` on line 1 and the manual page behind it. The other examples and their expected results are in [docs/demonstracao-ecf.md](docs/demonstracao-ecf.md).

> The demo is public and keeps the analyses it receives: send synthetic files only. `POST /perguntas` and A2A require a key and are not part of it.

## What it does

- **Intake and layout:** receives the ECF over REST (`POST /analises`) or A2A, recognizes the file, identifies the layout version and rejects anything that is not an ECF.
- **Structural validation of layout 12:** checks record, field, type, size, value list, hierarchy, occurrence and the closing counts, with a catalog generated from the manual (`docs/catalogo/`). With a blocking error the verdict is `recusado` (rejected), with what to fix. Without one, the verdict is `parcial` (partial), and the answer states what was not checked.
- **Classification and verdict:** sorts the rules into blocking, serious and under observation, with traceable criteria (`docs/classificacao-das-regras.md`).
- **Manual lookup (RAG):** the manuals for layouts 7 to 12 live in a PostgreSQL base with PgVector, and the agent searches the passages over MCP.
- **Questions about the ECF:** answers only with passages from the manuals and cites the page.
- **A2A integration:** agent card and JSON-RPC in versions 1.0 and 0.3.0 of the A2A protocol, so an agent orchestrator can call it (`docs/contratos/orquestrador-a2a.md`).

## Architecture

| Service | Role |
| --- | --- |
| **Api.Agente** | Runs the analysis in nine steps, exposes REST (`/analises`, `/perguntas` and Swagger at `/swagger`) and A2A (`/.well-known/agent-card.json` and `/a2a`) and records each run in PostgreSQL. |
| **Api.RAG** | Knowledge base of the official manuals: PDF ingestion, passages and embeddings in PostgreSQL with PgVector, and search over MCP at `/mcp`. |

Both services are .NET 10 (ASP.NET Core) containers, live on Vercel. Production is published by a private pipeline, on every merge and with the owner's approval; here, GitHub Actions runs only CI, and CD (`cd.yml`) is turned off. ADR 0002 records the original decision to publish from GitHub. They have JSON logs, correlation through `X-Correlation-Id`, traces and metrics with OpenTelemetry and health checks. They talk only over MCP, and each one owns its data.

`POST /perguntas`, A2A and the Api.RAG routes require a service Bearer key. This version has no user authentication (rule SQ-12 of the constitution), so the services only take synthetic or anonymized data.

## How the project is built

- **Specification before code, with OpenSpec:** the [constitution](openspec/constitution.md) sets the principles and the mandatory criteria. Each change has a proposal, a specification with requirements and scenarios, clarifications, a technical plan and tasks, all validated in strict mode (`openspec/`).
- **Official sources only:** no layout, rule or criterion is made up (principle P01). Each rule cites the manual, the version and the page (`docs/fontes-oficiais.md`).
- **Recorded decisions:** ADRs live in `docs/adr/`, and the roadmap of changes in `docs/roteiro.md`.
- **Quality:** xUnit tests (in-memory HTTP, PostgreSQL in a container, contract, architecture and logs), formatting and warnings treated as errors, and CI on GitHub Actions with the `OpenSpec` and `.NET` checks.

The specifications, ADRs and documentation are written in Portuguese.

## Build and tests

Requires the .NET 10 SDK and Docker, which the database tests use. From the root:

```bash
dotnet build Agente-ECF.slnx -c Release
```

```bash
dotnet test --solution Agente-ECF.slnx -c Release
```

Api.Agente needs a database, so the simplest way to run it is the compose file, which starts a local PostgreSQL and applies the migrations. It listens on `http://localhost:8085`:

```bash
docker compose up --build agente-ecf
```

To analyze an ECF, send the file to `POST /analises` as `multipart/form-data`, in the `arquivo` part. The result is at `GET /analises/{id}` (`docs/contratos/envelope-resultado.md`). The REST API is described at `/openapi/v1.json`, with the Swagger page at `/swagger`. The synthetic examples and the expected results are in [docs/demonstracao-ecf.md](docs/demonstracao-ecf.md).

## Workflow

constitution → specification → clarifications → technical plan → tasks → implementation → validation

In Claude Code, a change starts with `/opsx:new <id>` and moves one artifact at a time with `/opsx:continue`. Implementation uses `/opsx:apply`, verification `/opsx:verify` and closing `/opsx:archive`. Each change has its own `feat/<id>` branch and reaches `main` through a PR. Before finishing, validate the artifacts:

```bash
openspec validate --strict
```
