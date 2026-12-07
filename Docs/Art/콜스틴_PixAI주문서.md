# 콜스틴 PixAI 주문서 (웹 생성)

처음 만든 날: 2026-12-01 · 2차 개정: 2026-12-01 (사용자가 직접 생성한 그림을 00으로 확정, 디자인을 다시 추출) · 3차 개정: 2026-12-02 (05 스킬 시전 확정, 04 대기 · 07 피격을 다시 씀, 유리관은 "정확히 다섯 개" · 안테나는 "화면 오른쪽"으로 고침) · **12-02: 04 전투 대기 · 05 스킬 시전(관 색만 고침) · 07 피격을 게임에 넣음 → 전투 그림 3장 완료** · 00 · 04 · 05 · 07 확정 → 다음은 09 · 10 컷인 · **4차 개정: 2026-12-02 (09 · 10 컷인을 다시 씀: 몸은 정면, 두 손의 위치를 화면 기준으로 적음. 06 · 11 · 14도 같은 식으로 고침)** · **12-02: 10 컷인 대기 확정 · 게임에 넣음 (`cutin_idle.png`) · 00으로 소개 원화와 얼굴 아이콘을 만들어 게임에 넣음 (`profile.png` · `icon_round.png` · `icon_square.png`)** · **12-02: 09 컷인 시전 확정(관 색만 고침) · 게임에 넣음 (`cutin_cast.png`) → 컷인 2장 완료** · **5차 개정: 2026-12-02 (카드 11 ~ 14를 다시 씀: 외모가 잘 보이게 네 장 모두 정면 · 카드 색은 배경과 빛에만 · 이펙트는 뒤로)** · **12-02: 11 신호 교신 카드 원화 확정 · 게임에 넣음 (`card_k_signal.png`)** · **12-03: 카드 12 전파 증폭 · 13 대량 발주 · 14 우회 통신 확정 · 게임에 넣음 → 필수 그림 전부 완료. 우회 통신 카드의 머리를 리더 스킬 버튼 그림 `icon_leader.png`로 넣음**
참고 자료: [캐릭터 아트 가이드](캐릭터_아트_가이드.md) · [콜스틴 아트 시트](콜스틴_아트.md) (테마색 · 게임 이펙트 설명) · [콜스틴 설정 · 카드](../Characters/Colstin.md) · [마리엔 주문서](마리엔_PixAI주문서.md) · [카스틸 주문서](카스틸_PixAI주문서.md) · [로제타 주문서](로제타_PixAI주문서.md)
1차 주문서: `_backup_before_colstin_design_2026-12-01/Docs/Art/콜스틴_PixAI주문서_1차.md`

## 이번 개정에서 바뀐 것

| 무엇 | 1차 | 2차 | 이유 |
|---|---|---|---|
| 00 기준 그림 | 아직 없음 (새로 뽑을 예정) | **사용자가 준 그림이 00** (`selected/00_master.webp`) | 12-01 사용자: 참고 그림도 직접 생성한 그림이니 그걸 00으로 |
| 소매 | 오른팔 반소매 · 왼팔 긴소매 | **같은 긴소매 재킷에서 오른쪽 소매만 팔꿈치 위로 접어 올림** | 12-01 사용자 지적. 확대해 보면 접힌 넓은 단이 보임 |
| 장갑 | 오른손만 | 그대로. **접은 소매 쪽(오른손)에만** 손가락이 나오는 장갑 | 12-01 사용자 확인 |
| 벨트의 관 | 5색 (순서는 표에만) | **캐릭터 오른쪽부터 빨강 · 파랑 · 초록 · 노랑 · 보라** 순서를 프롬프트에도 적음 | 12-01 사용자 지정 |
| 머리 | "양쪽을 다르게 묶음" | **비대칭 양갈래**: 오른쪽은 귀 위의 높은 삐죽한 포니테일, 왼쪽은 귀 아래의 짧은 양갈래(아래 절반이 라임). 라임은 브릿지가 아니라 **속머리 층** | 00을 확대해서 확인 |
| 그 밖에 00에서 새로 읽은 것 | — | 젖혀진 깃 · 살짝 열린 라임 지퍼 · 주름 가슴 주머니 · 왼팔 휘장 2개의 모양 · 붉은 갈색 멜빵끈과 네모 버클 · 길이가 다른 안테나 2개 · 황동 마개 유리관 · 가죽 고리에 걸린 큰 황동 통 · 밑단을 접은 반바지 · 종아리 양말 · 발목 군화 | 아래 디자인 요약 표 |
| 황동 통 | "구리 띠 두른 황동 통" | **띠 없는 큰 황동 통** (골 진 뚜껑, 가죽 고리) | 00에는 구리 띠가 없음. 게임의 축전기(`fx_capacitor`)와 짝이라는 설정은 그대로 |
| 양말 · 군화 | 니삭스 · 군화 | **종아리 양말**(무릎 아래에서 끝남) · **발목 군화** | 00 기준 |
| Smart Reference | 출처를 몰라서 넣지 않음 | **00을 넣어도 됨** (직접 생성한 그림). 그래도 기본은 비우고, 디자인이 틀릴 때만 | 넣으면 그림체가 평범해지는 문제는 그대로 (로제타 시험) |
| 00 프롬프트 | 있음 | **없음** (다시 뽑지 않음) | |
| 03 배경 있는 소개 원화 | 1차의 00 자세 | **00의 실제 자세** (오른손 브이 + 수화기를 허리 옆에) | 00과 같은 자세에 배경만 넣는 그림이라 |
| 프롬프트 길이 | 가장 긴 것 2,949자 | **가장 긴 것 2,900자 안쪽** | Smart Reference 문장(약 90자)을 붙여도 3,000자를 넘지 않게 |

### 3차 (2026-12-02)

12-02 시험: 04 대기 4장 · 07 피격 4장 · 05 스킬 시전. 05는 한 장을 골라 확정했고, 04 · 07은 다시 뽑아요.

| 무엇 | 2차 | 3차 | 이유 |
|---|---|---|---|
| 05 스킬 시전 | 아직 없음 | **확정** (`selected/05_sd_cast_skill.png`, 관 색을 고친 판) | 12-02 사용자가 고름 |
| 유리관 개수 | "five small glass tubes ... in that order from her right to her left" | **"a row of exactly five ... one red, one blue, one green, one yellow and one purple"** + 네거티브 `six tubes, too many tubes` | 시험 8장 가운데 대부분이 6 ~ 8개로 나옴. 12-02 사용자: 다섯 개라고 적기 |
| 안테나 위치 | 캐릭터 기준 "배낭의 왼쪽 모서리" | **보는 사람 기준 "화면 오른쪽"**: `on the right side of the image` (`[Camera and pose]`에 넣음) + 네거티브 `antennas on the left side of the image` | 시험 8장 가운데 7장이 화면 왼쪽에 나옴. 12-02 사용자: 보는 사람 기준 오른쪽이라고 적기 |
| 전신의 각도 문장 | "거의 정면, **살짝 오른쪽**" | **"거의 정면"** (살짝 오른쪽을 뺌) | "살짝 오른쪽"이 몸을 돌려서 배낭이 화면 왼쪽으로 넘어갔음. 00 · 05는 배낭이 화면 오른쪽 |
| 04 대기 | 수화기를 턱 앞에 + 오른손으로 귀덮개를 누름, 고개만 오른쪽 | **수화기를 입에 + 오른손은 허리, 얼굴을 화면 오른쪽으로 돌려 옆을 봄** | 시험 4장이 전부 정면을 보고, 수화기를 귀에 댐 ("귀덮개"와 "수화기"가 섞임). 05(수화기를 입에, 오른팔만 위로)와도 이어짐 |
| 07 피격 | "한 발이 뜸" · 한쪽 눈을 감음 | **두 발은 땅에, 무릎을 굽히고 상체가 뒤로 젖혀짐 · 아파서 찡그림** + 네거티브 `jumping, floating, midair, winking, playful` | 시험 4장이 전부 공중에 떠서 윙크하는 그림으로 나옴 |
| 얼굴 줄 | 눈 + 볼 홍조 | 눈만 | 글자 수. 홍조는 스타일 문단에 이미 있음 |

### 4차 (2026-12-02)

12-02 시험: 09 컷인 시전 4장이 전부 탈락. 3장은 몸이 오른쪽으로 돌아가 배낭과 안테나가 화면 왼쪽에 나왔고, 정면으로 나온 1장은 장갑 낀 손이 수화기를 들었어요. 그 밖에 수화기를 입이 아니라 귀에 댐 · 관이 6 ~ 7개 · 휘장이 접은 소매 쪽 팔에 붙음.

원인은 3차 프롬프트의 모순이에요. **"상체를 오른쪽으로 돌린다"와 "배낭은 화면 오른쪽"은 함께 그릴 수 없어요** (몸을 오른쪽으로 돌리면 등이 화면 왼쪽으로 가요). 장갑 낀 오른팔은 정면에서 화면 왼쪽에 있는데 "오른쪽 위를 가리킨다"고 적은 것도 몸을 돌리게 만들었어요.

| 무엇 | 3차 | 4차 | 이유 |
|---|---|---|---|
| 컷인의 몸 방향 | 상체를 오른쪽으로 돌림 | **거의 정면** (전투 그림과 같은 문장) | 배낭과 안테나가 화면 오른쪽에 오려면 몸이 정면이어야 함. 12-02 사용자: 안테나 방향이 틀림 |
| 두 손 | "왼손 · 장갑 낀 오른손" (캐릭터 기준만) | **화면 기준을 같이 적음**: `On the right side of the image, her bare left hand holds the black handset` · `On the left side of the image, her gloved right hand ...` | 정면으로 나온 1장에서 장갑 낀 손이 수화기를 듦. 12-02 사용자 지적 |
| 소매 · 휘장 | 캐릭터 블록에만 | 컷인에 한 문장 더: 접은 소매와 장갑은 화면 왼쪽, 휘장 달린 긴소매는 화면 오른쪽 | 휘장이 접은 소매 쪽 팔에 붙음 |
| 09 시전의 오른손 | 오른쪽 위로 뻗어 가리킴 | **머리 옆으로 들어 검지로 하늘을 가리킴** (팔꿈치를 굽힘) | 전투 스킬 시전(05)과 같은 손짓. 화면 왼쪽에 있는 팔이 몸을 가로지르지 않음 |
| 10 대기의 오른손 | 헤드셋 귀덮개를 누름 | **허리에 얹음** | 전투 대기(04)와 같은 자세. 04 시험에서 "귀덮개"와 "수화기"가 섞였음 |
| 컷인 비율 | 16:9 (왼쪽 3분의 1에 캐릭터) | **3:5 세로** (캐릭터가 가운데를 채움) | 정면 자세는 세로로 길어요. 배경을 지운 뒤 1920×1080의 왼쪽 40%에 놓으니 빈 오른쪽을 뽑을 필요가 없고, 캐릭터에 픽셀이 더 가요 |
| 컷인 네거티브 | — | `side view, body turned to the side, handset at the ear, gloved hand holding the handset, antennas on the left side of the image` | |
| 06 공격 (선택) | 오른팔을 화면 오른쪽으로 수평으로 뻗음 | 오른팔을 **앞으로**(보는 사람 쪽) 뻗어 가리킴 | 같은 모순 |
| 11 신호 교신 | "거의 정면, 살짝 오른쪽" · 오른쪽 사람에게 손짓 | **거의 정면** · 손 위치를 화면 기준으로 · 손을 든 쪽을 흘끗 봄 | "살짝 오른쪽"은 3차에서 전신 그림에서 뺀 문장 |
| 14 우회 통신 | 오른팔을 오른쪽으로 내뻗음 | 오른팔을 **옆으로**(화면 왼쪽) 내뻗음 · 손 위치를 화면 기준으로 | 같은 모순 |

### 5차 (2026-12-02)

12-02 사용자: 카드 프롬프트에서 외모를 더 살리기. 4차까지의 카드 프롬프트는 이펙트와 카드 색이 주인공이었어요 (카드 색이 그림 전체를 덮음 · 12는 옆모습이라 얼굴과 디자인의 절반이 가려짐 · 13은 띠지가 몸을 휘감음 · 14는 아래에서 올려다봄 · 얼굴 줄은 눈 색뿐). 5차는 **콜스틴이 주인공**이에요.

| 무엇 | 4차 | 5차 | 이유 |
|---|---|---|---|
| 카드 색 | `a dominant golden yellow palette` (그림 전체) | **배경과 빛에만**: `in the background and the glow only. Her hair, eyes and outfit keep their own colors.` | 카드 색이 적갈색 머리 · 라임 속머리 · 호박색 눈 · 올리브 재킷을 덮지 않게 |
| 캐릭터 블록 | 컷인과 같은 상반신용(③) | **카드용(③′)**: 얼굴 줄을 자세히 (둥글고 어린 얼굴 · 크고 둥근 밝은 호박색 눈 · 부드러운 볼). 나머지 줄은 ③과 같음 | 3차에서 글자 수 때문에 얼굴 줄을 눈 색만 남겼음. 카드는 얼굴이 크게 나오는 그림 |
| 배치 | 없음 (`얼굴은 위쪽 절반` 한 문장) | **`[Layout]` 추가**: 콜스틴이 앞에 크고 또렷하게 · 얼굴 전체와 두 머리 묶음과 두 손이 위쪽 절반에 가려지지 않게 · 이펙트는 뒤와 가장자리 | 이펙트가 얼굴 · 머리 · 옷을 가리지 않게 |
| 수화기 | 뺨에 댐 · 입술 앞 | **턱 바로 아래** (12는 입 옆) | 수화기가 입과 표정을 가리지 않게. 확정한 컷인 2장도 턱 아래에 들고 있어요 |
| 11 신호 교신 | 가슴 위 클로즈업 · 검지를 들어 "잠깐만" | **엉덩이 위 · 장갑 낀 손을 펴서 흔들며 인사** · 정면을 보고 활짝 웃음 | 가슴 위에서는 벨트의 관 · 배낭이 안 보임. 검지를 든 손짓은 확정한 컷인 시전(09)과 겹침 |
| 12 전파 증폭 | 허리 위 **옆모습** | 허리 위 **정면** · 고개를 살짝 기울임 · 귀덮개를 돌리며 정면을 보고 속삭임 | 옆모습은 낮은 양갈래 · 휘장 · 한쪽 눈이 가려짐. 안테나도 다른 그림처럼 화면 오른쪽 |
| 13 대량 발주 | 띠지가 몸을 휘감음 | 띠지는 **머리 위와 등 뒤**에서 감김 | 띠지가 재킷 · 벨트를 가리지 않게 |
| 14 우회 통신 | 아래에서 올려다봄 | **눈높이보다 살짝 아래** · 번개와 고리는 등 뒤 | 심한 로우앵글은 얼굴이 작아지고 턱 밑이 보임 |
| 카드 네거티브 | — | `monochrome, sepia, face covered` (12는 `purple hair, side view, profile`도) | |

## 그대로인 것 (1차에서 정함)

| 무엇 | 정한 내용 |
|---|---|
| 성별 · 역할 | **여성, 통신병** (사용자 지정) |
| 성격 | "하나만 하라고 하는 것"을 못 견딤. 늘 두 가지 일을 한꺼번에 벌임. 대사 "하나만 하라고? 묻고 더블로 가!"와 같은 결 |
| 성격을 그림에 넣는 법 | **새로 뽑는 그림에서는 두 손이 서로 다른 일을 해요.** 왼손은 늘 수화기(한 통화), 장갑 낀 오른손은 다른 일(헤드셋으로 다른 통화 듣기 · 가리키기 · 띠지 읽기 · 손가락 튕기기) |
| 모자 | **없음.** 헤드셋만. 네거티브 맨 앞에 `hat, cap, beret, helmet` |
| 자세 | 00의 자세(얼굴 옆 브이 + 수화기를 허리 옆에)는 00과 03에만. 나머지 그림은 전부 다른 자세이고 네거티브에 `v sign, peace sign` |
| 그림체 | 로제타 · 카스틸 · 마리엔과 **같은 스타일 문단 + 같은 LoRA 3개** |
| 전신 그림의 각도 | **거의 정면** + 얼굴과 눈만 오른쪽(적). 배낭과 안테나는 화면 오른쪽 (3차). 짝짝이가 양쪽 다 보여야 해서 정면이 맞음 |
| 등신 | 약 6등신 (00은 5.8등신). 전투 그림도 같은 등신 (가이드의 4등신 SD가 아니라 로제타 · 카스틸 · 마리엔과 같은 방식) |

