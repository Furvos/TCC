# CHANGELOG

Mudanças de código, formato e métricas. Mudança de métrica depois do início dos experimentos exige registro aqui e nova rodada dos grupos afetados.

## 2026-11-23 — Calibração provisória e piloto normalizado

- `configs/calibration-provisional.json` e `configs/pilot-normalized-32.json`. O comando `pilot` aceita `normalization` (divisores da SPEC 3.1); com ela, fitness = −Σ violações normalizadas.

## 2026-11-23 — Ponta solta graduada pela distância (D-034)

- `V_river` (a) passa de "1 por ponta solta" para "células que faltam até a foz" (`RiverEndpointGap`). O número de pontas continua em `RiverBadEndpoints`. Saídas `violations` do formato de mapa ganham `riverBadEndpoints` e `riverEndpointGap` (sem mudança de schema).

## 2026-11-23 — Rio como linha (D-033)

- `V_river` (b) passa a cobrar todo componente sem forma de linha (anel ou bifurcação). Campo `RiverClosedLoops` renomeado para `RiverNotLine`.
- Presença medida pelo maior rio em linha (`LongestRiverLine`), com comprimento sem células vizinhas de borda e lago. As opções experimentais `CountAnyRiver` e `ExcludeLakeAdjacent` foram removidas (a D-033 incorpora as duas).
- Configs dos pilotos 2 a 5 removidas: dependiam de código que mudou. Para reproduzi-los, use o commit em que rodaram. Config nova: `configs/pilot-riverline-32.json`.

## 2026-11-22 — Rio colado na borda (D-032)

- Comprimento do rio na presença conta só células que não encostam na borda. Novos campos de avaliação: `LongestRiver` (qualquer rio). Opções experimentais `PresenceRequirement.CountAnyRiver` e `ExcludeLakeAdjacent`, desligadas por padrão, aguardando decisão.

## 2026-11-22 — Factível por ausência (D-031)

- Nova violação `V_presence` na definição de factibilidade (SPEC 3). Soma das violações normalizadas passa de [0, 3] para [0, 4]. Nenhum grupo experimental foi rodado ainda.
- Formato de mapa v1 sem mudança de schema: `V_presence`, `N_presence`, `longestValidRiver` e `largestMountain` entram nos dicionários `violations` e `metrics`.
- `src/Wfc.Evolution` (GA do Genetic-WFC) e comando `pilot` no runner. O piloto 1 (sem presença) rodou antes desta mudança; para reproduzi-lo, use o commit anterior.

## 2026-11-22 — Fase 2 (parcial)

- `src/Wfc.Evaluation`: conectividade (BFS, A*), `V_conn` (BFS 0-1), `V_river`, `V_mountain`, `V_wfc`, normalização configurável, qualidade (SPEC 4), métricas de conjunto (Hamming, Jensen–Shannon de padrões 2×2, entropia).
- Mapas de `/samples` regenerados com caminho, células em violação, métricas e violações (formato v1, sem mudança de schema).
- Comando `feasibility` no runner; `analysis/render_map.py` desenha violações.

## 2026-11-22 — D-026 (antes de qualquer experimento)

- Métrica "custo de backtracking" deixa de ser comparada entre grupos e vira resultado descritivo; entra "custo computacional" (gerações de WFC até o primeiro factível + tempo de parede). SPEC seção 8. Nenhum grupo foi rodado ainda, então nada precisa ser refeito.

## 2026-11-22 — Fase 1

- Estrutura do repositório: `src/Wfc.Core` (netstandard2.1), `src/Wfc.IO` (net8.0), `src/Wfc.Experiments` (net8.0), `tests/Wfc.Core.Tests`, `tests/XunitShim`, `configs`, `samples`, `analysis`, `viewer-unity`.
- `Wfc.Core`: PCG32, logaritmo determinístico, tileset em bitset, layout com borda e âncoras, solver WFC com backtracking e pesos por célula.
- Formato de mapa v1 (`docs/MAP_FORMAT.md`, `samples/map.schema.v1.json`).
- **Bug corrigido antes de qualquer medição registrada:** a fila circular da propagação tinha N posições. Ao enfileirar as N células na inicialização, ela ficava cheia e parecia vazia; a propagação nunca rodava e os mapas saíam com centenas de pares de vizinhos inválidos e "0 contradições". Os testes de adjacência pegaram o erro. Correção: fila com N + 1 posições. É o mesmo sintoma do sistema antigo (0,0 backtracks); fica como hipótese a verificar na Fase 3.
- Hashes de referência do teste `GoldenHash_IsStableAcrossPlatforms` gerados depois da correção (Linux x64, .NET 8.0.134).
