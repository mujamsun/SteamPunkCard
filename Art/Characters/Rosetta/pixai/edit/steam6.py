from PIL import Image, ImageFilter, ImageDraw
import numpy as np, math, random, sys
V=sys.argv[1]; seed=int(sys.argv[2]) if len(sys.argv)>2 else 1
random.seed(seed); np.random.seed(seed)
base=Image.open('step1_noarc.png').convert('RGBA')
W,H=base.size; S=2
RX0,RY0,RX1,RY1=1150,250,W,941
rw,rh=(RX1-RX0)*S,(RY1-RY0)*S
yy,xx=np.mgrid[0:rh,0:rw].astype(np.float32)
X=xx/S+RX0; Y=yy/S+RY0
mouth=(1216,586); ang=math.radians(-5)
ux,uy=math.cos(ang),math.sin(ang); px,py=-uy,ux
LINE=np.array([148,120,112]); SH=np.array([206,196,198]); SH2=np.array([226,218,218]); MID=np.array([246,243,240]); HI=np.array([255,254,251])
Lx,Ly=0.62,-0.78
def blur(a,r):
    return np.array(Image.fromarray((np.clip(a,0,1)*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))).astype(np.float32)/255
def over(dst,rgb,a):
    a=a[...,None]; da=dst[...,3:]
    oa=a+da*(1-a)
    dst[...,:3]=(rgb*a+dst[...,:3]*da*(1-a))/np.maximum(oa,1e-5)
    dst[...,3:]=oa
def shift(m,d): return np.roll(np.roll(m,int(round(Lx*d)),1),int(round(Ly*d)),0)
def field(puffs):
    F=np.zeros((rh,rw),np.float32)
    for cx,cy,r,st,rot in puffs:
        dx=X-cx; dy=Y-cy
        ca,sa=math.cos(rot),math.sin(rot)
        a=(dx*ca+dy*sa)/(r*st); b=(-dx*sa+dy*ca)/r
        e=np.exp(-(a*a+b*b)*2.0)
        F=np.maximum(F,e)+0.25*e
    return F
def noise(scale,oct=4):
    n=np.zeros((rh,rw),np.float32); amp=1; tot=0
    for o in range(oct):
        g=np.random.rand(max(2,int(rh/scale))+1,max(2,int(rw/scale))+1).astype(np.float32)
        n+=amp*np.array(Image.fromarray((g*255).astype(np.uint8)).resize((rw,rh),Image.BICUBIC)).astype(np.float32)/255
        tot+=amp; amp*=0.5; scale/=2
    return n/tot
def toon(layers, soft=3):
    canvas=np.zeros((rh,rw,4),np.float32); thr=0.5
    for li,ps in enumerate(layers):
        F=field(ps); m=np.clip((F-thr)/0.05,0,1); mb=m>0.5
        col=np.empty((rh,rw,3),np.float32); col[:]=MID
        col[mb&~shift(mb,18*S)]=SH2; col[mb&~shift(mb,9*S)]=SH; col[mb&~shift(mb,-6*S)]=HI
        wm=blur(mb,soft*S)+1e-4
        cb=np.dstack([blur(col[...,c]/255*mb,soft*S) for c in range(3)])
        col=np.where(mb[...,None],(cb/wm[...,None]).clip(0,1)*255,col)
        inner=np.array(Image.fromarray((mb*255).astype(np.uint8)).filter(ImageFilter.MinFilter(2*S+1)))>0
        line=blur(mb&~inner,0.6*S)
        col=col*(1-line[...,None])+LINE*line[...,None]
        if li>0:
            sh=np.roll(np.roll(blur(m,4*S),int(-6*S),1),int(8*S),0)
            k=sh*canvas[...,3]*0.22
            canvas[...,:3]=canvas[...,:3]*(1-k[...,None])+np.array([160,140,150])*k[...,None]
        over(canvas,col,m)
    return canvas
def along(t,off,L): return (mouth[0]+ux*t*L+px*off, mouth[1]+uy*t*L+py*off)
def streaks(canvas,n,L,r_at,spread,t0r,lenr,width,alpha=0.9,twist=0.0):
    st=Image.new('L',(rw,rh),0); dd=ImageDraw.Draw(st)
    for i in range(n):
        off=random.uniform(-1,1)*spread; t0=random.uniform(*t0r); t1=t0+random.uniform(*lenr); ph=random.uniform(0,6.28)
        pts=[]
        for k in range(16):
            t=t0+(t1-t0)*k/15; o=off*(r_at(t)/r_at(0.2))+twist*r_at(t)*math.sin(t*9+ph)
            x,y=along(t,o,L); pts.append(((x-RX0)*S,(y-RY0)*S))
        for k in range(15):
            dd.line([pts[k],pts[k+1]],fill=255,width=int(max(1,width*S*math.sin(math.pi*(k+0.5)/15))))
    a=blur(np.array(st)/255,0.8*S)*alpha
    over(canvas,np.array([255,250,236]),a)
def gold(canvas,rad=320,amt=0.55,glow=0.45,grad=450):
    dist=np.hypot(X-mouth[0],Y-mouth[1])
    g=(np.clip(1-dist/rad,0,1)**1.6)*amt
    canvas[...,:3]=canvas[...,:3]*(1-g[...,None])+np.array([255,204,118])*g[...,None]
    core=np.clip(1-dist/55,0,1)**1.2
    canvas[...,:3]=canvas[...,:3]*(1-core[...,None])+np.array([255,248,228])*core[...,None]
    gl=blur(canvas[...,3],14*S)*glow*np.clip(1-dist/grad,0.15,1)
    out=np.zeros_like(canvas); out[...,:3]=np.array([255,210,135]); out[...,3]=gl
    over(out,canvas[...,:3],canvas[...,3]); return out

