---
name: pixai-character-art
description: Make SteamPunkCard character art with PixAI (Tsubaki.3 reference images, palettes, inpaint/outpaint, video). Use when the user wants a new or redrawn character illustration, SD sprite, cut-in, card art, profile art, expression set or turnaround through PixAI, or asks for PixAI prompts/settings. Works on a free account (writes web order sheets) and drives the PixAI API through the pixai-studio MCP tools once an API key exists.
---

# PixAI 캐릭터 아트 (SteamPunkCard)

사용자에게는 **한국어**로 말하고, PixAI에 넣는 프롬프트는 **영어 문장**으로 씁니다 (Tsubaki 계열은 자연어 모델, Prompt Helper를 끄고 정확히 제어).

## 0. 시작할 때 항상

1. `pixai_status` 호출 → **API 키 유무**로 모드를 정합니다.
   - 키 없음 = **무료 모드**: 생성은 사용자가 pixai.art 웹에서 합니다. 나는 주문서(설정+프롬프트)를 만들고, 결과를 받아 검수·정리·기록합니다.
   - 키 있음 = **API 모드**: `pixai_generate_image` 등으로 직접 생성합니다. 생성마다 크레딧이 빠지니 **한 번에 여러 작업을 보내기 전에 계획(장 수·예상 작업 수)을 사용자에게 확인**받습니다.
2. 프로젝트 자료를 읽습니다.
   - `Docs/Art/캐릭터_아트_가이드.md` — 만들어야 할 전체 목록과 규격 (SD · 컷인 · 카드 원화 · 소개 원화 · 아이콘 · 이펙트)
   - `Docs/Characters/<영문이름>.md` — 성격, 카드 목록, 카드 색
   - `Docs/Art/<이름>_아트.md`, `Docs/Art/<이름>_AI프롬프트.md`가 있으면 그것 (로제타가 견본)
   - 레퍼런스 그림: `Art/Characters/<영문이름>/ref/`
3. 캐릭터 **외형 블록**(12~20개 고정 특징을 한 문장으로)을 먼저 확정합니다. 모든 프롬프트 앞부분에 이 블록을 똑같이 붙입니다. 로제타 예: `Rosetta, a young steampunk engineer girl, brown hair with bangs and a low side ponytail tied on one side, bright green eyes, dark brown leather hunting cap with a brass gear ornament on the front, ...`

## 1. 파이프라인 (가이드 체크리스트 순서)

| 단계 | 만들 것 | PixAI 기능 | 크기 (Tsubaki.3, API width×height) | 웹 비율 |
|---|---|---|---|---|
| A | **마스터 시트**: 정면·3/4·옆·뒤 턴어라운드 + 표정 4~6개 + 소품 클로즈업 | 레퍼런스(원화 1~2장) + `clean-flat-illustration` 또는 `flat-anime-pastel` 스타일 + 캐릭터 팔레트 | 2496×1408 | 16:9 |
| B | 소개 원화 (흰 배경 / 배경 있음) | 레퍼런스 = 원화 + A 시트 | 2048×2048 | 1:1 |
| C | SD 대기 → 공격 · 스킬 · 피격 (필살기 = 스킬 시전, 전투 불능 그림 없음 · 11-27) | 레퍼런스 = A 시트 + **먼저 뽑은 SD 대기**, 스타일 `chibi` | 1408×1408 | 1:1 |
| D | 컷인 시전 → 컷인 대기 | 레퍼런스 = A 시트 + 먼저 뽑은 컷인 | 1920×1088 (뽑은 뒤 1080으로 자름) | 16:9 |
| E | 카드 원화 (카드마다, 파생 포함) | 레퍼런스 = A 시트, **카드 색 팔레트** | 1408×2016 (1400×2000으로 자름) | 2:3 |
| F | 표정 차분 · 손 수정 · 소품 교체 | 웹: Change Emotion / Handfix / Face Fix. API: `pixai_make_mask` → `pixai_inpaint` | 원본 크기 | — |
| G | 대기 모션 참고 영상 (선택, 멤버 전용) | `pixai_image_to_video` loop=true | — | — |
| H | 캐릭터 LoRA (선택, 장기) | 웹 LoRA 학습만 가능 (API 없음) | — | — |

> 무료 모드에서는 이 표보다 [주문서 양식](reference/order-sheet-template.md)의 규칙이 우선이에요 (레퍼런스 없이 글로만, 01 뒷모습 시트 없음, 컷인 앞쪽 3/4).

