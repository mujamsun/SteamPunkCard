# 로컬 AI 이미지 생성 모델 가이드

> 이 PC(RTX 4080 SUPER 16GB)의 ComfyUI에 설치된 모델 정리입니다. 모델 특징, 프롬프트 쓰는 법, 상업적 사용 가능 여부를 담았습니다.
> 작성일: 2026-12-15. 라이선스는 이날 각 모델의 Hugging Face 페이지를 기준으로 확인했습니다.
> 라이선스 부분은 법률 자문이 아닙니다. 출시 전에는 원문을 다시 확인하세요.

---

## 1. 한눈에 보기

| 명령어 | 모델 | 용도 | 속도 (장당) | 기본 해상도 | **상업적 사용** |
|---|---|---|---|---|---|
| `zimage` | Z-Image Turbo | 빠른 범용 생성 (실사, 일러스트, 소품, 아이콘) | 약 6초 | 1024×1024 | ✅ 가능 (Apache 2.0) |
| `qwen` | Qwen-Image 2512 | 긴 설정표를 정확히 따르는 생성, 그림 속 글자 | 45~90초 | 1328×1328 | ✅ 가능 (Apache 2.0) |
| `qedit` | Qwen-Image-Edit 2511 | 기존 그림 수정 (지우기, 옷 바꾸기 등) | 약 130초 | 입력 그림 크기 | ✅ 가능 (Apache 2.0) |
| `wan` | Wan 2.2 TI2V 5B | 5초 영상 (글이나 그림에서 시작) | 5초 영상에 약 3.5분 | 1280×704 | ✅ 가능 (Apache 2.0) |
| `illustrious` | Illustrious XL v2.0 | 애니메이션 그림체 (태그 방식) | 약 6초 | 1024×1024 | ⚠️ 조건부 (CreativeML OpenRAIL-M) |
| `noob` | NoobAI XL 1.1 | 애니메이션 그림체, 캐릭터와 화풍 지식이 많음 | 약 6초 | 1024×1024 | ⚠️ 조건부 (FAIPL-1.0-SD) |
| `flux` | FLUX.1 dev (FP8) | 고품질 일러스트와 실사 | 약 19초 | 1024×1024 | ❌ 출시 자산에는 쓰지 않기를 권장 (비상업 라이선스) |
| `kontext` | FLUX.1 Kontext dev | 그림 수정 (빠르지만 결과가 흐려짐) | 약 30초 | 입력 그림 크기 | ❌ 출시 자산에는 쓰지 않기를 권장 (비상업 라이선스) |

**게임에 넣을 자산은 `zimage`, `qwen`, `qedit`, `wan`으로 만드세요.**
`flux`와 `kontext`는 포트폴리오나 시안용으로만 쓰세요.

---

## 2. 상업적 사용 상세

