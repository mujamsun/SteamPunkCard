using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TS = SteamPunkCard.Battle.View.UIKit.TypeStyle;

namespace SteamPunkCard.Battle.View
{
    /// <summary>튜토리얼 한 단계. 할 일(Task)이 없으면 설명만 하고 [다음]으로 넘어감</summary>
    public sealed class GuideStep
    {
        public string Title;
        public Func<string> Body;
        public Func<string> Task;               // 할 일 (null = 설명 단계)
        public Func<Rect?> Target;              // 강조할 곳 (stage 좌표, 좌하단 원점)
        public Func<Rect?> Avoid;               // 터치: 말풍선이 가리면 안 되는 곳 (null = Target과 같음)
        public bool Dim;                        // 강조한 곳 밖을 어둡게
        public string Who;                      // 말풍선에 얼굴을 띄울 전투원
        public Action Enter;
        public Func<bool> Skip;                 // true면 이 단계를 건너뜀
        public Func<bool> Done;                 // 할 일을 마쳤음
        public float After = 1f;                // 할 일을 마친 뒤 다음 단계까지 (결과를 보여 줄 시간, 실제 시간)
        public string NextLabel = "다음";
        public string ActionLabel;              // 말풍선 안의 보조 버튼 (할 일을 바로 할 수 있게, 예: 오토 설정 열기)
        public Action Action;
        public bool Compact;                    // 작은 말풍선 (실전처럼 화면을 가리지 않아야 할 때)

        // ───── 전투 화면 전용 ─────
        public Func<bool> RunTime;              // 시간이 흐름 (null = 멈춤)
        public bool Enemies;                    // 적의 행동 게이지가 참
        public Func<CardInstance, bool> Card;   // 이 단계에서 낼 수 있는 카드
        public bool Leader, Discard;            // 이 단계에서 누를 수 있는 버튼
        public bool Auto, AutoEdit;             // AUTO 켜고 끄기 · 오토 설정 열기
        public bool Free;                       // 실전: 모든 조작 · 시간 · 적 · 오토

        // ───── 여정 지도 전용 ─────
        public Func<MapNode, bool> Depart;      // 이 단계에서 출발할 수 있는 칸
    }

    /// <summary>
    /// 튜토리얼 말풍선 · 강조 테두리 · 화살표 · 바깥 어둡게 (2026-11-29). 전투 화면(BattleView)과 여정 지도(JourneyMapView)가 같이 씀.
    /// 화면은 1920x1080 stage(좌하단 원점) 위의 맨 위 층. 말풍선은 강조할 곳을 가리지 않는 자리(위 → 아래, 가운데 → 오른쪽 → 왼쪽)로 감.
    /// 단계 진행: Done이 참이 되면 After초 뒤 다음 단계, 설명 단계는 [다음]. 마지막 단계를 넘기면 onFinished
    /// </summary>
    public sealed class TutorialGuide
    {
        public readonly string Name;
        readonly MonoBehaviour host;
        readonly RectTransform stage, layer;
        readonly List<GuideStep> steps;
        readonly Action onQuit, onFinished;
        readonly Action<string, Color> toast;

        public int Index { get; private set; }
        public float DoneAt { get; private set; } = -1f;
        public GuideStep Current => Index < steps.Count ? steps[Index] : null;
        /// <summary>할 일을 마치고 다음 단계로 넘어가기를 기다리는 중 (이때는 다른 조작을 막음)</summary>
        public bool Busy => DoneAt >= 0f;
        public bool Finished => Index >= steps.Count;

        RectTransform bubble;
        Image[] dim, frame;
        Text arrow, task;
        float bubbleH, nudgeAt = -10f;
        readonly Vector3[] corners = new Vector3[4];

