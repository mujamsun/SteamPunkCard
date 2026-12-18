using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 메뉴 화면 공통 디자인 규칙 (2026-11-27). Apple Human Interface Guidelines를 참고해서 정함:
    /// - 한 화면에 대표 기능 하나. 강조색(황동색) 버튼은 화면마다 하나만, 나머지는 회색, 지우는 동작은 빨간 글씨
    /// - 글자는 5단계 (LargeTitle · Title · Headline · Body · Caption), 가장 작은 글자 16
    /// - 누르는 곳은 높이 56 이상, 버튼 사이 12 이상
    /// - 글자색은 배경과 4.5:1 이상 (Text · Text2 · Text3 모두 Bg · Surface 위에서 통과)
    /// - 상태는 색만으로 알리지 않고 글자 · 기호(★ ✓)를 함께
    /// - 화면 왼쪽 위에는 언제나 [‹ 뒤로] (Esc), 창은 겹쳐 띄우지 않음
    /// 좌표는 UIKit과 같이 1920x1080, 좌하단 원점
    /// 2026-12-04 황동 계기판 테마: 위 규칙(배치 · 여백 · 강조색 하나 · 대비)은 그대로 두고 재질만 바꿈.
    /// - 무채색은 UIKit.Neutral을 거쳐 따뜻한 그을린 회색으로, 패널 · 버튼은 모서리를 깎은 명판(UIKit.RoundRect) + 황동 실선(UIKit.Hairline)
    /// - 큰 패널 · 창에는 리벳(UIKit.Rivets), 제목(Title 이상)은 명조(UIKit.TitleFont)
    /// - 첫 화면 바탕에는 작업실 그림(Resources/Backgrounds/screen_hub)을 어둡게 깔음. 그림이 없으면 단색
    /// 2026-12-09 증기 계기판 설계안 (SteamKit): 틀은 전부 키트 테두리 (패널 = 쓰임마다, 목록 줄 = 목록마다, 버튼 = 글자마다 다른 모양),
    /// 자주 쓰는 버튼에는 고풍 아이콘(SteamIcons), 터치면 누르는 곳 높이 98 이상 (H · BarH · SegH), 얼굴에는 캐릭터 고리 (Face)
    /// 2026-12-13 글자 크기를 Apple HIG에 맞춤 (UIKit.Pt · UIKit.FontSize): 여기 부품이 만드는 글자는 어디서 불러도 화면에 보이는 크기가
    /// 터치 30 · 컴퓨터 12보다 작아지지 않음 (Label · Fit · Block · Button · Segmented, UIKit.MinFontIn: 통째로 키운 창 안에서는 그 배율로 나눈 값).
    /// 터치에서 머리줄 제목 · 창 제목은 Title2(61), 버튼 글자는 30부터 (TouchGrow가 한 줄로 들어가는 만큼 44까지 키움), 창의 [닫기]는 190×96.
    /// 터치에서 명조(제목 글꼴)는 Title2(61) 이상부터: 본문 단계(36~47)가 컴퓨터의 제목 크기(34)보다 커져서 크기 기준을 따로 둠 (IsTitleSize)
    /// </summary>
    public static class MenuKit
    {
        // ───────── 색 ─────────
        // 2026-12-09 증기 계기판 설계안의 색으로 (SteamKit): 그을음 바탕 · 패널 · 크림색 글자 · 황동 · 신호 적색
        public static readonly Color Bg = SteamKit.Soot;
        public static readonly Color Surface = SteamKit.Panel;
        public static readonly Color Surface2 = SteamKit.Panel2;
        public static readonly Color Surface3 = UIKit.Hex(0x30281F);
        /// <summary>강조색: 화면의 대표 동작 하나와 "지금 고른 것" 표시에만</summary>
        public static readonly Color Accent = SteamKit.BrassHi;
        public static readonly Color OnAccent = SteamKit.OnBrass;
        public static readonly Color Text = SteamKit.Ink;
        public static readonly Color Text2 = SteamKit.Ink2;
        public static readonly Color Text3 = SteamKit.Ink3;
        public static readonly Color Danger = SteamKit.SignalHi;
        public static readonly Color Warn = UIKit.Hex(0xE89A4A);

        public const string AccentHex = "#E2BE78", Text2Hex = "#BFB29C", Text3Hex = "#A89A84", WarnHex = "#E89A4A";

        // ───────── 글자 크기 ─────────
        public const int LargeTitle = 48, Title = 34, Headline = 24, Body = 20, Caption = 16;

        // ───────── 간격 ─────────
        public const float Margin = 60f, Gap = 16f, ButtonH = 60f, NavY = 1010f, ContentTop = 940f;

        // ───────── 터치 크기 (2026-12-09 설계안: 터치 영역 최소 44pt ≈ 1920 기준 97px) ─────────
        public const float TouchMin = 98f;
        /// <summary>누르는 곳의 높이: 터치면 98 이상, 아니면 그대로</summary>
        public static float H(float desktop) => MobileUI.Active ? Mathf.Max(desktop, TouchMin) : desktop;
        /// <summary>화면 위 줄 버튼 높이 (뒤로 · 구석 버튼)</summary>
        public static float BarH => H(ButtonH);
        /// <summary>탭(Segmented) 한 칸의 높이. 틀은 여기에 8을 더함</summary>
        public static float SegH => MobileUI.Active ? 90f : 56f;
        /// <summary>흐린 황동 선 (고르지 않은 칸 · 조용한 틀)</summary>
        public static Color LineDim => new Color(SteamKit.Brass.r, SteamKit.Brass.g, SteamKit.Brass.b, 0.32f);
        public static Color LineSoft => new Color(SteamKit.Brass.r, SteamKit.Brass.g, SteamKit.Brass.b, 0.7f);

        public enum Kind { Primary, Secondary, Destructive, Plain }

        // ───────────────────────────── 캔버스 ─────────────────────────────
        /// <summary>화면 전체 캔버스와 1920x1080 무대를 만듦 (다른 화면들과 같은 설정)</summary>
        public static RectTransform BuildCanvas(Transform owner, string name, string backdrop = "screen_hub")
        {
            var cgo = new GameObject(name, typeof(RectTransform));
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            cgo.AddComponent<GraphicRaycaster>();
            cgo.transform.SetParent(owner, false);

            var bg = UIKit.Img("Background", cgo.transform, null, Bg);
            UIKit.Stretch(bg.rectTransform);
            Backdrop(cgo.transform, backdrop, 0.74f);

            var stage = UIKit.Rect("Stage", cgo.transform);
            stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
            stage.pivot = Vector2.zero;
            stage.sizeDelta = new Vector2(1920, 1080);
            stage.anchoredPosition = new Vector2(-960, -540);
            ScreenWipe.Play(cgo.transform); // 화면이 뜰 때 증기 전환 (2026-12-04)
            return stage;
        }

        /// <summary>
        /// 화면 바탕 그림 (2026-12-04, Resources/Backgrounds/&lt;key&gt;): 화면을 꽉 채우게 깔고 (넘치는 쪽은 잘림) 그 위를 바탕색으로 dim만큼 덮음.
        /// 패널과 글자가 주인공이라 그림은 분위기만 남김. 그림이 없으면 아무것도 하지 않음
        /// </summary>
        public static void Backdrop(Transform canvasRoot, string key, float dim)
        {
            var tex = EnemyArt.Background(key);
            if (tex == null) return;
            var go = new GameObject("Backdrop", typeof(RectTransform));
            go.transform.SetParent(canvasRoot, false);
            var raw = go.AddComponent<RawImage>();
            raw.texture = tex;
            raw.raycastTarget = false;
            UIKit.Stretch((RectTransform)go.transform);
            var fit = go.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)tex.width / tex.height;
            var veil = UIKit.Img("BackdropDim", canvasRoot, null, new Color(Bg.r, Bg.g, Bg.b, dim));
            UIKit.Stretch(veil.rectTransform);
        }

        public static RectTransform Layer(string name, RectTransform stage)
        {
            var rt = UIKit.Rect(name, stage);
            UIKit.Stretch(rt);
            return rt;
        }

        // ───────────────────────────── 글자 ─────────────────────────────
        /// <summary>좌하단 좌표에 놓는 글자. pivot 기본값은 왼쪽 가운데</summary>
        public static Text Label(Transform parent, string text, int size, Color color, Vector2 pos, Vector2 box,
            TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal, Vector2? pivot = null)
        {
            size = Mathf.Max(size, UIKit.MinFontIn(parent)); // 가장 작은 글자: 터치 30 (11pt, 키운 창 안에서는 배율로 나눈 값) · 컴퓨터 12 (2026-12-13)
            var t = UIKit.Label("Label", parent, text, size, color, anchor, style);
            if (IsTitleSize(size)) t.font = UIKit.TitleFont; // 제목은 명조 (황동 계기판 테마)
            UIKit.Place(t.rectTransform, pos, box, pivot ?? new Vector2(0, 0.5f));
            return t;
        }

        /// <summary>
        /// 명조로 쓰는 크기인지. 컴퓨터 = Title(34) 이상. 터치 = Title2(61) 이상 (본문 단계 36~47이 34보다 커서 기준을 올림),
        /// 그리고 예전 제목 크기 그대로(34 · 48) 넘어온 글자도 제목으로 봄
        /// </summary>
        public static bool IsTitleSize(int size) =>
            MobileUI.Active ? size >= UIKit.Pt(UIKit.TypeStyle.Title2) || size == Title || size == LargeTitle : size >= Title;

        /// <summary>
        /// 길이가 그때그때 다른 글(이름 · 알림)을 상자에 맞춰 줄임: 상자에 들어가면 원래 크기, 넘치면 min까지 작아짐
        /// (가장 작은 글자 아래로는 안 내려감: 컴퓨터 16 · 터치 30)
        /// </summary>
        public static Text Fit(Text t, int min = Caption)
        {
            min = Mathf.Max(min, UIKit.MinFontIn(t.transform));
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Min(min, t.fontSize);
            t.resizeTextMaxSize = t.fontSize;
            // touch: a one-line box must shrink the text, not fold it into two lines (best fit only shrinks when the text may not overflow downward)
            if (MobileUI.Active && t.rectTransform.rect.height < t.fontSize * 2.2f) t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        /// <summary>부모의 왼쪽 위에서부터 (x, y만큼 아래)에 놓음. 스크롤 내용처럼 위에서부터 쌓는 곳에 씀</summary>
        public static RectTransform Top(RectTransform rt, float x, float y, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = size;
            rt.anchoredPosition = new Vector2(x, -y);
            return rt;
        }

        /// <summary>위에서부터 쌓는 글 블록. 폭에 맞춰 줄바꿈하고 높이를 돌려줌</summary>
        public static float Block(RectTransform parent, string text, int size, Color color, float x, float y, float width, FontStyle style = FontStyle.Normal)
        {
            size = Mathf.Max(size, UIKit.MinFontIn(parent));
            var t = UIKit.Label("Block", parent, text, size, color, TextAnchor.UpperLeft, style);
            t.lineSpacing = 1.1f;
            Top(t.rectTransform, x, y, new Vector2(width, 10));
            float h = t.preferredHeight;
            t.rectTransform.sizeDelta = new Vector2(width, h);
            return h;
        }

        // ───────────────────────────── 버튼 ─────────────────────────────
        /// <param name="look">테두리 씨앗 (안 주면 글자). 글자가 같은 두 버튼이 나란히 있거나 글자 없는 아이콘 버튼일 때 다르게 주면 생김새가 달라짐</param>
        public static Button Button(Transform parent, string text, Kind kind, Vector2 pos, Vector2 size, Action onClick,
            Vector2? pivot = null, int fontSize = Body, string look = null)
        {
            Color bg, fg;
            switch (kind)
            {
                case Kind.Primary: bg = SteamKit.Brass; fg = OnAccent; break;
                case Kind.Destructive: bg = Surface2; fg = Danger; break;
                case Kind.Plain: bg = new Color(1, 1, 1, 0.04f); fg = Text; break;
                default: bg = Surface3; fg = Text; break;
            }
            fontSize = Mathf.Max(fontSize, UIKit.MinFontIn(parent)); // 터치: 글자는 30부터, TouchGrow가 한 줄로 들어가는 만큼 44(또는 1.25배)까지 키움
            var b = UIKit.Btn("Button", parent, text, bg, fg, fontSize);
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            if (look != null) SteamKit.SkinButton(b.GetComponent<Image>(), look, bg, fg);
            if (kind == Kind.Primary) b.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            else if (kind == Kind.Plain) SteamKit.LineColor(b, new Color(SteamKit.Ink3.r, SteamKit.Ink3.g, SteamKit.Ink3.b, 0.45f)); // 조용한 버튼: 흐린 선
            // 테두리는 UIKit.Btn이 글자마다 다른 생김새로 입힘 (SteamKit, 2026-12-09): 강조 = 황동판 + 어두운 선, 지우는 동작 = 적색 선, 나머지 = 황동 선
            UIKit.Place((RectTransform)b.transform, pos, size, pivot ?? new Vector2(0, 0.5f));
            if (onClick != null) b.onClick.AddListener(() => { Deselect(); onClick(); });
            return b;
        }

        /// <summary>
        /// 아이콘 + 글자 버튼 (2026-12-09). 아이콘은 왼쪽, 글자는 그 오른쪽 칸에서 가운데 (서로 겹치지 않음). 글자가 없으면 아이콘만 가운데.
        /// flip = 좌우 뒤집기 (Glyph.Back을 뒤집으면 › 모양)
        /// </summary>
        public static Button IconButton(Transform parent, Sprite icon, string text, Kind kind, Vector2 pos, Vector2 size, Action onClick,
            Vector2? pivot = null, int fontSize = Body, string look = null, bool flip = false)
        {
            bool only = string.IsNullOrEmpty(text);
            var b = Button(parent, text ?? "", kind, pos, size, onClick, pivot, fontSize, look ?? (only ? "아이콘" + (icon != null ? icon.name : "") : null));
            if (icon != null) AddIcon(b, icon, flip);
            return b;
        }

        public static Button IconButton(Transform parent, Glyph glyph, string text, Kind kind, Vector2 pos, Vector2 size, Action onClick,
            Vector2? pivot = null, int fontSize = Body, string look = null, bool flip = false) =>
            IconButton(parent, SteamIcons.Get(glyph), text, kind, pos, size, onClick, pivot, fontSize, look ?? (string.IsNullOrEmpty(text) ? "아이콘" + glyph + (flip ? "뒤집음" : "") : null), flip);

        /// <summary>
        /// 이미 만든 버튼에 아이콘을 붙임. 뾰족한 끝(꼬리표 · 육각 볼트)에서도 틀 밖으로 나가지 않게 높이의 0.36만큼 안쪽에 둠.
        /// 2026-12-18: 아이콘 + 글자를 한 덩어리로 버튼 가운데에 (IconBeside). 예전엔 아이콘은 왼쪽 끝, 글자는 남은 칸의 가운데라
        /// 넓은 버튼([계속] · [여정 시작])에서 둘이 멀리 떨어지고 글자가 버튼 가운데에서 오른쪽으로 밀렸음. 글자가 쓰는 폭은 예전과 같음
        /// </summary>
        public static Image AddIcon(Button b, Sprite sprite, bool flip = false)
        {
            var rt = (RectTransform)b.transform;
            var t = b.GetComponentInChildren<Text>();
            bool only = t == null || string.IsNullOrEmpty(t.text);
            float h = rt.sizeDelta.y, w = rt.sizeDelta.x;
            float s = Mathf.Clamp(h * 0.54f, 24f, 56f); // 2026-12-15 사용자 요청 (아이콘 크게): 높이의 0.46 · 최대 44 → 0.54 · 56
            var icon = UIKit.Img("Icon", b.transform, sprite, t != null ? t.color : Text);
            var ir = icon.rectTransform;
            ir.sizeDelta = new Vector2(s, s);
            if (only)
            {
                ir.anchorMin = ir.anchorMax = ir.pivot = new Vector2(0.5f, 0.5f);
                ir.anchoredPosition = Vector2.zero;
            }
            else
            {
                float pad = Mathf.Min(Mathf.Max(16f, h * 0.36f), w * 0.18f);
                float gap = Mathf.Clamp(s * 0.22f, 6f, 14f);
                float side = (pad + 6f + Mathf.Max(8f, pad * 0.6f) - gap) * 0.5f; // 양옆 여백: 글자 상자 폭이 예전 (w - pad - s - 6 - 오른쪽 여백)과 같게
                ir.anchorMin = ir.anchorMax = ir.pivot = new Vector2(0.5f, 0.5f);
                // 글자 상자를 (아이콘 + 간격)만큼 오른쪽으로 → 가운데 정렬된 글자의 가운데가 버튼 가운데 + (아이콘 + 간격) / 2, 아이콘은 글자 바로 왼쪽
                t.rectTransform.offsetMin = new Vector2(side + s + gap, t.rectTransform.offsetMin.y);
                t.rectTransform.offsetMax = new Vector2(-side, t.rectTransform.offsetMax.y);
                var beside = b.gameObject.AddComponent<IconBeside>();
                beside.Icon = ir; beside.Label = t; beside.Gap = gap;
                beside.Place();
            }
            if (flip) ir.localScale = new Vector3(-1f, 1f, 1f);
            return icon;
        }

        /// <summary>누를 수 없는 버튼: 흐리게 (Button 기본 비활성 색이 반투명)</summary>
        public static void SetEnabled(Button b, bool on)
        {
            b.interactable = on;
            if (on) return;
            foreach (var t in b.GetComponentsInChildren<Text>())
                t.color = new Color(t.color.r, t.color.g, t.color.b, t.color.a * 0.6f);
            foreach (var g in b.GetComponentsInChildren<Image>())
                if (g.name == "Icon") g.color = new Color(g.color.r, g.color.g, g.color.b, g.color.a * 0.6f);
        }

        /// <summary>안에 내용을 직접 채우는 큰 누름 칸. 돌려주는 RectTransform의 좌하단이 (0, 0)</summary>
        public static RectTransform Tile(Transform parent, Vector2 bottomLeft, Vector2 size, Color bg, Action onClick, bool selected = false, string look = null)
        {
            var img = UIKit.Img("Tile", parent, null, bg, true);
            UIKit.Place(img.rectTransform, bottomLeft, size, Vector2.zero);
            // 같은 크기의 칸(한 줄로 늘어선 것)은 같은 테두리, 크기가 다르면 다른 테두리 (SteamKit, 2026-12-09)
            SteamKit.Skin(img, PanelLook(look ?? $"tile{Mathf.RoundToInt(size.x / 20f)}x{Mathf.RoundToInt(size.y / 20f)}"),
                selected ? Accent : new Color(SteamKit.Brass.r, SteamKit.Brass.g, SteamKit.Brass.b, 0.7f));
            Clickable(img, onClick);
            return img.rectTransform;
        }

        /// <summary>그림을 버튼으로 (눌림 · 올림 색 변화 포함)</summary>
        public static void Clickable(Image img, Action onClick)
        {
            if (onClick == null) return;
            img.raycastTarget = true;
            MobileUI.ExpandHit(img);
            var b = img.gameObject.AddComponent<Button>();
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = b.colors;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            b.colors = colors;
            b.onClick.AddListener(() => { Deselect(); onClick(); });
        }

        /// <summary>왼쪽에 강조색 세로 막대 (목록에서 지금 고른 줄)</summary>
        public static void SelectionBar(Transform row)
        {
            var bar = UIKit.Img("Selected", row, UIKit.RoundRectSmall, Accent, true);
            bar.rectTransform.anchorMin = new Vector2(0, 0);
            bar.rectTransform.anchorMax = new Vector2(0, 1);
            bar.rectTransform.pivot = new Vector2(0, 0.5f);
            bar.rectTransform.sizeDelta = new Vector2(6, -16);
            bar.rectTransform.anchoredPosition = new Vector2(6, 0);
        }

        /// <summary>둘 이상 중 하나를 고르는 가로 칸 (탭). 고른 칸은 밝은 바탕 + 굵은 글씨</summary>
        public static void Segmented(Transform parent, Vector2 leftCenter, float segWidth, string[] labels, int selected, Action<int> onPick)
        {
            float h = SegH; // 터치: 틀까지 98 (TouchGrow는 64보다 높은 칸은 글자만 키움)
            var bg = UIKit.Img("Segmented", parent, null, Surface, true);
            SteamKit.Skin(bg, FrameLook.All(Corner.Chamfer, 7f, 1.5f), new Color(SteamKit.Brass.r, SteamKit.Brass.g, SteamKit.Brass.b, 0.7f));
            UIKit.Place(bg.rectTransform, leftCenter, new Vector2(segWidth * labels.Length + 8, h + 8), new Vector2(0, 0.5f));
            for (int i = 0; i < labels.Length; i++)
            {
                int idx = i;
                bool on = i == selected;
                int font = MobileUI.Active ? UIKit.MinFontIn(parent) : Body; // 터치: 30부터, 칸 폭에 한 줄로 들어가는 만큼 44까지 (TouchGrow)
                var b = UIKit.Btn("Seg", bg.transform, labels[i], on ? Surface3 : new Color(0, 0, 0, 0), on ? Text : Text2, font);
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                if (on) b.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
                UIKit.Place((RectTransform)b.transform, new Vector2(4 + i * segWidth, 4), new Vector2(segWidth, h), Vector2.zero);
                // 2026-12-15 사용자 요청: 고른 칸이 바뀔 때 순간적으로 작아졌다가 커짐. 고르면 보통 화면을 다시 그리므로
                // 방금 고른 탭 줄 · 칸을 기억해 두었다가 새로 그린 고른 칸에 PopIn을 붙임
                string key = string.Join("|", labels) + "#" + i;
                if (on && segPickKey == key && Time.unscaledTime - segPickTime < 0.5f) { b.gameObject.AddComponent<PopIn>(); segPickKey = null; }
                b.onClick.AddListener(() => { Deselect(); segPickKey = key; segPickTime = Time.unscaledTime; if (b != null) b.gameObject.AddComponent<PopIn>(); onPick(idx); });
            }
        }
        static string segPickKey;
        static float segPickTime;

        // ───────────────────────────── 틀 ─────────────────────────────
        /// <summary>패널. look = 쓰임 이름 (같은 이름은 같은 테두리, PanelLook). 안 주면 크기로 정함: 크기가 다른 패널은 테두리도 다름</summary>
        public static RectTransform Panel(Transform parent, Vector2 bottomLeft, Vector2 size, Color? color = null, string look = null)
        {
            var img = UIKit.Img("Panel", parent, null, color ?? Surface, true);
            UIKit.Place(img.rectTransform, bottomLeft, size, Vector2.zero);
            SteamKit.Skin(img, PanelLook(look ?? $"panel{Mathf.RoundToInt(size.x / 20f)}x{Mathf.RoundToInt(size.y / 20f)}"),
                new Color(SteamKit.Brass.r, SteamKit.Brass.g, SteamKit.Brass.b, 0.8f));
            return img.rectTransform;
        }

        /// <summary>화면 위 줄: [‹ 뒤로] + 제목. onBack이 없으면 제목만 (첫 화면)</summary>
        public static void NavBar(Transform root, string title, Action onBack, float left = Margin)
        {
            // 터치 (2026-12-13): [뒤로] 글자 36~45 · 폭 190, 제목은 Title2 (22pt = 61, 명조). 긴 제목은 상자(900)에 맞춰 44까지 줄어듦
            bool touch = MobileUI.Active;
            float x = left, bw = touch ? 190f : 170f;
            if (onBack != null)
            {
                IconButton(root, Glyph.Back, "뒤로", Kind.Secondary, new Vector2(left, NavY), new Vector2(bw, BarH), onBack, null, UIKit.FontSize(Body, UIKit.TypeStyle.Footnote));
                x += bw + 28;
            }
            var t = Label(root, title, UIKit.FontSize(Title, UIKit.TypeStyle.Title2), Text, new Vector2(x, NavY), new Vector2(900, touch ? 80 : 50), TextAnchor.MiddleLeft, FontStyle.Bold);
            if (touch) Fit(t, UIKit.Pt(UIKit.TypeStyle.Callout));
        }

        /// <summary>
        /// 세로 스크롤 영역. body는 위쪽에 붙어 있고, 내용을 Top()으로 쌓은 뒤 body.sizeDelta.y에 전체 높이를 넣으면 됨.
        /// 내용이 길면 오른쪽에 막대가 보임 (FinishScroll)
        /// </summary>
        public static ScrollRect Scroll(string name, Transform parent, Vector2 bottomLeft, Vector2 size, out RectTransform body)
        {
            var viewport = UIKit.Rect(name, parent);
            UIKit.Place(viewport, bottomLeft, size, Vector2.zero);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0); // 빈 곳에서도 휠 · 끌기를 받게
            body = UIKit.Rect("Body", viewport);
            body.anchorMin = new Vector2(0, 1);
            body.anchorMax = new Vector2(1, 1);
            body.pivot = new Vector2(0.5f, 1);
            body.anchoredPosition = Vector2.zero;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = body;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            return scroll;
        }

        /// <summary>내용 높이를 정하고, 넘치면 오른쪽 가장자리에 스크롤 막대를 붙임. startY = 처음 스크롤 위치 (위에서부터)</summary>
        public static void FinishScroll(ScrollRect scroll, float contentHeight, float startY = 0f)
        {
            var body = scroll.content;
            var viewport = scroll.viewport;
            float viewH = viewport.sizeDelta.y;
            body.sizeDelta = new Vector2(0, contentHeight);
            float max = Mathf.Max(0f, contentHeight - viewH);
            body.anchoredPosition = new Vector2(0, Mathf.Clamp(startY, 0f, max));
            if (max <= 0f) return;

            var barBg = UIKit.Img("ScrollBar", viewport, UIKit.RoundRectSmall, new Color(1, 1, 1, 0.05f), true);
            barBg.raycastTarget = true;
            barBg.rectTransform.anchorMin = new Vector2(1, 0);
            barBg.rectTransform.anchorMax = new Vector2(1, 1);
            barBg.rectTransform.pivot = new Vector2(1, 0.5f);
            barBg.rectTransform.sizeDelta = new Vector2(8, 0);
            barBg.rectTransform.anchoredPosition = Vector2.zero;
            var area = UIKit.Rect("Area", barBg.transform);
            UIKit.Stretch(area);
            var handle = UIKit.Img("Handle", area, UIKit.RoundRectSmall, new Color(1, 1, 1, 0.35f), true);
            handle.raycastTarget = true;
            UIKit.Stretch(handle.rectTransform);
            var bar = barBg.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            bar.size = viewH / contentHeight;
            bar.SetValueWithoutNotify(1f - body.anchoredPosition.y / max); // 막대 기본값 0(맨 아래)이 위치를 덮어쓰지 않게
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        }

        /// <summary>화면을 어둡게 덮고 가운데에 띄우는 창. 제목 + 오른쪽 위 [닫기]. 돌려주는 패널의 좌하단이 (0, 0)</summary>
        /// <param name="look">테두리 이름 (안 주면 제목마다 다른 테두리). 제목에 이름 · 숫자가 들어가 그때그때 바뀌는 창은 쓰임 이름을 넘김</param>
        public static RectTransform Sheet(RectTransform layer, string title, Vector2 size, Action onClose, out GameObject root, string look = null)
        {
            var holder = UIKit.Rect("Sheet", layer);
            UIKit.Stretch(holder);
            root = holder.gameObject;
            var dim = UIKit.Img("SheetDim", holder, null, new Color(0, 0, 0, 0.72f));
            UIKit.Stretch(dim.rectTransform); MobileUI.Bleed(dim); // 넓은 화면: 무대 밖 좌우까지 덮음 (창 밖을 눌러 닫기도 거기까지)
            dim.raycastTarget = true;
            if (onClose != null)
            {
                Clickable(dim, onClose); // 창 밖을 눌러도 닫힘
                dim.GetComponent<Button>().transition = Selectable.Transition.None;
            }
            // 패널은 dim의 자식이 아니라 형제: 창 안을 누른 것이 바깥(닫기)으로 올라가지 않게
            var panel = UIKit.Img("Panel", holder, null, Surface, true);
            panel.raycastTarget = true;
            UIKit.Place(panel.rectTransform, new Vector2(960, 540), size);
            SteamKit.Skin(panel, PanelLook(look ?? "sheet:" + title), SteamKit.Brass); // 창마다 (제목마다) 다른 테두리
            // 터치 (2026-12-13): 제목 Title2 (61, 긴 제목은 44까지 줄어듦), [닫기]는 190×96 (창 위 줄 104 안에 들어가는 가장 큰 높이: 위 7 · 아래 1 여백)
            bool touch = MobileUI.Active;
            float closeW = touch ? 190f : 150f, closeH = touch ? 96f : 56f;
            var t = Label(panel.transform, title, UIKit.FontSize(Title, UIKit.TypeStyle.Title2), Text, new Vector2(40, size.y - 56),
                new Vector2(size.x - 240 - (closeW - 150f), touch ? 80 : 50), TextAnchor.MiddleLeft, FontStyle.Bold);
            if (touch) Fit(t, UIKit.Pt(UIKit.TypeStyle.Callout));
            if (onClose != null)
                IconButton(panel.transform, Glyph.Close, "닫기", Kind.Secondary, new Vector2(size.x - 30, size.y - (touch ? 55 : 56)), new Vector2(closeW, closeH), onClose, new Vector2(1, 0.5f),
                    UIKit.FontSize(Body, UIKit.TypeStyle.Footnote));
            return panel.rectTransform;
        }

        // ───────────────────────────── 목록 줄 · 얼굴 · 알림 (2026-12-09 증기 계기판) ─────────────────────────────
        // 목록 줄의 테두리: 가는 한 줄 (패널 테두리는 두 줄 + 리벳이라 낮은 줄에는 무거움). 목록마다 다른 모양, 같은 목록의 줄은 같은 모양
        static readonly FrameLook[] RowShapes =
        {
            FrameLook.All(Corner.Chamfer, 8f),
            FrameLook.All(Corner.Notch, 7f),
            FrameLook.All(Corner.Step, 6f),
            FrameLook.All(Corner.Round, 9f),
            FrameLook.Mix(Corner.Chamfer, 12f, Corner.Square, 0f, Corner.Square, 0f, Corner.Chamfer, 12f),
            FrameLook.Mix(Corner.Square, 0f, Corner.Chamfer, 12f, Corner.Chamfer, 12f, Corner.Square, 0f),
            FrameLook.Mix(Corner.Round, 10f, Corner.Chamfer, 10f, Corner.Round, 10f, Corner.Chamfer, 10f),
            FrameLook.Mix(Corner.Notch, 8f, Corner.Notch, 8f, Corner.Square, 0f, Corner.Square, 0f),
            FrameLook.Mix(Corner.Step, 7f, Corner.Chamfer, 9f, Corner.Chamfer, 9f, Corner.Step, 7f),
            FrameLook.Mix(Corner.Chamfer, 10f, Corner.Round, 8f, Corner.Round, 8f, Corner.Chamfer, 10f),
            FrameLook.Mix(Corner.Square, 0f, Corner.Notch, 9f, Corner.Notch, 9f, Corner.Square, 0f),
            FrameLook.Mix(Corner.Chamfer, 6f, Corner.Chamfer, 6f, Corner.Round, 10f, Corner.Round, 10f),
        };
        static readonly System.Collections.Generic.Dictionary<string, int> rowOf = new System.Collections.Generic.Dictionary<string, int>();

        /// <summary>목록 줄 테두리 (24가지: 모양 12 × 한 줄 · 두 줄). seed(목록 이름)가 같으면 같은 모양, 새 이름은 차례로 다른 모양</summary>
        /// <summary>목록 줄 테두리: 모두 같은 가는 한 줄 (2026-12-15 사용자 요청: 용도에 맞게 테두리 통일)</summary>
        public static readonly FrameLook RowFrame = FrameLook.All(Corner.Chamfer, 8f, 1.5f, 0f, 2f);

        public static FrameLook RowLook(string seed)
        {
            if (!SteamKit.VariedLooks) return RowFrame;
            seed = seed ?? "";
            if (!rowOf.TryGetValue(seed, out int idx))
            {
                idx = rowOf.Count * 7 % (RowShapes.Length * 2); // 7은 24와 서로소: 이웃한 이름끼리 모양 · 줄 수가 모두 다름
                rowOf[seed] = idx;
            }
            var k = RowShapes[idx % RowShapes.Length];
            bool twin = idx / RowShapes.Length % 2 == 1;
            k.Line = 1.5f; k.Inner = twin ? 1f : 0f; k.Gap = 2f;
            return k;
        }

        // 패널 테두리: SteamKit.PanelLook은 12가지라 메뉴 화면의 쓰임 이름(25가지쯤)이 다 들어가지 않음 → 같은 재료(귀퉁이 · 두 줄 · 리벳)로 40가지를 만들어 씀
        static readonly FrameLook[] PanelShapes =
        {
            FrameLook.All(Corner.Chamfer, 14f),
            FrameLook.All(Corner.Notch, 14f),
            FrameLook.All(Corner.Step, 10f),
            FrameLook.All(Corner.Round, 12f),
            FrameLook.Mix(Corner.Chamfer, 22f, Corner.Square, 0f, Corner.Square, 0f, Corner.Chamfer, 22f),
            FrameLook.Mix(Corner.Square, 0f, Corner.Chamfer, 22f, Corner.Chamfer, 22f, Corner.Square, 0f),
            FrameLook.Mix(Corner.Notch, 12f, Corner.Notch, 12f, Corner.Chamfer, 12f, Corner.Chamfer, 12f),
            FrameLook.Mix(Corner.Chamfer, 16f, Corner.Chamfer, 16f, Corner.Step, 9f, Corner.Step, 9f),
            FrameLook.Mix(Corner.Step, 10f, Corner.Round, 12f, Corner.Round, 12f, Corner.Step, 10f),
            FrameLook.Mix(Corner.Round, 14f, Corner.Round, 14f, Corner.Chamfer, 10f, Corner.Chamfer, 10f),
        };
        // (바깥 선, 안쪽 선, 간격, 리벳)
        static readonly Vector4[] PanelLines = { new Vector4(2f, 1.5f, 4f, 1f), new Vector4(3f, 1f, 3f, 1f), new Vector4(2f, 1.5f, 3f, 0f), new Vector4(3f, 0f, 0f, 1f) };
        static readonly System.Collections.Generic.Dictionary<string, int> panelOf = new System.Collections.Generic.Dictionary<string, int>();

        /// <summary>패널 · 창 · 큰 칸의 테두리 (40가지). seed(쓰임 이름)가 같으면 같은 테두리, 새 이름은 차례로 다른 테두리</summary>
        public static FrameLook PanelLook(string seed)
        {
            if (!SteamKit.VariedLooks) return SteamKit.PanelFrame; // 2026-12-15 통일: 패널 · 창은 모두 같은 테두리
            seed = seed ?? "";
            if (!panelOf.TryGetValue(seed, out int idx))
            {
                idx = panelOf.Count * 7 % (PanelShapes.Length * PanelLines.Length); // 7은 40과 서로소
                panelOf[seed] = idx;
            }
            var k = PanelShapes[idx % PanelShapes.Length];
            var l = PanelLines[idx / PanelShapes.Length % PanelLines.Length];
            k.Line = l.x; k.Inner = l.y; k.Gap = l.z; k.Rivets = l.w > 0.5f;
            return k;
        }

        /// <summary>
        /// 목록의 누르는 줄 (스크롤 내용 안, 위에서부터 쌓음). 고른 줄 = 밝은 바탕 + 황동 선 + 왼쪽 막대, 나머지 = 흐린 선.
        /// look = 목록 이름 (RowLook). 돌려주는 RectTransform의 좌하단이 (0, 0)
        /// </summary>
        public static RectTransform Row(Transform body, string name, float x, float y, Vector2 size, bool selected, Action onClick, string look, Color? fill = null)
        {
            var img = UIKit.Img(name, body, null, selected ? Surface3 : fill ?? new Color(1, 1, 1, 0.03f), true);
            Top(img.rectTransform, x, y, size);
            SteamKit.Skin(img, RowLook(look), selected ? Accent : LineDim);
            Clickable(img, onClick);
            if (selected) SelectionBar(img.transform);
            return img.rectTransform;
        }

        /// <summary>글자 뒤에 까는 작은 틀 (누르지 않는 칸: 이름 칸 · 정보 띠 · 말 칸). 좌하단 좌표</summary>
        public static Image Plate(Transform parent, string name, Vector2 pos, Vector2 size, string look, Color fill, Color line, Vector2? pivot = null)
        {
            var img = UIKit.Img(name, parent, null, fill, true);
            UIKit.Place(img.rectTransform, pos, size, pivot ?? Vector2.zero);
            SteamKit.Skin(img, RowLook(look), line);
            return img;
        }

        /// <summary>
        /// 캐릭터 고리를 씌운 동그란 얼굴 (SteamKit.PortraitRing: 캐릭터마다 다른 고리). center = 부모 좌하단 기준 가운데,
        /// size = 얼굴 지름 (고리까지는 1.28배). ring = 고리 색 (안 주면 황동, 리더 · 고른 것은 밝은 황동을 넘김)
        /// </summary>
        public static RectTransform Face(Transform parent, CharacterDef ch, float size, Vector2 center, Color? ring = null)
        {
            var p = CharacterArt.Portrait(parent, ch, size);
            UIKit.Place(p, center, new Vector2(size, size));
            SteamKit.PortraitRing(p, ch.Id, ring ?? SteamKit.Brass);
            return p;
        }

        /// <summary>아이콘 그림 (틴트). center = 부모 좌하단 기준 가운데</summary>
        public static Image Icon(Transform parent, Sprite sprite, float size, Color color, Vector2 center)
        {
            var img = UIKit.Img("Icon", parent, sprite, color);
            UIKit.Place(img.rectTransform, center, new Vector2(size, size));
            return img;
        }

        public static Image Icon(Transform parent, Glyph glyph, float size, Color color, Vector2 center) => Icon(parent, SteamIcons.Get(glyph), size, color, center);

        /// <summary>
        /// 글자 앞에 아이콘 (2026-12-18 사용자 요청: 낱말 라벨을 아이콘 + 숫자로). 아이콘은 글자 크기의 scale배, 첫 줄의 세로 가운데에 맞춤.
        /// 왼쪽 정렬 = 글자 칸을 아이콘만큼 오른쪽으로 밀고 폭을 줄임 · 가운데 정렬 = 아이콘 + 글자를 한 덩어리로 가운데에 · 오른쪽 정렬 = 글자 바로 왼쪽.
        /// 아이콘은 글자의 자식이라 같이 움직이고 같이 지워짐. 글자 칸의 크기 · 위치를 다 정한 뒤에 부름 (Fit보다 먼저). 돌려준 값 = 아이콘 + 간격 폭
        /// </summary>
        public static float LeadIcon(Text t, Sprite icon, Color color, float scale = 1.5f)
        {
            float size = Mathf.Round(t.fontSize * scale), gap = Mathf.Round(t.fontSize * 0.25f), lead = size + gap;
            var rt = t.rectTransform;
            int h = (int)t.alignment % 3, v = (int)t.alignment / 3; // h: 0 왼 · 1 가운데 · 2 오른, v: 0 위 · 1 가운데 · 2 아래
            float textW = Mathf.Min(t.preferredWidth, rt.sizeDelta.x);
            if (h == 0) { rt.sizeDelta -= new Vector2(lead, 0f); rt.anchoredPosition += new Vector2(lead * (1f - rt.pivot.x), 0f); }
            else if (h == 1) rt.anchoredPosition += new Vector2(lead / 2f, 0f);
            var img = UIKit.Img("LeadIcon", rt, icon, color);
            img.preserveAspect = true; // 로컬 AI 아이콘은 가로 · 세로가 다름 (고글은 넓적, 셰브런은 길쭉)
            var irt = img.rectTransform;
            irt.anchorMin = irt.anchorMax = new Vector2(h == 0 ? 0f : h == 1 ? 0.5f : 1f, v == 0 ? 1f : v == 1 ? 0.5f : 0f);
            irt.pivot = new Vector2(0.5f, 0.5f);
            irt.sizeDelta = new Vector2(size, size);
            float line = t.fontSize * 1.2f; // 한 줄 높이 (위 · 아래 정렬일 때 첫 줄 · 끝 줄 가운데)
            irt.anchoredPosition = new Vector2(0f, v == 0 ? -line / 2f : v == 1 ? 0f : line / 2f);
            RefreshLeadIcon(t, textW);
            return lead;
        }

        public static float LeadIcon(Text t, Glyph glyph, Color color, float scale = 1.5f) => LeadIcon(t, SteamIcons.Get(glyph), color, scale);

        /// <summary>
        /// 글이 바뀌는 칸 (전투 위 줄 · 소멸 수): 글 폭에 맞춰 LeadIcon을 다시 놓고, 글이 비면 아이콘도 숨김.
        /// 왼쪽 정렬은 글 폭과 상관없어서 숨김만 바뀜
        /// </summary>
        public static void RefreshLeadIcon(Text t, float textW = -1f)
        {
            var irt = t.transform.Find("LeadIcon") as RectTransform;
            if (irt == null) return;
            irt.GetComponent<Image>().enabled = !string.IsNullOrEmpty(t.text);
            if (textW < 0f) textW = Mathf.Min(t.preferredWidth, t.rectTransform.sizeDelta.x);
            int h = (int)t.alignment % 3;
            float size = irt.sizeDelta.x, gap = Mathf.Round(t.fontSize * 0.25f);
            float x = h == 0 ? -gap - size / 2f : h == 1 ? -textW / 2f - gap - size / 2f : -textW - gap - size / 2f;
            irt.anchoredPosition = new Vector2(x, irt.anchoredPosition.y);
        }

        /// <summary>
        /// 글이 "낱말 값"으로 시작하면 (예: "체력 120/150") 낱말을 떼고 그 자리에 아이콘 (2026-12-18). 아니면 (전투 불능 등) 그대로.
        /// 아이콘 그림이 없으면 (Resources에 없음) 글자 그대로 둠. LeadIcon처럼 칸 크기 · 위치를 정한 뒤에 부름
        /// </summary>
        public static Text WordIcon(Text t, string word, Sprite icon, Color color, float scale = 1.5f)
        {
            if (t == null || icon == null || t.text == null || !t.text.StartsWith(word + " ")) return t;
            t.text = t.text.Substring(word.Length + 1);
            LeadIcon(t, icon, color, scale);
            return t;
        }

        /// <summary>체력 아이콘의 색 (심장 붉은색)</summary>
        public static readonly Color HpTint = UIKit.Hex(0xE8665A);

        /// <summary>영혼석 아이콘의 색 (메인 화면 위 띠와 같은 보라)</summary>
        public static readonly Color GemTint = UIKit.Hex(0xB48CE0);

        /// <summary>알림 띠의 틀 (화면 아래 가운데에 잠깐 뜨는 글). 실선 그림을 line으로 돌려줌 (같이 흐려지게)</summary>
        public static Image ToastPlate(Transform layer, Vector2 center, Vector2 size, out Image line)
        {
            var bg = UIKit.Img("Toast", layer, null, new Color(0.06f, 0.05f, 0.04f, 0.92f), true);
            UIKit.Place(bg.rectTransform, center, size);
            line = SteamKit.Skin(bg, PanelLook("알림"), SteamKit.Brass);
            return bg;
        }

        // ───────── 메뉴 아이콘 (SteamIcons 세트에 없는 것: 같은 방식의 흰 실루엣) ─────────
        /// <summary>전투원 (흉상)</summary>
        public static Sprite IconBust => SteamIcons.Custom("menu_bust", (x, y) =>
            Sd.U(Sd.Circle(x, y, 0f, 0.40f, 0.30f), Sd.And(Sd.Circle(x, y, 0f, -0.84f, 0.74f), -0.80f - y)));

        /// <summary>두루마리 (스토리)</summary>
        public static Sprite IconScroll => SteamIcons.Custom("menu_scroll", (x, y) =>
        {
            float page = Sd.Box(x, y, 0f, 0f, 0.50f, 0.60f);
            float lines = Sd.U(Sd.Seg(x, y, -0.28f, 0.26f, 0.28f, 0.26f, 0.05f), Sd.Seg(x, y, -0.28f, 0f, 0.28f, 0f, 0.05f), Sd.Seg(x, y, -0.28f, -0.26f, 0.10f, -0.26f, 0.05f));
            float rolls = Sd.U(Sd.RBox(x, y, 0f, 0.70f, 0.68f, 0.13f, 0.13f), Sd.RBox(x, y, 0f, -0.70f, 0.68f, 0.13f, 0.13f));
            return Sd.U(Sd.Sub(page, lines), rolls);
        });

        /// <summary>영혼석 (깎은 보석)</summary>
        public static Sprite IconGem => SteamIcons.Custom("menu_gem", (x, y) =>
        {
            float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
            float outer = (ax * 1.15f + ay) * 0.656f - 0.58f;
            float inner = (ax * 1.15f + ay) * 0.656f - 0.40f;
            float core = (ax * 1.15f + ay) * 0.656f - 0.20f;
            return Sd.U(Sd.Sub(outer, inner), core);
        });

        /// <summary>아래 갈매기 (펼치는 목록)</summary>
        public static Sprite IconChevronDown => SteamIcons.Custom("menu_chevron_down", (x, y) =>
            Sd.U(Sd.Seg(x, y, -0.52f, 0.26f, 0f, -0.26f, 0.11f), Sd.Seg(x, y, 0f, -0.26f, 0.52f, 0.26f, 0.11f)));

        /// <summary>휴대폰 (모바일 화면)</summary>
        public static Sprite IconPhone => SteamIcons.Custom("menu_phone", (x, y) =>
            Sd.Sub(Sd.RBox(x, y, 0f, 0f, 0.86f, 0.50f, 0.12f), Sd.U(Sd.RBox(x, y, -0.08f, 0f, 0.58f, 0.36f, 0.04f), Sd.Circle(x, y, 0.68f, 0f, 0.07f))));

        /// <summary>모니터 (컴퓨터 화면)</summary>
        public static Sprite IconMonitor => SteamIcons.Custom("menu_monitor", (x, y) =>
            Sd.U(Sd.Sub(Sd.RBox(x, y, 0f, 0.18f, 0.84f, 0.56f, 0.08f), Sd.RBox(x, y, 0f, 0.18f, 0.70f, 0.42f, 0.03f)),
                Sd.Box(x, y, 0f, -0.50f, 0.09f, 0.14f), Sd.RBox(x, y, 0f, -0.70f, 0.42f, 0.07f, 0.04f)));

        // ───────────────────────────── 카드 ─────────────────────────────
        /// <summary>
        /// 설명 없이 카드 그림만 놓는 누름 칸. center = 부모 좌하단 기준 가운데. 고른 카드는 강조색 테두리.
        /// 전투에서 보이는 카드와 같은 모양 (CardView.CreatePreview)
        /// </summary>
        public static RectTransform CardTile(Transform parent, CardDef def, Vector2 center, float scale, bool selected, Action onClick)
        {
            Vector2 size = CardView.Size * scale;
            // 고른 카드의 강조 틀은 그 카드 주인의 카드 테두리 모양 (SteamKit.CardLook)
            var frame = UIKit.Img("CardTile_" + def.Id, parent, SteamKit.Sprites(SteamKit.CardLook(def.Owner)).Fill, selected ? Accent : new Color(0, 0, 0, 0), true);
            UIKit.Place(frame.rectTransform, center, size + new Vector2(14, 14));
            Clickable(frame, onClick);
            if (onClick != null) frame.GetComponent<Button>().transition = Selectable.Transition.None;
            var preview = CardView.CreatePreview(frame.transform, def, scale);
            preview.Rt.anchoredPosition = (size + new Vector2(14, 14)) / 2f;
            return frame.rectTransform;
        }

        /// <summary>카드 한 장의 설명 글 (이름 · 색 · 코스트 · 장수 · 설명 · 강화 후). tag = 이름 아래 한 줄 (기본 카드 / 시작 카드 같은 상태)</summary>
        public static string CardText(CardDef d, string tag = null)
        {
            string kind = d.IsLeaderCard ? " · 필살기" : d.IsDerivative ? " · 파생 카드" : "";
            string copies = d.IsDerivative ? "" : $" · {d.Copies}장";
            string hex = ColorUtility.ToHtmlStringRGB(UIKit.CardColorOf(d.Color));
            // 글 안의 크기 (2026-12-13): 터치 = 이름 Title3 (55) · 꼬리표 Caption1 (33), 컴퓨터 = 예전 그대로 (34 · 16). 본문은 부르는 쪽 Block의 크기
            int name = UIKit.FontSize(Title, UIKit.TypeStyle.Title3), small = UIKit.FontSize(Caption, UIKit.TypeStyle.Caption1);
            var s = $"<size={name}><b>{d.Name}</b></size>\n" +
                    $"<size={small}><color=#{hex}>■</color> <color={Text2Hex}>{ColorName(d.Color)} · 코스트 {d.Cost}{copies}{kind}</color></size>";
            if (!string.IsNullOrEmpty(tag)) s += $"\n<size={small}>{tag}</size>";
            s += $"\n\n{d.Desc}";
            if (d.DescEpiphany != null && !d.IsDerivative)
                s += $"\n\n<size={small}><color={AccentHex}><b>강화 후</b></color></size>\n<color={Text2Hex}>{d.DescEpiphany}</color>";
            return s;
        }

        public static string ColorName(CardColor c)
        {
            switch (c)
            {
                case CardColor.Red: return "빨강";
                case CardColor.Blue: return "파랑";
                case CardColor.Green: return "초록";
                case CardColor.Yellow: return "노랑";
                case CardColor.Orange: return "주황";
                case CardColor.Black: return "검정";
                default: return "보라";
            }
        }

        public static string RoleName(EquipRole r)
        {
            switch (r)
            {
                case EquipRole.Attack: return "공격";
                case EquipRole.Defense: return "방어";
                case EquipRole.Support: return "지원";
                default: return "기관";
            }
        }

        public static string RoleHint(EquipRole r)
        {
            switch (r)
            {
                case EquipRole.Attack: return "피해를 주는 전투원에게";
                case EquipRole.Defense: return "자주 쓰러지는 전투원에게";
                case EquipRole.Support: return "회복 카드를 가진 전투원에게";
                default: return "누가 껴도 파티 전체에 적용";
            }
        }

        /// <summary>플레이어가 입력한 이름에 &lt;color&gt; 같은 태그가 있어도 그대로 보이게</summary>
        public static string Escape(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace("<", "<​");

        /// <summary>버튼을 누른 뒤 선택 상태가 남아 있으면 Space · Enter가 그 버튼을 다시 눌러 버리므로 선택을 해제</summary>
        public static void Deselect()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }
    }
}
