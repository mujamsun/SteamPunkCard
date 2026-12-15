using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TS = SteamPunkCard.Battle.View.UIKit.TypeStyle;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 기록관 (메모리얼 저장소, 2026-12-15 사용자 요청). 로비 왼쪽 위의 [기록관] 아이콘으로 들어감:
    ///   왼쪽    컷신 목록 (MemorialStore.All). 해금한 장면은 그림, 아직 못 본 장면은 자물쇠. 누르면 크게 보기 + [로비 배경으로 쓰기]
    ///           컷신이 아직 하나도 없어서 지금은 "아직 기록이 없어요"
    ///   오른쪽  로비 배경 고르기: 지금 배경 미리보기 + [기본 배경] · 해금한 장면들
    /// 고른 배경은 로비에서만 깔림 (ApplyLobbyWallpaper). 장면 이름 · 그림은 스토리와 함께 정해서 MemorialStore.All에 넣음
    /// </summary>
    public partial class MainMenuView
    {
        GameObject wallpaper; // 로비 배경으로 고른 컷신 (캔버스 바탕 그림 위 · 무대 아래)

        /// <summary>기록관 아이콘 (임시, 코드로 그린 액자): 네 귀 장식 · 걸이가 달린 액자 안에 산과 해</summary>
        static Sprite IconArchive => SteamIcons.Custom("menu_archive", (x, y) =>
        {
            float inner = Sd.RBox(x, y, 0f, -0.06f, 0.64f, 0.46f, 0.03f);
            float frame = Sd.Sub(Sd.RBox(x, y, 0f, -0.06f, 0.86f, 0.68f, 0.08f), inner);
            float rosettes = Sd.Circle(Mathf.Abs(x), Mathf.Abs(y + 0.06f), 0.80f, 0.62f, 0.14f);
            float hills = Sd.And(Sd.Poly(x, y, ArchiveHills), inner + 0.08f);
            float sun = Sd.Circle(x, y, 0.30f, 0.16f, 0.12f);
            float hook = Sd.U(Sd.Seg(x, y, -0.30f, 0.62f, 0f, 0.88f, 0.05f), Sd.Seg(x, y, 0.30f, 0.62f, 0f, 0.88f, 0.05f), Sd.Circle(x, y, 0f, 0.88f, 0.08f));
            return Sd.U(Sd.U(frame, rosettes, hook), hills, sun);
        });
        static readonly float[] ArchiveHills = { -0.70f, -0.60f, -0.70f, -0.30f, -0.30f, 0.06f, 0.02f, -0.22f, 0.22f, -0.04f, 0.70f, -0.42f, 0.70f, -0.60f };

        // ───────────────────────────── 로비: 가장자리 아이콘 ─────────────────────────────
        /// <summary>로비 왼쪽 위 (제목 아래) 가장자리에 세로로 쌓는 아이콘들. 지금은 기록관 하나</summary>
        void BuildHubEdgeIcons(RectTransform w)
        {
            bool touch = MobileUI.Active;
            float size = touch ? 150f : 108f, topY = touch ? 940f : 952f;
            HubEdgeIcon(w, IconArchive, "기록관", new Vector2(EdgeL, topY - size), size, () => Go(Page.Archive));
        }

        static void HubEdgeIcon(Transform parent, Sprite icon, string label, Vector2 bottomLeft, float size, System.Action onClick)
        {
            bool touch = MobileUI.Active;
            var tile = MenuKit.Tile(parent, bottomLeft, new Vector2(size, size), new Color(MenuKit.Bg.r, MenuKit.Bg.g, MenuKit.Bg.b, 0.8f), onClick, false, "로비 가장자리 아이콘");
            tile.name = "Edge_" + label;
            // 터치: 아이콘 60 (위 60~120) · 글자 Caption2 30 (아래 12~48). 컴퓨터: 아이콘 46 · 글자 16
            MenuKit.Icon(tile, icon, touch ? 60 : 46, SteamKit.BrassHi, new Vector2(size / 2, touch ? 92 : 66));
            MenuKit.Label(tile, label, UIKit.FontSize(16, TS.Caption2), MenuKit.Text, new Vector2(size / 2, touch ? 30 : 22), new Vector2(size - 8, touch ? 36 : 24),
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
        }

        /// <summary>
        /// 로비 이름 칸 뒤의 그늘 (흰색, 틴트해서 씀): 왼쪽 아래 구석이 진하고 위 · 오른쪽으로 사라짐.
        /// 예전 FadeUp(위로만 사라짐)은 오른쪽 끝이 상반신 그림 위에 세로 경계로 보여서 오른쪽도 흐리게 (2026-12-15)
        /// </summary>
        static Sprite HubCornerFade
        {
            get
            {
                if (cornerFade != null) return cornerFade;
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float ky = Mathf.Clamp01(((y + 0.5f) / n - 0.45f) / 0.55f), kx = Mathf.Clamp01(((x + 0.5f) / n - 0.5f) / 0.5f);
                        float a = (1f - ky * ky * (3f - 2f * ky)) * (1f - kx * kx * (3f - 2f * kx));
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                tex.SetPixels32(px);
                tex.Apply();
                return cornerFade = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            }
        }
        static Sprite cornerFade;

        // ───────────────────────────── 로비 배경 ─────────────────────────────
        /// <summary>로비에서만 기록관에서 고른 컷신을 바탕에 깖 (기본 작업실 그림을 가림). 다른 화면이거나 고른 것이 없으면 치움</summary>
        void ApplyLobbyWallpaper()
        {
            var tex = Current == Page.Hub ? MemorialStore.Picture(MemorialStore.Wallpaper) : null;
            if (tex == null)
            {
                if (wallpaper != null) Destroy(wallpaper);
                wallpaper = null;
                return;
            }
            if (wallpaper == null)
            {
                var holder = UIKit.Rect("LobbyWallpaper", stage.parent);
                UIKit.Stretch(holder);
                holder.SetSiblingIndex(stage.GetSiblingIndex()); // 무대 바로 아래
                UIKit.Stretch(UIKit.Img("Base", holder, null, MenuKit.Bg).rectTransform);
                Picture(holder, null, "Picture");
                // 그림은 잘 보이게 조금만 어둡게 (기본 배경은 0.74)
                UIKit.Stretch(UIKit.Img("Veil", holder, null, new Color(MenuKit.Bg.r, MenuKit.Bg.g, MenuKit.Bg.b, 0.35f)).rectTransform);
                wallpaper = holder.gameObject;
            }
            SetPicture(wallpaper.transform.Find("Picture"), tex);
        }

        /// <summary>부모를 꽉 채우는 그림 칸 (넘치는 쪽은 잘림: 부모에 RectMask2D를 붙여서 씀). 그림은 SetPicture로</summary>
        static RectTransform Picture(Transform parent, Texture tex, string name)
        {
            var rt = UIKit.Rect(name, parent);
            UIKit.Stretch(rt);
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            rt.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            SetPicture(rt, tex);
            return rt;
        }

        static void SetPicture(Transform picture, Texture tex)
        {
            var raw = picture.GetComponent<RawImage>();
            raw.texture = tex;
            raw.enabled = tex != null;
            if (tex != null) picture.GetComponent<AspectRatioFitter>().aspectRatio = (float)tex.width / tex.height;
        }

        /// <summary>16:9 같은 그림 상자 (어두운 바탕 + 잘라 보이는 그림). 좌하단 좌표</summary>
        static RectTransform PictureBox(Transform parent, Texture tex, Vector2 bottomLeft, Vector2 size, string name)
        {
            var box = UIKit.Img(name, parent, null, new Color(0f, 0f, 0f, 0.55f));
            UIKit.Place(box.rectTransform, bottomLeft, size, Vector2.zero);
            box.gameObject.AddComponent<RectMask2D>();
            Picture(box.transform, tex, "Picture");
            return box.rectTransform;
        }

        // ───────────────────────────── 기록관 화면 ─────────────────────────────
        void BuildArchive(RectTransform root)
        {
            float L = EdgeL, R = EdgeR, bot = Bot, top = MenuKit.ContentTop;
            bool touch = MobileUI.Active;
            MenuKit.NavBar(root, "기록관", Back, L);
            int all = MemorialStore.All.Length, got = MemorialStore.UnlockedCount;
            MenuKit.Label(root, $"모은 기록 <b>{got}</b> / {all}", UIKit.FontSize(MenuKit.Body, TS.Footnote), MenuKit.Text2, new Vector2(R, MenuKit.NavY), new Vector2(touch ? 420 : 300, touch ? 52 : 34),
                TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            // 터치: 오른쪽 칸 = 화면 폭의 30% (640 ~ 860), 나머지가 목록
            float gap = touch ? 20f : 32f, sw = touch ? Mathf.Clamp(EdgeW * 0.30f, 640f, 860f) : 520f, sx = R - sw;
            BuildArchiveList(root, new Vector2(L, bot), new Vector2(sx - gap - L, top - bot));
            BuildWallpaperPicker(root, new Vector2(sx, bot), new Vector2(sw, top - bot));
        }

        /// <summary>왼쪽: 컷신 목록 (16:9 그림 + 이름). 비어 있으면 안내</summary>
        void BuildArchiveList(RectTransform root, Vector2 pos, Vector2 size)
        {
            bool touch = MobileUI.Active;
            var list = MemorialStore.All;
            if (list.Length == 0)
            {
                var panel = MenuKit.Panel(root, pos, size, new Color(MenuKit.Surface.r, MenuKit.Surface.g, MenuKit.Surface.b, 0.72f), "기록관 빈 칸");
                float cx = size.x / 2f, cy = size.y / 2f;
                MenuKit.Icon(panel, IconArchive, touch ? 168 : 132, MenuKit.LineSoft, new Vector2(cx, cy + (touch ? 130 : 100)));
                MenuKit.Label(panel, "아직 기록이 없어요", UIKit.FontSize(MenuKit.Headline, TS.Title3), MenuKit.Text, new Vector2(cx, cy - (touch ? 10 : 6)), new Vector2(size.x - 80, touch ? 72 : 40),
                    TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
                MenuKit.Label(panel, "프라이빗 스토리에서 만난 장면이 이곳에 모여요.\n모은 장면은 다시 보거나 로비 배경으로 쓸 수 있어요.", UIKit.FontSize(MenuKit.Body, TS.Footnote), MenuKit.Text2,
                    new Vector2(cx, cy - (touch ? 64 : 40)), new Vector2(size.x - 80, touch ? 110 : 64), TextAnchor.UpperCenter, FontStyle.Normal, new Vector2(0.5f, 1f));
                return;
            }

            // 터치: 칸 폭 460 이상 · 이름 42, 컴퓨터: 340 이상 · 이름 20. 칸 높이 = 그림(16:9) + 이름 줄
            float minW = touch ? 460f : 340f, gap = touch ? 20f : 24f;
            int cols = Mathf.Max(1, Mathf.FloorToInt((size.x - 18f + gap) / (minW + gap)));
            float tw = (size.x - 18f - (cols - 1) * gap) / cols, picW = tw - 16f, picH = picW * 9f / 16f, capH = touch ? 64f : 42f, th = 8f + picH + capH;
            var scroll = MenuKit.Scroll("Memorials", root, pos, size, out var body);
            var current = MemorialStore.Wallpaper;
            for (int i = 0; i < list.Length; i++)
            {
                var m = list[i];
                bool open = MemorialStore.IsUnlocked(m.Id);
                var tile = MenuKit.Row(body, "Memorial" + i, (i % cols) * (tw + gap), (i / cols) * (th + gap), new Vector2(tw, th), current == m,
                    open ? () => OpenMemorial(m) : (System.Action)null, "기록관 칸", MenuKit.Surface);
                var box = PictureBox(tile, open ? MemorialStore.Picture(m) : null, new Vector2(8, capH), new Vector2(picW, picH), "Picture");
                if (!open) MenuKit.Icon(box, Glyph.Lock, touch ? 64 : 48, MenuKit.Text3, new Vector2(picW / 2, picH / 2));
                string title = open ? (string.IsNullOrEmpty(m.Title) ? "이름 없는 장면" : MenuKit.Escape(m.Title)) : $"<color={MenuKit.Text3Hex}>아직 보지 못한 장면</color>";
                if (open && current == m) title += $"  <color={MenuKit.AccentHex}>로비 배경</color>";
                MenuKit.Fit(MenuKit.Label(tile, title, UIKit.FontSize(MenuKit.Body, TS.Subhead), MenuKit.Text, new Vector2(20, capH / 2), new Vector2(tw - 40, capH - 8), TextAnchor.MiddleLeft, FontStyle.Bold))
                    .verticalOverflow = VerticalWrapMode.Truncate;
            }
            MenuKit.FinishScroll(scroll, (list.Length + cols - 1) / cols * (th + gap));
        }

        /// <summary>오른쪽: 로비 배경 고르기 (지금 배경 미리보기 + 기본 배경 · 해금한 장면 목록)</summary>
        void BuildWallpaperPicker(RectTransform root, Vector2 pos, Vector2 size)
        {
            bool touch = MobileUI.Active;
            var panel = MenuKit.Panel(root, pos, size, null, "로비 배경");
            float pad = touch ? 30f : 28f, iw = size.x - pad * 2f, y = size.y - pad;
            int cap = UIKit.FontSize(MenuKit.Caption, TS.Caption2);
            MenuKit.Label(panel, "로비 배경", UIKit.FontSize(MenuKit.Headline, TS.Title3), MenuKit.Text, new Vector2(pad, y - (touch ? 32 : 18)), new Vector2(iw, touch ? 64 : 36), TextAnchor.MiddleLeft, FontStyle.Bold);
            y -= touch ? 76f : 48f;

            // 지금 배경 미리보기 (기본 = 작업실 그림)
            var current = MemorialStore.Wallpaper;
            float ph = iw * 9f / 16f;
            PictureBox(panel, current != null ? MemorialStore.Picture(current) : EnemyArt.Background("screen_hub"), new Vector2(pad, y - ph), new Vector2(iw, ph), "Preview");
            y -= ph + 8f;
            string now = current == null ? "기본 배경 (작업실)" : string.IsNullOrEmpty(current.Title) ? "이름 없는 장면" : MenuKit.Escape(current.Title);
            MenuKit.Fit(MenuKit.Label(panel, $"지금: {now}", cap, MenuKit.Text2, new Vector2(pad, y - (touch ? 20 : 14)), new Vector2(iw, touch ? 38 : 26), TextAnchor.MiddleLeft)).verticalOverflow = VerticalWrapMode.Truncate;
            y -= touch ? 56f : 40f;

            // 고를 수 있는 배경: 기본 + 해금한 장면 (해금한 장면이 없으면 기본 하나와 안내)
            var options = new List<Memorial> { null };
            options.AddRange(MemorialStore.All.Where(m => MemorialStore.IsUnlocked(m.Id)));
            float noteH = touch ? 90f : 52f, rowH = touch ? 122f : MenuKit.H(64), rowGap = touch ? 8f : 6f, listBot = pad + noteH + 12f;
            var scroll = MenuKit.Scroll("Wallpapers", panel, new Vector2(pad, listBot), new Vector2(iw, y - listBot), out var body);
            for (int i = 0; i < options.Count; i++)
            {
                var m = options[i];
                bool on = m == current;
                var row = MenuKit.Row(body, "Wallpaper" + i, 0, i * (rowH + rowGap), new Vector2(iw - 18f, rowH), on, () =>
                {
                    if (m == MemorialStore.Wallpaper) return;
                    MemorialStore.SetWallpaper(m?.Id);
                    Toast("로비 배경을 바꿨어요", MenuKit.Accent);
                    Rebuild();
                }, "로비 배경 줄", MenuKit.Surface2);
                string name = m == null ? "기본 배경 (작업실)" : string.IsNullOrEmpty(m.Title) ? "이름 없는 장면" : MenuKit.Escape(m.Title);
                MenuKit.Fit(MenuKit.Label(row, name, UIKit.FontSize(MenuKit.Body, TS.Subhead), MenuKit.Text, new Vector2(28, rowH / 2), new Vector2(iw - 18f - 28 - 70, rowH - 16), TextAnchor.MiddleLeft, on ? FontStyle.Bold : FontStyle.Normal))
                    .verticalOverflow = VerticalWrapMode.Truncate;
                if (on) MenuKit.Icon(row, Glyph.Check, touch ? 34 : 24, MenuKit.Accent, new Vector2(iw - 18f - 40, rowH / 2));
            }
            MenuKit.FinishScroll(scroll, options.Count * (rowH + rowGap));
            string note = options.Count > 1 ? "기록관에서 모은 장면을 로비 배경으로 쓸 수 있어요" : "장면을 모으면 여기서 로비 배경으로 고를 수 있어요";
            MenuKit.Label(panel, note, cap, MenuKit.Text3, new Vector2(pad, pad + noteH), new Vector2(iw, noteH), TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0, 1));
        }

        /// <summary>화면 점검용: 해금한 첫 장면을 크게 보기로 엶 (해금한 장면이 없으면 아무것도 안 함)</summary>
        public void ShowFirstMemorial() => OpenMemorial(MemorialStore.All.FirstOrDefault(m => MemorialStore.IsUnlocked(m.Id)));

        /// <summary>장면 크게 보기: 그림 + 어디서 본 장면인지 + [로비 배경으로 쓰기]</summary>
        void OpenMemorial(Memorial m)
        {
            if (m == null || !MemorialStore.IsUnlocked(m.Id)) return;
            CloseSheet();
            bool touch = MobileUI.Active;
            float head = touch ? 148f : 136f, bh = touch ? 122f : MenuKit.H(64);
            // 그림(16:9)은 창 높이가 허락하는 만큼 크게, 창 폭은 그림에 맞춤 (화면 폭을 넘으면 폭에 맞춰 그림을 줄임)
            float picH = 1010f - head - bh - 50f, picW = picH * 16f / 9f;
            float w = Mathf.Min(picW + 60f, EdgeW);
            if (picW > w - 60f) { picW = w - 60f; picH = picW * 9f / 16f; }
            float h = head + picH + 20f + bh + 30f;
            var panel = MenuKit.Sheet(modalLayer, string.IsNullOrEmpty(m.Title) ? "이름 없는 장면" : m.Title, new Vector2(w, h), CloseSheet, out sheet, "기록관 보기");
            PictureBox(panel, MemorialStore.Picture(m), new Vector2((w - picW) / 2f, 30f + bh + 20f), new Vector2(picW, picH), "Memorial");
            if (!string.IsNullOrEmpty(m.Source))
                MenuKit.Fit(MenuKit.Label(panel, MenuKit.Escape(m.Source), UIKit.FontSize(MenuKit.Body, TS.Footnote), MenuKit.Text2, new Vector2(40, 30f + bh / 2f), new Vector2(w - 80 - (touch ? 620 : 420), bh)));
            bool isWall = MemorialStore.Wallpaper == m;
            var use = MenuKit.IconButton(panel, Glyph.Check, isWall ? "로비 배경으로 쓰는 중" : "로비 배경으로 쓰기", MenuKit.Kind.Primary, new Vector2(w - 40f, 30f + bh / 2f), new Vector2(touch ? 600 : 400, bh), () =>
            {
                MemorialStore.SetWallpaper(m.Id);
                Toast("로비 배경을 바꿨어요", MenuKit.Accent);
                CloseSheet();
                Rebuild();
            }, new Vector2(1, 0.5f), UIKit.FontSize(MenuKit.Body, TS.Body));
            MenuKit.SetEnabled(use, !isWall);
        }
    }
}
