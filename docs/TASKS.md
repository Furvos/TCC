# TASKS

Última atualização: 2026-11-22 (Fase 1 implementada; aguardando portão).

## Trilha principal

| Fase | Item | Status | Bloqueio |
|---|---|---|---|
| 0 | Decisão 1 — tileset | aprovado | |
| 0 | Decisão 2 — spawn e objetivo | aprovado | |
| 0 | Decisão 3 — restrições globais | aprovado | |
| 0 | Decisão 4 — função de qualidade | aprovado (D-016 Manhattan confirmada) | |
| 0 | Decisão 5 — tamanhos de mapa | aprovado (D-017: 32×32 e 64×64; ≥256×256 na Fase 8) | |
| 0 | Decisão 6 — orçamento | pendente | benchmark da Fase 1 |
| 0 | Portão: SPEC aprovada (exceto orçamento, que fecha após a Fase 1) | aprovado (22/11) | |
| 1 | Estrutura do repositório na raiz | feito | |
| 1 | `Wfc.Core` (PCG32, tileset, layout, solver com backtracking, pesos por célula) | feito | |
| 1 | Testes obrigatórios (24 testes) | feito: verdes no substituto (nuvem) e no xUnit real (Windows, 22/11) | |
| 1 | Formato de mapa v1, JSON Schema, `/samples`, prévia PNG | feito | |
| 1 | Benchmark (`docs/BENCHMARK_FASE1.md`) | feito: nuvem e Windows (oficial) | |
| 1 | Decisão D-026: backtracking vira descritivo; entra custo computacional | aprovado (opção A) | |
| 1 | Portão da Fase 1 | aprovado (22/11) | |
| 2 | Avaliação (`Wfc.Evaluation`): conectividade, violações, qualidade, métricas de conjunto | feito | |
| 2 | Testes com mapas montados à mão + conferência contra referências (20 testes) | feito (substituto do xUnit) | rodar `dotnet test` no Windows |
| 2 | Taxa de factíveis do G1 (SPEC 3.2) | medida: 0% — **parada prevista na SPEC** | decisão do Nícolas |
| 2 | Confirmar Jensen–Shannon para a divergência de padrões 2×2 | proposto | Nícolas |
| 2 | Portão da Fase 2 | bloqueado | decisões acima |
| 3 | Baselines G1 e G2; lote de calibração das violações | não iniciada | Fase 2 |
| 4 | Base evolutiva (`Wfc.Evolution`) | não iniciada | Fase 3 |
| 5 | FI-2Pop-WFC (G3) | não iniciada | Fase 4 |
| 6 | Experimentos e estatística | não iniciada | Fase 5 |
| 7 | G4 Penalizado (opcional) | não iniciada | aprovação explícita |
| 8 | Escala ≥256×256 por chunks (opcional) | não iniciada | Fase 6 |

## Trilha do viewer (Unity)

| Item | Status | Bloqueio |
|---|---|---|
| Confirmar versão exata da Unity LTS | pendente | Nícolas |
| Início do viewer | não iniciado | formato de mapa e `/samples` (Fase 1) |

## Infraestrutura

| Item | Status | Bloqueio |
|---|---|---|
| Repositório `Furvos/TCC` com `docs/` versionado | pendente | push destes arquivos |
| Ambiente .NET para compilar e medir | parcial | SDK 8 instalado na nuvem do Claude (sem NuGet). Benchmarks oficiais e `dotnet test` com xUnit real: no Windows do Nícolas |
| Primeiro commit no repositório | feito pelo Nícolas (`8bbd8ca`) | |

## Pesquisa bibliográfica (paralela)

| Item | Status |
|---|---|
| Confirmar por busca sistemática que FI-2Pop + WFC não foi publicado | pendente |
| Liapis et al. (2015), constrained novelty search, como precedente de FI-2Pop em PCG | pendente |
