# Teste de sanidade — GA de uma população × G2 (Teste de sanidade adaptado, D-038)

Execução de 23/11/2026 na máquina de nuvem do Claude (2 processos em paralelo). 32×32, 10 seeds de piloto (4 000 001 a 4 000 010), **300 mil gerações de WFC por execução** nos dois lados, normalização congelada sem teto (`configs/normalization.json`, D-036).

- **GA:** Genetic-WFC de uma população com os parâmetros do artigo (D-030), fitness = −soma das violações normalizadas (o papel da população infactível do FI-2Pop). Config `configs/fase-4/sanity-ga.json`.
- **G2:** WFC best-of-N com N = 300 mil. Config `configs/fase-4/sanity-g2.json`.

## Resultado

| | GA de uma população | G2 (WFC best-of-N) |
|---|---|---|
| Execuções que chegaram a factível | **7 de 10** | **0 de 10** |
| Geração do primeiro factível (mediana; mín.–máx.) | 120 722 (20 006 – 268 907) | — |
| Melhor soma normalizada ao fim (média) | 0,006 (máx. 0,027) | 0,746 (0,707 – 0,808) |

Mediana e quartis da melhor soma ao longo das gerações (figura `figuras/sanidade_ga_vs_g2.png`):

| Gerações | GA: mediana [Q1–Q3] | G2: mediana [Q1–Q3] |
|---|---|---|
| ~5 mil | 2,605 [2,489–2,706]* | 0,905 [0,878–0,929] |
| 50 mil | 0,033 [0,022–0,041] | 0,836 [0,736–0,848] |
| 100 mil | 0,016 [0,011–0,020] | 0,801 [0,730–0,836] |
| 150 mil | 0,011 [0,000–0,020] | 0,788 [0,730–0,820] |
| 200 mil | 0,005 [0,000–0,016] | 0,755 [0,726–0,789] |
| 300 mil | **0,000 [0,000–0,012]** | **0,735 [0,721–0,776]** |

\* Valor da população inicial: o primeiro registro do GA depois dela é na geração 5 060.

## Leitura

- **Portão da Fase 4 ("curva de fitness crescente e consistente entre runs"): atendido.** A fitness (−soma) sobe em todas as execuções e os quartis ficam estreitos.
- O GA começa **pior** que o G2: cromossomos aleatórios com boost forte (×1000) produzem mapas mais quebrados que o WFC com os pesos-base. Ele ultrapassa o G2 antes de 10 mil gerações.
- O G2 melhora devagar e estaciona em ~0,74: sortear mais mapas não constrói um rio longo.
- As 3 execuções do GA sem factível terminaram a 3–5 células de distância (pontas soltas a ligar), com rio de 16 e cadeia de 8 prontos.
- Isto ainda é o GA de **uma** população. O FI-2Pop (Fase 5) acrescenta a população factível, que otimiza a qualidade.