규칙 (가이드에서):
- **전부 오른쪽(적)을 보게**. 결과가 왼쪽을 보면 좌우반전 말고 다시 뽑습니다 (소품 위치가 바뀜). 프롬프트에 `facing right`, `looking toward the right side of the frame`을 꼭 넣고 네거티브에 `facing left, looking left`.
- SD · 소개 원화(투명용)는 `plain white background, single character, full body, feet at bottom center`. 배경은 **사용자가 직접 지웁니다** (내 자동 컷아웃보다 깨끗함) — Background Remover는 권하지 말고, 원하면 선택지로만.
- 컷인: `half body from the waist up, seen from 3/4 behind, character placed on the left 40% of the image, right side of the image empty`.
- 카드 원화: 얼굴과 핵심 동작은 **위쪽 55%** (`face and main action in the upper half of the image`). **카드 색 = 그림 색** — 카드 원화에만 그 카드 색 팔레트를 적용 (SD·컷인·소개 원화는 캐릭터 기본 톤).
- 같은 캐릭터의 카드 원화끼리는 구도를 바꿉니다 (정면 · 옆 · 클로즈업 · 소품 확대).
- 실루엣 우선: SD는 화면에서 120~150px로 작게 보이니 모자·무기·머리 모양처럼 큰 형태를 강조.

## 2. 레퍼런스 쓰는 법 (Tsubaki.3 contextImages / 웹 Smart Reference)

- 최대 3장. 프롬프트에서 순서대로 **API는 `image1`, 웹은 `@image1`**.
- 쓸 문장 틀: `Draw the character from image1 <새 장면/포즈>. Keep <유지할 것 2~3개를 구체 사물로> exactly as in image1.` 포즈를 따로 줄 때: `... in the pose shown in image2.`
- 레퍼런스와 같은 비율로 뽑습니다 (세로 레퍼런스에 가로 비율을 주면 여백 막대가 생김). 비율이 다르면 레퍼런스를 시트(A)로 바꾸세요.
- 레퍼런스는 4000px 미만. 정면·3/4의 선명한 그림을 씁니다. 뒷모습이 필요한 컷(컷인)은 A 시트의 뒷모습을 레퍼런스로.
- **스노우볼**: 4장 생성 → 가장 닮은 1장 선택 → 그 결과의 media ID(API) 또는 파일(웹)을 다음 레퍼런스로.
- Tsubaki.3 레퍼런스와 LoRA는 함께 못 씁니다. 스타일 LoRA가 필요하면 LoRA로 시드 이미지를 만든 뒤 그 이미지를 레퍼런스로.

## 3. 팔레트

- 캐릭터마다 **테마색 1 + 보조색 1**을 `<이름>_아트.md`에 기록하고, Tsubaki.3 `color_palette`의 `character`에 넣습니다.
- 카드 원화: 카드 색별 `overall` 팔레트. 예) 노랑 카드 `#E8B830 40, #F6D97A 20, #8A5A22 20, #FFF3D0 20` / 보라 카드 `#7A3FB8 40, #C59BEA 20, #3A1E5C 20, #F0A040 20` (스팀펑크 금속 톤 유지). 공식 프리셋은 `pixai_color_palettes`로 확인 ('꿀빛 황혼'은 노랑 카드에 어울림).

## 4. 무료 모드 진행법 (키 없음)

1. 만들 그림을 정하면 각 그림마다 `pixai_generate_image`를 그대로 호출합니다. 키가 없으니 자동으로 **dry run**이 되어 "웹에서 그대로 하는 법"(모델·비율·모드·스타일·레퍼런스 첨부 순서·팔레트·장 수·프롬프트)이 나옵니다.
2. 그 결과를 모아 `Docs/Art/<이름>_PixAI주문서.md`로 씁니다. **양식은 [reference/order-sheet-template.md](reference/order-sheet-template.md)를 그대로 따릅니다** (견본: `Docs/Art/로제타_PixAI주문서.md` 2026-11-27판). 섹션 순서: 개정 내역 → 기준 그림 · 상업 이용 기록 → 디자인 요약(좌우 쪽 포함) → 크레딧 → 진행 순서 → 공통 규칙 · LoRA → 팔레트 → 공통 블록(스타일 · 전신용/상반신용 캐릭터 · 공통 네거티브) → 그림별 섹션 → 막혔을 때 → 고르기 기록 · 검수 기준. 그림 한 장 섹션: 제목, Flash/Pro 상태 칸(`[ ]`), 설정 표(비율 · Smart Reference · 팔레트 · 저장), 주의점, `[Style]` → `[Camera and pose]` → `[Character]` → `[Scene]` → `[Layout]` 프롬프트(3,000자 안쪽), 네거티브.
   - 양식의 규칙(레퍼런스 기본 없음, 흐린 파스텔 배경으로 뽑고 나중에 지움, 컷인은 앞쪽 3/4, Flash 시험 → Pro 1번)이 위 1~3절과 다르면 **양식을 따릅니다** (로제타 11-24 ~ 11-27 시험 결과).
