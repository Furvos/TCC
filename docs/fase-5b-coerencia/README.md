# Fase 5b — Rodada de coerência (D-042)

Os mapas factíveis da v1 eram ruído (floresta, colina, caminho e ponte misturados ao acaso) e a sinuosidade era sempre 0. A rodada adiciona regras de coerência em três etapas, com piloto do G3 32×32 (seeds 4 000 001 a 010, 300 mil gerações) depois de cada uma. **Critério de parada:** menos de 3 de 10 seeds factíveis → a regra da etapa é afrouxada ou vira iteração futura (alternativa: grupo "G3 com semente").

A versão anterior está na tag git `v1-sem-coerencia` (D-044). As pastas das Fases 1 a 5 valem para a v1.

| Etapa | Conteúdo | Status |
|---|---|---|
| 1 | Tileset `hybrid-10-v2`, afinidade de vizinhança k = 1 no WFC, custo de terreno no A\* (D-043) | **feita: 10 de 10 factíveis** |
| 2 | `V_road`: estrada ligando spawn e objetivo (D-045) | 0 de 10; afrouxada (D-046): 2 de 10 — **rodada encerrada na etapa 1** |
| 3 | Violação graduada de rio separando spawn e objetivo | **não feita: iteração futura** |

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

## Etapa 2 — `V_road` (D-045)

`V_road` = (a) células fora da estrada no melhor percurso spawn→objetivo + (b) células de estrada órfãs (componentes que não tocam esse percurso). Ligada por `requireRoad: true`.

**G1** (2000 mapas): 100% dos mapas com `V_road` > 0. Calibração (P95, 200 mapas): 32 → 63; 64 → 171. Em média, no 32×32, 27 células fora da estrada e 21 órfãs; no 64×64, 59 e 68.

**Piloto G3 32×32** (`results/coh2-g3-32`, 28,4 min): **0 de 10 factíveis.**

| Seed | Soma | V_river | V_presence | V_road (fora + órfãs) |
|---|---|---|---|---|
| 001 | 0,326 | 8 | 0 | 15 (4 + 11) |
| 002 | 0,288 | 6 | 0 | 14 (8 + 6) |
| 003 | 0,951 | 3 | 9 | 28 (18 + 10) |
| 004 | 0,188 | 7 | 0 | 7 (2 + 5) |
| 005 | 0,217 | 2 | 1 | 9 (4 + 5) |
| 006 | 0,418 | 3 | 4 | 11 (8 + 3) |
| 007 | 0,442 | 1 | 7 | 4 (2 + 2) |
| 008 | 0,448 | 2 | 6 | 7 (5 + 2) |
| 009 | 0,184 | 11 | 0 | 4 (2 + 2) |
| 010 | 0,434 | 5 | 6 | 4 (3 + 1) |

`V_conn` e `V_mountain` zeraram em todas. Mediana da melhor soma por geração: 0,82 (50 mil) → 0,62 (100 mil) → 0,49 (200 mil) → 0,37 (300 mil), ainda descendo; na etapa 1 a mediana chegou a 0 por volta de 150 mil. Com a estrada, o rio e a presença também deixaram de zerar: as restrições competem pelas mesmas células dentro do orçamento.

## Etapa 2 afrouxada — `V_road` sem órfãs (D-046)

Só a parte (a): a estrada precisa ligar spawn e objetivo; tiles de estrada soltos são tolerados (continuam medidos em `roadOrphans`). Divisor recalibrado: 32 → 40; 64 → 97.

**Piloto G3 32×32** (`results/coh2b-g3-32`, 28,7 min): **2 de 10 factíveis** (seeds 008 e 009).

| Seed | Factível | Soma | V_river | V_presence | V_road | Órfãs | Qualidade | Sinuosidade |
|---|---|---|---|---|---|---|---|---|
| 001 | não | 0,021 | 2 | 0 | 0 | 57 | — | — |
| 002 | não | 0,299 | 1 | 5 | 1 | 46 | — | — |
| 003 | não | 0,135 | 1 | 0 | 5 | 30 | — | — |
| 004 | não | 0,021 | 2 | 0 | 0 | 84 | — | — |
| 005 | não | 0,032 | 3 | 0 | 0 | 53 | — | — |
| 006 | não | 0,076 | 7 | 0 | 0 | 89 | — | — |
| 007 | não | 0,043 | 4 | 0 | 0 | 61 | — | — |
| 008 | **sim** | 0 | 0 | 0 | 0 | 56 | 0,597 | 0 |
| 009 | **sim** | 0 | 0 | 0 | 0 | 84 | 0,592 | 0 |
| 010 | não | 0,010 | 1 | 0 | 0 | 37 | — | — |

Abaixo do critério (3 de 10): pelo plano da D-046, **a rodada termina na etapa 1** e a Fase 6 roda com ela. Observações para o artigo:

- A estrada ligando spawn e objetivo foi construída em 8 de 10 seeds; o que faltou foi fechar o rio ao mesmo tempo (1 a 7 células).
- Sem cobrar as órfãs, o GA espalhou estrada pelo mapa (30 a 89 tiles soltos, contra ~21 no G1): ficar com estrada sobrando é barato.
- Nos 2 factíveis, a qualidade voltou a ~0,59 e a sinuosidade a 0: como estrada e grama custam o mesmo no A\*, o percurso medido corta caminho pela grama em vez de seguir a estrada sinuosa. Exigir estrada, do jeito definido, piora a métrica de qualidade.
- Figura: `figuras/g3_32_etapa2b_mapas.png` (seeds 008 e 009, factíveis; 010, a 1 célula de rio).

## Conclusão da rodada

A versão usada na Fase 6 é a **v2 = etapa 1** (D-043): `configs/tileset-v2.json`, `solver.neighborAffinity = 1`, custo de terreno no A\*, normalização `configs/fase-5b-coerencia/normalization.json`, sem `V_road`. As configs da Fase 6 (`configs/fase-6/`, nomes terminados em `-v2`) já apontam para ela. O código de `V_road` fica no repositório, desligado por padrão, para a iteração futura (estrada + rio separando spawn e objetivo, com ponte).
