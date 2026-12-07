# 마리엔 PixAI 주문서 (웹 생성)

처음 만든 날: 2026-11-29 · **8차 개정: 2026-11-30 (전면 재작성 — 00 그림 한 장만 보고 프롬프트를 전부 새로 씀)** · **9차 (11-30): 04 대기 추가, 05 · 07 · 카드의 구도와 행동을 새로 짬, 02 삭제** · **10 ~ 12차 (11-30): 은회색 눈썹과 속눈썹, 맑은 옅은 민트 눈, 포니테일은 어깨 앞으로 내려 가슴 위에, 카드 11 · 13 · 14 구도 새로** · **13차 (11-30): 눈 · 눈썹 문장을 9차로 롤백, 카드 11 · 13 · 14 구도를 완전히 새로** · **14차 (11-30): 카드 13 · 14를 정면 + 단순한 동작으로 다시** · **15차 (11-30): 카드 13 · 14를 사용자가 준 안대로** · **16차 (12-01): 카드 11 · 14를 가방을 열지 않는 구도로, 11은 왼쪽 · 14는 오른쪽** · **17차 (12-01): 가방 문장에 앞면 왼쪽 시험관 2개 + 십자를 ② · ③ 모두에, ③에 바지 줄** · 00 · 04 · 05 · 07 · 09 · 10 · 12 · 15 확정 (전투 그림 3장 · 컷인 2장 완료) → 12-01 카드 11 · 13 · 14 확정 → **카드 다섯 장 완료**, 남은 것은 03 배경 있는 소개 원화(나중)
참고 자료: [캐릭터 아트 가이드](캐릭터_아트_가이드.md) · [마리엔 아트 시트](마리엔_아트.md) (테마색 · 게임 이펙트 설명) · [카스틸 주문서](카스틸_PixAI주문서.md) · [로제타 주문서](로제타_PixAI주문서.md)
7차까지의 예전 주문서: `_backup_before_marien_ordersheet_rewrite_2026-11-30/마리엔_PixAI주문서.md`

## 이번 개정에서 바뀐 것

1~7차는 결과가 틀릴 때마다 문장을 덧붙여서 프롬프트가 3,000자에 꽉 찼고, 문장끼리 서로 부딪쳤어요. 8차는 **00 그림에 보이는 것만** 적어서 처음부터 다시 썼어요.

| 무엇 | 7차까지 | 8차 | 이유 |
|---|---|---|---|
| 캐릭터 블록 | 고칠 때마다 덧붙인 문장 (좌우 지시 · 부정문 · 강조 표현이 섞임) | **00에 보이는 것을 부위별로 한 줄씩** (머리 · 얼굴 · 재킷 · 팔 · 다리 · 가방) | 사용자 요청 (11-30): 이 그림만 보고 새로 |
| 전신 그림의 각도 | 오른쪽을 보는 3/4 | **00과 같은 각도** (거의 정면, 살짝 오른쪽). 00을 뽑은 문장을 그대로 씀 | 오른쪽 3/4 전신은 4번 시험(1 · 5 · 6 · 7차 02)에서 모두 위에서 내려다본 구도가 되고, 몸 뒤로 가야 할 가방이 앞으로 나옴. 00의 각도는 한 번에 나왔음 |
| 전투 대기 | 02를 새로 뽑아서 씀 | **00을 그대로 씀** (로제타와 같음). 02는 선택 | 위와 같음 |
| 포니테일 | "어깨 앞으로 내려 가슴 위로" | 8 · 9차: 00 그대로 (어깨를 지나 허리까지) → **10차: 어깨 앞으로 내려 묶은 쪽 가슴에 얹힘** (이른바 단명 헤어) | 11-30 사용자 지정: 참고 그림과 같은 머리 모양. 긍정문 한 문장으로만 적고, 등 뒤 포니테일은 네거티브로 막음 |
| 눈썹 (10차) | 적지 않음 | **가는 은회색 눈썹** | 11-30 사용자 지정. 네거티브에 `dark eyebrows` |
| 눈 (11차) | `with white highlights` (흰 안광) | **안광 없음, 옅은 파스텔 민트 눈동자 + 탁한 회녹색 동공**: `pale pastel mint irises and muted gray-green pupils, drawn flat and matte`, 속눈썹도 은회색 | 11-30 사용자 지적: 기준 그림을 확대하고 색을 재 보니 흰 안광이 없고, 눈동자는 진한 초록이 아니라 옅은 파스텔 민트, 동공은 회녹색, 속눈썹은 은회색. 8차에서 잘못 적은 것을 바로잡음. 네거티브에 `eye highlights, sparkling eyes`. 글자 수를 맞추려고 05의 "포니테일이 살짝 들림" 문장을 뺌 (가슴에 얹힌 머리와도 안 맞음) |
| 소매 | 민무늬 (커프스 금지) | **민무늬 + 손목에 작은 황동 단추 3개** (00 그대로). 넓은 커프스는 네거티브로 막음 | 이 그림 기준 |
| 본문의 부정문 | `never ...`, `not a ...` | **없음** | 부정문 안의 단어(`from above`, `box`)가 오히려 그림을 그쪽으로 끌었음 |
| 눈 (12차) | 11차: `pale pastel mint irises and muted gray-green pupils, drawn flat and matte` + 네거티브 `eye highlights` | **`clear light mint-green irises, the same mint as her ribbon, and soft dark-green pupils`**, `gentle eyes`. 네거티브는 `eye highlights`를 빼고 `gray eyes, empty eyes` | 11-30 카드 시험 4장(11 · 12 · 13 · 14)의 눈이 전부 생기 없는 회색으로 나옴. "무광 · 탁한 · 회녹색"이 색과 생기를 같이 뺐음. 안광은 프롬프트로 막지 않고, 나오면 `fix_marien_eyes.py`로 지움 |
| 카드 11 · 13 · 14 (12차) | 11: 정면 · 13: 손 클로즈업 · 14: 로우앵글 전신 + 돌바닥 | 11: 몸을 살짝 돌리고 고개를 숙임 · **13: 오른쪽으로 손바닥을 내밀어 막는 자세 + 육각 방벽** · **14: 허벅지 위, 살짝 아래에서, 하늘 배경, 가방에서 캡슐이 솟음** | 11-30 사용자: 커튼(12) 말고는 건질 것이 없음. 13은 뻣뻣한 정면, 14는 위에서 내려다본 구도에 캡슐이 고리 모양으로 늘어섬 |
| 눈 · 눈썹 (13차 롤백) | 10 ~ 12차: 은회색 눈썹 · 안광 없는 눈 · 맑은 민트 눈동자 문장, 네거티브 `gray eyes, empty eyes, sparkling eyes, dark eyebrows` | **9차 문장으로 되돌림**: `Face: large mint-green eyes with white highlights and a light blush on her cheeks.` 네거티브에서도 눈 · 눈썹 단어를 뺌 (머리 문장 · `ponytail behind her back`은 그대로) | 11-30 사용자 요청: 눈동자와 눈썹 프롬프트를 고치기 전으로. 눈은 프롬프트 대신 그림에서 고침 (`fix_marien_eyes.py` · `revive_marien_eyes.py`). 디자인 자체(은회색 눈썹 · 안광 없는 옅은 민트 눈)는 아래 요약 그대로 |
| 카드 11 · 13 · 14 (13차) | 12차: 11 책상 앞 허리 위 · 13 손바닥을 내민 허리 위 · 14 허벅지 위 올려다봄 | **구도를 완전히 새로**: 11 천막 안 상자에 앉아 캡슐을 등불에 비춰 봄 (전신) · 13 한쪽 무릎을 꿇고 땅을 짚어 육각 돔을 세움 (전신, 살짝 위에서) · 14 공중으로 뛰어오르며 캡슐을 뿌림 (대각선 전신, 기울인 카메라) | 11-30 사용자 요청: 커튼 · 구급 캡슐 말고 다른 카드의 구도를 확 바꾸기 |
| 카드 13 · 14 (14차) | 13차: 13 무릎 꿇은 전신 + 돔 · 14 공중 도약 대각선 전신 | **커튼 그림에서 통한 방식으로**: 13 정면 무릎 위, 클립을 얼굴 옆에 들고 뒤에 육각 방벽 · 14 정면 허벅지 위, 캡슐을 머리 위로 높이 들어 터뜨림 + 빛기둥과 십자 | 11-30 사용자: 방호 강화와 긴급 의료보급은 다시. 자세가 복잡할수록 깨졌고, 정면 + 단순한 동작인 12만 쓸 만하게 나왔음 |
| 카드 13 · 14 (15차) | 14차: 13 클립을 얼굴 옆에 듦 + 육각 방벽 · 14 캡슐을 머리 위로 듦 + 빛기둥 | **사용자가 준 안 그대로**: 13 오른손 손바닥을 앞으로 내밀고 왼손은 끈, 놋쇠 껍데기 다섯 개가 주위를 돌며 연보라 증기가 육각판 다섯 개가 됨, 날카로운 눈매, 보라는 증기와 판에만 · 14 덮개를 젖힌 가방을 대각선으로 휘둘러 캡슐 수십 개가 부채꼴로 터짐, 입을 벌려 부름, 아래에서 올려다봄, 옷자락이 그림 밖으로 잘림 | 11-30 사용자가 자세 · 효과 · 표정 · 색 · 구도를 직접 정해 줌 |
| 카드 11 · 14 (16차) | 15차: 11 천막 안 상자에 앉아 무릎 위 가방을 열고 캡슐을 등불에 비춤 · 14 덮개를 젖힌 가방을 휘둘러 캡슐을 쏟음 | **가방을 여는 연출을 뺌.** 11 허리 위 · **왼쪽**을 보며 캡슐 두 개를 얼굴 옆에 듦 · 14 무릎 위 · **오른쪽**으로 달리며 왼팔을 뻗고 뒤에서 캡슐 물결이 흘러가 터짐. 두 그림 모두 가방은 왼쪽 허리 그대로, 네거티브에 `open bag, bag flap open, holding the bag` | 12-01 사용자: 13 방호 강화 말고 11 · 14는 별로. 가방 여는 연출 말고, 하나는 왼쪽 · 하나는 오른쪽을 보게 |
| 바지 (17차) | ③ 상반신용에 다리 줄이 없음 (바지 언급 없음) | ③에 **`Legs: slim pale mint-white trousers under the jacket.`** 한 줄 · 네거티브에 `bare legs` (⑤ · 11 · 14 · 03) | 12-01 사용자: 마리엔은 치마가 아니라 바지. ③을 쓰는 허리 위 · 무릎 위 그림에서 긴 재킷 밑단이 치마처럼 그려짐 (13 방호 강화도 그렇게 보임). 아직 안 뽑은 11 · 14에 반영 |
| 가방 (17차) | ② "앞면에 십자 · 버클 끈, **옆면**에 시험관 2개" · ③ 위치만 (십자 · 시험관 없음) | **② · ③ 같은 문장**: 손잡이 달린 작은 갈색 왕진 가방(가로가 조금 김), **앞면 왼쪽 끝에 시험관 2개가 가죽 고리에 세워져 있고, 그 옆 덮개에 큰 크림색 십자**, 아래에 버클 끈 2개 | 12-01 사용자: 가방 디테일이 자꾸 빠짐. 00처럼 앞면 왼쪽에 시험관 2개 + 십자. ③에 십자 · 시험관이 아예 없어서 ③을 쓰는 카드 · 컷인에서는 나올 수가 없었음. 아직 안 뽑은 11 · 14 · 03에만 반영 (확정된 그림의 프롬프트는 기록이라 그대로) |
| 길이 | 2,900 ~ 3,000자 | **2,000 ~ 3,000자 안** | 한계에 붙으면 뒷부분이 무시될 수 있음 |
| 네거티브 | 80단어 넘음 | **31단어** + 그림마다 몇 단어 | 꼭 필요한 것만 |
| 구도 · 행동 (9차) | 8차: 05 왼팔을 머리 위로 · 07 왼팔로 얼굴을 막음 · 11 캡슐 두 개를 손가락에 · 12 옆에서 팔을 휘두름 · 13 클립을 들어 보임 · 14 가방을 열어 캡슐이 쏟아짐 · 15 손에 든 캡슐. 02 캡슐을 든 대기 | **전부 새로 짬.** 04 대기 "출동 준비" 추가 · 05 "투약"(왼팔을 오른쪽 위로, 오른손은 끈) · 07 "가방 지키기"(두 손으로 끈) · 11 책상 위 가방에 캡슐을 채움 · 12 정면 대칭으로 두 팔을 벌림 · 13 클립에 캡슐을 끼우는 손 클로즈업 · 14 두 팔을 하늘로, 캡슐 불꽃놀이 · 15 공중을 나는 캡슐. **02 삭제** | 사용자 요청 (11-30): 구도와 행동을 완전히 새로. 대기 → 스킬 → 피격이 이어지게, 카드 다섯 장은 구도가 겹치지 않게 |

