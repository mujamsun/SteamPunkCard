using System;
using System.Collections.Generic;
using System.Linq;
using SteamPunkCard.Battle;

// 2026-11-29: 기본덱에서 카드가 끝없이 뽑히는 상황 측정 (손패 15장 막힘 · 리사이클 · 오버클럭 유지율)
static class DrawLoopSim
{
    // 지도 여정 (1막 + 2막): JourneyCheck.AutoJourney와 같은 흐름에 측정만 붙임
    public static void RunMap(int J)
    {
        var _e = Equipment.All;
        var rows = new SortedDictionary<string, List<double[]>>();
        int cleared = 0;
        for (int j = 0; j < J; j++)
        {
            var rng = new Random(9000 + j);
            var p = new PartyPreset { members = CardLibrary.DefaultPartyIds.ToList(), leader = CardLibrary.DefaultLeaderId };
            p.Normalize();
            var run = p.CreateRun(-1, prototype: false);
            run.Map = JourneyMap.Generate(500 + j);
            bool dead = false;
            while ((!run.Map.BossCleared || run.Map.ActCleared) && !dead)
            {
                if (run.Map.ActCleared) { run.AdvanceAct(700 + j); continue; }
                var options = run.Map.Reachable();
                if (options.Count == 0) break;
                var node = options[rng.Next(options.Count)];
                run.Map.Enter(node);
                if (node.IsFight)
                {
                    if (run.NeedsNewLeader) run.SetLeader(run.ActiveParty()[0]);
                    var b = Battle.CreatePrototype(j * 1000 + node.Depth, run);
                    var m = Measure(b);
                    string key = $"{run.Map.Act}막 " + (node.Kind == NodeKind.Boss ? "15 보스" : node.Layer < 5 ? "01-05" : node.Layer < 10 ? "06-10" : "11-14");
                    if (!rows.TryGetValue(key, out var l)) rows[key] = l = new List<double[]>();
                    l.Add(m);
                    if (b.Result != BattleResult.Victory) dead = true;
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
            if (run.Map.BossCleared && !dead) cleared++;
        }
        Console.WriteLine($"여정 {J}회 · 끝까지 {cleared}회");
        Print(rows.Select(kv => (kv.Key, kv.Value)));
    }

    static double[] Measure(Battle b)
    {
        int draws = 0, overflow = 0, recycles = 0, plays = 0, ocPlays = 0, enginePlays = 0;
        var drawTimes = new List<float>();
        b.CardEnteredHand += (c, s) => { draws++; drawTimes.Add(b.Time); };
        b.CardOverflowed += (c, s) => { draws++; overflow++; drawTimes.Add(b.Time); };
        b.Recycled += _ => recycles++;
        b.CardPlayed += (c, ex) => { plays++; if (c.Def.Id == "r_overclock") ocPlays++; if (c.Def.Id == "d_engine") enginePlays++; };
        b.Start();
        int deck = b.Deck.Count + b.Hand.Count + b.Discard.Count;
        var ai = new AutoPlayer();
        float full = 0f, oc = 0f;
        int guard = 0;
        while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 400000)
        {
            ai.Update(b, 0.05f); b.Tick(0.05f);
            if (b.Hand.Count >= BattleConfig.AbsoluteHandCap) full += 0.05f;
            if (b.OverclockTimer > 0f) oc += 0.05f;
        }
        int best = 0, lo = 0;
        for (int hi = 0; hi < drawTimes.Count; hi++) { while (drawTimes[hi] - drawTimes[lo] > 1f) lo++; best = Math.Max(best, hi - lo + 1); }
        float t = Math.Max(0.05f, b.Time);
        return new double[] { t, draws, draws / t, best, overflow, recycles, plays, 100 * full / t, 100 * oc / t, b.MaxHandSeen, ocPlays, enginePlays, b.Result == BattleResult.Victory ? 1 : 0, deck };
    }

    static void Print(IEnumerable<(string key, List<double[]> l)> rows)
    {
        Console.WriteLine("구간\t판수\t승\t덱\t시간\t드로우\t초당\t1초최대\t넘침\t리사이클\t사용\t손15%\t오버클럭%\t최대손패\t오버클럭사용\t최신기관사용");
        foreach (var (key, l) in rows)
        {
            double A(int i) => l.Average(r => r[i]);
            Console.WriteLine($"{key}\t{l.Count}\t{l.Sum(r => r[12])}\t{A(13):0}\t{A(0):0}\t{A(1):0}\t{A(2):0.0}\t{A(3):0}\t{A(4):0}\t{A(5):0}\t{A(6):0}\t{A(7):0}\t{A(8):0}\t{A(9):0}\t{A(10):0}\t{A(11):0}");
        }
    }

    public static void Run(int J)
    {
        int n = Encounters.JourneyLength;
        var rows = new Dictionary<int, List<double[]>>();
        var overclockUses = new Dictionary<string, int>();
        for (int j = 0; j < J; j++)
        {
            var p = new PartyPreset { members = CardLibrary.DefaultPartyIds.ToList(), leader = CardLibrary.DefaultLeaderId };
            p.Normalize();
            p.SetPick("cast", "c_shock");
            var run = p.CreateRun(-1, prototype: false);
            for (int k = 1; k <= n; k++)
            {
                var b = Battle.CreatePrototype(j * 1000 + k, run);
                int draws = 0, overflow = 0, recycles = 0, plays = 0, ocPlays = 0, enginePlays = 0;
                var drawTimes = new List<float>();
                b.CardEnteredHand += (c, s) => { draws++; drawTimes.Add(b.Time); };
                b.CardOverflowed += (c, s) => { draws++; overflow++; drawTimes.Add(b.Time); };
                b.Recycled += _ => recycles++;
                b.CardPlayed += (c, ex) => { plays++; if (c.Def.Id == "r_overclock") ocPlays++; if (c.Def.Id == "d_engine") enginePlays++; };
                b.Start();
                var ai = new AutoPlayer();
                float full = 0f, oc = 0f;
                int guard = 0;
                while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 300000)
                {
                    ai.Update(b, 0.05f); b.Tick(0.05f);
                    if (b.Hand.Count >= BattleConfig.AbsoluteHandCap) full += 0.05f;
                    if (b.OverclockTimer > 0f) oc += 0.05f;
                }
                // 1초 창에서 가장 많이 뽑은 장수
                int best = 0, lo = 0;
                for (int hi = 0; hi < drawTimes.Count; hi++) { while (drawTimes[hi] - drawTimes[lo] > 1f) lo++; best = Math.Max(best, hi - lo + 1); }
                float t = Math.Max(0.05f, b.Time);
                if (!rows.TryGetValue(k, out var l)) rows[k] = l = new List<double[]>();
                l.Add(new double[] { t, draws, draws / t, best, overflow, recycles, plays, 100 * full / t, 100 * oc / t, b.MaxHandSeen, ocPlays, enginePlays, b.Result == BattleResult.Victory ? 1 : 0 });
                if (b.Result != BattleResult.Victory) break;
            }
        }
        Console.WriteLine("층\t판수\t승\t시간\t드로우\t초당\t1초최대\t넘침\t리사이클\t사용\t손15%\t오버클럭%\t최대손패\t오버클럭사용\t최신기관사용");
        foreach (var kv in rows.OrderBy(x => x.Key))
        {
            var l = kv.Value; double A(int i) => l.Average(r => r[i]);
            Console.WriteLine($"{kv.Key}\t{l.Count}\t{l.Sum(r => r[12])}\t{A(0):0}\t{A(1):0}\t{A(2):0.0}\t{A(3):0}\t{A(4):0}\t{A(5):0}\t{A(6):0}\t{A(7):0}\t{A(8):0}\t{A(9):0}\t{A(10):0}\t{A(11):0}");
        }
    }
}
