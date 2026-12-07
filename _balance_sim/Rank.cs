using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SteamPunkCard.Battle;

// 나유시우스 제외 순위용 시뮬레이션 (2026-11-21, rev2)
// rank <start|full> J        : 7명 중 4명 35조합 x 리더 4 = 140 구성
// picks J                     : 시작 덱 기준, 구성마다 파티원 1명의 시작 카드를 바꿔 봄
// ablate J                    : 모든 카드를 다 모은 덱 기준, 카드 1종을 빼 봄
static class Rank
{
    public static readonly string[] Pool = { "rose", "mari", "cast", "cols", "iso", "beast", "luci", "spil" }; // 2026-11-25: 스필디 추가 (11-26 spiltune)

    class Res { public int J, Full, Wipe, Timeout; public double BossSec, BossHp, Time; public int[] Won = new int[6]; public Dictionary<string, double> Dmg = new(), Sup = new(); public double Leader; }

    static RunState MakeRun(string[] ids, string leader, (string ch, string card)[] picks, bool fullDeck, string removeId)
    {
        var p = new PartyPreset { members = ids.ToList(), leader = leader };
        p.Normalize();
        if (picks != null) foreach (var pk in picks) p.SetPick(pk.ch, pk.card);
        if (ids.Contains("cast") && (picks == null || picks.All(x => x.ch != "cast"))) p.SetPick("cast", "c_shock"); // 기본덱과 같은 시작 카드
        var run = p.CreateRun(-1, prototype: false);
        if (fullDeck)
            foreach (var ch in run.Party)
                foreach (var d in ch.Cards)
                    if (run.InCardPool(ch, d)) run.Owned[d.Id] = d.Copies;
        if (removeId != null) run.Owned[removeId] = 0;
        return run;
    }

