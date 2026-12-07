# 로제타 PixAI 주문서 (웹 생성)

처음 만든 날: 2026-11-23 · 3차 개정: 2026-11-25 (머리핀 오른쪽 · 뒷모습 삭제 · 레퍼런스 없이 글로만 생성) · 4차 개정: 2026-11-26 (전투 그림을 SD 대신 일반 비율로, 전투 대기 = 00) · **11-27:** 전투 그림은 공격 · 스킬 · 피격만 (06 필살기 · 08 전투 불능 삭제, 필살기는 05 스킬 시전 그림을 씀). 남은 작업은 07 피격 + 카드 11~15
참고 자료: [캐릭터 아트 가이드](캐릭터_아트_가이드.md) · [로제타 아트 시트](로제타_아트.md) (예전 디자인 · 게임 연출 설명) · [예전 프롬프트](로제타_AI프롬프트.md)

## 이번 개정에서 바뀐 것

| 무엇 | 예전 | 지금 | 이유 |
|---|---|---|---|
| 머리핀 | 캐릭터의 왼쪽 앞머리 | **캐릭터의 오른쪽 앞머리** | 게임 그림은 전부 오른쪽을 봐요. 이 방향에서는 오른쪽 얼굴이 보는 사람 쪽이라, 핀이 오른쪽에 있어야 모든 그림에서 보여요. 기준 그림(00)은 핀만 옮겨 손으로 고쳤어요 |
| 레퍼런스 | Smart Reference에 image1 · image2 | **기본으로 넣지 않음** | 레퍼런스를 넣으면 손그림 느낌이 사라지고 그림체가 평범해졌어요 (11-24 뒷모습 시험). 글만으로 뽑은 00 · 02가 가장 좋았어요 |
| 스타일 문장 | 다듬은 버전 | **00을 실제로 뽑은 문장 그대로** | 잘 나온 문장을 바꾸면 그림체가 흔들려요 |
| 프롬프트 순서 | 스타일 → 캐릭터 → 포즈 → 구도 | **스타일 → 카메라·포즈 → 캐릭터 → 구도** | 방향 지시가 의상 묘사 뒤에 있으면 몸이 정면에 붙거나 허리가 꺾였어요 (11-24) |
| 01 뒷모습 | 컷인용 뒷모습 참고 그림 | **삭제** | 뒷모습은 등 디자인을 처음부터 지어내야 해서 가장 잘 깨졌어요. 컷인을 앞쪽 3/4로 바꿔서 필요 없어짐 |
| 09 · 10 컷인 | 3/4 뒷모습 | **오른쪽을 보는 3/4 앞모습, 허리 위** | 위와 같음 |
| 무기 | 황동 파이프 공구 2개 | **은색 몽키스패너 1개** (11-24부터) | 00 기준 그림의 디자인 |
| 전투 그림 04~08 | SD(치비, 약 4등신) | **일반 비율 (00과 같음)**, 대기는 00 그대로 | 11-26 사용자 결정 |
| 전투 동작 | 대기 · 스킬 · 필살기 · 피격 · 전투 불능 | **대기 · 공격 · 스킬 · 피격만.** 06 필살기 · 08 전투 불능 삭제 | 11-27 사용자 결정. 필살기(리더 카드 오버클럭 증기관)는 05 스킬 시전 그림을 1초 보여 주고, 쓰러지면 대기 그림을 어둡게 해요. 로제타는 피해를 주는 카드가 없어서 공격 그림도 필요 없어요 |

## 기준 그림

| 번호 | 파일 | 내용 | 상태 |
|---|---|---|---|
| 00 master | `Art/Characters/Rosetta/pixai/selected/00_master.png` (1104×1824, 약 3:5) | 정면 전신 · 오른손에 스패너 · 왼손은 비우고 어깨 높이로 듦. **머리핀을 오른쪽으로 옮긴 수정본** (`rosetta_00_master_clip_right.png`) | ✅ 2026-11-25 |
| 02 profile_white | `Art/Characters/Rosetta/pixai/selected/02_profile_white.webp` | 살짝 오른쪽을 보는 전신 · 스패너를 오른쪽 어깨에 걸침 · 왼손은 허리. 머리핀이 처음부터 오른쪽이라 그대로 확정 | ✅ 2026-11-25 |

> 00의 수정 전 원본(머리핀 왼쪽)은 `selected/00_master_original.png`로 이름을 바꿔 기록용으로만 두세요.
> 예전 기준 그림 `01_master_sheet.webp`(v3 시트)와 `00_base.webp`(ChatGPT)는 더 쓰지 않아요.

**상업 이용 기록**
- 생성: PixAI · Tsubaki.3 (라이브러리에서 확인)
- 배경 제거: 받은 파일 이름에 `MiriCanvas`가 있음 → **어떤 도구로 지웠는지 확인해서 적기**
- 00 머리핀 위치: 사람 편집 (원본 픽셀을 옮겨 붙임, 새로 생성하지 않음)
- Steam에는 AI 사전 생성 콘텐츠로 공개

## 디자인 요약 (00 기준)

좌우는 모두 **캐릭터 기준**이에요. 정면 그림에서 캐릭터의 오른쪽은 화면 왼쪽에 그려져요.

| 부위 | 내용 | 쪽 |
|---|---|---|
| 머리 | 턱선 길이의 짧은 단발, 살짝 웨이브, 스트로베리 블론드, 눈썹 바로 위까지 오는 앞머리 | |
| 머리핀 | 황동 이중 기어 핀 | **오른쪽** 앞머리 |
| 눈 | 생생한 초록, 겹겹의 하이라이트와 반짝이는 안광 | |
| 표정 | 차분하고 계산적인 반쯤 미소 | |
| 모자 | 갈색 가죽 뉴스보이 캡, 앞에 둥근 황동 고글 한 쌍 | |
| 상의 | 크림색 블라우스, 흰 뾰족 셔츠 깃, 초록 보석 브로치, 가는 갈색 리본, 앞판 주름과 레이스, 팔꿈치까지 걷은 퍼프 소매와 레이스 소맷단 | |
| 장갑 | 짙은 갈색 가죽 장갑, 넓은 버클 소맷부리 | |
| 가죽 | 갈색 서스펜더 하네스(황동 버클) + 언더버스트 코르셋(버클 끈 3줄) | |
| 벨트 | 넓은 갈색 벨트 하나 + 큰 황동 버클. 벨트에 매달린 기어 없음 | |
| 황동 통 3개 | 홀더에 꽂힌 작은 황동 통 | **오른쪽** 허리 |
| 기어 파우치 | 기어 문양이 찍힌 네모난 가죽 파우치 | **왼쪽** 허리 |
| 가터 | 양 허벅지 가운데에 띠 하나 + 부츠까지 세로 끈 하나. 허벅지에 다른 것 없음 | |
| 가터 기어 | 작은 황동 기어 (띠 바깥쪽) | **왼쪽** 허벅지 띠에만 |
| 부츠 | 광택 있는 갈색 끈 허벅지 부츠, 윗단을 접음, 맨 위 작은 리본, 발목에는 장식 없는 버클 끈, 낮고 두꺼운 굽 | |
| 부츠 기어 | 큰 황동 기어 (접은 윗단 바깥 앞쪽, 리본 바로 아래) | **왼쪽** 부츠에만 |
| 증기통 | 몸통 길이의 원통형 황동 탱크, 위로 휜 황동 파이프, 빨간 밸브 휠. 밸브는 어깨 높이로 귀보다 낮음 | **왼쪽** 등 |
| 무기 | 은색 강철 몽키스패너 1개 | **오른손** |

오른쪽을 보는 3/4 그림에서는 캐릭터의 **오른쪽(머리핀 · 황동 통 · 스패너 손)이 보는 사람 쪽**이에요. 왼쪽(파우치 · 가터 기어 · 부츠 기어 · 증기통)은 뒤로 돌아가서 덜 보이는 게 정상이에요.

## 크레딧

| 작업 | 비용 | 확인 |
|---|---|---|
| Tsubaki.3 Pro · 4장 | **7,700** | 2026-11-24 화면 |
| 리페인트 1회 | **4,000** | 2026-11-25 사용자 |
| Tsubaki.3 Flash · 4장 (시험용) | 약 2,200 | 리서치 기준, 버튼 숫자로 확인 |

