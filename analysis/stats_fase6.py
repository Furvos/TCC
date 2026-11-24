"""Estatística e gráficos da Fase 6 (G1, G2, G3 × 32×32 e 64×64).

Uso, na raiz do repositório:
    python analysis/stats_fase6.py --results results --out docs/fase-6-experimentos

Gera:
    <out>/stats.json             todos os números (para reprodutibilidade)
    <out>/figuras/*.png          curvas, boxplots, galeria

Testes (PROMPT_COORDENACAO, Fase 6):
    contínuas  -> Kruskal-Wallis entre os grupos; Mann-Whitney bilateral par a par com correção de Holm;
                  delta de Cliff como tamanho de efeito; IC 95% da mediana por bootstrap (10 000 reamostras, seed fixa).
    proporções -> exato de Fisher par a par com correção de Holm; IC 95% por bootstrap.
As seeds-base são as mesmas nos três grupos; os testes tratam os grupos como amostras independentes,
como previsto no protocolo. O teste pareado (Wilcoxon) é reportado à parte, só como verificação.
"""
import argparse
import csv
import glob
import itertools
import json
import os
from collections import Counter, defaultdict

import numpy as np
from scipy import stats

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt

GROUPS = ["G1", "G2", "G3"]
SIZES = [32, 64]
COLORS = {"G1": "#8a8a8a", "G2": "#3b78c2", "G3": "#d9731f"}
RNG_SEED = 20261124
N_BOOT = 10_000


# ----------------------------------------------------------------------------- leitura

def run_dirs(results):
    d = {}
    for g in GROUPS:
        for s in SIZES:
            name = "phase6-g1-v2" if g == "G1" else f"phase6-{g.lower()}-{s}-v2"
            d[(g, s)] = os.path.join(results, name)
    return d


def read_runs(path, size):
    rows = [r for r in csv.DictReader(open(os.path.join(path, "runs.csv"), encoding="utf-8")) if int(r["size"]) == size]
    rows.sort(key=lambda r: int(r["seedBase"]))
    return rows


def fnum(x):
    return float(x) if x not in ("", None) else float("nan")


def load_map(path):
    d = json.load(open(path, encoding="utf-8"))
    t = np.array(d["tiles"])
    if t.ndim == 1:
        t = t.reshape(d["height"], d["width"])
    return d, t


def map_paths(path, group, size):
    return sorted(glob.glob(os.path.join(path, "maps", f"{group.lower()}_{size}x{size}_seed*.json")))


# ----------------------------------------------------------------------------- estatística

def cliffs_delta(a, b):
    a, b = np.asarray(a), np.asarray(b)
    gt = (a[:, None] > b[None, :]).sum()
    lt = (a[:, None] < b[None, :]).sum()
    return (gt - lt) / (len(a) * len(b))


def cliff_label(d):
    ad = abs(d)
    return "desprezível" if ad < 0.147 else "pequeno" if ad < 0.33 else "médio" if ad < 0.474 else "grande"


def holm(pvals):
    """Correção de Holm-Bonferroni. pvals: dict chave -> p. Devolve dict chave -> p ajustado."""
    items = sorted(pvals.items(), key=lambda kv: kv[1])
    m = len(items)
    adj, running = {}, 0.0
    for i, (k, p) in enumerate(items):
        running = max(running, min(1.0, (m - i) * p))
        adj[k] = running
    return adj


def boot_ci(x, fn=np.median, n=N_BOOT, seed=RNG_SEED):
    x = np.asarray([v for v in x if not np.isnan(v)])
    if len(x) == 0:
        return (float("nan"), float("nan"))
    rng = np.random.default_rng(seed)
    idx = rng.integers(0, len(x), size=(n, len(x)))
    vals = fn(x[idx], axis=1)
    return (float(np.percentile(vals, 2.5)), float(np.percentile(vals, 97.5)))


