# 콜스틴 게임 그림 만들기 (2026-12-02, Docs/Art/콜스틴_PixAI주문서.md)
# 실행: python Art/_tools/make_colstin_art.py  (Pillow 필요)
# 결과: Art/Characters/Colstin/export/colstin_*.png → MakeADeakGame/Assets/Resources/Characters/Colstin/*.png
import colorsys, os, shutil
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
PIXAI = os.path.join(ROOT, "Art", "Characters", "Colstin", "pixai")
SEL = os.path.join(PIXAI, "selected")
OUT = os.path.join(ROOT, "Art", "Characters", "Colstin", "export")
GAME = os.path.join(ROOT, "MakeADeakGame", "Assets", "Resources", "Characters", "Colstin")


def save(img, name):
    p = os.path.join(OUT, "colstin_" + name + ".png")
    img.save(p)
    shutil.copyfile(p, os.path.join(GAME, name + ".png"))
    print(name, img.size, "bbox", img.split()[-1].getbbox())


# ── 대기 그림의 관 색 고치기 (2026-12-02 사용자 요청: 관 색깔만 바꿔서 대기로)
# 원본(04_sd_idle/idle_original.webp, 800×1323)의 벨트 관은 화면 왼쪽부터 빨강 · 파랑 · 초록 · 보라 · 흰색.
# 디자인은 빨강 · 파랑 · 초록 · 노랑 · 보라라서 넷째(보라)를 노랑으로, 다섯째(흰색)를 보라로 바꿈.
# 선(어두운 픽셀)과 가죽 고리는 그대로 두고 유리 색만 바꿈. 영역은 원본 픽셀 좌표.
IDLE_ORIGINAL = os.path.join(PIXAI, "04_sd_idle", "idle_original.webp")
TUBE4 = (452, 514, 471, 570)                              # 넷째 관 (보라 → 노랑)
TUBE5 = [(466, 515, 476, 527), (470, 539, 482, 558), (473, 559, 482, 567)]  # 다섯째 관의 위 · 아래 유리 (흰색 → 보라)


def fix_idle_tubes():
    im = Image.open(IDLE_ORIGINAL).convert("RGBA")
    px = im.load()
    src = im.copy().load()
    changed = [0, 0]
    # 넷째: 보라 계열 픽셀 → 노랑. 밝은 유리는 밝은 노랑으로, 어두운 테두리 선은 어두운 갈색으로 (선이 사라지지 않게)
    x0, y0, x1, y1 = TUBE4
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            r, g, b, a = src[x, y]
            if a < 128:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if 235 <= h * 360 <= 345 and s > 0.12 and v > 0.10:
                t = min(1.0, max(0.0, (v - 0.35) / 0.30))
                t = t * t * (3 - 2 * t)
                nh = (35 + 15 * t) / 360
                ns = s * 0.55 * (1 - t) + min(1.0, s * 1.25) * t
                nv = v * 0.85 * (1 - t) + (1 - (1 - v) * 0.4) * t
                nr, ng, nb = colorsys.hsv_to_rgb(nh, ns, nv)
                px[x, y] = (round(nr * 255), round(ng * 255), round(nb * 255), a)
                changed[0] += 1
    # 다섯째: 흰색 · 크림 픽셀 → 보라. 원래 밝기를 따라가게 해서 가장자리가 자연스럽게 어두워짐
    for x0, y0, x1, y1 in TUBE5:
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                r, g, b, a = src[x, y]
                if a < 128:
                    continue
                h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
                purple = 235 <= h * 360 <= 345 and s > 0.12
                leather = h * 360 < 40 and s > 0.35
                if v > 0.45 and s < 0.6 and not purple and not leather:
                    nr, ng, nb = colorsys.hsv_to_rgb(275 / 360, min(0.72, 0.48 + s * 0.6), v * 0.86)
                    px[x, y] = (round(nr * 255), round(ng * 255), round(nb * 255), a)
                    changed[1] += 1
    im.save(os.path.join(SEL, "04_sd_idle.png"))
    print("tubes: 4th %d px -> yellow, 5th %d px -> purple" % tuple(changed))