    static Res Sim(string[] ids, string leader, (string, string)[] picks, bool fullDeck, string removeId, int J)
    {
        var r = new Res { J = J };
        int n = Encounters.JourneyLength;
        for (int j = 0; j < J; j++)
        {
            var run = MakeRun(ids, leader, picks, fullDeck, removeId);
            for (int k = 1; k <= n; k++)
            {
                var b = Battle.CreatePrototype(j * 1000 + k, run);
                b.Start();
                var ai = new AutoPlayer();
                int guard = 0;
                while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 300000) { ai.Update(b, 0.05f); b.Tick(0.05f); }
                if (b.Result != BattleResult.Victory) { if (b.Time >= 600f) r.Timeout++; else r.Wipe++; break; }
                r.Won[k]++; r.Time += b.Time;
                if (k == n) { r.Full++; r.BossSec += b.Time; r.BossHp += b.Allies.Sum(a => a.Hp) / (double)b.Allies.Sum(a => a.MaxHp); r.Leader += b.LeaderUses; }
            }
            foreach (var kv in run.RunStats.ByChar)
            {
                r.Dmg[kv.Key] = r.Dmg.GetValueOrDefault(kv.Key) + kv.Value.Damage;
                r.Sup[kv.Key] = r.Sup.GetValueOrDefault(kv.Key) + kv.Value.Heal + kv.Value.Shield;
            }
        }
        return r;
    }

    static void ResetSpildi()
    {
        CardLibrary.SpildiBuffSeconds = 15f; CardLibrary.RenewBonusSeconds = 3f; CardLibrary.SpildiCardDraw = 0;
        CardLibrary.InnerCut = 0.4f; CardLibrary.InnerCutEpi = 0.5f; CardLibrary.InnerRegen = 0.75f; CardLibrary.InnerRegenEpi = 1f;
        CardLibrary.EchoPct = 0.3f; CardLibrary.EchoPctEpi = 0.5f; CardLibrary.CriticalPct = 3f; CardLibrary.CriticalPctEpi = 5f;
        CardLibrary.SpildiLeaderCooldown = 40f; CardLibrary.SpildiLeaderReduce = 5f;
    }

    static string Row(string label, Res r) =>
        $"{label}\t{r.Full}\t{r.J}\t{r.Wipe}\t{r.Timeout}\t{(r.Full > 0 ? r.BossSec / r.Full : -1):0.0}\t{(r.Full > 0 ? 100 * r.BossHp / r.Full : -1):0}\t{string.Join(",", r.Won.Skip(1))}\t" +
        string.Join(" ", r.Dmg.OrderByDescending(x => x.Value).Select(x => $"{x.Key}:{x.Value / r.J:0}")) + "\t" +
        string.Join(" ", r.Sup.OrderByDescending(x => x.Value).Select(x => $"{x.Key}:{x.Value / r.J:0}"));

    static IEnumerable<(string[] ids, string L)> Configs()
    {
        int m = Pool.Length;
        for (int a = 0; a < m; a++) for (int b = a + 1; b < m; b++) for (int c = b + 1; c < m; c++) for (int d = c + 1; d < m; d++)
        {
            var ids = new[] { Pool[a], Pool[b], Pool[c], Pool[d] };
            foreach (var L in ids) yield return (ids, L);
        }
    }

    public static void Run(string[] args)
    {
        string mode = args[0];
        var jobs = new List<(string label, Func<Res> run)>();
        if (mode == "rank")
        {
            bool full = args.Length > 1 && args[1] == "full";
            int J = args.Length > 2 ? int.Parse(args[2]) : 100;
            foreach (var (ids, L) in Configs())
            {
                var i2 = ids; var l2 = L;
                jobs.Add(($"{L}\t{string.Join(",", ids)}", () => Sim(i2, l2, null, full, null, J)));
            }
        }
        else if (mode == "picks")
        {
            int J = args.Length > 1 ? int.Parse(args[1]) : 40;
            foreach (var (ids, L) in Configs())
                foreach (var ch in ids)
                    foreach (var opt in PartyPreset.EligiblePicks(ch, L))
                    {
                        var i2 = ids; var l2 = L; var pk = new[] { (ch, opt.Id) };
                        jobs.Add(($"{L}\t{string.Join(",", ids)}\t{ch}\t{opt.Id}", () => Sim(i2, l2, pk, false, null, J)));
                    }
        }
        else if (mode == "combo")
        {
            // combo <파일> J : 파일 한 줄 = 리더 \t 파티원(,) \t 시작 카드(ch=card,ch=card...) — 시작 카드를 여러 명 한꺼번에 바꿔서 시작 덱 · 전체 덱 둘 다
            var lines = System.IO.File.ReadAllLines(args[1]);
            int J = args.Length > 2 ? int.Parse(args[2]) : 100;
            foreach (var line in lines)
            {
                var p = line.Split('\t');
                if (p.Length < 2) continue;
                var ids = p[1].Split(','); var L = p[0];
                var pk = p.Length > 2 && p[2].Length > 0
                    ? p[2].Split(',').Select(s => { var kv = s.Split('='); return (kv[0], kv[1]); }).ToArray() : null;
                string tag = p.Length > 2 ? p[2] : "";
                jobs.Add(($"{L}\t{p[1]}\t{tag}\tstart", () => Sim(ids, L, pk, false, null, J)));
                jobs.Add(($"{L}\t{p[1]}\t{tag}\tfull", () => Sim(ids, L, pk, true, null, J)));
            }
        }
        else if (mode == "spiltune")
        {
            // spiltune J 변형1 변형2 ... : 변형 = "이름:키=값,키=값" (키: buf renew draw inner innerE regen regenE echo echoE crit critE lcd lred)
            // 스필디가 들어간 구성(35파티 x 리더 4)만, 시작 덱 · 전체 덱. 변형마다 static 값을 바꾸고 차례로 돌림
            int J = int.Parse(args[1]);
            var sw0 = System.Diagnostics.Stopwatch.StartNew();
            foreach (var spec in args.Skip(2))
            {
                ResetSpildi();
                var nameAndKv = spec.Split(':');
                if (nameAndKv.Length > 1)
                    foreach (var kv in nameAndKv[1].Split(','))
                    {
                        var p = kv.Split('='); float v = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture);
                        switch (p[0])
                        {
                            case "buf": CardLibrary.SpildiBuffSeconds = v; break;
                            case "renew": CardLibrary.RenewBonusSeconds = v; break;
                            case "draw": CardLibrary.SpildiCardDraw = (int)v; break;
                            case "inner": CardLibrary.InnerCut = v; break;
                            case "innerE": CardLibrary.InnerCutEpi = v; break;
                            case "regen": CardLibrary.InnerRegen = v; break;
                            case "regenE": CardLibrary.InnerRegenEpi = v; break;
                            case "echo": CardLibrary.EchoPct = v; break;
                            case "echoE": CardLibrary.EchoPctEpi = v; break;
                            case "crit": CardLibrary.CriticalPct = v; break;
                            case "critE": CardLibrary.CriticalPctEpi = v; break;
                            case "lcd": CardLibrary.SpildiLeaderCooldown = v; break;
                            case "lred": CardLibrary.SpildiLeaderReduce = v; break;
                            default: throw new Exception("모르는 키 " + p[0]);
                        }
                    }
                var vjobs = new List<(string label, Func<Res> run)>();
                foreach (var (ids, L) in Configs())
                {
                    if (!ids.Contains("spil")) continue;
                    var i2 = ids; var l2 = L;
                    vjobs.Add(($"{nameAndKv[0]}\t{L}\t{string.Join(",", ids)}\tstart", () => Sim(i2, l2, null, false, null, J)));
                    vjobs.Add(($"{nameAndKv[0]}\t{L}\t{string.Join(",", ids)}\tfull", () => Sim(i2, l2, null, true, null, J)));
                }
                var vres = new Res[vjobs.Count];
                Parallel.For(0, vjobs.Count, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i => vres[i] = vjobs[i].run());
                for (int i = 0; i < vjobs.Count; i++) Console.WriteLine(Row(vjobs[i].label, vres[i]));
                Console.Error.WriteLine($"{nameAndKv[0]} done {sw0.Elapsed.TotalSeconds:0}s");
            }
            ResetSpildi();
            return;
        }
        else if (mode == "ablate")
        {
            int J = args.Length > 1 ? int.Parse(args[1]) : 30;
            foreach (var (ids, L) in Configs())
            {
                var i2 = ids; var l2 = L;
                jobs.Add(($"{L}\t{string.Join(",", ids)}\t-", () => Sim(i2, l2, null, true, null, J)));
                foreach (var ch in ids)
                {
                    var def = CardLibrary.Character(ch);
                    foreach (var d in def.Cards)
                    {
                        if (ch == L && d.IsLeaderCard) continue;
                        var id = d.Id;
                        jobs.Add(($"{L}\t{string.Join(",", ids)}\t{id}", () => Sim(i2, l2, null, true, id, J)));
                    }
                }
            }
        }
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var res = new Res[jobs.Count];
        Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i => res[i] = jobs[i].run());
        for (int i = 0; i < jobs.Count; i++) Console.WriteLine(Row(jobs[i].label, res[i]));
        Console.Error.WriteLine($"elapsed {sw.Elapsed.TotalSeconds:0.0}s, {jobs.Count} jobs");
    }
}
