# DECISIONS

Registro de decisões. **P** = decisão de pesquisa (do Nícolas). **E** = decisão de engenharia (do Claude, registrada).
Espelha o documento "Registro de decisões — FI-2Pop-WFC (TCC)" no claude.ai, que traz também as alternativas descartadas em formato de texto para a escrita.

| # | Data | Tipo | Decisão | Alternativa descartada | Motivo |
|---|---|---|---|---|---|
| D-001 | 2026-11-16 | P | G1 WFC, G2 WFC best-of-N e G3 FI-2Pop-WFC obrigatórios; G4 GA-WFC Penalizado opcional. | Penalizado como grupo obrigatório (documento de contexto). | O prompt de coordenação é mais recente. **Atenção:** se G4 não rodar, a hipótese do TCC precisa ser reescrita (comparação contra o WFC com mesmo orçamento). |
| D-002 | 2026-11-16 | P | G4 mantém o WFC ligado; não é réplica do "GA Only Penalized" do artigo. | Replicar o penalizado do artigo, que desliga o WFC. | Só a estratégia de restrições muda em relação ao G3. |
| D-003 | 2026-11-16 | P | Tileset híbrido: 10 módulos, sem rotação, rio como tile único sem direção. | (A) biomas simples, 7 módulos; (B) conectores direcionais, ~22 módulos com rotações. | A: rio deixa de existir como estrutura, backtracking tende a zero. B: WFC resolve o rio localmente e esvazia o problema; o mais lento. |
| D-004 | 2026-11-16 | P | Adjacências e pesos em JSON explícito. | Extrair de grades de exemplo (como no artigo). | Auditável e versionado; não depende do desenho dos exemplos. |
| D-005 | 2026-11-16 | E | `border` com peso 0, só pré-fixado no anel externo. | Borda livre no tileset. | Sem direção nas regras, não há como impedir borda no interior. |
| D-006 | 2026-11-16 | P | Unity LTS para o viewer. | — | Número exato a confirmar no início da trilha do viewer. |
| D-007 | 2026-11-16 | P | Spawn e objetivo como âncoras sorteadas pela seed-base, pré-colapsadas em `grass`; `V_spawn` removida. | (A) cantos fixos; (B) tiles livres posicionados pelo WFC. | A enviesa variedade e qualidade. B faria a factibilidade do G1/G2 depender da contagem de spawns. C dá as mesmas âncoras a todos os grupos. |
| D-008 | 2026-11-16 | P | Matriz de adjacências e pesos da SPEC 1.1/1.2 aprovada. | — | Ajuste permitido uma única vez após o benchmark da Fase 1. |
| D-009 | 2026-11-16 | P | `V_conn` graduada (células não navegáveis a atravessar). | Binária (0/1). | A binária não dá direção à população infactível. Conectividade reportada continua binária. |
| D-010 | 2026-11-16 | P | `V_mountain` = nº de grupos de montanha com menos de 4 células. | "Componentes acima do esperado". | Exigiria um número esperado sem justificativa. O limite 4 é arbitrário (limitação a declarar). |
| D-011 | 2026-11-16 | P | `V_river` inclui pontas soltas, laços fechados e blocos 2×2. | Só pontas soltas. | Rio válido = linha que liga lago ou borda a lago ou borda. |
| D-012 | 2026-11-16 | P | Normalização pelo percentil 95 de um lote de calibração do G1 (200 seeds separadas por tamanho), pesos iguais. | Constantes fixas escolhidas à mão. | Escala vem de medição. Não altera a factibilidade. |
| D-013 | 2026-11-22 | P | Qualidade composta estática: média de sinuosidade, área alcançável e variedade no percurso. | (B) jogador sintético do artigo; (C) só sinuosidade. | B é caro (~5 mil passos por mapa 32×32) e feito para fases de tiro. C leva a labirintos. |
| D-014 | 2026-11-16 | E | `V_wfc` = 1 se o WFC falhar; demais violações recebem o pior valor (1). | — | Proposta registrada sem objeção. |
| D-015 | 2026-11-22 | P | Terceira nota da qualidade = variedade no percurso. | Entropia de biomas do mapa inteiro. | Entropia é métrica de resultado (vantagem por construção) e empurra o mapa contra os pesos do tileset. |
| D-016 | 2026-11-22 | P | Sinuosidade usa distância de Manhattan como denominador (confirmado pelo Nícolas). | Distância euclidiana ("linha reta"). | Em vizinhança de 4 o menor caminho tem exatamente a distância de Manhattan, então o caminho direto vale 0 em qualquer posição. Com a euclidiana, o caminho direto já pontuaria (≈ 0,34 com âncoras em (0,0) e (6,3)) e a nota dependeria do ângulo entre as âncoras. Proposta como E; reclassificada como P por afetar a métrica. |
| D-017 | 2026-11-22 | P | Tamanhos dos experimentos: 32×32 e 64×64 (área interna). ≥256×256 só na Fase 8, por chunks de 32×32, fora da estatística. | (B) só 32×32; (C) 32×32, 64×64 e 128×128; critério antigo ≥256×256. | B não diz nada sobre escala. C e o critério antigo são inviáveis no prazo: o GA chama o WFC ~300 mil vezes por run e o custo cresce com o número de células (artigo: 142–334 ms num 30×30). Dois tamanhos mostram se o efeito se mantém com 4× mais células. |

## Pendentes

- Decisão 6 (orçamento em gerações de WFC): depende do benchmark da Fase 1. Pode diferir entre 32×32 e 64×64, mas é igual entre os grupos em cada tamanho.

## Riscos em aberto

- Factibilidade rara demais (≈0%) ou fácil demais (>~50%) no G1 com as quatro violações juntas; checar na Fase 1 (SPEC 3.2).
- Backtracking pode continuar perto de zero com este tileset; medir na Fase 1 antes de manter "custo de backtracking" como métrica.
- Meta de ≤ 20 ms por mapa 32×32 pode ser inatingível; profiling antes de seguir.
- Custo do 64×64 pode forçar um orçamento menor nesse tamanho; decidir junto com a decisão 6.
- Pesos iguais entre as notas de qualidade e o limite 4 de `V_mountain` são arbitrários: declarar como limitações no texto.
