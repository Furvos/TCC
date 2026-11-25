# Registro de decisões — FI-2Pop-WFC (TCC)

Nov 22, 2026 · @Nícolas Armando

## Como usar

Este é o registro de todas as decisões do TCC, com o que foi escolhido, o que ficou de fora e por quê. Serve de base para as seções de Metodologia, Desenho experimental e Limitações.

- **P** = decisão de pesquisa (tomada pelo Nícolas). **E** = decisão de engenharia (tomada pelo Claude e registrada).
- Os IDs (D-001…) são os mesmos de `docs/DECISIONS.md` no repositório. A especificação técnica completa fica em `docs/SPEC.md`.
- Uma decisão aprovada só muda com registro no CHANGELOG e nova rodada dos grupos afetados.

## Trajetória da pesquisa

O foco saiu de uma RNN como planejadora do mapa e passou para o FI-2Pop, depois da leitura de Bailly & Levieux (2022).

| Etapa | Proposta | O que motivou a mudança |
| --- | --- | --- |
| 1 | RNN (LSTM/GRU) como heurística para ponderar a seleção de entropia do WFC | — |
| 2 | Leitura do Genetic-WFC (GA + WFC como *repair operator*) | O artigo ataca o mesmo problema e deixa a comparação com FI-2Pop como trabalho futuro; os autores reconhecem que a penalização é difícil de calibrar |
| 3 | FI-2Pop-WFC (atual) | Lacuna explícita no artigo |

**Pergunta científica (versão do prompt de coordenação):** o FI-2Pop-WFC melhora a conectividade global e a qualidade estrutural em relação ao WFC tradicional, mesmo quando o WFC recebe o mesmo orçamento computacional?

**Sistema antigo descartado:** o WFC anterior em Unity mediu 70% de conectividade e 2797 ms por mapa (32×32, 10 seeds). Foi refeito do zero por dois motivos: é lento demais para um GA (300 mil gerações × 2,8 s ≈ 9 dias por execução) e o valor de 0,0 backtracks indica tileset permissivo demais ou contador quebrado.

## Decisões por tema

Vinte e nove decisões registradas neste documento até 22/11/2026: tileset, spawn, restrições, qualidade, tamanhos de mapa e métricas estão aprovados; o orçamento será proposto depois da Fase 2. As decisões de engenharia da Fase 1 (D-018 a D-025) ficam só em `docs/DECISIONS.md`.

### Grupos experimentais

| ID | Tipo | Decisão | Alternativa deixada de lado | Motivo |
| --- | --- | --- | --- | --- |
| D-001 | P | G1 WFC, G2 WFC best-of-N e G3 FI-2Pop-WFC obrigatórios; G4 GA-WFC Penalizado opcional | Penalizado como grupo obrigatório (documento de contexto) | O prompt de coordenação é mais recente. Se G4 não rodar, a hipótese precisa ser reescrita: a comparação passa a ser contra o WFC com mesmo orçamento |
| D-002 | P | G4 mantém o WFC ligado; só a estratégia de restrições muda em relação ao G3 | Replicar o "GA Only Penalized" do artigo, que desliga o WFC | Isola o efeito do FI-2Pop. O texto não pode chamar o G4 de réplica |
| D-039 · Tamanho e reprodução das duas populações | P | FI-2Pop: 50 filhos por época no total, 25/25 quando as duas populações existem (50 da não vazia quando uma está vazia). Cada população nova = filhos que chegaram + 10 melhores dela mesma, até 60. Uma população não vazia nunca esvazia | (B) Filhos proporcionais ao tamanho; (C) Duas populações fixas de 60 | Mantém o Algoritmo 1 do artigo dentro de cada população; a factível trabalha desde o primeiro mapa factível, mesmo pequena |
| D-040 · Desempate na população infactível | P | Sem desempate: fitness da população infactível = −soma das violações normalizadas | (B) −soma + 0,01 × qualidade parcial; (C) Desempate só entre somas iguais | A qualidade é definida só para factíveis e a separação dos objetivos caracteriza o FI-2Pop; mantém limpa a comparação com o G4 |

O G2 existe para separar o ganho de "gerar muitos e filtrar" do ganho da busca guiada. No artigo, o equivalente (WFC Only, melhor de 300 mil) estabiliza cedo e perde em novelty.

