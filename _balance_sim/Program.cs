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

    static void LuciTrace(string leader)
    {
        var ids = new[] { "rose", "iso", "mari", "luci" };
        int J = 40, n = Encounters.JourneyLength;
        var uses = new double[n + 1]; var dmg = new double[n + 1]; var secs = new double[n + 1]; var inv = new double[n + 1]; var cnt = new int[n + 1];
        var maxHit = new int[n + 1];
        for (int j = 0; j < J; j++)
        {
            var p = new PartyPreset { members = ids.ToList(), leader = leader }; p.Normalize();
            var run = p.CreateRun(-1, prototype: false);
            for (int k = 1; k <= n; k++)
            {
                var b = Battle.CreatePrototype(j * 1000 + k, run);
                int invUsed = 0, last = 0; int big = 0;
                b.UnitNote += (u, t) => { if (t == "반전" ) invUsed++; };
                b.LeaderSkillUsed += _ => { last = b.TotalDamage; };
                b.Damaged += (u, d, w) => { if (u.IsEnemy && d > big) big = d; };
                b.Start();
                var ai = new AutoPlayer();
                while (b.Result == BattleResult.None && b.Time < 600f) { ai.Update(b, 0.05f); b.Tick(0.05f); }
                if (b.Result != BattleResult.Victory) break;
                cnt[k]++; uses[k] += b.LeaderUses; dmg[k] += b.TotalDamage; secs[k] += b.Time; inv[k] += invUsed; maxHit[k] = Math.Max(maxHit[k], big);
            }
        }
        Console.WriteLine("battle	wins	sec	leaderUses	totalDmg	invertedHits	biggestHit");
        for (int k = 1; k <= n; k++) if (cnt[k] > 0)
            Console.WriteLine($"{k}	{cnt[k]}	{secs[k]/cnt[k]:0}	{uses[k]/cnt[k]:0.0}	{dmg[k]/cnt[k]:0}	{inv[k]/cnt[k]:0.0}	{maxHit[k]}");
    }

    // ───────── 스필디 점검 (2026-11-24) ─────────
    static CardInstance ToHand(Battle b, string id)
    {
        var c = b.Deck.FirstOrDefault(x => x.Def.Id == id) ?? b.Discard.FirstOrDefault(x => x.Def.Id == id) ?? b.Hand.FirstOrDefault(x => x.Def.Id == id);
        if (c == null) { Console.WriteLine($"  !! {id} 없음"); return null; }
        b.Deck.Remove(c); b.Discard.Remove(c); b.Hand.Remove(c);
        c.Zone = Zone.Hand; b.Hand.Add(c);
        return c;
    }

    static void Check(string what, object got, object want) =>
        Console.WriteLine($"  {(Equals(got?.ToString(), want?.ToString()) ? "OK " : "XX ")} {what}: {got} (기대 {want})");

    static void SpilTest()
    {
        var run = RunState.FromIds(new[] { "cast", "rose", "iso", "spil" }, "spil"); // 프로토타입: 모든 카드 원래 장수대로
        var b = Battle.CreatePrototype(7, run);
        var hits = new List<int>();
        b.Damaged += (u, d, w) => { if (u.IsEnemy) hits.Add(d); };
        b.Start();
        b.Cost = 30f;
        Console.WriteLine("[1] 내실 강화 (로제타 있음)");
        Check("리더 대기 시작", b.LeaderCooldown, 40);
        b.Play(ToHand(b, "p_inner"));
        Check("내실 강화 남은 시간 (15 + 기간 갱신 3)", b.InnerTimer, 18);
        Check("리더 대기 (얻음 -5, 갱신 1개 -5)", b.LeaderCooldown, 30);
        Check("자연 드로우 속도 (1 + 0.3 + 0.667)", b.NaturalDrawSpeed.ToString("0.000"), "1.967");
        b.Cost = 5f;
        Check("자연 코스트 회복 (0.35 × 1.3 × 1.75)", b.CostRegenRate.ToString("0.0000"), "0.7963");

        Console.WriteLine("[2] 오버클럭 (로제타 카드: 갱신 없음) → 잔향 산란 (갱신)");
        b.Cost = 30f;
        b.Play(ToHand(b, "r_overclock"));
        Check("오버클럭", b.OverclockTimer, 15);
        Check("리더 대기 (오버클럭 얻음 -5)", b.LeaderCooldown, 25);
        b.Play(ToHand(b, "p_echo"));
        Check("잔향 산란 = 가장 긴 18 + 3", b.EchoTimer, 21);
        Check("내실 강화도 21", b.InnerTimer, 21);
        Check("오버클럭도 21", b.OverclockTimer, 21);
        Check("리더 대기 (얻음 -5, 갱신 3개 -15)", b.LeaderCooldown, 5);

        Console.WriteLine("[3] 잔향 산란: 장전 사격 45 → 45 + 14");
        hits.Clear();
        b.Play(ToHand(b, "c_load"));
        Check("타격", string.Join(",", hits), "45,14");

        Console.WriteLine("[4] 효과 확장 (리더 스킬)");
        b.LeaderCooldown = 0f;
        float lcBefore = b.Leader.LeaderCooldown;
        b.UseLeader();
        Check("오버클럭 2배", b.IsAmplified(PartyBuff.Overclock), true);
        Check("리더 스킬 뒤 대기 (자기 갱신으로 줄지 않음)", b.LeaderCooldown, lcBefore);
        Check("갱신: 21 + 3 = 24", b.OverclockTimer, 24);
        var load = ToHand(b, "c_load");
        Check("장전 사격 코스트 2 - 2 = 0", b.EffectiveCost(load), 0);
        Check("내실 강화 대기시간 -80%", b.InnerDrawCut.ToString("0.00"), "0.80");
        Check("코스트 회복 배율 2.5", b.InnerRegenMul.ToString("0.00"), "2.50");
        hits.Clear();
        b.Play(load);
        Check("잔향 2번 (45 + 27 + 27)", string.Join(",", hits), "45,27,27");

        Console.WriteLine("[5] 임계 가압: 코스트 10 → +30%");
        b.Cost = 10f;
        b.Play(ToHand(b, "p_critical"));
        Check("임계 가압 (효과 확장 뒤에 걸어서 1배)", b.CriticalDamagePct.ToString("0.00"), "0.30");
        b.Cost = 20f;
        float r1 = b.CostRegenRate;
        Check("코스트 20에서도 감속 없음 (0.35 × 1.3 × 2.5)", r1.ToString("0.000"), (0.35f * 1.3f * 2.5f).ToString("0.000"));

        Console.WriteLine("[6] 불사 연결 + 효과 확장");
        b.Cost = 30f;
        b.Play(ToHand(b, "s_link"));
        b.LeaderCooldown = 0f;
        b.UseLeader();
        Check("불사 연결 2배", b.IsAmplified(PartyBuff.Link), true);
        var ally = b.Allies.First(a => a.Char.Id == "cast");
        ally.Hp = 1;
        int before = ally.Hp;
        b.Heal(ally, 20); // 카드 밖 회복: 20 × 1.25? (마리엔 없음) × 2 = 40
        Check("받는 회복 +100% (20 → 40)", ally.Hp - before, 40);

        Console.WriteLine("[7] 시간이 지나면 풀림");
        for (int i = 0; i < 2000 && b.Result == BattleResult.None; i++) b.Tick(0.05f);
        Check("오버클럭 끝 → 2배 풀림", b.IsAmplified(PartyBuff.Overclock), false);
        Console.WriteLine($"  남은 지속 효과: {string.Join(",", b.ActivePartyBuffs())} · 기간 갱신 {b.RenewCount}회");
    }

    static void Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        // 지연 초기화되는 정적 파생 카드를 병렬 실행 전에 만들어 둠
        CardLibrary.AllDerivatives().ToList(); var _ = CardLibrary.EngineCard; _ = CardLibrary.CapsuleCard; _ = CardLibrary.FullRepairCard; _ = CardLibrary.DensityCard;
        string mode = args.Length > 0 ? args[0] : "time";
        if (mode == "rank" || mode == "picks" || mode == "ablate" || mode == "combo" || mode == "spiltune") { Rank.Run(args); return; }
        if (mode == "final") { SteamPunkCard.Battle.EditorTools.JourneyCheck.RunFinal(args.Length > 1 ? int.Parse(args[1]) : 20, args.Skip(2).ToList(), Console.WriteLine); return; }
        if (mode == "challenge") { SteamPunkCard.Battle.EditorTools.JourneyCheck.RunChallenge(args.Length > 1 ? int.Parse(args[1]) : 0, Console.WriteLine); return; } // 세이브 데이터 도전 13스테이지 (2026-12-01)
        if (mode == "story") foreach (var ov in args.Skip(2)) { var v = ov.Split(':'); var sc = Story.Chapters[int.Parse(v[0])]; sc.Depth = int.Parse(v[1]); sc.Power = float.Parse(v[2], System.Globalization.CultureInfo.InvariantCulture); } // 장:층:배율 로 바꿔 가며 비교
        if (mode == "story") { int sf = SteamPunkCard.Battle.EditorTools.StoryCheck.Run(args.Length > 1 ? int.Parse(args[1]) : 20, Console.WriteLine); Console.WriteLine($"실패 {sf}건"); return; } // 스토리 모드 (2026-12-02)
        if (mode == "map") { SteamPunkCard.Battle.EditorTools.JourneyCheck.Run(args.Length > 1 ? int.Parse(args[1]) : 40, Console.WriteLine); return; }
        if (mode == "tune")
        {
            // 적 세기 비교: tune J  hp,dmg,bossHp,bossDmg  hp,dmg,bossHp,bossDmg ...
            int tj = int.Parse(args[1]);
            foreach (var spec in args.Skip(2))
            {
                var v = spec.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                Encounters.DepthHp = v[0]; Encounters.DepthDamage = v[1]; Encounters.MapBossHp = v[2]; Encounters.MapBossDamage = v[3];
                Console.WriteLine($"=== 층 체력 +{v[0] * 100:0}% 공격 +{v[1] * 100:0}% · 보스 체력 x{v[2]} 공격 x{v[3]} ===");
                SteamPunkCard.Battle.EditorTools.JourneyCheck.RunJourneys(tj, Console.WriteLine);
            }
            return;
        }
        if (mode == "rework") { int rf = SteamPunkCard.Battle.EditorTools.ReworkCheck.Run(args.Length > 1 ? int.Parse(args[1]) : 40, Console.WriteLine); Environment.ExitCode = rf > 0 ? 1 : 0; return; } // 기본덱 개편 점검 (2026-12-05)
        if (mode == "equip") { SteamPunkCard.Battle.EditorTools.EquipCheck.Run(args.Length > 1 ? int.Parse(args[1]) : 30, Console.WriteLine); return; }
        if (mode == "lucitrace") { LuciTrace(args.Length > 1 ? args[1] : "luci"); return; }
        if (mode == "spiltest") { SpilTest(); return; }
        int J = args.Length > 1 ? int.Parse(args[1]) : 40;
        var jobs = new List<(string label, string[] ids, string leader, (string, string)[] picks)>();
        var all = CardLibrary.AllCharacterIds;
        if (mode == "time")
        {
            jobs.Add(("기본덱", CardLibrary.DefaultPartyIds, CardLibrary.DefaultLeaderId, new[] { ("cast", "c_shock") }));
        }
        else if (mode == "luci")
        {
            jobs.Add(("기본덱", CardLibrary.DefaultPartyIds, CardLibrary.DefaultLeaderId, new[] { ("cast", "c_shock") }));
            var ids = new[] { "rose", "iso", "mari", "luci" };
            foreach (var L in ids) jobs.Add(($"{L}*|{string.Join(",", ids)}", ids, L, null));
            // 루시프 리더에서 다른 전투원의 시작 카드 바꿔 보기
            foreach (var ch in new[] { "rose", "mari", "luci" })
                foreach (var opt in PartyPreset.EligiblePicks(ch, "luci"))
                    jobs.Add(($"luci*|{string.Join(",", ids)}|{ch}={opt.Id}", ids, "luci", new[] { (ch, opt.Id) }));
        }
        else if (mode == "spil")
        {
            // 기본덱의 4번째 자리 비교 (카스틸★ · 콜스틴 · 마리엔 + X), 스필디 시작 카드별, 스필디 리더
            var core = new[] { "cast", "cols", "mari" };
            foreach (var x in new[] { "rose", "spil", "iso", "nayu", "luci", "beast" })
                jobs.Add(($"cast*|{string.Join(",", core)},{x}", core.Append(x).ToArray(), "cast", new[] { ("cast", "c_shock") }));
            foreach (var opt in new[] { "p_echo", "p_critical", "p_extend" })
                jobs.Add(($"cast*|cast,cols,mari,spil|spil={opt}", new[] { "cast", "cols", "mari", "spil" }, "cast", new[] { ("cast", "c_shock"), ("spil", opt) }));
            foreach (var opt in new[] { "p_echo", "p_critical" })
                jobs.Add(($"spil*|cast,cols,mari,spil|spil={opt}", new[] { "cast", "cols", "mari", "spil" }, "spil", new[] { ("cast", "c_shock"), ("spil", opt) }));
            jobs.Add(("cast*|cast,rose,iso,spil", new[] { "cast", "rose", "iso", "spil" }, "cast", new[] { ("cast", "c_shock") }));
            jobs.Add(("spil*|cast,rose,iso,spil", new[] { "cast", "rose", "iso", "spil" }, "spil", new[] { ("cast", "c_shock") }));
            jobs.Add(("spil*|cast,cols,rose,spil", new[] { "cast", "cols", "rose", "spil" }, "spil", new[] { ("cast", "c_shock") }));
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