## 기준 그림

| 번호 | 파일 | 내용 | 상태 |
|---|---|---|---|
| 00 master | `Art/Characters/Colstin/pixai/selected/00_master.webp` (800×1323, 배경이 지워진 판) | 정면 전신 · 오른손(장갑)으로 얼굴 옆 브이 · 왼손(맨손)으로 수화기를 허리 옆에 내려 듦 · 정면을 보며 이를 보이고 웃음 · 약 5.8등신. **이 주문서의 모든 문장은 이 그림 기준** | ✅ 2026-12-01 |
| (같은 그림) | `Art/Characters/Colstin/ref/colstin_design_ref_2026-12-01.webp` | 00의 원본 사본 | |
| 05 sd_cast_skill | `Art/Characters/Colstin/pixai/selected/05_sd_cast_skill.png` (800×1323, 배경이 지워진 판 · 관 색 고침). 원본 `pixai/05_sd_cast_skill/cast_original.webp` | 정면 전신 · 장갑 낀 오른팔을 하늘로 뻗어 가리킴 · 왼손으로 수화기를 입에 대고 외침 · 배낭과 안테나는 화면 오른쪽 · 관 5개 | ✅ 2026-12-02 · 게임 `sd_cast_skill.png` |
| 04 sd_idle | `Art/Characters/Colstin/pixai/selected/04_sd_idle.png` (800×1323, 배경이 지워진 판 · 관 색 고침). 원본 `pixai/04_sd_idle/idle_original.webp` | 정면 전신 · 왼손으로 수화기를 입에 대고 통화 · 장갑 낀 오른손은 허리 · 배낭과 안테나는 화면 오른쪽 · 관 5개 | ✅ 2026-12-02 · 게임 `sd_idle.png` |
| 07 sd_hit | `Art/Characters/Colstin/pixai/selected/07_sd_hit.webp` (800×1323, 배경이 지워진 판, 고친 곳 없음) | 정면 전신 · 장갑 낀 오른손으로 헤드셋을 붙잡음 · 왼손은 수화기를 가슴에 · 한쪽 눈을 감고 이를 악묾 · 무릎을 굽힘 · 배낭과 안테나는 화면 오른쪽 · 관 5개 | ✅ 2026-12-02 · 게임 `sd_hit.png` |
| 10 cutin_idle | `Art/Characters/Colstin/pixai/selected/10_cutin_idle.webp` (800×1323, 배경이 지워진 판, 고친 곳 없음) | 정면 · 머리 ~ 허벅지 · 맨손(왼손)으로 수화기를 입 앞에 · 장갑 낀 오른손은 머리 옆 · 이를 드러내고 웃음 · 배낭과 안테나는 화면 오른쪽 · 관 5개 | ✅ 2026-12-02 · 게임 `cutin_idle.png` |
| 09 cutin_cast | `Art/Characters/Colstin/pixai/selected/09_cutin_cast.png` (800×1323, 배경이 지워진 판 · 관 색 고침). 원본 `pixai/09_cutin_cast/cutin_cast_original.webp` | 정면 · 머리 ~ 허벅지 · 장갑 낀 오른손 검지를 머리 옆에서 하늘로 · 맨손(왼손)으로 수화기를 턱 아래에 · 입을 벌리고 웃으며 정면을 봄 · 배낭과 안테나는 화면 오른쪽 · 관 5개 | ✅ 2026-12-02 · 게임 `cutin_cast.png` |
| 11 card_k_signal | `Art/Characters/Colstin/pixai/selected/11_card_k_signal.webp` (1152×1744, 배경 있는 판, 고친 곳 없음) | 정면 · 엉덩이 위 · 장갑 낀 오른손을 펴서 인사 · 맨손(왼손)으로 수화기를 턱 아래에 · 입을 벌리고 웃으며 정면을 봄 · 배낭과 안테나는 화면 오른쪽 · 관 5개 · 크림-금빛 배경에 라임 전파 호와 모스 부호 점 | ✅ 2026-12-02 · 게임 `card_k_signal.png` |
| 12 card_k_amp | `Art/Characters/Colstin/pixai/selected/12_card_k_amp.webp` (832×1260, 고친 곳 없음) | 정면 · 허리 위 · 장갑 낀 오른손으로 귀덮개를 잡음 · 맨손(왼손)으로 수화기를 입 옆에 · 이를 살짝 보이는 능청스러운 미소 · 보라 배경에 전파 물결, 머리 위에 다이얼 고리 | ✅ 2026-12-03 · 게임 `card_k_amp.png` |
| 13 card_k_order | `Art/Characters/Colstin/pixai/selected/13_card_k_order.webp` (832×1260, 고친 곳 없음) | 정면 · 허벅지 위 · 장갑 낀 오른손으로 띠지를 머리 위에 듦 · 맨손(왼손)으로 수화기를 턱 아래에 · 입을 벌리고 웃으며 정면을 봄 · 구멍 뚫린 띠지가 머리 위와 등 뒤로 감김 · 나무 상자 배경 | ✅ 2026-12-03 · 게임 `card_k_order.png` |
| 14 card_k_bypass | `Art/Characters/Colstin/pixai/selected/14_card_k_bypass.webp` (832×1260, 고친 곳 없음) | 정면 · 허벅지 위 · 몸을 살짝 기울임 · 장갑 낀 오른손으로 손가락을 튕김(불꽃) · 맨손(왼손)으로 수화기를 턱 아래에 · 이를 드러낸 대담한 웃음 · 호박색 배경에 ㄱ자 라임 회로 선과 라임 고리 | ✅ 2026-12-03 · 게임 `card_k_bypass.png` · 머리는 `icon_leader.png` |

- 00은 **몸이 화면 왼쪽으로 아주 살짝 돌아가 있어요** (왼쪽 어깨 뒤로 배낭이 보임). 새로 뽑는 전신 그림은 적을 봐야 하니 "살짝 오른쪽 + 고개만 오른쪽"으로 적었어요.
- 00의 가장자리에 **흰 테두리가 남아 있고** 크기가 800×1323으로 작아요 (마리엔 00은 1104×1824). 게임 소개 원화(높이 1200)로는 쓸 수 있지만, 더 큰 원본이 있으면 그걸로 바꾸고 누끼를 다시 따는 게 좋아요.

**상업 이용 기록**
- 생성: 사용자가 직접 생성 (2026-12-01 사용자 확인). 모델 · LoRA · 시드: <적어 주세요>
- 배경 제거: <도구를 적어 주세요>
- 사람 편집: <무엇을 손으로 고쳤는지>
- Steam에는 AI 사전 생성 콘텐츠로 공개

## 디자인 요약 (00을 부위별로 확대해서 읽은 것)

좌우는 모두 **캐릭터 기준**이에요. 00처럼 정면인 그림에서 캐릭터의 오른쪽은 화면 왼쪽에 그려져요.
**짝짝이는 네 군데**: 머리 묶음 · 소매 · 장갑 · 양말. 오른쪽에는 높은 포니테일 · 접은 소매 · 장갑 · 긴 줄무늬 양말이, 왼쪽에는 낮은 양갈래 · 내린 소매 · 맨손 · 짧은 양말이 모여 있어요.

### 머리 · 얼굴

| 부위 | 내용 | 쪽 |
|---|---|---|
| 머리색 | 붉은 기가 도는 적갈색 (`#824138`, 그림자 `#5b2721`) | |
| 라임 속머리 | 겉머리 아래의 **안쪽 층이 라임** (`#859c2d` ~ `#b3cc2e`). 브릿지 가닥이 아니라 속머리 염색 | 오른쪽 포니테일 밑 · 왼쪽 옆머리 안쪽 · 왼쪽 양갈래의 아래 절반 |
| 앞머리 | 눈썹을 덮는 일자 앞머리. 양옆으로 턱까지 내려오는 옆머리. 정수리에 삐친 잔머리 몇 가닥 | |
| 머리 묶음 (비대칭 양갈래) | **높은 포니테일**: 귀 위 높이에서 묶어 바깥으로 삐죽하게 퍼지고, 끝이 어깨 높이 | **오른쪽** (화면 왼쪽) |
| | **낮은 양갈래**: 귀 아래(귀덮개 바로 밑)에서 묶은 짧은 머리, 어깨에 닿는 길이, 아래 절반이 라임 | **왼쪽** (화면 오른쪽) |
| 머리 장식 | 리본 · 머리핀 없음. **모자 없음** | |
| 눈 | 크고 둥근 호박색 눈 (아래로 갈수록 주황), 짙은 속눈썹 | |
| 표정 | 윗니를 보이며 활짝 웃음. 볼에 빗금이 들어간 분홍 홍조 | |
| 피부 | 아주 흰 피부, 무릎 · 팔꿈치 · 손끝에 분홍기 | |
| 헤드셋 | 올리브빛이 도는 황동. 정수리를 넘는 얇은 밴드 + 양쪽의 둥근 귀덮개(가운데가 어두움) | 밴드 왼쪽에 길이 조절 장치 |
| 붐 마이크 | 귀덮개에서 가는 팔이 입가로 휘어 나오고 끝에 작은 둥근 마이크 | **왼쪽** 귀덮개 (화면 오른쪽) |

### 상체

| 부위 | 내용 | 쪽 |
|---|---|---|
| 재킷 | 올리브 카키 (`#968c6e`, 그림자 `#766d50`) 야전 재킷. **허리 위에서 끝나는 크롭 기장**, 밑단은 띠 모양. 젖혀진 깃 | |
| 지퍼 | 앞 가운데의 **라임 지퍼**. 위쪽이 살짝 열려 터틀넥이 V자로 보임 | |
| 가슴 주머니 | 덮개 달린 주름 주머니 2개. 왼쪽 가슴 주머니 위에 가로 트임 하나 | 양쪽 가슴 |
| 견장 | 단추로 채운 어깨 견장 | 보이는 건 왼쪽 어깨 |
| 소매 (짝짝이) | **팔꿈치 위까지 넓게 접어 올림** (접힌 단이 두껍고 안감이 어두움) | **오른팔** (화면 왼쪽) |
| | 손목까지 내린 긴소매 | **왼팔** (화면 오른쪽) |
| 휘장 | 2개. 위: 금색 문장이 든 방패 모양(빨간 테두리)에 파랑 · 흰색 줄무늬. 아래: 금색 메달이 든 짙은 파랑 톱니꼴 둥근 휘장 | **왼팔 위쪽** |
| 속옷 | 짙은 회색 (`#262520`) 터틀넥. 재킷 아래로 허리까지 덮어서 배가 드러나지 않음 | |
| 장갑 (짝짝이) | 짙은 갈색 (`#442822`) 가죽, **손가락이 전부 나오는 장갑**, 손목을 덮는 넓은 단 | **오른손만** (접은 소매 쪽). 왼손은 맨손 |
| 멜빵끈 | 붉은 갈색 (`#57382f`) 가죽 끈 2줄이 양어깨에서 벨트까지 내려옴 (배낭 끈). 가슴 높이에 네모 황동 버클 | 양쪽 |

### 배낭 · 벨트 · 수화기

| 부위 | 내용 | 쪽 |
|---|---|---|
| 무전기 배낭 | 세로로 긴 황동 상자, 세로 골이 있음. 윗면 안쪽에 황동 원통 뚜껑 하나 | 등. 정면에서는 왼쪽 어깨 뒤로 보임 |
| 안테나 | 가는 금속 안테나 **2개, 길이가 다름**(바깥쪽이 더 김). 머리보다 높이 솟고 살짝 바깥으로 기울어짐. 끝마다 길쭉한 **라임 유리 구슬** | 배낭 **왼쪽** 위 모서리 (화면 오른쪽) |
| 벨트 | 갈색 가죽 벨트 | |
| 진공관 5개 | 캐릭터 오른쪽부터 **빨강 · 파랑 · 초록 · 노랑 · 보라** (화면에서는 왼쪽부터). 초록은 옅은 민트빛 | 허리 앞, 오른쪽에서 왼쪽으로 |
| 관의 모양 | 바닥이 둥근 작은 유리관 + 꼭지 달린 황동 마개. 관 가운데를 가죽 고리가 잡고 있음. 00에서는 빛나지 않고 색만 있음 | |
| 황동 통 | 가죽 고리에 걸린 **큰 황동 원통** (골 진 뚜껑, 탄피나 보온병 모양). 관보다 아래로 늘어짐 | **오른쪽** 허리 (화면 왼쪽) |
| 작은 황동 뚜껑 | 보라 관 옆에 작은 황동 뚜껑 2개가 더 보임 (손과 수화기에 가려짐). **프롬프트에는 넣지 않음** | 왼쪽 허리 |
| 수화기 | 검은 구식 전화 수화기 + 꼬인 검은 줄 (줄은 배낭으로) | 00에서는 **왼손**. 새 그림에서도 늘 왼손 |

### 하체

| 부위 | 내용 | 쪽 |
|---|---|---|
| 반바지 | 짙은 올리브 (`#474433`) 카고 반바지. 허벅지 중간 길이, 통이 넓음, 앞 주름, **밑단을 접어 올림** | |
| 카고 주머니 | 덮개 달린 주머니 하나 | **왼쪽** 허벅지 (화면 오른쪽) |
| 양말 (짝짝이) | **라임 · 짙은 올리브 가로 줄무늬** (`#b3c069` / `#5b5f3b`), 종아리를 덮고 무릎 아래에서 끝남 | **오른 다리** (화면 왼쪽) |
| | **짧은 짙은 회색** (`#595451`) 골지 양말, 군화 위로 조금만 보임 | **왼 다리** (화면 오른쪽) |
| 군화 | 갈색 (`#654b47`) 가죽 끈 발목 군화. 둥근 코, 낮은 굽, 리본 매듭 | 양발 |

정면 그림에서는 **화면 왼쪽**에 높은 포니테일 · 접은 소매 · 장갑 · 빨강 관과 황동 통 · 줄무늬 양말이, **화면 오른쪽**에 낮은 양갈래 · 마이크 · 내린 소매와 휘장 · 안테나 · 보라 관 · 카고 주머니 · 짧은 회색 양말이 와요. 이게 반대면 뒤집힌 그림이에요.
5차부터 카드 네 장도 전부 정면이라, 이 좌우 규칙이 모든 그림에 똑같이 적용돼요 (4차까지는 카드 12가 옆모습이었어요).

**프롬프트에 넣은 것과 뺀 것.** 3,000자 한계 때문에 캐릭터 블록에는 실루엣과 짝짝이를 정하는 것만 넣었어요 (머리 묶음 · 속머리 · 헤드셋과 마이크 쪽 · 크롭 재킷 · 라임 지퍼 · 접은 소매 · 휘장 · 장갑 · 배낭과 안테나 · 관 5개의 색 순서 · 황동 통 · 반바지와 주머니 · 양말 · 군화 · 수화기). 견장 · 주머니의 주름 · 휘장의 무늬 · 멜빵 버클 · 안테나 길이 차이 · 관의 가죽 고리 · 반바지 밑단은 표에만 있고, 결과에서 빠지면 편집으로 넣거나 00을 Smart Reference에 넣어요.

## 크레딧

