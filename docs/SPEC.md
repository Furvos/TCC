# SPEC — FI-2Pop-WFC (TCC)

Especificação experimental. Cada item traz o status: **aprovado**, **proposto** (aguardando aprovação) ou **pendente**.
Nenhuma fase de código começa antes de esta SPEC estar aprovada por inteiro (portão da Fase 0).

Última atualização: 2026-11-22 (decisão 5 aprovada; D-016 confirmada; portão da Fase 0 solicitado).

## 1. Tileset — aprovado

> **v2 — rodada de coerência (D-042 a D-046).** Os experimentos da Fase 6 usam `configs/tileset-v2.json` (`hybrid-10-v2`): ponte só entre rio e caminho; floresta não encosta em rio nem em colina; areia pode encostar em rio; peso do caminho 3; custo de travessia no A\* (floresta 2, colina 3, demais navegáveis 1). O WFC usa afinidade de vizinhança k = 1 (peso do sorteio × (1 + k · vizinhas colapsadas com o mesmo módulo)). Normalização da v2: `configs/fase-5b-coerencia/normalization.json`. A descrição abaixo é a da v1 (tag `v1-sem-coerencia`). Detalhes: `docs/fase-5b-coerencia/README.md`.

Tileset "híbrido": 10 módulos, sem rotações, vizinhança de 4.

| ID | Nome | Categoria | Navegável | Altura base sugerida |
|---|---|---|---|---|
| 0 | grass | planície | sim | 0,0 |
| 1 | forest | planície | sim | 0,1 |
| 2 | hill | relevo | sim | 0,5 |
| 3 | mountain | relevo | não | 1,5 |
| 4 | river | água | não | -0,2 |
| 5 | lake | água | não | -0,4 |
| 6 | sand | margem | sim | -0,05 |
| 7 | path | via | sim | 0,0 |
| 8 | bridge | via | sim | 0,05 |
| 9 | border | borda | não | 0,0 |

As cinco categorias (planície, relevo, água, margem, via) são usadas pela função de qualidade (seção 4). `border` não conta como categoria para esse fim.

**Origem das regras:** arquivo JSON explícito (`/configs/tileset.json`), fonte de verdade versionada. Uma ferramenta opcional pode gerá-lo a partir de grades de exemplo.

**Rio sem direção:** o tile `river` é único. O WFC não distingue um rio que continua de um que termina; a validade do rio é uma restrição global (seção 3).

**Borda:** `border` tem peso 0 e só aparece pré-fixado no anel externo do mapa. O tamanho W×H dos experimentos refere-se à área interna.

### 1.1 Adjacências — aprovado

Relação simétrica e igual nas quatro direções. "x" = vizinhança permitida.

|          | grass | forest | hill | mountain | river | lake | sand | path | bridge | border |
|---|---|---|---|---|---|---|---|---|---|---|
| grass    | x | x | x |   | x |   | x | x | x | x |
| forest   | x | x | x |   | x |   |   | x |   | x |
| hill     | x | x | x | x |   |   |   | x |   | x |
| mountain |   |   | x | x |   |   |   |   |   | x |
| river    | x | x |   |   | x | x |   |   | x | x |
| lake     |   |   |   |   | x | x | x |   |   | x |
| sand     | x |   |   |   |   | x | x | x |   | x |
| path     | x | x | x |   |   |   | x | x | x | x |
| bridge   | x |   |   |   | x |   |   | x |   | x |
| border   | x | x | x | x | x | x | x | x | x | x |

### 1.2 Pesos (frequências relativas) — aprovado

grass 30 · forest 18 · path 12 · hill 10 · mountain 8 · river 6 · lake 6 · sand 6 · bridge 1 · border 0.

Os valores de 1.1 e 1.2 podem ser ajustados **uma única vez**, após o benchmark da Fase 1 (taxa de contradição, taxa de factíveis e aparência dos mapas), antes de qualquer experimento. Depois disso ficam congelados.

## 2. Spawn e objetivo — aprovado

Âncoras por seed-base.

- Spawn e objetivo são **marcadores** no formato de mapa, não módulos do tileset.
- As duas posições são sorteadas a partir da seed-base, com o PRNG do projeto, antes da geração.
- As células das âncoras são pré-colapsadas em `grass`.
- Todos os grupos (G1 a G4) usam as mesmas âncoras para a mesma seed-base.
- Padrões, configuráveis: âncoras em metades opostas do mapa; distância mínima de W/2.
- Consequência: `V_spawn` não existe. Diferença em relação a Bailly & Levieux (2022), que tratam o spawn como módulo e invalidam mapas com contagem diferente de 1.

## 3. Restrições globais (factibilidade) — aprovado

Um mapa é factível se e somente se todas as violações são zero.