### Tileset

| ID | Tipo | Decisão | Alternativa deixada de lado | Motivo |
| --- | --- | --- | --- | --- |
| D-003 | P | Híbrido: 10 módulos sem rotação (grama, floresta, colina, montanha, rio, lago, areia, caminho, ponte, borda); rio como tile único sem direção | (A) Biomas simples, 7 módulos; (B) Conectores direcionais, \~22 módulos com rotações | Em A o rio deixa de existir como estrutura e o backtracking tende a zero. Em B o WFC resolve o rio localmente e esvazia o problema de pesquisa, além de ser o mais lento. O híbrido mantém rio, montanha e conectividade como restrições globais de fato |
| D-004 | P | Adjacências e pesos em JSON explícito, versionado | Extrair de grades de exemplo, como no artigo | Auditável; não depende de como os exemplos são desenhados |
| D-005 | E | Borda com peso 0, só pré-fixada no anel externo | Borda livre no tileset | Sem direção nas regras, não há como impedir borda no interior |
| D-008 | P | Matriz de adjacências e pesos da SPEC 1.1/1.2 aprovada | — | Pode ser ajustada uma única vez após o benchmark da Fase 1, antes de qualquer experimento |

### Spawn e objetivo

| ID | Tipo | Decisão | Alternativa deixada de lado | Motivo |
| --- | --- | --- | --- | --- |
| D-007 | P | Âncoras sorteadas pela seed-base, em metades opostas, distância mínima W/2, pré-colapsadas em grama; `V_spawn` removida | (A) Cantos fixos; (B) Tiles livres posicionados pelo WFC, como no artigo | A enviesa variedade e qualidade (sempre o mesmo par). B faria a factibilidade do G1/G2 depender da contagem de spawns, e não da coerência estrutural. C dá as mesmas âncoras a todos os grupos |

### Restrições globais (factibilidade)

Um mapa é factível se e somente se todas as violações são zero.