## 기준 그림

| 번호 | 파일 | 내용 | 상태 |
|---|---|---|---|
| 00 master | `Art/Characters/Marien/pixai/selected/00_master.webp` (1104×1824, 배경 지움) | 거의 정면 전신 · 왼손으로 가방 끈을 쥠 · 오른손은 내림 · 약 6.8등신. **이 주문서의 모든 문장은 이 그림 기준** | ✅ 2026-11-29 |
| 09 cutin_cast | `Art/Characters/Marien/pixai/selected/09_cutin_cast.webp` (718×655, 12-01 누끼 다시 딴 판) | 허리 위 · 완장 찬 왼손으로 캡슐을 내밂 · 입을 벌려 외침 | ✅ 2026-11-30 |
| 10 cutin_idle | `Art/Characters/Marien/pixai/selected/10_cutin_idle.webp` (896×1200, 배경 지움) | 허벅지 위 · 오른손으로 가방 끈 · 미소 | ✅ 2026-11-30 |

**상업 이용 기록**
- 생성: PixAI · Tsubaki.3
- 배경 제거: <도구를 적어 주세요>
- 사람 편집: <무엇을 손으로 고쳤는지>
- Steam에는 AI 사전 생성 콘텐츠로 공개

## 디자인 요약 (00에 보이는 것)

좌우는 모두 **캐릭터 기준**이에요. 00처럼 거의 정면인 그림에서 캐릭터의 오른쪽은 화면 왼쪽에 그려져요.

| 부위 | 내용 | 쪽 |
|---|---|---|
| 머리 | 옅은 민트빛이 도는 흰 머리, 끝으로 갈수록 민트. 층진 앞머리 한 가닥이 눈 사이로 내려옴 · 정수리에 삐친 머리 몇 가닥 | |
| 포니테일 | 뒷머리를 큰 민트 리본으로 목 옆에서 느슨하게 낮게 묶어 **어깨 앞으로 내린** 옆 포니테일 하나 (이른바 단명 헤어). 묶은 쪽 **가슴 위에 얹혀** 허리까지 내려옴. 00은 옆으로 날리지만 이후 그림은 가슴 위 (11-30 사용자 지정) | **오른쪽** 어깨 · 오른쪽 가슴 (화면 왼쪽) |
| 얼굴 | 큰 민트 눈 · **흰 안광 없음.** 눈동자는 아주 옅은 파스텔 민트(`#a2e8c8` ~ `#cffadc`), 동공은 탁한 회녹색(`#7f9284`) · **가는 은회색 눈썹과 속눈썹** · 볼 홍조 · 잔잔한 미소 | |
| 재킷 | 옅은 민트빛 흰 제복 재킷 · 차이나 깃 · 작은 견장 · 작은 황동 단추 두 줄 · 앞섶과 밑단을 따라 가는 민트 선 · 민무늬 소매 끝에 작은 황동 단추 3개 | |
| 벨트 | 갈색 가죽 + 네모 황동 버클 | |
| 완장 · 장갑 | 민트 완장 + 흰 십자 / 흰 장갑 | 완장 **왼팔** (화면 오른쪽) / 장갑 양손 |
| 다리 | 재킷과 같은 색의 슬림한 바지 · 무릎까지 오는 갈색 가죽 끈 부츠 (위에 버클 띠, 낮은 굽) | |
| 가방 | 손잡이 달린 작은 갈색 가죽 왕진 가방 (가로가 조금 김) · **앞면 왼쪽 끝에 민트 약 시험관 2개** (가죽 고리) · 그 옆 덮개에 **큰 크림색 십자** · 아래 버클 끈 2개 · 황동 버클 달린 가죽 끈 | 끈 **오른쪽** 어깨 → 가방 **왼쪽** 허리 (화면 오른쪽) |
| 캡슐 (소품, 00에는 없음) | 손바닥만 한 약 캡슐: 양 끝 리벳 박힌 황동 뚜껑 + 흰 십자가 그려진 민트 약 유리 (게임 `fx_capsule` 모양) | 손에 들 때는 **왼손** (09와 같음) |

## 크레딧

| 작업 | 비용 | 확인 |
|---|---|---|
| Tsubaki.3 Pro · 4장 | **7,700** | 2026-11-24 화면 (로제타) |
| Tsubaki.3 Flash · 4장 (시험용) | 약 2,200 | 버튼 숫자로 확인 |
| 리페인트 1회 | 4,000 | 2026-11-25 (로제타) |

- 무료는 하루 10,000 크레딧이라 **Pro는 하루 1번**이에요. Flash 1번 + Pro 1번이 하루에 들어가요.
- **Flash로 먼저 시험하고, 자세와 구도가 맞으면 Pro로 1번.** Flash 결과를 Pro로 바꿀 수는 없어요.

## 진행 순서

| 단계 | 그림 | 비고 |
|---|---|---|
| ✅ | 00 master | 11-29 확정. 11-30 게임 소개 원화 `profile.png`(501×1200)와 얼굴 아이콘(`icon_round` · `icon_square` 256×256, 어두운 민트 배경)으로 넣음 |
| ✅ | 09 컷인 시전 | 11-30 확정 · 게임에 넣음 (`cutin_cast.png`, `Art/_tools/make_marien_art.py`) |
| ✅ | 10 컷인 대기 | 11-30 확정 · 게임에 넣음 (`cutin_idle.png`) |
| ✅ | 04 전투 대기 | 11-30 확정 · 게임에 넣음 (`sd_idle.png`). "출동 준비": 오른손은 끈 · 왼손은 가방 위. 눈만 `Art/_tools/fix_marien_eyes.py`로 고친 판 |
| ✅ | 05 스킬 시전 | 11-30 확정 · 게임에 넣음 (`sd_cast_skill.png`). 왼팔을 오른쪽 위로 뻗고 손을 폄 · 오른손은 끈. 카드 전부 · 필살기 · 리더 스킬이 이 그림을 써요 |
| ✅ | 07 피격 | 11-30 확정 · 게임에 넣음 (`sd_hit.png`). "가방 지키기": 두 손으로 끈을 쥐고 한쪽 눈을 감음 |
| ✅ | 12 방열 커튼 카드 | 11-30 확정 · 게임에 넣음 (`card_m_curtain.png`) |
| ✅ | 15 구급 캡슐 카드 | 11-30 게임에 넣음 (`card_d_capsule.png`, `Art/_tools/make_marien_card_capsule.jsx`) |
| ✅ | 13 방호 강화 카드 | 12-01 확정 · 게임에 넣음 (`card_m_guard.png`) |
| ✅ | 11 · 14 카드 | 12-01 확정 · 게임에 넣음 (`card_m_aid.png` · `card_m_kit.png`) |
| 없음 | 06 공격 시전 | 피해를 주는 카드가 없어서 만들지 않아요 (게임이 스킬 시전 그림으로 대신해요) |
| 나중 | 03 profile_bg | |

## 공통 규칙

