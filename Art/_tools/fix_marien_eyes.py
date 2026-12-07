# 마리엔 눈 고치기 (2026-11-30): PixAI 결과의 눈동자가 진한 연두 + 흰 안광으로 나올 때, 선은 그대로 두고
# 눈동자 색만 기준 그림(00)처럼 바꿈: 옅은 파스텔 민트(#a2e8c8 ~ #cffadc) + 탁한 회녹색 동공(#7f9284), 안광 없음.
# 실행: python Art/_tools/fix_marien_eyes.py <원본> <결과.png> <왼눈 x0,y0,x1,y1> <오른눈 x0,y0,x1,y1>
#   눈 상자는 눈동자를 넉넉히 감싸는 사각형 (원본 픽셀). 상자 안의 "연두 ~ 초록이고 채도가 있는" 픽셀만 바꿈.
import sys
import numpy as np
from PIL import Image

# 밝기(HSV의 V) → 바꿀 색. 어두운 쪽은 외곽선에 가까운 짙은 회녹색, 중간은 동공 색, 밝은 쪽은 눈동자 색
STOPS = [(0.00, (0x2e, 0x38, 0x33)), (0.40, (0x5f, 0x72, 0x67)), (0.62, (0x7f, 0x92, 0x84)),
         (0.80, (0xa2, 0xe8, 0xc8)), (1.00, (0xcf, 0xfa, 0xdc))]


def smooth(a, lo, hi):
    x = np.clip((a - lo) / (hi - lo), 0, 1)
    return x * x * (3 - 2 * x)


def hsv(rgb):
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    mx, mn = rgb.max(-1), rgb.min(-1)
    d = mx - mn
    h = np.zeros_like(mx)
    m = d > 1e-6
    rc = np.where(m, (mx - r) / np.where(m, d, 1), 0)
    gc = np.where(m, (mx - g) / np.where(m, d, 1), 0)
    bc = np.where(m, (mx - b) / np.where(m, d, 1), 0)
    h = np.where(mx == r, bc - gc, np.where(mx == g, 2 + rc - bc, 4 + gc - rc))
    h = (h / 6.0) % 1.0 * 360
    s = np.where(mx > 1e-6, d / np.where(mx > 1e-6, mx, 1), 0)
    return h, s, mx


def gradient(v):
    out = np.zeros(v.shape + (3,))
    xs = [s[0] for s in STOPS]
    for k in range(3):
        out[..., k] = np.interp(v, xs, [s[1][k] for s in STOPS])
    return out


def small_islands(barrier, limit):
    """barrier(눈동자 + 짙은 선)에 둘러싸인 작은 빈 곳들 (limit 픽셀 이하). 안광 자리"""
    h, w = barrier.shape
    label = np.zeros((h, w), int)
    out = np.zeros((h, w), bool)
    n = 0
    for sy in range(h):
        for sx in range(w):
            if barrier[sy, sx] or label[sy, sx]:
                continue
            n += 1
            stack, cells, edge = [(sy, sx)], [], False
            while stack:
                y, x = stack.pop()
                if y < 0 or x < 0 or y >= h or x >= w:
                    edge = True
                    continue
                if barrier[y, x] or label[y, x]:
                    continue
                label[y, x] = n
                cells.append((y, x))
                stack += [(y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)]
            if not edge and len(cells) <= limit:
                for y, x in cells:
                    out[y, x] = True
    return out


def blur(a, r=1):
    """작은 상자 흐림 (눈동자 얼룩을 고르게)"""
    pad = np.pad(a, r, mode="edge")
    acc = np.zeros_like(a)
    for dy in range(2 * r + 1):
        for dx in range(2 * r + 1):
            acc += pad[dy:dy + a.shape[0], dx:dx + a.shape[1]]
    return acc / (2 * r + 1) ** 2


