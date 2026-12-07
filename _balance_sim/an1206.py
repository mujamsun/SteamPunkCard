import sys, collections, itertools
# 여정 순위 분석 (2026-12-06): jrank_1206.tsv (504 구성 x J 여정, 지도 여정 + 장비, 자동 진행)
NAME = {"nayu": "나유시우스", "rose": "로제타", "mari": "마리엔", "cast": "카스틸", "cols": "콜스틴",
        "iso": "이소카", "beast": "비스티", "luci": "루시프", "spil": "스필디"}
path = sys.argv[1] if len(sys.argv) > 1 else "jrank_1206.tsv"
rows = []
with open(path, encoding="utf-8") as f:
    next(f)
    for line in f:
        c = line.rstrip("\n").split("\t")
        if len(c) < 11: continue
        mem = c[1].split("+")
        stats = {}
        for s in c[11].split(","):
            if ":" in s:
                k, v = s.split(":")
                stats[k] = [int(x) for x in v.split("/")]
        rows.append(dict(mem=mem, leader=c[2], j=int(c[3]), clear=int(c[4]), won=int(c[5]),
                         act=int(c[6]), depth=int(c[7]), boss=float(c[8]), tot=float(c[9]), mvp=c[10], stats=stats))
print(f"여정 {len(rows)}회")
allc = sorted({m for r in rows for m in r["mem"]})

def summarize(sel):
    n = len(sel)
    if n == 0: return (0, 0, 0)
    return (n, sum(r["clear"] for r in sel) / n, sum(r["won"] for r in sel) / n)

base = summarize(rows)
print(f"전체 완주율 {base[1]*100:.1f}%  평균 승리 전투 {base[2]:.2f}")

def table(title, pool_rows, chars):
    print(f"\n== {title} ==")
    out = []
    for ch in chars:
        inn = [r for r in pool_rows if ch in r["mem"]]
        out_ = [r for r in pool_rows if ch not in r["mem"]]
        led = [r for r in inn if r["leader"] == ch]
        notled = [r for r in inn if r["leader"] != ch]
        a, b, l, nl = summarize(inn), summarize(out_), summarize(led), summarize(notled)
        mvp = sum(1 for r in inn if r["mvp"] == ch) / max(1, len(inn))
        out.append((a[1] - b[1], ch, a, b, l, nl, mvp))
    out.sort(reverse=True)
    print(f"{'캐릭터':<8}{'있을때':>8}{'없을때':>8}{'차이':>8}{'리더':>8}{'비리더':>8}{'MVP율':>8}{'승리전투':>9}")
    for d, ch, a, b, l, nl, mvp in out:
        print(f"{NAME[ch]:<8}{a[1]*100:7.1f}%{b[1]*100:7.1f}%{d*100:+7.1f}p{l[1]*100:7.1f}%{nl[1]*100:7.1f}%{mvp*100:7.0f}%{a[2]:9.2f}")

table("나유시우스 포함 (9명)", rows, allc)
no_nayu = [r for r in rows if "nayu" not in r["mem"]]
table("나유시우스 제외 (8명)", no_nayu, [c for c in allc if c != "nayu"])

# 구성별 (멤버+리더) 순위
cfg = collections.defaultdict(list)
for r in rows: cfg[(tuple(r["mem"]), r["leader"])].append(r)
def cfgline(k, v):
    s = summarize(v)
    mem = " ".join(NAME[m] + ("★" if m == k[1] else "") for m in k[0])
    return f"{s[1]*100:5.0f}%  승리전투 {s[2]:5.2f}  보스합 {sum(x['boss'] for x in v)/len(v):5.0f}초  {mem}"
ranked = sorted(cfg.items(), key=lambda kv: (summarize(kv[1])[1], summarize(kv[1])[2]), reverse=True)
for title, keep in (("나유 포함 상위 구성", lambda k: True), ("나유 제외 상위 구성", lambda k: "nayu" not in k[0])):
    print(f"\n== {title} ==")
    for k, v in [kv for kv in ranked if keep(kv[0])][:12]: print(cfgline(k, v))
print("\n== 하위 구성 (나유 제외) ==")
for k, v in [kv for kv in ranked if "nayu" not in kv[0][0]][-10:]: print(cfgline(k, v))

# 기본덱
print("\n== 기본덱 ==")
for k, v in cfg.items():
    if set(k[0]) == {"cast", "cols", "mari", "rose"}: print(cfgline(k, v))

# 역할 기준 (메모: 엔진 캐릭터는 딜러+힐러 옆 4번째로 평가): 딜러(cast/luci/beast) 1명 + 힐러(mari/iso) 1명이 있는 파티에서
# 남은 두 자리 중 한 명으로 들어갔을 때의 완주율
print("\n== 역할 기준: 딜러(카스틸·루시프·비스티) + 힐러(마리엔·이소카)가 있는 파티의 나머지 자리 (나유 제외, 리더는 딜러) ==")
DEAL, HEAL = {"cast", "luci", "beast"}, {"mari", "iso"}
res = []
for ch in [c for c in allc if c != "nayu"]:
    sel = [r for r in no_nayu if ch in r["mem"] and r["leader"] in DEAL and r["leader"] != ch
           and any(m in HEAL and m != ch for m in r["mem"])]
    s = summarize(sel)
    res.append((s[1], s[2], ch, s[0]))
for c1, w, ch, n in sorted(res, reverse=True):
    print(f"{NAME[ch]:<8}{c1*100:6.1f}%  승리전투 {w:5.2f}  (여정 {n})")

# 죽은 곳
print("\n== 전멸 위치 (막, 층) 상위 ==")
cnt = collections.Counter((r["act"], r["depth"]) for r in rows if not r["clear"])
for (a, d), n in cnt.most_common(10): print(f"  {a}막 {d}층: {n}")
