# TASKS

Última atualização: 2026-11-23 (Fase 3 em andamento: G2 32×32).

## Trilha principal

| Fase | Item | Status | Bloqueio |
|---|---|---|---|
| 0 | Decisão 1 — tileset | aprovado | |
| 0 | Decisão 2 — spawn e objetivo | aprovado | |
| 0 | Decisão 3 — restrições globais | aprovado | |
| 0 | Decisão 4 — função de qualidade | aprovado (D-016 Manhattan confirmada) | |
| 0 | Decisão 5 — tamanhos de mapa | aprovado (D-017: 32×32 e 64×64; ≥256×256 na Fase 8) | |
| 0 | Decisão 6 — orçamento | aprovado: 300 mil nos dois tamanhos (D-037, D-041) | |
| 0 | Portão: SPEC aprovada (exceto orçamento, que fecha após a Fase 1) | aprovado (22/11) | |
| 1 | Estrutura do repositório na raiz | feito | |
| 1 | `Wfc.Core` (PCG32, tileset, layout, solver com backtracking, pesos por célula) | feito | |
| 1 | Testes obrigatórios (24 testes) | feito: verdes no substituto (nuvem) e no xUnit real (Windows, 22/11) | |
| 1 | Formato de mapa v1, JSON Schema, `/samples`, prévia PNG | feito | |
| 1 | Benchmark (`docs/fase-1-wfc/BENCHMARK.md`) | feito: nuvem e Windows (oficial) | |
| 1 | Decisão D-026: backtracking vira descritivo; entra custo computacional | aprovado (opção A) | |
| 1 | Portão da Fase 1 | aprovado (22/11) | |
| 2 | Avaliação (`Wfc.Evaluation`): conectividade, violações, qualidade, métricas de conjunto | feito | |
| 2 | Testes com mapas montados à mão + conferência contra referências (20 testes) | feito (substituto do xUnit) | rodar `dotnet test` no Windows |
| 2 | Taxa de factíveis do G1 (SPEC 3.2) | medida: 0% → Factibilidade zero no G1 (D-029), opção A | |
| 2 | Piloto: GA minimizando violações em 32×32 | feito: factível em <1100 gerações, mas por ausência de estruturas | |
| 2 | Factível por ausência (D-031): `V_presence` implementada, 27 testes de avaliação | feito | rodar `dotnet test` no Windows |
| 2 | Piloto 2 (com presença): 4 de 5 seeds factíveis em 17–37 mil gerações | feito | |
| 2 | Rio colado na borda (D-032): implementada, 28 testes de avaliação | feito | |
| 2 | Pilotos 3 a 5 (variantes de medida do rio) | feito | |
| 2 | Rio como linha (D-033): implementada, 31 testes de avaliação | feito | |
| 2 | Piloto 6 (rio em linha, 300 mil gerações): 2 de 5 factíveis; 3 param a 1–2 pontas soltas | feito | |
| 2 | Ponta solta graduada pela distância (D-034): implementada, 33 testes de avaliação | feito | |
| 2 | Piloto 7 (D-034, fitness bruta): 0 de 5 factíveis | feito | |
| 2 | Calibração provisória (SPEC 3.1) | feito | oficial na Fase 3 |
| 2 | Piloto 8 (fitness normalizada): 3 de 5 factíveis em 300 mil gerações | feito | |
| 2 | Conectividade quase total no G1 | retirada da fila (resolvida pelas D-031 e D-033) | |
| 2 | Diferença entre padrões 2×2 (D-035): Jensen–Shannon | aprovado | |
| 2 | Portão da Fase 2 | aprovado (23/11) | |
| 3 | Calibração oficial congelada (`configs/normalization.json`) | feito (23/11) | |
| 3 | Runner da Fase 3 (`run`, G1 e G2) | feito | |
| 3 | G1 oficial: 30 seeds × {32, 64} (`docs/fase-3-baselines/RESULTADOS.md`) | feito | |
| 3 | Análise do 0,0 backtracks antigo | feito | |
| 3 | Pilotos 9 e 10 (64×64): com teto, mapa vazio; sem teto, rio e montanha | feito | |
| 3 | Teto da normalização (D-036): sem teto | feito | |
| 3 | Pastas por fase em `docs/` e `configs/` | feito | |
| 3 | Piloto 11 (64×64, sem teto, 300 mil gerações): nenhum factível; rio parou em 19–22 de 32 | feito | |
| 3 | Orçamento em duas etapas (D-037): 300 mil no 32×32; 64×64 após piloto do FI-2Pop | aprovado (23/11) | |
| 3 | G2 32×32: 30 seeds, N = 300 mil: 0 factíveis em 9 milhões | feito | |
| 3 | Portão da Fase 3 (parcial: G2 64×64 depois da Fase 5) | aprovado (23/11) | |
| 3 | G2 64×64: 30 seeds, 300 mil (D-041) | vai para a Fase 6 (Windows) | |
| 4 | Base evolutiva (`Wfc.Evolution`): cromossomo, operadores, GA do artigo | feito (usado nos pilotos da Fase 2) | |
| 4 | Testes unitários do GA (8 testes) | feito | |
| 4 | Curva do G2 e `analysis/plot_curves.py` | feito | |
| 4 | Teste de sanidade adaptado (D-038): GA 7 de 10 factíveis, G2 0 de 10 | feito | |
| 4 | Portão da Fase 4 | aprovado (23/11) | |
| 5 | Tamanho e reprodução das duas populações (D-039) | aprovado | |
| 5 | Desempate na população infactível (D-040): sem desempate | aprovado | |
| 5 | Implementação do FI-2Pop (`Fi2PopWfc`) + 6 testes; G3 no runner com dinâmica populacional | feito | |
| 5 | Piloto do FI-2Pop no 64×64 (`docs/fase-5-fi2pop/PILOTO_64.md`): nenhum factível em 300 mil; uma seed a 0,017 | feito | |
| 5 | Orçamento do 64×64 (D-041): 300 mil | aprovado | |
| 5 | G3 32×32 nas 10 seeds de sanidade + gráficos de dinâmica (`docs/fase-5-fi2pop/RESULTADOS.md`) | feito | |
| 5 | Portão da Fase 5 (inclui a rodada de coerência) | aprovado (23/11) | |
| 5 | Variante: mutação 0,01 na população factível — dobra a população factível, qualidade igual (exploratória) | feito | |
| 5 | Rodada de coerência (D-042), etapa 1 (D-043): tileset-v2, afinidade k = 1, custo de terreno — G3 32×32: 10 de 10 factíveis, qualidade 0,62–0,77 (`docs/fase-5b-coerencia/`) | feito | |
| 5 | Rodada de coerência, etapa 2 (D-045): `V_road` — G3 32×32: 0 de 10; afrouxada (D-046): 2 de 10 → rodada encerrada na etapa 1 | feito | |
| 5 | Rodada de coerência, etapa 3: rio separando spawn e objetivo | iteração futura (D-046) | |
| 5 | Configs e script da Fase 6 (`configs/fase-6/`, `scripts/run_fase6.ps1`) | atualizado para a v2 (etapa 1), nomes `-v2` | |
| 6 | Experimentos (Windows, 23–24/11) | feito | |
| 6 | Estatística, gráficos e `docs/RESULTS.md` (`analysis/stats_fase6.py`) | feito | |
| 6 | Portão da Fase 6 (revisão dos resultados) | aguardando | |
| 6 | Apresentação do estado da pesquisa (slides + resumo/glossário) | feito (24/11) | |
| — | **Ordem combinada (24/11): 1) viewer Unity → 2) G4 → 3) Fase 8; depois, o artigo** | | |
| 7 | G4 Penalizado (opcional) | não iniciada | depois do viewer |
| 8 | Escala ≥256×256 por chunks (opcional) | não iniciada | Fase 6 |