- 모델 **Tsubaki.3**, 모드 **Pro**, 생성 매수 **4장**, **Prompt Helper 끔**, **Quality Tag 끔**, **Recipe 없음**, **Smart Reference 비움**.
- **LoRA는 로제타 · 카스틸과 같은 3개를 같은 비중으로** 켜요. 파티 캐릭터끼리 그림체가 같아야 해요.

  | 순서 | LoRA 이름 (썸네일) | 버전 | 비중 | 트리거 단어 | 상업 이용 |
  |---|---|---|---|---|---|
  | 1 | `:` (콜론 하나 · 갈색 머리 윙크) | DiT.3 | **0.7** | clean outlines, clean lineart, cel shading | 확인 필요 |
  | 2 | `flat` (회색 머리 스케치) | **DiT.3** | **0.4** | 8k, flat color, detail_illustration, sketch, depth of field | 확인 필요 |
  | 3 | `✳` (별표 · 흰 머리 천사) | DiT.3 | **0.5** | digital illustration, cel shading, iridescent palette, pastel aesthetic, pastel colors, soft gradients, subtle color shifts | 확인 필요 |

- **"매개변수 재사용" · "다시 생성"은 예전 프롬프트까지 불러와요.** 프롬프트 칸과 네거티브 칸을 전부 지우고 새로 붙여 넣고, 비율도 다시 고르세요. **7차까지의 프롬프트가 한 줄이라도 남으면 예전 결과가 그대로 나와요.**
- 웹 해상도: XL / L / M. 16:9는 9:16을 고른 뒤 회전 버튼. 카드의 2:3이 없으면 3:4로.
- 네거티브는 **Advanced** 안.
- **프롬프트 구조:** `[Style]` → `[Camera and pose]` → `[Character]` → `[Scene]`(카드 · 03만) → `[Layout]`
- **`[Style]` 첫 문단과 `[Character]` 블록은 그대로 붙여 넣으세요.** 그림마다 바뀌는 건 `[Style]` 끝의 빛 한 줄, `[Camera and pose]`, `[Scene]`, `[Layout]`뿐이에요.
- **결과가 틀려도 문장을 덧붙이지 않아요.** 틀린 부분의 문장을 **바꾸거나**, 작은 것은 편집기로 고쳐요. 본문에 `never`, `not` 같은 부정문은 쓰지 않고, 막을 것은 네거티브에만 넣어요.
- **전신 그림은 00과 같은 각도** (거의 정면, 살짝 오른쪽)로만 뽑아요. 오른쪽을 보는 3/4 전신은 시험에서 계속 깨졌어요.
- **좌우반전 금지:** 포니테일이 화면 오른쪽에 있거나 가방이 화면 왼쪽에 있으면 뒤집힌 그림이에요 (00과 비교).
- **배경:** 투명 PNG가 필요한 그림도 흐린 파스텔 배경으로 뽑고 나중에 지워요.
- **이펙트:** 날아다니는 캡슐 · 십자 · 빛기둥 · 증기 커튼은 전투 그림 · 컷인에 그리지 않아요 (게임의 `MarienFx`가 올려요). 카드 원화만 예외.
- **손:** 손이 조금 어색한 건 그림 편집기로 고쳐요. 손 때문에 다시 뽑지 않아요.
- **저장:** 새 그림은 전부 `Art/Characters/Marien/pixai/` 아래에만. 결과 4장은 `pixai/<번호_이름>/`에 `1`~`4`로 저장하고 "05 골라줘"처럼 말해 주세요.
- 웹에서 생성물을 **게시하지 마세요**.

## 팔레트 (웹 Color Palette, 쓰는 경우만)

**Character**: 꺼 둬요. 색이 흔들리면 Extract from image에 `selected/00_master.webp`를 넣어 켜요. 직접 넣을 때 (00에서 뽑은 근삿값, 8색 · 합 100):
`#e6f5ee 22` `#b8d6ca 12` `#f4fbf8 14` `#7ae0b0 8` `#745944 20` `#3a2a1e 10` `#c9a24e 6` `#fde9e1 8`
(옷 · 옷 그림자 · 머리 · 민트 포인트 · 가죽 · 짙은 가죽 · 황동 · 피부)

**Background**

| 이름 | 쓰는 그림 | Background 색 |
|---|---|---|
| B 도시 배경 | 03 | `#f2d6a8 22` `#d9b36a 20` `#a0804c 16` `#f7e8dc 16` `#835337 14` `#ffcf8e 12` (로제타와 같음) |
| E 초록 카드 | 11 14 15 | `#8ff0c0 30` `#3fbf7f 22` `#1f5e46 18` `#a0804c 15` `#f4fbf6 15` |
| F 파랑 카드 | 12 | `#bff3ff 30` `#6fb8e8 22` `#2a4a6e 18` `#a0804c 15` `#f4fbff 15` |
| D 보라 카드 | 13 | `#a888ff 30` `#ff8a45 20` `#4a2e70 20` `#a0804c 15` `#f7f2ff 15` (로제타와 같음) |

---

## 공통 블록 (복사용 원본)

아래 블록들은 모든 프롬프트에 이미 들어가 있어요. 고칠 일이 생기면 **여기를 먼저 고치고, 아래 프롬프트에 똑같이 반영**하세요.

**① 스타일** (00을 뽑은 문장 그대로. 그림마다 이 아래에 빛 한 줄을 붙여요)
```
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
```

**② 캐릭터 · 전신용** (00에 보이는 것을 부위별로 한 줄씩)
```
[Character]
Marien, a slender field medic girl of about fifteen, around six and a half heads tall, with a soft, youthful face.
Hair: white hair with a faint mint tint that turns mint green toward the tips. Layered bangs with one lock falling between her eyes and a few loose strands on top of her head. Her long back hair is gathered into one loose low side ponytail, tied with a big mint-green ribbon bow at the right side of her neck and draped forward over her right shoulder, so it rests on the right side of her chest and hangs down to her waist.
Face: large mint-green eyes with white highlights and a light blush on her cheeks.
Jacket: a fitted pale mint-white uniform jacket with a stand collar, small shoulder tabs, two rows of small brass buttons, and thin mint-green trim lines running down the front and along the hem. Plain sleeves with three tiny brass buttons at each wrist. A brown leather belt with a square brass buckle around the waist.
Arms: a mint-green armband with a white cross on her left upper arm, and white gloves on both hands.
Legs: slim pale mint-white trousers and knee-high brown leather lace-up boots with a buckled strap at the top and low heels.
Bag: a compact brown leather doctor's bag with a top carry handle, a little wider than it is tall, hangs at her left hip on a leather strap with brass buckles that crosses her chest from her right shoulder. On its front, two glass test tubes of mint-green liquid stand upright in leather loops at the left end, and a large cream cross emblem sits on the flap beside them, above two buckled straps.
```

**③ 캐릭터 · 상반신용** (다리 줄을 빼고, 가방은 위치만)
```
[Character]
Marien, a field medic girl of about fifteen with a soft, youthful face.
Hair: white hair with a faint mint tint that turns mint green toward the tips. Layered bangs with one lock falling between her eyes and a few loose strands on top of her head. Her long back hair is gathered into one loose low side ponytail, tied with a big mint-green ribbon bow at the right side of her neck and draped forward over her right shoulder, so it rests on the right side of her chest and hangs down to her waist.
Face: large mint-green eyes with white highlights and a light blush on her cheeks.
Jacket: a fitted pale mint-white uniform jacket with a stand collar, small shoulder tabs, two rows of small brass buttons, and thin mint-green trim lines running down the front and along the hem. Plain sleeves with three tiny brass buttons at each wrist. A brown leather belt with a square brass buckle around the waist.
Arms: a mint-green armband with a white cross on her left upper arm, and white gloves on both hands.
Legs: slim pale mint-white trousers under the jacket.
Bag: a compact brown leather doctor's bag with a top carry handle, a little wider than it is tall, hangs at her left hip on a leather strap with brass buckles that crosses her chest from her right shoulder. On its front, two glass test tubes of mint-green liquid stand upright in leather loops at the left end, and a large cream cross emblem sits on the flap beside them, above two buckled straps.
```

**④ 캡슐 문장** (캡슐이 나오는 그림에만 `[Character]` 끝에 붙여요)
```
Capsule: a palm-sized medicine capsule with riveted brass caps on both ends and a glass middle full of glowing mint-green liquid, marked with a small white cross.
```

