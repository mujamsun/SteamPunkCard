using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 스토리 모드 점검 (2026-12-02). UnityEngine에 의존하지 않음 (콘솔 시뮬레이션 `Sim.dll story`에서도 돎).
    /// 1) 렌탈덱이 사용자 지정대로 만들어지는지 (4명 · 카스틸 리더 · 장비 3개씩 · 강화할 수 있는 카드 12종 전부 초강화)
    /// 2) 연동 급지기가 구급 캡슐이 터진 것도 1장으로 세는지
    /// 3) 장마다 렌탈덱 오토 전투 (승률 · 전투 시간 · 남은 체력)
    /// </summary>
    public static class StoryCheck
    {
        public static int Run(int battles, Action<string> log)
        {
            int fails = 0;
            void Check(bool ok, string what) { if (!ok) { fails++; log("  실패: " + what); } }

            // 1) 렌탈덱
            var run = Story.CreateRun(0);
            Check(run.Party.Count == 4 && run.LeaderId == CardLibrary.Cast, $"파티 {run.Party.Count}명 · 리더 {run.LeaderId}");
            Check(run.Story != null && run.Story.Rental && run.SaveSettled, "렌탈 표시 · 세이브 정산 끔");
            int divine = 0;
            foreach (var ch in run.Party)
            {
                Check(run.EquipsOf(ch.Id).Count == Equipment.Slots, $"{ch.Name} 장비 {run.EquipsOf(ch.Id).Count}개");
                foreach (var d in ch.Cards)
                {
                    if (d.IsDerivative) continue;
                    Check(run.OwnedCount(d) == d.Copies, $"{d.Name} {run.OwnedCount(d)}/{d.Copies}장");
                    if (!d.CanEpiphany) continue;
                    var st = run.EpiState(d);
                    Check(st.Epiphany && st.Divine != DivineKind.None, $"{d.Name} 초강화 없음");
                    Check(d.ForcedDivine == DivineKind.None || d.ForcedDivine == st.Divine, $"{d.Name} 초강화 종류 {st.Divine} (이 카드는 {d.ForcedDivine}만)");
                    if (st.Divine != DivineKind.None) divine++;
                }
            }
            Check(divine == 12, $"초강화 카드 {divine}종 (12종이어야 함)");
            var b0 = Battle.CreatePrototype(1, Story.CreateRun(0));
            b0.Start();
            log($"렌탈덱: 덱 {b0.Deck.Count + b0.Hand.Count}장 · 초강화 {divine}종 · 최대 체력 {string.Join(" / ", b0.Allies.Select(a => a.Name + " " + a.MaxHp))}");
            Check(b0.Choices.Count == 0, "전투 시작에 고를 것이 남음 (초강화 선택 창)");

            // 2) 연동 급지기 + 구급 캡슐: 응급 준비 1장(1) + 캡슐 3개(3) = 4 → 1장 드로우
            {
                var r = RunState.FromIds(new[] { CardLibrary.Mari, CardLibrary.Cast }, CardLibrary.Cast);
                r.Owned = new Dictionary<string, int> { { "m_aid", 2 }, { "c_load", 2 } };
                r.Equip(r.Party[0], Equipment.Get("eq_linkfeed"));
                var b = Battle.CreatePrototype(3, r);
                b.Start();
                var capsule = CardLibrary.CapsuleCard;
                int before = b.Hand.Count;
                // 캡슐 4개를 뽑을 패 맨 위에 올려 1장 드로우: 캡슐이 이어서 터지고, 4번째에서 연동 급지기 1장 + 대신 뽑는 1장
                b.AddToDeck(r.Party[1].Card("c_load"), 12); // 뽑을 패가 마르지 않게
                b.AddToDeck(capsule, 4);
                var caps = b.Deck.Where(x => x.Def == capsule).ToList();
                foreach (var x in caps) { b.Deck.Remove(x); b.Deck.Insert(0, x); }
                int burst = 0;
                b.CardBurst += _ => burst++;
                b.Draw(1);
                Check(burst == 4, $"캡슐 {burst}개 터짐 (맨 위 4개가 이어서 터져야 함)");
                int gained = b.Hand.Count - before;
                Check(gained == 2, $"손패 +{gained}장 (캡슐 4개 → 대신 뽑은 1장 + 연동 급지기 1장 = 2장이어야 함)");
            }

            // 3) 장마다 렌탈덱 오토
            log("장\t적\t웨이브\t적 수\t승\t평균 초\t남은 체력%\t최대 초");
            for (int c = 0; c < Story.Chapters.Length; c++)
            {
                var chap = Story.Chapters[c];
                var enc = chap.BuildEncounter();
                int units = Enumerable.Range(0, enc.WaveCount).Sum(w => enc.WaveUnits(w).Count);
                Check(enc.WaveCount == chap.Waves.Length && units > 0, $"{chap.Label} 웨이브 {enc.WaveCount}");
                Check(chap.Intro != null && chap.Intro.Length > 0 && chap.Outro != null && chap.Outro.Length > 0, $"{chap.Label} 대사 없음");
                int wins = 0; float secs = 0f, hp = 0f, worst = 0f;
                for (int k = 0; k < battles; k++)
                {
                    var b = Battle.CreatePrototype(1000 * (c + 1) + k, Story.CreateRun(c));
                    b.Start();
                    var ai = new AutoPlayer();
                    int guard = 0;
                    while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 400000) { ai.Update(b, 0.05f); b.Tick(0.05f); }
                    if (b.Result != BattleResult.Victory) continue;
                    wins++; secs += b.Time; worst = Math.Max(worst, b.Time);
                    hp += b.Allies.Sum(a => a.Hp) / (float)b.Allies.Sum(a => a.MaxHp);
                }
                if (battles > 0)
                    log($"{chap.Label} {chap.Title}\t{enc.Name}\t{enc.WaveCount}\t{units}\t{wins}/{battles}\t{(wins > 0 ? secs / wins : 0):0}\t{(wins > 0 ? 100 * hp / wins : 0):0}\t{worst:0}");
            }
            return fails;
        }
    }
}
