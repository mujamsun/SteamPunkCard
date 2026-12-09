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
    /// </summary>
    public static class MenuKit
    {
        // ───────── 색 ─────────
        public static readonly Color Bg = UIKit.Neutral(0x0C0E14);
        public static readonly Color Surface = UIKit.Neutral(0x151821);
        public static readonly Color Surface2 = UIKit.Neutral(0x1E222C);
        public static readonly Color Surface3 = UIKit.Neutral(0x2A2E3A);
        /// <summary>강조색: 화면의 대표 동작 하나와 "지금 고른 것" 표시에만</summary>
        public static readonly Color Accent = UIKit.Hex(0xF2B84B);
        public static readonly Color OnAccent = UIKit.Hex(0x1A1408);
        public static readonly Color Text = UIKit.Neutral(0xF2F4F8);
        public static readonly Color Text2 = UIKit.Neutral(0xAAB0C0);
        public static readonly Color Text3 = UIKit.Neutral(0x8A91A1);
        public static readonly Color Danger = UIKit.Hex(0xFF7B72);
        public static readonly Color Warn = UIKit.Hex(0xFFA040);

        public const string AccentHex = "#F2B84B", Text2Hex = "#B8AA9B", Text3Hex = "#9B8C7C", WarnHex = "#FFA040";

        // ───────── 글자 크기 ─────────
        public const int LargeTitle = 48, Title = 34, Headline = 24, Body = 20, Caption = 16;

        // ───────── 간격 ─────────
        public const float Margin = 60f, Gap = 16f, ButtonH = 60f, NavY = 1010f, ContentTop = 940f;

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
            var t = UIKit.Label("Label", parent, text, size, color, anchor, style);
            if (size >= Title) t.font = UIKit.TitleFont; // 제목은 명조 (황동 계기판 테마)
            UIKit.Place(t.rectTransform, pos, box, pivot ?? new Vector2(0, 0.5f));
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
            var t = UIKit.Label("Block", parent, text, size, color, TextAnchor.UpperLeft, style);
            t.lineSpacing = 1.1f;
            Top(t.rectTransform, x, y, new Vector2(width, 10));
            float h = t.preferredHeight;
            t.rectTransform.sizeDelta = new Vector2(width, h);
            return h;
        }

        // ───────────────────────────── 버튼 ─────────────────────────────
        public static Button Button(Transform parent, string text, Kind kind, Vector2 pos, Vector2 size, Action onClick,
            Vector2? pivot = null, int fontSize = Body)
        {
            Color bg, fg;
            switch (kind)
            {
                case Kind.Primary: bg = Accent; fg = OnAccent; break;
                case Kind.Destructive: bg = Surface2; fg = Danger; break;
                case Kind.Plain: bg = new Color(1, 1, 1, 0.04f); fg = Text; break;
                default: bg = Surface3; fg = Text; break;
            }
            var b = UIKit.Btn("Button", parent, text, bg, fg, fontSize);
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            if (kind == Kind.Primary) b.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            else if (kind != Kind.Plain) UIKit.Hairline(b.targetGraphic, 0.85f); // 강조 버튼은 황동판 그대로, 나머지는 어두운 철판 + 황동 실선
            UIKit.Place((RectTransform)b.transform, pos, size, pivot ?? new Vector2(0, 0.5f));
            if (onClick != null) b.onClick.AddListener(() => { Deselect(); onClick(); });
            return b;
        }

        /// <summary>누를 수 없는 버튼: 흐리게 (Button 기본 비활성 색이 반투명)</summary>
        public static void SetEnabled(Button b, bool on)
        {
            b.interactable = on;
            if (on) return;
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.color = new Color(t.color.r, t.color.g, t.color.b, 0.6f);
        }

        /// <summary>안에 내용을 직접 채우는 큰 누름 칸. 돌려주는 RectTransform의 좌하단이 (0, 0)</summary>
        public static RectTransform Tile(Transform parent, Vector2 bottomLeft, Vector2 size, Color bg, Action onClick, bool selected = false)
        {
            var img = UIKit.Img("Tile", parent, UIKit.RoundRect, bg, true);
            UIKit.Place(img.rectTransform, bottomLeft, size, Vector2.zero);
            Clickable(img, onClick);
            if (selected) UIKit.AddOutline(img, Accent, 3f);
            else UIKit.Hairline(img, 0.7f);
            if (size.x >= 300f && size.y >= 200f) UIKit.Rivets(img.rectTransform, 16f); // 큰 칸에만 리벳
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
            float h = MobileUI.Active ? 74f : 56f; // 터치: 탭도 넉넉하게 (TouchGrow는 64보다 높은 칸은 글자만 키움)
            var bg = UIKit.Img("Segmented", parent, UIKit.RoundRectSmall, Surface, true);
            UIKit.Hairline(bg, 0.7f);
            UIKit.Place(bg.rectTransform, leftCenter, new Vector2(segWidth * labels.Length + 8, h + 8), new Vector2(0, 0.5f));
            for (int i = 0; i < labels.Length; i++)
            {
                int idx = i;
                bool on = i == selected;
                var b = UIKit.Btn("Seg", bg.transform, labels[i], on ? Surface3 : new Color(0, 0, 0, 0), on ? Text : Text2, Body);
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                if (on) b.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
                UIKit.Place((RectTransform)b.transform, new Vector2(4 + i * segWidth, 4), new Vector2(segWidth, h), Vector2.zero);
                b.onClick.AddListener(() => { Deselect(); onPick(idx); });
            }
        }

        // ───────────────────────────── 틀 ─────────────────────────────
        public static RectTransform Panel(Transform parent, Vector2 bottomLeft, Vector2 size, Color? color = null)
        {
            var img = UIKit.Img("Panel", parent, UIKit.RoundRect, color ?? Surface, true);
            UIKit.Place(img.rectTransform, bottomLeft, size, Vector2.zero);
            UIKit.Hairline(img, 0.8f);
            UIKit.Rivets(img.rectTransform);
            return img.rectTransform;
        }

        /// <summary>화면 위 줄: [‹ 뒤로] + 제목. onBack이 없으면 제목만 (첫 화면)</summary>
        public static void NavBar(Transform root, string title, Action onBack)
        {
            float x = Margin;
            if (onBack != null)
            {
                Button(root, "‹  뒤로", Kind.Secondary, new Vector2(Margin, NavY), new Vector2(150, ButtonH), onBack);
                x += 150 + 28;
            }
            Label(root, title, Title, Text, new Vector2(x, NavY), new Vector2(900, 50), TextAnchor.MiddleLeft, FontStyle.Bold);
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
        public static RectTransform Sheet(RectTransform layer, string title, Vector2 size, Action onClose, out GameObject root)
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
            var panel = UIKit.Img("Panel", holder, UIKit.RoundRect, Surface, true);
            Ornate.Tag(panel, "sheet:" + title);
            panel.raycastTarget = true;
            UIKit.Place(panel.rectTransform, new Vector2(960, 540), size);
            UIKit.Hairline(panel);
            UIKit.Rivets(panel.rectTransform);
            Label(panel.transform, title, Title, Text, new Vector2(40, size.y - 56), new Vector2(size.x - 240, 50), TextAnchor.MiddleLeft, FontStyle.Bold);
            if (onClose != null)
                Button(panel.transform, "닫기", Kind.Secondary, new Vector2(size.x - 30, size.y - 56), new Vector2(130, 56), onClose, new Vector2(1, 0.5f));
            return panel.rectTransform;
        }

        // ───────────────────────────── 카드 ─────────────────────────────
        /// <summary>
        /// 설명 없이 카드 그림만 놓는 누름 칸. center = 부모 좌하단 기준 가운데. 고른 카드는 강조색 테두리.
        /// 전투에서 보이는 카드와 같은 모양 (CardView.CreatePreview)
        /// </summary>
        public static RectTransform CardTile(Transform parent, CardDef def, Vector2 center, float scale, bool selected, Action onClick)
        {
            Vector2 size = CardView.Size * scale;
            var frame = UIKit.Img("CardTile_" + def.Id, parent, UIKit.RoundRect, selected ? Accent : new Color(0, 0, 0, 0), true);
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
            var s = $"<size={Title}><b>{d.Name}</b></size>\n" +
                    $"<size={Caption}><color=#{hex}>■</color> <color={Text2Hex}>{ColorName(d.Color)} · 코스트 {d.Cost}{copies}{kind}</color></size>";
            if (!string.IsNullOrEmpty(tag)) s += $"\n<size={Caption}>{tag}</size>";
            s += $"\n\n{d.Desc}";
            if (d.DescEpiphany != null && !d.IsDerivative)
                s += $"\n\n<size={Caption}><color={AccentHex}><b>강화 후</b></color></size>\n<color={Text2Hex}>{d.DescEpiphany}</color>";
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
