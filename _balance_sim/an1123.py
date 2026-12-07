import sys, collections
f=sys.argv[1]
rows=[]
for line in open(f,encoding='utf-8'):
    p=line.rstrip('\n').split('\t')
    if len(p)<8: continue
    L,ids,full,J,wipe,to,boss,bhp=p[0],p[1],int(p[2]),int(p[3]),int(p[4]),int(p[5]),float(p[6]),float(p[7])
    rows.append(dict(L=L,ids=ids.split(','),full=full,J=J,wipe=wipe,to=to,boss=boss,bhp=bhp,won=p[8],dmg=p[9] if len(p)>9 else '',sup=p[10] if len(p)>10 else ''))
key=lambda r:(-r['full'], r['boss'] if r['boss']>0 else 999)
rows.sort(key=key)
print("== TOP 15 ==")
for r in rows[:15]: print(f"{r['L']}* {','.join(r['ids'])}\t{r['full']}/{r['J']}\tboss {r['boss']}s hp{r['bhp']}%\twon {r['won']}\twipe {r['wipe']} to {r['to']}\t{r['dmg']}\t{r['sup']}")
print("== BOTTOM 15 ==")
for r in rows[-15:]: print(f"{r['L']}* {','.join(r['ids'])}\t{r['full']}/{r['J']}\tboss {r['boss']}s hp{r['bhp']}%\twon {r['won']}\twipe {r['wipe']} to {r['to']}\t{r['dmg']}\t{r['sup']}")
# per character: avg completion when in party, as leader
pool=['rose','mari','cast','cols','iso','beast','luci']
print("== per char (member avg full%, boss s | as leader best/avg) ==")
for c in pool:
    m=[r for r in rows if c in r['ids']]; l=[r for r in rows if r['L']==c]
    bs=[r['boss'] for r in m if r['boss']>0]
    print(c, f"member {100*sum(r['full'] for r in m)/sum(r['J'] for r in m):.0f}%  boss {sum(bs)/max(1,len(bs)):.0f}s | leader {100*sum(r['full'] for r in l)/sum(r['J'] for r in l):.0f}%")
# role-based: parties with attacker(cast/cols/beast/luci) + healer(mari/iso)
