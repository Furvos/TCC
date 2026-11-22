# CHANGELOG

Mudanças de código, formato e métricas. Mudança de métrica depois do início dos experimentos exige registro aqui e nova rodada dos grupos afetados.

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
