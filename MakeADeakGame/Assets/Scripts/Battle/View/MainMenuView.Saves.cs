using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TS = SteamPunkCard.Battle.View.UIKit.TypeStyle;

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
            // 2026-12-13 HIG 글자 크기: 터치는 본문 36 · 꼬리표 30 (컴퓨터 20 · 16), [도전 시작]은 높이 104.
            // 글자가 커진 만큼 도전 파티 줄은 두 줄까지, 세이브 줄은 세 줄 (156), 목록은 좁히고 내용 칸을 넓힘
            bool touch = MobileUI.Active;
            float bot = Bot, sbH = touch ? 104f : 48f, lineY = CodexTop - sbH / 2f, startW = touch ? 600f : 400f;
            string teamText = $"<b>도전 파티 {challengePick.Count}/{PartyBook.PartySize}</b>   {team}";
            if (touch) MenuKit.Label(root, teamText, UIKit.Pt(TS.Caption1), MenuKit.Text, new Vector2(rx, lineY), new Vector2(EdgeR - startW - 20 - rx, sbH));
            else MenuKit.Fit(MenuKit.Label(root, teamText, MenuKit.Body, MenuKit.Text, new Vector2(rx, lineY), new Vector2(1000, 30)));
            // 2026-12-01: 바로 전투로 가지 않고 스테이지 고르기 화면으로 (MainMenuView.Challenge.cs, 스테이지 13개)
            var startBtn = MenuKit.IconButton(root, Glyph.Swords, "도전 시작 · 스테이지 고르기", MenuKit.Kind.Primary, new Vector2(EdgeR, lineY), new Vector2(startW, sbH), () =>
            {
                if (challengePick.Count == 0) return;
                GoOrBack(Page.Challenge, Page.Challenge);
            }, new Vector2(1, 0.5f), UIKit.FontSize(MenuKit.Body, TS.Caption1));
            MenuKit.SetEnabled(startBtn, challengePick.Count > 0);

            var mine = Enumerable.Range(0, saves.Count).Where(i => saves[i].charId == ch.Id).Reverse().ToList(); // 이 전투원의 세이브, 최근 것이 위
            if (mine.Count == 0)
            {
                TouchType.Sans(MenuKit.Label(root, $"{ch.Name}의 세이브 데이터가 아직 없어요.\n여정이 끝날 때 남길 전투원으로 고르면 여기에 기록돼요.\n<color={MenuKit.Text3Hex}>영혼석은 30층을 모두 돌파한 여정에서만 생겨요 (남기지 않은 전투원 1명당 1개).</color>",
                    UIKit.FontSize(MenuKit.Body, TS.Footnote), MenuKit.Text2, new Vector2(rx + 4, lineY - sbH / 2f - 30f), new Vector2(EdgeR - rx - 40, touch ? 220 : 100), TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0, 1)));
                return;
            }
            if (!mine.Contains(saveSel)) saveSel = mine[0];

            // 왼쪽: 이 전투원의 세이브 목록
            const float gap = 10f;
            // 2026-12-13 반응형: 터치는 내용 칸(폭의 42%, 640 ~ 880)을 뺀 나머지가 목록, 목록이 넓으면 (긴 화면) 두 열
            float viewW = touch ? EdgeR - rx - 20f - Mathf.Clamp((EdgeR - rx) * 0.42f, 640f, 880f) : 780f;
            int cols = touch ? Mathf.Max(1, Mathf.FloorToInt((viewW - 18f + gap) / (520f + gap))) : 1;
            float tileW = (viewW - 18f - (cols - 1) * gap) / cols;
            float tileH = touch ? 156f : 92f, viewH = lineY - sbH / 2f - 14f - bot;
            int bodyF = UIKit.FontSize(MenuKit.Body, TS.Footnote), capF = UIKit.FontSize(MenuKit.Caption, TS.Caption2);
            var scroll = MenuKit.Scroll("Saves", root, new Vector2(rx, bot), new Vector2(viewW, viewH), out var body);
            for (int k = 0; k < mine.Count; k++)
            {
                int idx = mine[k];
                var s = saves[idx];
                bool on = idx == saveSel;
                var tile = MenuKit.Row(body, "Save", (k % cols) * (tileW + gap), (k / cols) * (tileH + gap), new Vector2(tileW, tileH), on, () => { saveSel = idx; saveDeleteArmed = false; Rebuild(); }, "세이브 줄", MenuKit.Surface);
                string mark = challengePick.Contains(idx) ? $"  <color={MenuKit.AccentHex}>도전 파티</color>" : "";
                string when = $"{s.date}" + (string.IsNullOrEmpty(s.partyName) ? "" : $" · {MenuKit.Escape(s.partyName)}") + (s.cleared ? $"  <color={MenuKit.AccentHex}>완주</color>" : "");
                if (touch)
                {
                    // 요약("이름 · 어디까지 · 카드 n장 · 장비 n개 · 강화 n종")은 36으로 한 줄에 안 들어감 → "카드" 앞에서 두 줄로 나눔 (내용은 같음)
                    string sum = s.Summary();
                    int cut = sum.IndexOf(" · 카드 ");
                    string head = cut > 0 ? sum.Substring(0, cut) : sum, rest = cut > 0 ? sum.Substring(cut + 3) : "";
                    MenuKit.Fit(TouchType.Sans(MenuKit.Label(tile.transform, head + mark, bodyF, MenuKit.Text, new Vector2(30, tileH / 2 + 46), new Vector2(tileW - 42, 46), TextAnchor.MiddleLeft, FontStyle.Bold)), capF);
                    MenuKit.Fit(MenuKit.Label(tile.transform, rest, capF, MenuKit.Text2, new Vector2(30, tileH / 2), new Vector2(tileW - 42, 38)), capF);
                    MenuKit.Label(tile.transform, when, capF, MenuKit.Text2, new Vector2(30, tileH / 2 - 40), new Vector2(tileW - 42, 38));
                    continue;
                }
                MenuKit.Fit(MenuKit.Label(tile.transform, s.Summary() + mark, 20, MenuKit.Text, new Vector2(30, tileH / 2 + 15), new Vector2(tileW - 42, 28), TextAnchor.MiddleLeft, FontStyle.Bold));
                MenuKit.Label(tile.transform, when, MenuKit.Caption, MenuKit.Text2, new Vector2(30, tileH / 2 - 18), new Vector2(tileW - 42, 24));
            }
            MenuKit.FinishScroll(scroll, (mine.Count + cols - 1) / cols * (tileH + gap), saveScroll);
            scroll.onValueChanged.AddListener(_ => saveScroll = body.anchoredPosition.y);

            // 오른쪽: 고른 세이브의 덱
            var sel = saves[saveSel];
            float px = rx + viewW + (touch ? 20f : 40f), pw = EdgeR - px;
            var panel = MenuKit.Panel(root, new Vector2(px, bot), new Vector2(pw, viewH), null, "세이브 내용");
            float y = 30f, w = pw - 80f;
            string header = $"{sel.date}  <color={MenuKit.Text2Hex}>최대 체력 {sel.maxHp}</color>";
            if (!touch)
            {
                var info = UIKit.Rect("Info", panel);
                UIKit.Stretch(info);
                y += MenuKit.Block(info, header, MenuKit.Body, MenuKit.Text, 40, y, w, FontStyle.Bold) + 14;
            }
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
            float abH = touch ? 104f : 60f;
            string rule = $"도전: 3웨이브 스테이지 {ChallengeRun.StageCount}개 (클리어 {ChallengeStore.ClearedCount}) · 적은 여정 끝의 {ChallengeRun.Power:0.#}배";
            if (touch)
            {
                // 터치: 칸이 낮아서 날짜 · 카드 · 장비 · 도전 안내를 한 스크롤 칸에 차례로 쌓음 (버튼 두 개만 아래에 고정)
                float textBot = 30f + abH + 16f;
                var text = MenuKit.Scroll("SaveText", panel, new Vector2(40, textBot), new Vector2(w, viewH - textBot - 24f), out var tbody);
                float ty = 0f;
                ty += MenuKit.Block(tbody, header, bodyF, MenuKit.Text, 0, ty, w - 24, FontStyle.Bold) + 14;
                ty += MenuKit.Block(tbody, lines.ToString().TrimEnd(), bodyF, MenuKit.Text, 0, ty, w - 24) + 20;
                ty += MenuKit.Block(tbody, rule, capF, MenuKit.Text3, 0, ty, w - 24);
                MenuKit.FinishScroll(text, ty + 10);
            }
            else
            {
                float textBot = 30f + abH + 44f;
                var text = MenuKit.Scroll("SaveText", panel, new Vector2(40, textBot), new Vector2(w, viewH - textBot - y), out var tbody);
                MenuKit.FinishScroll(text, MenuKit.Block(tbody, lines.ToString(), MenuKit.Body, MenuKit.Text, 0, 0, w - 24) + 10);
                MenuKit.Fit(MenuKit.Label(panel, rule, MenuKit.Caption, MenuKit.Text3, new Vector2(40, 30 + abH + 22), new Vector2(w, 24), TextAnchor.MiddleLeft, FontStyle.Normal));
            }

            bool inTeam = challengePick.Contains(saveSel);
            bool sameChar = !inTeam && challengePick.Any(i => saves[i].charId == sel.charId);
            bool full = !inTeam && challengePick.Count >= PartyBook.PartySize;
            // 버튼 글자: 터치는 30부터 (TouchGrow가 칸이 허락하면 44까지 키움). 두 버튼이 칸 폭을 나눠 씀
            int btnF = UIKit.FontSize(MenuKit.Body, TS.Caption2);
            float delW = touch ? (w - 16f) * 0.46f : 236f, teamW = touch ? w - delW - 16f : 270f;
            var teamBtn = MenuKit.Button(panel, inTeam ? "도전 파티에서 빼기" : sameChar ? "이 전투원은 이미 있어요" : full ? "도전 파티가 꽉 찼어요" : "도전 파티에 넣기",
                MenuKit.Kind.Secondary, new Vector2(w + 40, 30 + abH / 2), new Vector2(teamW, abH), () =>
                {
                    if (challengePick.Contains(saveSel)) challengePick.Remove(saveSel);
                    else if (!sameChar && !full) challengePick.Add(saveSel);
                    Rebuild();
                }, new Vector2(1, 0.5f), btnF);
            if (!inTeam && !sameChar && !full) SteamKit.LineColor(teamBtn, MenuKit.Accent); // 지금 누를 것: 밝은 황동 선 (황동판 버튼은 위의 [도전] 하나)
            MenuKit.SetEnabled(teamBtn, inTeam || (!sameChar && !full));
            MenuKit.Button(panel, saveDeleteArmed ? "한 번 더 누르면 삭제" : "이 세이브 지우기", MenuKit.Kind.Destructive, new Vector2(40, 30 + abH / 2), new Vector2(delW, abH), fontSize: btnF, onClick: () =>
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
