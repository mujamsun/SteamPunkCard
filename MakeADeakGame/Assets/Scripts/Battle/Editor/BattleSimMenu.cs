using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 화면 없이 오토 전투를 여러 판 돌려서 결과를 Console에 출력.
    /// 메뉴: SteamPunkCard > 전투 시뮬레이션 (오토 20판)
    /// </summary>
    public static class BattleSimMenu
    {
        [MenuItem("SteamPunkCard/전투 시뮬레이션 (기본덱 · 기본 오토 20판)")]
        public static void Run20() => Run(20, () => new AutoPlayer(), RunState.NewPrototypeRun, "기본덱");

        /// <summary>파티 선택 화면에서 마지막으로 고른 저장 파티와, 그 파티에 저장된 오토로 20판</summary>
        [MenuItem("SteamPunkCard/전투 시뮬레이션 (선택한 파티 · 파티 오토 20판)")]
        public static void Run20Selected()
        {
            var book = PartyStore.Load();
            var party = book.Selected;
            if (!party.IsComplete) { Debug.LogWarning($"[BattleSim] 선택한 파티 '{party.name}'가 4명이 아니라서 시뮬레이션할 수 없어요"); return; }
            int slot = book.selected;
            Run(20, () => PartyStore.BrainFor(slot), () => party.CreateRun(slot, prototype: true), party.name + " (프로토타입 덱)");
        }

        /// <summary>같은 여정으로 연전하면서 강화가 얼마나 쌓이는지 확인</summary>
        /// <summary>
        /// 정식 여정 5전 (시작 덱 12장 + 발현) 난이도 확인. 파티 몇 개로 40여정씩 돌려서 전투마다 승률을 출력.
        /// 결과는 Console과 Editor.log에 [JourneyBalance]로 남음
        /// </summary>
        [MenuItem("SteamPunkCard/정식 여정 난이도 (5전 x 40여정, 파티 5종)")]
        public static void RunJourneyBalance()
        {
            var sb = new StringBuilder("[JourneyBalance] 정식 여정 5전 · 기본 오토 · 파티마다 40여정\n");
            BalanceParty(sb, "기본덱 (카스틸★ 콜스틴 마리엔 로제타, 카스틸 약점 저격)", CardLibrary.DefaultPartyIds, CardLibrary.DefaultLeaderId, new[] { ("cast", "c_shock") });
            BalanceParty(sb, "기본덱 + 카스틸 화약 증량", CardLibrary.DefaultPartyIds, CardLibrary.DefaultLeaderId, new[] { ("cast", "c_compress") }); // 2026-11-21: 카스틸이 리더라 전탄 발사는 리더 스킬
            BalanceParty(sb, "예전 기본덱 (나유★ 로제 마리 카스)", new[] { "nayu", "rose", "mari", "cast" }, "nayu", null);
            BalanceParty(sb, "나유★ 로제 이소카 카스", new[] { "nayu", "rose", "iso", "cast" }, "nayu", null);
            BalanceParty(sb, "이소카★ 나유 마리 카스", new[] { "iso", "nayu", "mari", "cast" }, "iso", null);
            Debug.Log(sb.ToString());
        }

        /// <summary>
        /// 나유시우스 + 비스티가 함께 든 4인 조합 10개 × 리더 4명을 정식 여정 5전으로 확인 (2026-11-20 비스티 막타 금지 · 난망질 마무리 점검용).
        /// 나유시우스 시작 카드는 리더면 셔플, 아니면 리셔플. 카스틸은 약점 저격. 결과는 Console과 Editor.log에 [BeastBalance]로 남음 (30초 정도 걸림)
        /// </summary>
        [MenuItem("SteamPunkCard/비스티 파티 난이도 (나유+비스티 40구성 x 40여정)")]
        public static void RunBeastBalance()
        {
            var ids = CardLibrary.AllCharacterIds;
            var others = ids.Where(id => id != CardLibrary.Nayu && id != CardLibrary.Beast).ToArray();
            var sb = new StringBuilder("[BeastBalance] 리더 | 파티 | 완주 | 보스전 평균 | 여정 끝 접목 평균 | 전멸 · 시간 초과\n");
            int totalFull = 0, total = 0;
            float totalGraft = 0f;
            for (int x = 0; x < others.Length; x++)
            for (int y = x + 1; y < others.Length; y++)
            {
                var party = new[] { CardLibrary.Nayu, CardLibrary.Beast, others[x], others[y] };
                foreach (var leader in party)
                {
                    var r = JourneyStats(party, leader, new[] { ("cast", "c_shock"), ("nayu", leader == CardLibrary.Nayu ? "n_shuffle" : "n_reshuffle") }, 40);
                    sb.AppendLine($"{leader}★ | {string.Join(",", party)} | {r.full}/40 | {(r.full > 0 ? r.bossTime / r.full : 0):0}초 | 접목 {r.graft / 40f:0.0} | 전멸 {r.wipes} · 시간 초과 {r.timeouts}");
                    totalFull += r.full; total += 40; totalGraft += r.graft / 40f;
                }
            }
            sb.AppendLine($"합계 완주 {totalFull}/{total}, 평균 접목 {totalGraft / 40f:0.0}");
            Debug.Log(sb.ToString());
        }

        /// <summary>
        /// 나유시우스 없이 비스티 + 나머지 3명인 4인 조합 10개 × 리더 4명을 정식 여정 5전으로 확인 (2026-11-21).
        /// 나유시우스는 모든 스테이지를 끝낸 보상 캐릭터라, 기본 파티에서의 비스티를 따로 봄. 카스틸은 약점 저격. 결과는 [BeastNoNayu]로 남음
        /// </summary>
        [MenuItem("SteamPunkCard/비스티 파티 난이도 - 나유시우스 없이 (40구성 x 40여정)")]
        public static void RunBeastBalanceNoNayu()
        {
            var others = CardLibrary.AllCharacterIds.Where(id => id != CardLibrary.Nayu && id != CardLibrary.Beast).ToArray();
            var sb = new StringBuilder("[BeastNoNayu] 리더 | 파티 | 완주 | 보스전 평균 | 여정 끝 접목 평균 | 전멸 · 시간 초과\n");
            int totalFull = 0, total = 0, rows = 0;
            float totalGraft = 0f;
            for (int x = 0; x < others.Length; x++)
            for (int y = x + 1; y < others.Length; y++)
            for (int z = y + 1; z < others.Length; z++)
            {
                var party = new[] { CardLibrary.Beast, others[x], others[y], others[z] };
                foreach (var leader in party)
                {
                    var r = JourneyStats(party, leader, new[] { ("cast", "c_shock") }, 40);
                    sb.AppendLine($"{leader}★ | {string.Join(",", party)} | {r.full}/40 | {(r.full > 0 ? r.bossTime / r.full : 0):0}초 | 접목 {r.graft / 40f:0.0} | 전멸 {r.wipes} · 시간 초과 {r.timeouts}");
                    totalFull += r.full; total += 40; totalGraft += r.graft / 40f; rows++;
                }
            }
            sb.AppendLine($"합계 완주 {totalFull}/{total}, 평균 접목 {totalGraft / rows:0.0}");
            Debug.Log(sb.ToString());
        }

        static (int full, float bossTime, int graft, int wipes, int timeouts) JourneyStats(string[] ids, string leader, (string ch, string card)[] picks, int journeys)
        {
            int n = Encounters.JourneyLength, full = 0, graft = 0, wipes = 0, timeouts = 0;
            float bossTime = 0f;
            for (int j = 0; j < journeys; j++)
            {
                var p = new PartyPreset { members = ids.ToList(), leader = leader };
                p.Normalize();
                foreach (var pk in picks) if (ids.Contains(pk.ch)) p.SetPick(pk.ch, pk.card);
                var run = p.CreateRun(-1, prototype: false);
                for (int k = 1; k <= n; k++)
                {
                    var b = Battle.CreatePrototype(j * 1000 + k, run);
                    b.Start();
                    var ai = new AutoPlayer();
                    int guard = 0;
                    while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 300000) { ai.Update(b, 0.05f); b.Tick(0.05f); }
                    if (b.Result != BattleResult.Victory) { if (b.Time >= 600f) timeouts++; else wipes++; break; }
                    if (k == n) { full++; bossTime += b.Time; }
                }
                graft += run.Graft;
            }
            return (full, bossTime, graft, wipes, timeouts);
        }

        static void BalanceParty(StringBuilder sb, string label, string[] ids, string leader, (string ch, string card)[] picks, int journeys = 40)
        {
            int n = Encounters.JourneyLength;
            int[] reached = new int[n + 1], won = new int[n + 1], deck = new int[n + 1];
            float[] time = new float[n + 1], hpLeft = new float[n + 1];
            for (int j = 0; j < journeys; j++)
            {
                var p = new PartyPreset { members = ids.ToList(), leader = leader };
                p.Normalize();
                if (picks != null) foreach (var pk in picks) p.SetPick(pk.ch, pk.card);
                var run = p.CreateRun(-1, prototype: false);
                for (int k = 1; k <= n; k++)
                {
                    var b = Battle.CreatePrototype(j * 1000 + k, run);
                    b.Start();
                    reached[k]++;
                    deck[k] += run.Owned.Values.Sum();
                    var ai = new AutoPlayer();
                    int guard = 0;
                    while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 300000) { ai.Update(b, 0.05f); b.Tick(0.05f); }
                    if (b.Result != BattleResult.Victory) break;
                    won[k]++;
                    time[k] += b.Time;
                    hpLeft[k] += b.Allies.Sum(a => a.Hp) / (float)b.Allies.Sum(a => a.MaxHp);
                }
            }
            sb.AppendLine($"== {label}  (여정 완주 {won[n]}/{journeys})");
            for (int k = 1; k <= n; k++)
            {
                if (reached[k] == 0) continue;
                sb.AppendLine($"  {k}전 {Encounters.ForJourney(k).Name}: 도달 {reached[k]} 승 {won[k]} ({100f * won[k] / reached[k]:0}%)  " +
                              $"평균 {(won[k] > 0 ? time[k] / won[k] : 0):0}초  남은 체력 {(won[k] > 0 ? 100 * hpLeft[k] / won[k] : 0):0}%  시작 덱 {deck[k] / (float)reached[k]:0.0}장");
            }
        }

        [MenuItem("SteamPunkCard/여정 시뮬레이션 (5연전 x 10여정)")]
        public static void RunJourneys()
        {
            var sb = new StringBuilder("[JourneySim] 5연전 x 10여정 (전투 시작 시 강화 10%, 초강화 10%)\n");
            int totalEpi = 0, totalDiv = 0, totalWins = 0;
            for (int j = 1; j <= 10; j++)
            {
                var run = RunState.NewPrototypeRun();
                var perBattle = new StringBuilder();
                for (int k = 0; k < 5; k++)
                {
                    var b = Battle.CreatePrototype(j * 100 + k, run);
                    int manifested = 0, divines = 0;
                    b.EpiphanyTriggered += (d, dv) => { if (dv) divines++; else manifested++; };
                    b.Start();
                    int pending = b.PendingEpiphany.Count, pendingDiv = b.PendingDivine.Count;
                    var ai = new AutoPlayer();
                    int guard = 0;
                    while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 200000) { ai.Update(b, 0.05f); b.Tick(0.05f); }
                    perBattle.Append($" [{b.Result.ToString()[0]} 대기 {pending}/{pendingDiv} 발동 {manifested}/{divines}]");
                    if (b.Result == BattleResult.Defeat) break;
                }
                int epi = run.Epiphanies.Values.Count(s => s.Epiphany);
                int div = run.Epiphanies.Values.Count(s => s.Divine != DivineKind.None);
                totalEpi += epi; totalDiv += div; totalWins += run.BattlesWon;
                sb.AppendLine($"여정 {j,2}: {run.BattlesWon}승  강화 {epi}종  초강화 {div}종  리사이클 보너스 +{run.RecycleBonus} |{perBattle}");
            }
            sb.AppendLine($"[JourneySim] 평균: {totalWins / 10f:0.0}승, 강화 {totalEpi / 10f:0.0}종, 초강화 {totalDiv / 10f:0.0}종 (강화 가능 카드 9종)");
            Debug.Log(sb.ToString());
        }

        public static void Run(int count, System.Func<IAutoBrain> makeBrain, System.Func<RunState> makeRun, string partyName)
        {
            int wins = 0;
            float winTime = 0f;
            var sb = new StringBuilder();
            var sample = makeRun();
            sb.AppendLine($"[BattleSim] {partyName} ({string.Join(", ", sample.Party.Select(ch => ch.Id == sample.LeaderId ? ch.Name + "★" : ch.Name))}) · {makeBrain().Name}로 오토 전투 {count}판");

            for (int seed = 1; seed <= count; seed++)
            {
                var b = Battle.CreatePrototype(seed, makeRun());
                int plays = 0, epis = 0, divines = 0, generated = 0, overflow = 0, taken = 0;
                b.Damaged += (u, d, w) => { if (!u.IsEnemy) taken += d; };
                b.CardPlayed += (c, ex) => plays++;
                b.EpiphanyTriggered += (d, dv) => { epis++; if (dv) divines++; };
                b.CardEnteredHand += (c, s) => { if (s == DrawSource.Generated) generated++; };
                b.CardOverflowed += (c, s) => overflow++;
                b.Start();

                var ai = makeBrain();
                const float dt = 0.05f;
                string error = null;
                int guard = 0;
                while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 200000)
                {
                    ai.Update(b, dt);
                    b.Tick(dt);
                    if (b.Hand.Count > BattleConfig.AbsoluteHandCap) { error = "손패 절대 상한 초과"; break; }
                    var all = b.Deck.Concat(b.Hand).Concat(b.Discard).Concat(b.Exhausted).ToList();
                    if (all.GroupBy(c => c.Uid).Any(g => g.Count() > 1)) { error = "같은 카드가 두 곳에 있음"; break; }
                }

                if (b.Result == BattleResult.Victory) { wins++; winTime += b.Time; }
                sb.AppendLine($"seed {seed,2}: {b.Result,-8} {b.Time,6:0.0}s  사용 {plays,3}  리더 {b.LeaderUses,2}  리사이클 {b.RecycleCount,2}(+{b.RecycleBonus})  " +
                              $"최대손패 {b.MaxHandSeen,2}  코스트 {b.Cost,5:0.0}  파생 {generated,3}  초과 {overflow}  강화 {epis}/{divines}  " +
                              $"총피해 {b.TotalDamage}  아군피격 {taken}  아군HP [{string.Join(",", b.Allies.Select(a => a.Hp))}]" + (error != null ? $"  ERROR {error}" : ""));
            }
            sb.AppendLine($"[BattleSim] 승리 {wins}/{count}, 평균 승리 시간 {(wins > 0 ? winTime / wins : 0):0.0}s");
            Debug.Log(sb.ToString());
        }
    }
}
