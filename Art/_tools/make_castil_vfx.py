# 카스틸 이펙트 그림 만들기 (2026-11-28, Docs/Art/카스틸_아트.md)
# 실행: python Art/_tools/make_castil_vfx.py  (Pillow 필요)
# 흰색 + 투명 배경으로 그림 (코드가 테마색으로 물들임). 탄피만 황동색 그대로.
# 결과: Art/Characters/Castil/export/vfx/castil_*.png  →  MakeADeakGame/Assets/Resources/Characters/Castil/fx_*.png 로 복사
# 증기(fx_steam_1~3)는 마리엔 것(가장자리 지운 버전)을 그대로 복사 (2026-11-29부터 화약 연기 색으로 물들여 씀)
import math, os, random, shutil
from PIL import Image, ImageDraw, ImageFilter, ImageChops

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Art", "Characters", "Castil", "export", "vfx")
GAME = os.path.join(ROOT, "MakeADeakGame", "Assets", "Resources", "Characters", "Castil")
MARIEN = os.path.join(ROOT, "MakeADeakGame", "Assets", "Resources", "Characters", "Marien")
os.makedirs(OUT, exist_ok=True)
os.makedirs(GAME, exist_ok=True)
random.seed(7)


def blank(w, h):
    return Image.new("L", (w, h), 0)


def glowify(mask, blurs=((0, 1.0), (6, 0.8), (18, 0.55))):
    """흰 심 + 번진 빛. mask(L)를 여러 반경으로 흐리게 해서 더함 → 알파"""
    acc = Image.new("L", mask.size, 0)
    for r, k in blurs:
        m = mask.filter(ImageFilter.GaussianBlur(r)) if r > 0 else mask
        m = m.point(lambda v, k=k: min(255, int(v * k)))
        acc = ImageChops.lighter(acc, m)
    return acc


def white(alpha):
    img = Image.new("RGBA", alpha.size, (255, 255, 255, 0))
    img.putalpha(alpha)
    return img


def save(img, name):
    p = os.path.join(OUT, "castil_" + name + ".png")
    img.save(p, optimize=True)
    shutil.copyfile(p, os.path.join(GAME, "fx_" + name + ".png"))


def muzzle_flash():
    S = 512
    m = blank(S, S)
    d = ImageDraw.Draw(m)
    c = S / 2
    # 오른쪽(발사 방향)으로 긴 별
    spikes = [(0, 250, 34), (180, 70, 22), (35, 130, 20), (-35, 130, 20), (90, 90, 16), (-90, 90, 16), (145, 70, 14), (-145, 70, 14)]
    for ang, length, width in spikes:
        a = math.radians(ang)
        tip = (c + math.cos(a) * length, c - math.sin(a) * length)
        n = (-math.sin(a), -math.cos(a))
        b1 = (c + n[0] * width, c + n[1] * width)
        b2 = (c - n[0] * width, c - n[1] * width)
        d.polygon([b1, tip, b2], fill=255)
    d.ellipse([c - 46, c - 46, c + 46, c + 46], fill=255)
    save(white(glowify(m, ((0, 1.0), (5, 0.9), (16, 0.6), (40, 0.35)))), "muzzle_flash")


def tracer():
    W, H = 512, 64
    m = blank(W, H)
    px = m.load()
    for x in range(W):
        k = (x / (W - 1)) ** 1.6
        half = 3 + 9 * k
        for y in range(H):
            dy = abs(y - H / 2)
            if dy <= half:
                v = k * (1 - (dy / (half + 0.01)) ** 2)
                px[x, y] = int(255 * min(1, v * 1.3))
    save(white(glowify(m, ((0, 1.0), (3, 0.8), (8, 0.5)))), "tracer")


def shell_casing():
    S = 128
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # 세워진 탄피: 몸통(황동) + 아래 테 + 위 입구
    body = (200, 150, 62, 255)
    dark = (130, 92, 34, 255)
    light = (255, 226, 150, 255)
    d.rounded_rectangle([44, 30, 84, 104], radius=6, fill=body)
    d.rectangle([40, 96, 88, 108], fill=dark)
    d.ellipse([44, 22, 84, 38], fill=dark)
    d.rectangle([50, 34, 56, 98], fill=light)
    img = img.filter(ImageFilter.GaussianBlur(0.6))
    save(img, "shell_casing")


def zigzag(d, x0, y0, x1, y1, segs, jitter, width, fill=255):
    pts = [(x0, y0)]
    for i in range(1, segs):
        t = i / segs
        pts.append((x0 + (x1 - x0) * t + random.uniform(-jitter * 0.3, jitter * 0.3), y0 + (y1 - y0) * t + random.uniform(-jitter, jitter)))
    pts.append((x1, y1))
    d.line(pts, fill=fill, width=width, joint="curve")
    return pts