# ── 스킬 시전 그림의 관 색 고치기 (2026-12-02 사용자 요청)
# 원본(05_sd_cast_skill/cast_original.webp, 800×1323)의 관은 화면 왼쪽부터 빨강 · 청록 · 노랑 · 파랑 · 보라.
# 둘째(청록)를 파랑으로, 셋째(노랑)를 초록으로, 넷째(파랑)를 노랑으로 바꿔 빨강 · 파랑 · 초록 · 노랑 · 보라로 맞춤.
# 바꿀 색은 이 그림의 관에서 잰 값 (색상 · 채도 · 밝기의 중앙값): 파랑 216° · 초록 157° · 노랑 56°.
CAST_ORIGINAL = os.path.join(PIXAI, "05_sd_cast_skill", "cast_original.webp")
T_GREEN, T_YELLOW, T_BLUE = (157, 0.48, 0.66), (56, 0.65, 0.78), (216, 0.49, 0.66)
# (유리 영역들, 바꿀 픽셀의 색상 범위, 최소 채도, 최소 밝기, 원래 색, 새 색)
CAST_TUBES = [
    ([(380, 565, 393, 580), (380, 596, 397, 624)], (70, 170), 0.15, 0.10, T_GREEN, T_BLUE),
    ([(395, 569, 412, 580), (399, 598, 413, 618)], (40, 170), 0.12, 0.62, T_YELLOW, T_GREEN),
    ([(395, 569, 412, 580), (399, 598, 413, 618)], (40, 170), 0.45, 0.30, T_YELLOW, T_GREEN),  # 어두운 가장자리 (반바지 올리브색은 채도가 낮아 빠짐)
    ([(414, 567, 428, 580), (414, 596, 428, 619)], (185, 250), 0.12, 0.10, T_BLUE, T_YELLOW),
]


def recolor(im, rules):
    """rules의 유리 영역에서 색상 범위에 드는 픽셀만 새 색으로 바꿈. 선(어두운 픽셀) · 가죽 · 흰 반사는 그대로."""
    px = im.load()
    src = im.copy().load()
    counts = []
    for boxes, (h0, h1), smin, vmin, (sh, ss, sv), (th, ts, tv) in rules:
        n = 0
        for x0, y0, x1, y1 in boxes:
            for y in range(y0, y1 + 1):
                for x in range(x0, x1 + 1):
                    r, g, b, a = src[x, y]
                    if a < 128:
                        continue
                    h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
                    if not (h0 <= h * 360 <= h1 and s > smin and v > vmin):
                        continue
                    k = min(1.0, s / ss)                       # 옅은 테두리는 밝기를 덜 바꿈
                    nh = (th + (h * 360 - sh) * 0.3) % 360
                    ns = min(1.0, s * ts / ss)
                    nv = min(1.0, v * (1 + (tv / sv - 1) * k))
                    nr, ng, nb = colorsys.hsv_to_rgb(nh / 360, ns, nv)
                    px[x, y] = (round(nr * 255), round(ng * 255), round(nb * 255), a)
                    n += 1
        counts.append(n)
    return counts


def fix_cast_tubes():
    im = Image.open(CAST_ORIGINAL).convert("RGBA")
    counts = recolor(im, CAST_TUBES)
    im.save(os.path.join(SEL, "05_sd_cast_skill.png"))
    print("cast tubes: px changed per rule", counts)


