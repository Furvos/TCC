# FI-2Pop-WFC (TCC)

Implementação experimental do TCC: Wave Function Collapse guiado por um algoritmo genético FI-2Pop para gerar mapas de terreno com coerência global.

Documentação em `docs/`: `SPEC.md` (especificação aprovada), `DECISIONS.md`, `TASKS.md`, `MAP_FORMAT.md`, `CHANGELOG.md`.

## Estrutura

| Pasta | Conteúdo |
|---|---|
| `src/Wfc.Core` | WFC Simple Tiled Model (netstandard2.1, sem dependências, compatível com Unity) |
| `src/Wfc.Evaluation` | Avaliação: conectividade, violações, qualidade, métricas de conjunto (netstandard2.1) |
| `src/Wfc.IO` | Leitura do tileset e escrita/leitura do formato de mapa (net8.0) |
| `src/Wfc.Experiments` | Runner de experimentos dirigido por config (net8.0) |
| `tests/` | Testes xUnit (`Wfc.Core.Tests`) e um substituto offline do xUnit (`XunitShim`) |
| `configs/` | Tileset e configs de cada experimento |
| `samples/` | Mapas de exemplo, JSON Schema do formato e prévia PNG |
| `analysis/` | Scripts Python (render, estatística) |
| `viewer-unity/` | Visualizador 3D (projeto Unity separado; trilha própria) |

## Comandos (requer .NET SDK 8)

```bash
# testes (com acesso ao NuGet)
dotnet test -c Release

# testes sem NuGet (substituto do xUnit)
dotnet build tests/Wfc.Core.Tests -c Release -p:UseXunitShim=true
dotnet tests/Wfc.Core.Tests/bin/Release/net8.0/Wfc.Core.Tests.dll

# benchmark da Fase 1 (saída em results/phase1-benchmark/)
dotnet run --project src/Wfc.Experiments -c Release -- bench configs/phase1-benchmark.json

# Fase 2: taxa de factíveis do G1 (saída em results/phase2-g1-feasibility/)
dotnet run --project src/Wfc.Experiments -c Release -- feasibility configs/phase2-g1-feasibility.json

# mapas de exemplo e prévia
dotnet run --project src/Wfc.Experiments -c Release -- sample configs/phase1-samples.json
python analysis/render_map.py samples/g1_32x32_seed1.json samples/g1_64x64_seed1.json -o samples/g1_preview.png
```

Rode os comandos a partir da raiz do repositório.
