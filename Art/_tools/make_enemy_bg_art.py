# -*- coding: utf-8 -*-
"""적 그림 · 배경 그림을 게임용으로 다듬어 Resources에 넣음 (2026-12-04).

  python Art/_tools/make_enemy_bg_art.py

- Art/Enemies/raw/<이름>.png  (AI가 뽑은 투명 PNG, 여백 있음)
    → 투명 여백을 잘라내고 긴 변 768로 줄여 MakeADeakGame/Assets/Resources/Enemies/<이름>.png
- Art/Backgrounds/raw/<이름>.png (가로 그림)
    → 폭 1920으로 줄여 MakeADeakGame/Assets/Resources/Backgrounds/<이름>.jpg
    + 그림마다 땅이 시작되는 높이를 재서 Resources/Backgrounds/horizons.txt
이름은 Docs/Art/적_배경_AI주문서.md의 "파일" 칸. 게임에서는 EnemyArt.cs가 불러옴.
"""
import os
import sys
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
RES = os.path.join(ROOT, "MakeADeakGame", "Assets", "Resources")
ENEMY_LONG = 768     # 적 그림의 긴 변 (화면에서 보스도 400px 안팎)
ALPHA_MIN = 12       # 이보다 옅은 픽셀은 여백으로 봄
PAD = 6


def enemies():
    src = os.path.join(ROOT, "Art", "Enemies", "raw")
    dst = os.path.join(RES, "Enemies")
    os.makedirs(dst, exist_ok=True)
    for f in sorted(os.listdir(src)):
        if not f.lower().endswith(".png"):
            continue
        im = Image.open(os.path.join(src, f)).convert("RGBA")
        alpha = im.getchannel("A").point(lambda a: 255 if a >= ALPHA_MIN else 0)
        box = alpha.getbbox()
        if box is None:
            print("  빈 그림, 건너뜀:", f)
            continue
        if box == (0, 0, im.width, im.height) and im.getpixel((2, 2))[3] > 200:
            print("  ⚠ 배경이 투명하지 않음 (그대로 넣음):", f)
        l, t, r, b = box
        box = (max(0, l - PAD), max(0, t - PAD), min(im.width, r + PAD), min(im.height, b + PAD))
        im = im.crop(box)
        k = ENEMY_LONG / max(im.size)
        if k < 1:
            im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
        im.save(os.path.join(dst, f), optimize=True)
        print("  적", f, im.size)


def backgrounds():
    src = os.path.join(ROOT, "Art", "Backgrounds", "raw")
    dst = os.path.join(RES, "Backgrounds")
    os.makedirs(dst, exist_ok=True)
    horizons = []
    for f in sorted(os.listdir(src)):
        if not f.lower().endswith((".png", ".jpg", ".webp")):
            continue
        im = Image.open(os.path.join(src, f)).convert("RGB")
        if im.width > 1920:
            im = im.resize((1920, round(im.height * 1920 / im.width)), Image.LANCZOS)
        out = os.path.splitext(f)[0] + ".jpg"
        im.save(os.path.join(dst, out), quality=88)
        horizons.append("%s=%.3f" % (os.path.splitext(f)[0], ground_start(im)))
        print("  배경", out, im.size, horizons[-1])
    # 전투 배경을 깔 때 땅이 시작되는 높이를 화면의 정해진 높이에 맞춤 (BattleView.BuildBackdrop). 그림마다 달라서 재어 둠
    with open(os.path.join(dst, "horizons.txt"), "w", encoding="utf-8", newline=chr(10)) as fp:
        fp.write(chr(10).join(horizons) + chr(10))


def ground_start(im):
    """그림에서 아래쪽의 빈 땅이 시작되는 높이 (위에서부터 0~1). 아래에서 위로 올라가며 가로 무늬가 처음 많아지는 줄"""
    g = im.convert("L").resize((384, 256))
    px = g.load()
    det = [sum(abs(px[x + 1, y] - px[x, y]) for x in range(383)) / 383.0 for y in range(256)]
    thr = max(1.2, sum(det[-40:]) / 40.0 * 2.5)
    y = 255
    while y > 6 and sum(det[y - 6:y]) / 6.0 <= thr:
        y -= 1
    return y / 256.0


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    enemies()
    backgrounds()
