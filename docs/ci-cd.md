# CI e configuração do Agente-ECF

Integração contínua e configuração dos serviços, conforme a [constitution](../openspec/constitution.md) (SQ-08, SQ-09, SQ-11, seções 6.6 e 6.8) e o ADR [0002](adr/0002-hospedagem-vercel-e-ci-cd.md).

## Situação

Este repositório é um portfólio: explica a estrutura do projeto e roda o CI. Nada daqui é publicado, e não há workflow de entrega, configuração de hospedagem nem script de publicação. A publicação descrita no ADR 0002 é histórica e não faz parte deste repositório.

| Parte | Estado | Onde |
| --- | --- | --- |
| CI de especificação | Ativo | Job `OpenSpec` em `.github/workflows/ci.yml` |
| CI .NET: formatação, build com avisos como erros, testes, pacotes vulneráveis e contêineres | Ativo | Job `.NET` no mesmo workflow |
| Atualização de dependências | Ativo para GitHub Actions, NuGet e imagens Docker | `.github/dependabot.yml` |

## Integração contínua

O workflow `CI` roda em todo PR para a `main`, em push na `main` e sob demanda. Os jobs `OpenSpec` e `.NET` são **checks obrigatórios** da `main`: nenhum merge acontece com check falho ou pendente, inclusive nos merges feitos pelo assistente por delegação (seção 6.6).

| Job | Etapas | Requisitos |
| --- | --- | --- |
| `OpenSpec` | Presença da constitution, leitura do `openspec/config.yaml` e `openspec validate --all --strict`. | REQ-QUALIDADE-001 |
| `.NET` | Restaurar; `dotnet format --verify-no-changes`; build Release com avisos como erros e o SHA na versão; testes (Microsoft Testing Platform); pacotes vulneráveis; para cada serviço, `docker build`, vivacidade em até 30 s na porta 8080 e com `PORT=3000`, logs em JSON com correlação, cartão e `SendMessage` na Api.Agente e listagem dos arquivos da imagem. | REQ-QUALIDADE-001, 002, 003, 004 e 005; REQ-ENTREGA-001, 002 e 003; REQ-OBSERV-002; REQ-A2A-001 e 005 |

- As actions são fixadas por SHA; o Dependabot propõe as atualizações.
- O CI **não chama a OpenAI** (SQ-09).
- O teste dos contêineres está em `.github/scripts/testar-conteineres.sh`.
- Versão do OpenSpec no CI: `1.15.0`, igual à usada localmente. Atualizar as duas juntas.

## Bancos

Cada serviço tem seu banco em PostgreSQL (RA-05, P15): a Api.Agente guarda as execuções (DP-25), e a Api.RAG, o consumo de IA e a base de conhecimento. O serviço não inicia sem a conexão. As migrações são scripts SQL embutidos no serviço, em `Infraestrutura/Persistencia/Migracoes/`, e nunca rodam na inicialização normal: rodam com o argumento `--migrar`, antes de subir a versão nova.

| Serviço | Conexão | Uso |
| --- | --- | --- |
| Api.Agente | `ConnectionStrings__Execucoes` | Serviço, com pool pequeno |
| Api.RAG | `ConnectionStrings__Conhecimento` | Serviço, com pool pequeno |

A migração usa o endereço direto do banco, sem pooling, porque a trava da migração é de sessão. As duas conexões usam o formato do Npgsql, não o `postgresql://`. O serviço recusa a inicialização em outro formato, sem revelar o valor:

```text
Host=<host>;Database=<banco>;Username=<usuario>;Password=<senha>;SSL Mode=VerifyFull;Channel Binding=Require;Maximum Pool Size=5
```

Localmente, o `compose.yaml` sobe a Api.Agente com um PostgreSQL descartável e aplica as migrações antes. Só dados sintéticos ou anonimizados (SQ-12; DP-11 antes de dados reais). Migrações só acrescentam, então a versão anterior do serviço continua funcionando com o banco migrado.

