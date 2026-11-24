"""Renderiza um mapa no formato v1 (docs/MAP_FORMAT.md) como PNG 2D.

Uso: python analysis/render_map.py <mapa.json> [<mais mapas.json> ...] -o <saida.png>
Vários mapas são postos lado a lado.
"""
import argparse
import json

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402
from matplotlib.colors import ListedColormap  # noqa: E402
from matplotlib.patches import Patch  # noqa: E402

COLORS = {
    "grass": "#8cc66d",
    "forest": "#2f6b3a",
    "hill": "#a39b5a",
    "mountain": "#6e6259",
    "river": "#3b82c4",
    "lake": "#1f4f8a",
    "sand": "#f2e6b1",
    "path": "#d9822b",
    "bridge": "#5a3311",
    "border": "#222222",
}

LABELS_PT = {
    "grass": "grama", "forest": "floresta", "hill": "colina", "mountain": "montanha", "river": "rio",
    "lake": "lago", "sand": "areia", "path": "caminho", "bridge": "ponte", "border": "borda",
}


def load(path):
    with open(path, encoding="utf-8") as f:
        doc = json.load(f)
    if doc.get("schemaVersion") != 1:
        raise ValueError(f"{path}: schemaVersion {doc.get('schemaVersion')} não suportada")
    return doc


def draw(ax, doc, title=None):
    table = sorted(doc["tileTable"], key=lambda t: t["id"])
    cmap = ListedColormap([COLORS.get(t["name"], "#ff00ff") for t in table])
    if doc["tiles"] is None:
        ax.text(0.5, 0.5, "WFC falhou", ha="center", va="center")
    else:
        ax.imshow(doc["tiles"], cmap=cmap, vmin=-0.5, vmax=len(table) - 0.5, interpolation="nearest")
    if doc.get("path"):
        xs, ys = zip(*doc["path"])
        ax.plot(xs, ys, color="#ffffff", linewidth=1.2)
    styles = {"river": ("x", "#ff2d2d"), "mountain": ("s", "#ff00d4"), "conn": ("D", "#ffffff")}
    for kind, cells in doc.get("violationCells", {}).items():
        if not cells:
            continue
        marker, color = styles.get(kind, ("o", "#ff8800"))
        edge = None if marker == "x" else color
        xs, ys = zip(*cells)
        ax.scatter(xs, ys, marker=marker, s=14 if doc["width"] > 40 else 26, facecolors="none" if marker != "x" else color,
                   edgecolors=edge, linewidths=1.0, zorder=4)
    for key, marker, color in (("spawn", "o", "#ffdd00"), ("goal", "*", "#ff3b30")):
        p = doc[key]
        ax.scatter([p["x"]], [p["y"]], marker=marker, s=90, c=color, edgecolors="black", linewidths=0.8, zorder=3)
    meta = doc["metadata"]
    gen = meta["generator"]
    w, h = doc["width"] - 2 * doc["borderThickness"], doc["height"] - 2 * doc["borderThickness"]
    v = meta.get("violations", {})
    if v:
        sub = (f"V_conn {v.get('V_conn', 0):g} · V_river {v.get('V_river', 0):g} · V_mountain {v.get('V_mountain', 0):g}"
               + (" · factível" if meta.get("metrics", {}).get("feasible") else " · infactível"))
    else:
        sub = f"backtracks {gen['backtracks']} · {gen['elapsedMs']:.1f} ms"
    ax.set_title(title or f"{meta['group']} · {w}×{h} · seed {meta['seedBase']}\n{sub}", fontsize=9)
    ax.set_xticks([])
    ax.set_yticks([])
    return table


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("maps", nargs="+")
    ap.add_argument("-o", "--out", required=True)
    ap.add_argument("--titles", default=None, help="títulos dos painéis separados por | (\\n quebra linha)")
    args = ap.parse_args()
    titles = [t.replace("\\n", "\n") for t in args.titles.split("|")] if args.titles else None
    docs = [load(p) for p in args.maps]
    fig, axes = plt.subplots(1, len(docs), figsize=(4.2 * len(docs), 5.3), squeeze=False)
    table = None
    for i, (ax, doc) in enumerate(zip(axes[0], docs)):
        table = draw(ax, doc, titles[i] if titles else None)
    handles = [Patch(color=COLORS.get(t["name"], "#ff00ff"), label=LABELS_PT.get(t["name"], t["name"])) for t in table]
    handles += [plt.Line2D([], [], marker="o", ls="", markerfacecolor="#ffdd00", markeredgecolor="black", label="spawn"),
                plt.Line2D([], [], marker="*", ls="", markersize=11, markerfacecolor="#ff3b30", markeredgecolor="black",
                           label="objetivo"),
                plt.Line2D([], [], marker="x", ls="", color="#ff2d2d", label="ponta de rio inválida"),
                plt.Line2D([], [], marker="s", ls="", markerfacecolor="none", markeredgecolor="#ff00d4", label="montanha < 4 células"),
                plt.Line2D([], [], color="#555555", lw=1.5, label="caminho (branco)")]
    fig.legend(handles=handles, loc="lower center", ncol=8, fontsize=8, frameon=False, facecolor="#dddddd")
    fig.tight_layout(rect=(0, 0.1, 1, 0.97))
    fig.savefig(args.out, dpi=160)


if __name__ == "__main__":
    main()
