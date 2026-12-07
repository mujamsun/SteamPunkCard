using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 나유시우스를 뺀 7명으로 파티 · 리더 · 시작 카드 · 카드 빼기 실험을 한꺼번에 돌림 (2026-11-21).
    /// 에디터가 멈추지 않게 백그라운드 스레드에서 돌리고, 결과는 프로젝트 옆 _balance_sim 폴더에 TSV로 저장.
    /// 메뉴: SteamPunkCard > 순위 시뮬레이션 (나유시우스 제외)
    ///
    /// 2026-11-21 수정: 예전에는 Task.Run + Parallel.For라 한 시간 넘게 스레드 풀과 모든 코어를 차지했음.
    /// Unity의 스크립트 컴파일(Bee 빌드)도 같은 스레드 풀로 진행되기 때문에, 시뮬레이션이 도는 동안 스크립트를 고치면
    /// "Compiling Scripts... Running Backend"가 끝나지 않았음 (14분 동안 빌드 작업 18개만 처리, Cancel도 듣지 않음).
    /// 그래서 ① 스레드 풀 대신 전용 스레드로 돌리고 코어 2개는 남김 ② 스크립트 컴파일 · 도메인 리로드 · 에디터 종료가
    /// 시작되면 바로 중단 ③ 메뉴에 [중단]을 추가.
    /// </summary>
    [InitializeOnLoad]
    public static class RankSimMenu
    {
        static volatile bool running;
        static Thread coordinator;

        /// <summary>_balance_sim/rank_request.txt가 있으면 컴파일 직후 한 번 실행하고 그 파일을 지움 (메뉴를 누르지 않고 돌릴 때)</summary>
        static RankSimMenu()
        {
            // 컴파일이 시작되면 시뮬레이션을 멈춤: 고친 코드로는 어차피 결과가 달라지고, 계속 돌리면 컴파일과 도메인 리로드를 붙잡음
            CompilationPipeline.compilationStarted += _ => Cancel("스크립트를 다시 컴파일해서");
            AssemblyReloadEvents.beforeAssemblyReload += () => Cancel("스크립트를 다시 불러와서");
            EditorApplication.quitting += () => Cancel("에디터를 닫아서");
            EditorApplication.delayCall += () =>
            {
                string req = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "_balance_sim", "rank_request.txt"));
                if (!File.Exists(req)) return;
                File.Delete(req);
                RunAll();
            };
        }

        /// <summary>돌고 있는 시뮬레이션을 멈추고 스레드가 끝나기를 잠깐 기다림 (전투 한 틱마다 확인하므로 금방 끝남)</summary>
        static void Cancel(string why)
        {
            if (!running) return;
            RankSim.CancelRequested = true;
            var th = coordinator;
            if (th != null && th.IsAlive) th.Join(3000);
            Debug.LogWarning($"[RankSim] {why} 중단했어요. 끝난 단계의 TSV만 저장됐고, 다시 돌리려면 메뉴를 다시 누르세요");
        }

        [MenuItem("SteamPunkCard/순위 시뮬레이션 중단")]
        public static void Stop() => Cancel("메뉴에서");

        [MenuItem("SteamPunkCard/순위 시뮬레이션 중단", true)]
        static bool CanStop() => running;

        [MenuItem("SteamPunkCard/순위 시뮬레이션 (나유시우스 제외)")]
        public static void RunAll()
        {
            if (running) { Debug.LogWarning("[RankSim] 이미 돌아가는 중 (멈추려면 SteamPunkCard > 순위 시뮬레이션 중단)"); return; }
            if (EditorApplication.isCompiling) { Debug.LogWarning("[RankSim] 스크립트 컴파일이 끝난 뒤에 다시 눌러 주세요"); return; }
            running = true;
            RankSim.CancelRequested = false;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "_balance_sim"));
            Directory.CreateDirectory(dir);
            // 지연 초기화되는 정적 파생 카드를 병렬 실행 전에 만들어 둠
            CardLibrary.AllDerivatives().ToList(); var _ = CardLibrary.EngineCard; _ = CardLibrary.CapsuleCard; _ = CardLibrary.FullRepairCard;
            Debug.Log($"[RankSim] 시작 → {dir}  (스레드 {RankSim.WorkerCount}개 · 스크립트를 고치면 자동으로 중단)");
            coordinator = new Thread(() =>
            {
                try
                {
                    foreach (var (name, jobs) in new[]
                    {
                        ("rank_start", RankSim.RankJobs(false, 100)),
                        ("rank_full", RankSim.RankJobs(true, 60)),
                        ("picks", RankSim.PickJobs(30)),
                        ("ablate", RankSim.AblateJobs(20)),
                    })
                    {
                        var sw = System.Diagnostics.Stopwatch.StartNew();
                        string tsv = RankSim.RunJobs(jobs);
                        if (tsv == null) return; // 중단됨: 반쯤 돈 단계는 저장하지 않음
                        File.WriteAllText(Path.Combine(dir, name + ".tsv"), tsv, new UTF8Encoding(false));
                        Debug.Log($"[RankSim] {name} 끝: {jobs.Count} 구성, {sw.Elapsed.TotalSeconds:0}초");
                    }
                    File.WriteAllText(Path.Combine(dir, "rank_done.txt"), DateTime.Now.ToString("s"));
                    Debug.Log("[RankSim] 전부 끝");
                }
                catch (ThreadAbortException) { } // 도메인 리로드가 스레드를 끊은 경우
                catch (Exception e) { Debug.LogError("[RankSim] " + e); }
                finally { running = false; }
            }) { IsBackground = true, Name = "RankSim", Priority = System.Threading.ThreadPriority.BelowNormal };
            coordinator.Start();
        }

        /// <summary>
        /// 스필디 수치 비교 (2026-11-26). Logs/SpilTune.request 내용: "판 수  이름:키=값,키=값  이름:...". 변형마다 스필디 구성 140개를 돌려
        /// _balance_sim/spiltune.tsv에 이어 적음 (끝나면 spiltune_done.txt). 끝나거나 중단되면 수치는 게임 기본값으로 돌아감
        /// </summary>
        public static void RunSpilTune(string text)
        {
            if (running) { Debug.LogWarning("[SpilTune] 다른 시뮬레이션이 도는 중"); return; }
            running = true;
            RankSim.CancelRequested = false;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "_balance_sim"));
            string outPath = Path.Combine(dir, "spiltune.tsv"), donePath = Path.Combine(dir, "spiltune_done.txt");
            if (File.Exists(outPath)) File.Delete(outPath);
            if (File.Exists(donePath)) File.Delete(donePath);
            CardLibrary.AllDerivatives().ToList(); var _ = CardLibrary.EngineCard; _ = CardLibrary.CapsuleCard; _ = CardLibrary.FullRepairCard;
            Debug.Log("[SpilTune] 시작: " + text);
            coordinator = new Thread(() =>
            {
                string status = "DONE";
                try
                {
                    var parts = text.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    int J = int.Parse(parts[0]);
                    foreach (var spec in parts.Skip(1))
                    {
                        var nk = spec.Split(':');
                        RankSim.ApplySpildi(nk.Length > 1 ? nk[1] : null);
                        var sw = System.Diagnostics.Stopwatch.StartNew();
                        string tsv = RankSim.RunJobs(RankSim.SpildiJobs(nk[0], J));
                        if (tsv == null) { status = "CANCELLED"; return; }
                        File.AppendAllText(outPath, tsv, new UTF8Encoding(false));
                        Debug.Log($"[SpilTune] {nk[0]} 끝: {sw.Elapsed.TotalSeconds:0}초");
                    }
                }
                catch (ThreadAbortException) { status = "CANCELLED"; }
                catch (Exception e) { status = "FAIL " + e; Debug.LogError("[SpilTune] " + e); }
                finally
                {
                    RankSim.ResetSpildi();
                    try { File.WriteAllText(donePath, status); } catch (Exception) { }
                    running = false;
                }
            }) { IsBackground = true, Name = "SpilTune", Priority = System.Threading.ThreadPriority.BelowNormal };
            coordinator.Start();
        }

        /// <summary>
        /// 가벼운 전체 순위 (2026-11-26). Logs/RankQuick.request 내용: 판 수. 시작 덱 · 전체 덱 280 구성을 돌려
        /// _balance_sim/rank_quick_start.tsv · rank_quick_full.tsv (끝나면 rank_quick_done.txt)
        /// </summary>
        public static void RunQuick(int J)
        {
            if (running) { Debug.LogWarning("[RankQuick] 다른 시뮬레이션이 도는 중"); return; }
            running = true;
            RankSim.CancelRequested = false;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "_balance_sim"));
            string donePath = Path.Combine(dir, "rank_quick_done.txt");
            if (File.Exists(donePath)) File.Delete(donePath);
            CardLibrary.AllDerivatives().ToList(); var _ = CardLibrary.EngineCard; _ = CardLibrary.CapsuleCard; _ = CardLibrary.FullRepairCard;
            Debug.Log($"[RankQuick] 시작: {J}판");
            coordinator = new Thread(() =>
            {
                string status = "DONE";
                try
                {
                    foreach (var (name, jobs) in new[] { ("rank_quick_start", RankSim.RankJobs(false, J)), ("rank_quick_full", RankSim.RankJobs(true, J)) })
                    {
                        var sw = System.Diagnostics.Stopwatch.StartNew();
                        string tsv = RankSim.RunJobs(jobs);
                        if (tsv == null) { status = "CANCELLED"; return; }
                        File.WriteAllText(Path.Combine(dir, name + ".tsv"), tsv, new UTF8Encoding(false));
                        Debug.Log($"[RankQuick] {name} 끝: {sw.Elapsed.TotalSeconds:0}초");
                    }
                }
                catch (ThreadAbortException) { status = "CANCELLED"; }
                catch (Exception e) { status = "FAIL " + e; Debug.LogError("[RankQuick] " + e); }
                finally
                {
                    try { File.WriteAllText(donePath, status); } catch (Exception) { }
                    running = false;
                }
            }) { IsBackground = true, Name = "RankQuick", Priority = System.Threading.ThreadPriority.BelowNormal };
            coordinator.Start();
        }
    }

    /// <summary>UnityEngine 없이 도는 순위 시뮬레이션 본체 (_balance_sim 콘솔 프로젝트의 Rank.cs와 같은 내용)</summary>
    public static class RankSim
    {
        public static readonly string[] Pool = { "rose", "mari", "cast", "cols", "iso", "beast", "luci", "spil" }; // 2026-11-25: 스필디 추가

        /// <summary>true가 되면 돌고 있는 시뮬레이션이 전투 한 틱 안에 멈춤 (RankSimMenu가 컴파일 시작 · 중단 메뉴에서 켬)</summary>
        public static volatile bool CancelRequested;

        /// <summary>시뮬레이션 스레드 수: 에디터와 스크립트 컴파일이 쓸 코어 2개는 남김</summary>
        public static int WorkerCount => Math.Max(1, Environment.ProcessorCount - 2);

        public class Res { public int J, Full, Wipe, Timeout; public double BossSec, BossHp; public int[] Won = new int[6]; public Dictionary<string, double> Dmg = new Dictionary<string, double>(), Sup = new Dictionary<string, double>(); }

        static RunState MakeRun(string[] ids, string leader, (string ch, string card)[] picks, bool fullDeck, string removeId)
        {
            var p = new PartyPreset { members = ids.ToList(), leader = leader };
            p.Normalize();
            if (ids.Contains("cast")) p.SetPick("cast", "c_shock"); // 기본덱과 같은 시작 카드
            if (picks != null) foreach (var pk in picks) p.SetPick(pk.ch, pk.card);
            var run = p.CreateRun(-1, prototype: false);
            if (fullDeck)
                foreach (var ch in run.Party)
                    foreach (var d in ch.Cards)
                        if (run.InCardPool(ch, d)) run.Owned[d.Id] = d.Copies;
            if (removeId != null) run.Owned[removeId] = 0;
            return run;
        }

        static void Add(Dictionary<string, double> d, string k, double v) { d.TryGetValue(k, out var o); d[k] = o + v; }

        public static Res Sim(string[] ids, string leader, (string, string)[] picks, bool fullDeck, string removeId, int J)
        {
            var r = new Res { J = J };
            int n = Encounters.JourneyLength;
            for (int j = 0; j < J; j++)
            {
                if (CancelRequested) return r;
                var run = MakeRun(ids, leader, picks, fullDeck, removeId);
                for (int k = 1; k <= n; k++)
                {
                    var b = Battle.CreatePrototype(j * 1000 + k, run);
                    b.Start();
                    var ai = new AutoPlayer();
                    int guard = 0;
                    while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 300000 && !CancelRequested) { ai.Update(b, 0.05f); b.Tick(0.05f); }
                    if (CancelRequested) return r;
                    if (b.Result != BattleResult.Victory) { if (b.Time >= 600f) r.Timeout++; else r.Wipe++; break; }
                    r.Won[k]++;
                    if (k == n) { r.Full++; r.BossSec += b.Time; r.BossHp += b.Allies.Sum(a => a.Hp) / (double)b.Allies.Sum(a => a.MaxHp); }
                }
                foreach (var kv in run.RunStats.ByChar)
                {
                    Add(r.Dmg, kv.Key, kv.Value.Damage);
                    Add(r.Sup, kv.Key, kv.Value.Heal + kv.Value.Shield);
                }
            }
            return r;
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

        /// <summary>140 구성. fullDeck이면 모든 카드를 다 모은 덱 (여정 후반), 아니면 시작 덱 (기본 카드 + 시작 카드 1장)</summary>
        public static List<(string label, Func<Res> run)> RankJobs(bool fullDeck, int J)
        {
            var jobs = new List<(string, Func<Res>)>();
            foreach (var (ids, L) in Configs())
            {
                var i2 = ids; var l2 = L;
                jobs.Add(($"{L}\t{string.Join(",", ids)}", () => Sim(i2, l2, null, fullDeck, null, J)));
            }
            return jobs;
        }

        /// <summary>시작 덱 기준. 구성마다 파티원 1명의 시작 카드를 후보마다 바꿔 봄 (나머지는 기본값)</summary>
        public static List<(string label, Func<Res> run)> PickJobs(int J)
        {
            var jobs = new List<(string, Func<Res>)>();
            foreach (var (ids, L) in Configs())
                foreach (var ch in ids)
                    foreach (var opt in PartyPreset.EligiblePicks(ch, L))
                    {
                        var i2 = ids; var l2 = L; var pk = new[] { (ch, opt.Id) };
                        jobs.Add(($"{L}\t{string.Join(",", ids)}\t{ch}\t{opt.Id}", () => Sim(i2, l2, pk, false, null, J)));
                    }
            return jobs;
        }

        /// <summary>모든 카드를 다 모은 덱 기준. 구성마다 기준(-)과 카드 1종을 뺀 덱을 비교</summary>
        public static List<(string label, Func<Res> run)> AblateJobs(int J)
        {
            var jobs = new List<(string, Func<Res>)>();
            foreach (var (ids, L) in Configs())
            {
                var i2 = ids; var l2 = L;
                jobs.Add(($"{L}\t{string.Join(",", ids)}\t-", () => Sim(i2, l2, null, true, null, J)));
                foreach (var ch in ids)
                    foreach (var d in CardLibrary.Character(ch).Cards)
                    {
                        if (ch == L && d.IsLeaderCard) continue;
                        var id = d.Id;
                        jobs.Add(($"{L}\t{string.Join(",", ids)}\t{id}", () => Sim(i2, l2, null, true, id, J)));
                    }
            }
            return jobs;
        }

        // ───────── 스필디 수치 비교 (2026-11-26) ─────────
        /// <summary>스필디 수치를 게임 기본값으로</summary>
        public static void ResetSpildi()
        {
            CardLibrary.SpildiBuffSeconds = 15f; CardLibrary.RenewBonusSeconds = 3f; CardLibrary.SpildiCardDraw = 0; CardLibrary.SpildiSkillDraw = -1; CardLibrary.SpildiSkillCost = 0;
            CardLibrary.InnerCut = 0.4f; CardLibrary.InnerCutEpi = 0.5f; CardLibrary.InnerRegen = 0.75f; CardLibrary.InnerRegenEpi = 1f;
            CardLibrary.EchoPct = 0.3f; CardLibrary.EchoPctEpi = 0.5f; CardLibrary.CriticalPct = 3f; CardLibrary.CriticalPctEpi = 5f;
            CardLibrary.SpildiLeaderCooldown = 40f; CardLibrary.SpildiLeaderReduce = 5f;
        }

        /// <summary>"키=값,키=값" (키: buf renew draw inner innerE regen regenE echo echoE crit critE lcd lred)를 스필디 수치에 적용</summary>
        public static void ApplySpildi(string kvs)
        {
            ResetSpildi();
            if (string.IsNullOrEmpty(kvs)) return;
            foreach (var kv in kvs.Split(','))
            {
                var p = kv.Split('=');
                float v = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture);
                switch (p[0])
                {
                    case "buf": CardLibrary.SpildiBuffSeconds = v; break;
                    case "renew": CardLibrary.RenewBonusSeconds = v; break;
                    case "draw": CardLibrary.SpildiCardDraw = (int)v; break;
                    case "sdraw": CardLibrary.SpildiSkillDraw = (int)v; break;
                    case "scost": CardLibrary.SpildiSkillCost = (int)v; break;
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
        }

        /// <summary>스필디가 들어간 구성만 (35파티 x 리더 4), 시작 덱 · 전체 덱. 라벨 앞에 변형 이름</summary>
        public static List<(string label, Func<Res> run)> SpildiJobs(string variant, int J)
        {
            var jobs = new List<(string, Func<Res>)>();
            foreach (var (ids, L) in Configs())
            {
                if (!ids.Contains("spil")) continue;
                var i2 = ids; var l2 = L;
                jobs.Add(($"{variant}\t{L}\t{string.Join(",", ids)}\tstart", () => Sim(i2, l2, null, false, null, J)));
                jobs.Add(($"{variant}\t{L}\t{string.Join(",", ids)}\tfull", () => Sim(i2, l2, null, true, null, J)));
            }
            return jobs;
        }

        /// <summary>
        /// 모든 구성을 전용 스레드 WorkerCount개로 나눠 돌리고 TSV를 돌려줌. 중단되면 null.
        /// Parallel.For(스레드 풀)를 쓰지 않는 이유는 RankSimMenu 설명 참고: 스레드 풀이 막히면 Unity의 스크립트 컴파일이 멈춤
        /// </summary>
        public static string RunJobs(List<(string label, Func<Res> run)> jobs)
        {
            var res = new Res[jobs.Count];
            int next = -1;
            Exception error = null;
            var threads = new List<Thread>();
            for (int w = 0; w < WorkerCount; w++)
            {
                var th = new Thread(() =>
                {
                    try
                    {
                        while (!CancelRequested)
                        {
                            int i = Interlocked.Increment(ref next);
                            if (i >= jobs.Count) break;
                            res[i] = jobs[i].run();
                        }
                    }
                    catch (ThreadAbortException) { }
                    catch (Exception e) { Interlocked.CompareExchange(ref error, e, null); CancelRequested = true; }
                }) { IsBackground = true, Name = "RankSim worker", Priority = System.Threading.ThreadPriority.BelowNormal };
                th.Start();
                threads.Add(th);
            }
            foreach (var th in threads) th.Join();
            if (error != null) throw new Exception("순위 시뮬레이션 중 오류", error);
            if (CancelRequested) return null;
            var sb = new StringBuilder();
            for (int i = 0; i < jobs.Count; i++) sb.AppendLine(Row(jobs[i].label, res[i]));
            return sb.ToString();
        }
    }
}