def arcs():
    for i in range(1, 4):
        W, H = 512, 96
        m = blank(W, H)
        d = ImageDraw.Draw(m)
        pts = zigzag(d, 4, H / 2, W - 4, H / 2, 9 + i * 2, 26, 4)
        # 곁가지 2개
        for _ in range(2):
            j = random.randint(2, len(pts) - 3)
            x, y = pts[j]
            zigzag(d, x, y, x + random.uniform(50, 110), y + random.choice([-1, 1]) * random.uniform(14, 30), 4, 8, 2)
        save(white(glowify(m, ((0, 1.0), (3, 0.85), (9, 0.5)))), "arc_%d" % i)


def shock_orb():
    S = 256
    m = blank(S, S)
    d = ImageDraw.Draw(m)
    c = S / 2
    for r in range(56, 0, -2):
        v = int(255 * (1 - r / 56) ** 0.6)
        d.ellipse([c - r, c - r, c + r, c + r], fill=v)
    for k in range(7):
        a = random.uniform(0, math.tau)
        zigzag(d, c + math.cos(a) * 30, c + math.sin(a) * 30, c + math.cos(a) * 112, c + math.sin(a) * 112, 5, 10, 3)
    save(white(glowify(m, ((0, 1.0), (4, 0.8), (14, 0.5)))), "shock_orb")


def explosion():
    S = 512
    m = blank(S, S)
    d = ImageDraw.Draw(m)
    c = S / 2
    for _ in range(26):
        a = random.uniform(0, math.tau)
        r = random.uniform(0, 120)
        rr = random.uniform(50, 105)
        x, y = c + math.cos(a) * r, c + math.sin(a) * r
        d.ellipse([x - rr, y - rr, x + rr, y + rr], fill=random.randint(150, 230))
    m = m.filter(ImageFilter.GaussianBlur(10))
    core = blank(S, S)
    ImageDraw.Draw(core).ellipse([c - 90, c - 90, c + 90, c + 90], fill=255)
    core = core.filter(ImageFilter.GaussianBlur(30))
    m = ImageChops.lighter(m, core)
    # 가장자리를 부드럽게 0으로
    fade = blank(S, S)
    fd = ImageDraw.Draw(fade)
    for r in range(250, 0, -4):
        fd.ellipse([c - r, c - r, c + r, c + r], fill=int(255 * min(1, (250 - r) / 60)))
    m = ImageChops.multiply(m, fade)
    save(white(m), "explosion")


def impact_ring():
    S = 256
    m = blank(S, S)
    d = ImageDraw.Draw(m)
    c = S / 2
    d.ellipse([c - 70, c - 70, c + 70, c + 70], outline=255, width=6)
    for k in range(12):
        a = k * math.tau / 12 + random.uniform(-0.1, 0.1)
        r0, r1 = 82, 82 + random.uniform(20, 40)
        d.line([(c + math.cos(a) * r0, c + math.sin(a) * r0), (c + math.cos(a) * r1, c + math.sin(a) * r1)], fill=255, width=4)
    save(white(glowify(m, ((0, 1.0), (3, 0.8), (10, 0.45)))), "impact_ring")


def shockwave():
    W, H = 512, 256
    m = blank(W, H)
    px = m.load()
    for x in range(W):
        k = x / (W - 1)
        half = 10 + 110 * k ** 0.8
        for y in range(H):
            dy = abs(y - H / 2)
            if dy < half:
                edge = 1 - dy / half
                front = math.exp(-((1 - k) * 6) ** 2) * 0.9  # 앞쪽 끝이 밝음
                v = (0.35 + 0.65 * front) * edge ** 0.5 * (0.4 + 0.6 * k)
                px[x, y] = int(255 * min(1, v))
    m = m.filter(ImageFilter.GaussianBlur(4))
    fade = Image.linear_gradient("L").rotate(90).resize((W, H))  # 왼쪽 0 → 오른쪽 255
    fade = fade.point(lambda v: min(255, v * 3))
    m = ImageChops.multiply(m, fade)
    save(white(m), "shockwave")


def gear_sigil():
    S = 512
    m = blank(S, S)
    d = ImageDraw.Draw(m)
    c = S / 2
    teeth, R, r = 16, 230, 196
    pts = []
    for i in range(teeth * 2):
        a0 = i * math.pi / teeth
        rad = R if i % 2 == 0 else r
        for t in (-0.32, 0.32):
            a = a0 + t * math.pi / teeth
            pts.append((c + math.cos(a) * rad, c + math.sin(a) * rad))
    d.polygon(pts, outline=255, width=8)
    d.ellipse([c - 150, c - 150, c + 150, c + 150], outline=255, width=6)
    d.ellipse([c - 60, c - 60, c + 60, c + 60], outline=255, width=8)
    for k in range(6):
        a = k * math.tau / 6
        d.line([(c + math.cos(a) * 60, c + math.sin(a) * 60), (c + math.cos(a) * 150, c + math.sin(a) * 150)], fill=255, width=6)
    for k in range(24):
        a = k * math.tau / 24
        d.line([(c + math.cos(a) * 160, c + math.sin(a) * 160), (c + math.cos(a) * 178, c + math.sin(a) * 178)], fill=255, width=4)
    save(white(glowify(m, ((0, 1.0), (4, 0.7), (12, 0.4)))), "gear_sigil")


