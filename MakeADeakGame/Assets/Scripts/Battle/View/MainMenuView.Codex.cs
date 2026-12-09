using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 메인 메뉴 · 도감 화면 둘.
    /// 전투원 보기: 왼쪽 목록에서 전투원을 고르고, [소개](패시브 · 리더 스킬) / [카드] 탭으로 나눠 봄. 카드는 설명 없이 늘어놓고 누른 카드만 옆에 설명.
    /// 장비 도감: 종류로 걸러 보는 장비 목록, 누른 장비만 옆에 설명
    /// </summary>
    public partial class MainMenuView
    {
        string codexChar, codexCard;   // 전투원 보기: 고른 전투원, 고른 카드
        int codexTab;                  // 0 = 소개, 1 = 카드, 2 = 세이브 데이터 (2026-11-30)
        float codexListScroll;
        int equipRole = -1;            // 장비 도감: -1 = 전체, 아니면 (int)EquipRole
        string equipId;
        float equipScroll;

        // ───────────────────────────── 전투원 보기 ─────────────────────────────
        void BuildCharacters(RectTransform root)
        {
            MenuKit.NavBar(root, "전투원 보기", Back);
            var ch = roster.FirstOrDefault(r => r.Id == codexChar) ?? roster[0];
            var p = Sel;

            // 왼쪽: 전투원 목록
            const float lw = 340f, rowH = 84f, rowGap = 6f;
            MenuKit.Panel(root, new Vector2(60, 60), new Vector2(lw, 880));
            var list = MenuKit.Scroll("CharacterList", root, new Vector2(68, 68), new Vector2(lw - 16, 864), out var lbody);
            for (int i = 0; i < roster.Count; i++)
            {
                var c = roster[i];
                string id = c.Id;
                bool on = c == ch;
                var row = UIKit.Img("Row_" + id, lbody, UIKit.RoundRectSmall, on ? MenuKit.Surface3 : new Color(0, 0, 0, 0), true);
                MenuKit.Top(row.rectTransform, 0, i * (rowH + rowGap), new Vector2(lw - 30, rowH));
                MenuKit.Clickable(row, () => { codexChar = id; codexCard = null; Rebuild(); });
                if (on) MenuKit.SelectionBar(row.transform);
                bool rowLocked = CharLocked(id); // 잠긴 전투원 (2026-12-01): 초상을 어둡게 + "잠김" 표시. 소개 · 카드는 그대로 볼 수 있음
                var rowPortrait = CharacterArt.Portrait(row.transform, c, 60);
                UIKit.Place(rowPortrait, new Vector2(54, rowH / 2), new Vector2(60, 60));
                if (rowLocked) DimPortrait(rowPortrait);
                MenuKit.Label(row.transform, c.Name, MenuKit.Body, rowLocked ? MenuKit.Text2 : MenuKit.Text, new Vector2(98, rowH / 2 + 13), new Vector2(lw - 140, 28), TextAnchor.MiddleLeft, FontStyle.Bold);
                string role = c.Title.Split('·')[0].Trim();
                if (rowLocked) role = LockTag(id);
                else if (p.members.Contains(id)) role += id == p.leader ? " · ★ 리더" : " · 파티";
                if (!rowLocked) role = $"{ProficiencyStore.LevelOf(id)}단계 · " + role; // 숙련도 (2026-12-09)
                MenuKit.Label(row.transform, role, MenuKit.Caption, rowLocked ? MenuKit.Text3 : MenuKit.Text2, new Vector2(98, rowH / 2 - 15), new Vector2(lw - 140, 22));
            }
            MenuKit.FinishScroll(list, roster.Count * (rowH + rowGap), codexListScroll);
            list.onValueChanged.AddListener(_ => codexListScroll = lbody.anchoredPosition.y);

            // 오른쪽 위: 이름 · 한 줄 소개 · 탭
            const float rx = 440f;
            string hex = ColorUtility.ToHtmlStringRGB(UIKit.Hex(ch.Rgb));
            // 2026-12-01: 잠긴 전투원은 이름 옆에 "잠김", 한 줄 소개 옆에 푸는 방법. 위 줄 오른쪽에 영혼석 · 해금 버튼 (MainMenuView.Unlock.cs)
            bool locked = CharLocked(ch.Id);
            MenuKit.Label(root, $"<color=#{hex}>{ch.Name}</color>" + (locked ? $"  <size={MenuKit.Headline}><color={MenuKit.WarnHex}>잠김</color></size>" : ""),
                MenuKit.LargeTitle, MenuKit.Text, new Vector2(rx, 900), new Vector2(700, 64), TextAnchor.MiddleLeft, FontStyle.Bold);
            string how = !locked ? "" : SoulLocked(ch.Id) ? $"   <color={MenuKit.WarnHex}>영혼석 {SoulUnlock.NextCost(soulBook)}개로 해금</color>"
                : $"   <color={MenuKit.WarnHex}>최종 보스를 쓰러뜨리면 합류</color>";
            int lv = ProficiencyStore.LevelOf(ch.Id);
            MenuKit.Label(root, $"{ch.Title} · 체력 {(int)System.Math.Round(ch.MaxHp * Proficiency.HpMul(lv))}{how}", MenuKit.Body, MenuKit.Text2, new Vector2(rx + 4, 850), new Vector2(860, 30));
            BuildProficiencyBar(root, ch.Id, new Vector2(rx + 4, 816));
            BuildUnlockBar(root, ch);
            // 2026-11-30: [세이브 데이터] 탭 추가 (따로 있던 세이브 화면을 여기로)
            MenuKit.Segmented(root, new Vector2(1324, 880), 176, new[] { "소개", "카드", "세이브 데이터" }, codexTab, i => { codexTab = i; Rebuild(); });

            if (codexTab == 0) BuildCharacterIntro(root, ch, rx);
            else if (codexTab == 1) BuildCharacterCards(root, ch, rx);
            else BuildCharacterSaves(root, ch, rx);
        }

        /// <summary>숙련도 단계 · 경험치 막대 (2026-12-09). 5단계 = 지금 게임 수치</summary>
        void BuildProficiencyBar(RectTransform root, string charId, Vector2 left)
        {
            long exp = ProficiencyStore.ExpOf(charId);
            int lv = Proficiency.LevelForExp(exp);
            bool max = lv >= Proficiency.MaxLevel;
            long from = Proficiency.LevelExp[lv], to = max ? from : Proficiency.LevelExp[lv + 1];
            float ratio = max ? 1f : Mathf.Clamp01((float)(exp - from) / Mathf.Max(1f, to - from));
            const float barW = 360f;
            var bg = UIKit.Img("ProfBg", root, UIKit.RoundRectSmall, MenuKit.Surface3, true);
            UIKit.Place(bg.rectTransform, left + new Vector2(150, 0), new Vector2(barW, 12), new Vector2(0, 0.5f));
            if (ratio > 0f)
            {
                var fill = UIKit.Img("ProfFill", root, UIKit.RoundRectSmall, MenuKit.Accent, true);
                UIKit.Place(fill.rectTransform, left + new Vector2(150, 0), new Vector2(Mathf.Max(12f, barW * ratio), 12), new Vector2(0, 0.5f));
            }
            MenuKit.Label(root, $"<b>숙련도 {lv}단계</b>", MenuKit.Body, MenuKit.Accent, left, new Vector2(150, 28), TextAnchor.MiddleLeft);
            string next = max ? "최대 단계" : $"{Proficiency.Format(exp)} / {Proficiency.Format(to)}";
            MenuKit.Label(root, next + (lv < Proficiency.BaseLevel ? $"   <color={MenuKit.Text3Hex}>(5단계 = 기본 수치)</color>" : ""),
                MenuKit.Caption, MenuKit.Text2, left + new Vector2(150 + barW + 16, 0), new Vector2(520, 26), TextAnchor.MiddleLeft);
        }

        void BuildCharacterIntro(RectTransform root, CharacterDef ch, float rx)
        {
            // 소개 원화: 있는 전투원만 오른쪽에 (왼쪽의 글 쪽을 보게 좌우 반전)
            float textW = 1380f;
            var profile = CharacterArt.Profile(ch.Id);
            if (profile != null)
            {
                const float artH = 700f;
                float artW = artH * profile.rect.width / profile.rect.height;
                var rgb = UIKit.Hex(ch.Rgb);
                var glow = UIKit.Img("ProfileGlow", root, UIKit.Glow, new Color(rgb.r, rgb.g, rgb.b, 0.2f));
                UIKit.Place(glow.rectTransform, new Vector2(1860 - artW / 2, 60 + artH / 2), new Vector2(artW * 1.7f, artH));
                var pic = UIKit.Img("Profile", root, profile, Color.white);
                pic.preserveAspect = true;
                UIKit.Place(pic.rectTransform, new Vector2(1860 - artW / 2, 60 + artH / 2), new Vector2(artW, artH));
                pic.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                textW = 1380f - artW - 40f;
            }

            var scroll = MenuKit.Scroll("Intro", root, new Vector2(rx, 60), new Vector2(textW + 30, 740), out var body);
            float y = 0f;
            y += MenuKit.Block(body, $"“{ch.Quote}”", MenuKit.Body, MenuKit.Text2, 4, y, textW, FontStyle.Italic) + 36;

            y += MenuKit.Block(body, "패시브", MenuKit.Caption, MenuKit.Accent, 4, y, textW, FontStyle.Bold) + 4;
            y += MenuKit.Block(body, ch.PassiveName, MenuKit.Headline, MenuKit.Text, 4, y, textW, FontStyle.Bold) + 8;
            y += MenuKit.Block(body, ch.PassiveDesc, MenuKit.Body, MenuKit.Text, 4, y, textW) + 8;
            if (ch.Id == CardLibrary.Beast)
                y += MenuKit.Block(body, $"접목 최고 기록 {GraftRecord.Best} · 새 여정은 접목 0에서 시작", MenuKit.Caption, MenuKit.Text2, 4, y, textW) + 8;

            if (ch.LeaderCard != null)
            {
                var lc = ch.LeaderCard;
                y += 28;
                y += MenuKit.Block(body, "리더 스킬", MenuKit.Caption, MenuKit.Accent, 4, y, textW, FontStyle.Bold) + 4;
                y += MenuKit.Block(body, lc.Name, MenuKit.Headline, MenuKit.Text, 4, y, textW, FontStyle.Bold) + 8;
                y += MenuKit.Block(body, lc.Desc, MenuKit.Body, MenuKit.Text, 4, y, textW) + 14;
                y += MenuKit.Block(body,
                    $"<b>리더일 때</b>  코스트 없이 조건으로 발동 · {ch.LeaderConditionDesc}\n" +
                    $"<b>리더가 아닐 때</b>  코스트 {lc.Cost} 필살기 1장으로 덱에 들어가요 (강화 없음)",
                    MenuKit.Caption, MenuKit.Text2, 4, y, textW) + 8;
            }
            MenuKit.FinishScroll(scroll, y + 10);
        }

        /// <summary>전투원 보기의 카드 탭에 늘어놓는 카드: 기본 카드 → 나머지 → 필살기 → 파생 카드</summary>
        static List<CardDef> CodexCards(CharacterDef ch)
        {
            var cards = ch.Cards.OrderBy(d => d.Id == ch.BasicCardId ? 0 : d.IsLeaderCard ? 2 : 1).ToList();
            if (ch.Id == CardLibrary.Nayu) cards.AddRange(CardLibrary.AllDerivatives()); // 리셔플 · 강화된 조커가 만드는 색별 파생 카드
            cards.AddRange(ch.Derivatives.Where(d => cards.All(c => c.Id != d.Id)));
            return cards;
        }

        void BuildCharacterCards(RectTransform root, CharacterDef ch, float rx)
        {
            var cards = CodexCards(ch);
            var sel = cards.FirstOrDefault(d => d.Id == codexCard) ?? cards.FirstOrDefault();
            if (sel == null) return;

            // 카드들 (설명 없이)
            const int cols = 4;
            const float scale = 0.95f, gap = 26f, viewW = 780f, viewH = 740f;
            Vector2 size = CardView.Size * scale;
            int rows = (cards.Count + cols - 1) / cols;
            float contentH = 16 + rows * size.y + (rows - 1) * gap + 16;
            var grid = MenuKit.Scroll("Cards", root, new Vector2(rx, 60), new Vector2(viewW, viewH), out var gbody);
            MenuKit.FinishScroll(grid, contentH);
            for (int i = 0; i < cards.Count; i++)
            {
                var d = cards[i];
                var pos = new Vector2(16 + size.x / 2 + (i % cols) * (size.x + gap), contentH - 16 - size.y / 2 - (i / cols) * (size.y + gap));
                MenuKit.CardTile(gbody, d, pos, scale, d.Id == sel.Id, () => { codexCard = d.Id; Rebuild(); });
            }

            // 누른 카드의 설명
            const float px = 1260f, pw = 600f, ph = 740f;
            var panel = MenuKit.Panel(root, new Vector2(px, 60), new Vector2(pw, ph));
            string tag;
            if (sel.IsDerivative) tag = $"<color={MenuKit.Text2Hex}>카드 효과로 만들어지는 카드 · 전투가 끝나면 사라져요</color>";
            else if (sel.Id == ch.BasicCardId) tag = $"<color={MenuKit.AccentHex}>기본 카드 · 처음부터 {sel.Copies}장을 들고 시작</color>";
            else if (sel.IsLeaderCard) tag = $"<color={MenuKit.AccentHex}>리더가 되면 리더 스킬 (코스트 없음)</color>";
            else tag = prototype ? null : $"<color={MenuKit.Text2Hex}>시작 카드 후보 · 나머지는 여정 중 발현으로 모아요</color>";
            var text = MenuKit.Scroll("CardText", panel, new Vector2(36, 30), new Vector2(pw - 60, ph - 60), out var tbody);
            MenuKit.FinishScroll(text, MenuKit.Block(tbody, MenuKit.CardText(sel, tag), MenuKit.Body, MenuKit.Text, 0, 0, pw - 84) + 10);
        }

        // ───────────────────────────── 장비 도감 ─────────────────────────────
        void BuildEquipment(RectTransform root)
        {
            MenuKit.NavBar(root, "장비 도감", Back);
            var all = Equipment.All;
            var roles = (EquipRole[])System.Enum.GetValues(typeof(EquipRole));
            var labels = new List<string> { $"전체 {all.Count}" };
            labels.AddRange(roles.Select(r => $"{MenuKit.RoleName(r)} {all.Count(e => e.Role == r)}"));
            MenuKit.Segmented(root, new Vector2(60, 890), 170, labels.ToArray(), equipRole + 1, i => { equipRole = i - 1; equipScroll = 0f; Rebuild(); });

            var list = equipRole < 0 ? all : all.Where(e => (int)e.Role == equipRole).ToList();
            var sel = list.FirstOrDefault(e => e.Id == equipId) ?? list.FirstOrDefault();

            // 장비 목록: 이름 + 한 줄 요약
            const int cols = 3;
            const float viewW = 1180f, viewH = 780f, gap = 14f, tileH = 96f;
            float tileW = (viewW - 18f - (cols - 1) * gap) / cols;
            var scroll = MenuKit.Scroll("Equipment", root, new Vector2(60, 60), new Vector2(viewW, viewH), out var body);
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                bool on = e == sel;
                var tile = UIKit.Img("Equip_" + e.Id, body, UIKit.RoundRectSmall, on ? MenuKit.Surface3 : MenuKit.Surface, true);
                MenuKit.Top(tile.rectTransform, (i % cols) * (tileW + gap), (i / cols) * (tileH + gap), new Vector2(tileW, tileH));
                MenuKit.Clickable(tile, () => { equipId = e.Id; Rebuild(); });
                if (on) MenuKit.SelectionBar(tile.transform);
                MenuKit.Label(tile.transform, e.Name, 22, MenuKit.Text, new Vector2(28, tileH / 2 + 16), new Vector2(tileW - 44, 30), TextAnchor.MiddleLeft, FontStyle.Bold);
                var s = MenuKit.Label(tile.transform, e.Short, MenuKit.Caption, MenuKit.Text2, new Vector2(28, tileH / 2 - 18), new Vector2(tileW - 44, 24));
                s.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            int rows = (list.Count + cols - 1) / cols;
            MenuKit.FinishScroll(scroll, rows * (tileH + gap), equipScroll);
            scroll.onValueChanged.AddListener(_ => equipScroll = body.anchoredPosition.y);

            // 누른 장비의 설명
            const float px = 1280f, pw = 580f;
            var panel = MenuKit.Panel(root, new Vector2(px, 60), new Vector2(pw, viewH));
            if (sel == null) return;
            var info = UIKit.Rect("Info", panel);
            UIKit.Stretch(info);
            float y = 40f, w = pw - 80f;
            y += MenuKit.Block(info, sel.Name, MenuKit.Title, MenuKit.Text, 40, y, w, FontStyle.Bold) + 8;
            y += MenuKit.Block(info, $"{MenuKit.RoleName(sel.Role)} 장비 · {MenuKit.RoleHint(sel.Role)}", MenuKit.Caption, MenuKit.Text2, 40, y, w) + 32;
            y += MenuKit.Block(info, sel.Desc, MenuKit.Headline, MenuKit.Text, 40, y, w) + 20;
            if (sel.Hp > 0)
                y += MenuKit.Block(info, $"착용자 최대 체력 +{sel.Hp}", MenuKit.Body, UIKit.Hex(0x7CFF9B), 40, y, w) + 20;
            MenuKit.Label(panel, $"여정 중 정예 전투 · 이벤트 · 정비소에서 얻어요.\n전투원 1명이 {Equipment.Slots}개까지 낄 수 있어요.",
                MenuKit.Caption, MenuKit.Text3, new Vector2(40, 40), new Vector2(w, 56), TextAnchor.LowerLeft, FontStyle.Normal, new Vector2(0, 0));
        }
    }
}
