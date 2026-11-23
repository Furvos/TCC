# Fase 3 — Baselines G1 e G2

## Calibração oficial (SPEC 3.1)

`configs/fase-3/calibration.json` → `configs/normalization.json` (**congelado em 23/11/2026**). 200 mapas G1 por tamanho, seeds 5 000 000 a 5 000 199, percentil 95 (nearest-rank) das violações brutas; percentil 0 → divisor 1.

| Tamanho | `V_conn` | `V_river` | `V_mountain` | `V_presence` |
|---|---|---|---|---|
| 32×32 | 1 (p95 = 0) | 184 | 9 | 20 |
| 64×64 | 1 (p95 = 0) | 839 | 27 | 30 |

Os valores repetem a calibração provisória do piloto 8 (mesmo procedimento, mesmas seeds, código determinístico).

## G1 — WFC tradicional (substitui a tabela da "Fase 1" antiga)

`configs/fase-3/g1.json`: 30 seeds-base por tamanho (10 000 001 a 10 000 030), uma geração de WFC por seed. Rodado na máquina de nuvem do Claude; mapas em `results/phase3-g1/maps/` (não versionados: `results/` está no `.gitignore`; reproduza com o comando abaixo).

| Métrica | Sistema antigo (32×32, 10 seeds) | G1 novo 32×32 (30 seeds) | G1 novo 64×64 (30 seeds) |
|---|---|---|---|
| Índice de conectividade | 70% | **100%** | **100%** |
| Mapas factíveis | — (não havia definição) | **0%** | **0%** |
| Soma normalizada de violações (média ± dp) | — | 1,803 ± 0,317 | 2,374 ± 0,231 |
| `V_river` bruto (média) | — | 103,4 | 647,4 |
| `V_mountain` bruto (média) | — | 4,2 | 17,8 |
| `V_presence` bruto (média) | — | 15,6 | 28,6 |
| Tempo por mapa | 2797,3 ms | 1,36 ms* | 10,1 ms* |
| Backtracks | 0,0 | 0 (0 contradições) | 0 (0 contradições) |
| Entropia de módulos (bits, média) | 2,665 | 2,445 | 2,493 |
| Hamming médio entre pares | — | 0,772 | 0,774 |
| Jensen–Shannon médio (padrões 2×2) | — | 0,251 | 0,070 |

\* Tempo do benchmark oficial da Fase 1 no Windows (`docs/fase-1-wfc/BENCHMARK.md`). Os tempos desta rodada saíram inflados (outro processo rodava em paralelo e não houve aquecimento) e não devem ser usados.

Comando: `dotnet run --project src/Wfc.Experiments -c Release -- run configs/fase-3/g1.json`

### O que não se compara

O sistema antigo usava outro tileset, outra definição de conectividade e outra implementação; o código não está disponível para conferir. A coluna antiga fica como referência histórica, não como baseline.

### Análise do "0,0 backtracks" do sistema antigo

O sistema novo também tem zero backtracking com o tileset aprovado, mas agora sabemos por quê:

1. **O contador funciona.** No teste com o tileset de 3 cores, ele registra milhares de contradições e backtracks, e todos os mapas resolvidos são válidos.
2. **O tileset não gera contradições.** Com propagação de arco, cada colocação remove dos vizinhos as opções incompatíveis, e módulos como grama e caminho aceitam quase qualquer vizinho. Em 21 000 mapas, nenhuma contradição (`docs/fase-1-wfc/BENCHMARK.md`). Isso virou a decisão Backtracking vira dado descritivo (D-026).
3. **O mesmo sintoma pode vir de um bug.** Na primeira versão do sistema novo, a fila da propagação estava quebrada (`docs/CHANGELOG.md`): a propagação nunca rodava, os mapas saíam com pares de vizinhos inválidos e o contador marcava 0. Sem o código antigo, não dá para saber qual das duas causas valia lá; a diferença é que o sistema novo tem um teste que confere a adjacência de cada mapa.

Sobre a conectividade (70% antes, 100% agora): com o tileset aprovado, as células não navegáveis ficam espalhadas e não formam barreiras. A conectividade só passa a ser um desafio quando a factibilidade exige rios longos (D-031, D-033), que podem separar o spawn do objetivo.

## G2 — WFC best-of-N

Implementado (`configs/fase-3/g2.json` quando o orçamento for decidido). Cada execução gera N mapas com seeds do WFC derivadas da seed-base; **a geração 1 é sempre o mapa do G1** (conferido: 60 de 60 idênticos). Registra o número de factíveis, a geração do primeiro factível e o mapa entregue: o melhor factível por qualidade, ou, sem factível, o de menor soma normalizada de violações (Factibilidade zero no G1, D-029).

Aguardando o orçamento (decisão 6).
