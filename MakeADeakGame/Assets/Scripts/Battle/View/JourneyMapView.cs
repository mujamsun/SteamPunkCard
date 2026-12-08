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
    /// 위: 갈림길 지도 · 아래: 지금 갈 수 있는 칸 (적 미리보기와 [출발]). 이 화면의 대표 기능은 "다음 칸 고르기" 하나.
    /// 파티의 체력은 위 줄에 얼굴 + 막대로만 보이고, 장비 3칸 같은 자세한 내용은 [파티 · 장비] 버튼으로 여는 창에 있음 (2026-11-27).
    /// 이벤트(?) · 정비소 · 장비 획득은 이 화면의 창으로 처리하고, 전투 칸은 BattleView로 넘어감.
    /// 배치 기준은 1920x1080, 좌하단 원점.
    /// </summary>
    public partial class JourneyMapView : MonoBehaviour
    {
        // ───────── 배치 ─────────
        // 2026-11-27: 왼쪽 파티 칸을 창으로 빼고 지도 · 다음 칸을 화면 폭 전체로 넓힘
        static readonly Vector2 MapPanelPos = new Vector2(60, 345), MapPanelSize = new Vector2(1800, 625);
        static readonly Vector2 NextPanelPos = new Vector2(60, 60), NextPanelSize = new Vector2(1800, 270);
        // 2026-11-22: 7층 × 3줄 → 15층 × 5줄. 지도 전체가 한 화면에 들어오게 칸과 간격을 줄임
        const float StartX = 120f, LayerX0 = 232f, LayerStep = 109f;
        static readonly float[] RowY = { 432f, 536f, 640f, 744f, 848f };
        const float NodeSize = 62f, BossSize = 100f;

        RunState run;
        JourneyMap map;
        readonly System.Random rng = new System.Random();

        RectTransform stage, contentLayer, modalLayer, toastLayer;
        GameObject content, modal;
        readonly List<RectTransform> pulses = new List<RectTransform>();
        int activeToasts;
        bool abandonArmed, partySheetOpen;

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

            var bg = UIKit.Img("Background", cgo.transform, null, UIKit.Neutral(0x0C0E14));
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
            if (content != null) Destroy(content);
            pulses.Clear();
            var root = UIKit.Rect("Root", contentLayer);
            UIKit.Stretch(root);
            content = root.gameObject;

            BuildHeader(root);
            BuildMap(root);
            BuildNext(root);
            MobileUI.Spread(root); // 휴대폰: 화면 양 끝까지 펼침 (2026-12-07)
        }

        // ───────────────────────────── 위쪽: 제목 · 파티 체력 · 톱니 ─────────────────────────────
        void BuildHeader(RectTransform root)
        {
            MenuKit.Label(root, "여정 지도", MenuKit.Title, MenuKit.Text, new Vector2(60, MenuKit.NavY), new Vector2(200, 50), TextAnchor.MiddleLeft, FontStyle.Bold);
            string where = $"{map.Act}막 · " + (map.Current == null ? "출발 전" : $"{map.Floor}/{JourneyMap.Layers}층");
            if (map.Difficulty > JourneyDifficulty.Min) // 여정 난이도 (2026-12-08): 글자가 길어져서 한 단계 작게
                MenuKit.Label(root, $"<color={MenuKit.AccentHex}>난이도 {map.Difficulty}</color> · {where} · {run.BattlesWon}승", MenuKit.Caption, MenuKit.Text2, new Vector2(244, MenuKit.NavY - 3), new Vector2(250, 30));
            else MenuKit.Label(root, $"{where} · {run.BattlesWon}승", MenuKit.Body, MenuKit.Text2, new Vector2(244, MenuKit.NavY - 3), new Vector2(240, 30));

            // 파티 체력: 얼굴 + 막대 + 숫자 (다음 칸을 고를 때 필요한 것만)
            for (int i = 0; i < run.Party.Count; i++)
            {
                var ch = run.Party[i];
                float x = 500 + i * 190f;
                bool excluded = run.IsExcluded(ch);
                int hp = run.StartHp(ch), max = run.MaxHpOf(ch);
                var face = CharacterArt.Portrait(root, ch, 48);
                UIKit.Place(face, new Vector2(x, MenuKit.NavY), new Vector2(48, 48), new Vector2(0, 0.5f));
                if (excluded) foreach (var g in face.GetComponentsInChildren<Graphic>()) g.color *= new Color(0.45f, 0.45f, 0.5f, 1f);
                string star = ch.Id == run.LeaderId ? $"<color={MenuKit.AccentHex}>★</color> " : "";
                MenuKit.Label(root, excluded ? "<color=#FF7B72>전투 불능</color>" : $"{star}{hp}/{max}", MenuKit.Caption, MenuKit.Text,
                    new Vector2(x + 58, MenuKit.NavY + 11), new Vector2(120, 22));
                HpBar(root, new Vector2(x + 58, MenuKit.NavY - 13), 112f, max > 0 && !excluded ? (float)hp / max : 0f);
            }

            MenuKit.Label(root, $"<color={MenuKit.AccentHex}><b>톱니 {run.Cogs}</b></color>", MenuKit.Headline, MenuKit.Text,
                new Vector2(1440, MenuKit.NavY), new Vector2(180, 34), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            MenuKit.Button(root, "파티 · 장비", MenuKit.Kind.Secondary, new Vector2(1668, MenuKit.NavY), new Vector2(200, MenuKit.ButtonH), OpenPartySheet, new Vector2(1, 0.5f));
            MenuKit.Button(root, run.IsTutorial ? "튜토리얼 나가기" : abandonArmed ? "한 번 더: 포기" : "여정 포기", MenuKit.Kind.Destructive, new Vector2(1860, MenuKit.NavY), new Vector2(180, MenuKit.ButtonH), () =>
            {
                if (run.IsTutorial) { JourneyTutorialQuit(true); return; } // 튜토리얼은 잃을 것이 없어서 묻지 않고 나감
                if (!abandonArmed) { abandonArmed = true; Rebuild(); return; }
                SaveSelect.Open(modalLayer, run, () => { MainMenuView.Open(false); Destroy(gameObject); }); // 세이브 데이터로 남길 전투원부터
            }, new Vector2(1, 0.5f));
        }

        static void HpBar(Transform parent, Vector2 leftCenter, float width, float ratio)
        {
            var barBg = UIKit.Img("HpBg", parent, UIKit.RoundRectSmall, MenuKit.Surface3, true);
            UIKit.Place(barBg.rectTransform, leftCenter, new Vector2(width, 10), new Vector2(0, 0.5f));
            if (ratio <= 0f) return;
            var fill = UIKit.Img("HpFill", parent, UIKit.RoundRectSmall, ratio > 0.5f ? UIKit.Hex(0x3CC47C) : ratio > 0.25f ? UIKit.Hex(0xF2C230) : UIKit.Hex(0xE5484D), true);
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
                var face = CharacterArt.Portrait(panel, ch, 56);
                UIKit.Place(face, new Vector2(40, top - 30), new Vector2(56, 56), new Vector2(0, 0.5f));
                if (excluded) foreach (var g in face.GetComponentsInChildren<Graphic>()) g.color *= new Color(0.45f, 0.45f, 0.5f, 1f);
                MenuKit.Label(panel, excluded ? $"<color={MenuKit.Text3Hex}>{ch.Name}</color>" : $"<color=#{hex}>{ch.Name}</color>{star}", MenuKit.Headline, MenuKit.Text,
                    new Vector2(110, top - 18), new Vector2(360, 34), TextAnchor.MiddleLeft, FontStyle.Bold);

                int owned = 0, total = 0, epi = 0;
                foreach (var d in ch.Cards)
                {
                    if (!run.InCardPool(ch, d)) continue;
                    owned += run.OwnedCount(d);
                    total += d.Copies;
                    if (d.CanEpiphany && run.EpiState(d).Epiphany) epi++;
                }
                MenuKit.Label(panel, $"카드 {owned}/{total}장 · 강화 {epi}종", MenuKit.Caption, MenuKit.Text2, new Vector2(110, top - 46), new Vector2(360, 22));
                MenuKit.Label(panel, excluded ? "<color=#FF7B72>전투 불능 · 파티에서 제외</color>" : $"체력 {hp}/{max}", MenuKit.Body, MenuKit.Text,
                    new Vector2(W - 40, top - 18), new Vector2(360, 30), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
                HpBar(panel, new Vector2(W - 40 - 360, top - 46), 360f, max > 0 && !excluded ? (float)hp / max : 0f);

                var equips = run.EquipsOf(ch.Id);
                float slotW = (W - 80f - (Equipment.Slots - 1) * 12f) / Equipment.Slots;
                for (int s = 0; s < Equipment.Slots; s++)
                {
                    bool filled = s < equips.Count;
                    var slot = UIKit.Img("Slot", panel, UIKit.RoundRectSmall, filled ? MenuKit.Surface3 : MenuKit.Surface2, true);
                    UIKit.Place(slot.rectTransform, new Vector2(40 + s * (slotW + 12f), top - 74), new Vector2(slotW, 68), new Vector2(0, 1));
                    string text = filled
                        ? $"<b>{equips[s].Name}</b>\n<size={MenuKit.Caption}><color={MenuKit.Text2Hex}>{run.EquipText(equips[s], brief: true)}</color></size>"
                        : $"<size={MenuKit.Caption}><color={MenuKit.Text3Hex}>빈 장비 칸</color></size>";
                    var t = UIKit.Label("Text", slot.transform, text, 18, MenuKit.Text, TextAnchor.MiddleLeft);
                    UIKit.Stretch(t.rectTransform, 4);
                    t.rectTransform.offsetMin = new Vector2(16, 2);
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

        // ───────────────────────────── 오른쪽 위: 지도 ─────────────────────────────
        Vector2 NodePos(MapNode n) => new Vector2(LayerX0 + n.Layer * LayerStep, RowY[Mathf.Clamp(n.Row, 0, RowY.Length - 1)]);

        void BuildMap(RectTransform root)
        {
            Panel(root, MapPanelPos, MapPanelSize);
            var reachable = Choices();
            var cur = map.Current;
            int curLayer = cur != null ? cur.Layer : -1;

            for (int l = 0; l < JourneyMap.Layers; l++)
                Label(root, l == JourneyMap.Layers - 1 ? "보스" : (l + 1).ToString(), 14, new Vector2(LayerX0 + l * LayerStep, 940), new Vector2(76, 22),
                    TextAnchor.MiddleCenter, FontStyle.Normal, l == curLayer ? UIKit.Hex(0xFFD36B) : UIKit.Neutral(0x6E7484), new Vector2(0.5f, 0.5f));

            // 출발점
            var startPos = new Vector2(StartX, RowY[RowY.Length / 2]);
            foreach (var n in map.LayerNodes(0))
                Line(root, startPos, NodePos(n), n.Visited ? UIKit.Hex(0xFFD36B, 0.9f) : cur == null ? new Color(1, 1, 1, 0.55f) : new Color(1, 1, 1, 0.1f), n.Visited ? 4f : 2.5f, n.Visited);
            var startDot = UIKit.Img("Start", root, UIKit.Circle, cur == null ? UIKit.Hex(0xFFD36B) : UIKit.Neutral(0x555B6B));
            UIKit.Place(startDot.rectTransform, startPos, new Vector2(28, 28));
            Label(root, "출발", 13, startPos + new Vector2(0, -28), new Vector2(80, 20), TextAnchor.MiddleCenter, FontStyle.Normal, UIKit.Neutral(0x9AA0AE), new Vector2(0.5f, 0.5f));

            // 선
            foreach (var n in map.Nodes)
                foreach (var id in n.Next)
                {
                    var t = map.Node(id);
                    bool walked = n.Visited && t.Visited;
                    bool open = n == cur && reachable.Contains(t);
                    bool behind = t.Layer <= curLayer;
                    Line(root, NodePos(n), NodePos(t),
                        walked ? UIKit.Hex(0xFFD36B, 0.9f) : open ? new Color(1, 1, 1, 0.6f) : behind ? new Color(1, 1, 1, 0.06f) : new Color(1, 1, 1, 0.2f),
                        walked ? 4f : 2.5f, walked);
                }

            // 칸
            foreach (var n in map.Nodes)
            {
                var pos = NodePos(n);
                bool isCur = n == cur;
                int choice = reachable.IndexOf(n);
                bool passed = !n.Visited && n.Layer <= curLayer;   // 지나쳐서 이제 갈 수 없는 칸
                float alpha = passed ? 0.18f : n.Visited && !isCur ? 0.5f : 1f;
                float size = n.Kind == NodeKind.Boss ? BossSize : NodeSize;

                if (choice >= 0)
                {
                    var glow = UIKit.Img("Glow", root, UIKit.Glow, UIKit.Hex(0xFFFFFF, 0.5f));
                    UIKit.Place(glow.rectTransform, pos, new Vector2(size * 1.9f, size * 1.9f));
                    pulses.Add(glow.rectTransform);
                }
                if (isCur)
                {
                    var ring = UIKit.Img("Here", root, UIKit.Ring, UIKit.Hex(0xFFD36B));
                    UIKit.Place(ring.rectTransform, pos, new Vector2(size * 1.45f, size * 1.45f));
                }
                var body = UIKit.Img("Node", root, UIKit.Diamond, WithAlpha(KindColor(n.Kind), alpha));
                UIKit.Place(body.rectTransform, pos, new Vector2(size, size));
                // 칸 안: 그림 기호 (2026-12-04 황동 계기판 테마, 예전에는 "전투" · "정비" 같은 글자). 이벤트는 기호가 곧 "?"라 글자 그대로.
                // 정비소 + 상점 칸은 렌치 아래에 작은 글자로 "+상점". 어떤 칸인지는 아래 범례와 선택 카드에도 글자로 나옴
                var icon = KindIcon(n.Kind);
                if (icon != null)
                {
                    float isz = size * (n.WithShop ? 0.36f : 0.46f);
                    var shade = UIKit.Img("IconShade", root, icon, new Color(0, 0, 0, 0.45f * alpha));
                    UIKit.Place(shade.rectTransform, pos + new Vector2(1.5f, (n.WithShop ? 6f : 0f) - 1.5f), new Vector2(isz, isz));
                    var pic = UIKit.Img("Icon", root, icon, new Color(1, 1, 1, alpha));
                    UIKit.Place(pic.rectTransform, pos + new Vector2(0, n.WithShop ? 6f : 0f), new Vector2(isz, isz));
                }
                if (icon == null || n.WithShop)
                {
                    var text = UIKit.Label("Kind", root, n.WithShop ? "+상점" : KindShort(n.Kind), n.WithShop ? 11 : 22,
                        new Color(1, 1, 1, alpha), TextAnchor.MiddleCenter, FontStyle.Bold);
                    UIKit.Place(text.rectTransform, pos + new Vector2(0, n.WithShop ? -12f : 0f), new Vector2(size, n.WithShop ? 16 : 30));
                    UIKit.AddOutline(text, new Color(0, 0, 0, 0.6f * alpha), 1.5f);
                }

                if (choice >= 0)
                {
                    var badge = UIKit.Img("Badge", root, UIKit.Circle, UIKit.Hex(0xFFFFFF));
                    UIKit.Place(badge.rectTransform, pos + new Vector2(0, size * 0.5f + 12), new Vector2(26, 26));
                    var letter = UIKit.Label("Letter", root, ChoiceLetter(choice), 16, UIKit.Neutral(0x151821), TextAnchor.MiddleCenter, FontStyle.Bold);
                    UIKit.Place(letter.rectTransform, pos + new Vector2(0, size * 0.5f + 12), new Vector2(26, 26));
                }
                else if (isCur)
                    Label(root, "현재 위치", 13, pos + new Vector2(0, -(size * 0.5f + 14)), new Vector2(120, 20), TextAnchor.MiddleCenter, FontStyle.Bold, UIKit.Hex(0xFFD36B), new Vector2(0.5f, 0.5f));
            }

            // 범례
            float lx = 90f;
            foreach (NodeKind k in System.Enum.GetValues(typeof(NodeKind)))
            {
                var dot = UIKit.Img("Legend", root, UIKit.Diamond, KindColor(k));
                UIKit.Place(dot.rectTransform, new Vector2(lx + 13, 364), new Vector2(28, 28));
                if (KindIcon(k) != null)
                {
                    var li = UIKit.Img("LegendIcon", root, KindIcon(k), Color.white);
                    UIKit.Place(li.rectTransform, new Vector2(lx + 13, 364), new Vector2(13, 13));
                }
                else
                {
                    var lq = UIKit.Label("LegendQ", root, "?", 13, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                    UIKit.Place(lq.rectTransform, new Vector2(lx + 13, 364), new Vector2(20, 20));
                }
                var t = Label(root, KindName(k), 14, new Vector2(lx + 34, 364), new Vector2(200, 22), TextAnchor.MiddleLeft, FontStyle.Normal, UIKit.Neutral(0xAAB0C0));
                lx += 50f + KindName(k).Length * 16f;
            }
        }

        /// <summary>지금 갈 수 있는 칸을 지도의 위쪽 줄부터 (A가 맨 위). 지도의 글자와 아래 카드의 순서가 같음</summary>
        List<MapNode> Choices() => map.Reachable().OrderByDescending(n => n.Row).ToList();

        static string ChoiceLetter(int i) => ((char)('A' + i)).ToString();

        static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        static Color KindColor(NodeKind k)
        {
            switch (k)
            {
                case NodeKind.Battle: return UIKit.Hex(0xB84A52);
                case NodeKind.Elite: return UIKit.Hex(0xD9892E);
                case NodeKind.Event: return UIKit.Hex(0x5F8FA8);
                case NodeKind.Workshop: return UIKit.Hex(0x4FA872);
                case NodeKind.Shop: return UIKit.Hex(0xB8902E);
                default: return UIKit.Hex(0x8E5AD6);
            }
        }

        /// <summary>칸 안에 넣는 그림 기호 (UIKit). 이벤트는 null → "?" 글자</summary>
        static Sprite KindIcon(NodeKind k)
        {
            switch (k)
            {
                case NodeKind.Battle: return UIKit.IconGear;
                case NodeKind.Elite: return UIKit.IconChevrons;
                case NodeKind.Workshop: return UIKit.IconWrench;
                case NodeKind.Shop: return UIKit.IconCrate;
                case NodeKind.Boss: return UIKit.IconCrown;
                default: return null;
            }
        }

        static string KindShort(NodeKind k)
        {
            switch (k)
            {
                case NodeKind.Battle: return "전투";
                case NodeKind.Elite: return "정예";
                case NodeKind.Event: return "?";
                case NodeKind.Workshop: return "정비";
                case NodeKind.Shop: return "상점";
                default: return "보스";
            }
        }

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

        // ───────────────────────────── 오른쪽 아래: 다음에 갈 수 있는 칸 ─────────────────────────────
        void BuildNext(RectTransform root)
        {
            Panel(root, NextPanelPos, NextPanelSize);
            var reachable = Choices();
            if (map.ActCleared) // 2026-11-29: 1막 보스를 잡음 → 2막 지도로
            {
                Label(root, $"<b>{map.Act}막 클리어!</b>  {map.Act + 1}막으로 가면 참전 중인 전투원 체력 {RunState.ActHealPct * 100:0}% 회복", 24, new Vector2(960, 220), new Vector2(1400, 40), TextAnchor.MiddleCenter, FontStyle.Normal, UIKit.Hex(0xFFD36B), new Vector2(0.5f, 0.5f));
                var go = UIKit.Btn("NextAct", root, $"{map.Act + 1}막으로 출발", MenuKit.Accent, MenuKit.OnAccent, 22);
                UIKit.Place((RectTransform)go.transform, new Vector2(960, 130), new Vector2(320, 60));
                go.onClick.AddListener(() =>
                {
                    Deselect();
                    run.AdvanceAct(rng.Next(1, int.MaxValue));
                    map = run.Map;
                    Rebuild();
                });
                return;
            }
            if (map.BossCleared)
            {
                Label(root, "<b>여정 클리어!</b>  보스를 쓰러뜨렸어요.", 26, new Vector2(960, 220), new Vector2(1200, 40), TextAnchor.MiddleCenter, FontStyle.Normal, UIKit.Hex(0xFFD36B), new Vector2(0.5f, 0.5f));
                var fresh = UIKit.Btn("NewRun", root, "메인 화면으로", MenuKit.Accent, MenuKit.OnAccent, 22);
                UIKit.Place((RectTransform)fresh.transform, new Vector2(960, 130), new Vector2(320, 60));
                fresh.onClick.AddListener(() => SaveSelect.Open(modalLayer, run, () => { MainMenuView.Open(false); Destroy(gameObject); }));
                return;
            }
            if (reachable.Count == 0)
            {
                Label(root, "지금 칸의 일을 먼저 끝내 주세요.", 22, new Vector2(960, 195), new Vector2(1200, 40), TextAnchor.MiddleCenter, FontStyle.Normal, UIKit.Neutral(0xAAB0C0), new Vector2(0.5f, 0.5f));
                return;
            }

            float gap = 14f, w = (NextPanelSize.x - 40f - gap * (reachable.Count - 1)) / reachable.Count;
            for (int i = 0; i < reachable.Count; i++)
            {
                var n = reachable[i];
                float x = NextPanelPos.x + 20f + i * (w + gap);
                var card = UIKit.Img("Choice", root, UIKit.RoundRect, UIKit.Neutral(0x1D212C), true);
                UIKit.Hairline(card);
                UIKit.Place(card.rectTransform, new Vector2(x, NextPanelPos.y + 15), new Vector2(w, NextPanelSize.y - 30), Vector2.zero);
                var stripe = UIKit.Img("Stripe", card.transform, UIKit.RoundRectSmall, KindColor(n.Kind), true);
                UIKit.Place(stripe.rectTransform, new Vector2(8, (NextPanelSize.y - 30) / 2), new Vector2(8, NextPanelSize.y - 50), new Vector2(0, 0.5f));

                string hex = ColorUtility.ToHtmlStringRGB(KindColor(n.Kind));
                var title = UIKit.Label("Title", card.transform, $"<color=#FFFFFF>{ChoiceLetter(i)}</color>  <color=#{hex}>{NodeTitle(n)}</color>", 21, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
                UIKit.Place(title.rectTransform, new Vector2(28, NextPanelSize.y - 42), new Vector2(w - 40, 30), new Vector2(0, 1));
                title.horizontalOverflow = HorizontalWrapMode.Overflow;
                var body = UIKit.Label("Body", card.transform, NodeBody(n), 15, UIKit.Neutral(0xC8CCD8), TextAnchor.UpperLeft);
                UIKit.Place(body.rectTransform, new Vector2(28, NextPanelSize.y - 76), new Vector2(w - 40, 110), new Vector2(0, 1));

                var go = UIKit.Btn("Go", card.transform, n.IsFight ? "출발 · 전투" : "출발", KindColor(n.Kind), Color.white, 20);
                UIKit.Place((RectTransform)go.transform, new Vector2(w - 16, 14), new Vector2(Mathf.Min(220f, w - 60f), 46), new Vector2(1, 0));
                var node = n;
                go.onClick.AddListener(() => { Deselect(); Depart(node); });
            }
        }

        string NodeTitle(MapNode n)
        {
            switch (n.Kind)
            {
                case NodeKind.Event: return "? 무슨 일이 일어날지 모르는 곳";
                case NodeKind.Workshop: return n.WithShop ? "정비소 + 상점" : "정비소";
                case NodeKind.Shop: return "상점";
                default: return $"{Encounters.ForNode(n, map.Overtime, map.Difficulty).Name} · 웨이브 {n.Waves}개";
            }
        }

        string NodeBody(MapNode n)
        {
            int passed = JourneyShop.NodesPassed(map) + 1; // 이 칸에 들어가면 지나온 칸이 하나 늘어남
            string shopInfo = $"들어가면 서비스 톱니 +{JourneyShop.ServiceBase + passed}\n· 카드 · 장비 {JourneyShop.StockCount}개 진열 (톱니 {JourneyShop.PriceBase + passed}, 첫 상품 반값)\n· 카드 1장 제거 (톱니 {JourneyShop.RemoveStep * run.ShopRemovals})";
            if (n.Kind == NodeKind.Event) return $"가 봐야 알 수 있어요. 카드 강화 · 카드 획득 · 장비 · 회복 · 톱니 중 하나를 고르게 돼요. (그냥 지나치면 톱니 +{JourneyEvents.PassCogs})";
            if (n.Kind == NodeKind.Shop) return shopInfo;
            if (n.Kind == NodeKind.Workshop && n.WithShop)
                return $"정비 작업 1개를 고른 뒤 상점을 써요\n· 수리 · 개조 · 부품 조립 · 지나가기 (톱니 +{JourneyEvents.PassCogs})\n" + shopInfo.Replace("\n", " ");
            if (n.Kind == NodeKind.Workshop)
                return $"한 가지를 골라요\n· 수리: 체력 {JourneyEvents.WorkshopHeal * 100:0}% 회복, 제외된 전투원 복귀\n· 개조: 카드 1종 강화\n· 부품 조립: 톱니 60으로 장비 1개 · 지나가기: 톱니 +{JourneyEvents.PassCogs}";
            var enc = Encounters.ForNode(n, map.Overtime, map.Difficulty);
            var sb = new System.Text.StringBuilder();
            for (int w = 0; w < enc.WaveCount; w++) // 웨이브마다 한 줄: 대표 적 · 체력 합 · 가장 센 공격
            {
                var units = enc.WaveUnits(w);
                var lead = units[Encounters.FirstTarget(units)];
                string who = units.Count == 1 ? lead.Name : lead.IsBoss || lead.IsElite ? $"{lead.Name} 외 {units.Count - 1}기" : $"{lead.Name} 등 {units.Count}기";
                int aoe = units.Max(u => u.AoeEvery > 0 ? u.AoeDamage : 0);
                sb.AppendLine($"· {w + 1}웨이브  {who}  <color=#A79988>체력 {units.Sum(u => u.MaxHp)} · 공격 {units.Max(u => u.AttackDamage)}" + (aoe > 0 ? $" · 광역 {aoe}" : "") + "</color>");
            }
            int cogs = n.Kind == NodeKind.Boss ? JourneyMap.CogsBoss : n.Kind == NodeKind.Elite ? JourneyMap.CogsElite : JourneyMap.CogsBattle;
            sb.Append($"<color=#FFD36B>보상: 톱니 +{cogs}" + (n.Kind == NodeKind.Elite ? " · 장비 1개" : "") + "</color>");
            return sb.ToString();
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

        /// <summary>전투가 아닌 칸: 상점 차례면 상점, 아니면 이벤트 · 정비소 창</summary>
        void OpenNode(MapNode n)
        {
            if (n.InShop) OpenShop(n);
            else OpenEvent(n);
        }

        // ───────────────────────────── 상점 (2026-11-29) ─────────────────────────────
        void OpenShop(MapNode n)
        {
            bool first = n.Shop == null;
            var shop = JourneyShop.Enter(run, n, rng);
            if (first) Rebuild(); // 서비스 톱니를 위 줄에 반영
            CloseModal();
            const float W = 1240f;
            float h = 300f + shop.Items.Count * 92f;
            // 삽화 (2026-12-06): 그림이 있으면 창이 왼쪽으로 넓어지고 그 칸에 그림이 들어감. 내용은 예전 좌표 그대로 오른쪽 칸(panel)에 놓임
            var shopArt = EnemyArt.Background("event_shop");
            var panel = ArtBody(ModalPanel(n.WithShop ? "정비소 · 상점" : "상점", new Vector2(W + (shopArt != null ? EventArtW : 0f), h), out modal), shopArt, W, h);
            var text = UIKit.Label("Text", panel,
                $"증기 냄새가 밴 노점. 주인이 반갑게 톱니 한 줌을 쥐여 준다. <color=#7CFF9B>(서비스 톱니 +{shop.Service})</color>\n" +
                $"<size=17><color=#FFD36B>가진 톱니 {run.Cogs}</color>   <color=#A79988>여정 복제 {run.DuplicatesUsed}/{RunState.MaxDuplicates}</color></size>",
                20, UIKit.Neutral(0xD8DBE4), TextAnchor.UpperCenter);
            UIKit.Place(text.rectTransform, new Vector2(W / 2, h - 80), new Vector2(W - 80, 70), new Vector2(0.5f, 1));

            for (int i = 0; i < shop.Items.Count; i++)
            {
                var item = shop.Items[i];
                string blocked = JourneyShop.BlockedReason(run, item);
                string price = item.Sold ? ""
                    : item.Discount ? $"  <color=#FFD36B>톱니 {item.Price}</color> <size=15><color=#7CFF9B>반값!</color></size>"
                    : $"  <color=#FFD36B>톱니 {item.Price}</color>";
                string label, desc;
                Color bg = ChoiceBg;
                switch (item.Kind)
                {
                    case ShopItemKind.Card:
                        label = $"<b>카드 · {item.Card.Name}</b>  <size=15><color=#B8AA9B>{CardView.OwnerName(item.Card.Owner)} · 코스트 {item.Card.Cost} · 지금 {run.OwnedCount(item.Card)}/{item.Card.Copies}장</color></size>";
                        desc = OneLine(item.Card.Desc, 90);
                        break;
                    case ShopItemKind.Common:
                        label = $"<b>공용 카드 · {item.Card.Name}</b>  <size=15><color=#B8AA9B>코스트 {item.Card.Cost} · 붙일 전투원을 고름</color></size>";
                        desc = OneLine(item.Card.Desc, 90);
                        break;
                    case ShopItemKind.Equip:
                        label = $"<b>장비 · {item.Equip.Name}</b>  <size=15><color=#B8AA9B>{RoleName(item.Equip.Role).Split('·')[0].Trim()}</color></size>";
                        desc = OneLine((item.Equip.Hp > 0 ? $"체력 +{item.Equip.Hp} · " : "") + item.Equip.Desc, 90);
                        break;
                    case ShopItemKind.Remove:
                        label = "<b>카드 1장 제거</b>  <size=15><color=#B8AA9B>상점마다 1번</color></size>";
                        desc = "여정 덱에서 고른 카드 1장을 뺌 (이미 받은 강화는 유지)";
                        bg = UIKit.Hex(0x3A2F3A);
                        break;
                    default:
                        label = "<b>카드 복제</b>  <size=15><color=#FFB84D>여정에 단 한 번 나오는 상품</color></size>";
                        desc = "고른 카드 1장을 복제 (원래 장수를 넘길 수 있음 · 필살기 제외)";
                        bg = UIKit.Hex(0x45381F);
                        break;
                }
                if (blocked != null) { desc = $"<color=#FF8A80>{blocked}</color>"; bg = UIKit.Neutral(0x22252E); }
                var btn = UIKit.Btn("Item", panel, $"{label}{price}\n<size=15><color=#CFC3B4>{desc}</color></size>", bg, blocked == null ? Color.white : new Color(1, 1, 1, 0.5f), 21);
                UIKit.Place((RectTransform)btn.transform, new Vector2(W / 2, h - 195 - i * 92), new Vector2(W - 100, 82));
                LeftAlign(btn);
                if (item.Kind == ShopItemKind.Card || item.Kind == ShopItemKind.Common) AddColorStripe(btn, item.Card.Color);
                btn.interactable = blocked == null;
                btn.onClick.AddListener(() =>
                {
                    Deselect();
                    if (item.Kind == ShopItemKind.Common) OpenShopMemberPicker(n, item);
                    else if (item.NeedsPick) OpenShopPicker(n, item);
                    else ShopBuy(n, item, null);
                });
            }

            var leave = UIKit.Btn("Leave", panel, "나가기", MenuKit.Accent, MenuKit.OnAccent, 22);
            UIKit.Place((RectTransform)leave.transform, new Vector2(W / 2, 50), new Vector2(240, 54));
            leave.onClick.AddListener(() =>
            {
                Deselect();
                JourneyShop.Leave(run);
                CloseModal();
                Rebuild();
                Resume();
            });
        }

        /// <summary>제거 · 복제할 덱의 카드 고르기</summary>
        void OpenShopPicker(MapNode n, ShopItem item)
        {
            CloseModal();
            var list = JourneyShop.PickCandidates(run, item);
            const int cols = 2;
            const float cellW = 580f, cellH = 96f;
            int rows = Mathf.CeilToInt(list.Count / (float)cols);
            float w = cols * (cellW + 10f) + 50f, h = 190f + rows * (cellH + 10f);
            bool remove = item.Kind == ShopItemKind.Remove;
            var panel = ModalPanel(remove ? "상점 · 뺄 카드를 고르세요" : "상점 · 복제할 카드를 고르세요", new Vector2(w, h), out modal);
            for (int i = 0; i < list.Count; i++)
            {
                var def = list[i];
                int now = run.OwnedCount(def);
                string label = $"<b>{def.Name}</b>  <size=14><color=#B8AA9B>{CardView.OwnerName(def.Owner)} · 코스트 {def.Cost} · 지금 {now}장 → {now + (remove ? -1 : 1)}장</color></size>\n" +
                               $"<size=13><color=#CFC3B4>{OneLine(def.Desc, 86)}</color></size>";
                var btn = UIKit.Btn("Pick", panel, label, UIKit.Neutral(0x2A2E3A), Color.white, 20);
                float x = (w - cols * (cellW + 10f) + 10f) / 2f + (i % cols) * (cellW + 10f);
                float y = h - 100f - (i / cols) * (cellH + 10f);
                UIKit.Place((RectTransform)btn.transform, new Vector2(x, y), new Vector2(cellW, cellH), new Vector2(0, 1));
                LeftAlign(btn);
                AddColorStripe(btn, def.Color);
                btn.onClick.AddListener(() => { Deselect(); ShopBuy(n, item, def); });
            }
            var back = UIKit.Btn("Back", panel, "뒤로", UIKit.Neutral(0x30343F), Color.white, 18);
            UIKit.Place((RectTransform)back.transform, new Vector2(w / 2, 40), new Vector2(160, 44));
            back.onClick.AddListener(() => { Deselect(); OpenShop(n); });
        }

        /// <summary>공용 카드를 붙일 전투원 고르기</summary>
        void OpenShopMemberPicker(MapNode n, ShopItem item)
        {
            CloseModal();
            var list = run.ActiveParty();
            float cellW = 240f, cellH = 130f;
            float w = Mathf.Max(760f, list.Count * (cellW + 10f) + 50f), h = 330f;
            var panel = ModalPanel($"상점 · {item.Card.Name}을(를) 받을 전투원", new Vector2(w, h), out modal);
            var sub = UIKit.Label("Sub", panel, "고른 전투원의 카드가 돼요. 그 전투원이 쓰러지면 낼 수 없고, 피해 · 기여도 · 장비 효과도 그 전투원 기준이에요.", 15, UIKit.Neutral(0xAAB0C0));
            UIKit.Place(sub.rectTransform, new Vector2(w / 2, h - 82), new Vector2(w - 60, 22));
            for (int i = 0; i < list.Count; i++)
            {
                var ch = list[i];
                int has = run.CommonCards.Count(e => e.Owner == ch.Id);
                var btn = UIKit.Btn("Member", panel, $"<b>{ch.Name}</b>\n<size=14>공용 카드 {has}장</size>", UIKit.Hex(ch.Rgb, 0.85f), Color.white, 20);
                float x = (w - list.Count * (cellW + 10f) + 10f) / 2f + i * (cellW + 10f);
                UIKit.Place((RectTransform)btn.transform, new Vector2(x, h - 110f), new Vector2(cellW, cellH), new Vector2(0, 1));
                var member = ch;
                btn.onClick.AddListener(() => { Deselect(); ShopBuy(n, item, null, member); });
            }
            var back = UIKit.Btn("Back", panel, "뒤로", UIKit.Neutral(0x30343F), Color.white, 18);
            UIKit.Place((RectTransform)back.transform, new Vector2(w / 2, 40), new Vector2(160, 44));
            back.onClick.AddListener(() => { Deselect(); OpenShop(n); });
        }

        void ShopBuy(MapNode n, ShopItem item, CardDef pick, CharacterDef member = null)
        {
            string result = JourneyShop.Buy(run, item, pick, member);
            if (result == null) { Toast("지금은 살 수 없어요", UIKit.Hex(0xFFA040)); OpenShop(n); return; }
            Toast(result, UIKit.Hex(0xFFE08A));
            Rebuild();
            if (run.PendingLoot != null) { OpenLoot(); return; } // 장비: 장착 창을 거친 뒤 Resume이 상점으로 돌아옴
            OpenShop(n);
        }

        /// <summary>카드 버튼 왼쪽의 카드 색 띠</summary>
        static void AddColorStripe(Button btn, CardColor color)
        {
            var stripe = UIKit.Img("Stripe", btn.transform, null, UIKit.CardColorOf(color));
            stripe.rectTransform.anchorMin = new Vector2(0, 0);
            stripe.rectTransform.anchorMax = new Vector2(0, 1);
            stripe.rectTransform.pivot = new Vector2(0, 0.5f);
            stripe.rectTransform.sizeDelta = new Vector2(8, -10);
            stripe.rectTransform.anchoredPosition = new Vector2(4, 0);
        }

        // ───────────────────────────── 이벤트 · 정비소 ─────────────────────────────
        void OpenEvent(MapNode n)
        {
            var ev = JourneyEvents.Get(n.EventId);
            if (ev == null) { map.Clear(); Rebuild(); return; }
            CloseModal();
            float h = 250f + ev.Options.Count * 104f;
            var evArt = EnemyArt.Background(EventArtKey(n.EventId)); // 삽화 (2026-12-06, 없으면 예전 창 그대로)
            var panel = ArtBody(ModalPanel(ev.Title, new Vector2(1100 + (evArt != null ? EventArtW : 0f), h), out modal), evArt, 1100, h);
            var text = UIKit.Label("Text", panel, ev.Text + $"\n<size=16><color=#FFD36B>가진 톱니 {run.Cogs}</color></size>", 20, UIKit.Neutral(0xD8DBE4), TextAnchor.UpperCenter);
            UIKit.Place(text.rectTransform, new Vector2(550, h - 80), new Vector2(980, 90), new Vector2(0.5f, 1));

            for (int i = 0; i < ev.Options.Count; i++)
            {
                var opt = ev.Options[i];
                string blocked = opt.BlockedReason(run);
                string cost = opt.Cost > 0 ? $"  <color=#FFD36B>톱니 {opt.Cost}</color>" : "";
                string desc = blocked != null ? $"<color=#FF8A80>{blocked}</color>" : opt.Desc;
                var btn = UIKit.Btn("Option", panel, $"<b>{opt.Label}</b>{cost}\n<size=16><color=#CFC3B4>{desc}</color></size>",
                    blocked == null ? ChoiceBg : UIKit.Neutral(0x22252E), blocked == null ? Color.white : new Color(1, 1, 1, 0.5f), 22);
                UIKit.Place((RectTransform)btn.transform, new Vector2(550, h - 220 - i * 104), new Vector2(980, 92));
                btn.interactable = blocked == null;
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
            int cols = cards ? 2 : Mathf.Max(1, list.Count);
            float cellW = cards ? 580f : 240f, cellH = cards ? 96f : 130f;
            int rows = Mathf.CeilToInt(list.Count / (float)cols);
            float w = Mathf.Max(760f, cols * (cellW + 10f) + 50f), h = 190f + rows * (cellH + 10f);
            string title = opt.Pick == EventPick.EpiphanyCard ? "강화할 카드를 고르세요"
                : opt.Pick == EventPick.CollectCard ? "얻을 카드를 고르세요"
                : opt.Pick == EventPick.RemoveCard ? "뺄 카드를 고르세요"
                : opt.Pick == EventPick.DuplicateCard ? "복제할 카드를 고르세요"
                : opt.Pick == EventPick.ReviveMember ? "복귀시킬 전투원을 고르세요"
                : opt.Pick == EventPick.CommonMember ? "공용 카드를 받을 전투원을 고르세요" : "전투원을 고르세요";
            var panel = ModalPanel($"{ev.Title} · {title}", new Vector2(w, h), out modal);

            for (int i = 0; i < list.Count; i++)
            {
                object item = list[i];
                string label;
                Color bg;
                if (item is CardDef def)
                {
                    string info = opt.Pick == EventPick.EpiphanyCard
                        ? "강화 후: " + (string.IsNullOrEmpty(def.DescEpiphany) ? def.Desc : def.DescEpiphany)
                        : opt.Pick == EventPick.RemoveCard ? $"지금 {run.OwnedCount(def)}장 → {run.OwnedCount(def) - 1}장 · {def.Desc}"
                        : opt.Pick == EventPick.DuplicateCard ? $"지금 {run.OwnedCount(def)}장 → {run.OwnedCount(def) + 1}장 · {def.Desc}"
                        : $"지금 {run.OwnedCount(def)}/{def.Copies}장 · {def.Desc}";
                    label = $"<b>{def.Name}</b>  <size=14><color=#B8AA9B>{CardView.OwnerName(def.Owner)} · 코스트 {def.Cost}</color></size>\n<size=13><color=#CFC3B4>{OneLine(info, 86)}</color></size>";
                    bg = UIKit.Neutral(0x2A2E3A);
                }
                else
                {
                    var ch = (CharacterDef)item;
                    string state = opt.Pick == EventPick.ReviveMember
                        ? $"복귀 시 체력 {Mathf.Max(1, Mathf.CeilToInt(run.MaxHpOf(ch) * RunState.ReviveHpRatio))}/{run.MaxHpOf(ch)}"
                        : opt.Pick == EventPick.CommonMember ? $"공용 카드 {run.CommonCards.Count(e => e.Owner == ch.Id)}장"
                        : $"강화할 수 있는 카드 {run.EpiphanyCandidates(ch.Id).Count}종";
                    label = $"<b>{ch.Name}</b>\n<size=14>{state}</size>";
                    bg = UIKit.Hex(ch.Rgb, 0.85f);
                }
                var btn = UIKit.Btn("Pick", panel, label, bg, Color.white, 20);
                float x = (w - cols * (cellW + 10f) + 10f) / 2f + (i % cols) * (cellW + 10f);
                float y = h - 100f - (i / cols) * (cellH + 10f);
                UIKit.Place((RectTransform)btn.transform, new Vector2(x, y), new Vector2(cellW, cellH), new Vector2(0, 1));
                if (item is CardDef cd)
                {
                    LeftAlign(btn);
                    var stripe = UIKit.Img("Stripe", btn.transform, null, UIKit.CardColorOf(cd.Color));
                    stripe.rectTransform.anchorMin = new Vector2(0, 0);
                    stripe.rectTransform.anchorMax = new Vector2(0, 1);
                    stripe.rectTransform.pivot = new Vector2(0, 0.5f);
                    stripe.rectTransform.sizeDelta = new Vector2(8, -10);
                    stripe.rectTransform.anchoredPosition = new Vector2(4, 0);
                }
                btn.onClick.AddListener(() => { Deselect(); Resolve(ev, opt, item); });
            }

            var back = UIKit.Btn("Back", panel, "뒤로", UIKit.Neutral(0x30343F), Color.white, 18);
            UIKit.Place((RectTransform)back.transform, new Vector2(w / 2, 40), new Vector2(160, 44));
            back.onClick.AddListener(() => { Deselect(); OpenEvent(n); });
        }

        void Resolve(EventDef ev, EventOption opt, object pick)
        {
            string result = JourneyEvents.Choose(run, opt, pick, rng);
            if (result == null) { Toast("지금은 고를 수 없어요", UIKit.Hex(0xFFA040)); return; }
            CloseModal();
            Rebuild();
            var panel = ModalPanel(ev.Title, new Vector2(900, 320), out modal);
            var text = UIKit.Label("Result", panel, $"<b>{opt.Label}</b>\n\n<color=#FFE08A>{result}</color>", 24, Color.white, TextAnchor.MiddleCenter);
            UIKit.Place(text.rectTransform, new Vector2(450, 175), new Vector2(820, 140));
            var ok = UIKit.Btn("Ok", panel, "확인", MenuKit.Accent, MenuKit.OnAccent, 22);
            UIKit.Place((RectTransform)ok.transform, new Vector2(450, 50), new Vector2(220, 54));
            ok.onClick.AddListener(() => { Deselect(); CloseModal(); Resume(); });
        }

        // ───────────────────────────── 장비 획득 ─────────────────────────────
        /// <summary>얻은 장비를 누구에게 줄지 고르거나, 추출해서 톱니로 바꿈</summary>
        void OpenLoot()
        {
            var loot = run.PendingLoot;
            if (loot == null) return;
            CloseModal();
            const float W = 1340f, H = 700f;
            var panel = ModalPanel("장비 획득 · 누구에게 장착할까요?", new Vector2(W, H), out modal);

            // 왼쪽: 얻은 장비
            var card = UIKit.Img("Item", panel, UIKit.RoundRect, UIKit.Neutral(0x232838), true);
            UIKit.Hairline(card);
            UIKit.Place(card.rectTransform, new Vector2(40, H - 110), new Vector2(430, 330), new Vector2(0, 1));
            var name = UIKit.Label("Name", card.transform, loot.Name, 30, UIKit.Hex(0xFFE08A), TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Place(name.rectTransform, new Vector2(24, 306), new Vector2(390, 40), new Vector2(0, 1));
            var role = UIKit.Label("Role", card.transform, RoleName(loot.Role), 15, UIKit.Neutral(0x9AA0AE), TextAnchor.UpperLeft);
            UIKit.Place(role.rectTransform, new Vector2(24, 262), new Vector2(390, 22), new Vector2(0, 1));
            var stat = UIKit.Label("Stat", card.transform,
                (loot.Hp > 0 ? $"<color=#7CFF9B>체력 +{loot.Hp}</color>  <size=15><color=#A79988>(착용자)</color></size>\n\n" : "") + $"<b>{loot.Desc}</b>",
                22, Color.white, TextAnchor.UpperLeft);
            UIKit.Place(stat.rectTransform, new Vector2(24, 222), new Vector2(390, 190), new Vector2(0, 1));
            var hint = UIKit.Label("Hint", panel,
                "빈 칸을 누르면 장착해요. 이미 낀 장비를 누르면 그 장비와 교체하고, 빼낸 장비는 추출돼요.\n파티 효과는 착용자가 전투에서 쓰러지면 끊겨요.",
                15, UIKit.Neutral(0x9AA0AE), TextAnchor.UpperLeft);
            UIKit.Place(hint.rectTransform, new Vector2(40, H - 456), new Vector2(430, 136), new Vector2(0, 1));
            // 이미 낀 장비 칸에 마우스를 올리면 안내 문구 자리에 빠지게 될 장비의 전체 효과 (2026-11-30)
            string hintText = hint.text;
            System.Action<EquipDef, CharacterDef> showSwap = (q, who) =>
            {
                if (hint == null) return;
                hint.text = q == null ? hintText
                    : $"<color=#FF8A80><b>교체하면 빠지는 장비</b></color>  <color=#A79988>{who.Name}</color>\n<color=#FFFFFF><b>{q.Name}</b> · {run.EquipText(q)}</color>";
            };

            var extract = UIKit.Btn("Extract", panel, $"추출  <color=#FFD36B>톱니 +{Equipment.ExtractValue}</color>", MenuKit.Surface2, MenuKit.Danger, 22);
            UIKit.Place((RectTransform)extract.transform, new Vector2(40, 40), new Vector2(430, 60), Vector2.zero);
            extract.onClick.AddListener(() =>
            {
                Deselect();
                run.PendingLoot = null;
                run.Cogs += Equipment.ExtractValue;
                Toast($"{loot.Name} 추출 · 톱니 +{Equipment.ExtractValue}", UIKit.Hex(0xFFD36B));
                CloseModal();
                Rebuild();
                Resume();
            });

            // 오른쪽: 전투원마다 장비 3칸
            var best = Equipment.Recommend(run, loot);
            for (int i = 0; i < run.Party.Count; i++)
            {
                var ch = run.Party[i];
                float top = H - 110f - i * 140f;
                bool excluded = run.IsExcluded(ch);
                var row = UIKit.Img("Row", panel, UIKit.RoundRect, ch == best ? UIKit.Hex(0x2B2A22) : UIKit.Neutral(0x1D212C), true);
                UIKit.Place(row.rectTransform, new Vector2(500, top), new Vector2(800, 128), new Vector2(0, 1));
                string hex = ColorUtility.ToHtmlStringRGB(UIKit.Hex(ch.Rgb));
                string star = ch.Id == run.LeaderId ? "<color=#FFD36B>★</color> " : "";
                var who = UIKit.Label("Who", row.transform,
                    $"{star}<color=#{hex}><b>{ch.Name}</b></color>   <size=15><color=#B8AA9B>" +
                    (excluded ? "파티에서 제외 (복귀하면 적용)" : $"체력 {run.StartHp(ch)}/{run.MaxHpOf(ch)}") + "</color></size>" +
                    (ch == best ? "   <size=15><color=#FFB84D><b>추천</b></color></size>" : ""),
                    21, Color.white, TextAnchor.MiddleLeft);
                UIKit.Place(who.rectTransform, new Vector2(20, 104), new Vector2(760, 30), new Vector2(0, 0.5f));

                var equips = run.EquipsOf(ch.Id);
                for (int s = 0; s < Equipment.Slots; s++)
                {
                    bool filled = s < equips.Count;
                    bool firstEmpty = s == equips.Count;
                    // 2026-11-30 사용자 요청: 이미 낀 장비는 이름 아래에 효과도 보여 줌 (교체할 때 무엇이 빠지는지 알 수 있게)
                    string label = filled ? $"<b>{equips[s].Name}</b>  <size=12><color=#FF8A80>교체</color></size>\n<size=13><color=#C8CEDA>{run.EquipText(equips[s], brief: true)}</color></size>"
                        : firstEmpty ? "<color=#7CFF9B><b>여기에 장착</b></color>" : "<color=#555B6B>빈 칸</color>";
                    var btn = UIKit.Btn("Slot", row.transform, label, filled ? ChoiceBg : firstEmpty ? UIKit.Hex(0x24402F) : UIKit.Neutral(0x1B1E28), Color.white, filled ? 16 : 17);
                    UIKit.Place((RectTransform)btn.transform, new Vector2(20 + s * 256, 10), new Vector2(246, 80), Vector2.zero);
                    if (filled)
                    {
                        var lt = btn.GetComponentInChildren<Text>();
                        lt.lineSpacing = 0.95f;
                        lt.rectTransform.offsetMin = new Vector2(8, 4);
                        lt.rectTransform.offsetMax = new Vector2(-8, -4);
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
                            Toast($"{member.Name}: {removed.Name} → {loot.Name} (추출 톱니 +{Equipment.ExtractValue})", UIKit.Hex(0xFFE08A));
                        }
                        else Toast($"{member.Name}: {loot.Name} 장착", UIKit.Hex(0xFFE08A));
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
        /// <summary>이벤트 · 상점 창에서 삽화 칸이 차지하는 폭 (창이 이만큼 왼쪽으로 넓어짐)</summary>
        const float EventArtW = 400f;
        /// <summary>고를 수 있는 선택지 · 상품 버튼의 바탕 (2026-12-06: 예전 남색 0x2F3A52가 황동 계기판 테마에서 혼자 차가워서 따뜻한 갈색으로)</summary>
        static readonly Color ChoiceBg = UIKit.Hex(0x4A3A26);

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

        /// <summary>
        /// 창(frame)의 왼쪽 칸에 삽화를 넣고, 내용을 놓을 오른쪽 칸을 돌려줌 (그 칸의 좌하단이 (0, 0), 크기는 예전 창과 같은 bodyW × h라서 내용 좌표를 고칠 필요가 없음).
        /// 가로 그림을 세로 칸에 맞게 가운데를 잘라 보여 줌 (삽화는 가운데에 주제가 있게 주문함). 그림이 없으면 frame을 그대로 돌려줌
        /// </summary>
        static RectTransform ArtBody(RectTransform frame, Texture2D art, float bodyW, float h)
        {
            if (art == null) return frame;
            float w = EventArtW - 34f, hh = h - 112f; // 제목 줄 아래부터 바닥까지
            var box = UIKit.Img("ArtFrame", frame, null, new Color(0, 0, 0, 0.5f));
            UIKit.Place(box.rectTransform, new Vector2(30, 28), new Vector2(w, hh), Vector2.zero);
            UIKit.Hairline(box);
            var go = new GameObject("Art", typeof(RectTransform));
            go.transform.SetParent(box.transform, false);
            var raw = go.AddComponent<RawImage>();
            raw.texture = art;
            raw.raycastTarget = false;
            UIKit.Stretch((RectTransform)go.transform, 2);
            float boxAspect = (w - 4f) / (hh - 4f), texAspect = (float)art.width / art.height;
            if (texAspect > boxAspect) { float u = boxAspect / texAspect; raw.uvRect = new Rect((1f - u) / 2f, 0f, u, 1f); }
            else { float v = texAspect / boxAspect; raw.uvRect = new Rect(0f, (1f - v) / 2f, 1f, v); }
            var body = UIKit.Rect("Body", frame);
            UIKit.Place(body, new Vector2(EventArtW, 0), new Vector2(bodyW, h), Vector2.zero);
            // 제목은 창 전체가 아니라 내용 칸의 가운데에 (삽화 칸만큼 오른쪽으로)
            var title = frame.Find("Title") as RectTransform;
            if (title != null) title.anchoredPosition += new Vector2(EventArtW / 2f, 0f);
            return body;
        }

        // ───────────────────────────── 헬퍼 ─────────────────────────────
        RectTransform ModalPanel(string title, Vector2 size, out GameObject root)
        {
            var dim = UIKit.Img("ModalDim", modalLayer, null, new Color(0, 0, 0, 0.72f));
            UIKit.Stretch(dim.rectTransform); MobileUI.Bleed(dim); // 넓은 화면: 무대 밖 좌우까지 덮음
            dim.raycastTarget = true;
            root = dim.gameObject;
            var panel = UIKit.Img("Panel", dim.transform, UIKit.RoundRect, UIKit.Neutral(0x181B24), true);
            UIKit.Hairline(panel);
            UIKit.Place(panel.rectTransform, new Vector2(960, 540), size);
            var tt = UIKit.Label("Title", panel.transform, title, 30, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Place(tt.rectTransform, new Vector2(size.x / 2, size.y - 44), new Vector2(size.x - 40, 44));
            return panel.rectTransform;
        }

        void CloseModal()
        {
            if (modal != null) Destroy(modal);
            modal = null;
            partySheetOpen = false;
        }

        static void Panel(RectTransform root, Vector2 bottomLeft, Vector2 size)
        {
            var img = UIKit.Img("Panel", root, UIKit.RoundRect, UIKit.Neutral(0x151821), true);
            UIKit.Hairline(img);
            UIKit.Place(img.rectTransform, bottomLeft, size, Vector2.zero);
        }

        static Text Label(RectTransform parent, string text, int size, Vector2 pos, Vector2 box, TextAnchor anchor, FontStyle style, Color? color = null, Vector2? pivot = null)
        {
            var t = UIKit.Label("Label", parent, text, size, color ?? Color.white, anchor, style);
            UIKit.Place(t.rectTransform, pos, box, pivot ?? new Vector2(0, 0.5f));
            return t;
        }

        /// <summary>ties = 선로의 침목 무늬 (지나온 길에만: 선을 가로지르는 짧은 금이 일정한 간격으로)</summary>
        static void Line(RectTransform parent, Vector2 a, Vector2 b, Color color, float width, bool ties = false)
        {
            var img = UIKit.Img("Line", parent, null, color);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0, 0.5f);
            rt.anchoredPosition = a;
            var d = b - a;
            rt.sizeDelta = new Vector2(d.magnitude, width);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            if (!ties) return;
            const float step = 15f;
            for (float at = 40f; at < d.magnitude - 34f; at += step) // 칸(마름모)에 닿는 양 끝은 비움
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
            t.rectTransform.offsetMin = new Vector2(22, 2);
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
