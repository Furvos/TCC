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

Cada execução gera N mapas com seeds do WFC derivadas da seed-base; **a geração 1 é sempre o mapa do G1** (conferido: 60 de 60 idênticos). O mapa entregue é o melhor factível por qualidade ou, sem factível, o de menor soma normalizada de violações (Factibilidade zero no G1, D-029).

### G2 32×32 — N = 300 mil (Orçamento em duas etapas, D-037)

`configs/fase-3/g2-32.json`: mesmas 30 seeds-base do G1 (10 000 001 a 10 000 030). Rodado na máquina de nuvem do Claude, 2 execuções em paralelo, 77,6 min no total (~310 s por execução; WFC 0,98 ms e avaliação 0,05 ms por geração).

| Métrica | G1 32×32 | G2 32×32 (N = 300 mil) |
|---|---|---|
| Gerações de WFC por execução | 1 | 300 000 |
| Mapas factíveis entre **todas** as gerações | 0 de 30 | **0 de 9 000 000** |
| Execuções com algum factível | 0 de 30 | 0 de 30 |
| Índice de conectividade (mapa entregue) | 100% | 100% |
| Soma normalizada de violações (média ± dp) | 1,803 ± 0,317 | 0,765 ± 0,043 |
| `V_river` bruto (média) | 103,4 | 37,6 |
| `V_mountain` bruto (média) | 4,2 | 0,03 |
| `V_presence` bruto (média) | 15,6 | 11,1 |
| Maior rio em linha (média, células) | — | 4,9 (exigido: 16) |
| Maior cadeia de montanhas (média) | — | 21,3 |
| Entropia de módulos (bits) | 2,445 | 2,609 |
| Hamming médio entre pares | 0,772 | 0,798 |
| Jensen–Shannon médio (padrões 2×2) | 0,251 | 0,254 |
| Geração do mapa entregue (média; mínimo) | 1 | 116 492; 267 |

**Leitura:**
- Nem 9 milhões de mapas do WFC puro produziram um factível: filtrar não basta.
- O G2 escolhe mapas "menos ruins": com **lagos grandes** (rio encostado em lago não tem ponta solta) e cadeias de montanha grandes, mas o rio continua curto (4,9 células para 16 exigidas). Figura: `figuras/g1_vs_g2_32.png` (G1 à esquerda, dois mapas G2 à direita).
- Comparação preliminar, não é resultado do G3: com o mesmo orçamento de 300 mil gerações, o GA de uma população chegou a 0 (mapa factível) em 3 de 5 seeds no piloto 8 (`docs/fase-2-avaliacao/PILOTOS.md`, com teto na normalização e seeds de piloto).

### G2 64×64

Aguardando o orçamento do 64×64 (Orçamento em duas etapas, D-037), que será decidido depois de um piloto do FI-2Pop na Fase 5.

Comando: `dotnet run --project src/Wfc.Experiments -c Release -- run configs/fase-3/g2-32.json`
