using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SteamPunkCard.Battle;

static class P
{
    public class R { public string Label; public int Journeys, Full; public float BossTime; public int BossWins; public float BossHp; public int[] Won = new int[6]; public Dictionary<string,long> Dmg = new(); public Dictionary<string,long> HealShield = new(); public float TotalTime; public int Battles; public int Wipes, Timeouts; public long Graft; }

    static R RunParty(string label, string[] ids, string leader, (string ch, string card)[] picks, int journeys)
    {
        var r = new R { Label = label, Journeys = journeys };
        int n = Encounters.JourneyLength;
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
                var ai = new AutoPlayer();
                int guard = 0;
                while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 300000) { ai.Update(b, 0.05f); b.Tick(0.05f); }
                if (b.Result != BattleResult.Victory) { if (b.Time >= 600f) r.Timeouts++; else r.Wipes++; break; }
                r.Won[k]++; r.TotalTime += b.Time; r.Battles++;
                if (k == n) { r.Full++; r.BossTime += b.Time; r.BossWins++; r.BossHp += b.Allies.Sum(a => a.Hp) / (float)b.Allies.Sum(a => a.MaxHp); }
            }
            r.Graft += run.Graft;
            foreach (var kv in run.RunStats.ByChar)
            {
                r.Dmg[kv.Key] = r.Dmg.GetValueOrDefault(kv.Key) + kv.Value.Damage;
                r.HealShield[kv.Key] = r.HealShield.GetValueOrDefault(kv.Key) + kv.Value.Heal + kv.Value.Shield;
            }
        }
        return r;
    }

    static string Fmt(R r) =>
        $"{r.Label}\t{r.Full}/{r.Journeys}\t{(r.BossWins > 0 ? r.BossTime / r.BossWins : 0):0}\t{(r.BossWins > 0 ? 100 * r.BossHp / r.BossWins : 0):0}\t{string.Join(",", r.Won.Skip(1))}\t" +
        string.Join(" ", r.Dmg.OrderByDescending(x => x.Value).Select(x => $"{x.Key}:{x.Value / r.Journeys}")) + "\t" +
        string.Join(" ", r.HealShield.OrderByDescending(x => x.Value).Select(x => $"{x.Key}:{x.Value / r.Journeys}")) + $"	{r.Wipes}	{r.Timeouts}	{(float)r.Graft / r.Journeys:0.0}";

    static void Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        // 지연 초기화되는 정적 파생 카드를 병렬 실행 전에 만들어 둠
        CardLibrary.AllDerivatives().ToList(); var _ = CardLibrary.EngineCard; _ = CardLibrary.CapsuleCard; _ = CardLibrary.FullRepairCard;
        string mode = args.Length > 0 ? args[0] : "time";
        int J = args.Length > 1 ? int.Parse(args[1]) : 40;
        var jobs = new List<(string label, string[] ids, string leader, (string, string)[] picks)>();
        var all = CardLibrary.AllCharacterIds;
        if (mode == "trace")
        {
            var p = new PartyPreset { members = args[2].Split(',').ToList(), leader = args[3] };
            p.Normalize(); p.SetPick("cast","c_shock"); p.SetPick("nayu", args[3]=="nayu"?"n_shuffle":"n_reshuffle");
            var run = p.CreateRun(-1, prototype: false);
            var b = Battle.CreatePrototype(1, run); b.Start();
            var ai = new AutoPlayer(); int guard=0; float next=0;
            while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 300000) {
                ai.Update(b, 0.05f); b.Tick(0.05f);
                if (b.Time >= next) { next += 30f; Console.WriteLine($"t={b.Time:0} cost={b.Cost:0} fuel={b.Fuel} graft={b.Graft} hand={string.Join(",", b.Hand.Select(h=>h.Def.Id))} deck={b.Deck.Count} disc={b.Discard.Count} enemies={string.Join(",", b.Enemies.Select(e=>e.Hp))} leaderReady={b.LeaderReady}"); }
            }
            Console.WriteLine($"result={b.Result} t={b.Time:0}");
            return;
        }
        if (mode == "time")
        {
            jobs.Add(("기본덱", CardLibrary.DefaultPartyIds, CardLibrary.DefaultLeaderId, new[] { ("cast", "c_shock") }));
        }
        else if (mode == "beast")
        {
            for (int a = 0; a < 7; a++) for (int b = a + 1; b < 7; b++) for (int c = b + 1; c < 7; c++) for (int d = c + 1; d < 7; d++)
            {
                var ids = new[] { all[a], all[b], all[c], all[d] };
                if (!ids.Contains("beast") || !ids.Contains("nayu")) continue;
                foreach (var L in ids) jobs.Add(($"{L}*|{string.Join(",", ids)}", ids, L, new[] { ("cast", "c_shock"), ("nayu", L == "nayu" ? "n_shuffle" : "n_reshuffle") }));
            }
        }
        else if (mode == "parties")
        {
            // 7명 중 4명 조합 35개 x 리더 4명 = 140 구성 (시작 카드는 기본값)
            for (int a = 0; a < 7; a++) for (int b = a + 1; b < 7; b++) for (int c = b + 1; c < 7; c++) for (int d = c + 1; d < 7; d++)
            {
                var ids = new[] { all[a], all[b], all[c], all[d] };
                foreach (var L in ids) jobs.Add(($"{L}*|{string.Join(",", ids)}", ids, L, new[] { ("cast", "c_shock"), ("nayu", L == "nayu" ? (Environment.GetEnvironmentVariable("NAYU_LEAD") ?? "n_joker") : (Environment.GetEnvironmentVariable("NAYU_MEMBER") ?? "n_joker")) }));
            }
        }
        else if (mode == "picks")
        {
            // 캐릭터마다 시작 카드를 바꿔 가며, 그 캐릭터가 들어간 기준 파티 몇 개에서 비교
            var bases = new (string[] ids, string L)[]
            {
                (new[]{"cols","mari","rose","cast"}, "cols"),
                (new[]{"nayu","rose","mari","cast"}, "nayu"),
                (new[]{"nayu","rose","iso","cast"}, "nayu"),
                (new[]{"nayu","rose","mari","beast"}, "nayu"),
                (new[]{"cols","nayu","iso","beast"}, "cols"),
                (new[]{"cols","nayu","mari","cast"}, "cols"),
                (new[]{"rose","mari","cast","beast"}, "rose"),
            };
            foreach (var (ids, L) in bases)
                foreach (var ch in ids)
                    foreach (var opt in PartyPreset.EligiblePicks(ch, L))
                        jobs.Add(($"{L}*|{string.Join(",", ids)}|{ch}={opt.Id}", ids, L, new[] { (ch, opt.Id) }));
        }
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var results = new R[jobs.Count];
        Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i =>
        {
            var jb = jobs[i];
            results[i] = RunParty(jb.label, jb.ids, jb.leader, jb.picks, J);
        });
        Console.WriteLine("label\tfull\tbossSec\tbossHp%\twonPerBattle\tdmg/journey\theal+shield/journey");
        foreach (var r in results) Console.WriteLine(Fmt(r));
        Console.Error.WriteLine($"elapsed {sw.Elapsed.TotalSeconds:0.0}s, {jobs.Count} jobs x {J}");
    }
}