# ── 컷인 시전 그림의 관 색 고치기 (2026-12-02 사용자 요청: 진공관 수정해서 컷인 시전으로)
# 원본(09_cutin_cast/cutin_cast_original.webp, 800×1323)의 관은 화면 왼쪽부터 빨강 · 청록 · 노랑 · 보라 · 보라.
# 둘째(청록)를 파랑으로, 셋째(노랑)를 초록으로, 넷째(보라)를 노랑으로 바꿔 빨강 · 파랑 · 초록 · 노랑 · 보라로 맞춤.
# 원래 색은 이 그림의 관에서 잰 값 (색상 · 채도 · 밝기의 중앙값). 새 노랑은 이 그림의 셋째 관 색보다 조금 진하게 (보라 유리가 어두워서 그대로 옮기면 탁해짐).
CUTIN_CAST_ORIGINAL = os.path.join(PIXAI, "09_cutin_cast", "cutin_cast_original.webp")
C9_CYAN, C9_YELLOW, C9_PURPLE = (184, 0.46, 0.62), (56, 0.49, 0.78), (275, 0.42, 0.65)
C9_BLUE, C9_GREEN, C9_YELLOW9 = (218, 0.58, 0.68), (132, 0.52, 0.64), (54, 0.62, 0.86)
CUTIN_CAST_TUBES = [
    ([(411, 953, 438, 983), (410, 996, 437, 1027)], (160, 215), 0.10, 0.10, C9_CYAN, C9_BLUE),
    ([(439, 960, 464, 985), (439, 999, 464, 1028)], (22, 110), 0.12, 0.62, C9_YELLOW, C9_GREEN),
    ([(439, 960, 464, 985), (439, 999, 464, 1028)], (22, 110), 0.45, 0.45, C9_YELLOW, C9_GREEN),  # 어두운 가장자리 (반바지 올리브색은 채도가 낮아 빠짐)
    ([(465, 956, 492, 984), (466, 996, 492, 1027)], (235, 335), 0.10, 0.10, C9_PURPLE, C9_YELLOW9),
]


def fix_cutin_cast_tubes():
    im = Image.open(CUTIN_CAST_ORIGINAL).convert("RGBA")
    counts = recolor(im, CUTIN_CAST_TUBES)
    im.save(os.path.join(SEL, "09_cutin_cast.png"))
    print("cutin cast tubes: px changed per rule", counts)


# ── 전투 SD: 1024×1024, 발 아래 끝 y=961 (위에서), 두 발의 가운데 x=512 (마리엔 · 카스틸과 같은 규격).
# 대기 = 04 (2026-12-02 사용자 확정): 왼손 수화기를 입에 · 장갑 낀 오른손은 허리 · 눈은 화면 왼쪽.
#   키(머리끝 y 66 ~ 군화 밑창) 520px: 로제타 · 마리엔과 같음 (카스틸 540). 안테나는 머리끝과 거의 같은 높이라 키에 넣지 않음.
# 스킬 시전 = 05 (2026-12-02 사용자 확정): 장갑 낀 오른팔을 하늘로 · 왼손 수화기를 입에. 카드 전부 · 필살기 · 리더 스킬에 씀.
#   크기는 대기 배율의 1.06배. 두 그림은 등신이 달라서 (눈 사이 간격은 대기가 1.086배, 벨트 ~ 밑창은 대기가 1.033배)
#   머리와 몸 어느 쪽도 2.6% 넘게 어긋나지 않는 가운데 값으로 맞춤.
# (파일, 게임 이름, 원본에서 두 발의 가운데 x, 대기 배율에 곱할 값)
# 피격 = 07 (2026-12-02 사용자 확정, 관 색은 처음부터 맞아서 원본 그대로): 장갑 낀 오른손으로 헤드셋을 잡고 왼손은 수화기를 가슴에,
#   한쪽 눈을 감고 무릎을 굽힘. 크기는 대기 배율의 0.92배: 이 그림은 대기보다 크게 그려져 있음
#   (헤드셋 폭은 약 1.12배, 군화 높이는 약 1.08배) → 머리와 군화가 대기와 비슷해지는 값. 몸을 굽힌 자세라 키는 대기보다 작게 나옴.
SD_CANVAS, SD_FEET_Y, SD_CENTER_X = 1024, 961, 512
SD_IDLE_HEIGHT, SD_IDLE_TOP = 520, 66
SD_POSES = [
    ("04_sd_idle.png", "sd_idle", 428, 1.0),
    ("05_sd_cast_skill.png", "sd_cast_skill", 432, 1.06),
    ("07_sd_hit.webp", "sd_hit", 400, 0.92),
]