- **Flash로 먼저 시험하고, 방향이 맞으면 Pro로 1번.** Flash 결과를 Pro로 "고퀄 변환"할 수는 없어요 (모드가 바뀌면 그림이 달라짐). Flash는 **자세 · 방향 · 구도 · 좌우 위치가 맞는지**만 보는 용도예요.
- 리페인트는 그 부분만 화질이 떨어져서 (11-25), **작은 수정은 그림 편집기로 직접** 하는 게 싸고 깔끔해요.

## 진행 순서

| 단계 | 그림 | 비고 |
|---|---|---|
| ✅ | 00 master · 02 profile_white | 완료 |
| ✅ | 09 · 10 컷인 | 1920×1080 배치까지 완료 (11-25 · 11-26) |
| ✅ | 04 전투 대기 | 00 기준 그림을 그대로 씀 (11-26) |
| ✅ | 05 전투 스킬 시전 | 11-27 결과 사용 (스패너가 왼손 · 왼쪽 발목 기어는 작아서 그대로) |
| **1** | **07 전투 피격** | 지금 필요한 모션은 이것뿐 (11-27) |
| **2** | **11 · 12 · 13 · 14 · 15 카드** | |
| 삭제 | 06 필살기 · 08 전투 불능 | 11-27: 필살기 = 05 스킬 시전, 전투 불능 = 대기를 어둡게 (게임 코드에서 처리) |
| 나중 | 03 profile_bg | 쓰기 전에 프롬프트를 3,000자 안쪽으로 줄여야 함 (지금 3,425자) |

레퍼런스를 넣지 않으니까, 그림끼리 크기와 위치를 맞추는 건 **글(Layout)과 나중의 편집 정렬**로 해요. 05 · 07은 04(= 00)와, 10은 09와 나란히 놓고 고르세요.

## 공통 규칙

- 모델 **Tsubaki.3**, 모드 **Pro**, 생성 매수 **4장**, **Prompt Helper 끔**, **Quality Tag 끔**, **Recipe 없음**, **Smart Reference 비움**.
- **LoRA 3개를 항상 같은 비중으로 켜 두세요** (00 · 02를 뽑은 조합, 2026-11-25 앱 화면 확인). 손그림 느낌은 이 조합에서 나와요. 하나라도 빠지거나 비중이 바뀌면 그림체가 달라져요.

  | 순서 | LoRA 이름 (썸네일) | 버전 | 비중 | 트리거 단어 | 상업 이용 |
  |---|---|---|---|---|---|
  | 1 | `:` (콜론 하나 · 갈색 머리 윙크) | DiT.3 | **0.7** | clean outlines, clean lineart, cel shading | 확인 필요 |
  | 2 | `flat` (회색 머리 스케치) | **DiT.3** (DiT.2 버전도 있으니 헷갈리지 않게) | **0.4** | 8k, flat color, detail_illustration, sketch, depth of field | 확인 필요 |
  | 3 | `✳` (별표 · 흰 머리 천사) | DiT.3 | **0.5** | digital illustration, cel shading, iridescent palette, pastel aesthetic, pastel colors, soft gradients, subtle color shifts | 확인 필요 |

  > 지금 `[Style]` 문단은 이 트리거 단어들을 거의 다 문장으로 풀어 담고 있어요. 00 · 02가 이 문단으로 잘 나왔으니 **그대로 쓰세요.** 어떤 그림에서 손그림 느낌이 약해지면, 그때만 `[Style]` 맨 앞에 아래 트리거 줄을 그대로 붙여 Flash로 시험하세요:
  > `8k, flat color, detail_illustration, sketch, depth of field, digital illustration, cel shading, iridescent palette, pastel aesthetic, pastel colors, soft gradients, subtle color shifts, clean outlines, clean lineart`

  > LoRA마다 상업 이용 조건이 달라요. 하나라도 상업 이용이 안 되면 게임에 쓰기 어려워요. 각 LoRA의 책 모양 아이콘(상세 페이지)에서 확인해 위 표에 적어 두세요.
- **00 · 02를 뽑을 때의 설정(팔레트를 켰는지 등)을 그대로 쓰세요.** 기억이 안 나면 02 결과 상세의 "매개변수 재사용"으로 불러와요. 단, **"매개변수 재사용"과 "다시 생성"은 예전 프롬프트까지 같이 불러와요.** 불러온 뒤에는 프롬프트 칸을 전부 지우고 새 프롬프트를 붙여 넣고, 비율도 그림에 맞게 다시 고르세요 (11-25에 이걸 놓쳐서 09 대신 00 프롬프트로 뽑힘).
- 웹 해상도: XL / L / M. 16:9는 9:16을 고른 뒤 회전 버튼. 카드의 2:3이 목록에 없으면 **3:4**로 (뽑은 뒤 좌우를 조금 잘라 0.7로 맞춤).
- 네거티브는 **Advanced** 안.
- **프롬프트 길이: 3,000자 안쪽.** PixAI는 5,000자를 넘으면 경고를 띄우고 뒷부분을 무시할 수 있어요 (11-26 SD에서 경고). 뒷부분이 `[Layout]`이라 크기 · 여백 지시가 안 먹었던 원인일 수 있어요. 그래서 전신 그림은 장식을 "오른쪽 · 왼쪽"으로 묶은 **짧은 캐릭터 블록**을 써요.
- **프롬프트 구조:** `[Style]` → `[Camera and pose]` → `[Character]` → `[Scene]`(카드 · 03만) → `[Layout]`
- **`[Style]` 첫 문단과 `[Character]` 블록은 토씨 하나 바꾸지 말고 그대로 붙여 넣으세요.** 그림마다 바뀌는 건 `[Style]` 끝의 빛 한 줄, `[Camera and pose]`, `[Scene]`, `[Layout]`뿐이에요.
- **네거티브에 `sketch`, `flat colors`를 넣지 마세요.** 이 그림체의 핵심 단어라서 서로 싸워요.
- **방향:** 오른쪽(적)을 보지 않는 후보는 탈락. "머리 · 가슴 · 골반 · 발이 한 덩어리로 오른쪽"이 아니라 상체만 정면이고 다리만 돌아간 후보도 탈락.
- **좌우반전 금지:** 머리핀 · 황동 통이 왼쪽에 있고 파우치 · 가터 기어 · 부츠 기어 · 증기통이 오른쪽에 있으면 뒤집힌 그림이에요.
- **배경:** 투명 PNG가 필요한 그림(02, 04~10)도 00 · 02 때처럼 **흐린 파스텔 배경으로 뽑고 나중에 배경을 지워요.** 흰 배경을 시키면 그림체가 달라질 수 있어요 (아직 시험 안 함).
- **손:** 손이 조금 어색한 건 그림 편집기로 고치는 걸 전제로 해요. 손 때문에 4장을 다시 뽑지 마세요.
- **저장:** 새 그림은 전부 `Art/Characters/Rosetta/pixai/` 아래에만. 지금 게임에서 쓰는 `ai_src`, `ai_cut`, `user_cut`, `export`, `MakeADeakGame/Assets/Resources/Characters/Rosetta/`는 건드리지 않음.
- 결과 4장은 `Art/Characters/Rosetta/pixai/<번호_이름>/`에 `1`~`4`로 저장하고 "04 골라줘". 고른 그림은 `pixai/selected/<번호_이름>.webp`로 복사돼요.
- 웹에서 생성물을 **게시하지 마세요** (미공개 캐릭터 프롬프트가 공개됨).

## 팔레트 (웹 Color Palette, 쓰는 경우만)

00 · 02를 팔레트 없이 뽑았다면 **캐릭터 팔레트는 끈 채로** 두세요. 카드 · 도시 배경의 색만 Background에 넣어요.

**Character (켜는 경우)**: Color Palette 창의 **Extract from image**에 `selected/00_master.png`를 넣어 뽑는 게 가장 좋아요. 직접 넣을 때 (00에서 뽑은 근삿값, 8색 · 합 100):
`#efb383 18` `#c98a62 10` `#fbf4e6 20` `#7d5b4a 20` `#4a3128 10` `#c9a24e 10` `#fde9e1 7` `#6cc23a 5`
(머리 · 머리 그림자 · 블라우스 · 가죽 · 짙은 가죽 · 황동 · 피부 · 눈)

