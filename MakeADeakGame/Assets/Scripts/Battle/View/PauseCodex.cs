using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using TS = SteamPunkCard.Battle.View.UIKit.TypeStyle;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 전체 카드 보기 (일시정지 화면의 [전체 카드]에서 열림).
    /// 2026-11-27: 네 전투원의 설명을 한 화면에 다 깔던 것 → 메인 메뉴의 전투원 보기와 같은 방식으로.
    ///   왼쪽: 파티 전투원 4명 (체력) · 가운데: 고른 전투원의 카드를 설명 없이 (보유 장수 · 강화 상태만 아래에) · 오른쪽: 누른 카드의 설명
    ///   패시브 · 리더 스킬 · 장비는 [소개] 탭
    /// 색 범례 줄을 없애고, 강화 · 발현 같은 상태는 누른 카드의 설명에 글로 풀어 씀
    /// </summary>
    public static class PauseCodex
    {
        class State
        {
            public int Member;      // 보고 있는 전투원 (파티 순서)
            public int Tab;         // 0 = 카드, 1 = 소개
            public string CardId;   // 누른 카드
        }

        /// <param name="onClose">닫고 일시정지 화면으로 돌아감</param>
        /// <param name="onResume">닫고 전투를 바로 계속</param>
        public static GameObject Build(RectTransform layer, Battle b, Action onClose, Action onResume)
        {
            var dim = UIKit.Img("PauseCodex", layer, null, MenuKit.Bg); // 뒤의 전투 화면이 비치면 글이 겹쳐 보여서 완전히 가림
            UIKit.Stretch(dim.rectTransform); MobileUI.Bleed(dim); // 넓은 화면: 무대 밖 좌우까지 덮음
            dim.raycastTarget = true;

            var party = b.Run.Party;
            var state = new State { Member = Mathf.Max(0, party.FindIndex(ch => b.Leader != null && ch.Id == b.Leader.Id)) };
            GameObject content = null;
            Action rebuild = null;
            rebuild = () =>
            {
                if (content != null) Object.Destroy(content);
                var root = UIKit.Rect("Content", dim.transform);
                UIKit.Stretch(root);
                content = root.gameObject;
                BuildContent(root, b, state, rebuild, onClose, onResume);
            };
            rebuild();
            return dim.gameObject;
        }

        static void BuildContent(RectTransform root, Battle b, State state, Action rebuild, Action onClose, Action onResume)
        {
            var party = b.Run.Party;
            state.Member = Mathf.Clamp(state.Member, 0, party.Count - 1);
            var ch = party[state.Member];

            // 2026-12-13 HIG 글자 크기: 터치는 화면 제목 61 · 본문 36 · 꼬리표 30 (컴퓨터 34 · 20 · 16), 위 줄 버튼은 높이 122.
            // 왼쪽 목록은 넓히고 줄을 높임 (파티 4명이라 그대로 다 보임)
            bool touch = MobileUI.Active;
            int bodyF = UIKit.FontSize(MenuKit.Body, TS.Footnote), capF = UIKit.FontSize(MenuKit.Caption, TS.Caption2), btnF = UIKit.FontSize(MenuKit.Body, TS.Subhead);
            float barH = touch ? 122f : MenuKit.ButtonH;
            float L = MobileUI.EdgeL, R = MobileUI.EdgeR, bot = Bot; // 2026-12-13 반응형: 터치는 화면 양 끝까지

            float btnW = touch ? 280f : 230f;
            // 위 줄: 제목 + 닫기 / 계속 (대표 동작은 [계속] 하나)
            MenuKit.Label(root, "전체 카드", UIKit.FontSize(MenuKit.Title, TS.Title2), MenuKit.Text, new Vector2(L, MenuKit.NavY), new Vector2(600, touch ? 74 : 50), TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Button(root, "계속 (Space)", MenuKit.Kind.Primary, new Vector2(R, MenuKit.NavY), new Vector2(btnW, barH), () => onResume?.Invoke(), new Vector2(1, 0.5f), btnF);
            MenuKit.Button(root, "닫기 (C / Esc)", MenuKit.Kind.Secondary, new Vector2(R - btnW - 12, MenuKit.NavY), new Vector2(btnW, barH), () => onClose?.Invoke(), new Vector2(1, 0.5f), btnF);

            // 왼쪽: 파티 전투원
            const float rowGap = 8f;
            float lw = touch ? Mathf.Clamp((R - L) * 0.24f, 440f, 600f) : 340f, rowH = touch ? Mathf.Max(150f, (940f - bot - 16f - 3 * rowGap) / 4f) : 96f;
            float faceX = touch ? 62f : 56f, faceD = touch ? 76f : 64f, textX = touch ? 116f : 102f, textW = touch ? lw - 16f - textX - 12f : lw - 130f;
            var list = MenuKit.Panel(root, new Vector2(L, bot), new Vector2(lw, 940 - bot));
            for (int i = 0; i < party.Count; i++)
            {
                int idx = i;
                var c = party[i];
                bool on = i == state.Member;
                var row = UIKit.Img("Row_" + c.Id, list, UIKit.RoundRectSmall, on ? MenuKit.Surface3 : new Color(0, 0, 0, 0), true);
                MenuKit.Top(row.rectTransform, 8, 8 + i * (rowH + rowGap), new Vector2(lw - 16, rowH));
                MenuKit.Clickable(row, () => { state.Member = idx; state.CardId = null; rebuild(); });
                if (on) MenuKit.SelectionBar(row.transform);
                UIKit.Place(CharacterArt.Portrait(row.transform, c, faceD), new Vector2(faceX, rowH / 2), new Vector2(faceD, faceD));
                bool isLeader = b.Leader != null && b.Leader.Id == c.Id;
                var nameLabel = MenuKit.Label(row.transform, c.Name + (isLeader ? $"  <size={capF}><color={MenuKit.AccentHex}>★ 리더</color></size>" : ""),
                    bodyF, MenuKit.Text, new Vector2(textX, rowH / 2 + (touch ? 42 : 14)), new Vector2(textW, touch ? 46 : 28), TextAnchor.MiddleLeft, FontStyle.Bold);
                TouchType.Sans(nameLabel);
                // 터치: 상태 글이 길면 ("파티에서 제외 · 카드 없음") 두 줄까지
                var hpLabel = MenuKit.WordIcon(MenuKit.Label(row.transform, HpText(b, c), capF, MenuKit.Text2, new Vector2(textX, rowH / 2 - (touch ? 27 : 16)), new Vector2(textW, touch ? 76 : 22), touch ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft), "체력", SteamIcons.Hp, MenuKit.HpTint);
                // 2026-12-18: 두 줄 자리를 잡아 둔 상자에 한 줄만 적히면 (대부분) 이름 + 체력 덩어리가 초상 가운데보다 위로 치우침 → 비는 높이의 절반만큼 둘 다 내림
                float spare = touch ? hpLabel.rectTransform.sizeDelta.y - hpLabel.preferredHeight : 0f;
                if (spare > 8f)
                {
                    nameLabel.rectTransform.anchoredPosition += new Vector2(0f, -spare / 2f);
                    hpLabel.rectTransform.anchoredPosition += new Vector2(0f, -spare / 2f);
                }
            }

            // 오른쪽 위: 고른 전투원 + 탭 (터치: 탭 틀의 위 끝을 940에 맞춤)
            float rx = touch ? L + lw + 24f : lw + 100f;
            float segW = touch ? 220f : 176f, segX = touch ? R - segW * 2f - 8f : 1500f;
            string hex = ColorUtility.ToHtmlStringRGB(UIKit.Hex(ch.Rgb));
            MenuKit.Label(root, $"<color=#{hex}>{ch.Name}</color>", UIKit.FontSize(MenuKit.LargeTitle, TS.Title2), MenuKit.Text, new Vector2(rx, touch ? 903 : 900), new Vector2(700, touch ? 74 : 64), TextAnchor.MiddleLeft, FontStyle.Bold);
            var stat = TouchType.Sans(MenuKit.Label(root, $"{ch.Title} · {HpText(b, ch)}", bodyF, MenuKit.Text2, new Vector2(rx + 4, touch ? 838 : 850), new Vector2(touch ? segX - rx - 24 : 1000, touch ? 46 : 30)));
            if (touch) MenuKit.Fit(stat, capF); // 탭 왼쪽까지만, 넘치면 30까지 줄어듦
            MenuKit.Segmented(root, new Vector2(segX, touch ? 940f - (MenuKit.SegH + 8f) / 2f : 880f), segW, new[] { "카드", "소개" }, state.Tab, i => { state.Tab = i; rebuild(); });

            if (state.Tab == 0) BuildCards(root, b, ch, state, rebuild, rx);
            else BuildIntro(root, b, ch, rx);
        }

        /// <summary>내용이 놓이는 아래 끝 · 이름 줄 아래에서 시작하는 위 끝까지의 높이 (컴퓨터 60 · 740)</summary>
        static float Bot => MobileUI.Pick(60f, 36f);
        static float ViewH => 800f - Bot;

        static string HpText(Battle b, CharacterDef ch)
        {
            var unit = b.Allies.FirstOrDefault(a => a.Char != null && a.Char.Id == ch.Id);
            if (unit != null) return unit.Alive ? $"체력 {unit.Hp}/{unit.MaxHp}" : "<color=#FF7B72>전투 불능</color>";
            return b.Run.IsExcluded(ch) ? "<color=#FF7B72>파티에서 제외 · 카드 없음</color>" : "";
        }

        /// <summary>그 전투원의 카드 + 그 전투원이 만드는 파생 카드 (나유시우스는 색별 파생 카드 5종)</summary>
        static List<CardDef> CardsOf(CharacterDef ch)
        {
            var cards = ch.Cards.ToList();
            if (ch.Id == CardLibrary.Nayu) cards.AddRange(CardLibrary.AllDerivatives());
            cards.AddRange(ch.Derivatives.Where(d => cards.All(c => c.Id != d.Id)));
            return cards;
        }

        // ───────────────────────────── 카드 탭 ─────────────────────────────
        static void BuildCards(RectTransform root, Battle b, CharacterDef ch, State state, Action rebuild, float rx)
        {
            var cards = CardsOf(ch);
            var sel = cards.FirstOrDefault(d => d.Id == state.CardId) ?? cards.FirstOrDefault();
            if (sel == null) return;

            // 카드들: 그림만, 아래에 보유 장수 · 강화 상태 한 줄씩
            // 2026-12-13 HIG 글자 크기: 카드 앞면의 글자는 카드 좌표로 19~20이라 터치에서는 1.6배로 놓아야 30이 됨 → 한 줄 4장 → 2장 (세로 스크롤),
            // 카드 아래 글도 30 (두 줄). 카드가 커진 만큼 위 여백 · 줄 간격을 넓힘 (카드 위로 솟은 얼굴 핀 자리)
            bool touch = MobileUI.Active;
            int cols = 4;
            float scale = 0.9f;
            if (touch) MainMenuView.FitCards(cards.Count, MobileUI.EdgeR - rx, ViewH, out cols, out scale, 86f);
            float noteH = touch ? 86f : 52f, gapY = touch ? 50f : 18f, topPad = touch ? 46f : 16f;
            const float gapX = 28f;
            float viewH = ViewH;
            Vector2 size = CardView.Size * scale;
            float viewW = touch ? 16 + cols * size.x + (cols - 1) * gapX + 40 : 780f;
            int rows = (cards.Count + cols - 1) / cols;
            float cellH = size.y + noteH + gapY;
            float contentH = topPad + rows * cellH;
            var grid = MenuKit.Scroll("Cards", root, new Vector2(rx, Bot), new Vector2(viewW, viewH), out var body);
            MenuKit.FinishScroll(grid, contentH);
            for (int i = 0; i < cards.Count; i++)
            {
                var d = cards[i];
                float cx = 16 + size.x / 2 + (i % cols) * (size.x + gapX);
                float top = topPad + (i / cols) * cellH;
                MenuKit.CardTile(body, d, new Vector2(cx, contentH - top - size.y / 2), scale, d.Id == sel.Id, () => { state.CardId = d.Id; rebuild(); });
                var note = UIKit.Label("Note", body, Note(b, d), UIKit.FontSize(MenuKit.Caption, TS.Caption2), MenuKit.Text2, TextAnchor.UpperCenter);
                UIKit.Place(note.rectTransform, new Vector2(cx, contentH - top - size.y - 10), new Vector2(size.x + 24, noteH - 8), new Vector2(0.5f, 1));
            }

            // 누른 카드의 설명 (터치: 카드 칸이 좁아진 만큼 넓어짐)
            float ph = viewH;
            float px = rx + viewW + (touch ? 20f : 40f), pw = MobileUI.EdgeR - px;
            var panel = MenuKit.Panel(root, new Vector2(px, Bot), new Vector2(pw, ph));
            var text = MenuKit.Scroll("CardText", panel, new Vector2(36, 30), new Vector2(pw - 60, ph - 60), out var tbody);
            MenuKit.FinishScroll(text, MenuKit.Block(tbody, Detail(b, sel), UIKit.FontSize(MenuKit.Body, pw >= 760f ? TS.Subhead : TS.Footnote), MenuKit.Text, 0, 0, pw - 84) + 10);
        }

        static bool IsLeaderSkill(Battle b, CardDef def) => def.IsLeaderCard && b.Leader != null && b.Leader.LeaderCard != null && b.Leader.LeaderCard.Id == def.Id;

        /// <summary>카드 아래 두 줄: 보유 장수 / 강화 상태. 색과 함께 글자 · ★로도 구분됨</summary>
        static string Note(Battle b, CardDef def)
        {
            string first;
            if (IsLeaderSkill(b, def)) first = $"<color={MenuKit.AccentHex}>리더 스킬</color>";
            else if (def.IsDerivative) first = "파생 카드";
            else if (b.Run.IsPrototype) first = $"{def.Copies}장";
            else
            {
                int owned = b.Run.OwnedCount(def);
                first = owned == 0 ? $"<color={MenuKit.Text3Hex}>보유 0/{def.Copies}</color>" : $"<color=#F2F4F8>보유 {owned}/{def.Copies}</color>";
            }
            string second = "";
            var divine = b.DivineOf(def);
            if (b.FlashRewardOf(def) != null) second = "<color=#7FE3F0>★ 발현</color>";
            else if (b.IsPendingDivine(def)) second = "<color=#FF8CF0>★ 초강화 대기</color>";
            else if (b.IsPendingEpiphany(def)) second = "<color=#FFE08A>★ 강화 대기</color>";
            else if (divine != DivineKind.None) second = "<color=#FF8CF0>초강화</color>";
            else if (b.IsEpiphany(def)) second = "<color=#FFE08A>강화</color>";
            return second.Length > 0 ? first + "\n<b>" + second + "</b>" : first;
        }

        /// <summary>누른 카드의 설명: 이름 · 색 · 코스트 · 보유 → 지금 상태를 글로 → 효과 (강화됐으면 강화된 효과) → 강화 후 · 초강화</summary>
        static string Detail(Battle b, CardDef def)
        {
            bool leaderSkill = IsLeaderSkill(b, def);
            bool epi = b.IsEpiphany(def);
            var divine = b.DivineOf(def);
            string hex = ColorUtility.ToHtmlStringRGB(UIKit.CardColorOf(def.Color));

            var meta = new List<string> { MenuKit.ColorName(def.Color) };
            if (leaderSkill) meta.Add("리더 스킬 · 코스트 없음");
            else
            {
                meta.Add($"코스트 {b.BaseCost(def)}");
                if (def.IsDerivative) meta.Add("파생 카드");
                else if (b.Run.IsPrototype) meta.Add($"{def.Copies}장");
                else meta.Add($"보유 {b.Run.OwnedCount(def)}/{def.Copies}장");
                if (def.IsLeaderCard) meta.Add("필살기");
            }
            // 글 안의 크기 태그 (2026-12-13 HIG): 터치는 이름 55 · 꼬리표 30 (컴퓨터 34 · 16). 본문은 부르는 쪽의 기본 크기 (터치 36)
            int nameF = UIKit.FontSize(MenuKit.Title, TS.Title3), capF = UIKit.FontSize(MenuKit.Caption, TS.Caption2);
            var s = new System.Text.StringBuilder();
            s.Append($"<size={nameF}><b>{def.Name}</b></size>\n");
            s.Append($"<size={capF}><color=#{hex}>■</color> <color={MenuKit.Text2Hex}>{string.Join(" · ", meta)}</color></size>");

            // 지금 상태 (범례 대신 글로)
            var notes = new List<string>();
            var flash = b.FlashRewardOf(def);
            if (flash != null) notes.Add($"<color=#7FE3F0>★ 발현 · 이번 전투에서 쓰면 {flash.Name} 1장을 얻어요</color>");
            if (b.IsPendingDivine(def)) notes.Add("<color=#FF8CF0>★ 이번 전투에서 쓰거나 능력으로 버리면 초강화돼요</color>");
            else if (b.IsPendingEpiphany(def)) notes.Add("<color=#FFE08A>★ 이번 전투에서 쓰거나 능력으로 버리면 강화돼요</color>");
            if (divine != DivineKind.None) notes.Add($"<color=#FF8CF0>초강화됨 · {BattleView.DivineName(divine)}</color>");
            else if (epi) notes.Add("<color=#FFE08A>이번 여정에서 강화됨</color>");
            else if (!b.Run.IsPrototype && def.CanEpiphany && !leaderSkill && b.Run.OwnedCount(def) < def.Copies)
                notes.Add($"<color={MenuKit.Text3Hex}>여정 덱에 {def.Copies}장을 다 모아야 강화돼요</color>");
            foreach (var n in notes) s.Append($"\n<size={capF}>{n}</size>");

            s.Append("\n\n").Append(epi && def.DescEpiphany != null ? def.DescEpiphany : def.Desc);
            if (def.CanEpiphany && !epi && def.DescEpiphany != null)
                s.Append($"\n\n<size={capF}><color={MenuKit.AccentHex}><b>강화 후</b></color></size>\n<color={MenuKit.Text2Hex}>{def.DescEpiphany}</color>");
            if (divine != DivineKind.None)
                s.Append($"\n\n<size={capF}><color=#FF8CF0><b>초강화 · {BattleView.DivineName(divine)}</b></color></size>\n<color={MenuKit.Text2Hex}>{BattleView.DivineDesc(divine)}</color>");
            return s.ToString();
        }

        // ───────────────────────────── 소개 탭: 패시브 · 리더 스킬 · 장비 ─────────────────────────────
        static void BuildIntro(RectTransform root, Battle b, CharacterDef ch, float rx)
        {
            float textW = MobileUI.EdgeR - rx - 40f; // 컴퓨터 1380
            // 글자 (2026-12-13 HIG): 터치는 본문 36 · 이름 42 · 꼬리표 30 (컴퓨터 20 · 24 · 16)
            int bodyF = UIKit.FontSize(MenuKit.Body, TS.Footnote), headF = UIKit.FontSize(MenuKit.Headline, TS.Subhead), capF = UIKit.FontSize(MenuKit.Caption, TS.Caption2);
            var scroll = MenuKit.Scroll("Intro", root, new Vector2(rx, Bot), new Vector2(textW + 30, ViewH), out var body);
            float y = 0f;
            y += MenuKit.Block(body, "패시브", capF, MenuKit.Accent, 4, y, textW, FontStyle.Bold) + 4;
            y += MenuKit.Block(body, ch.PassiveName, headF, MenuKit.Text, 4, y, textW, FontStyle.Bold) + 8;
            y += MenuKit.Block(body, ch.PassiveDesc, bodyF, MenuKit.Text, 4, y, textW) + 8;

            if (b.Leader != null && b.Leader.Id == ch.Id && ch.LeaderCard != null)
            {
                y += 28;
                y += MenuKit.Block(body, "리더 스킬", capF, MenuKit.Accent, 4, y, textW, FontStyle.Bold) + 4;
                y += MenuKit.Block(body, ch.LeaderCard.Name, headF, MenuKit.Text, 4, y, textW, FontStyle.Bold) + 8;
                y += MenuKit.Block(body, ch.LeaderCard.Desc, bodyF, MenuKit.Text, 4, y, textW) + 10;
                y += MenuKit.Block(body, ch.LeaderConditionDesc, capF, MenuKit.Text2, 4, y, textW) + 8;
            }

            var equips = b.Run.EquipsOf(ch.Id); // 여정 지도에서 얻은 장비
            if (equips.Count > 0)
            {
                y += 28;
                y += MenuKit.Block(body, $"장비 {equips.Count}/{Equipment.Slots}", capF, MenuKit.Accent, 4, y, textW, FontStyle.Bold) + 6;
                foreach (var e in equips)
                {
                    y += MenuKit.Block(body, e.Name, headF, MenuKit.Text, 4, y, textW, FontStyle.Bold) + 4;
                    y += MenuKit.Block(body, b.EquipText(ch.Id, e), bodyF, MenuKit.Text2, 4, y, textW) + 16;
                }
            }
            MenuKit.FinishScroll(scroll, y + 10);
        }
    }
}
