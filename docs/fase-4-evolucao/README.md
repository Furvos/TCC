# Fase 4 — Base evolutiva

**Aguardando portão** (iniciada em 23/11/2026).

## Objetivo

Implementar e validar os componentes do Genetic-WFC (Bailly & Levieux, 2022) que o FI-2Pop reutiliza: cromossomo com um gene por célula (módulo a impulsionar), boost fixo e alto, seed do WFC fixa, re-encoding, crossover 2D de um ponto, mutação uniforme, torneio e reinserção elitista.

## O que foi feito

- `src/Wfc.Evolution` (implementado na Fase 2 para os pilotos): `GeneticWfc`, `GeneticOperators`, `GaParameters`. Parâmetros do artigo: Pop_min 50, Pop_max 60, p_cross 0,75, p_mut 0,04; os que o artigo não publica: torneio de 2 e boost ×1000 (GA próprio com parâmetros do artigo, D-030).
- `tests/Wfc.Evolution.Tests`: 8 testes (crossover 2D com as duas orientações, mutação que respeita células fixas e a taxa, torneio, re-encoding, determinismo do mapa e da evolução, tamanhos e contagem de gerações, elitismo, melhora sobre a população inicial).
- O G2 passou a registrar a curva da melhor soma (`curve.csv`), e `analysis/plot_curves.py` desenha mediana e quartis.
- Teste de sanidade adaptado (D-038): GA × G2 nas mesmas seeds e orçamento.

## Resultados

| | GA de uma população | G2 |
|---|---|---|
| Execuções com factível (10 seeds, 300 mil gerações) | **7 de 10** | **0 de 10** |
| Melhor soma normalizada ao fim (média) | 0,006 | 0,746 |

Curva crescente e consistente entre execuções (figura `figuras/sanidade_ga_vs_g2.png`). Detalhes em `SANIDADE.md`.

## Decisões desta fase

GA próprio com parâmetros do artigo (D-030, da Fase 2), **Teste de sanidade adaptado (D-038)**.

## Arquivos

| O quê | Onde |
|---|---|
| Código | `src/Wfc.Evolution`; comando `pilot` em `src/Wfc.Experiments/Pilot.cs` |
| Testes | `tests/Wfc.Evolution.Tests` |
| Configs | `configs/fase-4/sanity-ga.json`, `configs/fase-4/sanity-g2.json` |
| Script | `analysis/plot_curves.py` |
| Relatório e figura | `SANIDADE.md`, `figuras/sanidade_ga_vs_g2.png` |

## Como reproduzir

```bash
dotnet test -c Release
dotnet run --project src/Wfc.Experiments -c Release -- run configs/fase-4/sanity-g2.json
dotnet run --project src/Wfc.Experiments -c Release -- pilot configs/fase-4/sanity-ga.json
python analysis/plot_curves.py --ga "results/phase4-sanity-ga/curve.csv" --g2 results/phase4-sanity-g2/curve.csv -o curvas.png
```

## Para o artigo

- A figura `figuras/sanidade_ga_vs_g2.png` é forte para a Introdução ou para os Resultados preliminares: o WFC com filtragem estaciona, a busca guiada chega a zero.
- O GA começa pior que o WFC puro (boost forte em cromossomos aleatórios) e o ultrapassa em menos de 10 mil gerações: vale uma frase sobre o custo inicial da busca guiada.
- Isto valida a base (a população infactível do FI-2Pop); a comparação oficial é G3 × G2 na Fase 6.