| 작업 | 비용 | 확인 |
|---|---|---|
| Tsubaki.3 Pro · 4장 | **7,700** | 2026-11-24 화면 (로제타) |
| Tsubaki.3 Flash · 4장 (시험용) | 약 2,200 | 버튼 숫자로 확인 |
| 리페인트 1회 | 4,000 | 2026-11-25 (로제타) |

- 무료는 하루 10,000 크레딧이라 **Pro는 하루 1번**이에요. Flash 1번 + Pro 1번이 하루에 들어가요.
- **Flash로 먼저 시험하고, 자세와 구도가 맞으면 Pro로 1번.** Flash 결과를 Pro로 바꿀 수는 없어요. 마리엔은 Flash 결과를 그대로 확정한 그림이 많았어요 (04 · 07).
- 필수 그림은 전부 끝났어요 (12-03). 남은 것은 선택 그림(06 · 08)과 03 배경 있는 소개 원화예요.

## 진행 순서

| 단계 | 그림 | 비고 |
|---|---|---|
| ✅ | 00 master | 12-01 확정 (사용자가 직접 생성한 그림). **12-02: 게임 소개 원화 `profile.png` · 얼굴 아이콘 `icon_round` · `icon_square`로 넣음** (`Art/_tools/make_colstin_art.py`) |
| ✅ | 05 스킬 시전 | 12-02 확정 · 게임에 넣음 (`sd_cast_skill.png`, `Art/_tools/make_colstin_art.py`). 관 색만 고친 판 |
| ✅ | 04 대기 | 12-02 확정 · 게임에 넣음 (`sd_idle.png`, `Art/_tools/make_colstin_art.py`). 관 색만 고친 판 |
| ✅ | 07 피격 | 12-02 확정 · 게임에 넣음 (`sd_hit.png`). 관 색이 처음부터 맞아서 원본 그대로 |
| ✅ | 10 컷인 대기 | 12-02 확정 · 게임에 넣음 (`cutin_idle.png`). 고친 곳 없음 |
| ✅ | 09 컷인 시전 | 12-02 확정 · 게임에 넣음 (`cutin_cast.png`, `Art/_tools/make_colstin_art.py`). 관 색만 고친 판 |
| ✅ | 11 신호 교신 카드 | 12-02 확정 · 게임에 넣음 (`card_k_signal.png`, `Art/_tools/make_colstin_art.py`). 5차 프롬프트, 고친 곳 없음 |
| ✅ | 12 · 13 · 14 카드 | 12-03 확정 · 게임에 넣음 (`card_k_amp.png` · `card_k_order.png` · `card_k_bypass.png`, `Art/_tools/make_colstin_art.py`). 5차 프롬프트, 셋 다 고친 곳 없음 |
| ✅ | 리더 스킬 버튼의 머리 | 12-03 사용자 요청: 우회 통신 카드 원화의 머리를 원으로 잘라 `icon_leader.png`로 넣음 (`Art/_tools/make_leader_icons.py`, 로제타 · 마리엔 · 카스틸도 같은 방식) |
| 선택 | 06 공격 시전 | 피해를 주는 카드가 없어서 지금은 게임이 쓰지 않아요 (스킬 시전으로 대신함) |
| 선택 | 08 얼굴 아이콘 | 12-02: 00의 얼굴을 잘라 아이콘을 만들어 넣었어요. 흐리거나 브이 손이 걸리면 이 그림으로 바꿔요 |
| 나중 | 03 profile_bg | |

## 공통 규칙

- 모델 **Tsubaki.3**, 모드 **Pro**, 생성 매수 **4장**, **Prompt Helper 끔**, **Quality Tag 끔**, **Recipe 없음**, **Smart Reference 비움**.
- **LoRA는 로제타 · 카스틸 · 마리엔과 같은 3개를 같은 비중으로** 켜요. 파티 캐릭터끼리 그림체가 같아야 해요. **00을 뽑을 때 쓴 조합이 이것과 다르면 알려 주세요** (그 조합에 맞춰 이 표와 스타일 문단을 바꿔요).

  | 순서 | LoRA 이름 (썸네일) | 버전 | 비중 | 트리거 단어 | 상업 이용 |
  |---|---|---|---|---|---|
  | 1 | `:` (콜론 하나 · 갈색 머리 윙크) | DiT.3 | **0.7** | clean outlines, clean lineart, cel shading | 확인 필요 |
  | 2 | `flat` (회색 머리 스케치) | **DiT.3** | **0.4** | 8k, flat color, detail_illustration, sketch, depth of field | 확인 필요 |
  | 3 | `✳` (별표 · 흰 머리 천사) | DiT.3 | **0.5** | digital illustration, cel shading, iridescent palette, pastel aesthetic, pastel colors, soft gradients, subtle color shifts | 확인 필요 |

- **"매개변수 재사용" · "다시 생성"은 예전 프롬프트까지 불러와요.** 00이나 마리엔 그림에서 불러왔다면 프롬프트 칸과 네거티브 칸을 전부 지우고 새로 붙여 넣고, 비율도 다시 고르세요.
- 웹 해상도: XL / L / M. 16:9는 9:16을 고른 뒤 회전 버튼. 카드의 2:3이 없으면 3:4로.
- 네거티브는 **Advanced** 안.
- **프롬프트 길이: 3,000자 안쪽.** 아래 프롬프트는 가장 긴 것이 2,910자쯤이라, 공통 블록 ⑦의 Smart Reference 문장(86자)을 붙여도 넘지 않아요.
- **프롬프트 구조:** `[Style]` → `[Camera and pose]` → `[Character]` → `[Scene]`(카드 · 03만) → `[Layout]`
- **`[Style]` 첫 문단과 `[Character]` 블록은 그대로 붙여 넣으세요.** 그림마다 바뀌는 건 `[Style]` 끝의 빛 한 줄, `[Camera and pose]`, `[Scene]`, `[Layout]`뿐이에요.
- **결과가 틀려도 문장을 덧붙이지 않아요.** 틀린 부분의 문장을 **바꾸거나**, 작은 것은 편집기로 고쳐요. 본문에 `never`, `not` 같은 부정문은 쓰지 않고, 막을 것은 네거티브에만 넣어요 (마리엔 8차의 결론).
- **전신 그림은 거의 정면**으로만 뽑아요. 얼굴과 눈만 오른쪽(적)을 봐요.
- **안테나 검사:** 배낭과 안테나 2개는 **화면 오른쪽**(캐릭터의 왼쪽 어깨 뒤). 화면 왼쪽에 있으면 탈락이에요. 카드도 같아요 (5차부터 12도 정면).
- **모자 검사:** 군모 · 베레모 · 헬멧 · 고글이 머리에 있으면 탈락. 머리 위에는 헤드셋 밴드만 있어야 해요.
- **짝짝이 검사 (네 군데):** 양쪽 머리가 같은 높이 · 두 소매가 같은 길이 · 장갑이 양손 · 양말이 같은 길이면 디자인이 틀린 그림이에요. 하나만 틀리면 편집기로 고쳐도 돼요.
- **관 검사:** **정확히 다섯 개**, 화면 왼쪽부터 빨강 · 파랑 · 초록 · 노랑 · 보라. 여섯 개 넘게 나오면 편집기로 지우고, 색 순서만 틀리면 편집기로 색을 바꿔요 (04 · 05는 이렇게 색을 고친 그림).
- **좌우반전 금지:** 높은 포니테일 · 접은 소매 · 줄무늬 양말이 화면 오른쪽에 있으면 뒤집힌 그림이에요 (00과 비교). 좌우반전으로 고치지 않고 다시 뽑아요.
- **두 손 검사:** 왼손에 수화기, 오른손(장갑)은 그 그림에 적힌 다른 일. 00 · 03이 아닌 그림에 얼굴 옆 브이가 나오면 탈락.
- **배경:** 투명 PNG가 필요한 그림도 흐린 파스텔 배경으로 뽑고 나중에 지워요.
- **카드의 외모 검사 (5차):** 카드 색이 머리 · 눈 · 옷까지 물들였거나, 이펙트 · 띠지 · 수화기가 얼굴 · 머리 묶음 · 재킷을 가렸으면 탈락이에요. 카드에서도 콜스틴의 색은 00 그대로여야 해요.
- **이펙트:** 전파 · 번개 · 모스 부호 빛 · 켜진 유리관은 전투 그림 · 컷인에 그리지 않아요 (게임의 `ColstinFx`가 올려요). 벨트의 유리관은 00처럼 색만 있고 빛나지 않게. 카드 원화만 예외.
- **손:** 손이 조금 어색한 건 그림 편집기로 고쳐요. 손 때문에 다시 뽑지 않아요.
- **저장:** 새 그림은 전부 `Art/Characters/Colstin/pixai/` 아래에만. `export`, `vfx`, `MakeADeakGame/Assets/Resources/Characters/Colstin/`은 건드리지 않음.
- 결과 4장은 `Art/Characters/Colstin/pixai/<번호_이름>/`에 `1`~`4`로 저장하고 "04 골라줘"처럼 말해 주세요. 고른 그림은 `pixai/selected/<번호_이름>.<확장자>`로 복사돼요.
- 웹에서 생성물을 **게시하지 마세요**.

## 팔레트 (웹 Color Palette, 쓰는 경우만)

**Character**: 꺼 둬요. 올리브 · 적갈색이 흔들리면 Extract from image에 `selected/00_master.webp`를 넣어 켜요. 직접 넣을 때 (00에서 잰 값, 8색 · 합 100):
`#968c6e 22` `#474433 14` `#824138 16` `#b3cc2e 8` `#57382f 12` `#262520 8` `#897e5f 8` `#fdf2f1 12`
(재킷 · 반바지 · 머리 · 라임 · 가죽 · 터틀넥 · 황동 · 피부)

**Background**

| 이름 | 쓰는 그림 | Background 색 |
|---|---|---|
| B 도시 배경 | 03 | `#f2d6a8 22` `#d9b36a 20` `#a0804c 16` `#f7e8dc 16` `#835337 14` `#ffcf8e 12` (로제타와 같음) |
| C 노랑 카드 | 11 13 14 | `#ffd98a 30` `#e8c67a 22` `#b8955e 18` `#6b5038 15` `#fbf6ec 15` (로제타와 같음) |
| D 보라 카드 | 12 | `#b48cff 30` `#a6d93a 15` `#4a2e70 25` `#a0804c 15` `#f7f2ff 15` (게임의 전파 증폭 보라 + 라임) |

---

## 공통 블록 (복사용 원본)

아래 블록들은 모든 프롬프트에 이미 들어가 있어요. 고칠 일이 생기면 **여기를 먼저 고치고, 아래 프롬프트에 똑같이 반영**하세요.

**① 스타일** (로제타 00을 뽑은 문장 그대로. 그림마다 이 아래에 빛 한 줄을 붙여요. 00을 뽑은 문장이 따로 있으면 보내 주세요, 그걸로 바꿔요)
```
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
```

**② 캐릭터 · 전신용** (03 · 04 · 05 · 06 · 07)
```
[Character]
Colstin, a cheerful field radio operator girl of about fifteen, around six heads tall.
Hair: deep auburn red-brown hair with blunt bangs and lime-green inner layers, in two mismatched tails: one high spiky ponytail on the right side of her head, and one short low pigtail behind her left ear with a lime-green lower half.
Face: large amber-orange eyes.
Headset: a brass radio headset with a band over the top of her head, round earcups and a thin boom microphone curving from the left earcup to her mouth.
Jacket: a cropped olive-khaki field jacket with an open collar, a lime-green zipper and two flap chest pockets, over a dark charcoal turtleneck that covers her waist. Only the right sleeve is rolled up above the elbow; the left sleeve is full length with two unit patches on the upper arm. A dark brown fingerless leather glove on her right hand only.
Radio pack: a tall brass field radio on her back, on two red-brown leather shoulder straps, with two long thin antennas rising from its top, each tipped with a lime-green bead.
Belt: a brown leather belt holding a row of exactly five small glass tubes with brass stoppers: one red, one blue, one green, one yellow and one purple. A large brass canister hangs at her right hip.
Legs: dark olive cargo shorts with a flap pocket on the left thigh. Mismatched socks: a lime-and-olive striped calf-high sock on her right leg and a short dark gray sock on her left leg. Brown leather lace-up ankle boots.
Handset: a black telephone handset on a coiled black cord that runs to the radio pack.
```

**③ 캐릭터 · 상반신용** (컷인 09 · 10. 양말 · 군화 줄을 빼야 전신으로 안 늘어나요)
```
[Character]
Colstin, a cheerful field radio operator girl of about fifteen.
Hair: deep auburn red-brown hair with blunt bangs and lime-green inner layers, in two mismatched tails: one high spiky ponytail on the right side of her head, and one short low pigtail behind her left ear with a lime-green lower half.
Face: large amber-orange eyes.
Headset: a brass radio headset with a band over the top of her head, round earcups and a thin boom microphone curving from the left earcup to her mouth.
Jacket: a cropped olive-khaki field jacket with an open collar, a lime-green zipper and two flap chest pockets, over a dark charcoal turtleneck that covers her waist. Only the right sleeve is rolled up above the elbow; the left sleeve is full length with two unit patches on the upper arm. A dark brown fingerless leather glove on her right hand only.
Radio pack: a tall brass field radio on her back, on two red-brown leather shoulder straps, with two long thin antennas rising from its top, each tipped with a lime-green bead.
Belt: a brown leather belt holding a row of exactly five small glass tubes with brass stoppers: one red, one blue, one green, one yellow and one purple. A large brass canister hangs at her right hip.
Shorts: dark olive cargo shorts.
Handset: a black telephone handset on a coiled black cord that runs to the radio pack.
```

**③′ 캐릭터 · 카드용** (11 ~ 14, 5차. ③에서 얼굴 줄만 자세히 적은 판)
```
[Character]
Colstin, a cheerful field radio operator girl of about fifteen.
Hair: deep auburn red-brown hair with blunt bangs and lime-green inner layers, in two mismatched tails: one high spiky ponytail on the right side of her head, and one short low pigtail behind her left ear with a lime-green lower half.
Face: a round, youthful face with large, round, bright amber-orange eyes and soft cheeks.
Headset: a brass radio headset with a band over the top of her head, round earcups and a thin boom microphone curving from the left earcup to her mouth.
Jacket: a cropped olive-khaki field jacket with an open collar, a lime-green zipper and two flap chest pockets, over a dark charcoal turtleneck that covers her waist. Only the right sleeve is rolled up above the elbow; the left sleeve is full length with two unit patches on the upper arm. A dark brown fingerless leather glove on her right hand only.
Radio pack: a tall brass field radio on her back, on two red-brown leather shoulder straps, with two long thin antennas rising from its top, each tipped with a lime-green bead.
Belt: a brown leather belt holding a row of exactly five small glass tubes with brass stoppers: one red, one blue, one green, one yellow and one purple. A large brass canister hangs at her right hip.
Shorts: dark olive cargo shorts.
Handset: a black telephone handset on a coiled black cord that runs to the radio pack.
```

**③″ 카드의 배치 문장** (11 ~ 14의 `[Layout]`에 그대로 씀)
```
She is large and sharp in the foreground. Her whole face, both hair tails and both hands are in the upper half, in clear view. The light effects stay behind her.
```

**④ 캐릭터 · 얼굴용** (08 아이콘만)
```
[Character]
Colstin, a cheerful field radio operator girl of about fifteen.
Hair: deep auburn red-brown hair with blunt bangs and lime-green inner layers, in two mismatched tails: one high spiky ponytail on the right side of her head, and one short low pigtail behind her left ear with a lime-green lower half.
Face: large amber-orange eyes.
Headset: a brass radio headset with a band over the top of her head, round earcups and a thin boom microphone curving from the left earcup to her mouth.
Clothes: the open collar of a cropped olive-khaki field jacket with a lime-green zipper, over a dark charcoal turtleneck, with red-brown leather shoulder straps. Behind her left shoulder, the tips of two thin antennas with lime-green beads.
```