def compare_continuous(samples):
    """samples: dict grupo -> lista. Kruskal-Wallis + Mann-Whitney com Holm + Cliff."""
    groups = [g for g in GROUPS if g in samples and len(samples[g]) > 0]
    out = {"groups": {}}
    for g in groups:
        x = np.asarray(samples[g], dtype=float)
        out["groups"][g] = {
            "n": int(len(x)),
            "median": float(np.median(x)),
            "q1": float(np.percentile(x, 25)),
            "q3": float(np.percentile(x, 75)),
            "mean": float(np.mean(x)),
            "ci95Median": boot_ci(x),
        }
    if len(groups) >= 2:
        allsame = len(set(np.concatenate([np.asarray(samples[g], float) for g in groups]))) == 1
        if len(groups) >= 3 and not allsame:
            h, p = stats.kruskal(*[samples[g] for g in groups])
            out["kruskal"] = {"H": float(h), "p": float(p)}
        raw, pairs = {}, {}
        for a, b in itertools.combinations(groups, 2):
            if allsame:
                p = 1.0
            else:
                p = float(stats.mannwhitneyu(samples[a], samples[b], alternative="two-sided").pvalue)
            raw[f"{a}-{b}"] = p
            d = float(cliffs_delta(samples[a], samples[b]))
            pairs[f"{a}-{b}"] = {"p": p, "cliff": d, "effect": cliff_label(d)}
        for k, v in holm(raw).items():
            pairs[k]["pHolm"] = v
        out["pairs"] = pairs
    return out


def compare_proportions(counts):
    """counts: dict grupo -> (sucessos, n). Fisher par a par com Holm; IC por bootstrap."""
    out = {"groups": {}}
    rng = np.random.default_rng(RNG_SEED)
    for g, (k, n) in counts.items():
        sims = rng.binomial(n, k / n, size=N_BOOT) / n if n else np.array([np.nan])
        out["groups"][g] = {"k": int(k), "n": int(n), "rate": k / n if n else float("nan"),
                            "ci95": (float(np.percentile(sims, 2.5)), float(np.percentile(sims, 97.5)))}
    raw, pairs = {}, {}
    for a, b in itertools.combinations([g for g in GROUPS if g in counts], 2):
        (ka, na), (kb, nb) = counts[a], counts[b]
        _, p = stats.fisher_exact([[ka, na - ka], [kb, nb - kb]])
        raw[f"{a}-{b}"] = float(p)
        pairs[f"{a}-{b}"] = {"p": float(p)}
    for k, v in holm(raw).items():
        pairs[k]["pHolm"] = v
    out["pairs"] = pairs
    return out


# ----------------------------------------------------------------------------- variância estrutural

def interior(t):
    return t[1:-1, 1:-1]


def hamming_mean(maps):
    vals = []
    for a, b in itertools.combinations(maps, 2):
        vals.append(float((interior(a) != interior(b)).mean()))
    return vals


def patterns(t):
    x = interior(t)
    c = Counter()
    for y in range(x.shape[0] - 1):
        for xx in range(x.shape[1] - 1):
            c[(x[y, xx], x[y, xx + 1], x[y + 1, xx], x[y + 1, xx + 1])] += 1
    return c


def js(p, q):
    keys = set(p) | set(q)
    sp, sq = sum(p.values()), sum(q.values())
    a = np.array([p.get(k, 0) / sp for k in keys])
    b = np.array([q.get(k, 0) / sq for k in keys])
    m = (a + b) / 2

    def kl(x, y):
        mask = x > 0
        return float((x[mask] * np.log2(x[mask] / y[mask])).sum())
    return 0.5 * kl(a, m) + 0.5 * kl(b, m)


def js_mean(maps):
    pats = [patterns(t) for t in maps]
    return [js(p, q) for p, q in itertools.combinations(pats, 2)]


def isolated_fraction(t, border_id):
    x = t
    n = iso = 0
    for y in range(1, x.shape[0] - 1):
        for xx in range(1, x.shape[1] - 1):
            v = x[y, xx]
            if v == border_id:
                continue
            n += 1
            if x[y - 1, xx] != v and x[y + 1, xx] != v and x[y, xx - 1] != v and x[y, xx + 1] != v:
                iso += 1
    return iso / n


# ----------------------------------------------------------------------------- gráficos

