# Fase 1 — Núcleo WFC

**Concluída em 22/11/2026** (portão aprovado).

## Objetivo

Reescrever o WFC do zero, fora da Unity, rápido o bastante para um algoritmo genético (o antigo levava 2,8 s por mapa) e determinístico (mesma seed → mesmo mapa).

## O que foi feito

- `src/Wfc.Core` (netstandard2.1, sem dependências): WFC Simple Tiled Model com vizinhança de 4, domínios em bitset, célula de menor entropia, propagação AC-3, backtracking real com trail, pesos por célula (o hook do cromossomo), células fixas (borda e âncoras), PRNG PCG32 e logaritmo determinístico.
- `src/Wfc.IO`: leitura do tileset e formato de mapa v1 (`docs/MAP_FORMAT.md`, `samples/map.schema.v1.json`).
- `tests/Wfc.Core.Tests`: 24 testes (determinismo, adjacência, backtracking num tileset restritivo, células fixas, boost, formato de mapa).

## Resultados

Benchmark oficial no Windows (detalhes em `BENCHMARK.md`):

| Área interna | Média | Mediana | p95 | Contradições / backtracks |
|---|---|---|---|---|
| 32×32 | 1,36 ms | 0,97 ms | 3,45 ms | 0 / 0 |
| 64×64 | 10,1 ms | 9,58 ms | 12,6 ms | 0 / 0 |

- Cerca de 2000 vezes mais rápido que o sistema antigo no 32×32.
- Determinismo entre plataformas confirmado: o hash de referência gerado no Linux passou no Windows com o xUnit real.
- Zero contradições em 21 000 mapas com o tileset aprovado, com o contador validado num tileset de 3 cores (milhares de contradições).
- Um bug real foi pego pelos testes: a fila da propagação parecia vazia quando cheia, e a propagação nunca rodava. O sintoma era o mesmo "0,0 backtracks" do sistema antigo (`docs/CHANGELOG.md`).

## Decisões desta fase

Núcleo sem dependências (D-018), Aleatoriedade determinística (D-019), Escolha da célula no WFC (D-020), Backtracking e seus limites (D-021), Tiles de peso 0 fora das células livres (D-022), Distância mínima das âncoras (D-023), Coordenadas do formato de mapa (D-024), Testes sem NuGet (D-025), **Backtracking vira dado descritivo (D-026)**.

## Arquivos

| O quê | Onde |
|---|---|
| Código | `src/Wfc.Core`, `src/Wfc.IO` |
| Testes | `tests/Wfc.Core.Tests` (e `tests/XunitShim` para rodar sem NuGet) |
| Configs | `configs/fase-1/benchmark.json`, `contradiction-check.json`, `samples.json` |
| Mapas de exemplo | `samples/` |
| Benchmark | `BENCHMARK.md` |

## Como reproduzir

```bash
dotnet test -c Release
dotnet run --project src/Wfc.Experiments -c Release -- bench configs/fase-1/benchmark.json
dotnet run --project src/Wfc.Experiments -c Release -- sample configs/fase-1/samples.json
```

## Para o artigo

- O custo por mapa é o que torna o GA viável: 300 mil gerações custam ~7 min no 32×32, contra ~9 dias no sistema antigo.
- O zero de backtracking é um achado, não um defeito: o WFC resolve o local sem esforço e falha só no global, que é o argumento do trabalho (D-026).
