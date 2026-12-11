using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 세이브 데이터 도전 · 스테이지 고르기 (2026-12-01 사용자 요청: 3연전 → 3웨이브 스테이지 13개).
    /// 전투원 보기의 [세이브 데이터] 탭에서 짠 도전 파티(MainMenuView.Saves.cs)로 들어오는 화면.
    /// 왼쪽: 스테이지 13개 (순서대로 열림, 깬 기록은 ChallengeStore) · 오른쪽: 고른 스테이지의 웨이브별 적과 [도전 시작].
    /// 스테이지 하나 = 3웨이브 전투 하나이고, 세이브 데이터는 바뀌지 않으며 보상은 없음
    /// </summary>
    public partial class MainMenuView
    {
        int challengeStage = -1;       // 보고 있는 스테이지 (0부터. -1 = 아직 안 고름 → 다음에 깰 스테이지)
        float challengeDetailScroll;

        /// <summary>도전 화면 둘(세이브 탭 ↔ 스테이지 고르기)을 오갈 때 화면이 계속 쌓이지 않게: 바로 앞 화면이 가려는 화면이면 뒤로 감</summary>
        void GoOrBack(Page page, Page alias)
        {
            var prev = nav.Count >= 2 ? nav[nav.Count - 2] : Page.Hub;
            if (nav.Count >= 2 && (prev == page || prev == alias)) Back();
            else Go(page);
        }

        void BuildChallenge(RectTransform root)
        {
            MenuKit.NavBar(root, "세이브 데이터 도전", Back);
            var saves = SaveStore.Load().saves;
            challengePick.RemoveAll(i => i < 0 || i >= saves.Count);
            var team = challengePick.Select(i => saves[i]).ToList();
            int S = ChallengeRun.StageCount;
            if (challengeStage < 0 || challengeStage >= S) challengeStage = ChallengeStore.NextStage;

            // 위: 도전 파티 · 진행
            string names = team.Count == 0 ? $"<color={MenuKit.WarnHex}>비어 있어요 · [도전 파티 고르기]에서 세이브를 넣어 주세요</color>"
                : string.Join("  ", team.Select((s, k) => (k == 0 ? $"<color={MenuKit.AccentHex}>★</color>" : "") + (CardLibrary.Character(s.charId)?.Name ?? s.charId)));
            MenuKit.Fit(MenuKit.Label(root, $"<b>도전 파티 {team.Count}/{PartyBook.PartySize}</b>   {names}", MenuKit.Body, MenuKit.Text, new Vector2(MenuKit.Margin + 4, 930), new Vector2(1300, 30)));
            MenuKit.Label(root, $"<color={MenuKit.AccentHex}><b>클리어 {ChallengeStore.ClearedCount}/{S}</b></color>", MenuKit.Headline, MenuKit.Text,
                new Vector2(1560, MenuKit.NavY), new Vector2(300, 34), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            MenuKit.IconButton(root, Glyph.Group, "도전 파티 고르기", MenuKit.Kind.Secondary, new Vector2(1860, MenuKit.NavY), new Vector2(280, MenuKit.BarH),
                () => GoOrBack(Page.Saves, Page.Characters), new Vector2(1, 0.5f));

            // 왼쪽: 스테이지 목록
            const float lw = 600f, lh = 844f, rowGap = 6f;
            float rowH = MenuKit.H(56);
            MenuKit.Panel(root, new Vector2(60, 60), new Vector2(lw, lh), null, "스테이지 목록");
            var list = MenuKit.Scroll("Stages", root, new Vector2(68, 68), new Vector2(lw - 16, lh - 16), out var lbody);
            for (int i = 0; i < S; i++)
            {
                int stage = i;
                bool on = i == challengeStage, done = ChallengeStore.IsCleared(i), open = ChallengeStore.IsUnlocked(i);
                var row = MenuKit.Row(lbody, "Stage_" + (i + 1), 0, i * (rowH + rowGap), new Vector2(lw - 30, rowH), on, () => { challengeStage = stage; challengeDetailScroll = 0f; Rebuild(); }, "스테이지 줄", new Color(0, 0, 0, 0));
                MenuKit.Label(row.transform, $"{i + 1}", MenuKit.Headline, open ? MenuKit.Text2 : MenuKit.Text3, new Vector2(28, rowH / 2), new Vector2(50, 30), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Fit(MenuKit.Label(row.transform, Encounters.Challenge(i).Name, MenuKit.Body, open ? MenuKit.Text : MenuKit.Text3, new Vector2(84, rowH / 2), new Vector2(270, 28), TextAnchor.MiddleLeft, FontStyle.Bold));
                float best = ChallengeStore.BestSeconds(i);
                string state = done ? "<color=#7CFF9B>✔ 클리어</color>" + (best > 0f ? $"  <color={MenuKit.Text2Hex}>{(int)best / 60:00}:{(int)best % 60:00}</color>" : "")
                    : open ? $"<color={MenuKit.AccentHex}>도전 가능</color>" : "잠김";
                MenuKit.Label(row.transform, state, MenuKit.Caption, MenuKit.Text3, new Vector2(lw - 30 - 22, rowH / 2), new Vector2(200, 24), TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(1, 0.5f));
            }
            MenuKit.FinishScroll(list, S * (rowH + rowGap));

            // 오른쪽: 고른 스테이지
            const float px = 700f, pw = 1160f, ph = 844f;
            var panel = MenuKit.Panel(root, new Vector2(px, 60), new Vector2(pw, ph), null, "스테이지 소개");
            var enc = Encounters.Challenge(challengeStage);
            var waves = Enumerable.Range(0, enc.WaveCount).Select(w => enc.WaveUnits(w)).ToList();
            var all = waves.SelectMany(w => w).ToList();
            MenuKit.Label(panel, $"STAGE {challengeStage + 1} / {S}", MenuKit.Caption, MenuKit.Accent, new Vector2(40, ph - 40), new Vector2(400, 22), TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Label(panel, enc.Name, MenuKit.Title, MenuKit.Text, new Vector2(40, ph - 82), new Vector2(760, 50), TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Label(panel, $"{enc.Kind} 전투 · {enc.WaveCount}웨이브 · 적 {all.Count}기 (정예 {all.Count(u => u.IsElite)} · 기믹 {all.Count(u => u.Gimmick != Gimmick.None)} · 보스 {all.Count(u => u.IsBoss)})",
                MenuKit.Body, MenuKit.Text2, new Vector2(40, ph - 126), new Vector2(pw - 80, 28));
            var rule = UIKit.Img("Rule", panel, null, MenuKit.LineDim);
            UIKit.Place(rule.rectTransform, new Vector2(40, ph - 152), new Vector2(pw - 80, 2), Vector2.zero);

            var sb = new StringBuilder();
            for (int w = 0; w < waves.Count; w++)
            {
                if (w > 0) sb.AppendLine();
                sb.AppendLine($"<color={MenuKit.AccentHex}><b>WAVE {w + 1}</b></color>  <color={MenuKit.Text2Hex}>{waves[w].Count}기</color>");
                foreach (var g in waves[w].GroupBy(u => (ChallengeBaseName(u.Name), u.MaxHp, u.Gimmick)))
                    sb.AppendLine(ChallengeUnitLine(g.First(), g.Key.Item1, g.Count()));
            }
            float sh = MenuKit.H(72), detailBottom = 36f + sh + 56f;
            var detail = MenuKit.Scroll("StageDetail", panel, new Vector2(40, detailBottom), new Vector2(pw - 80, ph - 166 - detailBottom), out var dbody);
            MenuKit.FinishScroll(detail, MenuKit.Block(dbody, sb.ToString(), MenuKit.Body, MenuKit.Text, 0, 0, pw - 80 - 24) + 10, challengeDetailScroll);
            detail.onValueChanged.AddListener(_ => challengeDetailScroll = dbody.anchoredPosition.y);

            // 아래: 규칙 한 줄 + 시작
            MenuKit.Label(panel, $"모든 적의 체력 · 공격력은 여정 끝({ChallengeRun.Depth + 1}층)의 {ChallengeRun.Power:0.#}배 · 스테이지마다 최대 체력으로 시작 · 세이브 데이터는 그대로 · 보상 없음",
                MenuKit.Caption, MenuKit.Text3, new Vector2(40, 36 + sh + 26), new Vector2(pw - 80, 24));
            bool unlocked = ChallengeStore.IsUnlocked(challengeStage);
            string why = team.Count == 0 ? "도전 파티를 먼저 골라 주세요" : !unlocked ? $"스테이지 {challengeStage}을(를) 먼저 깨면 열려요"
                : ChallengeStore.IsCleared(challengeStage) ? "이미 깬 스테이지예요 · 다시 도전할 수 있어요" : "";
            MenuKit.Label(panel, why, MenuKit.Body, team.Count == 0 || !unlocked ? MenuKit.Warn : MenuKit.Text2, new Vector2(pw - 40 - 360, 36 + sh / 2), new Vector2(620, 30), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            var start = MenuKit.IconButton(panel, Glyph.Swords, "도전 시작", MenuKit.Kind.Primary, new Vector2(pw - 40, 36 + sh / 2), new Vector2(340, sh), () =>
            {
                if (team.Count == 0 || !ChallengeStore.IsUnlocked(challengeStage)) return;
                StopRename(true);
                BattleView.StartRun(RunState.FromSaves(team, challengeStage));
                Destroy(gameObject);
            }, new Vector2(1, 0.5f), 24);
            MenuKit.SetEnabled(start, team.Count > 0 && unlocked);
        }

        /// <summary>"정찰 드론 A" → "정찰 드론" (같은 적을 한 줄로 묶어 보여 주려고)</summary>
        static string ChallengeBaseName(string name) =>
            name.Length > 2 && name[name.Length - 2] == ' ' && name[name.Length - 1] >= 'A' && name[name.Length - 1] <= 'Z' ? name.Substring(0, name.Length - 2) : name;

        /// <summary>스테이지 설명의 적 한 줄: 이름 ×수 · 체력 · 공격 (+ 광역 · 보스 규칙 · 기믹 설명)</summary>
        static string ChallengeUnitLine(Unit u, string name, int count)
        {
            string label = u.IsBoss ? $"<color=#FF8A80><b>{name}</b></color> <size={MenuKit.Caption}><color={MenuKit.Text2Hex}>보스</color></size>"
                : u.IsElite ? $"<b>{name}</b> <size={MenuKit.Caption}><color={MenuKit.Text2Hex}>정예</color></size>"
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
            if (u.AoeEvery > 0) line += $"   <color={MenuKit.Text2Hex}>광역 (행동 {u.AoeEvery}번마다)</color> {u.AoeDamage}";
            if (u.Cpu != null)
                line += $"   <color={MenuKit.Text2Hex}>과부하 방출</color> {u.Cpu.OverloadDamage}" +
                        $"\n      <color={MenuKit.Text2Hex}>맞을 때마다 받는 피해 감소 +{u.Cpu.Step * 100f:0}%, 100%가 되면 손패의 가장 많은 색을 버리고 모든 아군에게 보호막 무시 피해</color>";
            if (u.Gimmick != Gimmick.None) line += $"\n      <color={MenuKit.Text2Hex}>{Encounters.GimmickDesc(u.Gimmick)}</color>";
            return line;
        }
    }
}