## Consumo de IA

A Api.RAG registra cada chamada ou tentativa a provedores de IA em `consumo_ia`, sem texto, prompt ou credencial (P17). `GET /consumo?de=&ate=&modelo=&idOperacao=` devolve os totais por modelo, em USD, e conta à parte as chamadas com valor desconhecido.

**Tabela de preços:** fica em `Consumo:TabelasDePrecos`, em `appsettings.json`, com versão, início da vigência, fonte e preço por modelo. Quando o preço mudar, acrescente uma versão nova e mantenha as anteriores, porque cada estimativa cita a versão usada. Modelo fora da tabela fica com custo desconhecido, nunca zero. A primeira versão, `2026-11`, foi conferida na [página oficial de preços da OpenAI](https://developers.openai.com/api/docs/pricing) em 2026-11-05.

## Base de conhecimento

A Api.RAG guarda os manuais oficiais em trechos com embeddings (`docs/fontes-oficiais.md`, `docs/fontes/manifesto-rag.json`). A carga não cabe na duração de uma requisição, então roda como um comando da própria Api.RAG, em contêiner, com a chave e a conexão só em variáveis de ambiente e os PDFs e o manifesto montados em `/fontes`:

```bash
docker run --rm -e OpenAI__ApiKey -e ConnectionStrings__Conhecimento -v "$PWD/fontes:/fontes:ro" <imagem-da-api-rag> --ingerir /fontes/manifesto-rag.json --versao leiaute-12
```

Os PDFs vêm dos endereços oficiais do manifesto, e o hash de cada um é conferido antes da carga: se o portal tiver trocado um arquivo, nada é gravado. O `.github/scripts/publicar-fontes.sh` guarda os originais num Release privado. Sem `--versao`, carrega os seis manuais. Rodar de novo não duplica nada; `--reprocessar` refaz o que já estiver na base. `--avaliar <perguntas.json>` mede a recuperação com `docs/avaliacao/perguntas.json`.

**Manual novo:** baixe o arquivo, registre versão, tamanho e hash em `docs/fontes-oficiais.md` e no manifesto e rode a carga. A versão anterior fica como substituída, para auditoria.

**Endpoint:** `POST /documentos` fica desligado por padrão (`Ingestao:EndpointHabilitado`), porque aciona provedor pago (SQ-12). `GET /documentos`, `GET /documentos/{id}` e `POST /documentos/{id}/desativar` não acionam o provedor.

**Chave da OpenAI:** não fica no repositório nem no código: vem da variável de ambiente `OpenAI__ApiKey`. Sem ela, a Api.RAG funciona, mas não gera embeddings nem busca.

**Busca por MCP (mudança 06):** a ferramenta `buscar_no_manual` fica em `/mcp` da Api.RAG ([contrato](contratos/mcp-buscar-no-manual.md)), e a Api.Agente a chama pelo endereço de `Conhecimento:UrlDoServidorMcp`. Nenhuma das opções abaixo é segredo, exceto as chaves.

| Serviço | Opção | Padrão | Uso |
| --- | --- | --- | --- |
| Api.RAG | `Busca:Habilitada` | `false` | Liga a busca. Ligada, exige `OpenAI:ApiKey` na inicialização. |
| Api.RAG | `Busca:LimiteDeConsultasPorDia` | `2000` | Consultas por dia (UTC), contadas no `consumo_ia` com finalidade `consulta`. |
| Api.RAG | `Busca:QuantidadePadrao` / `QuantidadeMaxima` | `5` / `10` | Trechos por consulta. |
| Api.Agente | `Conhecimento:UrlDoServidorMcp` | `http://localhost:8081/mcp` | Endereço da ferramenta. |
| Api.Agente | `Conhecimento:TimeoutEmSegundos` | `10` | Timeout de cada tentativa. |
| Api.Agente | `Conhecimento:MaximoDeConsultasPorExecucao` | `10` | Regras consultadas por execução. |
| Api.Agente | `A2A:UrlPublica` | `http://localhost:8080/a2a` | Endereço anunciado no cartão do A2A. |
| Api.Agente | `Perguntas:Habilitada` | `false` | Liga as perguntas sobre a ECF no A2A e no `POST /perguntas` (mudança 17). |
| Api.Agente | `Perguntas:LimitePorDia` | `500` | Perguntas respondidas por dia (UTC); acima disso, `limite_de_uso`. |
| Api.Agente | `Perguntas:RelevanciaMinima` | vazio | Limiar dos trechos, só depois da avaliação (DP-03). |
| Api.Agente | `Llm:Habilitada` | `false` | Liga a redação com o `gpt-4.1-mini`. Ligada, exige `OpenAI:ApiKey` na inicialização; desligada, a pergunta recebe só os trechos (reserva). |
| Api.Agente | `Llm:Modelo` / `Temperatura` / `TimeoutPorChamadaEmSegundos` / `Retentativas` | `gpt-4.1-mini` / `0` / `30` / `2` | Parâmetros do modelo, os mesmos da mudança 10. |
| Api.Agente | `Consumo:TabelasDePrecos` | `gpt-4.1-mini` a US$ 0,40 e US$ 1,60 por milhão | Preço conferido na página oficial em 2026-11-12 (DP-13). |

**Chave do orquestrador (`A2A_TOKEN`):** desde 2026-11-10, o cartão e o RPC do A2A exigem a chave Bearer compartilhada, lida da variável de ambiente `A2A_TOKEN`. Sem ela, o A2A responde 503 e o resto do serviço segue no ar.

**Chave do serviço de conhecimento (`CHAVE_DO_RAG`):** desde 2026-11-29 (mudança `fechar-rotas-sem-chave`), a Api.RAG exige a chave Bearer em todas as rotas, menos a saúde e o documento OpenAPI, e a Api.Agente a envia na chamada MCP. Os dois serviços leem o mesmo valor da variável de ambiente `CHAVE_DO_RAG`. Sem ela, a Api.RAG responde 503 nessas rotas, e a consulta ao manual vira falha técnica. Desde a mesma data, o `POST /perguntas` exige a chave do A2A, e a rota que desativa manuais só existe com `Ingestao__EndpointHabilitado=true`.

**Perguntas (mudança 17):** ligadas pelas variáveis de configuração `Busca__Habilitada=true` (Api.RAG) e `Perguntas__Habilitada=true` e `Llm__Habilitada=true` (Api.Agente), com a chave da OpenAI. Elas ficam fora do `appsettings.json`, porque o teste de contêineres do CI sobe as imagens sem chave. Sem a chave ou com a busca desligada, a etapa 5 da análise registra a limitação "consulta ao manual desativada".

## Telemetria

Os dois serviços geram traces e métricas com OpenTelemetry (REQ-OBSERV-004 a 007). Os logs continuam em JSON na saída padrão.

| Opção (variável de ambiente) | Padrão | Uso |
| --- | --- | --- |
| `Telemetria:Endpoint` (`Telemetria__Endpoint`) | Vazio: nada é exportado | Endereço base de um destino OTLP/HTTP, como `http://coletor:4318` |

Para ver os dados localmente, suba o painel gratuito do `compose.yaml` e abra `http://localhost:18888`:

```bash
TELEMETRIA_ENDPOINT=http://painel:18890 docker compose --profile observabilidade up --build
```

## Rodar localmente

```bash
openspec validate --all --strict
```

```bash
dotnet format Agente-ECF.slnx --verify-no-changes
```

```bash
dotnet build Agente-ECF.slnx -c Release
```

```bash
dotnet test --solution Agente-ECF.slnx -c Release
```

```bash
bash .github/scripts/testar-conteineres.sh
```

O último comando exige o Docker em execução.
