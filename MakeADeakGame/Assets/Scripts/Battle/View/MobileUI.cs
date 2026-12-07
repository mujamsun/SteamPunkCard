using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 모바일 (터치) 조작 (2026-12-07). 화면 배치는 PC와 같은 1920x1080 무대를 쓰고, 터치일 때만 이렇게 바꿈:
    /// - 손패 카드 · 일시정지 · AUTO · 버리기 버튼을 크게 (BattleView), 모든 버튼의 누르는 범위를 둘레로 조금 넓힘 (UIKit.Btn)
    /// - 마우스 올리기 대신 "길게 누르기": 손패 카드 정보 · 리더 스킬 설명 · 장비 교체 비교는 길게 누르면 보이고, 길게 눌렀다 떼면 실행하지 않음 (PressTimer)
    /// - 우클릭 대신 길게 누르기 (오토 설정의 조건 칸: 이전 값)
    /// - 버튼의 단축키 안내 "(Space)" "(C / Esc)"를 숨김, 이름 바꾸기는 화면 키보드 (TouchTextEntry)
    /// - 안드로이드 뒤로 가기 = Esc (Input System이 Esc로 보냄), 전투 중이면 일시정지
    /// 켜는 조건은 설정 [터치 조작] (GameSettings.touchUi): 자동이면 휴대폰 · 태블릿에서만. PC에서 [켬]으로 미리 볼 수 있음
    /// </summary>
    public static class MobileUI
    {
        /// <summary>터치 조작이 켜져 있음. 화면을 새로 만들 때 읽으므로, 설정을 바꾸면 다음에 여는 화면부터 적용됨</summary>
        public static bool Active
        {
            get
            {
                var m = GameSettings.Current.touchUi;
                return m == TouchUiMode.On || (m == TouchUiMode.Auto && Application.isMobilePlatform);
            }
        }

        /// <summary>
        /// 컴퓨터 화면 ⇄ 모바일 화면 (2026-12-07 사용자 요청: 왔다 갔다 할 수 있게). 설정 [화면 모드]를 켬 / 끔으로 저장하고 끌기 거리도 다시 맞춤.
        /// 지금 화면은 부른 쪽이 다시 그려야 함 (메인 메뉴는 바로 다시 그림, 전투는 다음 전투부터)
        /// </summary>
        public static void SetActive(bool on)
        {
            GameSettings.Current.touchUi = on ? TouchUiMode.On : TouchUiMode.Off;
            GameSettings.Save();
            if (EventSystem.current != null) TuneEventSystem(EventSystem.current);
        }

        /// <summary>이만큼 누르고 있으면 "길게 누르기" (정보만 보고 실행하지 않음)</summary>
        public const float LongPress = 0.4f;

        /// <summary>손패 카드 배율 (터치일 때 1.4배: 휴대폰에서 손가락으로 집기 쉽고 카드 글자가 읽히는 크기, 2026-12-07 사용자 요청으로 1.22 → 1.4)</summary>
        public static float HandScale => Active ? 1.6f : 1f; // 2026-12-07 사용자 참고 이미지: 손패가 화면 아래 1/3쯤

        /// <summary>터치 버튼 · 일반 버튼 중 고름</summary>
        public static T Pick<T>(T desktop, T touch) => Active ? touch : desktop;

        // 끝에 붙은 단축키 안내: "(Space)" "(C / Esc)" "(Enter)" 처럼 괄호 안이 영문 키 이름뿐인 것만
        static readonly Regex KeyHint = new Regex(@"\s*\((?:[A-Za-z]+)(?:\s*/\s*[A-Za-z]+)*\)\s*$");

        /// <summary>터치일 때 버튼 글자의 단축키 안내를 뺌 ("계속 (Space)" → "계속")</summary>
        public static string StripKeys(string label) => Active && !string.IsNullOrEmpty(label) ? KeyHint.Replace(label, "") : label;

        /// <summary>터치일 때 누르는 범위를 둘레로 pad만큼 넓힘 (그림 크기는 그대로). 버튼 사이 간격이 12 이상이라 6이면 이웃과 겹치지 않음</summary>
        public static void ExpandHit(Graphic g, float pad = 6f)
        {
            if (g != null && Active) g.raycastPadding = new Vector4(-pad, -pad, -pad, -pad);
        }

        /// <summary>
        /// 가로로 긴 휴대폰에서 1920 무대 밖 좌우로 펼치는 배율 (화면 폭 ÷ 1920, 노치 등 안전 영역은 뺌). 터치가 아니거나 16:9 이하면 1
        /// </summary>
        public static float SpreadK
        {
            get
            {
                if (!Active || Screen.height <= 0) return 1f;
                float k = 1080f / Screen.height; // 화면 1px → 캔버스 단위
                var sa = Screen.safeArea;
                float usable = 1080f * Screen.width / Screen.height - (sa.xMin + (Screen.width - sa.xMax)) * k;
                return Mathf.Max(1f, usable / 1920f);
            }
        }

        /// <summary>
        /// 메뉴 화면을 화면 양 끝까지 (2026-12-07 사용자 요청). root 바로 아래 요소들의 가로 가운데를 무대 가운데에서 SpreadK배만큼 바깥으로 밀어냄.
        /// 크기는 그대로라 요소 사이 간격만 넓어지고 새로 겹치지는 않음. 부모를 꽉 채우는 칸(배경 · 막)과 패널 안의 내용은 그대로
        /// </summary>
        public static void Spread(RectTransform root)
        {
            float s = SpreadK;
            if (root == null || s <= 1.001f) return;
            foreach (RectTransform c in root)
            {
                if (c.anchorMin.x != c.anchorMax.x) continue; // 가로로 늘어나는 칸
                float w = c.sizeDelta.x;
                float center = c.anchorMin.x * 1920f + c.anchoredPosition.x + (0.5f - c.pivot.x) * w;
                float moved = 960f + (center - 960f) * s;
                // 화면 폭 대부분을 쓰는 큰 틀(여정 지도 판 등)은 폭도 같이 넓힘: 안의 칸들이 펼쳐진 만큼 틀도 따라감
                float nw = w >= 1200f ? w * s : w;
                c.sizeDelta = new Vector2(nw, c.sizeDelta.y);
                c.anchoredPosition = new Vector2(moved - c.anchorMin.x * 1920f - (0.5f - c.pivot.x) * nw, c.anchoredPosition.y);
            }
        }

        /// <summary>
        /// 화면 전체를 덮는 어두운 막을 1920 무대 밖 좌우까지 늘림. 가로로 긴 휴대폰 화면에서는 전장이 무대 밖까지 넓어져서 (BattleView.FieldW)
        /// 막이 무대 폭에서 끝나면 양옆이 밝게 남음. 막 크기를 바꾸면 막 안에 놓인 창이 밀리므로, 막의 양옆 바깥에 같은 색 띠를 붙임 (BleedSides).
        /// 화면 밖으로 넘치는 부분은 안 보이므로 PC에서도 그대로 씀
        /// </summary>
        public static void Bleed(Image dim, float margin = 800f)
        {
            if (dim == null) return;
            dim.gameObject.AddComponent<BleedSides>().Init(dim, margin);
        }

        /// <summary>
        /// 끌기로 보는 거리. 기본 10px은 고해상도 휴대폰에서 1mm도 안 돼서, 손패를 톡 누른 게 끌기로 잡혀 카드가 안 나가는 일이 생김 → 약 2mm
        /// </summary>
        public static void TuneEventSystem(EventSystem es)
        {
            if (es == null) return;
            float dpi = Screen.dpi > 0f ? Screen.dpi : 160f;
            es.pixelDragThreshold = Active ? Mathf.Max(10, Mathf.RoundToInt(dpi * 0.08f)) : 10;
        }

        /// <summary>휴대폰 · 태블릿: 가로 화면 고정 (좌우 회전만), 60fps, 플레이 중 화면 꺼짐 방지</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!Application.isMobilePlatform) return;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
    }

    /// <summary>
    /// 화면 키보드로 글자 입력 (휴대폰 · 태블릿). 이름 바꾸기 화면이 매 프레임 Poll을 부름.
    /// PC (에디터 포함)는 Supported가 false라 예전처럼 키보드 입력을 씀
    /// </summary>
    public sealed class TouchTextEntry
    {
        TouchScreenKeyboard kb;

        public static bool Supported => TouchScreenKeyboard.isSupported;

        public static TouchTextEntry Open(string text, int maxLength)
        {
            if (!Supported) return null;
            return new TouchTextEntry
            {
                kb = TouchScreenKeyboard.Open(text ?? "", TouchScreenKeyboardType.Default, false, false, false, false, "", maxLength)
            };
        }

        public string Text => kb != null ? kb.text ?? "" : "";

        /// <summary>0 = 입력 중, 1 = 확정 (완료 · 키보드 밖을 누름), -1 = 취소</summary>
        public int Poll()
        {
            if (kb == null) return -1;
            switch (kb.status)
            {
                case TouchScreenKeyboard.Status.Done:
                case TouchScreenKeyboard.Status.LostFocus: return 1;
                case TouchScreenKeyboard.Status.Canceled: return -1;
                default: return 0;
            }
        }

        public void Close()
        {
            if (kb != null && kb.active) kb.active = false;
            kb = null;
        }
    }
}
