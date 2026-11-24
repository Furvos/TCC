# Fase 5b — Rodada de coerência (D-042)

Os mapas factíveis da v1 eram ruído (floresta, colina, caminho e ponte misturados ao acaso) e a sinuosidade era sempre 0. A rodada adiciona regras de coerência em três etapas, com piloto do G3 32×32 (seeds 4 000 001 a 010, 300 mil gerações) depois de cada uma. **Critério de parada:** menos de 3 de 10 seeds factíveis → a regra da etapa é afrouxada ou vira iteração futura (alternativa: grupo "G3 com semente").

A versão anterior está na tag git `v1-sem-coerencia` (D-044). As pastas das Fases 1 a 5 valem para a v1.

| Etapa | Conteúdo | Status |
|---|---|---|
| 1 | Tileset `hybrid-10-v2`, afinidade de vizinhança k = 1 no WFC, custo de terreno no A\* (D-043) | **feita: 10 de 10 factíveis** |
| 2 | Violação graduada de caminho fragmentado | próxima |
| 3 | Violação graduada de rio separando spawn e objetivo | depois da 2 |

Configs: `configs/fase-5b-coerencia/`. Tileset: `configs/tileset-v2.json`. Normalização da v2: `configs/fase-5b-coerencia/normalization.json`.

## Protótipo (antes da D-043)

60 mapas G1 32×32 por variante, seeds 1 a 60. "Isoladas" = células internas sem nenhuma vizinha (vizinhança de 4) com o mesmo módulo.

| Variante | Isoladas | Sinuosidade média com custo de terreno |
|---|---|---|
| hybrid-10 (v1) | 33% | 0,025 |
| Tileset mais restrito | 22% | 0,045 |
| Tileset mais restrito + afinidade k = 1 (**escolhida**) | 9% | 0,076 |
| Tileset mais restrito + afinidade k = 3 | 5% | 0,078 (manchas bloqueiam o caminho) |

## Etapa 1 — medições

**Benchmark** (500 mapas, nuvem, 2 núcleos): 32×32 1,13 ms; 64×64 12,3 ms; 100% de sucesso, nenhuma contradição.

**G1** (2000 mapas por tamanho, seeds 3 000 000+):

| | v1 32×32 | v2 32×32 | v1 64×64 | v2 64×64 |
|---|---|---|---|---|
| Factíveis | 0% | 0% | 0% | 0% |
| Conectados (spawn → objetivo) | 100% | **86,7%** | 100% | **70,5%** |

As manchas de montanha e lago passam a bloquear o caminho em parte dos mapas: `V_conn` deixa de ser trivial.

**Normalização v2** (P95 de 200 mapas G1, seeds 5 000 000+): 32 → conn 1, river 91, mountain 13, presence 19; 64 → conn 2, river 319, mountain 41, presence 31.

**Piloto G3 32×32** (`results/coh1-g3-32`, 28,5 min na nuvem):

| | G3 v1 | **G3 v2 (etapa 1)** |
|---|---|---|
| Execuções com factível | 5 de 10 | **10 de 10** |
| Qualidade do mapa entregue | 0,596 – 0,600 | **0,621 – 0,768** |
| Sinuosidade > 0 | 0 de 5 | **9 de 10** (até 0,363) |
| Variedade = 1 (5 categorias) | 0 de 5 | 5 de 10 |
| Células isoladas (média, mapas entregues) | 32,1% | 14,9% |
| Primeira geração factível (mediana) | ~62 mil | ~111 mil |

Critério de parada atendido com folga (10 ≥ 3): segue para a etapa 2.

Figuras: `figuras/g3_32_etapa1_mapas.png` (seeds 005 e 001 da v2; à direita, o mapa da seed 002 da v1 para comparação) e `figuras/dinamica_g3_32_etapa1.png`.

**O que ainda falta:** os tiles de caminho continuam espalhados, sem formar estrada (etapa 2); o rio pode ficar num canto sem relação com o percurso (etapa 3).