**Background**

| 이름 | 쓰는 그림 | Background 색 |
|---|---|---|
| B 도시 배경 | 03 | `#f2d6a8 22` `#d9b36a 20` `#a0804c 16` `#f7e8dc 16` `#835337 14` `#ffcf8e 12` |
| C 노랑 카드 | 11 12 13 15 | `#ffd98a 30` `#e8c67a 22` `#b8955e 18` `#6b5038 15` `#fbf6ec 15` |
| D 보라 카드 | 14 | `#a888ff 30` `#ff8a45 20` `#4a2e70 20` `#a0804c 15` `#f7f2ff 15` |

카드에서 로제타 몸까지 카드 색 빛이 너무 약하게 나오면, 다시 뽑을 때 Background를 끄고 같은 색을 **Overall**에 넣어 보세요.

---

## 공통 블록 (복사용 원본)

아래 블록들은 모든 프롬프트에 이미 들어가 있어요. 고칠 일이 생기면 **여기를 먼저 고치고, 아래 프롬프트에 똑같이 반영**하세요.

**① 스타일** (00을 실제로 뽑은 문장. 그림마다 이 아래에 빛 한 줄을 붙여요)
```
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
```

**② 캐릭터 · 전신용** (전신 · 3/4신 그림)
```
[Character]
Rosetta, a young steampunk engineer girl. Short, slightly wavy strawberry blonde bob with soft bangs. Large, wide-open, bright eyes with gently upturned outer corners, never sleepy: vivid lime-green irises like faceted gemstones, with sparkling highlights. A brown leather newsboy cap with round brass goggles on the front. A small gold gear hair clip on the right side of her bangs.
Outfit: cream blouse with a white pointed collar, a green gem brooch, a small brown ribbon, lace trim and puffy elbow-length sleeves. Brown leather suspender straps with brass buckles over the shoulders, and a brown leather underbust corset with three buckled straps that sits below the chest, so the cream blouse shows above it; not a vest. Short brown leather gloves with buckled cuffs. Dark brown cuffed short shorts.
Right side of her body: three small brass canisters on her right hip.
Left side of her body: a square gear-stamped leather pouch on her left hip; a small brass gear on the garter band of her left thigh; one large brass gear on the folded cuff of her left boot; a cylindrical brass steam tank slung on the left side of her back, with a curved brass pipe and a small red valve wheel at shoulder height.
Garters, the same on both legs: a vertical leather strap runs from the hem of the shorts down to the top of the boot, crossed by one leather band around the middle of the thigh; only the left band has the small gear. Legs: slim, glossy brown thigh-high lace-up boots with folded cuffs, small bows and low heels; plain ankle buckles with no gears.
Tool: a silver adjustable wrench.
```

**③ 캐릭터 · 상반신용** (허리 위 · 가슴 위 · 클로즈업 그림. 다리 묘사를 빼야 전신으로 안 늘어나요)
```
[Character]
Rosetta, a young steampunk engineer girl. Short, slightly wavy strawberry blonde bob with soft bangs that stop just above her eyes. Eyes: large, wide-open, bright eyes with gently upturned outer corners, lively and alert, never sleepy. A dark brown upper lash line that thickens toward the outer corner and ends in a small sharp flick, with a few fine lower lashes. Vivid green eyes full of life: bright lime-to-peridot green irises that look like faceted gemstones, lighter yellow-green toward the bottom, crystal-like facet highlights inside, one round white catchlight near the top and a few tiny sparkles. Thin, light brown eyebrows mostly hidden under the bangs. A small brass gear hair clip on the right side of her bangs. A brown leather newsboy cap with a pair of round brass goggles strapped across its front.
Outfit: cream blouse with a white pointed shirt collar, a green gemstone brooch and a small brown ribbon at the throat, a pleated front with lace trim, and puffy sleeves pushed up to the elbows with lace cuffs. Brown leather suspender harness straps over both shoulders with brass buckles. Brown leather underbust corset fastened with three buckled straps. Short dark brown leather gloves with wide buckled cuffs.
Steam tank: a cylindrical brass steam tank slung on the left side of her back by the harness straps, with a curved brass pipe rising from its top and a small red valve wheel at shoulder height.
Tool: a silver steel adjustable wrench.
```

**④ 공통 네거티브** (Pro에서만. 그림마다 앞에 몇 단어를 더 붙여요)
```
front view, facing the viewer, looking at viewer, twisted waist, hair clip on the left side, gears hanging from the belt, gears on the ankle straps, gear on the right boot, thigh pouch, sleepy eyes, half-closed eyes, droopy eyelids, extra fingers, deformed hands, extra arms, extra wrench, two wrenches, pipe tools, guns, sword, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

---

## 00 master — 기준 그림 ✅

- 2026-11-24 생성 (레퍼런스 없음) → 2026-11-25 머리핀을 오른쪽으로 옮김 (사람 편집)
- 정면 그림은 디자인 기준용이에요. 게임에 들어가는 그림은 전부 오른쪽을 봐요.

## 02 profile_white — 소개 원화 (투명용) ✅

- 2026-11-25 확정. 비율 3:5 / Pro / 레퍼런스 없음. 배경은 뽑은 뒤 지움.
- 아래는 확정본을 뽑은 프롬프트예요 (머리핀 문장만 새 기준으로 바꿔 둠). 다시 뽑을 일이 생기면 이걸 쓰세요.

<details><summary>02 프롬프트 (기록)</summary>

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Soft, even light. Shallow depth of field.

[Camera and pose]
A single full-body figure seen from eye level. She stands still in a 3/4 view facing right: her head, chest, hips and both feet all turn the same way, toward the right edge of the image, so her whole body faces right as one piece, with no twist at the waist. Her right shoulder is closer to the viewer and her left shoulder is farther away. Both feet stay planted on the ground with the toes pointing to the right, her weight on her back leg. Her right hand rests the silver adjustable wrench on her right shoulder. Her left hand rests on her hip. She looks ahead toward the right edge of the image, not at the viewer, with a calm, calculating half-smile, one corner of her mouth slightly raised.

[Character]
(② 캐릭터 · 전신용 블록)

[Layout]
Her whole body fits inside the frame, from the top of her cap down to the chunky soles of her boots, with a little empty space above her head and below her feet. She fills about 85 percent of the image height, centered. Behind her is a pale, softly out-of-focus pastel background with faint light bokeh.
```
네거티브: ④ 공통 네거티브 + `walking, stepping`
</details>

---

## 컷인 공통 (09 · 10) — 2026-11-25 방식 변경

16:9로 "왼쪽 40%, 얼굴은 위에서 30%, 오른쪽 60% 비움"을 한 번에 맞추라고 시켰더니 이런 문제가 났어요 (11-25, 8장).
- 얼굴을 위 30%에 맞추느라 **모자가 위에서 잘림**
- 팔을 쭉 뻗으면 40% 안에 안 들어가서, 몸이 정면으로 돌아가고 **스패너가 왼손으로 바뀜**
- 몸이 제대로 오른쪽을 보면 등의 **증기통이 왼쪽 끝에서 잘림** ("왼쪽 가장자리에서 잘려도 됨"이라고 적은 탓)
- 가슴 앞 주먹까지 두 손이 다 보여서 손이 자주 깨짐

그래서 이렇게 바꿔요.
1. **캐릭터만 1:1로 넉넉하게 뽑아요.** 모자 위, 증기통 왼쪽, 스패너 오른쪽에 여백을 두고, 아무것도 잘리지 않게 해요.
2. **09는 팔을 쭉 뻗는 자세 유지** (사용자 요청). 대신 16:9에서 캐릭터를 작게(몸이 높이의 75%) 뽑아 모자 위 · 증기통 왼쪽에 여백을 남기고, 팔은 "보는 사람 쪽 어깨(오른쪽)에서 뻗음"으로 적어 왼손으로 바뀌지 않게 해요. 뻗은 팔과 스패너는 배치 후 화면 가운데까지 들어와요 (몸통은 왼쪽 40%). 10 대기는 스패너를 어깨에 걸쳐 1:1로 뽑아요.
3. **보이는 손은 스패너를 든 오른손 하나만.** 왼손은 몸 옆으로 내려 보이지 않게 해요.
4. **증기 분사는 그리지 않아요.** 배경을 지우면 하얀 증기도 같이 지워지거나 지저분해져요. 증기는 게임 이펙트(`RosettaFx`)로 올려요.
5. **배경을 지운 뒤 1920×1080 캔버스에 배치**해요: 캐릭터는 왼쪽 40%, 얼굴은 위에서 25~40%, 아래는 잘려도 됨, 오른쪽 60%는 비움. (배경 지운 PNG를 보내 주시면 배치해 드릴게요.)

