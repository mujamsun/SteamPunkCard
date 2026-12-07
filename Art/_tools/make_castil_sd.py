# 카스틸 전투 SD 그림 만들기 (2026-11-29, Docs/Art/카스틸_PixAI주문서.md 전투 그림 공통)
# 실행: python Art/_tools/make_castil_sd.py  (Pillow 필요)
# PixAI에서 고른 그림(배경 지운 것)을 SD 규격 1024×1024에 놓음: 발(땅에 닿는 곳) 아래 끝 y=961 (위에서), 몸통(벨트 버클) x=512.
# 크기는 그림마다 확대 정도가 달라서 "머리 크기"가 대기(00)와 같아지게 맞춤 (전체 키가 아니라). 무릎 꿇은 05 · 06은 그래서 대기보다 낮게 보임.
# 결과: Art/Characters/Castil/export/castil_sd_*.png → MakeADeakGame/Assets/Resources/Characters/Castil/sd_*.png
import os, shutil
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SEL = os.path.join(ROOT, "Art", "Characters", "Castil", "pixai", "selected")
OUT = os.path.join(ROOT, "Art", "Characters", "Castil", "export")
GAME = os.path.join(ROOT, "MakeADeakGame", "Assets", "Resources", "Characters", "Castil")

CANVAS, FEET_Y, CENTER_X = 1024, 961, 512
IDLE_HEIGHT = 540  # 대기 그림 키 (머리끝 ~ 구두 밑창). 로제타 대기 520 (모자 포함)보다 조금 큼

# 파일, 게임 이름, 원본에서 벨트 버클 x, 원본 머리 폭(px, 눈으로 잰 값을 나란히 놓고 보며 고친 값) — 머리 폭이 같아지게 크기를 맞춤
# 크기 기준 = 00 기준 그림 (키 IDLE_HEIGHT일 때의 머리 폭)
REF = ("00_master.webp", 325)
# 2026-11-29 사용자 요청: 전투 대기는 총을 어깨에 걸친 02, 소개 원화는 00으로 서로 바꿈
POSES = [
    ("02_profile_white.webp", "sd_idle", 690, 325),
    ("05_sd_cast_skill.webp", "sd_cast_skill", 440, 435),
    ("06_sd_cast_attack.webp", "sd_cast_attack", 447, 435),
    ("07_sd_hit.webp", "sd_hit", 545, 340),
]


def place(src, buckle_x, scale):
    im = Image.open(src).convert("RGBA")
    x0, y0, x1, y1 = im.split()[-1].getbbox()
    w, h = round(im.width * scale), round(im.height * scale)
    im = im.resize((w, h), Image.LANCZOS)
    can = Image.new("RGBA", (CANVAS, CANVAS), (0, 0, 0, 0))
    dx = round(CENTER_X - buckle_x * scale)
    dy = round(FEET_Y - y1 * scale)
    can.alpha_composite(im, (max(0, dx), max(0, dy)), (max(0, -dx), max(0, -dy)))
    return can


def main():
    os.makedirs(OUT, exist_ok=True)
    ref = Image.open(os.path.join(SEL, REF[0]))
    b = ref.split()[-1].getbbox()
    idle_head = REF[1] * IDLE_HEIGHT / (b[3] - b[1])
    for file, name, buckle, head in POSES:
        src = os.path.join(SEL, file)
        if not os.path.exists(src):
            print("없음:", file)
            continue
        scale = idle_head / head
        can = place(src, buckle, scale)
        p = os.path.join(OUT, "castil_" + name + ".png")
        can.save(p)
        shutil.copyfile(p, os.path.join(GAME, name + ".png"))
        print(name, "scale %.3f" % scale, "bbox", can.split()[-1].getbbox())


if __name__ == "__main__":
    main()


# ── 얼굴 아이콘 (2026-11-29): 00 기준 그림의 얼굴을 256×256으로. 로제타 아이콘처럼 머리가 꽉 차게, 눈이 위에서 53% 높이.
# icon_square = 어두운 붉은 배경(테마색) 위 사각, icon_round = 같은 그림을 원으로 자름. 체력바 얼굴 띠는 icon_square에서 잘라 씀 (CharacterArt.FaceStrip)
ICON_SRC = "00_master.webp"
EYES = (542, 216)      # 원본에서 두 눈 가운데
ICON_BOX = 340         # 원본에서 자를 정사각 크기
ICON_EYE_Y = 0.53