        public TutorialGuide(MonoBehaviour host, RectTransform stage, string name, List<GuideStep> steps, Action onQuit, Action onFinished, Action<string, Color> toast)
        {
            this.host = host;
            this.stage = stage;
            Name = name;
            this.steps = steps;
            this.onQuit = onQuit;
            this.onFinished = onFinished;
            this.toast = toast;

            layer = UIKit.Rect("Tutorial", stage); // 맨 위 층 (모달 위)
            UIKit.Stretch(layer);
            dim = new Image[4];
            for (int i = 0; i < 4; i++)
                dim[i] = UIKit.Img("TutDim" + i, layer, null, new Color(0, 0, 0, 0.68f)); // raycastTarget 없음: 눌러야 할 곳을 막지 않음
            frame = new Image[4];
            for (int i = 0; i < 4; i++)
                frame[i] = UIKit.Img("TutFrame" + i, layer, null, MenuKit.Accent);
            arrow = UIKit.Label("TutArrow", layer, "▼", 46, MenuKit.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.AddOutline(arrow, new Color(0, 0, 0, 0.9f), 2f);
            arrow.raycastTarget = false;
        }

        public void Begin() => Enter(0);

        public void Next() { if (!Finished) Enter(Index + 1); }

        void Enter(int index)
        {
            while (index < steps.Count && steps[index].Skip != null && steps[index].Skip()) index++;
            Index = index;
            DoneAt = -1f;
            if (Finished)
            {
                if (bubble != null) UnityEngine.Object.Destroy(bubble.gameObject);
                bubble = null;
                SetHighlight(false, false);
                onFinished?.Invoke();
                return;
            }
            var s = Current;
            s.Enter?.Invoke();
            BuildBubble(s);
        }

        /// <summary>매 프레임. hide면 말풍선 · 강조를 숨김 (일시정지 화면처럼 다른 창이 위에 열렸을 때)</summary>
        public void Update(bool hide)
        {
            if (layer == null) return;
            if (layer.gameObject.activeSelf == hide) layer.gameObject.SetActive(!hide);
            layer.SetAsLastSibling();
            var s = Current;
            if (s == null) return;
            if (DoneAt < 0f && s.Done != null && s.Done()) DoneAt = Time.unscaledTime;
            if (DoneAt >= 0f && Time.unscaledTime - DoneAt >= s.After) { Enter(Index + 1); return; }
            if (task != null && s.Task != null) task.text = DoneAt >= 0f ? "✔ 잘했어요!" : "▶ " + s.Task();
            Place(s);
        }

        /// <summary>시키지 않은 조작을 했을 때: 할 일을 다시 알려 주고 말풍선을 흔듦</summary>
        public void Nudge()
        {
            if (Time.unscaledTime - nudgeAt < 0.6f) return;
            nudgeAt = Time.unscaledTime;
            var s = Current;
            if (s == null) return;
            toast?.Invoke(s.Task != null ? $"지금은 이것부터: {s.Task()}" : "설명을 읽고 [다음]을 눌러 주세요", MenuKit.Accent);
            if (bubble != null && host != null) host.StartCoroutine(Shake(bubble));
        }

        static IEnumerator Shake(RectTransform rt)
        {
            for (float t = 0f; t < 0.3f && rt != null; t += Time.unscaledDeltaTime)
            {
                rt.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(t * 40f) * (1f - t / 0.3f));
                yield return null;
            }
            if (rt != null) rt.localScale = Vector3.one;
        }

        // ───────────────────────────── 말풍선 ─────────────────────────────
        int GuidedCount => steps.Count(t => !t.Compact);

        /// <summary>
        /// 터치 말풍선의 폭 (2026-12-13): 보통 1360. 가리키는 것이 화면 높이를 거의 다 쓰면 (이벤트 · 상점의 선택지 열, 장비 장착 칸) 위아래로 피할 곳이 없으므로
        /// 그 옆의 남는 폭에 맞춰 좁힘 → 눌러야 할 선택지를 덮지 않음
        /// </summary>
        float BubbleW(GuideStep s)
        {
            const float full = 1360f;
            var r = AvoidRect(s);
            if (!r.HasValue || r.Value.height < 620f) return full;
            float free = Mathf.Max(r.Value.xMin - MobileUI.EdgeL, MobileUI.EdgeR - r.Value.xMax) - 16f;
            return free >= 620f ? Mathf.Min(full, free) : full;
        }

        static Rect? AvoidRect(GuideStep s) => s.Avoid != null && MobileUI.Active ? s.Avoid() : s.Target?.Invoke();