def plot_curves(dirs, figdir, size, budget=300_000):
    fig, ax = plt.subplots(figsize=(7, 4.2))
    for g in ["G2", "G3"]:
        path = os.path.join(dirs[(g, size)], "curve.csv")
        by = defaultdict(dict)
        for r in csv.DictReader(open(path, encoding="utf-8")):
            gen = int(r["generations"])
            b = (gen + 2500) // 5000 * 5000
            by[b][r["seedBase"]] = fnum(r["bestViolationSum"])
        # carrega adiante o último valor de cada seed
        seeds = sorted({s for v in by.values() for s in v})
        last = {}
        xs, med, q1, q3 = [], [], [], []
        for b in sorted(by):
            for s in seeds:
                if s in by[b]:
                    last[s] = by[b][s]
            vals = [last[s] for s in seeds if s in last and np.isfinite(last[s])]
            if len(vals) < len(seeds):
                continue
            xs.append(b)
            med.append(np.median(vals))
            q1.append(np.percentile(vals, 25))
            q3.append(np.percentile(vals, 75))
        ax.plot(xs, med, color=COLORS[g], label=f"{g} (mediana)", lw=2)
        ax.fill_between(xs, q1, q3, color=COLORS[g], alpha=0.2, label=f"{g} (Q1–Q3)")
    ax.set_xlabel("gerações de WFC")
    ax.set_ylabel("melhor soma de violações normalizadas")
    ax.set_title(f"{size}×{size}: melhor soma de violações por geração (30 seeds)")
    ax.set_xlim(0, budget)
    ax.set_ylim(bottom=0)
    ax.grid(alpha=0.3)
    ax.legend()
    fig.tight_layout()
    out = os.path.join(figdir, f"curvas_{size}.png")
    fig.savefig(out, dpi=150)
    plt.close(fig)
    return out


def plot_box(data, figdir, name, ylabel, title):
    fig, axes = plt.subplots(1, 2, figsize=(9, 4))
    for ax, size in zip(axes, SIZES):
        groups = [g for g in GROUPS if data.get((g, size))]
        vals = [data[(g, size)] for g in groups]
        if not groups:
            ax.text(0.5, 0.5, "nenhum mapa factível", ha="center", va="center", transform=ax.transAxes)
            ax.set_title(f"{size}×{size}")
            ax.set_xticks([])
            continue
        bp = ax.boxplot(vals, tick_labels=groups, patch_artist=True, widths=0.55)
        for patch, g in zip(bp["boxes"], groups):
            patch.set_facecolor(COLORS[g])
            patch.set_alpha(0.55)
        for i, v in enumerate(vals, start=1):
            jitter = np.random.default_rng(i).uniform(-0.12, 0.12, len(v))
            ax.scatter(np.full(len(v), i) + jitter, v, s=9, color="black", alpha=0.5, zorder=3)
        ax.set_title(f"{size}×{size}")
        ax.grid(alpha=0.3, axis="y")
        ax.set_ylabel(ylabel)
    fig.suptitle(title)
    fig.tight_layout()
    out = os.path.join(figdir, f"{name}.png")
    fig.savefig(out, dpi=150)
    plt.close(fig)
    return out


