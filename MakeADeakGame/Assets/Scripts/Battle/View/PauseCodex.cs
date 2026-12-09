using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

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

            // 위 줄: 제목 + 닫기 / 계속 (대표 동작은 [계속] 하나)
            MenuKit.Label(root, "전체 카드", MenuKit.Title, MenuKit.Text, new Vector2(MenuKit.Margin, MenuKit.NavY), new Vector2(600, 50), TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Button(root, "계속 (Space)", MenuKit.Kind.Primary, new Vector2(1860, MenuKit.NavY), new Vector2(230, MenuKit.ButtonH), () => onResume?.Invoke(), new Vector2(1, 0.5f));
            MenuKit.Button(root, "닫기 (C / Esc)", MenuKit.Kind.Secondary, new Vector2(1618, MenuKit.NavY), new Vector2(230, MenuKit.ButtonH), () => onClose?.Invoke(), new Vector2(1, 0.5f));

            // 왼쪽: 파티 전투원
            const float lw = 340f, rowH = 96f, rowGap = 8f;
            var list = Ornate.Tag(MenuKit.Panel(root, new Vector2(60, 60), new Vector2(lw, 880)), "pausecodex.list");
            for (int i = 0; i < party.Count; i++)
            {
                int idx = i;
                var c = party[i];
                bool on = i == state.Member;
                var row = UIKit.Img("Row_" + c.Id, list, UIKit.RoundRectSmall, on ? MenuKit.Surface3 : new Color(0, 0, 0, 0), true);
                MenuKit.Top(row.rectTransform, 8, 8 + i * (rowH + rowGap), new Vector2(lw - 16, rowH));
                MenuKit.Clickable(row, () => { state.Member = idx; state.CardId = null; rebuild(); });
                if (on) MenuKit.SelectionBar(row.transform);
                UIKit.Place(CharacterArt.Portrait(row.transform, c, 64), new Vector2(56, rowH / 2), new Vector2(64, 64));
                bool isLeader = b.Leader != null && b.Leader.Id == c.Id;
                MenuKit.Label(row.transform, c.Name + (isLeader ? $"  <size={MenuKit.Caption}><color={MenuKit.AccentHex}>★ 리더</color></size>" : ""),
                    MenuKit.Body, MenuKit.Text, new Vector2(102, rowH / 2 + 14), new Vector2(lw - 130, 28), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Label(row.transform, HpText(b, c), MenuKit.Caption, MenuKit.Text2, new Vector2(102, rowH / 2 - 16), new Vector2(lw - 130, 22));
            }

            // 오른쪽 위: 고른 전투원 + 탭
            const float rx = 440f;
            string hex = ColorUtility.ToHtmlStringRGB(UIKit.Hex(ch.Rgb));
            MenuKit.Label(root, $"<color=#{hex}>{ch.Name}</color>", MenuKit.LargeTitle, MenuKit.Text, new Vector2(rx, 900), new Vector2(700, 64), TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Label(root, $"{ch.Title} · {HpText(b, ch)}", MenuKit.Body, MenuKit.Text2, new Vector2(rx + 4, 850), new Vector2(1000, 30));
            MenuKit.Segmented(root, new Vector2(1500, 880), 176, new[] { "카드", "소개" }, state.Tab, i => { state.Tab = i; rebuild(); });

            if (state.Tab == 0) BuildCards(root, b, ch, state, rebuild, rx);
            else BuildIntro(root, b, ch, rx);
        }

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
            const int cols = 4;
            const float scale = 0.9f, gapX = 28f, noteH = 52f, gapY = 18f, viewW = 780f, viewH = 740f;
            Vector2 size = CardView.Size * scale;
            int rows = (cards.Count + cols - 1) / cols;
            float cellH = size.y + noteH + gapY;
            float contentH = 16 + rows * cellH;
            var grid = MenuKit.Scroll("Cards", root, new Vector2(rx, 60), new Vector2(viewW, viewH), out var body);
            MenuKit.FinishScroll(grid, contentH);
            for (int i = 0; i < cards.Count; i++)
            {
                var d = cards[i];
                float cx = 16 + size.x / 2 + (i % cols) * (size.x + gapX);
                float top = 16 + (i / cols) * cellH;
                MenuKit.CardTile(body, d, new Vector2(cx, contentH - top - size.y / 2), scale, d.Id == sel.Id, () => { state.CardId = d.Id; rebuild(); });
                var note = UIKit.Label("Note", body, Note(b, d), MenuKit.Caption, MenuKit.Text2, TextAnchor.UpperCenter);
                UIKit.Place(note.rectTransform, new Vector2(cx, contentH - top - size.y - 10), new Vector2(size.x + 24, noteH - 8), new Vector2(0.5f, 1));
            }

            // 누른 카드의 설명
            const float px = 1260f, pw = 600f, ph = 740f;
            var panel = Ornate.Tag(MenuKit.Panel(root, new Vector2(px, 60), new Vector2(pw, ph)), "pausecodex.detail");
            var text = MenuKit.Scroll("CardText", panel, new Vector2(36, 30), new Vector2(pw - 60, ph - 60), out var tbody);
            MenuKit.FinishScroll(text, MenuKit.Block(tbody, Detail(b, sel), MenuKit.Body, MenuKit.Text, 0, 0, pw - 84) + 10);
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
            var s = new System.Text.StringBuilder();
            s.Append($"<size={MenuKit.Title}><b>{def.Name}</b></size>\n");
            s.Append($"<size={MenuKit.Caption}><color=#{hex}>■</color> <color={MenuKit.Text2Hex}>{string.Join(" · ", meta)}</color></size>");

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
            foreach (var n in notes) s.Append($"\n<size={MenuKit.Caption}>{n}</size>");

            s.Append("\n\n").Append(epi && def.DescEpiphany != null ? def.DescEpiphany : def.Desc);
            if (def.CanEpiphany && !epi && def.DescEpiphany != null)
                s.Append($"\n\n<size={MenuKit.Caption}><color={MenuKit.AccentHex}><b>강화 후</b></color></size>\n<color={MenuKit.Text2Hex}>{def.DescEpiphany}</color>");
            if (divine != DivineKind.None)
                s.Append($"\n\n<size={MenuKit.Caption}><color=#FF8CF0><b>초강화 · {BattleView.DivineName(divine)}</b></color></size>\n<color={MenuKit.Text2Hex}>{BattleView.DivineDesc(divine)}</color>");
            return s.ToString();
        }

        // ───────────────────────────── 소개 탭: 패시브 · 리더 스킬 · 장비 ─────────────────────────────
        static void BuildIntro(RectTransform root, Battle b, CharacterDef ch, float rx)
        {
            const float textW = 1380f;
            var scroll = MenuKit.Scroll("Intro", root, new Vector2(rx, 60), new Vector2(textW + 30, 740), out var body);
            float y = 0f;
            y += MenuKit.Block(body, "패시브", MenuKit.Caption, MenuKit.Accent, 4, y, textW, FontStyle.Bold) + 4;
            y += MenuKit.Block(body, ch.PassiveName, MenuKit.Headline, MenuKit.Text, 4, y, textW, FontStyle.Bold) + 8;
            y += MenuKit.Block(body, ch.PassiveDesc, MenuKit.Body, MenuKit.Text, 4, y, textW) + 8;

            if (b.Leader != null && b.Leader.Id == ch.Id && ch.LeaderCard != null)
            {
                y += 28;
                y += MenuKit.Block(body, "리더 스킬", MenuKit.Caption, MenuKit.Accent, 4, y, textW, FontStyle.Bold) + 4;
                y += MenuKit.Block(body, ch.LeaderCard.Name, MenuKit.Headline, MenuKit.Text, 4, y, textW, FontStyle.Bold) + 8;
                y += MenuKit.Block(body, ch.LeaderCard.Desc, MenuKit.Body, MenuKit.Text, 4, y, textW) + 10;
                y += MenuKit.Block(body, ch.LeaderConditionDesc, MenuKit.Caption, MenuKit.Text2, 4, y, textW) + 8;
            }

            var equips = b.Run.EquipsOf(ch.Id); // 여정 지도에서 얻은 장비
            if (equips.Count > 0)
            {
                y += 28;
                y += MenuKit.Block(body, $"장비 {equips.Count}/{Equipment.Slots}", MenuKit.Caption, MenuKit.Accent, 4, y, textW, FontStyle.Bold) + 6;
                foreach (var e in equips)
                {
                    y += MenuKit.Block(body, e.Name, MenuKit.Headline, MenuKit.Text, 4, y, textW, FontStyle.Bold) + 4;
                    y += MenuKit.Block(body, b.EquipText(ch.Id, e), MenuKit.Body, MenuKit.Text2, 4, y, textW) + 16;
                }
            }
            MenuKit.FinishScroll(scroll, y + 10);
        }
    }
}
