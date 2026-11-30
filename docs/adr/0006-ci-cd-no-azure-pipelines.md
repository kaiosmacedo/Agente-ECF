# 0006 — CI e CD no Azure Pipelines

| Campo | Valor |
| --- | --- |
| Estado | Aceito (Kaio Macedo, 2026-11-29) |
| Data | 2026-11-29 |
| Responsáveis | Kaio Macedo (decisão), assistente de IA (redação) |
| Decisões pendentes resolvidas | DP-18 e DP-20 (atualizadas) |
| Princípios relacionados | P16, P19, P20, RA-09, SQ-03, SQ-08, SQ-11 |
| Substitui / Substituído por | Substitui as decisões 3 a 5 do [ADR 0002](0002-hospedagem-vercel-e-ci-cd.md); as decisões 1, 2 e 6 continuam valendo |

## Contexto

Em 2026-11-29, Kaio Macedo decidiu que o `kaiosmacedo/Agente-ECF` do GitHub passa a ser a vitrine pública do projeto, sem publicar em produção. O desenvolvimento segue num repositório privado no Azure DevOps, que recebeu a `main` validada.

O ADR 0002 pôs o CI, o CD e os segredos no GitHub Actions. O Azure Repos não executa GitHub Actions. A produção do Vercel continua no ar e precisa de um CI e de um CD no repositório privado, com uma única origem de publicação de cada vez.

## Decisão

1. **CI:** Azure Pipelines, com o pipeline versionado na raiz do repositório privado.
   - Estágio `CI`, com os jobs `OpenSpec` e `.NET` em `ubuntu-latest` e os mesmos passos do `ci.yml` deste repositório.
   - A política de branch da `main` exige PR e a validação do pipeline. Os dois jobs são os checks obrigatórios.
2. **CD:** estágio `CD` com um *deployment job* por serviço no ambiente `producao`.
   - Passos: migrações, `vercel deploy --prod` com a Vercel CLI em versão fixa e `GET /health/live` em até 60 s.
   - Quando publica: a cada merge na `main` e numa execução manual na `main`, para publicar de novo sem merge. PRs e outras branches nunca publicam.
   - Cada publicação espera a aprovação do responsável no ambiente `producao`, uma de cada vez.
3. **Segredos:** grupo de variáveis do pipeline, criado pelo responsável, com os valores sensíveis secretos e autorizado só nesse pipeline. Os segredos da aplicação continuam nas variáveis de ambiente do Vercel.
4. **Este repositório:** o GitHub Actions continua com o CI (`ci.yml`). O CD (`cd.yml`) fica desligado e só publicaria com a variável `PUBLICAR_EM_PRODUCAO=true` e os segredos do Environment `producao`.

## Alternativas consideradas

| Alternativa | Vantagens | Desvantagens | Motivo da rejeição |
| --- | --- | --- | --- |
| Manter o CD no GitHub | Nada muda no pipeline. | A produção ficaria presa a um repositório que deixou de ser o de trabalho. | Os merges do repositório privado não publicariam. |
| Pipeline clássico pela interface do Azure | Configuração rápida. | Não fica versionado com o código nem passa por PR. | Contraria GD-01 e a revisão por PR. |
| Integração Git do Vercel | Sem pipeline de CD. | Não roda as migrações nem a verificação de saúde. | Sem integração nativa com o Azure Repos, e publicaria sem esperar o CI. |

## Consequências

- O repositório de trabalho tem CI e checks obrigatórios, e a produção tem uma só origem de publicação.
- A troca foi feita em 2026-11-29, com o "sim" do responsável: primeiro o CD do GitHub foi desligado; depois, uma publicação manual pelo pipeline conferiu as migrações, o deploy e a saúde dos dois serviços; só então a publicação a cada merge foi ligada.
- Não há volta ao GitHub. Para voltar uma versão, promove-se a publicação anterior no Vercel ou publica-se de novo o commit anterior pelo pipeline.
- Os workflows de `.github/workflows/` ficam neste repositório: o `ci.yml` continua rodando aqui, e o `cd.yml`, desligado, serve de referência dos passos. Os scripts de `.github/scripts/` continuam em uso.
- O Azure DevOps não tem dependabot. O SQ-11 segue pela verificação de pacotes vulneráveis no CI; neste repositório, o Dependabot continua ativo.

## Verificação

- Um PR no repositório privado roda os jobs `OpenSpec` e `.NET`, e o estágio `CD` não entra.
- Um merge na `main` publica os dois serviços só depois da aprovação do responsável, com HTTP 200 em `GET /health/live`.
- Neste repositório, nenhuma execução do `cd.yml` publica.
