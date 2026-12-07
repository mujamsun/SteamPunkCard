from PIL import Image, ImageFilter
import numpy as np
from collections import deque
src=r'C:/unityAfterSchoolProject/SteamPunkCard/Art/Characters/Rosetta/pixai/chatgpt/09_cutin_cast_1.webp'
img=np.array(Image.open(src).convert('RGBA'))
x0,y0,x1,y1=900,340,1185,500
arc=np.load('arcmask.npy'); h,w=arc.shape
lab=np.zeros((h,w),int); n=0; sizes={}
for sy in range(h):
    for sx in range(w):
        if arc[sy,sx] and not lab[sy,sx]:
            n+=1; lab[sy,sx]=n; q=deque([(sy,sx)]); c=0
            while q:
                y,x=q.popleft(); c+=1
                for dy in (-1,0,1):
                    for dx in (-1,0,1):
                        ny,nx=y+dy,x+dx
                        if 0<=ny<h and 0<=nx<w and arc[ny,nx] and not lab[ny,nx]:
                            lab[ny,nx]=n; q.append((ny,nx))
            sizes[n]=c
big=[k for k,v in sizes.items() if v>=300]
print(sorted(sizes.values())[-6:], big)
m=np.isin(lab,big)
# grow 1px into very light semi-transparent fringe
M=Image.fromarray((m*255).astype(np.uint8)).filter(ImageFilter.MaxFilter(3))
m2=np.array(M)>0
sub=img[y0:y1,x0:x1].astype(int)
mn=sub[...,:3].min(-1)
fringe=m2&~m&(mn>170)
final=m|fringe
out=img.copy()
out[y0:y1,x0:x1][final,3]=0
np.save('final_arc.npy',final)
Image.fromarray(out).save('step1_noarc.png')
al=out[...,3:4]/255.
comp=(out[...,:3]*al+np.array([40,60,90])*(1-al)).astype(np.uint8)
Image.fromarray(comp).crop((880,330,1200,520)).resize((960,570),Image.LANCZOS).save('noarc_dark.png')
comp=(out[...,:3]*al+255*(1-al)).astype(np.uint8)
Image.fromarray(comp).crop((880,330,1200,520)).resize((960,570),Image.LANCZOS).save('noarc_white.png')