## 09 cutin_cast — 컷인 시전

- [ ] A) Flash 시험 · 날짜: — · 메모: —
- [ ] B) Pro · 고른 날: — · 고른 번호: —

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **4:3** / XL (11-25 확정본은 1632×1232. 여백을 두고 뽑은 뒤 1920×1080에 90%로 줄여 배치) |
| Smart Reference | 없음 |
| 저장 | `Art/Characters/Rosetta/pixai/09_cutin_cast/1~4` |

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
A warm golden rim light from the right catching the fine strands of her hair, a gentle bloom. Shallow depth of field.

[Camera and pose]
A zoomed-out medium shot from the top of her cap down to her thighs, seen from eye level, in a 3/4 view facing right. Her head, shoulders and chest all turn toward the right edge of the image as one piece. Her right shoulder is the one closer to the viewer, and from that near shoulder she thrusts her right arm forcefully straight out toward the right, the arm locked and fully extended at shoulder height, as if pointing the wrench at an enemy. Her body leans forward into the motion, and her hair, the cap brim and the blouse sleeves flutter from the force of the thrust. Her gloved right hand grips the silver adjustable wrench tightly with all four fingers and the thumb wrapped around the handle, the head of the wrench pointing to the right. Her left arm swings back behind her body, and her left hand is hidden. The steam tank on her back shows behind her on the left side of the image. Her eyes are wide open and sparkling, looking along her outstretched arm toward the right edge of the image, not at the viewer, with a fierce, determined expression and her lips parted as if shouting a command.

[Character]
Rosetta, a young steampunk engineer girl. Short, slightly wavy strawberry blonde bob with soft bangs that stop just above her eyes. Eyes: large, wide-open, bright eyes with gently upturned outer corners, lively and alert, never sleepy. A dark brown upper lash line that thickens toward the outer corner and ends in a small sharp flick, with a few fine lower lashes. Vivid green eyes full of life: bright lime-to-peridot green irises that look like faceted gemstones, lighter yellow-green toward the bottom, crystal-like facet highlights inside, one round white catchlight near the top and a few tiny sparkles. Thin, light brown eyebrows mostly hidden under the bangs. A small brass gear hair clip on the right side of her bangs. A brown leather newsboy cap with a pair of round brass goggles strapped across its front.
Outfit: cream blouse with a white pointed shirt collar, a green gemstone brooch and a small brown ribbon at the throat, a pleated front with lace trim, and puffy sleeves pushed up to the elbows with lace cuffs. Brown leather suspender harness straps over both shoulders with brass buckles. Brown leather underbust corset fastened with three buckled straps. Short dark brown leather gloves with wide buckled cuffs.
Steam tank: a cylindrical brass steam tank slung on the left side of her back by the harness straps, with a curved brass pipe rising from its top and a small red valve wheel at shoulder height.
Tool: a silver steel adjustable wrench.

[Layout]
Wide image, zoomed out. Her whole figure from the top of the cap to her thighs is small enough to leave empty background all around her. Above her cap there is empty space about as tall as her face, so the cap is completely inside the image. The steam tank sits a little in from the left edge with empty space beyond it. Her outstretched arm and the wrench reach to about 70 percent of the image width, and the rest of the right side is empty. Nothing touches or is cut off by the top, left or right edges of the image. Behind her is a pale, softly out-of-focus pastel background with faint light bokeh.
```
네거티브
```
cropped head, cap cut off, head touching the top edge, close-up, half-closed eyes, sleepy eyes, tired eyes, droopy eyelids, steam tank cut off, out of frame, cut off by the edge, bent elbow, both hands visible, wrench in the left hand, arm coming from the far shoulder, steam blast, motion lines, front view, facing the viewer, looking at viewer, twisted waist, hair clip on the left side, extra fingers, deformed hands, extra arms, extra wrench, two wrenches, pipe tools, guns, sword, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 10 cutin_idle — 컷인 대기

- [ ] A) Flash 시험 · 날짜: — · 메모: —
- [ ] B) Pro · 고른 날: — · 고른 번호: —

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **4:3** / XL (09와 같은 비율 · 같은 화면 크기 문장. 배치도 09와 같이 90%) |
| Smart Reference | 없음 |
| 저장 | `Art/Characters/Rosetta/pixai/10_cutin_idle/1~4` |

09와 카메라 · 크기 · 여백 문장이 같아서, 배치할 때 얼굴 위치만 맞추면 시전 포즈로 바뀔 때 튀지 않아요. 머리카락 흔들림을 레이어로 나눌 그림이라, 머리카락이 몸과 겹치지 않게 뻗은 후보가 좋아요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
A warm golden rim light from the right catching the fine strands of her hair. Shallow depth of field.

[Camera and pose]
A zoomed-out medium shot from the top of her cap down to her thighs, seen from eye level, in a 3/4 view facing right. Her head, shoulders and chest all turn toward the right edge of the image as one piece, her right shoulder closer to the viewer. Her right elbow is bent and raised in front of her chest, and her gloved right hand holds the silver adjustable wrench by the end of its handle at the height of her collarbone, all four fingers and the thumb wrapped around it, the back of her hand facing the viewer. The head of the wrench rests on top of her right shoulder, just beside her neck. Her left arm hangs relaxed at her side, and her left hand is hidden behind her body. A thin wisp of steam rises from the curved pipe on her tank. The steam tank on her back shows behind her on the left side of the image. Her eyes are wide open and bright, looking toward the right edge of the image, not at the viewer, with a calm, confident half-smile, her mouth closed and one corner slightly raised.

[Character]
Rosetta, a young steampunk engineer girl. Short, slightly wavy strawberry blonde bob with soft bangs that stop just above her eyes. Eyes: large, wide-open, bright eyes with gently upturned outer corners, lively and alert, never sleepy. A dark brown upper lash line that thickens toward the outer corner and ends in a small sharp flick, with a few fine lower lashes. Vivid green eyes full of life: bright lime-to-peridot green irises that look like faceted gemstones, lighter yellow-green toward the bottom, crystal-like facet highlights inside, one round white catchlight near the top and a few tiny sparkles. Thin, light brown eyebrows mostly hidden under the bangs. A small brass gear hair clip on the right side of her bangs. A brown leather newsboy cap with a pair of round brass goggles strapped across its front.
Outfit: cream blouse with a white pointed shirt collar, a green gemstone brooch and a small brown ribbon at the throat, a pleated front with lace trim, and puffy sleeves pushed up to the elbows with lace cuffs. Brown leather suspender harness straps over both shoulders with brass buckles. Brown leather underbust corset fastened with three buckled straps. Short dark brown leather gloves with wide buckled cuffs.
Steam tank: a cylindrical brass steam tank slung on the left side of her back by the harness straps, with a curved brass pipe rising from its top and a small red valve wheel at shoulder height.
Tool: a silver steel adjustable wrench.

[Layout]
Wide image, zoomed out. Her whole figure from the top of the cap to her thighs is small enough to leave empty background all around her. Above her cap there is empty space about as tall as her face, so the cap is completely inside the image. The steam tank sits a little in from the left edge with empty space beyond it. She stands in the left half of the image, and the right half is empty. Nothing touches or is cut off by the top, left or right edges of the image. Behind her is a pale, softly out-of-focus pastel background with faint light bokeh.
```
네거티브
```
cropped head, cap cut off, head touching the top edge, close-up, half-closed eyes, sleepy eyes, tired eyes, droopy eyelids, steam tank cut off, out of frame, cut off by the edge, wrench in the left hand, holding the wrench by its head, both hands visible, steam blast, open mouth, front view, facing the viewer, looking at viewer, twisted waist, hair clip on the left side, extra fingers, deformed hands, extra arms, extra wrench, two wrenches, pipe tools, guns, sword, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

