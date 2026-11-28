import sys, numpy as np
from PIL import Image
import matplotlib; matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib.patches import Patch
from matplotlib import font_manager
plt.rcParams['font.family'] = 'Inter'
COLORS = {"grama": "#8cc66d", "floresta": "#2f6b3a", "colina": "#a39b5a", "montanha": "#6e6259", "rio": "#3b82c4",
          "lago": "#1f4f8a", "areia": "#f2e6b1", "caminho": "#d9822b", "ponte": "#5a3311", "borda": "#222222"}
DPI = 160
PRINT_W_IN = 6.3  # largura útil da página (16 cm)
TARGET_PT = 7.5   # tamanho da legenda impressa

def handles(ms):
    h = [Patch(color=c, label=l) for l, c in COLORS.items()]
    h += [plt.Line2D([], [], marker="o", ls="", markersize=ms, markerfacecolor="#ffdd00", markeredgecolor="black", label="spawn"),
          plt.Line2D([], [], marker="*", ls="", markersize=ms * 1.6, markerfacecolor="#ff3b30", markeredgecolor="black", label="objetivo"),
          plt.Line2D([], [], marker="x", ls="", markersize=ms, markeredgewidth=ms / 4, color="#ff2d2d", label="ponta de rio inválida"),
          plt.Line2D([], [], marker="s", ls="", markersize=ms, markeredgewidth=ms / 4, markerfacecolor="none", markeredgecolor="#ff00d4", label="montanha < 4 células"),
          plt.Line2D([], [], color="#555555", lw=ms / 2.5, label="caminho (branco)")]
    return h

def rowmajor(items, ncol):
    nrow = -(-len(items) // ncol)
    rows = [items[r * ncol:(r + 1) * ncol] for r in range(nrow)]
    return [rows[r][c] for c in range(ncol) for r in range(nrow) if c < len(rows[r])]

def legend_band(width_px, fs, ncol):
    fig = plt.figure(figsize=(width_px / DPI, 3), dpi=DPI)
    ms = fs * 0.75
    leg = fig.legend(handles=rowmajor(handles(ms), ncol), loc="center", ncol=ncol, fontsize=fs, frameon=False,
                     handlelength=1.6, handleheight=1.0, columnspacing=1.4, labelspacing=0.5, handletextpad=0.6)
    fig.canvas.draw()
    bb = leg.get_window_extent()
    fig.savefig('/tmp/_band.png', dpi=DPI, facecolor='white')
    plt.close(fig)
    im = Image.open('/tmp/_band.png').convert('RGB')
    H = im.size[1]
    pad = int(fs * DPI / 72 * 0.6)
    top = int(H - bb.y1) - pad; bot = int(H - bb.y0) + pad
    return im.crop((0, max(0, top), im.size[0], min(H, bot))), bb.width

def process(src, dst):
    im = Image.open(src).convert('RGB'); a = np.asarray(im).astype(int)
    dark = (a.sum(2) < 150).sum(1)
    map_bottom = max(i for i in range(a.shape[0]) if dark[i] > a.shape[1] * 0.3)
    top = im.crop((0, 0, im.size[0], map_bottom + 30))
    scale = PRINT_W_IN / (im.size[0] / DPI)
    fs = TARGET_PT / scale
    for ncol in (5, 4):
        band, w = legend_band(im.size[0], fs, ncol)
        if w < im.size[0] * 0.98: break
    out = Image.new('RGB', (im.size[0], top.size[1] + band.size[1]), 'white')
    out.paste(top, (0, 0)); out.paste(band, (0, top.size[1]))
    out.save(dst, optimize=True)
    # conferência: mapas idênticos pixel a pixel
    assert np.array_equal(np.asarray(out)[:map_bottom + 1], np.asarray(im)[:map_bottom + 1])
    print(dst, im.size, '->', out.size, f'fonte {fs:.1f} pt (≈{TARGET_PT} pt impresso), {ncol} colunas')

if __name__ == '__main__':
    process(sys.argv[1], sys.argv[2])
