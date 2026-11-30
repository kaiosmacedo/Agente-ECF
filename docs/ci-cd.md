# CI/CD do Agente-ECF

Pipeline de integração e entrega, conforme a [constitution](../openspec/constitution.md) (SQ-08, SQ-09, SQ-11, seções 6.6 e 6.8) e os ADRs [0002](adr/0002-hospedagem-vercel-e-ci-cd.md) e [0006](adr/0006-ci-cd-no-azure-pipelines.md).

## Situação

Desde 2026-11-29, a produção é publicada por um pipeline privado no Azure Pipelines (ADR 0006), a cada merge na `main` e com a aprovação do responsável. Este repositório é a vitrine pública do projeto: aqui, o GitHub Actions roda só o CI, e o CD (`cd.yml`) fica desligado.

| Parte | Estado | Onde |
| --- | --- | --- |
| CI de especificação | Ativo | Job `OpenSpec` em `.github/workflows/ci.yml` |
| CI .NET: formatação, build com avisos como erros, testes, pacotes vulneráveis e contêineres | Ativo | Job `.NET` no mesmo workflow |
| CD em produção no Vercel | Ativo desde 2026-11-29, a cada merge e com a aprovação do responsável | Pipeline privado no Azure Pipelines (ADR 0006), fora deste repositório |
| CD pelo GitHub Actions | Desligado desde 2026-11-29; publicou de 2026-10-29 a 2026-11-29 (ADR 0002) | `.github/workflows/cd.yml`, que só publica com `PUBLICAR_EM_PRODUCAO=true` |
| Atualização de dependências | Ativo para GitHub Actions, NuGet e imagens Docker | `.github/dependabot.yml` |

**Como a produção é publicada hoje (ADR 0006):** o pipeline privado repete os jobs `OpenSpec` e `.NET` do CI abaixo, que são os checks obrigatórios de cada PR. A cada merge na `main`, ele segue os passos descritos em "Entrega contínua": migrações, `vercel deploy --prod` com a Vercel CLI em versão fixa e `GET /health/live` em até 60 s. Cada publicação espera a aprovação do responsável no ambiente `producao`, uma de cada vez; sem ela, a produção segue na versão anterior. PRs e outras branches não publicam. Os segredos da publicação ficam num grupo de variáveis do pipeline privado, e os da aplicação, nas variáveis de ambiente do Vercel. Não há volta ao GitHub: para voltar uma versão, promova a publicação anterior no Vercel (seção "Rollback") ou publique de novo o commit anterior pelo pipeline.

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

## Entrega contínua

> Histórico. O workflow `CD` publicou a produção de 2026-10-29 a 2026-11-29 (ADR 0002). Neste repositório, ele fica desligado: o job só publica com a variável de repositório `PUBLICAR_EM_PRODUCAO=true` e com os segredos do Environment `producao` descritos abaixo. Os passos são os mesmos que o pipeline privado segue hoje (ADR 0006).

O workflow `CD` dispara quando o `CI` termina com sucesso em push na `main` (ou seja, depois de um merge). Para cada serviço, ele:

1. instala a Vercel CLI `65.7.0`;
2. aplica as migrações do banco do serviço (`--migrar`, na imagem construída do mesmo commit). Se falhar, nada é publicado;
3. publica em produção com `vercel deploy --prod`, usando o token e o ID do projeto guardados no GitHub Environment `producao`;
4. consulta `GET /health/live` na URL de produção por até 60 s e falha se não receber HTTP 200, registrando o tempo até a resposta.

PRs e outras branches não publicam: o CD só reage ao CI de push na `main`, e o `vercel.json` de cada serviço desliga o deploy pela integração Git do Vercel (`"git": { "deploymentEnabled": false }`).

## Configuração do Vercel

> Os projetos, as variáveis e os domínios do Vercel continuam os mesmos. O token e os identificadores da publicação, descritos aqui no Environment `producao` do GitHub, passaram em 2026-11-29 para o grupo de variáveis do pipeline privado (ADR 0006), e o token do GitHub foi revogado.

Configuração feita em 2026-10-29 no time **`agent-ecf`** (plano Hobby), com a conta de Kaio Macedo autenticada na Vercel CLI. O assistente executou os passos sem credenciais; o token é criado e cadastrado somente pelo responsável.

