# 마리엔 게임 그림 만들기 (2026-11-30, Docs/Art/마리엔_PixAI주문서.md)
# 실행: python Art/_tools/make_marien_art.py  (Pillow 필요)
# 결과: Art/Characters/Marien/export/marien_*.png → MakeADeakGame/Assets/Resources/Characters/Marien/*.png
import os, shutil
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SEL = os.path.join(ROOT, "Art", "Characters", "Marien", "pixai", "selected")
OUT = os.path.join(ROOT, "Art", "Characters", "Marien", "export")
GAME = os.path.join(ROOT, "MakeADeakGame", "Assets", "Resources", "Characters", "Marien")


def save(img, name):
    p = os.path.join(OUT, "marien_" + name + ".png")
    img.save(p)
    shutil.copyfile(p, os.path.join(GAME, name + ".png"))
    print(name, img.size, "bbox", img.split()[-1].getbbox())


# ── 컷인 시전 · 대기: 1920×1080 화면 크기 그대로 (CutinView가 화면 전체에 깔음).
# 원본(896×680, 배경 지움, 그림은 x 81~796)은 허리 아래가 잘린 그림이라 아래 끝을 화면 아래에 붙임.
# 크기 1.45배: 눈이 위에서 약 32%, 머리 위 여백 약 130px, 몸통은 왼쪽 40% 안, 캡슐을 든 손은 화면 가운데(약 53%)까지.
# 화면에서 시전의 눈 가운데 ≈ (311, 370), 머리 위 끝 y ≈ 130.
#
# ── 컷인 대기 (2026-11-30): 원본 896×1200 (배경 지움, 그림 x 120~842), 허벅지 위에서 잘린 그림.
# 크기는 시전과 머리 크기가 같게 0.855배 (머리끝~턱: 대기 원본 415px, 시전 원본 245px × 1.45).
# 위치는 시전과 얼굴 자리가 거의 같게 (눈 가운데 ≈ (348, 370)). 왼쪽 팔꿈치가 잘리지 않게 시전보다 37px 오른쪽, 아래 46px은 화면 밖.
# 카드를 집으면 대기 → 내면 시전으로 바뀔 때 얼굴이 튀지 않음.
# (파일, 게임 이름, 배율, 왼쪽 x, 위 y — None이면 아래 끝을 화면 아래에 붙임)
CUTINS = [
    # 2026-12-01: 사용자가 누끼를 다시 딴 판(718×655, 여백 없이 꽉 자름)으로 바꿈. 예전 판(896×680, 왼쪽 여백 81px)과 화면 위치가 같게
    ("09_cutin_cast.webp", "cutin_cast", 1.45, -1, None),
    ("10_cutin_idle.webp", "cutin_idle", 0.855, -100, 100),  # 2026-12-01: 누끼를 다시 딴 판 (크기 · 위치 같음)
]


def make_cutins():
    for file, name, scale, dx, dy in CUTINS:
        src = os.path.join(SEL, file)
        if not os.path.exists(src):
            print("없음:", file)
            continue
        im = Image.open(src).convert("RGBA")
        im = im.resize((round(im.width * scale), round(im.height * scale)), Image.LANCZOS)
        can = Image.new("RGBA", (1920, 1080), (0, 0, 0, 0))
        if dy is None:
            dy = 1080 - im.height
        can.alpha_composite(im, (max(0, dx), max(0, dy)), (max(0, -dx), max(0, -dy)))
        save(can, name)


# ── 소개 원화: 00 기준 그림을 그림에 맞게 자르고 높이 1200, 둘레 6px 여백 (카스틸 · 로제타와 같은 방식)
PROFILE_SRC = "00_master.webp"
PROFILE_H, PAD = 1200, 6


def make_profile():
    im = Image.open(os.path.join(SEL, PROFILE_SRC)).convert("RGBA")
    im = im.crop(im.split()[-1].getbbox())
    s = (PROFILE_H - PAD * 2) / im.height
    im = im.resize((round(im.width * s), PROFILE_H - PAD * 2), Image.LANCZOS)
    can = Image.new("RGBA", (im.width + PAD * 2, PROFILE_H), (0, 0, 0, 0))
    can.alpha_composite(im, (PAD, PAD))
    save(can, "profile")


# ── 얼굴 아이콘 (2026-11-30): 00 기준 그림의 얼굴을 256×256으로 (카스틸 · 로제타와 같은 방식: 머리가 꽉 차게, 눈이 위에서 53%).
# icon_square = 어두운 민트 배경(테마색 #3fbf7f 계열) 위 사각, icon_round = 같은 그림을 원으로 자름.
# 흰 머리라 밝은 배경에서는 윤곽이 묻혀서 어두운 배경을 씀. 체력바 얼굴 띠는 icon_square에서 잘라 씀 (CharacterArt.FaceStrip)
ICON_SRC = "00_master.webp"
EYES = (447, 212)      # 원본에서 두 눈 가운데 (2026-11-30 새 00, 717×1761)
ICON_BOX = 370         # 원본에서 자를 정사각 크기 (머리 폭 약 317px. 옛 00은 머리 폭 330px에 385였음 → 같은 비율로)
ICON_EYE_Y = 0.53


