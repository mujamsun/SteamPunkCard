# 2026-11-25 나유시우스 제외 순위 (스필디 포함 8명). 입력: r1125_start/full/picks.tsv
import itertools, collections, sys
pool=['rose','mari','cast','cols','iso','beast','luci','spil']
def load(f):
    d={}
    for line in open(f,encoding='utf-8'):
        p=line.rstrip('\n').split('\t')
        if len(p)<8: continue
        L=p[0]; ids=tuple(sorted(p[1].split(','))); full=int(p[2]); J=int(p[3])
        boss=float(p[6]); hp=float(p[7])
        d[(L,ids)]=dict(rate=full/J, boss=boss if boss>0 else 600.0, hp=hp if hp>=0 else 0, wipe=int(p[4]), to=int(p[5]))
    return d
S=load('r1125_start.tsv'); F=load('r1125_full.tsv')
def score(L,ids):
    s=S[(L,ids)]; f=F[(L,ids)]
    rate=(s['rate']+f['rate'])/2; boss=(s['boss']+f['boss'])/2; hp=(s['hp']+f['hp'])/2
    return rate,boss,hp,s,f
# 시작 카드 최선 (picks: L ids ch card ...)
P=collections.defaultdict(dict)
for line in open('r1125_picks.tsv',encoding='utf-8'):
    p=line.rstrip('\n').split('\t')
    L=p[0]; ids=tuple(sorted(p[1].split(','))); ch=p[2]; card=p[3]; full=int(p[4]); J=int(p[5]); boss=float(p[8])
    P[(L,ids)].setdefault(ch,[]).append((full/J, -(boss if boss>0 else 600), card))
def bestpicks(L,ids):
    out={}
    for ch,opts in P[(L,ids)].items():
        opts.sort(reverse=True); out[ch]=opts
    return out
cfg=[]
for ids in itertools.combinations(sorted(pool),4):
    for L in ids:
        rate,boss,hp,s,f=score(L,ids)
        cfg.append((rate,-boss,hp,L,ids,s,f))
cfg.sort(key=lambda x:(x[0],x[1],x[2]),reverse=True)
mode=sys.argv[1] if len(sys.argv)>1 else 'show'
if mode=='show':
    for i,(rate,nb,hp,L,ids,s,f) in enumerate(cfg):
        print(f"{i+1}\t{L}*\t{','.join(ids)}\t{100*rate:.0f}%\t{-nb:.1f}s\thp{hp:.0f}\tS {100*s['rate']:.0f}%/{s['boss']:.0f}s\tF {100*f['rate']:.0f}%/{f['boss']:.0f}s\twipe{s['wipe']}+{f['wipe']} to{s['to']}+{f['to']}")
elif mode=='combo':
    # 상위 · 하위 구성에 시작 카드 최선 조합을 만들어 파일로 (combo 모드 입력)
    n=int(sys.argv[2]); picked=cfg[:n]+[c for c in cfg if c[0]>0][-n:]
    for (rate,nb,hp,L,ids,s,f) in picked:
        bp=bestpicks(L,ids)
        best=','.join(f"{ch}={opts[0][2]}" for ch,opts in bp.items() if len(opts)>1)
        worst=','.join(f"{ch}={opts[-1][2]}" for ch,opts in bp.items() if len(opts)>1)
        print(f"{L}\t{','.join(ids)}\t"); print(f"{L}\t{','.join(ids)}\t{best}"); print(f"{L}\t{','.join(ids)}\t{worst}")
elif mode=='member':
    # 같은 3명에 4번째로 넣었을 때 (리더는 그 파티의 최선)
    best={}
    for (rate,nb,hp,L,ids,s,f) in cfg:
        if ids not in best: best[ids]=(rate,-nb,hp,L)
    rank=collections.defaultdict(list)
    for trio in itertools.combinations(sorted(pool),3):
        res=sorted(((best[tuple(sorted(trio+(c,)))],c) for c in pool if c not in trio), key=lambda x:(x[0][0],-x[0][1]), reverse=True)
        for i,(v,c) in enumerate(res): rank[c].append(i+1)
    for c in sorted(pool,key=lambda c:sum(rank[c])/len(rank[c])):
        print(f"{c}\t4번째 평균 순위 {sum(rank[c])/len(rank[c]):.2f}/5\t1위 {rank[c].count(1)} · 꼴찌 {rank[c].count(5)}")
    # 리더별: 그 캐릭터가 리더일 때 평균
    print('-- 리더로서')
    lead=collections.defaultdict(list)
    for (rate,nb,hp,L,ids,s,f) in cfg: lead[L].append((rate,-nb))
    for c in sorted(pool,key=lambda c:-sum(r for r,b in lead[c])/len(lead[c])):
        v=lead[c]; print(f"{c}\t리더 평균 완주 {100*sum(r for r,b in v)/len(v):.0f}%\t평균 보스 {sum(b for r,b in v)/len(v):.0f}s")