if V=='A':   # high-pressure jet: long narrow cone, speed lines, billow only at the tip
    L=480; r_at=lambda t:22+t*95
    def mk(n,spread,sc,tp,tmin=0):
        return [(*along(tmin+(1-tmin)*random.random()**tp, 0,L),0,0,0) for _ in range(0)] or \
               [ (lambda t:(*along(t,random.uniform(-spread,spread)*r_at(t),L), r_at(t)*random.uniform(*sc), random.uniform(1.6,2.6), ang))(tmin+(1-tmin)*random.random()**tp) for _ in range(n)]
    L=470; r_at=lambda t:22+t**1.6*190
    layers=[mk(30,0.8,(0.30,0.5),0.45,0.45), mk(24,0.55,(0.30,0.48),0.7,0.15), mk(14,0.25,(0.3,0.45),1.2)]
    layers[2]+=[(*along(d/L,0,L),24+d*0.12,2.6,ang) for d in (10,70,140,210)]
    c=toon(layers); streaks(c,14,L,r_at,40,(0.0,0.35),(0.35,0.6),2.6)
    out=gold(c,rad=420,amt=0.5)
elif V=='B': # explosive burst: wide fan, big billows up and down
    L=330; r_at=lambda t:40+t*230
    def mk(n,spread,sc,tp,tmin=0):
        ps=[]
        for _ in range(n):
            t=tmin+(1-tmin)*random.random()**tp; off=random.uniform(-spread,spread)*r_at(t)
            ps.append((*along(t,off,L), r_at(t)*random.uniform(*sc), random.uniform(0.9,1.2), random.uniform(0,3.14)))
        return ps
    layers=[mk(55,0.95,(0.17,0.30),0.6,0.2), mk(48,0.75,(0.16,0.28),0.7,0.1), mk(34,0.5,(0.15,0.26),0.9), mk(14,0.3,(0.14,0.22),1.3)]
    layers[3]+=[(*along(d/L,0,L),30+d*0.3,1.2,ang) for d in (4,40)]
    c=toon(layers); streaks(c,10,L,r_at,25,(0.0,0.15),(0.2,0.35),2.4)
    out=gold(c,rad=260,amt=0.5,glow=0.45)
elif V=='C': # twisting helix steam
    L=520; r_at=lambda t:34+t*150
    layers=[]
    for li,(sc,ph) in enumerate(((0.36,0),(0.32,math.pi),(0.28,math.pi/2))):
        ps=[]
        for k in range(30):
            t=k/29; t=t**0.9
            off=math.sin(t*10+ph)*0.55*r_at(t)
            ps.append((*along(t,off,L), r_at(t)*sc*random.uniform(0.85,1.15), 1.5, ang+math.cos(t*10+ph)*0.6))
        layers.append(ps)
    layers[2]+=[(*along(d/L,0,L),28+d*0.3,1.25,ang) for d in (4,34)]
    c=toon(layers); streaks(c,8,L,r_at,10,(0.0,0.3),(0.4,0.6),2.6,twist=0.55)
    out=gold(c)
elif V=='D': # soft painterly steam, no outline, wisps fading out
    L=520; r_at=lambda t:36+t*175
    F=np.zeros((rh,rw),np.float32)
    for _ in range(70):
        t=random.random()**0.8; off=random.uniform(-0.7,0.7)*r_at(t)
        cx,cy=along(t,off,L); r=r_at(t)*random.uniform(0.3,0.55)
        dx=X-cx; dy=Y-cy; a=(dx*ux+dy*uy)/(r*1.4); b=(dx*px+dy*py)/r
        F+=np.exp(-(a*a+b*b)*1.5)*random.uniform(0.6,1.0)
    nz=noise(45,5)
    F=F*(0.55+0.9*nz)
    dist=np.hypot(X-mouth[0],Y-mouth[1])
    alpha=np.clip((F-0.45)/0.7,0,1)**1.1
    alpha*=np.clip(1.15-dist/700,0.35,1)
    gy,gx=np.gradient(blur(np.clip(F/2,0,1),6*S))
    lit=-(gx*Lx+gy*Ly); lit=lit/(np.abs(lit).max()*0.35+1e-6)
    sh=np.clip(-lit,0,1)
    col=np.empty((rh,rw,3),np.float32); col[:]=np.array([250,247,244])
    col=col*(1-0.22*sh[...,None])+np.array([222,220,232])*0.22*sh[...,None]
    c=np.zeros((rh,rw,4),np.float32); over(c,col,alpha)
    streaks(c,12,L,r_at,50,(0.0,0.3),(0.3,0.55),2.0,alpha=0.7)
    out=gold(c,rad=200,amt=0.4,glow=0.0)
steam=Image.fromarray(np.dstack([out[...,:3],out[...,3:]*255]).clip(0,255).astype(np.uint8),'RGBA').resize((RX1-RX0,RY1-RY0),Image.LANCZOS)
full=Image.new('RGBA',(W,H),(0,0,0,0)); full.paste(steam,(RX0,RY0))
full.save(f'v{V}_steam.png')
res=base.copy(); res.alpha_composite(full); res.save(f'v{V}_result.png')
