using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>아트 리소스 없이 코드로 만드는 스프라이트, 폰트, UI 생성 헬퍼</summary>
    public static class UIKit
    {
        static Font font;
        static Sprite roundRect, roundRectSmall, circle, ring, diamond, glow, cardBack;

        public static Font Font
        {
            get
            {
                if (font == null)
                {
                    font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 32);
                    MidText.Calibrate(font); // 가운데 정렬 글자가 이 글꼴에서 얼마나 내려앉는지 재 둠 (2026-12-18)
                }
                return font;
            }
        }

        // 황동 계기판 테마 (2026-12-04): 패널 · 버튼 · 카드 틀이 전부 이 두 스프라이트를 쓰므로, 여기서 둥근 모서리를 "모서리를 깎은 명판"으로 바꾸면 게임 전체가 바뀜.
        // 이름은 예전 그대로 (쓰는 곳이 60군데). 예전 둥근 모양은 MakeRoundRect에 남아 있음
        /// <summary>
        /// 제목용 글꼴 (화면 제목 · 창 제목): 새긴 명판 느낌의 명조. 본문은 Font(고딕) 그대로.
        /// 시스템에 깔린 것 중 앞에서부터 고름 (Windows 기본은 바탕). 하나도 없으면 OS가 고딕으로 대신함
        /// </summary>
        public static Font TitleFont
        {
            get
            {
                if (titleFont == null)
                {
                    titleFont = Font.CreateDynamicFontFromOSFont(new[] { "Noto Serif KR", "Noto Serif CJK KR", "Batang", "바탕", "AppleMyungjo", "Malgun Gothic" }, 32);
                    MidText.Calibrate(titleFont);
                }
                return titleFont;
            }
        }
        static Font titleFont;

        public static Sprite RoundRect => roundRect ? roundRect : (roundRect = MakeChamferRect(64, 12));
        public static Sprite RoundRectSmall => roundRectSmall ? roundRectSmall : (roundRectSmall = MakeChamferRect(32, 5));
        public static Sprite Circle => circle ? circle : (circle = MakeCircle(128, 0f));
        public static Sprite Ring => ring ? ring : (ring = MakeCircle(128, 0.14f));
        /// <summary>가는 고리 (적 그림의 발밑 대상 표시, 2026-12-04). Ring은 두께가 반지름의 14%라 크게 그리면 너무 굵음</summary>
        public static Sprite RingThin => ringThin ? ringThin : (ringThin = MakeCircle(128, 0.07f));
        static Sprite ringThin;
        public static Sprite Diamond => diamond ? diamond : (diamond = MakeDiamond(64));
        public static Sprite Glow => glow ? glow : (glow = MakeGlow(64));
        public static Sprite CardBack => cardBack ? cardBack : (cardBack = MakeCardBack());

        public static Color Hex(uint rgb, float a = 1f)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, a);
        }

        // ───────── 테마: 황동 계기판 (2026-12-04) ─────────
        /// <summary>
        /// 무채색(바탕 · 패널 · 회색 글자)은 전부 이 함수를 거침. 예전 디자인의 남색 회색 값을 그대로 받아서
        /// 같은 밝기의 "그을린 따뜻한 회색"으로 바꿔 돌려줌 → 밝기 관계(글자 대비 4.5:1 등)는 그대로이고 색조만 테마를 따름.
        /// 테마의 색조를 바꾸려면 NeutralHue · NeutralSatDark · NeutralSatLight만 고치면 됨.
        /// 리치 텍스트 안의 색 문자열(#B5A791 등)은 이 함수를 못 거치므로 같은 식으로 미리 계산해 적어 둠
        /// </summary>
        public static Color Neutral(uint coldRgb, float a = 1f)
        {
            Color.RGBToHSV(Hex(coldRgb), out _, out _, out float v);
            float sat = Mathf.Lerp(NeutralSatDark, NeutralSatLight, Mathf.Pow(v, 1.2f));
            var c = Color.HSVToRGB(NeutralHue, sat, v * 0.96f);
            c.a = a;
            return c;
        }

        /// <summary>무채색의 색조 (0~1, 0.089 = 32° 황갈색) · 어두운 쪽 / 밝은 쪽 채도</summary>
        public const float NeutralHue = 32f / 360f, NeutralSatDark = 0.36f, NeutralSatLight = 0.08f;

        /// <summary>황동 실선: 명판 테두리 · 리벳 · 눈금. 강조색(MenuKit.Accent)보다 어두워서 "누를 수 있음"으로 읽히지 않음</summary>
        public static readonly Color Line = Hex(0x6B5430);
        /// <summary>녹청: 정보 · 계기의 보조색 (강조색과 겹치지 않게 차가운 쪽)</summary>
        public static readonly Color Patina = Hex(0x4FA39A);

        /// <summary>명판 테두리: 그림 바깥으로 1px 황동 실선 (Outline 효과라 자식을 만들지 않음, 깎은 모서리를 그대로 따라감)</summary>
        public static void Hairline(Graphic g, float alpha = 1f)
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(Line.r, Line.g, Line.b, alpha);
            o.effectDistance = new Vector2(1f, -1f);
            o.useGraphicAlpha = true;
        }

        /// <summary>
        /// 계기 눈금: 막대(bar)를 count칸으로 나누는 가는 세로선을 채움 그림 위에 얹음 (압력계 느낌). 막대의 자식으로 맨 위에 붙음.
        /// 채움 그림은 localScale로 줄어드니 눈금은 채움이 아니라 바탕에 붙여야 제자리에 있음
        /// </summary>
        public static void GaugeTicks(RectTransform bar, int count, float alpha = 0.45f, float width = 2f)
        {
            for (int i = 1; i < count; i++)
            {
                var t = Img("Tick", bar, null, new Color(0f, 0f, 0f, alpha));
                t.rectTransform.anchorMin = new Vector2((float)i / count, 0f);
                t.rectTransform.anchorMax = new Vector2((float)i / count, 1f);
                t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                t.rectTransform.sizeDelta = new Vector2(width, 0f);
                t.rectTransform.anchoredPosition = Vector2.zero;
            }
        }

        /// <summary>큰 명판의 네 귀퉁이에 리벳 점. 패널이 inset × 4보다 작으면 붙이지 않음</summary>
        public static void Rivets(RectTransform panel, float inset = 14f, float size = 5f)
        {
            if (panel.sizeDelta.x < inset * 6f || panel.sizeDelta.y < inset * 6f) return;
            for (int i = 0; i < 4; i++)
            {
                var r = Img("Rivet", panel, Circle, Line);
                var a = new Vector2(i % 2, i / 2);
                r.rectTransform.anchorMin = r.rectTransform.anchorMax = a;
                r.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                r.rectTransform.sizeDelta = new Vector2(size, size);
                r.rectTransform.anchoredPosition = new Vector2(a.x < 0.5f ? inset : -inset, a.y < 0.5f ? inset : -inset);
            }
        }

        public static Color CardColorOf(CardColor c)
        {
            switch (c)
            {
                case CardColor.Red: return Hex(0xE5484D);
                case CardColor.Blue: return Hex(0x3E8EF7);
                case CardColor.Green: return Hex(0x3CC47C);
                case CardColor.Yellow: return Hex(0xF2C230);
                case CardColor.Orange: return Hex(0xFF8A2A);
                case CardColor.Black: return Hex(0x3A3540);
                default: return Hex(0xA45CF0);
            }
        }

        public static string StatusName(Status s)
        {
            switch (s)
            {
                case Status.Shock: return "감전";
                case Status.Freeze: return "동결";
                case Status.Corrode: return "부식";
                default: return "균열";
            }
        }

        public static Color StatusColor(Status s)
        {
            switch (s)
            {
                case Status.Shock: return Hex(0xF5E14B);
                case Status.Freeze: return Hex(0x7FD8FF);
                case Status.Corrode: return Hex(0x8BD450);
                default: return Hex(0xD9A066);
            }
        }

        // ───────── 생성 헬퍼 ─────────
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>좌하단 기준 좌표계(1920x1080)에 배치</summary>
        public static RectTransform Place(RectTransform rt, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        public static Image Img(string name, Transform parent, Sprite sprite, Color color, bool sliced = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            if (sliced) img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            return img;
        }

        // ───────── 글자 크기 (2026-12-13 사용자 요청: Apple HIG 기준) ─────────
        /// <summary>
        /// 터치 화면에서 1pt가 캔버스 몇 단위인지. 휴대폰을 가로로 들면 화면 높이가 약 390pt (설계안 868×390pt)이고 캔버스 높이는 1080 → 1pt ≈ 2.77.
        /// 컴퓨터 화면은 1080p 모니터에서 1단위 = 1px = 1pt로 봄
        /// </summary>
        public const float TouchUnitsPerPt = 1080f / 390f;

        /// <summary>
        /// HIG 글자 단계 (iOS 기본 크기, pt). 새 글자를 넣을 때는 숫자를 직접 쓰지 말고 UIKit.Pt(TypeStyle.…)로 고름.
        /// 가장 작은 글자가 Caption2 (11pt): 이보다 작은 글자는 쓰지 않음
        /// </summary>
        public enum TypeStyle { Caption2 = 11, Caption1 = 12, Footnote = 13, Subhead = 15, Callout = 16, Body = 17, Title3 = 20, Title2 = 22, Title1 = 28, LargeTitle = 34 }

        /// <summary>그 단계의 글자 크기 (캔버스 단위). 터치 = iOS pt × 2.77, 컴퓨터 = macOS의 같은 단계 (본문 13 · 최소 10)를 한 단계씩 넉넉하게</summary>
        public static int Pt(TypeStyle style)
        {
            if (MobileUI.Active) return Mathf.RoundToInt((int)style * TouchUnitsPerPt);
            switch (style)
            {
                case TypeStyle.Caption2: return 12;
                case TypeStyle.Caption1: return 13;
                case TypeStyle.Footnote: return 14;
                case TypeStyle.Subhead: return 15;
                case TypeStyle.Callout: return 16;
                case TypeStyle.Body: return 17;
                case TypeStyle.Title3: return 20;
                case TypeStyle.Title2: return 24;
                case TypeStyle.Title1: return 30;
                default: return 38;
            }
        }

        /// <summary>화면에 보이는 글자의 최소 크기 (캔버스 단위): 터치 30 (= 11pt), 컴퓨터 12. 화면 점검(TextClipScan)이 이보다 작은 글자를 적어 줌</summary>
        public static int MinFont => Pt(TypeStyle.Caption2);

        /// <summary>
        /// 그 부모 아래에 놓일 글자의 최소 크기. 터치에서 통째로 키운 창(BattleView.ZoomModal: localScale 1.2~1.9) 안이면
        /// 화면에 보이는 크기가 30이 되도록 배율로 나눈 값 (예: 1.57배 창 안에서는 20). 그 밖에는 MinFont와 같음
        /// </summary>
        public static int MinFontIn(Transform parent)
        {
            int min = MinFont;
            if (!MobileUI.Active || parent == null) return min;
            var canvas = parent.GetComponentInParent<Canvas>();
            if (canvas == null) return min;
            float zoom = parent.lossyScale.y / Mathf.Max(0.0001f, canvas.rootCanvas.transform.lossyScale.y);
            return zoom > 1.01f ? Mathf.CeilToInt(min / zoom) : min;
        }

        /// <summary>컴퓨터 화면은 예전 크기(pc)를 그대로 (12보다 작으면 12), 터치 화면은 HIG 단계로. 이미 있는 글자를 터치에서만 키울 때 씀</summary>
        public static int FontSize(int pc, TypeStyle touch) => MobileUI.Active ? Pt(touch) : Mathf.Max(pc, 12);

        /// <summary>터치에서 누르는 곳의 최소 크기 (HIG 44pt = 122 단위). 그림이 이보다 작으면 TouchGrow가 누르는 범위만 넓힘</summary>
        public const float MinTouch = 44f * TouchUnitsPerPt;

        public static Text Label(string name, Transform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<MidText>(); // 세로 가운데 정렬 = 글자 덩어리의 가운데 (2026-12-18, MidText)
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = true;
            return t;
        }

        static TextGenerator widthGen;
        /// <summary>그 글자 크기로 한 줄에 다 적을 때의 폭 (본문 글꼴). 칸 폭을 글에 맞출 때: 상자가 좁으면 줄임(Truncate) 글자는 뒷부분이 통째로 안 그려짐</summary>
        public static float TextWidth(string text, int size, FontStyle style = FontStyle.Normal)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            widthGen = widthGen ?? new TextGenerator();
            return widthGen.GetPreferredWidth(text, new TextGenerationSettings
            {
                font = Font, fontSize = size, fontStyle = style, richText = true, scaleFactor = 1f, lineSpacing = 1f,
                horizontalOverflow = HorizontalWrapMode.Overflow, verticalOverflow = VerticalWrapMode.Overflow,
                generationExtents = new Vector2(4000, 200), pivot = Vector2.zero, textAnchor = TextAnchor.UpperLeft,
            });
        }

        public static Outline AddOutline(Graphic g, Color color, float dist = 2f)
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(dist, -dist);
            return o;
        }

        public static Button Btn(string name, Transform parent, string text, Color bg, Color fg, int fontSize = 22)
        {
            var img = Img(name, parent, RoundRectSmall, bg, true);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            b.colors = colors;
            var t = Label("Text", img.transform, MobileUI.StripKeys(text), fontSize, fg); // 터치면 "(Space)" 같은 단축키 안내를 뺌
            Stretch(t.rectTransform, 4);
            MobileUI.ExpandHit(img); // 터치면 누르는 범위를 둘레로 조금 넓힘
            // 증기 계기판 키트 (2026-12-09): 버튼마다 (글자마다) 다른 테두리. 바탕이 투명한 버튼(탭의 안 고른 칸 등)은 그대로
            if (bg.a > 0.02f) SteamKit.SkinButton(img, string.IsNullOrEmpty(text) ? name : text, bg, fg);
            if (MobileUI.Active) img.gameObject.AddComponent<TouchGrow>(); // 터치면 버튼 높이 · 글자를 키움 (자리를 잡은 뒤 첫 프레임에)
            return b;
        }

        // ───────── 절차적 스프라이트 ─────────
        static Texture2D NewTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }

        static Sprite MakeRoundRect(int size, int radius)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius), 0f);
                    float dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius), 0f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }

        /// <summary>네 모서리를 45°로 깎은 사각형 (명판). 9-슬라이스 테두리 = 깎은 길이</summary>
        static Sprite MakeChamferRect(int size, int cut)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // 가장 가까운 모서리까지의 가로 + 세로 거리가 cut보다 작으면 깎인 바깥
                    float dx = Mathf.Min(x + 0.5f, size - x - 0.5f), dy = Mathf.Min(y + 0.5f, size - y - 0.5f);
                    float a = Mathf.Clamp01((dx + dy - cut) * 0.7071f + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(cut, cut, cut, cut));
        }

        // ───────── 그림 기호 (2026-12-04, 황동 계기판 테마: 여정 지도의 칸) ─────────
        // 흰색 실루엣이라 색은 쓰는 쪽에서 틴트. 좌표는 가운데가 (0, 0), 가장자리가 ±1, y는 위쪽이 +
        static Sprite iconGear, iconChevrons, iconWrench, iconCrate, iconCrown;
        /// <summary>톱니 (일반 전투)</summary>
        public static Sprite IconGear => iconGear ? iconGear : (iconGear = MakeIcon((x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
            float limit = Mathf.Cos(a * 8f) > 0.15f ? 0.94f : 0.70f;
            return r < limit && r > 0.30f;
        }));
        /// <summary>겹친 갈매기 계급장 (정예 전투)</summary>
        public static Sprite IconChevrons => iconChevrons ? iconChevrons : (iconChevrons = MakeIcon((x, y) =>
        {
            float ax = Mathf.Abs(x);
            if (ax > 0.82f) return false;
            float top1 = 0.85f - ax * 0.8f, top2 = 0.25f - ax * 0.8f;
            return (y < top1 && y > top1 - 0.36f) || (y < top2 && y > top2 - 0.36f);
        }));
        /// <summary>렌치 (정비소)</summary>
        public static Sprite IconWrench => iconWrench ? iconWrench : (iconWrench = MakeIcon((x, y) =>
        {
            float u = (x - y) * 0.7071f, v = (x + y) * 0.7071f; // 45° 기울임: v가 자루 방향
            bool handle = Mathf.Abs(u) < 0.15f && v > -0.95f && v < 0.35f;
            float hu = u, hv = v - 0.55f;
            bool head = hu * hu + hv * hv < 0.40f * 0.40f && !(Mathf.Abs(hu) < 0.15f && hv > 0.05f); // 벌어진 입
            return handle || head;
        }));
        /// <summary>끈으로 묶은 상자 (상점)</summary>
        public static Sprite IconCrate => iconCrate ? iconCrate : (iconCrate = MakeIcon((x, y) =>
        {
            float m = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
            if (m > 0.80f) return false;
            return m > 0.62f || Mathf.Abs(x) < 0.09f || Mathf.Abs(y) < 0.09f;
        }));
        /// <summary>왕관 (보스)</summary>
        public static Sprite IconCrown => iconCrown ? iconCrown : (iconCrown = MakeIcon((x, y) =>
        {
            float ax = Mathf.Abs(x);
            if (ax > 0.85f || y < -0.70f) return false;
            float d = Mathf.Abs(ax / 0.425f % 2f - 1f); // 봉우리 3개 (가운데 · 양 끝), 골 2개
            return y < -0.10f + 0.80f * d;
        }));

        static Sprite MakeIcon(System.Func<float, float, bool> inside)
        {
            const int size = 64, ss = 4;
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            for (int py = 0; py < size; py++)
                for (int qx = 0; qx < size; qx++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < ss; sy++)
                        for (int sx = 0; sx < ss; sx++)
                        {
                            float x = ((qx + (sx + 0.5f) / ss) / size) * 2f - 1f, y = ((py + (sy + 0.5f) / ss) / size) * 2f - 1f;
                            if (inside(x, y)) hit++;
                        }
                    px[py * size + qx] = new Color32(255, 255, 255, (byte)(hit * 255 / (ss * ss)));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        static Sprite MakeCircle(int size, float ringThickness)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            float r = size / 2f;
            float inner = ringThickness > 0 ? r * (1f - ringThickness) : -1f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    float a = Mathf.Clamp01(r - d);
                    if (inner > 0) a *= Mathf.Clamp01(d - inner);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        static Sprite MakeDiamond(int size)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            float h = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Abs(x + 0.5f - h) + Mathf.Abs(y + 0.5f - h);
                    float a = Mathf.Clamp01(h - d);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        /// <summary>아래는 진하고 위로 갈수록 부드럽게 사라지는 세로 그라데이션 (흰색, 틴트해서 씀). 아래 45%는 꽉 차 있음</summary>
        public static Sprite FadeUp => fadeUp ? fadeUp : (fadeUp = MakeFadeUp(64));
        static Sprite fadeUp;

        static Sprite MakeFadeUp(int h)
        {
            var tex = NewTex(4, h);
            var px = new Color32[4 * h];
            for (int y = 0; y < h; y++)
            {
                float t = (y + 0.5f) / h;
                float k = Mathf.Clamp01((t - 0.45f) / 0.55f);
                float a = 1f - k * k * (3f - 2f * k);
                for (int x = 0; x < 4; x++) px[y * 4 + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, h), new Vector2(0.5f, 0.5f));
        }

        static Sprite MakeGlow(int size)
        {
            var tex = NewTex(size, size);
            var px = new Color32[size * size];
            float r = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                    float a = Mathf.Clamp01(1f - d);
                    a *= a;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        static Sprite MakeCardBack()
        {
            const int w = 96, h = 136;
            var tex = NewTex(w, h);
            var px = new Color32[w * h];
            var c = new Vector2(w / 2f, h / 2f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    float ring1 = Mathf.Abs(d - 26f) < 1.6f ? 1f : 0f;
                    float ring2 = Mathf.Abs(d - 16f) < 1.2f ? 0.8f : 0f;
                    float hub = d < 6f ? 0.9f : 0f;
                    bool spoke = d > 16f && d < 26f && (Mathf.Abs(x - c.x) < 1.2f || Mathf.Abs(y - c.y) < 1.2f);
                    bool border = x < 4 || y < 4 || x >= w - 4 || y >= h - 4;
                    float v = Mathf.Max(ring1, ring2, hub, spoke ? 0.7f : 0f);
                    byte g = (byte)(30 + v * 150);
                    if (border) g = 70;
                    px[y * w + x] = new Color32(g, g, (byte)Mathf.Min(255, g + 12), 255);
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        // ───────── 이징 ─────────
        public static float EaseOutCubic(float t) { t = Mathf.Clamp01(t); return 1f - Mathf.Pow(1f - t, 3f); }
        public static float EaseInCubic(float t) { t = Mathf.Clamp01(t); return t * t * t; }
        public static float EaseOutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }
    }
}