| ID | Tipo | Decisão | Alternativa deixada de lado | Motivo |
| --- | --- | --- | --- | --- |
| D-009 | P | `V_conn` graduada: células não navegáveis que o caminho spawn→objetivo teria de atravessar | Binária (0/1) | A binária não dá direção à população infactível. O índice de conectividade reportado continua binário |
| D-010 | P | `V_mountain`: grupos de montanha com menos de 4 células | "Componentes acima do esperado" | Exigiria um número esperado de cadeias sem justificativa. O limite 4 é arbitrário |
| D-011 | P | `V_river`: pontas soltas, laços fechados e blocos 2×2 de rio | Só pontas soltas | Rio válido = linha que liga lago ou borda a lago ou borda |
| D-012 | P | Normalização pelo percentil 95 de um lote de calibração (200 mapas G1 por tamanho, seeds separadas), pesos iguais | Constantes fixas escolhidas à mão | A régua vem de medição. Não altera a factibilidade, só a ordenação dos infactíveis |
| D-036 · Teto da normalização | P | Normalização sem teto: cada violação = bruta ÷ divisor, podendo passar de 1. WFC falho → soma infinita. Altera D-012 e D-014 | (B) Manter o teto e dividir a presença pelo máximo possível; (C) Manter como estava | No 64×64, com o teto, a presença já começava perto de 1 e apagar rios e montanhas quase não custava: o GA esvaziava o mapa e ficava preso. Sem o teto, cada célula de rio conta, e o GA constrói rio e montanha |
| D-037 · Orçamento em duas etapas | P | 300 mil gerações de WFC por execução no 32×32 (igual ao artigo); o 64×64 será decidido depois de um piloto do FI-2Pop | (A) 300 mil nos dois tamanhos; (B) 1 milhão no 64×64 | No 64×64, o GA de uma população não chegou a factível em 300 mil gerações; 1 milhão custaria dias de máquina sem garantia. O orçamento do G2 tem de ser igual ao do G3 e deve ser escolhido com o método proposto |
| D-041 · Orçamento do 64×64 | P | 300 mil gerações de WFC por execução também no 64×64 | (B) 600 mil; (C) 1 milhão | Mesmo orçamento nos dois tamanhos deixa o desenho limpo. No piloto, o FI-2Pop ficou à frente do GA de uma população nas duas seeds, sem chegar a factível; B e C custariam de 2 a 3,5 vezes mais tempo de máquina |
| D-042 · Rodada de coerência | P | Antes da Fase 6, regras de coerência em três etapas (tileset mais restrito + custo de terreno; caminho contínuo; rio separando spawn e objetivo), com piloto do G3 após cada uma e parada se menos de 3 de 10 seeds chegarem a factível (alternativa: grupo "G3 com semente") | (A) Congelar e relatar como limitação; (B) Só tileset mais restrito + custo de terreno | Os mapas factíveis eram ruído e a sinuosidade era sempre 0 (caminho reto em terreno aberto). A mutação menor na população factível não mudou a qualidade. O critério de parada garante que a parte de duas populações do FI-2Pop seja exercitada |
| D-043 · Coerência, etapa 1 | P | Tileset mais restrito (ponte só entre rio e caminho, floresta longe de rio e colina, caminho mais raro), afinidade de vizinhança k = 1 no WFC e custo de terreno no A\* (floresta 2, colina 3) | (A) Só tileset + custo; (C) Afinidade k = 3 | Regras de adjacência sozinhas quase não reduzem o ruído (33% → 22% de células isoladas); com afinidade, 9%. k = 3 forma manchas que bloqueiam o caminho |
| D-045 · Estrada ligando spawn e objetivo | P | Nova violação V_road: células fora da estrada no melhor percurso spawn→objetivo + células de estrada soltas, fora da estrada principal | (B) Só fragmentação da estrada; (C) Desenhar a estrada depois, fora do WFC | B pode ser zerada apagando a estrada e não liga nada; C tira a estrada do método. A é graduada e dá papel de jogo à estrada |
| D-046 · Estrada afrouxada | P | Com 0 de 10 factíveis na etapa 2, V_road passa a exigir só a estrada ligando spawn e objetivo, tolerando tiles de estrada soltos; se ainda ficar abaixo de 3 de 10, a rodada termina na etapa 1 | (B) Encerrar a rodada na etapa 1 já; (C) G3 com semente | Metade da violação restante eram estradas soltas, e a estrada disputava células com o rio. C exigiria um gerador novo e deixaria a comparação injusta |
| D-014 | E | `V_wfc` = 1 se o WFC não fechou o mapa; as demais recebem o pior valor (1) | — | Proposta registrada sem objeção |
| D-029 · Factibilidade zero no G1 | P | Mantém tileset e regras; o 0% de factíveis no G1 (4000 mapas) vira resultado. Antes de congelar, piloto do GA em 32×32 minimizando violações. No G2, sem factível, vale "menor soma de violações" | (B) Ajustar pesos para ter 5–50% de factíveis; (C) Afrouxar a regra dos rios | B só gera factíveis sumindo com rios e montanhas (16,6% com rio 0,3 e montanha 0,5); C enfraquece uma regra aprovada. O piloto testa a premissa central antes de seguir |
| D-031 · Factível por ausência | P | Factibilidade exige presença: nova violação `V_presence` = células que faltam ao maior rio válido para chegar a W/2 + células que faltam à maior cadeia de montanhas para chegar a 8. Limites ajustáveis uma vez, depois de medidos | (B) Nota de presença na qualidade, mantendo a factibilidade; (C) Aceitar e relatar como limitação | Sem a exigência, o GA chegou a factível em menos de 1100 gerações apagando rios e montanhas (5 de 5 seeds). B mantém o atalho na população infactível; C deixa a pergunta trivial |
| D-032 · Rio colado na borda | P | No comprimento do rio só contam as células que não encostam na borda; o rio ainda pode nascer ou desaguar na borda | (B) Borda deixa de valer como foz; (C) Aceitar | Com a exigência de presença, o GA encostava o rio na borda, onde toda ponta é válida. B mudaria a regra dos rios e exigiria lagos |
| D-033 · Rio como linha | P | Rio válido = linha de foz a foz: sem bifurcação, sem anel, sem bloco 2×2, pontas em lago ou borda. `V_river` cobra todo componente sem forma de linha. Presença medida pelo maior rio em linha, mesmo com pontas soltas; o comprimento conta só células longe de borda e lago | (B) Peças de rio com direção no tileset; (C) Relatar as formas artificiais como limitação | Exigir rio válido inteiro tirava a gradação (0 de 5 factíveis); medir pelo maior rio qualquer devolvia a gradação, mas o GA contornava lagos e fechava anéis. B reabriria a Fase 1 |
| D-034 · Ponta solta graduada pela distância | P | Em `V_river`, cada ponta solta custa as células que faltam para ela encostar num lago ou na borda (distância até a foz − 1, mínimo 1), em vez de 1. Não muda o conjunto de mapas factíveis | (B) Manter 1 por ponta; (C) Aumentar o orçamento | Sem gradação, o último passo (ligar a ponta à foz) não tinha direção. Mesma lógica da conectividade graduada (D-009) |

