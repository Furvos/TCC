import sys, csv, glob, json, numpy as np
sys.path.insert(0, '/mnt/user-data/uploads/TCC/analysis')
import stats_fase6 as S
from scipy import stats
G3 = '/mnt/user-data/uploads/TCC/results/phase6-g3-32-v2'
GA = sys.argv[1] if len(sys.argv) > 1 else None
def runs(d):
    return {int(r['seedBase']): r for r in csv.DictReader(open(d + '/runs.csv'))}
def maps(d):
    out = {}
    for p in sorted(glob.glob(d + '/maps/*.json')):
        seed = int(p.split('seed')[-1].split('.')[0]); out[seed] = S.load_map(p)[1]
    return out
def border_id(d):
    j = json.load(open(sorted(glob.glob(d + '/maps/*.json'))[0]))
    return [t['id'] for t in j['tileTable'] if t['name'] == 'border'][0]
def summary(d):
    R = runs(d); M = maps(d); b = border_id(d)
    seeds = sorted(R)
    feas = [s for s in seeds if R[s]['feasible'] == '1']
    q = {s: float(R[s]['quality']) for s in feas}
    tl = [M[s] for s in seeds]
    return dict(R=R, seeds=seeds, feas=feas, q=q,
                vs=np.array([float(R[s]['violationSum']) for s in seeds]),
                ff=[int(R[s]['firstFeasibleAt']) for s in seeds if int(R[s]['firstFeasibleAt']) > 0],
                sin=[float(R[s]['Q_sinuosity']) for s in feas],
                ham=np.mean(S.hamming_mean(tl)), js=np.mean(S.js_mean(tl)),
                iso=np.mean([S.isolated_fraction(t, b) for t in tl]),
                ent=np.median([float(R[s]['tileEntropyBits']) for s in seeds]),
                contr=sum(int(R[s]['contradictions']) for s in seeds), bt=sum(int(R[s]['backtracks']) for s in seeds), rs=sum(int(R[s]['restarts']) for s in seeds))
A = summary(G3)
def show(n, X):
    q1, q3 = np.percentile(X['vs'], [25, 75])
    print(f"{n}: factíveis {len(X['feas'])}/30; soma mediana {np.median(X['vs']):.3f} [{q1:.3f}–{q3:.3f}]; qualidade mediana {np.median(list(X['q'].values())):.3f}; "
          f"sinuosidade {np.median(X['sin']):.3f}; 1º factível mediana {np.median(X['ff']):.0f} (n={len(X['ff'])}); Hamming {X['ham']:.3f}; JS {X['js']:.3f}; isoladas {100*X['iso']:.1f}%; entropia {X['ent']:.2f}; contr {X['contr']} bt {X['bt']} rs {X['rs']}")
show('G3', A)
if GA:
    B = summary(GA); show('GA1s', B)
    # equivalência até o primeiro factível
    same_ff = sum(1 for s in A['seeds'] if A['R'][s]['firstFeasibleAt'] == B['R'][s]['firstFeasibleAt'])
    nof = [s for s in A['seeds'] if int(A['R'][s]['firstFeasibleAt']) < 0]
    same_nof = sum(1 for s in nof if A['R'][s]['violationSum'] == B['R'][s]['violationSum'] and A['R'][s]['resultIndex'] == B['R'][s]['resultIndex'])
    print(f"mesma geração do 1º factível: {same_ff}/30; sem factível em G3: {len(nof)}, idênticos no fim: {same_nof}")
    t = [[len(A['feas']), 30 - len(A['feas'])], [len(B['feas']), 30 - len(B['feas'])]]
    print('Fisher', stats.fisher_exact(t)[1])
    print('MW soma', stats.mannwhitneyu(A['vs'], B['vs'], alternative='two-sided').pvalue)
    d = A['vs'] - B['vs']
    print('Wilcoxon soma', stats.wilcoxon(A['vs'], B['vs']).pvalue if np.any(d != 0) else 'idênticas')
    qa, qb = list(A['q'].values()), list(B['q'].values())
    print('MW qualidade', stats.mannwhitneyu(qa, qb, alternative='two-sided').pvalue, 'Cliff', S.cliffs_delta(qa, qb))
    both = [s for s in A['feas'] if s in B['q']]
    wa = [A['q'][s] for s in both]; wb = [B['q'][s] for s in both]
    print('pareado: n', len(both), 'G3 melhor', sum(x > y for x, y in zip(wa, wb)), 'GA1 melhor', sum(x < y for x, y in zip(wa, wb)), 'empates', sum(x == y for x, y in zip(wa, wb)),
          'Wilcoxon', stats.wilcoxon(wa, wb).pvalue if any(x != y for x, y in zip(wa, wb)) else '-')
    print('Hamming pares MW', stats.mannwhitneyu(S.hamming_mean([maps(G3)[s] for s in A['seeds']]), S.hamming_mean([maps(GA)[s] for s in B['seeds']])).pvalue)