def icon_background(size):
    from PIL import ImageDraw, ImageFilter
    bg = Image.new("RGB", (size, size), (10, 34, 28))
    glow = Image.new("L", (size, size), 0)
    ImageDraw.Draw(glow).ellipse([size * 0.1, size * 0.05, size * 0.9, size * 0.85], fill=255)
    glow = glow.filter(ImageFilter.GaussianBlur(size * 0.18))
    bg.paste(Image.new("RGB", (size, size), (34, 112, 82)), (0, 0), glow)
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
        p = os.path.join(OUT, "marien_" + name + ".png")
        img.save(p)
        shutil.copyfile(p, os.path.join(GAME, name + ".png"))
        print(name, img.size)


# ── 전투 SD (2026-11-30): 1024×1024, 발 아래 끝 y=961 (위에서), 벨트 버클 x=512 (카스틸 make_castil_sd.py와 같은 규격).
# 대기 = 04 "출동 준비" (2026-11-30 사용자 확정: 오른손은 끈 · 왼손은 가방 위 · 고개는 오른쪽. 눈은 fix_marien_eyes.py로 고친 판).
#   그전에는 00을 그대로 썼음 (주문서 8차). 키(머리끝~부츠 밑창) 520px: 카스틸 540보다 조금 작게 (십대 중반 소녀).
# 05 스킬 · 07 피격을 고르면 여기에 (파일, 게임 이름, 원본 버클 x, 원본 머리 폭)으로 넣고 머리 크기를 대기와 맞춤.
SD_CANVAS, SD_FEET_Y, SD_CENTER_X = 1024, 961, 512
SD_IDLE_HEIGHT = 520
SD_REF = ("04_sd_idle.png", 288)  # 대기 그림의 머리 폭 (머리카락 포함, 삐친 가닥 제외). 00은 317
SD_POSES = [
    ("04_sd_idle.png", "sd_idle", 345, 288),
    # 피격 (2026-11-30 사용자 확정, 뜬 눈은 fix_marien_eyes.py로 고친 판): 두 손으로 끈을 쥐고 왼쪽으로 기울어짐.
    # 버클이 손에 가려서 허리(벨트) 가운데 x를 씀
    ("07_sd_hit.png", "sd_hit", 470, 290),
    # 스킬 시전 (2026-11-30 사용자 확정): 완장 찬 왼팔을 오른쪽 위로 뻗고 손을 폄, 오른손은 가방 끈. 카드 전부 · 필살기 · 리더 스킬에 씀
    ("05_sd_cast_skill.webp", "sd_cast_skill", 370, 275),
]


def make_sd():
    ref = Image.open(os.path.join(SEL, SD_REF[0]))
    b = ref.split()[-1].getbbox()
    idle_head = SD_REF[1] * SD_IDLE_HEIGHT / (b[3] - b[1])
    for file, name, buckle, head in SD_POSES:
        src = os.path.join(SEL, file)
        if not os.path.exists(src):
            print("없음:", file)
            continue
        scale = idle_head / head
        im = Image.open(src).convert("RGBA")
        y1 = im.split()[-1].getbbox()[3]
        im = im.resize((round(im.width * scale), round(im.height * scale)), Image.LANCZOS)
        can = Image.new("RGBA", (SD_CANVAS, SD_CANVAS), (0, 0, 0, 0))
        dx = round(SD_CENTER_X - buckle * scale)
        dy = round(SD_FEET_Y - y1 * scale)
        can.alpha_composite(im, (max(0, dx), max(0, dy)), (max(0, -dx), max(0, -dy)))
        save(can, name)


# ── 카드 원화 (2026-11-30): 1400×2000 (0.7). PixAI 3:4 그림은 좌우를, 2:3 그림은 위아래를 잘라 0.7로 맞춤 (카스틸과 같은 방식).
# crop = 남는 폭(또는 높이) 중 왼쪽(또는 위)에서 자를 비율 (나머지는 오른쪽 · 아래에서)
# 구급 캡슐(card_d_capsule)은 make_marien_card_capsule.jsx가 따로 만듦.
CARDS = [
    # 방열 커튼 (사용자가 보낸 최종판: 눈 · 가방을 고친 그림). 3:4, 두 팔을 좌우로 벌린 대칭이라 양쪽을 똑같이 자름
    ("12_card_m_curtain.webp", "m_curtain", 0.5),
    # 방호 강화 (2026-12-01, 사용자가 고른 그림 1152×1744). 2:3이라 아래(치마 밑단)만 98px 자름 (사용자 요청)
    ("13_card_m_guard.png", "m_guard", 0.0),
    # 응급 준비 · 긴급 의료보급 (2026-12-01, 16 · 17차 프롬프트에서 사용자가 고른 그림 1152×1744). 2:3이라 98px을 위 15% · 아래 85%로 나눠 자름
    # (머리 위는 바보털이 위 끝에 가까워서 조금만, 아래는 가방 밑 · 다리라 잘려도 됨)
    ("11_card_m_aid.png", "m_aid", 0.15),
    ("14_card_m_kit.png", "m_kit", 0.15),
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
        p = os.path.join(OUT, "marien_card_" + card_id + ".png")
        im.save(p)
        shutil.copyfile(p, os.path.join(GAME, "card_" + card_id + ".png"))
        print("card_" + card_id, im.size)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    make_cutins()
    make_profile()
    make_icons()
    make_sd()
    make_cards()
