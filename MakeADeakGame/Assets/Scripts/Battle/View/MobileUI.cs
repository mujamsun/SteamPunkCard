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

        // ───────── 화면 폭 (2026-12-13 반응형: 요소를 밀어내지 않고 처음부터 실제 폭으로 배치) ─────────
        /// <summary>화면 점검용: 왼쪽에 카메라 구멍이 있는 휴대폰 흉내 (화면 픽셀). 에디터에서만 씀</summary>
        public static int EditorInset;

        /// <summary>노치 · 카메라 구멍 · 둥근 모서리를 뺀 영역 (화면 픽셀)</summary>
        public static Rect SafeArea
        {
            get
            {
                var sa = Screen.safeArea;
                if (Application.isEditor && EditorInset > 0) sa.xMin = Mathf.Max(sa.xMin, EditorInset);
                return sa;
            }
        }

        /// <summary>화면 1px이 캔버스 몇 단위인지 (캔버스는 1920x1080 Expand라 화면이 1920x1080보다 작아지지 않는 쪽에 맞춤)</summary>
        public static float UnitsPerPx => Mathf.Max(1920f / Mathf.Max(1, Screen.width), 1080f / Mathf.Max(1, Screen.height));

        /// <summary>화면 가운데(무대 x 960)에서 화면 끝까지의 폭 (무대 좌표). 16:9 이하면 960</summary>
        public static float CanvasHalfW => Mathf.Max(960f, Screen.width * 0.5f * UnitsPerPx);

        /// <summary>안전 영역의 왼쪽 · 오른쪽 끝 (무대 좌표: 화면 한가운데가 960). 컴퓨터 화면은 무대 그대로 0 · 1920</summary>
        public static float SafeL => Active ? 960f - Screen.width * 0.5f * UnitsPerPx + SafeArea.xMin * UnitsPerPx : 0f;
        public static float SafeR => Active ? 960f - Screen.width * 0.5f * UnitsPerPx + SafeArea.xMax * UnitsPerPx : 1920f;

        /// <summary>
        /// 내용을 놓는 왼쪽 · 오른쪽 끝 (무대 좌표). 컴퓨터는 60 · 1860.
        /// 터치: 화면 끝에서 40 (둥근 모서리), 카메라 구멍 등으로 이미 안전 영역이 들어와 있으면 거기서 20만 더
        /// </summary>
        public static float EdgeL => Active ? SafeL + Mathf.Max(20f, 40f - SafeArea.xMin * UnitsPerPx) : 60f;
        /// <summary>쓸 수 있는 폭의 한가운데 (카메라 구멍이 한쪽에만 있으면 화면 한가운데와 조금 다름). 화면을 거의 다 쓰는 큰 창은 여기에 맞춤</summary>
        public static float CenterX => (EdgeL + EdgeR) * 0.5f;
        /// <summary>큰 창의 폭: 컴퓨터 화면은 pc 그대로, 터치는 쓸 수 있는 폭의 share배 (min ~ max)</summary>
        public static float PanelW(float pc, float share, float min, float max) => Active ? Mathf.Clamp((EdgeR - EdgeL) * share, min, max) : pc;
        public static float EdgeR => Active ? SafeR - Mathf.Max(20f, 40f - (Screen.width - SafeArea.xMax) * UnitsPerPx) : 1860f;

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