---

## 전투 그림 공통 (04 · 05 · 07) — 2026-11-26 SD에서 일반 비율로 변경 · 11-27 공격 · 스킬 · 피격만

- **SD(치비)는 쓰지 않아요.** 전투 대기는 **00 기준 그림(사용자 파일명 `01`)을 그대로** 써요. 05 · 07도 00과 같은 **일반 비율(날씬한 10대)**로 뽑아요.
- **전투 동작은 공격 · 스킬 · 피격만** (11-27). 필살기는 스킬 시전 그림(05)을 쓰고, 전투 불능 그림은 만들지 않아요 (쓰러지면 게임이 대기 그림을 어둡게 해요). 공격 그림(`sd_cast_attack`)은 피해를 주는 카드가 있는 캐릭터만 필요해서 로제타는 없어요.
- 그래서 `[Format]` 블록을 빼고, 00 · 02와 같은 구조(`[Style]` → `[Camera and pose]` → `[Character]` → `[Layout]`)로 써요. `[Character]`는 ② 전신용 블록 그대로이고, 프롬프트는 전부 3,000자 안쪽이에요.
- **크기 맞추기:** 모든 동작 그림의 `[Layout]`에 00과 같은 "모자부터 부츠 밑창까지 다 들어오고, 높이의 85%"를 넣었어요. 뽑을 때 크기는 신경 쓰지 말고 **아무것도 잘리지 않은 후보**를 고르세요. 배경을 지운 뒤 **00과 키(모자 위~부츠 밑창)와 발바닥 위치를 맞춰** 배치해요 (보내 주시면 맞춰 드려요).
- **방향:** 대기(00)는 정면에 가깝고, 동작 그림은 적이 있는 오른쪽을 봐요. 대기 → 동작으로 바뀔 때 몸이 오른쪽으로 도는 것처럼 보여요.
- **게임 안 크기:** 예전 SD 규격(1024 캔버스 · 키 440px)은 머리가 큰 치비 기준이었어요. 일반 비율을 같은 키로 넣으면 얼굴이 훨씬 작아 보이니, 전투 화면에서 크기를 한 번 확인해 주세요.
- 05 · 07은 팔을 뻗거나 휘두르는 그림이라 **1:1**로 뽑아요.

## 04 sd_idle — 전투 대기 ✅

- **00 기준 그림을 그대로 씀** (`selected/00_master.png`, 머리핀 오른쪽 수정본). 새로 뽑지 않아요.
- 이름은 게임 쪽 연결이 깨지지 않게 예전 그대로(`04_sd_idle`) 두었어요. `selected/04_sd_idle.png`로 00을 복사해 두면 돼요. 05 · 07의 폴더 이름도 그대로예요.

## 05 sd_cast_skill — 전투 스킬 시전 ✅

- [ ] A) Flash 시험 · 날짜: — · 메모: —
- [ ] B) Pro · 고른 날: — · 고른 번호: —

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **1:1** / XL |
| Smart Reference | 없음 |
| 저장 | `Art/Characters/Rosetta/pixai/05_sd_cast_skill/1~4` |

09 컷인과 같은 동작(오른팔을 힘차게 뻗어 스패너로 겨눔)이라 컷인에서 전투로 이어져 보여요. 증기는 게임 이펙트로 올려요 (배경을 지우면 하얀 증기가 지저분해져요).

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Warm golden rim light from the right. Shallow depth of field.

[Camera and pose]
Full body, eye level, 3/4 view facing right: head, chest, hips and feet all turn right as one piece. Casting a skill: she steps forward toward the right and, from her right shoulder (the one nearer the viewer), thrusts her right arm forcefully straight out at shoulder height, pointing the silver wrench at an enemy, gripping it tightly. Her left arm swings back behind her body. Hair and sleeves flutter. Wide-open sparkling eyes look right, fierce.

[Character]
Rosetta, a young steampunk engineer girl. Short, slightly wavy strawberry blonde bob with soft bangs. Large, wide-open, bright eyes with gently upturned outer corners, never sleepy: vivid lime-green irises like faceted gemstones, with sparkling highlights. A brown leather newsboy cap with round brass goggles on the front. A small gold gear hair clip on the right side of her bangs.
Outfit: cream blouse with a white pointed collar, a green gem brooch, a small brown ribbon, lace trim and puffy elbow-length sleeves. Brown leather suspender straps with brass buckles over the shoulders, and a brown leather underbust corset with three buckled straps that sits below the chest, so the cream blouse shows above it; not a vest. Short brown leather gloves with buckled cuffs. Dark brown cuffed short shorts.
Right side of her body: three small brass canisters on her right hip.
Left side of her body: a square gear-stamped leather pouch on her left hip; a small brass gear on the garter band of her left thigh; one large brass gear on the folded cuff of her left boot; a cylindrical brass steam tank slung on the left side of her back, with a curved brass pipe and a small red valve wheel at shoulder height.
Garters, the same on both legs: a vertical leather strap runs from the hem of the shorts down to the top of the boot, crossed by one leather band around the middle of the thigh; only the left band has the small gear. Legs: slim, glossy brown thigh-high lace-up boots with folded cuffs, small bows and low heels; plain ankle buckles with no gears.
Tool: a silver adjustable wrench.

[Layout]
Her whole body from the cap to the boot soles fits inside the frame, about 85 percent of the image height, with a little space above and below. Normal slim teenage proportions, not chibi. No floor shadow. The arm and wrench stay inside the frame. No steam or effects. Pale, softly blurred pastel background with faint bokeh.
```
네거티브
```
steam, bent elbow, wrench in the left hand, arm coming from the far shoulder, chibi, super deformed, big head, red hair clip, valve wheel in her hair, vest covering the chest, missing garter, cropped head, cropped feet, floor shadow, front view, facing the viewer, looking at viewer, twisted waist, hair clip on the left side, gears hanging from the belt, gears on the ankle straps, gear on the right boot, thigh pouch, sleepy eyes, half-closed eyes, droopy eyelids, extra fingers, deformed hands, extra arms, extra wrench, two wrenches, pipe tools, guns, sword, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 07 sd_hit — 전투 피격

- [ ] A) Flash 시험 · 날짜: — · 메모: —
- [ ] B) Pro · 고른 날: — · 고른 번호: —

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **1:1** / XL |
| Smart Reference | 없음 |
| 저장 | `Art/Characters/Rosetta/pixai/07_sd_hit/1~4` |

**11-27:** 대기(04) · 시전(05)이 거의 정면이라, 피격도 **거의 정면에 몸만 살짝 오른쪽(공격이 오는 쪽)**으로 맞췄어요. 눈을 꼭 감으라고 하면 "크고 또렷한 눈" 문장과 부딪혀서, **한쪽 눈만 질끈 감고 이를 악문** 표정으로 했어요.
두 손이 다 보이는 자세라 손이 깨지기 쉬워요. 손은 편집으로 고치는 걸 전제로, 몸 방향과 실루엣이 맞는 후보를 고르세요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Soft, even light. Shallow depth of field.

[Camera and pose]
Full body, eye level. Getting hit by an attack from the right: she is nearly facing the viewer, her body turned slightly to the right toward the attacker, the same direction as her idle pose. She blocks with the silver wrench held sideways in both gloved hands in front of her chest and is knocked backward toward the left, leaning back with one foot lifted off the ground. She winces with one eye squeezed shut and the other eye open, teeth gritted, her hair and the cap brim flung toward the left by the impact.

