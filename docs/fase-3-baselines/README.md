# Fase 3 — Baselines G1 e G2

**Em andamento.** Portão anterior (Fase 2) aprovado em 23/11/2026.

## Objetivo

Rodar os dois grupos de referência com a calibração oficial: G1 (WFC tradicional, um mapa por seed) e G2 (WFC best-of-N, com N = orçamento do G3). Explicar a diferença em relação ao sistema antigo.

## O que foi feito

- **Calibração oficial congelada** em `configs/normalization.json` (200 mapas G1 por tamanho, seeds 5 000 000 a 5 000 199).
- **Runner** `run` (`src/Wfc.Experiments/Baselines.cs`): grava, por execução, seed, config, commit, mapa entregue e métricas (`runs.csv`, `summary.json`, `maps/`).
- **G1 oficial**: 30 seeds-base (10 000 001 a 10 000 030) × {32×32, 64×64}.
- **G2 implementado**: a geração 1 de cada execução é o mapa do G1 (conferido em 60 de 60). **G2 32×32 rodado** com N = 300 mil.
- **Teto da normalização (D-036)**: pilotos em 64×64 mostraram que o teto em 1 levava o GA ao mapa vazio; a normalização passou a ser sem teto.

## Resultados até aqui

| | Sistema antigo (32×32) | G1 32×32 | G1 64×64 |
|---|---|---|---|
| Conectividade | 70% | 100% | 100% |
| Factíveis | — | 0% | 0% |
| Soma normalizada de violações (média) | — | 1,803 | 2,374 |
| Tempo por mapa (Windows) | 2797 ms | 1,36 ms | 10,1 ms |
| Backtracks | 0,0 | 0 | 0 |

**G2 32×32** (N = 300 mil, 30 seeds): **0 factíveis em 9 milhões de mapas**; soma normalizada média de 0,765 (G1: 1,803). O G2 prefere mapas com lagos grandes e cadeias de montanha, mas o rio continua curto (4,9 células para 16).

Tabela completa, análise do "0,0 backtracks" antigo e o que não se compara: `RESULTADOS.md`. Pilotos 64×64: `PILOTOS_64.md`.

## Decisões desta fase

**Teto da normalização (D-036)**; **Orçamento em duas etapas (D-037)**: 300 mil gerações no 32×32; o 64×64 será decidido depois de um piloto do FI-2Pop (Fase 5), e o G2 64×64 roda depois disso.

## Arquivos

| O quê | Onde |
|---|---|
| Código | `src/Wfc.Experiments/Baselines.cs` (comando `run`) |
| Configs | `configs/fase-3/calibration.json`, `configs/fase-3/g1.json`, `configs/fase-3/g2-32.json`; `configs/normalization.json` (congelado) |
| Relatórios | `RESULTADOS.md`, `PILOTOS_64.md` |
| Figuras | `figuras/g1_vs_g2_32.png`, `figuras/piloto_64_teto.png`, `figuras/piloto_64_sem_teto_300k.png` |

## Como reproduzir

```bash
dotnet run --project src/Wfc.Experiments -c Release -- feasibility configs/fase-3/calibration.json
dotnet run --project src/Wfc.Experiments -c Release -- run configs/fase-3/g1.json
```

## Para o artigo

- A tabela "sistema antigo × G1" é contexto histórico, não baseline: o tileset e a definição de conectividade mudaram.
- O "0,0 backtracks" do sistema antigo tem duas explicações possíveis (tileset que não gera contradição, ou bug de propagação); sem o código antigo, não dá para saber qual.
- **Filtrar não basta:** 9 milhões de mapas do WFC puro, nenhum factível. O G2 só encontra mapas "menos ruins", e com um viés visível (lagos grandes). Figura sugerida: `figuras/g1_vs_g2_32.png`.
- O teto da normalização é mais um caso em que um detalhe de escala decide o comportamento da busca (ver também a Fase 2).