**⑤ 공통 네거티브** (아래 그림마다 앞에 몇 단어를 더해 이미 합쳐서 적어 뒀어요)
```
hat, cap, beret, helmet, goggles, hair ribbon, even twin tails, green hair, pink hair, blonde hair, blue eyes, six tubes, too many tubes, both sleeves rolled up, short sleeves, gloves on both hands, matching socks, thigh-high socks, skirt, long trousers, coat, cape, gun, rifle, sword, smartphone, gears, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

**⑥ 전신의 각도 · 배치 문장** (전신 그림에 그대로 씀)
```
A single full-body figure seen from eye level, standing almost facing the viewer. The radio pack and both antennas show behind her left shoulder, on the right side of the image.
Her whole body fits inside the frame, from the antenna tips down to the soles of her boots, with some empty space above and below. She fills about 85 percent of the image height, centered. Pale, softly blurred pastel background with faint bokeh.
```

**⑦ Smart Reference 문장** (디자인이 3번 넘게 틀리거나 그림체가 00과 달라질 때만. Smart Reference에 `selected/00_master.webp`를 넣고, 이 한 줄을 `[Camera and pose]` 바로 아래 첫 줄로 붙여 **Flash로 1번** 시험. 00의 브이 자세까지 따라 오면 다시 빼요)
```
Draw the character from @image1 in a new pose, with the same design and drawing style.
```

---

## 00 master — 기준 그림 ✅

- [x] 확정: 2026-12-01 · 사용자가 직접 생성한 그림 → `selected/00_master.webp`

다시 뽑지 않아요. 이 그림이 디자인의 기준이고, 게임의 소개 원화 `profile.png`와 얼굴 아이콘 `icon_round` · `icon_square`도 이 그림으로 만들어요 (마리엔과 같은 방식). 같은 자세에 배경만 넣은 그림은 03이에요.

**게임에 넣음 (2026-12-02 사용자 요청, `python Art/_tools/make_colstin_art.py`):**
- **흰 테두리:** 00은 가장자리에 흰 테두리가 2 ~ 3px 남아 있어서 어두운 화면에서 하얗게 떠요. 투명한 곳에서 안쪽으로 3px까지 흰색 · 반투명 픽셀만 지웠어요 (약 1만 픽셀, `clean_master`). 가늘고 반투명한 안테나 2개는 지워지지 않게 그 구역을 뺐어요. `selected/00_master.webp` 원본은 그대로예요.
- **소개 원화 `profile.png`:** 그림에 맞게 자르고 높이 1200, 둘레 6px 여백 → 479×1200 (카스틸 · 로제타 · 마리엔과 같은 방식).
- **얼굴 아이콘 `icon_round` · `icon_square`:** 256×256. 두 눈 가운데(원본 401, 240)를 기준으로 270px 상자를 잘랐어요 (거의 1:1이라 흐려지지 않음, 눈은 위에서 55%). 높은 포니테일과 낮은 양갈래가 둘 다 들어와요. 배경은 어두운 올리브-라임 (테마색 계열). 얼굴 옆 브이 손이 왼쪽 아래에 조금 걸려요.
- 체력바 얼굴 띠는 `icon_square`에서 자동으로 잘리고, 눈이 그 안에 들어오는 것을 확인했어요.

---

## 전투 그림 공통 (04 · 05 · 06 · 07)

- 전투 동작은 **대기 · 스킬 · 피격 세 장이 필수**예요. 피해를 주는 카드가 없어서 06 공격 그림은 선택이고, 필살기 · 리더 스킬(우회 통신)도 05를 써요. 전투 불능 그림은 만들지 않아요 (게임이 대기 그림을 어둡게 해요).
- 04는 **3:5**(00과 같은 비율), 06 · 07은 **1:1** (05는 3:5로 확정). 각도는 전부 "거의 정면, 배낭과 안테나는 화면 오른쪽"이에요. 그래서 대기에서 바뀔 때 몸 방향이 튀지 않아요.
- **한 동작으로 이어져요:** 대기 = 왼손 수화기를 입에 + 오른손은 허리, 옆을 봄 → 스킬 = 오른팔만 하늘로 뻗음 (05 확정 그림) → 피격 = 오른손으로 헤드셋을 붙잡고 왼손은 수화기를 가슴에. 왼손은 늘 수화기를 쥐고 있어요.
- 등신은 00과 같은 약 6등신 (4등신 SD가 아니에요). 게임에 넣을 때는 카스틸 · 마리엔처럼 **머리 크기를 대기와 같게** 맞춰요.
- 전파 · 번개 · 머리 위 진공관은 그리지 않아요 (`ColstinFx`가 올려요). 게임 이펙트의 안테나는 머리 위에 따로 뜨니까, 그림의 배낭 안테나와 겹쳐 보이는지는 게임에 넣은 뒤에 확인해요.
- 게임 파일 이름: `sd_idle` · `sd_cast_skill` · `sd_cast_attack` · `sd_hit`.
- **게임에 넣는 법 (12-02):** `python Art/_tools/make_colstin_art.py`가 `selected/`의 그림을 1024 캔버스에 놓아요. 발 아래 끝 y=961, 두 발의 가운데 x=512, 대기의 키(머리끝 ~ 군화 밑창) 520px (로제타 · 마리엔과 같음). 05 스킬 시전은 대기 배율의 1.06배예요 (두 그림의 등신이 달라서 머리와 몸이 둘 다 2.6% 안으로 맞는 값). 07 피격은 0.92배예요 (대기보다 크게 그려진 그림이라 머리와 군화가 대기와 비슷해지는 값. 몸을 굽힌 자세라 키는 대기보다 작게 나와요).

## 04 sd_idle — 전투 대기 "통화하면서 옆을 살핌" ✅

- [x] 확정: 2026-12-02 · 사용자가 고른 그림에서 **관 색만 고침** → `selected/04_sd_idle.png` → 게임 `sd_idle.png`

다시 뽑지 않아요. 왼손으로 수화기를 입에 대고 통화하고, 장갑 낀 오른손은 허리에 얹은 그림이에요.
- **관 색 (12-02 사용자 요청):** 원본은 화면 왼쪽부터 빨강 · 파랑 · 초록 · **보라 · 흰색**이었어요. 넷째를 노랑으로, 다섯째를 보라로 바꿔 **빨강 · 파랑 · 초록 · 노랑 · 보라**로 맞췄어요 (`Art/_tools/make_colstin_art.py`의 `fix_idle_tubes`, 유리 색 930픽셀만 바뀜). 원본은 `pixai/04_sd_idle/idle_original.webp`.
- **게임:** 1024 캔버스, 키 520px, 발 아래 끝 y=961, 두 발의 가운데 x=512.
- 디자인 표와 다른 점 (사용자가 그대로 확정): 눈이 화면 **왼쪽**을 봄 · 낮은 양갈래가 높은 포니테일과 같은 쪽(화면 왼쪽)에 있음 · 오른쪽 소매가 팔꿈치 위가 아니라 손목 근처에서 접힘.

아래는 **다시 뽑고 싶을 때만** 쓰는 프롬프트예요 (3차, 3:5 / XL).

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Soft, even light.

[Camera and pose]
A single full-body figure seen from eye level, standing almost facing the viewer. The radio pack and both antennas show behind her left shoulder, on the right side of the image. She stands with her feet a shoulder width apart. Her left hand holds the black handset to her mouth and she talks into it. Her gloved right hand rests on her right hip. Her face is turned in three-quarter view toward the right side of the image, and her eyes look off to the right, away from the viewer, with a lively grin.

[Character]
Colstin, a cheerful field radio operator girl of about fifteen, around six heads tall.
Hair: deep auburn red-brown hair with blunt bangs and lime-green inner layers, in two mismatched tails: one high spiky ponytail on the right side of her head, and one short low pigtail behind her left ear with a lime-green lower half.
Face: large amber-orange eyes.
Headset: a brass radio headset with a band over the top of her head, round earcups and a thin boom microphone curving from the left earcup to her mouth.
Jacket: a cropped olive-khaki field jacket with an open collar, a lime-green zipper and two flap chest pockets, over a dark charcoal turtleneck that covers her waist. Only the right sleeve is rolled up above the elbow; the left sleeve is full length with two unit patches on the upper arm. A dark brown fingerless leather glove on her right hand only.
Radio pack: a tall brass field radio on her back, on two red-brown leather shoulder straps, with two long thin antennas rising from its top, each tipped with a lime-green bead.
Belt: a brown leather belt holding a row of exactly five small glass tubes with brass stoppers: one red, one blue, one green, one yellow and one purple. A large brass canister hangs at her right hip.
Legs: dark olive cargo shorts with a flap pocket on the left thigh. Mismatched socks: a lime-and-olive striped calf-high sock on her right leg and a short dark gray sock on her left leg. Brown leather lace-up ankle boots.
Handset: a black telephone handset on a coiled black cord that runs to the radio pack.

[Layout]
Her whole body fits inside the frame, from the antenna tips down to the soles of her boots, with some empty space above and below. She fills about 85 percent of the image height, centered. Pale, softly blurred pastel background with faint bokeh.
```
네거티브
```
looking at viewer, v sign, peace sign, handset at the ear, walking, cropped feet, antenna cut off, antennas on the left side of the image, hat, cap, beret, helmet, goggles, hair ribbon, even twin tails, green hair, pink hair, blonde hair, blue eyes, six tubes, too many tubes, both sleeves rolled up, short sleeves, gloves on both hands, matching socks, thigh-high socks, skirt, long trousers, coat, cape, gun, rifle, sword, smartphone, gears, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 05 sd_cast_skill — 전투 스킬 시전 "송신!" (모든 카드 · 필살기 · 리더 스킬) ✅

- [x] 확정: 2026-12-02 · 사용자가 고른 그림에서 **관 색만 고침** → `selected/05_sd_cast_skill.png` → 게임 `sd_cast_skill.png`

다시 뽑지 않아요. 장갑 낀 오른팔을 하늘로 뻗어 가리키고, 왼손으로 수화기를 입에 대고 외치는 그림이에요.
- **관 색 (12-02 사용자 요청):** 원본은 화면 왼쪽부터 빨강 · **청록 · 노랑 · 파랑** · 보라였어요. 둘째를 파랑으로, 셋째를 초록으로, 넷째를 노랑으로 바꿔 **빨강 · 파랑 · 초록 · 노랑 · 보라**로 맞췄어요 (`make_colstin_art.py`의 `fix_cast_tubes`). 원본은 `pixai/05_sd_cast_skill/cast_original.webp`.
- **게임:** 1024 캔버스, 대기 배율의 1.06배, 발 아래 끝 y=961, 두 발의 가운데 x=512. 대기 그림과 나란히 놓고 키와 발 높이를 확인했어요.
- 디자인 표와 다른 점 (사용자가 그대로 확정): 붐 마이크가 안 보임 · 뻗은 오른팔 소매가 손목까지 내려와 있음.

아래는 **다시 뽑고 싶을 때만** 쓰는 프롬프트예요 (고른 그림의 자세를 그대로 적음, 3:5 / XL).

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
A soft lime-green rim light from the right.

[Camera and pose]
A single full-body figure seen from eye level, standing almost facing the viewer. The radio pack and both antennas show behind her left shoulder, on the right side of the image. Her feet are apart. She thrusts her gloved right arm straight up and points her index finger at the sky. Her left hand holds the black handset at her mouth and she calls into it with her mouth open in a bright smile, looking at the viewer.

[Character]
Colstin, a cheerful field radio operator girl of about fifteen, around six heads tall.
Hair: deep auburn red-brown hair with blunt bangs and lime-green inner layers, in two mismatched tails: one high spiky ponytail on the right side of her head, and one short low pigtail behind her left ear with a lime-green lower half.
Face: large amber-orange eyes.
Headset: a brass radio headset with a band over the top of her head, round earcups and a thin boom microphone curving from the left earcup to her mouth.
Jacket: a cropped olive-khaki field jacket with an open collar, a lime-green zipper and two flap chest pockets, over a dark charcoal turtleneck that covers her waist. Only the right sleeve is rolled up above the elbow; the left sleeve is full length with two unit patches on the upper arm. A dark brown fingerless leather glove on her right hand only.
Radio pack: a tall brass field radio on her back, on two red-brown leather shoulder straps, with two long thin antennas rising from its top, each tipped with a lime-green bead.
Belt: a brown leather belt holding a row of exactly five small glass tubes with brass stoppers: one red, one blue, one green, one yellow and one purple. A large brass canister hangs at her right hip.
Legs: dark olive cargo shorts with a flap pocket on the left thigh. Mismatched socks: a lime-and-olive striped calf-high sock on her right leg and a short dark gray sock on her left leg. Brown leather lace-up ankle boots.
Handset: a black telephone handset on a coiled black cord that runs to the radio pack.

[Layout]
Her whole body fits inside the frame, from her raised fingertip down to the soles of her boots, with some empty space above and below. She fills about 85 percent of the image height, centered. Pale, softly blurred pastel background with faint bokeh.
```
네거티브
```
lightning, sparks, radio waves, glowing effects, cropped hand, cropped feet, antenna cut off, antennas on the left side of the image, hat, cap, beret, helmet, goggles, hair ribbon, even twin tails, green hair, pink hair, blonde hair, blue eyes, six tubes, too many tubes, both sleeves rolled up, short sleeves, gloves on both hands, matching socks, thigh-high socks, skirt, long trousers, coat, cape, gun, rifle, sword, smartphone, gears, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 06 sd_cast_attack — 전투 공격 시전 "좌표 불러 주기" (선택)

- [ ] A) Flash 시험 · 날짜: — · 메모: —
- [ ] B) Pro · 고른 날: — · 고른 번호: —

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **1:1** / XL |
| Smart Reference | 없음 (디자인이 틀릴 때만 00, 공통 블록 ⑦) |
| 저장 | `Art/Characters/Colstin/pixai/06_sd_cast_attack/1~4` |

**지금은 게임이 쓰지 않는 그림이에요.** 콜스틴 카드에는 피해가 없고, 피해는 패시브(방전 회로)가 줘요. 방전 회로가 터질 때 이 그림을 보여 주기로 하면 그때 뽑으세요 (코드 작업이 따로 필요해요). 오른팔을 앞으로(보는 사람 쪽) 뻗어 적을 가리키고, 수화기로 좌표를 불러 주는 자세예요 (4차: 화면 오른쪽으로 뻗으면 몸이 돌아가 배낭이 넘어가서 바꿈). 05(팔이 위)와 실루엣이 달라요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
A soft lime-green rim light from the right.

[Camera and pose]
A single full-body figure seen from eye level, standing almost facing the viewer. The radio pack and both antennas show behind her left shoulder, on the right side of the image. She braces with her feet wide apart. On the left side of the image, her gloved right arm thrusts straight forward and its index finger points at a target ahead of her, toward the viewer. On the right side of the image, her bare left hand holds the black handset at her mouth and she calls the target in with a fierce grin.

[Character]
Colstin, a cheerful field radio operator girl of about fifteen, around six heads tall.
Hair: deep auburn red-brown hair with blunt bangs and lime-green inner layers, in two mismatched tails: one high spiky ponytail on the right side of her head, and one short low pigtail behind her left ear with a lime-green lower half.
Face: large amber-orange eyes.
Headset: a brass radio headset with a band over the top of her head, round earcups and a thin boom microphone curving from the left earcup to her mouth.
Jacket: a cropped olive-khaki field jacket with an open collar, a lime-green zipper and two flap chest pockets, over a dark charcoal turtleneck that covers her waist. Only the right sleeve is rolled up above the elbow; the left sleeve is full length with two unit patches on the upper arm. A dark brown fingerless leather glove on her right hand only.
Radio pack: a tall brass field radio on her back, on two red-brown leather shoulder straps, with two long thin antennas rising from its top, each tipped with a lime-green bead.
Belt: a brown leather belt holding a row of exactly five small glass tubes with brass stoppers: one red, one blue, one green, one yellow and one purple. A large brass canister hangs at her right hip.
Legs: dark olive cargo shorts with a flap pocket on the left thigh. Mismatched socks: a lime-and-olive striped calf-high sock on her right leg and a short dark gray sock on her left leg. Brown leather lace-up ankle boots.
Handset: a black telephone handset on a coiled black cord that runs to the radio pack.

[Layout]
Her whole body, both antennas and her pointing hand fit inside the frame, with some empty space on every side. She fills about 85 percent of the image height, centered. Pale, softly blurred pastel background with faint bokeh.
```
네거티브
```
lightning, sparks, radio waves, glowing effects, side view, pointing to the side, cropped hand, cropped feet, antenna cut off, antennas on the left side of the image, hat, cap, beret, helmet, goggles, hair ribbon, even twin tails, green hair, pink hair, blonde hair, blue eyes, six tubes, too many tubes, both sleeves rolled up, short sleeves, gloves on both hands, matching socks, thigh-high socks, skirt, long trousers, coat, cape, gun, rifle, sword, smartphone, gears, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 07 sd_hit — 전투 피격 "헤드셋 사수" ✅

- [x] 확정: 2026-12-02 · 사용자가 고른 그림 (고친 곳 없음) → `selected/07_sd_hit.webp` → 게임 `sd_hit.png`

다시 뽑지 않아요. 장갑 낀 오른손으로 헤드셋을 붙잡고, 왼손은 수화기를 가슴에 쥐고, 한쪽 눈을 질끈 감고 이를 악문 그림이에요. 무릎을 굽히고 몸이 기울어 있어요.
- **관:** 처음부터 빨강 · 파랑 · 초록 · 노랑 · 보라 다섯 개로 나와서 고치지 않았어요. 배낭과 안테나도 화면 오른쪽이에요.
- **게임:** 1024 캔버스, 대기 배율의 0.92배, 발 아래 끝 y=961, 두 발의 가운데 x=512. 대기 · 시전 그림과 나란히 놓고 머리 크기와 발 높이를 확인했어요.
- 디자인 표와 다른 점 (사용자가 그대로 확정): 오른쪽 소매가 접히지 않고 손목까지 내려와 있음 · 배낭이 납작한 무전기 모양.

아래는 **다시 뽑고 싶을 때만** 쓰는 프롬프트예요 (3차, 1:1 / XL).

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Soft, even light.

[Camera and pose]
A single full-body figure seen from eye level, standing almost facing the viewer. The radio pack and both antennas show behind her left shoulder, on the right side of the image. Hit from the right, she staggers back toward the left: knees bent, upper body thrown back, shoulders hunched, both boots on the ground. Her left hand clutches the black handset against her chest, and her gloved right hand holds the headset band on top of her head. She winces in pain, one eye squeezed shut and her teeth gritted. Her hair is flung toward the left.

[Character]
Colstin, a cheerful field radio operator girl of about fifteen, around six heads tall.
Hair: deep auburn red-brown hair with blunt bangs and lime-green inner layers, in two mismatched tails: one high spiky ponytail on the right side of her head, and one short low pigtail behind her left ear with a lime-green lower half.
Face: large amber-orange eyes.
Headset: a brass radio headset with a band over the top of her head, round earcups and a thin boom microphone curving from the left earcup to her mouth.
Jacket: a cropped olive-khaki field jacket with an open collar, a lime-green zipper and two flap chest pockets, over a dark charcoal turtleneck that covers her waist. Only the right sleeve is rolled up above the elbow; the left sleeve is full length with two unit patches on the upper arm. A dark brown fingerless leather glove on her right hand only.
Radio pack: a tall brass field radio on her back, on two red-brown leather shoulder straps, with two long thin antennas rising from its top, each tipped with a lime-green bead.
Belt: a brown leather belt holding a row of exactly five small glass tubes with brass stoppers: one red, one blue, one green, one yellow and one purple. A large brass canister hangs at her right hip.
Legs: dark olive cargo shorts with a flap pocket on the left thigh. Mismatched socks: a lime-and-olive striped calf-high sock on her right leg and a short dark gray sock on her left leg. Brown leather lace-up ankle boots.
Handset: a black telephone handset on a coiled black cord that runs to the radio pack.

[Layout]
Her whole body fits inside the frame, from the antenna tips down to the soles of her boots, with some empty space above and below. She fills about 85 percent of the image height, centered. Pale, softly blurred pastel background with faint bokeh.
```
네거티브
```
jumping, floating, midair, winking, playful, smiling, standing straight, lying on the ground, blood, crying, cropped feet, antenna cut off, antennas on the left side of the image, hat, cap, beret, helmet, goggles, hair ribbon, even twin tails, green hair, pink hair, blonde hair, blue eyes, six tubes, too many tubes, both sleeves rolled up, short sleeves, gloves on both hands, matching socks, thigh-high socks, skirt, long trousers, coat, cape, gun, rifle, sword, smartphone, gears, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

---

## 08 icon_face — 얼굴 아이콘 (선택)

- [ ] A) Flash 시험 · 날짜: — · 메모: —
- [ ] B) Pro · 고른 날: — · 고른 번호: —

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **1:1** / XL |
| Smart Reference | 없음 (디자인이 틀릴 때만 00, 공통 블록 ⑦) |
| 저장 | `Art/Characters/Colstin/pixai/08_icon_face/1~4` |

아이콘은 보통 00의 얼굴을 잘라 만들어요 (`icon_round` · `icon_square` 256×256, 체력바 띠는 `icon_square`에서 자동으로 잘림). **12-02: 00의 얼굴로 아이콘을 만들어 게임에 넣었어요** (270px 상자를 256으로, 거의 1:1). 얼굴 옆 브이 손이 아이콘 왼쪽 아래에 조금 걸리는데, 그게 거슬리거나 흐려 보이면 이 그림을 뽑아 얼굴만 써요. 양쪽 머리 묶음이 둘 다 들어와야 비대칭 양갈래가 아이콘에서도 보여요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Soft, even light on her face.

[Camera and pose]
A portrait from the shoulders up, seen from eye level, almost facing the viewer with her head turned slightly toward the right. She looks toward the right with a wide grin that shows her teeth. Her hands are out of the picture.

[Character]
Colstin, a cheerful field radio operator girl of about fifteen.
Hair: deep auburn red-brown hair with blunt bangs and lime-green inner layers, in two mismatched tails: one high spiky ponytail on the right side of her head, and one short low pigtail behind her left ear with a lime-green lower half.
Face: large amber-orange eyes.
Headset: a brass radio headset with a band over the top of her head, round earcups and a thin boom microphone curving from the left earcup to her mouth.
Clothes: the open collar of a cropped olive-khaki field jacket with a lime-green zipper, over a dark charcoal turtleneck, with red-brown leather shoulder straps. Behind her left shoulder, the tips of two thin antennas with lime-green beads.

[Layout]
Her whole head, the high ponytail and the low pigtail fit inside the frame, with empty space above her hair. Her face sits in the center and fills about half of the image height. Pale, softly blurred pastel background with faint bokeh.
```
네거티브
```
hands, v sign, peace sign, cropped hair, full body, handset, hat, cap, beret, helmet, goggles, hair ribbon, even twin tails, green hair, pink hair, blonde hair, blue eyes, six tubes, too many tubes, both sleeves rolled up, short sleeves, gloves on both hands, matching socks, thigh-high socks, skirt, long trousers, coat, cape, gun, rifle, sword, smartphone, gears, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

---

## 컷인 공통 (09 · 10) (4차)

1. **3:5** / XL. 캐릭터가 가운데를 채우게 뽑아요. 배경을 지운 뒤 1920×1080의 왼쪽에 놓으니 빈 오른쪽은 뽑지 않아요.
2. **몸은 거의 정면**, 머리 ~ 허벅지. 몸을 오른쪽으로 돌리면 배낭과 안테나가 화면 왼쪽으로 넘어가요 (12-02 시험).
3. 두 손이 다 보여요. **화면 오른쪽 = 맨손(왼손) + 수화기를 입 앞에, 화면 왼쪽 = 장갑 낀 오른손 + 다른 일.** 손이 깨지면 편집기로 고쳐요.
4. 안테나는 위로 잘려도 돼요. 머리와 두 머리 묶음, 09의 든 손은 잘리면 안 돼요.
5. 전파 · 번개는 그리지 않아요 (게임 이펙트).
6. 배경을 지운 뒤 1920×1080에 배치: 캐릭터 왼쪽 40%, 얼굴은 위에서 25~40%, 오른쪽 60% 비움. 대기와 시전의 얼굴 크기 · 눈 높이를 맞춰요.
7. 09는 전투 스킬 시전(05)과 같은 손짓이에요 (손가락을 하늘로). 확정한 두 장은 장갑 낀 손이 둘 다 머리 옆에 있어서, 대기에서 시전으로 바뀔 때 그 손의 검지만 펴져 하늘을 가리키는 흐름이 돼요.
8. **게임에 넣는 법 (12-02):** `python Art/_tools/make_colstin_art.py`의 `CUTINS`. 10은 1.0배, 눈 가운데가 화면 약 (348, 368) (마리엔 대기와 같은 자리). 09도 1.0배 (두 눈 사이가 10과 같은 약 110px라 머리 크기가 같아요), 눈 높이는 10과 같은 y 368이고 가로는 46px 오른쪽이에요 (10과 같은 자리에 두면 든 팔의 소매가 화면 왼쪽 끝에서 잘려요).

## 09 cutin_cast — 컷인 시전 ✅

- [x] 확정: 2026-12-02 · 사용자가 고른 그림 (관 색만 고침) → `selected/09_cutin_cast.png` → 게임 `cutin_cast.png`
- 시험 기록: 12-02 3차 프롬프트 4장 전부 탈락 (3장은 몸이 오른쪽으로 돌아가 안테나가 화면 왼쪽 · 1장은 장갑 낀 손이 수화기를 듦) → 4차 프롬프트로 다시 뽑아 확정

다시 뽑지 않아요. 정면으로 서서 장갑 낀 오른손 검지를 머리 옆에서 하늘로 세우고, 맨손(왼손)으로 수화기를 턱 아래에 들고, 입을 벌리고 웃으며 정면을 보는 그림이에요.
- **디자인:** 배낭과 안테나 2개는 화면 오른쪽 · 접은 소매와 장갑은 화면 왼쪽 · 휘장 2개는 화면 오른쪽 위팔 · 높은 포니테일은 화면 왼쪽, 낮은 양갈래는 화면 오른쪽 · 붐 마이크 있음 · 황동 통은 화면 왼쪽 허리 · 수화기는 맨손.
- **고친 곳 (12-02 사용자 요청):** 관이 빨강 · 청록 · 노랑 · 보라 · 보라로 나와서, `make_colstin_art.py`의 `fix_cutin_cast_tubes`로 둘째를 파랑 · 셋째를 초록 · 넷째를 노랑으로 바꿨어요 (유리 색만, 선 · 마개 · 가죽 고리는 그대로). 원본은 `pixai/09_cutin_cast/cutin_cast_original.webp`.
- **게임:** 1920×1080, 1.0배 (다시 줄이지 않음), 왼쪽 x −30 · 위 y 27. 두 눈 사이가 대기(10)와 같은 약 110px라 머리 크기가 같아요. 눈 가운데가 화면 약 (394, 368): 눈 높이는 대기와 같고, 가로는 46px 오른쪽이에요 (대기와 같은 자리에 두면 든 팔의 소매가 화면 왼쪽 끝에서 46px 잘려서, 그림의 왼쪽 끝을 화면 끝에 맞췄어요). 그림은 x 0 ~ 711 (왼쪽 40% 안), 반바지와 다리는 화면 밖이고 벨트의 관 5개는 화면 아래쪽에 보여요. 컷인 대기 · 마리엔 시전과 나란히 놓고 확인했어요.
- 4차 프롬프트와 다른 점 (사용자가 그대로 확정): 수화기가 입 앞이 아니라 턱 아래 · 배낭이 납작한 무전기 모양 (07 · 10과 같음).

아래는 **다시 뽑고 싶을 때만** 쓰는 프롬프트예요 (4차, 3:5 / XL).

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
A soft lime-green rim light from the right.

[Camera and pose]
A medium shot from her head down to her thighs, seen from eye level. She stands almost facing the viewer. The radio pack and both antennas show behind her left shoulder, on the right side of the image. On the left side of the image, her gloved right hand is raised beside her head with the elbow bent, and its index finger points straight up at the sky. On the right side of the image, her bare left hand holds the black handset in front of her mouth, and she shouts into it with her mouth wide open, looking at the viewer with excited eyes. Her rolled-up sleeve and her glove are on the left side of the image; her long sleeve with the unit patches is on the right side.

[Character]
Colstin, a cheerful field radio operator girl of about fifteen.
Hair: deep auburn red-brown hair with blunt bangs and lime-green inner layers, in two mismatched tails: one high spiky ponytail on the right side of her head, and one short low pigtail behind her left ear with a lime-green lower half.
Face: large amber-orange eyes.
Headset: a brass radio headset with a band over the top of her head, round earcups and a thin boom microphone curving from the left earcup to her mouth.
Jacket: a cropped olive-khaki field jacket with an open collar, a lime-green zipper and two flap chest pockets, over a dark charcoal turtleneck that covers her waist. Only the right sleeve is rolled up above the elbow; the left sleeve is full length with two unit patches on the upper arm. A dark brown fingerless leather glove on her right hand only.
Radio pack: a tall brass field radio on her back, on two red-brown leather shoulder straps, with two long thin antennas rising from its top, each tipped with a lime-green bead.
Belt: a brown leather belt holding a row of exactly five small glass tubes with brass stoppers: one red, one blue, one green, one yellow and one purple. A large brass canister hangs at her right hip.
Shorts: dark olive cargo shorts.
Handset: a black telephone handset on a coiled black cord that runs to the radio pack.

[Layout]
A vertical image. She is centered. Her raised hand, her whole head and both hair tails fit inside the frame, with empty space above her fingertip. Pale, softly blurred pastel background with faint bokeh.
```
네거티브
```
pointing to the side, pointing at the viewer, cropped hand, side view, body turned to the side, handset at the ear, gloved hand holding the handset, cropped head, close-up, lightning, sparks, radio waves, glowing effects, antennas on the left side of the image, hat, cap, beret, helmet, goggles, hair ribbon, even twin tails, green hair, pink hair, blonde hair, blue eyes, six tubes, too many tubes, both sleeves rolled up, short sleeves, gloves on both hands, matching socks, thigh-high socks, skirt, long trousers, coat, cape, gun, rifle, sword, smartphone, gears, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 10 cutin_idle — 컷인 대기 ✅

- [x] 확정: 2026-12-02 · 사용자가 고른 그림 (고친 곳 없음) → `selected/10_cutin_idle.webp` → 게임 `cutin_idle.png`

다시 뽑지 않아요. 정면으로 서서 맨손(왼손)으로 수화기를 입 앞에 들고, 장갑 낀 오른손은 머리 옆에 올리고, 이를 드러내고 웃는 그림이에요. 눈은 화면 오른쪽을 흘끗 봐요.
- **디자인:** 관이 처음부터 빨강 · 파랑 · 초록 · 노랑 · 보라 다섯 개 · 배낭과 안테나 2개는 화면 오른쪽 · 접은 소매와 장갑은 화면 왼쪽 · 휘장 2개는 화면 오른쪽 위팔 · 높은 포니테일은 화면 왼쪽, 낮은 양갈래는 화면 오른쪽 · 붐 마이크 있음 · 황동 통은 화면 왼쪽 허리. 고친 곳이 없어요.
- **게임:** 1920×1080, 1.0배 (다시 줄이지 않음), 왼쪽 x −40 · 위 y 30. 눈 가운데가 화면 약 (348, 368)으로 마리엔 대기와 같은 자리, 머리(정수리 ~ 턱) 약 375px (마리엔 약 355px). 그림은 x 13 ~ 695 (왼쪽 40% 안), 반바지 아래쪽과 다리는 화면 밖. 마리엔 · 로제타 대기와 나란히 놓고 확인했어요.
- 디자인 표 · 4차 프롬프트와 다른 점 (사용자가 그대로 확정): 장갑 낀 손이 허리가 아니라 머리 옆에 있음 · 배낭이 납작한 무전기 모양 (07과 같음).

아래는 **다시 뽑고 싶을 때만** 쓰는 프롬프트예요 (4차, 3:5 / XL. 장갑 낀 손을 허리에 얹는 자세라 확정한 그림과는 달라요).

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
A soft lime-green rim light from the right.

[Camera and pose]
A medium shot from her head down to her thighs, seen from eye level. She stands almost facing the viewer. The radio pack and both antennas show behind her left shoulder, on the right side of the image. On the right side of the image, her bare left hand holds the black handset in front of her mouth and she talks into it. On the left side of the image, her gloved right hand rests on her hip. Her eyes glance toward the right side of the image with a confident grin. Her rolled-up sleeve and her glove are on the left side of the image; her long sleeve with the unit patches is on the right side.

[Character]
Colstin, a cheerful field radio operator girl of about fifteen.
Hair: deep auburn red-brown hair with blunt bangs and lime-green inner layers, in two mismatched tails: one high spiky ponytail on the right side of her head, and one short low pigtail behind her left ear with a lime-green lower half.
Face: large amber-orange eyes.
Headset: a brass radio headset with a band over the top of her head, round earcups and a thin boom microphone curving from the left earcup to her mouth.
Jacket: a cropped olive-khaki field jacket with an open collar, a lime-green zipper and two flap chest pockets, over a dark charcoal turtleneck that covers her waist. Only the right sleeve is rolled up above the elbow; the left sleeve is full length with two unit patches on the upper arm. A dark brown fingerless leather glove on her right hand only.
Radio pack: a tall brass field radio on her back, on two red-brown leather shoulder straps, with two long thin antennas rising from its top, each tipped with a lime-green bead.
Belt: a brown leather belt holding a row of exactly five small glass tubes with brass stoppers: one red, one blue, one green, one yellow and one purple. A large brass canister hangs at her right hip.
Shorts: dark olive cargo shorts.
Handset: a black telephone handset on a coiled black cord that runs to the radio pack.

[Layout]
A vertical image. She is centered. Her whole head and both hair tails fit inside the frame, with empty space above her hair. Pale, softly blurred pastel background with faint bokeh.
```
네거티브
```
v sign, peace sign, raised hand, side view, body turned to the side, handset at the ear, gloved hand holding the handset, cropped head, close-up, lightning, sparks, radio waves, glowing effects, antennas on the left side of the image, hat, cap, beret, helmet, goggles, hair ribbon, even twin tails, green hair, pink hair, blonde hair, blue eyes, six tubes, too many tubes, both sleeves rolled up, short sleeves, gloves on both hands, matching socks, thigh-high socks, skirt, long trousers, coat, cape, gun, rifle, sword, smartphone, gears, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

---

## 카드 원화 11~14 공통 (5차: 외모를 살린 판)

- 비율 **2:3**(없으면 **3:4**) / XL. 뽑은 뒤 1400×2000(0.7)으로 잘라요.
- **콜스틴이 주인공.** 네 장 모두 **거의 정면**이고, 얼굴 전체 · 두 머리 묶음 · 두 손이 위쪽 절반에 가려지지 않게 들어와요. 전파 · 번개 · 띠지는 **등 뒤와 가장자리**에만 있어요.
- **카드 색은 배경과 빛에만.** 머리(적갈색 + 라임 속머리) · 눈(호박색) · 옷(올리브 재킷 · 황동)은 00의 색 그대로예요. 머리나 살이 노랗게 · 보랗게 물들었으면 탈락이에요.
- **수화기는 턱 아래**(12는 입 옆)라서 입과 표정이 다 보여요.
- 캐릭터 블록은 **카드용(공통 블록 ③′)**: 얼굴 줄이 "둥글고 어린 얼굴 · 크고 둥근 밝은 호박색 눈 · 부드러운 볼"로 자세해졌어요.
- 거리와 표정이 서로 겹치지 않게: 11 엉덩이 위 · 활짝 웃으며 손 인사 / 12 허리 위 · 고개를 기울이고 능청스러운 미소 / 13 허벅지 위 + 기울인 카메라 · 위를 보며 크게 웃음 / 14 무릎 위 + 눈높이보다 살짝 아래 · 대담한 웃음.
- 색: 11 부드러운 금빛 · 12 보라 · 13 밝은 금빛 + 종이색 · 14 짙은 호박색 + 라임 번개. 노랑 카드가 세 장이라 배경의 밝기와 소품으로 구별해요.
- 선과 채색 방식은 00 그대로. 스타일 문단은 그대로 두고, 그 아래 한 줄에만 카드 색을 적었어요.
- 카드 원화는 이펙트를 그려도 돼요 (게임 이펙트가 카드 위에는 안 올라가요). 이펙트 모양은 [콜스틴 아트 시트](콜스틴_아트.md)의 카드별 이펙트와 같게 적었어요.
- 외모가 그래도 흐려지면 공통 블록 ⑦(Smart Reference에 00)을 써요. 네 프롬프트 모두 그 문장을 붙여도 3,000자를 넘지 않아요.
- 게임 파일 이름: `card_k_signal` · `card_k_amp` · `card_k_order` · `card_k_bypass`.

## 11 card_k_signal — 신호 교신 (노랑 · 기본 카드) ✅

- [x] 확정: 2026-12-02 · 사용자가 고른 그림 (5차 프롬프트, 고친 곳 없음) → `selected/11_card_k_signal.webp` → 게임 `card_k_signal.png`

다시 뽑지 않아요.
- **디자인:** 관이 처음부터 빨강 · 파랑 · 초록 · 노랑 · 보라 다섯 개 · 배낭과 안테나 2개는 화면 오른쪽 · 접은 소매와 장갑은 화면 왼쪽 · 휘장 2개는 화면 오른쪽 위팔 · 높은 포니테일은 화면 왼쪽, 낮은 양갈래(아래 절반 라임)는 화면 오른쪽 · 붐 마이크 있음 · 황동 통은 화면 왼쪽 허리 · 수화기는 맨손. 고친 곳이 없어요.
- **5차의 목표대로 나온 것:** 머리 · 눈 · 옷이 제 색 그대로이고 금빛은 배경에만 있음 · 얼굴 전체와 두 머리 묶음과 두 손이 가려지지 않음 · 전파 호와 모스 부호 점은 등 뒤.
- **게임:** 1152×1744(2:3)를 0.7로 맞추려고 위 15px · 아래 83px을 잘라 1152×1646 → 1400×2000 (마리엔 카드와 같은 방식). 얼굴은 위에서 약 30%.
- 프롬프트와 다른 점 (그대로 확정): 배낭이 납작한 무전기 모양 (07 · 09 · 10과 같음) · 모스 부호가 점 · 선이 아니라 작은 점의 줄.

아래는 **다시 뽑고 싶을 때만** 쓰는 설정과 프롬프트예요.

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **2:3 (또는 3:4)** / XL |
| Smart Reference | 없음 (디자인이 틀릴 때만 00, 공통 블록 ⑦) |
| 팔레트 | Background C 노랑 (쓰는 경우) |
| 저장 | `Art/Characters/Colstin/pixai/11_card_k_signal/1~4` |

가장 자주 보는 기본 카드라 콜스틴의 평소 모습이 전부 보이는 그림이에요. 엉덩이 위까지 나와서 양쪽 머리 묶음 · 헤드셋 · 재킷 · 벨트의 관 다섯 개 · 배낭이 한 장에 들어와요. 수화기로 수다를 떨면서(화면 오른쪽의 맨손, 턱 아래) 장갑 낀 손은 펴서 흔들며 인사해요(화면 왼쪽). 정면을 보고 활짝 웃어요. 등 뒤로는 게임 이펙트처럼 안테나에서 라임 전파 호가 퍼지고 **모스 부호 점 · 선**이 오른쪽으로 날아가 고리로 끝나요.
4차의 "검지를 들어 잠깐만"은 확정한 컷인 시전(09)과 손짓이 겹쳐서 손 인사로 바꿨어요. 손가락이 두 개만 올라가 브이가 되면 탈락이에요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Card color: warm golden yellow and cream, in the background and the glow only. Her hair, eyes and outfit keep their own colors.

[Camera and pose]
From the hips up, seen from eye level, almost facing the viewer. The radio pack and both antennas show behind her left shoulder, on the right side of the image. On the right side of the image, her bare left hand holds the black handset just below her chin and she chats into it with a bright open smile, looking at the viewer. On the left side of the image, her gloved right hand waves hello beside her shoulder with an open palm.

[Character]
Colstin, a cheerful field radio operator girl of about fifteen.
Hair: deep auburn red-brown hair with blunt bangs and lime-green inner layers, in two mismatched tails: one high spiky ponytail on the right side of her head, and one short low pigtail behind her left ear with a lime-green lower half.
Face: a round, youthful face with large, round, bright amber-orange eyes and soft cheeks.
Headset: a brass radio headset with a band over the top of her head, round earcups and a thin boom microphone curving from the left earcup to her mouth.
Jacket: a cropped olive-khaki field jacket with an open collar, a lime-green zipper and two flap chest pockets, over a dark charcoal turtleneck that covers her waist. Only the right sleeve is rolled up above the elbow; the left sleeve is full length with two unit patches on the upper arm. A dark brown fingerless leather glove on her right hand only.
Radio pack: a tall brass field radio on her back, on two red-brown leather shoulder straps, with two long thin antennas rising from its top, each tipped with a lime-green bead.
Belt: a brown leather belt holding a row of exactly five small glass tubes with brass stoppers: one red, one blue, one green, one yellow and one purple. A large brass canister hangs at her right hip.
Shorts: dark olive cargo shorts.
Handset: a black telephone handset on a coiled black cord that runs to the radio pack.

[Scene]
Behind her, thin lime-green radio wave arcs spread from the two glowing antenna beads. A line of small golden dots and dashes of light, like Morse code, drifts to the right edge of the image and ends in one thin ring of light.

[Layout]
She is large and sharp in the foreground. Her whole face, both hair tails and both hands are in the upper half, in clear view. The light effects stay behind her.
```
네거티브
```
monochrome, sepia, face covered, face in the lower half, full body, cropped head, letters, numbers, v sign, peace sign, antennas on the left side of the image, hat, cap, beret, helmet, goggles, hair ribbon, even twin tails, green hair, pink hair, blonde hair, blue eyes, six tubes, too many tubes, both sleeves rolled up, short sleeves, gloves on both hands, matching socks, thigh-high socks, skirt, long trousers, coat, cape, gun, rifle, sword, smartphone, gears, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 12 card_k_amp — 전파 증폭 (보라) ✅

- [x] 확정: 2026-12-03 · 사용자가 고른 그림 (5차 프롬프트, 고친 곳 없음) → `selected/12_card_k_amp.webp` → 게임 `card_k_amp.png`

다시 뽑지 않아요.
- **디자인:** 관 다섯 개가 빨강 · 파랑 · 초록 · 노랑 · 보라 순 (넷째와 다섯째 사이가 조금 벌어짐) · 배낭과 안테나 2개는 화면 오른쪽 · 접은 소매와 장갑은 화면 왼쪽 · 휘장 2개는 화면 오른쪽 위팔 · 높은 포니테일은 화면 왼쪽, 낮은 양갈래는 화면 오른쪽. 고친 곳이 없어요.
- **게임:** 832×1260(2:3)에서 아래 71px(반바지)만 잘라 832×1189 → 1400×2000 (1.68배로 키움). 머리 위의 다이얼 고리가 위 끝에 붙어 있어서 위는 자르지 않았어요.
- 프롬프트와 다른 점 (그대로 확정): 붐 마이크 끝이 라임색 · 배낭이 납작한 무전기 모양 · 다이얼 고리가 머리 위에 작게 한 줄.

아래는 **다시 뽑고 싶을 때만** 쓰는 설정과 프롬프트예요.

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **2:3 (또는 3:4)** / XL |
| Smart Reference | 없음 (디자인이 틀릴 때만 00, 공통 블록 ⑦) |
| 팔레트 | Background D 보라 (쓰는 경우) |
| 저장 | `Art/Characters/Colstin/pixai/12_card_k_amp/1~4` |

다음 노랑 카드를 키우는 준비 카드라, 귀덮개를 다이얼처럼 돌려 출력을 올리는 그림이에요 (화면 왼쪽의 장갑 낀 손). 그러면서도 수화기를 입 옆에 대고 속삭여요 (화면 오른쪽의 맨손). 허리 위 **정면**에 고개를 살짝 기울이고, 정면을 보며 능청스럽게 웃어요. 네 장 가운데 얼굴이 가장 크게 나와요. 등 뒤로 안테나 끝에서 보라 전파 고리가 퍼지고, 머리 위의 눈금 달린 고리 세 개는 게임의 "쌓인 증폭 수" 다이얼 고리예요.
4차의 옆모습은 낮은 양갈래 · 휘장 · 한쪽 눈이 가려져서 정면으로 바꿨어요. 장갑 낀 손이 귀덮개가 아니라 수화기를 잡으면 탈락이에요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Card color: violet with lime-green accents, in the background and the glow only. Her hair, eyes and outfit keep their own colors.

[Camera and pose]
From the waist up, seen from eye level, almost facing the viewer, her head tilted a little. The radio pack and both antennas show behind her left shoulder, on the right side of the image. On the left side of the image, her gloved right hand holds the rim of her earcup and turns it like a tuning dial. On the right side of the image, her bare left hand holds the black handset close beside her mouth and she whispers into it with a sly little smile, her eyes on the viewer.

[Character]
Colstin, a cheerful field radio operator girl of about fifteen.
Hair: deep auburn red-brown hair with blunt bangs and lime-green inner layers, in two mismatched tails: one high spiky ponytail on the right side of her head, and one short low pigtail behind her left ear with a lime-green lower half.
Face: a round, youthful face with large, round, bright amber-orange eyes and soft cheeks.
Headset: a brass radio headset with a band over the top of her head, round earcups and a thin boom microphone curving from the left earcup to her mouth.
Jacket: a cropped olive-khaki field jacket with an open collar, a lime-green zipper and two flap chest pockets, over a dark charcoal turtleneck that covers her waist. Only the right sleeve is rolled up above the elbow; the left sleeve is full length with two unit patches on the upper arm. A dark brown fingerless leather glove on her right hand only.
Radio pack: a tall brass field radio on her back, on two red-brown leather shoulder straps, with two long thin antennas rising from its top, each tipped with a lime-green bead.
Belt: a brown leather belt holding a row of exactly five small glass tubes with brass stoppers: one red, one blue, one green, one yellow and one purple. A large brass canister hangs at her right hip.
Shorts: dark olive cargo shorts.
Handset: a black telephone handset on a coiled black cord that runs to the radio pack.

[Scene]
Behind her, large violet radio wave rings spread from the lime-green antenna tips, and three small violet dial rings with tick marks float above her head, against a violet evening sky.

[Layout]
She is large and sharp in the foreground. Her whole face, both hair tails and both hands are in the upper half, in clear view. The light effects stay behind her.
```
네거티브
```
monochrome, sepia, face covered, face in the lower half, full body, cropped head, letters, numbers, purple hair, side view, profile, antennas on the left side of the image, hat, cap, beret, helmet, goggles, hair ribbon, even twin tails, green hair, pink hair, blonde hair, blue eyes, six tubes, too many tubes, both sleeves rolled up, short sleeves, gloves on both hands, matching socks, thigh-high socks, skirt, long trousers, coat, cape, gun, rifle, sword, smartphone, gears, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 13 card_k_order — 대량 발주 (노랑) ✅

- [x] 확정: 2026-12-03 · 사용자가 고른 그림 (5차 프롬프트, 고친 곳 없음) → `selected/13_card_k_order.webp` → 게임 `card_k_order.png`

다시 뽑지 않아요.
- **디자인:** 관 다섯 개가 빨강 · 파랑 · 초록 · 노랑 · 보라 순 · 배낭과 안테나 2개는 화면 오른쪽 · 장갑은 화면 왼쪽 손 · 휘장 2개는 화면 오른쪽 위팔 · 양쪽 머리 묶음이 맞음 · 황동 통은 화면 왼쪽 허리. 고친 곳이 없어요.
- **게임:** 832×1260(2:3)에서 위 21px · 아래 50px을 잘라 832×1189 → 1400×2000 (1.68배로 키움).
- 프롬프트와 다른 점 (그대로 확정): 위의 띠지가 아니라 정면을 봄 · 든 팔의 접은 소매에도 휘장이 하나 있음 · 화면 오른쪽 허리에 가죽 주머니가 하나 더 있음 · 배낭이 납작한 무전기 모양.

아래는 **다시 뽑고 싶을 때만** 쓰는 설정과 프롬프트예요.

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **2:3 (또는 3:4)** / XL |
| Smart Reference | 없음 (디자인이 틀릴 때만 00, 공통 블록 ⑦) |
| 팔레트 | Background C 노랑 (쓰는 경우) |
| 저장 | `Art/Characters/Colstin/pixai/13_card_k_order/1~4` |

긴 주문 목록(전신 띠지)의 끝을 장갑 낀 손으로 머리 위에 들어 읽으면서(화면 왼쪽), 수화기로 주문을 줄줄이 불러 주는 그림이에요(화면 오른쪽의 맨손, 턱 아래). 눈은 위의 띠지를 보고 입은 크게 웃어요. 띠지는 게임의 `fx_tape`처럼 **동그란 구멍이 줄지어 뚫린 크림색 종이 테이프**이고, 라임 스파크가 띠지를 따라 달려요. **띠지는 머리 위와 등 뒤에서만 감겨요** (4차는 몸을 휘감아서 재킷과 벨트를 가렸어요). 띠지가 몸 앞을 가로지르거나 글자가 찍혀 나오면 탈락이에요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Card color: bright gold and cream paper tones, in the background and the glow only. Her hair, eyes and outfit keep their own colors.

[Camera and pose]
From the thighs up, with the camera tilted a little, almost facing the viewer. The radio pack and both antennas show behind her left shoulder, on the right side of the image. On the left side of the image, her gloved right hand holds the end of a long strip of cream paper tape high above her head. On the right side of the image, her bare left hand holds the black handset just below her chin and she rattles off an order with a big open smile, looking up at the tape.

[Character]
Colstin, a cheerful field radio operator girl of about fifteen.
Hair: deep auburn red-brown hair with blunt bangs and lime-green inner layers, in two mismatched tails: one high spiky ponytail on the right side of her head, and one short low pigtail behind her left ear with a lime-green lower half.
Face: a round, youthful face with large, round, bright amber-orange eyes and soft cheeks.
Headset: a brass radio headset with a band over the top of her head, round earcups and a thin boom microphone curving from the left earcup to her mouth.
Jacket: a cropped olive-khaki field jacket with an open collar, a lime-green zipper and two flap chest pockets, over a dark charcoal turtleneck that covers her waist. Only the right sleeve is rolled up above the elbow; the left sleeve is full length with two unit patches on the upper arm. A dark brown fingerless leather glove on her right hand only.
Radio pack: a tall brass field radio on her back, on two red-brown leather shoulder straps, with two long thin antennas rising from its top, each tipped with a lime-green bead.
Belt: a brown leather belt holding a row of exactly five small glass tubes with brass stoppers: one red, one blue, one green, one yellow and one purple. A large brass canister hangs at her right hip.
Shorts: dark olive cargo shorts.
Handset: a black telephone handset on a coiled black cord that runs to the radio pack.

[Scene]
The tape is ticker tape punched with rows of small round holes. It curls in wide loops behind and above her, with lime-green sparks along it. Stacks of wooden supply crates blur behind her.

[Layout]
She is large and sharp in the foreground. Her whole face, both hair tails and both hands are in the upper half, in clear view. The light effects stay behind her.
```
네거티브
```
monochrome, sepia, face covered, face in the lower half, full body, cropped head, letters, numbers, tape across her body, letters on the tape, cropped hand, antennas on the left side of the image, hat, cap, beret, helmet, goggles, hair ribbon, even twin tails, green hair, pink hair, blonde hair, blue eyes, six tubes, too many tubes, both sleeves rolled up, short sleeves, gloves on both hands, matching socks, thigh-high socks, skirt, long trousers, coat, cape, gun, rifle, sword, smartphone, gears, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 14 card_k_bypass — 우회 통신 (노랑 · 필살기 · 리더 스킬) ✅

- [x] 확정: 2026-12-03 · 사용자가 고른 그림 (5차 프롬프트, 고친 곳 없음) → `selected/14_card_k_bypass.webp` → 게임 `card_k_bypass.png`

다시 뽑지 않아요.
- **디자인:** 관 다섯 개가 빨강 · 파랑 · 초록 · 노랑 · 보라 순 (둘째와 셋째 사이가 벌어짐) · 배낭과 안테나 2개는 화면 오른쪽 · 접은 소매와 장갑은 화면 왼쪽 · 휘장은 화면 오른쪽 위팔 · 양쪽 머리 묶음이 맞음 · 황동 통은 화면 왼쪽 허리. 고친 곳이 없어요.
- **게임:** 832×1260(2:3)에서 위 11px · 아래 60px을 잘라 832×1189 → 1400×2000 (1.68배로 키움).
- **리더 스킬 버튼의 머리 (12-03 사용자 요청):** 콜스틴이 리더라 우회 통신이 리더 스킬이 되면, 전투 화면 오른쪽 위의 리더 스킬 버튼 안에 이 카드의 머리가 들어가요. 카드 원화(1400×2000)의 (370, 160) ~ (1070, 860) 700px 상자를 원으로 잘라 256×256 `icon_leader.png`로 만들었어요 (`python Art/_tools/make_leader_icons.py`). 이 카드를 다른 그림으로 바꾸면 그 스크립트의 상자 좌표를 다시 맞춘 뒤 실행해요. 버튼에서는 어두운 머리 위에 밝은 머리가 대기시간만큼 시계 방향으로 채워지고, 글자(READY · 남은 시간)는 원의 아래쪽에 나와요.
- 프롬프트와 다른 점 (그대로 확정): 황동 통에서 솟는 번개가 없음 · 관이 빛나지 않음 · 휘장이 3개 · 배낭이 납작한 무전기 모양.

아래는 **다시 뽑고 싶을 때만** 쓰는 설정과 프롬프트예요.

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **2:3 (또는 3:4)** / XL |
| Smart Reference | 없음 (디자인이 틀릴 때만 00, 공통 블록 ⑦) |
| 팔레트 | Background C 노랑 (쓰는 경우) |
| 저장 | `Art/Characters/Colstin/pixai/14_card_k_bypass/1~4` |

필살기라 네 장 가운데 가장 강한 그림이에요. 통화는 그대로 하면서(화면 오른쪽의 맨손, 턱 아래) 장갑 낀 오른팔을 옆으로 내뻗어(화면 왼쪽) 손가락을 튕겨 회로를 돌려 버려요. 대담하게 웃으며 정면을 봐요. 게임 이펙트 그대로 **오른쪽 허리의 황동 통(축전기)에서 굵은 라임 번개**가 솟고, 큰 라임 고리가 퍼지고, 배경에 **ㄱ자로 꺾인 회로 선**이 흐르고, 벨트의 유리관 다섯 개가 전부 켜져요 (색 효과가 무료로 터지는 카드라서). 번개와 고리는 **등 뒤**예요.
4차의 "아래에서 올려다봄"은 얼굴이 작아지고 턱 밑이 보여서 "눈높이보다 살짝 아래"로 낮췄어요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Card color: deep amber-gold, in the background and the glow only. Her hair, eyes and outfit keep their own colors.

[Camera and pose]
From the knees up, seen from slightly below, almost facing the viewer. The radio pack and both antennas show behind her left shoulder, on the right side of the image. On the left side of the image, her gloved right arm is thrown out to the side and snaps its fingers with a lime-green spark. On the right side of the image, her bare left hand holds the black handset just below her chin. She grins fearlessly at the viewer.

[Character]
Colstin, a cheerful field radio operator girl of about fifteen.
Hair: deep auburn red-brown hair with blunt bangs and lime-green inner layers, in two mismatched tails: one high spiky ponytail on the right side of her head, and one short low pigtail behind her left ear with a lime-green lower half.
Face: a round, youthful face with large, round, bright amber-orange eyes and soft cheeks.
Headset: a brass radio headset with a band over the top of her head, round earcups and a thin boom microphone curving from the left earcup to her mouth.
Jacket: a cropped olive-khaki field jacket with an open collar, a lime-green zipper and two flap chest pockets, over a dark charcoal turtleneck that covers her waist. Only the right sleeve is rolled up above the elbow; the left sleeve is full length with two unit patches on the upper arm. A dark brown fingerless leather glove on her right hand only.
Radio pack: a tall brass field radio on her back, on two red-brown leather shoulder straps, with two long thin antennas rising from its top, each tipped with a lime-green bead.
Belt: a brown leather belt holding a row of exactly five small glass tubes with brass stoppers: one red, one blue, one green, one yellow and one purple. A large brass canister hangs at her right hip.
Shorts: dark olive cargo shorts.
Handset: a black telephone handset on a coiled black cord that runs to the radio pack.

[Scene]
The five tubes on her belt glow in their own colors. Behind her, a thick lime-green lightning bolt rises from the brass canister at her hip, and a large lime-green ring expands. Glowing circuit lines with right-angle bends cross the amber background.

[Layout]
She is large and sharp in the foreground. Her whole face, both hair tails and both hands are in the upper half, in clear view. The light effects stay behind her.
```
네거티브
```
monochrome, sepia, face covered, face in the lower half, full body, cropped head, letters, numbers, calm face, blue lightning, antennas on the left side of the image, hat, cap, beret, helmet, goggles, hair ribbon, even twin tails, green hair, pink hair, blonde hair, blue eyes, six tubes, too many tubes, both sleeves rolled up, short sleeves, gloves on both hands, matching socks, thigh-high socks, skirt, long trousers, coat, cape, gun, rifle, sword, smartphone, gears, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

---

## 03 profile_bg — 소개 원화 (배경 있음)

- [ ] A) Flash 시험 · 날짜: — · 메모: —
- [ ] B) Pro · 고른 날: — · 고른 번호: —

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **3:5** / XL |
| Smart Reference | 없음 (디자인이 틀릴 때만 00, 공통 블록 ⑦) |
| 팔레트 | Background B 도시 (쓰는 경우) |
| 저장 | `Art/Characters/Colstin/pixai/03_profile_bg/1~4` |

**00과 같은 자세**(오른손 브이 + 수화기를 허리 옆에, 정면을 봄)에 배경만 도시로 바꾼 그림이에요. 통신병이라 전신주와 늘어진 전선을 넣었어요. 이 그림은 00과 똑같이 나와야 하니 Smart Reference에 00을 넣고 뽑는 쪽이 맞아요 (공통 블록 ⑦의 문장에서 `in a new pose, `만 빼고 붙이기).

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Warm golden-hour light from the upper right, kept soft and pastel.

[Camera and pose]
A single full-body figure seen from eye level, standing almost facing the viewer. The radio pack and both antennas show behind her left shoulder, on the right side of the image. Her gloved right hand makes a V sign beside her right cheek, and her left hand holds the black handset down at her left hip. She looks at the viewer with a wide grin that shows her teeth.

[Character]
Colstin, a cheerful field radio operator girl of about fifteen, around six heads tall.
Hair: deep auburn red-brown hair with blunt bangs and lime-green inner layers, in two mismatched tails: one high spiky ponytail on the right side of her head, and one short low pigtail behind her left ear with a lime-green lower half.
Face: large amber-orange eyes.
Headset: a brass radio headset with a band over the top of her head, round earcups and a thin boom microphone curving from the left earcup to her mouth.
Jacket: a cropped olive-khaki field jacket with an open collar, a lime-green zipper and two flap chest pockets, over a dark charcoal turtleneck that covers her waist. Only the right sleeve is rolled up above the elbow; the left sleeve is full length with two unit patches on the upper arm. A dark brown fingerless leather glove on her right hand only.
Radio pack: a tall brass field radio on her back, on two red-brown leather shoulder straps, with two long thin antennas rising from its top, each tipped with a lime-green bead.
Belt: a brown leather belt holding a row of exactly five small glass tubes with brass stoppers: one red, one blue, one green, one yellow and one purple. A large brass canister hangs at her right hip.
Legs: dark olive cargo shorts with a flap pocket on the left thigh. Mismatched socks: a lime-and-olive striped calf-high sock on her right leg and a short dark gray sock on her left leg. Brown leather lace-up ankle boots.
Handset: a black telephone handset on a coiled black cord that runs to the radio pack.

[Scene]
Behind her is a softly blurred steampunk city street at golden hour: brass pipes, copper rooftops, telegraph poles with sagging wires, airships and a clock tower under a peach sunset sky.

[Layout]
Her whole body fits inside the frame, from the antenna tips down to the soles of her boots, standing on the street. She fills about 85 percent of the image height, centered.
```
네거티브
```
other people, crowd, signs with letters, modern buildings, cars, cropped feet, antenna cut off, antennas on the left side of the image, hat, cap, beret, helmet, goggles, hair ribbon, even twin tails, green hair, pink hair, blonde hair, blue eyes, six tubes, too many tubes, both sleeves rolled up, short sleeves, gloves on both hands, matching socks, thigh-high socks, skirt, long trousers, coat, cape, gun, rifle, sword, smartphone, gears, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

---

## 막혔을 때

원칙: **문장을 덧붙이지 말고, 틀린 부분의 문장을 바꿔요.** 네거티브는 한두 단어만 더해요.

| 증상 | 먼저 해 볼 것 |
|---|---|
| 모자 · 베레모 · 헬멧이 씌워짐 | 탈락. 계속 나오면 헤드셋 줄의 `with a band over the top of her head`를 `with a band resting directly on her hair`로 바꾸고, 첫 줄의 `field radio operator girl`을 `radio operator girl`로 바꾸기 (`field`가 군모를 부름) |
| 양쪽 머리가 같은 높이의 양갈래 | 머리 줄의 `in two mismatched tails:`를 `in two lopsided tails of different heights:`로 바꾸기. 그래도 나오면 `one short low pigtail`을 `one tiny low pigtail`로 |
| 두 소매가 다 접힘 · 다 내려옴 · 반소매 재킷이 됨 | 재킷 줄의 `Only the right sleeve is rolled up above the elbow;`를 `Her right sleeve is rolled up above the elbow, showing her bare forearm;`으로 바꾸기. 하나만 틀리면 편집기 |
| 장갑이 양손 · 손가락까지 덮음 | 나머지가 좋으면 편집기. 계속 나오면 장갑 문장을 `One dark brown fingerless leather glove, worn on her right hand; her left hand is bare.`로 바꾸기 |
| 양말이 양쪽 같음 | 나머지가 좋으면 편집기로 한쪽만 고치기 (긴 쪽을 살색으로 지우는 게 쉬움) |
| 관이 여섯 개 넘게 나옴 | 나머지가 좋으면 편집기로 지우기. 계속 나오면 벨트 줄의 `a row of exactly five small glass tubes`를 `only five small glass tubes, widely spaced,`로 바꾸기 |
| 관의 색 순서가 틀림 | 다섯 개면 통과. 편집기로 색만 바꾸기 |
| 안테나가 화면 왼쪽에 나옴 | 탈락. `[Camera and pose]`의 둘째 문장이 ⑥과 같은지 확인. 계속 나오면 그 문장을 `Her body is angled slightly toward the left of the image, so the radio pack and both antennas show behind her left shoulder, on the right side of the image.`로 바꾸기 |
| 장갑 낀 손이 수화기를 듦 | 탈락. 수화기 문장이 `On the right side of the image, her bare left hand holds the black handset`으로 시작하는지 확인. 계속 나오면 캐릭터 블록의 장갑 문장을 `One dark brown fingerless leather glove, worn on her right hand; her left hand is bare.`로 바꾸기 |
| 수화기를 귀에 댐 (09 · 10) | `in front of her mouth`를 `right in front of her open mouth, like a microphone`으로 바꾸기 |
| 09의 든 손이 위로 잘림 | 레이아웃의 `with empty space above her fingertip`을 `with a wide empty margin above her raised hand`로 바꾸기. 조금 잘린 정도면 편집기의 확장으로 |
| 04가 계속 정면을 봄 | 얼굴 문장을 `Her head is turned sharply to her left in profile, looking toward the right edge of the image.`로 바꾸기 |
| 07이 공중에 뜸 · 윙크함 | 네거티브 맨 앞으로 `jumping, floating, winking` |
| 좌우가 뒤집힘 (높은 포니테일이 화면 오른쪽) | 탈락. 좌우반전으로 고치지 않고 다시 뽑기 |
| 올리브가 연두 · 민트로 바램 | 재킷 줄의 `olive-khaki`를 `dark olive-khaki`로 바꾸기. 그래도 바래면 Character 팔레트 켜기 |
| 머리가 분홍 · 주황 · 초록 | 머리 줄의 `deep auburn red-brown hair`를 `dark auburn red-brown hair`로, 초록이 번지면 `lime-green inner layers`를 `a thin lime-green inner layer`로 바꾸기 |
| 헤드셋이 요즘 헤드폰처럼 나옴 | 헤드셋 줄의 `a brass radio headset`을 `an old-fashioned brass radio operator's headset`으로 바꾸기 |
| 수화기가 스마트폰 · 무전기로 나옴 | 수화기 줄의 `a black telephone handset`을 `an old black rotary-telephone handset`으로 바꾸기 |
| 안테나가 하나 · 세 개 | 편집기로 고치기 |
| 00 · 03이 아닌데 얼굴 옆 브이 | 탈락. 네거티브 맨 앞으로 `v sign, peace sign`. Smart Reference를 넣었다면 빼기 |
| 위에서 내려다본 구도 | `[Camera and pose]` 첫 문장이 ⑥과 글자 하나까지 같은지 확인. 같으면 다시 뽑기 (Flash) |
| 어른처럼 나옴 · 다리가 길어짐 | 첫 줄의 `around six heads tall`을 `around five and a half heads tall`로 바꾸기 |
| 카드 색이 머리 · 살 · 옷까지 물들임 | 탈락. `[Style]` 끝 줄의 `in the background and the glow only`를 `only in the background behind her`로 바꾸기. 팔레트를 켰다면 끄기 |
| 카드에서 이펙트 · 띠지가 얼굴이나 옷을 가림 | 조금이면 편집기로 지우기. 계속 나오면 `[Scene]`에서 가장 긴 문장 하나를 빼기 (이펙트는 줄여도 돼요) |
| 카드에서 얼굴이 작게 나옴 · 전신이 됨 | `[Camera and pose]` 첫 문장의 `From the hips up` · `From the thighs up` · `From the knees up`을 `From the waist up`으로 바꾸기 |
| 카드의 얼굴이 00과 다름 (눈이 가늘다 · 어른스럽다) | 공통 블록 ⑦: Smart Reference에 `selected/00_master.webp` + 문장 한 줄, Flash로 1번 |
| 12에서 장갑 낀 손이 수화기를 잡음 · 귀덮개가 안 잡힘 | `holds the rim of her earcup and turns it like a tuning dial`을 `rests on her earcup`으로 바꾸기 |
| 그림체가 00과 다름 · 평범해짐 | LoRA 3개가 켜져 있고 비중이 0.7 · 0.4 · 0.5인지, 스타일 문단을 바꾸지 않았는지 확인. 00을 뽑은 조합이 다르면 그 조합을 알려 주세요 |
| 예전과 같은 결과가 나옴 | 프롬프트 · 네거티브 칸에 다른 그림의 문장이 남았는지 확인 |
| 디자인이 계속 틀림 (3회 이상) | 공통 블록 ⑦: Smart Reference에 `selected/00_master.webp` + 문장 한 줄, Flash로 1번 |
| 손이 어색함 | 편집기로 수정 |