def make_sd():
    idle = Image.open(os.path.join(SEL, SD_POSES[0][0]))
    idle_scale = SD_IDLE_HEIGHT / (idle.split()[-1].getbbox()[3] - SD_IDLE_TOP)
    for file, name, center, k in SD_POSES:
        src = os.path.join(SEL, file)
        if not os.path.exists(src):
            print("없음:", file)
            continue
        scale = idle_scale * k
        im = Image.open(src).convert("RGBA")
        y1 = im.split()[-1].getbbox()[3]
        im = im.resize((round(im.width * scale), round(im.height * scale)), Image.LANCZOS)
        can = Image.new("RGBA", (SD_CANVAS, SD_CANVAS), (0, 0, 0, 0))
        dx = round(SD_CENTER_X - center * scale)
        dy = round(SD_FEET_Y - y1 * scale)
        can.alpha_composite(im, (max(0, dx), max(0, dy)), (max(0, -dx), max(0, -dy)))
        save(can, name)


# ── 컷인: 1920×1080 화면 크기 그대로 (CutinView가 화면 전체에 깔음). 캐릭터는 왼쪽 40% 안, 오른쪽은 비움.
# 컷인 대기 = 10 (2026-12-02 사용자 확정, 800×1323, 고친 곳 없음: 관이 처음부터 빨강 · 파랑 · 초록 · 노랑 · 보라, 안테나는 화면 오른쪽).
#   맨손(왼손)으로 수화기를 입 앞에, 장갑 낀 오른손은 머리 옆, 이를 드러내고 웃음. 허벅지 위에서 잘린 그림.
#   크기 1.0배 (다시 줄이지 않아 선이 그대로): 머리(정수리 ~ 턱) 약 375px로 마리엔(약 355px)과 거의 같음.
#   위치는 마리엔 대기와 얼굴 자리가 같게: 눈 가운데(원본 약 388, 338) → 화면 약 (348, 368). 아래 273px(반바지 아래쪽 · 다리)은 화면 밖.
# 컷인 시전 = 09 (2026-12-02 사용자 확정, 800×1323, 관 색만 고침 → fix_cutin_cast_tubes).
#   장갑 낀 오른손 검지를 머리 옆에서 하늘로, 맨손(왼손)으로 수화기를 입 앞에, 입을 벌리고 웃음.
#   크기 1.0배: 두 눈 사이가 대기와 같은 약 110px라 머리 크기가 같음. 눈 가운데(원본 약 424, 341) → 화면 약 (394, 368)로
#   눈 높이는 대기와 같고, 가로는 46px 오른쪽 (대기와 같은 자리에 두면 든 팔의 소매가 화면 왼쪽 끝에서 46px 잘려서 그림 왼쪽 끝을 화면 끝에 맞춤).
#   아래 270px(반바지 · 다리)은 화면 밖, 벨트의 관 5개는 화면 아래쪽에 보임.
# (파일, 게임 이름, 배율, 왼쪽 x, 위 y)
CUTINS = [
    ("10_cutin_idle.webp", "cutin_idle", 1.0, -40, 30),
    ("09_cutin_cast.png", "cutin_cast", 1.0, -30, 27),
]


def make_cutins():
    for file, name, scale, dx, dy in CUTINS:
        src = os.path.join(SEL, file)
        if not os.path.exists(src):
            print("없음:", file)
            continue
        im = Image.open(src).convert("RGBA")
        if scale != 1.0:
            im = im.resize((round(im.width * scale), round(im.height * scale)), Image.LANCZOS)
        can = Image.new("RGBA", (1920, 1080), (0, 0, 0, 0))
        can.alpha_composite(im, (max(0, dx), max(0, dy)), (max(0, -dx), max(0, -dy)))
        save(can, name)


