using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SteamPunkCard.Battle.View;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 화면 점검 (2026-11-22). 메뉴: SteamPunkCard > 화면 점검 (자동 플레이 스크린샷)
    ///
    /// 플레이를 켜고 정해진 순서로 화면을 넘기면서 스크린샷을 Logs/VisualCheck/에 남김:
    /// 지도 (출발 전 · 중간) → 일반 전투 (웨이브 알림 3번, 다음 웨이브의 적 등장, 전투 끝 화면의 MVP) → 정예 · 보스 전투의 알림 → 보스 전투 끝 화면.
    /// 사람이 직접 눌러 보지 않아도 화면이 깨지지 않았는지 사진으로 확인하려고 만든 것. 끝나면 플레이를 끄고 Logs/VisualCheck/done.txt를 씀.
    /// 메뉴 대신 Logs/VisualCheck.request 파일을 만들어도 시작됨 (에디터 창이 다른 창에 가려 메뉴를 누를 수 없을 때)
    /// </summary>
    [InitializeOnLoad]
    public static class VisualCheck
    {
        const string RequestFile = "Logs/VisualCheck.request";
        const string OutDir = "Logs/VisualCheck";
        const string ActiveKey = "SteamPunkCard.VisualCheck.Active";
        const string RestartKey = "SteamPunkCard.VisualCheck.Restart";
        const int SuperSize = 2;

        static readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
        static readonly StringBuilder report = new StringBuilder();
        static double waitUntil, nextPoll;
        static int shots;

        static VisualCheck()
        {
            EditorApplication.update += Update;
            EditorApplication.playModeStateChanged += OnPlayMode;
            if (EditorApplication.isPlaying && SessionState.GetBool(ActiveKey, false) && stack.Count == 0) Begin(); // 도메인 리로드를 켜고 플레이를 시작한 경우
        }

        [MenuItem("SteamPunkCard/화면 점검 (자동 플레이 스크린샷)")]
        public static void Request()
        {
            if (SessionState.GetBool(ActiveKey, false)) { Debug.LogWarning("[VisualCheck] 이미 돌아가는 중"); return; }
            if (EditorApplication.isCompiling) { Debug.LogWarning("[VisualCheck] 스크립트 컴파일이 끝난 뒤에 다시 눌러 주세요"); return; }
            SessionState.SetBool(ActiveKey, true);
            Debug.Log("[VisualCheck] 시작: 플레이를 켜고 스크린샷을 " + OutDir + "에 남겨요 (1분쯤)");
            if (EditorApplication.isPlaying)
            {
                SessionState.SetBool(RestartKey, true); // 지금 플레이를 끄고, 꺼지면 다시 켬
                EditorApplication.isPlaying = false;
            }
            else EditorApplication.isPlaying = true;
        }

        static void OnPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(ActiveKey, false)) Begin();
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                stack.Clear();
                if (SessionState.GetBool(RestartKey, false))
                {
                    SessionState.EraseBool(RestartKey);
                    EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
                }
                else if (SessionState.GetBool(ActiveKey, false)) Finish("플레이가 중간에 꺼짐");
            }
        }

        /// <summary>터치 조작으로 점검 (2026-12-07 모바일). 저장된 설정은 건드리지 않고 이번 플레이에서만 켬</summary>
        public static void RequestTouch()
        {
            SessionState.SetBool(TouchKey, true);
            Request();
        }

        const string TouchKey = "SteamPunkCard.VisualCheck.Touch";

        static void Begin()
        {
            if (SessionState.GetBool(TouchKey, false)) GameSettings.Current.touchUi = TouchUiMode.On; // 메모리에서만 (저장하지 않음)
            stack.Clear();
            report.Length = 0;
            TextClipScan.Reset();
            shots = 0;
            waitUntil = 0;
            stack.Push(Script());
        }

        static void Update()
        {
            double now = EditorApplication.timeSinceStartup;
            if (stack.Count == 0)
            {
                if (now < nextPoll) return;
                nextPoll = now + 1.0;
                if (!File.Exists(RequestFile) || EditorApplication.isCompiling || SessionState.GetBool(ActiveKey, false)) return;
                File.Delete(RequestFile);
                Request();
                return;
            }
            if (!EditorApplication.isPlaying || now < waitUntil) return;
            try
            {
                var top = stack.Peek();
                if (!top.MoveNext()) { stack.Pop(); if (stack.Count == 0) Finish(null); return; }
                if (top.Current is float seconds) waitUntil = now + seconds;
                else if (top.Current is IEnumerator inner) stack.Push(inner);
            }
            catch (Exception e)
            {
                stack.Clear();
                Finish("예외: " + e);
            }
        }

        static void Finish(string error)
        {
            SessionState.EraseBool(ActiveKey);
            SessionState.EraseBool(RestartKey);
            if (SessionState.GetBool(TouchKey, false)) { SessionState.EraseBool(TouchKey); GameSettings.Reload(); }
            string text = (error == null ? "OK" : "FAIL " + error) + Environment.NewLine + "스크린샷 " + shots + "장" + Environment.NewLine + report;
            try { Directory.CreateDirectory(OutDir); File.WriteAllText(OutDir + "/done.txt", text); } catch (Exception) { }
            if (error == null) Debug.Log("[VisualCheck] 끝: " + text); else Debug.LogError("[VisualCheck] 끝: " + text);
            if (EditorApplication.isPlaying) EditorApplication.delayCall += () => EditorApplication.isPlaying = false;
        }

        // ───────────────────────────── 순서 ─────────────────────────────
        static void Shot(string name)
        {
            shots++;
            ScreenCapture.CaptureScreenshot($"{OutDir}/{shots:00}_{name}.png", SuperSize);
            report.AppendLine($"{shots:00}_{name}");
            try { report.Append(TextClipScan.Scan()); } catch (Exception e) { report.AppendLine("  글자 점검 실패: " + e.Message); } // 잘리는 글자 (2026-12-07)
        }

        static void Note(string text) => report.AppendLine("  " + text);

        static IEnumerator Until(Func<bool> done, float maxSeconds, string what)
        {
            double end = EditorApplication.timeSinceStartup + maxSeconds;
            while (!done())
            {
                if (EditorApplication.timeSinceStartup > end) throw new Exception("기다리다 시간 초과: " + what);
                yield return null;
            }
        }

        static void CloseViews()
        {
            foreach (var v in Object.FindObjectsByType<MainMenuView>(FindObjectsSortMode.None)) Object.Destroy(v.gameObject);
            foreach (var v in Object.FindObjectsByType<JourneyMapView>(FindObjectsSortMode.None)) Object.Destroy(v.gameObject);
            foreach (var v in Object.FindObjectsByType<BattleView>(FindObjectsSortMode.None)) Object.Destroy(v.gameObject);
        }

        static IEnumerator Script()
        {
            if (Directory.Exists(OutDir))
                foreach (var f in Directory.GetFiles(OutDir)) File.Delete(f);
            Directory.CreateDirectory(OutDir);
            yield return 1.2f; // 씬이 뜨고 부트스트랩이 메인 메뉴를 만들 때까지
            // 메인 메뉴 (2026-11-27): 첫 화면 → 전투 진입 → 시작 카드 → 창 2개 → 파티 편성 → 전투원 보기 → 장비 도감
            // 스크린샷은 프레임 끝에 찍혀서, 찍은 뒤 0.3초 기다렸다가 다음 화면으로 넘어감
            var menu = Object.FindFirstObjectByType<MainMenuView>();
            if (menu != null && SessionState.GetBool(TouchKey, false)) // 터치 점검: 메뉴가 터치를 켜기 전에 만들어졌으면 다시 엶
            {
                bool proto = menu.name.StartsWith("Prototype");
                Object.Destroy(menu.gameObject);
                yield return 0.2f;
                MainMenuView.Open(proto);
                yield return 0.6f;
                menu = Object.FindFirstObjectByType<MainMenuView>();
            }
            if (menu == null) Note("메인 메뉴 없음");
            else
            {
                Shot("menu_hub"); yield return 0.3f;
                menu.Go(MainMenuView.Page.Entry); yield return 0.4f;
                Shot("menu_entry"); yield return 0.3f;
                menu.ShowCardSwap(false); yield return 0.4f;
                Shot("menu_card_swap"); yield return 0.3f;
                menu.ShowCardSwap(true); yield return 0.4f;
                Shot("menu_card_swap_picked"); yield return 0.3f;
                menu.Back(); yield return 0.2f;
                menu.ShowSheet(false); yield return 0.4f;
                Shot("menu_sheet_party"); yield return 0.3f;
                menu.ShowSheet(true); yield return 0.4f;
                Shot("menu_sheet_auto"); yield return 0.3f;
                menu.HideSheet();
                menu.Back();
                menu.Go(MainMenuView.Page.Party); yield return 0.4f;
                Shot("menu_party"); yield return 0.3f;
                menu.Back();
                menu.Go(MainMenuView.Page.Characters); yield return 0.4f;
                Shot("menu_characters"); yield return 0.3f;
                menu.ShowCharacterTab(CardLibrary.Rose, 0); yield return 0.4f;
                Shot("menu_characters_art"); yield return 0.3f;
                menu.ShowCharacterTab(CardLibrary.Rose, 1); yield return 0.4f;
                Shot("menu_characters_cards"); yield return 0.3f;
                menu.Back();
                menu.Go(MainMenuView.Page.Equipment); yield return 0.4f;
                Shot("menu_equipment"); yield return 0.3f;
            }
            CloseViews();
            yield return 0.2f;

            var preset = new PartyPreset { members = CardLibrary.DefaultPartyIds.ToList(), leader = CardLibrary.DefaultLeaderId };
            preset.Normalize();
            var run = preset.CreateRun(-1, prototype: false);
            run.Map = JourneyMap.Generate(20261122);
            var map = run.Map;
            Note($"지도: 칸 {map.Nodes.Count}개, 층마다 {string.Join(" ", Enumerable.Range(0, JourneyMap.Layers).Select(l => map.LayerNodes(l).Count()))}");

            JourneyMapView.Open(run);
            yield return 0.8f;
            Shot("map_start");
            yield return 0.3f;

            // 6층까지 아무 길로 간 것처럼 (전투는 건너뜀)
            var rng = new System.Random(5);
            while (map.Floor < 6)
            {
                var opts = map.Reachable();
                map.Enter(opts[rng.Next(opts.Count)]);
                map.Clear();
            }
            run.Cogs = 120;
            run.Equip(run.Party[0], Equipment.Get("eq_tally"));
            run.EquipCharges["eq_tally"] = 4;
            run.Equip(run.Party[1], Equipment.Get("eq_counter"));
            run.Equip(run.Party[2], Equipment.Get("eq_proxy"));
            CloseViews();
            yield return 0.1f;
            JourneyMapView.Open(run);
            yield return 0.8f;
            Shot("map_mid");
            yield return 0.3f;

            // 일반 전투 (웨이브 3개): 갈 수 있는 칸 중에 없으면 지도의 아무 3웨이브 일반 전투로
            var normal = map.Reachable().FirstOrDefault(n => n.Kind == NodeKind.Battle && n.Waves == 3)
                         ?? map.Nodes.First(n => n.Kind == NodeKind.Battle && n.Waves == 3 && n.Layer > map.Current.Layer);
            yield return Fight(run, normal, "normal", playSeconds: 3.5f, everyWave: true);

            var elite = map.Nodes.First(n => n.Kind == NodeKind.Elite && n.Layer > JourneyMap.RestLayer);
            yield return Fight(run, elite, "elite", playSeconds: 0f, everyWave: false);

            var boss = map.Nodes.First(n => n.Kind == NodeKind.Boss);
            yield return Fight(run, boss, "boss", playSeconds: 1.5f, everyWave: false);

            // 보스를 잡은 뒤의 지도
            JourneyMapView.Open(run);
            yield return 0.8f;
            Shot("map_cleared");
            yield return 0.4f;
            CloseViews();
        }

        /// <summary>그 칸의 전투를 열어 웨이브마다 사진을 찍음. playSeconds = 웨이브마다 기본 오토로 실제로 싸우게 두는 시간 (그 뒤 남은 적은 바로 쓰러뜨림)</summary>
        static IEnumerator Fight(RunState run, MapNode node, string tag, float playSeconds, bool everyWave)
        {
            var map = run.Map;
            CloseViews();
            yield return 0.1f;
            if (!map.Enter(node)) { map.CurrentId = node.Id; map.CurrentCleared = false; node.Visited = true; }
            BattleView.StartRun(run);
            BattleView view = null;
            yield return Until(() => (view = Object.FindFirstObjectByType<BattleView>()) != null && view.Battle != null, 3f, tag + " 전투 화면");
            var b = view.Battle;
            Note($"{tag}: {b.Encounter.Name} · {b.Encounter.Kind} · 웨이브 {b.WaveCount}개 · 알림 '{Encounters.WaveTitle(0, b.WaveCount)} / {Encounters.WaveCheer(b.Encounter.Kind, 0, b.WaveCount)}'");
            if (!b.InWaveBreak) throw new Exception(tag + ": 전투가 시작됐는데 웨이브 알림이 없음");
            yield return 0.18f;
            Shot(tag + "_wave1_glitch");
            yield return 0.75f;
            Shot(tag + "_wave1");

            for (int w = 0; w < b.WaveCount; w++)
            {
                yield return Until(() => !b.InWaveBreak, 5f, $"{tag} 웨이브 {w + 1} 알림 끝");
                if (b.Wave != w) throw new Exception($"{tag}: 웨이브 번호 {b.Wave} (기대 {w})");
                if (w > 0 && everyWave)
                {
                    yield return 0.25f;
                    Shot($"{tag}_wave{w + 1}_enemies_entering");
                    yield return 0.6f;
                }
                var ai = new AutoPlayer();
                double until = EditorApplication.timeSinceStartup + playSeconds;
                while (EditorApplication.timeSinceStartup < until && b.Result == BattleResult.None && !b.InWaveBreak && b.Enemies.Any(e => e.Alive))
                {
                    ai.Update(b, Time.deltaTime);
                    yield return null;
                }
                if (w == 0 && everyWave) { Shot(tag + "_fighting"); yield return 0.2f; }
                foreach (var e in b.Enemies.Where(x => x.Alive).ToList()) b.DealDamage(e, e.Hp + e.Shield + 9999, DamageType.None, null);
                if (w < b.WaveCount - 1)
                {
                    yield return Until(() => b.InWaveBreak, 3f, $"{tag} 웨이브 {w + 2} 알림");
                    if (everyWave || w == b.WaveCount - 2)
                    {
                        yield return 0.9f;
                        Shot($"{tag}_wave{w + 2}");
                    }
                }
            }
            yield return Until(() => b.Result != BattleResult.None, 3f, tag + " 전투 끝");
            if (b.Result != BattleResult.Victory) throw new Exception(tag + ": 결과 " + b.Result);
            var rank = Mvp.Rank(b.Stats, run.Party.Select(c => c.Id).ToList(), run.Party.Sum(c => run.MaxHpOf(c)));
            Note($"{tag} MVP: " + string.Join(" · ", rank.Select(r => $"{CardLibrary.Character(r.Id).Name} {r.Score:0}")));
            yield return 2.4f; // 끝 화면은 1.2초 뒤에 뜸
            Shot(tag + "_end");
            yield return 0.4f;
            run.PendingLoot = null; // 정예 전리품은 이 점검에서는 넘김
            CloseViews();
            yield return 0.1f;
        }
    }
}