| 모델 | 라이선스 | 모델 상업 사용 | 생성물(그림·영상) 상업 사용 | 확인한 내용과 주의점 |
|---|---|---|---|---|
| Z-Image Turbo | Apache 2.0 | 가능 | 가능 | HF 페이지에는 라이선스 이름만 있고, 생성물에 대한 언급은 없습니다. Apache 2.0은 생성물을 제한하지 않습니다. |
| Qwen-Image 2512 | Apache 2.0 | 가능 | 가능 | 페이지에 추가 조건이 없습니다. |
| Qwen-Image-Edit 2511 | Apache 2.0 | 가능 | 가능 | 페이지에 "licensed under Apache 2.0"이라고 적혀 있습니다. |
| Wan 2.2 TI2V 5B | Apache 2.0 | 가능 | 가능 | 페이지에 생성물에 권리를 주장하지 않는다고 명시돼 있습니다. 쓰는 사람이 책임지고, 불법이거나 유해한 콘텐츠는 금지입니다. |
| Illustrious XL v2.0 | CreativeML OpenRAIL-M (HF 표기) | 일반적으로 가능 | 일반적으로 가능 | OpenRAIL-M은 생성물에 권리를 주장하지 않고, 금지 용도 목록(Attachment A)만 있는 라이선스입니다. **이 모델에 붙은 원문은 따로 확인하지 못했습니다.** 출시 전에 원문을 확인하세요. |
| NoobAI XL 1.1 | Fair AI Public License 1.0-SD | 명시적 제한 없음 | 라이선스 적용 대상이 아님 | 라이선스 원문에 "output은 이 라이선스가 다루지 않는다"고 돼 있습니다. 금지 용도(차별, 명예훼손 등)는 있습니다. 모델을 고쳐서 배포하면 같은 라이선스로 공개해야 합니다. |
| FLUX.1 dev | FLUX.1 [dev] Non-Commercial License v1.1.1 | **불가** (비상업 목적만 허용) | **조항끼리 충돌** | 2(d)조는 생성물을 상업 목적으로 써도 된다고 합니다. 반면 4(a)(i)조는 모델이 만든 데이터를 상업·프로덕션 목적으로 쓰는 것을 금지하고, 1(c)조는 수익이 나는 사용을 비상업 목적에서 뺍니다. 판매용 게임에 쓰려면 BFL(bfl.ai)의 상업 라이선스가 필요합니다. 배포할 때는 출처 표기 의무(3(b)조)도 있습니다. |
| FLUX.1 Kontext dev | FLUX.1 [dev] Non-Commercial License | **불가** | FLUX.1 dev와 같은 문제 | 페이지에 필터나 사람의 검수를 반드시 거쳐야 한다고 돼 있습니다. |

### 출시할 때 공통으로 주의할 점
- **Steam AI 공개:** Steam에 올릴 때는 AI로 만든 콘텐츠를 썼는지 신고해야 합니다(콘텐츠 설문의 AI 항목).
- **저작권 보호:** 국가에 따라 AI로만 만든 그림은 저작권 보호를 받기 어렵습니다. 사람이 덧그리거나 편집하면 보호받을 가능성이 커집니다.
- **기존 IP 침해:** 모델 라이선스와 별개로, 실제 작가 이름(화풍 태그)이나 기존 게임·애니 캐릭터를 넣어 만든 그림은 침해 위험이 있습니다. 특히 `illustrious`와 `noob`의 작가·캐릭터 태그를 조심하세요.
- **원작 그림 편집:** 공식 일러스트 같은 남의 그림을 `qedit`으로 고친 결과물은 원작의 저작권이 그대로 남습니다. 출시 자산이나 본인 창작물로 쓰지 마세요.

---

## 3. 실행 방법

```powershell
C:\AI\gen.bat <명령어> "<프롬프트>" [옵션]
```

| 옵션 | 설명 |
|---|---|
| `-n 4` | 4장 생성 |
| `--width 1024 --height 1536` | 크기 지정 (8의 배수) |
| `--seed 1234` | 같은 결과를 다시 뽑을 때 |
| `--steps`, `--cfg` | 품질과 프롬프트 반영 강도 조절 |
| `--negative "..."` | 네거티브 프롬프트 (`qwen`, `illustrious`, `noob`, `wan`에서 효과 있음) |
| `--image 파일` | `qedit`, `kontext`, `wan`의 입력 그림 |
| `--seconds 5` | `wan` 영상 길이 |
| `--raw` | `illustrious`와 `noob`의 자동 품질 태그 끄기 |
| `--open` | 끝나면 결과 열기 |

