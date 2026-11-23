# Pilotos — Factibilidade zero no G1 (D-029) e Factível por ausência (D-031)

## Piloto 1 — sem exigência de presença

Execução de 22/11/2026 na máquina de nuvem do Claude. Config `pilot-infeasible-32` (substituída por `configs/pilot-presence-32.json`; o piloto 1 rodou antes da `V_presence` e só se reproduz no commit anterior). Comando:

```bash
dotnet run --project src/Wfc.Experiments -c Release -- pilot configs/pilot-infeasible-32.json
```

**O que foi rodado:** Genetic-WFC com uma população só (o papel da população infactível do FI-2Pop), 32×32, parâmetros do artigo (Pop_min 50, Pop_max 60, p_cross 0,75, p_mut 0,04, torneio de 2, boost ×1000, mesma seed do WFC para todos os indivíduos, re-encoding). Fitness = −(V_conn + V_river + V_mountain), brutas, pesos iguais. 5 seeds-base (4 000 001 a 4 000 005), 20 000 gerações de WFC cada (~22 s por run). Não é grupo experimental.

### Resultado

| Seed-base | Violações do melhor inicial | Primeiro factível (geração de WFC) | Rio no melhor final (células) | Lago | Montanha | Qualidade do melhor final |
|---|---|---|---|---|---|---|
| 4 000 001 | 31 | 818 | 2 | 0 | 0 | 0,600 |
| 4 000 002 | 34 | 747 | 1 | 0 | 0 | 0,600 |
| 4 000 003 | 28 | 1093 | 2 | 0 | 0 | 0,600 |
| 4 000 004 | 30 | 736 | 3 | 0 | 0 | 0,533 |
| 4 000 005 | 34 | 941 | 1 | 0 | 0 | 0,600 |

Nos 5 melhores finais: sinuosidade 0, alcance 1.

**Leitura:** o GA chega a mapas factíveis muito cedo (menos de 1100 gerações, ~1 s), mas **apagando rios, lagos e montanhas**. As restrições globais punem estruturas malformadas, não a ausência delas; então o atalho mais barato é não ter estrutura. Um mapa sem rio nem montanha é "globalmente coerente" por vacuidade. Figura: `docs/fase-2-avaliacao/figuras/piloto_factivel_por_ausencia.png` (G1 à esquerda, dois melhores do piloto à direita).

Consequência: com a SPEC atual, a resposta à pergunta científica seria trivial. Ver a decisão pendente "Factível por ausência" em DECISIONS.md.

## Piloto 2 — com exigência de presença (D-031)

Mesmo GA e mesmas seeds-base; fitness = −(V_conn + V_river + V_mountain + V_presence), brutas. Exigência: maior rio válido ≥ 16 células, maior cadeia de montanhas ≥ 8.

**No G1** (`configs/fase-2/g1-feasibility.json`, 2000 mapas por tamanho): `V_presence` > 0 em 100% dos mapas. Maior rio válido: média 3,2 células no 32×32 (máximo 12, abaixo das 16 exigidas) e 4,9 no 64×64 (máximo 15, para 32 exigidas). Maior cadeia de montanhas: mediana 10 no 32×32 e 28 no 64×64.

**GA, 100 mil gerações, parando no primeiro factível** (`configs/pilot-presence-32-long.json`):

| Seed-base | Violações do melhor inicial | Primeiro factível (geração de WFC) | Tempo | Situação final |
|---|---|---|---|---|
| 4 000 001 | 47 | 17 403 | 13,9 s | factível: rio 16, cadeia 10 |
| 4 000 002 | 49 | 36 686 | 28,5 s | factível: rio 16, cadeia 8 |
| 4 000 003 | 49 | nenhum em 100 mil | 78,0 s | falta só `V_conn` = 1: o rio separa o spawn do objetivo |
| 4 000 004 | 46 | 36 041 | 28,2 s | factível: rio 16, cadeia 9 |
| 4 000 005 | 51 | 22 638 | 17,6 s | factível: rio 16, cadeia 8 |

**Leitura:** com a exigência, o problema deixa de ser trivial. O GA chega a factível em 4 de 5 seeds, gastando de 17 a 37 mil gerações, e o WFC puro (G1) nunca chega. A conectividade volta a pesar: o rio longo pode separar as âncoras (seed 4 000 003).

**Novo atalho observado:** nos mapas finais, o GA tende a encostar o rio na borda do mapa (seeds 4 000 002 e 4 000 003), onde toda ponta é válida. Figura: `docs/fase-2-avaliacao/figuras/piloto_presenca.png`. Ver a decisão pendente "Rio colado na borda".

## Pilotos 3 a 5 — medida do rio (Rio colado na borda, D-032, e variantes)

Mesmo GA, mesmas seeds, 100 mil gerações de WFC, parando no primeiro factível. Fitness = −(V_conn + V_river + V_mountain + V_presence), brutas.

| Piloto | Como o rio é medido na presença | Factíveis (de 5) | Primeiro factível | Forma do rio nos factíveis | Config |
|---|---|---|---|---|---|
| 3 | Maior rio **válido**, sem células vizinhas da borda (D-032) | 0 | — | — (melhor rio válido: 3 a 10 células) | `pilot-presence-32-long.json` |
| 4 | Maior rio **qualquer**, sem células vizinhas da borda | 2 | 32 587 e 90 078 | rio contornando um lago | `pilot-anyriver-32-long.json` |
| 5 | Maior rio qualquer, sem células vizinhas da borda **nem de lago** | 1 | 74 349 | rio em anel em volta de um bosque, encostado na borda | `pilot-anyriver-inland-32-long.json` |

