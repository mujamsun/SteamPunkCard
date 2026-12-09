# 벨에포크 스팀펑크 UI 양식 (2026-12-08)

게임 UI를 "황동 계기판"에서 한 단계 더 나아가, 1890~1914년 파리 벨에포크(아르누보) 장식으로 덮는다.
과해도 된다는 것이 사용자 지시. 그리고 **같은 장식은 하나도 없어야 한다** — 모든 프레임 · 버튼 · 패널은 서로 다른 모티프를 가진다.

## 참고한 것

| 출처 | 뽑아낸 것 |
|---|---|
| [헥토르 기마르의 파리 지하철 입구 (Wikipedia)](https://en.wikipedia.org/wiki/Paris_Metro_entrances_by_Hector_Guimard), [MoMA 소장 입구 문](https://www.moma.org/collection/works/2393), [ArchDaily AD Classics](https://www.archdaily.com/870687/ad-classics-paris-metro-entrance-hector-guimard) | 주철을 **녹청(낡은 황동 흉내) 초록**으로 칠함. 줄기처럼 휘어 올라가는 기둥, 꽃봉오리 모양 유리 등, 부채꼴 유리 차양. 대량 생산된 주철 부품 |
| [Whiplash 곡선 (Wikipedia)](https://en.wikipedia.org/wiki/Whiplash_(decorative_art)), [V&A: The whiplash](https://www.vam.ac.uk/articles/the-whiplash) | 비대칭 S자 "채찍" 곡선. 식물 줄기에서 옴. 오르타 · 기마르가 노출 철골로 옮김. 너무 흔해서 "국수 양식"이라 조롱받음 → 이 게임은 오히려 그걸 끝까지 씀 |
| [무하 포스터 양식 해설](https://madegooddesigns.com/alphonse-mucha/), [무하 재단 소장품](https://www.muchafoundation.org/gallery/browse-works/object/563), [My Modern Met: 무하의 6가지 주제](https://mymodernmet.com/alphonse-mucha-themes) | **후광 원반**(인물 뒤 원, 안에 무늬 · 별자리를 담음), 글자는 프레임에 붙은 띠 · 명판 · 아치 안에, 비잔틴 모자이크 **지그재그 금 테두리**, 고딕 창 같은 틀, 양귀비를 반복 무늬로 |
| [그랑 팔레 (Britannica)](https://www.britannica.com/topic/Grand-Palais), [그랑 팔레 계단 (Google Arts & Culture)](https://artsandculture.google.com/asset/stairway-of-honour-grand-palais-1900-%C2%A9-agence-architecture-du-grand-palais-emoc/KQHZnYyUV5s9HQ) | 철과 유리 궁륭, 꽃무늬 주철 난간, 모자이크 바닥. 철 장식 상당수가 구조가 아니라 순수 장식 |
| [랄리크 보석 (The Met)](https://www.metmuseum.org/art/collection/search/207992), [굴벤키안 공작 가슴장식](https://gulbenkian.pt/museu/en/works_museu/peacock-pectoral), [Invaluable: 아르누보 보석 모티프](https://www.invaluable.com/blog/art-nouveau-jewelry/) | **공작 깃 눈**, **잠자리 날개**, 빛이 비치는 플리크아주르 에나멜(스테인드글라스 같은 반투명 색), 오팔 |
| [Cooper Hewitt: 기계가 보석에 준 영향](https://www.cooperhewitt.org/2018/07/12/industrialization-and-jewelry-influences-of-the-machine), [1stdibs 황동 압력계](https://www.1stdibs.com/buy/antique-brass-pressure-gauges) | 스팀펑크 쪽: 황동 베젤 압력계, 톱니, 리벳, 투각 · 에칭 황동판, 거친 것과 광택 나는 것의 대비 |

## 디자인 규칙

1. **재질 다섯 가지**: 광택 황동 · 붉은 구리 · 녹청 주철(기마르 초록) · 니켈 은 · 흑철. 판 안쪽은 에나멜(공작 청록 · 자주 · 와인 · 호박)
2. **모서리가 주인공**. 9-slice 구조상 변은 늘어나므로 변에는 끊기지 않는 선(겹줄 · 에나멜 띠 · 베벨 띠)만, 장식은 네 모서리와 위쪽 문장(crest)에 몰아 줌
3. **모티프 목록** (모서리 · 문장에 씀): 채찍 곡선 덩굴, 꽃봉오리 등(기마르), 부채꼴 유리 차양, 공작 깃 눈, 잠자리 날개, 무하 후광 원반, 비잔틴 지그재그, 은행잎, 백합, 양귀비, 톱니, 압력계 다이얼, 리벳 무리, 소용돌이 볼류트, 별자리 원반, 열쇠 구멍
4. **같은 것 금지**: 프레임마다 (모서리 모티프 · 변 모양 · 재질) 조합이 전부 다르고, 같은 모티프라도 감김 수 · 크기 · 방향 같은 형태 값을 다르게 줌. 색만 바꾼 복제는 만들지 않음
5. **바탕판**은 회색조 무늬(다마스크 · 기요셰 · 격자 · 비늘 · 방사 등)로 그려서 기존 색(Surface · 강조색 · 캐릭터 색)이 그대로 입혀지게 함 → 버튼의 의미 색(초록 = 사용, 빨강 = 삭제)은 유지
6. 글자 대비 4.5:1, 버튼 높이 56 이상 같은 기존 MenuKit 규칙은 그대로. 장식은 글자 영역을 침범하지 않게 바깥쪽으로 조금 튀어나오게 둠
7. 모바일: 장식은 요소 크기에 맞춰 비율로 줄어듦 (작은 칩 · 게이지에는 붙이지 않음)

## 만든 것

- **배정표** (어떤 버튼 · 판을 어떤 장식으로): [벨에포크_UI_배정표.md](벨에포크_UI_배정표.md). 요소마다 뜻에 맞춰 모티프를 골랐음
  - 예: 여정 시작 = 메트로폴리탱 간판 아치 + 가스등 기둥, 전투 진입 = 기마르 봉오리 등 기둥, 메인 큰 칸 = 그랑 팔레 철골 유리 궁륭,
    오토 = 압력계 · 톱니 · 나침반, 기여도 = 저울, 해금 = 열쇠구멍, 포기 = 거미줄 + 부엉이, 스토리 = 무하의 백합 · 붓꽃, 최종 보스 = 엉겅퀴 첨탑
  - 같은 기능(뒤로 · 닫기 · 취소 · 메인 화면으로 · 포기)은 어느 화면에서나 같은 모양 — 찾기 쉬워야 하므로. 그 밖에는 전부 다름 (스크립트가 검사)
- 포토샵 스크립트: `Art/_tools/make_belle_epoque_ui.jsx` (PS 2027, COM으로 실행). 배정표 · 그리기 · 게임용 JSON · 배정표 문서가 한 파일에서 나옴
  - 모티프 28종 x 형태 4가지, 모서리 받침판 5가지, 버튼 끝마개 5가지, 가운데 보석 12가지, 변 7가지, 재질 7가지, 에나멜 11색, 문장 22종, 기둥 3종, 바탕 무늬 14종
- 원본: `Art/UI/BelleEpoque/psd/*.psd` (레이어 · 효과 살아 있음), 게임용 PNG + 배정 JSON: `MakeADeakGame/Assets/Resources/UI/Ornate/`
- 게임 쪽: `Scripts/Battle/View/Ornate.cs` — UIKit.Img가 명판 스프라이트를 쓰는 곳마다 붙어서, 이름표(`Ornate.Tag`) · 창 제목 · 버튼 글자로 배정표를 찾음. 못 찾으면 범주(창 · 판 · 칸 · 버튼 종류)의 예비 장식을 그 화면에서 안 겹치게 돌려 씀