**⑤ 공통 네거티브** (아래 그림마다 이미 합쳐서 적어 뒀어요)
```
purple eyes, blue eyes, ponytail behind her back, short hair, twin tails, hair bun, hat, nurse cap, goggles, skirt, bare legs, dress, long coat, cape, backpack, wide cuffs, bare hands, gears, weapon, gun, syringe, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

**⑥ 00의 각도 · 배치 문장** (전신 그림에 그대로 씀. 00을 뽑은 문장)
```
A single full-body figure seen from eye level, standing almost facing the viewer with a slight turn toward the right.
Her whole body fits inside the frame, from the top of her hair down to the soles of her boots, with a little empty space above her head and below her feet. She fills about 85 percent of the image height, centered. Behind her is a pale, softly out-of-focus pastel background with faint light bokeh.
```

---

## 00 master — 기준 그림 ✅

- [x] 고른 날: 2026-11-29

다시 뽑지 않아요. 같은 자세를 다시 뽑아야 하면 03의 프롬프트에서 `[Scene]`을 빼고 `[Layout]`을 ⑥으로 바꾸면 돼요.

## 04 sd_idle — 전투 대기 ✅

- [x] 고른 날: 2026-11-30 · Flash 1장 · 눈만 편집으로 고침 → 게임 `sd_idle.png`

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **3:5** / XL (00과 같은 비율) |
| Smart Reference | 없음 |
| 저장 | `Art/Characters/Marien/pixai/04_sd_idle/1~4` |

**2026-11-30 추가 (사용자 요청).** "출동 준비" 자세예요. 몸은 00과 같은 각도(거의 정면)로 두고 **고개만 오른쪽(적 쪽)으로 돌려요.** 몸 전체를 오른쪽으로 돌리는 3/4 전신은 시험에서 계속 깨졌기 때문이에요. 오른손은 어깨 근처의 가방 끈(컷인 대기와 같은 손), 왼손은 허리의 가방 위에 얹어서 언제든 가방을 열 수 있는 모습이에요. 마음에 드는 후보가 안 나오면 00을 그대로 대기로 써도 돼요 (로제타와 같은 방식).

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Soft, even light. Shallow depth of field.

[Camera and pose]
A single full-body figure seen from eye level, standing almost facing the viewer with a slight turn toward the right. She stands ready with her feet a shoulder width apart. Her head is turned toward the right, and she watches something off to the right with a calm, alert smile. Her right hand holds the bag strap near her right shoulder, and her left hand rests on top of the satchel at her hip.

[Character]
Marien, a slender field medic girl of about fifteen, around six and a half heads tall, with a soft, youthful face.
Hair: white hair with a faint mint tint that turns mint green toward the tips. Layered bangs with one lock falling between her eyes and a few loose strands on top of her head. Her long back hair is gathered into one loose low side ponytail, tied with a big mint-green ribbon bow at the right side of her neck and draped forward over her right shoulder, so it rests on the right side of her chest and hangs down to her waist.
Face: large mint-green eyes with white highlights and a light blush on her cheeks.
Jacket: a fitted pale mint-white uniform jacket with a stand collar, small shoulder tabs, two rows of small brass buttons, and thin mint-green trim lines running down the front and along the hem. Plain sleeves with three tiny brass buttons at each wrist. A brown leather belt with a square brass buckle around the waist.
Arms: a mint-green armband with a white cross on her left upper arm, and white gloves on both hands.
Legs: slim pale mint-white trousers and knee-high brown leather lace-up boots with a buckled strap at the top and low heels.
Bag: a brown leather medical satchel with a top handle hangs at her left hip, on a leather strap with a brass buckle that crosses her chest from her right shoulder. On its front are a cream cross emblem and two buckled straps; on its side are two test tubes of mint-green liquid.

[Layout]
Her whole body fits inside the frame, from the top of her hair down to the soles of her boots, with a little empty space above her head and below her feet. She fills about 85 percent of the image height, centered. Behind her is a pale, softly out-of-focus pastel background with faint light bokeh.
```
네거티브
```
looking at viewer, walking, cropped feet, purple eyes, blue eyes, ponytail behind her back, short hair, twin tails, hair bun, hat, nurse cap, goggles, skirt, dress, long coat, cape, backpack, wide cuffs, bare hands, gears, weapon, gun, syringe, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

---

## 전투 그림 공통 (05 · 07)

- 전투 동작은 **대기 · 스킬 · 피격 세 장**이에요. 피해를 주는 카드가 없어서 06 공격 그림은 만들지 않고, 필살기 · 리더 스킬도 05를 써요. 전투 불능 그림도 만들지 않아요.
- 05 · 07은 **1:1**, 각도는 대기(04 · 00)와 같아요. 그래서 대기에서 바뀔 때 몸 방향이 튀지 않아요.
- **세 장이 한 동작으로 이어져요 (9차):** 대기 = 오른손은 끈 · 왼손은 가방 위 → 스킬 = 왼손만 오른쪽 위로 뻗음 → 피격 = 두 손으로 끈을 움켜쥠. 오른손이 늘 끈에 있어서 그림이 바뀌어도 튀지 않아요. 컷인 대기(끈을 쥔 오른손) · 컷인 시전(뻗은 왼팔)과도 같은 손이에요.
- 게임에 넣을 때는 카스틸처럼 **머리 크기를 대기와 같게** 맞춰요.
- 게임 파일 이름: `sd_idle` · `sd_cast_skill` · `sd_hit`.

## 05 sd_cast_skill — 전투 스킬 시전 "투약" (모든 카드 · 필살기 · 리더 스킬) ✅

- [x] 고른 날: 2026-11-30 · 1장 · 편집 없이 그대로 → 게임 `sd_cast_skill.png`

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **1:1** / XL |
| Smart Reference | 없음 |
| 저장 | `Art/Characters/Marien/pixai/05_sd_cast_skill/1~4` |

대기(04)에서 가방 위에 있던 **왼손만** 오른쪽 위 대각선으로 뻗어요. 오른손은 대기와 똑같이 끈을 쥐고 있어서, 대기에서 바뀔 때 팔 하나만 움직여 보여요. 손은 펴고 비워 둬요: 그 위에 게임이 캡슐 · 고리를 올리니 **손에 아무것도 없는 후보**를 고르세요. 오른쪽 위로 뻗어서 머리 위 캡슐(응급 준비)과 오른쪽 커튼(방열 커튼) 이펙트 둘 다와 맞아요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
A soft mint-green rim light from the right. Shallow depth of field.

[Camera and pose]
A single full-body figure seen from eye level, standing almost facing the viewer with a slight turn toward the right. Her feet are a shoulder width apart and her heels lift slightly off the ground. She reaches her left arm up toward the upper right with an open, empty gloved hand, as if she has just tossed something into the air. Her right hand holds the bag strap near her right shoulder. Her head is turned toward the right, and she looks up at her raised hand with a determined face and slightly parted lips.

[Character]
Marien, a slender field medic girl of about fifteen, around six and a half heads tall, with a soft, youthful face.
Hair: white hair with a faint mint tint that turns mint green toward the tips. Layered bangs with one lock falling between her eyes and a few loose strands on top of her head. Her long back hair is gathered into one loose low side ponytail, tied with a big mint-green ribbon bow at the right side of her neck and draped forward over her right shoulder, so it rests on the right side of her chest and hangs down to her waist.
Face: large mint-green eyes with white highlights and a light blush on her cheeks.
Jacket: a fitted pale mint-white uniform jacket with a stand collar, small shoulder tabs, two rows of small brass buttons, and thin mint-green trim lines running down the front and along the hem. Plain sleeves with three tiny brass buttons at each wrist. A brown leather belt with a square brass buckle around the waist.
Arms: a mint-green armband with a white cross on her left upper arm, and white gloves on both hands.
Legs: slim pale mint-white trousers and knee-high brown leather lace-up boots with a buckled strap at the top and low heels.
Bag: a brown leather medical satchel with a top handle hangs at her left hip, on a leather strap with a brass buckle that crosses her chest from her right shoulder. On its front are a cream cross emblem and two buckled straps; on its side are two test tubes of mint-green liquid.

[Layout]
Her whole body fits inside the frame, from the fingertips of her raised hand down to the soles of her boots, with a little empty space above and below. She fills about 85 percent of the image height, centered. Behind her is a pale, softly out-of-focus pastel background with faint light bokeh.
```
네거티브
```
capsule, pills, sparkles, glowing effects, cropped hand, cropped feet, purple eyes, blue eyes, ponytail behind her back, short hair, twin tails, hair bun, hat, nurse cap, goggles, skirt, dress, long coat, cape, backpack, wide cuffs, bare hands, gears, weapon, gun, syringe, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 07 sd_hit — 전투 피격 "가방 지키기" ✅

- [x] 고른 날: 2026-11-30 · Flash 1장 · 눈만 편집으로 고침 → 게임 `sd_hit.png`

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **1:1** / XL |
| Smart Reference | 없음 |
| 저장 | `Art/Characters/Marien/pixai/07_sd_hit/1~4` |

오른쪽에서 맞고 왼쪽으로 밀려나요. **두 손으로 가방 끈을 가슴에 꼭 쥐고** 어깨를 웅크려서, 맞으면서도 가방을 놓지 않는 의무관으로 보여요. 로제타 · 카스틸처럼 한쪽 눈만 질끈 감아요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Soft, even light. Shallow depth of field.

[Camera and pose]
A single full-body figure seen from eye level, almost facing the viewer with a slight turn toward the right. She has just been hit by a blow from the right and is pushed back toward the left: her body leans back, her shoulders are hunched, and one foot is off the ground. Both hands clutch the bag strap tightly against her chest. One eye is squeezed shut and the other is open, her teeth gritted. Her ponytail and ribbon fly toward the left.

[Character]
Marien, a slender field medic girl of about fifteen, around six and a half heads tall, with a soft, youthful face.
Hair: white hair with a faint mint tint that turns mint green toward the tips. Layered bangs with one lock falling between her eyes and a few loose strands on top of her head. Her long back hair is gathered into one loose low side ponytail, tied with a big mint-green ribbon bow at the right side of her neck and draped forward over her right shoulder, so it rests on the right side of her chest and hangs down to her waist.
Face: large mint-green eyes with white highlights and a light blush on her cheeks.
Jacket: a fitted pale mint-white uniform jacket with a stand collar, small shoulder tabs, two rows of small brass buttons, and thin mint-green trim lines running down the front and along the hem. Plain sleeves with three tiny brass buttons at each wrist. A brown leather belt with a square brass buckle around the waist.
Arms: a mint-green armband with a white cross on her left upper arm, and white gloves on both hands.
Legs: slim pale mint-white trousers and knee-high brown leather lace-up boots with a buckled strap at the top and low heels.
Bag: a brown leather medical satchel with a top handle hangs at her left hip, on a leather strap with a brass buckle that crosses her chest from her right shoulder. On its front are a cream cross emblem and two buckled straps; on its side are two test tubes of mint-green liquid.

[Layout]
Her whole body fits inside the frame, from the top of her hair down to the soles of her boots, with a little empty space above her head and below her feet. She fills about 85 percent of the image height, centered. Behind her is a pale, softly out-of-focus pastel background with faint light bokeh.
```
네거티브
```
smiling, calm face, standing still, lying on the ground, blood, crying, cropped feet, purple eyes, blue eyes, ponytail behind her back, short hair, twin tails, hair bun, hat, nurse cap, goggles, skirt, dress, long coat, cape, backpack, wide cuffs, bare hands, gears, weapon, gun, syringe, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

---

## 컷인 09 · 10 — 둘 다 확정 ✅

게임에 이미 들어가 있어서 다시 뽑지 않아요. 아래는 **다시 뽑고 싶을 때만** 쓰는 새 프롬프트예요 (고른 그림의 자세를 그대로 적음). 16:9 / XL, 9:16을 고른 뒤 회전 버튼. 배경을 지운 뒤 `Art/_tools/make_marien_art.py`가 1920×1080에 놓아요.

### 09 cutin_cast — 컷인 시전 (긴급 의료보급 · 필살기 · 리더 스킬)

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **16:9** / XL |
| Smart Reference | 없음 |
| 저장 | `Art/Characters/Marien/pixai/09_cutin_cast/1~4` |

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
A soft mint-green rim light from the right. Shallow depth of field.

[Camera and pose]
A medium shot from her head down to her hips, seen from eye level. Her upper body is turned toward the right. She stretches her left arm out toward the right and holds up one medicine capsule in her gloved hand. She looks toward the right and calls out with her mouth open and firm brows.

[Character]
Marien, a field medic girl of about fifteen with a soft, youthful face.
Hair: white hair with a faint mint tint that turns mint green toward the tips. Layered bangs with one lock falling between her eyes and a few loose strands on top of her head. Her long back hair is gathered into one loose low side ponytail, tied with a big mint-green ribbon bow at the right side of her neck and draped forward over her right shoulder, so it rests on the right side of her chest and hangs down to her waist.
Face: large mint-green eyes with white highlights and a light blush on her cheeks.
Jacket: a fitted pale mint-white uniform jacket with a stand collar, small shoulder tabs, two rows of small brass buttons, and thin mint-green trim lines running down the front and along the hem. Plain sleeves with three tiny brass buttons at each wrist. A brown leather belt with a square brass buckle around the waist.
Arms: a mint-green armband with a white cross on her left upper arm, and white gloves on both hands.
Bag: a brown leather medical satchel hangs at her left hip, on a leather strap with a brass buckle that crosses her chest from her right shoulder.
Capsule: a palm-sized medicine capsule with riveted brass caps on both ends and a glass middle full of glowing mint-green liquid, marked with a small white cross.

[Layout]
A wide image. She stands in the left third of the image and her outstretched hand reaches the middle. The right half of the image is empty, and there is empty space above her hair. Behind her is a pale, softly out-of-focus pastel background with faint light bokeh.
```
네거티브
```
cropped head, close-up, flying capsules, light beams, purple eyes, blue eyes, ponytail behind her back, short hair, twin tails, hair bun, hat, nurse cap, goggles, skirt, dress, long coat, cape, backpack, wide cuffs, bare hands, gears, weapon, gun, syringe, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

### 10 cutin_idle — 컷인 대기

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **16:9** / XL |
| Smart Reference | 없음 |
| 저장 | `Art/Characters/Marien/pixai/10_cutin_idle/1~4` |

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
A soft mint-green rim light from the right. Shallow depth of field.

[Camera and pose]
A medium shot from her head down to her thighs, seen from eye level. Her upper body is turned toward the right. Her right hand holds the bag strap near her shoulder and her left arm hangs at her side. She looks toward the right with a gentle smile.

[Character]
Marien, a field medic girl of about fifteen with a soft, youthful face.
Hair: white hair with a faint mint tint that turns mint green toward the tips. Layered bangs with one lock falling between her eyes and a few loose strands on top of her head. Her long back hair is gathered into one loose low side ponytail, tied with a big mint-green ribbon bow at the right side of her neck and draped forward over her right shoulder, so it rests on the right side of her chest and hangs down to her waist.
Face: large mint-green eyes with white highlights and a light blush on her cheeks.
Jacket: a fitted pale mint-white uniform jacket with a stand collar, small shoulder tabs, two rows of small brass buttons, and thin mint-green trim lines running down the front and along the hem. Plain sleeves with three tiny brass buttons at each wrist. A brown leather belt with a square brass buckle around the waist.
Arms: a mint-green armband with a white cross on her left upper arm, and white gloves on both hands.
Bag: a brown leather medical satchel hangs at her left hip, on a leather strap with a brass buckle that crosses her chest from her right shoulder.

[Layout]
A wide image. She stands in the left third of the image. The right half of the image is empty, and there is empty space above her hair. Behind her is a pale, softly out-of-focus pastel background with faint light bokeh.
```
네거티브
```
cropped head, close-up, capsule, open mouth, purple eyes, blue eyes, ponytail behind her back, short hair, twin tails, hair bun, hat, nurse cap, goggles, skirt, dress, long coat, cape, backpack, wide cuffs, bare hands, gears, weapon, gun, syringe, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

---

## 카드 원화 11~15 공통

- 비율 **2:3**(없으면 **3:4**) / XL. 뽑은 뒤 1400×2000(0.7)으로 잘라요.
- **얼굴과 핵심 동작은 위쪽 55% 안.**
- 구도 (16차): 11 허리 위 · **왼쪽**을 보며 캡슐 두 개를 얼굴 옆에 듦 · 12 정면 대칭으로 두 팔을 벌린 무릎 위 · 13 똑바로 서서 손바닥을 내민 무릎 위 + 주위를 도는 껍데기 다섯 개와 육각판 다섯 개 · 14 무릎 위 · **오른쪽**으로 달려가며 왼팔을 뻗고, 뒤에서 캡슐 물결이 흘러가 터짐 · 15 공중의 캡슐 클로즈업. 가방을 여는 그림은 없어요. 조용히 준비하는 11(왼쪽) ↔ 달려 나가는 필살기 14(오른쪽), 평소 눈매(나머지) ↔ 날카로운 눈매(13)로 대비돼요.
- 카드는 빛과 색이 강해도 **선과 채색 방식은 00 그대로**. 스타일 문단은 그대로 두고, 그 아래 한 줄에만 카드 색을 적었어요.
- 카드 원화는 이펙트를 그려도 돼요 (게임 이펙트가 카드 위에는 안 올라가요).
- 게임 파일 이름: `card_m_aid` · `card_m_curtain` · `card_m_guard` · `card_m_kit` · `card_d_capsule`.

## 11 card_m_aid — 응급 준비 (초록 · 기본 카드) ✅

- [x] 고른 날: 2026-12-01 · 17차 프롬프트 결과 1장 → 게임 `card_m_aid.png`

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **2:3 (또는 3:4)** / XL |
| Smart Reference | 없음 |
| 팔레트 | Background E 초록 (쓰는 경우) |
| 저장 | `Art/Characters/Marien/pixai/11_card_m_aid/1~4` |

**16차 (12-01): 구도를 다시 짰어요 (사용자 요청).** 15차의 "천막 안 상자에 앉아 무릎 위 가방을 엶"은 탈락이에요. 가방을 여는 연출을 빼고 가방은 왼쪽 허리에 그대로 둬요.

- **방향:** 14와 반대로 **왼쪽**을 봐요. 전투에서 아군은 왼쪽에 있어서, 뒤에 있는 동료를 돌아보며 "준비됐어요" 하고 안심시키는 얼굴이에요.
- **자세:** 허리 위 · 3/4 왼쪽. 왼손을 얼굴 옆으로 들어 캡슐 두 개를 손가락 사이에 세워 쥐어요 (응급 준비 = 캡슐 2장). 오른손은 가슴 앞 끈.
- 왼쪽을 보면 완장 찬 왼팔과 왼쪽 허리의 가방(십자)이 보는 사람 쪽에 와요. 포니테일은 오른쪽 가슴이라 먼 쪽이 돼요.
- 정면에 가까운 단순한 자세라, 12 커튼처럼 한 번에 나올 가능성이 커요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Card color scheme: soft mint-green light with a gentle bloom, a dominant mint and cream palette kept soft and pastel. Vertical composition.

[Camera and pose]
From the waist up, seen from eye level, in a 3/4 view facing left: her head, shoulders and chest turn left, her left shoulder closer to the viewer. She raises her gloved left hand beside her face, holding two capsules upright between her fingers. Her right hand rests on the bag strap at her chest. She looks toward the left with a soft, reassuring smile, as if telling someone behind her it is ready. Her face and the two capsules are in the upper half of the image.

[Character]
Marien, a field medic girl of about fifteen with a soft, youthful face.
Hair: white hair with a faint mint tint that turns mint green toward the tips. Layered bangs with one lock falling between her eyes and a few loose strands on top of her head. Her long back hair is gathered into one loose low side ponytail, tied with a big mint-green ribbon bow at the right side of her neck and draped forward over her right shoulder, so it rests on the right side of her chest and hangs down to her waist.
Face: large mint-green eyes with white highlights and a light blush on her cheeks.
Jacket: a fitted pale mint-white uniform jacket with a stand collar, small shoulder tabs, two rows of small brass buttons, and thin mint-green trim lines running down the front and along the hem. Plain sleeves with three tiny brass buttons at each wrist. A brown leather belt with a square brass buckle around the waist.
Arms: a mint-green armband with a white cross on her left upper arm, and white gloves on both hands.
Legs: slim pale mint-white trousers under the jacket.
Bag: a compact brown leather doctor's bag with a top carry handle, a little wider than it is tall, hangs at her left hip on a leather strap with brass buckles that crosses her chest from her right shoulder. On its front, two glass test tubes of mint-green liquid stand upright in leather loops at the left end, and a large cream cross emblem sits on the flap beside them, above two buckled straps.
Capsule: a palm-sized medicine capsule with riveted brass caps on both ends and a glass middle full of glowing mint-green liquid, marked with a small white cross.

[Scene]
Behind her is a softly blurred field tent in warm morning light, with shelves of glass bottles. The lower half of the image is her jacket, her belt and her bag.
```
네거티브
```
face in the lower half, facing right, open bag, bag flap open, holding the bag, sitting, full body, flying capsules, numbers, purple eyes, blue eyes, ponytail behind her back, short hair, twin tails, hair bun, hat, nurse cap, goggles, skirt, bare legs, dress, long coat, cape, backpack, wide cuffs, bare hands, gears, weapon, gun, syringe, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 12 card_m_curtain — 방열 커튼 (파랑) ✅

- [x] 고른 날: 2026-11-30 · 11차 시험 1장 · 눈과 가방을 편집으로 고침 → 게임 `card_m_curtain.png`

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **2:3 (또는 3:4)** / XL |
| Smart Reference | 없음 |
| 팔레트 | Background F 파랑 (쓰는 경우) |
| 저장 | `Art/Characters/Marien/pixai/12_card_m_curtain/1~4` |

**정면 대칭 구도**예요. 두 팔을 좌우로 활짝 벌려 뒤(아군)를 막아서고, 그 앞으로 얇은 하늘색 증기 커튼이 위에서 아래로 내려와요. 마리엔은 커튼 너머로 비쳐 보여요. 다섯 장 가운데 이 그림만 정면을 봐요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Card color scheme: cool pale sky-blue light, a dominant sky-blue and white palette kept soft and pastel. Vertical composition.

[Camera and pose]
From the knees up, seen from eye level, facing the viewer in a symmetrical pose. She spreads both arms wide to her sides with open hands, standing guard in front of the people behind her. In front of her, a thin, translucent curtain of pale sky-blue steam falls from the top of the image to the bottom, with faint glowing hexagons shimmering inside it, and she is seen through it. Her ponytail and ribbon drift in the warm air. She looks straight ahead with a calm, steady face. Her face is in the upper half of the image.

[Character]
Marien, a field medic girl of about fifteen with a soft, youthful face.
Hair: white hair with a faint mint tint that turns mint green toward the tips. Layered bangs with one lock falling between her eyes and a few loose strands on top of her head. Her long back hair is gathered into one loose low side ponytail, tied with a big mint-green ribbon bow at the right side of her neck and draped forward over her right shoulder, so it rests on the right side of her chest and hangs down to her waist.
Face: large mint-green eyes with white highlights and a light blush on her cheeks.
Jacket: a fitted pale mint-white uniform jacket with a stand collar, small shoulder tabs, two rows of small brass buttons, and thin mint-green trim lines running down the front and along the hem. Plain sleeves with three tiny brass buttons at each wrist. A brown leather belt with a square brass buckle around the waist.
Arms: a mint-green armband with a white cross on her left upper arm, and white gloves on both hands.
Bag: a brown leather medical satchel hangs at her left hip, on a leather strap with a brass buckle that crosses her chest from her right shoulder.

[Scene]
The lower half of the image is the misty base of the steam curtain rolling over a softly blurred stone floor.
```
네거티브
```
face in the lower half, full body, water, waterfall, ice, fire, numbers, purple eyes, blue eyes, ponytail behind her back, short hair, twin tails, hair bun, hat, nurse cap, goggles, skirt, dress, long coat, cape, backpack, wide cuffs, bare hands, gears, weapon, gun, syringe, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 13 card_m_guard — 방호 강화 (보라 · 0코스트) ✅

- [x] 고른 날: 2026-12-01 · 15차 프롬프트 결과 1장 → 게임 `card_m_guard.png`

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **2:3 (또는 3:4)** / XL |
| Smart Reference | 없음 |
| 팔레트 | 쓰지 않음 (보라는 증기와 육각판에만 들어가야 해서 Background 팔레트를 끔) |
| 저장 | `Art/Characters/Marien/pixai/13_card_m_guard/1~4` |

**15차: 사용자가 준 안 (11-30).** 효과는 "파생 카드가 소멸할 때마다 모든 아군 보호막"이에요.

- **자세:** 똑바로 서서 오른손을 앞으로 뻗어 손바닥을 펴요 ("멈춰"). 왼손은 가방 끈을 꽉 쥐어요.
- **효과:** 다 쓴 캡슐의 놋쇠 껍데기 **다섯 개**가 주위를 돌고, 껍데기마다 새어 나온 연보라 증기가 육각형 방호판이 돼요. 판도 딱 다섯 개예요 (강화 전 횟수 5).
- **육각형:** 12 방열 커튼의 육각 빛무늬와 같은 모양으로 적어서 두 카드가 같은 보호 계열로 읽혀요.
- **표정:** 마리엔 카드 가운데 이 그림만 눈매가 날카로워요.
- **색:** 옷은 민트 그대로, 보라는 증기와 육각판에만. 그래서 이 그림은 Background 팔레트를 쓰지 않아요.
- **검수:** 껍데기와 판이 다섯 개인지 세어 보세요. 개수는 틀리기 쉬워서, 네 개나 여섯 개면 편집기로 하나를 지우거나 복사하는 게 빨라요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Card color scheme: her uniform keeps its pale mint-white and mint-green colors, and violet appears only in the steam and the hexagonal plates, which cast a soft violet glow. Vertical composition.

[Camera and pose]
From the knees up, seen from eye level. She stands upright, almost facing the viewer, and stretches her right arm straight forward with her palm open in a firm "stop" gesture. Her left hand grips the bag strap tightly at her chest. Five empty brass capsule shells float in a ring around her, and a thin wisp of pale violet steam leaks from each shell and spreads into one flat, translucent violet hexagonal plate with softly glowing edges, five plates in all, like the faint glowing hexagons of a steam barrier. Her eyes are sharp and clear under lowered brows, and her mouth is firmly closed. Her face and her open palm are in the upper half of the image.

[Character]
Marien, a field medic girl of about fifteen with a soft, youthful face.
Hair: white hair with a faint mint tint that turns mint green toward the tips. Layered bangs with one lock falling between her eyes and a few loose strands on top of her head. Her long back hair is gathered into one loose low side ponytail, tied with a big mint-green ribbon bow at the right side of her neck and draped forward over her right shoulder, so it rests on the right side of her chest and hangs down to her waist.
Face: large mint-green eyes with white highlights and a light blush on her cheeks.
Jacket: a fitted pale mint-white uniform jacket with a stand collar, small shoulder tabs, two rows of small brass buttons, and thin mint-green trim lines running down the front and along the hem. Plain sleeves with three tiny brass buttons at each wrist. A brown leather belt with a square brass buckle around the waist.
Arms: a mint-green armband with a white cross on her left upper arm, and white gloves on both hands.
Bag: a brown leather medical satchel hangs at her left hip, on a leather strap with a brass buckle that crosses her chest from her right shoulder.
Shells: empty medicine capsule shells of riveted brass, each one split open and hollow.

[Scene]
Behind her is a dim, softly blurred street at dusk in muted gray-blue, lit by the faint violet glow of the plates. The lower half of the image is her jacket, her satchel and drifting pale violet steam.
```
네거티브
```
face in the lower half, close-up, kneeling, purple clothes, violet uniform, purple hair, dome, wall of hexagons, bullets, armor, numbers, purple eyes, blue eyes, ponytail behind her back, short hair, twin tails, hair bun, hat, nurse cap, goggles, skirt, dress, long coat, cape, backpack, wide cuffs, bare hands, gears, weapon, gun, syringe, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 14 card_m_kit — 긴급 의료보급 (초록 · 필살기 · 리더 스킬) ✅

- [x] 고른 날: 2026-12-01 · 17차 프롬프트 결과 1장 → 게임 `card_m_kit.png`

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **2:3 (또는 3:4)** / XL |
| Smart Reference | 없음 |
| 팔레트 | Background E 초록 (쓰는 경우) |
| 저장 | `Art/Characters/Marien/pixai/14_card_m_kit/1~4` |

**16차 (12-01): 구도를 다시 짰어요 (사용자 요청).** 15차의 "가방 덮개를 젖히고 휘둘러 캡슐을 쏟음"은 탈락이에요. 가방을 여는 연출을 빼고 가방은 허리에 그대로 둬요.

- **방향:** 11과 반대로 **오른쪽**(적 쪽)을 봐요. 쓰러진 동료에게 달려가는 순간이에요.
- **자세:** 무릎 위 · 3/4 오른쪽. 오른쪽으로 몸을 숙이며 달리고, 완장 찬 왼팔을 앞으로 곧게 뻗어 손바닥을 펴요 (09 컷인의 내민 손을 더 크게).
- **효과:** 덱에서 끌어온 캡슐 수십 개가 뒤에서 마리엔을 지나 오른쪽으로 물결처럼 흘러가며 차례로 터져요 (초록 증기 + 하얀 십자 빛). 가방에서 나오는 게 아니라 뒤에서 날아와요.
- **표정:** 입을 벌려 부름 · 곧은 눈썹. 차분히 준비하는 11과 대비돼요.
- 포니테일이 등 뒤로 넘어가지 않게, 바람에 날리는 건 리본과 머리끝만 적었어요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Ultimate card colors: bright mint-green and warm white light with drifting glowing motes. Vertical composition.

[Camera and pose]
From the knees up, seen from eye level, in a 3/4 view facing right: her head, chest and hips turn right as one piece. She runs forward toward the right, leaning in, her gloved left arm thrust straight ahead with the palm open. Dozens of capsules stream past her from behind toward the right, bursting one after another into puffs of mint-green steam and white cross-shaped flashes of light. Her ribbon and the end of her ponytail flutter in the wind. She calls out with her mouth open and firm brows. Her face and her outstretched hand are in the upper half of the image.

[Character]
Marien, a field medic girl of about fifteen with a soft, youthful face.
Hair: white hair with a faint mint tint that turns mint green toward the tips. Layered bangs with one lock falling between her eyes and a few loose strands on top of her head. Her long back hair is gathered into one loose low side ponytail, tied with a big mint-green ribbon bow at the right side of her neck and draped forward over her right shoulder, so it rests on the right side of her chest and hangs down to her waist.
Face: large mint-green eyes with white highlights and a light blush on her cheeks.
Jacket: a fitted pale mint-white uniform jacket with a stand collar, small shoulder tabs, two rows of small brass buttons, and thin mint-green trim lines running down the front and along the hem. Plain sleeves with three tiny brass buttons at each wrist. A brown leather belt with a square brass buckle around the waist.
Arms: a mint-green armband with a white cross on her left upper arm, and white gloves on both hands.
Legs: slim pale mint-white trousers under the jacket.
Bag: a compact brown leather doctor's bag with a top carry handle, a little wider than it is tall, hangs at her left hip on a leather strap with brass buckles that crosses her chest from her right shoulder. On its front, two glass test tubes of mint-green liquid stand upright in leather loops at the left end, and a large cream cross emblem sits on the flap beside them, above two buckled straps.
Capsule: a palm-sized medicine capsule with riveted brass caps on both ends and a glass middle full of glowing mint-green liquid, marked with a small white cross.

[Scene]
Behind her is an evening sky filled with bright mint-green light. The lower half is her running legs, her bag and drifting steam.
```
네거티브
```
face in the lower half, facing left, open bag, bag flap open, holding the bag, ring of capsules, halo, red cross, fire, explosion, from above, close-up, numbers, purple eyes, blue eyes, ponytail behind her back, short hair, twin tails, hair bun, hat, nurse cap, goggles, skirt, bare legs, dress, long coat, cape, backpack, wide cuffs, bare hands, gears, weapon, gun, syringe, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, blurry, low quality, 3d, realistic
```