| Violação | Definição (valor bruto) |
|---|---|
| `V_wfc` | 1 se o WFC não fechou o mapa dentro do limite de backtracking; 0 caso contrário. Com `V_wfc` = 1, a soma das violações normalizadas é +∞ (o mapa fica atrás de qualquer outro; D-014, ajustada pela D-036). |
| `V_conn` | Número mínimo de células não navegáveis que um caminho do spawn ao objetivo teria de atravessar (vizinhança de 4). Zero quando há caminho. |
| `V_river` | Soma de: (a) para cada extremidade de rio que não encosta em `lake` nem em `border`, as células que faltam para encostar (distância em vizinhança de 4 até a foz mais próxima − 1; mínimo 1; D-034); (b) componentes de rio **sem forma de linha** — anel ou bifurcação, encostados ou não em `lake`/`border` (D-033; antes: só laços sem contato com foz) —, exceto os que já têm bloco 2×2; (c) blocos 2×2 formados só por `river`. |
| `V_mountain` | Número de componentes de `mountain` (vizinhança de 4) com menos de 4 células. |
| `V_presence` | Exigência de presença (D-031): células que faltam ao **maior rio em forma de linha** para chegar a W/2 (16 no 32×32, 32 no 64×64) + células que faltam à **maior cadeia de montanhas** para chegar a 8. O comprimento do rio conta só células que não encostam em `border` (D-032) nem em `lake` (D-033). Pontas soltas não impedem a contagem (o GA pode crescer o rio aos poucos); `V_river` as cobra. Num mapa factível (`V_river` = 0), o maior rio em linha é um rio válido de foz a foz. |

Definições auxiliares:
- **Componente de rio:** conjunto de células `river` conectadas por vizinhança de 4.
- **Extremidade:** célula `river` com no máximo um vizinho `river`. Uma célula isolada conta como uma extremidade.
- Rio válido = linha que liga lago ou borda a lago ou borda (D-033): componente sem bifurcação (nenhuma célula com 3+ vizinhas rio), sem anel e sem bloco 2×2, com as pontas em `lake` ou `border`.
- Sem `V_presence`, um mapa sem rios e sem montanhas seria factível por vacuidade; o piloto da D-029 mostrou que o GA vai direto para esse atalho (`docs/fase-2-avaliacao/PILOTOS.md`).

### 3.1 Normalização e pesos

- Cada violação bruta é dividida pelo percentil 95 observado num **lote de calibração**: 200 mapas do G1 por tamanho de mapa, com seeds que não entram em nenhum experimento. **Sem teto** (Teto da normalização, D-036): o resultado pode passar de 1. Divisores congelados em `configs/normalization.json`.
- Se o percentil 95 de alguma violação for 0, usa-se 1 como divisor.
- Pesos iguais (1) para `V_conn`, `V_river`, `V_mountain` e `V_presence`. Soma das violações normalizadas de um mapa: ≥ 0, sem limite superior (~4 para um mapa típico do G1, que fica perto do percentil 95 em cada violação).
- Os divisores são medidos uma vez, registrados em `/configs` e congelados antes dos experimentos.
- A normalização não altera a factibilidade; só a ordenação dos infactíveis (G3) e a penalidade (G4).

### 3.2 Checagem antes de congelar

No benchmark da Fase 1 mede-se a taxa de factíveis do G1. Perto de 0% em milhares de mapas, ou acima de ~50%: parar e propor ajuste antes de seguir.

O índice de conectividade reportado nos resultados é binário (% de mapas com caminho), independente de `V_conn` ser graduada.

`V_wfc` continua na definição, mas não disparou em nenhum dos 21 000 mapas da Fase 1 (D-026): com este tileset, o WFC sempre fecha o mapa.

## 4. Função de qualidade — aprovado

Calculada só para mapas factíveis; idêntica em G2, G3 e G4. Valor entre 0 e 1: média simples (pesos iguais) de três notas.

| Nota | Definição |
|---|---|
| `Q_sinuosity` | `min(max(L / D − 1, 0), 1)`, onde L = comprimento do menor caminho spawn→objetivo (A*, vizinhança de 4, em células) e D = distância de Manhattan entre as âncoras. Vale 0 no caminho direto e satura em 1 com o dobro da distância. |
| `Q_reach` | Fração das células navegáveis do mapa alcançáveis a partir do spawn. |
| `Q_variety` | Número de categorias distintas (planície, relevo, água, margem, via) presentes nas células do caminho ou a até 1 célula dele (vizinhança de 8), dividido por 5. |

Alternativas descartadas: jogador sintético do artigo (caro; notas pensadas para fases de tiro) e métrica única de sinuosidade (o GA aprenderia a fazer labirintos). A entropia de biomas **não** entra na qualidade, porque é métrica de resultado.

**Denominador da sinuosidade (D-016, confirmado):** D é a distância de Manhattan, e não a euclidiana. Como o caminho anda em vizinhança de 4, o menor caminho possível tem exatamente D células; logo o caminho direto vale 0 em qualquer posição das âncoras. Com a distância euclidiana, o caminho direto já receberia nota positiva e dependente do ângulo entre as âncoras (ex.: âncoras em (0,0) e (6,3): D_euclid ≈ 6,7, L = 9, nota ≈ 0,34 sem nenhum desvio), e a nota mediria em parte o sorteio das âncoras, não a forma do mapa.