# ── 00 기준 그림의 흰 테두리 지우기 (2026-12-02): 00(800×1323, 배경이 지워진 판)은 가장자리에 흰 테두리가 2 ~ 3px 남아 있어
# 어두운 화면에서 하얗게 뜸. 투명한 곳에서 안쪽으로 3px까지, 흰색(또는 반투명) 픽셀만 지움. 어두운 외곽선에서 멈추므로 살색은 안 깎임.
# 안테나 2개는 원본에서 가늘고 반투명해서 통째로 지워지므로 그 구역은 건드리지 않음.
MASTER = "00_master.webp"
ANTENNA_BOX = (555, 40, 690, 350)


def clean_master():
    import numpy as np
    from PIL import ImageFilter
    im = Image.open(os.path.join(SEL, MASTER)).convert("RGBA")
    a = np.array(im).astype(np.int32)
    r, g, b, al = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    mx, mn = np.maximum(np.maximum(r, g), b), np.minimum(np.minimum(r, g), b)
    fringe = ((mn > 205) & (mx - mn < 16)) | (al < 200)
    x0, y0, x1, y1 = ANTENNA_BOX
    fringe[y0:y1, x0:x1] = False
    clear = al < 40
    removed = np.zeros_like(clear)
    for _ in range(3):
        d = clear.copy()
        d[1:, :] |= clear[:-1, :]; d[:-1, :] |= clear[1:, :]; d[:, 1:] |= clear[:, :-1]; d[:, :-1] |= clear[:, 1:]
        new = d & ~clear & fringe
        removed |= new
        clear |= new
    a[..., 3] = np.where(removed, 0, al)
    out = Image.fromarray(a.astype(np.uint8), "RGBA")
    alpha = out.split()[-1]
    soft = np.array(alpha.filter(ImageFilter.GaussianBlur(0.6)))
    keep = np.array(alpha)
    edge = np.minimum(keep, soft)
    edge[y0:y1, x0:x1] = keep[y0:y1, x0:x1]
    out.putalpha(Image.fromarray(edge.astype(np.uint8), "L"))
    print("00 fringe: %d px removed" % int(removed.sum()))
    return out


# ── 소개 원화 (2026-12-02 사용자 요청: 00을 잘라 프로필로): 흰 테두리를 지운 00을 그림에 맞게 자르고 높이 1200, 둘레 6px 여백
# (카스틸 · 로제타 · 마리엔과 같은 방식). 원본 그림 높이 1254px → 0.947배.
PROFILE_H, PAD = 1200, 6


def make_profile(master):
    im = master.crop(master.split()[-1].getbbox())
    s = (PROFILE_H - PAD * 2) / im.height
    im = im.resize((round(im.width * s), PROFILE_H - PAD * 2), Image.LANCZOS)
    can = Image.new("RGBA", (im.width + PAD * 2, PROFILE_H), (0, 0, 0, 0))
    can.alpha_composite(im, (PAD, PAD))
    save(can, "profile")


# ── 얼굴 아이콘 (2026-12-02): 00의 얼굴을 256×256으로. 높은 포니테일과 낮은 양갈래(비대칭 양갈래)가 둘 다 들어오게
# 다른 캐릭터보다 조금 넓게 자름 (머리 폭 약 175px에 270px 상자, 거의 1:1이라 흐려지지 않음). 눈은 위에서 55%.
# icon_square = 어두운 올리브-라임 배경(테마색 #a6d93a 계열) 위 사각, icon_round = 같은 그림을 원으로 자름.
# 체력바 얼굴 띠는 icon_square의 위에서 41 ~ 66% 구간을 잘라 씀 (CharacterArt.FaceStrip) → 눈이 그 안에 들어옴.
EYES = (401, 240)      # 00에서 두 눈 가운데
ICON_BOX = 270
ICON_EYE_Y = 0.55


