# TASKS

Última atualização: 2026-11-22 (decisão 5 e D-016 aprovadas).

## Trilha principal

| Fase | Item | Status | Bloqueio |
|---|---|---|---|
| 0 | Decisão 1 — tileset | aprovado | |
| 0 | Decisão 2 — spawn e objetivo | aprovado | |
| 0 | Decisão 3 — restrições globais | aprovado | |
| 0 | Decisão 4 — função de qualidade | aprovado (D-016 Manhattan confirmada) | |
| 0 | Decisão 5 — tamanhos de mapa | aprovado (D-017: 32×32 e 64×64; ≥256×256 na Fase 8) | |
| 0 | Decisão 6 — orçamento | pendente | benchmark da Fase 1 |
| 0 | Portão: SPEC aprovada (exceto orçamento, que fecha após a Fase 1) | aguardando ok | Nícolas |
| 1 | Estrutura do repositório na raiz (`/src`, `/tests`, `/configs`, `/samples`, `/analysis`, `/viewer-unity`) | não iniciada | portão da Fase 0 |
| 1 | Núcleo WFC reescrito (`Wfc.Core`), formato de mapa, testes, benchmark | não iniciada | portão da Fase 0 |
| 2 | Avaliação (`Wfc.Evaluation`) | não iniciada | Fase 1 |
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
| Ambiente .NET para compilar e medir | pendente | o shell do computador antigo não tinha .NET; benchmarks oficiais devem rodar na máquina do Nícolas |

## Pesquisa bibliográfica (paralela)

| Item | Status |
|---|---|
| Confirmar por busca sistemática que FI-2Pop + WFC não foi publicado | pendente |
| Liapis et al. (2015), constrained novelty search, como precedente de FI-2Pop em PCG | pendente |