def compress_ring():
    S = 256
    m = blank(S, S)
    d = ImageDraw.Draw(m)
    c = S / 2
    d.ellipse([c - 100, c - 100, c + 100, c + 100], outline=255, width=7)
    for k in range(8):  # 안쪽을 가리키는 화살촉
        a = k * math.tau / 8
        tip = (c + math.cos(a) * 70, c + math.sin(a) * 70)
        n = (-math.sin(a), math.cos(a))
        b = (c + math.cos(a) * 92, c + math.sin(a) * 92)
        d.polygon([tip, (b[0] + n[0] * 12, b[1] + n[1] * 12), (b[0] - n[0] * 12, b[1] - n[1] * 12)], fill=255)
    save(white(glowify(m, ((0, 1.0), (3, 0.8), (9, 0.45)))), "compress_ring")


def ember():
    S = 64
    m = blank(S, S)
    d = ImageDraw.Draw(m)
    d.ellipse([24, 24, 40, 40], fill=255)
    save(white(glowify(m, ((0, 1.0), (4, 0.8), (10, 0.5)))), "ember")


def gauge_cell():
    W, H = 64, 96
    m = blank(W, H)
    d = ImageDraw.Draw(m)
    d.rounded_rectangle([14, 10, 50, 86], radius=9, fill=230)
    d.rounded_rectangle([20, 16, 30, 80], radius=4, fill=255)  # 윗빛
    save(white(glowify(m, ((0, 1.0), (3, 0.6)))), "gauge_cell")


def warhead():
    S = 128
    m = blank(S, S)
    d = ImageDraw.Draw(m)
    # 오른쪽을 향한 탄두
    d.rectangle([20, 46, 70, 82], fill=220)
    d.pieslice([40, 46, 112, 82], -90, 90, fill=255)
    d.rectangle([14, 42, 24, 86], fill=255)
    save(white(glowify(m, ((0, 1.0), (3, 0.7), (8, 0.4)))), "warhead")


def reticle():
    """약점 저격 조준경: 원 + 안쪽으로 비운 십자 눈금 4개 + 가운데 점 (2026-11-29)"""
    S = 256
    m = blank(S, S)
    d = ImageDraw.Draw(m)
    c = S / 2
    d.ellipse([c - 82, c - 82, c + 82, c + 82], outline=255, width=6)
    d.ellipse([c - 44, c - 44, c + 44, c + 44], outline=180, width=3)
    for k in range(4):
        a = k * math.pi / 2
        d.line([(c + math.cos(a) * 24, c + math.sin(a) * 24), (c + math.cos(a) * 112, c + math.sin(a) * 112)], fill=255, width=5)
    d.ellipse([c - 5, c - 5, c + 5, c + 5], fill=255)
    save(white(glowify(m, ((0, 1.0), (3, 0.8), (9, 0.45)))), "reticle")


def shell_ring():
    """포신 예열 발밑 문양: 바깥을 향해 둥글게 놓인 탄 12발 + 안쪽 원 2개 (2026-11-29, 톱니 문양 대신)"""
    S = 512
    m = blank(S, S)
    d = ImageDraw.Draw(m)
    c = S / 2
    d.ellipse([c - 150, c - 150, c + 150, c + 150], outline=255, width=6)
    d.ellipse([c - 120, c - 120, c + 120, c + 120], outline=200, width=3)
    for k in range(12):
        a = k * math.tau / 12
        ux, uy = math.cos(a), math.sin(a)
        nx, ny = -uy, ux
        def pt(r, w):
            return (c + ux * r + nx * w, c + uy * r + ny * w)
        # 탄피 몸통 (r 168~218) + 둥근 탄두 (r 218~240)
        d.polygon([pt(168, -15), pt(218, -15), pt(218, 15), pt(168, 15)], fill=255)
        d.polygon([pt(218, -15), pt(232, -10), pt(240, 0), pt(232, 10), pt(218, 15)], fill=220)
        d.polygon([pt(164, -18), pt(172, -18), pt(172, 18), pt(164, 18)], fill=255)
    save(white(glowify(m, ((0, 1.0), (4, 0.7), (12, 0.4)))), "shell_ring")


def steam():
    for i in range(1, 4):
        src = os.path.join(MARIEN, "fx_steam_%d.png" % i)
        if os.path.exists(src):
            shutil.copyfile(src, os.path.join(OUT, "castil_steam_%d.png" % i))
            shutil.copyfile(src, os.path.join(GAME, "fx_steam_%d.png" % i))


# 2026-11-29: 일반 사수로 바꾸면서 arcs · shock_orb · shockwave · gear_sigil은 게임에서 안 씀 (함수는 기록용으로 남김)
for f in (muzzle_flash, tracer, shell_casing, explosion, impact_ring, compress_ring, ember, gauge_cell, warhead, reticle, shell_ring, steam):
    f()
print("done:", sorted(os.listdir(GAME)))
