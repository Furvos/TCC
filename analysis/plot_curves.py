"""Curvas de convergência: melhor soma normalizada de violações × gerações de WFC (mediana e quartis entre execuções).

Uso:
  python analysis/plot_curves.py --ga "results/phase4-sanity-ga-s*/curve.csv" --g2 results/phase4-sanity-g2/curve.csv -o figura.png

--ga  curvas do comando `pilot` (colunas generations, bestFitness = −soma); aceita padrão glob.
--g2  curva do comando `run` para o G2 (colunas generations, bestViolationSum).
Mapas factíveis têm soma 0. Imprime também a tabela por marco de gerações.
"""
import argparse
import csv
import glob

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402
import numpy as np  # noqa: E402


def step_value(points, g):
    """Valor da curva (melhor até agora) na geração g: último ponto com geração ≤ g."""
    v = np.nan
    for gen, val in points:
        if gen <= g:
            v = val
        else:
            break
    return v


def load_ga(pattern):
    runs = {}
    for path in sorted(glob.glob(pattern)):
        with open(path, newline="") as f:
            for row in csv.DictReader(f):
                runs.setdefault(row["seedBase"], []).append((int(row["generations"]), -float(row["bestFitness"])))
    return runs


def load_g2(path):
    runs = {}
    with open(path, newline="") as f:
        for row in csv.DictReader(f):
            runs.setdefault(row["seedBase"], []).append((int(row["generations"]), float(row["bestViolationSum"])))
    return runs


def band(runs, grid):
    m = np.array([[step_value(sorted(p), g) for g in grid] for p in runs.values()])
    return np.nanpercentile(m, 25, axis=0), np.nanmedian(m, axis=0), np.nanpercentile(m, 75, axis=0), m


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--ga", required=True)
    ap.add_argument("--g2", required=True)
    ap.add_argument("--g3", default="", help="curve.csv do comando run para o G3 (mesmo formato do G2)")
    ap.add_argument("--budget", type=int, default=300_000)
    ap.add_argument("-o", "--out", required=True)
    args = ap.parse_args()

    ga, g2 = load_ga(args.ga), load_g2(args.g2)
    g3 = load_g2(args.g3) if args.g3 else None
    grid = np.linspace(5_000, args.budget, 60).astype(int)
    fig, ax = plt.subplots(figsize=(7.5, 4.2))
    series = [("GA de uma população", ga, "#1f6fb4"), ("G2 (WFC best-of-N)", g2, "#c0392b")]
    if g3:
        series.append(("G3 (FI-2Pop)", g3, "#1a7f4b"))
    for name, runs, color in series:
        q1, med, q3, _ = band(runs, grid)
        ax.plot(grid, med, color=color, lw=2, label=f"{name} — mediana (n = {len(runs)})")
        ax.fill_between(grid, q1, q3, color=color, alpha=0.18, lw=0, label=f"{name} — quartis 1 a 3")
    ax.set_xlabel("Gerações de WFC")
    ax.set_ylabel("Melhor soma normalizada de violações")
    ax.set_ylim(bottom=0)
    ax.set_xlim(0, args.budget)
    ax.axhline(0, color="#444", lw=0.8)
    ax.text(args.budget * 0.99, 0.02, "factível = 0", ha="right", va="bottom", fontsize=8, color="#444")
    ax.legend(fontsize=8, frameon=False)
    ax.grid(alpha=0.25)
    fig.tight_layout()
    fig.savefig(args.out, dpi=160)

    print("gerações | " + " | ".join(f"{n} mediana [Q1–Q3]" for n, _, _ in series))
    for g in (5_000, 50_000, 100_000, 150_000, 200_000, 250_000, args.budget):
        cells = []
        for _, runs, _ in series:
            b = band(runs, [g])
            cells.append(f"{b[1][0]:.3f} [{b[0][0]:.3f}–{b[2][0]:.3f}]")
        print(f"{g:>8} | " + " | ".join(cells))


if __name__ == "__main__":
    main()
