# 적 · 배경 AI 주문서 (ChatGPT 이미지)

2026-12-04 시작. 저퀄이어도 되니 전부 AI로 채우는 것이 목표예요.
뽑은 원본은 `Art/Enemies/raw/` · `Art/Backgrounds/raw/`, 게임에 넣는 파일은 `MakeADeakGame/Assets/Resources/Enemies/` · `Resources/Backgrounds/`.
진행 표시: `[ ]` 아직 · `[x]` 뽑아서 넣음.

## 진행 (2026-12-15) — 전부 완료

- 마지막 1장 `event_deal` (수상한 거래)을 뽑아 넣음. **38장 전부 완료** (적 18 · 전투 배경 7 · 화면 배경 2 · 이벤트 삽화 11).
- 이벤트 삽화를 불러오는 곳: `JourneyMapView.EventArtKey` → `Scene` (왼쪽을 꽉 채우는 큰 삽화, 가운데를 잘라 보여 줌).

## 진행 (2026-12-07)

- 이벤트 삽화 5장 더 완료 (`event_broker` · `event_overload` · `event_archive` · `event_crusher` · `event_printer`). 계정 B가 다시 5장에서 한도 → **2026-12-08 오후 10:02 이후**.
- **남은 것은 `event_deal` (수상한 거래) 1장.** 38장 중 37장 완료.
- 이어서 뽑을 대화는 그대로: `https://chatgpt.com/c/6b12918d-7610-83ee-a9f2-e0e347359d21`

## 진행 (2026-12-06)

- 이벤트 삽화 5장 완료 (`event_engineer` · `event_freight` · `event_shop` · `event_spring` · `event_workshop`). 팀원 계정 B가 또 5장에서 한도 → **2026-12-07 오후 6:47 이후**.
- **남은 6장**: `event_broker` · `event_overload` · `event_archive` · `event_crusher` · `event_printer` · `event_deal`
- 이벤트 · 상점 창의 왼쪽 삽화 칸은 `JourneyMapView.ArtBody`가 그림 (그림이 없는 이벤트는 예전 창 그대로).
- 이어서 뽑을 대화: `https://chatgpt.com/c/6b12918d-7610-83ee-a9f2-e0e347359d21` (배경 대화, 계정 B)

## 진행 (2026-12-04)

- **27장 완료**: 적 18종 전부 · 전투 배경 7장 전부 · 화면 배경 2장. **남은 것은 이벤트 삽화 11장뿐.**
- 1차 (팀원 계정 A): 적 17 · 전투 배경 6을 뽑고 이미지 한도 → 2026-12-05 오후 5:39 이후 풀림.
- 2차 (팀원 계정 B, 같은 날 저녁): `gimmick_brander` · `guard`(밝게 다시, 옛 그림은 `Art/Enemies/raw/_old/guard_v1_dark.png`) · `battle_final` · `screen_hub` · `screen_map` 5장을 뽑고 한도 → 2026-12-05 오후 7:10 이후 풀림.
- 새 대화에서 화풍을 잇는 법: 이미 뽑은 모아보기 그림(`Docs/screenshots/2026-12-04_ai_enemies.jpg` · `_ai_backgrounds.jpg`)을 첫 프롬프트에 붙이고 `in exactly the same art style as the attached reference sheet` + `Draw ONE new enemy only, not a sheet`를 넣음. 2차에서 이렇게 해서 화풍이 맞았음.
- 실제로 보낸 문장은 아래 공통 프롬프트 앞에 `Create an image now with the image generation tool.`을 붙인 것. "앞으로 계속 이렇게"처럼 말하면 그림 대신 메모리만 저장하니 매번 완전한 문장으로 보냄.
- 적 몸 색은 `mid-tone steel gray body readable on a dark background` (첫 장이 너무 어두웠음).
- 뽑은 뒤: 원본을 raw 폴더에 넣고 `python Art/_tools/make_enemy_bg_art.py` (여백 자르기 · 크기 줄이기 · 배경의 땅 높이 재기).
- 게임 연결: 적 그림과 전투 배경 7종은 `EnemyArt.cs`가 불러옴 (그림이 없으면 예전 토큰 · 단색). 화면 배경 2종 · 이벤트 삽화는 아직 불러오는 곳이 없음 (UI를 바꿀 때 같이).

