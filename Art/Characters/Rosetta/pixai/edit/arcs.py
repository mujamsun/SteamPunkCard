from PIL import Image
import numpy as np
from collections import deque
src=r'C:/unityAfterSchoolProject/SteamPunkCard/Art/Characters/Rosetta/pixai/chatgpt/09_cutin_cast_1.webp'
a=np.array(Image.open(src).convert('RGBA')).astype(np.int32)
x0,y0,x1,y1=900,340,1185,500
sub=a[y0:y1,x0:x1]; h,w=sub.shape[:2]
r,g,b,al=[sub[...,i] for i in range(4)]
mx=np.maximum(np.maximum(r,g),b); mn=np.minimum(np.minimum(r,g),b)
sat=(mx-mn)/np.maximum(mx,1)
transp=al<40
light=(mn>140)&(sat<0.40)
passable=transp|light
seen=np.zeros((h,w),bool); q=deque()
for y in range(h):
    for x in (0,w-1):
        if transp[y,x] and not seen[y,x]: seen[y,x]=1; q.append((y,x))
for x in range(w):
    for y in (0,h-1):
        if transp[y,x] and not seen[y,x]: seen[y,x]=1; q.append((y,x))
while q:
    y,x=q.popleft()
    for dy,dx in ((1,0),(-1,0),(0,1),(0,-1)):
        ny,nx=y+dy,x+dx
        if 0<=ny<h and 0<=nx<w and not seen[ny,nx] and passable[ny,nx]:
            seen[ny,nx]=1; q.append((ny,nx))
arc=seen&~transp
np.save('arcmask.npy',arc)
print(arc.sum())
f=al[...,None]/255.
vis=(sub[...,:3]*f+np.array([40,60,90])*(1-f)).astype(np.uint8)
vis2=vis.copy(); vis2[arc]=(0,255,0)
Image.fromarray(np.concatenate([vis,vis2],1)).resize((w*2*2,h*2),Image.NEAREST).save('arc_vis.png')