**Leitura:**
- Piloto 3: exigir rio válido inteiro tira a gradação. Um rio em construção não conta nada até ficar completo e ainda é punido pelas pontas soltas, então o GA não tem por onde subir.
- Pilotos 4 e 5: medir pelo maior rio qualquer dá a gradação (o rio vai crescendo e depois as pontas são ligadas), mas a cada brecha fechada o GA acha outra forma artificial que cumpre a letra da regra (contornar lago, fechar anel encostado na borda).
- Esse comportamento é conhecido na literatura de otimização como *specification gaming*: o otimizador satisfaz a especificação literal, não a intenção. É material para a discussão do TCC.

Figuras: `docs/fase-2-avaliacao/figuras/piloto_rio_interior.png` (piloto 4) e `docs/fase-2-avaliacao/figuras/piloto_rio_interior_sem_lago.png` (piloto 5).

As configs dos pilotos 2 a 5 citadas acima foram removidas do repositório depois da D-033, porque dependiam de opções de código que deixaram de existir; para reproduzi-los, use o commit em que rodaram.

## Piloto 6 — Rio como linha (D-033), orçamento de 300 mil gerações

Config `configs/fase-2/pilot-riverline-32.json` (uma seed por processo, 2 em paralelo na máquina de nuvem; o tempo é indicativo). Mesmo GA de uma população; fitness = −(V_conn + V_river + V_mountain + V_presence), brutas.

| Seed-base | Primeiro factível (geração de WFC) | Tempo | Situação final do melhor |
|---|---|---|---|
| 4 000 001 | nenhum em 300 mil | 294 s | rio em linha de 17 células, **1 ponta solta**; cadeia 9 |
| 4 000 002 | nenhum em 300 mil | 296 s | rio em linha de 16, **1 ponta solta**; cadeia 8 |
| 4 000 003 | 202 497 | 199 s | factível: rio de 16 em "U" a partir da borda; cadeia 8 |
| 4 000 004 | nenhum em 300 mil | 295 s | rio em linha de 16, **2 pontas soltas**; cadeia 8 |
| 4 000 005 | 266 783 | 271 s | factível: rio de 16 da borda de cima até a borda esquerda; cadeia 8 |

**Leitura:** as formas agora são de rio (figura `docs/fase-2-avaliacao/figuras/piloto_rio_linha.png`). O GA de uma população chega a factível em 2 de 5 seeds dentro do orçamento do artigo (300 mil gerações). Nas outras 3, só falta ligar 1 ou 2 pontas a uma foz: a ponta solta custa 1 esteja a 1 ou a 10 células da borda, então o último passo não tem gradação. Lembrete: este é o GA de uma população (o papel da infactível); o FI-2Pop (Fase 5) é o método proposto.

## Piloto 7 — Ponta solta graduada pela distância (D-034), fitness bruta

Mesma config do piloto 6 (`configs/fase-2/pilot-riverline-32.json`), código com D-034. Fitness = −Σ violações **brutas**.

**Resultado: 0 de 5 factíveis em 300 mil gerações.** Em todas as seeds o melhor final tem `V_river` = 0 e `V_presence` entre 7 e 13: rios curtos e válidos (3 a 9 células) junto à borda. Na soma bruta, uma ponta solta no meio do mapa custa até ~15, e cada célula de rio rende só 1 de presença; crescer o rio deixa de compensar.

Isso é efeito da escala bruta, que os pilotos usavam por conveniência. A fitness da população infactível no FI-2Pop usa as violações **normalizadas** (SPEC 3.1, D-012).

## Calibração provisória (SPEC 3.1)

`configs/fase-3/calibration.json`: 200 mapas G1 por tamanho, seeds 5 000 000 a 5 000 199 (fora de qualquer experimento). Percentil 95 das violações brutas (divisores da normalização):

| Tamanho | `V_conn` | `V_river` | `V_mountain` | `V_presence` |
|---|---|---|---|---|
| 32×32 | 0 → divisor 1 | 184 | 9 | 20 |
| 64×64 | 0 → divisor 1 | 839 | 27 | 30 |

É provisória: a calibração oficial é da Fase 3, com as definições congeladas. Se as definições não mudarem até lá, estes valores devem se repetir (mesmo procedimento, mesmas seeds).

## Piloto 8 — fitness normalizada (a do FI-2Pop)

`configs/fase-2/pilot-normalized-32.json`: mesmo GA, fitness = −(N_conn + N_river + N_mountain + N_presence) com os divisores do 32×32 acima.

| Seed-base | Primeiro factível (geração de WFC) | Situação final do melhor |
|---|---|---|
| 4 000 001 | 95 176 | factível: rio válido de 23 células, cadeia 8 |
| 4 000 002 | 249 160 | factível: rio válido de 17, cadeia 8 |
| 4 000 003 | nenhum em 300 mil | rio em linha de 16, faltam 5 células para as pontas |
| 4 000 004 | 79 726 | factível: rio válido de 19, cadeia 8 |
| 4 000 005 | nenhum em 300 mil | rio em linha de 16, falta 1 célula para uma ponta |

**Leitura:** com a fitness que o FI-2Pop vai usar, o GA de uma população chega a factível em 3 de 5 seeds dentro do orçamento do artigo, com rios naturais que vão de borda a borda pelo interior (figura `docs/fase-2-avaliacao/figuras/piloto_normalizado.png`). As duas restantes terminam a 1 e 5 células de distância. Com a escala normalizada, a D-034 funciona como pretendido: a gradação ajuda a fechar as pontas sem desestimular o crescimento do rio.

Os pilotos 9 em diante (64×64) estão em `docs/fase-3-baselines/PILOTOS_64.md`.