## 15 card_d_capsule — 구급 캡슐 (초록 · 파생 카드)

- [ ] 진행 · 고른 날: — · 고른 번호: —

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **2:3 (또는 3:4)** / XL |
| Smart Reference | 없음 |
| 팔레트 | Background E 초록 (쓰는 경우) |
| 저장 | `Art/Characters/Marien/pixai/15_card_d_capsule/1~4` |

뽑히면 바로 터지는 카드라 **공중을 나는 캡슐 한 개**가 주인공이에요. 손 없이 날아가다가 게임 이펙트처럼 가운데 이음매에서 위아래로 갈라져요. 방금 던진 마리엔은 뒤에 작고 흐리게 보여서 `[Character]`도 짧은 판이에요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Card color scheme: soft mint-green light with a gentle bloom, a dominant mint and cream palette kept soft and pastel. Strong depth of field. Vertical composition.

[Camera and pose]
A close-up of one medicine capsule flying freely through the air in the upper middle of the image, in sharp focus. The capsule is splitting open at its middle seam into a top half and a bottom half, releasing a puff of mint-green steam, small sparkles and a small floating white cross. Far behind it, at the left side of the image, she is small and softly out of focus, smiling, her left arm still stretched out after throwing it. The capsule is in the upper half of the image.

[Character]
Marien, a field medic girl of about fifteen with a soft, youthful face.
Hair: white hair with a faint mint tint, layered bangs with one lock falling between her eyes, and a loose low side ponytail tied with a big mint-green ribbon bow at the right side of her neck, draped over her right shoulder onto her chest.
Face: large mint-green eyes with white highlights and a light blush on her cheeks.
Outfit: a pale mint-white uniform jacket with a stand collar and thin mint-green trim, a mint-green armband on her left upper arm, and white gloves.
Capsule: a palm-sized medicine capsule with riveted brass caps on both ends and a glass middle full of glowing mint-green liquid, marked with a small white cross.

