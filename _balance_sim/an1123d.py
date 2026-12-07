import collections
rows=[]
for line in open('r1123_ablate150.tsv',encoding='utf-8'):
    p=line.rstrip('\n').split('\t')
    if len(p)<9: continue
    rows.append(dict(L=p[0],ids=p[1],cid=p[2],full=int(p[3]),J=int(p[4]),boss=float(p[8])))
base={(r['L'],r['ids']):r for r in rows if r['cid']=='-'}
def agg(filt):
    a=collections.defaultdict(lambda:[0,0,0.0,0,0])
    for r in rows:
        if r['cid']=='-': continue
        b=base[(r['L'],r['ids'])]
        if not filt(b): continue
        x=a[r['cid']]; x[0]+=b['full']-r['full']; x[1]+=r['J']; x[4]+=1
        if r['boss']>0 and b['boss']>0: x[2]+=r['boss']-b['boss']; x[3]+=1
    return a
A=agg(lambda b:True); H=agg(lambda b:b['full']<0.97*b['J'])
print("card\t전체: 완주 하락%p\t보스 +초\t어려운 파티: 개수\t완주 하락%p")
for cid in sorted(A,key=lambda c:-(A[c][0]/A[c][1])):
    a=A[cid]; h=H.get(cid)
    hs=f"{h[4]}\t{100*h[0]/h[1]:.1f}" if h and h[1] else "0\t-"
    print(f"{cid}\t{100*a[0]/a[1]:.1f}\t{a[2]/max(1,a[3]):+.1f}\t{hs}")
bl=[r for r in rows if r['cid']=='-']
print("baseline", 100*sum(r['full'] for r in bl)/sum(r['J'] for r in bl), "hard configs", sum(1 for r in bl if r['full']<0.97*r['J']))
