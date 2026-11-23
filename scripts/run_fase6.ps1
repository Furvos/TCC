# Fase 6 — experimentos oficiais (G1, G2 e G3; 30 seeds-base × {32×32, 64×64}; 300 mil gerações de WFC).
# Uso, na raiz do repositório:   powershell -ExecutionPolicy Bypass -File scripts\run_fase6.ps1
# Opcional: -Parallelism N (padrão: o valor das configs, 4) e -Only g3-32 (roda só uma config).
#
# Retoma de onde parou: uma config cujo results\<nome>\summary.json já existe é pulada.
# Ordem: do mais rápido ao mais lento, para resultados parciais saírem cedo.
# Tempo estimado (Windows do Nícolas, ~1,4 ms/geração no 32×32 e ~10,3 ms no 64×64):
#   G1: segundos | G2-32 e G3-32: ~3,5 h de CPU cada | G2-64 e G3-64: ~26 h de CPU cada.
#   Divida pelo ganho real do paralelismo (2× a 4×). Total: ~15 a 30 h.
# Antes de começar: feche programas pesados e desative a suspensão do Windows.

param(
    [int]$Parallelism = 0,
    [string]$Only = ""
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

Write-Host "Compilando (Release)..."
dotnet build src/Wfc.Experiments -c Release | Out-Null
$exe = "src/Wfc.Experiments/bin/Release/net8.0/Wfc.Experiments.dll"

$configs = @("g1", "g2-32", "g3-32", "g2-64", "g3-64")
if ($Only -ne "") { $configs = @($Only) }
New-Item -ItemType Directory -Force -Path results | Out-Null

foreach ($c in $configs) {
    $cfgPath = "configs/fase-6/$c.json"
    $cfg = Get-Content $cfgPath -Raw | ConvertFrom-Json
    $summary = "results/$($cfg.name)/summary.json"
    if (Test-Path $summary) {
        Write-Host "[$c] já concluída ($summary) — pulando."
        continue
    }
    if ($Parallelism -gt 0) {
        $cfg.parallelism = $Parallelism
        $tmp = "results/_cfg_$c.json"
        $cfg | ConvertTo-Json -Depth 10 | Set-Content $tmp -Encoding UTF8
        $cfgPath = $tmp
    }
    $log = "results/fase6_$c.log"
    Write-Host "[$c] começando às $(Get-Date -Format 'dd/MM HH:mm'). Log: $log"
    dotnet $exe run $cfgPath 2>&1 | Tee-Object -FilePath $log
    if ($LASTEXITCODE -ne 0) { throw "[$c] falhou (código $LASTEXITCODE). Veja $log." }
    Write-Host "[$c] concluída às $(Get-Date -Format 'dd/MM HH:mm')."
}
Write-Host "Fase 6 concluída. Envie a pasta results/ (ou só os summary.json, runs.csv, curve.csv e dynamics.csv) para a análise."