---

## 고르기 기록

| 번호 | 고른 날 | 고른 후보 | selected 파일 | 메모 |
|---|---|---|---|---|
| 00 | 2026-12-01 | 사용자가 직접 생성한 그림 | `selected/00_master.webp` (800×1323, 배경이 지워진 판) | 정면 전신 · 오른손 브이 · 왼손 수화기 · 약 5.8등신. 가장자리에 흰 테두리가 남아 있음. 원본 사본 `ref/colstin_design_ref_2026-12-01.webp` |
| 04 | 2026-12-02 | 사용자가 고른 1장 | `selected/04_sd_idle.png` (800×1323, 관 색 고침). 원본 `04_sd_idle/idle_original.webp` | 정면 전신 · 왼손(맨손)으로 수화기를 입에 대고 통화 · 장갑 낀 오른손은 허리 · 배낭과 안테나 2개는 화면 오른쪽 · 붐 마이크 있음. 관이 빨강 · 파랑 · 초록 · 보라 · 흰색으로 나와서 `make_colstin_art.py`로 넷째를 노랑 · 다섯째를 보라로 바꿈 (12-02 사용자 요청). 눈이 화면 왼쪽을 봄 · 낮은 양갈래가 화면 왼쪽(포니테일과 같은 쪽) · 오른쪽 소매는 손목 근처에서 접힘. 게임 `sd_idle.png`: 키 520px (머리끝 y 66 ~ 밑창 y 1285, 0.427배), 발 아래 끝 y=961, 두 발의 가운데(원본 x 428) = 512 |
| 05 | 2026-12-02 | 사용자가 고른 1장 | `selected/05_sd_cast_skill.png` (800×1323, 관 색 고침). 원본 `05_sd_cast_skill/cast_original.webp` | 정면 전신 · 장갑 낀 오른팔을 하늘로 뻗어 검지로 가리킴 · 왼손(맨손)으로 수화기를 입에 대고 외침 · 배낭과 안테나 2개는 화면 오른쪽 · 정면을 보고 웃음. 관이 빨강 · 청록 · 노랑 · 파랑 · 보라로 나와서 `make_colstin_art.py`로 둘째를 파랑 · 셋째를 초록 · 넷째를 노랑으로 바꿈 (12-02 사용자 요청). 붐 마이크가 안 보임 · 뻗은 오른팔 소매가 손목까지 내려와 있음 (그대로 확정). 게임 `sd_cast_skill.png`: 대기 배율(0.427)의 1.06배, 발 아래 끝 y=961, 두 발의 가운데(원본 x 432) = 512 |
| 07 | 2026-12-02 | 사용자가 고른 1장 | `selected/07_sd_hit.webp` (800×1323, 고친 곳 없음) | 정면 전신 · 장갑 낀 오른손으로 헤드셋 밴드를 붙잡음 · 왼손(맨손)은 수화기를 가슴에 · 한쪽 눈을 감고 이를 악묾 · 무릎을 굽히고 몸이 기울어짐 · 배낭과 안테나 2개는 화면 오른쪽 · 관 5개가 빨강 · 파랑 · 초록 · 노랑 · 보라 순 · 붐 마이크 있음. 오른쪽 소매가 손목까지 내려와 있고 배낭이 납작한 무전기 모양 (그대로 확정). 게임 `sd_hit.png`: 대기 배율(0.427)의 0.92배 (헤드셋 폭이 대기의 약 1.12배 · 군화 높이가 약 1.08배로 크게 그려진 그림), 발 아래 끝 y=961, 두 발의 가운데(원본 x 400) = 512 |
| 09 | 2026-12-02 | 사용자가 고른 1장 (4차 프롬프트) | `selected/09_cutin_cast.png` (800×1323, 관 색 고침). 원본 `09_cutin_cast/cutin_cast_original.webp` | 정면 · 머리 ~ 허벅지 · 장갑 낀 오른손 검지를 머리 옆에서 하늘로 · 맨손(왼손)으로 수화기를 턱 아래에 · 입을 벌리고 웃으며 정면을 봄 · 배낭과 안테나 2개는 화면 오른쪽 · 오른쪽 소매만 팔꿈치 위로 접힘 · 휘장은 왼쪽 위팔 · 붐 마이크 있음. 관이 빨강 · 청록 · 노랑 · 보라 · 보라로 나와서 `make_colstin_art.py`로 둘째를 파랑 · 셋째를 초록 · 넷째를 노랑으로 바꿈 (12-02 사용자 요청). 배낭이 납작한 무전기 모양 (그대로 확정). 게임 `cutin_cast.png`: 1.0배, 왼쪽 x −30 · 위 y 27, 눈 가운데 ≈ (394, 368), 그림 x 0 ~ 711 |
| 10 | 2026-12-02 | 사용자가 고른 1장 | `selected/10_cutin_idle.webp` (800×1323, 고친 곳 없음) | 정면 · 머리 ~ 허벅지 · 맨손(왼손)으로 수화기를 입 앞에 · 장갑 낀 오른손은 머리 옆 · 이를 드러내고 웃으며 화면 오른쪽을 흘끗 봄 · 배낭과 안테나 2개는 화면 오른쪽 · 관 5개가 빨강 · 파랑 · 초록 · 노랑 · 보라 순 · 오른쪽 소매만 팔꿈치 위로 접힘 · 휘장은 왼쪽 위팔 · 붐 마이크 있음. 배낭이 납작한 무전기 모양 (그대로 확정). 게임 `cutin_idle.png`: 1.0배, 왼쪽 x −40 · 위 y 30, 눈 가운데 ≈ (348, 368), 그림 x 13 ~ 695 |
| 11 | 2026-12-02 | 사용자가 고른 1장 (5차 프롬프트) | `selected/11_card_k_signal.webp` (1152×1744, 고친 곳 없음) | 정면 · 엉덩이 위 · 장갑 낀 오른손을 펴서 인사 · 맨손(왼손)으로 수화기를 턱 아래에 · 입을 벌리고 웃으며 정면을 봄 · 배낭과 안테나 2개는 화면 오른쪽 · 관 5개가 빨강 · 파랑 · 초록 · 노랑 · 보라 순 · 오른쪽 소매만 팔꿈치 위로 접힘 · 휘장은 왼쪽 위팔 · 붐 마이크 있음 · 크림-금빛 배경, 등 뒤에 흰 원 · 라임 전파 호 · 작은 점의 줄과 고리. 배낭이 납작한 무전기 모양 (그대로 확정). 게임 `card_k_signal.png`: 위 15px · 아래 83px을 잘라 1400×2000 |
| 12 | 2026-12-03 | 사용자가 고른 1장 (5차 프롬프트) | `selected/12_card_k_amp.webp` (832×1260, 고친 곳 없음) | 정면 · 허리 위 · 장갑 낀 오른손으로 귀덮개를 잡음 · 맨손(왼손)으로 수화기를 입 옆에 · 능청스러운 미소 · 관 5개가 빨강 · 파랑 · 초록 · 노랑 · 보라 순 · 보라 배경, 전파 물결, 머리 위 다이얼 고리. 붐 마이크 끝이 라임색 (그대로 확정). 게임 `card_k_amp.png`: 아래 71px을 잘라 1400×2000 |
| 13 | 2026-12-03 | 사용자가 고른 1장 (5차 프롬프트) | `selected/13_card_k_order.webp` (832×1260, 고친 곳 없음) | 정면 · 허벅지 위 · 장갑 낀 오른손으로 띠지를 머리 위에 듦 · 맨손(왼손)으로 수화기를 턱 아래에 · 입을 벌리고 웃으며 정면을 봄 · 관 5개가 빨강 · 파랑 · 초록 · 노랑 · 보라 순 · 구멍 뚫린 띠지 · 라임 스파크 · 나무 상자. 접은 소매 쪽 팔에도 휘장 하나 · 화면 오른쪽 허리에 가죽 주머니 (그대로 확정). 게임 `card_k_order.png`: 위 21px · 아래 50px을 잘라 1400×2000 |
| 14 | 2026-12-03 | 사용자가 고른 1장 (5차 프롬프트) | `selected/14_card_k_bypass.webp` (832×1260, 고친 곳 없음) | 정면 · 허벅지 위 · 몸을 살짝 기울임 · 장갑 낀 오른손으로 손가락을 튕김 · 맨손(왼손)으로 수화기를 턱 아래에 · 이를 드러낸 웃음 · 관 5개가 빨강 · 파랑 · 초록 · 노랑 · 보라 순 · 호박색 배경에 ㄱ자 라임 회로 선과 라임 고리. 번개 없음 · 휘장 3개 (그대로 확정). 게임 `card_k_bypass.png`: 위 11px · 아래 60px을 잘라 1400×2000. 머리 (370, 160) ~ (1070, 860)을 `icon_leader.png`로 |
| 06 (선택) | | | | |
| 08 (선택) | | | | |
| 03 | | | | |