## 5. Tamanhos de mapa — aprovado

- **Experimentos (G1 a G4):** 32×32 e 64×64 (área interna; com o anel de `border`, as grades reais têm 34×34 e 66×66 células).
- **Escala ≥256×256:** só na Fase 8 (opcional), por chunks de 32×32 com bordas compartilhadas; serve à discussão, não entra nos testes estatísticos.

Justificativa:
- O critério antigo (≥256×256) é abandonado nos experimentos por custo. O GA chama o WFC centenas de milhares de vezes por run (referência do artigo: 300 mil). O WFC do artigo leva 142 ms num 30×30 com 6 módulos e 334 ms com 18 módulos; um 256×256 tem cerca de 70× mais células que um 30×30.
- Dois tamanhos permitem verificar se o efeito se mantém quando o mapa cresce 4× em células, o que um tamanho só não permite.
- 128×128 (16× as células de um 32×32) foi descartado: com orçamento comparável ao do artigo, 30 runs por grupo não caberiam no prazo do TCC.
- Projeção a confirmar na Fase 1 (não é medição): se a meta de ≤ 20 ms por mapa 32×32 for atingida, 300 mil gerações de WFC levam ~100 min por run; o 64×64 deve custar de 4× a 5× mais por mapa. O orçamento (seção 6) pode ser diferente por tamanho, desde que seja o mesmo entre os grupos.

## 6. Orçamento — aprovado (D-037, D-041)

Medido em gerações de WFC por execução (não em épocas), igual para G2, G3 e G4 em cada tamanho.

- **32×32: 300 mil gerações** (o orçamento de Bailly & Levieux, 2022). Custo medido: ~1,4 ms por geração no Windows (WFC + avaliação), ~7 min por execução.
- **64×64: 300 mil gerações** (Orçamento do 64×64, D-041), o mesmo do 32×32. No piloto do FI-2Pop (`docs/fase-5-fi2pop/PILOTO_64.md`), nenhuma das 2 seeds chegou a factível em 300 mil gerações (uma terminou a 0,017), e as duas ainda melhoravam. Custo: ~52 min por execução no Windows.

## 7. Grupos experimentais (resumo)

| # | Grupo | Status |
|---|---|---|
| G1 | WFC tradicional, 1 execução por seed | obrigatório |
| G2 | WFC best-of-N, N = orçamento do G3 | obrigatório |
| G3 | FI-2Pop-WFC | obrigatório |
| G4 | GA-WFC Penalizado (mesmo cromossomo e WFC do G3; fitness = qualidade − λ·Σviolações, λ ∈ {0,01; 0,1; 1; 10}) | opcional, só com aprovação |

Entre G3 e G4 só muda a estratégia de tratar restrições. WFC, cromossomo, operadores, avaliação, orçamento e seeds-base são os mesmos em todos os grupos.

## 8. Métricas finais — aprovado

Métricas comparadas entre os grupos na Fase 6:

| Métrica | Definição |
|---|---|
| Índice de conectividade | % de mapas com caminho spawn→objetivo (binário). |
| % de factíveis | % de mapas com todas as violações = 0. |
| Qualidade | Seção 4, só nos factíveis. |
| Variância estrutural | Distância de Hamming média normalizada entre pares de mapas (fração de células internas diferentes) e divergência de **Jensen–Shannon** (base 2) entre as distribuições de padrões 2×2 da área interna, média sobre os pares (D-035). |
| **Custo computacional (D-026)** | Gerações de WFC consumidas até o primeiro mapa factível de cada run (G2: índice do primeiro factível; G3 e G4: gerações acumuladas até o primeiro indivíduo factível; G1 não se aplica, pois gera um mapa só) e tempo de parede da run. |
| Tempo de processamento | Tempo por geração de WFC e por run. |

O **custo de backtracking** (contradições, backtracks e recomeços) continua registrado em cada mapa, mas é **resultado descritivo**, não métrica comparada: na Fase 1 foi zero em 21 000 mapas com o tileset aprovado (D-026, `docs/fase-1-wfc/BENCHMARK.md`).

## 9. FI-2Pop (G3) — aprovado

- Duas populações (Tamanho e reprodução das duas populações, D-039): **factível**, fitness = qualidade (seção 4); **infactível**, fitness = −soma das violações normalizadas (seção 3.1), sem desempate pela qualidade (D-040).
- Por época, 50 filhos no total: 25 de cada população quando as duas existem; 50 da não vazia quando uma está vazia (no início, a factível costuma estar vazia).
- Seleção por torneio e reprodução (crossover 2D, mutação) dentro de cada população. Cada filho é gerado pelo WFC com boost, avaliado, re-encodado e **roteado pela factibilidade** (migração natural).
- Cada população nova = filhos que chegaram a ela + 10 melhores dela mesma, limitada a 60. Uma população não vazia nunca esvazia.
- Parâmetros do GA e seed do WFC como no Genetic-WFC (D-030). Mapa entregue: melhor factível por qualidade; sem factível, menor soma de violações (mesmo critério do G2).

