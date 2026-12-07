import collections,re
pool=['rose','mari','cast','cols','iso','beast','luci']
for f in ['r1123_start.tsv','r1123_full.tsv']:
    dmg=collections.defaultdict(list); sup=collections.defaultdict(list); lead=collections.defaultdict(list)
    for line in open(f,encoding='utf-8'):
        p=line.rstrip('\n').split('\t')
        if len(p)<11: continue
        L=p[0]; full=int(p[2])/int(p[3]); boss=float(p[6])
        D=dict((k,int(float(v))) for k,v in (x.split(':') for x in p[9].split()))
        H=dict((k,int(float(v))) for k,v in (x.split(':') for x in p[10].split()))
        tot=sum(D.values()) or 1
        for c in D: dmg[c].append(D[c]/tot)
        for c in H: sup[c].append(H[c])
        lead[L].append((full,boss))
    print('==',f)
    for c in pool:
        l=lead[c]
        print(f"{c}\t피해 몫 {100*sum(dmg[c])/len(dmg[c]):.0f}%\t회복+보호막/여정 {sum(sup[c])/len(sup[c]):.0f}\t리더일 때 완주 {100*sum(x[0] for x in l)/len(l):.0f}% 보스 {sum(x[1] for x in l if x[1]>0)/max(1,sum(1 for x in l if x[1]>0)):.0f}s")
