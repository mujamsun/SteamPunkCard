using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TS = SteamPunkCard.Battle.View.UIKit.TypeStyle;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 세이브 데이터 도전 · 스테이지 고르기 (2026-12-01 사용자 요청: 3연전 → 3웨이브 스테이지 13개).
    /// 2026-12-15 사용자 요청: 로비에서 바로 들어오는 독립 화면. 도전 파티는 이 화면의 [도전 파티 고르기] 창에서 모든 세이브 중에 고름
    /// (예전에는 전투원 보기의 [세이브 데이터] 탭에서 골라 넘어왔음).
    /// 왼쪽: 스테이지 13개 (순서대로 열림, 깬 기록은 ChallengeStore) · 오른쪽: 고른 스테이지의 웨이브별 적과 [도전 시작].
    /// 스테이지 하나 = 3웨이브 전투 하나이고, 세이브 데이터는 바뀌지 않으며 보상은 없음
    /// </summary>
    public partial class MainMenuView
    {
        int challengeStage = -1;       // 보고 있는 스테이지 (0부터. -1 = 아직 안 고름 → 다음에 깰 스테이지)
        float challengeDetailScroll, challengePickScroll;
        /// <summary>창에서 고른 것이 바뀌어서 창을 닫을 때 뒤 화면도 다시 그려야 함 (Esc로 닫을 때)</summary>
        bool sheetDirty;

        /// <summary>도전 파티로 고른 세이브 (전체 세이브 목록 번호, 고른 순서. 첫 번째가 리더). 2026-11-30.
        /// 2026-12-01: static으로 (도전 전투를 하고 스테이지 고르기 화면으로 돌아와도 같은 파티가 남아 있게. 게임을 끄면 사라짐).
        /// 스토리의 [내 세이브 파티]도 같은 파티를 씀</summary>
        static readonly List<int> challengePick = new List<int>();

        void BuildChallenge(RectTransform root)
        {
            float L = EdgeL, R = EdgeR;
            MenuKit.NavBar(root, "세이브 데이터 도전", Back, L);
            var saves = SaveStore.Load().saves;
            challengePick.RemoveAll(i => i < 0 || i >= saves.Count);
            var team = challengePick.Select(i => saves[i]).ToList();
            int S = ChallengeRun.StageCount;
            if (challengeStage < 0 || challengeStage >= S) challengeStage = ChallengeStore.NextStage;

            // 위: 도전 파티 · 진행
            string names = team.Count == 0 ? $"<color={MenuKit.WarnHex}>비어 있어요 · [도전 파티 고르기]에서 세이브를 골라 주세요</color>"
                : string.Join("  ", team.Select((s, k) => (k == 0 ? $"<color={MenuKit.AccentHex}>★</color>" : "") + (CardLibrary.Character(s.charId)?.Name ?? s.charId)));
            // 2026-12-13 HIG 글자 크기: 터치는 본문 36 · 꼬리표 30 · 제목 55 (컴퓨터 20 · 16 · 34). 목록은 줄을 높여 이름과 상태를 두 줄로,
            // 오른쪽 칸은 머리 세 줄의 간격을 벌리고 [도전 시작]을 높이 122로
            bool touch = MobileUI.Active;
            int bodyF = UIKit.FontSize(MenuKit.Body, TS.Footnote), capF = UIKit.FontSize(MenuKit.Caption, TS.Caption2), headF = UIKit.FontSize(MenuKit.Headline, TS.Subhead);
            MenuKit.Fit(TouchType.Sans(MenuKit.Label(root, $"<b>도전 파티 {team.Count}/{PartyBook.PartySize}</b>   {names}", bodyF, MenuKit.Text, new Vector2(L + 4, touch ? 932 : 930), new Vector2(touch ? R - L - 8 : 1300, touch ? 44 : 30))), capF);
            float pickW = touch ? 440f : 280f;
            TouchType.Sans(MenuKit.Label(root, $"<color={MenuKit.AccentHex}><b>클리어 {ChallengeStore.ClearedCount}/{S}</b></color>", headF, MenuKit.Text,
                new Vector2(R - pickW - 20, MenuKit.NavY), new Vector2(300, touch ? 56 : 34), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f)));
            var pickBtn = MenuKit.IconButton(root, Glyph.Group, "도전 파티 고르기", MenuKit.Kind.Secondary, new Vector2(R, MenuKit.NavY), new Vector2(pickW, MenuKit.BarH),
                OpenChallengePartySheet, new Vector2(1, 0.5f), UIKit.FontSize(MenuKit.Body, TS.Caption1));
            if (team.Count == 0) SteamKit.LineColor(pickBtn, MenuKit.Accent); // 지금 누를 것: 밝은 황동 선

            // 왼쪽: 스테이지 목록
            // 2026-12-13 반응형: 터치는 화면 폭을 목록(30%, 540 ~ 820)과 소개가 나눠 다 씀
            float bot = Bot, lw = touch ? Mathf.Clamp((R - L) * 0.30f, 540f, 820f) : 600f, lh = 904f - bot;
            const float rowGap = 6f;
            float rowH = touch ? 122f : 56f;
            MenuKit.Panel(root, new Vector2(L, bot), new Vector2(lw, lh), null, "스테이지 목록");
            var list = MenuKit.Scroll("Stages", root, new Vector2(L + 8, bot + 8), new Vector2(lw - 16, lh - 16), out var lbody);
            for (int i = 0; i < S; i++)
            {
                int stage = i;
                bool on = i == challengeStage, done = ChallengeStore.IsCleared(i), open = ChallengeStore.IsUnlocked(i);
                var row = MenuKit.Row(lbody, "Stage_" + (i + 1), 0, i * (rowH + rowGap), new Vector2(lw - 30, rowH), on, () => { challengeStage = stage; challengeDetailScroll = 0f; Rebuild(); }, "스테이지 줄", new Color(0, 0, 0, 0));
                TouchType.Sans(MenuKit.Label(row.transform, $"{i + 1}", headF, open ? MenuKit.Text2 : MenuKit.Text3, new Vector2(28, rowH / 2), new Vector2(touch ? 60 : 50, touch ? 56 : 30), TextAnchor.MiddleLeft, FontStyle.Bold));
                // 터치: 이름은 윗줄 (줄 폭 전부), 상태는 아랫줄 오른쪽 (컴퓨터는 한 줄에 나란히)
                MenuKit.Fit(TouchType.Sans(MenuKit.Label(row.transform, Encounters.Challenge(i).Name, bodyF, open ? MenuKit.Text : MenuKit.Text3,
                    new Vector2(touch ? 96 : 84, rowH / 2 + (touch ? 24 : 0)), new Vector2(touch ? lw - 30 - 96 - 22 : 270, touch ? 46 : 28), TextAnchor.MiddleLeft, FontStyle.Bold)), capF);
                float best = ChallengeStore.BestSeconds(i);
                string state = done ? "<color=#7CFF9B>✔ 클리어</color>" + (best > 0f ? $"  <color={MenuKit.Text2Hex}>{(int)best / 60:00}:{(int)best % 60:00}</color>" : "")
                    : open ? $"<color={MenuKit.AccentHex}>도전 가능</color>" : "잠김";
                MenuKit.Label(row.transform, state, capF, MenuKit.Text3, new Vector2(lw - 30 - 22, rowH / 2 - (touch ? 26 : 0)), new Vector2(touch ? 400 : 200, touch ? 38 : 24), TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(1, 0.5f));
            }
            MenuKit.FinishScroll(list, S * (rowH + rowGap));

            // 오른쪽: 고른 스테이지
            float px = touch ? L + lw + 20f : 700f, pw = touch ? R - px : 1160f, ph = lh;
            var panel = MenuKit.Panel(root, new Vector2(px, bot), new Vector2(pw, ph), null, "스테이지 소개");
            var enc = Encounters.Challenge(challengeStage);
            var waves = Enumerable.Range(0, enc.WaveCount).Select(w => enc.WaveUnits(w)).ToList();
            var all = waves.SelectMany(w => w).ToList();
            float ruleY = touch ? ph - 196f : ph - 152f; // 머리 세 줄 아래의 가는 선
            MenuKit.Label(panel, $"STAGE {challengeStage + 1} / {S}", capF, MenuKit.Accent, new Vector2(40, ph - (touch ? 44 : 40)), new Vector2(400, touch ? 38 : 22), TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Label(panel, enc.Name, UIKit.FontSize(MenuKit.Title, TS.Title3), MenuKit.Text, new Vector2(40, ph - (touch ? 100 : 82)), new Vector2(760, touch ? 66 : 50), TextAnchor.MiddleLeft, FontStyle.Bold)
                .font = UIKit.TitleFont; // 칸 제목은 터치(55)에서도 명조 (MenuKit은 터치에서 61 이상만 명조로 봄)
            var encLine = TouchType.Sans(MenuKit.Label(panel, $"{enc.Kind} 전투 · {enc.WaveCount}웨이브 · 적 {all.Count}기 (정예 {all.Count(u => u.IsElite)} · 기믹 {all.Count(u => u.Gimmick != Gimmick.None)} · 보스 {all.Count(u => u.IsBoss)})",
                bodyF, MenuKit.Text2, new Vector2(40, ph - (touch ? 160 : 126)), new Vector2(pw - 80, touch ? 46 : 28)));
            if (touch) MenuKit.Fit(encLine, capF);
            var rule = UIKit.Img("Rule", panel, null, MenuKit.LineDim);
            UIKit.Place(rule.rectTransform, new Vector2(40, ruleY), new Vector2(pw - 80, 2), Vector2.zero);

            var sb = new StringBuilder();
            for (int w = 0; w < waves.Count; w++)
            {
                if (w > 0) sb.AppendLine();
                sb.AppendLine($"<color={MenuKit.AccentHex}><b>WAVE {w + 1}</b></color>  <color={MenuKit.Text2Hex}>{waves[w].Count}기</color>");
                foreach (var g in waves[w].GroupBy(u => (ChallengeBaseName(u.Name), u.MaxHp, u.Gimmick)))
                    sb.AppendLine(ChallengeUnitLine(g.First(), g.Key.Item1, g.Count()));
            }
            // 터치: 규칙 글은 30으로 두 줄 (칸 높이 76), 그 위가 스크롤 칸
            float sh = touch ? 122f : 72f, ruleH = touch ? 76f : 24f, detailBottom = touch ? 36f + sh + 12f + ruleH + 14f : 36f + sh + 56f;
            var detail = MenuKit.Scroll("StageDetail", panel, new Vector2(40, detailBottom), new Vector2(pw - 80, ruleY - 14 - detailBottom), out var dbody);
            MenuKit.FinishScroll(detail, MenuKit.Block(dbody, sb.ToString(), bodyF, MenuKit.Text, 0, 0, pw - 80 - 24) + 10, challengeDetailScroll);
            detail.onValueChanged.AddListener(_ => challengeDetailScroll = dbody.anchoredPosition.y);

            // 아래: 규칙 한 줄 + 시작
            MenuKit.Label(panel, $"모든 적의 체력 · 공격력은 여정 끝({ChallengeRun.Depth + 1}층)의 {ChallengeRun.Power:0.#}배 · 스테이지마다 최대 체력으로 시작 · 세이브 데이터는 그대로 · 보상 없음",
                capF, MenuKit.Text3, new Vector2(40, touch ? 36 + sh + 12 + ruleH / 2 : 36 + sh + 26), new Vector2(pw - 80, ruleH));
            bool unlocked = ChallengeStore.IsUnlocked(challengeStage);
            string why = team.Count == 0 ? "도전 파티를 먼저 골라 주세요" : !unlocked ? $"스테이지 {challengeStage}을(를) 먼저 깨면 열려요"
                : ChallengeStore.IsCleared(challengeStage) ? "이미 깬 스테이지예요 · 다시 도전할 수 있어요" : "";
            // 터치: 이유 글은 버튼 왼쪽 칸에서 두 줄까지 (36)
            float startW = touch ? Mathf.Clamp(pw * 0.36f, 400f, 640f) : 340f;
            TouchType.Sans(MenuKit.Label(panel, why, bodyF, team.Count == 0 || !unlocked ? MenuKit.Warn : MenuKit.Text2, new Vector2(pw - 40 - startW - 20, 36 + sh / 2),
                new Vector2(touch ? pw - 80 - startW - 20 : 620, touch ? sh : 30), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f)));
            var start = MenuKit.IconButton(panel, Glyph.Swords, "도전 시작", MenuKit.Kind.Primary, new Vector2(pw - 40, 36 + sh / 2), new Vector2(startW, sh), () =>
            {
                if (team.Count == 0 || !ChallengeStore.IsUnlocked(challengeStage)) return;
                StopRename(true);
                BattleView.StartRun(RunState.FromSaves(team, challengeStage));
                Destroy(gameObject);
            }, new Vector2(1, 0.5f), UIKit.FontSize(24, TS.Body));
            MenuKit.SetEnabled(start, team.Count > 0 && unlocked);
        }

        /// <summary>
        /// 도전 파티 고르기 창 (2026-12-15): 모든 세이브를 전투원별로 묶어 보여 주고, 누르면 넣기 · 빼기.
        /// 최대 4개 · 전투원마다 1개 (같은 전투원의 다른 세이브를 누르면 그 자리를 바꿈) · 처음 고른 세이브가 리더.
        /// 세이브 데이터 도전과 스토리의 [내 세이브 파티]가 같이 씀
        /// </summary>
        public void OpenChallengePartySheet()
        {
            float keep = challengePickScroll;
            CloseSheet();
            challengePickScroll = keep;
            var saves = SaveStore.Load().saves;
            challengePick.RemoveAll(i => i < 0 || i >= saves.Count);
            bool touch = MobileUI.Active;
            int bodyF = UIKit.FontSize(MenuKit.Body, TS.Footnote), capF = UIKit.FontSize(MenuKit.Caption, TS.Caption2);
            // 터치: 창은 화면 폭의 82% (1500 ~ 2300), 1700 이상이면 줄을 두 열로. 컴퓨터는 1240 × 900 · 두 열
            float w = MobileUI.PanelW(1240f, 0.82f, 1500f, 2300f), h = touch ? 1000f : 900f;
            int cols = !touch || w >= 1700f ? 2 : 1;
            void Close() { CloseSheet(); Rebuild(); }
            var panel = MenuKit.Sheet(modalLayer, "도전 파티 고르기", new Vector2(w, h), Close, out sheet, "도전 파티 창");
            sheetDirty = false;

            // 위: 지금 파티 · [비우기]
            float lineY = h - (touch ? 150f : 118f), clearW = touch ? 260f : 160f, clearH = touch ? 98f : 48f;
            string team = challengePick.Count == 0 ? $"<color={MenuKit.Text3Hex}>아래에서 세이브를 눌러 넣어요 · 최대 {PartyBook.PartySize}개 · 전투원마다 1개 · 처음 고른 세이브가 리더</color>"
                : string.Join("   ", challengePick.Select((i, k) => (k == 0 ? $"<color={MenuKit.AccentHex}>★</color>" : "") + (CardLibrary.Character(saves[i].charId)?.Name ?? saves[i].charId)));
            MenuKit.Fit(TouchType.Sans(MenuKit.Label(panel, $"<b>도전 파티 {challengePick.Count}/{PartyBook.PartySize}</b>   {team}", bodyF, MenuKit.Text,
                new Vector2(40, lineY), new Vector2(w - 80 - clearW - 20, touch ? 90 : 34))), capF);
            var clear = MenuKit.Button(panel, "비우기", MenuKit.Kind.Secondary, new Vector2(w - 40, lineY), new Vector2(clearW, clearH), () =>
            {
                challengePick.Clear();
                OpenChallengePartySheet();
                sheetDirty = true;
            }, new Vector2(1, 0.5f), UIKit.FontSize(MenuKit.Body, TS.Caption1));
            MenuKit.SetEnabled(clear, challengePick.Count > 0);

            // 아래: [완료]
            float doneH = touch ? 122f : 60f, doneW = touch ? 440f : 280f;
            MenuKit.IconButton(panel, Glyph.Check, "완료", MenuKit.Kind.Primary, new Vector2(w - 40, 30 + doneH / 2), new Vector2(doneW, doneH), Close, new Vector2(1, 0.5f),
                UIKit.FontSize(22, TS.Body));
            MenuKit.Label(panel, "같은 전투원의 다른 세이브를 누르면 그 자리를 바꿔요. 세이브 데이터는 도전해도 바뀌지 않아요.", capF, MenuKit.Text3,
                new Vector2(40, 30 + doneH / 2), new Vector2(w - 80 - doneW - 20, doneH));

            // 가운데: 세이브 목록 (전투원별 묶음)
            float listBot = 30f + doneH + 20f, listTop = lineY - (touch ? 60f : 30f);
            if (saves.Count == 0)
            {
                MenuKit.Label(panel, "세이브 데이터가 아직 없어요.\n여정이 끝날 때 남길 전투원으로 고르면 기록되고, 여기서 도전 파티로 고를 수 있어요.", bodyF, MenuKit.Text2,
                    new Vector2(w / 2, (listBot + listTop) / 2), new Vector2(w - 120, touch ? 200 : 100), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                return;
            }
            float tagW = touch ? 250f : 150f;
            var scroll = MenuKit.Scroll("PickSaves", panel, new Vector2(30, listBot), new Vector2(w - 60, listTop - listBot), out var body);
            float listH = SaveList(body, saves, w - 60 - 18, cols, i => challengePick.Contains(i), i =>
            {
                int at = challengePick.IndexOf(i);
                int same = challengePick.FindIndex(j => saves[j].charId == saves[i].charId);
                if (at >= 0) challengePick.RemoveAt(at);                         // 이미 넣은 세이브: 빼기
                else if (same >= 0) challengePick[same] = i;                     // 같은 전투원의 다른 세이브: 그 자리를 바꿈
                else if (challengePick.Count < PartyBook.PartySize) challengePick.Add(i);
                else return;                                                     // 꽉 참
                OpenChallengePartySheet();
                sheetDirty = true;
            }, (row, i, size) =>
            {
                int at = challengePick.IndexOf(i);
                bool other = at < 0 && challengePick.Any(j => saves[j].charId == saves[i].charId);
                bool full = at < 0 && !other && challengePick.Count >= PartyBook.PartySize;
                // 줄의 아래 줄 오른쪽 (날짜 옆): 몇 번째인지 · 누르면 어떻게 되는지
                string tag = at == 0 ? $"<color={MenuKit.AccentHex}><b>✔ ★ 리더</b></color>" : at > 0 ? $"<color={MenuKit.AccentHex}><b>✔ {at + 1}번째</b></color>"
                    : other ? $"<color={MenuKit.Text3Hex}>눌러서 바꾸기</color>" : full ? $"<color={MenuKit.Text3Hex}>꽉 찼어요</color>" : "";
                TouchType.Sans(MenuKit.Label(row, tag, capF, MenuKit.Text2, new Vector2(size.x - 20, size.y / 2 - (touch ? 42 : 18)), new Vector2(tagW, touch ? 38 : 24),
                    TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f)));
            }, tagW);
            MenuKit.FinishScroll(scroll, listH, challengePickScroll);
            scroll.onValueChanged.AddListener(_ => challengePickScroll = body.anchoredPosition.y);
        }

        /// <summary>"정찰 드론 A" → "정찰 드론" (같은 적을 한 줄로 묶어 보여 주려고)</summary>
        static string ChallengeBaseName(string name) =>
            name.Length > 2 && name[name.Length - 2] == ' ' && name[name.Length - 1] >= 'A' && name[name.Length - 1] <= 'Z' ? name.Substring(0, name.Length - 2) : name;

        /// <summary>스테이지 설명의 적 한 줄: 이름 ×수 · 체력 · 공격 (+ 광역 · 보스 규칙 · 기믹 설명). split = 광역을 다음 줄로 (좁은 칸에서 숫자만 떨어지지 않게)</summary>
        static string ChallengeUnitLine(Unit u, string name, int count, bool split = false)
        {
            int tagF = UIKit.FontSize(MenuKit.Caption, TS.Caption2); // 꼬리표: 터치 30 (컴퓨터 16)
            string label = u.IsBoss ? $"<color=#FF8A80><b>{name}</b></color> <size={tagF}><color={MenuKit.Text2Hex}>보스</color></size>"
                : u.IsElite ? $"<b>{name}</b> <size={tagF}><color={MenuKit.Text2Hex}>정예</color></size>"
                : u.Gimmick != Gimmick.None ? $"<color=#B9A6E8><b>{name}</b></color>" : name;
            string line = $"·  {label}{(count > 1 ? $" ×{count}" : "")}   <color={MenuKit.Text2Hex}>체력</color> {u.MaxHp}";
            if (u.Rules != null)
            {
                var r = u.Rules;
                line += $"   <color={MenuKit.Text2Hex}>광역</color> {string.Join(" / ", r.Pattern.Where(m => m.Kind == BossMoveKind.Aoe).Select(m => m.Damage.ToString()))}" +
                        $"\n      <color={MenuKit.Text2Hex}>받는 피해 {r.DamageTakenCut * 100f:0}% 감소 · 상태이상 면역 · 버프 차단 · 회복 · 보호막 {r.RestoreCut * 100f:0}% 감소 · 손패 코스트 +{r.HandCostUp} · 손패 소멸</color>";
                return line;
            }
            line += $"   <color={MenuKit.Text2Hex}>공격</color> {u.AttackDamage}";
            if (u.AoeEvery > 0) line += (split ? "\n      " : "   ") + $"<color={MenuKit.Text2Hex}>광역 (행동 {u.AoeEvery}번마다)</color> {u.AoeDamage}";
            if (u.Cpu != null)
                line += $"   <color={MenuKit.Text2Hex}>과부하 방출</color> {u.Cpu.OverloadDamage}" +
                        $"\n      <color={MenuKit.Text2Hex}>맞을 때마다 받는 피해 감소 +{u.Cpu.Step * 100f:0}%, 100%가 되면 손패의 가장 많은 색을 버리고 모든 아군에게 보호막 무시 피해</color>";
            if (u.Gimmick != Gimmick.None) line += $"\n      <color={MenuKit.Text2Hex}>{Encounters.GimmickDesc(u.Gimmick)}</color>";
            return line;
        }
    }
}
