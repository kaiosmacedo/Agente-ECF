# Tasks: Validação estrutural da ECF

> Plano aprovado por Kaio Macedo em 2026-11-07 (P20). Começam depois da mudança 07 em produção. Skills: `testes-agentes-ia` (todos), `orquestrador-a2a-contrato` (5.2), `github-versionamento` (grupo 7).

## 1. Catálogo

- [x] 1.1 Criar `gerar-catalogo.py` (D1), que baixa a versão em Word do Leiaute 12 do endereço oficial e confere o SHA-256 de `docs/fontes-oficiais.md`; verificar a recusa de arquivo com hash diferente.
- [x] 1.2 Gerar `ecf-leiaute-12.json` e `docs/catalogo/ecf-leiaute-12.md`, com as decisões de D2 registradas no catálogo; verificar 188 registros, 1.122 campos e página em cada um (REQ-ESTRUT-001).
- [x] 1.3 Testar o catálogo: registro e campo sem página recusados com "fonte ausente"; tipos conhecidos; pai existente para cada filho (REQ-ESTRUT-001).
- [x] 1.4 Kaio Macedo revisa o `.md` gerado no PR (E02). Correções entram no gerador, nunca no JSON à mão. Feito em 2026-11-08: o assistente conferiu os 1.122 campos numa segunda leitura do Word, sem diferença, e os 188 registros contra o descritor do programa (`docs/catalogo/revisao-ecf-leiaute-12.md`). A conferência corrigiu um defeito (PR #33), e o que dependia de julgamento virou a decisão E10, que Kaio Macedo aprovou: "Aprovo a E10". Ele aprovou a decisão sem ler o catálogo linha a linha, como o assistente propôs.

## 2. Validadores

- [x] 2.1 Criar a leitura em uma passada, com o Y800 em várias linhas até `Y800FIM` e o conteúdo depois do 9999 fora da validação (D2, D6); verificar a ordem e a reprodutibilidade dos achados (REQ-ESTRUT-004).
- [x] 2.2 Implementar `EST-ARQ-001` a `003`; verificar os cenários de REQ-ESTRUT-007.
- [x] 2.3 Implementar `EST-CAMPO-001` a `006`; verificar os cenários de REQ-ESTRUT-008.
- [x] 2.4 Implementar `EST-HIER-001`, `EST-OCOR-001`, `EST-OCOR-002`, `REGRA_OCORRENCIA_UNITARIA_ARQ` e `EST-ORDEM-001`; verificar os cenários de REQ-ESTRUT-009.
- [x] 2.5 Implementar `EST-TOT-001` a `003` e `REGRA_DUPLICIDADE_DESPREZADA`; verificar o cenário de REQ-ESTRUT-010 e a duplicidade por chave.
- [x] 2.6 Gerar do catálogo, para cada campo, uma linha válida e uma inválida por verificação aplicável; verificar que nenhum campo fica sem verificação (P02; D12).
- [x] 2.7 Proteger cada regra contra exceção (D8); verificar o cenário de REQ-ESTRUT-006.

## 3. Resultado

- [x] 3.1 Montar o achado com regra, registro, linha, campo, valor, orientação do catálogo, fonte e classe (D3); verificar o cenário de REQ-ESTRUT-003 e o achado de `IND_SIT_INI_PER` de REQ-ESTRUT-008.
- [x] 3.2 Aplicar os limites de achados (D4); verificar o cenário de REQ-ESTRUT-013.
- [x] 3.3 Listar o que não foi verificado e as divergências do manual (D5); verificar os cenários de REQ-ESTRUT-002 e REQ-ESTRUT-011.
- [x] 3.4 Registrar os indícios de arquivo gerado (D5); verificar o cenário de REQ-ESTRUT-012.
- [x] 3.5 Deixar a etapa 4 não executada para os leiautes 7 a 11 (D7) e gravar a versão do catálogo no envelope (D1); verificar os dois casos.
- [x] 3.6 Verificar que nenhuma validação XSD é aplicada ao texto (REQ-ESTRUT-005).

## 4. Qualidade

- [x] 4.1 Verificar com uma ECF sintética de 4 MiB o tempo da etapa 4 e registrar no PR (D12): o teste inteiro, com a validação, levou 2,5 s em 2026-11-07.
- [x] 4.2 Verificar que uma instrução escrita num campo `C` não muda achados nem veredito (P10).

## 5. Integração

- [x] 5.1 Verificar por A2A, com Testcontainers, uma ECF sintética válida (`parcial`, sem achado estrutural) e uma com erro impeditivo (`recusado`, com o que corrigir).
- [x] 5.2 Atualizar o cartão para a versão 1.2.0 (D11) e a cópia em `docs/contratos/agent-card.json`; verificar com teste de contrato.
- [x] 5.3 Ligar a etapa 5 ao fluxo depois da etapa 4, com `EtapaDeConsultaAoManual` da mudança 06 (D7 dela), e verificar em contêineres a chamada da Api.Agente à Api.RAG com a busca desligada: etapa 5 não executada e limitação "consulta ao manual desativada" (REQ-CONSULTA-007).

## 6. Gabarito

- [x] 6.1 Preparar as ECF sintéticas com erro plantado e a planilha do erro esperado de cada uma (D10). Corrigidas no PR #28: um erro por arquivo, e o teste `Gabarito` confere a planilha pelo serviço de análise.
- [x] 6.2 Baixar o programa da ECF do portal oficial e importar nele os arquivos, sem assinar nem transmitir, anotando o que ele aponta. Feito pelo assistente em 2026-11-08, com computer use, no programa 12.2.8 (descritor 12003.1): a última coluna de `erros-esperados.md` está preenchida para os 12 arquivos. Nada foi assinado nem transmitido, e cada cópia importada foi excluída do programa.
- [x] 6.3 Comparar com o agente e registrar as divergências; resolver antes do arquivamento, no gerador ou como esclarecimento (D10). Feito em 2026-11-08 (design, "Gabarito no programa da ECF") e conferido em produção depois do PR #30. Corrigidos: a base sintética e dois falsos positivos do agente, `FORMA_TRIB_PER` e `MES_BAL_RED` por posição (REQ-ESTRUT-014) e `FORMA_TRIB` igual a 10 (REQ-ESTRUT-011). Kaio Macedo decidiu os esclarecimentos E05 a E09 em 2026-11-08, com as propostas do assistente, e a E06 está aplicada (REQ-ESTRUT-015).
- [x] 6.4 Testar na tela do programa os pontos da E10 e aplicá-la (REQ-ESTRUT-016): 26 arquivos em `tests/Api.Agente.Tests/Dados/ecf/programa/`, com o que o programa fez em `resultados.md`, conferidos no agente pelo teste `DivergenciasDoProgramaTests`.
- [x] 6.5 Tratar a verificação independente de 2026-11-08 (design, "Verificação independente"): defeitos reproduzidos, os casos possíveis testados na tela, e correções no catálogo `ecf-l12-1.5.0` com testes. O relatório e os riscos que seguem declarados estão em `docs/catalogo/revisao-ecf-leiaute-12.md`.

## 7. Entrega e fechamento

- [x] 7.1 Depois do merge, verificar em produção, só com dados sintéticos, a ECF válida e as com erro plantado. Feito em 2026-11-07: a primeira rodada, depois do PR #27, achou três defeitos, corrigidos no PR #28 (design, "Correções da verificação em produção"). Na segunda, o cartão está em 1.2.0, os 12 arquivos do gabarito deram exatamente as regras da planilha, com a etapa 4 concluída, de 0,7 a 1,9 s por pedido, e a Api.RAG não fez nenhuma chamada de embedding.
- [x] 7.2 Atualizar `docs/contratos/orquestrador-a2a.md`, `docs/fontes-oficiais.md` (catálogo) e `docs/roteiro.md`. O exemplo do guia do orquestrador é uma chamada real à produção, com a ECF sintética `01-valor-fora-da-lista.txt`.
- [x] 7.3 Atualizar DP-04 com o catálogo e as tabelas pendentes; executar `/opsx:verify` e conferir a Definition of Done (seção 7 da constitution). Feito em 2026-11-08: DP-04 atualizada (constitution v2.0.4). `/opsx:verify`: 30 de 30 tarefas, 16 requisitos e 32 cenários com teste, sem problema crítico. A Definition of Done está conferida no PR do arquivamento; os riscos que seguem declarados estão em `docs/catalogo/revisao-ecf-leiaute-12.md`.