Para a Metodologia e os Resultados: as regras globais puniam estruturas malformadas, mas não a falta delas. Um mapa sem rios e sem montanhas era "globalmente coerente" por vacuidade, e o algoritmo genético achou esse atalho em todas as execuções do piloto. Com a exigência de presença, o WFC puro continua com 0% de factíveis (o maior rio válido do G1 tem em média 3 células no 32×32, máximo 12), enquanto o GA chega a mapas factíveis com rio de 16 células e cadeia de montanhas em 4 de 5 execuções, gastando de 17 a 37 mil gerações de WFC. A conectividade volta a pesar: o rio longo pode separar as âncoras. Detalhes em `docs/fase-2-avaliacao/PILOTOS.md`.

Para a Discussão (*specification gaming*): a cada brecha fechada, o algoritmo genético achou outra forma que cumpria a letra da regra e não a intenção. Primeiro apagou rios e montanhas (D-031), depois colou o rio na borda (D-032), depois contornou lagos e fechou anéis (D-033). Com o rio definido como linha de foz a foz, as formas passaram a ser de rio, e o GA de uma população chegou a factível em 2 de 5 execuções dentro do orçamento de 300 mil gerações de WFC (piloto 6). O fenômeno mostra que a definição de factibilidade é parte do método, e não um detalhe de implementação.

Para a Metodologia (escala das violações): com a soma das violações brutas, a D-034 piorou a busca (0 de 5 factíveis), porque uma ponta solta no meio do mapa custava até 15 e cada célula de rio rendia 1 de presença. Com a normalização prevista na especificação (percentil 95 do G1; D-012), o mesmo GA chegou a factível em 3 de 5 execuções dentro de 300 mil gerações, com rios de 17 a 23 células indo de borda a borda pelo interior. A normalização não é cosmética: ela define o equilíbrio entre as restrições na população infactível.

Para os Resultados (teste de sanidade da Fase 4): nas mesmas 10 seeds e com o mesmo orçamento de 300 mil gerações de WFC no 32×32, o GA de uma população (o papel da população infactível do FI-2Pop) chegou a mapa factível em 7 de 10 execuções, com soma normalizada final média de 0,006; o WFC best-of-N (G2) não chegou em nenhuma, e estacionou em 0,746. O GA começa pior que o WFC puro (cromossomos aleatórios com boost forte) e o ultrapassa antes de 10 mil gerações. Detalhes em `docs/fase-4-evolucao/SANIDADE.md`.

### Função de qualidade

| ID | Tipo | Decisão | Alternativa deixada de lado | Motivo |
| --- | --- | --- | --- | --- |
| D-013 | P | Composta estática: média de sinuosidade do caminho, área alcançável e variedade no percurso (categorias a até 1 célula do caminho ÷ 5) | (B) Jogador sintético do artigo; (C) Métrica única (sinuosidade) | B é caro (\~5 mil passos por mapa 32×32) e suas notas foram desenhadas para fases de tiro. C leva o GA a fazer labirintos |
| D-015 | P | Terceira nota = variedade no percurso | Entropia de biomas do mapa inteiro | A entropia já é métrica de resultado (os grupos que otimizam qualidade ganhariam nela por construção) e empurraria o mapa contra os pesos do tileset |

