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
    /// 배치 기준은 1920x1080, 좌하단 원점. 가로로 긴 휴대폰에서는 X0 ~ X1이 무대 밖까지 넓어짐 (MobileUI.SpreadK)
    /// </summary>
    public partial class JourneyMapView : MonoBehaviour
    {
        // ───────── 배치 ─────────
        const float Margin = 60f, HeaderY = 1010f, HeaderH = 90f;
        const float PanelBottom = 150f, PanelTop = 950f, SheetBottom = 40f, SheetGap = 24f, BandY = 88f, BandH = 80f;
        const float StartX = 70f;
        static bool Touch => MobileUI.Active;
        /// <summary>터치: 글자를 1.25배 (휴대폰에서 읽히는 크기)</summary>
        static int F(int size) => Touch ? Mathf.RoundToInt(size * 1.25f) : size;
        static float SheetW => Touch ? 640f : 520f;
        // 칸 그림은 88 ~ 92, 터치에서 누르는 영역은 둘레로 넓혀 108 (97 이상)
        static float NodeSize => Touch ? 92f : 88f;
        static float BossSize => Touch ? 136f : 128f;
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

            // 휴대폰: 화면 양 끝까지 (2026-12-07). 요소를 밀어내는 MobileUI.Spread 대신 같은 배율로 처음부터 넓게 배치함:
            // 늘어난 폭은 전부 지도가 가져가고 시트 · 버튼은 오른쪽 끝에 붙음
            float half = 960f * MobileUI.SpreadK;
            X0 = 960f - half + Margin;
            X1 = 960f + half - Margin;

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
            float W = X1 - X0, cy = HeaderH / 2f;
            var bar = UIKit.Rect("Header", root);
            UIKit.Place(bar, new Vector2(X0, HeaderY - cy), new Vector2(W, HeaderH), Vector2.zero);

            float titleW = Touch ? 300f : 250f;
            string where = $"{map.Act}막 · " + (map.Current == null ? "출발 전" : $"{map.Floor}층");
            MenuKit.Label(bar, where, MenuKit.Title, SteamKit.Ink, new Vector2(0, cy + 15), new Vector2(titleW, 46), TextAnchor.MiddleLeft, FontStyle.Bold);
            string sub = (map.BossCleared ? "보스 격파" : $"보스까지 {JourneyMap.Layers - map.Floor}층") + $" · {run.BattlesWon}승";
            MenuKit.Label(bar, sub, F(16), SteamKit.Ink3, new Vector2(2, cy - 25), new Vector2(titleW, F(16) + 8));

            // 오른쪽 끝부터: [여정 포기] [파티 · 장비] 톱니
            float quitW = Touch ? 240f : 190f, partyW = Touch ? 230f : 200f;
            MenuKit.Button(bar, run.IsTutorial ? "튜토리얼 나가기" : abandonArmed ? "한 번 더: 포기" : "여정 포기", MenuKit.Kind.Destructive, new Vector2(W, cy), new Vector2(quitW, MenuKit.ButtonH), () =>
            {
                if (run.IsTutorial) { JourneyTutorialQuit(true); return; } // 튜토리얼은 잃을 것이 없어서 묻지 않고 나감
                if (!abandonArmed) { abandonArmed = true; Rebuild(); return; }
                SaveSelect.Open(modalLayer, run, () => { MainMenuView.Open(false); Destroy(gameObject); }); // 세이브 데이터로 남길 전투원부터
            }, new Vector2(1, 0.5f));
            var party = MenuKit.Button(bar, "파티 · 장비", MenuKit.Kind.Secondary, new Vector2(W - quitW - 16f, cy), new Vector2(partyW, MenuKit.ButtonH), OpenPartySheet, new Vector2(1, 0.5f));
            party.name = "PartyButton";

            float cogR = W - quitW - 16f - partyW - 30f;
            float cogL = CogCount(bar, new Vector2(cogR, cy));

            // 파티: 얼굴(캐릭터마다 다른 고리) + 체력 숫자 · 막대
            float px0 = titleW + 24f, px1 = cogL - 28f;
            int count = run.Party.Count;
            float face = Touch ? 58f : 52f;
            float slot = Mathf.Min((px1 - px0) / Mathf.Max(1, count), Touch ? 300f : 240f);
            for (int i = 0; i < count; i++)
            {
                var ch = run.Party[i];
                float x = px0 + i * slot;
                bool excluded = run.IsExcluded(ch);
                int hp = run.StartHp(ch), max = run.MaxHpOf(ch);
                float ratio = max > 0 && !excluded ? (float)hp / max : 0f;
                Face(bar, ch, face, new Vector2(x + face * 0.64f, cy), excluded);
                float tx = x + face * 1.28f + 10f, tw = Mathf.Max(60f, slot - face * 1.28f - 26f);
                string star = ch.Id == run.LeaderId ? $"<color={SteamKit.BrassHex}>★</color> " : "";
                string text = excluded ? $"<color={SteamKit.SignalHex}>전투 불능</color>"
                    : $"{star}{(ratio <= 0.25f ? $"<color={SteamKit.SignalHex}>{hp}</color>" : hp.ToString())}<color={SteamKit.Ink3Hex}>/{max}</color>";
                var t = MenuKit.Label(bar, text, F(16), SteamKit.Ink, new Vector2(tx, cy + 12), new Vector2(tw, F(16) + 8), TextAnchor.MiddleLeft, FontStyle.Bold);
                FitLine(t, 12);
                HpBar(bar, new Vector2(tx, cy - 14), Mathf.Min(tw, Touch ? 150f : 124f), ratio);
            }
        }

        /// <summary>톱니 아이콘 + "톱니 n" (오른쪽 가운데 기준). 그린 것의 왼쪽 끝 x를 돌려줌</summary>
        float CogCount(Transform parent, Vector2 rightCenter)
        {
            var num = MenuKit.Label(parent, $"톱니 {run.Cogs}", F(24), SteamKit.BrassHi, rightCenter, new Vector2(240, F(24) + 10), TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(1, 0.5f));
            float w = num.preferredWidth, icon = Touch ? 40f : 34f;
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
            const float W = 1160f, RowH = 168f;
            float H = 110f + run.Party.Count * RowH + 70f;
            var panel = MenuKit.Sheet(modalLayer, "파티 · 장비", new Vector2(W, H), ClosePartySheet, out modal);
            partySheetOpen = true;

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
            MenuKit.Label(panel, $"덱 {cards}장 · 평균 코스트 {(cards > 0 ? cost / cards : 0f):0.0} · 파티 효과 장비는 착용자가 전투에서 쓰러지면 끊겨요",
                MenuKit.Caption, MenuKit.Text2, new Vector2(40, 40), new Vector2(W - 80, 24));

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
                MenuKit.Label(panel, $"카드 {owned}/{total}장 · 강화 {epi}종", MenuKit.Caption, MenuKit.Text2, new Vector2(118, top - 46), new Vector2(360, 22));
                MenuKit.Label(panel, excluded ? $"<color={SteamKit.SignalHex}>전투 불능 · 파티에서 제외</color>" : $"체력 {hp}/{max}", MenuKit.Body, MenuKit.Text,
                    new Vector2(W - 40, top - 18), new Vector2(360, 30), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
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
            float legendH = Touch ? 60f : 54f;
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
            float labelH = F(16) + 10f, tagH = (Touch ? 18 : 16) + 8f, ringR = NodeSize * 0.66f;
            float yLow = 8f + ringR, yHigh = vh - labelH - 8f - tagH - 6f - NodeSize * 0.5f;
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
                Label(body, l == JourneyMap.Layers - 1 ? $"{l + 1}층 · 보스" : $"{l + 1}층", F(16), new Vector2(LayerX(l), vh - labelH / 2f - 2f), new Vector2(LayerStep - 12f, labelH),
                    TextAnchor.MiddleCenter, l == curLayer ? FontStyle.Bold : FontStyle.Normal, l == curLayer ? SteamKit.BrassHi : SteamKit.Ink3, new Vector2(0.5f, 0.5f));

            Color walkedC = A(SteamKit.BrassHi, 0.95f), openC = A(SteamKit.Ink, 0.62f), aheadC = A(SteamKit.Ink, 0.22f), deadC = A(SteamKit.Ink, 0.06f);
            float Reach(MapNode n) => SizeOf(n) * (n == cur || reachable.Contains(n) ? 0.66f : 0.5f) + 5f; // 선은 칸(고리) 바깥에서 끝남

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
            Label(body, "출발", F(16), startPos + new Vector2(0, -(26f + F(16) / 2f)), new Vector2(90, F(16) + 8), TextAnchor.MiddleCenter, FontStyle.Normal,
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
                UIKit.Place(glow.rectTransform, NodePos(n), Vector2.one * SizeOf(n) * 1.8f);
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
                float hitPad = can ? (Touch ? 16f : 8f) : 0f;
                var holder = UIKit.Rect("Node", body);
                UIKit.Place(holder, pos, new Vector2(size + hitPad, size + hitPad));
                if (!nodeUis.TryGetValue(n.Id, out var ui)) ui = new NodeUi { Node = n, Size = size };
                ui.Root = holder;
                if (can)
                {
                    ui.Ring = UIKit.Img("Ring", holder, UIKit.RingThin, SteamKit.BrassHi);
                    ui.Ring.rectTransform.sizeDelta = Vector2.one * size * 1.18f;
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
                var chip = SteamKit.Chip(body, "현재 위치", SteamKit.Brass, SteamKit.OnBrass, Touch ? 18 : 16, out _);
                UIKit.Place(chip, NodePos(cur) + new Vector2(0, SizeOf(cur) * (cur.Kind == NodeKind.Boss ? 0.5f : 0.47f) + tagH / 2f + 2f), chip.sizeDelta);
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
                ui.Ring.rectTransform.sizeDelta = Vector2.one * ui.Size * (sel ? 1.32f : 1.18f);
                if (ui.Glow != null)
                {
                    ui.Glow.color = A(SteamKit.BrassHi, sel ? 0.6f : 0.28f);
                    ui.Glow.rectTransform.sizeDelta = Vector2.one * ui.Size * (sel ? 2.1f : 1.8f);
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
            float m = Touch ? 44f : 38f, x = 26f, cy = h / 2f + 6f;
            var entries = new List<(NodeKind kind, bool shop, string name)>
            {
                (NodeKind.Battle, false, KindName(NodeKind.Battle)), (NodeKind.Elite, false, KindName(NodeKind.Elite)), (NodeKind.Event, false, KindName(NodeKind.Event)),
                (NodeKind.Workshop, false, KindName(NodeKind.Workshop)), (NodeKind.Shop, false, KindName(NodeKind.Shop)), (NodeKind.Workshop, true, "정비소 + 상점"), (NodeKind.Boss, false, KindName(NodeKind.Boss)),
            };
            foreach (var e in entries)
            {
                var mv = NodeMedalOf(panel, e.kind, e.shop, m);
                UIKit.Place(mv.Root, new Vector2(x + m / 2f, cy), new Vector2(m, m));
                var t = Label(panel, e.name, F(16), new Vector2(x + m + 8f, cy), new Vector2(260, F(16) + 8), TextAnchor.MiddleLeft, FontStyle.Normal, SteamKit.Ink2);
                float w = t.preferredWidth;
                t.rectTransform.sizeDelta = new Vector2(w + 4f, F(16) + 8);
                x += m + 8f + w + 26f;
            }
            float room = pw - 26f - x;
            string hint = MobileUI.Pick("끌거나 휠을 굴려 앞뒤 층 보기", "끌어서 앞뒤 층 보기");
            var ht = Label(panel, hint, F(16), new Vector2(pw - 26f, cy), new Vector2(Mathf.Max(10f, room), F(16) + 8), TextAnchor.MiddleRight, FontStyle.Normal, SteamKit.Ink3, new Vector2(1, 0.5f));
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
            float W = MapRight - X0, cy = BandH / 2f;
            var band = UIKit.Rect("Band", root);
            UIKit.Place(band, new Vector2(X0, BandY - cy), new Vector2(W, BandH), Vector2.zero);
            bandRt = band;
            Label(band, "진행", F(16), new Vector2(4, cy), new Vector2(70, F(16) + 8), TextAnchor.MiddleLeft, FontStyle.Normal, SteamKit.Ink3);
            var rest = Enumerable.Range(0, JourneyMap.Layers - 1).Where(l => map.LayerNodes(l).Any() && map.LayerNodes(l).All(n => n.Kind == NodeKind.Workshop)).ToList();
            string tail = (rest.Count > 0 ? string.Join(" · ", rest.Select(l => (l + 1).ToString())) + "층 정비소 · " : "") + $"{JourneyMap.Layers}층 보스";
            var tl = Label(band, tail, F(16), new Vector2(W - 4f, cy), new Vector2(Touch ? 440 : 360, F(16) + 8), TextAnchor.MiddleRight, FontStyle.Normal, SteamKit.Ink3, new Vector2(1, 0.5f));
            float bossM = Touch ? 54f : 46f, restM = Touch ? 40f : 34f;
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
            UIKit.Place(bandWindow, new Vector2(a, BandH / 2f - 15f), new Vector2(Mathf.Max(8f, b - a), 30f), Vector2.zero);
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
            if (n.IsFight)
            {
                var enc = Encounters.ForNode(n, map.Overtime);
                for (int wv = 0; wv < enc.WaveCount; wv++)
                    y += WaveRow(rt, enc.WaveUnits(wv), wv, pad, y, iw) + 8f;
                y += 6f;
                y += Chips(rt, enc, pad, y, iw) + 12f;
                int cogs = n.Kind == NodeKind.Boss ? JourneyMap.CogsBoss : n.Kind == NodeKind.Elite ? JourneyMap.CogsElite : JourneyMap.CogsBattle;
                Para(rt, $"보상  톱니 +{cogs}" + (n.Kind == NodeKind.Elite ? " · 장비 1개" : ""), F(18), SteamKit.BrassHi, pad, y, iw, FontStyle.Bold);
            }
            else Para(rt, NodeBody(n), F(17), SteamKit.Ink2, pad, y, iw);

            if (choices.Count > 1)
                Label(rt, $"갈 수 있는 칸 {choices.Count}곳 · 지도에서 눌러 비교", F(16), new Vector2(w / 2f, pad + bh + 12f + F(16) / 2f), new Vector2(iw, F(16) + 8),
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
            float ch = Para(rt, caption, F(16), Color.Lerp(SteamKit.EnamelOf(kind), SteamKit.Ink, 0.45f), tx, y + 2f, tw, FontStyle.Bold);
            float th = Para(rt, title, F(26), SteamKit.Ink, tx, y + 2f + ch + 4f, tw, FontStyle.Bold, true);
            y += Mathf.Max(m, 2f + ch + 4f + th) + 18f;
            if (!string.IsNullOrEmpty(body)) y += Para(rt, body, F(18), SteamKit.Ink2, pad, y, iw) + 12f;
            return y;
        }

        /// <summary>시트 맨 아래 (오른쪽 아래 엄지 자리)의 황동 주요 버튼. 화면에 하나뿐</summary>
        Button BigButton(RectTransform rt, string name, string label, float pad, float iw, float bh, System.Action onClick)
        {
            var b = UIKit.Btn(name, rt, label, SteamKit.Brass, SteamKit.OnBrass, F(26));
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
            float h = Touch ? 92f : 74f;
            var row = SteamKit.Frame("Wave", parent, FrameLook.All(Corner.Chamfer, 6f, 1.5f), A(SteamKit.Soot, 0.92f), A(SteamKit.Brass, 0.3f));
            MenuKit.Top(row.rectTransform, x, y, new Vector2(w, h));
            float wl = Touch ? 54f : 44f;
            var wave = UIKit.Label("W", row.transform, $"W{index + 1}", F(18), SteamKit.Ink3, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Place(wave.rectTransform, new Vector2(6, 0), new Vector2(wl, h), Vector2.zero);

            var lead = units[Encounters.FirstTarget(units)];
            var order = units.OrderByDescending(u => u == lead ? 3 : u.IsBoss ? 2 : u.IsElite ? 1 : 0).ToList();
            int show = Mathf.Min(order.Count, 3);
            float tw = Touch ? 60f : 48f, tx = 6f + wl + 4f;
            for (int i = 0; i < show; i++)
                EnemyThumb(row.transform, order[i], new Vector2(tx + i * (tw + 4f) + tw / 2f, h / 2f), new Vector2(tw, h - 18f));

            float lx = tx + show * (tw + 4f) + 8f, lw = w - lx - 12f;
            string who = units.Count == 1 ? lead.Name : lead.IsBoss || lead.IsElite ? $"{lead.Name} 외 {units.Count - 1}기" : $"{lead.Name} 등 {units.Count}기";
            int aoe = units.Max(u => u.AoeEvery > 0 ? u.AoeDamage : 0);
            string stats = $"체력 {units.Sum(u => u.MaxHp)} · 공격 {units.Max(u => u.AttackDamage)}" + (aoe > 0 ? $" · 광역 {aoe}" : "");
            var t1 = UIKit.Label("Who", row.transform, who, F(18), SteamKit.Ink, TextAnchor.LowerLeft, FontStyle.Bold);
            UIKit.Place(t1.rectTransform, new Vector2(lx, h / 2f + 1f), new Vector2(lw, h / 2f - 9f), Vector2.zero);
            FitLine(t1, 12);
            var t2 = UIKit.Label("Stats", row.transform, stats, F(16), SteamKit.Ink3, TextAnchor.UpperLeft);
            UIKit.Place(t2.rectTransform, new Vector2(lx, h / 2f - 1f), new Vector2(lw, h / 2f - 9f), new Vector2(0, 1));
            FitLine(t2, 12);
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
            var init = UIKit.Label("Initial", dot.transform, string.IsNullOrEmpty(u.Name) ? "?" : u.Name.Substring(0, 1), Mathf.RoundToInt(d * 0.5f), Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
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
            int font = F(16);
            float rowH = font + 8f, cx = 0f, cy = 0f;
            foreach (var it in items)
            {
                var chip = SteamKit.Chip(parent, it.text, it.bg, it.fg, font, out _);
                float cw = chip.sizeDelta.x;
                if (cx > 0f && cx + cw > w) { cx = 0f; cy += rowH + 8f; }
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
                var hpText = UIKit.Label("Hp", chip.transform, s, F(18), SteamKit.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                hpText.horizontalOverflow = HorizontalWrapMode.Overflow;
                float tw = hpText.preferredWidth, lx = 8f + face * 1.28f + 8f, cw = lx + tw + 16f;
                UIKit.Place(chip.rectTransform, new Vector2(cx, HeaderY), new Vector2(cw, chipH), new Vector2(0, 0.5f));
                UIKit.Place(hpText.rectTransform, new Vector2(lx, chipH / 2f), new Vector2(tw + 6f, F(18) + 8), new Vector2(0, 0.5f));
                Face(chip.transform, ch, face, new Vector2(8f + face * 0.64f, chipH / 2f), excluded);
                cx += cw + 12f;
            }

            // 왼쪽 아래: 어디인지 · 제목 · 본문 (아래에서부터 쌓음)
            float bx = X0 + 4f, bw = Mathf.Max(360f, Mathf.Min(artR - bx - 80f, Touch ? 1040f : 880f));
            var body = UIKit.Label("SceneText", dim.transform, text, F(20), UIKit.Hex(0xE6DCCB), TextAnchor.UpperLeft);
            body.lineSpacing = 1.2f;
            UIKit.Place(body.rectTransform, new Vector2(bx, 64f), new Vector2(bw, 10f), Vector2.zero);
            float bodyH = body.preferredHeight;
            body.rectTransform.sizeDelta = new Vector2(bw, bodyH);
            UIKit.AddOutline(body, new Color(0, 0, 0, 0.55f), 1f);
            int ts = Touch ? 56 : 48;
            var tt = UIKit.Label("SceneTitle", dim.transform, title, ts, SteamKit.Ink, TextAnchor.LowerLeft, FontStyle.Bold);
            tt.font = UIKit.TitleFont;
            UIKit.Place(tt.rectTransform, new Vector2(bx, 64f + bodyH + 14f), new Vector2(bw, ts + 16f), Vector2.zero);
            FitLine(tt, 30);
            UIKit.AddOutline(tt, new Color(0, 0, 0, 0.6f), 2f);
            var cap = UIKit.Label("SceneCaption", dim.transform, caption, F(17), SteamKit.BrassHi, TextAnchor.LowerLeft, FontStyle.Bold);
            UIKit.Place(cap.rectTransform, new Vector2(bx, 64f + bodyH + 14f + ts + 22f), new Vector2(bw, F(17) + 8), Vector2.zero);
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
        static FrameLook TileLook(int i) => TileLooks[((i % TileLooks.Length) + TileLooks.Length) % TileLooks.Length];

        /// <summary>
        /// 큰 누름 칸 (이벤트 선택지 · 상점 상품): 제목 + 오른쪽 값(톱니) + 아래 설명. topLeft = 부모 좌하단 기준 왼쪽 위.
        /// index마다 테두리가 다름. 지금 고를 수 없으면 어둡게 (이유는 desc에 적어서 줌)
        /// </summary>
        static Button ChoiceButton(Transform parent, Vector2 topLeft, Vector2 size, int index, string title, string right, string desc, bool enabled, Color? fill = null)
        {
            var btn = UIKit.Btn("Choice", parent, title, enabled ? (fill ?? SteamKit.Panel2) : UIKit.Hex(0x17130F), enabled ? SteamKit.Ink : SteamKit.Ink3, F(22));
            TouchGrow.Skip(btn); // 크기 · 글자를 이미 터치에 맞춰 정함
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            SteamKit.Skin(btn.GetComponent<Image>(), TileLook(index), enabled ? A(SteamKit.Brass, 0.9f) : A(SteamKit.Ink, 0.16f));
            UIKit.Place((RectTransform)btn.transform, topLeft, size, new Vector2(0, 1));
            float padX = 26f, padTop = Touch ? 14f : 11f, th = F(22) + 8f, rw = 0f;
            if (!string.IsNullOrEmpty(right))
            {
                var rt = UIKit.Label("Right", btn.transform, right, F(20), SteamKit.BrassHi, TextAnchor.MiddleRight, FontStyle.Bold);
                rt.horizontalOverflow = HorizontalWrapMode.Overflow;
                rw = rt.preferredWidth + 6f;
                UIKit.Place(rt.rectTransform, new Vector2(size.x - padX, size.y - padTop), new Vector2(rw, th), new Vector2(1, 1));
                rw += 14f;
            }
            var tt = btn.transform.Find("Text").GetComponent<Text>();
            tt.alignment = TextAnchor.MiddleLeft;
            UIKit.Place(tt.rectTransform, new Vector2(padX, size.y - padTop), new Vector2(size.x - padX * 2f - rw, th), new Vector2(0, 1));
            FitLine(tt, 13);
            float dy = padTop + th + 1f;
            var dt = UIKit.Label("Desc", btn.transform, desc ?? "", F(16), enabled ? SteamKit.Ink2 : SteamKit.Ink3, TextAnchor.UpperLeft);
            UIKit.Place(dt.rectTransform, new Vector2(padX, size.y - dy), new Vector2(size.x - padX * 2f, Mathf.Max(10f, size.y - dy - 9f)), new Vector2(0, 1));
            dt.resizeTextForBestFit = true;
            dt.resizeTextMinSize = 12;
            dt.resizeTextMaxSize = F(16);
            dt.verticalOverflow = VerticalWrapMode.Truncate;
            btn.interactable = enabled;
            return btn;
        }

        // ───────────────────────────── 상점 (2026-11-29) ─────────────────────────────
        void OpenShop(MapNode n)
        {
            bool first = n.Shop == null;
            var shop = JourneyShop.Enter(run, n, rng);
            if (first) Rebuild(); // 서비스 톱니를 위 줄에 반영
            CloseModal();
            float colW = Mathf.Min(Touch ? 1280f : 1060f, (X1 - X0) * 0.59f);
            string place = n.WithShop ? "정비소 · 상점" : "상점";
            var col = Scene("event_shop", NodeKind.Shop, $"{map.Act}막 · {n.Layer + 1}층 · {place}", place,
                $"증기 냄새가 밴 노점. 주인이 반갑게 톱니 한 줌을 쥐여 준다.\n<color={SteamKit.CopperHex}>서비스 톱니 +{shop.Service}</color>", colW);
            Label((RectTransform)col, $"살 것을 누르세요   <color={SteamKit.Ink3Hex}>여정 복제 {run.DuplicatesUsed}/{RunState.MaxDuplicates}</color>", F(16),
                new Vector2(4, 948), new Vector2(colW - 8f, F(16) + 8), TextAnchor.MiddleLeft, FontStyle.Normal, SteamKit.Ink2);

            float leaveH = Touch ? 96f : 72f, gap = 10f, top = 924f, bottom = 40f + leaveH + 22f;
            int count = Mathf.Max(1, shop.Items.Count);
            float rowH = Mathf.Min(Touch ? 118f : 98f, (top - bottom - gap * (count - 1)) / count);
            string meta = $"<size={F(15)}><color={SteamKit.Ink3Hex}>", metaEnd = "</color></size>";
            for (int i = 0; i < shop.Items.Count; i++)
            {
                var item = shop.Items[i];
                string blocked = JourneyShop.BlockedReason(run, item);
                string price = item.Sold ? null
                    : item.Discount ? $"톱니 {item.Price}  <size={F(15)}><color={SteamKit.CopperHex}>반값!</color></size>"
                    : $"톱니 {item.Price}";
                string label, desc;
                Color? bg = null;
                switch (item.Kind)
                {
                    case ShopItemKind.Card:
                        label = $"<b>카드 · {item.Card.Name}</b>  {meta}{CardView.OwnerName(item.Card.Owner)} · 코스트 {item.Card.Cost} · 지금 {run.OwnedCount(item.Card)}/{item.Card.Copies}장{metaEnd}";
                        desc = OneLine(item.Card.Desc, 110);
                        break;
                    case ShopItemKind.Common:
                        label = $"<b>공용 카드 · {item.Card.Name}</b>  {meta}코스트 {item.Card.Cost} · 붙일 전투원을 고름{metaEnd}";
                        desc = OneLine(item.Card.Desc, 110);
                        break;
                    case ShopItemKind.Equip:
                        label = $"<b>장비 · {item.Equip.Name}</b>  {meta}{RoleName(item.Equip.Role).Split('·')[0].Trim()}{metaEnd}";
                        desc = OneLine((item.Equip.Hp > 0 ? $"체력 +{item.Equip.Hp} · " : "") + item.Equip.Desc, 110);
                        break;
                    case ShopItemKind.Remove:
                        label = $"<b>카드 1장 제거</b>  {meta}상점마다 1번{metaEnd}";
                        desc = "여정 덱에서 고른 카드 1장을 뺌 (이미 받은 강화는 유지)";
                        bg = Color.Lerp(SteamKit.Panel2, SteamKit.Signal, 0.14f);
                        break;
                    default:
                        label = $"<b>카드 복제</b>  <size={F(15)}><color={MenuKit.WarnHex}>여정에 단 한 번 나오는 상품</color></size>";
                        desc = "고른 카드 1장을 복제 (원래 장수를 넘길 수 있음 · 필살기 제외)";
                        bg = Color.Lerp(SteamKit.Panel2, SteamKit.Brass, 0.24f);
                        break;
                }
                if (blocked != null) desc = $"<color={SteamKit.SignalHex}>{blocked}</color>";
                var btn = ChoiceButton(col, new Vector2(0, top - i * (rowH + gap)), new Vector2(colW, rowH), i, label, price, desc, blocked == null, bg);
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

            var leave = MenuKit.Button(col, "나가기", MenuKit.Kind.Primary, new Vector2(colW, 40f + leaveH / 2f), new Vector2(Touch ? 320f : 280f, leaveH), () =>
            {
                JourneyShop.Leave(run);
                CloseModal();
                Rebuild();
                Resume();
            }, new Vector2(1, 0.5f), 24);
            leave.name = "Leave";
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

        /// <summary>전투원 고르기 칸: 얼굴(캐릭터 고리) + 이름 + 한 줄 상태. 테두리는 그 캐릭터의 카드 테두리</summary>
        static Button MemberCell(Transform panel, CharacterDef ch, string state, Vector2 topLeft, Vector2 size)
        {
            Color cc = UIKit.Hex(ch.Rgb);
            var btn = UIKit.Btn("Member", panel, $"<b>{ch.Name}</b>\n<size={F(15)}>{state}</size>", Color.Lerp(SteamKit.Panel2, cc, 0.3f), SteamKit.Ink, F(20));
            TouchGrow.Skip(btn);
            SteamKit.Skin(btn.GetComponent<Image>(), SteamKit.CardLook(ch.Id), Color.Lerp(SteamKit.Brass, cc, 0.5f));
            UIKit.Place((RectTransform)btn.transform, topLeft, size, new Vector2(0, 1));
            float face = 62f;
            Face(btn.transform, ch, face, new Vector2(size.x / 2f, size.y - 16f - face * 0.64f));
            var t = btn.transform.Find("Text").GetComponent<Text>();
            t.alignment = TextAnchor.UpperCenter;
            float top = 16f + face * 1.28f + 6f;
            UIKit.Place(t.rectTransform, new Vector2(8, size.y - top), new Vector2(size.x - 16f, size.y - top - 8f), new Vector2(0, 1));
            return btn;
        }

        static float MemberCellH => Touch ? 196f : 174f;

        /// <summary>제거 · 복제할 덱의 카드 고르기</summary>
        void OpenShopPicker(MapNode n, ShopItem item)
        {
            CloseModal();
            var list = JourneyShop.PickCandidates(run, item);
            PickGrid(list.Count, out int cols, out float cellW, out float cellH, out float w, out float h);
            bool remove = item.Kind == ShopItemKind.Remove;
            var panel = ModalPanel(remove ? "상점 · 뺄 카드를 고르세요" : "상점 · 복제할 카드를 고르세요", new Vector2(w, h), out modal, "카드 고르기");
            for (int i = 0; i < list.Count; i++)
            {
                var def = list[i];
                int now = run.OwnedCount(def);
                string label = $"<b>{def.Name}</b>  <size=14><color={SteamKit.Ink3Hex}>{CardView.OwnerName(def.Owner)} · 코스트 {def.Cost} · 지금 {now}장 → {now + (remove ? -1 : 1)}장</color></size>\n" +
                               $"<size=13><color={SteamKit.Ink2Hex}>{OneLine(def.Desc, 86)}</color></size>";
                float x = (w - cols * (cellW + 10f) + 10f) / 2f + (i % cols) * (cellW + 10f);
                float y = h - 100f - (i / cols) * (cellH + 10f);
                var btn = CardCell(panel, def, label, new Vector2(x, y), new Vector2(cellW, cellH));
                btn.onClick.AddListener(() => { Deselect(); ShopBuy(n, item, def); });
            }
            MenuKit.Button(panel, "뒤로", MenuKit.Kind.Secondary, new Vector2(w / 2f, 44), new Vector2(180, 48), () => OpenShop(n), new Vector2(0.5f, 0.5f));
        }

        /// <summary>공용 카드를 붙일 전투원 고르기</summary>
        void OpenShopMemberPicker(MapNode n, ShopItem item)
        {
            CloseModal();
            var list = run.ActiveParty();
            float cellW = 240f, cellH = MemberCellH;
            float w = Mathf.Max(960f, list.Count * (cellW + 10f) + 50f), h = 200f + cellH;
            var panel = ModalPanel($"상점 · {item.Card.Name}을(를) 받을 전투원", new Vector2(w, h), out modal, "전투원 고르기");
            var sub = UIKit.Label("Sub", panel, "고른 전투원의 카드가 돼요. 그 전투원이 쓰러지면 낼 수 없고, 피해 · 기여도 · 장비 효과도 그 전투원 기준이에요.", 16, SteamKit.Ink3);
            UIKit.Place(sub.rectTransform, new Vector2(w / 2, h - 84), new Vector2(w - 60, 24));
            FitLine(sub, 12);
            for (int i = 0; i < list.Count; i++)
            {
                var ch = list[i];
                int has = run.CommonCards.Count(e => e.Owner == ch.Id);
                float x = (w - list.Count * (cellW + 10f) + 10f) / 2f + i * (cellW + 10f);
                var btn = MemberCell(panel, ch, $"공용 카드 {has}장", new Vector2(x, h - 108f), new Vector2(cellW, cellH));
                var member = ch;
                btn.onClick.AddListener(() => { Deselect(); ShopBuy(n, item, null, member); });
            }
            MenuKit.Button(panel, "뒤로", MenuKit.Kind.Secondary, new Vector2(w / 2f, 44), new Vector2(180, 48), () => OpenShop(n), new Vector2(0.5f, 0.5f));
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
            float colW = Touch ? 720f : 620f;
            string place = n.Kind == NodeKind.Workshop ? "정비소" : "이벤트";
            var col = Scene(EventArtKey(n.EventId), n.Kind, $"{map.Act}막 · {n.Layer + 1}층 · {place}", ev.Title, ev.Text, colW); // 삽화 (2026-12-06, 없으면 큰 메달)
            Label((RectTransform)col, "하나를 고르세요", F(16), new Vector2(4, 948), new Vector2(colW - 8f, F(16) + 8), TextAnchor.MiddleLeft, FontStyle.Normal, SteamKit.Ink3);

            int count = Mathf.Max(1, ev.Options.Count);
            float gap = 12f, top = 924f, bottom = 48f;
            float oh = Mathf.Min(Touch ? 136f : 116f, (top - bottom - gap * (count - 1)) / count);
            for (int i = 0; i < ev.Options.Count; i++)
            {
                var opt = ev.Options[i];
                string blocked = opt.BlockedReason(run);
                string desc = blocked != null ? $"{opt.Desc}\n<color={SteamKit.SignalHex}>{blocked}</color>"
                    : JourneyEvents.IsDivineNow(run, opt) ? $"<color=#FF8CF0>{JourneyEvents.DescOf(run, opt)}</color>"
                    : opt.Desc;
                var btn = ChoiceButton(col, new Vector2(0, top - i * (oh + gap)), new Vector2(colW, oh), i, $"<b>{opt.Label}</b>", opt.Cost > 0 ? $"톱니 {opt.Cost}" : null, desc, blocked == null);
                btn.name = "Option";
                btn.onClick.AddListener(() =>
                {
                    Deselect();
                    if (opt.Pick == EventPick.None) Resolve(ev, opt, null);
                    else OpenPicker(n, ev, opt);
                });
            }
        }

        /// <summary>선택지에 딸린 고르기 (강화할 카드 · 얻을 카드 · 전투원)</summary>
        void OpenPicker(MapNode n, EventDef ev, EventOption opt)
        {
            CloseModal();
            var list = JourneyEvents.Candidates(run, opt.Pick);
            bool cards = opt.Pick == EventPick.EpiphanyCard || opt.Pick == EventPick.CollectCard || opt.Pick == EventPick.RemoveCard || opt.Pick == EventPick.DuplicateCard;
            int cols;
            float cellW, cellH, w, h;
            if (cards) PickGrid(list.Count, out cols, out cellW, out cellH, out w, out h);
            else
            {
                cols = Mathf.Max(1, list.Count);
                cellW = 240f;
                cellH = MemberCellH;
                w = Mathf.Max(760f, cols * (cellW + 10f) + 50f);
                h = 190f + cellH + 10f;
            }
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
            var panel = ModalPanel($"{ev.Title} · {title}", new Vector2(w, h), out modal, cards ? "카드 고르기" : "전투원 고르기");

            for (int i = 0; i < list.Count; i++)
            {
                object item = list[i];
                float x = (w - cols * (cellW + 10f) + 10f) / 2f + (i % cols) * (cellW + 10f);
                float y = h - 100f - (i / cols) * (cellH + 10f);
                Button btn;
                if (item is CardDef def)
                {
                    string info = divine
                        ? "초강화 (종류는 다음 전투 시작 때 고름) · 강화 효과: " + (string.IsNullOrEmpty(def.DescEpiphany) ? def.Desc : def.DescEpiphany)
                        : opt.Pick == EventPick.EpiphanyCard
                        ? "강화 후: " + (string.IsNullOrEmpty(def.DescEpiphany) ? def.Desc : def.DescEpiphany)
                        : opt.Pick == EventPick.RemoveCard ? $"지금 {run.OwnedCount(def)}장 → {run.OwnedCount(def) - 1}장 · {def.Desc}"
                        : opt.Pick == EventPick.DuplicateCard ? $"지금 {run.OwnedCount(def)}장 → {run.OwnedCount(def) + 1}장 · {def.Desc}"
                        : $"지금 {run.OwnedCount(def)}/{def.Copies}장 · {def.Desc}";
                    string label = $"<b>{def.Name}</b>  <size=14><color={SteamKit.Ink3Hex}>{CardView.OwnerName(def.Owner)} · 코스트 {def.Cost}</color></size>\n<size=13><color={SteamKit.Ink2Hex}>{OneLine(info, 86)}</color></size>";
                    btn = CardCell(panel, def, label, new Vector2(x, y), new Vector2(cellW, cellH));
                }
                else
                {
                    var ch = (CharacterDef)item;
                    string state = opt.Pick == EventPick.ReviveMember
                        ? $"복귀 시 체력 {Mathf.Max(1, Mathf.CeilToInt(run.MaxHpOf(ch) * RunState.ReviveHpRatio))}/{run.MaxHpOf(ch)}"
                        : opt.Pick == EventPick.CommonMember ? $"공용 카드 {run.CommonCards.Count(e => e.Owner == ch.Id)}장"
                        : divineMember ? $"초강화할 수 있는 카드 {JourneyEvents.ActiveDivineCandidates(run, ch.Id).Count}종"
                        : $"강화할 수 있는 카드 {run.EpiphanyCandidates(ch.Id).Count}종";
                    btn = MemberCell(panel, ch, state, new Vector2(x, y), new Vector2(cellW, cellH));
                }
                btn.onClick.AddListener(() => { Deselect(); Resolve(ev, opt, item); });
            }

            MenuKit.Button(panel, "뒤로", MenuKit.Kind.Secondary, new Vector2(w / 2f, 44), new Vector2(180, 48), () => OpenEvent(n), new Vector2(0.5f, 0.5f));
        }

        void Resolve(EventDef ev, EventOption opt, object pick)
        {
            string result = JourneyEvents.Choose(run, opt, pick, rng);
            if (result == null) { Toast("지금은 고를 수 없어요", MenuKit.Warn); return; }
            CloseModal();
            Rebuild();
            var panel = ModalPanel(ev.Title, new Vector2(900, 340), out modal, "결과");
            var text = UIKit.Label("Result", panel, $"<b>{opt.Label}</b>\n\n<color={SteamKit.BrassHex}>{result}</color>", 24, SteamKit.Ink, TextAnchor.MiddleCenter);
            UIKit.Place(text.rectTransform, new Vector2(450, 185), new Vector2(820, 140));
            var ok = MenuKit.Button(panel, "확인", MenuKit.Kind.Primary, new Vector2(450, 58), new Vector2(240, 60), () => { CloseModal(); Resume(); }, new Vector2(0.5f, 0.5f), 22);
            ok.name = "Ok";
        }

        // ───────────────────────────── 장비 획득 ─────────────────────────────
        /// <summary>얻은 장비를 누구에게 줄지 고르거나, 추출해서 톱니로 바꿈</summary>
        void OpenLoot()
        {
            var loot = run.PendingLoot;
            if (loot == null) return;
            CloseModal();
            const float W = 1340f, RowPitch = 152f, RowH = 140f;
            float H = Mathf.Max(700f, 110f + run.Party.Count * RowPitch + 30f);
            var panel = ModalPanel("장비 획득 · 누구에게 장착할까요?", new Vector2(W, H), out modal, "장비 획득");

            // 왼쪽: 얻은 장비
            var card = SteamKit.Frame("Item", panel, SteamKit.PanelLook("장비 명판"), SteamKit.Soot, SteamKit.BrassHi);
            UIKit.Place(card.rectTransform, new Vector2(40, H - 110), new Vector2(430, 330), new Vector2(0, 1));
            var name = UIKit.Label("Name", card.transform, loot.Name, 30, SteamKit.BrassHi, TextAnchor.UpperLeft, FontStyle.Bold);
            name.font = UIKit.TitleFont;
            UIKit.Place(name.rectTransform, new Vector2(26, 304), new Vector2(380, 40), new Vector2(0, 1));
            FitLine(name, 20);
            var role = UIKit.Label("Role", card.transform, RoleName(loot.Role), 16, SteamKit.Ink3, TextAnchor.UpperLeft);
            UIKit.Place(role.rectTransform, new Vector2(26, 260), new Vector2(380, 24), new Vector2(0, 1));
            var stat = UIKit.Label("Stat", card.transform,
                (loot.Hp > 0 ? $"<color={SteamKit.CopperHex}>체력 +{loot.Hp}</color>  <size=15><color={SteamKit.Ink3Hex}>(착용자)</color></size>\n\n" : "") + $"<b>{loot.Desc}</b>",
                22, SteamKit.Ink, TextAnchor.UpperLeft);
            UIKit.Place(stat.rectTransform, new Vector2(26, 220), new Vector2(380, 196), new Vector2(0, 1));
            stat.resizeTextForBestFit = true;
            stat.resizeTextMinSize = 15;
            stat.resizeTextMaxSize = 22;
            var hint = UIKit.Label("Hint", panel,
                "빈 칸을 누르면 장착해요. 이미 낀 장비를 누르면 그 장비와 교체하고, 빼낸 장비는 추출돼요.\n파티 효과는 착용자가 전투에서 쓰러지면 끊겨요.",
                16, SteamKit.Ink3, TextAnchor.UpperLeft);
            UIKit.Place(hint.rectTransform, new Vector2(40, H - 456), new Vector2(430, 136), new Vector2(0, 1));
            // 이미 낀 장비 칸에 마우스를 올리면 안내 문구 자리에 빠지게 될 장비의 전체 효과 (2026-11-30)
            string hintText = hint.text;
            System.Action<EquipDef, CharacterDef> showSwap = (q, who) =>
            {
                if (hint == null) return;
                hint.text = q == null ? hintText
                    : $"<color={SteamKit.SignalHex}><b>교체하면 빠지는 장비</b></color>  <color={SteamKit.Ink3Hex}>{who.Name}</color>\n<color=#EFE6D6><b>{q.Name}</b> · {run.EquipText(q)}</color>";
            };

            var extract = UIKit.Btn("Extract", panel, $"추출  <color={SteamKit.BrassHex}>톱니 +{Equipment.ExtractValue}</color>", MenuKit.Surface2, MenuKit.Danger, 22);
            UIKit.Place((RectTransform)extract.transform, new Vector2(40, 40), new Vector2(430, 60), Vector2.zero);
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
                float top = H - 110f - i * RowPitch;
                bool excluded = run.IsExcluded(ch);
                var row = SteamKit.Frame("Row", panel, SteamKit.PanelLook("장착 줄"), ch == best ? Color.Lerp(SteamKit.Soot, SteamKit.Brass, 0.14f) : A(SteamKit.Soot, 0.7f),
                    ch == best ? SteamKit.BrassHi : A(SteamKit.Brass, 0.35f));
                UIKit.Place(row.rectTransform, new Vector2(500, top), new Vector2(800, RowH), new Vector2(0, 1));
                Face(row.transform, ch, 34, new Vector2(20 + 23, RowH - 26), excluded);
                string hex = ColorUtility.ToHtmlStringRGB(UIKit.Hex(ch.Rgb));
                string star = ch.Id == run.LeaderId ? $"<color={SteamKit.BrassHex}>★</color> " : "";
                var who = UIKit.Label("Who", row.transform,
                    $"{star}<color=#{hex}><b>{ch.Name}</b></color>   <size=15><color={SteamKit.Ink3Hex}>" +
                    (excluded ? "파티에서 제외 (복귀하면 적용)" : $"체력 {run.StartHp(ch)}/{run.MaxHpOf(ch)}") + "</color></size>" +
                    (ch == best ? $"   <size=15><color={MenuKit.WarnHex}><b>추천</b></color></size>" : ""),
                    21, SteamKit.Ink, TextAnchor.MiddleLeft);
                UIKit.Place(who.rectTransform, new Vector2(76, RowH - 26), new Vector2(700, 30), new Vector2(0, 0.5f));

                var equips = run.EquipsOf(ch.Id);
                for (int s = 0; s < Equipment.Slots; s++)
                {
                    bool filled = s < equips.Count;
                    bool firstEmpty = s == equips.Count;
                    // 2026-11-30 사용자 요청: 이미 낀 장비는 이름 아래에 효과도 보여 줌 (교체할 때 무엇이 빠지는지 알 수 있게)
                    string label = filled ? $"<b>{equips[s].Name}</b>  <size=12><color={SteamKit.SignalHex}>교체</color></size>\n<size=13><color={SteamKit.Ink2Hex}>{run.EquipText(equips[s], brief: true)}</color></size>"
                        : firstEmpty ? $"<color={SteamKit.CopperHex}><b>여기에 장착</b></color>" : $"<color={SteamKit.Ink3Hex}>빈 칸</color>";
                    var btn = UIKit.Btn("Slot", row.transform, label, filled ? MenuKit.Surface3 : firstEmpty ? Color.Lerp(SteamKit.Soot, SteamKit.Copper, 0.26f) : SteamKit.Soot, SteamKit.Ink, filled ? 16 : 17);
                    UIKit.Place((RectTransform)btn.transform, new Vector2(20 + s * 256, 10), new Vector2(246, 80), Vector2.zero);
                    // 칸마다 다른 테두리 (전투원 × 칸). 찬 칸 = 황동 선, 장착할 칸 = 산화 구리 선, 아직 못 쓰는 칸 = 흐린 선
                    SteamKit.Skin(btn.GetComponent<Image>(), TileLook(i * Equipment.Slots + s), filled ? A(SteamKit.Brass, 0.85f) : firstEmpty ? SteamKit.CopperHi : A(SteamKit.Ink, 0.14f));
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
            var tt = UIKit.Label("Title", panel.transform, title, 30, SteamKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            tt.font = UIKit.TitleFont;
            UIKit.Place(tt.rectTransform, new Vector2(size.x / 2, size.y - 46), new Vector2(size.x - 60, 44));
            FitLine(tt, 20);
            return panel.rectTransform;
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
            var t = UIKit.Label("Toast", toastLayer, msg, 22, color, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Place(t.rectTransform, new Vector2(960, 35 + (slot % 3) * 34), new Vector2(1200, 32));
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
