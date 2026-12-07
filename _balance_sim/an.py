import csv,collections,sys
sys.stdout.reconfigure(encoding='utf-8')
rows=list(csv.reader(open('parties.tsv',encoding='utf-8'),delimiter='\t'))[1:]
D=[]
for r in rows:
    L,ids=r[0].split('|'); L=L[:-1]; ids=ids.split(',')
    f,n=map(int,r[1].split('/'))
    dmg={k:int(v) for k,v in (x.split(':') for x in r[5].split())} if r[5] else {}
    hs={k:int(v) for k,v in (x.split(':') for x in r[6].split())} if r[6] else {}
    D.append(dict(L=L,ids=ids,full=f/n,boss=float(r[2]),hp=float(r[3]),dmg=dmg,hs=hs))
chars=['nayu','rose','mari','cast','cols','iso','beast']
print('== 캐릭터별: 들어간 파티 평균 완주율 / 빠진 파티 / 리더일 때 / 리더 최고 / 피해 비중')
out=[]
for c in chars:
    inn=[d['full'] for d in D if c in d['ids']]; outp=[d['full'] for d in D if c not in d['ids']]
    led=[d for d in D if d['L']==c]
    best=max(led,key=lambda d:(d['full'],-d['boss']))
    share=[d['dmg'].get(c,0)/max(1,sum(d['dmg'].values())) for d in D if c in d['ids']]
    out.append((sum(inn)/len(inn)-sum(outp)/len(outp),c,sum(inn)/len(inn),sum(outp)/len(outp),sum(x['full'] for x in led)/len(led),best,sum(share)/len(share)))
for o in sorted(out,reverse=True):
    d,c,i,op,l,b,s=o
    print(f"{c:6} 차이 {d*100:+5.1f}%p  포함 {i*100:4.1f}%  미포함 {op*100:4.1f}%  리더 {l*100:4.1f}%  피해비중 {s*100:4.1f}%  리더최고 {b['full']*100:.0f}% {b['boss']:.0f}초 {','.join(b['ids'])}")
print('\n== 상위 15 파티')
for d in sorted(D,key=lambda d:(-d['full'],d['boss']))[:15]: print(f"{d['full']*100:5.1f}% 보스 {d['boss']:4.0f}초 체력 {d['hp']:3.0f}%  {d['L']}* {','.join(x for x in d['ids'] if x!=d['L'])}")
print('\n== 하위 10 파티')
for d in sorted(D,key=lambda d:(d['full'],-d['boss']))[:10]: print(f"{d['full']*100:5.1f}%  {d['L']}* {','.join(x for x in d['ids'] if x!=d['L'])}")
# 같은 4명에서 리더만 바꿨을 때 리더 순위 평균
rank=collections.defaultdict(list)
groups=collections.defaultdict(list)
for d in D: groups[tuple(d['ids'])].append(d)
for g in groups.values():
    s=sorted(g,key=lambda d:(-d['full'],d['boss']))
    for i,d in enumerate(s): rank[d['L']].append(i+1)
print('\n== 같은 4명에서 리더만 바꿨을 때 평균 순위 (1=최고, 4=최악)')
for c in sorted(chars,key=lambda c:sum(rank[c])/len(rank[c])): print(f"{c:6} {sum(rank[c])/len(rank[c]):.2f}")
for d,r in zip(D,rows): d['wipe']=int(r[7]); d['to']=int(r[8])
print('\n== 캐릭터별 (그 캐릭터가 들어간 4인 조합 20개, 조합마다 가장 좋은 리더 기준) / 실패 원인')
res=[]
for c in chars:
    vals=[];w=t=0
    for g,ds in groups.items():
        if c not in g: continue
        b=max(ds,key=lambda d:(d['full'],-d['boss'])); vals.append(b['full'])
        w+=sum(d['wipe'] for d in ds); t+=sum(d['to'] for d in ds)
    res.append((sum(vals)/len(vals),c,w,t))
for v,c,w,t in sorted(res,reverse=True): print(f"{c:6} {v*100:5.1f}%   실패 중 전멸 {w}  시간초과 {t}")
for k in [('nayu',['nayu','rose','mari','beast']),('cols',['cols','rose','mari','cast']),('cast',['cast','rose','mari','beast'])]:
    pass
print('\n== 문서에 나온 조합')
for L,ids in [('nayu',{'nayu','rose','mari','beast'}),('beast',{'beast','nayu','mari','cast'}),('nayu',{'nayu','cols','rose','cast'}),('nayu',{'nayu','rose','mari','cast'}),('iso',{'iso','nayu','mari','cast'}),('cast',{'cast','rose','mari','beast'})]:
    d=[d for d in D if d['L']==L and set(d['ids'])==ids][0]; print(f"{L}* {sorted(ids-{L})}: {d['full']*100:.1f}% 보스 {d['boss']:.0f}초 전멸 {d['wipe']} 시간초과 {d['to']}")
