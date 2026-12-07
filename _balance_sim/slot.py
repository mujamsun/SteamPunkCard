import sys
sys.stdout.reconfigure(encoding='utf-8')
exec(open('an.py',encoding='utf-8').read().split("chars=")[0])
chars=['nayu','rose','mari','cast','cols','iso','beast']
from itertools import combinations
atk={'cast','cols','beast'}; heal={'mari','iso'}
res={c:[] for c in chars}
groups={}
for d in D: groups.setdefault(frozenset(d['ids']),[]).append(d)
for trio in combinations(chars,3):
    t=set(trio)
    if not (t&atk and t&heal): continue
    for x in chars:
        if x in t: continue
        ds=groups[frozenset(t|{x})]
        b=max(ds,key=lambda d:(d['full'],-d['boss']))
        res[x].append((b['full'],b['boss'],b['L']))
print("공격수 1명 + 힐러 1명이 이미 있는 3인에 4번째로 넣었을 때 (가장 좋은 리더 기준)")
for x,v in sorted(res.items(),key=lambda kv:(-sum(a for a,_,_ in kv[1])/len(kv[1]),sum(b for _,b,_ in kv[1])/len(kv[1]))):
    print(f"{x:6} 경우 {len(v):2}  완주 {100*sum(a for a,_,_ in v)/len(v):5.1f}%  보스 평균 {sum(b for _,b,_ in v)/len(v):4.0f}초  나유가 최고 리더인 경우 {sum(1 for *_,L in v if L=='nayu')}")
