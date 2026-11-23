# Fase 5 — FI-2Pop-WFC (G3)

**Em andamento** (iniciada em 23/11/2026).

## Objetivo

Implementar o método proposto: duas populações sobre o Genetic-WFC. A factível otimiza a qualidade; a infactível minimiza as violações; cada filho é roteado pela factibilidade.

## O que foi feito

- `src/Wfc.Evolution/Fi2PopWfc.cs`: FI-2Pop com as regras aprovadas (D-039, D-040) e log de dinâmica populacional por época.
- 6 testes (`tests/Wfc.Evolution.Tests/Fi2PopTests.cs`): roteamento, divisão 25/25, populações que não esvaziam, elitismo por população, migrações, determinismo.
- Runner `run` com `group: "G3"` e `dynamics.csv`; `analysis/plot_dynamics.py`.
- Piloto no 64×64 → Orçamento do 64×64 (D-041): 300 mil gerações.
- Primeiros resultados no 32×32 contra G2 e GA de uma população (`RESULTADOS.md`).
- Configs e script da Fase 6 para rodar no Windows (`configs/fase-6/`, `scripts/run_fase6.ps1`).

## Resultados até aqui

| 32×32, 10 seeds, 300 mil gerações | G2 | GA de uma população | G3 |
|---|---|---|---|
| Execuções com factível | 0 | 7 | 5 |
| Qualidade (factíveis) | — | 0,517 – 0,666 | 0,596 – 0,600 |

Dinâmica: cerca de 22 de 25 filhos da população factível nascem infactíveis; a população factível fica com 10 a 15 indivíduos; a qualidade estaciona em ~0,60 (sinuosidade 0).

## Decisões desta fase

**Tamanho e reprodução das duas populações (D-039)**, **Desempate na população infactível (D-040)**, **Orçamento do 64×64 (D-041)**.

## Arquivos

| O quê | Onde |
|---|---|
| Código | `src/Wfc.Evolution/Fi2PopWfc.cs`, `src/Wfc.Experiments/Baselines.cs` (G3) |
| Testes | `tests/Wfc.Evolution.Tests/Fi2PopTests.cs` |
| Configs | `configs/fase-5/` |
| Scripts | `analysis/plot_dynamics.py`, `analysis/plot_curves.py` |
| Relatórios | `RESULTADOS.md`, `PILOTO_64.md` |
| Figuras | `figuras/dinamica_g3_32.png`, `figuras/curvas_g2_ga_g3_32.png`, `figuras/piloto_g3_64.png` |

## Como reproduzir

```bash
dotnet run --project src/Wfc.Experiments -c Release -- run configs/fase-5/g3-32-sanity-seeds.json
python analysis/plot_dynamics.py results/phase5-g3-32-sanity-seeds/dynamics.csv -o dinamica.png
python analysis/plot_curves.py --ga "results/phase4-sanity-ga-s*/curve.csv" --g2 results/phase4-sanity-g2/curve.csv --g3 results/phase5-g3-32-sanity-seeds/curve.csv -o curvas.png
```

## Para o artigo

- Antes do primeiro factível, o FI-2Pop se reduz ao GA de uma população; a diferença do método aparece depois, na qualidade dos factíveis.
- A fragilidade da região factível (a maioria dos filhos de pais factíveis cai fora dela) é uma observação relevante para a discussão do FI-2Pop em PCG com restrições globais.
