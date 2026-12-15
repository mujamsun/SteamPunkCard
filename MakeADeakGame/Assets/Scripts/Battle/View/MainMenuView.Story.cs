using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TS = SteamPunkCard.Battle.View.UIKit.TypeStyle;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 스토리 모드 · 장 고르기 (2026-12-02 사용자 요청). 메인 메뉴 [스토리]로 들어오는 화면.
    /// 왼쪽: 장 목록 (순서대로 열림, 깬 기록은 StoryStore) · 오른쪽: 고른 장의 소개 · 전투의 적 · 덱 고르기 · [이야기 시작].
    /// 덱은 [렌탈덱](Story.RentalSaves: 카스틸★ · 로제타 · 마리엔 · 콜스틴, 전부 초강화) 또는
    /// [내 세이브 파티](세이브 데이터 도전과 같은 도전 파티, [파티 고르기] 창에서 짬 · OpenChallengePartySheet).
    /// 장 하나 = 전투 앞 대화 → 전투 → 전투 뒤 대화 (StoryFlow · StoryDialogView)
    /// </summary>
    public partial class MainMenuView
    {
        int storyChapter = -1;      // 보고 있는 장 (0부터. -1 = 아직 안 고름 → 다음에 깰 장)
        float storyDetailScroll;

        void BuildStory(RectTransform root)
        {
            float L = EdgeL, R = EdgeR;
            MenuKit.NavBar(root, "스토리", Back, L);
            var chapters = Story.Chapters;
            int N = chapters.Length;
            if (storyChapter < 0 || storyChapter >= N) storyChapter = StoryStore.NextChapter;
            var saves = SaveStore.Load().saves;
            challengePick.RemoveAll(i => i < 0 || i >= saves.Count);
            var team = challengePick.Select(i => saves[i]).ToList();
            bool own = StoryStore.UseOwnDeck;

            // 2026-12-13 HIG 글자 크기: 터치는 본문 36 · 꼬리표 30 · 제목 55 (컴퓨터 20 · 16 · 34). 장 줄을 높이고, 오른쪽 칸은 머리 줄 간격을 벌림.
            // 두 열(각 520)이 좁아서 적 목록 · 덱 소개는 30, [파티 고르기]는 아래 [이야기 시작] 옆으로 옮김 (덱 고르는 탭이 열 폭을 다 씀)
            bool touch = MobileUI.Active;
            int bodyF = UIKit.FontSize(MenuKit.Body, TS.Footnote), capF = UIKit.FontSize(MenuKit.Caption, TS.Caption2), headF = UIKit.FontSize(MenuKit.Headline, TS.Subhead);
            TouchType.Sans(MenuKit.Label(root, $"<color={MenuKit.AccentHex}><b>{StoryStore.ClearedCount}/{N}장 완료</b></color>", headF, MenuKit.Text,
                new Vector2(R, MenuKit.NavY), new Vector2(300, touch ? 56 : 34), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f)));
            MenuKit.Label(root, "카스틸 분대의 이야기. 장마다 대화 → 전투 → 대화 순서로 흘러가요. 세이브 데이터 · 저장 파티는 바뀌지 않아요.",
                UIKit.FontSize(MenuKit.Body, TS.Caption1), MenuKit.Text2, new Vector2(L + 4, touch ? 926 : 930), new Vector2(touch ? R - L - 8 : 1500, touch ? 44 : 30));

            // 왼쪽: 장 목록
            // 2026-12-13 반응형: 터치는 화면 폭을 장 목록(28%, 500 ~ 800)과 장 소개가 나눠 다 씀. 소개 안은 전투(55%) · 덱(45%) 두 열
            float lw = touch ? Mathf.Clamp((R - L) * 0.28f, 500f, 800f) : 600f;
            const float rowGap = 8f;
            float bot = Bot, lh = (touch ? 896f : 904f) - bot, rowH = touch ? 132f : 100f;
            float faceX = touch ? 66f : 60f, textX = touch ? 124f : 112f;
            MenuKit.Panel(root, new Vector2(L, bot), new Vector2(lw, lh), null, "장 목록");
            var list = MenuKit.Scroll("Chapters", root, new Vector2(L + 8, bot + 8), new Vector2(lw - 16, lh - 16), out var lbody);
            for (int i = 0; i < N; i++)
            {
                int idx = i;
                var c = chapters[i];
                bool on = i == storyChapter, done = StoryStore.IsCleared(i), open = StoryStore.IsUnlocked(i);
                var row = MenuKit.Row(lbody, "Chapter_" + i, 0, i * (rowH + rowGap), new Vector2(lw - 30, rowH), on, () => { storyChapter = idx; storyDetailScroll = 0f; Rebuild(); }, "장 줄", new Color(0, 0, 0, 0));
                var focus = CardLibrary.Character(c.Focus);
                if (focus != null && open)
                    MenuKit.Face(row, focus, touch ? 76 : 58, new Vector2(faceX, rowH / 2), on ? MenuKit.Accent : SteamKit.Brass);
                else // 잠긴 장은 누가 나오는지도 가림
                {
                    var hidden = UIKit.Img("Hidden", row, UIKit.Circle, MenuKit.Surface2);
                    UIKit.Place(hidden.rectTransform, new Vector2(faceX, rowH / 2), touch ? new Vector2(84, 84) : new Vector2(64, 64));
                    MenuKit.Icon(row, open ? Glyph.Question : Glyph.Lock, touch ? 38 : 30, MenuKit.Text3, new Vector2(faceX, rowH / 2));
                }
                // 터치: 윗줄 = 몇 장 + 상태 (오른쪽), 아랫줄 = 제목 (줄 폭 전부)
                MenuKit.Label(row, c.Label, capF, open ? MenuKit.Accent : MenuKit.Text3, new Vector2(textX, rowH / 2 + (touch ? 30 : 22)), new Vector2(touch ? 240 : 200, touch ? 38 : 22), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Fit(TouchType.Sans(MenuKit.Label(row, open ? c.Title : "???", headF, open ? MenuKit.Text : MenuKit.Text3,
                    new Vector2(textX, rowH / 2 - (touch ? 18 : 8)), new Vector2(touch ? lw - 30 - textX - 22 : 300, touch ? 54 : 32), TextAnchor.MiddleLeft, FontStyle.Bold)), capF);
                string state = done ? "<color=#7CFF9B>✔ 완료</color>" : open ? $"<color={MenuKit.AccentHex}>진행 가능</color>" : "잠김";
                MenuKit.Label(row, state, capF, MenuKit.Text3, new Vector2(lw - 30 - 22, rowH / 2 + (touch ? 30 : 0)), new Vector2(touch ? 200 : 130, touch ? 38 : 24), TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(1, 0.5f));
            }
            MenuKit.FinishScroll(list, N * (rowH + rowGap));

            // 오른쪽: 고른 장. 위에 소개, 아래는 두 열 (왼쪽 = 전투의 적, 오른쪽 = 덱 고르기 · 시작)
            float px = touch ? L + lw + 20f : 700f, pw = touch ? R - px : 1160f;
            float colW = touch ? (pw - 80f - 44f) * 0.55f : 520f, col2 = touch ? 40f + colW + 44f : 600f, col2W = touch ? pw - 40f - col2 : 520f;
            int colF = touch && colW >= 760f ? bodyF : touch ? capF : MenuKit.Body; // 두 열의 글: 열이 넓으면 (긴 화면) 한 단계 크게
            float ph = lh;
            float ruleY = touch ? ph - 196f : ph - 158f;   // 머리 세 줄 아래의 가는 선
            float headY = touch ? ph - 232f : ph - 190f;   // [전투] · [덱] 머리글 줄
            var panel = MenuKit.Panel(root, new Vector2(px, bot), new Vector2(pw, ph), null, "장 소개");
            var chap = chapters[storyChapter];
            bool unlocked = StoryStore.IsUnlocked(storyChapter);
            MenuKit.Label(panel, chap.Label, capF, MenuKit.Accent, new Vector2(40, ph - (touch ? 44 : 40)), new Vector2(400, touch ? 38 : 22), TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Label(panel, unlocked ? chap.Title : "???", UIKit.FontSize(MenuKit.Title, TS.Title3), MenuKit.Text, new Vector2(40, ph - (touch ? 100 : 82)), new Vector2(touch ? pw - 80 - 340 : 760, touch ? 66 : 50), TextAnchor.MiddleLeft, FontStyle.Bold)
                .font = UIKit.TitleFont; // 칸 제목은 터치(55)에서도 명조 (MenuKit은 터치에서 61 이상만 명조로 봄)
            MenuKit.Fit(TouchType.Sans(MenuKit.Label(panel, unlocked ? chap.Summary : "앞 장을 마치면 열려요.", bodyF, MenuKit.Text2, new Vector2(40, ph - (touch ? 160 : 128)), new Vector2(touch ? pw - 80 : pw - 320, touch ? 46 : 30))), capF);
            var who = CardLibrary.Character(chap.Focus);
            if (who != null && unlocked)
            {
                MenuKit.Face(panel, who, 84, new Vector2(pw - 92, ph - 84));
                MenuKit.Label(panel, $"<color={MenuKit.Text3Hex}>이 장의 인물</color>\n<b>{who.Name}</b>", capF, MenuKit.Text, new Vector2(pw - 160, ph - 84), touch ? new Vector2(220, 84) : new Vector2(160, 48),
                    TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            }
            var rule = UIKit.Img("Rule", panel, null, MenuKit.LineDim);
            UIKit.Place(rule.rectTransform, new Vector2(40, ruleY), new Vector2(pw - 80, 2), Vector2.zero);

            // 전투: 웨이브별 적 (도전 스테이지 화면과 같은 표기)
            var enc = chap.BuildEncounter();
            var waves = Enumerable.Range(0, enc.WaveCount).Select(w => enc.WaveUnits(w)).ToList();
            var all = waves.SelectMany(w => w).ToList();
            string encLine = $"{enc.Name} · {enc.Kind} · {enc.WaveCount}웨이브 · 적 {all.Count}기";
            var sb = new StringBuilder();
            if (touch)
            {
                // 터치: 머리글은 [전투]만 (36), 전투 한 줄 소개는 30으로도 열 폭을 넘어서 아래 스크롤 글의 첫 줄로
                MenuKit.Icon(panel, Glyph.Swords, 34, MenuKit.Accent, new Vector2(57, headY));
                TouchType.Sans(MenuKit.Label(panel, "<b>전투</b>", bodyF, MenuKit.Text, new Vector2(86, headY), new Vector2(200, 46)));
                sb.AppendLine(encLine);
                sb.AppendLine();
            }
            else
            {
                MenuKit.Icon(panel, Glyph.Swords, 24, MenuKit.Accent, new Vector2(52, ph - 190));
                MenuKit.Fit(MenuKit.Label(panel, $"<b>전투</b>   {encLine}", MenuKit.Body, MenuKit.Text, new Vector2(76, ph - 190), new Vector2(colW - 36, 28)));
            }
            if (!unlocked) sb.Append($"<color={MenuKit.Text3Hex}>잠긴 장의 적은 아직 볼 수 없어요</color>");
            else
                for (int w = 0; w < waves.Count; w++)
                {
                    if (w > 0) sb.AppendLine();
                    sb.AppendLine($"<color={MenuKit.AccentHex}><b>WAVE {w + 1}</b></color>  <color={MenuKit.Text2Hex}>{waves[w].Count}기</color>");
                    foreach (var g in waves[w].GroupBy(u => (ChallengeBaseName(u.Name), u.MaxHp, u.Gimmick)))
                        sb.AppendLine(ChallengeUnitLine(g.First(), g.Key.Item1, g.Count(), touch && colW < 1150f));
                }
            float colTop = touch ? headY - 23f - 10f : ph - 216f; // 두 열의 내용이 시작하는 위 끝 (머리글 줄 아래)
            var detail = MenuKit.Scroll("StoryDetail", panel, new Vector2(40, 36), new Vector2(colW, colTop - 36), out var dbody);
            MenuKit.FinishScroll(detail, MenuKit.Block(dbody, sb.ToString(), colF, MenuKit.Text, 0, 0, colW - 24) + 10, storyDetailScroll);
            detail.onValueChanged.AddListener(_ => storyDetailScroll = dbody.anchoredPosition.y);
            var split = UIKit.Img("Split", panel, null, MenuKit.LineDim);
            UIKit.Place(split.rectTransform, new Vector2(col2 - (touch ? 23 : 20), 36), new Vector2(2, ruleY - 16 - 36), Vector2.zero);

            // 덱 고르기
            float segH = MenuKit.SegH + 8f, segY = touch ? colTop - segH / 2f : ph - 190 - 26 - segH / 2f;
            if (touch)
            {
                MenuKit.Icon(panel, Glyph.Cards, 34, MenuKit.Accent, new Vector2(col2 + 17, headY));
                TouchType.Sans(MenuKit.Label(panel, "<b>덱</b>", bodyF, MenuKit.Text, new Vector2(col2 + 46, headY), new Vector2(200, 46)));
            }
            else
            {
                MenuKit.Icon(panel, Glyph.Cards, 24, MenuKit.Accent, new Vector2(col2 + 12, ph - 190));
                MenuKit.Label(panel, "<b>덱</b>", MenuKit.Body, MenuKit.Text, new Vector2(col2 + 36, ph - 190), new Vector2(200, 28));
            }
            MenuKit.Segmented(panel, new Vector2(col2, segY), touch ? (col2W - 8f) / 2f : 170f, new[] { "렌탈덱", "내 세이브 파티" }, own ? 1 : 0, i =>
            {
                StoryStore.UseOwnDeck = i == 1;
                Rebuild();
            });
            float sh = touch ? 122f : 68f;
            float pickW = touch ? Mathf.Max(190f, (col2W - 16f) * 0.38f) : 160f, startW = touch ? (own ? col2W - pickW - 16f : col2W) : 340f;
            if (own)
                MenuKit.Button(panel, "파티 고르기", MenuKit.Kind.Secondary, touch ? new Vector2(col2 + col2W - startW - 16, 36 + sh / 2) : new Vector2(col2 + col2W, segY), new Vector2(pickW, touch ? sh : segH),
                    OpenChallengePartySheet, new Vector2(1, 0.5f), UIKit.FontSize(MenuKit.Body, TS.Caption2));
            string deckText;
            if (!own) deckText = RentalDeckText();
            else if (team.Count == 0)
                deckText = $"<color={MenuKit.WarnHex}>도전 파티가 비어 있어요.</color> [파티 고르기]에서 세이브를 골라 주세요 (최대 4개 · 전투원마다 1개 · 첫 번째가 리더)\n" +
                           $"<color={MenuKit.Text3Hex}>세이브 데이터 도전과 같은 파티를 써요. 세이브의 카드 · 강화 · 초강화 · 장비를 그대로 들고 가요.</color>";
            else
                deckText = string.Join("\n", team.Select((s, k) =>
                    $"<b>{(k == 0 ? $"<color={MenuKit.AccentHex}>★</color> " : "")}{CardLibrary.Character(s.charId)?.Name ?? s.charId}</b>  " +
                    $"<color={MenuKit.Text2Hex}>카드 {s.CardCount}장 · 강화 {s.epiphanies.Count(e => e.epiphany)}종 · 초강화 {s.epiphanies.Count(e => e.divine != 0)}종 · 장비 {s.equips.Count}개</color>"));
            // 아래: 시작 (이 화면의 대표 동작, 오른쪽 아래)
            bool ready = unlocked && (!own || team.Count > 0);
            string why = !unlocked ? $"{chapters[storyChapter - 1].Label}을(를) 먼저 마치면 열려요" : own && team.Count == 0 ? "도전 파티를 먼저 골라 주세요"
                : StoryStore.IsCleared(storyChapter) ? "이미 마친 장이에요 · 다시 볼 수 있어요" : "";
            MenuKit.Fit(MenuKit.Label(panel, why, capF, ready ? MenuKit.Text2 : MenuKit.Warn, new Vector2(col2 + col2W, 36 + sh + (touch ? 27 : 20)), new Vector2(col2W, touch ? 38 : 24), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f)), capF);
            // 대표 버튼: 터치는 높이 122, 글자 36부터 (TouchGrow가 칸이 허락하면 더 키움)
            var start = MenuKit.IconButton(panel, touch && startW < 380f ? null : SteamIcons.Get(Glyph.Play), StoryStore.IsCleared(storyChapter) ? "다시 보기" : "이야기 시작", MenuKit.Kind.Primary, new Vector2(col2 + col2W, 36 + sh / 2), new Vector2(startW, sh), () =>
            {
                if (!ready) return;
                StopRename(true);
                StoryFlow.Begin(storyChapter, own ? team : null);
                Destroy(gameObject);
            }, new Vector2(1, 0.5f), UIKit.FontSize(24, TS.Body));
            MenuKit.SetEnabled(start, ready);
            float deckBot = 36 + sh + (touch ? 54 : 44), deckTop = segY - segH / 2f - 14f;
            var deck = MenuKit.Scroll("StoryDeck", panel, new Vector2(col2, deckBot), new Vector2(col2W, deckTop - deckBot), out var kbody);
            MenuKit.FinishScroll(deck, MenuKit.Block(kbody, deckText, touch ? colF : capF, MenuKit.Text, 0, 0, col2W - 24) + 10);
        }

        /// <summary>렌탈덱 소개: 전투원마다 장비 3개 + 초강화 3종 (두 줄씩)</summary>
        static string RentalDeckText()
        {
            var sb = new StringBuilder();
            var saves = Story.RentalSaves();
            for (int k = 0; k < saves.Count; k++)
            {
                var s = saves[k];
                var ch = CardLibrary.Character(s.charId);
                if (ch == null) continue;
                string equips = string.Join(" · ", s.equips.Select(id => Equipment.Get(id)?.Name ?? id));
                string divines = string.Join(" · ", s.epiphanies.Where(e => e.divine != 0)
                    .Select(e => $"{ch.Card(e.id)?.Name ?? e.id} <color={MenuKit.Text3Hex}>{Story.DivineName(DivineSave.Read(e.divine), ch.Card(e.id))}</color>"));
                sb.AppendLine($"<b>{(k == 0 ? $"<color={MenuKit.AccentHex}>★</color> " : "")}{ch.Name}</b>  <color={MenuKit.Text2Hex}>장비</color> {equips}");
                sb.AppendLine($"      <color={MenuKit.Text2Hex}>초강화</color> {divines}");
            }
            return sb.ToString().TrimEnd();
        }
    }
}