[Character]
Rosetta, a young steampunk engineer girl. Short, slightly wavy strawberry blonde bob with soft bangs. Large, wide-open, bright eyes with gently upturned outer corners, never sleepy: vivid lime-green irises like faceted gemstones, with sparkling highlights. A brown leather newsboy cap with round brass goggles on the front. A small gold gear hair clip on the right side of her bangs.
Outfit: cream blouse with a white pointed collar, a green gem brooch, a small brown ribbon, lace trim and puffy elbow-length sleeves. Brown leather suspender straps with brass buckles over the shoulders, and a brown leather underbust corset with three buckled straps that sits below the chest, so the cream blouse shows above it; not a vest. Short brown leather gloves with buckled cuffs. Dark brown cuffed short shorts.
Right side of her body: three small brass canisters on her right hip.
Left side of her body: a square gear-stamped leather pouch on her left hip; a small brass gear on the garter band of her left thigh; one large brass gear on the folded cuff of her left boot; a cylindrical brass steam tank slung on the left side of her back, with a curved brass pipe and a small red valve wheel at shoulder height.
Garters, the same on both legs: a vertical leather strap runs from the hem of the shorts down to the top of the boot, crossed by one leather band around the middle of the thigh; only the left band has the small gear. Legs: slim, glossy brown thigh-high lace-up boots with folded cuffs, small bows and low heels; plain ankle buckles with no gears.
Tool: a silver adjustable wrench.

[Layout]
Her whole body from the cap to the boot soles fits inside the frame, about 85 percent of the image height, with a little space above and below. Normal slim teenage proportions, not chibi. No floor shadow. Pale, softly blurred pastel background with faint bokeh.
```
네거티브
```
both eyes open and calm, smiling, standing still, back view, blood, chibi, super deformed, big head, red hair clip, valve wheel in her hair, vest covering the chest, missing garter, cropped head, cropped feet, floor shadow, looking at viewer, twisted waist, hair clip on the left side, gears hanging from the belt, gears on the ankle straps, gear on the right boot, thigh pouch, extra fingers, deformed hands, extra arms, extra wrench, two wrenches, pipe tools, guns, sword, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

---

## 카드 원화 11~15 공통

- 비율 **2:3**(없으면 **3:4**) / XL. 뽑은 뒤 1400×2000(0.7)으로 잘라요.
- **얼굴과 핵심 동작은 위쪽 55% 안.** 손패에서는 위쪽 절반만 보이고, 크게 볼 때는 아래 40%를 설명 상자가 덮어요.
- 구도가 서로 겹치지 않게: 11 가슴 위 클로즈업 · 12 아래에서 올려본 전신 · 13 옆모습 허리 위 · 14 로우앵글 3/4신 · 15 손바닥 클로즈업.
- 카드는 빛과 색이 강해도 **선과 채색 방식은 00 그대로**여야 해요. 그래서 스타일 문단은 그대로 두고, 그 아래 한 줄에만 카드 색을 적었어요.
- 두 손이 다 바쁜 그림(12 · 14 · 15)은 스패너를 **오른쪽 허리 벨트에 꽂아** 두었어요.

## 11 card_PressureControl — 압력 조절 (노랑)

- [ ] 진행 · 고른 날: — · 고른 번호: —

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **2:3** (또는 3:4) / XL |
| 팔레트 | Background C 노랑 (쓰는 경우) |
| 저장 | `Art/Characters/Rosetta/pixai/11_card_PressureControl/1~4` |

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Card color scheme: warm amber lamp light and a soft bloom, a dominant golden yellow and cream color scheme kept soft and pastel, the brass glowing warmly. Shallow depth of field. Vertical composition.

[Camera and pose]
Close-up from the chest up, seen from eye level, in a 3/4 view facing right, her head and shoulders turned toward the right edge of the image. She peers intently at a round brass pressure gauge on a pipe right beside her face and fine-tunes the small valve next to it with the silver adjustable wrench in her right hand. The gauge needle drops from the red zone to the green zone, and soft golden steam glows around the valve. Her face, the gauge, the wrench and her hand are all in the upper half of the image.

[Character]
Rosetta, a young steampunk engineer girl. Short, slightly wavy strawberry blonde bob with soft bangs that stop just above her eyes. Eyes: large, wide-open, bright eyes with gently upturned outer corners, lively and alert, never sleepy. A dark brown upper lash line that thickens toward the outer corner and ends in a small sharp flick, with a few fine lower lashes. Vivid green eyes full of life: bright lime-to-peridot green irises that look like faceted gemstones, lighter yellow-green toward the bottom, crystal-like facet highlights inside, one round white catchlight near the top and a few tiny sparkles. Thin, light brown eyebrows mostly hidden under the bangs. A small brass gear hair clip on the right side of her bangs. A brown leather newsboy cap with a pair of round brass goggles strapped across its front.
Outfit: cream blouse with a white pointed shirt collar, a green gemstone brooch and a small brown ribbon at the throat, a pleated front with lace trim, and puffy sleeves pushed up to the elbows with lace cuffs. Brown leather suspender harness straps over both shoulders with brass buckles. Brown leather underbust corset fastened with three buckled straps. Short dark brown leather gloves with wide buckled cuffs.
Steam tank: a cylindrical brass steam tank slung on the left side of her back by the harness straps, with a curved brass pipe rising from its top and a small red valve wheel at shoulder height.
Tool: a silver steel adjustable wrench.

[Scene]
The lower half of the image is brass pipes, copper joints and softly blurred workshop detail, with nothing important in it.
```
네거티브
```
face in the lower half, full body, numbers, modern clothing, blue tones, cropped head, front view, facing the viewer, looking at viewer, hair clip on the left side, extra fingers, deformed hands, extra arms, extra wrench, two wrenches, pipe tools, guns, sword, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 12 card_ValveOpen — 밸브 개방 (노랑)

- [ ] 진행 · 고른 날: — · 고른 번호: —

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **2:3** (또는 3:4) / XL |
| 팔레트 | Background C 노랑 (쓰는 경우) |
| 저장 | `Art/Characters/Rosetta/pixai/12_card_ValveOpen/1~4` |

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Card color scheme: a strong golden backlight with a soft bloom, a dominant golden yellow and cream color scheme kept soft and pastel, her hair and clothes whipped by rushing steam. Vertical composition.

[Camera and pose]
Full body seen slightly from below, in a 3/4 view facing right, her head, chest, hips and feet all turned toward the right edge of the image. She grips a giant brass valve wheel with both hands and turns it with her whole weight, her legs braced wide. The silver wrench is tucked into her belt on her right hip. A massive burst of golden steam erupts behind her, and three glowing golden orbs fly out toward the upper right. Determined grin. Her face and the valve wheel are in the upper half of the image.

[Character]
Rosetta, a young steampunk engineer girl. Short, slightly wavy strawberry blonde bob with soft bangs. Large, wide-open, bright eyes with gently upturned outer corners, never sleepy: vivid lime-green irises like faceted gemstones, with sparkling highlights. A brown leather newsboy cap with round brass goggles on the front. A small gold gear hair clip on the right side of her bangs.
Outfit: cream blouse with a white pointed collar, a green gem brooch, a small brown ribbon, lace trim and puffy elbow-length sleeves. Brown leather suspender straps with brass buckles over the shoulders, and a brown leather underbust corset with three buckled straps that sits below the chest, so the cream blouse shows above it; not a vest. Short brown leather gloves with buckled cuffs. Dark brown cuffed short shorts.
Right side of her body: three small brass canisters on her right hip.
Left side of her body: a square gear-stamped leather pouch on her left hip; a small brass gear on the garter band of her left thigh; one large brass gear on the folded cuff of her left boot; a cylindrical brass steam tank slung on the left side of her back, with a curved brass pipe and a small red valve wheel at shoulder height.
Garters, the same on both legs: a vertical leather strap runs from the hem of the shorts down to the top of the boot, crossed by one leather band around the middle of the thigh; only the left band has the small gear. Legs: slim, glossy brown thigh-high lace-up boots with folded cuffs, small bows and low heels; plain ankle buckles with no gears.
Tool: a silver adjustable wrench.

[Scene]
She stands on an iron catwalk inside a steampunk boiler room, with pipes and gauges in the lower half of the image.
```
네거티브
```
face in the lower half, close-up, numbers, modern clothing, blue tones, cropped head, front view, facing the viewer, looking at viewer, twisted waist, hair clip on the left side, gears hanging from the belt, gears on the ankle straps, gear on the right boot, thigh pouch, extra fingers, deformed hands, extra arms, extra wrench, two wrenches, pipe tools, guns, sword, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 13 card_EngineUpdate — 기관 최신화 (노랑)