def largest_blob(mask):
    """가장 큰 이어진 덩어리 (4방향). 눈 상자 안에서는 눈동자"""
    h, w = mask.shape
    seen = np.zeros((h, w), bool)
    best = []
    for sy in range(h):
        for sx in range(w):
            if not mask[sy, sx] or seen[sy, sx]:
                continue
            stack, cells = [(sy, sx)], []
            while stack:
                y, x = stack.pop()
                if y < 0 or x < 0 or y >= h or x >= w or seen[y, x] or not mask[y, x]:
                    continue
                seen[y, x] = True
                cells.append((y, x))
                stack += [(y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)]
            if len(cells) > len(best):
                best = cells
    out = np.zeros((h, w), bool)
    for y, x in best:
        out[y, x] = True
    return out


def fix(im, box):
    x0, y0, x1, y1 = box
    a = np.asarray(im).astype(float)
    reg = a[y0:y1, x0:x1, :3] / 255.0
    h, s, v = hsv(reg)
    # 노랑 ~ 연두 ~ 초록 (머리카락의 민트 그림자는 색상 150° 위쪽이라 빠지고, 살색 · 홍조는 40° 아래라 빠짐)
    green = smooth(h, 38, 55) * (1 - smooth(h, 138, 152)) * smooth(s, 0.08, 0.20)
    # 눈동자 = "진한 초록이거나 아주 밝은 연두"의 가장 큰 덩어리와 그 둘레 2픽셀.
    # 눈꺼풀 아래 그늘은 채도도 낮고 밝기도 중간(회녹색)이라 여기서 빠지고, 아래에서 회색으로 따로 바뀜
    blob = largest_blob((green > 0.5) & ((s > 0.33) | (v > 0.86)) & (v > 0.3))
    near = blur(blob.astype(float), 2) > 0.02
    iris = green * near
    shade = green * (1 - near)
    # 안광: 초록(눈동자 · 그 둘레의 중간 톤)과 짙은 선에 둘러싸인 작은 밝은 점 → 눈동자로 취급. 흰자는 살색과 이어져 있어서 안 걸림
    anygreen = (green > 0.35).astype(float)
    glint = small_islands((green > 0.35) | (v < 0.5), 80) & (v > 0.6) & (blur(anygreen, 3) > 0.3)
    iris = np.maximum(iris, glint.astype(float))
    # 눈동자 안의 작은 밝은 점(연두빛 안광)도 같이 지움: 80픽셀 이하의 밝은 섬 (눈동자의 밝은 면은 수백 픽셀)
    spark = small_islands(~((iris > 0.5) & (v > 0.85)), 80)
    dots = glint | spark
    # 점은 둘레 눈동자의 밝기로 덮음 (밝게 메우면 색만 바뀐 안광으로 남음)
    keep = ((green > 0.35) & ~dots).astype(float)
    around = blur(v * keep, 3) / np.maximum(blur(keep, 3), 1e-6)
    vv = np.where(dots, around, v)
    vv = 0.5 * vv + 0.5 * blur(vv, 1)                        # 얼룩을 살짝 고르게
    out = reg * (1 - iris[..., None]) + gradient(vv) / 255.0 * iris[..., None]
    gray = np.stack([v * 0.92, v * 0.96, v * 0.94], -1)     # 그늘은 기준 그림처럼 옅은 회색으로
    out = out * (1 - shade[..., None]) + gray * shade[..., None]
    a[y0:y1, x0:x1, :3] = out * 255.0
    return Image.fromarray(a.round().clip(0, 255).astype("uint8"), im.mode), int(blob.sum()), int(dots.sum())


if __name__ == "__main__":
    src, dst = sys.argv[1], sys.argv[2]
    im = Image.open(src).convert("RGBA")
    for arg in sys.argv[3:]:
        box = tuple(int(n) for n in arg.split(","))
        im, n, k = fix(im, box)
        print("눈 상자", box, "바꾼 픽셀", n, "메운 안광", k)
    im.save(dst)
