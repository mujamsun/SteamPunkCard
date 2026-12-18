using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 여정 지도 화면 (정식 여정에서 전투와 전투 사이).
    /// 2026-12-09 증기 계기판 설계안 03 · 07에 맞춰 다시 만듦 (SteamKit):
    /// - 위 줄: 막 · 층, 파티 초상(캐릭터 고리) + 남은 체력, 톱니, [파티 · 장비] · [여정 포기]
    /// - 왼쪽: 가로로 미는 지도. 칸은 종류마다 모양이 다른 메달, 지금 층이 왼쪽 1/3쯤에 오게 자동으로 밀림. 그 아래 진행 띠
    /// - 오른쪽: 고른 칸 하나의 상세 시트 (웨이브별 적 · 약점/내성 딱지 · 보상) + 오른쪽 아래 엄지 자리의 황동 [출발] 버튼
    /// - 이벤트 · 정비소 · 상점은 전체 화면 장면 (그림 왼쪽, 고를 것 오른쪽), 카드 · 전투원 고르기와 장비 획득은 가운데 창
    /// 배치 기준은 1920x1080, 좌하단 원점. 가로로 긴 휴대폰에서는 X0 ~ X1이 무대 밖까지 넓어짐 (MobileUI.EdgeL · EdgeR)
    /// 2026-12-13 터치 화면 글자를 Apple HIG 크기로 (가장 작은 글자 11pt = 30 단위, Fs · UIKit.Pt): 칸을 키우고 (터치 122 · 컴퓨터 100, 물음표 칸은 바탕 · 물음표를 더 크게),
    /// 글이 길어진 창(상점 · 이벤트 선택지 · 카드 고르기 · 칸 상세)은 글자를 줄이는 대신 칸을 높이고 세로로 밀어 보게 함. 컴퓨터 화면은 칸 크기 말고는 그대로
    /// </summary>
    public partial class JourneyMapView : MonoBehaviour
    {
        // ───────── 배치 ─────────
        const float Margin = 60f, HeaderY = 1010f;
        const float PanelTop = 950f, SheetBottom = 40f, SheetGap = 24f;
        const float StartX = 70f;
        static bool Touch => MobileUI.Active;
        // 2026-12-13 글자 크기 (Apple HIG): 컴퓨터는 예전 크기 그대로, 터치는 UIKit의 단계 (가장 작은 글자 Caption2 = 30 단위 = 11pt)
        const UIKit.TypeStyle TCap2 = UIKit.TypeStyle.Caption2, TCap1 = UIKit.TypeStyle.Caption1, TFoot = UIKit.TypeStyle.Footnote, TSub = UIKit.TypeStyle.Subhead,
            TBody = UIKit.TypeStyle.Body, T3 = UIKit.TypeStyle.Title3, T2 = UIKit.TypeStyle.Title2;
        /// <summary>글자 크기: 컴퓨터 = pc (예전 값), 터치 = HIG 단계</summary>
        static int Fs(int pc, UIKit.TypeStyle touch) => UIKit.FontSize(pc, touch);
        // 터치: 위 줄을 높여 버튼 · 두 줄 제목이 들어가게 (104), 진행 띠는 낮추고 그만큼 지도 판을 아래로 늘림
        static float HeaderH => Touch ? 104f : 90f;
        static float PanelBottom => Touch ? 108f : 150f;
        /// <summary>진행 띠: 아래 끝 · 높이 · 띠 안에서 선과 메달의 가운데 높이</summary>
        static float BandBottom => Touch ? 34f : 48f;
        static float BandH => Touch ? 72f : 80f;
        static float BandCy => Touch ? 26f : 40f;
        static float SheetW => MobileUI.PanelW(520f, 0.26f, 640f, 780f);
        // 칸 그림 (2026-12-13 사용자 요청: 여백이 넓으니 칸을 키움). 터치 122 (44pt) · 컴퓨터 100, 보스는 더 크게.
        // 5줄이 지도 판 높이에 들어가야 해서 (줄 간격 터치 144 · 컴퓨터 134) 터치에서는 고리를 칸에 바짝 붙임: 이웃한 줄의 고리끼리 닿지 않는 가장 큰 크기
        static float NodeSize => Touch ? 122f : 100f;
        static float BossSize => Touch ? 160f : 136f;
        /// <summary>갈 수 있는 칸의 가는 고리 · 고른 칸의 굵은 고리 지름 (칸 크기의 몇 배)</summary>
        static float RingK => Touch ? 1.10f : 1.18f;
        static float SelRingK => Touch ? 1.16f : 1.32f;
        /// <summary>갈 수 있는 칸 · 고른 칸 뒤의 빛 크기 (칸 크기의 몇 배)</summary>
        static float GlowK => Touch ? 1.5f : 1.8f;
        static float SelGlowK => Touch ? 1.8f : 2.1f;
        static float LayerStep => Touch ? 264f : 216f;
        static float Layer0X => StartX + (Touch ? 170f : 150f);
        /// <summary>쓸 수 있는 가로 범위 (Rebuild가 정함). PC는 60 ~ 1860, 가로로 긴 휴대폰은 무대 밖까지</summary>
        float X0 = Margin, X1 = 1920f - Margin;
        float MapRight => X1 - SheetW - SheetGap;

        RunState run;
        JourneyMap map;
        readonly System.Random rng = new System.Random();

        RectTransform stage, contentLayer, modalLayer, toastLayer;
        GameObject content, modal, sheet;
        readonly List<RectTransform> pulses = new List<RectTransform>();
        int activeToasts;
        bool abandonArmed, partySheetOpen;

        // 지도
        sealed class NodeUi
        {
            public MapNode Node;
            public RectTransform Root;
            public SteamKit.MedalView Medal;
            public Image Ring, Glow;
            public float Size;
        }
        readonly Dictionary<int, NodeUi> nodeUis = new Dictionary<int, NodeUi>();
        readonly float[] rowY = new float[JourneyMap.Rows];
        ScrollRect mapScroll;
        RectTransform mapBody, bandRt, bandWindow;
        float mapViewW, bandT0, bandT1;
        int selectedId = -1, scrollLayer = -99;

        public static void Open(RunState run)
        {
            var view = new GameObject("JourneyMap").AddComponent<JourneyMapView>();
            view.run = run;
        }

        // ───────────────────────────── 시작 ─────────────────────────────
        void Start()
        {
            BattleView.EnsureEventSystem();
            if (run == null || run.Map == null) { MainMenuView.Open(false); Destroy(gameObject); return; }
            map = run.Map;
            BuildCanvas();
            Rebuild();
            if (run.IsTutorial) JourneyTutorialBegin(); // 여정 튜토리얼 (JourneyMapView.Tutorial)
            Resume();
        }

        /// <summary>처리하지 않은 일이 남아 있으면 이어서: 장비 획득 → 끝내지 않은 이벤트 칸</summary>
        void Resume()
        {
            if (modal != null) return;
            if (run.PromoteLoot()) { OpenLoot(); return; } // 장비가 여러 개면 하나씩 (수상한 거래)
            var cur = map.Current;
            if (cur != null && !map.CurrentCleared && !cur.IsFight) OpenNode(cur);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (partySheetOpen && kb != null && kb.escapeKey.wasPressedThisFrame) ClosePartySheet();
            float s = 1f + 0.07f * Mathf.Sin(Time.unscaledTime * 4f);
            foreach (var rt in pulses)
                if (rt != null) rt.localScale = new Vector3(s, s, 1f);
            UpdateBandWindow();
            guide?.Update(false);
        }

        void BuildCanvas()
        {
            var cgo = new GameObject("JourneyMapCanvas", typeof(RectTransform));
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            cgo.AddComponent<GraphicRaycaster>();
            cgo.transform.SetParent(transform, false);

            var bg = UIKit.Img("Background", cgo.transform, null, SteamKit.Soot);
            UIKit.Stretch(bg.rectTransform);
            MenuKit.Backdrop(cgo.transform, "screen_map", 0.6f); // 낡은 노선도 그림을 어둡게 (2026-12-04, 없으면 단색)

            stage = UIKit.Rect("Stage", cgo.transform);
            stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
            stage.pivot = Vector2.zero;
            stage.sizeDelta = new Vector2(1920, 1080);
            stage.anchoredPosition = new Vector2(-960, -540);
            ScreenWipe.Play(cgo.transform); // 화면이 뜰 때 증기 전환 (2026-12-04). 층은 stage 아래에 생기므로 이 막이 언제나 맨 위

            contentLayer = Layer("Content");
            modalLayer = Layer("Modal");
            toastLayer = Layer("Toast");
        }

        RectTransform Layer(string name)
        {
            var rt = UIKit.Rect(name, stage);
            UIKit.Stretch(rt);
            return rt;
        }

        void Rebuild()
        {
            // 같은 층에서 다시 그릴 때(포기 확인 · 톱니 갱신)는 지도를 밀어 둔 자리를 그대로
            float keep = content != null && mapBody != null ? -mapBody.anchoredPosition.x : -1f;
            if (content != null) Destroy(content);
            pulses.Clear();
            nodeUis.Clear();
            sheet = null;

            // 휴대폰: 화면 양 끝까지 (2026-12-07). 늘어난 폭은 대부분 지도가 가져가고 시트 · 버튼은 오른쪽 끝에 붙음
            X0 = MobileUI.EdgeL;
            X1 = MobileUI.EdgeR;

            var root = UIKit.Rect("Root", contentLayer);
            UIKit.Stretch(root);
            content = root.gameObject;

            var choices = Choices();
            if (!choices.Any(n => n.Id == selectedId)) selectedId = choices.Count > 0 ? choices[0].Id : -1;

            BuildHeader(root);
            BuildMap(root, keep);
            BuildBand(root);
            BuildSheet();
        }

        static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);

        // ───────────────────────────── 위 줄: 막 · 층 · 파티 체력 · 톱니 ─────────────────────────────
        void BuildHeader(RectTransform root)
        {
            float W = X1 - X0, hh = HeaderH, cy = hh / 2f;
            var bar = UIKit.Rect("Header", root);
            UIKit.Place(bar, new Vector2(X0, HeaderY - cy), new Vector2(W, hh), Vector2.zero);

            float titleW = 250f;
            string where = $"{map.Act}막 · " + (map.Current == null ? "출발 전" : $"{map.Floor}층");
            string sub = (map.BossCleared ? "보스 격파" : $"보스까지 {JourneyMap.Layers - map.Floor}층") + $" · {run.BattlesWon}승";
            int cap = UIKit.MinFont;
            if (Touch)
            {
                // 제목 (명조 20pt) + 한 줄 설명 (11pt). 글 길이만큼만 폭을 써서 남는 자리는 파티 칸으로
                var tt = Label(bar, where, UIKit.Pt(T3), new Vector2(0, cy + 16f), new Vector2(340, 72), TextAnchor.MiddleLeft, FontStyle.Bold);
                tt.font = UIKit.TitleFont;
                var st = Label(bar, sub, cap, new Vector2(2, cy - 33f), new Vector2(340, cap + 8), TextAnchor.MiddleLeft, FontStyle.Normal, SteamKit.Ink3);
                titleW = Mathf.Clamp(Mathf.Max(tt.preferredWidth, st.preferredWidth) + 10f, 250f, 340f);
                tt.rectTransform.sizeDelta = new Vector2(titleW, 72);
                st.rectTransform.sizeDelta = new Vector2(titleW, cap + 8);
                FitLine(tt, UIKit.Pt(TSub));
                FitLine(st, cap);
            }
            else
            {
                MenuKit.Label(bar, where, MenuKit.Title, SteamKit.Ink, new Vector2(0, cy + 15), new Vector2(titleW, 46), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Label(bar, sub, 16, SteamKit.Ink3, new Vector2(2, cy - 25), new Vector2(titleW, 24));
            }

            // 오른쪽 끝부터: [여정 포기] [파티 · 장비] 톱니. 터치: 버튼 높이 = 위 줄 높이 (104, 누르는 범위는 122)
            float quitW = Touch ? (run.IsTutorial ? 350f : 290f) : 190f, partyW = Touch ? 270f : 200f, btnH = Touch ? hh : MenuKit.ButtonH;
            int btnF = Fs(20, TSub);
            var quit = MenuKit.Button(bar, run.IsTutorial ? "튜토리얼 나가기" : abandonArmed ? "한 번 더: 포기" : "여정 포기", MenuKit.Kind.Destructive, new Vector2(W, cy), new Vector2(quitW, btnH), () =>
            {
                if (run.IsTutorial) { JourneyTutorialQuit(true); return; } // 튜토리얼은 잃을 것이 없어서 묻지 않고 나감
                if (!abandonArmed) { abandonArmed = true; Rebuild(); return; }
                SaveSelect.Open(modalLayer, run, () => { MainMenuView.Open(false); Destroy(gameObject); }); // 세이브 데이터로 남길 전투원부터
            }, new Vector2(1, 0.5f), btnF);
            TouchFont(quit, TSub, TFoot);
            var party = MenuKit.Button(bar, "파티 · 장비", MenuKit.Kind.Secondary, new Vector2(W - quitW - 16f, cy), new Vector2(partyW, btnH), OpenPartySheet, new Vector2(1, 0.5f), btnF);
            party.name = "PartyButton";
            TouchFont(party, TSub, TFoot);

            float cogR = W - quitW - 16f - partyW - 30f;
            float cogL = CogCount(bar, new Vector2(cogR, cy));

            // 파티: 얼굴(캐릭터마다 다른 고리) + 체력 숫자 · 막대
            float px0 = titleW + 24f, px1 = cogL - 28f;
            int count = run.Party.Count;
            float face = Touch ? 58f : 52f;
            float slot = Mathf.Min((px1 - px0) / Mathf.Max(1, count), Touch ? 320f : 240f);
            // 터치에서 칸이 좁으면 (16:9 화면: 글자가 커져 "★ 230/230"이 얼굴 옆 한 줄에 안 들어감) 체력을 두 줄로 쌓고 막대는 칸 아래에
            bool stacked = Touch && slot < face * 1.28f + 196f;
            if (stacked) face = 50f;
            int hpF = Fs(16, TCap1);
            for (int i = 0; i < count; i++)
            {
                var ch = run.Party[i];
                float x = px0 + i * slot;
                bool excluded = run.IsExcluded(ch);
                int hp = run.StartHp(ch), max = run.MaxHpOf(ch);
                float ratio = max > 0 && !excluded ? (float)hp / max : 0f;
                bool leader = ch.Id == run.LeaderId;
                string hpNow = ratio <= 0.25f ? $"<color={SteamKit.SignalHex}>{hp}</color>" : hp.ToString();
                if (stacked)
                {
                    float ring = face * 1.28f, fy = cy + 8f;
                    Face(bar, ch, face, new Vector2(x + ring / 2f, fy), excluded);
                    if (leader) // 리더 표시는 얼굴 왼쪽 위의 작은 별 (숫자 옆에 둘 자리가 없음)
                    {
                        var dot = UIKit.Img("LeaderDot", bar, UIKit.Circle, SteamKit.Soot);
                        UIKit.Place(dot.rectTransform, new Vector2(x + 13f, fy + ring / 2f - 12f), new Vector2(36, 36));
                        var star = UIKit.Label("Leader", dot.transform, "★", cap, SteamKit.BrassHi);
                        UIKit.Place(star.rectTransform, new Vector2(18, 18), new Vector2(40, cap + 8));
                    }
                    float sx = x + ring + 8f, sw = Mathf.Max(56f, slot - ring - 20f);
                    if (excluded)
                        Label(bar, $"<color={SteamKit.SignalHex}>전투\n불능</color>", cap, new Vector2(sx, fy), new Vector2(sw, cap * 2 + 14), TextAnchor.MiddleLeft, FontStyle.Bold);
                    else
                    {
                        FitLine(Label(bar, hpNow, hpF, new Vector2(sx, fy + 17f), new Vector2(sw, hpF + 8), TextAnchor.MiddleLeft, FontStyle.Bold), cap);
                        Label(bar, $"/{max}", cap, new Vector2(sx, fy - 17f), new Vector2(sw, cap + 8), TextAnchor.MiddleLeft, FontStyle.Normal, SteamKit.Ink3).horizontalOverflow = HorizontalWrapMode.Overflow;
                    }
                    HpBar(bar, new Vector2(x, 9f), slot - 14f, ratio);
                    continue;
                }
                Face(bar, ch, face, new Vector2(x + face * 0.64f, cy), excluded);
                float tx = x + face * 1.28f + 10f, tw = Mathf.Max(60f, slot - face * 1.28f - 26f);
                string lead = leader ? $"<color={SteamKit.BrassHex}>★</color> " : "";
                string text = excluded ? $"<color={SteamKit.SignalHex}>전투 불능</color>" : $"{lead}{hpNow}<color={SteamKit.Ink3Hex}>/{max}</color>";
                var t = Label(bar, text, hpF, new Vector2(tx, cy + (Touch ? 14 : 12)), new Vector2(tw, hpF + 8), TextAnchor.MiddleLeft, FontStyle.Bold);
                FitLine(t, Touch ? cap : 12);
                HpBar(bar, new Vector2(tx, cy - (Touch ? 18 : 14)), Mathf.Min(tw, Touch ? 170f : 124f), ratio);
            }
        }

        /// <summary>톱니 아이콘 + 숫자 (오른쪽 가운데 기준, 2026-12-18 낱말 "톱니"는 아이콘으로). 그린 것의 왼쪽 끝 x를 돌려줌</summary>
        float CogCount(Transform parent, Vector2 rightCenter)
        {
            int cf = Fs(24, TFoot);
            var num = UIKit.Label("Label", parent, run.Cogs.ToString(), cf, SteamKit.BrassHi, TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.Place(num.rectTransform, rightCenter, new Vector2(Touch ? 320 : 240, cf + 10), new Vector2(1, 0.5f));
            float w = num.preferredWidth, icon = Mathf.Round(cf * 1.7f);
            var cog = UIKit.Img("CogIcon", parent, SteamIcons.Get(Glyph.Cog), SteamKit.Brass);
            UIKit.Place(cog.rectTransform, rightCenter - new Vector2(w + 10f, 0), new Vector2(icon, icon), new Vector2(1, 0.5f));
            return rightCenter.x - w - 10f - icon;
        }

        /// <summary>동그란 얼굴 + 캐릭터 고리 (고리 모양이 캐릭터마다 다름, SteamKit.PortraitRing). center = 부모 좌하단 기준. 고리는 얼굴보다 1.28배 큼</summary>
        static RectTransform Face(Transform parent, CharacterDef ch, float size, Vector2 center, bool dimmed = false)
        {
            var face = CharacterArt.Portrait(parent, ch, size);
            UIKit.Place(face, center, new Vector2(size, size));
            if (dimmed) foreach (var g in face.GetComponentsInChildren<Graphic>()) g.color *= new Color(0.45f, 0.45f, 0.5f, 1f);
            SteamKit.PortraitRing(face, ch.Id, dimmed ? SteamKit.Ink3 : Color.Lerp(UIKit.Hex(ch.Rgb), SteamKit.BrassHi, 0.3f));
            return face;
        }

        static void HpBar(Transform parent, Vector2 leftCenter, float width, float ratio)
        {
            var barBg = UIKit.Img("HpBg", parent, UIKit.RoundRectSmall, SteamKit.Track, true);
            UIKit.Place(barBg.rectTransform, leftCenter, new Vector2(width, 10), new Vector2(0, 0.5f));
            if (ratio <= 0f) return;
            var fill = UIKit.Img("HpFill", parent, UIKit.RoundRectSmall, ratio > 0.5f ? UIKit.Hex(0x5BAA6A) : ratio > 0.25f ? MenuKit.Warn : SteamKit.Signal, true);
            UIKit.Place(fill.rectTransform, leftCenter, new Vector2(Mathf.Max(10f, width * ratio), 10), new Vector2(0, 0.5f));
        }

        // ───────────────────────────── 창: 파티 · 장비 ─────────────────────────────
        /// <summary>전투원마다 체력 · 모은 카드 · 장비 3칸. 지도 화면 위 줄의 [파티 · 장비]로 엶</summary>
        void OpenPartySheet()
        {
            if (modal != null) return;
            abandonArmed = false;
            if (Touch) { OpenPartySheetTouch(); return; }
            const float W = 1160f, RowH = 168f;
            float H = 110f + run.Party.Count * RowH + 70f;
            var panel = MenuKit.Sheet(modalLayer, "파티 · 장비", new Vector2(W, H), ClosePartySheet, out modal);
            partySheetOpen = true;

            MenuKit.Label(panel, DeckLine(), MenuKit.Caption, MenuKit.Text2, new Vector2(40, 40), new Vector2(W - 80, 24));

            for (int i = 0; i < run.Party.Count; i++)
            {
                var ch = run.Party[i];
                float top = H - 110f - i * RowH;
                bool excluded = run.IsExcluded(ch);
                int hp = run.StartHp(ch), max = run.MaxHpOf(ch);
                string hex = ColorUtility.ToHtmlStringRGB(UIKit.Hex(ch.Rgb));
                string star = ch.Id == run.LeaderId ? $"  <size={MenuKit.Caption}><color={MenuKit.AccentHex}>★ 리더</color></size>" : "";
                Face(panel, ch, 50, new Vector2(40 + 32, top - 32), excluded);
                MenuKit.Label(panel, excluded ? $"<color={MenuKit.Text3Hex}>{ch.Name}</color>" : $"<color=#{hex}>{ch.Name}</color>{star}", MenuKit.Headline, MenuKit.Text,
                    new Vector2(118, top - 18), new Vector2(360, 34), TextAnchor.MiddleLeft, FontStyle.Bold);

                int owned = 0, total = 0, epi = 0;
                foreach (var d in ch.Cards)
                {
                    if (!run.InCardPool(ch, d)) continue;
                    owned += run.OwnedCount(d);
                    total += d.Copies;
                    if (d.CanEpiphany && run.EpiState(d).Epiphany) epi++;
                }
                MenuKit.LeadIcon(MenuKit.Label(panel, $"{owned}/{total} · 강화 {epi}종", MenuKit.Caption, MenuKit.Text2, new Vector2(118, top - 46), new Vector2(360, 22)), Glyph.Cards, MenuKit.Accent, 1.8f); // 작은 글자 줄이라 아이콘을 더 키움
                MenuKit.WordIcon(MenuKit.Label(panel, excluded ? $"<color={SteamKit.SignalHex}>전투 불능 · 파티에서 제외</color>" : $"체력 {hp}/{max}", MenuKit.Body, MenuKit.Text,
                    new Vector2(W - 40, top - 18), new Vector2(360, 30), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f)), "체력", SteamIcons.Hp, MenuKit.HpTint);
                HpBar(panel, new Vector2(W - 40 - 360, top - 46), 360f, max > 0 && !excluded ? (float)hp / max : 0f);

                var equips = run.EquipsOf(ch.Id);
                float slotW = (W - 80f - (Equipment.Slots - 1) * 12f) / Equipment.Slots;
                for (int s = 0; s < Equipment.Slots; s++)
                {
                    bool filled = s < equips.Count;
                    // 장비 칸은 같은 종류라 같은 테두리 (찬 칸은 황동 선, 빈 칸은 흐린 선)
                    var slot = SteamKit.Frame("Slot", panel, SteamKit.PanelLook("장비 칸"), filled ? MenuKit.Surface3 : MenuKit.Surface2,
                        filled ? A(SteamKit.Brass, 0.8f) : A(SteamKit.Ink3, 0.3f));
                    UIKit.Place(slot.rectTransform, new Vector2(40 + s * (slotW + 12f), top - 74), new Vector2(slotW, 68), new Vector2(0, 1));
                    string text = filled
                        ? $"<b>{equips[s].Name}</b>\n<size={MenuKit.Caption}><color={MenuKit.Text2Hex}>{run.EquipText(equips[s], brief: true)}</color></size>"
                        : $"<size={MenuKit.Caption}><color={MenuKit.Text3Hex}>빈 장비 칸</color></size>";
                    var t = UIKit.Label("Text", slot.transform, text, 18, MenuKit.Text, TextAnchor.MiddleLeft);
                    UIKit.Stretch(t.rectTransform, 4);
                    t.rectTransform.offsetMin = new Vector2(20, 2);
                    t.horizontalOverflow = HorizontalWrapMode.Overflow;
                }
            }
        }

        /// <summary>파티 창 아래 한 줄: 덱 장수 · 평균 코스트 · 파티 효과 장비 안내</summary>
        string DeckLine()
        {
            int cards = 0;
            float cost = 0f;
            foreach (var ch in run.ActiveParty())
                foreach (var d in ch.Cards)
                {
                    if (!run.InCardPool(ch, d)) continue;
                    int n = run.OwnedCount(d);
                    cards += n;
                    cost += n * d.Cost;
                }
            return $"덱 {cards}장 · 평균 코스트 {(cards > 0 ? cost / cards : 0f):0.0} · 파티 효과 장비는 착용자가 전투에서 쓰러지면 끊겨요";
        }

        /// <summary>
        /// 터치용 파티 · 장비 창 (2026-12-13): 글자가 11pt 이상이라 장비 설명이 한 줄에 안 들어감 →
        /// 전투원 한 줄을 [얼굴 · 이름 · 체력 · 카드] | [장비 3칸 (이름 + 설명 두 줄)]으로 나란히 놓고 창을 넓힘
        /// </summary>
        void OpenPartySheetTouch()
        {
            float W = MobileUI.PanelW(1700f, 0.92f, 1700f, 2700f); // 2026-12-13 반응형
            const float RowH = 152f, SlotH = 138f, LeftW = 460f, TopH = 134f, FootH = 64f;
            float H = TopH + run.Party.Count * RowH + FootH;
            var panel = MenuKit.Sheet(modalLayer, "파티 · 장비", new Vector2(W, H), ClosePartySheet, out modal);
            partySheetOpen = true;
            int cap = UIKit.MinFont, nameF = UIKit.Pt(TSub), hpF = UIKit.Pt(TCap1);

            FitLine(Label(panel, DeckLine(), cap, new Vector2(40, 40), new Vector2(W - 80, cap + 8), TextAnchor.MiddleLeft, FontStyle.Normal, MenuKit.Text2), cap);

            float tx = 40f + 80f + 14f, tw = 40f + LeftW - tx - 12f;
            float slotX = 40f + LeftW + 20f, slotW = (W - 40f - slotX - (Equipment.Slots - 1) * 12f) / Equipment.Slots;
            for (int i = 0; i < run.Party.Count; i++)
            {
                var ch = run.Party[i];
                float top = H - TopH - i * RowH;
                bool excluded = run.IsExcluded(ch);
                int hp = run.StartHp(ch), max = run.MaxHpOf(ch);
                bool leader = ch.Id == run.LeaderId;
                Face(panel, ch, 62, new Vector2(40 + 40, top - 60), excluded);

                // 이름 (+ ★ 리더) / 체력 + 막대 / 카드
                string hex = ColorUtility.ToHtmlStringRGB(UIKit.Hex(ch.Rgb));
                float leadW = leader ? 104f : 0f;
                var name = Label(panel, excluded ? $"<color={MenuKit.Text3Hex}>{ch.Name}</color>" : $"<color=#{hex}>{ch.Name}</color>", nameF,
                    new Vector2(tx, top - 24), new Vector2(tw - leadW, 48), TextAnchor.MiddleLeft, FontStyle.Bold, MenuKit.Text);
                float nameW = Mathf.Min(name.preferredWidth, tw - leadW);
                FitLine(name, hpF);
                if (leader)
                    Label(panel, "★ 리더", cap, new Vector2(tx + nameW + 12f, top - 26), new Vector2(leadW + 16f, cap + 8), TextAnchor.MiddleLeft, FontStyle.Normal, MenuKit.Accent);
                FitLine(MenuKit.WordIcon(Label(panel, excluded ? $"<color={SteamKit.SignalHex}>전투 불능 · 파티에서 제외</color>" : $"체력 {hp}/{max}", hpF,
                    new Vector2(tx, top - 68), new Vector2(tw, hpF + 8), TextAnchor.MiddleLeft, FontStyle.Normal, MenuKit.Text), "체력", SteamIcons.Hp, MenuKit.HpTint), cap);
                HpBar(panel, new Vector2(tx, top - 95), tw, max > 0 && !excluded ? (float)hp / max : 0f);

                int owned = 0, total = 0, epi = 0;
                foreach (var d in ch.Cards)
                {
                    if (!run.InCardPool(ch, d)) continue;
                    owned += run.OwnedCount(d);
                    total += d.Copies;
                    if (d.CanEpiphany && run.EpiState(d).Epiphany) epi++;
                }
                var cardsT = Label(panel, $"{owned}/{total} · 강화 {epi}종", cap, new Vector2(tx, top - 119), new Vector2(tw, cap + 8), TextAnchor.MiddleLeft, FontStyle.Normal, MenuKit.Text2);
                MenuKit.LeadIcon(cardsT, Glyph.Cards, MenuKit.Accent);
                FitLine(cardsT, cap);

                var equips = run.EquipsOf(ch.Id);
                for (int s = 0; s < Equipment.Slots; s++)
                {
                    bool filled = s < equips.Count;
                    var slot = SteamKit.Frame("Slot", panel, SteamKit.PanelLook("장비 칸"), filled ? MenuKit.Surface3 : MenuKit.Surface2,
                        filled ? A(SteamKit.Brass, 0.8f) : A(SteamKit.Ink3, 0.3f));
                    UIKit.Place(slot.rectTransform, new Vector2(slotX + s * (slotW + 12f), top), new Vector2(slotW, SlotH), new Vector2(0, 1));
                    float iw = slotW - 40f;
                    if (!filled)
                    {
                        var none = UIKit.Label("Text", slot.transform, "빈 장비 칸", cap, MenuKit.Text3, TextAnchor.MiddleLeft);
                        UIKit.Place(none.rectTransform, new Vector2(20, SlotH / 2f), new Vector2(iw, cap + 8), new Vector2(0, 0.5f));
                        continue;
                    }
                    var en = UIKit.Label("Name", slot.transform, equips[s].Name, hpF, MenuKit.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
                    UIKit.Place(en.rectTransform, new Vector2(20, SlotH - 10f), new Vector2(iw, hpF + 8), new Vector2(0, 1));
                    FitLine(en, cap);
                    var et = UIKit.Label("Effect", slot.transform, run.EquipText(equips[s], brief: true), cap, MenuKit.Text2, TextAnchor.UpperLeft);
                    UIKit.Place(et.rectTransform, new Vector2(20, SlotH - 10f - (hpF + 8) - 2f), new Vector2(iw, 74), new Vector2(0, 1));
                    FitLine(et, cap); // 두 줄까지 (더 길면 잘림: 전체 설명은 장비 도감 · 획득 창에)
                }
            }
        }

        void ClosePartySheet()
        {
            if (!partySheetOpen) return;
            partySheetOpen = false;
            CloseModal();
        }

        // ───────────────────────────── 왼쪽: 가로로 미는 지도 ─────────────────────────────
        static float LayerX(int layer) => Layer0X + layer * LayerStep;
        Vector2 NodePos(MapNode n) => new Vector2(LayerX(n.Layer), rowY[Mathf.Clamp(n.Row, 0, rowY.Length - 1)]);
        static float SizeOf(MapNode n) => n.Kind == NodeKind.Boss ? BossSize : NodeSize;

        void BuildMap(RectTransform root, float keepScroll)
        {
            float pw = MapRight - X0, ph = PanelTop - PanelBottom;
            var panel = SteamKit.Frame("MapPanel", root, SteamKit.PanelLook("여정 지도"), A(SteamKit.Soot, 0.66f), A(SteamKit.Brass, 0.8f));
            UIKit.Place(panel.rectTransform, new Vector2(X0, PanelBottom), new Vector2(pw, ph), Vector2.zero);
            float legendH = Touch ? 52f : 54f;
            BuildLegend(panel.rectTransform, pw, legendH);

            // 15층을 한 화면에 다 넣지 않고 지금 층 근처만 보이게: 가로로 끌거나 휠로 밂
            float vw = pw - 20f, vh = ph - legendH - 20f;
            var view = UIKit.Rect("MapView", panel.transform);
            UIKit.Place(view, new Vector2(10f, legendH + 10f), new Vector2(vw, vh), Vector2.zero);
            view.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(40, 0); // 양 끝은 부드럽게 사라짐 = 더 있다는 표시
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);       // 빈 곳에서도 끌기 · 휠을 받게
            var body = UIKit.Rect("Body", view);
            body.anchorMin = new Vector2(0, 0);
            body.anchorMax = new Vector2(0, 1);
            body.pivot = new Vector2(0, 0);
            float contentW = Mathf.Max(vw, LayerX(JourneyMap.Layers - 1) + BossSize * 0.5f + 80f);
            body.sizeDelta = new Vector2(contentW, 0);
            mapScroll = view.gameObject.AddComponent<ScrollRect>();
            mapScroll.content = body;
            mapScroll.viewport = view;
            mapScroll.horizontal = true;
            mapScroll.vertical = false;
            mapScroll.movementType = ScrollRect.MovementType.Clamped;
            mapScroll.scrollSensitivity = -36f; // 휠을 아래로 굴리면 다음 층 쪽으로
            mapBody = body;
            mapViewW = vw;

            // 줄 높이: 위는 층 번호, 칸 위아래로 고리 · "현재 위치" 딱지가 들어갈 자리를 두고 5줄을 고르게
            int layerF = Fs(16, TCap2), tagF = Fs(16, TCap2);
            float labelH = Touch ? layerF + 6f : 26f, tagH = tagF + 8f, ringR = NodeSize * SelRingK * 0.5f;
            float yLow = 8f + ringR, yHigh = vh - labelH - 8f - tagH - 6f - NodeSize * 0.5f;
            if (Touch) // 터치: 칸이 커서 딱지 자리를 따로 두지 않음 (맨 윗줄에서는 딱지를 칸 아래에 붙임). 맨 위 · 맨 아래 줄은 고른 칸의 고리가 닿는 곳까지
            {
                yLow = ringR + 6f;
                yHigh = vh - labelH - 8f - ringR;
            }
            for (int r = 0; r < rowY.Length; r++) rowY[r] = Mathf.Lerp(yLow, yHigh, r / (float)(rowY.Length - 1));

            var reachable = Choices();
            var cur = map.Current;
            int curLayer = cur != null ? cur.Layer : -1;
            // 지금 자리에서 앞으로 갈 수 있는 칸 (다른 갈래라 이제 못 가는 칸은 흐리게)
            var ahead = new HashSet<int>();
            if (cur == null) foreach (var n in map.Nodes) ahead.Add(n.Id);
            else
            {
                var queue = new Queue<MapNode>();
                queue.Enqueue(cur);
                while (queue.Count > 0)
                    foreach (var id in queue.Dequeue().Next)
                        if (ahead.Add(id)) queue.Enqueue(map.Node(id));
            }

            for (int l = 0; l < JourneyMap.Layers; l++)
                Label(body, l == JourneyMap.Layers - 1 ? $"{l + 1}층 · 보스" : $"{l + 1}층", layerF, new Vector2(LayerX(l), vh - labelH / 2f - 2f), new Vector2(LayerStep - 12f, labelH),
                    TextAnchor.MiddleCenter, l == curLayer ? FontStyle.Bold : FontStyle.Normal, l == curLayer ? SteamKit.BrassHi : SteamKit.Ink3, new Vector2(0.5f, 0.5f));

            Color walkedC = A(SteamKit.BrassHi, 0.95f), openC = A(SteamKit.Ink, 0.62f), aheadC = A(SteamKit.Ink, 0.22f), deadC = A(SteamKit.Ink, 0.06f);
            float Reach(MapNode n) => SizeOf(n) * (n == cur || reachable.Contains(n) ? SelRingK * 0.5f : 0.5f) + 5f; // 선은 칸(고리) 바깥에서 끝남

            // 출발점
            var startPos = new Vector2(StartX, rowY[rowY.Length / 2]);
            foreach (var n in map.LayerNodes(0))
                Rail(body, startPos, 22f, NodePos(n), Reach(n), n.Visited ? walkedC : cur == null ? openC : deadC, n.Visited ? 4f : 3f, n.Visited);
            if (cur == null)
            {
                var sg = UIKit.Img("StartGlow", body, UIKit.Glow, A(SteamKit.BrassHi, 0.5f));
                UIKit.Place(sg.rectTransform, startPos, new Vector2(70, 70));
                pulses.Add(sg.rectTransform);
            }
            var startDot = UIKit.Img("Start", body, UIKit.Circle, cur == null ? SteamKit.BrassHi : SteamKit.Track);
            UIKit.Place(startDot.rectTransform, startPos, new Vector2(30, 30));
            Label(body, "출발", layerF, startPos + new Vector2(0, -(26f + layerF / 2f)), new Vector2(100, layerF + 8), TextAnchor.MiddleCenter, FontStyle.Normal,
                cur == null ? SteamKit.BrassHi : SteamKit.Ink3, new Vector2(0.5f, 0.5f));

            // 선
            foreach (var n in map.Nodes)
                foreach (var id in n.Next)
                {
                    var t = map.Node(id);
                    bool walked = n.Visited && t.Visited;
                    bool open = n == cur && reachable.Contains(t);
                    bool alive = (cur == null || n == cur || ahead.Contains(n.Id)) && ahead.Contains(t.Id);
                    Rail(body, NodePos(n), Reach(n), NodePos(t), Reach(t), walked ? walkedC : open ? openC : alive ? aheadC : deadC, walked ? 4f : open ? 3f : 2.5f, walked);
                }

            // 갈 수 있는 칸의 은은한 빛 (칸보다 먼저 그려서 이웃 칸을 덮지 않게)
            foreach (var n in reachable)
            {
                var glow = UIKit.Img("Glow", body, UIKit.Glow, A(SteamKit.BrassHi, 0.3f));
                UIKit.Place(glow.rectTransform, NodePos(n), Vector2.one * SizeOf(n) * GlowK);
                pulses.Add(glow.rectTransform);
                nodeUis[n.Id] = new NodeUi { Node = n, Glow = glow, Size = SizeOf(n) };
            }

            // 칸
            foreach (var n in map.Nodes)
            {
                var pos = NodePos(n);
                bool isCur = n == cur, can = reachable.Contains(n);
                bool dead = !n.Visited && !ahead.Contains(n.Id); // 지나쳤거나 다른 갈래라 이제 갈 수 없는 칸
                float size = SizeOf(n);
                // 누르는 범위: 칸 종류와 상관없이 칸 그림(네모) + 둘레. 터치 142 (이웃한 줄과 겹치지 않는 가장 큰 크기, 44pt = 122 이상)
                float hitPad = can ? (Touch ? 20f : 8f) : 0f;
                var holder = UIKit.Rect("Node", body);
                UIKit.Place(holder, pos, new Vector2(size + hitPad, size + hitPad));
                if (!nodeUis.TryGetValue(n.Id, out var ui)) ui = new NodeUi { Node = n, Size = size };
                ui.Root = holder;
                if (can)
                {
                    ui.Ring = UIKit.Img("Ring", holder, UIKit.RingThin, SteamKit.BrassHi);
                    ui.Ring.rectTransform.sizeDelta = Vector2.one * size * RingK;
                }
                var mv = ui.Medal = NodeMedalOf(holder, n.Kind, n.WithShop, size);
                Color enamel = SteamKit.EnamelOf(n.Kind);
                if (dead)
                {
                    mv.Group.alpha = 0.2f;
                    mv.Plate.color = Color.Lerp(SteamKit.Soot, enamel, 0.3f);
                }
                else if (n.Visited && !isCur) // 지나온 칸: 어둡게
                {
                    mv.Group.alpha = 0.62f;
                    mv.Plate.color = Color.Lerp(SteamKit.Soot, enamel, 0.3f);
                    mv.Rim.color = SteamKit.Brass;
                }
                else if (!can && !isCur) // 아직 먼 칸: 멀수록 살짝 흐리게
                {
                    int far = n.Layer - curLayer - 1;
                    mv.Group.alpha = far <= 1 ? 0.9f : far == 2 ? 0.8f : 0.7f;
                }

                if (can) // 누르면 오른쪽 시트에 상세, 고른 칸을 한 번 더 누르면 출발 (2026-12-07 사용자 요청: 지도에서 직접 출발)
                {
                    var hit = holder.gameObject.AddComponent<Image>();
                    hit.color = new Color(0, 0, 0, 0);
                    var nodeBtn = holder.gameObject.AddComponent<Button>();
                    nodeBtn.targetGraphic = mv.Plate;
                    nodeBtn.navigation = new Navigation { mode = Navigation.Mode.None };
                    var nc = nodeBtn.colors;
                    nc.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
                    nc.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
                    nodeBtn.colors = nc;
                    var dest = n;
                    nodeBtn.onClick.AddListener(() => { Deselect(); OnNodeTap(dest); });
                }
                nodeUis[n.Id] = ui;
            }

            if (cur != null) // 지금 있는 칸: 칸 위에 황동 딱지
            {
                var chip = SteamKit.Chip(body, "현재 위치", SteamKit.Brass, SteamKit.OnBrass, tagF, out _);
                float up = SizeOf(cur) * (cur.Kind == NodeKind.Boss ? 0.5f : 0.47f) + tagH / 2f + 2f;
                if (Touch)
                {
                    // 터치: 줄 간격이 빠듯해서 딱지를 칸 위쪽 테에 살짝 걸침. 맨 윗줄이라 층 번호에 닿으면 칸 아래에 붙임
                    up = SizeOf(cur) * (cur.Kind == NodeKind.Boss ? 0.46f : 0.40f) + tagH / 2f;
                    if (NodePos(cur).y + up + tagH / 2f > vh - labelH - 4f) up = -up;
                }
                UIKit.Place(chip, NodePos(cur) + new Vector2(0, up), chip.sizeDelta);
            }

            ApplyNodeStates();

            // 지금 층이 왼쪽 1/3쯤에 오게
            float max = Mathf.Max(0f, contentW - vw);
            float want = cur == null ? 0f : LayerX(cur.Layer) - vw / 3f;
            float sx = keepScroll >= 0f && curLayer == scrollLayer ? keepScroll : want;
            body.anchoredPosition = new Vector2(-Mathf.Clamp(sx, 0f, max), 0f);
            scrollLayer = curLayer;
        }

        /// <summary>칸 메달 (SteamKit.NodeMedal). 정비소 + 상점 칸은 너트 메달 안에 공구와 천칭을 나란히 새김 (예전에는 렌치 아래에 "+상점" 글자)</summary>
        static SteamKit.MedalView NodeMedalOf(Transform parent, NodeKind kind, bool withShop, float size)
        {
            var mv = SteamKit.NodeMedal(parent, kind, size);
            if (kind == NodeKind.Event)
            {
                // 물음표(이벤트) 칸: 물결 테두리는 골이 파여 있어 같은 크기의 다른 메달보다 작아 보임 (2026-12-13 사용자 요청: 물음표 칸을 키움)
                // → 바탕을 1.06배로 (봉우리가 칸 네모에 닿는 크기), 물음표는 1.14배로
                foreach (var part in new[] { mv.Shadow, mv.Plate, mv.Rim })
                    if (part != null) part.rectTransform.localScale = Vector3.one * 1.06f;
                foreach (var part in new[] { mv.GlyphShadow, mv.Glyph })
                    if (part != null) part.rectTransform.localScale = Vector3.one * 1.14f;
            }
            if (!withShop || mv.Glyph == null) return mv;
            mv.Glyph.enabled = false;
            mv.GlyphShadow.enabled = false;
            float g = size * 0.30f, dx = size * 0.165f;
            void Pair(Sprite sp, float x)
            {
                var shade = UIKit.Img("GlyphShadow2", mv.Root, sp, new Color(0, 0, 0, 0.6f));
                shade.rectTransform.sizeDelta = new Vector2(g, g);
                shade.rectTransform.anchoredPosition = new Vector2(x + size * 0.012f, -size * 0.02f);
                var pic = UIKit.Img("Glyph2", mv.Root, sp, SteamKit.Ink);
                pic.rectTransform.sizeDelta = new Vector2(g, g);
                pic.rectTransform.anchoredPosition = new Vector2(x, 0f);
            }
            Pair(SteamIcons.Get(Glyph.Tools), -dx);
            Pair(SteamIcons.Get(Glyph.Scales), dx);
            return mv;
        }

        /// <summary>갈 수 있는 칸 = 가는 황동 고리 + 은은한 빛, 고른 칸 = 더 크고 굵은 고리 + 밝은 빛</summary>
        void ApplyNodeStates()
        {
            foreach (var ui in nodeUis.Values)
            {
                if (ui.Ring == null) continue;
                bool sel = ui.Node.Id == selectedId;
                ui.Ring.sprite = sel ? UIKit.Ring : UIKit.RingThin;
                ui.Ring.rectTransform.sizeDelta = Vector2.one * ui.Size * (sel ? SelRingK : RingK);
                if (ui.Glow != null)
                {
                    ui.Glow.color = A(SteamKit.BrassHi, sel ? 0.6f : 0.28f);
                    ui.Glow.rectTransform.sizeDelta = Vector2.one * ui.Size * (sel ? SelGlowK : GlowK);
                }
                ui.Medal.Root.localScale = Vector3.one * (sel ? 1.06f : 1f);
            }
        }

        void OnNodeTap(MapNode n)
        {
            if (modal != null) return;
            if (n.Id == selectedId) { Depart(n); return; }
            selectedId = n.Id;
            ApplyNodeStates();
            BuildSheet();
        }

        /// <summary>범례: 지도와 같은 메달 + 이름. 지도 판 맨 아래 줄 (지도를 밀어도 그대로)</summary>
        void BuildLegend(RectTransform panel, float pw, float h)
        {
            var sep = UIKit.Img("LegendLine", panel, null, A(SteamKit.Brass, 0.28f));
            UIKit.Place(sep.rectTransform, new Vector2(18, h + 6f), new Vector2(pw - 36f, 1.5f), Vector2.zero);
            int font = Fs(16, TCap2);
            float m = Touch ? 40f : 38f, x = 26f, cy = h / 2f + 6f, gap = 26f;
            // brief = 터치에서 7개가 한 줄에 안 들어갈 때(16:9 화면)만 쓰는 짧은 이름. 두 줄로 하면 그만큼 지도의 칸이 작아져서 이름을 줄임
            var entries = new List<(NodeKind kind, bool shop, string name, string brief)>
            {
                (NodeKind.Battle, false, KindName(NodeKind.Battle), "전투"), (NodeKind.Elite, false, KindName(NodeKind.Elite), "정예 (장비)"), (NodeKind.Event, false, KindName(NodeKind.Event), null),
                (NodeKind.Workshop, false, KindName(NodeKind.Workshop), null), (NodeKind.Shop, false, KindName(NodeKind.Shop), null), (NodeKind.Workshop, true, "정비소 + 상점", "정비 + 상점"), (NodeKind.Boss, false, KindName(NodeKind.Boss), null),
            };
            var names = new List<Text>();
            foreach (var e in entries)
                names.Add(Label(panel, e.name, font, new Vector2(x, cy), new Vector2(360, font + 8), TextAnchor.MiddleLeft, FontStyle.Normal, SteamKit.Ink2));
            if (Touch)
            {
                float avail = pw - 2f * x;
                float Need() => names.Sum(t => m + 8f + t.preferredWidth);
                if (Need() + (names.Count - 1) * 14f > avail)
                    for (int i = 0; i < names.Count; i++)
                        if (entries[i].brief != null) names[i].text = entries[i].brief;
                gap = Mathf.Clamp((avail - Need()) / (names.Count - 1), 6f, 26f);
            }
            for (int i = 0; i < entries.Count; i++)
            {
                var mv = NodeMedalOf(panel, entries[i].kind, entries[i].shop, m);
                UIKit.Place(mv.Root, new Vector2(x + m / 2f, cy), new Vector2(m, m));
                float w = names[i].preferredWidth;
                UIKit.Place(names[i].rectTransform, new Vector2(x + m + 8f, cy), new Vector2(w + 4f, font + 8), new Vector2(0, 0.5f));
                x += m + 8f + w + gap;
            }
            float room = pw - 26f - x;
            string hint = MobileUI.Pick("끌거나 휠을 굴려 앞뒤 층 보기", "끌어서 앞뒤 층 보기");
            var ht = Label(panel, hint, font, new Vector2(pw - 26f, cy), new Vector2(Mathf.Max(10f, room), font + 8), TextAnchor.MiddleRight, FontStyle.Normal, SteamKit.Ink3, new Vector2(1, 0.5f));
            if (ht.preferredWidth > room) Destroy(ht.gameObject); // 자리가 없으면 안내는 뺌
        }

        /// <summary>지금 갈 수 있는 칸을 지도의 위쪽 줄부터. 처음에는 맨 위 칸이 골라져 있음</summary>
        List<MapNode> Choices() => map.Reachable().OrderByDescending(n => n.Row).ToList();

        static string KindName(NodeKind k)
        {
            switch (k)
            {
                case NodeKind.Battle: return "일반 전투";
                case NodeKind.Elite: return "정예 전투 (장비)";
                case NodeKind.Event: return "이벤트";
                case NodeKind.Workshop: return "정비소";
                case NodeKind.Shop: return "상점";
                default: return "보스";
            }
        }

        static string DamageName(DamageType t)
        {
            switch (t)
            {
                case DamageType.Slash: return "참격";
                case DamageType.Burn: return "소각";
                case DamageType.Pierce: return "관통";
                case DamageType.Blunt: return "타격";
                default: return "";
            }
        }

        // ───────────────────────────── 지도 아래: 진행 띠 ─────────────────────────────
        float BandP(float layers) => bandT0 + (bandT1 - bandT0) * Mathf.Clamp(layers, 0f, JourneyMap.Layers) / JourneyMap.Layers;

        /// <summary>출발(왼쪽 끝) ~ 보스(오른쪽 끝). 지나온 만큼 황동으로 차고, 모든 길이 만나는 정비소와 보스 자리에 메달. 옅은 칸 = 지금 지도에 보이는 구간, 누르면 그 층으로</summary>
        void BuildBand(RectTransform root)
        {
            // 터치: 띠를 낮춤 (72). 선 · 메달은 아래쪽 (BandCy), 지금 층 화살표는 그 위
            float W = MapRight - X0, cy = BandCy;
            var band = UIKit.Rect("Band", root);
            UIKit.Place(band, new Vector2(X0, BandBottom), new Vector2(W, BandH), Vector2.zero);
            bandRt = band;
            int font = Fs(16, TCap2);
            Label(band, "진행", font, new Vector2(4, cy), new Vector2(Touch ? 80 : 70, font + 8), TextAnchor.MiddleLeft, FontStyle.Normal, SteamKit.Ink3);
            var rest = Enumerable.Range(0, JourneyMap.Layers - 1).Where(l => map.LayerNodes(l).Any() && map.LayerNodes(l).All(n => n.Kind == NodeKind.Workshop)).ToList();
            string tail = (rest.Count > 0 ? string.Join(" · ", rest.Select(l => (l + 1).ToString())) + "층 정비소 · " : "") + $"{JourneyMap.Layers}층 보스";
            var tl = Label(band, tail, font, new Vector2(W - 4f, cy), new Vector2(Touch ? 600 : 360, font + 8), TextAnchor.MiddleRight, FontStyle.Normal, SteamKit.Ink3, new Vector2(1, 0.5f));
            float bossM = Touch ? 48f : 46f, restM = Touch ? 40f : 34f;
            bandT0 = Touch ? 84f : 70f;
            bandT1 = W - tl.preferredWidth - 24f - bossM / 2f;

            bandWindow = UIKit.Img("Window", band, UIKit.RoundRectSmall, A(SteamKit.Ink, 0.10f), true).rectTransform;
            var catcher = UIKit.Img("BandHit", band, null, new Color(0, 0, 0, 0));
            UIKit.Place(catcher.rectTransform, new Vector2(bandT0 - 14f, 0), new Vector2(bandT1 - bandT0 + 28f + bossM / 2f, BandH), Vector2.zero);
            catcher.raycastTarget = true;
            catcher.gameObject.AddComponent<ClickRelay>().OnClick = _ => OnBandClick();

            var track = UIKit.Img("Track", band, null, SteamKit.Track);
            UIKit.Place(track.rectTransform, new Vector2(bandT0, cy - 4f), new Vector2(bandT1 - bandT0, 8f), Vector2.zero);
            float here = BandP(map.Floor);
            if (map.Floor > 0)
            {
                var done = UIKit.Img("Done", band, null, SteamKit.BrassHi);
                UIKit.Place(done.rectTransform, new Vector2(bandT0, cy - 4f), new Vector2(here - bandT0, 8f), Vector2.zero);
            }
            var start = UIKit.Img("StartTick", band, UIKit.Circle, SteamKit.BrassHi);
            UIKit.Place(start.rectTransform, new Vector2(bandT0, cy), new Vector2(14, 14));
            foreach (int l in rest)
            {
                var mv = SteamKit.NodeMedal(band, NodeKind.Workshop, restM);
                UIKit.Place(mv.Root, new Vector2(BandP(l + 1), cy), new Vector2(restM, restM));
                if (l + 1 <= map.Floor) mv.Group.alpha = 0.6f;
            }
            var boss = SteamKit.NodeMedal(band, NodeKind.Boss, bossM);
            UIKit.Place(boss.Root, new Vector2(BandP(JourneyMap.Layers), cy), new Vector2(bossM, bossM));
            // 지금 층: 띠 위의 작은 화살표 (메달과 겹치지 않게 위쪽에)
            var pin = UIKit.Img("Here", band, SteamIcons.Get(Glyph.Play), SteamKit.BrassHi);
            UIKit.Place(pin.rectTransform, new Vector2(here, cy + bossM / 2f + 9f), new Vector2(18, 18));
            pin.rectTransform.localRotation = Quaternion.Euler(0, 0, -90f);
            UpdateBandWindow();
        }

        void UpdateBandWindow()
        {
            if (bandWindow == null || mapBody == null) return;
            float sx = -mapBody.anchoredPosition.x;
            float a = BandP((sx - Layer0X) / LayerStep + 1f), b = BandP((sx + mapViewW - Layer0X) / LayerStep + 1f);
            UIKit.Place(bandWindow, new Vector2(a, BandCy - 15f), new Vector2(Mathf.Max(8f, b - a), 30f), Vector2.zero);
        }

        void OnBandClick()
        {
            var pointer = Pointer.current;
            if (pointer == null || bandRt == null || mapBody == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(bandRt, pointer.position.ReadValue(), null, out var local)) return;
            float layers = (local.x - bandT0) / Mathf.Max(1f, bandT1 - bandT0) * JourneyMap.Layers; // 띠의 기준점이 왼쪽 아래라 local.x가 곧 띠 안의 x
            float x = Layer0X + (layers - 1f) * LayerStep - mapViewW / 2f;
            if (mapScroll != null) mapScroll.StopMovement();
            mapBody.anchoredPosition = new Vector2(-Mathf.Clamp(x, 0f, Mathf.Max(0f, mapBody.sizeDelta.x - mapViewW)), 0f);
        }

        // ───────────────────────────── 오른쪽: 고른 칸의 상세 시트 ─────────────────────────────
        void BuildSheet()
        {
            if (sheet != null) Destroy(sheet);
            float w = SheetW, h = PanelTop - SheetBottom;
            var frame = SteamKit.Frame("NodeSheet", content.transform, SteamKit.PanelLook("칸 상세"), A(SteamKit.Panel, 0.96f), SteamKit.Brass);
            UIKit.Place(frame.rectTransform, new Vector2(X1 - w, SheetBottom), new Vector2(w, h), Vector2.zero);
            sheet = frame.gameObject;
            var rt = frame.rectTransform;
            float pad = Touch ? 30f : 26f, iw = w - pad * 2f, bh = Touch ? 112f : 80f;

            if (map.ActCleared) // 2026-11-29: 1막 보스를 잡음 → 2막 지도로
            {
                SheetHead(rt, NodeKind.Boss, false, $"{map.Act}막 · 보스 격파", $"{map.Act}막 클리어!", pad, iw,
                    $"{map.Act + 1}막으로 가면 참전 중인 전투원 체력 {RunState.ActHealPct * 100:0}% 회복");
                BigButton(rt, "NextAct", $"{map.Act + 1}막으로 출발", pad, iw, bh, () =>
                {
                    run.AdvanceAct(rng.Next(1, int.MaxValue));
                    map = run.Map;
                    selectedId = -1;
                    Rebuild();
                });
                return;
            }
            if (map.BossCleared)
            {
                SheetHead(rt, NodeKind.Boss, false, $"{map.Act}막 · 보스 격파", "여정 클리어!", pad, iw, "보스를 쓰러뜨렸어요.");
                BigButton(rt, "NewRun", "메인 화면으로", pad, iw, bh, () => SaveSelect.Open(modalLayer, run, () => { MainMenuView.Open(false); Destroy(gameObject); }));
                return;
            }
            var n = map.Node(selectedId);
            var choices = Choices();
            if (n == null || !choices.Contains(n))
            {
                var at = map.Current;
                SheetHead(rt, at != null ? at.Kind : NodeKind.Event, at != null && at.WithShop, at != null ? $"{at.Layer + 1}층 · {KindLabel(at)}" : "", "진행 중", pad, iw,
                    "지금 칸의 일을 먼저 끝내 주세요.");
                return;
            }

            string caption = $"{n.Layer + 1}층 · {KindLabel(n)}" + (n.IsFight ? $" · 웨이브 {n.Waves}개" : "");
            float y = SheetHead(rt, n.Kind, n.WithShop, caption, NodeTitle(n), pad, iw, null);
            int hintF = Fs(16, TCap2);
            bool hint = choices.Count > 1;
            // 터치: 글자가 커서 웨이브 3개 + 딱지 여러 줄이면 시트를 넘칠 수 있음 → 머리와 [출발] 사이를 세로로 미는 칸으로 (다 들어가면 그냥 보임)
            RectTransform host = rt;
            ScrollRect scroll = null;
            if (Touch)
            {
                float bottom = pad + bh + (hint ? 12f + hintF + 8f : 0f) + 6f;
                scroll = MenuKit.Scroll("Detail", rt, new Vector2(0, bottom), new Vector2(w, h - y - bottom), out host);
                y = 0f;
            }
            if (n.IsFight)
            {
                var enc = Encounters.ForNode(n, map.Overtime);
                for (int wv = 0; wv < enc.WaveCount; wv++)
                    y += WaveRow(host, enc.WaveUnits(wv), wv, pad, y, iw) + (Touch ? 6f : 8f);
                y += Touch ? 4f : 6f;
                y += Chips(host, enc, pad, y, iw) + (Touch ? 8f : 12f);
                int cogs = n.Kind == NodeKind.Boss ? JourneyMap.CogsBoss : n.Kind == NodeKind.Elite ? JourneyMap.CogsElite : JourneyMap.CogsBattle;
                y += Para(host, $"보상  톱니 +{cogs}" + (n.Kind == NodeKind.Elite ? " · 장비 1개" : ""), Fs(18, TFoot), SteamKit.BrassHi, pad, y, iw, FontStyle.Bold);
            }
            else y += Para(host, NodeBody(n), Fs(17, TFoot), SteamKit.Ink2, pad, y, iw);
            if (scroll != null) MenuKit.FinishScroll(scroll, y + 4f);

            if (hint)
                Label(rt, $"갈 수 있는 칸 {choices.Count}곳 · 지도에서 눌러 비교", hintF, new Vector2(w / 2f, pad + bh + 12f + hintF / 2f), new Vector2(iw, hintF + 8),
                    TextAnchor.MiddleCenter, FontStyle.Normal, SteamKit.Ink3, new Vector2(0.5f, 0.5f));
            var node = n;
            BigButton(rt, "Depart", n.IsFight ? "출발 · 전투" : "출발", pad, iw, bh, () => Depart(node));
        }

        /// <summary>시트 머리: 칸 메달 + 한 줄 설명 + 제목 (+ 본문). 다음 내용이 놓일 y(위에서부터)를 돌려줌</summary>
        float SheetHead(RectTransform rt, NodeKind kind, bool withShop, string caption, string title, float pad, float iw, string body)
        {
            float m = Touch ? 84f : 70f, y = pad;
            var medal = NodeMedalOf(rt, kind, withShop, m);
            MenuKit.Top(medal.Root, pad, y, new Vector2(m, m));
            float tx = pad + m + 16f, tw = iw - m - 16f;
            float ch = Para(rt, caption, Fs(16, TCap2), Color.Lerp(SteamKit.EnamelOf(kind), SteamKit.Ink, 0.45f), tx, y + 2f, tw, FontStyle.Bold);
            float th = Para(rt, title, Fs(26, TBody), SteamKit.Ink, tx, y + 2f + ch + 4f, tw, FontStyle.Bold, true);
            y += Mathf.Max(m, 2f + ch + 4f + th) + (Touch ? 14f : 18f);
            if (!string.IsNullOrEmpty(body)) y += Para(rt, body, Fs(18, TFoot), SteamKit.Ink2, pad, y, iw) + 12f;
            return y;
        }

        /// <summary>시트 맨 아래 (오른쪽 아래 엄지 자리)의 황동 주요 버튼. 화면에 하나뿐</summary>
        Button BigButton(RectTransform rt, string name, string label, float pad, float iw, float bh, System.Action onClick)
        {
            var b = UIKit.Btn(name, rt, label, SteamKit.Brass, SteamKit.OnBrass, Fs(26, TBody));
            TouchGrow.Skip(b); // 크기 · 글자를 이미 터치에 맞춰 정함
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            var t = b.GetComponentInChildren<Text>();
            t.font = UIKit.TitleFont;
            t.fontStyle = FontStyle.Bold;
            UIKit.Place((RectTransform)b.transform, new Vector2(pad, pad), new Vector2(iw, bh), Vector2.zero);
            b.onClick.AddListener(() => { Deselect(); onClick(); });
            return b;
        }

        /// <summary>웨이브 한 줄: W1 · 적 그림 (대표 적부터 3기까지) · 누구 몇 기 · 체력 합 · 가장 센 공격. 높이를 돌려줌</summary>
        static float WaveRow(RectTransform parent, List<Unit> units, int index, float x, float y, float w)
        {
            float h = Touch ? 100f : 74f;
            var row = SteamKit.Frame("Wave", parent, FrameLook.All(Corner.Chamfer, 6f, 1.5f), A(SteamKit.Soot, 0.92f), A(SteamKit.Brass, 0.3f));
            float wl = Touch ? 52f : 44f;
            int capF = Fs(16, TCap2), whoF = Fs(18, TFoot);
            var wave = UIKit.Label("W", row.transform, $"W{index + 1}", Fs(18, TCap2), SteamKit.Ink3, TextAnchor.MiddleCenter, FontStyle.Bold);

            var lead = units[Encounters.FirstTarget(units)];
            var order = units.OrderByDescending(u => u == lead ? 3 : u.IsBoss ? 2 : u.IsElite ? 1 : 0).ToList();
            int show = Mathf.Min(order.Count, 3);
            float tw = Touch ? 58f : 48f, tx = 6f + wl + 4f;

            float lx = tx + show * (tw + 4f) + 8f, lw = w - lx - 12f;
            string who = units.Count == 1 ? lead.Name : lead.IsBoss || lead.IsElite ? $"{lead.Name} 외 {units.Count - 1}기" : $"{lead.Name} 등 {units.Count}기";
            int aoe = units.Max(u => u.AoeEvery > 0 ? u.AoeDamage : 0);
            string stats = $"체력 {units.Sum(u => u.MaxHp)} · 공격 {units.Max(u => u.AttackDamage)}";
            var t1 = UIKit.Label("Who", row.transform, who, whoF, SteamKit.Ink, TextAnchor.LowerLeft, FontStyle.Bold);
            var t2 = UIKit.Label("Stats", row.transform, stats + (aoe > 0 ? $" · 광역 {aoe}" : ""), capF, SteamKit.Ink3, TextAnchor.UpperLeft);
            if (Touch)
            {
                // 터치: 수치 줄이 한 줄에 안 들어가면 (광역이 있는 웨이브) 광역을 둘째 줄로 내리고 줄을 높임 (글자를 11pt 아래로 줄이지 않음)
                bool two = aoe > 0 && t2.preferredWidth > lw;
                if (two) { t2.text = stats + $"\n광역 {aoe}"; h = 136f; }
                float sh = two ? capF * 2.4f + 6f : capF + 8f;
                UIKit.Place(t1.rectTransform, new Vector2(lx, h - 8f), new Vector2(lw, whoF + 8f), new Vector2(0, 1));
                FitLine(t1, capF);
                UIKit.Place(t2.rectTransform, new Vector2(lx, h - 8f - (whoF + 8f)), new Vector2(lw, sh), new Vector2(0, 1));
                FitLine(MenuKit.WordIcon(t2, "체력", SteamIcons.Hp, MenuKit.HpTint, 1.8f), capF);
            }
            else
            {
                UIKit.Place(t1.rectTransform, new Vector2(lx, h / 2f + 1f), new Vector2(lw, h / 2f - 9f), Vector2.zero);
                FitLine(t1, 12);
                UIKit.Place(t2.rectTransform, new Vector2(lx, h / 2f - 1f), new Vector2(lw, h / 2f - 9f), new Vector2(0, 1));
                FitLine(MenuKit.WordIcon(t2, "체력", SteamIcons.Hp, MenuKit.HpTint, 1.8f), 12);
            }
            MenuKit.Top(row.rectTransform, x, y, new Vector2(w, h));
            UIKit.Place(wave.rectTransform, new Vector2(6, 0), new Vector2(wl, h), Vector2.zero);
            for (int i = 0; i < show; i++)
                EnemyThumb(row.transform, order[i], new Vector2(tx + i * (tw + 4f) + tw / 2f, h / 2f), new Vector2(tw, Mathf.Min(h, 100f) - 18f));
            return h;
        }

        /// <summary>적 그림 (EnemyArt). 그림이 없는 적은 그 적의 색 동그라미 + 이름 첫 글자</summary>
        static void EnemyThumb(Transform parent, Unit u, Vector2 center, Vector2 box)
        {
            var sp = EnemyArt.Of(u);
            if (sp != null)
            {
                var img = UIKit.Img("Enemy", parent, sp, Color.white);
                img.preserveAspect = true;
                UIKit.Place(img.rectTransform, center, box);
                return;
            }
            float d = Mathf.Min(box.x, box.y) * 0.84f;
            var dot = UIKit.Img("Enemy", parent, UIKit.Circle, UIKit.Hex(u.Rgb));
            UIKit.Place(dot.rectTransform, center, new Vector2(d, d));
            var init = UIKit.Label("Initial", dot.transform, string.IsNullOrEmpty(u.Name) ? "?" : u.Name.Substring(0, 1), Mathf.Max(UIKit.MinFont, Mathf.RoundToInt(d * 0.5f)), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(init.rectTransform);
        }

        /// <summary>
        /// 약점 · 내성 · 상태이상 딱지 (모든 웨이브의 적을 합쳐서, 같은 것은 한 번만). 줄이 넘치면 다음 줄로. 높이를 돌려줌.
        /// 약점 = 산화 구리 바탕 (우리에게 좋은 것), 내성 = 신호 적색 글자, 맞으면 걸리는 상태이상 = 그 상태의 색 글자
        /// </summary>
        static float Chips(RectTransform parent, Encounter enc, float x, float y, float w)
        {
            var all = Enumerable.Range(0, enc.WaveCount).SelectMany(i => enc.WaveUnits(i)).ToList();
            var items = new List<(string text, Color bg, Color fg)>();
            foreach (var t in all.Select(u => u.WeakType).Where(t => t != DamageType.None).Distinct())
                items.Add(($"약점 {DamageName(t)}", SteamKit.Copper, SteamKit.OnBrass));
            foreach (var t in all.Select(u => u.ResistType).Where(t => t != DamageType.None).Distinct())
                items.Add(($"내성 {DamageName(t)}", SteamKit.Track, SteamKit.SignalHi));
            foreach (var s in all.Where(u => u.AttackStatus.HasValue).Select(u => u.AttackStatus.Value).Distinct())
                items.Add(($"공격 시 {UIKit.StatusName(s)}", SteamKit.Track, UIKit.StatusColor(s)));
            foreach (var s in all.Where(u => u.AoeStatus.HasValue).Select(u => u.AoeStatus.Value).Distinct())
                items.Add(($"광역 시 {UIKit.StatusName(s)}", SteamKit.Track, UIKit.StatusColor(s)));
            if (items.Count == 0) return 0f;
            int font = Fs(16, TCap2);
            float rowH = font + 8f, cx = 0f, cy = 0f, rowGap = Touch ? 6f : 8f;
            foreach (var it in items)
            {
                var chip = SteamKit.Chip(parent, it.text, it.bg, it.fg, font, out _);
                float cw = chip.sizeDelta.x;
                if (cx > 0f && cx + cw > w) { cx = 0f; cy += rowH + rowGap; }
                chip.anchorMin = chip.anchorMax = new Vector2(0, 1);
                chip.pivot = new Vector2(0, 1);
                chip.anchoredPosition = new Vector2(x + cx, -(y + cy));
                cx += cw + 8f;
            }
            return cy + rowH;
        }

        /// <summary>시트의 한 줄 설명에 쓰는 칸 종류 이름</summary>
        static string KindLabel(MapNode n)
        {
            switch (n.Kind)
            {
                case NodeKind.Battle: return "일반 전투";
                case NodeKind.Elite: return "정예 전투";
                case NodeKind.Event: return "이벤트";
                case NodeKind.Workshop: return n.WithShop ? "정비소 + 상점" : "정비소";
                case NodeKind.Shop: return "상점";
                default: return "보스";
            }
        }

        string NodeTitle(MapNode n)
        {
            switch (n.Kind)
            {
                case NodeKind.Event: return "무슨 일이 일어날지 모르는 곳";
                case NodeKind.Workshop: return n.WithShop ? "정비소 + 상점" : "정비소";
                case NodeKind.Shop: return "상점";
                default: return Encounters.ForNode(n, map.Overtime).Name;
            }
        }

        /// <summary>전투가 아닌 칸의 설명 (전투 칸은 시트가 웨이브 줄 · 딱지 · 보상으로 보여 줌)</summary>
        string NodeBody(MapNode n)
        {
            int passed = JourneyShop.NodesPassed(map) + 1; // 이 칸에 들어가면 지나온 칸이 하나 늘어남
            string shopInfo = $"들어가면 서비스 톱니 +{JourneyShop.ServiceBase + passed}\n· 카드 · 장비 {JourneyShop.StockCount}개 진열 (톱니 {JourneyShop.PriceBase + passed}, 첫 상품 반값)\n· 카드 1장 제거 (톱니 {JourneyShop.RemoveStep * run.ShopRemovals})";
            if (n.Kind == NodeKind.Event) return $"가 봐야 알 수 있어요. 카드 강화 · 카드 획득 · 장비 · 회복 · 톱니 중 하나를 고르게 돼요.\n(그냥 지나치면 톱니 +{JourneyEvents.PassCogs})";
            if (n.Kind == NodeKind.Shop) return shopInfo;
            if (n.Kind == NodeKind.Workshop && n.WithShop)
                return $"정비 작업 1개를 고른 뒤 상점을 써요\n· 수리 · 개조 · 부품 조립 · 지나가기 (톱니 +{JourneyEvents.PassCogs})\n\n" + shopInfo;
            return $"한 가지를 골라요\n· 수리: 체력 {JourneyEvents.WorkshopHeal * 100:0}% 회복, 제외된 전투원 복귀\n· 개조: 카드 1종 강화\n· 부품 조립: 톱니 60으로 장비 1개\n· 지나가기: 톱니 +{JourneyEvents.PassCogs}";
        }

        void Depart(MapNode n)
        {
            if (modal != null) return;
            if (!JourneyTutorialAllowsDepart(n)) return; // 튜토리얼: 시킨 칸으로만
            if (!map.Enter(n)) return;
            abandonArmed = false;
            if (n.IsFight)
            {
                BattleView.StartRun(run);
                Destroy(gameObject);
                return;
            }
            Rebuild();
            OpenNode(n);
        }

        /// <summary>전투가 아닌 칸: 상점 차례면 상점, 아니면 이벤트 · 정비소</summary>
        void OpenNode(MapNode n)
        {
            if (n.InShop) OpenShop(n);
            else OpenEvent(n);
        }

        // ───────────────────────────── 전체 화면 장면 (이벤트 · 정비소 · 상점, 설계안 07) ─────────────────────────────
        float CanvasHalfW => Mathf.Max(960f, ((RectTransform)stage.parent).rect.width * 0.5f);

        /// <summary>
        /// 그림은 왼쪽 (화면 왼쪽 끝부터, 오른쪽 · 아래로 그을음에 녹아듦), 고를 것은 오른쪽 엄지 자리의 칸(돌려주는 Column, 좌하단이 (0, 0) · colW × 1080).
        /// 왼쪽 위에 파티 체력, 왼쪽 아래에 어디인지 · 제목 · 본문, 오른쪽 위에 가진 톱니. 그림이 없으면 그 칸 종류의 큰 메달
        /// </summary>
        RectTransform Scene(string artKey, NodeKind kind, string caption, string title, string text, float colW)
        {
            var dim = UIKit.Img("Scene", modalLayer, null, SteamKit.Soot);
            UIKit.Stretch(dim.rectTransform); MobileUI.Bleed(dim); // 넓은 화면: 무대 밖 좌우까지 덮음
            dim.raycastTarget = true;
            modal = dim.gameObject;
            float left = 960f - CanvasHalfW, colX = X1 - colW, artR = colX - 36f;

            var tex = EnemyArt.Background(artKey);
            if (tex != null)
            {
                var go = new GameObject("Art", typeof(RectTransform));
                go.transform.SetParent(dim.transform, false);
                var raw = go.AddComponent<RawImage>();
                raw.texture = tex;
                raw.raycastTarget = false;
                float aw = artR - left, ah = 1080f;
                UIKit.Place((RectTransform)go.transform, new Vector2(left, 0), new Vector2(aw, ah), Vector2.zero);
                // 칸을 꽉 채우게 가운데를 잘라 보여 줌 (삽화는 가운데에 주제가 있게 주문함)
                float boxAspect = aw / ah, texAspect = (float)tex.width / tex.height;
                if (texAspect > boxAspect) { float u = boxAspect / texAspect; raw.uvRect = new Rect((1f - u) / 2f, 0f, u, 1f); }
                else { float v = texAspect / boxAspect; raw.uvRect = new Rect(0f, (1f - v) / 2f, 1f, v); }
                // 오른쪽으로 사라짐: 아래가 진한 그라데이션을 90° 돌려 오른쪽이 진하게 (돌리기 전 크기라 가로 · 세로가 바뀌어 있음)
                float fw = Mathf.Min(560f, aw * 0.6f);
                var fadeR = UIKit.Img("FadeRight", dim.transform, UIKit.FadeUp, SteamKit.Soot);
                UIKit.Place(fadeR.rectTransform, new Vector2(artR - fw * 0.1f, 540f), new Vector2(1080f, fw));
                fadeR.rectTransform.localRotation = Quaternion.Euler(0, 0, 90f);
                var fadeB = UIKit.Img("FadeBottom", dim.transform, UIKit.FadeUp, A(SteamKit.Soot, 0.94f));
                UIKit.Place(fadeB.rectTransform, new Vector2(left, 0), new Vector2(aw + fw * 0.4f, 560f), Vector2.zero);
            }
            else
            {
                float m = 380f;
                var mv = NodeMedalOf(dim.transform, kind, false, m);
                UIKit.Place(mv.Root, new Vector2((X0 + artR) / 2f, 620f), new Vector2(m, m));
                mv.Group.alpha = 0.4f;
            }

            // 왼쪽 위: 파티 체력
            float face = Touch ? 50f : 44f, chipH = face * 1.28f + 10f, cx = X0;
            foreach (var ch in run.Party)
            {
                bool excluded = run.IsExcluded(ch);
                int hp = run.StartHp(ch), max = run.MaxHpOf(ch);
                bool low = max > 0 && hp <= max * 0.25f;
                var chip = SteamKit.Frame("PartyHp", dim.transform, FrameLook.All(Corner.Chamfer, 8f, 1.5f), A(SteamKit.Soot, 0.84f), A(SteamKit.Brass, 0.4f));
                string s = excluded ? $"<color={SteamKit.SignalHex}>전투 불능</color>"
                    : $"{(low ? $"<color={SteamKit.SignalHex}>{hp}</color>" : hp.ToString())}<color={SteamKit.Ink3Hex}>/{max}</color>";
                int hpF = Fs(18, TCap2);
                var hpText = UIKit.Label("Hp", chip.transform, s, hpF, SteamKit.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                hpText.horizontalOverflow = HorizontalWrapMode.Overflow;
                float tw = hpText.preferredWidth, lx = 8f + face * 1.28f + 8f, cw = lx + tw + 16f;
                UIKit.Place(chip.rectTransform, new Vector2(cx, HeaderY), new Vector2(cw, chipH), new Vector2(0, 0.5f));
                UIKit.Place(hpText.rectTransform, new Vector2(lx, chipH / 2f), new Vector2(tw + 6f, hpF + 8), new Vector2(0, 0.5f));
                Face(chip.transform, ch, face, new Vector2(8f + face * 0.64f, chipH / 2f), excluded);
                cx += cw + 12f;
            }

            // 왼쪽 아래: 어디인지 · 제목 · 본문 (아래에서부터 쌓음)
            float bx = X0 + 4f, bw = Mathf.Max(360f, Mathf.Min(artR - bx - 80f, Touch ? 1040f : 880f));
            var body = UIKit.Label("SceneText", dim.transform, text, Fs(20, TFoot), UIKit.Hex(0xE6DCCB), TextAnchor.UpperLeft);
            body.lineSpacing = 1.2f;
            UIKit.Place(body.rectTransform, new Vector2(bx, 64f), new Vector2(bw, 10f), Vector2.zero);
            float bodyH = body.preferredHeight;
            body.rectTransform.sizeDelta = new Vector2(bw, bodyH);
            UIKit.AddOutline(body, new Color(0, 0, 0, 0.55f), 1f);
            int ts = Fs(48, T2), capF = Fs(17, TCap1);
            var tt = UIKit.Label("SceneTitle", dim.transform, title, ts, SteamKit.Ink, TextAnchor.LowerLeft, FontStyle.Bold);
            tt.font = UIKit.TitleFont;
            UIKit.Place(tt.rectTransform, new Vector2(bx, 64f + bodyH + 14f), new Vector2(bw, ts + 16f), Vector2.zero);
            FitLine(tt, Touch ? UIKit.Pt(TSub) : 30);
            UIKit.AddOutline(tt, new Color(0, 0, 0, 0.6f), 2f);
            var cap = UIKit.Label("SceneCaption", dim.transform, caption, capF, SteamKit.BrassHi, TextAnchor.LowerLeft, FontStyle.Bold);
            UIKit.Place(cap.rectTransform, new Vector2(bx, 64f + bodyH + 14f + ts + 22f), new Vector2(bw, capF + 8), Vector2.zero);
            UIKit.AddOutline(cap, new Color(0, 0, 0, 0.6f), 1f);

            CogCount(dim.transform, new Vector2(X1, HeaderY)); // 오른쪽 위: 가진 톱니

            var col = UIKit.Rect("Column", dim.transform);
            UIKit.Place(col, new Vector2(colX, 0), new Vector2(colW, 1080f), Vector2.zero);
            return col;
        }

        // 큰 누름 칸(선택지 · 상품 · 장비 칸)의 테두리 12가지: 한 화면에서 차례로 써서 같은 모양이 없게.
        // 버튼 글자에서 자동으로 정하는 생김새(SteamKit.ButtonLook)에는 뾰족한 끝 · 알약이 있어서 여러 줄 글이 든 높은 칸에는 맞지 않음 → 네모에 가까운 것만 모음
        static readonly FrameLook[] TileLooks =
        {
            FrameLook.All(Corner.Chamfer, 12f, 2f, 1.5f, 3f, true),
            FrameLook.All(Corner.Notch, 11f, 2f, 0f, 0f, true),
            FrameLook.Mix(Corner.Chamfer, 18f, Corner.Square, 0f, Corner.Square, 0f, Corner.Chamfer, 18f, 2f, 1.5f, 3f),
            FrameLook.All(Corner.Step, 9f, 2f, 1.5f, 3f),
            FrameLook.Mix(Corner.Round, 12f, Corner.Chamfer, 14f, Corner.Chamfer, 14f, Corner.Round, 12f, 3f, 0f, 0f, true),
            FrameLook.Mix(Corner.Notch, 10f, Corner.Notch, 10f, Corner.Chamfer, 10f, Corner.Chamfer, 10f, 2f, 1.5f, 3f),
            FrameLook.All(Corner.Round, 10f, 1.5f, 1.5f, 2f),
            FrameLook.Mix(Corner.Square, 0f, Corner.Chamfer, 18f, Corner.Chamfer, 18f, Corner.Square, 0f, 3f, 1f, 2f, true),
            FrameLook.Mix(Corner.Step, 8f, Corner.Round, 10f, Corner.Round, 10f, Corner.Step, 8f, 2f, 0f, 0f),
            FrameLook.Mix(Corner.Chamfer, 14f, Corner.Chamfer, 14f, Corner.Step, 8f, Corner.Step, 8f, 3f, 1f, 3f),
            FrameLook.All(Corner.Chamfer, 7f, 3f, 0f, 0f, true),
            FrameLook.Mix(Corner.Notch, 12f, Corner.Chamfer, 12f, Corner.Chamfer, 12f, Corner.Notch, 12f, 2f, 1.5f, 3f),
        };
        static FrameLook TileLook(int i) => SteamKit.VariedLooks ? TileLooks[((i % TileLooks.Length) + TileLooks.Length) % TileLooks.Length] : TileLooks[0]; // 2026-12-15 통일: 선택지 · 상품 칸은 모두 같은 테두리

        /// <summary>
        /// 큰 누름 칸 (이벤트 선택지 · 상점 상품): 제목 + 오른쪽 값(톱니) + 아래 설명. topLeft = 부모 좌하단 기준 왼쪽 위.
        /// index마다 테두리가 다름. 지금 고를 수 없으면 어둡게 (이유는 desc에 적어서 줌)
        /// </summary>
        static Button ChoiceButton(Transform parent, Vector2 topLeft, Vector2 size, int index, string title, string right, string desc, bool enabled, Color? fill = null)
        {
            int titleF = Fs(22, TSub), descF = Fs(16, TCap1);
            var btn = UIKit.Btn("Choice", parent, title, enabled ? (fill ?? SteamKit.Panel2) : UIKit.Hex(0x17130F), enabled ? SteamKit.Ink : SteamKit.Ink3, titleF);
            TouchGrow.Skip(btn); // 크기 · 글자를 이미 터치에 맞춰 정함
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            SteamKit.Skin(btn.GetComponent<Image>(), TileLook(index), enabled ? A(SteamKit.Brass, 0.9f) : A(SteamKit.Ink, 0.16f));
            UIKit.Place((RectTransform)btn.transform, topLeft, size, new Vector2(0, 1));
            float padX = 26f, padTop = Touch ? 14f : 11f, th = titleF + 8f, rw = 0f;
            if (!string.IsNullOrEmpty(right))
            {
                var rt = UIKit.Label("Right", btn.transform, CogValue(right, out bool cog), Fs(20, TFoot), SteamKit.BrassHi, TextAnchor.MiddleRight, FontStyle.Bold);
                rt.horizontalOverflow = HorizontalWrapMode.Overflow;
                rw = rt.preferredWidth + 6f;
                UIKit.Place(rt.rectTransform, new Vector2(size.x - padX, size.y - padTop), new Vector2(rw, th), new Vector2(1, 1));
                if (cog) rw += MenuKit.LeadIcon(rt, Glyph.Cog, SteamKit.Brass);
                rw += 14f;
            }
            var tt = btn.transform.Find("Text").GetComponent<Text>();
            tt.alignment = TextAnchor.MiddleLeft;
            UIKit.Place(tt.rectTransform, new Vector2(padX, size.y - padTop), new Vector2(size.x - padX * 2f - rw, th), new Vector2(0, 1));
            FitLine(tt, Touch ? UIKit.Pt(TCap1) : 13);
            float dy = padTop + th + 1f;
            var dt = UIKit.Label("Desc", btn.transform, desc ?? "", descF, enabled ? SteamKit.Ink2 : SteamKit.Ink3, TextAnchor.UpperLeft);
            UIKit.Place(dt.rectTransform, new Vector2(padX, size.y - dy), new Vector2(size.x - padX * 2f, Mathf.Max(10f, size.y - dy - 9f)), new Vector2(0, 1));
            dt.resizeTextForBestFit = true;
            dt.resizeTextMinSize = Touch ? UIKit.MinFont : 12;
            dt.resizeTextMaxSize = descF;
            dt.verticalOverflow = VerticalWrapMode.Truncate;
            btn.interactable = enabled;
            return btn;
        }

        /// <summary>오른쪽 값이 "톱니 n"(값 · 가격)이면 낱말을 떼고 cog = true → 톱니 아이콘 + 숫자로 그림 (2026-12-18)</summary>
        static string CogValue(string right, out bool cog)
        {
            cog = right.StartsWith("톱니 ");
            return cog ? right.Substring(3) : right;
        }

        /// <summary>
        /// 터치용 큰 누름 칸 (2026-12-13): 위에서부터 쌓는 목록(MenuKit.Scroll의 body) 안에 놓고, 글이 들어가는 만큼 높이가 정해짐 (최소 122 = 44pt).
        /// 글자를 11pt 아래로 줄일 수 없어서 칸을 키우고 목록을 밀어 보는 쪽으로. 제목 줄 = 제목 (+ 자리가 되면 옆에 meta) + 오른쪽 값, 그 아래 (meta ·) 설명
        /// </summary>
        static Button ChoiceTile(Transform body, float y, float width, int index, string title, string meta, string right, string desc, bool enabled, Color? fill, out float height, int grow = 0, float minHeight = 0f)
        {
            var size = TileSizes[Mathf.Clamp(grow, 0, TileSizes.Length - 1)];
            int titleF = UIKit.Pt(size.title), descF = UIKit.Pt(size.desc), metaF = grow >= 2 ? UIKit.Pt(TFoot) : UIKit.MinFont;
            var btn = UIKit.Btn("Choice", body, title, enabled ? (fill ?? SteamKit.Panel2) : UIKit.Hex(0x17130F), enabled ? SteamKit.Ink : SteamKit.Ink3, titleF);
            TouchGrow.Skip(btn);
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            SteamKit.Skin(btn.GetComponent<Image>(), TileLook(index), enabled ? A(SteamKit.Brass, 0.9f) : A(SteamKit.Ink, 0.16f));
            float padX = grow >= 2 ? 40f : 28f, padTop = 14f, th = titleF + 10f, iw = width - padX * 2f, rw = 0f;
            if (!string.IsNullOrEmpty(right))
            {
                var rt = UIKit.Label("Right", btn.transform, CogValue(right, out bool cog), UIKit.Pt(size.right), SteamKit.BrassHi, TextAnchor.MiddleRight, FontStyle.Bold);
                rt.horizontalOverflow = HorizontalWrapMode.Overflow;
                rw = rt.preferredWidth + 6f;
                MenuKit.Top(rt.rectTransform, width - padX - rw, padTop, new Vector2(rw, th));
                if (cog) rw += MenuKit.LeadIcon(rt, Glyph.Cog, SteamKit.Brass);
                rw += 16f;
            }
            var tt = btn.transform.Find("Text").GetComponent<Text>();
            tt.alignment = TextAnchor.MiddleLeft;
            float titleW = Mathf.Min(tt.preferredWidth + 4f, iw - rw);
            MenuKit.Top(tt.rectTransform, padX, padTop, new Vector2(titleW, th));
            FitLine(tt, descF);
            Color sub = enabled ? SteamKit.Ink2 : SteamKit.Ink3;
            if (!string.IsNullOrEmpty(meta))
            {
                var mt = UIKit.Label("Meta", btn.transform, meta, metaF, SteamKit.Ink3, TextAnchor.MiddleLeft);
                if (titleW + 18f + mt.preferredWidth <= iw - rw) // 제목 옆에 들어감
                    MenuKit.Top(mt.rectTransform, padX + titleW + 18f, padTop + 2f, new Vector2(mt.preferredWidth + 4f, th));
                else // 안 들어가면 설명의 첫 줄로
                {
                    mt.gameObject.SetActive(false);
                    Destroy(mt.gameObject);
                    desc = $"<color={SteamKit.Ink3Hex}>{meta}</color>\n{desc}";
                }
            }
            float dy = padTop + th + 2f, dh = 0f;
            if (!string.IsNullOrEmpty(desc))
            {
                var dt = UIKit.Label("Desc", btn.transform, desc.Replace("톱니 +", "톱니\u00A0+"), descF, sub, TextAnchor.UpperLeft); // "톱니 +15"가 두 줄로 갈라지지 않게
                MenuKit.Top(dt.rectTransform, padX, dy, new Vector2(iw, 10f));
                dh = dt.preferredHeight;
                dt.rectTransform.sizeDelta = new Vector2(iw, dh + 2f);
            }
            float natural = dy + dh + 14f;
            height = Mathf.Max(UIKit.MinTouch, natural, minHeight);
            if (height > natural + 1f) // 칸이 글보다 높으면 글 덩어리를 세로 가운데로
                foreach (RectTransform c in btn.transform)
                    if (c.name == "Text" || c.name == "Right" || c.name == "Meta" || c.name == "Desc") c.anchoredPosition -= new Vector2(0f, (height - natural) / 2f);
            MenuKit.Top((RectTransform)btn.transform, 0f, y, new Vector2(width, height));
            btn.interactable = enabled;
            return btn;
        }

        /// <summary>큰 누름 칸의 글자 단계 (제목 · 설명 · 오른쪽 값). 칸이 커질수록 다음 단계</summary>
        static readonly (UIKit.TypeStyle title, UIKit.TypeStyle desc, UIKit.TypeStyle right)[] TileSizes =
        {
            (TSub, TCap1, TFoot), (TBody, TFoot, TSub), (T3, TSub, TBody), (T2, TBody, T3), (UIKit.TypeStyle.Title1, T3, T2),
        };

        /// <summary>FillTiles에 넘기는 칸 하나. Finish = 만든 뒤 이름 · 누를 때 할 일을 붙임</summary>
        sealed class TileSpec
        {
            public string Title, Meta, Right, Desc;
            public bool Enabled;
            public Color? Fill;
            public System.Action<Button> Finish;
        }

        /// <summary>
        /// 터치 (2026-12-13 사용자 요청: 선택지가 오른쪽을 꽉 차지하게): 칸들이 주어진 자리를 세로로 다 채움.
        /// 다 들어가는 가장 큰 글자 단계를 고르고, 남는 높이는 칸마다 똑같이 나눠 가짐. 가장 작은 단계에서도 넘치면 세로로 밀어 봄
        /// </summary>
        static void FillTiles(string name, Transform col, Vector2 pos, Vector2 view, float gap, List<TileSpec> tiles)
        {
            var list = MenuKit.Scroll(name, col, pos, view, out var body);
            if (tiles.Count == 0) { MenuKit.FinishScroll(list, 0f); return; }
            float gaps = gap * (tiles.Count - 1);
            int grow = TileSizes.Length - 1;
            var heights = new float[tiles.Count];
            for (; grow >= 0; grow--)
            {
                float sum = gaps;
                for (int i = 0; i < tiles.Count; i++)
                {
                    var t = tiles[i];
                    var probe = ChoiceTile(body, 0f, view.x - (grow == 0 ? 16f : 0f), i, t.Title, t.Meta, t.Right, t.Desc, t.Enabled, t.Fill, out heights[i], grow);
                    probe.name = "Probe"; // 높이만 재고 버림
                    probe.gameObject.SetActive(false);
                    Destroy(probe.gameObject);
                    sum += heights[i];
                }
                if (sum <= view.y || grow == 0) break;
            }
            float spare = Mathf.Max(0f, view.y - gaps - heights.Sum()) / tiles.Count, y = 0f;
            bool scrolls = heights.Sum() + gaps > view.y + 0.5f;
            for (int i = 0; i < tiles.Count; i++)
            {
                var t = tiles[i];
                var btn = ChoiceTile(body, y, view.x - (scrolls ? 16f : 0f), i, t.Title, t.Meta, t.Right, t.Desc, t.Enabled, t.Fill, out float h, grow, heights[i] + spare);
                t.Finish?.Invoke(btn);
                y += h + gap;
            }
            MenuKit.FinishScroll(list, y - gap);
        }

        // ───────────────────────────── 상점 (2026-11-29) ─────────────────────────────
        void OpenShop(MapNode n)
        {
            bool first = n.Shop == null;
            var shop = JourneyShop.Enter(run, n, rng);
            if (first) Rebuild(); // 서비스 톱니를 위 줄에 반영
            CloseModal();
            float colW = Mathf.Min(Touch ? 1500f : 1060f, (X1 - X0) * 0.59f);
            string place = n.WithShop ? "정비소 · 상점" : "상점";
            var col = Scene("event_shop", NodeKind.Shop, $"{map.Act}막 · {n.Layer + 1}층 · {place}", place,
                $"증기 냄새가 밴 노점. 주인이 반갑게 톱니 한 줌을 쥐여 준다.\n<color={SteamKit.CopperHex}>서비스 톱니 +{shop.Service}</color>", colW);
            int headF = Fs(16, TCap2), smallF = Fs(15, TCap2);
            Label((RectTransform)col, $"살 것을 누르세요   <color={SteamKit.Ink3Hex}>여정 복제 {run.DuplicatesUsed}/{RunState.MaxDuplicates}</color>", headF,
                new Vector2(4, 948), new Vector2(colW - 8f, headF + 8), TextAnchor.MiddleLeft, FontStyle.Normal, SteamKit.Ink2);

            float leaveH = Touch ? 112f : 72f, gap = 10f, top = 924f, bottom = 40f + leaveH + 22f;
            int count = Mathf.Max(1, shop.Items.Count);
            float rowH = Mathf.Min(98f, (top - bottom - gap * (count - 1)) / count);
            // 터치: 상품 칸들이 목록 자리를 꽉 채움 (FillTiles). 글이 많아 넘치면 세로로 밀어 봄 (글자를 11pt 아래로 줄이지 않음)
            var tiles = new List<TileSpec>();
            for (int i = 0; i < shop.Items.Count; i++)
            {
                var item = shop.Items[i];
                string blocked = JourneyShop.BlockedReason(run, item);
                string price = item.Sold ? null
                    : item.Discount ? $"톱니 {item.Price}  <size={smallF}><color={SteamKit.CopperHex}>반값!</color></size>"
                    : $"톱니 {item.Price}";
                string title, meta, desc;
                Color? bg = null;
                switch (item.Kind)
                {
                    case ShopItemKind.Card:
                        title = $"카드 · {item.Card.Name}";
                        meta = $"{CardView.OwnerName(item.Card.Owner)} · 코스트 {item.Card.Cost} · 지금 {run.OwnedCount(item.Card)}/{item.Card.Copies}장";
                        desc = OneLine(item.Card.Desc, 110);
                        break;
                    case ShopItemKind.Common:
                        title = $"공용 카드 · {item.Card.Name}";
                        meta = $"코스트 {item.Card.Cost} · 붙일 전투원을 고름";
                        desc = OneLine(item.Card.Desc, 110);
                        break;
                    case ShopItemKind.Equip:
                        title = $"장비 · {item.Equip.Name}";
                        meta = RoleName(item.Equip.Role).Split('·')[0].Trim();
                        desc = OneLine((item.Equip.Hp > 0 ? $"체력 +{item.Equip.Hp} · " : "") + item.Equip.Desc, 110);
                        break;
                    case ShopItemKind.Remove:
                        title = "카드 1장 제거";
                        meta = "상점마다 1번";
                        desc = "여정 덱에서 고른 카드 1장을 뺌 (이미 받은 강화는 유지)";
                        bg = Color.Lerp(SteamKit.Panel2, SteamKit.Signal, 0.14f);
                        break;
                    default:
                        title = "카드 복제";
                        meta = $"<color={MenuKit.WarnHex}>여정에 단 한 번 나오는 상품</color>";
                        desc = "고른 카드 1장을 복제 (원래 장수를 넘길 수 있음 · 필살기 제외)";
                        bg = Color.Lerp(SteamKit.Panel2, SteamKit.Brass, 0.24f);
                        break;
                }
                if (blocked != null) desc = $"<color={SteamKit.SignalHex}>{blocked}</color>";
                void Finish(Button btn)
                {
                    btn.name = "Item";
                    if (item.Kind == ShopItemKind.Card || item.Kind == ShopItemKind.Common) AddColorStripe(btn, item.Card.Color);
                    btn.onClick.AddListener(() =>
                    {
                        Deselect();
                        if (item.Kind == ShopItemKind.Common) OpenShopMemberPicker(n, item);
                        else if (item.NeedsPick) OpenShopPicker(n, item);
                        else ShopBuy(n, item, null);
                    });
                }
                if (Touch) tiles.Add(new TileSpec { Title = $"<b>{title}</b>", Meta = meta, Right = price, Desc = desc, Enabled = blocked == null, Fill = bg, Finish = Finish });
                else
                    Finish(ChoiceButton(col, new Vector2(0, top - i * (rowH + gap)), new Vector2(colW, rowH), i,
                        $"<b>{title}</b>  <size={smallF}><color={SteamKit.Ink3Hex}>{meta}</color></size>", price, desc, blocked == null, bg));
            }
            if (Touch) FillTiles("Items", col, new Vector2(0, bottom), new Vector2(colW, top - bottom), gap, tiles);

            var leave = MenuKit.Button(col, "나가기", MenuKit.Kind.Primary, new Vector2(colW, 40f + leaveH / 2f), new Vector2(Touch ? 460f : 280f, leaveH), () =>
            {
                JourneyShop.Leave(run);
                CloseModal();
                Rebuild();
                Resume();
            }, new Vector2(1, 0.5f), Fs(24, TBody));
            leave.name = "Leave";
            TouchFont(leave, TBody);
        }

        /// <summary>카드 고르기 창의 배치: 줄이 많으면 3줄로 나누고, 그래도 화면을 넘으면 칸 높이를 줄임</summary>
        static void PickGrid(int count, out int cols, out float cellW, out float cellH, out float w, out float h)
        {
            cols = count > 14 ? 3 : 2;
            cellW = 580f;
            int rows = Mathf.Max(1, Mathf.CeilToInt(count / (float)cols));
            cellH = Mathf.Min(96f, (1040f - 190f) / rows - 10f);
            w = cols * (cellW + 10f) + 50f;
            h = 190f + rows * (cellH + 10f);
        }

        /// <summary>카드 고르기 칸: 테두리는 그 카드의 주인 캐릭터 것 (SteamKit.CardLook), 선 · 왼쪽 띠는 카드 색</summary>
        static Button CardCell(Transform panel, CardDef def, string label, Vector2 topLeft, Vector2 size)
        {
            var btn = UIKit.Btn("Pick", panel, label, SteamKit.Panel2, SteamKit.Ink, 20);
            UIKit.Place((RectTransform)btn.transform, topLeft, size, new Vector2(0, 1));
            SteamKit.Skin(btn.GetComponent<Image>(), SteamKit.CardLook(def.Owner), Color.Lerp(SteamKit.Brass, UIKit.CardColorOf(def.Color), 0.55f));
            LeftAlign(btn);
            AddColorStripe(btn, def.Color);
            return btn;
        }

        /// <summary>
        /// 터치용 카드 고르기 줄 (2026-12-13): 한 줄에 카드 하나. 이름 (15pt) + 옆에 작은 글 (11pt) + 아래 설명 두 줄 (12pt).
        /// 위에서부터 쌓는 목록(MenuKit.Scroll의 body) 안에 놓음
        /// </summary>
        static Button CardRow(Transform body, CardDef def, string meta, string info, float y, Vector2 size, float x = 0f)
        {
            int nameF = UIKit.Pt(TSub), infoF = UIKit.Pt(TCap1), capF = UIKit.MinFont;
            var btn = UIKit.Btn("Pick", body, $"<b>{def.Name}</b>", SteamKit.Panel2, SteamKit.Ink, nameF);
            TouchGrow.Skip(btn);
            MenuKit.Top((RectTransform)btn.transform, x, y, size);
            SteamKit.Skin(btn.GetComponent<Image>(), SteamKit.CardLook(def.Owner), Color.Lerp(SteamKit.Brass, UIKit.CardColorOf(def.Color), 0.55f));
            AddColorStripe(btn, def.Color);
            var tt = btn.transform.Find("Text").GetComponent<Text>();
            tt.alignment = TextAnchor.MiddleLeft;
            float nameW = Mathf.Min(tt.preferredWidth + 4f, size.x * 0.45f);
            MenuKit.Top(tt.rectTransform, 30f, 10f, new Vector2(nameW, nameF + 10f));
            FitLine(tt, infoF);
            var mt = UIKit.Label("Meta", btn.transform, meta, capF, SteamKit.Ink3, TextAnchor.MiddleLeft);
            MenuKit.Top(mt.rectTransform, 30f + nameW + 18f, 12f, new Vector2(size.x - 30f - nameW - 18f - 18f, nameF + 10f));
            FitLine(mt, capF);
            var dt = UIKit.Label("Desc", btn.transform, info, infoF, SteamKit.Ink2, TextAnchor.UpperLeft);
            MenuKit.Top(dt.rectTransform, 30f, 10f + nameF + 10f + 2f, new Vector2(size.x - 48f, size.y - (nameF + 22f) - 8f));
            FitLine(dt, capF);
            return btn;
        }

        /// <summary>
        /// 카드 고르기 창 (상점의 제거 · 복제, 이벤트의 강화 · 획득 · 제거 · 복제). meta = 이름 옆 작은 글, info = 아래 설명, 아래에 [뒤로].
        /// 컴퓨터: 2~3줄 격자에 다 보임 (PickGrid). 터치: 한 줄에 하나씩 쌓고 넘치면 세로로 밀어 봄 (글자를 11pt 아래로 줄이지 않음)
        /// </summary>
        void CardPickPanel(string title, List<CardDef> list, System.Func<CardDef, string> meta, System.Func<CardDef, string> info, System.Action<CardDef> onPick, System.Action onBack)
        {
            if (Touch)
            {
                // 2026-12-13 반응형: 창이 화면 폭을 거의 다 쓰고, 넓으면 두 열
                float W = MobileUI.PanelW(1600f, 0.96f, 1600f, 2900f);
                const float RowH = 150f, Gap = 10f, TopH = 116f, BotH = 136f;
                int perRow = W >= 2150f && list.Count > 1 ? 2 : 1, rows = (list.Count + perRow - 1) / perRow;
                float listH = Mathf.Max(RowH, rows * (RowH + Gap) - Gap), rowW = (W - 60f - 16f - (perRow - 1) * Gap) / perRow;
                float H = Mathf.Min(1040f, TopH + listH + 12f + BotH);
                var win = ModalPanel(title, new Vector2(W, H), out modal, "카드 고르기");
                var scroll = MenuKit.Scroll("Cards", win, new Vector2(30, BotH), new Vector2(W - 60f, H - TopH - BotH), out var body);
                for (int i = 0; i < list.Count; i++)
                {
                    var def = list[i];
                    CardRow(body, def, meta(def), info(def), i / perRow * (RowH + Gap), new Vector2(rowW, RowH), i % perRow * (rowW + Gap)).onClick.AddListener(() => { Deselect(); onPick(def); });
                }
                MenuKit.FinishScroll(scroll, listH);
                BackButton(win, W, onBack);
                return;
            }
            PickGrid(list.Count, out int cols, out float cellW, out float cellH, out float w, out float h);
            var panel = ModalPanel(title, new Vector2(w, h), out modal, "카드 고르기");
            for (int i = 0; i < list.Count; i++)
            {
                var def = list[i];
                string label = $"<b>{def.Name}</b>  <size=14><color={SteamKit.Ink3Hex}>{meta(def)}</color></size>\n<size=13><color={SteamKit.Ink2Hex}>{info(def)}</color></size>";
                float x = (w - cols * (cellW + 10f) + 10f) / 2f + (i % cols) * (cellW + 10f);
                float y = h - 100f - (i / cols) * (cellH + 10f);
                CardCell(panel, def, label, new Vector2(x, y), new Vector2(cellW, cellH)).onClick.AddListener(() => { Deselect(); onPick(def); });
            }
            BackButton(panel, w, onBack);
        }

        /// <summary>가운데 창 아래 가운데의 [뒤로]. 터치: 높이 104 (누르는 범위 122)</summary>
        void BackButton(RectTransform panel, float w, System.Action onBack)
        {
            var b = MenuKit.Button(panel, "뒤로", MenuKit.Kind.Secondary, new Vector2(w / 2f, Touch ? 72f : 44f), new Vector2(Touch ? 280f : 180f, Touch ? 104f : 48f), onBack,
                new Vector2(0.5f, 0.5f), Fs(20, TSub));
            TouchFont(b, TSub);
        }

        /// <summary>전투원 고르기 칸: 얼굴(캐릭터 고리) + 이름 + 한 줄 상태. 테두리는 그 캐릭터의 카드 테두리</summary>
        static Button MemberCell(Transform panel, CharacterDef ch, string state, Vector2 topLeft, Vector2 size)
        {
            Color cc = UIKit.Hex(ch.Rgb);
            // 터치: 이름 (15pt)과 상태 (11pt, 두 줄까지)를 따로 놓음. 컴퓨터: 예전처럼 한 글상자에 두 줄
            var btn = UIKit.Btn("Member", panel, Touch ? $"<b>{ch.Name}</b>" : $"<b>{ch.Name}</b>\n<size=15>{state}</size>", Color.Lerp(SteamKit.Panel2, cc, 0.3f), SteamKit.Ink, Fs(20, TSub));
            TouchGrow.Skip(btn);
            SteamKit.Skin(btn.GetComponent<Image>(), SteamKit.CardLook(ch.Id), Color.Lerp(SteamKit.Brass, cc, 0.5f));
            UIKit.Place((RectTransform)btn.transform, topLeft, size, new Vector2(0, 1));
            float face = Touch ? 72f : 62f;
            Face(btn.transform, ch, face, new Vector2(size.x / 2f, size.y - 16f - face * 0.64f));
            var t = btn.transform.Find("Text").GetComponent<Text>();
            t.alignment = TextAnchor.UpperCenter;
            float top = 16f + face * 1.28f + 6f;
            if (Touch)
            {
                int nameF = UIKit.Pt(TSub), capF = UIKit.MinFont;
                t.alignment = TextAnchor.MiddleCenter;
                UIKit.Place(t.rectTransform, new Vector2(8, size.y - top), new Vector2(size.x - 16f, nameF + 10f), new Vector2(0, 1));
                FitLine(t, UIKit.Pt(TCap1));
                var st = UIKit.Label("State", btn.transform, state, capF, SteamKit.Ink, TextAnchor.UpperCenter);
                UIKit.Place(st.rectTransform, new Vector2(8, size.y - top - (nameF + 10f) - 2f), new Vector2(size.x - 16f, capF * 2 + 10f), new Vector2(0, 1));
                FitLine(st, capF);
            }
            else UIKit.Place(t.rectTransform, new Vector2(8, size.y - top), new Vector2(size.x - 16f, size.y - top - 8f), new Vector2(0, 1));
            return btn;
        }

        static float MemberCellH => Touch ? 248f : 174f;
        static float MemberCellW => MobileUI.PanelW(240f, 0.2f, 380f, 520f);

        /// <summary>제거 · 복제할 덱의 카드 고르기</summary>
        void OpenShopPicker(MapNode n, ShopItem item)
        {
            CloseModal();
            var list = JourneyShop.PickCandidates(run, item);
            bool remove = item.Kind == ShopItemKind.Remove;
            CardPickPanel(remove ? "상점 · 뺄 카드를 고르세요" : "상점 · 복제할 카드를 고르세요", list,
                def => { int now = run.OwnedCount(def); return $"{CardView.OwnerName(def.Owner)} · 코스트 {def.Cost} · 지금 {now}장 → {now + (remove ? -1 : 1)}장"; },
                def => OneLine(def.Desc, 86), def => ShopBuy(n, item, def), () => OpenShop(n));
        }

        /// <summary>공용 카드를 붙일 전투원 고르기</summary>
        void OpenShopMemberPicker(MapNode n, ShopItem item)
        {
            CloseModal();
            var list = run.ActiveParty();
            float cellW = MemberCellW, cellH = MemberCellH;
            // 터치: 제목 116 + 안내 두 줄 80 + 칸 + [뒤로] 136
            float w = Mathf.Max(960f, list.Count * (cellW + 10f) + 50f), h = Touch ? 116f + 80f + cellH + 16f + 136f : 200f + cellH;
            var panel = ModalPanel($"상점 · {item.Card.Name}을(를) 받을 전투원", new Vector2(w, h), out modal, "전투원 고르기");
            var sub = UIKit.Label("Sub", panel, "고른 전투원의 카드가 돼요. 그 전투원이 쓰러지면 낼 수 없고, 피해 · 기여도 · 장비 효과도 그 전투원 기준이에요.", Fs(16, TCap2), SteamKit.Ink3);
            if (Touch) UIKit.Place(sub.rectTransform, new Vector2(w / 2, h - 116f - 38f), new Vector2(w - 80, 72));
            else UIKit.Place(sub.rectTransform, new Vector2(w / 2, h - 84), new Vector2(w - 60, 24));
            FitLine(sub, Touch ? UIKit.MinFont : 12);
            for (int i = 0; i < list.Count; i++)
            {
                var ch = list[i];
                int has = run.CommonCards.Count(e => e.Owner == ch.Id);
                float x = (w - list.Count * (cellW + 10f) + 10f) / 2f + i * (cellW + 10f);
                var btn = MemberCell(panel, ch, $"공용 카드 {has}장", new Vector2(x, Touch ? h - 196f : h - 108f), new Vector2(cellW, cellH));
                var member = ch;
                btn.onClick.AddListener(() => { Deselect(); ShopBuy(n, item, null, member); });
            }
            BackButton(panel, w, () => OpenShop(n));
        }

        void ShopBuy(MapNode n, ShopItem item, CardDef pick, CharacterDef member = null)
        {
            string result = JourneyShop.Buy(run, item, pick, member);
            if (result == null) { Toast("지금은 살 수 없어요", MenuKit.Warn); OpenShop(n); return; }
            Toast(result, SteamKit.BrassHi);
            Rebuild();
            if (run.PendingLoot != null) { OpenLoot(); return; } // 장비: 장착 창을 거친 뒤 Resume이 상점으로 돌아옴
            OpenShop(n);
        }

        /// <summary>카드 버튼 왼쪽의 카드 색 띠 (깎은 귀퉁이 안쪽에 들어가게 위아래를 띄움)</summary>
        static void AddColorStripe(Button btn, CardColor color)
        {
            var stripe = UIKit.Img("Stripe", btn.transform, null, UIKit.CardColorOf(color));
            stripe.rectTransform.anchorMin = new Vector2(0, 0);
            stripe.rectTransform.anchorMax = new Vector2(0, 1);
            stripe.rectTransform.pivot = new Vector2(0, 0.5f);
            stripe.rectTransform.sizeDelta = new Vector2(6, -44);
            stripe.rectTransform.anchoredPosition = new Vector2(11, 0);
        }

        // ───────────────────────────── 이벤트 · 정비소 ─────────────────────────────
        void OpenEvent(MapNode n)
        {
            var ev = JourneyEvents.Get(n.EventId);
            if (ev == null) { map.Clear(); Rebuild(); return; }
            CloseModal();
            // 2026-12-13 사용자 요청: 선택지가 화면 오른쪽을 꽉 차지하게 (터치: 폭의 44%, 선택지 2 ~ 4개가 세로를 나눠 다 씀)
            float colW = MobileUI.PanelW(620f, 0.44f, 820f, 1300f);
            string place = n.Kind == NodeKind.Workshop ? "정비소" : "이벤트";
            var col = Scene(EventArtKey(n.EventId), n.Kind, $"{map.Act}막 · {n.Layer + 1}층 · {place}", ev.Title, ev.Text, colW); // 삽화 (2026-12-06, 없으면 큰 메달)
            int headF = Fs(16, TCap2);
            Label((RectTransform)col, "하나를 고르세요", headF, new Vector2(4, 948), new Vector2(colW - 8f, headF + 8), TextAnchor.MiddleLeft, FontStyle.Normal, SteamKit.Ink3);

            int count = Mathf.Max(1, ev.Options.Count);
            float gap = Touch ? 16f : 12f, top = 924f, bottom = Touch ? 36f : 48f;
            float oh = Mathf.Min(116f, (top - bottom - gap * (count - 1)) / count);
            var tiles = new List<TileSpec>(); // 터치: 다 모은 뒤 한꺼번에 놓음 (FillTiles)
            for (int i = 0; i < ev.Options.Count; i++)
            {
                var opt = ev.Options[i];
                string blocked = opt.BlockedReason(run);
                string desc = blocked != null ? $"{opt.Desc}\n<color={SteamKit.SignalHex}>{blocked}</color>"
                    : JourneyEvents.IsDivineNow(run, opt) ? $"<color=#FF8CF0>{JourneyEvents.DescOf(run, opt)}</color>"
                    : opt.Desc;
                string cost = opt.Cost > 0 ? $"톱니 {opt.Cost}" : null;
                void Finish(Button btn)
                {
                    btn.name = "Option";
                    btn.onClick.AddListener(() =>
                    {
                        Deselect();
                        if (opt.Pick == EventPick.None) Resolve(ev, opt, null);
                        else OpenPicker(n, ev, opt);
                    });
                }
                if (Touch) tiles.Add(new TileSpec { Title = $"<b>{opt.Label}</b>", Right = cost, Desc = desc, Enabled = blocked == null, Finish = Finish });
                else Finish(ChoiceButton(col, new Vector2(0, top - i * (oh + gap)), new Vector2(colW, oh), i, $"<b>{opt.Label}</b>", cost, desc, blocked == null));
            }
            if (Touch) FillTiles("Options", col, new Vector2(0, bottom), new Vector2(colW, top - bottom), gap, tiles);
        }

        /// <summary>선택지에 딸린 고르기 (강화할 카드 · 얻을 카드 · 전투원)</summary>
        void OpenPicker(MapNode n, EventDef ev, EventOption opt)
        {
            CloseModal();
            var list = JourneyEvents.Candidates(run, opt.Pick);
            bool cards = opt.Pick == EventPick.EpiphanyCard || opt.Pick == EventPick.CollectCard || opt.Pick == EventPick.RemoveCard || opt.Pick == EventPick.DuplicateCard;
            bool divineMember = opt.Pick == EventPick.EpiphanyMember && JourneyEvents.EpiCardDivine(run); // 전부 강화됨 → 무작위 초강화
            bool divine = opt.Pick == EventPick.EpiphanyCard && JourneyEvents.EpiCardDivine(run); // 전부 강화됨 → 초강화
            string title = divine ? "초강화할 카드를 고르세요"
                : divineMember ? "초강화를 받을 전투원을 고르세요"
                : opt.Pick == EventPick.EpiphanyCard ? "강화할 카드를 고르세요"
                : opt.Pick == EventPick.CollectCard ? "얻을 카드를 고르세요"
                : opt.Pick == EventPick.RemoveCard ? "뺄 카드를 고르세요"
                : opt.Pick == EventPick.DuplicateCard ? "복제할 카드를 고르세요"
                : opt.Pick == EventPick.ReviveMember ? "복귀시킬 전투원을 고르세요"
                : opt.Pick == EventPick.CommonMember ? "공용 카드를 받을 전투원을 고르세요" : "전투원을 고르세요";
            if (cards)
            {
                string Info(CardDef def) => divine
                    ? "초강화 (종류는 다음 전투 시작 때 고름) · 강화 효과: " + (string.IsNullOrEmpty(def.DescEpiphany) ? def.Desc : def.DescEpiphany)
                    : opt.Pick == EventPick.EpiphanyCard
                    ? "강화 후: " + (string.IsNullOrEmpty(def.DescEpiphany) ? def.Desc : def.DescEpiphany)
                    : opt.Pick == EventPick.RemoveCard ? $"지금 {run.OwnedCount(def)}장 → {run.OwnedCount(def) - 1}장 · {def.Desc}"
                    : opt.Pick == EventPick.DuplicateCard ? $"지금 {run.OwnedCount(def)}장 → {run.OwnedCount(def) + 1}장 · {def.Desc}"
                    : $"지금 {run.OwnedCount(def)}/{def.Copies}장 · {def.Desc}";
                CardPickPanel($"{ev.Title} · {title}", list.OfType<CardDef>().ToList(), def => $"{CardView.OwnerName(def.Owner)} · 코스트 {def.Cost}", def => OneLine(Info(def), 86),
                    def => Resolve(ev, opt, def), () => OpenEvent(n));
                return;
            }

            // 전투원 고르기: 한 줄로 늘어놓음. 터치: 제목 116 + 칸 + [뒤로] 136
            int cols = Mathf.Max(1, list.Count);
            float cellW = MemberCellW, cellH = MemberCellH;
            float w = Mathf.Max(760f, cols * (cellW + 10f) + 50f), h = Touch ? 116f + cellH + 16f + 136f : 190f + cellH + 10f;
            var panel = ModalPanel($"{ev.Title} · {title}", new Vector2(w, h), out modal, "전투원 고르기");
            for (int i = 0; i < list.Count; i++)
            {
                var ch = (CharacterDef)list[i];
                float x = (w - cols * (cellW + 10f) + 10f) / 2f + i * (cellW + 10f);
                string state = opt.Pick == EventPick.ReviveMember
                    ? $"복귀 시 체력 {Mathf.Max(1, Mathf.CeilToInt(run.MaxHpOf(ch) * RunState.ReviveHpRatio))}/{run.MaxHpOf(ch)}"
                    : opt.Pick == EventPick.CommonMember ? $"공용 카드 {run.CommonCards.Count(e => e.Owner == ch.Id)}장"
                    : divineMember ? $"초강화할 수 있는 카드 {JourneyEvents.ActiveDivineCandidates(run, ch.Id).Count}종"
                    : $"강화할 수 있는 카드 {run.EpiphanyCandidates(ch.Id).Count}종";
                var btn = MemberCell(panel, ch, state, new Vector2(x, Touch ? h - 116f : h - 100f), new Vector2(cellW, cellH));
                btn.onClick.AddListener(() => { Deselect(); Resolve(ev, opt, ch); });
            }
            BackButton(panel, w, () => OpenEvent(n));
        }

        void Resolve(EventDef ev, EventOption opt, object pick)
        {
            string result = JourneyEvents.Choose(run, opt, pick, rng);
            if (result == null) { Toast("지금은 고를 수 없어요", MenuKit.Warn); return; }
            CloseModal();
            Rebuild();
            // 터치: 글자 13pt (길면 11pt까지), 창과 [확인]을 키움
            float pw = MobileUI.PanelW(900f, 0.6f, 1200f, 1700f), ph = Touch ? 540f : 340f;
            var panel = ModalPanel(ev.Title, new Vector2(pw, ph), out modal, "결과");
            if (Touch && guide != null) panel.anchoredPosition = new Vector2(960f, ph / 2f + 16f); // 튜토리얼: 위쪽은 말풍선 자리 ([확인]을 가리지 않게)
            var text = UIKit.Label("Result", panel, $"<b>{opt.Label}</b>\n\n<color={SteamKit.BrassHex}>{result}</color>", Fs(24, TFoot), SteamKit.Ink, TextAnchor.MiddleCenter);
            if (Touch)
            {
                UIKit.Place(text.rectTransform, new Vector2(pw / 2f, 290), new Vector2(pw - 100f, 250));
                FitLine(text, UIKit.MinFont);
            }
            else UIKit.Place(text.rectTransform, new Vector2(450, 185), new Vector2(820, 140));
            var ok = MenuKit.Button(panel, "확인", MenuKit.Kind.Primary, new Vector2(pw / 2f, Touch ? 86f : 58f), new Vector2(Touch ? 320f : 240f, Touch ? 112f : 60f), () => { CloseModal(); Resume(); },
                new Vector2(0.5f, 0.5f), Fs(22, TBody));
            ok.name = "Ok";
            TouchFont(ok, TBody);
        }

        // ───────────────────────────── 장비 획득 ─────────────────────────────
        /// <summary>얻은 장비를 누구에게 줄지 고르거나, 추출해서 톱니로 바꿈</summary>
        void OpenLoot()
        {
            var loot = run.PendingLoot;
            if (loot == null) return;
            CloseModal();
            // 터치 (2026-12-13): 글자가 11pt 이상이라 창을 넓히고 줄을 높임. 배치는 같음: 왼쪽 = 얻은 장비 · 안내 · [추출], 오른쪽 = 전투원마다 이름 줄 + 장비 3칸.
            // 터치의 찬 장비 칸은 이름 · "교체" · 효과(두 줄)를 따로 놓음 (한 글상자에 크기를 섞어 넣으면 11pt 아래로 줄어듦)
            bool t = Touch;
            float W = MobileUI.PanelW(1340f, 0.94f, 1760f, 2700f), RowPitch = t ? 206f : 152f, RowH = t ? 196f : 140f, topH = t ? 126f : 110f;
            float leftW = t ? Mathf.Clamp(W * 0.3f, 520f, 760f) : 430f, cardH = t ? 440f : 330f, rowX = 40f + leftW + 30f, rowW = W - rowX - 40f, cw = leftW - 50f;
            float H = Mathf.Max(t ? 960f : 700f, topH + run.Party.Count * RowPitch + (t ? 20f : 30f));
            int capF = Fs(16, TCap2), smallF = Fs(15, TCap2);
            var panel = ModalPanel("장비 획득 · 누구에게 장착할까요?", new Vector2(W, H), out modal, "장비 획득");

            // 왼쪽: 얻은 장비
            var card = SteamKit.Frame("Item", panel, SteamKit.PanelLook("장비 명판"), SteamKit.Soot, SteamKit.BrassHi);
            UIKit.Place(card.rectTransform, new Vector2(40, H - topH), new Vector2(leftW, cardH), new Vector2(0, 1));
            var name = UIKit.Label("Name", card.transform, loot.Name, Fs(30, TBody), SteamKit.BrassHi, TextAnchor.UpperLeft, FontStyle.Bold);
            name.font = UIKit.TitleFont;
            UIKit.Place(name.rectTransform, new Vector2(26, cardH - 26f), new Vector2(cw, t ? 62f : 40f), new Vector2(0, 1));
            FitLine(name, t ? UIKit.Pt(TCap1) : 20);
            var role = UIKit.Label("Role", card.transform, RoleName(loot.Role), capF, SteamKit.Ink3, TextAnchor.UpperLeft);
            UIKit.Place(role.rectTransform, new Vector2(26, cardH - (t ? 94f : 70f)), new Vector2(cw, t ? 72f : 24f), new Vector2(0, 1));
            string wearer = t ? $"<color={SteamKit.Ink3Hex}>(착용자)</color>" : $"<size=15><color={SteamKit.Ink3Hex}>(착용자)</color></size>";
            int statF = Fs(22, TFoot);
            var stat = UIKit.Label("Stat", card.transform,
                (loot.Hp > 0 ? $"<color={SteamKit.CopperHex}>체력 +{loot.Hp}</color>  {wearer}\n\n" : "") + $"<b>{loot.Desc}</b>",
                statF, SteamKit.Ink, TextAnchor.UpperLeft);
            float statTop = t ? 172f : 110f;
            UIKit.Place(stat.rectTransform, new Vector2(26, cardH - statTop), new Vector2(cw, cardH - statTop - 24f), new Vector2(0, 1));
            stat.resizeTextForBestFit = true;
            stat.resizeTextMinSize = t ? UIKit.MinFont + 1 : 15;
            stat.resizeTextMaxSize = statF;
            var hint = UIKit.Label("Hint", panel,
                "빈 칸을 누르면 장착해요. 이미 낀 장비를 누르면 그 장비와 교체하고, 빼낸 장비는 추출돼요.\n파티 효과는 착용자가 전투에서 쓰러지면 끊겨요.",
                capF, SteamKit.Ink3, TextAnchor.UpperLeft);
            float hintTop = H - topH - cardH - (t ? 14f : 16f), extractH = t ? 112f : 60f;
            UIKit.Place(hint.rectTransform, new Vector2(40, hintTop), new Vector2(leftW, t ? hintTop - 40f - extractH - 12f : 136f), new Vector2(0, 1));
            if (t) FitLine(hint, capF);
            // 이미 낀 장비 칸에 마우스를 올리면 안내 문구 자리에 빠지게 될 장비의 전체 효과 (2026-11-30)
            string hintText = hint.text;
            System.Action<EquipDef, CharacterDef> showSwap = (q, who) =>
            {
                if (hint == null) return;
                hint.text = q == null ? hintText
                    : $"<color={SteamKit.SignalHex}><b>교체하면 빠지는 장비</b></color>  <color={SteamKit.Ink3Hex}>{who.Name}</color>\n<color=#EFE6D6><b>{q.Name}</b> · {run.EquipText(q)}</color>";
            };

            var extract = UIKit.Btn("Extract", panel, $"추출  <color={SteamKit.BrassHex}>톱니 +{Equipment.ExtractValue}</color>", MenuKit.Surface2, MenuKit.Danger, Fs(22, TSub));
            UIKit.Place((RectTransform)extract.transform, new Vector2(40, 40), new Vector2(leftW, extractH), Vector2.zero);
            TouchFont(extract, TSub);
            extract.onClick.AddListener(() =>
            {
                Deselect();
                run.PendingLoot = null;
                run.Cogs += Equipment.ExtractValue;
                Toast($"{loot.Name} 추출 · 톱니 +{Equipment.ExtractValue}", SteamKit.BrassHi);
                CloseModal();
                Rebuild();
                Resume();
            });

            // 오른쪽: 전투원마다 장비 3칸
            var best = Equipment.Recommend(run, loot);
            for (int i = 0; i < run.Party.Count; i++)
            {
                var ch = run.Party[i];
                float top = H - topH - i * RowPitch;
                bool excluded = run.IsExcluded(ch);
                var row = SteamKit.Frame("Row", panel, SteamKit.PanelLook("장착 줄"), ch == best ? Color.Lerp(SteamKit.Soot, SteamKit.Brass, 0.14f) : A(SteamKit.Soot, 0.7f),
                    ch == best ? SteamKit.BrassHi : A(SteamKit.Brass, 0.35f));
                UIKit.Place(row.rectTransform, new Vector2(rowX, top), new Vector2(rowW, RowH), new Vector2(0, 1));
                float headY = RowH - (t ? 32f : 26f);
                Face(row.transform, ch, t ? 44 : 34, new Vector2(t ? 50 : 43, headY), excluded);
                string hex = ColorUtility.ToHtmlStringRGB(UIKit.Hex(ch.Rgb));
                string star = ch.Id == run.LeaderId ? $"<color={SteamKit.BrassHex}>★</color> " : "";
                int whoF = Fs(21, TFoot);
                var who = UIKit.Label("Who", row.transform,
                    $"{star}<color=#{hex}><b>{ch.Name}</b></color>   <size={smallF}><color={SteamKit.Ink3Hex}>" +
                    (excluded ? "파티에서 제외 (복귀하면 적용)" : $"체력 {run.StartHp(ch)}/{run.MaxHpOf(ch)}") + "</color></size>" +
                    (ch == best ? $"   <size={smallF}><color={MenuKit.WarnHex}><b>추천</b></color></size>" : ""),
                    whoF, SteamKit.Ink, TextAnchor.MiddleLeft);
                UIKit.Place(who.rectTransform, new Vector2(t ? 92 : 76, headY), new Vector2(rowW - (t ? 112f : 100f), whoF + (t ? 10 : 9)), new Vector2(0, 0.5f));

                var equips = run.EquipsOf(ch.Id);
                float slotGap = 10f, slotW = t ? (rowW - 40f - (Equipment.Slots - 1) * slotGap) / Equipment.Slots : 246f, slotH = t ? 124f : 80f;
                for (int s = 0; s < Equipment.Slots; s++)
                {
                    bool filled = s < equips.Count;
                    bool firstEmpty = s == equips.Count;
                    // 2026-11-30 사용자 요청: 이미 낀 장비는 이름 아래에 효과도 보여 줌 (교체할 때 무엇이 빠지는지 알 수 있게)
                    string label = filled ? (t ? "" : $"<b>{equips[s].Name}</b>  <size=12><color={SteamKit.SignalHex}>교체</color></size>\n<size=13><color={SteamKit.Ink2Hex}>{run.EquipText(equips[s], brief: true)}</color></size>")
                        : firstEmpty ? $"<color={SteamKit.CopperHex}><b>여기에 장착</b></color>" : $"<color={SteamKit.Ink3Hex}>빈 칸</color>";
                    var btn = UIKit.Btn("Slot", row.transform, label, filled ? MenuKit.Surface3 : firstEmpty ? Color.Lerp(SteamKit.Soot, SteamKit.Copper, 0.26f) : SteamKit.Soot, SteamKit.Ink, filled ? 16 : 17);
                    UIKit.Place((RectTransform)btn.transform, new Vector2(20 + s * (slotW + slotGap), 10), new Vector2(slotW, slotH), Vector2.zero);
                    // 칸마다 다른 테두리 (전투원 × 칸). 찬 칸 = 황동 선, 장착할 칸 = 산화 구리 선, 아직 못 쓰는 칸 = 흐린 선
                    SteamKit.Skin(btn.GetComponent<Image>(), TileLook(i * Equipment.Slots + s), filled ? A(SteamKit.Brass, 0.85f) : firstEmpty ? SteamKit.CopperHi : A(SteamKit.Ink, 0.14f));
                    if (t)
                    {
                        TouchFont(btn, firstEmpty ? TFoot : TCap1);
                        if (filled)
                        {
                            int eqF = UIKit.Pt(TCap1);
                            var swap = UIKit.Label("Swap", btn.transform, $"<color={SteamKit.SignalHex}>교체</color>", capF, SteamKit.Ink, TextAnchor.MiddleRight);
                            UIKit.Place(swap.rectTransform, new Vector2(slotW - 14f, slotH - 8f), new Vector2(66, eqF + 8), new Vector2(1, 1));
                            var en = UIKit.Label("Name", btn.transform, equips[s].Name, eqF, SteamKit.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                            UIKit.Place(en.rectTransform, new Vector2(14, slotH - 8f), new Vector2(slotW - 28f - 72f, eqF + 8), new Vector2(0, 1));
                            FitLine(en, capF);
                            var ef = UIKit.Label("Effect", btn.transform, run.EquipText(equips[s], brief: true), capF, SteamKit.Ink2, TextAnchor.UpperLeft);
                            UIKit.Place(ef.rectTransform, new Vector2(14, slotH - 8f - (eqF + 8)), new Vector2(slotW - 28f, 75), new Vector2(0, 1));
                            FitLine(ef, capF);
                        }
                    }
                    if (filled)
                    {
                        var lt = btn.GetComponentInChildren<Text>();
                        lt.lineSpacing = 0.95f;
                        lt.rectTransform.offsetMin = new Vector2(12, 4);
                        lt.rectTransform.offsetMax = new Vector2(-12, -4);
                        var q = equips[s];
                        var owner = ch;
                        btn.gameObject.AddComponent<HoverRelay>().OnHover = on => showSwap(on ? q : null, owner);
                        PressTimer.On(btn); // 터치: 누르고 있는 동안 비교가 보이고, 길게 눌렀다 떼면 교체하지 않음 (2026-12-07 모바일)
                    }
                    btn.interactable = filled || firstEmpty;
                    int slot = filled ? s : -1;
                    var member = ch;
                    btn.onClick.AddListener(() =>
                    {
                        if (PressTimer.EatClick(btn)) return; // 길게 눌러 비교만 봄
                        Deselect();
                        var removed = run.Equip(member, loot, slot);
                        run.PendingLoot = null;
                        if (removed != null)
                        {
                            run.Cogs += Equipment.ExtractValue;
                            Toast($"{member.Name}: {removed.Name} → {loot.Name} (추출 톱니 +{Equipment.ExtractValue})", SteamKit.BrassHi);
                        }
                        else Toast($"{member.Name}: {loot.Name} 장착", SteamKit.BrassHi);
                        CloseModal();
                        Rebuild();
                        Resume();
                    });
                }
            }
        }

        static string RoleName(EquipRole r)
        {
            switch (r)
            {
                case EquipRole.Attack: return "공격 장비 · 피해를 주는 전투원에게";
                case EquipRole.Defense: return "방어 장비 · 자주 쓰러지는 전투원에게";
                case EquipRole.Support: return "지원 장비 · 회복 카드를 가진 전투원에게";
                default: return "기관 장비 · 누가 껴도 파티 전체에 적용";
            }
        }

        // ───────────────────────────── 이벤트 삽화 (2026-12-06) ─────────────────────────────
        /// <summary>이벤트 id → 삽화 파일 (Resources/Backgrounds, Docs/Art/적_배경_AI주문서.md). 상점은 "event_shop"</summary>
        static string EventArtKey(string eventId)
        {
            switch (eventId)
            {
                case JourneyEvents.WorkshopId: return "event_workshop";
                case "tinker": return "event_engineer";
                case "cargo": return "event_freight";
                case "spring": return "event_spring";
                case "broker": return "event_broker";
                case "overload": return "event_overload";
                case "archive": return "event_archive";
                case "scrapper": return "event_crusher";
                case "printer": return "event_printer";
                case "deal": return "event_deal";
                default: return null;
            }
        }

        // ───────────────────────────── 헬퍼 ─────────────────────────────
        /// <summary>가운데 창 (카드 · 전투원 고르기, 결과, 장비 획득). look = 쓰임 이름: 쓰임마다 테두리가 다름 (SteamKit.PanelLook)</summary>
        RectTransform ModalPanel(string title, Vector2 size, out GameObject root, string look = null)
        {
            var dim = UIKit.Img("ModalDim", modalLayer, null, new Color(0, 0, 0, 0.72f));
            UIKit.Stretch(dim.rectTransform); MobileUI.Bleed(dim); // 넓은 화면: 무대 밖 좌우까지 덮음
            dim.raycastTarget = true;
            root = dim.gameObject;
            var panel = SteamKit.Frame("Panel", dim.transform, SteamKit.PanelLook("창:" + (look ?? title)), SteamKit.Panel, SteamKit.Brass);
            UIKit.Place(panel.rectTransform, new Vector2(960, 540), size);
            // 터치: 제목 20pt (길면 12pt까지 줄어듦), 제목 칸 높이 116 (내용은 창 위에서 116 아래부터)
            var tt = UIKit.Label("Title", panel.transform, title, Fs(30, T3), SteamKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            tt.font = UIKit.TitleFont;
            UIKit.Place(tt.rectTransform, new Vector2(size.x / 2, size.y - (Touch ? 60f : 46f)), new Vector2(size.x - 60, Touch ? 76f : 44f));
            FitLine(tt, Touch ? UIKit.Pt(TCap1) : 20);
            return panel.rectTransform;
        }

        /// <summary>
        /// 터치: 버튼 글자 크기를 여기서 정함 (TouchGrow가 다시 키우지 않게 떼고, 상자보다 길면 min 단계까지만 줄어듦) + 누르는 범위를 122 (44pt)까지 넓힘.
        /// 자리 · 크기를 잡은 뒤에 부름. 컴퓨터는 그대로
        /// </summary>
        static Button TouchFont(Button b, UIKit.TypeStyle style, UIKit.TypeStyle min = TCap2)
        {
            if (!Touch || b == null) return b;
            TouchGrow.Skip(b);
            var tr = b.transform.Find("Text");
            var t = tr != null ? tr.GetComponent<Text>() : null;
            if (t != null)
            {
                t.fontSize = UIKit.Pt(style);
                FitLine(t, UIKit.Pt(min));
            }
            var g = b.GetComponent<Graphic>();
            if (g != null)
            {
                var size = ((RectTransform)b.transform).sizeDelta;
                float px = Mathf.Max(6f, (UIKit.MinTouch - size.x) * 0.5f), py = Mathf.Max(6f, (UIKit.MinTouch - size.y) * 0.5f);
                g.raycastPadding = new Vector4(-px, -py, -px, -py);
            }
            return b;
        }

        void CloseModal()
        {
            if (modal != null) Destroy(modal);
            modal = null;
            partySheetOpen = false;
        }

        static Text Label(RectTransform parent, string text, int size, Vector2 pos, Vector2 box, TextAnchor anchor, FontStyle style, Color? color = null, Vector2? pivot = null)
        {
            var t = UIKit.Label("Label", parent, text, size, color ?? SteamKit.Ink, anchor, style);
            UIKit.Place(t.rectTransform, pos, box, pivot ?? new Vector2(0, 0.5f));
            return t;
        }

        /// <summary>위에서부터 쌓는 글 (부모의 왼쪽 위에서 x, y만큼). 폭에 맞춰 줄바꿈하고 높이를 돌려줌. serif = 제목용 명조</summary>
        static float Para(Transform parent, string text, int size, Color color, float x, float y, float width, FontStyle style = FontStyle.Normal, bool serif = false)
        {
            var t = UIKit.Label("Para", parent, text, size, color, TextAnchor.UpperLeft, style);
            if (serif) t.font = UIKit.TitleFont;
            t.lineSpacing = 1.1f;
            MenuKit.Top(t.rectTransform, x, y, new Vector2(width, 10));
            float h = t.preferredHeight;
            t.rectTransform.sizeDelta = new Vector2(width, h);
            return h;
        }

        /// <summary>한 줄 글자: 상자보다 길면 min 크기까지 줄어듦 (넘치거나 잘리지 않게)</summary>
        static void FitLine(Text t, int min)
        {
            if (Touch)
            {
                // 상자에 맞춰 줄어드는 글자는 화면 픽셀 단위로 내림돼서 (1600px 화면 점검에서 2~3%) 정한 크기보다 조금 작게 그려짐 →
                // 11pt(30)에 걸친 글자는 줄이지 않고 (줄바꿈 · 넘치면 잘림), 줄어드는 글자도 31 아래로는 안 내려가게
                if (t.fontSize <= UIKit.MinFont + 1)
                {
                    t.horizontalOverflow = HorizontalWrapMode.Wrap;
                    t.verticalOverflow = VerticalWrapMode.Truncate;
                    return;
                }
                min = Mathf.Max(min, UIKit.MinFont + 1);
            }
            t.resizeTextForBestFit = true;
            t.resizeTextMaxSize = t.fontSize;
            t.resizeTextMinSize = Mathf.Min(min, t.fontSize);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        /// <summary>
        /// 선로: 칸과 칸을 잇는 선. 양 끝을 칸의 반지름(ra · rb)만큼 비워서 선이 메달 · 고리와 겹치지 않음.
        /// ties = 침목 무늬 (지나온 길에만: 선을 가로지르는 짧은 금이 일정한 간격으로)
        /// </summary>
        static void Rail(RectTransform parent, Vector2 a, float ra, Vector2 b, float rb, Color color, float width, bool ties = false)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len <= ra + rb + 4f) return;
            a += d / len * ra;
            len -= ra + rb;
            var img = UIKit.Img("Rail", parent, null, color);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0, 0.5f);
            rt.anchoredPosition = a;
            rt.sizeDelta = new Vector2(len, width);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            if (!ties) return;
            const float step = 15f;
            for (float at = 8f; at < len - 6f; at += step)
            {
                var tie = UIKit.Img("Tie", rt, null, new Color(color.r, color.g, color.b, color.a * 0.75f));
                tie.rectTransform.anchorMin = tie.rectTransform.anchorMax = new Vector2(0, 0.5f);
                tie.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                tie.rectTransform.sizeDelta = new Vector2(3f, 13f);
                tie.rectTransform.anchoredPosition = new Vector2(at, 0);
            }
        }

        static void LeftAlign(Button btn)
        {
            var t = btn.GetComponentInChildren<Text>();
            t.alignment = TextAnchor.MiddleLeft;
            t.rectTransform.offsetMin = new Vector2(28, 2);
            t.rectTransform.offsetMax = new Vector2(-14, -2);
        }

        /// <summary>줄바꿈을 없애고 너무 길면 자름 (고르기 칸에 카드 설명을 두 줄 안으로 보여 주려고)</summary>
        static string OneLine(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\n", " ");
            return s.Length > max ? s.Substring(0, max) + "…" : s;
        }

        static void Deselect()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        void Toast(string msg, Color color) => StartCoroutine(ToastRoutine(msg, color));

        IEnumerator ToastRoutine(string msg, Color color)
        {
            int slot = activeToasts++;
            int font = Fs(22, TFoot);
            var t = UIKit.Label("Toast", toastLayer, msg, font, color, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Place(t.rectTransform, new Vector2(960, (Touch ? 44 : 35) + (slot % 3) * (font + 12)), new Vector2(Touch ? 1600 : 1200, font + 10));
            if (Touch) FitLine(t, UIKit.MinFont);
            UIKit.AddOutline(t, new Color(0, 0, 0, 0.9f), 2f);
            for (float e = 0; e < 2.4f; e += Time.unscaledDeltaTime)
            {
                t.color = new Color(color.r, color.g, color.b, 1f - Mathf.Clamp01((e - 1.8f) / 0.6f));
                yield return null;
            }
            activeToasts--;
            Destroy(t.gameObject);
        }
    }
}
