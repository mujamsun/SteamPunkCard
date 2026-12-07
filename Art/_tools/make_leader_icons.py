# 리더 스킬 버튼의 머리 그림 만들기 (2026-12-03 사용자 요청: 필살기가 리더 스킬이 될 때 버튼에 필살기 카드 원화의 머리를 넣기)
# 실행: python Art/_tools/make_leader_icons.py  (Pillow 필요. 카드 원화를 먼저 만든 뒤에 실행)
# 읽는 것: MakeADeakGame/Assets/Resources/Characters/<폴더>/card_<필살기 id>.png (1400×2000)
# 결과: Art/Characters/<폴더>/export/<이름>_icon_leader.png → MakeADeakGame/Assets/Resources/Characters/<폴더>/icon_leader.png
#   256×256, 원으로 자른 투명 PNG (카드 배경이 그대로 들어감). 게임은 CharacterArt.IconLeader로 불러 리더 스킬 버튼 안에 넣음.
#   이 파일이 없는 캐릭터는 버튼이 예전 그대로(캐릭터 색 원)임.
import os, shutil
from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
GAME = os.path.join(ROOT, "MakeADeakGame", "Assets", "Resources", "Characters")
ART = os.path.join(ROOT, "Art", "Characters")
SIZE = 256

# (폴더, 필살기 카드 id, 상자 가운데 x, y, 상자 한 변) — 1400×2000 카드 원화의 픽셀 좌표.
# 상자는 얼굴이 가운데에 오고 머리카락 · 모자가 원 안에 들어오는 크기. 카드 원화를 바꾸면 여기 숫자도 다시 맞춤.
ICONS = [
    ("Rosetta", "r_overclock", 540, 330, 560),   # 오버클럭 증기관: 모자 ~ 턱
    ("Marien", "m_kit", 500, 390, 580),          # 긴급 의료보급
    ("Castil", "c_cannon", 420, 190, 380),       # 전탄 발사: 멀리서 잡은 그림이라 머리가 작음 (380px → 256px)
    ("Colstin", "k_bypass", 720, 510, 700),      # 우회 통신: 높은 포니테일 끝과 헤드셋 밴드 위쪽은 원 밖으로 나감
]


def make(folder, card_id, cx, cy, box):
    src = os.path.join(GAME, folder, "card_" + card_id + ".png")
    if not os.path.exists(src):
        print("없음:", src)
        return
    im = Image.open(src).convert("RGB")
    x0 = min(max(0, cx - box // 2), im.width - box)
    y0 = min(max(0, cy - box // 2), im.height - box)
    face = im.crop((x0, y0, x0 + box, y0 + box)).resize((SIZE, SIZE), Image.LANCZOS).convert("RGBA")
    mask = Image.new("L", (SIZE * 4, SIZE * 4), 0)
    ImageDraw.Draw(mask).ellipse([0, 0, SIZE * 4 - 1, SIZE * 4 - 1], fill=255)
    face.putalpha(mask.resize((SIZE, SIZE), Image.LANCZOS))
    out_dir = os.path.join(ART, folder, "export")
    os.makedirs(out_dir, exist_ok=True)
    p = os.path.join(out_dir, folder.lower() + "_icon_leader.png")
    face.save(p)
    shutil.copyfile(p, os.path.join(GAME, folder, "icon_leader.png"))
    print(folder, "icon_leader", face.size, "box", (x0, y0, x0 + box, y0 + box))


if __name__ == "__main__":
    for row in ICONS:
        make(*row)
