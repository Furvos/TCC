# Fase 2 — Avaliação

**Concluída em 23/11/2026** (portão aprovado).

## Objetivo

Construir o "juiz" dos mapas: decidir se um mapa é factível (todas as violações = 0), medir quanto viola quando não é, dar a nota de qualidade quando é, e comparar conjuntos de mapas. É o que o FI-2Pop chama a cada filho para mandá-lo à população certa.

## O que foi feito

- `src/Wfc.Evaluation`: conectividade (BFS e A*), `V_conn` (BFS 0-1), `V_river`, `V_mountain`, `V_presence`, `V_wfc`, normalização, qualidade (sinuosidade, alcance, variedade no percurso) e métricas de conjunto (Hamming, Jensen–Shannon de padrões 2×2, entropia).
- `tests/Wfc.Evaluation.Tests`: 33 testes, a maioria com mapas desenhados à mão e resposta calculada antes, mais a conferência contra implementações de referência (BFS, Dijkstra).
- `src/Wfc.Evolution`: o GA do Genetic-WFC (Bailly & Levieux), usado aqui só para pilotos que testaram a definição de factibilidade antes de congelá-la.

## Resultados

**WFC puro (G1): 0% de factíveis** em todas as versões das regras (`FACTIBILIDADE_G1.md`). Conectividade de 99,5%: com o tileset aprovado, o WFC quase nunca separa spawn e objetivo; o que falha é a estrutura (rios em pedaços, montanhas pequenas).

**Pilotos do GA** (`PILOTOS.md`): cada piloto mostrou um atalho, e cada atalho virou uma regra.

| Piloto | O que mudou | O que o GA fez | Decisão que veio dele |
|---|---|---|---|
| 1 | Regras originais | Factível em <1100 gerações **apagando** rios e montanhas | Factível por ausência (D-031) |
| 2 | Exige rio ≥ W/2 e montanha ≥ 8 | Colou o rio na **borda** | Rio colado na borda (D-032) |
| 3–5 | Variantes de medida do rio | Sem gradação, travou; com gradação, **contornou lagos** e fechou **anéis** | Rio como linha (D-033) |
| 6 | Rio como linha | 2 de 5 factíveis; as outras pararam a 1–2 pontas soltas | Ponta solta graduada pela distância (D-034) |
| 7 | Ponta graduada, soma **bruta** | 0 de 5: rios curtos junto à borda | (a escala bruta era o problema) |
| 8 | Soma **normalizada** | **3 de 5 factíveis**, rios naturais de borda a borda | — |

## Decisões desta fase

Borda intransponível em V_conn (D-027), Algoritmos da avaliação (D-028), **Factibilidade zero no G1 (D-029)**, GA próprio com parâmetros do artigo (D-030), **Factível por ausência (D-031)**, **Rio colado na borda (D-032)**, **Rio como linha (D-033)**, **Ponta solta graduada pela distância (D-034)**, **Diferença entre padrões 2×2 (D-035)**.

## Arquivos

| O quê | Onde |
|---|---|
| Código | `src/Wfc.Evaluation`, `src/Wfc.Evolution`, `src/Wfc.Experiments` (`feasibility`, `pilot`) |
| Testes | `tests/Wfc.Evaluation.Tests` |
| Configs | `configs/fase-2/g1-feasibility.json`, `pilot-riverline-32.json` (piloto 6), `pilot-normalized-32.json` (piloto 8) |
| Relatórios | `FACTIBILIDADE_G1.md`, `PILOTOS.md` |
| Figuras | `figuras/` (uma por piloto relevante) |

Os pilotos 1 a 5 e 7 dependiam de código que mudou depois; para reproduzi-los, use o commit em que rodaram (ver `docs/CHANGELOG.md`).

## Como reproduzir

```bash
dotnet run --project src/Wfc.Experiments -c Release -- feasibility configs/fase-2/g1-feasibility.json
dotnet run --project src/Wfc.Experiments -c Release -- pilot configs/fase-2/pilot-normalized-32.json
python analysis/render_map.py results/<pasta>/best_seed<seed>.json -o figura.png
```

## Para o artigo

- **Specification gaming:** a sequência de atalhos (apagar, colar na borda, contornar lago, fechar anel) mostra que a definição de factibilidade é parte do método. O parágrafo pronto está no Registro de decisões.
- **Normalização não é cosmética:** com a soma bruta, a mesma regra deu 0 de 5 factíveis; normalizada, 3 de 5.
- **O WFC sozinho nunca chega:** 0% de factíveis em 4000 mapas G1, contra 3 de 5 execuções do GA de uma população (ainda nem é o FI-2Pop).
- Figura sugerida: `figuras/piloto_factivel_por_ausencia.png` ao lado de `figuras/piloto_normalizado.png` (antes e depois das regras).
