from PIL import Image, ImageFilter
import numpy as np, math, random, sys
seed=int(sys.argv[1]) if len(sys.argv)>1 else 3
random.seed(seed)
base=Image.open('step1_noarc.png').convert('RGBA')
W,H=base.size
S=2
RX0,RY0,RX1,RY1=1150,300,W,900
rw,rh=(RX1-RX0)*S,(RY1-RY0)*S
yy,xx=np.mgrid[0:rh,0:rw].astype(np.float32)
X=xx/S+RX0; Y=yy/S+RY0
mouth=(1216,586); ang=math.radians(-5)
ux,uy=math.cos(ang),math.sin(ang); px,py=-uy,ux
L=500
def r_at(t): return 38+t*170
def field(puffs):
    F=np.zeros((rh,rw),np.float32)
    for cx,cy,r,st in puffs:
        dx=X-cx; dy=Y-cy
        a=(dx*ux+dy*uy)/(r*st); b=(dx*px+dy*py)/r
        F=np.maximum(F, np.exp(-(a*a+b*b)*2.0)) + 0.25*np.exp(-(a*a+b*b)*2.0)
    return F
def mk(n, spread, scale, tpow, tmin=0.0):
    ps=[]
    for i in range(n):
        t=tmin+(1-tmin)*random.random()**tpow
        rr=r_at(t)
        off=random.uniform(-spread,spread)*rr
        cx=mouth[0]+ux*(t*L)+px*off; cy=mouth[1]+uy*(t*L)+py*off
        ps.append((cx,cy,rr*random.uniform(*scale),random.uniform(1.0,1.35)))
    return ps
layers=[mk(34,0.80,(0.30,0.48),0.75,0.15),
        mk(30,0.62,(0.28,0.44),0.85,0.05),
        mk(22,0.42,(0.24,0.40),1.0),
        mk(10,0.25,(0.20,0.32),1.3)]
layers[3]+= [(mouth[0]+ux*d, mouth[1]+uy*d, 28+d*0.3, 1.25) for d in (4,34,66)]
LINE=np.array([148,120,112]); SH=np.array([206,196,198]); SH2=np.array([226,218,218]); MID=np.array([246,243,240]); HI=np.array([255,254,251])
Lx,Ly=0.62,-0.78
canvas=np.zeros((rh,rw,4),np.float32)
def over(dst,rgb,a):
    a=a[...,None]; dst[...,:3]=rgb*a+dst[...,:3]*(1-a); dst[...,3:]=a+dst[...,3:]*(1-a)
def shift(m,d):  # S(p)=m(p - d*L)
    return np.roll(np.roll(m,int(round(Lx*d)),1),int(round(Ly*d)),0)
thr=0.5
for li,ps in enumerate(layers):
    F=field(ps)
    m=np.clip((F-thr)/0.05,0,1)
    mb=m>0.5
    col=np.empty((rh,rw,3),np.float32); col[:]=MID
    s1=mb & ~shift(mb, 9*S)    # deep shadow band (lower-left edges)
    s2=mb & ~shift(mb,18*S)
    hi=mb & ~shift(mb,-6*S)    # rim facing the light
    col[s2]=SH2; col[s1]=SH; col[hi]=HI
    wm=np.array(Image.fromarray((mb*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(3*S))).astype(np.float32)/255+1e-4
    cb=np.dstack([np.array(Image.fromarray((col[...,c]*mb).clip(0,255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(3*S))).astype(np.float32)/255 for c in range(3)])
    col=np.where(mb[...,None], (cb/wm[...,None]).clip(0,1)*255, col)
    # cool ambient in the shadows, like the warm-lit character
    col=col*np.array([0.985,0.985,1.0])
    inner=np.array(Image.fromarray((mb*255).astype(np.uint8)).filter(ImageFilter.MinFilter(2*S+1)))>0
    line=(mb&~inner).astype(np.float32)
    line=np.array(Image.fromarray((line*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6*S))).astype(np.float32)/255
    col=col*(1-line[...,None])+LINE*line[...,None]
    if li>0:  # soft occlusion this layer casts on what is behind it
        sh=np.array(Image.fromarray((m*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(4*S))).astype(np.float32)/255
        sh=shift(sh,-0)  # placeholder
        sh=np.roll(np.roll(sh,int(-6*S),1),int(8*S),0)
        k=sh*canvas[...,3]*0.22
        canvas[...,:3]=canvas[...,:3]*(1-k[...,None])+np.array([160,140,150])*k[...,None]
    over(canvas,col,m)
from PIL import ImageDraw
st=Image.new('L',(rw,rh),0); dd=ImageDraw.Draw(st)
for i in range(7):
    off=random.uniform(-1,1)*60; t0=random.uniform(0.05,0.25); t1=t0+random.uniform(0.25,0.45)
    pts=[]
    for k in range(12):
        t=t0+(t1-t0)*k/11; rr=r_at(t)
        o=off*(rr/r_at(0.2))
        pts.append(((mouth[0]+ux*t*L+px*o-RX0)*S,(mouth[1]+uy*t*L+py*o-RY0)*S))
    for k in range(11):
        w=int(max(1,(3.2*S)*math.sin(math.pi*(k+0.5)/11)))
        dd.line([pts[k],pts[k+1]],fill=255,width=w)
sta=np.array(st.filter(ImageFilter.GaussianBlur(0.8*S))).astype(np.float32)/255*0.9
over(canvas,np.array([255,250,236]),sta*np.maximum(canvas[...,3],0.0)+sta*0.0)
dist=np.hypot(X-mouth[0],Y-mouth[1])
g=(np.clip(1-dist/320,0,1)**1.6)*0.55
canvas[...,:3]=canvas[...,:3]*(1-g[...,None])+np.array([255,204,118])*g[...,None]
core=np.clip(1-dist/55,0,1)**1.2
canvas[...,:3]=canvas[...,:3]*(1-core[...,None])+np.array([255,248,228])*core[...,None]
A=canvas[...,3]
glow=np.array(Image.fromarray((A*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(14*S))).astype(np.float32)/255
glow*=0.45*np.clip(1-dist/450,0.15,1)
out=np.zeros_like(canvas); out[...,:3]=np.array([255,210,135]); out[...,3]=glow
over(out,canvas[...,:3],canvas[...,3])
steam=Image.fromarray(np.dstack([out[...,:3],out[...,3:]*255]).clip(0,255).astype(np.uint8),'RGBA')
steam=steam.resize((RX1-RX0,RY1-RY0),Image.LANCZOS)
full=Image.new('RGBA',(W,H),(0,0,0,0)); full.paste(steam,(RX0,RY0))
full.save(f'steam_layer_{seed}.png')
res=base.copy(); res.alpha_composite(full); res.save(f'result_{seed}.png')
for name,bgc in (('white',(255,255,255,255)),('dark',(40,60,90,255))):
    bg=Image.new('RGBA',(W,H),bgc); bg.alpha_composite(res)
    bg.convert('RGB').resize((W//2,H//2),Image.LANCZOS).save(f'r{seed}_{name}.png')
    bg.convert('RGB').crop((1100,300,1671,900)).save(f'r{seed}_{name}_crop.png')