        void BuildBubble(GuideStep s)
        {
            if (bubble != null) UnityEngine.Object.Destroy(bubble.gameObject);
            task = null;
            bool compact = s.Compact;
            // 2026-12-13 HIG 글자 크기: 터치는 제목 42 · 본문 36 (작은 말풍선 33) · 할 일 36 (컴퓨터 24 · 21 · 22), [다음]은 높이 104.
            // 글자가 커진 만큼 말풍선을 넓혀서 줄 수가 늘지 않게 함 (높이는 글에 맞춰 정해짐)
            bool touch = MobileUI.Active;
            float W = touch ? (compact ? 980f : BubbleW(s)) : compact ? 760f : 1020f;
            var bg = SteamKit.Frame("TutBubble", layer, MenuKit.PanelLook("말풍선"), new Color(0.11f, 0.092f, 0.072f, 0.97f), SteamKit.Brass);
            bg.raycastTarget = true; // 말풍선 아래는 누르지 않게
            bubble = bg.rectTransform;
            UIKit.Place(bubble, new Vector2(960, 984), new Vector2(W, 100), new Vector2(0.5f, 1f));
            var bar = UIKit.Img("Accent", bubble, null, MenuKit.Accent);
            bar.rectTransform.anchorMin = new Vector2(0, 0);
            bar.rectTransform.anchorMax = new Vector2(0, 1);
            bar.rectTransform.pivot = new Vector2(0, 0.5f);
            bar.rectTransform.offsetMin = new Vector2(0, 14);
            bar.rectTransform.offsetMax = new Vector2(6, -14);

            float x = 30f, y = 18f;
            bool face = s.Who != null && !compact;
            float faceD = touch ? 104f : 84f;
            if (face)
            {
                var ch = CardLibrary.Character(s.Who);
                if (ch != null)
                {
                    var who = MenuKit.Top(CharacterArt.Portrait(bubble, ch, faceD), 34, 28, new Vector2(faceD, faceD));
                    SteamKit.PortraitRing(who, ch.Id); // 그 캐릭터의 고리
                    x = 62f + faceD;
                }
            }
            float tw = W - x - 30f;
            // [튜토리얼 나가기]: 제목 줄의 오른쪽 끝. 터치는 글자 30이 들어가게 넓히고, 제목 줄 높이(60)를 넘지 않게 TouchGrow 대신 누르는 범위만 위아래로 넓힘
            float quitW = touch ? 250f : 180f, quitH = touch ? 60f : 40f;
            int guided = steps.Take(Index + 1).Count(t => !t.Compact);
            string counter = compact ? Name : $"{Name} {guided}/{GuidedCount}";
            y += MenuKit.Block(bubble, $"<color={MenuKit.Text3Hex}>{counter}</color>   <color={MenuKit.AccentHex}><b>{s.Title}</b></color>", UIKit.FontSize(MenuKit.Headline, TS.Subhead), MenuKit.Text, x, y, tw - quitW - 10f) + 8f;
            if (touch) y = Mathf.Max(y, 18f + quitH + 6f);
            y += MenuKit.Block(bubble, s.Body(), UIKit.FontSize(compact ? MenuKit.Body : 21, compact ? TS.Caption1 : TS.Footnote), MenuKit.Text, x, y, tw) + 10f;
            if (s.Task != null)
            {
                int taskF = UIKit.FontSize(22, TS.Footnote);
                var t = UIKit.Label("Task", bubble, "▶ " + s.Task(), taskF, MenuKit.Accent, TextAnchor.UpperLeft, FontStyle.Bold);
                float taskH = touch ? 46f : 30f;
                MenuKit.Top(t.rectTransform, x, y, new Vector2(tw, taskH));
                if (touch) { taskH = Mathf.Max(taskH, t.preferredHeight); t.rectTransform.sizeDelta = new Vector2(tw, taskH); } // 좁은 말풍선: 할 일이 두 줄이 될 수 있음
                UIKit.AddOutline(t, new Color(0, 0, 0, 0.6f), 1f);
                task = t;
                y += taskH + 4f;
            }
            float btnH = touch ? 104f : 52f;
            bool next = s.Task == null && !compact;
            bool action = s.ActionLabel != null && s.Action != null;
            float h = Mathf.Max(y + (next || action ? btnH + 18f : 8f) + 12f, face ? faceD + 58f : 0f);
            bubble.sizeDelta = new Vector2(W, h);
            bubbleH = h;

            var quit = MenuKit.Button(bubble, "튜토리얼 나가기", MenuKit.Kind.Plain, new Vector2(W - 20f, touch ? h - 18f - quitH / 2f : h - 34f), new Vector2(quitW, quitH), () => onQuit?.Invoke(), new Vector2(1, 0.5f), UIKit.FontSize(MenuKit.Caption, TS.Caption2));
            if (touch)
            {
                TouchGrow.Skip(quit);
                float pad = (UIKit.MinTouch - quitH) * 0.5f;
                quit.GetComponent<Image>().raycastPadding = new Vector4(0f, -pad, 0f, -pad);
            }
            if (next)
                MenuKit.IconButton(bubble, Glyph.Play, s.NextLabel, MenuKit.Kind.Primary, new Vector2(W - 24f, 16f + btnH / 2f), new Vector2(touch ? 380 : 240, btnH), Next, new Vector2(1, 0.5f), UIKit.FontSize(22, TS.Footnote));
            else if (action)
                MenuKit.Button(bubble, s.ActionLabel, MenuKit.Kind.Primary, new Vector2(W - 24f, 16f + btnH / 2f), new Vector2(touch ? 440 : 260, btnH), () => { if (!Busy) s.Action(); }, new Vector2(1, 0.5f), UIKit.FontSize(20, TS.Footnote));
        }