def icon_background(size):
    from PIL import ImageDraw, ImageFilter
    bg = Image.new("RGB", (size, size), (20, 28, 10))
    glow = Image.new("L", (size, size), 0)
    ImageDraw.Draw(glow).ellipse([size * 0.1, size * 0.05, size * 0.9, size * 0.85], fill=255)
    glow = glow.filter(ImageFilter.GaussianBlur(size * 0.18))
    bg.paste(Image.new("RGB", (size, size), (84, 108, 36)), (0, 0), glow)
    return bg


def make_icons(master):
    from PIL import ImageDraw
    x0 = EYES[0] - ICON_BOX // 2
    y0 = round(EYES[1] - ICON_BOX * ICON_EYE_Y)
    face = master.crop((x0, y0, x0 + ICON_BOX, y0 + ICON_BOX)).resize((256, 256), Image.LANCZOS)
    square = icon_background(256).convert("RGBA")
    square.alpha_composite(face)
    square = square.convert("RGB")
    mask = Image.new("L", (256 * 4, 256 * 4), 0)
    ImageDraw.Draw(mask).ellipse([0, 0, 256 * 4 - 1, 256 * 4 - 1], fill=255)
    mask = mask.resize((256, 256), Image.LANCZOS)
    rnd = square.convert("RGBA")
    rnd.putalpha(mask)
    for img, name in ((square, "icon_square"), (rnd, "icon_round")):
        p = os.path.join(OUT, "colstin_" + name + ".png")
        img.save(p)
        shutil.copyfile(p, os.path.join(GAME, name + ".png"))
        print(name, img.size)


# ── 카드 원화: 1400×2000 (0.7). PixAI 3:4 그림은 좌우를, 2:3 그림은 위아래를 잘라 0.7로 맞춤 (마리엔 · 카스틸과 같은 방식).
# crop = 남는 폭(또는 높이) 중 왼쪽(또는 위)에서 자를 비율 (나머지는 오른쪽 · 아래에서)
CARDS = [
    # 신호 교신 (2026-12-02, 5차 프롬프트에서 사용자가 고른 그림 1152×1744, 고친 곳 없음: 관이 처음부터 빨강 · 파랑 · 초록 · 노랑 · 보라).
    # 2:3이라 98px을 위 15% · 아래 85%로 나눠 자름 (위는 포니테일 끝이 가까워서 조금만, 아래는 반바지라 잘려도 됨)
    ("11_card_k_signal.webp", "k_signal", 0.15),
    # 전파 증폭 · 대량 발주 · 우회 통신 (2026-12-03, 5차 프롬프트에서 사용자가 고른 그림 832×1260, 고친 곳 없음: 셋 다 관이 빨강 · 파랑 · 초록 · 노랑 · 보라).
    # 2:3이라 71px을 잘라 832×1189로 맞춘 뒤 1400×2000으로 키움 (1.68배).
    # 전파 증폭: 머리 위의 다이얼 고리가 위 끝에 붙어 있어서 아래(반바지)만 자름
    ("12_card_k_amp.webp", "k_amp", 0.0),
    # 대량 발주: 위는 띠지뿐이고 아래는 반바지 밑단이라 위 30% · 아래 70%
    ("13_card_k_order.webp", "k_order", 0.3),
    # 우회 통신: 포니테일 끝과 안테나 구슬이 위 끝에 가까워서 위 15% · 아래 85%
    ("14_card_k_bypass.webp", "k_bypass", 0.15),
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
        p = os.path.join(OUT, "colstin_card_" + card_id + ".png")
        im.save(p)
        shutil.copyfile(p, os.path.join(GAME, "card_" + card_id + ".png"))
        print("card_" + card_id, im.size)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    fix_idle_tubes()
    fix_cast_tubes()
    fix_cutin_cast_tubes()
    make_sd()
    make_cutins()
    master = clean_master()
    make_profile(master)
    make_icons(master)
    make_cards()
