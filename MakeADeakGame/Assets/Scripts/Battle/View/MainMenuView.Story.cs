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
                MenuKit.Body, MenuKit.Text2, new Vector2(MenuKit.Margin + 4, 932), new Vector2(1500, 30));

            // 왼쪽: 장 목록
            const float lw = 600f, lh = 840f, rowH = 100f, rowGap = 8f;
            Ornate.Tag(MenuKit.Panel(root, new Vector2(60, 60), new Vector2(lw, lh)), "story.list");
            var list = MenuKit.Scroll("Chapters", root, new Vector2(68, 68), new Vector2(lw - 16, lh - 16), out var lbody);
            for (int i = 0; i < N; i++)
            {
                int idx = i;
                var c = chapters[i];
                bool on = i == storyChapter, done = StoryStore.IsCleared(i), open = StoryStore.IsUnlocked(i);
                var row = UIKit.Img("Chapter_" + i, lbody, UIKit.RoundRectSmall, on ? MenuKit.Surface3 : new Color(0, 0, 0, 0), true);
                MenuKit.Top(row.rectTransform, 0, i * (rowH + rowGap), new Vector2(lw - 30, rowH));
                MenuKit.Clickable(row, () => { storyChapter = idx; storyDetailScroll = 0f; Rebuild(); });
                if (on) MenuKit.SelectionBar(row.transform);
                var focus = CardLibrary.Character(c.Focus);
                if (focus != null && open)
                    UIKit.Place(CharacterArt.Portrait(row.transform, focus, 64), new Vector2(58, rowH / 2), new Vector2(64, 64));
                else // 잠긴 장은 누가 나오는지도 가림
                {
                    var hidden = UIKit.Img("Hidden", row.transform, UIKit.Circle, MenuKit.Surface2);
                    UIKit.Place(hidden.rectTransform, new Vector2(58, rowH / 2), new Vector2(64, 64));
                    var q = UIKit.Label("Q", hidden.transform, "?", 30, MenuKit.Text3, TextAnchor.MiddleCenter, FontStyle.Bold);
                    UIKit.Stretch(q.rectTransform);
                }
                MenuKit.Label(row.transform, c.Label, MenuKit.Caption, open ? MenuKit.Accent : MenuKit.Text3, new Vector2(108, rowH / 2 + 22), new Vector2(200, 22), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Label(row.transform, open ? c.Title : "???", MenuKit.Headline, open ? MenuKit.Text : MenuKit.Text3, new Vector2(108, rowH / 2 - 8), new Vector2(300, 32), TextAnchor.MiddleLeft, FontStyle.Bold);
                string state = done ? "<color=#7CFF9B>✔ 완료</color>" : open ? $"<color={MenuKit.AccentHex}>진행 가능</color>" : "잠김";
                MenuKit.Label(row.transform, state, MenuKit.Caption, MenuKit.Text3, new Vector2(lw - 30 - 22, rowH / 2), new Vector2(160, 24), TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(1, 0.5f));
            }
            MenuKit.FinishScroll(list, N * (rowH + rowGap));

            // 오른쪽: 고른 장
            const float px = 700f, pw = 1160f, ph = 840f;
            var panel = Ornate.Tag(MenuKit.Panel(root, new Vector2(px, 60), new Vector2(pw, ph)), "story.detail");
            var chap = chapters[storyChapter];
            bool unlocked = StoryStore.IsUnlocked(storyChapter);
            MenuKit.Label(panel, chap.Label, MenuKit.Caption, MenuKit.Accent, new Vector2(40, ph - 40), new Vector2(400, 22), TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Label(panel, unlocked ? chap.Title : "???", MenuKit.Title, MenuKit.Text, new Vector2(40, ph - 82), new Vector2(760, 50), TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Label(panel, unlocked ? chap.Summary : "앞 장을 마치면 열려요.", MenuKit.Body, MenuKit.Text2, new Vector2(40, ph - 128), new Vector2(pw - 300, 30));
            var who = CardLibrary.Character(chap.Focus);
            if (who != null && unlocked)
            {
                UIKit.Place(CharacterArt.Portrait(panel, who, 96), new Vector2(pw - 88, ph - 78), new Vector2(96, 96));
                MenuKit.Label(panel, $"<color={MenuKit.Text3Hex}>이 장의 인물</color>\n<b>{who.Name}</b>", MenuKit.Caption, MenuKit.Text, new Vector2(pw - 150, ph - 78), new Vector2(160, 48),
                    TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            }

            // 전투: 웨이브별 적 (도전 스테이지 화면과 같은 표기)
            var enc = chap.BuildEncounter();
            var waves = Enumerable.Range(0, enc.WaveCount).Select(w => enc.WaveUnits(w)).ToList();
            var all = waves.SelectMany(w => w).ToList();
            MenuKit.Label(panel, $"<b>전투</b>   {enc.Name} · {enc.Kind} · {enc.WaveCount}웨이브 · 적 {all.Count}기", MenuKit.Body, MenuKit.Text,
                new Vector2(40, ph - 184), new Vector2(pw - 80, 28));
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
            const float detailBottom = 404f, detailTop = 208f; // 패널 아래에서 · 위에서
            var detail = MenuKit.Scroll("StoryDetail", panel, new Vector2(40, detailBottom), new Vector2(pw - 80, ph - detailTop - detailBottom), out var dbody);
            MenuKit.FinishScroll(detail, MenuKit.Block(dbody, sb.ToString(), MenuKit.Body, MenuKit.Text, 0, 0, pw - 80 - 24) + 10, storyDetailScroll);
            detail.onValueChanged.AddListener(_ => storyDetailScroll = dbody.anchoredPosition.y);

            // 덱 고르기
            MenuKit.Label(panel, "<b>덱</b>", MenuKit.Body, MenuKit.Text, new Vector2(40, 376), new Vector2(200, 28));
            MenuKit.Segmented(panel, new Vector2(40, 326), 220f, new[] { "렌탈덱", "내 세이브 파티" }, own ? 1 : 0, i =>
            {
                StoryStore.UseOwnDeck = i == 1;
                Rebuild();
            });
            if (own)
                MenuKit.Button(panel, "파티 고르기", MenuKit.Kind.Secondary, new Vector2(40 + 448 + 16, 326), new Vector2(190, MenuKit.ButtonH), () => Go(Page.Saves));
            string deckText;
            if (!own) deckText = RentalDeckText();
            else if (team.Count == 0)
                deckText = $"<color={MenuKit.WarnHex}>도전 파티가 비어 있어요.</color> [파티 고르기] → 전투원마다 [세이브 데이터] 탭에서 세이브를 [도전 파티에 넣기] (최대 4개 · 첫 번째가 리더)\n" +
                           $"<color={MenuKit.Text3Hex}>세이브 데이터 도전과 같은 파티를 써요. 세이브의 카드 · 강화 · 초강화 · 장비를 그대로 들고 가요.</color>";
            else
                deckText = string.Join("\n", team.Select((s, k) =>
                    $"<b>{(k == 0 ? $"<color={MenuKit.AccentHex}>★</color> " : "")}{CardLibrary.Character(s.charId)?.Name ?? s.charId}</b>  " +
                    $"<color={MenuKit.Text2Hex}>카드 {s.CardCount}장 · 강화 {s.epiphanies.Count(e => e.epiphany)}종 · 초강화 {s.epiphanies.Count(e => e.divine != 0)}종 · 장비 {s.equips.Count}개</color>"));
            var deck = MenuKit.Label(panel, deckText, MenuKit.Caption, MenuKit.Text, new Vector2(40, 282), new Vector2(pw - 80, 172), TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0, 1));
            deck.lineSpacing = 1.18f;

            // 아래: 시작
            bool ready = unlocked && (!own || team.Count > 0);
            string why = !unlocked ? $"{chapters[storyChapter - 1].Label}을(를) 먼저 마치면 열려요" : own && team.Count == 0 ? "도전 파티를 먼저 골라 주세요"
                : StoryStore.IsCleared(storyChapter) ? "이미 마친 장이에요 · 다시 볼 수 있어요" : "";
            MenuKit.Label(panel, why, MenuKit.Body, ready ? MenuKit.Text2 : MenuKit.Warn, new Vector2(pw - 40 - 340, 62), new Vector2(620, 30), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            var start = MenuKit.Button(panel, StoryStore.IsCleared(storyChapter) ? "다시 보기" : "이야기 시작", MenuKit.Kind.Primary, new Vector2(pw - 40, 62), new Vector2(320, 68), () =>
            {
                if (!ready) return;
                StopRename(true);
                StoryFlow.Begin(storyChapter, own ? team : null);
                Destroy(gameObject);
            }, new Vector2(1, 0.5f), 24);
            MenuKit.SetEnabled(start, ready);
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