---

## 1. 적 (18종)

한 장(대기 그림)만 그려요. 피격 · 공격은 코드의 흔들림 · 번쩍임을 그대로 써요.

### 공통 프롬프트

```
Game enemy sprite for a 2D side-view card battle game, dystopian steampunk machine.
SUBJECT: {subject}
Style: bold clean dark outlines, flat cel shading with 2-3 tones, simple readable silhouette, low detail.
Colors: muted gunmetal and dark iron body, brass rivets and pipes, one accent color {accent} for lights and key parts.
Full body, the whole figure visible with empty margin around it, 3/4 side view FACING LEFT.
Transparent background. No ground shadow, no text, no UI, no frame, no other objects. Square image.
```

### 목록

| | 파일 | 적 | accent | subject |
|---|---|---|---|---|
| [x] | `drone_small` | 소형 드론 | steel blue | a tiny round scout drone with one top propeller, a single glowing lens eye and a tiny gun barrel |
| [x] | `drone_scout` | 정찰 드론 | steel blue | a hovering scout drone with twin rotors, a round riveted body, one big lens and an under-slung machine gun |
| [x] | `drone_escort` | 호위 드론 | steel blue | a heavy armored escort drone with shield plates on both sides, twin gun barrels and four rotors |
| [x] | `drone_training` | 훈련 드론 | hazard yellow | a training drone with yellow-black hazard stripes and a round bullseye target plate on its front, one rotor |
| [x] | `golem_training` | 훈련용 증기 골렘 | khaki brown | a bulky training golem with a boiler body, a small chimney, padded round fists and painted target marks |
| [x] | `guard` | 경비 기갑병 | blue-gray | a humanoid armored soldier automaton with a tall riot shield and a baton, helmet with one visor slit |
| [x] | `walker` | 순찰 보행기 | brown | a two-legged patrol walker machine with bird-like legs, a boiler cabin, a searchlight and steam vents |
| [x] | `knight` | 압력 기사 | copper orange | a tall knight automaton in riveted plate armor with a pressure tank on its back, a long steam lance and a pressure gauge on its chest |
| [x] | `dragon` | 강철 증기룡 | rust red | a huge mechanical dragon built from riveted steel plates and boilers, segmented tail, furnace glow in its chest, steam venting from its jaws |
| [x] | `cpu` | CPU | cold blue | a towering stationary command machine: a monolithic column of vacuum tubes, punch-card slots and cables, one huge cold lens, antenna arrays and small gun turrets, silent and ominous |
| [x] | `amelcanto` | 아멜칸토 (임시) | crimson magenta | a faceless tall gentleman silhouette in a tailcoat and top hat holding a paintbrush like a conductor's baton, marionette strings hanging from his fingers, a large empty gilded picture frame floating behind him |
| [x] | `gimmick_junk` | 고철 투척기 | violet | a squat machine with a catapult arm and a hopper full of scrap metal |
| [x] | `gimmick_drain` | 코스트 흡수기 | violet | a machine with a big vacuum hose and a glass tank filling with glowing steam |
| [x] | `gimmick_seal` | 색 봉인 드론 | violet | a hovering drone carrying a large wax-seal stamp and a padlock, with a color-wheel lens |
| [x] | `gimmick_watcher` | 감시 장치 | violet | a tripod surveillance device with one big eye-like camera lens, several small lenses and a counter dial |
| [x] | `gimmick_leak` | 증기 누출기 | violet | a cracked boiler on short legs with leaking pipes spraying steam and red valve wheels |
| [x] | `gimmick_shredder` | 손패 분쇄기 | violet | a machine with a wide shredder mouth of rotating blades, paper strips hanging from it |
| [x] | `gimmick_brander` | 녹 낙인기 | violet | a rusty machine with a furnace belly and one long arm ending in a red-hot branding iron |

