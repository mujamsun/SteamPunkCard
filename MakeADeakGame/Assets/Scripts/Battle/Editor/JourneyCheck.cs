using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 여정 지도 · 웨이브 · 최고의 아군 점검 (2026-11-22). UnityEngine을 쓰지 않아서 콘솔 시뮬레이션(_balance_sim, map 모드)에서도 그대로 돌아감.
    /// 1. 지도 생성 규칙 3000개  2. 웨이브 진행 단위 확인  3. 최고의 아군 점수 단위 확인  4. 지도 여정 자동 진행 (칸은 무작위로 고름)
    /// 에디터에서는 메뉴 SteamPunkCard > 여정 점검 (JourneyCheckMenu)
    /// </summary>
    public static class JourneyCheck
    {
        public static volatile bool Cancel;
        public static Action<string> Progress;
        static Action<string> log;
        static int fails;
        static readonly object gate = new object();

        static void Say(string s) { lock (gate) log(s); }

        static void Check(bool ok, string what)
        {
            if (ok) return;
            lock (gate) { fails++; if (fails <= 40) log("FAIL: " + what); }
        }

        static void Case(string name, Action body)
        {
            if (Cancel) return;
            Progress?.Invoke(name);
            try { body(); }
            catch (Exception e) { Check(false, $"{name}: {e.GetType().Name} {e.Message}\n{e.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}"); }
        }

        /// <summary>실패한 확인의 수를 돌려줌</summary>
        public static int Run(int journeys, Action<string> output)
        {
            log = output;
            fails = 0;
            Cancel = false;
            CardLibrary.AllDerivatives().ToList(); var _ = CardLibrary.EngineCard; _ = CardLibrary.CapsuleCard; _ = CardLibrary.FullRepairCard; var __ = Equipment.All;

            Case("지도 생성 규칙", Maps);
            Case("웨이브 진행", Waves);
            Case("웨이브 문구", WaveTexts);
            Case("최고의 아군", MvpScores);
            Say($"[journey] unit checks done, fails={fails}");
            if (!Cancel) Journeys(journeys);
            Say(Cancel ? "[journey] 중단됨" : $"[journey] all done, total fails={fails}");
            return fails;
        }

        static RunState NewRun(string[] ids = null, string leader = null)
        {
            var p = new PartyPreset { members = (ids ?? CardLibrary.DefaultPartyIds).ToList(), leader = leader ?? CardLibrary.DefaultLeaderId };
            p.Normalize();
            return p.CreateRun(-1, prototype: false);
        }

        // ───────────────────────── 1. 지도 생성 규칙 ─────────────────────────
        static void Maps()
        {
            const int N = 3000;
            var kindCount = new Dictionary<NodeKind, int>();
            int minFights = 99, maxFights = 0, maxBranch = 0, nodes = 0;
            long waveSum = 0, fightNodes = 0;
            double paths = 0, fightsWeighted = 0;
            int L = JourneyMap.Layers, R = JourneyMap.Rows, mid = R / 2;
            for (int seed = 1; seed <= N && !Cancel; seed++)
            {
                var m = JourneyMap.Generate(seed);
                nodes += m.Nodes.Count;
                for (int l = 0; l < L; l++)
                {
                    var layer = m.LayerNodes(l).OrderBy(n => n.Row).ToList();
                    Check(layer.Select(n => n.Row).Distinct().Count() == layer.Count && layer.All(n => n.Row >= 0 && n.Row < R), $"seed {seed} layer {l} rows");
                    if (l == L - 1) Check(layer.Count == 1 && layer[0].Kind == NodeKind.Boss && layer[0].Row == mid, $"seed {seed} boss layer");
                    else if (l == JourneyMap.RestLayer) Check(layer.Count == 1 && layer[0].Kind == NodeKind.Workshop && layer[0].Row == mid, $"seed {seed} rest layer");
                    else if (l == L - 2) Check(layer.Count == R && layer.All(n => n.Kind == NodeKind.Workshop && n.WithShop), $"seed {seed} pre-boss layer (workshop + shop)");
                    else if (l == 0 || l == JourneyMap.RestLayer + 1) Check(layer.Count == 3 && layer.All(n => n.Kind == NodeKind.Battle), $"seed {seed} layer {l} must be 3 battles");
                    else Check(layer.Count == R || layer.Count == R - 1, $"seed {seed} layer {l} count {layer.Count}");
                    if (l == 3 || l == 10) Check(layer.Any(n => n.Kind == NodeKind.Elite) && layer.Any(n => n.Kind == NodeKind.Battle) && layer.All(n => n.IsFight), $"seed {seed} layer {l} elite rule");
                    if (l == 1) Check(layer.Any(n => n.Kind == NodeKind.Battle), $"seed {seed} layer 1 battle");
                    Check(l == L - 1 || layer.All(n => n.Kind != NodeKind.Boss), $"seed {seed} boss outside last layer");
                }
                foreach (var n in m.Nodes)
                {
                    kindCount[n.Kind] = (kindCount.TryGetValue(n.Kind, out var kc) ? kc : 0) + 1;
                    if (n.Kind != NodeKind.Boss) Check(n.Next.Count >= 1 && n.Next.Count <= JourneyMap.MaxBranches, $"seed {seed} node {n.Id} exits {n.Next.Count}");
                    maxBranch = Math.Max(maxBranch, n.Next.Count);
                    if (n.Layer > 0) Check(m.Nodes.Any(o => o.Next.Contains(n.Id)), $"seed {seed} node {n.Id} no entry");
                    foreach (var id in n.Next) Check(m.Node(id).Layer == n.Layer + 1, "link skips a layer");
                    Check(n.Next.Distinct().Count() == n.Next.Count, "dup link");
                    if (n.Kind == NodeKind.Event) Check(JourneyEvents.Get(n.EventId) != null && n.EventId != JourneyEvents.WorkshopId, "event id");
                    if (n.Kind == NodeKind.Workshop) Check(n.EventId == JourneyEvents.WorkshopId, "workshop id");
                    Check(!n.WithShop || n.Layer == L - 2, "shop attached outside pre-boss layer");
                    if (!n.IsFight) { Check(n.Waves == 1, "non-fight waves"); continue; }

                    fightNodes++; waveSum += n.Waves;
                    Check(n.Waves >= 2 && n.Waves <= Encounters.MaxWaves, $"seed {seed} node {n.Id} waves {n.Waves}");
                    if (n.Kind == NodeKind.Boss) Check(n.Waves == 3, "boss waves");
                    if (seed > 300) continue; // 적 구성 확인은 300개 지도만 (나머지는 규칙만)
                    var e1 = Encounters.ForNode(n);
                    var e2 = Encounters.ForNode(n);
                    Check(e1.WaveCount == n.Waves, $"encounter waves {e1.WaveCount} != {n.Waves}");
                    Check(e1.Kind == (n.Kind == NodeKind.Boss ? "보스" : n.Kind == NodeKind.Elite ? "정예" : "일반"), "encounter kind");
                    for (int w = 0; w < e1.WaveCount; w++)
                    {
                        var a = e1.WaveUnits(w); var b = e2.WaveUnits(w);
                        Check(a.Count >= 1 && a.Count <= 3, $"wave size {a.Count}");
                        Check(a.Count == b.Count && a.Zip(b, (x, y) => x.Name == y.Name && x.MaxHp == y.MaxHp && x.AttackDamage == y.AttackDamage && !ReferenceEquals(x, y)).All(v => v), "encounter not repeatable");
                        Check(a.All(u => u.IsEnemy && u.Hp == u.MaxHp && u.MaxHp > 0 && u.GaugeMax > 0f), "wave unit state");
                    }
                    Check(e1.WaveUnits(e1.WaveCount - 1).Any(u => u.IsBoss) == (n.Kind == NodeKind.Boss), "boss is in the last wave only");
                    Check(e1.Enemies.Concat(e1.MoreWaves.SelectMany(x => x)).Select(u => u.Id).Distinct().Count() == e1.Enemies.Count + e1.MoreWaves.Sum(x => x.Count), "enemy ids unique");
                }
                for (int l = 0; l < L - 1; l++) // 선이 엇갈리지 않는지
                {
                    var a = m.LayerNodes(l).ToList();
                    foreach (var x in a) foreach (var y in a)
                        if (x.Row < y.Row)
                            foreach (var xn in x.Next) foreach (var yn in y.Next)
                                Check(m.Node(xn).Row <= m.Node(yn).Row, $"seed {seed} crossing at layer {l}");
                }
                // 길마다 전투 수: 뒤에서부터 (길 수가 많아서 하나씩 세지 않음)
                var lo = new int[m.Nodes.Count]; var hi = new int[m.Nodes.Count]; var cnt = new double[m.Nodes.Count]; var sum = new double[m.Nodes.Count];
                foreach (var n in m.Nodes.OrderByDescending(x => x.Layer))
                {
                    int f = n.IsFight ? 1 : 0;
                    if (n.Next.Count == 0) { lo[n.Id] = hi[n.Id] = f; cnt[n.Id] = 1; sum[n.Id] = f; continue; }
                    lo[n.Id] = f + n.Next.Min(id => lo[id]); hi[n.Id] = f + n.Next.Max(id => hi[id]);
                    cnt[n.Id] = n.Next.Sum(id => cnt[id]);
                    sum[n.Id] = n.Next.Sum(id => sum[id]) + f * cnt[n.Id];
                }
                foreach (var n in m.LayerNodes(0)) { minFights = Math.Min(minFights, lo[n.Id]); maxFights = Math.Max(maxFights, hi[n.Id]); paths += cnt[n.Id]; fightsWeighted += sum[n.Id]; }
            }
            Check(minFights >= 5, $"min fights {minFights}");
            Say($"[map] {N} maps, fails={fails}, 칸 {nodes / (double)N:0.0}개/지도, 길 {paths / N:0}개/지도, 길 하나의 전투 {minFights}~{maxFights}번 (평균 {fightsWeighted / paths:0.0}), 갈림길 최대 {maxBranch}, 전투 칸 웨이브 평균 {waveSum / (double)fightNodes:0.00}");
            Say("[map] kinds: " + string.Join(", ", kindCount.OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Value / (double)N:0.00}/map")));

            // 이벤트마다 항상 고를 수 있는 선택지가 하나는 있는지 (톱니 0, 강화 후보 없음, 제외 없음 상태)
            foreach (var id in JourneyEvents.RandomIds.Concat(new[] { JourneyEvents.WorkshopId }))
            {
                var r0 = NewRun();
                foreach (var ch in r0.Party) foreach (var d in ch.Cards) if (r0.InCardPool(ch, d)) { r0.Owned[d.Id] = d.Copies; if (d.CanEpiphany) r0.EpiState(d).Epiphany = true; }
                Check(JourneyEvents.Get(id).Options.Any(o => o.Available(r0)), $"event {id} can dead-end");
            }
        }

        // ───────────────────────── 2. 웨이브 진행 ─────────────────────────
        static void Waves()
        {
            // 3웨이브 전투 칸을 찾아 들어감
            var run = NewRun();
            JourneyMap map = null; MapNode node = null;
            for (int seed = 1; seed < 50 && node == null; seed++)
            {
                map = JourneyMap.Generate(seed);
                node = map.Nodes.FirstOrDefault(n => n.Kind == NodeKind.Battle && n.Waves == 3);
            }
            Check(node != null, "no 3-wave battle node found");
            if (node == null) return;
            run.Map = map; map.CurrentId = node.Id; map.CurrentCleared = false;
            int cogs0 = run.Cogs;

            var b = Battle.CreatePrototype(7, run);
            var incoming = new List<int>(); var started = new List<int>();
            b.WaveIncoming += (w, total) => { incoming.Add(w); Check(total == 3, "incoming total"); };
            b.WaveStarted += w => started.Add(w);
            b.Start();
            Check(b.WaveCount == 3 && b.Wave == 0 && b.InWaveBreak && incoming.SequenceEqual(new[] { 0 }), $"start: waves {b.WaveCount}, break {b.WaveBreak}");
            Check(b.Hand.Count > 0 && !b.Hand.Any(b.CanPlay) && !b.LeaderReady && !b.DiscardReady, "no actions during the wave intro");
            float cost0 = b.Cost;
            int ticks = 0;
            while (b.InWaveBreak && ticks++ < 200) b.Tick(0.05f);
            Check(b.Time == 0f && Math.Abs(b.Cost - cost0) < 0.0001f, $"intro must not advance the battle: t={b.Time}, cost {cost0} -> {b.Cost}");
            Check(Math.Abs(ticks * 0.05f - BattleConfig.WaveIntroSeconds) < 0.11f, $"intro length {ticks * 0.05f}");

            for (int w = 0; w < 3; w++)
            {
                Check(b.Wave == w && b.Enemies.All(e => e.Alive) && b.Enemies.Count > 0 && b.CurrentTarget() != null && b.Enemies.Contains(b.CurrentTarget()), $"wave {w} enemies");
                var expect = Encounters.ForNode(node).WaveUnits(w);
                Check(b.Enemies.Select(e => e.Name).SequenceEqual(expect.Select(e => e.Name)), $"wave {w} composition");
                foreach (var e in b.Enemies.ToList()) b.DealDamage(e, e.Hp + e.Shield + 9999, DamageType.None, null);
                b.Tick(0.05f);
                if (w < 2)
                {
                    Check(b.Result == BattleResult.None && b.InWaveBreak && b.IncomingWave == w + 1 && b.Wave == w, $"after wave {w}: result {b.Result}, break {b.WaveBreak}");
                    Check(!b.Hand.Any(b.CanPlay), "no card plays between waves");
                    b.Tick(0.05f); // 쉬는 동안에는 한 번 더 호출해도 알림이 다시 뜨지 않음
                    ticks = 0;
                    while (b.InWaveBreak && ticks++ < 200) b.Tick(0.05f);
                }
            }
            Check(b.Result == BattleResult.Victory, $"result {b.Result}");
            Check(incoming.SequenceEqual(new[] { 0, 1, 2 }) && started.SequenceEqual(new[] { 1, 2 }), $"events: incoming {string.Join(",", incoming)} started {string.Join(",", started)}");
            Check(run.BattlesWon == 1 && run.Cogs == cogs0 + JourneyMap.CogsBattle && map.CurrentCleared, $"rewards once: won {run.BattlesWon}, cogs {run.Cogs}");

            // 다음 웨이브를 기다리는 동안 아군이 모두 쓰러져 있으면 패배
            var run2 = NewRun(); run2.Map = JourneyMap.Generate(3); var n2 = run2.Map.LayerNodes(0).First(); run2.Map.Enter(n2);
            var b2 = Battle.CreatePrototype(9, run2); b2.Start();
            while (b2.InWaveBreak) b2.Tick(0.05f);
            foreach (var a in b2.Allies) a.Hp = 0;
            foreach (var e in b2.Enemies.ToList()) b2.DealDamage(e, 99999, DamageType.None, null);
            b2.Tick(0.05f);
            Check(b2.Result == BattleResult.Defeat, $"all down on both sides between waves: {b2.Result}");

            // 지도가 없는 고정 5전은 웨이브 1개: 알림 없이 바로 시작
            var b3 = Battle.CreatePrototype(7, NewRun()); b3.Start();
            Check(b3.WaveCount == 1 && !b3.InWaveBreak && b3.Hand.Count > 0, "fixed journey has a single wave");
        }

        static void WaveTexts()
        {
            Check(Encounters.WaveTitle(0, 3) == "FIRST WAVE" && Encounters.WaveTitle(1, 3) == "SECOND WAVE" && Encounters.WaveTitle(2, 3) == "FINAL WAVE", "titles of 3");
            Check(Encounters.WaveTitle(0, 2) == "FIRST WAVE" && Encounters.WaveTitle(1, 2) == "FINAL WAVE", "titles of 2");
            var seen = new HashSet<string>();
            foreach (var kind in new[] { "일반", "정예", "보스" })
                for (int total = 2; total <= 3; total++)
                    for (int w = 0; w < total; w++)
                    {
                        string line = Encounters.WaveCheer(kind, w, total);
                        Check(!string.IsNullOrEmpty(line) && System.Text.RegularExpressions.Regex.IsMatch(line, @"\bGO(ING)?\b"), $"cheer without GO: {kind} {w}/{total} '{line}'");
                        seen.Add(line);
                    }
            Check(seen.Count == 9, $"cheer lines {seen.Count}");
        }

        // ───────────────────────── 3. 최고의 아군 ─────────────────────────
        static void MvpScores()
        {
            var ids = new[] { "a", "b", "c", "d" };
            // 피해만 있는 전투: 피해를 가장 많이 준 전투원
            var s = new Contribution();
            s.Of("a").Damage = 600; s.Of("b").Damage = 300; s.Of("c").Damage = 100;
            var r = Mvp.Rank(s, ids, 800);
            Check(r[0].Id == "a" && Math.Abs(r.Sum(x => x.Score) - 100f) < 0.01f && Math.Abs(r[0].Score - 60f) < 0.01f, $"damage only: {r[0].Id} {r[0].Score}");

            // 피해는 2등이어도 회복 · 코스트 · 드로우를 도맡았으면 최고의 아군
            s = new Contribution();
            s.Of("a").Damage = 550; s.Of("b").Damage = 450;
            s.Of("b").Heal = 300; s.Of("b").Cost = 12; s.Of("b").Drawn = 6; s.Of("a").Taken = 200; s.Of("b").Taken = 100;
            r = Mvp.Rank(s, ids, 800);
            Check(r[0].Id == "b" && Math.Abs(r.Sum(x => x.Score) - 100f) < 0.01f, $"all-rounder: {r[0].Id} {r[0].Score:0.0}");
            Check(Math.Abs(r[0].Guard - 1f) < 0.001f && Math.Abs(r[0].Engine - 1f) < 0.001f && Math.Abs(r[0].Attack - 0.45f) < 0.001f, "shares");

            // 회복이 거의 없었던 전투에서 그 조금을 준 전투원이 뒤집지는 못함
            s = new Contribution();
            s.Of("a").Damage = 900; s.Of("b").Damage = 100; s.Of("b").Heal = 5;
            r = Mvp.Rank(s, ids, 800);
            Check(r[0].Id == "a" && r[0].Score > 85f, $"tiny heal: {r[0].Id} {r[0].Score:0.0}");

            // 아무 일도 없었으면 똑같이 나눔, 순서는 그대로
            r = Mvp.Rank(new Contribution(), ids, 800);
            Check(r.Count == 4 && r[0].Id == "a" && r.All(x => Math.Abs(x.Score - 25f) < 0.01f), "empty battle");
            Check(Mvp.AttackWeight + Mvp.GuardWeight + Mvp.EngineWeight + Mvp.FrontWeight == 100f, "weights sum to 100");
        }

        // ───────────────────────── 4. 지도 여정 자동 진행 ─────────────────────────
        static readonly (string label, string[] ids, string leader)[] Parties =
        {
            ("기본덱 (카스틸★ 콜스틴 마리엔 로제타)", null, null),
            ("나유★ 로제타 이소카 카스틸", new[] { "nayu", "rose", "iso", "cast" }, "nayu"),
            ("카스틸★ 로제타 마리엔 비스티", new[] { "cast", "rose", "mari", "beast" }, "cast"),
            ("루시프★ 로제타 이소카 마리엔", new[] { "rose", "iso", "mari", "luci" }, "luci"),
            ("콜스틴★ 이소카 비스티 카스틸", new[] { "cols", "iso", "beast", "cast" }, "cols"),
            ("비스티★ 로제타 마리엔 이소카", new[] { "beast", "rose", "mari", "iso" }, "beast"),
        };

        class Res
        {
            public int Full, Wipes, Timeouts, Fights, Events, Cogs, Gear, Epi, Owned, WavesCleared, DiedAtLayer;
            public double BossSec, BossHp, FightSec;
            public readonly Dictionary<string, int> Mvp = new Dictionary<string, int>();
            public readonly Dictionary<string, int> JourneyMvp = new Dictionary<string, int>();
        }

        /// <summary>지도 여정 자동 진행만 따로 (적 세기를 바꿔 가며 비교할 때)</summary>
        public static void RunJourneys(int journeys, Action<string> output)
        {
            log = output;
            fails = 0;
            Cancel = false;
            // 지연 초기화되는 정적 카드를 여러 스레드가 동시에 만들지 않게 미리 만들어 둠 (안 하면 KeyNotFoundException)
            CardLibrary.AllDerivatives().ToList(); var _ = CardLibrary.EngineCard; _ = CardLibrary.CapsuleCard; _ = CardLibrary.FullRepairCard; var __ = Equipment.All;
            Journeys(journeys);
        }

        static void Journeys(int J)
        {
            var results = new Res[Parties.Length * 2];
            Jobs(results.Length, n =>
            {
                bool useGear = n < Parties.Length;
                var (label, ids, leader) = Parties[n % Parties.Length];
                var r = new Res();
                for (int j = 0; j < J && !Cancel; j++)
                {
                    var rng = new Random(9000 + j);
                    var run = NewRun(ids, leader);
                    run.Map = JourneyMap.Generate(500 + j);
                    var order = run.Party.Select(c => c.Id).ToList();
                    bool dead = false;
                    while ((!run.Map.BossCleared || run.Map.ActCleared) && !dead && !Cancel)
                    {
                        if (run.Map.ActCleared) { run.AdvanceAct(700 + j); continue; } // 2막으로 (2026-11-29)
                        var options = run.Map.Reachable();
                        Check(options.Count > 0, "stuck: no reachable node");
                        if (options.Count == 0) break;
                        var node = options[rng.Next(options.Count)];
                        Check(run.Map.Enter(node), "enter failed");
                        if (node.IsFight)
                        {
                            if (run.NeedsNewLeader) run.SetLeader(run.ActiveParty()[0]);
                            var b = Battle.CreatePrototype(j * 1000 + node.Depth, run);
                            b.Start();
                            var ai = new AutoPlayer();
                            int guard = 0;
                            while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 400000 && !Cancel) { ai.Update(b, 0.05f); b.Tick(0.05f); }
                            if (Cancel) return;
                            r.Fights++; r.FightSec += b.Time; r.WavesCleared += b.Wave + (b.Result == BattleResult.Victory ? 1 : 0);
                            if (b.Result != BattleResult.Victory) { dead = true; r.DiedAtLayer += node.Depth + 1; if (b.Time >= 600f) r.Timeouts++; else r.Wipes++; break; }
                            Check(run.Map.CurrentCleared && b.Wave == b.WaveCount - 1, "battle won but node not cleared / waves left");
                            if (node.Kind == NodeKind.Boss) { r.BossSec += b.Time; r.BossHp += b.Allies.Sum(a => a.Hp) / (double)b.Allies.Sum(a => a.MaxHp); }
                            foreach (var a in b.Allies) Check(a.MaxHp == run.MaxHpOf(a.Char), "max hp mismatch");
                            var top = Mvp.Rank(b.Stats, order, run.Party.Sum(c => run.MaxHpOf(c)))[0].Id;
                            r.Mvp[top] = (r.Mvp.TryGetValue(top, out var mv) ? mv : 0) + 1;
                        }
                        else
                        {
                            r.Events++;
                            if (!node.InShop) // 상점 칸은 이벤트 없이 바로 상점, 보스 직전 정비소는 정비 작업 뒤 상점
                            {
                                var ev = JourneyEvents.Get(node.EventId);
                                var avail = ev.Options.Where(o => o.Available(run)).ToList();
                                Check(avail.Count > 0, $"event {ev.Id} no option");
                                var opt = avail[rng.Next(avail.Count)];
                                var cands = JourneyEvents.Candidates(run, opt.Pick);
                                string res = JourneyEvents.Choose(run, opt, cands.Count > 0 ? cands[rng.Next(cands.Count)] : null, rng);
                                Check(res != null && (run.Map.CurrentCleared || node.InShop), $"event {ev.Id}/{opt.Label} failed");
                            }
                            if (node.InShop)
                            {
                                JourneyShop.AutoVisit(run, node, rng, loot =>
                                {
                                    var who = useGear ? Equipment.Recommend(run, loot) : null;
                                    if (who != null) run.Equip(who, loot);
                                    else run.Cogs += Equipment.ExtractValue;
                                });
                                Check(node.Shop != null && node.Shop.Service == JourneyShop.ServiceBase + JourneyShop.NodesPassed(run.Map), "shop service cogs");
                                Check(run.Map.CurrentCleared, "shop did not clear node");
                            }
                            Check(run.Cogs >= 0, "negative cogs");
                        }
                        while (run.PromoteLoot()) // 수상한 거래는 장비 2개
                        {
                            var who = useGear ? Equipment.Recommend(run, run.PendingLoot) : null;
                            if (who != null) run.Equip(who, run.PendingLoot);
                            else run.Cogs += Equipment.ExtractValue;
                            run.PendingLoot = null;
                        }
                        foreach (var ch in run.Party) Check(run.EquipsOf(ch.Id).Count <= Equipment.Slots, "too many equips");
                    }
                    if (run.Map.BossCleared)
                    {
                        r.Full++;
                        var top = Mvp.Rank(run.RunStats, order, run.Party.Sum(c => run.MaxHpOf(c)))[0].Id;
                        r.JourneyMvp[top] = (r.JourneyMvp.TryGetValue(top, out var mv) ? mv : 0) + 1;
                    }
                    r.Cogs += run.Cogs; r.Gear += run.Equips.Values.Sum(l => l.Count); r.Epi += run.Epiphanies.Count(e => e.Value.Epiphany); r.Owned += run.Owned.Values.Sum();
                }
                results[n] = r;
            });
            if (Cancel) return;
            var lines = new List<string> { $"[run] 지도 여정 자동 진행: 파티마다 {J}여정, 칸은 무작위로 고름" };
            for (int n = 0; n < results.Length; n++)
            {
                var r = results[n];
                bool useGear = n < Parties.Length;
                int lost = r.Wipes + r.Timeouts;
                string Names(Dictionary<string, int> d) => string.Join(" · ", d.OrderByDescending(k => k.Value).Select(k => $"{CardLibrary.Character(k.Key)?.Name ?? k.Key} {k.Value}"));
                lines.Add($"[run {(useGear ? "장비 장착" : "장비 추출")}] {Parties[n % Parties.Length].label}: 완주 {r.Full}/{J} (전멸 {r.Wipes} · 시간초과 {r.Timeouts}{(lost > 0 ? $" · 끝난 층 평균 {r.DiedAtLayer / (double)lost:0.0}" : "")})  " +
                          $"전투 {r.Fights / (double)J:0.0}회 (웨이브 {r.WavesCleared / (double)J:0.0}개, 전투당 {(r.Fights > 0 ? r.FightSec / r.Fights : 0):0}초) · 이벤트 {r.Events / (double)J:0.0}회  " +
                          $"보스 {(r.Full > 0 ? r.BossSec / r.Full : 0):0}초 남은체력 {(r.Full > 0 ? 100 * r.BossHp / r.Full : 0):0}%  끝 톱니 {r.Cogs / (double)J:0}  장비 {r.Gear / (double)J:0.0}개  강화 {r.Epi / (double)J:0.0}종  덱 {r.Owned / (double)J:0.0}장");
                if (useGear) lines.Add($"      전투 MVP: {Names(r.Mvp)}   |   여정 MVP: {Names(r.JourneyMvp)}");
            }
            Say(string.Join("\n", lines));
        }

        // ───────────────────────── 5. 최종 보스 (아멜칸토, 2026-11-27) ─────────────────────────
        /// <summary>
        /// 지도 여정을 강철 증기룡까지 자동으로 깬 뒤 (장비 장착) 같은 파티로 최종 보스에 도전.
        /// variants: "hp,aoe,big,gauge,heal,strike,purgeHeal" 묶음 여러 개 (뒤쪽은 빼면 지금 값, 묶음이 없으면 전부 지금 값).
        /// heal = 일격 뒤 자힐 비율, purgeHeal = 흡수한 카드 1장당 회복 비율. 같은 시드라 변형마다 최종 보스 직전 상태는 같음
        /// </summary>
        /// <param name="detailParty">파티 이름에 이 글자가 들어간 파티는 여정마다 한 줄씩 (결과 · 시간 · 끝났을 때 보스 체력 · 가장 낮았던 보스 체력 · 보스 회복량)</param>
        public static void RunFinal(int journeys, IList<string> variants, Action<string> output, string detailParty = null)
        {
            log = output;
            Cancel = false;
            CardLibrary.AllDerivatives().ToList(); var _ = CardLibrary.EngineCard; _ = CardLibrary.CapsuleCard; _ = CardLibrary.FullRepairCard; var __ = Equipment.All;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            if (variants == null || variants.Count == 0)
                variants = new[] { string.Format(inv, "{0},{1},{2},{3},{4},{5},{6}", Encounters.FinalHp, Encounters.FinalAoe, Encounters.FinalAoeBig,
                    Encounters.FinalGauge, Encounters.FinalHealPct, Encounters.FinalStrike, Encounters.FinalPurgeHealPct) };
            var all = Parties.Where(p => p.ids == null || !p.ids.Contains(CardLibrary.Nayu)).ToArray(); // 나유시우스는 이 보스의 보상이라 뺌
            var lines = new List<string> { $"[final] 최종 보스: 파티마다 {journeys}여정 (장비 장착), 강철 증기룡까지 깬 여정만 도전" };
            foreach (var v in variants)
            {
                var f = v.Split(',');
                Encounters.FinalHp = int.Parse(f[0]); Encounters.FinalAoe = int.Parse(f[1]); Encounters.FinalAoeBig = int.Parse(f[2]);
                Encounters.FinalGauge = float.Parse(f[3], inv);
                Encounters.FinalHealPct = float.Parse(f[4], inv);
                if (f.Length > 5) Encounters.FinalStrike = int.Parse(f[5]);
                if (f.Length > 6) Encounters.FinalPurgeHealPct = float.Parse(f[6], inv);
                var res = new (int reach, int win, int wipe, int timeout, double sec, double bossLeft, double allyLeft, double purged, double dealt)[all.Length];
                var detail = new List<string>[all.Length];
                Jobs(all.Length, n =>
                {
                    var (label, ids, leader) = all[n];
                    var r = res[n];
                    bool wantDetail = detailParty != null && label.Contains(detailParty);
                    if (wantDetail) detail[n] = new List<string>();
                    for (int j = 0; j < journeys && !Cancel; j++)
                    {
                        var rng = new Random(9000 + j);
                        var run = NewRun(ids, leader);
                        run.Map = JourneyMap.Generate(500 + j);
                        if (!AutoJourney(run, rng, j)) continue;
                        r.reach++;
                        if (run.NeedsNewLeader) run.SetLeader(run.ActiveParty()[0]);
                        Check(run.Map.StartFinalBoss(), "final boss start");
                        var b = Battle.CreatePrototype(j * 1000 + 99, run);
                        Check(b.Rules != null && b.Enemies.Count == 1, "final boss rules");
                        b.Start();
                        var ai = new AutoPlayer();
                        int guard = 0;
                        bool leaked = false;
                        var bossUnit = b.Enemies[0];
                        int lowest = bossUnit.Hp, bossHealed = 0;
                        b.Healed += (u, h, s) => { if (u == bossUnit) bossHealed += h; };
                        while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 400000 && !Cancel)
                        {
                            ai.Update(b, 0.05f); b.Tick(0.05f);
                            lowest = Math.Min(lowest, bossUnit.Hp);
                            // 버프 차단: 지속 효과 · 지속 회복 · 방호 강화가 한 번도 걸리면 안 됨
                            if (!leaked && b.Result == BattleResult.None && (b.OverclockTimer > 0f || b.LinkTimer > 0f || b.InnerTimer > 0f || b.EchoTimer > 0f
                                || b.CriticalTimer > 0f || b.GuardTimer > 0f || b.UpdateTimer > 0f || b.Allies.Any(a => a.Hots.Count > 0)))
                            { leaked = true; Check(false, $"final boss buff leak ({label}, {b.Time:0}s)"); }
                        }
                        var boss = b.Enemies[0];
                        r.sec += b.Time; r.purged += b.PurgedCards; r.dealt += b.TotalDamage;
                        if (b.Result == BattleResult.Victory)
                        {
                            r.win++;
                            r.allyLeft += b.Allies.Sum(a => a.Hp) / (double)b.Allies.Sum(a => a.MaxHp);
                            Check(run.Map.FinalBossDefeated && !run.Map.FinalBossFight, "final boss defeated flag");
                        }
                        else
                        {
                            r.bossLeft += boss.HpRatio;
                            if (b.Time >= 600f) r.timeout++; else r.wipe++;
                        }
                        if (wantDetail)
                            detail[n].Add($"      여정 {j + 1,2}: {(b.Result == BattleResult.Victory ? "승리" : b.Time >= 600f ? "시간초과" : "전멸")} {b.Time,4:0}초  " +
                                          $"끝 체력 {boss.Hp}/{boss.MaxHp} ({100.0 * boss.Hp / boss.MaxHp:0.0}%)  가장 낮았던 체력 {lowest} ({100.0 * lowest / boss.MaxHp:0.0}%)  " +
                                          $"준 피해 {b.TotalDamage}  보스 회복 {bossHealed}  흡수 {b.PurgedCards}장");
                    }
                    res[n] = r;
                });
                if (Cancel) return;
                lines.Add($"[final {v}]");
                for (int n = 0; n < all.Length; n++)
                {
                    var r = res[n];
                    int lost = r.wipe + r.timeout;
                    lines.Add($"   {all[n].label}: 도전 {r.reach} · 승리 {r.win} (전멸 {r.wipe} · 시간초과 {r.timeout})  평균 {(r.reach > 0 ? r.sec / r.reach : 0):0}초" +
                              $"  이겼을 때 남은 아군 체력 {(r.win > 0 ? 100 * r.allyLeft / r.win : 0):0}%  졌을 때 남은 보스 체력 {(lost > 0 ? 100 * r.bossLeft / lost : 0):0}%" +
                              $"  소멸 {(r.reach > 0 ? r.purged / r.reach : 0):0.0}장  준 피해 {(r.reach > 0 ? r.dealt / r.reach : 0):0}");
                    if (detail[n] != null) lines.AddRange(detail[n]);
                }
            }
            Say(string.Join("\n", lines));
        }

        /// <summary>지도 여정을 보스(강철 증기룡)까지 무작위 길로 자동 진행 (장비는 추천대로 장착). 보스까지 깼으면 true</summary>
        static bool AutoJourney(RunState run, Random rng, int j)
        {
            while ((!run.Map.BossCleared || run.Map.ActCleared) && !Cancel)
            {
                if (run.Map.ActCleared) { run.AdvanceAct(700 + j); continue; } // 2막으로 (2026-11-29)
                var options = run.Map.Reachable();
                if (options.Count == 0) return false;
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
                    if (b.Result != BattleResult.Victory) return false;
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
                            if (who != null) run.Equip(who, loot);
                            else run.Cogs += Equipment.ExtractValue;
                        });
                }
                while (run.PromoteLoot())
                {
                    var who = Equipment.Recommend(run, run.PendingLoot);
                    if (who != null) run.Equip(who, run.PendingLoot);
                    else run.Cogs += Equipment.ExtractValue;
                    run.PendingLoot = null;
                }
            }
            return run.Map.BossCleared;
        }

        // ───────────────────────── 6. 세이브 데이터 도전 13스테이지 (2026-12-01) ─────────────────────────
        /// <summary>
        /// 1. 구성: 스테이지 13개가 각각 3웨이브인지, 웨이브의 적이 여정(많아야 3기)보다 많은지, 수치가 여정 끝의 2배인지 (여정 쪽 전투를 실제로 만들어서 비교)
        /// 2. 진행: 스테이지마다 전투를 끝까지 돌림. 아군은 쓰러지지 않게 하고 웨이브가 오래 걸리면 남은 적을 강제로 쓰러뜨려서,
        ///    웨이브 3개 → 승리까지 멈춤 없이 가는지 봄. 13스테이지는 아멜칸토의 행동 순서 · 손패 소멸 · 규칙이 웨이브 3에서 실제로 도는지 확인
        /// 3. 실전 (journeys > 0): 여정을 끝까지 깬 파티(장비 장착)를 세이브로 만들어 스테이지 1~13에 기본 오토로 도전 (치트 없음) → 스테이지별 승률
        /// 실패한 확인의 수를 돌려줌. 콘솔: _balance_sim challenge [여정 수]
        /// </summary>
        public static int RunChallenge(int journeys, Action<string> output)
        {
            log = output;
            fails = 0;
            Cancel = false;
            CardLibrary.AllDerivatives().ToList(); var _ = CardLibrary.EngineCard; _ = CardLibrary.CapsuleCard; _ = CardLibrary.FullRepairCard; var __ = Equipment.All;
            Case("도전 구성", ChallengeLayout);
            Case("도전 진행", ChallengeProgress);
            Say($"[challenge] 구성 · 진행 점검 끝, fails={fails}");
            if (journeys > 0 && !Cancel) ChallengeReal(journeys);
            Say(Cancel ? "[challenge] 중단됨" : $"[challenge] all done, total fails={fails}");
            return fails;
        }

        static string BaseName(string name) =>
            name.Length > 2 && name[name.Length - 2] == ' ' && name[name.Length - 1] >= 'A' && name[name.Length - 1] <= 'Z' ? name.Substring(0, name.Length - 2) : name;

        static string WaveText(List<Unit> wave) => string.Join(" + ", wave.GroupBy(u => (BaseName(u.Name), u.MaxHp, u.AttackDamage, u.AoeDamage)).Select(g =>
        {
            var u = g.First();
            string atk = u.Rules != null ? "광역 " + string.Join("/", u.Rules.Pattern.Where(m => m.Kind == BossMoveKind.Aoe).Select(m => m.Damage))
                : u.AttackDamage + (u.AoeDamage > 0 ? $"·광역 {u.AoeDamage}" : "") + (u.Cpu != null ? $"·과부하 {u.Cpu.OverloadDamage}" : "");
            return $"{g.Key.Item1}{(g.Count() > 1 ? "×" + g.Count() : "")}({u.MaxHp}/{atk})";
        }));

        static void ChallengeLayout()
        {
            // 여정 끝 기준값: 2막 마지막 층(30층)의 전투를 실제로 만들어서 모음. 기믹 적은 몸의 수치만 봄
            var journeyEnd = new HashSet<(int, int, int)>();              // 보통 적 · 정예 (체력, 공격, 광역)
            var byName = new Dictionary<string, HashSet<(int, int, int)>>();
            for (int seed = 1; seed <= 60; seed++)
                foreach (var kind in new[] { NodeKind.Battle, NodeKind.Elite })
                    for (int tier = 1; tier <= 3; tier++)
                        for (int variant = 0; variant < Encounters.NormalVariants; variant++)
                        {
                            var node = new MapNode { Kind = kind, Act = 2, Layer = JourneyMap.Layers - 1, Tier = tier, Variant = variant, Waves = 3, Seed = seed * 7 + tier };
                            var enc = Encounters.ForNode(node);
                            for (int w = 0; w < enc.WaveCount; w++)
                                foreach (var u in enc.WaveUnits(w))
                                {
                                    Check(enc.WaveUnits(w).Count <= 3, "journey wave larger than 3");
                                    var stat = (u.MaxHp, u.AttackDamage, u.AoeDamage);
                                    journeyEnd.Add(stat);
                                    if (u.Gimmick != Gimmick.None) continue;
                                    if (!byName.TryGetValue(BaseName(u.Name), out var set)) byName[BaseName(u.Name)] = set = new HashSet<(int, int, int)>();
                                    set.Add(stat);
                                }
                        }
            Unit JourneyBoss(int act, Func<Unit, bool> pick)
            {
                var enc = Encounters.ForNode(new MapNode { Kind = NodeKind.Boss, Act = act, Layer = JourneyMap.Layers - 1, Tier = 3, Waves = 3, Seed = 11 });
                return enc.WaveUnits(enc.WaveCount - 1).First(pick);
            }
            var dragon = JourneyBoss(1, u => u.IsBoss);
            var dragonDrone = JourneyBoss(1, u => !u.IsBoss);
            var cpu = JourneyBoss(2, u => u.Cpu != null);
            var amel = Encounters.FinalBoss().Enemies[0];
            Check(ChallengeRun.Depth == 29 && ChallengeRun.StageCount == 13 && ChallengeRun.Power == 2f, "challenge constants");
            Say($"[challenge] 기준 (여정 끝): 층 보정 30층 = 체력 ×{1f + Encounters.DepthHp * ChallengeRun.Depth:0.##} · 공격 ×{1f + Encounters.DepthDamage * ChallengeRun.Depth:0.##}, " +
                $"강철 증기룡 {dragon.MaxHp}/{dragon.AttackDamage}·광역 {dragon.AoeDamage}, CPU {cpu.MaxHp}/{cpu.AttackDamage}·과부하 {cpu.Cpu.OverloadDamage}, " +
                $"아멜칸토 {amel.MaxHp}/광역 {string.Join("/", amel.Rules.Pattern.Where(m => m.Kind == BossMoveKind.Aoe).Select(m => m.Damage))}  → 도전은 전부 ×{ChallengeRun.Power:0.#}");

            bool sawDragon = false, sawCpu = false, sawAmel = false;
            int prevTotal = 0;
            for (int s = 0; s < ChallengeRun.StageCount; s++)
            {
                var enc = Encounters.Challenge(s);
                Check(enc.WaveCount == 3, $"stage {s + 1}: waves {enc.WaveCount}");
                var again = Encounters.Challenge(s);
                int total = 0;
                var ids = new HashSet<string>();
                for (int w = 0; w < enc.WaveCount; w++)
                {
                    var wave = enc.WaveUnits(w);
                    total += wave.Count;
                    bool amelWave = wave.Any(u => u.Rules != null);
                    Check(amelWave ? wave.Count == 1 : wave.Count >= 4 && wave.Count <= 6, $"stage {s + 1} wave {w + 1}: {wave.Count} enemies");
                    Check(wave.Select(u => u.Name).Distinct().Count() == wave.Count, $"stage {s + 1} wave {w + 1}: duplicate names");
                    Check(wave.Select(u => u.Name + u.MaxHp).SequenceEqual(again.WaveUnits(w).Select(u => u.Name + u.MaxHp)), $"stage {s + 1} wave {w + 1}: not deterministic");
                    foreach (var u in wave)
                    {
                        Check(ids.Add(u.Id), $"stage {s + 1}: duplicate id {u.Id}");
                        Check(u.Alive && u.Hp == u.MaxHp && u.IsEnemy && u.GaugeMax > 0f && u.Gauge < u.GaugeMax, $"stage {s + 1}: bad unit {u.Name}");
                        var half = (u.MaxHp / 2, u.AttackDamage / 2, u.AoeDamage / 2);
                        bool even = u.MaxHp % 2 == 0 && u.AttackDamage % 2 == 0 && u.AoeDamage % 2 == 0;
                        if (u.Rules != null)
                        {
                            sawAmel = true;
                            var r = u.Rules; var o = amel.Rules;
                            Check(u.MaxHp == amel.MaxHp * 2 && u.GaugeMax == amel.GaugeMax && u.IsBoss, $"amelcanto hp {u.MaxHp} gauge {u.GaugeMax}");
                            Check(r.Pattern.Count == o.Pattern.Count, "amelcanto pattern length");
                            for (int i = 0; i < Math.Min(r.Pattern.Count, o.Pattern.Count); i++)
                                Check(r.Pattern[i].Kind == o.Pattern[i].Kind && r.Pattern[i].Name == o.Pattern[i].Name && r.Pattern[i].Damage == o.Pattern[i].Damage * 2
                                      && r.Pattern[i].HealPct == o.Pattern[i].HealPct, $"amelcanto move {i}: {r.Pattern[i].Name} {r.Pattern[i].Damage}");
                            Check(r.HandCostUp == o.HandCostUp && r.StatusImmune == o.StatusImmune && r.DamageTakenCut == o.DamageTakenCut && r.BlockBuffs == o.BlockBuffs
                                  && r.RestoreCut == o.RestoreCut && r.NaturalSpeedMul == o.NaturalSpeedMul && r.PurgeWarn == o.PurgeWarn && r.PurgeDelay == o.PurgeDelay
                                  && r.DiscardCooldown == o.DiscardCooldown && r.PurgeHealPct == o.PurgeHealPct, "amelcanto rules changed");
                            Check(s == ChallengeRun.StageCount - 1 && w == 2, "amelcanto must be the last wave of the last stage");
                        }
                        else if (u.Cpu != null)
                        {
                            sawCpu = true;
                            Check(u.MaxHp == cpu.MaxHp * 2 && u.AttackDamage == cpu.AttackDamage * 2 && u.Cpu.OverloadDamage == cpu.Cpu.OverloadDamage * 2
                                  && u.Cpu.Step == cpu.Cpu.Step && u.Cpu.MarkMul == cpu.Cpu.MarkMul, $"cpu {u.MaxHp}/{u.AttackDamage}/{u.Cpu.OverloadDamage}");
                        }
                        else if (u.IsBoss)
                        {
                            sawDragon = true;
                            Check(u.MaxHp == dragon.MaxHp * 2 && u.AttackDamage == dragon.AttackDamage * 2 && u.AoeDamage == dragon.AoeDamage * 2 && u.AoeEvery == dragon.AoeEvery,
                                $"dragon {u.MaxHp}/{u.AttackDamage}/{u.AoeDamage}");
                        }
                        else if (u.Gimmick != Gimmick.None)
                            Check(even && journeyEnd.Contains(half), $"stage {s + 1}: gimmick {u.Name} {u.MaxHp}/{u.AttackDamage} is not 2x a journey-end enemy");
                        else if (half == (dragonDrone.MaxHp, dragonDrone.AttackDamage, dragonDrone.AoeDamage) && wave.Any(x => x.IsBoss && x.Cpu == null)) { } // 증기룡의 호위 드론 (지도 보스 보정 × 2)
                        else
                            Check(even && byName.TryGetValue(BaseName(u.Name), out var set) && set.Contains(half),
                                $"stage {s + 1}: {u.Name} {u.MaxHp}/{u.AttackDamage}/{u.AoeDamage} is not 2x the journey-end value");
                    }
                }
                if (s < ChallengeRun.StageCount - 1) // 13스테이지(보스 러시)는 아멜칸토가 혼자라 수가 줄어듦
                {
                    Check(total >= prevTotal - 1, $"stage {s + 1}: enemy count drops {prevTotal} -> {total}");
                    prevTotal = total;
                }
                Say($"[challenge] {s + 1,2} {enc.Name} ({enc.Kind}) · 적 {total}기 · 정예 {Enumerable.Range(0, 3).Sum(w => enc.WaveUnits(w).Count(u => u.IsElite))}" +
                    $" · 기믹 {Enumerable.Range(0, 3).Sum(w => enc.WaveUnits(w).Count(u => u.Gimmick != Gimmick.None))} · 보스 {Enumerable.Range(0, 3).Sum(w => enc.WaveUnits(w).Count(u => u.IsBoss))}\n" +
                    string.Join("\n", Enumerable.Range(0, 3).Select(w => $"        W{w + 1}: {WaveText(enc.WaveUnits(w))}")));
            }
            Check(sawDragon && sawCpu && sawAmel, "every boss must appear");
            var last = Encounters.Challenge(ChallengeRun.StageCount - 1);
            Check(last.WaveUnits(0).Any(u => u.IsBoss && u.Cpu == null && u.Rules == null) && last.WaveUnits(1).Any(u => u.Cpu != null) && last.WaveUnits(2).Any(u => u.Rules != null),
                "stage 13 must be dragon -> cpu -> amelcanto");
            // 여정 쪽 수치는 그대로여야 함 (도전을 만들면서 여정의 최종 보스가 바뀌지 않음)
            var after = Encounters.FinalBoss().Enemies[0];
            Check(after.MaxHp == Encounters.FinalHp && after.Rules.Pattern[1].Damage == Encounters.FinalStrike, "journey final boss changed");
        }

        /// <summary>모든 카드를 다 모은 파티의 세이브 (진행 점검용)</summary>
        static List<CharSave> FullSaves(string[] ids, string leader)
        {
            var run = NewRun(ids, leader);
            foreach (var ch in run.Party)
                foreach (var d in ch.Cards)
                    if (run.InCardPool(ch, d)) run.Owned[d.Id] = d.Copies;
            var saves = run.Party.Select(ch => CharSave.From(run, ch, "점검", new DateTime(2026, 12, 1))).ToList();
            saves = saves.OrderBy(s => s.charId == run.LeaderId ? 0 : 1).ToList(); // 첫 세이브가 리더
            return saves;
        }

        static void ChallengeProgress()
        {
            var teams = new[] { (CardLibrary.DefaultPartyIds, CardLibrary.DefaultLeaderId), (new[] { "rose", "iso", "mari", "luci" }, "luci"), (new[] { "cols", "iso", "beast", "cast" }, "cols") };
            double slowest = 0; string slowestWhat = "";
            var lines = new List<string>();
            for (int s = 0; s < ChallengeRun.StageCount && !Cancel; s++)
            {
                int stage = s;
                for (int t = 0; t < teams.Length && !Cancel; t++)
                {
                    Progress?.Invoke($"도전 진행 {s + 1}/{ChallengeRun.StageCount}");
                    var saves = FullSaves(teams[t].Item1, teams[t].Item2);
                    var run = RunState.FromSaves(saves, stage);
                    Check(run.Challenge != null && run.Challenge.Stage == stage && !run.Challenge.Cleared && run.Challenge.Saves.Count == saves.Count && run.LeaderId == teams[t].Item2, $"stage {s + 1}: FromSaves");
                    var b = Battle.CreatePrototype(4000 + s * 10 + t, run);
                    Check(b.WaveCount == 3 && b.Encounter.Name == Encounters.Challenge(stage).Name, $"stage {s + 1}: battle waves {b.WaveCount}");
                    var incoming = new List<int>(); var started = new List<int>();
                    var moves = new List<string>();
                    int purgeWarned = 0, purged = 0, bossHeals = 0, forced = 0, cpuOverloads = 0;
                    b.WaveIncoming += (w, total) => { incoming.Add(w); Check(total == 3, "incoming total"); };
                    b.WaveStarted += w => started.Add(w);
                    b.EnemyActed += (u, name) => { if (u.Rules != null) moves.Add(name); if (u.Cpu != null && name == "과부하 방출") cpuOverloads++; };
                    b.HandPurgeWarned += (u, sec) => purgeWarned++;
                    b.HandPurged += (u, gone) => purged++;
                    b.Healed += (u, h, sh) => { if (u.Rules != null) bossHeals++; };
                    b.Start();
                    var ai = new AutoPlayer();
                    var sw = new System.Diagnostics.Stopwatch();
                    int guard = 0, lastWave = 0;
                    float waveStart = 0f;
                    bool amelSeen = false, arrivalChecked = false;
                    while (b.Result == BattleResult.None && guard++ < 400000 && !Cancel)
                    {
                        // 진행만 보는 점검: 아군은 쓰러지지 않음. 체력 · 보호막 수치를 부풀리면 루시프 등가 역전(체력 + 보호막만큼 고정 피해)이 커지므로
                        // 수치는 그대로 두고 받는 피해를 1로 만드는 차폐(콜스틴 방전 회로)를 계속 채움
                        foreach (var a in b.Allies) { a.Hp = a.MaxHp; a.Barrier = 99; }
                        sw.Restart();
                        ai.Update(b, 0.05f);
                        b.Tick(0.05f);
                        double ms = sw.Elapsed.TotalMilliseconds;
                        if (ms > slowest) { slowest = ms; slowestWhat = $"스테이지 {s + 1} 웨이브 {b.Wave + 1} t={b.Time:0.0}"; }
                        if (b.Wave != lastWave) { lastWave = b.Wave; waveStart = b.Time; }
                        if (b.InWaveBreak || b.Result != BattleResult.None) continue;
                        var boss = b.Enemies.FirstOrDefault(e => e.Rules != null && e.Alive);
                        if (boss != null)
                        {
                            amelSeen = true;
                            Check(b.Rules == boss.Rules && b.Wave == 2 && b.Enemies.Count == 1, "amelcanto wave rules");
                            if (!arrivalChecked) // 앞 웨이브에서 걸어 둔 것(아래)이 도착하면서 정리됐는지
                            {
                                arrivalChecked = true;
                                Check(b.ActivePartyBuffs().Count == 0 && b.GuardTimer <= 0f && b.UpdateTimer <= 0f && b.Allies.All(a => a.Hots.Count == 0), "buffs must be cleared when amelcanto arrives");
                                Check(b.Allies.All(a => a.Shield == 500), $"carried shields must be cut 1000 -> 500: {string.Join(",", b.Allies.Select(a => a.Shield))}");
                                Check(b.DiscardCooldown <= boss.Rules.DiscardCooldown + 0.001f, $"discard cooldown {b.DiscardCooldown}");
                                int before = boss.Hp;
                                b.DealDamage(boss, 1000, DamageType.None, null);
                                Check(before - boss.Hp > 0 && before - boss.Hp <= 400, $"amelcanto damage cut: 1000 -> {before - boss.Hp}");
                            }
                            // 버프 차단: 싸우는 동안 한 번도 걸리면 안 됨 (원래 최종 보스 점검과 같은 조건)
                            Check(b.OverclockTimer <= 0f && b.LinkTimer <= 0f && b.InnerTimer <= 0f && b.EchoTimer <= 0f && b.CriticalTimer <= 0f && b.GuardTimer <= 0f && b.UpdateTimer <= 0f
                                  && b.Allies.All(a => a.Hots.Count == 0), $"buff leak during amelcanto ({b.Time:0}s)");
                        }
                        float hold = boss != null ? 92f : 45f; // 아멜칸토는 행동 13번(순서표 2바퀴 반)을 보고 나서
                        if (b.Time - waveStart < hold) continue;
                        if (b.Wave == 1 && b.WaveCount == 3 && stage == ChallengeRun.StageCount - 1) // 13스테이지: 아멜칸토가 오기 직전에 버프 · 보호막 · 버리기 쿨다운을 걸어 둠
                        {
                            b.OverclockTimer = b.LinkTimer = b.InnerTimer = b.EchoTimer = b.CriticalTimer = b.GuardTimer = b.UpdateTimer = 30f;
                            foreach (var a in b.Allies) { a.Shield = 1000; a.Hots.Add(new HealOverTime { Pct = 0.01f, TicksLeft = 30 }); }
                            b.DiscardCooldown = 25f;
                        }
                        foreach (var e in b.Enemies.ToList()) // 오래 걸리면 남은 적을 강제로 쓰러뜨림
                        {
                            if (!e.Alive) continue;
                            forced++;
                            for (int k = 0; k < 40 && e.Alive; k++) b.DealDamage(e, 100000000, DamageType.None, null, true);
                            if (e.Alive) e.Hp = 0;
                        }
                    }
                    if (Cancel) return;
                    Check(b.Result == BattleResult.Victory, $"stage {s + 1} team {t}: result {b.Result} at wave {b.Wave + 1}, t={b.Time:0}");
                    Check(incoming.SequenceEqual(new[] { 0, 1, 2 }) && started.SequenceEqual(new[] { 1, 2 }), $"stage {s + 1}: wave events {string.Join(",", incoming)} / {string.Join(",", started)}");
                    Check(run.Challenge.Cleared && run.BattlesWon == 1, $"stage {s + 1}: cleared flag");
                    if (stage == ChallengeRun.StageCount - 1)
                    {
                        var pattern = Encounters.FinalBoss().Enemies[0].Rules.Pattern.Select(m => m.Name).ToList();
                        Check(amelSeen && moves.Count >= 10, $"amelcanto acted {moves.Count} times");
                        for (int i = 0; i < moves.Count; i++) Check(moves[i] == pattern[i % pattern.Count], $"amelcanto action {i + 1}: {moves[i]}");
                        Check(purgeWarned >= 2 && purged >= 2 && bossHeals >= 2, $"amelcanto purge warned {purgeWarned} purged {purged} heals {bossHeals}");
                        lines.Add($"        13스테이지 아멜칸토 (파티 {t + 1}): 행동 {moves.Count}번 [{string.Join(" → ", moves.Take(6))} …] · 손패 소멸 예고 {purgeWarned} · 소멸 {purged} · 자힐 {bossHeals}번 · 흡수 {b.PurgedCards}장");
                    }
                    if (t == 0) lines.Add($"        {s + 1,2} {b.Encounter.Name}: 웨이브 3개 → {b.Result} · 전투 시간 {b.Time:0}초 · 강제 처치 {forced}기 · 스스로 잡은 적 {Enumerable.Range(0, 3).Sum(w => b.Encounter.WaveUnits(w).Count) - forced}기" +
                                           (cpuOverloads > 0 ? $" · CPU 과부하 {cpuOverloads}번" : ""));
                }
            }
            Check(slowest < 5000, $"slow action {slowest:0}ms: {slowestWhat}");
            Say($"[challenge] 진행 점검: 스테이지 {ChallengeRun.StageCount}개 × 파티 {teams.Length}개 (아군 무적 · 웨이브가 45초를 넘기면 남은 적 강제 처치). 가장 오래 걸린 동작 {slowest:0.0}ms ({slowestWhat})\n" + string.Join("\n", lines));
        }

        /// <summary>실전: 여정을 끝까지 깬 파티를 세이브로 만들어 스테이지마다 기본 오토로 도전 (치트 없음)</summary>
        static void ChallengeReal(int J)
        {
            var all = Parties.Where(p => p.ids == null || !p.ids.Contains(CardLibrary.Nayu)).ToArray(); // 나유시우스는 최종 보상이라 뺌
            int S = ChallengeRun.StageCount;
            var win = new int[all.Length, S]; var tries = new int[all.Length]; var wavesDone = new double[all.Length, S]; var secs = new double[all.Length, S];
            var bossLeft = new double[all.Length]; var bossReached = new int[all.Length];
            Jobs(all.Length * J, n =>
            {
                int p = n / J, j = n % J;
                var (label, ids, leader) = all[p];
                var rng = new Random(9000 + j);
                var run = NewRun(ids, leader);
                run.Map = JourneyMap.Generate(500 + j);
                if (!AutoJourney(run, rng, j) || Cancel) return;
                var saves = run.Party.OrderBy(c => c.Id == run.LeaderId ? 0 : 1).Select(c => CharSave.From(run, c, label, new DateTime(2026, 12, 1))).ToList();
                lock (gate) tries[p]++;
                for (int s = 0; s < S && !Cancel; s++)
                {
                    var crun = RunState.FromSaves(saves, s);
                    var b = Battle.CreatePrototype(j * 1000 + 300 + s, crun);
                    b.Start();
                    var ai = new AutoPlayer();
                    int guard = 0;
                    while (b.Result == BattleResult.None && b.Time < 900f && guard++ < 600000 && !Cancel) { ai.Update(b, 0.05f); b.Tick(0.05f); }
                    lock (gate)
                    {
                        if (b.Result == BattleResult.Victory) win[p, s]++;
                        wavesDone[p, s] += b.Wave + (b.Result == BattleResult.Victory ? 1 : 0);
                        secs[p, s] += b.Time;
                        if (s == S - 1 && b.Wave == 2) { bossReached[p]++; bossLeft[p] += b.Enemies[0].HpRatio; }
                    }
                }
            });
            if (Cancel) return;
            var lines = new List<string> { $"[challenge] 실전: 여정 30층을 끝까지 깬 파티(장비 장착)의 세이브 4개로 스테이지마다 기본 오토 도전, 파티마다 여정 {J}번 중 완주한 것만. 칸 = 승리/도전 (평균 깬 웨이브 수)" };
            lines.Add("        파티 \\ 스테이지: " + string.Join("  ", Enumerable.Range(1, S).Select(s => $"{s,7}")));
            for (int p = 0; p < all.Length; p++)
                lines.Add($"        {all[p].label} (완주 {tries[p]}/{J}): " + string.Join("  ", Enumerable.Range(0, S).Select(s => tries[p] == 0 ? "      -" : $"{win[p, s]}/{tries[p]}({wavesDone[p, s] / tries[p]:0.0})")) +
                          (bossReached[p] > 0 ? $"   · 13스테이지에서 아멜칸토까지 간 {bossReached[p]}번, 끝났을 때 아멜칸토 체력 평균 {100 * bossLeft[p] / bossReached[p]:0}%" : ""));
            int totalTries = tries.Sum();
            lines.Add("        합계 승률: " + string.Join("  ", Enumerable.Range(0, S).Select(s => totalTries == 0 ? "-" : $"{s + 1}:{100.0 * Enumerable.Range(0, all.Length).Sum(p => win[p, s]) / totalTries:0}%")));
            Say(string.Join("\n", lines));
        }

        /// <summary>일 count개를 전용 스레드 몇 개에 나눠서 돌림 (에디터에서 스레드 풀을 쓰면 스크립트 컴파일이 밀려서 멈춘 것처럼 보임)</summary>
        static void Jobs(int count, Action<int> body)
        {
            int next = -1;
            Exception error = null;
            var threads = new List<Thread>();
            int n = Math.Max(1, Math.Min(12, Environment.ProcessorCount - 2));
            for (int t = 0; t < n; t++)
            {
                var th = new Thread(() =>
                {
                    try
                    {
                        int i;
                        while (!Cancel && (i = Interlocked.Increment(ref next)) < count) body(i);
                    }
                    catch (Exception e) { lock (gate) error = error ?? e; }
                }, 16 * 1024 * 1024) { IsBackground = true, Name = "JourneyCheck worker", Priority = System.Threading.ThreadPriority.BelowNormal };
                threads.Add(th);
                th.Start();
            }
            foreach (var th in threads) th.Join();
            if (error != null) Check(false, $"worker: {error.GetType().Name} {error.Message}\n{error.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}");
        }
    }
}
