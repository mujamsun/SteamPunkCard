using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 여정 난이도 점검 (2026-12-08). UnityEngine을 쓰지 않아서 콘솔 시뮬레이션(_balance_sim)에서도 그대로 돌아감.
    /// 1. 규칙 확인: 1단계는 예전 적 구성과 완전히 같음 · 단계가 오를수록 적 체력 합이 줄지 않음 · 웨이브 · 증원 · 기믹 수
    /// 2. 기본덱(카스틸★ 콜스틴 마리엔 로제타)으로 단계마다 자동 여정 (장비 장착, 칸은 무작위) → 30층 돌파율 · 평균 도달 층 · 1막 돌파율
    /// </summary>
    public static class DifficultyCheck
    {
        public static volatile bool Cancel;
        static readonly object gate = new object();
        static int fails;
        static Action<string> log;

        static void Check(bool ok, string what)
        {
            if (ok) return;
            lock (gate) { fails++; if (fails <= 40) log("FAIL: " + what); }
        }

        public static int Run(int journeys, IList<int> levels, Action<string> output)
        {
            log = output;
            fails = 0;
            Cancel = false;
            CardLibrary.AllDerivatives().ToList(); var _ = CardLibrary.EngineCard; _ = CardLibrary.CapsuleCard; _ = CardLibrary.FullRepairCard; var __ = Equipment.All;
            // 공용 카드 캐시도 여러 스레드가 동시에 채우면 깨짐 (Dictionary): 미리 전부 만들어 둠
            foreach (var id in CardLibrary.CommonIds)
            {
                CardLibrary.Common(id);
                foreach (var ch in CardLibrary.AllCharacters()) CardLibrary.Common(id, ch.Id);
            }
            Rules();
            if (journeys > 0) Journeys(journeys, levels == null || levels.Count == 0 ? Enumerable.Range(1, JourneyDifficulty.Max).ToList() : levels);
            log($"[difficulty] 실패 {fails}건");
            return fails;
        }

        static string Sig(Encounter e) => string.Join("|", Enumerable.Range(0, e.WaveCount).Select(w =>
            string.Join(",", e.WaveUnits(w).Select(u => $"{u.Id}:{u.Name}:{u.MaxHp}:{u.AttackDamage}:{u.AoeDamage}:{u.AoeEvery}:{u.GaugeMax}:{u.Gauge}:{u.Shield}:{u.AttackStatus}:{u.ResistType}:{u.WeakType}:{u.Gimmick}"))));

        static int TotalHp(Encounter e) => Enumerable.Range(0, e.WaveCount).Sum(w => e.WaveUnits(w).Sum(u => u.MaxHp + u.Shield));

        // ───────── 1. 규칙 ─────────
        static void Rules()
        {
            Check(JourneyDifficulty.Rules.Length == JourneyDifficulty.Max, "rule per level");
            for (int lv = 1; lv <= JourneyDifficulty.Max; lv++) Check(JourneyDifficulty.RuleAt(lv).Level == lv, $"rule {lv}");

            for (int seed = 1; seed <= 60; seed++)
            {
                // 1단계 = 예전 지도와 같은 웨이브 수 · 같은 적
                var plain = JourneyMap.Generate(seed);
                var lv1 = JourneyMap.Generate(seed, 1, 1);
                Check(plain.Nodes.Count == lv1.Nodes.Count && plain.Nodes.Zip(lv1.Nodes, (a, b) => a.Waves == b.Waves && a.Kind == b.Kind && a.Seed == b.Seed).All(x => x), $"seed {seed}: level 1 map differs");
                for (int act = 1; act <= 2; act++)
                {
                    var maps = Enumerable.Range(1, JourneyDifficulty.Max).Select(lv => JourneyMap.Generate(seed, act, lv)).ToList();
                    Check(maps.All(m => m.Nodes.Count == maps[0].Nodes.Count), "same layout at every level");
                    for (int i = 0; i < maps[0].Nodes.Count; i++)
                    {
                        var n0 = maps[0].Nodes[i];
                        if (!n0.IsFight) continue;
                        Check(Sig(Encounters.ForNode(n0)) == Sig(Encounters.ForNode(n0, 0, 1)), "level 1 encounter = old encounter");
                        int prevHp = 0;
                        for (int lv = 1; lv <= JourneyDifficulty.Max; lv++)
                        {
                            var n = maps[lv - 1].Nodes[i];
                            Check(n.Waves >= n0.Waves && n.Waves <= Encounters.MaxWaves, $"waves lv{lv}");
                            if (lv >= JourneyDifficulty.ExtraWave && n.Kind != NodeKind.Boss) Check(n.Waves == Math.Min(Encounters.MaxWaves, n0.Waves + 1), $"extra wave lv{lv}");
                            var e = Encounters.ForNode(n, 0, lv);
                            Check(Sig(e) == Sig(Encounters.ForNode(n, 0, lv)), "same node = same enemies");
                            var all = Enumerable.Range(0, e.WaveCount).SelectMany(w => e.WaveUnits(w)).ToList();
                            Check(all.Select(u => u.Id).Distinct().Count() == all.Count, $"unique ids lv{lv}");
                            Check(e.WaveCount == n.Waves, $"wave count lv{lv}");
                            int hp = TotalHp(Encounters.ForNode(n0, 0, lv)); // 같은 웨이브 수로 비교
                            Check(hp >= prevHp, $"hp drops at lv{lv} ({hp} < {prevHp})");
                            prevHp = hp;
                            int gimmicks = JourneyDifficulty.GimmicksPerWave(act, n.Kind, lv);
                            for (int w = 0; w < e.WaveCount; w++)
                            {
                                var wave = e.WaveUnits(w);
                                int cands = wave.Count(u => !u.IsBoss && u.Cpu == null);
                                Check(wave.Count(u => u.Gimmick != Gimmick.None) == Math.Min(gimmicks, cands), $"gimmicks lv{lv} act{act}");
                                if (lv >= JourneyDifficulty.Reinforce) Check(wave.Any(u => u.Id.EndsWith("_gx")) == (w == e.WaveCount - 1), "reinforce guard on last wave only");
                                if (lv >= JourneyDifficulty.BossGuard && wave.Any(u => u.IsBoss)) Check(wave.Any(u => u.Id.EndsWith("_kx")), "boss guard knight");
                                if (lv >= JourneyDifficulty.StatusAll) Check(wave.All(u => u.Cpu != null || u.AttackStatus != null), "status on all attacks");
                                if (lv >= JourneyDifficulty.ArmorAll) Check(wave.All(u => u.Shield > 0), "shield on all");
                                if (lv >= JourneyDifficulty.EliteNoWeak) Check(wave.Where(u => u.IsElite && !u.IsBoss).All(u => u.WeakType == DamageType.None), "elite weak removed");
                            }
                        }
                    }
                }
            }
            // 최종 보스: 1단계는 그대로, 단계가 오르면 체력 · 일격 피해만 늘어남 (규칙은 그대로)
            var a1 = Encounters.FinalBoss().Enemies[0];
            Check(Sig(Encounters.FinalBoss()) == Sig(Encounters.FinalBoss(1)), "final boss level 1 unchanged");
            Check(a1.MaxHp == Encounters.FinalHp, "final boss hp level 1");
            var a20 = Encounters.FinalBoss(20).Enemies[0];
            Check(a20.MaxHp > a1.MaxHp && a20.Rules.Pattern.First(m => m.Damage > 0).Damage > a1.Rules.Pattern.First(m => m.Damage > 0).Damage, "final boss grows");
            Check(a20.Rules.DamageTakenCut == a1.Rules.DamageTakenCut && a20.Rules.HandCostUp == a1.Rules.HandCostUp, "final boss rules unchanged");
            // 다음 막으로 난이도가 이어짐
            var run = NewRun();
            run.Map = JourneyMap.Generate(5, 1, 9);
            Check(run.Difficulty == 9 && JourneyDifficulty.Current == 9, "run difficulty");
            log($"[difficulty] 규칙 확인 끝 (실패 {fails}건)");
        }

        static RunState NewRun()
        {
            var p = new PartyPreset { members = CardLibrary.DefaultPartyIds.ToList(), leader = CardLibrary.DefaultLeaderId };
            p.Normalize();
            return p.CreateRun(-1, prototype: false);
        }

        // ───────── 2. 자동 여정 ─────────
        class Res { public int Full, Act1, Wipes, Timeouts; public double Floors, BossHp; }

        static void Journeys(int J, IList<int> levels)
        {
            var res = levels.ToDictionary(l => l, l => new Res());
            int total = levels.Count * J, next = -1;
            var threads = new List<Thread>();
            int tn = Math.Max(1, Math.Min(12, Environment.ProcessorCount - 2));
            for (int t = 0; t < tn; t++)
            {
                var th = new Thread(() =>
                {
                    int k;
                    while (!Cancel && (k = Interlocked.Increment(ref next)) < total)
                    {
                        int lv = levels[k / J], j = k % J;
                        var one = OneJourney(lv, j);
                        lock (gate)
                        {
                            var r = res[lv];
                            if (one.cleared) r.Full++;
                            if (one.floor > JourneyMap.Layers) r.Act1++;
                            if (one.wipe) r.Wipes++;
                            if (one.timeout) r.Timeouts++;
                            r.Floors += one.floor;
                            r.BossHp += one.bossHp;
                        }
                    }
                }, 16 * 1024 * 1024) { IsBackground = true, Name = "DifficultyCheck worker", Priority = ThreadPriority.BelowNormal };
                threads.Add(th);
                th.Start();
            }
            foreach (var th in threads) th.Join();
            var lines = new List<string> { $"[difficulty] 기본덱 자동 여정: 단계마다 {J}여정 (장비 장착, 칸은 무작위)", "단계\t30층 돌파\t1막 돌파\t평균 도달 층\t전멸\t시간초과\t돌파 시 남은 체력" };
            foreach (var lv in levels)
            {
                var r = res[lv];
                lines.Add($"{lv}\t{100.0 * r.Full / J:0}% ({r.Full}/{J})\t{100.0 * r.Act1 / J:0}%\t{r.Floors / J:0.0}\t{r.Wipes}\t{r.Timeouts}\t{(r.Full > 0 ? 100 * r.BossHp / r.Full : 0):0}%");
            }
            log(string.Join("\n", lines));
        }

        /// <summary>한 여정: 30층 보스까지 (최종 보스는 빼고). floor = 도달한 층 (돌파하면 31)</summary>
        static (bool cleared, int floor, bool wipe, bool timeout, double bossHp) OneJourney(int level, int j)
        {
            var rng = new Random(9000 + j);
            var run = NewRun();
            run.Map = JourneyMap.Generate(500 + j, 1, level);
            while ((!run.Map.BossCleared || run.Map.ActCleared) && !Cancel)
            {
                if (run.Map.ActCleared) { run.AdvanceAct(700 + j); continue; }
                var options = run.Map.Reachable();
                if (options.Count == 0) { Check(false, "stuck"); break; }
                var node = options[rng.Next(options.Count)];
                run.Map.Enter(node);
                if (node.IsFight)
                {
                    if (run.NeedsNewLeader) run.SetLeader(run.ActiveParty()[0]);
                    var b = Battle.CreatePrototype(j * 1000 + node.Depth, run);
                    b.Start();
                    var ai = new AutoPlayer();
                    int guard = 0;
                    while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 400000 && !Cancel) { ai.Update(b, 0.05f); b.Tick(0.05f); }
                    if (b.Result != BattleResult.Victory) return (false, node.Depth + 1, b.Time < 600f, b.Time >= 600f, 0);
                    if (node.Kind == NodeKind.Boss && run.Map.IsLastAct)
                        return (true, JourneyMap.Layers * JourneyMap.ActCount + 1, false, false, b.Allies.Sum(a => a.Hp) / (double)b.Allies.Sum(a => a.MaxHp));
                }
                else
                {
                    if (!node.InShop)
                    {
                        var ev = JourneyEvents.Get(node.EventId);
                        var avail = ev.Options.Where(o => o.Available(run)).ToList();
                        var opt = avail[rng.Next(avail.Count)];
                        var cands = JourneyEvents.Candidates(run, opt.Pick);
                        JourneyEvents.Choose(run, opt, cands.Count > 0 ? cands[rng.Next(cands.Count)] : null, rng);
                    }
                    if (node.InShop)
                        JourneyShop.AutoVisit(run, node, rng, loot =>
                        {
                            var who = Equipment.Recommend(run, loot);
                            if (who != null) run.Equip(who, loot); else run.Cogs += Equipment.ExtractValue;
                        });
                }
                while (run.PromoteLoot())
                {
                    var who = Equipment.Recommend(run, run.PendingLoot);
                    if (who != null) run.Equip(who, run.PendingLoot); else run.Cogs += Equipment.ExtractValue;
                    run.PendingLoot = null;
                }
            }
            return (run.Map.BossCleared, run.Map.Current != null ? run.Map.Current.Depth + 1 : 0, false, false, 0);
        }
    }
}
