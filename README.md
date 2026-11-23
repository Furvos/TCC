# FI-2Pop-WFC (TCC)

Implementação experimental do TCC: Wave Function Collapse guiado por um algoritmo genético FI-2Pop para gerar mapas de terreno com coerência global.

Documentação em `docs/` — comece por `docs/README.md` (índice, com uma pasta por fase).

## Estrutura

| Pasta | Conteúdo |
|---|---|
| `src/Wfc.Core` | WFC Simple Tiled Model (netstandard2.1, sem dependências, compatível com Unity) |
| `src/Wfc.Evaluation` | Avaliação: conectividade, violações, qualidade, métricas de conjunto (netstandard2.1) |
| `src/Wfc.Evolution` | GA do Genetic-WFC (base do FI-2Pop) (netstandard2.1) |
| `src/Wfc.IO` | Leitura do tileset e escrita/leitura do formato de mapa (net8.0) |
| `src/Wfc.Experiments` | Runner de experimentos dirigido por config (net8.0) |
| `tests/` | Testes xUnit (`Wfc.Core.Tests`) e um substituto offline do xUnit (`XunitShim`) |
| `configs/` | `tileset.json` e `normalization.json` (compartilhados) e uma subpasta por fase |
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
dotnet run --project src/Wfc.Experiments -c Release -- bench configs/fase-1/benchmark.json

# Fase 3: G1 oficial (saída em results/phase3-g1/)
dotnet run --project src/Wfc.Experiments -c Release -- run configs/fase-3/g1.json

# Fase 2: taxa de factíveis do G1 (saída em results/phase2-g1-feasibility/)
dotnet run --project src/Wfc.Experiments -c Release -- feasibility configs/fase-2/g1-feasibility.json

# mapas de exemplo e prévia
dotnet run --project src/Wfc.Experiments -c Release -- sample configs/fase-1/samples.json
python analysis/render_map.py samples/g1_32x32_seed1.json samples/g1_64x64_seed1.json -o samples/g1_preview.png
```

Rode os comandos a partir da raiz do repositório.
