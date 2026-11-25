# Resultados — Fase 6

Experimentos oficiais da versão v2 (tileset `hybrid-10-v2`, afinidade de vizinhança k = 1, custo de terreno no A\*; D-043), rodados no Windows do Nícolas entre 23 e 24/11/2026. Configs: `configs/fase-6/*.json`. Dados: `results/phase6-*-v2/`. Estatística: `analysis/stats_fase6.py` → `docs/fase-6-experimentos/stats.json`. Figuras: `docs/fase-6-experimentos/figuras/`.

**Desenho.** 3 grupos × 2 tamanhos × 30 seeds-base (10 000 001 a 10 000 030, as mesmas em todos os grupos). G1 = WFC, 1 mapa por seed. G2 = WFC best-of-N, N = 300 mil gerações. G3 = FI-2Pop-WFC, 300 mil gerações (D-037, D-041). Mapa entregue: melhor factível por qualidade; sem factível, menor soma de violações normalizadas.

**Testes.** Contínuas: Kruskal-Wallis; Mann-Whitney bilateral par a par com correção de Holm; delta de Cliff (|δ| < 0,147 desprezível, < 0,33 pequeno, < 0,474 médio, senão grande); IC 95% da mediana por bootstrap (10 000 reamostras). Proporções: exato de Fisher par a par com Holm; IC 95% por bootstrap. Nível de significância 0,05.

## 1. Factibilidade e conectividade

**Tabela 1 — Mapas factíveis e conectados (mapa entregue, 30 seeds por célula)**

| Tamanho | Grupo | Factíveis | IC 95% | Conectados |
|---|---|---|---|---|
| 32×32 | G1 | 0 (0%) | — | 28 (93%) |
| 32×32 | G2 | 0 (0%) | — | 30 (100%) |
| 32×32 | G3 | **17 (57%)** | 40% – 73% | 30 (100%) |
| 64×64 | G1 | 0 (0%) | — | 15 (50%) |
| 64×64 | G2 | 0 (0%) | — | 30 (100%) |
| 64×64 | G3 | 0 (0%) | — | 30 (100%) |

- 32×32, factíveis: G3 × G1 e G3 × G2, p (Holm) < 0,001; G1 × G2 sem diferença (ambos 0).
- 64×64, conectados: G1 × G2 e G1 × G3, p (Holm) < 0,001; G2 × G3 sem diferença.

## 2. Soma de violações do mapa entregue

Soma das violações normalizadas (0 = factível). Menor é melhor.

**Tabela 2 — Soma de violações: mediana [Q1 – Q3] e IC 95% da mediana**

| Tamanho | G1 | G2 | G3 |
|---|---|---|---|
| 32×32 | 1,670 [1,548 – 1,905]; IC 1,614 – 1,827 | 0,654 [0,623 – 0,668]; IC 0,632 – 0,664 | **0,000** [0,000 – 0,022]; IC 0,000 – 0,022 |
| 64×64 | 2,303 [2,015 – 2,816]; IC 2,089 – 2,619 | 1,276 [1,245 – 1,294]; IC 1,252 – 1,290 | **0,822** [0,755 – 0,974]; IC 0,766 – 0,925 |

**Tabela 3 — Comparações par a par da soma de violações**

| Tamanho | Kruskal-Wallis | Par | p (Holm) | δ de Cliff | Efeito |
|---|---|---|---|---|---|
| 32×32 | H = 79,7; p < 0,001 | G1 × G2 | < 0,001 | 1,00 | grande |
| | | G1 × G3 | < 0,001 | 1,00 | grande |
| | | G2 × G3 | < 0,001 | 1,00 | grande |
| 64×64 | H = 79,1; p < 0,001 | G1 × G2 | < 0,001 | 1,00 | grande |
| | | G1 × G3 | < 0,001 | 1,00 | grande |
| | | G2 × G3 | < 0,001 | 1,00 | grande |

δ = 1,00 significa separação completa: todo valor do primeiro grupo é maior que todo valor do segundo. Verificação pareada (mesmas seeds): o G3 teve soma menor que o G2 em **30 de 30 seeds** nos dois tamanhos (Wilcoxon, p < 0,001).

**Violações brutas (mediana) do mapa entregue**

