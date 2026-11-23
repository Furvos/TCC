#!/usr/bin/env bash
# Fase 6 em Linux/macOS. Mesma lógica de scripts/run_fase6.ps1 (retoma; ordem do mais rápido ao mais lento).
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet build src/Wfc.Experiments -c Release > /dev/null
exe=src/Wfc.Experiments/bin/Release/net8.0/Wfc.Experiments.dll
mkdir -p results
for c in ${1:-g1 g2-32 g3-32 g2-64 g3-64}; do
  name=$(python3 -c "import json;print(json.load(open('configs/fase-6/$c.json'))['name'])")
  if [ -f "results/$name/summary.json" ]; then echo "[$c] já concluída — pulando."; continue; fi
  echo "[$c] começando: $(date '+%d/%m %H:%M')"
  dotnet "$exe" run "configs/fase-6/$c.json" 2>&1 | tee "results/fase6_$c.log"
done