3. **크레딧 예산**: 무료는 하루 10,000 크레딧. 화면의 Generate 버튼에 표시되는 비용을 기준으로, 4장 일괄(2장 값)이 유리하다고 안내합니다. 하루 몇 장을 뽑을지 순서를 주문서 맨 위에 적어 줍니다 (A 시트 → SD 대기 → 컷인 시전 순서가 가장 효율적: 이후 그림의 레퍼런스가 되므로).
4. 사용자가 받은 결과를 `Art/Characters/<영문이름>/ai_src/`에 넣으면, Read로 열어 보고 **외형 일치(모자·머리·눈색·소품), 방향(오른쪽), 손, 잘림**을 검수해 최선을 고르고, 다시 뽑을 것은 프롬프트를 고쳐 줍니다.
5. 웹에서만 되는 심층 기능은 [reference/web-features.md](reference/web-features.md)의 절차를 사용자에게 그대로 안내합니다 (Change Emotion, Handfix, Face Fix, Variation, Image to Prompt, Reference Pro/Edit Pro, ControlNet, LoRA 학습, 업스케일, PixAI Studio).
6. 웹에서 생성한 것도 기록: 주문서의 해당 칸에 날짜·모델·시드(웹 결과 상세에 표시)·레퍼런스 파일을 적습니다.

## 5. API 모드 진행법 (키 있음)

- `save_dir`: `Art/Characters/<영문이름>/pixai/<단계>` (예: `.../pixai/sd`), `file_prefix`: `<이름>_<그림>` (예: `colstin_sd_idle`).
- 기본값: `model=tsubaki3`, `batch_size=4`, `prompt_helper=disable`, `mode`는 탐색 `standard` → 최종 `pro`. 시드가 마음에 들면 `seed` 고정 후 프롬프트만 바꿔 비교.
- 결과의 **출력 media ID**를 다음 `reference_images`에 그대로 넘깁니다 (재업로드 없음). 로컬 파일 경로를 넘기면 비공개 임시 파일로 자동 업로드.
- 결과 썸네일이 대화에 같이 오므로 바로 검수하고, 고른 파일을 `ai_src/`로 옮겨 기존 조립 스크립트(`Art/_tools/assemble_rosetta_ai.jsx` 류)로 넘깁니다.
- 손·얼굴 국소 수정: `pixai_make_mask`(영역은 0~1 비율 가능, 원본은 8비트 PNG) → `pixai_inpaint` (strength 0.3~0.5). 전체를 살짝 다듬기: 마스크 없이 `pixai_inpaint` + `sdedit_preset` (`original`, `following`, `moreFollowing` …).
- 세로 그림을 컷인/배너로 넓히기: `pixai_outpaint_canvas` → `pixai_inpaint(fill_type="outpaint")`. 인페인트는 가로세로 512~2048, 32 배수.
- 커스텀 width/height 전에 `pixai_size_config`로 범위·step 확인 (Tsubaki.3: 512~2496, step 16).
- 오류는 도구가 한국어 힌트를 붙여 줍니다. `WAITING_NUM_EXCEEDED`면 앞 작업을 기다린 뒤 보냅니다. 폴링은 도구가 2초 간격으로 알아서 합니다.
- 모든 생성은 `save_dir/pixai_log.jsonl`에 모델·요청·시드·출력이 남습니다 (상업 이용 기록용).

## 6. 권리 · 공개 (매번 짧게 상기)

- 가장 깨끗한 경로: **공식 모델 + 커뮤니티 LoRA 미사용(또는 COMMERCIAL 허용 + 원작 캐릭터/작가 화풍 아님) + 오리지널 캐릭터 + 본인 그림만 레퍼런스**. `pixai_search_models`는 `permitted_use=COMMERCIAL`로.
- 웹에서 생성물을 게시하지 말 것 (미공개 캐릭터 프롬프트가 공개됨). 게시한다면 Hide Prompt. API 생성물은 원래 비공개.
- 사람이 리터치·합성할수록 권리 입장이 강해집니다 (사용자는 Photoshop으로 배경 제거·조립을 직접 함).
- Steam 출시 시 Steamworks 콘텐츠 설문에 **사전 생성(Pre-Generated) AI 콘텐츠**로 공개.

## 7. 끝낼 때

- `Docs/Art/<이름>_아트.md`(테마색·소품·카드별 이펙트)와 주문서/로그가 최신인지 확인.
- 가이드 체크리스트 중 남은 항목을 알려 줍니다.
