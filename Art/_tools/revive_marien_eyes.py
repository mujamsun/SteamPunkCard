# 마리엔 눈 살리기 (2026-11-30): PixAI 결과의 눈이 생기 없는 회색(색이 거의 빠진 옅은 회녹색)으로 나왔을 때,
# 선과 모양은 그대로 두고 눈동자에 색을 입힘. 대기(04) · 기준 그림(00)의 눈을 흉내 냄:
#   눈동자 = 맑은 민트(#a2e8c8 ~ #c4f6da), 동공 = 짙은 회녹색, 눈동자 위쪽은 눈꺼풀 그늘로 살짝 어둡게, 흰 안광 없음.
# (반대로 진한 연두 + 안광으로 나온 눈은 fix_marien_eyes.py)
# 실행: python Art/_tools/revive_marien_eyes.py <원본> <결과.png> <cx,cy,rx,ry> [...]
#   눈마다 눈동자를 감싸는 타원 (원본 픽셀). 타원 안에서 "초록 기운이 있는" 픽셀만 바꿈 (흰자는 푸른빛 · 살색이라 빠짐).
import sys
import numpy as np
from PIL import Image
from fix_marien_eyes import hsv, smooth, blur

# 원래 밝기(V) → 입힐 색. 원본에서 동공은 0.82 안팎, 눈동자는 0.94 ~ 1.0
STOPS = [(0.00, (0x24, 0x30, 0x2a)), (0.60, (0x3f, 0x52, 0x48)), (0.78, (0x55, 0x76, 0x66)), (0.85, (0x6a, 0x93, 0x80)),
         (0.905, (0x86, 0xdc, 0xb6)), (0.96, (0xa2, 0xe8, 0xc8)), (1.00, (0xc4, 0xf6, 0xda))]


def gradient(v):
    out = np.zeros(v.shape + (3,))
    xs = [s[0] for s in STOPS]
    for k in range(3):
        out[..., k] = np.interp(v, xs, [s[1][k] for s in STOPS])
    return out


def revive(im, ell):
    cx, cy, rx, ry = ell[:4]
    top = ell[4] if len(ell) > 4 else None
    pad = 4
    x0, y0, x1, y1 = cx - rx - pad, cy - ry - pad, cx + rx + pad + 1, cy + ry + pad + 1
    a = np.asarray(im).astype(float)
    reg = a[y0:y1, x0:x1, :3] / 255.0
    h, s, v = hsv(reg)
    yy, xx = np.mgrid[y0:y1, x0:x1]
    d = np.sqrt(((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2)
    inside = 1 - smooth(d, 0.92, 1.06)                      # 타원 안 (가장자리는 부드럽게)
    if top is not None:
        inside = inside * smooth(yy.astype(float), top - 1.0, top + 1.5)  # top 위는 건드리지 않음
    # 윗눈꺼풀 선(짙은 선) 위로는 색이 번지지 않게: 세로줄마다 눈 가운데에서 위로 올라가다 짙은 선을 만나면 그 위는 뺌
    mid = cy - y0
    lid_row = np.full(v.shape[1], -1.0)
    for col in range(v.shape[1]):
        dark = np.where(v[:mid, col] < 0.45)[0]
        if len(dark):
            lid_row[col] = dark.max()
    # 선이 옅어서 못 찾은 세로줄 · 튀는 줄은 옆 줄들의 가운데값으로 (눈꺼풀 선은 매끈한 곡선)
    fixed = lid_row.copy()
    for col in range(len(lid_row)):
        near_rows = lid_row[max(0, col - 4):col + 5]
        near_rows = near_rows[near_rows >= 0]
        if len(near_rows):
            fixed[col] = max(lid_row[col], np.median(near_rows))
    rows = np.arange(v.shape[0])[:, None]
    below_lid = smooth(rows - fixed[None, :], 0.5, 2.5)
    inside = inside * below_lid
    green = smooth(h, 65, 82) * (1 - smooth(h, 150, 168)) * smooth(s, 0.025, 0.055)  # 초록 기운 (흰자 · 살색 제외)
    line = 1 - smooth(v, 0.45, 0.62)                         # 짙은 선은 그대로
    w = inside * green * (1 - line)
    w = np.maximum(w, blur(w, 1) * inside * (1 - line) * (v > 0.6))  # 눈동자 안의 색 없는 작은 틈을 메움
    lid = 1 - 0.07 * np.clip((cy - yy) / ry, 0, 1)           # 위쪽은 눈꺼풀 그늘
    target = gradient(v * lid) / 255.0
    out = reg * (1 - w[..., None]) + target * w[..., None]
    a[y0:y1, x0:x1, :3] = out * 255.0
    return Image.fromarray(a.round().clip(0, 255).astype("uint8"), im.mode), int((w > 0.5).sum())


if __name__ == "__main__":
    src, dst = sys.argv[1], sys.argv[2]
    im = Image.open(src)
    im = im.convert("RGBA" if "A" in im.getbands() else "RGB")
    for arg in sys.argv[3:]:
        ell = tuple(int(n) for n in arg.split(","))
        im, n = revive(im, ell)
        print("눈 타원", ell, "색을 입힌 픽셀", n)
    im.save(dst)