| Tamanho | Grupo | V_conn | V_river | V_mountain | V_presence |
|---|---|---|---|---|---|
| 32×32 | G1 | 0 | 41,5 | 5 | 14 |
| 32×32 | G2 | 0 | 13 | 0,5 | 8 |
| 32×32 | G3 | 0 | 0 | 0 | 0 |
| 64×64 | G1 | 0,5 | 91,5 | 29,5 | 29 |
| 64×64 | G2 | 0 | 25,5 | 11,5 | 27 |
| 64×64 | G3 | 0 | 19 | 0 | 23,5 |

No 64×64, o G3 resolve conectividade e montanhas, mas não o rio nem a presença (o rio em linha precisa de 31 células longe de borda e lago).

Nas 13 execuções do G3 32×32 sem factível, a soma ficou em 0,011 a 0,088 (12 delas) e 0,327 (1): quase todas a 1 a 8 células de rio da factibilidade.

Curvas: `figuras/curvas_32.png` e `figuras/curvas_64.png` (mediana e quartis da melhor soma por geração). Boxplots: `figuras/box_soma_violacoes.png`.

## 3. Qualidade (só factíveis)

Só o G3 32×32 tem mapas factíveis; não há comparação estatística de qualidade entre grupos.

**Tabela 4 — Qualidade dos 17 mapas factíveis do G3 32×32**

| Medida | Valor |
|---|---|
| Qualidade, mediana [Q1 – Q3] | 0,685 [0,667 – 0,722] |
| IC 95% da mediana | 0,667 – 0,722 |
| Faixa | 0,597 – 0,851 |
| Sinuosidade, mediana | 0,128 (> 0 em 10 de 17) |
| Alcance, mediana | 0,994 |
| Variedade, mediana | 1,0 |

Boxplot: `figuras/box_qualidade.png`. Galeria (melhor mapa de cada grupo): `figuras/galeria_32.png` e `figuras/galeria_64.png`.

## 4. Variância estrutural e coerência

Medidas sobre os 30 mapas entregues de cada grupo (média sobre os 435 pares).

**Tabela 5 — Diversidade e ruído dos mapas entregues**

| Tamanho | Grupo | Hamming médio | Jensen–Shannon (padrões 2×2) | Entropia de tiles (bits, mediana) | Células isoladas |
|---|---|---|---|---|---|
| 32×32 | G1 | 0,738 | 0,248 | 2,18 | 10,0% |
| 32×32 | G2 | 0,733 | 0,211 | 2,11 | 8,6% |
| 32×32 | G3 | 0,569 | 0,133 | 1,67 | 15,4% |
| 64×64 | G1 | 0,740 | 0,119 | 2,06 | 7,4% |
| 64×64 | G2 | 0,724 | 0,095 | 1,90 | 6,3% |
| 64×64 | G3 | 0,527 | 0,042 | 1,51 | 15,1% |

Entropia: Kruskal-Wallis p < 0,001 nos dois tamanhos; G3 × G1 e G3 × G2 com p (Holm) < 0,001 e δ ≥ 0,93 (grande); G1 × G2 sem diferença.

Os mapas do G3 são **menos diversos** (Hamming e JS menores, entropia menor) e têm **mais células isoladas** que os do WFC puro. "Células isoladas" = células internas sem nenhuma vizinha (vizinhança de 4) com o mesmo módulo.

## 5. Custo computacional

**Tabela 6 — Custo por execução (mediana)**

| Tamanho | Grupo | Gerações | Tempo por execução | ms por geração | 1º factível (gerações) |
|---|---|---|---|---|---|
| 32×32 | G2 | 300 000 | 327 s | 1,09 | — |
| 32×32 | G3 | 299 960 | 335 s | 1,12 | 115 010 (32 061 – 261 161; n = 17) |
| 64×64 | G2 | 300 000 | 3 112 s | 10,37 | — |
| 64×64 | G3 | 299 960 | 2 902 s | 9,67 | — |

Tempos com 4 execuções em paralelo. O G3 gera 299 960 mapas (6 mil épocas × 50 filhos − 40) porque a época não é dividida. Backtracking: zero contradições, backtracks e recomeços nos cerca de 36 milhões de mapas gerados pelos grupos G2 e G3.

## 6. Dinâmica do FI-2Pop

