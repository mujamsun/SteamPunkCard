using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 전투원 보기의 세 번째 탭 [세이브 데이터] (2026-11-30: 따로 있던 세이브 화면을 전투원 화면의 [소개 | 카드] 옆으로 옮김, 사용자 요청).
    /// 그 전투원의 세이브를 보고 지우고, 세이브 도전 스테이지 파티(최대 4개 · 전투원마다 1개 · 첫 번째가 리더)를 짜서 시작
    /// </summary>
    public partial class MainMenuView
    {
        int saveSel = -1;
        float saveScroll;
        bool saveDeleteArmed;
        /// <summary>도전 스테이지 파티로 고른 세이브 (전체 세이브 목록 번호, 고른 순서. 첫 번째가 리더). 2026-11-30.
        /// 2026-12-01: static으로 (도전 전투를 하고 스테이지 고르기 화면으로 돌아와도 같은 파티가 남아 있게. 게임을 끄면 사라짐)</summary>
        static readonly System.Collections.Generic.List<int> challengePick = new System.Collections.Generic.List<int>();

        void BuildCharacterSaves(RectTransform root, CharacterDef ch, float rx)
        {
            var book = SaveStore.Load();
            var saves = book.saves;
            challengePick.RemoveAll(i => i < 0 || i >= saves.Count);
            // 영혼석 표시는 전투원 보기의 세 탭 공통으로 옮김 (2026-12-01, BuildUnlockBar: 영혼석 · 다음 해금 비용 · 해금 버튼)

            // 위: 도전 스테이지 파티 (여러 전투원의 세이브를 섞어서 고름)
            string team = challengePick.Count == 0 ? $"<color={MenuKit.Text3Hex}>세이브를 골라 [도전 파티에 넣기] (최대 4개 · 전투원마다 1개 · 첫 번째가 리더)</color>"
                : string.Join("  ", challengePick.Select((i, k) => (k == 0 ? $"<color={MenuKit.AccentHex}>★</color>" : "") + (CardLibrary.Character(saves[i].charId)?.Name ?? saves[i].charId)));
            MenuKit.Label(root, $"<b>도전 파티 {challengePick.Count}/{PartyBook.PartySize}</b>   {team}", MenuKit.Body, MenuKit.Text,
                new Vector2(rx, 780), new Vector2(1120, 30));
            // 2026-12-01: 바로 전투로 가지 않고 스테이지 고르기 화면으로 (MainMenuView.Challenge.cs, 스테이지 13개)
            var startBtn = MenuKit.Button(root, "도전 시작 · 스테이지 고르기", MenuKit.Kind.Primary, new Vector2(1860, 780), new Vector2(300, 48), () =>
            {
                if (challengePick.Count == 0) return;
                GoOrBack(Page.Challenge, Page.Challenge);
            }, new Vector2(1, 0.5f));
            startBtn.interactable = challengePick.Count > 0;

            var mine = Enumerable.Range(0, saves.Count).Where(i => saves[i].charId == ch.Id).Reverse().ToList(); // 이 전투원의 세이브, 최근 것이 위
            if (mine.Count == 0)
            {
                MenuKit.Label(root, $"{ch.Name}의 세이브 데이터가 아직 없어요.\n여정이 끝날 때 남길 전투원으로 고르면 여기에 기록돼요.\n<color={MenuKit.Text3Hex}>영혼석은 30층을 모두 돌파한 여정에서만 생겨요 (남기지 않은 전투원 1명당 1개).</color>",
                    MenuKit.Body, MenuKit.Text2, new Vector2(rx + 4, 700), new Vector2(1380, 100), TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0, 1));
                return;
            }
            if (!mine.Contains(saveSel)) saveSel = mine[0];

            // 왼쪽: 이 전투원의 세이브 목록
            const float viewW = 780f, viewH = 680f, tileH = 92f, gap = 10f;
            var scroll = MenuKit.Scroll("Saves", root, new Vector2(rx, 60), new Vector2(viewW, viewH), out var body);
            for (int k = 0; k < mine.Count; k++)
            {
                int idx = mine[k];
                var s = saves[idx];
                bool on = idx == saveSel;
                var tile = UIKit.Img("Save", body, UIKit.RoundRectSmall, on ? MenuKit.Surface3 : MenuKit.Surface, true);
                MenuKit.Top(tile.rectTransform, 0, k * (tileH + gap), new Vector2(viewW - 18f, tileH));
                MenuKit.Clickable(tile, () => { saveSel = idx; saveDeleteArmed = false; Rebuild(); });
                if (on) MenuKit.SelectionBar(tile.transform);
                string mark = challengePick.Contains(idx) ? $"  <color={MenuKit.AccentHex}>도전 파티</color>" : "";
                MenuKit.Label(tile.transform, s.Summary() + mark, 20, MenuKit.Text, new Vector2(30, tileH / 2 + 15), new Vector2(viewW - 60, 28), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Label(tile.transform, $"{s.date}" + (string.IsNullOrEmpty(s.partyName) ? "" : $" · {MenuKit.Escape(s.partyName)}") + (s.cleared ? $"  <color={MenuKit.AccentHex}>완주</color>" : ""),
                    MenuKit.Caption, MenuKit.Text2, new Vector2(30, tileH / 2 - 18), new Vector2(viewW - 60, 24));
            }
            MenuKit.FinishScroll(scroll, mine.Count * (tileH + gap), saveScroll);
            scroll.onValueChanged.AddListener(_ => saveScroll = body.anchoredPosition.y);

            // 오른쪽: 고른 세이브의 덱
            var sel = saves[saveSel];
            const float px = 1260f, pw = 600f;
            var panel = Ornate.Tag(MenuKit.Panel(root, new Vector2(px, 60), new Vector2(pw, viewH)), "saves.detail");
            var info = UIKit.Rect("Info", panel);
            UIKit.Stretch(info);
            float y = 30f, w = pw - 80f;
            y += MenuKit.Block(info, $"{sel.date}  <color={MenuKit.Text2Hex}>최대 체력 {sel.maxHp}</color>", MenuKit.Body, MenuKit.Text, 40, y, w, FontStyle.Bold) + 14;
            var lines = new System.Text.StringBuilder();
            lines.AppendLine("<b>카드</b>");
            foreach (var card in sel.cards)
            {
                var def = ch.Card(card.id);
                var epi = sel.epiphanies.FirstOrDefault(e => e.id == card.id);
                string tag = epi == null ? "" : epi.divine != 0 ? $" <color=#FF8CF0>초강화</color>" : epi.epiphany ? " <color=#FFE08A>강화</color>" : "";
                lines.AppendLine($"· {def?.Name ?? card.id} ×{card.count}{tag}");
            }
            foreach (var g in sel.commons.GroupBy(x => x))
                lines.AppendLine($"· {CardLibrary.Common(g.Key)?.Name ?? g.Key} ×{g.Count()}  <color={MenuKit.Text2Hex}>공용</color>");
            lines.AppendLine();
            lines.AppendLine("<b>장비</b>");
            if (sel.equips.Count == 0) lines.AppendLine($"<color={MenuKit.Text2Hex}>없음</color>");
            foreach (var id in sel.equips) lines.AppendLine($"· {Equipment.Get(id)?.Name ?? id}");
            var text = MenuKit.Scroll("SaveText", panel, new Vector2(40, 140), new Vector2(w, viewH - 140 - y), out var tbody);
            MenuKit.FinishScroll(text, MenuKit.Block(tbody, lines.ToString(), MenuKit.Body, MenuKit.Text, 0, 0, w - 24) + 10);

            bool inTeam = challengePick.Contains(saveSel);
            bool sameChar = !inTeam && challengePick.Any(i => saves[i].charId == sel.charId);
            bool full = !inTeam && challengePick.Count >= PartyBook.PartySize;
            var teamBtn = MenuKit.Button(panel, inTeam ? "도전 파티에서 빼기" : sameChar ? "이 전투원은 이미 있어요" : full ? "도전 파티가 꽉 찼어요" : "도전 파티에 넣기",
                inTeam ? MenuKit.Kind.Secondary : MenuKit.Kind.Primary, new Vector2(w + 40, 56), new Vector2(260, MenuKit.ButtonH), () =>
                {
                    if (challengePick.Contains(saveSel)) challengePick.Remove(saveSel);
                    else if (!sameChar && !full) challengePick.Add(saveSel);
                    Rebuild();
                }, new Vector2(1, 0.5f));
            teamBtn.interactable = inTeam || (!sameChar && !full);
            MenuKit.Label(panel, $"도전: 3웨이브 스테이지 {ChallengeRun.StageCount}개 (클리어 {ChallengeStore.ClearedCount}) · 적은 여정 끝의 {ChallengeRun.Power:0.#}배",
                MenuKit.Caption, MenuKit.Text3, new Vector2(40, 108), new Vector2(w, 24), TextAnchor.MiddleLeft, FontStyle.Normal);
            MenuKit.Button(panel, saveDeleteArmed ? "한 번 더 누르면 삭제" : "이 세이브 지우기", MenuKit.Kind.Destructive, new Vector2(40, 56), new Vector2(240, MenuKit.ButtonH), () =>
            {
                if (!saveDeleteArmed) { saveDeleteArmed = true; Rebuild(); return; }
                saveDeleteArmed = false;
                var b = SaveStore.Load();
                int del = saveSel;
                if (del >= 0 && del < b.saves.Count) b.saves.RemoveAt(del);
                challengePick.Remove(del); // 지운 세이브는 도전 파티에서도 빠지고, 뒤 번호는 하나씩 당겨짐
                for (int k = 0; k < challengePick.Count; k++) if (challengePick[k] > del) challengePick[k]--;
                SaveStore.Save(b);
                saveSel = -1;
                Rebuild();
            });
        }
    }
}