[Scene]
The lower half of the image is a soft mint-green blur of steam and light.
```
네거티브
```
hand holding the capsule, many capsules, pill bottle, syringe, red cross, purple eyes, numbers, extra fingers, deformed hands, text, watermark, signature, logo, low quality, 3d, realistic
```

---

## 03 profile_bg — 소개 원화 (배경 있음, 스팀펑크 도시)

- [ ] 진행 · 고른 날: — · 고른 번호: —

| 설정 | 값 |
|---|---|
| 비율 / 해상도 | **3:5** / XL |
| Smart Reference | 없음 |
| 팔레트 | Background B 도시 (쓰는 경우) |
| 저장 | `Art/Characters/Marien/pixai/03_profile_bg/1~4` |

00과 같은 자세에 배경만 도시로 바꾼 그림이에요.

```
[Style]
Detailed digital anime illustration with a light sketch feel. Clean outlines and clean lineart, with a few loose, sketchy fine strands in the hair. Flat color with cel shading, soft gradients and subtle color shifts. Pastel aesthetic with an iridescent pastel palette: the brown leather is painted in soft cocoa and milk-tea tones, and the brass parts in pale champagne gold with a faint iridescent sheen. Very pale skin with a gentle pink blush on the cheeks, marked with a few fine diagonal hatch lines.
Warm golden-hour light from the upper right, kept soft and pastel. Shallow depth of field.