**검수 기준** (00과 나란히 놓고 비교)
- **외형:** 적갈색 머리 + 라임 속머리 · 화면 왼쪽의 높은 삐죽한 포니테일과 화면 오른쪽의 낮은 짧은 양갈래(아래 절반 라임) · 일자 앞머리 · 호박색 눈 · **모자 없음** · 황동 헤드셋과 화면 오른쪽 뺨의 붐 마이크 · 올리브 크롭 재킷(젖혀진 깃 · 라임 지퍼 · 가슴 주머니 2개) · **화면 왼쪽 소매만 팔꿈치 위로 접음** · 화면 오른쪽 위팔의 휘장 2개 · 짙은 회색 터틀넥 · **화면 왼쪽 손에만 손가락이 나오는 갈색 장갑** · 붉은 갈색 멜빵끈 · 등의 황동 무전기 배낭과 라임 구슬 안테나 2개 · **벨트의 유리관 5개: 화면 왼쪽부터 빨강 · 파랑 · 초록 · 노랑 · 보라** · 화면 왼쪽 허리의 큰 황동 통 · 짙은 올리브 카고 반바지(화면 오른쪽 허벅지에 주머니) · 화면 왼쪽 다리의 줄무늬 종아리 양말과 화면 오른쪽 다리의 짧은 회색 양말 · 갈색 끈 발목 군화 · 왼손의 검은 수화기와 꼬인 줄 · 십대 중반 얼굴과 약 6등신
- **성격:** 두 손이 서로 다른 일을 하고 있는지
- **카드 (5차):** 콜스틴의 색이 00 그대로인지 (카드 색은 배경과 빛에만) · 얼굴 전체와 두 머리 묶음이 가려지지 않았는지 · 이펙트가 등 뒤에 있는지
- **그림체:** 00, 그리고 로제타 00 · 카스틸 00 · 마리엔 00과 나란히 놓고 비교. 얇은 선 · 평평한 셀 채색 · 볼의 빗금 홍조
- **각도:** 전신은 눈높이 · 거의 정면, 고개만 오른쪽
- 손 모양 (편집으로 고칠 수 있으면 통과) · 잘림 · 실루엣 · 규격 구도

웹 결과 상세에 시드가 보이면 메모 칸에 같이 적어 두세요 (상업 이용 기록용).