# ----------------------------------------------------------------------------- principal

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--results", default="results")
    ap.add_argument("--out", default="docs/fase-6-experimentos")
    args = ap.parse_args()
    figdir = os.path.join(args.out, "figuras")
    os.makedirs(figdir, exist_ok=True)

    dirs = run_dirs(args.results)
    runs = {(g, s): read_runs(dirs[(g, s)], s) for g in GROUPS for s in SIZES}
    res = {"seeds": [int(r["seedBase"]) for r in runs[("G3", 32)]], "bySize": {}}

    box_sum, box_quality = {}, {}
    for s in SIZES:
        R = {g: runs[(g, s)] for g in GROUPS}
        for g in GROUPS:
            assert len(R[g]) == 30, (g, s, len(R[g]))
            assert [r["seedBase"] for r in R[g]] == [r["seedBase"] for r in R["G3"]], "seeds diferentes"
        out = {}

        # proporções
        out["feasible"] = compare_proportions({g: (sum(r["feasible"] == "1" for r in R[g]), 30) for g in GROUPS})
        out["connected"] = compare_proportions({g: (sum(r["connected"] == "1" for r in R[g]), 30) for g in GROUPS})

        # soma de violações do mapa entregue (factível = 0)
        sums = {g: [fnum(r["violationSum"]) for r in R[g]] for g in GROUPS}
        out["violationSum"] = compare_continuous(sums)
        box_sum.update({(g, s): sums[g] for g in GROUPS})
        # verificação pareada G2 × G3 (mesmas seeds)
        a, b = np.array(sums["G2"]), np.array(sums["G3"])
        if np.any(a != b):
            w = stats.wilcoxon(a, b)
            out["violationSumPairedG2G3"] = {"wilcoxonP": float(w.pvalue), "g3BetterSeeds": int((b < a).sum())}

        # violações individuais (brutas), descritivas
        out["rawViolations"] = {
            g: {k: float(np.median([fnum(r[k]) for r in R[g]])) for k in ["V_conn", "V_river", "V_mountain", "V_presence"]}
            for g in GROUPS}

        # qualidade (só factíveis)
        q = {g: [fnum(r["quality"]) for r in R[g] if r["feasible"] == "1"] for g in GROUPS}
        q = {g: v for g, v in q.items() if v}
        out["qualityFeasible"] = compare_continuous(q) if q else None
        if q:
            box_quality.update({(g, s): v for g, v in q.items()})
            comp = {}
            for g, _ in q.items():
                rows = [r for r in R[g] if r["feasible"] == "1"]
                comp[g] = {k: float(np.median([fnum(r[k]) for r in rows])) for k in ["Q_sinuosity", "Q_reach", "Q_variety"]}
                comp[g]["sinuosityPositive"] = sum(fnum(r["Q_sinuosity"]) > 0 for r in rows)
            out["qualityComponents"] = comp

        # entropia de tiles
        out["tileEntropyBits"] = compare_continuous({g: [fnum(r["tileEntropyBits"]) for r in R[g]] for g in GROUPS})

        # custo
        cost = {}
        for g in GROUPS:
            ff = [int(r["firstFeasibleAt"]) for r in R[g] if int(r["firstFeasibleAt"]) >= 0]
            wall = [fnum(r["wallSeconds"]) for r in R[g]]
            gens = [int(r["generations"]) for r in R[g]]
            cost[g] = {
                "firstFeasibleAt": {"n": len(ff), "median": float(np.median(ff)) if ff else None,
                                    "min": min(ff) if ff else None, "max": max(ff) if ff else None},
                "feasibleGenerated": {"median": float(np.median([int(r["feasibleCount"]) for r in R[g]]))},
                "wallSecondsMedian": float(np.median(wall)),
                "msPerGeneration": float(np.median([w * 1000 / n for w, n in zip(wall, gens)])),
                "generations": int(np.median(gens)),
                "backtracking": {k: int(sum(int(r[k]) for r in R[g])) for k in ["contradictions", "backtracks", "restarts"]},
            }
        out["cost"] = cost

        # variância estrutural e coerência (mapas entregues)
        struct = {}
        for g in GROUPS:
            paths = map_paths(dirs[(g, s)], g, s)
            assert len(paths) == 30, (g, s, len(paths))
            maps = []
            border = None
            for p in paths:
                d, t = load_map(p)
                if border is None:
                    border = next(e["id"] for e in d["tileTable"] if e["name"] == "border")
                maps.append(t)
            ham = hamming_mean(maps)
            jsv = js_mean(maps)
            iso = [isolated_fraction(t, border) for t in maps]
            struct[g] = {"hamming": float(np.mean(ham)), "jsPatterns2x2": float(np.mean(jsv)),
                         "isolatedCells": float(np.mean(iso))}
        out["structural"] = struct
        res["bySize"][str(s)] = out

        plot_curves(dirs, figdir, s)

    json.dump(res, open(os.path.join(args.out, "stats.json"), "w", encoding="utf-8"), indent=2, ensure_ascii=False)
    plot_box(box_sum, figdir, "box_soma_violacoes", "soma normalizada (mapa entregue)",
             "Soma de violações do mapa entregue (0 = factível)")
    if box_quality:
        plot_box(box_quality, figdir, "box_qualidade", "qualidade", "Qualidade dos mapas factíveis")

    json.dump(res, open(os.path.join(args.out, "stats.json"), "w", encoding="utf-8"), indent=2, ensure_ascii=False)
    print(json.dumps(res, indent=1, ensure_ascii=False)[:20000])


if __name__ == "__main__":
    main()