def icon_background(size):
    from PIL import ImageDraw, ImageFilter
    bg = Image.new("RGB", (size, size), (34, 9, 14))
    glow = Image.new("L", (size, size), 0)
    ImageDraw.Draw(glow).ellipse([size * 0.1, size * 0.05, size * 0.9, size * 0.85], fill=255)
    glow = glow.filter(ImageFilter.GaussianBlur(size * 0.18))
    bg.paste(Image.new("RGB", (size, size), (128, 34, 42)), (0, 0), glow)
    return bg


def make_icons():
    from PIL import ImageDraw
    src = Image.open(os.path.join(SEL, ICON_SRC)).convert("RGBA")
    x0 = EYES[0] - ICON_BOX // 2
    y0 = round(EYES[1] - ICON_BOX * ICON_EYE_Y)
    face = src.crop((x0, y0, x0 + ICON_BOX, y0 + ICON_BOX)).resize((256, 256), Image.LANCZOS)
    square = icon_background(256).convert("RGBA")
    square.alpha_composite(face)
    square = square.convert("RGB")
    mask = Image.new("L", (256 * 4, 256 * 4), 0)
    ImageDraw.Draw(mask).ellipse([0, 0, 256 * 4 - 1, 256 * 4 - 1], fill=255)
    mask = mask.resize((256, 256), Image.LANCZOS)
    rnd = square.convert("RGBA")
    rnd.putalpha(mask)
    for img, name in ((square, "icon_square"), (rnd, "icon_round")):
        p = os.path.join(OUT, "castil_" + name + ".png")
        img.save(p)
        shutil.copyfile(p, os.path.join(GAME, name + ".png"))
        print(name, img.size)


if __name__ == "__main__":
    make_icons()


# ── 몸 윤곽 빛 (2026-11-29): 포신 예열 때 몸 뒤에 까는 흰 윤곽 빛. SD 그림마다 같은 캔버스로 sd_*_glow.png를 만듦
# (실루엣을 넓히고 흐리게 → 흰색. 코드가 붉게 물들이고 SD 그림 바로 뒤에 같은 자리 · 크기로 깔아서 몸 둘레만 빛나게 보임)
def make_glows():
    from PIL import ImageFilter
    for _, name, _, _ in POSES:
        p = os.path.join(GAME, name + ".png")
        if not os.path.exists(p):
            continue
        a = Image.open(p).split()[-1]
        a = a.point(lambda v: 255 if v > 40 else 0).filter(ImageFilter.MaxFilter(9))
        a = a.filter(ImageFilter.GaussianBlur(14)).point(lambda v: min(255, int(v * 1.6)))
        g = Image.new("RGBA", a.size, (255, 255, 255, 0))
        g.putalpha(a)
        q = os.path.join(OUT, "castil_" + name + "_glow.png")
        g.save(q)
        shutil.copyfile(q, os.path.join(GAME, name + "_glow.png"))
        print(name + "_glow")


if __name__ == "__main__":
    make_glows()


# ── 카드 원화 (2026-11-29): 1400×2000 (0.7). PixAI 3:4 그림은 좌우를, 2:3 그림은 위아래를 잘라 0.7로 맞춤.
# crop = 남는 폭(또는 높이) 중 왼쪽(또는 위)에서 자를 비율 (나머지는 오른쪽 · 아래에서)
CARDS = [
    ("11_card_LoadedShot.webp", "c_load", 1.0),      # 3:4. 오른쪽에 총과 손이 있어서 왼쪽(어깨 · 탄띠)만 자름
    ("12_card_PowderCharge.webp", "c_compress", 0.0), # 2:3. 머리 위가 빠듯해서 아래(허리)만 자름
    ("13_card_WeakSpotShot.webp", "c_shock", 0.0),    # 2:3. 같은 이유로 아래만
    ("14_card_FullBurst.webp", "c_cannon", 0.7),      # 2:3 전신. 구두가 잘리지 않게 위(빈 하늘)를 더 자름
]


def make_cards():
    for file, card_id, crop in CARDS:
        src = os.path.join(SEL, file)
        if not os.path.exists(src):
            print("없음:", file)
            continue
        im = Image.open(src).convert("RGB")
        w = round(im.height * 0.7)
        if w < im.width:
            cut = im.width - w
            l = round(cut * crop)
            im = im.crop((l, 0, l + w, im.height))
        else:
            h = min(round(im.width / 0.7), im.height)
            t = round((im.height - h) * crop)
            im = im.crop((0, t, im.width, t + h))
        im = im.resize((1400, 2000), Image.LANCZOS)
        p = os.path.join(OUT, "castil_card_" + card_id + ".png")
        im.save(p)
        shutil.copyfile(p, os.path.join(GAME, "card_" + card_id + ".png"))
        print("card_" + card_id, im.size)


if __name__ == "__main__":
    make_cards()