- [ ] 진행 · 고른 날: — · 고른 번호: —

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **2:3** (또는 3:4) / XL |
| 팔레트 | Background C 노랑 (쓰는 경우) |
| 저장 | `Art/Characters/Rosetta/pixai/13_card_EngineUpdate/1~4` |

옆모습이라 머리핀이 있는 오른쪽 얼굴이 보는 사람 쪽에 와요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Card color scheme: warm lamp light and floating golden sparkles, a dominant golden yellow and cream color scheme kept soft and pastel. Shallow depth of field. Vertical composition.

[Camera and pose]
Waist-up side view facing right: we see her right side, with her face in profile toward the right edge of the image. She leans over a workbench and tightens a bolt on a clockwork gear engine with the silver adjustable wrench in her right hand, her left hand steadying the engine. Golden gears float in the air and click into place around the engine, and blueprints fly behind her. Focused expression. Her face, hands and the engine are in the upper half of the image.

[Character]
Rosetta, a young steampunk engineer girl. Short, slightly wavy strawberry blonde bob with soft bangs that stop just above her eyes. Eyes: large, wide-open, bright eyes with gently upturned outer corners, lively and alert, never sleepy. A dark brown upper lash line that thickens toward the outer corner and ends in a small sharp flick, with a few fine lower lashes. Vivid green eyes full of life: bright lime-to-peridot green irises that look like faceted gemstones, lighter yellow-green toward the bottom, crystal-like facet highlights inside, one round white catchlight near the top and a few tiny sparkles. Thin, light brown eyebrows mostly hidden under the bangs. A small brass gear hair clip on the right side of her bangs. A brown leather newsboy cap with a pair of round brass goggles strapped across its front.
Outfit: cream blouse with a white pointed shirt collar, a green gemstone brooch and a small brown ribbon at the throat, a pleated front with lace trim, and puffy sleeves pushed up to the elbows with lace cuffs. Brown leather suspender harness straps over both shoulders with brass buckles. Brown leather underbust corset fastened with three buckled straps. Short dark brown leather gloves with wide buckled cuffs.
Steam tank: a cylindrical brass steam tank slung on the left side of her back by the harness straps, with a curved brass pipe rising from its top and a small red valve wheel at shoulder height.
Tool: a silver steel adjustable wrench.

[Scene]
The lower half of the image is the workbench, tools and scattered blueprints without readable writing.
```
네거티브
```
front view, facing the viewer, looking at viewer, face in the lower half, numbers, writing on blueprints, modern clothing, blue tones, cropped head, hair clip on the left side, extra fingers, deformed hands, extra arms, extra wrench, two wrenches, pipe tools, guns, sword, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 14 card_OverclockBoiler — 오버클럭 증기관 (보라 · 필살기)

- [ ] 진행 · 고른 날: — · 고른 번호: —

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **2:3** (또는 3:4) / XL |
| 팔레트 | Background D 보라 (쓰는 경우) |
| 저장 | `Art/Characters/Rosetta/pixai/14_card_OverclockBoiler/1~4` |

필살기 카드라 빛은 가장 강하지만, 선과 채색은 다른 그림과 같아야 해요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Ultimate card colors: dramatic violet and hot orange rim light, heat haze and flying sparks, a dominant violet palette with hot orange accents, still drawn with the same thin lineart and flat cel shading. Vertical composition.

[Camera and pose]
Dramatic low angle, from the head to the knees, 3/4 view facing right. A gigantic overheating boiler towers behind her, its riveted iron glowing red-hot, and she pulls a large lever all the way down with both hands, the silver wrench tucked into her belt. Violet steam swirls around her. Confident, focused expression with wide-open, shining green eyes. Her face, the lever and her hands are in the upper half of the image.

[Character]
Rosetta, a young steampunk engineer girl. Short, slightly wavy strawberry blonde bob with soft bangs. Large, wide-open, bright eyes with gently upturned outer corners, never sleepy: vivid lime-green irises like faceted gemstones, with sparkling highlights. A brown leather newsboy cap with round brass goggles on the front. A small gold gear hair clip on the right side of her bangs.
Outfit: cream blouse with a white pointed collar, a green gem brooch, a small brown ribbon, lace trim and puffy elbow-length sleeves. Brown leather suspender straps with brass buckles over the shoulders, and a brown leather underbust corset with three buckled straps that sits below the chest, so the cream blouse shows above it; not a vest. Short brown leather gloves with buckled cuffs. Dark brown cuffed short shorts.
Right side of her body: three small brass canisters on her right hip.
Left side of her body: a square gear-stamped leather pouch on her left hip; a small brass gear on the garter band of her left thigh; one large brass gear on the folded cuff of her left boot; a cylindrical brass steam tank slung on the left side of her back, with a curved brass pipe and a small red valve wheel at shoulder height.
Garters, the same on both legs: a vertical leather strap runs from the hem of the shorts down to the top of the boot, crossed by one leather band around the middle of the thigh; only the left band has the small gear. Legs: slim, glossy brown thigh-high lace-up boots with folded cuffs, small bows and low heels; plain ankle buckles with no gears.
Tool: a silver adjustable wrench.

[Scene]
The lower half of the image is the base of the boiler, pressure gauges in the red zone and swirling violet steam.
```
네거티브
```
face in the lower half, yellow color scheme, numbers, modern clothing, explosion destroying her, cropped head, front view, facing the viewer, looking at viewer, twisted waist, hair clip on the left side, gears hanging from the belt, extra fingers, deformed hands, extra arms, extra wrench, two wrenches, pipe tools, guns, sword, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 15 card_LatestEngine — 최신 기관 (노랑 · 파생)

- [ ] 진행 · 고른 날: — · 고른 번호: —

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **2:3** (또는 3:4) / XL |
| 팔레트 | Background C 노랑 (쓰는 경우) |
| 저장 | `Art/Characters/Rosetta/pixai/15_card_LatestEngine/1~4` |

예전 그림은 손 위 톱니가 너무 아래에 있어서 설명 상자에 가렸어요. 그래서 톱니 코어를 위에서 30% 높이에 두라고 적었어요. 오른쪽을 보는 3/4에서는 왼손이 몸 뒤로 숨기 쉬워서, **보는 사람 쪽에 있는 오른손**으로 코어를 들게 했어요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Card color scheme: soft bokeh and floating golden dust, a dominant golden yellow and cream color scheme kept soft and pastel, her green eyes reflecting the golden light. Vertical composition.

[Camera and pose]
Close-up from the chest up, seen from eye level, in a 3/4 view facing right, her head and shoulders turned toward the right edge of the image. She raises her gloved right hand, palm open, to shoulder height and holds a small glowing golden gear core on it, golden dust drifting up from it. She looks down at the core with a gentle, proud smile. The silver wrench is tucked into her belt, out of frame. Her palm and the gear core sit at about 30 percent from the top of the image, with her face just above and to the left of it.

[Character]
Rosetta, a young steampunk engineer girl. Short, slightly wavy strawberry blonde bob with soft bangs that stop just above her eyes. Eyes: large, wide-open, bright eyes with gently upturned outer corners, lively and alert, never sleepy. A dark brown upper lash line that thickens toward the outer corner and ends in a small sharp flick, with a few fine lower lashes. Vivid green eyes full of life: bright lime-to-peridot green irises that look like faceted gemstones, lighter yellow-green toward the bottom, crystal-like facet highlights inside, one round white catchlight near the top and a few tiny sparkles. Thin, light brown eyebrows mostly hidden under the bangs. A small brass gear hair clip on the right side of her bangs. A brown leather newsboy cap with a pair of round brass goggles strapped across its front.
Outfit: cream blouse with a white pointed shirt collar, a green gemstone brooch and a small brown ribbon at the throat, a pleated front with lace trim, and puffy sleeves pushed up to the elbows with lace cuffs. Brown leather suspender harness straps over both shoulders with brass buckles. Brown leather underbust corset fastened with three buckled straps. Short dark brown leather gloves with wide buckled cuffs.
Steam tank: a cylindrical brass steam tank slung on the left side of her back by the harness straps, with a curved brass pipe rising from its top and a small red valve wheel at shoulder height.
Tool: a silver steel adjustable wrench.

