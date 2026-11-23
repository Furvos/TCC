# TASKS

Última atualização: 2026-11-22 (Fase 1 implementada; aguardando portão).

## Trilha principal

| Fase | Item | Status | Bloqueio |
|---|---|---|---|
| 0 | Decisão 1 — tileset | aprovado | |
| 0 | Decisão 2 — spawn e objetivo | aprovado | |
| 0 | Decisão 3 — restrições globais | aprovado | |
| 0 | Decisão 4 — função de qualidade | aprovado (D-016 Manhattan confirmada) | |
| 0 | Decisão 5 — tamanhos de mapa | aprovado (D-017: 32×32 e 64×64; ≥256×256 na Fase 8) | |
| 0 | Decisão 6 — orçamento | pendente | benchmark da Fase 1 |
| 0 | Portão: SPEC aprovada (exceto orçamento, que fecha após a Fase 1) | aprovado (22/11) | |
| 1 | Estrutura do repositório na raiz | feito | |
| 1 | `Wfc.Core` (PCG32, tileset, layout, solver com backtracking, pesos por célula) | feito | |
| 1 | Testes obrigatórios (24 testes) | feito: verdes no substituto (nuvem) e no xUnit real (Windows, 22/11) | |
| 1 | Formato de mapa v1, JSON Schema, `/samples`, prévia PNG | feito | |
| 1 | Benchmark (`docs/BENCHMARK_FASE1.md`) | feito: nuvem e Windows (oficial) | |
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
| 2 | Portão da Fase 2 | aguardando ok | Nícolas |
| 3 | Baselines G1 e G2; lote de calibração das violações | não iniciada | Fase 2 |
| 4 | Base evolutiva (`Wfc.Evolution`) | não iniciada | Fase 3 |
| 5 | FI-2Pop-WFC (G3) | não iniciada | Fase 4 |
| 6 | Experimentos e estatística | não iniciada | Fase 5 |
| 7 | G4 Penalizado (opcional) | não iniciada | aprovação explícita |
| 8 | Escala ≥256×256 por chunks (opcional) | não iniciada | Fase 6 |

## Trilha do viewer (Unity)

| Item | Status | Bloqueio |
|---|---|---|
| Confirmar versão exata da Unity LTS | pendente | Nícolas |
| Início do viewer | não iniciado | formato de mapa e `/samples` (Fase 1) |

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