결과물은 `C:\AI\ComfyUI\ComfyUI\output\gen\`에 저장됩니다.
서버가 꺼져 있으면 자동으로 켜집니다.

---

## 4. 모델별 프롬프트 쓰는 법

**공통 원칙**
- **영어로 쓰세요.** Qwen도 한국어보다 영어 결과가 좋았습니다.
- 순서는 **대상 → 생김새·세부 → 옷·소품 → 포즈·구도 → 스타일 → 조명 → 배경**이 좋습니다.
- 빼고 싶은 것은 본문에 "no text, no shadow"처럼 적으세요. 네거티브 프롬프트가 안 먹는 모델(`zimage`, `flux`)에서도 통합니다.
- 장수를 늘려(`-n 4`) 고르는 편이 프롬프트를 계속 고치는 것보다 빠릅니다.

### `zimage`: Z-Image Turbo
- **특징:** 가장 빠릅니다. 실사, 일러스트, 소품, UI 아이콘에 두루 무난합니다. 시안을 대량으로 뽑을 때 좋습니다.
- **쓰는 법:** 자연스러운 영어 문장으로 씁니다. cfg가 1이라 네거티브 프롬프트는 효과가 거의 없습니다.
- **예시:**
  `A vintage brass film reel, round disc with five large round holes, front view, centered, Victorian steampunk game UI icon, polished antique brass with dark soot-brown shading, isolated on a pure flat white background, no shadow, no text`

### `qwen`: Qwen-Image 2512
- **특징:** 긴 설정을 가장 정확하게 따릅니다. 옷을 겹쳐 입은 순서, 좌우 구분, 색 지정, 그림 속 글자까지 맞춥니다. 대신 느립니다.
- **쓰는 법:** 설정표를 그대로 옮기듯 아주 자세한 영어로 씁니다. 네거티브 프롬프트도 먹힙니다.
- **예시:**
  `Full-body character concept art of a tall slim man with ash-grey slicked-back hair and reddish-brown eyes, one-sided smirk. He wears a black high-neck shirt under a burgundy shirt, a crimson tie, an antique gold waistcoat and a dark purple pinstripe three-piece suit. His LEFT arm is a crimson metal prosthetic; his RIGHT hand wears a black leather glove. Plain light grey background, game character sheet style.`
- **팁:** 좌우는 대문자 LEFT와 RIGHT로 강조하세요. 세로 그림은 `--width 1104 --height 1472`를 추천합니다.

### `qedit`: Qwen-Image-Edit 2511 (그림 수정)
- **특징:** 원본의 얼굴, 포즈, 그림체를 가장 잘 지키면서 고칩니다.
- **쓰는 법:** "바꿀 것 + 지킬 것"을 함께 씁니다. 한 번에 1~2가지만 바꾸고, 위치를 구체적으로 적으세요.
- **예시:**
  `Remove the earring from his left ear. Keep the face, hair, pose, clothing and background exactly the same.`
  `Add an antique gold waistcoat visible only inside the V opening of his purple pinstripe jacket. Do not change the jacket.`
- **팁:** 작은 부분을 고칠 때는 그 부분을 잘라 크게 키운 뒤 고치고 다시 붙이면 더 정확합니다.

### `wan`: Wan 2.2 (영상)
- **특징:** 1280×704, 24fps 영상을 만듭니다. `--image`를 주면 그 그림에서 시작합니다.
- **쓰는 법:** 장면 묘사보다 **움직임과 카메라**를 씁니다.
- **예시:**
  `The man slowly turns his head toward the camera and smirks, his coat sways slightly, camera slowly pushes in, cinematic lighting`

### `illustrious`, `noob`: 애니메이션 그림체 (SDXL 계열)
- **특징:** 애니메이션과 일러스트 그림체가 강하고 빠릅니다. `noob`이 캐릭터와 화풍을 더 많이 압니다. 문장은 잘 이해하지 못해서 좌우 구분이나 겹친 옷 순서처럼 세밀한 지시는 약합니다.
- **쓰는 법:** 단부루 태그를 쉼표로 나열합니다. 인원수 → 캐릭터 특징 → 옷 → 포즈 → 배경 순서가 좋습니다. 품질 태그(`masterpiece, best quality...`)는 자동으로 붙습니다.
- **예시:**
  `1boy, solo, tall, slim, grey hair, slicked back hair, red eyes, smirk, black turtleneck, crimson necktie, gold vest, purple suit, pinstripes, mechanical arm, black gloves, standing, full body, simple background`
- **팁:** 출시할 자산에는 작가 이름 태그나 기존 캐릭터 이름 태그를 쓰지 마세요(2장 참고).

### `flux`: FLUX.1 dev
- **특징:** 그림 품질이 높고 손 묘사가 안정적입니다. **비상업 라이선스라 포트폴리오와 시안용**입니다.
- **쓰는 법:** 길고 묘사적인 영어 문장으로 씁니다. 네거티브 프롬프트는 쓸 수 없습니다. `--guidance`(기본 3.5)를 높이면 프롬프트를 더 따릅니다.

### `kontext`: FLUX.1 Kontext dev
- **특징:** 그림을 지시문으로 고칩니다. `qedit`보다 빠르지만 결과가 흐리고, 원본이 덜 유지됩니다. **비상업 라이선스**입니다.
- **쓰는 법:** `Change the coat to deep red. Keep everything else unchanged.`처럼 시키는 문장으로 씁니다.

---

## 5. 자주 하는 작업 요령

### 투명 배경 PNG (아이콘, UI)
설치된 모델은 투명 배경을 바로 만들지 못합니다. 그래서 두 단계로 만듭니다.
1. `isolated on a pure flat white background, no shadow, no ground`를 넣어 흰 배경에 그립니다.
2. 배경을 잘라 내 투명 PNG로 만듭니다. 이 PC의 Claude에게 "배경 잘라서 투명 PNG로"라고 요청하면 됩니다. 컬러판과 모양이 똑같은 흰색 단색 실루엣도 함께 만들 수 있습니다.

### 원하는 그림이 안 나올 때
- 세부를 정확히 맞춰야 하면 `qwen`으로 바꾸세요.
- 수정은 `kontext`보다 `qedit`이 낫습니다.
- 같은 seed로 프롬프트만 조금씩 바꾸면 차이를 비교하기 쉽습니다.

---

## 6. 다른 컴퓨터에서 요청하기
- 다른 컴퓨터의 Claude Code 세션(원격 제어 켜짐)이 에이전트 목록에서 **'로컬 AI 이미지 생성하기 [31088a]'** 세션을 찾습니다.
- 그 세션에 SendMessage로 요청합니다. 무엇을, 어떤 모델로, 몇 장 필요한지 적으세요.
- **SteamPunkCard 세션에서는:** 요청하는 세션의 원격 제어를 먼저 켜고(`set_remote_control`, `self`), `to` = `session_01NzrcDtUBwf1PRf8jfe6Te8`('SteamPunkCard 이미지 작업', 이미지 전담 하위 세션)로 보냅니다. 닿지 않으면 원래 세션 `session_01NzrcDu8mfmBDota5DYefzK`로 보냅니다. 요청 형식은 `Docs/허브_현황.md` 0절의 `[이미지 요청]`을 따릅니다. (목록에 보이는 이름과 [ ] 안 짧은 번호는 바뀔 수 있습니다. 12-15 기준 'SteamPunkCard 이미지 작업', 원래 세션은 '로컬 AI 이미지 생성하기 [52cf9e]'.)
- 결과는 구글 드라이브 **'AI 생성 그림'** 폴더 안에 요청 이름으로 만든 하위 폴더에 올라오고, 링크가 답장으로 옵니다.
- 이 PC와 Claude 앱이 켜져 있어야 요청을 받을 수 있습니다.

---

### 라이선스 출처 (2026-12-15 확인)
- https://huggingface.co/Tongyi-MAI/Z-Image-Turbo
- https://huggingface.co/Qwen/Qwen-Image-2512
- https://huggingface.co/Qwen/Qwen-Image-Edit-2511
- https://huggingface.co/Wan-AI/Wan2.2-TI2V-5B
- https://huggingface.co/OnomaAIResearch/Illustrious-XL-v2.0
- https://huggingface.co/Laxhar/noobai-XL-1.1 · https://freedevproject.org/faipl-1.0-sd/
- https://huggingface.co/black-forest-labs/FLUX.1-dev/blob/main/LICENSE.md
- https://huggingface.co/black-forest-labs/FLUX.1-Kontext-dev