## Trilha do viewer (Unity)

| Item | Status | Bloqueio |
|---|---|---|
| Confirmar versão exata da Unity LTS | feito: 6000.3.10f1 (D-047) | |
| Código do viewer (carga, terreno, navegação, overlays, HUD, comparação, capturas) | feito (25/11), compilado fora da Unity | |
| Mapas de exemplo em `StreamingAssets/samples` e `docs/VIEWER.md` | feito (25/11) | |
| Portão do viewer: testar na Unity (Play, 64×64 < 1 s, modo a pé, capturas) | aguardando | Nícolas |

## Infraestrutura

| Item | Status | Bloqueio |
|---|---|---|
| Repositório `Furvos/TCC` com `docs/` versionado | pendente | push destes arquivos |
| Ambiente .NET para compilar e medir | parcial | SDK 8 instalado na nuvem do Claude (sem NuGet). Benchmarks oficiais e `dotnet test` com xUnit real: no Windows do Nícolas |
| Primeiro commit no repositório | feito pelo Nícolas (`8bbd8ca`) | |

## Pesquisa bibliográfica (paralela)

| Item | Status |
|---|---|
| Confirmar por busca sistemática que FI-2Pop + WFC não foi publicado | pendente |
| Liapis et al. (2015), constrained novelty search, como precedente de FI-2Pop em PCG | pendente |

## Iterações futuras (fora do escopo atual)

| Item | Origem |
|---|---|
| Obrigar ponte quando o rio separa o spawn do objetivo (hoje isso só deixa o mapa infactível via `V_conn`) | Nícolas, 22/11, ao aprovar a D-032 |
