# CHANGELOG

Mudanças de código, formato e métricas. Mudança de métrica depois do início dos experimentos exige registro aqui e nova rodada dos grupos afetados.


## 2026-11-25 — Viewer Unity (D-047 a D-050)

- `viewer-unity/Assets/Viewer/`: leitor de mapas (`MiniJson`, `MapData`, valida `schemaVersion` 1), `BiomeConfig` (ScriptableObject), terreno contínuo ou em blocos por pedaços de 64×64 (`TerrainBuilder`), overlays (caminho, spawn/objetivo, violações), câmera de voo, modo a pé e vista de cima (`CameraRig`), HUD, comparação entre grupos e capturas (`ViewerApp`), shader `TccViewer/VertexColorLit`, menu "TCC → Criar BiomeConfig editável".
- 19 mapas de exemplo em `viewer-unity/Assets/StreamingAssets/samples` (Fase 6 e evolução do G3). Documentação em `docs/VIEWER.md`.
- Não muda gerador, formato nem métricas.

## 2026-11-23 — Estrada afrouxada (D-046) e configs da Fase 6 na v2

- `PresenceRequirement.RoadOrphans` / `roadOrphans` nas configs (padrão true): false = V_road só com a ligação spawn→objetivo. +1 teste (91).
- Piloto afrouxado: 2 de 10 factíveis → rodada encerrada na etapa 1. `configs/fase-6/*.json` passam a usar tileset-v2, afinidade 1 e a normalização da v2 (nomes com sufixo `-v2`).

## 2026-11-23 — Rodada de coerência, etapa 2 (D-045)

- `V_road` em `MapEvaluator` (estrada ligando spawn e objetivo), ligada por `PresenceRequirement.Road` / `requireRoad` nas configs; desligada por padrão (v1 inalterada). Entra na soma normalizada (`Normalization.Road`, chave `road` no JSON, padrão 1) e na factibilidade.
- `TileRoles.IsRoad` (categoria road). Exportação: `V_road`, `roadOffRoute`, `roadOrphans`, `N_road`; colunas novas no fim de `runs.csv` e `maps.csv`.
- +10 testes (`RoadTests`). Total 90.

## 2026-11-23 — Rodada de coerência, etapa 1 (D-042, D-043, D-044)

- Tag `v1-sem-coerencia` no commit `ba5ca18`: estado das Fases 1 a 5.
- `WfcOptions.NeighborAffinity` (padrão 0): peso do sorteio × (1 + k · vizinhas colapsadas com o mesmo módulo). Com 0, os mapas são idênticos aos da v1 (hashes de regressão inalterados).
- `TileInfo.MoveCost` (padrão 1), lido de `moveCost` no JSON; o A\* do avaliador usa o custo (heurística Manhattan continua admissível). `V_conn` não muda.
- `configs/tileset-v2.json` (`hybrid-10-v2`), configs e normalização da v2 em `configs/fase-5b-coerencia/`.
- Testes: +6 no Core (afinidade, tileset-v2), +3 na Avaliação (custo de terreno). Total 80.

## 2026-11-23 — Fase 5: FI-2Pop

- `src/Wfc.Evolution/Fi2PopWfc.cs`: FI-2Pop-WFC (D-039), com log de dinâmica populacional por época. Opção `Fi2PopOptions.InfeasibleQualityTieBreak` (padrão 0) aguardando decisão.
- Runner `run` aceita `group: "G3"`; grava `dynamics.csv` além de `runs.csv`, `curve.csv` e `maps/`.
- `tests/Wfc.Evolution.Tests/Fi2PopTests.cs`: 6 testes (roteamento, divisão 25/25, populações não esvaziam, elitismo por população, migrações, determinismo).

## 2026-11-23 — Teto da normalização (D-036) e pastas por fase

- Normalização sem teto: cada violação normalizada = bruta ÷ divisor, sem limite em 1. `ViolationSum` ≥ 0; WFC falho → soma +∞ (antes: 1 em cada violação). Opção `Cap` mantida só para reproduzir pilotos antigos (`configs/fase-2/pilot-normalized-32.json` fixa `"cap": true`).
- Documentação reorganizada por fase (`docs/fase-0-especificacao` a `docs/fase-3-baselines`, `docs/coordenacao`, `docs/referencias`), com um README por fase e um índice em `docs/README.md`. Configs em `configs/fase-1` a `configs/fase-3`; `tileset.json` e `normalization.json` continuam em `configs/`. Os nomes internos das configs (e portanto as pastas em `results/`) não mudaram. Caminhos citados nos documentos foram atualizados.

## 2026-11-23 — Fase 3: calibração oficial e G1

- `configs/normalization.json` **congelado**: divisores da SPEC 3.1 (iguais aos provisórios). A config da calibração provisória passou a ser a oficial (`configs/fase-3/calibration.json`).
- Comando `run` (`src/Wfc.Experiments/Baselines.cs`): G1 e G2 dirigidos por config, com `runs.csv`, `summary.json` e mapas por execução. Geração 1 do G2 = mapa do G1.
- `configs/fase-3/g1.json`: seeds-base dos experimentos 10 000 001 a 10 000 030.

## 2026-11-23 — Calibração provisória e piloto normalizado

- `configs/fase-3/calibration.json` e `configs/fase-2/pilot-normalized-32.json`. O comando `pilot` aceita `normalization` (divisores da SPEC 3.1); com ela, fitness = −Σ violações normalizadas.

## 2026-11-23 — Ponta solta graduada pela distância (D-034)

- `V_river` (a) passa de "1 por ponta solta" para "células que faltam até a foz" (`RiverEndpointGap`). O número de pontas continua em `RiverBadEndpoints`. Saídas `violations` do formato de mapa ganham `riverBadEndpoints` e `riverEndpointGap` (sem mudança de schema).

## 2026-11-23 — Rio como linha (D-033)

- `V_river` (b) passa a cobrar todo componente sem forma de linha (anel ou bifurcação). Campo `RiverClosedLoops` renomeado para `RiverNotLine`.
- Presença medida pelo maior rio em linha (`LongestRiverLine`), com comprimento sem células vizinhas de borda e lago. As opções experimentais `CountAnyRiver` e `ExcludeLakeAdjacent` foram removidas (a D-033 incorpora as duas).
- Configs dos pilotos 2 a 5 removidas: dependiam de código que mudou. Para reproduzi-los, use o commit em que rodaram. Config nova: `configs/fase-2/pilot-riverline-32.json`.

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
