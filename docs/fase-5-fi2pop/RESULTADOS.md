# Fase 5 — Primeiros resultados do FI-2Pop (G3)

Execuções de 23/11/2026 na máquina de nuvem do Claude (2 em paralelo). 32×32, **mesmas 10 seeds de piloto** (4 000 001 a 4 000 010) e **mesmo orçamento** (300 mil gerações de WFC) do teste de sanidade da Fase 4. Normalização congelada sem teto. Não são os experimentos oficiais (Fase 6, 30 seeds de experimento).

Configs: `configs/fase-5/g3-32-sanity-seeds.json` (G3), `configs/fase-4/sanity-g2.json` (G2), `configs/fase-4/sanity-ga.json` (GA de uma população).

## Comparação

| | G2 (WFC best-of-N) | GA de uma população | **G3 (FI-2Pop)** |
|---|---|---|---|
| Execuções com factível | 0 de 10 | 7 de 10 | **5 de 10** |
| Melhor soma ao fim, mediana [Q1–Q3] | 0,735 [0,721–0,776] | 0,000 [0,000–0,012] | 0,003 [0,000–0,011] |
| Qualidade do mapa entregue (factíveis) | — | 0,517 – 0,666 | **0,596 – 0,600** |

Seeds em que **os dois** algoritmos genéticos chegaram a factível (4 000 002, 004, 007, 008, 009): qualidade do G3 de 0,596 a 0,600, contra 0,517 a 0,595 do GA de uma população.

Curvas (mediana e quartis da melhor soma por geração): `figuras/curvas_g2_ga_g3_32.png`.

| Gerações | G2 | GA de uma população | G3 |
|---|---|---|---|
| 50 mil | 0,836 | 0,033 | 0,030 |
| 100 mil | 0,801 | 0,016 | 0,019 |
| 200 mil | 0,755 | 0,005 | 0,005 |
| 300 mil | 0,735 | 0,000 | 0,003 |

## Dinâmica populacional

Figura `figuras/dinamica_g3_32.png` (`analysis/plot_dynamics.py`):

- Até o primeiro factível, só existe a população infactível (60 indivíduos). **Nesse trecho o G3 é o mesmo algoritmo do GA de uma população**: os 50 filhos vêm da infactível, com a mesma fitness e a mesma substituição. A única diferença é a ordem da lista (o G3 a ordena ao truncar), que muda o sorteio do torneio. A diferença 5 × 7 em 10 seeds é variação aleatória, não efeito do método.
- Depois do primeiro factível, a população factível fica pequena (**10 a 15 indivíduos**): **cerca de 22 dos 25 filhos de pais factíveis nascem infactíveis** (migração factível → infactível). Com p_mut = 0,04, cada filho tem ~40 genes alterados no 32×32, o que quase sempre quebra o rio.
- A migração infactível → factível é rara (perto de 0 por época): novos factíveis vêm quase só da própria população factível.
- **A qualidade estaciona em ~0,60.** Nos 5 mapas factíveis: sinuosidade 0, alcance ~0,99, variedade 0,8. O caminho spawn→objetivo segue reto (o terreno é quase todo navegável) e a população factível, pequena e com filhos frágeis, não consegue explorar mapas com caminho mais longo.

## Piloto no 64×64

Ver `PILOTO_64.md`: nenhum factível em 300 mil gerações nas 2 seeds; uma terminou a 0,017, com o rio de 32 células pronto.

## Variante exploratória: mutação 0,01 na população factível

Hipótese testada: a qualidade estaciona porque a mutação de 0,04 destrói quase todos os filhos factíveis. Config `configs/fase-5/g3-32-mutF001.json` (`fi2pop.feasibleMutationProbability = 0.01`; a infactível segue com 0,04). Mesmas 10 seeds, 32×32, 300 mil gerações. Figura: `figuras/dinamica_g3_32_mutF001.png`.

| | G3 padrão (0,04) | G3 com 0,01 na factível |
|---|---|---|
| Execuções com factível | 5 de 10 | 5 de 10 (as mesmas seeds) |
| Tamanho médio da população factível | 12,4 | **21,9** |
| Filhos factíveis que migram para a infactível, por época | 22,7 de 25 | **13,2 de 25** |
| Factíveis gerados (seeds 002/004/007/008/009) | 9 261 / 17 941 / 4 540 / 12 449 / 4 193 | 56 934 / 77 728 / 20 889 / 63 654 / 20 137 |
| Qualidade do mapa entregue | 0,596 – 0,600 | **0,596 – 0,599** |
| Sinuosidade / variedade | 0 / 0,8 | 0 / 0,8 |

Conclusão: a mutação menor quase dobra a população factível e gera de 4 a 5 vezes mais factíveis, **mas não muda a qualidade**. O teto de ~0,60 não vem da fragilidade dos filhos: vem de a sinuosidade ser 0 em todos os mapas (com terreno quase todo navegável, o caminho mais curto spawn→objetivo é sempre reto) e de a variedade ficar em 4 de 5 categorias. Variante exploratória; não entra na Fase 6 sem decisão.