| D-016 | P | Denominador da sinuosidade = distância de Manhattan entre as âncoras | Distância euclidiana ("linha reta") | Em vizinhança de 4, o menor caminho possível tem exatamente a distância de Manhattan, então o caminho direto vale 0 em qualquer posição. Com a euclidiana, o caminho direto já pontuaria (≈ 0,34 com âncoras em (0,0) e (6,3)) e a nota mediria em parte o ângulo do sorteio das âncoras, não a forma do mapa |

Sinuosidade = comprimento do menor caminho ÷ distância de Manhattan − 1, limitada a [0, 1]; vale 0 no caminho direto e satura em 1 no dobro da distância. Pesos iguais entre as três notas.

### Tamanhos de mapa

| ID | Tipo | Decisão | Alternativa deixada de lado | Motivo |
| --- | --- | --- | --- | --- |
| D-017 | P | Experimentos em 32×32 e 64×64 (área interna). Escala ≥256×256 só na Fase 8, por chunks de 32×32, fora da análise estatística | (B) Só 32×32; (C) 32×32, 64×64 e 128×128; critério antigo de ≥256×256 | O GA chama o WFC centenas de milhares de vezes por execução (300 mil no artigo), e o custo de cada chamada cresce com o número de células (142–334 ms num 30×30 no artigo; um 256×256 tem ~70× mais células). B não permite dizer nada sobre escala; C e o critério antigo não cabem no prazo com 30 execuções por grupo. Dois tamanhos mostram se o efeito se mantém quando o mapa cresce 4× em células |

### Métricas de resultado

| ID | Tipo | Decisão | Alternativa deixada de lado | Motivo |
| --- | --- | --- | --- | --- |
| D-026 | P | "Custo de backtracking" deixa de ser métrica comparada e vira resultado descritivo. Entra o custo computacional: gerações de WFC consumidas até o primeiro mapa factível de cada execução, mais o tempo de parede. `V_wfc` continua na definição de factibilidade | (B) Ajustar o tileset para gerar contradições; (C) Manter a métrica como estava | Na Fase 1 o tileset aprovado gerou 0 contradições em 21 000 mapas, com o contador validado num tileset restritivo (coloração com 3 cores). O boost do cromossomo não altera domínios, então G2, G3 e G4 também teriam zero: a métrica não separaria os grupos. B mudaria a D-003 só para a métrica não dar zero, e contradição local não é o problema estudado |
| D-035 · Diferença entre padrões 2×2 | P | Na variância estrutural, a diferença entre as distribuições de padrões 2×2 de dois mapas é a divergência de Jensen–Shannon em base 2 (0 = iguais; 1 = nenhum padrão em comum), média sobre os pares | (B) Kullback–Leibler; (C) Variação total | B é assimétrica e infinita quando um padrão falta num dos mapas (exigiria suavização arbitrária); C é menos sensível a diferenças pequenas e espalhadas |

Para a Metodologia e os Resultados: o zero de backtracking é um achado, não um defeito. Com propagação de arco, cada colocação já remove dos vizinhos as opções incompatíveis, e módulos como grama e caminho aceitam quase qualquer vizinho; o WFC nunca fica sem saída. Isso reforça o argumento do trabalho: o WFC resolve o local sem esforço e falha só no global. A mudança de métrica foi feita antes de qualquer experimento.

No G1 o custo computacional não se aplica (uma geração só por mapa). No G2 é o índice do primeiro factível; no G3 e no G4, as gerações acumuladas até o primeiro indivíduo factível.

### Ambiente

| ID | Tipo | Decisão | Motivo |
| --- | --- | --- | --- |
| D-006 | P | Unity LTS para o viewer | Versão exata definida na D-047 |
| D-047 · Unity 6.3 LTS no viewer | P | Viewer em Unity 6000.3.10f1 (Unity 6.3 LTS), projeto 3D Built-In Render Pipeline | Versão instalada no computador do Nícolas; LTS atual |
| D-048 · Viewer sem pacotes externos | E | Shader próprio de cor por vértice, leitor JSON próprio, HUD IMGUI, entrada compatível com os dois sistemas da Unity, montagem automática ao dar Play | Abre em qualquer projeto 3D novo sem instalar nada |
| D-049 · Terreno contínuo por alturas de canto | E | Média das células nos cantos + suavização laplaciana ajustável, cor por célula, modo blocos, pedaços de 64×64 | Leitura célula a célula com relevo contínuo; 256×256 navegável |
| D-050 · Modo a pé respeita a navegabilidade | E | Movimento bloqueado ao entrar em água, montanha ou borda, além da colisão | A água fica abaixo do chão e não barraria pela física |