| Item | Estado |
| --- | --- |
| Projetos `agente-ecf-agente` e `agente-ecf-rag` | Criados pela CLI (`vercel project create`). |
| Preset e Root Directory | `Container`; `src/Api.Agente` e `src/Api.RAG` (`vercel project update --framework container --root-directory ...`). |
| Variáveis de Production | `PORT=8080` e `ASPNETCORE_ENVIRONMENT=Production`, tipo Config (`vercel env add ... --no-sensitive`). |
| Integração Git | Não conectada: o deploy é feito pelo `cd.yml`. Se for conectada, o `vercel.json` impede deploys automáticos. |
| Segredos `VERCEL_ORG_ID`, `VERCEL_PROJECT_ID_AGENTE`, `VERCEL_PROJECT_ID_RAG` | Cadastrados no Environment `producao` (identificadores, não credenciais). |
| Variáveis `VERCEL_URL_AGENTE`, `VERCEL_URL_RAG` | `https://agente-ecf-agente.vercel.app` e `https://agente-ecf-rag.vercel.app`, confirmadas no primeiro deploy (2026-10-29). |
| Segredo `VERCEL_TOKEN` | Cadastrado por Kaio Macedo em 2026-10-29 (passos abaixo, para rotação ou recriação). |

**Token (responsável):**

1. Em https://vercel.com/account/settings/tokens, criar o token `agente-ecf-github-cd`, com escopo no time `agent-ecf` e validade definida.
2. Em https://github.com/kaiosmacedo/Agente-ECF/settings/environments, abrir `producao` → **Add environment secret** → nome `VERCEL_TOKEN` → colar o token. Alternativa no terminal, que pede o valor sem exibi-lo:

   ```bash
   gh secret set VERCEL_TOKEN --env producao --repo kaiosmacedo/Agente-ECF
   ```

3. Conferir: `gh secret list --env producao --repo kaiosmacedo/Agente-ECF` mostra os quatro nomes, sem os valores.

Se o primeiro deploy atribuir outro domínio de produção, atualizar a variável correspondente com `gh variable set`.

## Rotação do token

1. Criar um token novo no Vercel, com escopo no time `agent-ecf`.
2. Colar o token no grupo de variáveis do pipeline privado (ADR 0006).
3. Rodar o pipeline na `main` com a publicação em produção e confirmar a saúde dos dois serviços.
4. Revogar o token antigo no Vercel.

Até 2026-11-29, o segredo ficava no Environment `producao` deste repositório (`gh secret set VERCEL_TOKEN --env producao --repo kaiosmacedo/Agente-ECF`), e a conferência era o `CD` verde.

## Rollback

No painel do Vercel, abrir o projeto afetado → Deployments → escolher a publicação anterior saudável → **Promote to Production**. Pela CLI, com o projeto vinculado localmente (`vercel link`), `vercel rollback` faz o mesmo. Depois, corrigir a causa num PR; o próximo merge publica a correção.

## Bancos

Cada serviço tem seu banco em PostgreSQL no Neon (RA-05, P15): a Api.Agente guarda as execuções (DP-25), e a Api.RAG, o consumo de IA e a base de conhecimento. O serviço não inicia sem a conexão. As migrações são scripts SQL embutidos no serviço, em `Infraestrutura/Persistencia/Migracoes/`, e nunca rodam na inicialização normal.

Cada banco tem dois segredos, com endereços diferentes, porque a trava da migração é de sessão e não passa pelo pooling:

| Serviço | Segredo | Onde | Endereço |
| --- | --- | --- | --- |
| Api.Agente | `ConnectionStrings__Execucoes` | Vercel, projeto `agente-ecf-agente`, ambiente Production | Com pooling (`-pooler` no host) e pool pequeno |
| Api.Agente | `CONEXAO_MIGRACAO_EXECUCOES` | Grupo de variáveis do pipeline privado (até 2026-11-29, GitHub Environment `producao`) | Direto (sem `-pooler`) |
| Api.RAG | `ConnectionStrings__Conhecimento` | Vercel, projeto `agente-ecf-rag`, ambiente Production | Com pooling (`-pooler` no host) e pool pequeno |
| Api.RAG | `CONEXAO_MIGRACAO_CONHECIMENTO` | Grupo de variáveis do pipeline privado (até 2026-11-29, GitHub Environment `producao`) | Direto (sem `-pooler`) |

Os dois usam o formato do Npgsql, não o `postgresql://` que o Neon mostra por padrão. O serviço recusa a inicialização em outro formato, sem revelar o valor:

```text
Host=<host>;Database=<banco>;Username=<usuario>;Password=<senha>;SSL Mode=VerifyFull;Channel Binding=Require;Maximum Pool Size=5
```

A integração do Neon com o Vercel também cria `DATABASE_URL` e variáveis parecidas no projeto. O serviço não as lê: elas só mostram os valores que entram no formato acima.

**Criar e cadastrar:** o responsável pelas contas roda `.github/scripts/cadastrar-banco-neon.sh`, com `agente` ou `rag`. O script pede o login no GitHub e no Vercel, se ainda não houver sessão no terminal, cria o banco, pedindo o aceite dos termos do Neon, monta as duas conexões e as cadastra sem exibir os valores. Roda de novo depois de uma troca de senha. No PowerShell, `bash` pode abrir o WSL, então use o do Git:

