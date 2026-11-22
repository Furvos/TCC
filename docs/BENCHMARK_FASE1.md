# Benchmark da Fase 1 — WFC (`Wfc.Core`)

Execução de 22/11/2026, G1 (uma execução do WFC por seed-base, com borda e âncoras pré-fixadas), tileset `hybrid-10`.

## Resultado oficial — Windows do Nícolas

Windows 10 (build 19045), x64, 4 processadores lógicos, .NET 8.0.21, Release, commit `8bbd8ca`. Config `configs/phase1-benchmark.json` (500 seeds por tamanho, 30 de aquecimento).

| Área interna | Média (ms) | Desvio (ms) | Mediana (ms) | p95 (ms) | Mín. (ms) | Máx. (ms) | Sucesso | Contradições / backtracks |
|---|---|---|---|---|---|---|---|---|
| 32×32 | 1,359 | 1,212 | 0,966 | 3,451 | 0,838 | 14,964 | 100% | 0 / 0 |
| 64×64 | 10,104 | 1,392 | 9,582 | 12,572 | 8,768 | 22,884 | 100% | 0 / 0 |

Meta (≤ 20 ms em média no 32×32): **atingida**. A mediana é igual à da nuvem. No 32×32, 30 dos 500 mapas passaram de 3 ms e puxaram o p95; estão espalhados ao longo da execução (não no início), o que indica interferência de outros processos da máquina e não aquecimento do JIT. Os 24 testes passaram com o xUnit real, incluindo o hash de referência gerado no Linux: o determinismo entre plataformas está confirmado.

## Resultado na nuvem (referência e checagem de contradições)

**Ambiente:** máquina virtual de nuvem do Claude, Ubuntu 24.04, x64, 2 vCPUs Intel Xeon 2,1 GHz, .NET 8.0.34, Release, uma thread. Os números oficiais são os do Windows, acima.

Configs: `configs/phase1-benchmark.json` (seeds 1 000 000 a 1 000 499, 30 de aquecimento) e `configs/phase1-contradiction-check.json` (seeds 2 000 000 a 2 009 999). Limites do solver: 1000 backtracks por tentativa, 4 recomeços. Tempo medido dentro do solver (Stopwatch), sem a escrita em disco.

## Tempo por mapa (500 seeds por tamanho)

| Área interna | Grade com borda | Média (ms) | Desvio (ms) | Mediana (ms) | p95 (ms) | Máx. (ms) | Sucesso |
|---|---|---|---|---|---|---|---|
| 32×32 | 34×34 | 1,067 | 0,528 | 0,966 | 1,156 | 5,144 | 100% |
| 64×64 | 66×66 | 10,032 | 1,051 | 9,914 | 12,616 | 14,046 | 100% |

Meta do prompt (≤ 20 ms em média no 32×32): **atingida** nesta máquina, com folga de ~19×.

O 64×64 custa ~9,4× o 32×32 para 3,8× mais células: a escolha da célula de menor entropia é uma varredura linear a cada passo (custo quadrático no número de células). Dá para trocar por uma fila de prioridade se o orçamento do 64×64 apertar.

## Contradições e backtracking (10 000 seeds por tamanho)

| Área interna | Mapas | Média (ms) | p95 (ms) | Contradições | Backtracks | Recomeços | Falhas |
|---|---|---|---|---|---|---|---|
| 32×32 | 10 000 | 0,990 | 1,328 | 0 | 0 | 0 | 0 |
| 64×64 | 10 000 | 9,812 | 13,420 | 0 | 0 | 0 | 0 |

Nenhuma contradição em 20 000 mapas. Pela regra do três, a taxa real fica abaixo de 3/10 000 = 0,03% por mapa em cada tamanho (95% de confiança).

O contador funciona: no teste `RestrictiveTileset_TriggersBacktrackingAndStillValid` (coloração com 3 cores, 50 grades 20×20) ele registra milhares de contradições e backtracks, e todos os mapas resolvidos respeitam a adjacência. O zero, portanto, é uma propriedade do tileset `hybrid-10` com propagação de arco, não um defeito de contagem.

## Frequência dos módulos na área interna (500 mapas 32×32)

| grass | forest | hill | path | river | sand | mountain | lake | bridge |
|---|---|---|---|---|---|---|---|---|
| 38,1% | 20,5% | 13,4% | 13,0% | 5,6% | 3,9% | 2,6% | 2,5% | 0,4% |

Peso relativo no tileset (para comparar): grass 30,9% · forest 18,6% · path 12,4% · hill 10,3% · mountain 8,2% · river, lake e sand 6,2% cada · bridge 1,0%. Montanha e lago saem bem abaixo do peso, porque têm poucos vizinhos permitidos.

## Como reproduzir

```bash
dotnet run --project src/Wfc.Experiments -c Release -- bench configs/phase1-benchmark.json
dotnet run --project src/Wfc.Experiments -c Release -- bench configs/phase1-contradiction-check.json
```

Saída em `results/<nome da config>/` (`runs.csv` por mapa e `summary.json` com ambiente, commit e estatísticas).
