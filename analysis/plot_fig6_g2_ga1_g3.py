import csv, sys, numpy as np
from collections import defaultdict
import matplotlib; matplotlib.use('Agg')
import matplotlib.pyplot as plt
plt.rcParams['font.family'] = 'Inter'
def band(path):
    by = defaultdict(dict)
    for r in csv.DictReader(open(path)):
        b = (int(r['generations']) + 2500) // 5000 * 5000
        by[b][r['seedBase']] = float(r['bestViolationSum'])
    seeds = sorted({s for v in by.values() for s in v}); last = {}; xs, q1, med, q3 = [], [], [], []
    for b in sorted(by):
        for s in seeds:
            if s in by[b]: last[s] = by[b][s]
        v = [last[s] for s in seeds if s in last]
        if len(v) < len(seeds): continue
        xs.append(b); med.append(np.median(v)); q1.append(np.percentile(v, 25)); q3.append(np.percentile(v, 75))
    return xs, q1, med, q3
U = '/mnt/user-data/uploads/TCC/results/'
series = [('G2 (WFC melhor-de-N): mediana', U + 'phase6-g2-32-v2/curve.csv', '#3b78c2', '-'),
          ('GA1 (GA de uma população): mediana', sys.argv[1], '#7e57c2', '--'),
          ('G3 (FI-2Pop-WFC): mediana', U + 'phase6-g3-32-v2/curve.csv', '#d9731f', '-')]
fig, ax = plt.subplots(figsize=(8, 4.4))
ax.plot([], [], ' ', label='faixa sombreada: 1º a 3º quartil')
for name, p, c, ls in series:
    xs, q1, med, q3 = band(p)
    ax.fill_between(xs, q1, q3, color=c, alpha=0.15, lw=0)
    ax.plot(xs, med, color=c, lw=2.2 if ls == '-' else 2.0, ls=ls, label=name, zorder=3 if ls == '--' else 2)
ax.set_xlabel('gerações de WFC'); ax.set_ylabel('melhor soma de violações normalizadas')
ax.set_title('32×32: melhor soma de violações por geração (30 sementes)')
ax.set_xlim(0, 300000); ax.set_ylim(0, 1.4); ax.grid(alpha=0.3)
ax.legend(fontsize=11)
fig.tight_layout(); fig.savefig(sys.argv[2], dpi=200)