[Camera and pose]
A single full-body figure seen from eye level, standing almost facing the viewer with a slight turn toward the right. She stands upright in a calm, composed stance with both feet on the ground. Her left hand rests on the strap of her satchel at her chest, and her right arm hangs relaxed at her side. She looks slightly toward the right with a small, gentle smile.

[Character]
Marien, a slender field medic girl of about fifteen, around six and a half heads tall, with a soft, youthful face.
Hair: white hair with a faint mint tint that turns mint green toward the tips. Layered bangs with one lock falling between her eyes and a few loose strands on top of her head. Her long back hair is gathered into one loose low side ponytail, tied with a big mint-green ribbon bow at the right side of her neck and draped forward over her right shoulder, so it rests on the right side of her chest and hangs down to her waist.
Face: large mint-green eyes with white highlights and a light blush on her cheeks.
Jacket: a fitted pale mint-white uniform jacket with a stand collar, small shoulder tabs, two rows of small brass buttons, and thin mint-green trim lines running down the front and along the hem. Plain sleeves with three tiny brass buttons at each wrist. A brown leather belt with a square brass buckle around the waist.
Arms: a mint-green armband with a white cross on her left upper arm, and white gloves on both hands.
Legs: slim pale mint-white trousers and knee-high brown leather lace-up boots with a buckled strap at the top and low heels.
Bag: a compact brown leather doctor's bag with a top carry handle, a little wider than it is tall, hangs at her left hip on a leather strap with brass buckles that crosses her chest from her right shoulder. On its front, two glass test tubes of mint-green liquid stand upright in leather loops at the left end, and a large cream cross emblem sits on the flap beside them, above two buckled straps.

[Scene]
Behind her is a softly blurred steampunk city street at golden hour: brass pipes, copper rooftops, airships and a clock tower under a peach sunset sky.

