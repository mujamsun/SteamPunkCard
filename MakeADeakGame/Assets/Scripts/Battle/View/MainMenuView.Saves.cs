using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TS = SteamPunkCard.Battle.View.UIKit.TypeStyle;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 세이브 데이터 화면 (2026-12-15 사용자 요청: 전투원 보기의 탭에서 따로 빼 로비에서 바로 들어가는 화면으로).
    /// 왼쪽: 모든 전투원의 세이브 (전투원 명부 순서로 묶고, 묶음 안에서는 최근 것이 위).
    /// 오른쪽: 고른 세이브의 카드를 실제 카드 그림(CardView)으로 늘어놓고, 카드마다 옆에 보유 매수 · 강화 · 초강화 종류. 그 아래 공용 카드 · 장비.
    /// 도전 파티는 세이브 데이터 도전 화면에서 고름 (MainMenuView.Challenge.cs)
    /// </summary>
    public partial class MainMenuView
    {
        int saveSel = -1;
        float saveScroll, saveCardScroll;
        bool saveDeleteArmed;

        static readonly Color EpiColor = UIKit.Hex(0xFFE08A), DivineColor = UIKit.Hex(0xFF8CF0);
        const string EpiHex = "#FFE08A", DivineHex = "#FF8CF0";

        /// <summary>세이브 목록 순서: 전투원 명부 순서로 묶고, 묶음 안에서는 최근 것(목록 뒤쪽)이 위. 돌려주는 값은 전체 세이브 목록 번호</summary>
        List<int> SaveOrder(List<CharSave> saves)
        {
            int Rank(string id) { int r = roster.FindIndex(c => c.Id == id); return r < 0 ? int.MaxValue : r; }
            return Enumerable.Range(0, saves.Count).OrderBy(i => Rank(saves[i].charId)).ThenByDescending(i => i).ToList();
        }

        static string SaveWhere(CharSave s) => s.cleared ? $"<color={MenuKit.AccentHex}>여정 완주</color>" : $"{s.floor}층까지";
        static string SaveStats(CharSave s) =>
            $"강화 {s.epiphanies.Count(e => e.epiphany)}종 · 초강화 {s.epiphanies.Count(e => e.divine != 0)}종 · 장비 {s.equips.Count}개";
        static string SaveWhen(CharSave s) => s.date + (string.IsNullOrEmpty(s.partyName) ? "" : $" · {MenuKit.Escape(s.partyName)}");

        /// <summary>
        /// 세이브 목록 (전투원별 묶음 머리 + 세이브 줄). 세이브 데이터 화면과 도전 파티 창이 같이 씀.
        /// cols = 줄을 몇 열로 놓을지 (묶음 머리는 언제나 한 줄 전체). row = 줄 안에 더 그릴 것 (줄, 세이브 번호, 줄 크기). 내용 높이를 돌려줌
        /// </summary>
        float SaveList(RectTransform body, List<CharSave> saves, float width, int cols, System.Func<int, bool> isOn, System.Action<int> onPick,
            System.Action<RectTransform, int, Vector2> row, float rightPad = 0f)
        {
            bool touch = MobileUI.Active;
            const float gap = 10f;
            float headH = touch ? 84f : 54f, rowH = touch ? 156f : 84f, y = 0f;
            float rowW = (width - (cols - 1) * gap) / cols;
            int bodyF = UIKit.FontSize(MenuKit.Body, TS.Footnote), capF = UIKit.FontSize(MenuKit.Caption, TS.Caption2), headF = UIKit.FontSize(MenuKit.Headline, TS.Subhead);
            foreach (var group in SaveOrder(saves).GroupBy(i => saves[i].charId))
            {
                var ch = CardLibrary.Character(group.Key);
                var head = UIKit.Rect("Group_" + group.Key, body);
                MenuKit.Top(head, 0, y, new Vector2(width, headH));
                float fd = touch ? 62f : 40f;
                if (ch != null) MenuKit.Face(head, ch, fd, new Vector2(fd / 2 + 8, headH / 2), SteamKit.Brass);
                string hex = ch != null ? ColorUtility.ToHtmlStringRGB(UIKit.Hex(ch.Rgb)) : "FFFFFF";
                TouchType.Sans(MenuKit.Label(head, $"<color=#{hex}><b>{ch?.Name ?? group.Key}</b></color>   <size={capF}><color={MenuKit.Text2Hex}>세이브 {group.Count()}개</color></size>",
                    headF, MenuKit.Text, new Vector2(fd + 26, headH / 2), new Vector2(width - fd - 30, touch ? 56 : 34)));
                y += headH + 4f;
                int k = 0;
                foreach (int idx in group)
                {
                    int i = idx;
                    var s = saves[i];
                    var r = MenuKit.Row(body, "Save_" + i, (k % cols) * (rowW + gap), y + (k / cols) * (rowH + gap), new Vector2(rowW, rowH), isOn(i), () => onPick(i), "세이브 줄", MenuKit.Surface);
                    // 줄 글은 폭 전부, 마지막 줄(날짜)만 rightPad를 비움 (도전 파티 창이 거기에 몇 번째인지를 적음)
                    float tw = rowW - 30 - 16, lastW = tw - rightPad;
                    if (touch)
                    {
                        FitIfLong(TouchType.Sans(MenuKit.Label(r, $"{SaveWhere(s)} · 카드 {s.CardCount}장", bodyF, MenuKit.Text, new Vector2(30, rowH / 2 + 46), new Vector2(tw, 46), TextAnchor.MiddleLeft, FontStyle.Bold)), capF);
                        FitIfLong(MenuKit.Label(r, SaveStats(s), capF, MenuKit.Text2, new Vector2(30, rowH / 2), new Vector2(tw, 42)), capF);
                        FitIfLong(MenuKit.Label(r, SaveWhen(s), capF, MenuKit.Text3, new Vector2(30, rowH / 2 - 44), new Vector2(lastW, 42)), capF);
                    }
                    else
                    {
                        // 컴퓨터: 윗줄 = 어디까지 · 카드, 아랫줄 = 강화 · 장비 + 날짜 (한 줄에 다 넣으면 좁은 줄에서 잘림)
                        MenuKit.Fit(MenuKit.Label(r, $"{SaveWhere(s)} · 카드 {s.CardCount}장   <color={MenuKit.Text2Hex}><size={MenuKit.Caption}>{SaveStats(s)}</size></color>", MenuKit.Body, MenuKit.Text,
                            new Vector2(30, rowH / 2 + 15), new Vector2(tw, 28), TextAnchor.MiddleLeft, FontStyle.Bold));
                        MenuKit.Fit(MenuKit.Label(r, SaveWhen(s), MenuKit.Caption, MenuKit.Text3, new Vector2(30, rowH / 2 - 18), new Vector2(lastW, 24)));
                    }
                    row?.Invoke(r, i, new Vector2(rowW, rowH));
                    k++;
                }
                y += (k + cols - 1) / cols * (rowH + gap) + 8f;
            }
            return y;
        }

        void BuildSaves(RectTransform root)
        {
            float L = EdgeL, R = EdgeR;
            MenuKit.NavBar(root, "세이브 데이터", Back, L);
            var book = SaveStore.Load();
            var saves = book.saves;
            bool touch = MobileUI.Active;
            int bodyF = UIKit.FontSize(MenuKit.Body, TS.Footnote), capF = UIKit.FontSize(MenuKit.Caption, TS.Caption2), headF = UIKit.FontSize(MenuKit.Headline, TS.Subhead);

            // 위 줄 오른쪽: 세이브 수 · [세이브 도전] (도전 파티는 그 화면에서 고름)
            float chW = touch ? 440f : 300f;
            MenuKit.IconButton(root, Glyph.Swords, "세이브 도전", MenuKit.Kind.Secondary, new Vector2(R, MenuKit.NavY), new Vector2(chW, MenuKit.BarH), () => Go(Page.Challenge),
                new Vector2(1, 0.5f), UIKit.FontSize(MenuKit.Body, TS.Footnote));
            TouchType.Sans(MenuKit.Label(root, $"<b>저장 {saves.Count}개</b>", headF, MenuKit.Text, new Vector2(R - chW - 24, MenuKit.NavY), new Vector2(300, touch ? 56 : 34),
                TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f)));

            float bot = Bot, top = touch ? 930f : 940f, viewH = top - bot;
            if (saves.Count == 0)
            {
                var empty = MenuKit.Panel(root, new Vector2(L, bot), new Vector2(R - L, viewH), null, "세이브 내용");
                MenuKit.Label(empty, "세이브 데이터가 아직 없어요.\n여정이 끝날 때 남길 전투원으로 고르면 여기에 기록돼요.\n" +
                    $"<color={MenuKit.Text3Hex}>영혼석은 30층을 모두 돌파한 여정에서만 생겨요 (남기지 않은 전투원 1명당 1개).</color>",
                    bodyF, MenuKit.Text2, new Vector2((R - L) / 2, viewH / 2), new Vector2(R - L - 120, touch ? 260 : 120), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                return;
            }
            if (saveSel < 0 || saveSel >= saves.Count) saveSel = SaveOrder(saves)[0];

            // ── 왼쪽: 세이브 목록 ──
            // 2026-12-15 반응형: 터치는 폭의 26% (500 ~ 700), 나머지는 카드 그림 칸이 다 씀
            float lw = touch ? Mathf.Clamp((R - L) * 0.26f, 500f, 700f) : 520f;
            MenuKit.Panel(root, new Vector2(L, bot), new Vector2(lw, viewH), null, "세이브 목록");
            var scroll = MenuKit.Scroll("Saves", root, new Vector2(L + 8, bot + 8), new Vector2(lw - 16, viewH - 16), out var body);
            float listH = SaveList(body, saves, lw - 16 - 18, 1, i => i == saveSel, i => { saveSel = i; saveDeleteArmed = false; saveCardScroll = 0f; Rebuild(); }, null);
            MenuKit.FinishScroll(scroll, listH, saveScroll);
            scroll.onValueChanged.AddListener(_ => saveScroll = body.anchoredPosition.y);

            // ── 오른쪽: 고른 세이브 ──
            var sel = saves[saveSel];
            var ch = CardLibrary.Character(sel.charId);
            float px = L + lw + (touch ? 20f : 24f), pw = R - px, ph = viewH;
            var panel = MenuKit.Panel(root, new Vector2(px, bot), new Vector2(pw, ph), null, "세이브 내용");

            // 머리: 얼굴 · 이름 · 어디까지 / 요약 / 날짜 · 파티 이름, 오른쪽 위에 [이 세이브 지우기]
            float headH = touch ? 168f : 104f, fd = touch ? 118f : 74f;
            if (ch != null) MenuKit.Face(panel, ch, fd, new Vector2(40 + fd / 2, ph - 20 - headH / 2), MenuKit.Accent);
            float tx = 40 + fd + (touch ? 34f : 26f), delW = touch ? 400f : 230f, delH = touch ? 104f : 52f, tw = pw - tx - delW - 60;
            string hex = ch != null ? ColorUtility.ToHtmlStringRGB(UIKit.Hex(ch.Rgb)) : "FFFFFF";
            int nameF = UIKit.FontSize(MenuKit.Title, TS.Title3);
            var nameT = MenuKit.Label(panel, $"<color=#{hex}>{ch?.Name ?? sel.charId}</color>  <size={headF}>{SaveWhere(sel)}</size>", nameF, MenuKit.Text,
                new Vector2(tx, ph - 20 - (touch ? 34 : 22)), new Vector2(tw, touch ? 66 : 42), TextAnchor.MiddleLeft, FontStyle.Bold);
            nameT.font = UIKit.TitleFont;
            MenuKit.Fit(MenuKit.WordIcon(TouchType.Sans(MenuKit.Label(panel, $"최대 체력 {sel.maxHp} · 강화 {sel.epiphanies.Count(e => e.epiphany)}종 · 초강화 {sel.epiphanies.Count(e => e.divine != 0)}종" /* 카드 · 장비 수는 아래 칸 머리말에 있음 (2026-12-18) */, bodyF, MenuKit.Text2,
                new Vector2(tx, ph - 20 - (touch ? 92 : 60)), new Vector2(tw, touch ? 46 : 28))), "최대 체력", SteamIcons.Hp, MenuKit.HpTint), capF);
            FitIfLong(MenuKit.Label(panel, SaveWhen(sel), capF, MenuKit.Text3, new Vector2(tx, ph - 20 - (touch ? 140 : 88)), new Vector2(tw, touch ? 42 : 22)), capF);
            MenuKit.Button(panel, saveDeleteArmed ? "한 번 더 누르면 삭제" : "이 세이브 지우기", MenuKit.Kind.Destructive, new Vector2(pw - 30, ph - 20 - delH / 2), new Vector2(delW, delH),
                () =>
                {
                    if (!saveDeleteArmed) { saveDeleteArmed = true; Rebuild(); return; }
                    saveDeleteArmed = false;
                    DeleteSave(saveSel);
                    saveSel = -1;
                    Rebuild();
                }, new Vector2(1, 0.5f), UIKit.FontSize(MenuKit.Body, TS.Caption1));
            float ruleY = ph - 20 - headH - 10;
            var rule = UIKit.Img("Rule", panel, null, MenuKit.LineDim);
            UIKit.Place(rule.rectTransform, new Vector2(40, ruleY), new Vector2(pw - 80, 2), Vector2.zero);

            // 카드 그림 칸 (스크롤): 카드 · 공용 카드 · 장비
            float gx = 30f, gw = pw - 60f, gh = ruleY - 12f - 20f;
            var grid = MenuKit.Scroll("SaveCards", panel, new Vector2(gx, 20), new Vector2(gw, gh), out var gbody);
            float y = touch ? 14f : 10f, innerW = gw - 22f;
            var own = sel.cards.Select(c => (def: ch?.Card(c.id), count: c.count)).Where(c => c.def != null).ToList();
            var commons = sel.commons.GroupBy(id => id).Select(g => (def: CardLibrary.Common(g.Key, sel.charId), count: g.Count())).Where(c => c.def != null).ToList();
            y += MenuKit.Block(gbody, $"<b>카드</b>   <color={MenuKit.Text2Hex}>{own.Count}종 · {own.Sum(c => c.count)}장</color>", headF, MenuKit.Text, 10, y, innerW) + (touch ? 12f : 8f);
            y += CardGrid(gbody, own, sel, y, innerW);
            if (commons.Count > 0)
            {
                y += touch ? 20f : 14f;
                y += MenuKit.Block(gbody, $"<b>공용 카드</b>   <color={MenuKit.Text2Hex}>{commons.Count}종 · {commons.Sum(c => c.count)}장</color>", headF, MenuKit.Text, 10, y, innerW) + (touch ? 12f : 8f);
                y += CardGrid(gbody, commons, null, y, innerW);
            }
            y += touch ? 20f : 14f;
            y += MenuKit.Block(gbody, $"<b>장비</b>   <color={MenuKit.Text2Hex}>{sel.equips.Count}개</color>", headF, MenuKit.Text, 10, y, innerW) + (touch ? 10f : 6f);
            var eq = new System.Text.StringBuilder();
            foreach (var id in sel.equips)
            {
                var e = Equipment.Get(id);
                if (eq.Length > 0) eq.Append('\n');
                eq.Append(e == null ? $"·  {id}" : $"·  <b>{e.Name}</b>   <color={MenuKit.Text2Hex}>{MenuKit.RoleName(e.Role)} · {e.Short}</color>");
            }
            if (eq.Length > 0) y += MenuKit.Block(gbody, eq.ToString(), bodyF, MenuKit.Text, 10, y, innerW) + 16f; // 장비가 없으면 머리말의 0개로 충분 ('없음' 줄 삭제)
            MenuKit.FinishScroll(grid, y, saveCardScroll);
            grid.onValueChanged.AddListener(_ => saveCardScroll = gbody.anchoredPosition.y);
        }

        /// <summary>
        /// 카드 그림을 늘어놓고 카드마다 오른쪽에 "×매수 · 강화 / 초강화 종류"를 적음. save가 있으면 그 세이브의 강화 기록으로 강화 · 초강화를 표시
        /// (강화한 카드는 그림 둘레도 그 색). y = 스크롤 내용 위에서부터의 자리, 높이를 돌려줌
        /// </summary>
        float CardGrid(RectTransform body, List<(CardDef def, int count)> cards, CharSave save, float y, float width)
        {
            if (cards.Count == 0) return 0f;
            bool touch = MobileUI.Active;
            // 카드 앞면 글자는 카드 좌표로 13~20 → 터치는 1.6배여야 30, 컴퓨터는 0.95배여야 12 (전투원 보기의 카드 탭과 같은 기준)
            float scale = touch ? 1.6f : 0.95f;
            Vector2 card = CardView.Size * scale + new Vector2(14, 14); // CardTile의 강조 틀까지
            float textW = touch ? 230f : 132f, cellGap = touch ? 14f : 10f, colGap = touch ? 34f : 26f, rowGap = touch ? 50f : 26f, topPad = touch ? 46f : 22f; // 카드 위로 솟은 얼굴 핀 자리
            float cellW = card.x + cellGap + textW;
            int cols = Mathf.Max(1, Mathf.FloorToInt((width - 10f + colGap) / (cellW + colGap)));
            int rows = (cards.Count + cols - 1) / cols;
            float h = topPad + rows * card.y + (rows - 1) * rowGap + 6f;
            var holder = UIKit.Rect("CardGrid", body);
            MenuKit.Top(holder, 0, y, new Vector2(width, h));
            int countF = UIKit.FontSize(MenuKit.Headline, TS.Title3), tagF = UIKit.FontSize(MenuKit.Body, TS.Footnote), smallF = UIKit.FontSize(MenuKit.Caption, TS.Caption2);
            for (int i = 0; i < cards.Count; i++)
            {
                var (def, count) = cards[i];
                float x0 = 10f + (i % cols) * (cellW + colGap), top = h - topPad - (i / cols) * (card.y + rowGap);
                var tile = MenuKit.CardTile(holder, def, new Vector2(x0 + card.x / 2, top - card.y / 2), scale, false, null);
                var epi = save?.epiphanies.FirstOrDefault(e => e.id == def.Id);
                var divine = epi == null || epi.divine == 0 ? DivineKind.None : DivineSave.Read(epi.divine);
                bool up = epi != null && (epi.epiphany || divine != DivineKind.None);
                if (up) tile.GetComponent<Image>().color = divine != DivineKind.None ? DivineColor : EpiColor; // 강화한 카드: 그림 둘레를 그 색으로
                string tag = divine != DivineKind.None ? $"<color={DivineHex}><b>초강화</b></color>\n<size={smallF}><color={DivineHex}>{Story.DivineName(divine, def)}</color></size>"
                    : up ? $"<color={EpiHex}><b>강화</b></color>"
                    : ""; // 강화하지 않은 카드는 꼬리표 없이 (2026-12-18: '강화 전' 삭제)
                var label = MenuKit.Label(holder, $"<size={countF}><b>×{count}</b></size>" + (tag.Length > 0 ? "\n" + tag : ""), tagF, MenuKit.Text,
                    new Vector2(x0 + card.x + cellGap, top - 4), new Vector2(textW, card.y - 8), TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0, 1));
                label.lineSpacing = 1.05f;
                TouchType.Sans(label);
            }
            return h;
        }

        /// <summary>
        /// 넘칠 때만 줄여 맞춤. 가장 작은 글자(터치 30)인 줄에 MenuKit.Fit을 늘 걸면 Unity의 맞춤이 들어가는 글도 29.3으로 그려서
        /// 화면 점검이 작은 글자로 적음 (2026-12-15)
        /// </summary>
        static Text FitIfLong(Text t, int min)
        {
            if (t.preferredWidth > t.rectTransform.rect.width) MenuKit.Fit(t, min);
            return t;
        }

        /// <summary>세이브 데이터 화면에서 이 세이브를 고른 상태로 (화면 점검 스크립트)</summary>
        public void ShowSave(int index)
        {
            saveSel = index;
            saveCardScroll = 0f;
            saveDeleteArmed = false;
            Rebuild();
        }

        /// <summary>세이브 하나를 지움. 도전 파티에 있던 세이브는 빠지고, 뒤 번호는 하나씩 당겨짐</summary>
        static void DeleteSave(int del)
        {
            var b = SaveStore.Load();
            if (del < 0 || del >= b.saves.Count) return;
            b.saves.RemoveAt(del);
            challengePick.Remove(del);
            for (int k = 0; k < challengePick.Count; k++) if (challengePick[k] > del) challengePick[k]--;
            SaveStore.Save(b);
        }
    }
}