[Scene]
The lower half of the image is a soft-focus steampunk workshop, with nothing important below the middle of the image.
```
네거티브
```
gear core in the lower half, hand at the bottom of the image, full body, numbers, modern clothing, blue tones, cropped head, front view, facing the viewer, looking at viewer, hair clip on the left side, extra fingers, deformed hands, extra arms, extra wrench, two wrenches, pipe tools, guns, sword, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

---

## 03 profile_bg — 소개 원화 (배경 있음, 스팀펑크 도시)

- [ ] 진행 · 고른 날: — · 고른 번호: —

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **3:5** / XL |
| 팔레트 | Background B 도시 (쓰는 경우) |
| 저장 | `Art/Characters/Rosetta/pixai/03_profile_bg/1~4` |

02와 같은 자세에 배경만 도시로 바꾼 그림이에요. 02의 `[Camera and pose]`를 그대로 썼어요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Warm golden-hour light from the upper right with a soft rim light on her hair, kept gentle and pastel. Shallow depth of field.

[Camera and pose]
A single full-body figure seen from eye level. She stands still in a 3/4 view facing right: her head, chest, hips and both feet all turn the same way, toward the right edge of the image, so her whole body faces right as one piece, with no twist at the waist. Her right shoulder is closer to the viewer and her left shoulder is farther away. Both feet stay planted on the ground with the toes pointing to the right, her weight on her back leg. Her right hand rests the silver adjustable wrench on her right shoulder. Her left hand rests on her hip. She looks ahead toward the right edge of the image, not at the viewer, with a calm, calculating half-smile, one corner of her mouth slightly raised.

[Character]
Rosetta, a young steampunk engineer girl. Short, slightly wavy strawberry blonde bob with soft bangs. Large, wide-open, bright eyes with gently upturned outer corners, never sleepy: vivid lime-green irises like faceted gemstones, with sparkling highlights. A brown leather newsboy cap with round brass goggles on the front. A small gold gear hair clip on the right side of her bangs.
Outfit: cream blouse with a white pointed collar, a green gem brooch, a small brown ribbon, lace trim and puffy elbow-length sleeves. Brown leather suspender straps with brass buckles over the shoulders, and a brown leather underbust corset with three buckled straps that sits below the chest, so the cream blouse shows above it; not a vest. Short brown leather gloves with buckled cuffs. Dark brown cuffed short shorts.
Right side of her body: three small brass canisters on her right hip.
Left side of her body: a square gear-stamped leather pouch on her left hip; a small brass gear on the garter band of her left thigh; one large brass gear on the folded cuff of her left boot; a cylindrical brass steam tank slung on the left side of her back, with a curved brass pipe and a small red valve wheel at shoulder height.
Garters, the same on both legs: a vertical leather strap runs from the hem of the shorts down to the top of the boot, crossed by one leather band around the middle of the thigh; only the left band has the small gear. Legs: slim, glossy brown thigh-high lace-up boots with folded cuffs, small bows and low heels; plain ankle buckles with no gears.
Tool: a silver adjustable wrench.

[Scene]
A steampunk city street at golden hour behind her: brass pipes along the walls, copper rooftops, airships and a clock tower against a warm peach and cream sunset sky, softly blurred with depth of field so that she stands out clearly, thin drifting steam catching the light.

[Layout]
Her whole body fits inside the frame, from the top of her cap down to the soles of her boots, standing on the street. She fills about 85 percent of the image height, centered.
```
네거티브
```
other people, crowd, signs with letters, modern buildings, cars, blurry character, cropped head, cropped feet, walking, stepping, front view, facing the viewer, looking at viewer, twisted waist, hair clip on the left side, gears hanging from the belt, gears on the ankle straps, gear on the right boot, thigh pouch, extra fingers, deformed hands, extra arms, extra wrench, two wrenches, pipe tools, guns, sword, text, watermark, signature, logo, low quality, 3d, realistic
```

---

## 막혔을 때

| 증상 | 먼저 해 볼 것 |
|---|---|
| 몸이 정면에 붙음 | `[Camera and pose]` 첫 문장 앞에 `Turn her whole body to the right:`를 붙여 Flash로 다시 시험 |
| 상체는 정면, 다리만 오른쪽 | 다리를 움직이는 문장(걷기 · 내딛기)이 있으면 빼고 "두 발은 땅에 붙임"으로 |
| 좌우 장식이 뒤바뀜 | 뒤집힌 그림이면 탈락. 장식 하나만 틀리면 그림 편집기로 옮기기 (00 머리핀처럼) |
| 그림체가 평범해짐 | **LoRA 3개가 켜져 있고 비중이 0.7 · 0.4 · 0.5인지** 먼저 확인. 그다음 Smart Reference가 비어 있는지, Recipe · 팔레트가 00 · 02 때와 같은지, 스타일 문단을 바꾸지 않았는지 확인 |
| 예전 그림과 같은 자세 · 디자인이 나옴 | 프롬프트 칸에 예전 프롬프트가 남아 있는지 확인 ("매개변수 재사용" · "다시 생성"을 눌렀을 때) |
| 디자인이 계속 틀림 (3회 이상) | 그때만 Smart Reference에 `00_master.png`를 넣어 **Flash로 1번** 시험. 그림체가 평범해지면 다시 빼기 |
| 손이 어색함 | 그림 편집기로 수정. 손 때문에 다시 뽑지 않기 |

---

## 고르기 기록

| 번호 | 고른 날 | 고른 후보 | selected 파일 | 메모 |
|---|---|---|---|---|
| 00 | 2026-11-24 | — | `selected/00_master.png` (1104×1824) | 정면 전신 · 스패너. 11-25 머리핀을 오른쪽으로 옮김 (사람 편집) |
| 02 | 2026-11-25 | — | `selected/02_profile_white.webp` | 스패너를 어깨에 · 왼손 허리 · 살짝 오른쪽. 레퍼런스 없음 |
| 09 | 2026-11-25 | — | `selected/09_cutin_cast.png` (1632×1232, 배경 제거) → `09_cutin_cast_1920x1080.png` | 4:3 · 오른팔 뻗음 · 입을 벌림(놀란 느낌). 배치: 90%로 줄여 (0, 30)에 붙임 · 두 눈 중심 (522, 393) · 눈 사이 135px |
| 04 | 2026-11-26 | — | `selected/04_sd_idle.png` (= `00_master.png` 복사) | 전투 대기는 00을 그대로 씀 |
| 05 | 2026-11-27 | — | `selected/05_sd_cast_skill.png` (1232×1632, 배경 제거) | 일반 비율 · 거의 정면에서 팔을 뻗음. 스패너가 왼손 · 왼쪽 발목 기어 (작아서 그대로 씀) |
| 07 | | | | |
| 10 | 2026-11-26 | — | `selected/10_cutin_idle.png` (1232×1632, 배경 제거) → `10_cutin_idle_1920x1080.png` | 스패너를 어깨에 · 입 다문 미소. 배치: 09와 두 눈 위치 · 간격을 맞춤 (71.2%로 줄여 (29, 20)에 붙임) |
| 11 | | | | |
| 12 | | | | |
| 13 | | | | |
| 14 | | | | |
| 15 | | | | |
| 03 | | | | |

**검수 기준**
- **외형:** 고글 달린 갈색 캡 · **오른쪽** 앞머리의 기어 머리핀 · 짧은 스트로베리 블론드 단발 · 초록 눈 · 흰 뾰족 깃과 초록 브로치 · **오른쪽** 허리 황동 통 · **왼쪽** 허리 기어 파우치 · **왼쪽** 허벅지 띠의 기어 · **왼쪽** 부츠의 큰 기어 · 발목과 벨트에는 기어 없음 · **왼쪽** 등의 증기통과 빨간 밸브 · 은색 스패너 1개
- **그림체:** 00과 나란히 놓고 비교. 얇은 선 · 평평한 셀 채색 · 파스텔 · 반짝이는 초록 안광. 번들거리거나 선이 두꺼우면 탈락
- **방향:** 오른쪽, 몸이 한 덩어리로 돌아감 (00 제외)
- 손 모양 (편집으로 고칠 수 있으면 통과) · 잘림 · 실루엣 · 규격 구도

웹 결과 상세에 시드가 보이면 메모 칸에 같이 적어 두세요 (상업 이용 기록용).
