import sys, collections
def parse(f, labelcols):
    out=[]
    for line in open(f,encoding='utf-8'):
        p=line.rstrip('\n').split('\t')
        if len(p)<labelcols+6: continue
        lab=p[:labelcols]; q=p[labelcols:]
        out.append(dict(lab=lab,full=int(q[0]),J=int(q[1]),wipe=int(q[2]),to=int(q[3]),boss=float(q[4]),bhp=float(q[5]),won=q[6]))
    return out
mode=sys.argv[1]
names={}
if mode=='ablate':
    rows=parse('r1123_ablate.tsv',3)
    base={}
    for r in rows:
        if r['lab'][2]=='-': base[(r['lab'][0],r['lab'][1])]=r
    agg=collections.defaultdict(lambda:[0,0,0.0,0,0])  # dfull, J, dboss sum, n boss, configs
    for r in rows:
        cid=r['lab'][2]
        if cid=='-': continue
        b=base[(r['lab'][0],r['lab'][1])]
        a=agg[cid]; a[0]+=b['full']-r['full']; a[1]+=r['J']; a[4]+=1
        if r['boss']>0 and b['boss']>0: a[2]+=r['boss']-b['boss']; a[3]+=1
    print("card\tconfigs\tcompletion drop %p\tboss +sec when removed")
    for cid,a in sorted(agg.items(), key=lambda kv:(-kv[1][0]/kv[1][1], -(kv[1][2]/max(1,kv[1][3])))):
        print(f"{cid}\t{a[4]}\t{100*a[0]/a[1]:.1f}\t{a[2]/max(1,a[3]):+.1f}")
    bl=[r for r in rows if r['lab'][2]=='-']
    print("baseline full-deck avg completion", 100*sum(r['full'] for r in bl)/sum(r['J'] for r in bl))
elif mode=='picks':
    rows=parse('r1123_picks.tsv',4)
    agg=collections.defaultdict(lambda:[0,0,0.0,0,0])
    for r in rows:
        k=(r['lab'][2],r['lab'][3]); a=agg[k]; a[0]+=r['full']; a[1]+=r['J']; a[4]+=1
        if r['boss']>0: a[2]+=r['boss']; a[3]+=1
    print("char\tpick\tconfigs\tcompletion%\tboss sec")
    for k,a in sorted(agg.items()):
        print(f"{k[0]}\t{k[1]}\t{a[4]}\t{100*a[0]/a[1]:.1f}\t{a[2]/max(1,a[3]):.1f}")