[Layout]
Her whole body fits inside the frame, from the top of her hair down to the soles of her boots, standing on the street. She fills about 85 percent of the image height, centered.
```
네거티브
```
other people, crowd, signs with letters, modern buildings, cars, cropped feet, purple eyes, blue eyes, ponytail behind her back, short hair, twin tails, hair bun, hat, nurse cap, goggles, skirt, bare legs, dress, long coat, cape, backpack, wide cuffs, bare hands, gears, weapon, gun, syringe, mature woman, chibi, extra fingers, deformed hands, extra arms, text, watermark, signature, logo, low quality, 3d, realistic
```

---

## 막혔을 때

원칙: **문장을 덧붙이지 말고, 틀린 부분의 문장을 바꿔요.** 네거티브는 한두 단어만 더해요.

| 증상 | 먼저 해 볼 것 |
|---|---|
| 위에서 내려다본 구도 | `[Camera and pose]` 첫 문장이 ⑥과 글자 하나까지 같은지 확인. 같으면 다시 뽑기 (Flash) |
| 좌우가 뒤집힘 (포니테일이 화면 오른쪽) | 탈락. 좌우반전으로 고치지 않고 다시 뽑기 |
| 가방이 상자처럼 커짐 | 가방 줄의 `medical satchel`을 `slim medical satchel`로 바꾸기 |
| 가방의 십자 · 시험관이 빠짐 | 나머지가 좋으면 편집기로 그려 넣기 |
| 소매에 넓은 커프스 | 재킷 줄의 `Plain sleeves with three tiny brass buttons at each wrist.`를 `Plain sleeves.`로 바꾸기 |
| 눈이 보라 · 하늘색 | 네거티브 맨 앞으로 `purple eyes, blue eyes` |
| 포니테일이 등 뒤 · 옆으로 감 | 탈락. 머리 줄을 고치지 말고 다시 뽑기. 계속 나오면 `[Camera and pose]` 끝에 `Her ponytail rests on her chest.` 한 문장만 넣기 |
| 눈에 흰 안광이 생김 · 눈이 진한 연두 | 그림을 보내 주면 `Art/_tools/fix_marien_eyes.py`로 눈만 고침 (04 · 07이 이렇게 고친 그림). **눈 · 눈썹은 프롬프트로 고치지 않아요 (13차 롤백).** 네거티브에 `eye highlights`를 넣거나 얼굴 줄을 바꾸면 눈이 생기 없는 회색이 됨 (11 · 12차) |
| 눈이 생기 없는 회색 | 그림을 보내 주기: `Art/_tools/revive_marien_eyes.py`로 눈에 색을 입힘 (12 커튼이 이렇게 고친 그림). 얼굴 줄이 13차(= 9차) 문장 `large mint-green eyes with white highlights`인지 확인 |
| 눈썹이 검게 나옴 | 프롬프트로 고치지 않고 (13차 롤백) 편집기로 색만 바꾸기 |
| 머리가 순백 · 은발 | 머리 줄의 `a faint mint tint`를 `a clear pale mint tint`로 바꾸기 |
| 어른처럼 나옴 · 다리가 길어짐 | 첫 줄의 `around six and a half heads tall`을 `around six heads tall`로 바꾸기 |
| 그림체가 평범해짐 | LoRA 3개가 켜져 있고 비중이 0.7 · 0.4 · 0.5인지, Smart Reference가 비었는지, 스타일 문단을 바꾸지 않았는지 확인 |
| 예전과 같은 결과가 나옴 | 프롬프트 · 네거티브 칸에 7차까지의 문장이 남았는지 확인 |
| 디자인이 계속 틀림 (3회 이상) | 그때만 Smart Reference에 `selected/00_master.webp`를 넣고 `[Camera and pose]` 앞에 `Draw the character from @image1 with the same design.`을 붙여 Flash로 1번 |
| 손이 어색함 | 편집기로 수정 |

---

## 고르기 기록

| 번호 | 고른 날 | 고른 후보 | selected 파일 | 메모 |
|---|---|---|---|---|
| 00 | 2026-11-29 | — | `selected/00_master.webp` (1104×1824, 배경 지움) | 거의 정면 전신 · 왼손으로 끈 · 약 6.8등신. 옷이 민트빛으로 나왔지만 사용자가 그대로 확정. 11-30 게임 `profile.png` · `icon_round` · `icon_square` |
| 04 | 2026-11-30 | 1장 | `selected/04_sd_idle.png` (673×1595, 배경 지움 · 눈 고침). 원본 `04_sd_idle/idle_original.webp` | 오른손은 끈 · 왼손은 가방 위 · 포니테일은 오른쪽 어깨 앞. 눈이 진한 연두 + 흰 안광으로 나와서 `Art/_tools/fix_marien_eyes.py`로 눈동자만 옅은 민트 + 회녹색 동공으로 바꿈 (눈 둘레 1,647픽셀만 바뀜). 게임 `sd_idle.png`: 키 520px (머리끝 ~ 부츠 밑창), 발 아래 끝 y=961, 벨트 버클 x=512 (원본 버클 x 345 · 머리 폭 288). 그전에 넣어 둔 00 대기를 바꿈 |
| 05 | 2026-11-30 | 1장 | `selected/05_sd_cast_skill.webp` (852×1584, 배경 지움). 원본 사본 `05_sd_cast_skill/cast_original.webp` | 완장 찬 왼팔을 오른쪽 위로 뻗고 손을 폄(손은 비어 있음) · 오른손은 어깨 근처 가방 끈 · 고개는 오른쪽 · 입을 살짝 벌림 · 포니테일이 왼쪽으로 날림. 눈은 편집 없이 그대로 (진한 연두 + 안광: 눈을 고친 대기 · 피격과 색이 다름). 게임 `sd_cast_skill.png`: 머리 크기를 대기와 맞춤 (버클 x 370 · 머리 폭 275), 발 아래 끝 y=961 |
| 07 | 2026-11-30 | 1장 | `selected/07_sd_hit.png` (797×1567, 배경 지움 · 눈 고침). 원본 `07_sd_hit/hit_original.webp` | 두 손으로 가방 끈을 가슴에 쥠 · 왼쪽으로 기울어 한 발이 뜸 · 왼쪽 눈을 질끈 감고 이를 악묾 · 포니테일과 리본이 왼쪽으로 날림. 뜬 눈이 진한 연두 + 안광으로 나와서 `Art/_tools/fix_marien_eyes.py`로 눈동자만 옅은 민트 + 회녹색 동공으로 바꾸고 안광 두 점을 지움 (눈 둘레 716픽셀만 바뀜, 11-30 사용자 요청). 게임 `sd_hit.png`: 머리 크기를 대기와 맞춤 (허리 가운데 x 470 · 머리 폭 290), 발 아래 끝 y=961 |
| 09 | 2026-11-30 | 4차 프롬프트 | `selected/09_cutin_cast.webp` (718×655, 12-01 누끼 다시 딴 판. 예전 판은 `09_cutin_cast_old_2026-11-30.png`) | 허리 위 3/4 오른쪽 · **왼손**(완장 팔)을 뻗어 캡슐을 듦 · 입을 벌려 외침. 11-30 게임 `cutin_cast.png`로 넣음: 1.45배로 키워 아래 끝을 화면 아래에, 왼쪽 여백은 화면 밖으로 (-117). 눈은 위에서 약 32% · 손과 캡슐은 가로 약 53%까지. 원본이 작아서(그림 715×655) 살짝 흐림 · 12-01 사용자가 누끼를 다시 딴 판으로 교체, 화면 위치는 그대로 |
| 10 | 2026-11-30 | — | `selected/10_cutin_idle.webp` (896×1200, 12-01 누끼 다시 딴 판. 예전 판은 `10_cutin_idle_old_2026-11-30.webp`) | 허벅지 위 3/4 오른쪽 · 오른손으로 가방 끈 · 미소. 소매 끝에 단추가 있음. 게임 `cutin_idle.png`: 0.855배, 왼쪽 -100 · 위 100 → 머리 크기와 눈 높이(y≈370)가 09와 같아 대기 → 시전으로 바뀔 때 얼굴이 튀지 않음 · 12-01 누끼 교체, 크기 · 위치 그대로 |
| 11 | 2026-12-01 | 17차 프롬프트 1장 | `selected/11_card_m_aid.png` (1152×1744) → 게임 `card_m_aid.png` (1400×2000) | 허리 위 · 캡슐 두 개를 얼굴 옆에 들고 미소 · 따뜻한 천막과 약병 선반 · 오른쪽 아래에 십자 가방. 왼쪽을 보라고 했지만 거의 정면이고, 가방 앞면 시험관은 안 보임 (사용자가 그대로 확정). 98px을 위 15% · 아래 85%로 나눠 자름 |
| 12 | 2026-11-30 | 1장 (11-30, 11차 프롬프트) | `12_card_m_curtain/1_11차.webp` (1232×1632) | 정면 대칭으로 두 팔을 벌림 · 뒤로 하늘색 커튼. 사용자: 네 장 가운데 이것만 쓸 만함. 눈이 생기 없는 회색으로 나와서 (11차 눈 문장 탓) `Art/_tools/revive_marien_eyes.py`로 눈동자에 민트색 · 동공에 짙은 회녹색을 입힘 → `12_card_m_curtain/curtain_eyes_fixed.png` (11-30 사용자 요청, 눈동자 안쪽만 바뀜). 그 뒤 Photoshop 스크립트 `Art/_tools/make_marien_curtain_bag.jsx`로 **가방에 기울인 십자와 약병 2개(대기 그림에서 오려 냄) · 약병 띠**를 넣음 → `curtain_bag_v2.png`. 이어서 덮개의 분홍 얼룩을 내용 인식 채우기로 지우고 십자 · 띠에 음영과 황동 리벳을 넣음 → **`curtain_bag_v3.png`** · 레이어가 있는 `curtain_bag_v3.psd` (11-30 사용자 요청). **최종: 사용자가 보낸 판 `selected/12_card_m_curtain.webp`** (1232×1632. v2 계열에서 십자를 작게 고친 판으로 보이며, 덮개의 분홍 얼룩은 남아 있음). 게임 `card_m_curtain.png` (1400×2000): 3:4 그림이라 좌우를 45px씩 잘라 0.7로 맞춤 (`make_marien_art.py`의 `CARDS`) |
| 13 | 2026-12-01 | 15차 프롬프트 1장 | `selected/13_card_m_guard.png` (1152×1744) → 게임 `card_m_guard.png` (1400×2000) | 정면 허리 위 · 오른손 손바닥을 얼굴 앞으로 "멈춰" · 왼손은 끈 · 날카로운 눈매 · 주위에 놋쇠 껍데기 6개와 연보라 육각판 · 흐린 회청색 거리. 2:3이라 아래(치마 밑단)만 98px 잘라 0.7로 맞춤 (사용자 요청, `make_marien_art.py`의 `CARDS`). 껍데기가 6개이고 재킷 밑단이 치마처럼 보이지만 (12-01, ③에 바지 줄이 없던 때) 사용자가 그대로 확정 |
| 14 | 2026-12-01 | 17차 프롬프트 1장 | `selected/14_card_m_kit.png` (1152×1744) → 게임 `card_m_kit.png` (1400×2000) | 무릎 위 · 달려가며 입을 벌려 부름 · 완장 팔을 뻗고 주위로 캡슐이 흩날림 · 민트 하늘과 들판 · 가방 앞면 왼쪽에 시험관 2개 + 십자 · 바지. 98px을 위 15% · 아래 85%로 나눠 자름 |
| 15 | 2026-11-30 | Photoshop 조립 | `card/marien_card_d_capsule.psd` → 게임 `card_d_capsule.png` (1400×2000) | 짙은 민트 배경 · 왼쪽에 흐린 마리엔(10 컷인 대기를 2배, 흐림 7) · 오른쪽 위에 크게 다시 그린 캡슐(fx_capsule 모양, 24° 기울임)이 위아래로 갈라지며 증기 · 약 방울 · 반짝이 · 흰 십자. 캡슐은 도형 그림이라 다른 카드(PixAI 그림)보다 평평한 그림체 |
| 03 | | | | |

**검수 기준** (00과 나란히 놓고 비교)
- **외형:** 끝이 민트로 물드는 흰 머리 · 화면 왼쪽의 큰 민트 리본과 어깨 앞으로 내려 가슴에 얹힌 포니테일(등 뒤로 넘어가면 탈락) · 안광 없는 옅은 파스텔 민트 눈(회녹색 동공) · 은회색 눈썹과 속눈썹 · 옅은 민트빛 흰 재킷(차이나 깃 · 황동 단추 두 줄 · 민트 선) · 갈색 벨트 · 화면 오른쪽 팔의 민트 완장(흰 십자) · 흰 장갑 양손 · 화면 오른쪽 허리의 갈색 가방(십자 · 시험관) · 무릎 끈 부츠 · 모자 · 고글 · 주사기 · 무기 없음 · 십대 중반 얼굴과 약 6.5~7등신
- **그림체:** 00 · 카스틸 00 · 로제타 00과 나란히 놓고 비교. 얇은 선 · 평평한 셀 채색 · 파스텔
- **각도:** 전신은 00과 같은 눈높이 · 거의 정면
- 손 모양 (편집으로 고칠 수 있으면 통과) · 잘림 · 실루엣 · 규격 구도

웹 결과 상세에 시드가 보이면 메모 칸에 같이 적어 두세요 (상업 이용 기록용).
