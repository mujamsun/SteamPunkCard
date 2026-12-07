"""로제타 새 그림(selected/)을 게임 규격으로 내보냄 → pixai/export/ (게임 폴더 복사는 따로)."""
from PIL import Image, ImageDraw
import numpy as np, os
HERE=os.path.dirname(os.path.abspath(__file__))
SEL=os.path.join(HERE,'..','selected'); OUT=os.path.join(HERE,'..','export')
os.makedirs(OUT,exist_ok=True)
def load(n):
    im=Image.open(os.path.join(SEL,n)).convert('RGBA'); a=np.array(im)
    a[a[...,3]<=16,3]=0                       # 거의 투명한 잡티 제거
    return Image.fromarray(a)
def bbox(im):
    a=np.array(im)[...,3]; ys,xs=np.where(a>0); return xs.min(),ys.min(),xs.max()+1,ys.max()+1
# ---- SD: 대기 그림의 발 가운데를 (512,960)에, 키는 예전 대기(513px)와 같게. 모두 같은 변환
# 2026-11-27: SD는 대기 · 스킬 시전 · 피격만 (필살기 = 스킬 시전, 전투 불능 = 대기를 어둡게, 공격 그림이 생기면 'sd_cast_attack' 추가)
SD={'sd_idle':'04_sd_idle.webp','sd_cast_skill':'05_sd_cast_skill.webp','sd_hit':'07_sd_hit.webp'}
idle=load(SD['sd_idle']); x0,y0,x1,y1=bbox(idle)
a=np.array(idle)[...,3]; band=a[y1-30:y1]; xs=np.where(band.max(0)>0)[0]
fx=(xs.min()+xs.max())/2; fy=y1
s=513/(y1-y0)
print('SD foot',fx,fy,'scale %.4f'%s)
for k,n in SD.items():
    im=load(n); W,H=im.size
    big=im.resize((round(W*s),round(H*s)),Image.LANCZOS)
    c=Image.new('RGBA',(1024,1024),(0,0,0,0))
    ox,oy=round(512-fx*s),round(960-fy*s)
    c.paste(big,(ox,oy),big)
    c.save(os.path.join(OUT,k+'.png')); print(k,bbox(c))
# ---- 컷인: 1920×1080로 그대로 늘림
for k,n in {'cutin_cast':'09_cutin_cast.png','cutin_idle':'10_cutin_idle.webp'}.items():
    im=load(n).resize((1920,1080),Image.LANCZOS); im.save(os.path.join(OUT,k+'.png')); print(k,im.size)
# ---- 카드: 1024×1536 → 위를 살리고 아래를 잘라 0.7 비율 → 1400×2000
CARDS={'card_r_tune':'11_card_PressureControl.webp','card_r_valve':'12_card_ValveOpen.webp','card_r_update':'13_card_EngineUpdate.webp','card_r_overclock':'14_card_OverclockBoiler.webp','card_d_engine':'15_card_LatestEngine.webp'}
for k,n in CARDS.items():
    im=Image.open(os.path.join(SEL,n)).convert('RGB'); W,H=im.size
    h=round(W/0.7); im=im.crop((0,0,W,h)).resize((1400,2000),Image.LANCZOS); im.save(os.path.join(OUT,k+'.png')); print(k,im.size)
# ---- 소개 원화(투명): 몸에 맞게 잘라 562×1200 안에 (여백 12)
im=load('00_base.webp'); im=im.crop(bbox(im)); w,h=im.size
sc=min(538/w,1176/h); im=im.resize((round(w*sc),round(h*sc)),Image.LANCZOS)
c=Image.new('RGBA',(562,1200),(0,0,0,0)); c.paste(im,((562-im.width)//2,1188-im.height),im); c.save(os.path.join(OUT,'profile.png')); print('profile',im.size)
# ---- 아이콘: 압력 조절 원화의 얼굴
src=Image.open(os.path.join(SEL,'11_card_PressureControl.webp')).convert('RGB')
sq=src.crop((170,95,630,555)).resize((256,256),Image.LANCZOS); sq.save(os.path.join(OUT,'icon_square.png'))
rd=src.crop((215,140,595,520)).resize((256,256),Image.LANCZOS).convert('RGBA')
m=Image.new('L',(1024,1024),0); ImageDraw.Draw(m).ellipse([0,0,1023,1023],fill=255); m=m.resize((256,256),Image.LANCZOS)
rd.putalpha(m); rd.save(os.path.join(OUT,'icon_round.png'))
print('icons done')