```powershell
& "C:\Program Files\Git\bin\bash.exe" .github/scripts/cadastrar-banco-neon.sh rag
```

**Cadastro manual:** crie o banco em **Storage → Create Database → Neon**, com o plano Free, a região `iad1` e o ambiente Production. Depois monte as conexões com `PGHOST` ou `PGHOST_UNPOOLED`, `PGDATABASE`, `PGUSER` e `PGPASSWORD`, e cadastre-as onde a tabela indica.

O banco fica na região `aws-us-east-1`, perto das funções do Vercel, em `iad1`. Só dados sintéticos ou anonimizados por enquanto (SQ-12; DP-11 antes de dados reais).

**Rollback:** promover o deploy anterior no Vercel. Migrações só acrescentam, então a versão anterior continua funcionando.

## Consumo de IA

A Api.RAG registra cada chamada ou tentativa a provedores de IA em `consumo_ia`, sem texto, prompt ou credencial (P17). `GET /consumo?de=&ate=&modelo=&idOperacao=` devolve os totais por modelo, em USD, e conta à parte as chamadas com valor desconhecido.

**Tabela de preços:** fica em `Consumo:TabelasDePrecos`, em `appsettings.json`, com versão, início da vigência, fonte e preço por modelo. Quando o preço mudar, acrescente uma versão nova e mantenha as anteriores, porque cada estimativa cita a versão usada. Modelo fora da tabela fica com custo desconhecido, nunca zero. A primeira versão, `2026-11`, foi conferida na [página oficial de preços da OpenAI](https://developers.openai.com/api/docs/pricing) em 2026-11-05.

## Base de conhecimento

A Api.RAG guarda os manuais oficiais em trechos com embeddings (`docs/fontes-oficiais.md`, `docs/fontes/manifesto-rag.json`). O PDF passa do limite do Vercel, e a carga não cabe na duração de uma função, então a população roda como um comando, na máquina do responsável pelas contas:

```powershell
& "C:\Program Files\Git\bin\bash.exe" .github/scripts/popular-rag.sh leiaute-12
```

O script baixa os PDFs do Release privado `fontes-ecf-2026-11`, ou dos endereços oficiais enquanto ele não existir, e roda a Api.RAG em contêiner, com a chave e a conexão só em variáveis de ambiente. Se o portal tiver trocado um arquivo, ele para sem gravar nada. Os hashes são conferidos de novo antes da carga. O Release é criado à parte, por `.github/scripts/publicar-fontes.sh`. Rodar de novo não duplica nada. Use `avaliar` para medir a recuperação com `docs/avaliacao/perguntas.json` e `todos` para os seis manuais.

**Manual novo:** baixe o arquivo, registre versão, tamanho e hash em `docs/fontes-oficiais.md` e no manifesto, publique o arquivo em um Release e rode o script. A versão anterior fica como substituída, para auditoria.

**Endpoint:** `POST /documentos` fica desligado em produção (`Ingestao:EndpointHabilitado`), porque é público nesta versão e aciona provedor pago (SQ-12). `GET /documentos`, `GET /documentos/{id}` e `POST /documentos/{id}/desativar` não acionam o provedor.

**Chave da OpenAI:** não fica no GitHub nem no código. Desde 2026-11-12, está no Vercel como variável sensível `OpenAI__ApiKey`, cadastrada por Kaio Macedo (ver "Perguntas em produção" abaixo). Sem ela, a Api.RAG funciona, mas não gera embeddings nem busca.

**Busca por MCP (mudança 06):** a ferramenta `buscar_no_manual` fica em `/mcp` da Api.RAG ([contrato](contratos/mcp-buscar-no-manual.md)), e a Api.Agente a chama pelo endereço de `Conhecimento:UrlDoServidorMcp`, definido em `appsettings.Production.json`. Nenhuma das opções abaixo é segredo, exceto a chave.

| Serviço | Opção | Padrão | Uso |
| --- | --- | --- | --- |
| Api.RAG | `Busca:Habilitada` | `false` | Liga a busca. Ligada, exige `OpenAI:ApiKey` na inicialização. |
| Api.RAG | `Busca:LimiteDeConsultasPorDia` | `2000` | Consultas por dia (UTC), contadas no `consumo_ia` com finalidade `consulta`. |
| Api.RAG | `Busca:QuantidadePadrao` / `QuantidadeMaxima` | `5` / `10` | Trechos por consulta. |
| Api.Agente | `Conhecimento:UrlDoServidorMcp` | `http://localhost:8081/mcp` | Endereço da ferramenta; em produção, `https://agente-ecf-rag.vercel.app/mcp`. |
| Api.Agente | `Conhecimento:TimeoutEmSegundos` | `10` | Timeout de cada tentativa. |
| Api.Agente | `Conhecimento:MaximoDeConsultasPorExecucao` | `10` | Regras consultadas por execução. |
| Api.Agente | `Perguntas:Habilitada` | `false` | Liga as perguntas sobre a ECF no A2A e no `POST /perguntas` (mudança 17). |
| Api.Agente | `Perguntas:LimitePorDia` | `500` | Perguntas respondidas por dia (UTC); acima disso, `limite_de_uso`. |
| Api.Agente | `Perguntas:RelevanciaMinima` | vazio | Limiar dos trechos, só depois da avaliação (DP-03). |
| Api.Agente | `Llm:Habilitada` | `false` | Liga a redação com o `gpt-4.1-mini`. Ligada, exige `OpenAI:ApiKey` na inicialização; desligada, a pergunta recebe só os trechos (reserva). |
| Api.Agente | `Llm:Modelo` / `Temperatura` / `TimeoutPorChamadaEmSegundos` / `Retentativas` | `gpt-4.1-mini` / `0` / `30` / `2` | Parâmetros do modelo, os mesmos da mudança 10. |
| Api.Agente | `Consumo:TabelasDePrecos` | `gpt-4.1-mini` a US$ 0,40 e US$ 1,60 por milhão | Preço conferido na página oficial em 2026-11-12 (DP-13). |

**Chave do orquestrador (`A2A_TOKEN`):** desde 2026-11-10, o cartão e o RPC do A2A exigem a chave Bearer compartilhada. Kaio Macedo a cadastra como variável sensível `A2A_TOKEN` no projeto `agente-ecf-agente` (`vercel env add A2A_TOKEN production --sensitive`, com o valor digitado por ele). Sem ela, o A2A responde 503 e o resto do serviço segue no ar. A conferência com a chave é `bash .github/scripts/verificar-a2a.sh`.

**Chave do serviço de conhecimento (`CHAVE_DO_RAG`):** desde 2026-11-29 (mudança `fechar-rotas-sem-chave`), a Api.RAG exige a chave Bearer em todas as rotas, menos a saúde e o documento OpenAPI, e a Api.Agente a envia na chamada MCP. Kaio Macedo cadastra o mesmo valor como variável sensível `CHAVE_DO_RAG` nos projetos `agente-ecf-rag` e `agente-ecf-agente` (`vercel env add CHAVE_DO_RAG production --sensitive`, com o valor digitado por ele), antes do deploy. Sem ela, a Api.RAG responde 503 nessas rotas, e a consulta ao manual vira falha técnica. Desde a mesma data, o `POST /perguntas` exige a chave do A2A, e a rota que desativa manuais só existe com `Ingestao__EndpointHabilitado=true`, que fica desligada em produção.

**Chave da OpenAI de produção:** decidida por Kaio Macedo em 2026-11-10: a que o projeto já usa. Ele a cadastrou como variável sensível `OpenAI__ApiKey` nos projetos `agente-ecf-rag` e `agente-ecf-agente` em 2026-11-12, e a busca foi ligada com `Busca__Habilitada=true` e um novo deploy. Sem a chave ou com a busca desligada, a etapa 5 registra a limitação "consulta ao manual desativada".

**Perguntas em produção (mudança 17):** ligadas em 2026-11-12. Kaio Macedo cadastrou a variável sensível `OpenAI__ApiKey` em `agente-ecf-rag` e `agente-ecf-agente`. O assistente criou as variáveis de configuração `Busca__Habilitada=true` (Api.RAG) e `Perguntas__Habilitada=true` e `Llm__Habilitada=true` (Api.Agente) e rodou o CD de novo. Elas ficam no Vercel, e não no `appsettings.Production.json`, porque o teste de contêineres do CI sobe as imagens no ambiente de produção sem chave. Para desligar, basta remover as variáveis de configuração e rodar o CD de novo. A avaliação local roda com `bash .github/scripts/avaliar-respostas.sh`, que lê a chave do arquivo do projeto de referência e a conexão da base pelo Vercel, sem exibi-las.

## Telemetria

Os dois serviços geram traces e métricas com OpenTelemetry (REQ-OBSERV-004 a 007). Os logs continuam em JSON na saída padrão.

| Opção (variável de ambiente) | Padrão | Uso |
| --- | --- | --- |
| `Telemetria:Endpoint` (`Telemetria__Endpoint`) | Vazio: nada é exportado | Endereço base de um destino OTLP/HTTP, como `http://coletor:4318` |

Em produção, não há destino configurado. Para ver os dados localmente, suba o painel gratuito do `compose.yaml` e abra `http://localhost:18888`:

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
