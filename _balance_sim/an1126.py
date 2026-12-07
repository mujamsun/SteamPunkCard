# 2026-11-26 스필디 수치 비교: spiltune.tsv(변형별 스필디 구성) + r1125 스필디 없는 구성
import itertools, collections, sys, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8')
pool=['beast','cast','cols','iso','luci','mari','rose','spil']
def parse(p):
    full,J=int(p[0]),int(p[1]); boss=float(p[4]); hp=float(p[5])
    return dict(rate=full/J, boss=boss if boss>0 else 600.0, hp=hp if hp>=0 else 0)
base={}
for fn,kind in (('r1125_start.tsv','start'),('r1125_full.tsv','full')):
    for l in open(fn,encoding='utf-8'):
        p=l.rstrip('\n').split('\t'); key=(p[0],tuple(sorted(p[1].split(','))))
        if 'spil' in key[1]: continue
        base.setdefault(key,{})[kind]=parse(p[2:])
var=collections.OrderedDict()
for l in [l for f in sorted(__import__('glob').glob('spiltune_*.tsv'))+['spiltune.tsv'] for l in open(f,encoding='utf-8')]:
    p=l.rstrip('\n').split('\t'); v=p[0]; key=(p[1],tuple(sorted(p[2].split(','))))
    var.setdefault(v,{}).setdefault(key,{})[p[3]]=parse(p[4:])
def comb(d):
    s,f=d['start'],d['full']; return ((s['rate']+f['rate'])/2,(s['boss']+f['boss'])/2,(s['hp']+f['hp'])/2)
watch=[('cast',('cast','cols','rose','spil')),('cast',('cast','mari','rose','spil')),('spil',('beast','mari','rose','spil')),('rose',('beast','luci','rose','spil'))]
print('변형\t4번째순위\tTOP10스필\tTOP20스필\t스필구성 완주\t스필구성 보스\t'+'\t'.join(f"{L}*{'·'.join(i)}" for L,i in watch))
for v,cfgs in var.items():
    allc={**{k:comb(d) for k,d in base.items()}, **{k:comb(d) for k,d in cfgs.items()}}
    order=sorted(allc.items(), key=lambda kv:(-kv[1][0], kv[1][1], -kv[1][2]))
    top10=sum('spil' in k[1] for k,_ in order[:10]); top20=sum('spil' in k[1] for k,_ in order[:20])
    best={}
    for (L,ids),val in order:
        if ids not in best: best[ids]=val
    ranks=[]
    for trio in itertools.combinations(pool,3):
        if 'spil' in trio: continue
        res=sorted(((best[tuple(sorted(trio+(c,)))],c) for c in pool if c not in trio), key=lambda x:(-x[0][0],x[0][1]))
        ranks.append([c for _,c in res].index('spil')+1)
    sp=[val for k,val in allc.items() if 'spil' in k[1]]
    w='\t'.join(f"{100*allc[(L,i)][0]:.0f}%/{allc[(L,i)][1]:.0f}s/hp{allc[(L,i)][2]:.0f}" for L,i in watch)
    print(f"{v}\t{sum(ranks)/len(ranks):.2f}/5\t{top10}\t{top20}\t{100*sum(x[0] for x in sp)/len(sp):.1f}%\t{sum(x[1] for x in sp)/len(sp):.0f}s\t{w}")