        /// <summary>강조할 곳 둘레에 테두리 · 화살표, 설명 단계면 바깥을 어둡게. 말풍선은 강조할 곳을 가리지 않는 자리로</summary>
        void Place(GuideStep s)
        {
            Rect? target = DoneAt < 0f ? s.Target?.Invoke() : null;
            bool show = target.HasValue;
            SetHighlight(show, show && s.Dim);
            if (show && bubble != null && MobileUI.Active && !s.Compact && Mathf.Abs(BubbleW(s) - bubble.sizeDelta.x) > 24f) BuildBubble(s); // 열린 창이 바뀌어 남는 폭이 달라짐

            if (bubble != null)
            {
                float W = bubble.sizeDelta.x;
                float leftX = MobileUI.Active ? MobileUI.EdgeL : 20f, rightX = MobileUI.Active ? MobileUI.EdgeR : 1900f; // 터치: 화면 양 끝까지 (2026-12-13)
                Vector2 pos = new Vector2(960f, 984f);
                if (show)
                {
                    float top = 984f, bottom = 20f + bubbleH;
                    var spots = new[]
                    {
                        new Vector2(960f, top), new Vector2(rightX - W / 2f, top), new Vector2(leftX + W / 2f, top),
                        new Vector2(960f, bottom), new Vector2(rightX - W / 2f, bottom), new Vector2(leftX + W / 2f, bottom),
                    };
                    // 겹치지 않는 첫 자리. 큰 창처럼 어디에 둬도 겹치면 가장 적게 가리는 자리
                    var keep = AvoidRect(s) ?? target.Value;
                    float least = float.MaxValue;
                    foreach (var p in spots)
                    {
                        float area = OverlapArea(Rect.MinMaxRect(p.x - W / 2f, p.y - bubbleH, p.x + W / 2f, p.y), keep);
                        if (area < least - 1f) { least = area; pos = p; }
                        if (area <= 0f) break;
                    }
                }
                float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f);
                var cur = bubble.anchoredPosition;
                bubble.anchoredPosition = Mathf.Abs(cur.y - pos.y) > 300f ? pos : Vector2.Lerp(cur, pos, k); // 위 ↔ 아래는 바로 옮김
            }
            if (!show) return;

