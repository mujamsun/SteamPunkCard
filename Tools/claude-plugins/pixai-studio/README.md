# pixai-studio (Claude Code 플러그인)

SteamPunkCard 캐릭터 그림을 PixAI로 만들 때 쓰는 커넥터(MCP 서버)와 작업 지침(스킬)이에요.
Python 표준 라이브러리만 써서 따로 설치할 것이 없어요 (Python 3.10 이상).

## 설치 (한 번만)

```powershell
claude plugin marketplace add C:\unityAfterSchoolProject\SteamPunkCard\Tools\claude-plugins
```
```powershell
claude plugin install pixai-studio@steampunkcard-tools
```

그다음 Claude Code 세션을 새로 열면 `pixai` MCP 서버와 `pixai-character-art` 스킬이 켜져요.
폴더 마켓플레이스라서 이 폴더를 고치면 `/reload-plugins`만으로 반영돼요.

## 무료 계정 / 유료 계정

| | 무료 (키 없음) | 멤버십 + API 키 |
|---|---|---|
| 모델·LoRA 검색, 허용 크기, 팔레트 프리셋, 인페인트 제한 | ✅ | ✅ |
| 인페인트 마스크 · 아웃페인트 캔버스 만들기 (로컬) | ✅ | ✅ |
| 생성 요청 | dry run → 웹에 그대로 입력할 설정·프롬프트 출력 | 실제 생성 + 내려받기 + 썸네일 미리보기 + 기록 |
| 레퍼런스 업로드, 인페인트/아웃페인트/리드로우, 영상 | 웹에서 직접 | ✅ |
| Change Emotion · Handfix · LoRA 학습 · Reference Pro | 웹에서만 | 웹에서만 |

API 키는 개인이면 PixAI 멤버십(Starter 이상) 가입 후 pixai.art 프로필 > API 설정에서 바로 만들 수 있어요.
키는 둘 중 하나로 넣고 Claude Code를 다시 시작하세요 (키는 채팅에 붙여넣지 마세요):

- 사용자 환경 변수 `PIXAI_API_KEY`
- 파일 `%USERPROFILE%\.pixai\api_key` (첫 줄에 키만)

## 쓰는 법

- "콜스틴 PixAI 작업 시작하자" / `/pixai-studio:pixai-character-art 콜스틴`
- 결과는 `Art/Characters/<영문이름>/pixai/…`에 저장되고 `pixai_log.jsonl`에 모델·시드·레퍼런스가 남아요.

## 도구 목록

`pixai_status`, `pixai_search_models`, `pixai_get_model_version`, `pixai_size_config`, `pixai_color_palettes`,
`pixai_inpaint_constraints`, `pixai_make_mask`, `pixai_outpaint_canvas`, `pixai_generate_image`, `pixai_get_task`,
`pixai_upload_image`, `pixai_inpaint`, `pixai_image_to_video`, `pixai_reference_video`

API 사실 확인: https://platform.pixai.art/openapi.json (2026-11-23 기준).