> 아멜칸토의 생김새는 스토리에서 정해요. 지금 그림은 자리를 채우는 임시 실루엣이에요.

---

## 2. 배경 (20장)

### 공통 프롬프트 — 전투 · 화면

```
Wide landscape background painting for a 2D side-view card battle game, dystopian steampunk world.
SCENE: {scene}
Style: simple painterly, low detail, soft edges, heavy smog and haze.
Colors: dark and desaturated (deep navy, soot brown), only a few dim amber or {light} lights.
Composition: horizon a little below the middle. The bottom 40% is a plain dark flat ground with almost no detail (game UI covers it).
No characters, no people, no text, no UI, no frame.
```

### 전투 (7)

| | 파일 | 쓰는 곳 | light | scene |
|---|---|---|---|---|
| [x] | `battle_training` | 튜토리얼 · 프롤로그 | amber | an indoor training yard of a depot: brick walls with steam pipes, target dummies, sandbags, a dusty skylight |
| [x] | `battle_act1` | 1막 일반 | amber | an elevated railway running through a smog-choked factory district at dusk, tall chimneys and gas lamps far away |
| [x] | `battle_act1_elite` | 1막 정예 | amber | a railway checkpoint gate with iron barricades, a watchtower and searchlight beams in the smog |
| [x] | `battle_act1_boss` | 1막 보스 (강철 증기룡) | furnace red | inside a giant locomotive roundhouse hangar, huge boilers, hanging chains, a furnace glowing deep in the dark |
| [x] | `battle_act2` | 2막 일반 | cold blue | a rail tunnel inside a machine city core, endless walls of pipes, cables and vacuum tubes |
| [x] | `battle_act2_boss` | 2막 보스 (CPU) | cold blue | a vast cathedral-like control hall, rows of giant vacuum tubes fading into darkness, one cold light high above |
| [x] | `battle_final` | 최종 보스 (아멜칸토) | crimson | an enormous dark painter's atelier, giant canvases draped in cloth, marionette strings hanging from above, crimson curtains |

### 화면 (2)

| | 파일 | 쓰는 곳 | light | scene |
|---|---|---|---|---|
| [x] | `screen_hub` | 허브 | amber | a small workshop office at night seen from inside: a workbench with tools, hanging lamps, a round window. Very low contrast, the whole image dark (menu panels cover it) |
| [x] | `screen_map` | 여정 지도 | amber | a flat old worn railway route chart paper texture, dark sepia, faint grid lines and compass rose, no route labels, evenly dark with no focal point |

### 이벤트 삽화 (11) — 2차

공통 프롬프트의 Composition 줄을 `Composition: one clear subject in the center, simple.`로 바꿔요.

| | 파일 | 이벤트 | scene |
|---|---|---|---|
| [x] | `event_workshop` | 정비소 | a small trackside repair workshop with a workbench, wrenches and a glowing forge |
| [x] | `event_engineer` | 떠돌이 기술자 | a wandering engineer's hand cart loaded with tools and spare parts under a lantern |
| [x] | `event_freight` | 버려진 화물칸 | an abandoned freight car on a siding with its door half open and crates inside |
| [x] | `event_spring` | 증기 온천 | a steaming hot spring pool between rusty pipes and rocks |
| [x] | `event_broker` | 암시장 중개상 | a back-alley black market stall with a curtain, a lantern and goods under a cloth |
| [x] | `event_overload` | 과부하 실험 장치 | an overloaded experimental machine with sparking coils and a needle in the red zone |
| [x] | `event_archive` | 설계 도면 보관소 | a blueprint archive room with rolled drawings in shelves and a drafting table |
| [x] | `event_crusher` | 고철 분쇄기 | a giant scrap crusher with toothed rollers and a pile of scrap |
| [x] | `event_printer` | 복제 인쇄기 | an old duplicating printing press with a card coming out of its rollers |
| [x] | `event_deal` | 수상한 거래 | a briefcase left under a single street lamp in the fog |
| [x] | `event_shop` | 상점 | a small trackside shop counter with shelves of gears and gadgets and a hanging sign with no letters |
