using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TS = SteamPunkCard.Battle.View.UIKit.TypeStyle;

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
        int codexTab;                  // 0 = 소개, 1 = 카드, 3 = 상호작용, 4 = 숙련도 (2026-12-15). 2 = 세이브 데이터였던 번호는 2026-12-15에 독립 화면으로 빠져 비어 있음
        float codexListScroll;
        int equipRole = -1;            // 장비 도감: -1 = 전체, 아니면 (int)EquipRole
        string equipId;
        float equipScroll;

        // ───────────────────────────── 전투원 보기 ─────────────────────────────
        /// <summary>
        /// 전투원 보기에서 탭 내용이 놓이는 위 끝 (2026-12-13 HIG 글자 크기). 터치는 이름 · 한 줄 소개 · 숙련도 줄의 글자가 커서 조금 아래에서 시작
        /// </summary>
        static float CodexTop => MobileUI.Pick(790f, 752f);

        void BuildCharacters(RectTransform root)
        {
            float L = EdgeL, R = EdgeR;
            MenuKit.NavBar(root, "전투원 보기", Back, L);
            var ch = roster.FirstOrDefault(r => r.Id == codexChar) ?? roster[0];
            var p = Sel;
            // 2026-12-13 HIG 글자 크기: 터치는 목록 글자 36 · 30 (컴퓨터 20 · 16) → 목록을 넓히고 줄을 높임 (한 화면에 5줄쯤, 나머지는 스크롤)
            bool touch = MobileUI.Active;

            // 왼쪽: 전투원 목록 (얼굴마다 그 캐릭터의 고리)
            const float rowGap = 6f;
            float lw = touch ? Mathf.Clamp(EdgeW * 0.24f, 440f, 600f) : 340f; // 2026-12-13 반응형: 화면이 길면 목록도 넓어짐
            // 2026-12-16: 컴퓨터도 직함 / 단계 · 파티 두 줄 (한 줄은 목록 폭 194에 안 들어가 꺾이면서 이름과 겹쳤음) → 줄 높이 84 → 100
            float bot = Bot, rowH = touch ? 150f : 100f;
            float faceX = touch ? 62f : 56f, textX = touch ? 116f : 104f, textW = lw - 30f - textX - 12f;
            MenuKit.Panel(root, new Vector2(L, bot), new Vector2(lw, 940 - bot), null, "전투원 명부");
            var list = MenuKit.Scroll("CharacterList", root, new Vector2(L + 8, bot + 8), new Vector2(lw - 16, 940 - bot - 16), out var lbody);
            for (int i = 0; i < roster.Count; i++)
            {
                var c = roster[i];
                string id = c.Id;
                bool on = c == ch;
                var row = MenuKit.Row(lbody, "Row_" + id, 0, i * (rowH + rowGap), new Vector2(lw - 30, rowH), on, () => { codexChar = id; codexCard = null; Rebuild(); }, "전투원 줄", new Color(0, 0, 0, 0));
                bool rowLocked = CharLocked(id); // 잠긴 전투원 (2026-12-01): 초상을 어둡게 + 자물쇠. 소개 · 카드는 그대로 볼 수 있음
                var rowPortrait = MenuKit.Face(row, c, touch ? 72 : 54, new Vector2(faceX, rowH / 2), on ? MenuKit.Accent : SteamKit.Brass);
                if (rowLocked) { DimPortrait(rowPortrait); MenuKit.Icon(row, Glyph.Lock, touch ? 32 : 24, MenuKit.Text, new Vector2(faceX, rowH / 2)); }
                TouchType.Sans(MenuKit.Label(row, c.Name, UIKit.FontSize(MenuKit.Body, TS.Footnote), rowLocked ? MenuKit.Text2 : MenuKit.Text,
                    new Vector2(textX, rowH / 2 + (touch ? 42 : 22)), new Vector2(textW, touch ? 46 : 28), TextAnchor.MiddleLeft, FontStyle.Bold));
                string title = c.Title.Split('·')[0].Trim(), role;
                if (rowLocked) role = LockTag(id);
                else
                {
                    string tag = !p.members.Contains(id) ? "" : id == p.leader ? " · ★ 리더" : " · 파티";
                    string level = $"{ProficiencyStore.LevelOf(id)}단계"; // 숙련도 (2026-12-09)
                    // 한 줄에 안 들어감 (터치 30 크기 · 컴퓨터 목록 폭) → 직함 / 단계 · 파티 두 줄로
                    role = title + "\n" + level + tag;
                }
                var roleLabel = MenuKit.Label(row, role, UIKit.FontSize(MenuKit.Caption, TS.Caption2), rowLocked ? MenuKit.Text3 : MenuKit.Text2,
                    new Vector2(textX, rowH / 2 - (touch ? 27 : 17)), new Vector2(textW, touch ? 76 : 44), TextAnchor.UpperLeft);
                if (!touch) MenuKit.Fit(roleLabel);
            }
            MenuKit.FinishScroll(list, roster.Count * (rowH + rowGap), codexListScroll);
            list.onValueChanged.AddListener(_ => codexListScroll = lbody.anchoredPosition.y);

            // 2026-12-08: [상호작용] 탭 추가 (MainMenuView.Guide). 탭 번호(codexTab)는 예전 것을 그대로 두고 보이는 순서만 소개 다음에
            // 2026-12-15: [세이브 데이터] 탭은 로비에서 바로 들어가는 독립 화면으로 뺌 (MainMenuView.Saves.cs)
            // 2026-12-15: [숙련도] 탭 추가 (MainMenuView.Proficiency). 카드 다음에. 나유시우스는 숙련도 대상이 아니라 없음
            // 2026-12-29: 0~30 단계 줄(숙련도 트리)은 자리를 많이 써서 탭에서 빼고, 숙련도 줄 오른쪽 끝의 [숙련도 트리] 버튼으로 들어가는 화면으로
            bool hasGuide = CharacterGuides.Has(ch.Id), hasProf = HasProficiency(ch.Id);
            if ((codexTab == GuideTab && !hasGuide) || codexTab == 2) codexTab = 0; // 나유시우스는 안내 없음
            if (codexTab == ProficiencyTab && !hasProf) codexTab = 0;
            var orderList = new List<int> { 0 };
            if (hasGuide) orderList.Add(GuideTab);
            orderList.Add(1);
            if (hasProf) orderList.Add(ProficiencyTab);
            int[] order = orderList.ToArray();
            string[] names = order.Select(t => t == 0 ? "소개" : t == GuideTab ? "상호작용" : t == 1 ? "카드" : "숙련도").ToArray();
            // 터치: 탭 글자가 30 이상이라 칸을 넓히고, 탭 틀의 위 끝을 내용 위 끝(940)에 맞춤 (탭 높이가 바뀌어도 아래 줄과 겹치지 않게)
            float rx = touch ? L + lw + 24f : lw + 100f;
            // 탭 수에 따라 칸 폭: 지금은 많아야 4개 (소개 · 상호작용 · 카드 · 숙련도) → 컴퓨터 150. 5개 이상이면 컴퓨터는 142, 터치는 탭 줄 비율을 늘림
            float segW = touch ? Mathf.Clamp((R - rx) * (order.Length >= 5 ? 0.62f : 0.52f) / order.Length, hasGuide ? 170f : 200f, 280f)
                : order.Length >= 5 ? 142f : order.Length == 4 ? 150f : 176f;
            float segLeft = R - segW * order.Length - 8;
            float segY = touch ? 940f - (MenuKit.SegH + 8f) / 2f : 880f;

            // 오른쪽 위: 이름 · 한 줄 소개 · 탭
            string hex = ColorUtility.ToHtmlStringRGB(UIKit.Hex(ch.Rgb));
            // 2026-12-01: 잠긴 전투원은 이름 옆에 "잠김", 한 줄 소개 옆에 푸는 방법. 위 줄 오른쪽에 영혼석 · 해금 버튼 (MainMenuView.Unlock.cs)
            bool locked = CharLocked(ch.Id);
            MenuKit.Label(root, $"<color=#{hex}>{ch.Name}</color>" + (locked ? $"  <size={UIKit.FontSize(MenuKit.Headline, TS.Subhead)}><color={MenuKit.WarnHex}>잠김</color></size>" : ""),
                UIKit.FontSize(MenuKit.LargeTitle, TS.Title2), MenuKit.Text, new Vector2(rx, touch ? 903 : 900), new Vector2(touch ? segLeft - rx - 20 : 700, touch ? 74 : 64), TextAnchor.MiddleLeft, FontStyle.Bold);
            string how = !locked ? "" : SoulLocked(ch.Id) ? $"   <color={MenuKit.WarnHex}>영혼석 {SoulUnlock.NextCost(soulBook)}개로 해금</color>"
                : $"   <color={MenuKit.WarnHex}>최종 보스를 쓰러뜨리면 합류</color>";
            int lv = ProficiencyStore.LevelOf(ch.Id);
            string stat = $"{ch.Title} · 체력 {(int)System.Math.Round(ch.MaxHp * Proficiency.HpMul(lv))}";
            if (touch)
            {
                // 한 줄 소개는 탭 왼쪽까지만 (넘치면 30까지 줄어듦), 푸는 방법은 숙련도 줄의 오른쪽 끝으로 옮김.
                // 영혼석으로 푸는 전투원은 위 줄의 해금 버튼에 같은 말이 있고 그 자리에 [숙련도 트리] 버튼이 들어가서 적지 않음 (2026-12-29)
                MenuKit.Fit(TouchType.Sans(MenuKit.Label(root, stat, UIKit.Pt(TS.Footnote), MenuKit.Text2, new Vector2(rx + 4, 838), new Vector2(segLeft - rx - 24, 46))), UIKit.MinFont);
                if (locked && !hasProf)
                    MenuKit.Label(root, how.Trim(), UIKit.Pt(TS.Caption2), MenuKit.Text, new Vector2(R, 786), new Vector2(370, 40), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            }
            else MenuKit.Label(root, stat + how, MenuKit.Body, MenuKit.Text2, new Vector2(rx + 4, 850), new Vector2(790, 30));
            float treeW = touch ? 380f : 230f;
            BuildProficiencyBar(root, ch.Id, new Vector2(rx + 4, touch ? 786 : 816), R - rx - (hasProf ? treeW + 24f : locked ? 400f : 20f));
            if (hasProf) BuildProfTreeButton(root, ch.Id, new Vector2(R, touch ? 796f : 819f), new Vector2(treeW, touch ? 76f : 44f));
            BuildUnlockBar(root, ch);
            MenuKit.Segmented(root, new Vector2(segLeft, segY), segW, names, System.Array.IndexOf(order, codexTab), i => { codexTab = order[i]; codexGuideCard = null; Rebuild(); });

            if (codexTab == 0) BuildCharacterIntro(root, ch, rx);
            else if (codexTab == GuideTab) BuildCharacterGuide(root, ch, rx);
            else if (codexTab == ProficiencyTab) BuildProfPanels(root, ch, rx, CodexTop, false);
            else BuildCharacterCards(root, ch, rx);
        }

        /// <summary>숙련도 단계 · 경험치 막대 (2026-12-09). 5단계 = 지금 게임 수치</summary>
        void BuildProficiencyBar(RectTransform root, string charId, Vector2 left, float width)
        {
            long exp = ProficiencyStore.ExpOf(charId);
            int lv = Proficiency.LevelForExp(exp);
            bool max = lv >= Proficiency.MaxLevel;
            long from = Proficiency.LevelExp[lv], to = max ? from : Proficiency.LevelExp[lv + 1];
            float ratio = max ? 1f : Mathf.Clamp01((float)(exp - from) / Mathf.Max(1f, to - from));
            // 터치: 글자 36 · 30 (컴퓨터 20 · 16). 글자 칸을 넓히고 막대는 조금 짧고 굵게 (오른쪽 끝에 잠긴 전투원의 푸는 방법이 들어감)
            bool touch = MobileUI.Active;
            // 단계 글자 칸은 글자 폭만큼 (2026-12-16): 터치 굵은 글자는 '숙련도 19단계'가 216 칸에 안 들어가 두 줄로 꺾여 위 소개 줄과 겹쳤음
            var lvLabel = TouchType.Sans(MenuKit.Label(root, $"<b>{lv}단계</b>", UIKit.FontSize(MenuKit.Body, TS.Footnote), MenuKit.Accent, left, new Vector2(touch ? 216 : 150, touch ? 46 : 28), TextAnchor.MiddleLeft));
            lvLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            float labelW = Mathf.Max(touch ? 216f : 150f, lvLabel.preferredWidth + (touch ? 18f : 12f));
            lvLabel.rectTransform.sizeDelta = new Vector2(labelW, lvLabel.rectTransform.sizeDelta.y);
            // "숙련도"는 월계수 별 아이콘으로 (2026-12-18): 아이콘만큼 글 칸 · 막대를 오른쪽으로
            float lead = SteamIcons.Mastery != null ? MenuKit.LeadIcon(lvLabel, SteamIcons.Mastery, MenuKit.Accent, 1.6f) : 0f;
            if (lead <= 0f) lvLabel.text = $"<b>숙련도 {lv}단계</b>";
            lvLabel.rectTransform.sizeDelta += new Vector2(lead, 0f);
            labelW += lead;
            float barX = touch ? labelW + 10f : labelW;
            float barW = touch ? Mathf.Clamp(width - barX - 16f - 430f, 240f, 900f) : 360f, barH = touch ? 20f : 14f;
            var barSprite = SteamKit.Sprites(FrameLook.All(Corner.Chamfer, 4f, 0f)).Fill;
            var bg = UIKit.Img("ProfBg", root, barSprite, SteamKit.Track, true);
            UIKit.Place(bg.rectTransform, left + new Vector2(barX, 0), new Vector2(barW, barH), new Vector2(0, 0.5f));
            if (ratio > 0f)
            {
                var fill = UIKit.Img("ProfFill", root, barSprite, MenuKit.Accent, true);
                UIKit.Place(fill.rectTransform, left + new Vector2(barX, 0), new Vector2(Mathf.Max(14f, barW * ratio), barH), new Vector2(0, 0.5f));
            }
            UIKit.GaugeTicks(bg.rectTransform, 10, 0.4f, 2f); // 계기 눈금
            string next = max ? "최대 단계" : $"{Proficiency.Format(exp)} / {Proficiency.Format(to)}";
            float nextW = Mathf.Min(touch ? 430f : 520f, width - barX - barW - 16f);
            var nextLabel = MenuKit.Label(root, next + (lv < Proficiency.BaseLevel ? $"   <color={MenuKit.Text3Hex}>(5단계 = 기본 수치)</color>" : ""),
                UIKit.FontSize(MenuKit.Caption, TS.Caption2), MenuKit.Text2, left + new Vector2(barX + barW + 16, 0), new Vector2(nextW, touch ? 40 : 26), TextAnchor.MiddleLeft);
            if (nextLabel.preferredWidth > nextW) nextLabel.text = next; // 폭이 좁은 화면 (4:3): 덧붙인 말은 빼고 수치만
        }

        void BuildCharacterIntro(RectTransform root, CharacterDef ch, float rx)
        {
            // 소개 원화: 있는 전투원만 오른쪽에 (왼쪽의 글 쪽을 보게 좌우 반전)
            float R = EdgeR, textW = R - rx - 40f; // 컴퓨터 1380
            var profile = CharacterArt.Profile(ch.Id);
            float bot = Bot, viewH = CodexTop - bot;
            if (profile != null)
            {
                float artH = viewH + 4f;
                float artW = artH * profile.rect.width / profile.rect.height;
                var rgb = UIKit.Hex(ch.Rgb);
                var glow = UIKit.Img("ProfileGlow", root, UIKit.Glow, new Color(rgb.r, rgb.g, rgb.b, 0.2f));
                UIKit.Place(glow.rectTransform, new Vector2(R - artW / 2, bot + artH / 2), new Vector2(artW * 1.7f, artH));
                var pic = UIKit.Img("Profile", root, profile, Color.white);
                pic.preserveAspect = true;
                UIKit.Place(pic.rectTransform, new Vector2(R - artW / 2, bot + artH / 2), new Vector2(artW, artH));
                pic.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                textW -= artW + 40f;
            }

            // 글자 (2026-12-13 HIG): 터치는 본문 36 · 이름 42 · 꼬리표 30 (컴퓨터 20 · 24 · 16). 높이는 글에 맞춰 쌓이고 넘치면 스크롤
            // 화면이 길어서 글 칸이 넓으면 한 단계 크게 (본문 42 · 이름 55 · 꼬리표 36): 넓은 칸에 작은 글이 한 줄로 길게 늘어지지 않게
            bool roomy = MobileUI.Active && textW >= 1150f;
            int bodyF = UIKit.FontSize(MenuKit.Body, roomy ? TS.Subhead : TS.Footnote), headF = UIKit.FontSize(MenuKit.Headline, roomy ? TS.Title3 : TS.Subhead), capF = UIKit.FontSize(MenuKit.Caption, roomy ? TS.Footnote : TS.Caption2);
            var scroll = MenuKit.Scroll("Intro", root, new Vector2(rx, bot), new Vector2(textW + 30, viewH), out var body);
            float y = 0f;
            y += MenuKit.Block(body, $"“{ch.Quote}”", bodyF, MenuKit.Text2, 4, y, textW, FontStyle.Italic) + 36;

            y += MenuKit.Block(body, "패시브", capF, MenuKit.Accent, 4, y, textW, FontStyle.Bold) + 4;
            y += MenuKit.Block(body, ch.PassiveName, headF, MenuKit.Text, 4, y, textW, FontStyle.Bold) + 8;
            y += MenuKit.Block(body, ch.PassiveDesc, bodyF, MenuKit.Text, 4, y, textW) + 8;
            if (ch.Id == CardLibrary.Beast)
                y += MenuKit.Block(body, $"접목 최고 기록 {GraftRecord.Best}", capF, MenuKit.Text2, 4, y, textW) + 8;

            if (ch.LeaderCard != null)
            {
                var lc = ch.LeaderCard;
                y += 28;
                y += MenuKit.Block(body, "리더 스킬", capF, MenuKit.Accent, 4, y, textW, FontStyle.Bold) + 4;
                y += MenuKit.Block(body, lc.Name, headF, MenuKit.Text, 4, y, textW, FontStyle.Bold) + 8;
                y += MenuKit.Block(body, lc.Desc, bodyF, MenuKit.Text, 4, y, textW) + 14;
                y += MenuKit.Block(body,
                    $"<b>리더일 때</b>  코스트 없이 조건으로 발동 · {ch.LeaderConditionDesc}\n" +
                    $"<b>리더가 아닐 때</b>  코스트 {lc.Cost} 필살기 1장으로 덱에 들어가요 (강화 없음)",
                    capF, MenuKit.Text2, 4, y, textW) + 8;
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

        /// <summary>
        /// 터치 카드 목록의 열 수 · 배율 (전투원 보기 · 전투 중 전체 카드). availW = 설명 칸까지 포함한 폭, noteH = 카드 아래 글 높이
        /// </summary>
        public static void FitCards(int count, float availW, float viewH, out int cols, out float scale, float noteH = 0f)
        {
            const float gap = 28f, side = 56f, rowGap = 50f;
            int Cols(float s, float panel) => Mathf.FloorToInt((availW - panel - 20f - side + gap) / (CardView.Size.x * s + gap));
            for (float s = 2.4f; s >= 1.599f; s -= 0.1f)
            {
                int c = Cols(s, Mathf.Max(470f, availW * 0.24f));
                if (c < 1) continue;
                int r = (count + c - 1) / c;
                if (46f + r * (CardView.Size.y * s + noteH) + (r - 1) * rowGap + 16f > viewH) continue;
                cols = Mathf.Min(c, count); scale = s;
                return;
            }
            scale = 1.6f;
            cols = Mathf.Max(2, Cols(1.6f, Mathf.Max(470f, availW * 0.32f)));
        }

        void BuildCharacterCards(RectTransform root, CharacterDef ch, float rx)
        {
            var cards = CodexCards(ch);
            var sel = cards.FirstOrDefault(d => d.Id == codexCard) ?? cards.FirstOrDefault();
            if (sel == null) return;

            // 카드들 (설명 없이)
            // 2026-12-13 HIG 글자 크기: 카드 앞면의 글자는 카드 좌표로 19~20이라 터치에서는 1.6배로 놓아야 30이 됨 → 한 줄 4장 → 2장, 나머지는 세로 스크롤.
            // 카드가 커진 만큼 위 여백 · 줄 간격도 넓힘 (카드 위로 솟은 얼굴 핀이 잘리거나 윗줄 카드를 덮지 않게)
            bool touch = MobileUI.Active;
            // 2026-12-13 반응형: 설명 칸(폭의 1/4 ~ 1/3, 470 이상)을 뺀 폭에 카드를 놓음. 스크롤 없이 다 들어가는 배율이 있으면 그중 가장 크게,
            // 없으면 1.6배로 몇 장 들어가는지로 열 수를 정함. 남는 폭은 설명 칸이 가짐
            float availW = EdgeR - rx;
            int cols = 4;
            float scale = 0.95f;
            if (touch) FitCards(cards.Count, availW, CodexTop - Bot, out cols, out scale);
            float topPad = touch ? 46f : 16f, gapY = touch ? 50f : 26f;
            const float gap = 26f;
            float bot = Bot, viewH = CodexTop - bot;
            Vector2 size = CardView.Size * scale;
            float viewW = touch ? 16 + cols * size.x + (cols - 1) * gap + 36 : 780f;
            int rows = (cards.Count + cols - 1) / cols;
            float contentH = topPad + rows * size.y + (rows - 1) * gapY + 16;
            var grid = MenuKit.Scroll("Cards", root, new Vector2(rx, bot), new Vector2(viewW, viewH), out var gbody);
            MenuKit.FinishScroll(grid, contentH);
            for (int i = 0; i < cards.Count; i++)
            {
                var d = cards[i];
                var pos = new Vector2(16 + size.x / 2 + (i % cols) * (size.x + gap), contentH - topPad - size.y / 2 - (i / cols) * (size.y + gapY));
                MenuKit.CardTile(gbody, d, pos, scale, d.Id == sel.Id, () => { codexCard = d.Id; Rebuild(); });
            }

            // 누른 카드의 설명 (터치: 카드 칸이 좁아진 만큼 넓어짐)
            float px = rx + viewW + (touch ? 20f : 40f), pw = EdgeR - px;
            float ph = viewH;
            var panel = MenuKit.Panel(root, new Vector2(px, bot), new Vector2(pw, ph), null, "카드 설명");
            string tag;
            if (sel.IsDerivative) tag = $"<color={MenuKit.Text2Hex}>카드 효과로 만들어지는 카드 · 전투가 끝나면 사라져요</color>";
            else if (sel.Id == ch.BasicCardId) tag = $"<color={MenuKit.AccentHex}>기본 카드 · 처음부터 {sel.Copies}장을 들고 시작</color>";
            else if (sel.IsLeaderCard) tag = $"<color={MenuKit.AccentHex}>리더가 되면 리더 스킬 (코스트 없음)</color>";
            else tag = prototype ? null : $"<color={MenuKit.Text2Hex}>시작 카드 후보</color>";
            var text = MenuKit.Scroll("CardText", panel, new Vector2(36, 30), new Vector2(pw - 60, ph - 60), out var tbody);
            MenuKit.FinishScroll(text, MenuKit.Block(tbody, MenuKit.CardText(sel, tag), UIKit.FontSize(MenuKit.Body, pw >= 760f ? TS.Subhead : TS.Footnote), MenuKit.Text, 0, 0, pw - 84) + 10);
        }

        // ───────────────────────────── 장비 도감 ─────────────────────────────
        /// <summary>
        /// 터치 화면의 장비 도감 (2026-12-13 사용자 요청 · 반응형): 화면 폭 전부를 목록과 설명 칸이 나눠 씀.
        ///   설명 칸   폭의 24 ~ 31%, 머리 줄 아래부터 탭 줄 위까지. 효과 글은 칸에 다 들어가는 가장 큰 크기로 (61 ~ 42)
        ///   목록      가장 긴 한 줄 요약이 다 들어가는 칸 폭을 재서 열 수를 정함 (16:9는 2열, 19.5:9 ~ 20:9는 3열, 그보다 길면 4열)
        ///   목록이 짧아서 화면이 남으면 칸을 높여 채우고, 높아진 칸에는 요약 대신 효과 전체를 적음
        /// </summary>
        void BuildEquipmentTouch(RectTransform root)
        {
            float L = EdgeL, R = EdgeR, bot = Bot;
            const float top = 940f;
            MenuKit.NavBar(root, "장비 도감", Back, L);
            var all = Equipment.All;
            var roles = (EquipRole[])System.Enum.GetValues(typeof(EquipRole));
            var labels = new List<string> { $"전체 {all.Count}" };
            labels.AddRange(roles.Select(r => $"{MenuKit.RoleName(r)} {all.Count(e => e.Role == r)}"));
            var list = equipRole < 0 ? all : all.Where(e => (int)e.Role == equipRole).ToList();
            var sel = list.FirstOrDefault(e => e.Id == equipId) ?? list.FirstOrDefault();
            int cap = UIKit.MinFont, foot = UIKit.Pt(TS.Footnote);

            // 열 수: 가장 긴 한 줄 요약이 잘리지 않는 칸 폭을 재서 (모든 장비 기준: 종류를 바꿔도 열 수가 같게), 설명 칸에 24% 이상 남는 만큼
            const float gap = 12f, barW = 18f;
            float minTile = Mathf.Ceil(all.Max(e => Mathf.Max(Measure(e.Short, cap), Measure(e.Name, foot) * 1.08f))) + 44f + 4f;
            float minPanel = Mathf.Max(540f, EdgeW * 0.24f);
            int fitCols = Mathf.Max(1, Mathf.FloorToInt((EdgeW - 24f - minPanel - barW + gap) / (minTile + gap)));
            // 아주 긴 화면인데 (카메라 구멍 등으로) 4열에 조금 모자라면, 4열로 두고 긴 요약은 두 줄로 적음
            bool twoLine = fitCols < 4 && EdgeW >= 2500f;
            if (twoLine) { fitCols = 4; minTile = (EdgeW * 0.73f - 24f - barW - 3 * gap) / 4f; }
            float pw = Mathf.Clamp(EdgeW - 24f - (fitCols * (minTile + gap) - gap + barW), minPanel, Mathf.Max(minPanel, EdgeW * 0.31f)), viewW = R - pw - 24f - L;
            // 종류 탭: 목록 폭을 다 씀
            float segH = MenuKit.SegH + 8f;
            MenuKit.Segmented(root, new Vector2(L, top - segH / 2f), (viewW - 8f) / labels.Count, labels.ToArray(), equipRole + 1, i => { equipRole = i - 1; equipScroll = 0f; Rebuild(); });

            // 목록
            float baseH = twoLine ? 148f : 122f;
            float listTop = top - segH - 14f, viewH = listTop - bot;
            int cols = Mathf.Clamp(fitCols, 1, Mathf.Max(1, list.Count));
            int rows = Mathf.Max(1, (list.Count + cols - 1) / cols);
            float tileH = Mathf.Max(baseH, Mathf.Min(rows == 1 ? viewH : 260f, (viewH - (rows - 1) * gap) / rows)); // 다 들어가고도 남으면 칸을 높임 (한 줄뿐이면 칸 전부)
            bool scrolls = rows * (tileH + gap) - gap > viewH + 0.5f;
            float tileW = (viewW - (scrolls ? barW : 0f) - (cols - 1) * gap) / cols;
            var scroll = MenuKit.Scroll("Equipment", root, new Vector2(L, bot), new Vector2(viewW, viewH), out var body);
            bool tall = tileH >= 170f, huge = tileH >= 400f;
            int nameF = huge ? UIKit.Pt(TS.Title1) : tall ? UIKit.Pt(TS.Subhead) : foot, descF = huge ? UIKit.Pt(TS.Title3) : tall ? foot : cap;
            float descTop = huge ? 150f : 76f;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                var tile = MenuKit.Row(body, "Equip_" + e.Id, (i % cols) * (tileW + gap), (i / cols) * (tileH + gap), new Vector2(tileW, tileH), e == sel, () => { equipId = e.Id; Rebuild(); }, "장비 줄", MenuKit.Surface);
                float nameY = huge ? tileH - 84f : tall ? tileH - 44f : twoLine ? tileH - 36f : tileH / 2 + 22f;
                MenuKit.Fit(TouchType.Sans(MenuKit.Label(tile, e.Name, nameF, MenuKit.Text, new Vector2(28, nameY), new Vector2(tileW - 44, nameF + 10), TextAnchor.MiddleLeft, FontStyle.Bold)), cap);
                if (tall)
                    MenuKit.Fit(MenuKit.Label(tile, e.Desc, descF, MenuKit.Text2, new Vector2(28, tileH - descTop), new Vector2(tileW - 48, tileH - descTop - 14f), TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0, 1)), cap)
                        .verticalOverflow = VerticalWrapMode.Truncate;
                else if (twoLine)
                    MenuKit.Label(tile, e.Short, cap, MenuKit.Text2, new Vector2(28, tileH - 60f), new Vector2(tileW - 44, 78), TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0, 1));
                else
                    MenuKit.Fit(MenuKit.Label(tile, e.Short, descF, MenuKit.Text2, new Vector2(28, tileH / 2 - 24f), new Vector2(tileW - 44, 40)), cap);
            }
            MenuKit.FinishScroll(scroll, rows * (tileH + gap) - gap, equipScroll);
            scroll.onValueChanged.AddListener(_ => equipScroll = body.anchoredPosition.y);

            // 누른 장비의 설명
            float ph = top - bot;
            var panel = MenuKit.Panel(root, new Vector2(R - pw, bot), new Vector2(pw, ph), null, "장비 설명");
            if (sel == null) return;
            const float pad = 40f;
            float w = pw - pad * 2f;
            bool roomy = pw >= 640f;
            // 아래 안내는 글 높이만큼, 그 위에 가는 선
            var note = MenuKit.Label(panel, $"여정 중 정예 전투 · 이벤트 · 정비소에서 얻어요.\n전투원 1명이 {Equipment.Slots}개까지 낄 수 있어요.",
                roomy ? foot : cap, MenuKit.Text3, new Vector2(pad, 34), new Vector2(w, 10), TextAnchor.LowerLeft, FontStyle.Normal, Vector2.zero);
            float noteH = note.preferredHeight;
            note.rectTransform.sizeDelta = new Vector2(w, noteH);
            float ruleY = 34f + noteH + 20f;
            var rule = UIKit.Img("Rule", panel, null, MenuKit.LineDim);
            UIKit.Place(rule.rectTransform, new Vector2(pad, ruleY), new Vector2(w, 2), Vector2.zero);

            float infoH = ph - 34f - ruleY - 18f;
            var infoScroll = MenuKit.Scroll("Info", panel, new Vector2(pad, ruleY + 18f), new Vector2(w + 16, infoH), out var info);
            float Build(TS descStyle)
            {
                float y = 0f;
                y += MenuKit.Block(info, sel.Name, UIKit.Pt(roomy ? TS.Title1 : TS.Title2), MenuKit.Text, 0, y, w, FontStyle.Bold) + 10;
                y += MenuKit.Block(info, $"{MenuKit.RoleName(sel.Role)} 장비 · {MenuKit.RoleHint(sel.Role)}", roomy ? foot : UIKit.Pt(TS.Caption1), MenuKit.Text2, 0, y, w) + 34;
                y += MenuKit.Block(info, sel.Desc, UIKit.Pt(descStyle), MenuKit.Text, 0, y, w) + 30;
                if (sel.Hp > 0)
                    y += MenuKit.Block(info, $"착용자 최대 체력 +{sel.Hp}", UIKit.Pt(roomy ? TS.Title3 : TS.Body), UIKit.Hex(0x7CFF9B), 0, y, w);
                return y;
            }
            float contentH = 0f;
            foreach (var style in new[] { TS.Title2, TS.Title3, TS.Body, TS.Subhead })
            {
                for (int k = info.childCount - 1; k >= 0; k--) { var old = info.GetChild(k).gameObject; old.SetActive(false); Destroy(old); }
                contentH = Build(style);
                if (contentH <= infoH) break;
            }
            foreach (var t in info.GetComponentsInChildren<Text>()) if (t.fontSize < UIKit.Pt(TS.Title2)) t.font = UIKit.Font;
            MenuKit.FinishScroll(infoScroll, Mathf.Max(contentH, 10f));
        }

        void BuildEquipment(RectTransform root)
        {
            if (MobileUI.Active) { BuildEquipmentTouch(root); return; }
            MenuKit.NavBar(root, "장비 도감", Back);
            var all = Equipment.All;
            var roles = (EquipRole[])System.Enum.GetValues(typeof(EquipRole));
            var labels = new List<string> { $"전체 {all.Count}" };
            labels.AddRange(roles.Select(r => $"{MenuKit.RoleName(r)} {all.Count(e => e.Role == r)}"));
            float segH = MenuKit.SegH + 8f, segY = 888f;
            MenuKit.Segmented(root, new Vector2(60, segY), 170, labels.ToArray(), equipRole + 1, i => { equipRole = i - 1; equipScroll = 0f; Rebuild(); });

            var list = equipRole < 0 ? all : all.Where(e => (int)e.Role == equipRole).ToList();
            var sel = list.FirstOrDefault(e => e.Id == equipId) ?? list.FirstOrDefault();

            // 장비 목록: 이름 + 한 줄 요약
            int cols = 3;
            const float gap = 14f;
            float viewW = 1180f;
            float bot = Bot, tileH = 96f, viewH = segY - segH / 2f - 16f - bot;
            float tileW = (viewW - 18f - (cols - 1) * gap) / cols;
            int fitMin = MenuKit.Caption;
            var scroll = MenuKit.Scroll("Equipment", root, new Vector2(60, bot), new Vector2(viewW, viewH), out var body);
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                bool on = e == sel;
                var tile = MenuKit.Row(body, "Equip_" + e.Id, (i % cols) * (tileW + gap), (i / cols) * (tileH + gap), new Vector2(tileW, tileH), on, () => { equipId = e.Id; Rebuild(); }, "장비 줄", MenuKit.Surface);
                MenuKit.Fit(TouchType.Sans(MenuKit.Label(tile, e.Name, 22, MenuKit.Text, new Vector2(28, tileH / 2 + 16), new Vector2(tileW - 44, 30), TextAnchor.MiddleLeft, FontStyle.Bold)), fitMin);
                MenuKit.Fit(MenuKit.Label(tile, e.Short, MenuKit.Caption, MenuKit.Text2, new Vector2(28, tileH / 2 - 18), new Vector2(tileW - 44, 24)), fitMin);
            }
            int rows = (list.Count + cols - 1) / cols;
            MenuKit.FinishScroll(scroll, rows * (tileH + gap), equipScroll);
            scroll.onValueChanged.AddListener(_ => equipScroll = body.anchoredPosition.y);

            // 누른 장비의 설명
            float px = 60f + viewW + 40f, pw = 1860f - px;
            var panel = MenuKit.Panel(root, new Vector2(px, bot), new Vector2(pw, viewH), null, "장비 설명");
            if (sel == null) return;
            float w = pw - 80f, noteH = 56f;
            float x0 = 40f, y = 40f;
            var info = UIKit.Rect("Info", panel);
            UIKit.Stretch(info);
            y += MenuKit.Block(info, sel.Name, MenuKit.Title, MenuKit.Text, x0, y, w, FontStyle.Bold) + 8;
            y += MenuKit.Block(info, $"{MenuKit.RoleName(sel.Role)} 장비 · {MenuKit.RoleHint(sel.Role)}", MenuKit.Caption, MenuKit.Text2, x0, y, w) + 32;
            y += MenuKit.Block(info, sel.Desc, MenuKit.Headline, MenuKit.Text, x0, y, w) + 20;
            if (sel.Hp > 0)
                y += MenuKit.Block(info, $"착용자 최대 체력 +{sel.Hp}", MenuKit.Body, UIKit.Hex(0x7CFF9B), x0, y, w) + 20;
            MenuKit.Label(panel, $"여정 중 정예 전투 · 이벤트 · 정비소에서 얻어요.\n전투원 1명이 {Equipment.Slots}개까지 낄 수 있어요.",
                MenuKit.Caption, MenuKit.Text3, new Vector2(40, 40), new Vector2(w, noteH), TextAnchor.LowerLeft, FontStyle.Normal, new Vector2(0, 0));
        }
    }

    /// <summary>
    /// 터치 화면 글자 도우미 (2026-12-13 HIG 글자 크기). MenuKit.Label은 34 이상인 글자를 제목으로 보고 명조(UIKit.TitleFont)를 씀:
    /// 컴퓨터에서 20 · 24이던 본문이 터치에서 36 · 42로 커지면 명조로 바뀌어 버리므로, 제목이 아닌 글자는 이걸로 감싸 고딕을 그대로 둠
    /// </summary>
    static class TouchType
    {
        public static Text Sans(Text t)
        {
            t.font = UIKit.Font;
            return t;
        }
    }
}