            var r = target.Value;
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);
            const float th = 4f;
            var col = new Color(MenuKit.Accent.r, MenuKit.Accent.g, MenuKit.Accent.b, pulse);
            foreach (var f in frame) f.color = col;
            PlaceRect(frame[0], r.xMin - th, r.yMax, r.xMax + th, r.yMax + th);
            PlaceRect(frame[1], r.xMin - th, r.yMin - th, r.xMax + th, r.yMin);
            PlaceRect(frame[2], r.xMin - th, r.yMin, r.xMin, r.yMax);
            PlaceRect(frame[3], r.xMax, r.yMin, r.xMax + th, r.yMax);
            if (s.Dim)
            {
                float x0 = 960f - MobileUI.CanvasHalfW, x1 = 960f + MobileUI.CanvasHalfW; // 넓은 화면: 무대 밖 좌우까지
                PlaceRect(dim[0], x0, r.yMax + th, x1, 1080);
                PlaceRect(dim[1], x0, 0, x1, r.yMin - th);
                PlaceRect(dim[2], x0, r.yMin - th, r.xMin - th, r.yMax + th);
                PlaceRect(dim[3], r.xMax + th, r.yMin - th, x1, r.yMax + th);
            }
            bool above = r.yMax < 880f; // 위쪽에 자리가 있으면 위에서 아래로, 없으면 아래에서 위로 가리킴
            float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 12f;
            if (!above && r.yMin < 70f) arrow.enabled = false; // 위아래 어디에도 화살표 자리가 없으면 테두리만
            arrow.text = above ? "▼" : "▲";
            UIKit.Place(arrow.rectTransform, new Vector2(r.center.x, above ? r.yMax + 34f + bob : r.yMin - 34f - bob), new Vector2(80, 60));
        }

        static float OverlapArea(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0f && h > 0f ? w * h : 0f;
        }

        void SetHighlight(bool show, bool dimOn)
        {
            foreach (var f in frame) f.enabled = show;
            arrow.enabled = show;
            foreach (var d in dim) d.enabled = dimOn;
        }

        static void PlaceRect(Image img, float x0, float y0, float x1, float y1) =>
            UIKit.Place(img.rectTransform, new Vector2(x0, y0), new Vector2(Mathf.Max(0f, x1 - x0), Mathf.Max(0f, y1 - y0)), Vector2.zero);

        // ───────────────────────────── 강조할 곳 찾기 ─────────────────────────────
        /// <summary>RectTransform이 화면(stage)에서 차지하는 사각형</summary>
        public Rect StageRect(RectTransform rt, float pad = 8f)
        {
            rt.GetWorldCorners(corners);
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var w in corners)
            {
                Vector2 p = stage.InverseTransformPoint(w); // stage는 pivot이 좌하단이라 그대로 화면 배치 좌표
                x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y);
            }
            return Rect.MinMaxRect(x0 - pad, y0 - pad, x1 + pad, y1 + pad);
        }

        /// <summary>root 아래에서 이름이 name인 n번째 물체 (contains를 주면 그 글자가 든 것만). 없으면 null</summary>
        public Rect? Find(Transform root, string name, string contains = null, int nth = 0, float pad = 6f)
        {
            if (root == null) return null;
            int i = 0;
            foreach (var t in root.GetComponentsInChildren<RectTransform>())
            {
                if (t.name != name || !t.gameObject.activeInHierarchy) continue;
                if (contains != null && !t.GetComponentsInChildren<Text>().Any(x => x.text.Contains(contains))) continue;
                if (i++ == nth) return StageRect(t, pad);
            }
            return null;
        }

        /// <summary>root 아래에서 이름이 name인 것 전부를 둘러싼 사각형</summary>
        public Rect? FindAll(Transform root, string name, float pad = 6f)
        {
            if (root == null) return null;
            Rect? r = null;
            foreach (var t in root.GetComponentsInChildren<RectTransform>())
                if (t.name == name && t.gameObject.activeInHierarchy) r = Union(r, StageRect(t, pad));
            return r;
        }

        public static Rect Union(Rect? a, Rect b) => a.HasValue
            ? Rect.MinMaxRect(Mathf.Min(a.Value.xMin, b.xMin), Mathf.Min(a.Value.yMin, b.yMin), Mathf.Max(a.Value.xMax, b.xMax), Mathf.Max(a.Value.yMax, b.yMax))
            : b;

        // ───────────────────────────── 글자 꾸미기 ─────────────────────────────
        public static string Hex(CardColor c) => "#" + ColorUtility.ToHtmlStringRGB(UIKit.CardColorOf(c));
        public static string Col(CardColor c, string text) => $"<color={Hex(c)}><b>{text}</b></color>";
        public static string Key(string text) => $"<color={MenuKit.AccentHex}><b>{text}</b></color>";
        public static string Small(string text) => $"<size={UIKit.FontSize(17, TS.Caption2)}><color={MenuKit.Text3Hex}>{text}</color></size>"; // 터치 30 (2026-12-13 HIG)
    }
}
