# pixai.art 웹 전용 심층 기능 (API로는 안 되는 것)

사용자에게 단계 그대로 안내할 때 씁니다. 메뉴 이름은 PixAI 업데이트로 바뀔 수 있으니 "비슷한 이름의 메뉴"라고 덧붙입니다.
출처: 사용자가 준 `PixAI 완전 가이드` (2026-11) + platform.pixai.art 문서.

## Enhance (생성 결과 상세 화면 또는 이미지 향상 탭)

| 기능 | 쓰는 곳 | 방법 · 팁 |
|---|---|---|
| **Change Emotion** | 표정 차분 (컷인 대기, 소개 원화) | 결과 이미지 → Enhance → Change Emotion → 표정 선택(웃음·놀람·부끄러움·분노 등). 정체성 유지가 강점. 4~6종 만들어 같은 폴더에 `_emo_<표정>` 이름으로 |
| **Handfix** | 손가락 개수·관절 오류 | 손 영역 자동 감지 후 국소 재생성. 그래도 남으면 Edit 탭 Mask로 손만 칠하고 다시 그림 |
| **Face Fix** | 원거리·측면·다인원 얼굴 | SD(작은 얼굴)에서 특히 유용 |
| Background Remover | 투명 PNG | ⚠ 이 프로젝트는 사용자가 직접 배경을 지움 → 기본 권장 아님 |
| Convert to Line Art | 원화 → 선화 | ControlNet 포즈/윤곽 참고, 사용자 리터치 밑그림 |
| Sketch Coloring | 사용자 러프 → 채색 | 사용자가 직접 그린 포즈 러프가 있을 때 |
| Image Upscale | 최종 해상도 | 카드 원화·소개 원화 최종본에 |
| 필터 M1~M7 | 톤 통일 | 여러 캐릭터 소개 원화 색감 맞추기 |

## 생성 패널

- **Smart Reference (Tsubaki.3)**: 레퍼런스 최대 3장, 프롬프트에서 `@image1`. API의 contextImages와 같음.
- **Color Palette (Tsubaki.3)**: 팔레트 프리셋 또는 직접 hex 입력. 주문서의 hex를 그대로 입력.
- **Style 프리셋**: SD는 `chibi`, 설정 시트는 `clean-flat-illustration`. 주문서에 적힌 이름과 같은 프리셋 선택.
- **Variation**: 마음에 드는 구도는 유지하고 세부만 바꾼 변형 (SDXL·Tsubaki.1 지원, Tsubaki.3 미지원일 수 있음).
- **Image to Prompt**: 사용자 레퍼런스 그림에서 프롬프트 추출 → 외형 블록 다듬는 데 참고.
- **HiRes**: 저해상도 생성 후 디테일 추가 확대 (켜면 1장씩). Tsubaki.2는 미지원.
- **ControlNet (SDXL 전용: Haruka v2 / Hoshino v2)**: OpenPose(포즈) · Canny(윤곽) · Depth. **정확한 포즈 고정**이 꼭 필요할 때만 Haruka v2로 포즈를 잡고, 그 결과를 Tsubaki.3 레퍼런스(image2 = 포즈)로 넘겨 화풍을 통일.
- **Prompt Helper**: 영어 프롬프트를 그대로 쓰므로 끔.

## 이미지 편집 탭

- **Mask (인페인팅)**: 칠한 영역만 다시 그림. 영역을 약간 넓게, 페더링 켜기. 얼굴·손·소품 교체.
- **Paint**: 색을 직접 칠해 힌트.
- **Img2img**: Strength 0.1~0.3 미세 수정 / 0.3~0.5 부분 개선 / 0.5~0.7 스케치 → 완성.
- **Reference Pro / Edit Pro** (API 미지원): 레퍼런스 최대 10장 + 자연어 편집. "image1 캐릭터에 image2 의상" 같은 합성, 세로 → 가로 확장(아웃페인트)에서 캐릭터 보존이 가장 좋음.

## LoRA 학습 (장기 일관성)

- 진입: Models → "Train your own LoRA". 무료 계정은 크레딧으로 학습 (Tsubaki.3 가격은 학습 화면 표시 기준. 유료는 월 3/5/10회 무료).
- 데이터: 25장 이상 권장(최소 10, 최대 100), 512px 이상, **뒷모습·측면 포함**, 깨끗한 배경, 의상 일관.
- 트리거 단어는 고유하게: `spc_<영문이름>` (예: `spc_rosetta`).
- 데이터 모으는 법: 마스터 시트 + 소개 원화 레퍼런스로 다양한 각도 20장 → 가장 닮은 15장 이상 선별.
- 학습 LoRA는 **비공개 유지** (미공개 게임 캐릭터).
- Tsubaki.2 LoRA와 Tsubaki.3 LoRA는 호환 안 됨. 학습한 LoRA를 API에서 쓰려면 `pixai_search_models`(authorId)나 모델 페이지 URL의 마지막 숫자(버전 ID).

## PixAI Studio (노드 캔버스)

여러 캐릭터를 노드로 두고 장면만 바꿔 생성할 때 편함. 노드별 수동 실행, 일부 기능 멤버 전용.

## 영상 (멤버 전용)

이미지 → 영상: 컷인 대기 그림으로 머리카락·옷자락 흔들림 참고 영상을 만들어 Spine/2D Animation 작업 참고로. 첫 프레임 = 마지막 프레임이면 반복 루프.