## Diferenças em relação a Bailly & Levieux (2022)

Nove pontos em que o desenho se afasta do Genetic-WFC; cada um precisa ser dito na Metodologia para que a comparação com o artigo seja honesta.

| Aspecto | Bailly & Levieux (2022) | Este TCC | Decisão |
| --- | --- | --- | --- |
| Tratamento de restrições | WFC como *repair operator*; penalização só no baseline sem WFC | FI-2Pop sobre o WFC | Tema central |
| Baseline penalizado | GA Only Penalized, WFC desligado | G4 com WFC ligado (opcional) | D-001, D-002 |
| Controle de força bruta | WFC Only, melhor de 300 mil | G2 best-of-N, com o mesmo orçamento do G3 | D-001 |
| Domínio | Fases de tiro semi-abertas, greyblocks em 3 alturas | Mapa de terreno com biomas | D-003 |
| Tileset | 7 módulos, 4 rotações, adjacência extraída de grades | 10 módulos, sem rotação, adjacência em JSON | D-003, D-004 |
| Spawn | Módulo do tileset; fitness −∞ se a contagem ≠ 1 | Âncora sorteada pela seed-base; sem `V_spawn` | D-007 |
| Fitness | Jogador sintético (novelty + safety − complexity), 1125 passos em 15×15 | Qualidade composta estática, só para factíveis | D-013, D-015 |
| Tamanho de mapa | 15×15 | 32×32 e 64×64 | D-017 |
| Orçamento | Épocas (6 mil × 50) | Gerações de WFC (300 mil nos dois tamanhos) | D-037, D-041 |

Componentes herdados sem mudança (Fase 4): cromossomo com um gene por célula e boost fixo alto, seed fixa por indivíduo, re-encoding, crossover 2D de um ponto (p\_cross = 0,75), mutação uniforme (p\_mut = 0,04), torneio com reinserção elitista (Pop\_min = 50, Pop\_max = 60).

## Pendências, riscos e checagens

Orçamento fechado: 300 mil gerações nos dois tamanhos (D-037, D-041). A documentação está organizada por fase em `docs/` (índice em `docs/README.md`); pilotos em `docs/fase-2-avaliacao/PILOTOS.md` e `docs/fase-3-baselines/PILOTOS_64.md`.

Fase 0 aprovada em 22/11/2026. Falta só o orçamento (decisão 6), que será proposto depois da Fase 2, quando o custo da avaliação por mapa for medido. O WFC sozinho custa cerca de 1 ms por mapa 32×32 e 10 ms por mapa 64×64 (médias medidas no Windows).

- [x] Decisão 5 — tamanhos de mapa: 32×32 e 64×64 aprovados (D-017); escala na Fase 8
- [x] D-016 — sinuosidade com distância de Manhattan confirmada
- [ ] Decisão 6 — orçamento em gerações de WFC: proposta depois da Fase 2
- [ ] Confirmar a versão exata da Unity LTS
- [ ] Pesquisa bibliográfica: confirmar por busca sistemática que FI-2Pop + WFC ainda não foi publicado

**Riscos e checagens previstas**

| Risco | Checagem | Quando |
| --- | --- | --- |
| Factibilidade rara demais (perto de 0%) ou fácil demais (acima de \~50%) no G1 | Medir a taxa de factíveis com as quatro violações | Benchmark da Fase 1 |
| Backtracking continuar perto de zero, como no sistema antigo | Confirmado: 0 contradições em 21 000 mapas, com o contador validado. Resolvido pela D-026 | Fase 1 |
| Meta de ≤ 20 ms por mapa 32×32 inatingível | Atingida: 1,36 ms em média no Windows (mediana 0,97 ms) | Fase 1 |
| Custo do 64×64 forçar orçamento menor nesse tamanho | Medido: cerca de 10 ms por mapa; decidir junto com o orçamento | Fase 1 |
| Pesos iguais entre as três notas de qualidade são arbitrários | Declarar como limitação | Escrita |
| Limite de 4 células em `V_mountain` é arbitrário | Declarar como limitação | Escrita |
