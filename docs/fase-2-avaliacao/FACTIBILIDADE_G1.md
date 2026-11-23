# Fase 2 — Factibilidade do G1 (checagem da SPEC 3.2)

> **Atenção:** as tabelas das seções "Resultado" e "Variantes" são da primeira medição, antes das D-031 a D-034 (presença, rio como linha, ponta graduada). Os valores de `V_river` mudaram de escala depois disso; os números atuais estão na seção "Tabela de exemplo" e em `docs/fase-2-avaliacao/PILOTOS.md`. O 0% de factíveis se manteve em todas as versões.

Execução de 22/11/2026 na máquina de nuvem do Claude (Linux x64, .NET 8). Config `configs/fase-2/g1-feasibility.json`: G1, seeds 3 000 000 a 3 001 999 (2000 por tamanho), violações **brutas** (sem normalização; a calibração é da Fase 3). Comando:

```bash
dotnet run --project src/Wfc.Experiments -c Release -- feasibility configs/fase-2/g1-feasibility.json
```

## Resultado

| | 32×32 | 64×64 |
|---|---|---|
| Mapas | 2000 | 2000 |
| **Factíveis** | **0,00%** | **0,00%** |
| Conectados (spawn→objetivo) | 99,50% | 99,55% |
| Mapas com `V_conn` > 0 | 0,5% | 0,45% |
| Mapas com `V_river` > 0 | 100% | 100% |
| Mapas com `V_mountain` > 0 | 98,0% | 100% |
| `V_river` bruto: média (mín.–máx.) | 26,9 (7–49) | 113,3 |
| — pontas soltas / laços / blocos 2×2 (médias) | 26,8 / 0,01 / 0,10 | 112,8 / 0,03 / 0,49 |
| `V_mountain` bruto: média | 4,7 | 17,9 |
| `V_conn` bruto: máximo | 2 | 2 |
| Sinuosidade média (conectados) | 0,026 | 0,020 |
| Alcance médio (conectados) | 0,995 | 0,996 |
| Variedade média (conectados) | 0,964 | 0,992 |
| Entropia de módulos (bits, média) | 2,447 | 2,493 |
| Hamming médio entre pares (30 mapas) | 0,777 | 0,772 |
| Jensen–Shannon médio dos padrões 2×2 (30 mapas) | 0,244 | 0,070 |
| Tempo do WFC por mapa (média) | 1,07 ms | 11,6 ms |
| **Tempo da avaliação por mapa (média)** | **0,062 ms** | **0,144 ms** |

Leitura:
- A SPEC 3.2 manda parar quando a taxa de factíveis fica perto de 0% em milhares de mapas. É o caso.
- O que impede a factibilidade é quase só o rio: o WFC espalha células de rio soltas (57 por mapa 32×32, em média), e cada ponta que não encosta em lago ou borda conta. Nenhum dos 2000 mapas 32×32 teve menos de 7 pontas inválidas.
- A conectividade quase nunca falha (99,5%), ao contrário dos 70% do sistema antigo. Com este tileset, as células não navegáveis ficam espalhadas e não formam barreiras.
- A sinuosidade fica perto de 0: com o mapa quase todo navegável, o caminho é praticamente reto.
- A avaliação custa ~6% do WFC no 32×32: o orçamento continua dominado pelo WFC.

Figura: `samples/g1_violations_preview.png` (pontas de rio inválidas em X vermelho, montanhas pequenas em quadrado rosa, caminho em branco).

## Variantes de peso testadas (fora do repositório, 1000 mapas 32×32 cada)

| Variante (só pesos mudam) | Factíveis | Conectados | `V_river` médio | `V_mountain` médio | Sinuosidade |
|---|---|---|---|---|---|
| Aprovado (river 6, mountain 8) | 0% | 99,5% | 26,9 | 4,7 | 0,026 |
| river 1 | 0% | 99,7% | 4,1 | 5,4 | 0,018 |
| river 1, mountain 2 | 0% | 99,4% | 4,6 | 1,8 | 0,012 |
| river 0,3, mountain 0,5 | 16,6% | 98,7% | 1,4 | 0,45 | 0,014 |
| mountain 20, lake 10 | 0% | 54,5% | 13,5 | 2,6 | 0,121 |

Ajustar só os pesos não cria mapas factíveis com rios e montanhas: a única variante com factíveis chega lá porque rios e montanhas quase desaparecem (a restrição é satisfeita "por ausência"). Mais montanha e lago derrubam a conectividade para ~55%, mais perto do problema descrito no TCC.

## Tabela de exemplo (portão da Fase 2)

Regras atuais (D-031 a D-034). Mapas G1 de `samples/` e dois melhores factíveis do piloto 8. "Soma norm." usa os divisores provisórios do 32×32 (`V_conn` 1, `V_river` 184, `V_mountain` 9, `V_presence` 20), cada parcela limitada a 1.

| Mapa (32×32) | `V_conn` | `V_river` | `V_mountain` | `V_presence` | Soma norm. | Factível | Maior rio em linha | Maior cadeia | Sinuosidade | Alcance | Variedade | Qualidade |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| G1 seed 1 | 0 | 90 | 4 | 17 | 1,784 | não | 3 | 4 | 0,000 | 0,995 | 1,0 | — |
| G1 seed 2 | 0 | 92 | 3 | 12 | 1,433 | não | 4 | 10 | 0,000 | 0,989 | 1,0 | — |
| G1 seed 3 | 0 | 112 | 2 | 16 | 1,631 | não | 3 | 5 | 0,000 | 1,000 | 1,0 | — |
| Piloto 8, seed 4 000 004 | 0 | 0 | 0 | 0 | 0,000 | sim | 19 | 8 | 0,000 | 0,972 | 0,6 | 0,524 |
| Piloto 8, seed 4 000 001 | 0 | 0 | 0 | 0 | 0,000 | sim | 23 | 8 | 0,000 | 0,986 | 0,6 | 0,529 |

Qualidade só existe para factíveis (SPEC 4). Observação para as Fases 4 e 5: a sinuosidade ficou em 0 em todos os mapas, porque o caminho spawn→objetivo segue reto num terreno quase todo navegável; é a nota que a população factível terá mais espaço para melhorar.
