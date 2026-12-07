import itertools, collections
pool=['rose','mari','cast','cols','iso','beast','luci']
def load(f):
    d={}
    for line in open(f,encoding='utf-8'):
        p=line.rstrip('\n').split('\t')
        if len(p)<8: continue
        L=p[0]; ids=tuple(sorted(p[1].split(','))); full=int(p[2]); J=int(p[3]); boss=float(p[6])
        d[(L,ids)]=(full/J, boss if boss>0 else 300.0)
    return d
S=load('r1123_start.tsv'); F=load('r1123_full.tsv')
def party(ids):
    ids=tuple(sorted(ids))
    # 플레이어가 리더를 고른다고 보고 리더 4명 중 가장 좋은 것 (시작 덱 + 전체 덱 평균)
    best=None
    for L in ids:
        s=S[(L,ids)]; f=F[(L,ids)]
        comp=(s[0]+f[0])/2; boss=(s[1]+f[1])/2
        key=(comp, -boss)
        if best is None or key>best[0]: best=(key,L,comp,boss,s,f)
    avgc=sum((S[(L,ids)][0]+F[(L,ids)][0])/2 for L in ids)/4
    return best, avgc
# 파티 순위 (리더 최선)
plist=[]
for ids in itertools.combinations(pool,4):
    (key,L,comp,boss,s,f),avgc=party(ids)
    plist.append((comp,-boss,ids,L,boss,s,f,avgc))
plist.sort(reverse=True)
print("== 파티 순위 (리더는 최선, 시작덱/전체덱 평균) ==")
for i,(comp,nb,ids,L,boss,s,f,avgc) in enumerate(plist):
    print(f"{i+1}\t{L}*\t{','.join(x for x in ids)}\t완주 {100*comp:.0f}% (시작 {100*s[0]:.0f} / 전체 {100*f[0]:.0f})\t보스 {boss:.0f}s (시작 {s[1]:.0f} / 전체 {f[1]:.0f})\t리더 4명 평균 완주 {100*avgc:.0f}%")
# 4번째 멤버 가치: 트리오마다 남은 4명을 넣어 순위
rank=collections.defaultdict(list); dcomp=collections.defaultdict(list); dboss=collections.defaultdict(list)
for trio in itertools.combinations(pool,3):
    rest=[c for c in pool if c not in trio]
    res=[]
    for c in rest:
        (key,L,comp,boss,s,f),_=party(trio+(c,))
        res.append((comp,-boss,c,boss))
    res.sort(reverse=True)
    mc=sum(r[0] for r in res)/len(res); mb=sum(r[3] for r in res)/len(res)
    for i,r in enumerate(res):
        rank[r[2]].append(i+1); dcomp[r[2]].append(r[0]-mc); dboss[r[2]].append(r[3]-mb)
print("== 4번째 멤버 가치 (같은 3명에 넣었을 때, 15개 트리오) ==")
for c in sorted(pool,key=lambda c:sum(rank[c])/len(rank[c])):
    print(f"{c}\t평균 순위 {sum(rank[c])/len(rank[c]):.2f}/4\t1위 {rank[c].count(1)}번 4위 {rank[c].count(4)}번\t완주 차이 {100*sum(dcomp[c])/len(dcomp[c]):+.1f}%p\t보스 차이 {sum(dboss[c])/len(dboss[c]):+.0f}s")
# 역할별: 공격(cast/cols/beast/luci) + 회복(mari/iso)이 있는 트리오에 넣었을 때
print("== 공격수 + 회복 담당이 이미 있을 때의 4번째 ==")
att={'cast','cols','beast','luci'}; heal={'mari','iso'}
rank2=collections.defaultdict(list); b2=collections.defaultdict(list)
for trio in itertools.combinations(pool,3):
    if not (set(trio)&att and set(trio)&heal): continue
    rest=[c for c in pool if c not in trio]
    res=[]
    for c in rest:
        (key,L,comp,boss,s,f),_=party(trio+(c,)); res.append((comp,-boss,c,boss))
    res.sort(reverse=True)
    for i,r in enumerate(res): rank2[r[2]].append(i+1); b2[r[2]].append(r[3])
for c in sorted(pool,key=lambda c:sum(rank2[c])/max(1,len(rank2[c]))):
    if rank2[c]: print(f"{c}\t평균 순위 {sum(rank2[c])/len(rank2[c]):.2f}/4 ({len(rank2[c])}개 트리오)\t평균 보스 {sum(b2[c])/len(b2[c]):.0f}s")
