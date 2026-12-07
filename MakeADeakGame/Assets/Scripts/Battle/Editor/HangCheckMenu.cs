using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 멈춤(끝나지 않는 반복) 찾기 (2026-11-21). 메뉴: SteamPunkCard > 멈춤 찾기 (무작위 플레이)
    ///
    /// 무작위 파티 · 무작위 장비(같은 장비 겹쳐 끼기 포함) · 무작위 강화 상태로, 낼 수 있는 카드를 아무거나 마구 내면서 전투를 돌림.
    /// 감시 스레드가 지켜보다가 동작 하나(카드 1장 사용, 리더 스킬 1번, 시간 0.05초 진행 등)가 5초 넘게 끝나지 않으면
    /// 그 동작을 Console에 [HangCheck] 멈춤 발견으로 남기고 그 스레드를 끊음.
    ///
    /// 여기서 찾는 것은 "한 번의 동작이 끝나지 않아 화면이 얼어붙는" 경우. 드로우 · 코스트가 계속 도는 무한 순환은
    /// 시간이 흐르면서 도는 이 게임의 콘셉트라 대상이 아님.
    /// 순위 시뮬레이션과 마찬가지로 전용 스레드에서 돌고, 스크립트를 다시 컴파일하면 바로 중단됨.
    /// </summary>
    [InitializeOnLoad]
    public static class HangCheckMenu
    {
        const int Trials = 1600;
        const float StuckSeconds = 5f;

        class Worker
        {
            public Thread Thread;
            public long Beat;                  // 동작 하나가 끝날 때마다 +1
            public volatile string Doing = "";
            public volatile bool Done;
            public int Battles, Wins, Losses, Unfinished, Errors, MaxHand, MaxPile;
            public long Actions;
            public double SlowestMs;
            public string Slowest = "";
            public readonly List<string> ErrorNotes = new List<string>();
        }

        static volatile bool running, cancel;
        static Thread watchdog;

        static HangCheckMenu()
        {
            CompilationPipeline.compilationStarted += _ => cancel = true;
            AssemblyReloadEvents.beforeAssemblyReload += () => { cancel = true; var t = watchdog; if (t != null && t.IsAlive) t.Join(2000); };
            EditorApplication.quitting += () => cancel = true;
        }

        /// <summary>
        /// 에디터를 띄우지 않고 명령줄에서 돌릴 때 (끝날 때까지 기다렸다가 에디터를 닫음):
        /// Unity.exe -batchmode -projectPath (프로젝트) -executeMethod SteamPunkCard.Battle.EditorTools.HangCheckMenu.RunBatch -logFile (로그)
        /// </summary>
        public static void RunBatch()
        {
            Run();
            var t = watchdog;
            if (t != null) t.Join();
            EditorApplication.Exit(0);
        }

        [MenuItem("SteamPunkCard/멈춤 찾기 (무작위 플레이)")]
        public static void Run()
        {
            if (running) { Debug.LogWarning("[HangCheck] 이미 돌아가는 중"); return; }
            if (EditorApplication.isCompiling) { Debug.LogWarning("[HangCheck] 스크립트 컴파일이 끝난 뒤에 다시 눌러 주세요"); return; }
            running = true;
            cancel = false;
            // 지연 초기화되는 정적 카드를 여러 스레드가 동시에 만들지 않게 미리 만들어 둠
            CardLibrary.AllDerivatives().ToList(); var _ = CardLibrary.EngineCard; _ = CardLibrary.CapsuleCard; _ = CardLibrary.FullRepairCard; var __ = Equipment.All;

            int count = Math.Max(1, Math.Min(8, Environment.ProcessorCount - 2));
            var workers = new List<Worker>();
            for (int i = 0; i < count; i++)
            {
                var w = new Worker();
                int first = i, step = count;
                w.Thread = new Thread(() => Work(w, first, step), 16 * 1024 * 1024)
                    { IsBackground = true, Name = "HangCheck worker", Priority = System.Threading.ThreadPriority.BelowNormal };
                workers.Add(w);
            }
            Debug.Log($"[HangCheck] 시작: 무작위 전투 {Trials}판 · 스레드 {count}개 (몇 분 걸려요. 결과는 Console에 [HangCheck]로 남아요)");
            foreach (var w in workers) w.Thread.Start();

            watchdog = new Thread(() => Watch(workers)) { IsBackground = true, Name = "HangCheck watchdog" };
            watchdog.Start();
        }

        static void Watch(List<Worker> workers)
        {
            var started = System.Diagnostics.Stopwatch.StartNew();
            var last = new long[workers.Count];
            var idle = new float[workers.Count];
            int hangs = 0;
            try
            {
                while (workers.Any(w => !w.Done))
                {
                    Thread.Sleep(250);
                    if (cancel) { Debug.LogWarning("[HangCheck] 스크립트를 다시 컴파일해서 중단했어요"); return; }
                    for (int i = 0; i < workers.Count; i++)
                    {
                        var w = workers[i];
                        if (w.Done) continue;
                        long now = Interlocked.Read(ref w.Beat);
                        if (now != last[i]) { last[i] = now; idle[i] = 0f; continue; }
                        idle[i] += 0.25f;
                        if (idle[i] < StuckSeconds) continue;
                        hangs++;
                        Debug.LogError($"[HangCheck] 멈춤 발견! {StuckSeconds:0}초 넘게 끝나지 않는 동작:\n{w.Doing}");
                        try { w.Thread.Abort(); } catch (Exception) { }
                        w.Done = true;
                    }
                }
                int battles = workers.Sum(w => w.Battles), errors = workers.Sum(w => w.Errors);
                var slow = workers.OrderByDescending(w => w.SlowestMs).First();
                string summary =
                    $"[HangCheck] 끝: 무작위 전투 {battles}판 · 동작 {workers.Sum(w => w.Actions):N0}번 · {started.Elapsed.TotalSeconds:0}초\n" +
                    $"멈춤 {hangs}건 · 예외 {errors}건\n" +
                    $"승 {workers.Sum(w => w.Wins)} · 패 {workers.Sum(w => w.Losses)} · 240초 안에 안 끝남 {workers.Sum(w => w.Unfinished)}" +
                    $" · 최대 손패 {workers.Max(w => w.MaxHand)}장 · 최대 덱+버린 패 {workers.Max(w => w.MaxPile)}장\n" +
                    $"가장 오래 걸린 동작 {slow.SlowestMs:0.0}ms: {slow.Slowest}";
                foreach (var note in workers.SelectMany(w => w.ErrorNotes).Take(8)) summary += "\n예외: " + note;
                if (hangs > 0 || errors > 0) Debug.LogError(summary);
                else Debug.Log(summary);
            }
            finally
            {
                cancel = true; // 남은 스레드가 있으면 멈추게
                running = false;
            }
        }

        /// <summary>first, first + step, first + 2·step ... 번째 판을 돌림 (판 번호가 곧 시드라서 스레드 수와 상관없이 같은 판이 나옴)</summary>
        static void Work(Worker w, int first, int step)
        {
            var all = CardLibrary.AllCharacterIds;
            var sw = new System.Diagnostics.Stopwatch();
            try
            {
                for (int t = first; t < Trials && !cancel; t += step)
                {
                    var rng = new System.Random(77000 + t);
                    var ids = all.OrderBy(_ => rng.Next()).Take(4).ToList();
                    string leader = ids[rng.Next(ids.Count)];
                    bool fullDeck = rng.Next(3) == 0;
                    string label = $"판 {t} (시드 {77000 + t}) · {string.Join(",", ids)} · 리더 {leader} · {(fullDeck ? "모든 카드" : "여정 덱")}";
                    try
                    {
                        var p = new PartyPreset { members = ids, leader = leader };
                        p.Normalize();
                        var run = p.CreateRun(-1, prototype: false);
                        run.Map = JourneyMap.Generate(t + 1);

                        // 덱: 여정 시작 덱 또는 전부 모은 덱. 강화 · 초강화도 무작위로
                        foreach (var ch in run.Party)
                            foreach (var d in ch.Cards)
                            {
                                if (!run.InCardPool(ch, d)) continue;
                                if (fullDeck || rng.Next(3) == 0) run.Owned[d.Id] = d.Copies;
                                if (d.CanEpiphany && run.IsComplete(d) && rng.Next(2) == 0)
                                {
                                    run.EpiState(d).Epiphany = true;
                                    if (rng.Next(2) == 0) run.EpiState(d).Divine = (DivineKind)(1 + rng.Next(3));
                                }
                            }
                        // 장비: 전투원마다 0~3개, 같은 장비가 겹쳐도 됨 (시작 손패 · 드로우 속도가 크게 쌓이는 경우까지)
                        foreach (var ch in run.Party)
                            for (int s = rng.Next(Equipment.Slots + 1); s > 0; s--)
                                run.Equip(ch, rng.Next(4) == 0 ? Equipment.Get("eq_satchel") : Equipment.All[rng.Next(Equipment.All.Count)]);
                        run.RecycleBonus = rng.Next(4) == 0 ? rng.Next(30) : 0;
                        run.Graft = rng.Next(4) == 0 ? rng.Next(40) : 0;

                        // 지도의 아무 전투 칸 (가끔 연장전)
                        var fights = run.Map.Nodes.Where(n => n.IsFight).ToList();
                        run.Map.CurrentId = fights[rng.Next(fights.Count)].Id;
                        run.Map.CurrentCleared = false;
                        if (rng.Next(6) == 0) run.Map.Overtime = rng.Next(1, 6);

                        Step(w, label + " · 전투 만들기");
                        var b = Battle.CreatePrototype(t, run);
                        b.Start();
                        bool useAuto = rng.Next(4) == 0; // 4판 중 1판은 기본 오토에 끼어들기
                        var ai = new AutoPlayer();
                        int guard = 0;
                        while (b.Result == BattleResult.None && b.Time < 240f && guard++ < 20000 && !cancel)
                        {
                            // 선택 창(조커 · 초강화)은 아무거나 골라서 바로 닫음
                            int choiceGuard = 0;
                            while (b.IsWaitingChoice && choiceGuard++ < 200)
                            {
                                if (b.CurrentChoice is JokerChoice)
                                {
                                    var pool = b.Deck.Concat(b.Discard).ToList();
                                    var pick = pool.Count > 0 && rng.Next(8) != 0 ? pool[rng.Next(pool.Count)] : null;
                                    Do(w, sw, label, $"조커 선택 {pick}", () => b.ResolveJoker(pick));
                                }
                                else Do(w, sw, label, "초강화 선택", () => b.ResolveDivine((DivineKind)(1 + rng.Next(3))));
                            }
                            if (b.IsWaitingChoice) throw new Exception("선택 창이 200번을 골라도 닫히지 않음");

                            if (useAuto) Do(w, sw, label, "오토", () => ai.Update(b, 0.05f));

                            // 한 틱에 0~4번 마구 누르기
                            for (int k = rng.Next(5); k > 0 && b.Result == BattleResult.None && !b.IsWaitingChoice; k--)
                            {
                                int roll = rng.Next(100);
                                string state = $"(손패 {b.Hand.Count} · 덱 {b.Deck.Count} · 버린 패 {b.Discard.Count} · 코스트 {b.Cost:0.0} · t={b.Time:0.0})";
                                if (roll < 70)
                                {
                                    var playable = b.Hand.Where(b.CanPlay).ToList();
                                    if (playable.Count == 0) continue;
                                    var c = playable[rng.Next(playable.Count)];
                                    Do(w, sw, label, $"카드 사용 {c} {state}", () => b.Play(c));
                                }
                                else if (roll < 85)
                                {
                                    if (b.LeaderReady) Do(w, sw, label, $"리더 스킬 {b.Leader.LeaderCard.Name} {state}", () => b.UseLeader());
                                }
                                else if (roll < 92)
                                {
                                    if (b.DiscardReady && b.Hand.Count > 0)
                                    {
                                        int count = b.Hand.Count;
                                        Do(w, sw, label, $"버리기 명령 {count}장 {state}", () => b.DiscardCommand());
                                    }
                                }
                                else if (b.Hand.Count > 1)
                                {
                                    var c = b.Hand[rng.Next(b.Hand.Count)];
                                    int to = rng.Next(b.Hand.Count);
                                    Do(w, sw, label, "손패 순서 바꾸기", () => b.MoveInHand(c, to));
                                }
                            }
                            Do(w, sw, label, $"시간 진행 (t={b.Time:0.0})", () => b.Tick(0.05f));
                            w.MaxHand = Math.Max(w.MaxHand, b.Hand.Count);
                            w.MaxPile = Math.Max(w.MaxPile, b.Deck.Count + b.Discard.Count);
                        }
                        if (cancel) break;
                        w.Battles++;
                        if (b.Result == BattleResult.Victory) w.Wins++;
                        else if (b.Result == BattleResult.Defeat) w.Losses++;
                        else w.Unfinished++;
                    }
                    catch (ThreadAbortException) { throw; }
                    catch (Exception e)
                    {
                        w.Battles++;
                        w.Errors++;
                        if (w.ErrorNotes.Count < 4)
                            w.ErrorNotes.Add($"{w.Doing}\n  → {e.GetType().Name}: {e.Message}\n  {e.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}");
                    }
                }
            }
            catch (ThreadAbortException) { }
            finally { w.Done = true; }
        }

        static void Step(Worker w, string what)
        {
            w.Doing = what;
            Interlocked.Increment(ref w.Beat);
        }

        static void Do(Worker w, System.Diagnostics.Stopwatch sw, string label, string what, Action act)
        {
            Step(w, label + " · " + what);
            sw.Restart();
            act();
            double ms = sw.Elapsed.TotalMilliseconds;
            w.Actions++;
            if (ms > w.SlowestMs) { w.SlowestMs = ms; w.Slowest = label + " · " + what; }
        }
    }
}
