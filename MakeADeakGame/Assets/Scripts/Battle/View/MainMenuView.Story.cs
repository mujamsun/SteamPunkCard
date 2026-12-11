using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 스토리 모드 · 장 고르기 (2026-12-02 사용자 요청). 메인 메뉴 [스토리]로 들어오는 화면.
    /// 왼쪽: 장 목록 (순서대로 열림, 깬 기록은 StoryStore) · 오른쪽: 고른 장의 소개 · 전투의 적 · 덱 고르기 · [이야기 시작].
    /// 덱은 [렌탈덱](Story.RentalSaves: 카스틸★ · 로제타 · 마리엔 · 콜스틴, 전부 초강화) 또는
    /// [내 세이브 파티](세이브 데이터 도전과 같은 도전 파티, 전투원 보기의 세이브 탭에서 짬).
    /// 장 하나 = 전투 앞 대화 → 전투 → 전투 뒤 대화 (StoryFlow · StoryDialogView)
    /// </summary>
    public partial class MainMenuView
    {
        int storyChapter = -1;      // 보고 있는 장 (0부터. -1 = 아직 안 고름 → 다음에 깰 장)
        float storyDetailScroll;

        void BuildStory(RectTransform root)
        {
            MenuKit.NavBar(root, "스토리", Back);
            var chapters = Story.Chapters;
            int N = chapters.Length;
            if (storyChapter < 0 || storyChapter >= N) storyChapter = StoryStore.NextChapter;
            var saves = SaveStore.Load().saves;
            challengePick.RemoveAll(i => i < 0 || i >= saves.Count);
            var team = challengePick.Select(i => saves[i]).ToList();
            bool own = StoryStore.UseOwnDeck;

            MenuKit.Label(root, $"<color={MenuKit.AccentHex}><b>{StoryStore.ClearedCount}/{N}장 완료</b></color>", MenuKit.Headline, MenuKit.Text,
                new Vector2(1860, MenuKit.NavY), new Vector2(300, 34), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            MenuKit.Label(root, "카스틸 분대의 이야기. 장마다 대화 → 전투 → 대화 순서로 흘러가요. 세이브 데이터 · 저장 파티는 바뀌지 않아요.",
                MenuKit.Body, MenuKit.Text2, new Vector2(MenuKit.Margin + 4, 930), new Vector2(1500, 30));

            // 왼쪽: 장 목록
            const float lw = 600f, rowGap = 8f;
            float bot = Bot, lh = 904f - bot, rowH = MenuKit.H(100);
            MenuKit.Panel(root, new Vector2(60, bot), new Vector2(lw, lh), null, "장 목록");
            var list = MenuKit.Scroll("Chapters", root, new Vector2(68, bot + 8), new Vector2(lw - 16, lh - 16), out var lbody);
            for (int i = 0; i < N; i++)
            {
                int idx = i;
                var c = chapters[i];
                bool on = i == storyChapter, done = StoryStore.IsCleared(i), open = StoryStore.IsUnlocked(i);
                var row = MenuKit.Row(lbody, "Chapter_" + i, 0, i * (rowH + rowGap), new Vector2(lw - 30, rowH), on, () => { storyChapter = idx; storyDetailScroll = 0f; Rebuild(); }, "장 줄", new Color(0, 0, 0, 0));
                var focus = CardLibrary.Character(c.Focus);
                if (focus != null && open)
                    MenuKit.Face(row, focus, 58, new Vector2(60, rowH / 2), on ? MenuKit.Accent : SteamKit.Brass);
                else // 잠긴 장은 누가 나오는지도 가림
                {
                    var hidden = UIKit.Img("Hidden", row, UIKit.Circle, MenuKit.Surface2);
                    UIKit.Place(hidden.rectTransform, new Vector2(60, rowH / 2), new Vector2(64, 64));
                    MenuKit.Icon(row, open ? Glyph.Question : Glyph.Lock, 30, MenuKit.Text3, new Vector2(60, rowH / 2));
                }
                MenuKit.Label(row, c.Label, MenuKit.Caption, open ? MenuKit.Accent : MenuKit.Text3, new Vector2(112, rowH / 2 + 22), new Vector2(200, 22), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Fit(MenuKit.Label(row, open ? c.Title : "???", MenuKit.Headline, open ? MenuKit.Text : MenuKit.Text3, new Vector2(112, rowH / 2 - 8), new Vector2(300, 32), TextAnchor.MiddleLeft, FontStyle.Bold));
                string state = done ? "<color=#7CFF9B>✔ 완료</color>" : open ? $"<color={MenuKit.AccentHex}>진행 가능</color>" : "잠김";
                MenuKit.Label(row, state, MenuKit.Caption, MenuKit.Text3, new Vector2(lw - 30 - 22, rowH / 2), new Vector2(130, 24), TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(1, 0.5f));
            }
            MenuKit.FinishScroll(list, N * (rowH + rowGap));

            // 오른쪽: 고른 장. 위에 소개, 아래는 두 열 (왼쪽 = 전투의 적, 오른쪽 = 덱 고르기 · 시작)
            const float px = 700f, pw = 1160f, colW = 520f, col2 = 600f;
            float ph = lh;
            var panel = MenuKit.Panel(root, new Vector2(px, bot), new Vector2(pw, ph), null, "장 소개");
            var chap = chapters[storyChapter];
            bool unlocked = StoryStore.IsUnlocked(storyChapter);
            MenuKit.Label(panel, chap.Label, MenuKit.Caption, MenuKit.Accent, new Vector2(40, ph - 40), new Vector2(400, 22), TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Label(panel, unlocked ? chap.Title : "???", MenuKit.Title, MenuKit.Text, new Vector2(40, ph - 82), new Vector2(760, 50), TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Fit(MenuKit.Label(panel, unlocked ? chap.Summary : "앞 장을 마치면 열려요.", MenuKit.Body, MenuKit.Text2, new Vector2(40, ph - 128), new Vector2(pw - 320, 30)));
            var who = CardLibrary.Character(chap.Focus);
            if (who != null && unlocked)
            {
                MenuKit.Face(panel, who, 84, new Vector2(pw - 92, ph - 84));
                MenuKit.Label(panel, $"<color={MenuKit.Text3Hex}>이 장의 인물</color>\n<b>{who.Name}</b>", MenuKit.Caption, MenuKit.Text, new Vector2(pw - 160, ph - 84), new Vector2(160, 48),
                    TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            }
            var rule = UIKit.Img("Rule", panel, null, MenuKit.LineDim);
            UIKit.Place(rule.rectTransform, new Vector2(40, ph - 158), new Vector2(pw - 80, 2), Vector2.zero);

            // 전투: 웨이브별 적 (도전 스테이지 화면과 같은 표기)
            var enc = chap.BuildEncounter();
            var waves = Enumerable.Range(0, enc.WaveCount).Select(w => enc.WaveUnits(w)).ToList();
            var all = waves.SelectMany(w => w).ToList();
            MenuKit.Icon(panel, Glyph.Swords, 24, MenuKit.Accent, new Vector2(52, ph - 190));
            MenuKit.Fit(MenuKit.Label(panel, $"<b>전투</b>   {enc.Name} · {enc.Kind} · {enc.WaveCount}웨이브 · 적 {all.Count}기", MenuKit.Body, MenuKit.Text,
                new Vector2(76, ph - 190), new Vector2(colW - 36, 28)));
            var sb = new StringBuilder();
            if (!unlocked) sb.Append($"<color={MenuKit.Text3Hex}>잠긴 장의 적은 아직 볼 수 없어요</color>");
            else
                for (int w = 0; w < waves.Count; w++)
                {
                    if (w > 0) sb.AppendLine();
                    sb.AppendLine($"<color={MenuKit.AccentHex}><b>WAVE {w + 1}</b></color>  <color={MenuKit.Text2Hex}>{waves[w].Count}기</color>");
                    foreach (var g in waves[w].GroupBy(u => (ChallengeBaseName(u.Name), u.MaxHp, u.Gimmick)))
                        sb.AppendLine(ChallengeUnitLine(g.First(), g.Key.Item1, g.Count()));
                }
            var detail = MenuKit.Scroll("StoryDetail", panel, new Vector2(40, 36), new Vector2(colW, ph - 216 - 36), out var dbody);
            MenuKit.FinishScroll(detail, MenuKit.Block(dbody, sb.ToString(), MenuKit.Body, MenuKit.Text, 0, 0, colW - 24) + 10, storyDetailScroll);
            detail.onValueChanged.AddListener(_ => storyDetailScroll = dbody.anchoredPosition.y);
            var split = UIKit.Img("Split", panel, null, MenuKit.LineDim);
            UIKit.Place(split.rectTransform, new Vector2(col2 - 20, 36), new Vector2(2, ph - 174 - 36), Vector2.zero);

            // 덱 고르기
            float segH = MenuKit.SegH + 8f, segY = ph - 190 - 26 - segH / 2f;
            MenuKit.Icon(panel, Glyph.Cards, 24, MenuKit.Accent, new Vector2(col2 + 12, ph - 190));
            MenuKit.Label(panel, "<b>덱</b>", MenuKit.Body, MenuKit.Text, new Vector2(col2 + 36, ph - 190), new Vector2(200, 28));
            MenuKit.Segmented(panel, new Vector2(col2, segY), 170f, new[] { "렌탈덱", "내 세이브 파티" }, own ? 1 : 0, i =>
            {
                StoryStore.UseOwnDeck = i == 1;
                Rebuild();
            });
            if (own)
                MenuKit.Button(panel, "파티 고르기", MenuKit.Kind.Secondary, new Vector2(col2 + colW, segY), new Vector2(160, segH), () => Go(Page.Saves), new Vector2(1, 0.5f));
            string deckText;
            if (!own) deckText = RentalDeckText();
            else if (team.Count == 0)
                deckText = $"<color={MenuKit.WarnHex}>도전 파티가 비어 있어요.</color> [파티 고르기] → 전투원마다 [세이브 데이터] 탭에서 세이브를 [도전 파티에 넣기] (최대 4개 · 첫 번째가 리더)\n" +
                           $"<color={MenuKit.Text3Hex}>세이브 데이터 도전과 같은 파티를 써요. 세이브의 카드 · 강화 · 초강화 · 장비를 그대로 들고 가요.</color>";
            else
                deckText = string.Join("\n", team.Select((s, k) =>
                    $"<b>{(k == 0 ? $"<color={MenuKit.AccentHex}>★</color> " : "")}{CardLibrary.Character(s.charId)?.Name ?? s.charId}</b>  " +
                    $"<color={MenuKit.Text2Hex}>카드 {s.CardCount}장 · 강화 {s.epiphanies.Count(e => e.epiphany)}종 · 초강화 {s.epiphanies.Count(e => e.divine != 0)}종 · 장비 {s.equips.Count}개</color>"));
            // 아래: 시작 (이 화면의 대표 동작, 오른쪽 아래)
            float sh = MenuKit.H(68);
            bool ready = unlocked && (!own || team.Count > 0);
            string why = !unlocked ? $"{chapters[storyChapter - 1].Label}을(를) 먼저 마치면 열려요" : own && team.Count == 0 ? "도전 파티를 먼저 골라 주세요"
                : StoryStore.IsCleared(storyChapter) ? "이미 마친 장이에요 · 다시 볼 수 있어요" : "";
            MenuKit.Fit(MenuKit.Label(panel, why, MenuKit.Caption, ready ? MenuKit.Text2 : MenuKit.Warn, new Vector2(col2 + colW, 36 + sh + 20), new Vector2(colW, 24), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f)));
            var start = MenuKit.IconButton(panel, Glyph.Play, StoryStore.IsCleared(storyChapter) ? "다시 보기" : "이야기 시작", MenuKit.Kind.Primary, new Vector2(col2 + colW, 36 + sh / 2), new Vector2(340, sh), () =>
            {
                if (!ready) return;
                StopRename(true);
                StoryFlow.Begin(storyChapter, own ? team : null);
                Destroy(gameObject);
            }, new Vector2(1, 0.5f), 24);
            MenuKit.SetEnabled(start, ready);
            float deckBot = 36 + sh + 44, deckTop = segY - segH / 2f - 14f;
            var deck = MenuKit.Scroll("StoryDeck", panel, new Vector2(col2, deckBot), new Vector2(colW, deckTop - deckBot), out var kbody);
            MenuKit.FinishScroll(deck, MenuKit.Block(kbody, deckText, MenuKit.Caption, MenuKit.Text, 0, 0, colW - 24) + 10);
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
