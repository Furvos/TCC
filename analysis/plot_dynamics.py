"""Dinâmica populacional do FI-2Pop (G3) a partir de results/<execução>/dynamics.csv.

Uso: python analysis/plot_dynamics.py results/<execução>/dynamics.csv -o figura.png [--size 32]

Três painéis por gerações de WFC (uma linha fina por seed e a mediana em destaque):
  1. tamanho das populações factível e infactível;
  2. melhor fitness de cada população (factível: qualidade; infactível: −soma das violações);
  3. migrações por época em cada direção (média móvel).
"""
import argparse
import csv
from collections import defaultdict

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402
import numpy as np  # noqa: E402

C_F, C_I = "#1a7f4b", "#b03a2e"


def load(path, size):
    runs = defaultdict(list)
    with open(path, newline="") as f:
        for r in csv.DictReader(f):
            if size and int(r["size"]) != size:
                continue
            runs[r["seedBase"]].append(r)
    return runs


def col(rows, name, cast=float):
    out = []
    for r in rows:
        v = r[name]
        out.append(cast(v) if v != "" else np.nan)
    return np.array(out)


def median_on_grid(runs, name, grid):
    vals = []
    for rows in runs.values():
        g = col(rows, "generations", int)
        y = col(rows, name)
        vals.append(np.interp(grid, g, y, left=np.nan, right=np.nan) if len(g) > 1 else np.full(len(grid), np.nan))
    return np.nanmedian(np.array(vals), axis=0)


def smooth(y, k=5):
    if len(y) < k:
        return y
    return np.convolve(np.nan_to_num(y), np.ones(k) / k, mode="same")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("dynamics")
    ap.add_argument("-o", "--out", required=True)
    ap.add_argument("--size", type=int, default=0)
    args = ap.parse_args()
    runs = load(args.dynamics, args.size)
    gmax = max(col(rows, "generations", int).max() for rows in runs.values())
    grid = np.linspace(0, gmax, 200)

    fig, axes = plt.subplots(3, 1, figsize=(8, 9), sharex=True)
    ax1, ax2, ax3 = axes
    for rows in runs.values():
        g = col(rows, "generations", int)
        ax1.plot(g, col(rows, "feasibleSize"), color=C_F, alpha=0.18, lw=0.8)
        ax1.plot(g, col(rows, "infeasibleSize"), color=C_I, alpha=0.18, lw=0.8)
        ax2.plot(g, col(rows, "feasibleBest"), color=C_F, alpha=0.18, lw=0.8)
        ax2.plot(g, col(rows, "infeasibleBest"), color=C_I, alpha=0.18, lw=0.8)
        ax3.plot(g, smooth(col(rows, "migrationsInfeasibleToFeasible")), color=C_F, alpha=0.18, lw=0.8)
        ax3.plot(g, smooth(col(rows, "migrationsFeasibleToInfeasible")), color=C_I, alpha=0.18, lw=0.8)
    n = len(runs)
    ax1.plot(grid, median_on_grid(runs, "feasibleSize", grid), color=C_F, lw=2.2, label="factível (mediana)")
    ax1.plot(grid, median_on_grid(runs, "infeasibleSize", grid), color=C_I, lw=2.2, label="infactível (mediana)")
    ax1.set_ylabel("Tamanho da população")
    ax1.set_ylim(0, 62)
    ax1.legend(fontsize=8, frameon=False, loc="center right")
    ax1.set_title(f"Dinâmica populacional do FI-2Pop — {n} execuções (linhas finas: uma por seed)", fontsize=10)

    ax2.plot(grid, median_on_grid(runs, "infeasibleBest", grid), color=C_I, lw=2.2, label="infactível: −soma das violações")
    ax2.plot(grid, median_on_grid(runs, "feasibleBest", grid), color=C_F, lw=2.2, label="factível: qualidade")
    ax2.set_ylabel("Melhor fitness")
    ax2.axhline(0, color="#444", lw=0.7)
    ax2.legend(fontsize=8, frameon=False, loc="lower right")

    ax3.set_ylabel("Migrações por época\n(média móvel)")
    ax3.set_xlabel("Gerações de WFC")
    ax3.plot([], [], color=C_F, label="infactível → factível")
    ax3.plot([], [], color=C_I, label="factível → infactível")
    ax3.legend(fontsize=8, frameon=False, loc="upper right")
    for ax in axes:
        ax.grid(alpha=0.25)
    fig.tight_layout()
    fig.savefig(args.out, dpi=160)


if __name__ == "__main__":
    main()
