# 2026-11-26 스필디 드로우 제거 + 코스트 15 한계(나유시우스 한계 돌파) 전후 비교
# 전: r1125_start/full.tsv (콘솔)   후: rank_quick_start/full.tsv (Unity 안, 구성마다 10판)
import itertools, collections, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8')
pool = ['rose', 'mari', 'cast', 'cols', 'iso', 'beast', 'luci', 'spil']
KO = dict(rose='로제타', mari='마리엔', cast='카스틸', cols='콜스틴', iso='이소카', beast='비스티', luci='루시프', spil='스필디')

def load(f):
    d = {}
    for line in open(f, encoding='utf-8'):
        p = line.rstrip('\n').split('\t')
        if len(p) < 8: continue
        ids = tuple(sorted(p[1].split(','))); full = int(p[2]); J = int(p[3])
        boss = float(p[6]); hp = float(p[7])
        d[(p[0], ids)] = dict(rate=full / J, boss=boss if boss > 0 else 600.0, hp=hp if hp >= 0 else 0)
    return d

def table(sf, ff):
    S, F = load(sf), load(ff); out = []
    for ids in itertools.combinations(sorted(pool), 4):
        for L in ids:
            s, f = S[(L, ids)], F[(L, ids)]
            out.append(((s['rate'] + f['rate']) / 2, -(s['boss'] + f['boss']) / 2, (s['hp'] + f['hp']) / 2, L, ids))
    out.sort(reverse=True)
    return out

def fourth(cfg):
    best = {}
    for r, nb, hp, L, ids in cfg:
        k = ids; v = (r, nb, hp)
        if k not in best or v > best[k]: best[k] = v
    rk = collections.defaultdict(list)
    for trio in itertools.combinations(sorted(pool), 3):
        cand = sorted(((best[tuple(sorted(trio + (c,)))], c) for c in pool if c not in trio), reverse=True)
        for i, (_, c) in enumerate(cand): rk[c].append(i + 1)
    return {c: sum(v) / len(v) for c, v in rk.items()}

A = table('r1125_start.tsv', 'r1125_full.tsv')
B = table('rank_quick_start.tsv', 'rank_quick_full.tsv')
fa, fb = fourth(A), fourth(B)
print('4번째 자리 순위 (5명 중, 낮을수록 좋음)')
for c in sorted(pool, key=lambda c: fb[c]):
    print(f"  {KO[c]}\t전 {fa[c]:.2f}\t후 {fb[c]:.2f}")
def cnt(cfg, ch, n): return sum(1 for x in cfg[:n] if ch in x[4])
print('\nTOP 10 / TOP 20에 든 구성 수')
for c in pool: print(f"  {KO[c]}\t전 {cnt(A,c,10)}/{cnt(A,c,20)}\t후 {cnt(B,c,10)}/{cnt(B,c,20)}")
def avg(cfg, pred):
    xs = [x for x in cfg if pred(x)]
    return 100 * sum(x[0] for x in xs) / len(xs), sum(-x[1] for x in xs) / len(xs)
print('\n들어간 구성 평균 완주율 · 보스전')
for c in pool:
    a = avg(A, lambda x: c in x[4]); b = avg(B, lambda x: c in x[4])
    print(f"  {KO[c]}\t전 {a[0]:.0f}% {a[1]:.0f}s\t후 {b[0]:.0f}% {b[1]:.0f}s")
print('\n리더별 평균')
for c in pool:
    a = avg(A, lambda x: x[3] == c); b = avg(B, lambda x: x[3] == c)
    print(f"  {KO[c]}★\t전 {a[0]:.0f}% {a[1]:.0f}s\t후 {b[0]:.0f}% {b[1]:.0f}s")
print('\n후 TOP 15')
for i, (r, nb, hp, L, ids) in enumerate(B[:15]):
    print(f"  {i+1}\t{KO[L]}★\t{' · '.join(KO[x] for x in ids)}\t{100*r:.0f}%\t{-nb:.0f}s\thp{hp:.0f}")
print('\n후 기본덱 (카스틸★ 콜스틴 마리엔 로제타)')
for i, x in enumerate(B):
    if x[3] == 'cast' and x[4] == tuple(sorted(['cast', 'cols', 'mari', 'rose'])):
        print(f"  {i+1}위 {100*x[0]:.0f}% {-x[1]:.0f}s hp{x[2]:.0f}")
for i, x in enumerate(A):
    if x[3] == 'cast' and x[4] == tuple(sorted(['cast', 'cols', 'mari', 'rose'])):
        print(f"  (전 {i+1}위 {100*x[0]:.0f}% {-x[1]:.0f}s hp{x[2]:.0f})")