`figuras/dinamica_g3_32.png` e `figuras/dinamica_g3_64.png`.

- **32×32 (17 execuções com factível):** depois do primeiro factível, a população factível tem mediana de 11,9 indivíduos; por época, 23,2 dos 25 filhos de pais factíveis migram para a infactível e 0,09 fazem o caminho contrário.
- **64×64: nenhuma execução chegou a factível.** A população factível ficou vazia o tempo todo. Antes do primeiro factível o FI-2Pop é idêntico a um GA de uma população minimizando violações (Fase 5), então **no 64×64 a parte de duas populações nunca foi exercitada**: o ganho do G3 sobre o G2 nesse tamanho é o ganho da busca evolutiva guiada, não do FI-2Pop em si.

## 7. Leitura dos resultados e ameaças à validade

- **Factibilidade.** Com as restrições adotadas, só o G3 produziu mapas factíveis, e só no 32×32 (57%). O WFC sozinho (G1) e 300 mil tentativas dele (G2) não produziram nenhum.
- **Soma de violações.** O G3 é melhor que o G2 e o G1 nos dois tamanhos, com separação completa (δ = 1) e em todas as 30 seeds.
- **Custo.** Com orçamento igual em gerações de WFC, o tempo do G3 é igual ao do G2 (a avaliação e os operadores genéticos custam pouco perto do WFC).
- **Diversidade e ruído.** O G3 troca diversidade por factibilidade: os mapas entregues são mais parecidos entre si e mais ruidosos que os do WFC puro. O boost por célula (×1000) se sobrepõe à afinidade de vizinhança, que agrupa os terrenos no WFC puro.
- **Ameaças.**
  - Os testes tratam os grupos como amostras independentes, mas as seeds-base são as mesmas; o teste pareado (Wilcoxon) chega à mesma conclusão.
  - O FI-2Pop não foi comparado na Fase 6 com o GA de uma população; a comparação de sanidade (Fase 4/5, 10 seeds) mostrou que os dois são idênticos antes do primeiro factível.
  - As restrições, os limites (rio ≥ W/2, montanha ≥ 8) e os pesos iguais na qualidade são escolhas do projeto (D-031 a D-036, D-043).
  - Um único tileset; a rodada de coerência (D-042 a D-046) ajustou regras antes da Fase 6 olhando pilotos com seeds 4 000 001 a 010, diferentes das seeds oficiais.

## 8. Controle: GA de uma população (GA1), 32×32

Rodado na nuvem (Linux, 2 execuções em paralelo) em 24/11, com o mesmo código determinístico, as mesmas 30 seeds e o mesmo orçamento do G3. Config: `configs/fase-6/ga1-32.json`. Fitness = qualidade se factível, senão −soma normalizada (factível sempre à frente). Mesmo cromossomo, operadores, elitismo (10) e tamanhos (50 filhos, até 60) do Genetic-WFC.

| Medida | G3 (FI-2Pop-WFC) | GA1 | Teste |
|---|---|---|---|
| Execuções com factível | 17 de 30 | 21 de 30 | Fisher, p = 0,42 |
| Soma de violações, mediana [Q1–Q3] | 0,000 [0,000–0,022] | 0,000 [0,000–0,011] | Mann-Whitney, p = 0,29; Wilcoxon pareado, p = 0,52 |
| Qualidade dos factíveis, mediana | 0,685 | 0,665 | Mann-Whitney, p = 0,049; δ de Cliff = 0,38 (médio) |
| Qualidade nas 14 seeds factíveis nos dois | G3 melhor em 11 | GA1 melhor em 3 | Wilcoxon pareado, p = 0,030 |
| Sinuosidade dos factíveis, mediana | 0,128 | 0,063 | — |
| 1º factível (gerações, mediana) | 115 010 | 81 073 | — |
| Hamming médio / JS / células isoladas | 0,569 / 0,133 / 15,4% | 0,563 / 0,133 / 15,2% | — |

Leitura: a factibilidade vem principalmente da busca evolutiva que guia o WFC (Genetic-WFC); as duas populações não aumentam a factibilidade (o GA1 chega antes e em mais seeds, sem diferença significativa), mas entregam mapas factíveis de qualidade maior. Efeito médio e marginal; confirmar com mais seeds.
