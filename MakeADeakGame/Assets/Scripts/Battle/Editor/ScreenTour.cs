using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SteamPunkCard.Battle.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 화면 비율 점검 (2026-12-13 모바일 반응형). 정해 둔 화면들을 여러 해상도로 차례로 열어 사진과 글자 점검(TextClipScan)을 남김.
    /// VisualCheck는 전투 흐름 하나를 한 해상도로 보는 것이고, 이것은 메뉴 · 이벤트 · 상점 · 전투 화면을 비율마다 보는 것.
    ///   Run(sizes, only, touch, insetPx)
    ///     sizes    "1920x1080,2340x1080" (비우면 휴대폰 비율 4가지 + 태블릿)
    ///     only     화면 이름에 이 글이 들어간 묶음만 ("menu", "journey", "battle", "story", "modal", "tutorial". 비우면 전부)
    ///     insetPx  왼쪽 카메라 구멍 흉내 (MobileUI.EditorInset, 화면 픽셀)
    /// 결과: Logs/ScreenTour/[폭x높이]/이름.png (PC 화면은 PC_[폭x높이]) · report.txt, 끝나면 Logs/ScreenTour/done.txt.
    /// Logs/ScreenTour.request 파일(한 줄: "sizes|only|touch|inset")로도 시작됨. 점검 중에 바뀐 저장 데이터는 끝나면 되돌림
    /// </summary>
    [InitializeOnLoad]
    public static class ScreenTour
    {
        const string OutDir = "Logs/ScreenTour", RequestFile = "Logs/ScreenTour.request";
        const string Key = "SteamPunkCard.ScreenTour.Spec";
        public const string PhoneSizes = "1920x1080,2340x1080,2400x1080,2990x1080,1440x1080";

        static readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
        static readonly StringBuilder report = new StringBuilder();
        static double waitUntil, nextPoll;
        static string dir, only = "";
        static int shots;

        static ScreenTour()
        {
            EditorApplication.update += Update;
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetString(Key, "") != "") Begin();
                else if (s == PlayModeStateChange.EnteredEditMode && SessionState.GetString(Key, "") != "") Finish("플레이가 중간에 꺼짐");
            };
        }

        [MenuItem("SteamPunkCard/화면 비율 점검 (휴대폰 · 태블릿)")]
        static void Menu() => Run(PhoneSizes);

        public static void Run(string sizes = null, string only = "", bool touch = true, int insetPx = 0)
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling) { Debug.LogWarning("[ScreenTour] 플레이 · 컴파일이 끝난 뒤에 시작해 주세요"); return; }
            if (File.Exists(OutDir + "/done.txt")) File.Delete(OutDir + "/done.txt");
            SessionState.SetString(Key, $"{(string.IsNullOrEmpty(sizes) ? PhoneSizes : sizes)}|{only}|{(touch ? 1 : 0)}|{insetPx}");
            EditorApplication.isPlaying = true;
        }

        static void Begin()
        {
            var p = SessionState.GetString(Key, "").Split('|');
            Application.runInBackground = true;
            GameSettings.Current.touchUi = p[2] == "1" ? TouchUiMode.On : TouchUiMode.Off; // 메모리에서만 (저장하지 않음)
            MobileUI.EditorInset = int.Parse(p[3]);
            only = p[1];
            shots = 0;
            Backup();
            stack.Clear();
            stack.Push(Tour(p[0].Split(',')));
        }

        static void Update()
        {
            double now = EditorApplication.timeSinceStartup;
            if (stack.Count == 0)
            {
                if (now < nextPoll) return;
                nextPoll = now + 1.0;
                if (!File.Exists(RequestFile) || EditorApplication.isCompiling || EditorApplication.isPlaying) return;
                var p = (File.ReadAllText(RequestFile).Trim() + "|||").Split('|');
                File.Delete(RequestFile);
                Run(p[0], p[1], p[2] != "0", int.TryParse(p[3], out int inset) ? inset : 0);
                return;
            }
            if (!EditorApplication.isPlaying || now < waitUntil) return;
            try
            {
                var top = stack.Peek();
                if (!top.MoveNext()) { stack.Pop(); if (stack.Count == 0) Finish(null); return; }
                if (top.Current is float s) waitUntil = now + s;
                else if (top.Current is IEnumerator inner) stack.Push(inner);
            }
            catch (Exception e) { stack.Clear(); Finish("예외: " + e); }
        }

        static void Finish(string error)
        {
            SessionState.EraseString(Key);
            MobileUI.EditorInset = 0;
            Restore();
            GameSettings.Reload();
            Directory.CreateDirectory(OutDir);
            if (report.Length > 0 && dir != null) File.WriteAllText(dir + "/report.txt", report.ToString());
            File.WriteAllText(OutDir + "/done.txt", (error == null ? "OK" : "FAIL " + error) + $"\n사진 {shots}장\n");
            Debug.Log("[ScreenTour] 끝 " + (error ?? "OK"));
            if (EditorApplication.isPlaying) EditorApplication.delayCall += () => EditorApplication.isPlaying = false;
        }

        // 점검 중에 바뀌는 저장 값 (파티에서 빼기 · 전투 숙련도 · 튜토리얼 표시 …)은 끝나면 되돌림
        static readonly string[] TextKeys = { "SteamPunkCard.Parties.v1", "SteamPunkCard.Saves.v1", "SteamPunkCard.Proficiency.v1", "SteamPunkCard.AutoPresets.v1", "SteamPunkCard.Settings.v1" };
        static readonly string[] IntKeys = { "SteamPunkCard.StoryDeck.v1", "SteamPunkCard.StoryCleared.v1", "SteamPunkCard.GraftBest.v1", "SteamPunkCard.NayuUnlocked.v1", "SteamPunkCard.TutorialDone",
            "SteamPunkCard.TutorialDone.growth", "SteamPunkCard.TutorialDone.auto", "SteamPunkCard.TutorialDone.journey", "SteamPunkCard.TutorialDone.trial_cast" };
        static string BackupKey(string k) => "ScreenTour.Backup." + k;

        static void Backup()
        {
            foreach (var k in TextKeys) SessionState.SetString(BackupKey(k), PlayerPrefs.HasKey(k) ? "1" + PlayerPrefs.GetString(k) : "");
            foreach (var k in IntKeys) SessionState.SetString(BackupKey(k), PlayerPrefs.HasKey(k) ? "1" + PlayerPrefs.GetInt(k) : "");
        }

        static void Restore()
        {
            foreach (var k in TextKeys.Concat(IntKeys))
            {
                string v = SessionState.GetString(BackupKey(k), null);
                if (v == null) continue;
                if (v == "") PlayerPrefs.DeleteKey(k);
                else if (TextKeys.Contains(k)) PlayerPrefs.SetString(k, v.Substring(1));
                else PlayerPrefs.SetInt(k, int.Parse(v.Substring(1)));
                SessionState.EraseString(BackupKey(k));
            }
            PlayerPrefs.Save();
        }

        // ───────────────────────────── 도우미 ─────────────────────────────
        static IEnumerator Shot(string name, float settle = 0.55f)
        {
            yield return settle;
            shots++;
            ScreenCapture.CaptureScreenshot($"{dir}/{name}.png");
            report.AppendLine($"== {name}");
            try { report.Append(TextClipScan.Scan()); } catch (Exception e) { report.AppendLine("  글자 점검 실패: " + e.Message); }
            try { TextAlignScan.Log(dir, name); } catch (Exception e) { report.AppendLine("  정렬 재기 실패: " + e.Message); } // 글자 덩어리가 칸 가운데에서 벗어난 정도 → align.tsv (2026-12-18)
            yield return 0.25f;
        }

        static void CloseAll()
        {
            foreach (var v in Object.FindObjectsByType<MainMenuView>(FindObjectsSortMode.None)) Object.Destroy(v.gameObject);
            foreach (var v in Object.FindObjectsByType<JourneyMapView>(FindObjectsSortMode.None)) Object.Destroy(v.gameObject);
            foreach (var v in Object.FindObjectsByType<BattleView>(FindObjectsSortMode.None)) Object.Destroy(v.gameObject);
            foreach (var v in Object.FindObjectsByType<StoryDialogView>(FindObjectsSortMode.None)) Object.Destroy(v.gameObject);
        }

        /// <summary>글자에 text가 들어간 버튼을 누름 (맨 나중에 만든 것부터). 없으면 적고 넘어감</summary>
        static bool Click(string text, int nth = 0)
        {
            var hits = Object.FindObjectsByType<Button>(FindObjectsSortMode.InstanceID)
                .Where(b => b.isActiveAndEnabled && b.interactable && (b.name == text || b.GetComponentsInChildren<Text>().Any(t => t.text.Contains(text)))).ToList();
            if (hits.Count <= nth) { report.AppendLine($"  (버튼 없음: {text})"); return false; }
            hits[nth].onClick.Invoke();
            return true;
        }

        static bool Want(string group) => string.IsNullOrEmpty(only) || only.Split(' ').Any(o => group.Contains(o) || o.StartsWith(group + "/"));
        /// <summary>only = "menu/party menu/equip"처럼 묶음 안의 화면만 고를 때</summary>
        static bool WantShot(string group, string name) =>
            string.IsNullOrEmpty(only) || only.Split(' ').Any(o => o == group || (o.StartsWith(group + "/") && name.Contains(o.Substring(group.Length + 1))));

        static IEnumerator Tour(string[] sizes)
        {
            yield return 1.0f;
            foreach (var s in sizes)
            {
                var wh = s.Split('x').Select(int.Parse).ToArray();
                PlayModeWindow.SetCustomRenderingResolution((uint)wh[0], (uint)wh[1], "ScreenTour " + s);
                CloseAll();
                yield return 0.5f;
                dir = OutDir + (MobileUI.Active ? "/" : "/PC_") + s; // PC 촬영이 모바일 사진을 덮어쓰지 않게
                Directory.CreateDirectory(dir);
                report.Length = 0;
                TextClipScan.Reset();
                TextAlignScan.Reset(dir);
                if (Want("menu")) yield return Menus();
                if (Want("journey")) yield return Journeys();
                if (Want("battle")) yield return Battles();
                if (Want("story")) yield return Stories();
                if (Want("modal")) yield return Modals();
                if (Want("tutorial")) yield return TutorialRuns();
                File.WriteAllText(dir + "/report.txt", report.ToString());
                CloseAll();
                yield return 0.2f;
            }
        }

        // ───────────────────────────── 메뉴 ─────────────────────────────
        static IEnumerator Menus()
        {
            MainMenuView m = null;
            IEnumerator Page(string name, MainMenuView.Page page, Action act = null, Action act2 = null)
            {
                if (!WantShot("menu", name)) yield break;
                CloseAll();
                yield return 0.1f;
                m = MainMenuView.Open(false, page);
                yield return 0.15f;
                if (act != null) { act(); yield return 0.15f; }
                if (act2 != null) { act2(); yield return 0.15f; }
                yield return Shot("menu_" + name, 0.7f);
            }
            yield return Page("hub", MainMenuView.Page.Hub);
            yield return Page("settings", MainMenuView.Page.Hub, () => m.OpenSettings());
            yield return Page("entry", MainMenuView.Page.Entry);
            yield return Page("cardswap", MainMenuView.Page.Entry, () => m.ShowCardSwap(false));
            yield return Page("cardswap2", MainMenuView.Page.Entry, () => m.ShowCardSwap(true));
            yield return Page("sheet_party", MainMenuView.Page.Entry, () => m.ShowSheet(false));
            yield return Page("sheet_auto", MainMenuView.Page.Entry, () => m.ShowSheet(true));
            yield return Page("autoeditor", MainMenuView.Page.Entry, () => m.ShowSheet(true), () => Click("오토 규칙 편집"));
            yield return Page("party", MainMenuView.Page.Party);
            yield return Page("party_empty", MainMenuView.Page.Party, () => Click("빼기", 0));
            PlayerPrefs.SetString(TextKeys[0], SessionState.GetString(BackupKey(TextKeys[0]), "1").Substring(1)); // 뺀 파티원을 되돌림 (다음 화면 · 다음 해상도도 같은 파티로)
            yield return Page("unlock", MainMenuView.Page.Characters, () => m.OpenUnlockSheet(CardLibrary.Iso));
            yield return Page("autosettings", MainMenuView.Page.Entry, () => m.ShowSheet(true), () => { if (Click("오토 규칙 편집")) Click("공통 설정 보기"); });
            yield return Page("autopicker", MainMenuView.Page.Entry, () => m.ShowSheet(true), () => { if (Click("오토 규칙 편집")) Click("Card"); });
            yield return Page("char_intro", MainMenuView.Page.Characters, () => m.ShowCharacterTab(CardLibrary.Rose, 0));
            yield return Page("char_locked", MainMenuView.Page.Characters, () => m.ShowCharacterTab(CardLibrary.Iso, 0));
            yield return Page("char_guide", MainMenuView.Page.Characters, () => m.ShowCharacterTab(CardLibrary.Cast, 3));
            yield return Page("char_cards", MainMenuView.Page.Characters, () => m.ShowCharacterTab(CardLibrary.Rose, 1));
            // 숙련도 트리 화면 (2026-12-15, 2026-12-29부터 독립 화면): 로제타 숙련도를 조금 더해서 지난 단계 · 다음 단계가 같이 보이게.
            // 메모리에만 더함 (저장하지 않음): 에디터의 PlayerPrefs는 같은 컴퓨터의 다른 Unity 창과 함께 쓰여서, 저장하면 되돌리기 전에 다른 창이 읽어 갈 수 있음
            yield return Page("char_prof", MainMenuView.Page.Characters, () => { ProficiencyStore.Load().AddExp(CardLibrary.Rose, 1500); m.ShowProficiency(CardLibrary.Rose); });
            yield return Page("char_prof_mile", MainMenuView.Page.Characters, () => m.ShowProficiency(CardLibrary.Mari, 15));
            yield return Page("char_prof_tab", MainMenuView.Page.Characters, () => m.ShowCharacterTab(CardLibrary.Rose, MainMenuView.ProficiencyTab)); // 단계 줄을 뺀 [숙련도] 탭
            yield return Page("char_prof_click", MainMenuView.Page.Characters, () => m.ShowCharacterTab(CardLibrary.Cast, MainMenuView.ProficiencyTab), () => { if (Click("Milestone_25")) Click("숙련도 트리"); }); // 탭에서 고른 단계 그대로 버튼으로 들어가지는지
            yield return Page("char_prof_face", MainMenuView.Page.Characters, () => Click("숙련도 트리"), () => Click("ProfFace_" + CardLibrary.Mari)); // 트리 화면에서 전투원 바꾸기
            yield return Page("char_prof_cols", MainMenuView.Page.Characters, () => m.ShowProficiency(CardLibrary.Cols, 10)); // 파생 카드가 가장 많은 전투원 (진공관 다섯 색)
            yield return Page("char_prof_none", MainMenuView.Page.Characters, () => m.ShowProficiency(CardLibrary.Iso)); // 단계표가 아직 없는 전투원
            yield return Page("equip", MainMenuView.Page.Equipment);
            yield return Page("equip_engine", MainMenuView.Page.Equipment, () => Click("기관 2"));
            yield return Page("equip_attack", MainMenuView.Page.Equipment, () => Click("공격 1"));
            yield return Page("equip_support", MainMenuView.Page.Equipment, () => Click("지원 1"));
            yield return Page("story", MainMenuView.Page.Story);
            yield return Page("story_own", MainMenuView.Page.Story, () => Click("내 세이브 파티"));
            StoryStore.UseOwnDeck = false;
            yield return Page("tutorials", MainMenuView.Page.Tutorials);
            SeedSaves();
            yield return Page("saves", MainMenuView.Page.Saves);
            yield return Page("saves_divine", MainMenuView.Page.Saves, () => // 초강화 · 강화 · 공용 카드가 가장 많은 세이브
            {
                var all = SaveStore.Load().saves;
                int best = Enumerable.Range(0, all.Count).OrderByDescending(i => all[i].epiphanies.Count(e => e.divine != 0) * 10 + all[i].epiphanies.Count + all[i].commons.Count).First();
                m.ShowSave(best);
            });
            yield return Page("challenge", MainMenuView.Page.Challenge);
            yield return Page("challenge_pick", MainMenuView.Page.Challenge, () => m.OpenChallengePartySheet());
            yield return Page("archive", MainMenuView.Page.Archive); // 기록관 (2026-12-15)
            if (MemorialStore.UnlockedCount > 0) yield return Page("archive_view", MainMenuView.Page.Archive, () => m.ShowFirstMemorial()); // 해금한 장면이 있을 때만
            CloseAll();
            yield return 0.1f;
        }

        /// <summary>
        /// 세이브 데이터 화면 · 도전 파티 창을 찍을 세이브 (2026-12-15). 세이브가 4개보다 적으면 렌탈덱 넷 + 덜 키운 세이브 둘을 넣음
        /// (끝나면 Restore가 원래 세이브로 되돌림)
        /// </summary>
        static void SeedSaves()
        {
            var book = SaveStore.Load();
            if (book.saves.Count >= 4) return;
            var rent = Story.RentalSaves();
            for (int i = 0; i < rent.Count; i++) { rent[i].date = $"2026-12-1{i} 2{i}:0{i}"; rent[i].partyName = "점검 파티"; }
            rent[0].commons.AddRange(new[] { CardLibrary.OverhandId, CardLibrary.OverhandId, CardLibrary.OverguardId }); // 공용 카드 칸도 보이게
            book.saves.AddRange(rent);
            var partial = Story.RentalSaves();
            foreach (var s in partial.Take(2))
            {
                s.cleared = false; s.floor = 17; s.date = "2026-12-14 18:30"; s.partyName = "덜 키운 파티";
                s.epiphanies.RemoveAll(e => e.divine == 0);
                s.cards.ForEach(c => c.count = Math.Max(1, c.count - 1));
                s.equips.RemoveAt(0);
                book.saves.Add(s);
            }
            SaveStore.Save(book);
        }

        // ───────────────────────────── 여정 ─────────────────────────────
        static RunState NewRun()
        {
            var preset = new PartyPreset { members = CardLibrary.DefaultPartyIds.ToList(), leader = CardLibrary.DefaultLeaderId };
            preset.Normalize();
            var run = preset.CreateRun(-1, prototype: false);
            run.Map = JourneyMap.Generate(20261122);
            return run;
        }

        static RunState MidRun(int floor = 3)
        {
            var run = NewRun();
            var rng = new System.Random(5);
            while (run.Map.Floor < floor)
            {
                var opts = run.Map.Reachable();
                run.Map.Enter(opts[rng.Next(opts.Count)]);
                run.Map.Clear();
            }
            run.Cogs = 120;
            run.Equip(run.Party[0], Equipment.Get("eq_tally"));
            run.Equip(run.Party[1], Equipment.Get("eq_counter"));
            return run;
        }

        /// <summary>그 종류의 칸에 막 들어간 상태로 만듦 (지도를 열면 바로 그 장면이 열림)</summary>
        static RunState At(Func<MapNode, bool> pick, string eventId = null)
        {
            var run = MidRun();
            var n = run.Map.Nodes.First(pick);
            run.Map.CurrentId = n.Id;
            run.Map.CurrentCleared = false;
            n.Visited = true;
            if (eventId != null) n.EventId = eventId;
            return run;
        }

        static IEnumerator Journeys()
        {
            IEnumerator Map(string name, RunState run, params string[] clicks)
            {
                if (!WantShot("journey", name)) yield break;
                CloseAll();
                yield return 0.1f;
                JourneyMapView.Open(run);
                yield return 0.2f;
                foreach (var c in clicks)
                {
                    int at = c.IndexOf('#');
                    Click(at < 0 ? c : c.Substring(0, at), at < 0 ? 0 : int.Parse(c.Substring(at + 1)));
                    yield return 0.2f;
                }
                yield return Shot("journey_" + name, 0.8f);
            }
            yield return Map("map_start", NewRun());
            yield return Map("map_mid", MidRun(6));
            yield return Map("party", MidRun(6), "PartyButton");
            foreach (var id in new[] { "archive", "tinker", "cargo", "spring", "broker", "overload", "scrapper", "printer", "deal" })
                yield return Map("event_" + id, At(n => n.Kind == NodeKind.Event, id));
            yield return Map("workshop", At(n => n.Kind == NodeKind.Workshop, JourneyEvents.WorkshopId));
            yield return Map("shop", At(n => n.Kind == NodeKind.Shop));
            yield return Map("shop_remove", At(n => n.Kind == NodeKind.Shop), "카드 1장 제거");
            yield return Map("pick_card", At(n => n.Kind == NodeKind.Workshop, JourneyEvents.WorkshopId), "개조");
            yield return Map("pick_member", At(n => n.Kind == NodeKind.Event, "broker"), "특별 개조를");
            yield return Map("result", At(n => n.Kind == NodeKind.Event, "archive"), "도면을 찾는다");
            var loot = MidRun(6);
            loot.PendingLoot = Equipment.Get("eq_proxy");
            yield return Map("loot", loot);
            yield return Map("saveselect", MidRun(6), "여정 포기", "한 번 더");
            CloseAll();
            yield return 0.1f;
        }

        // ───────────────────────────── 전투 ─────────────────────────────
        // ───────────────────────────── 적 머리 위 정보 겹침 계산 (2026-12-13) ─────────────────────────────
        // 도전 13스테이지 · 스토리 · 여정(1 · 2막)의 웨이브 구성을 하나씩 전투로 열고, 네 가지 상황에서 적마다 머리 위에 그려진 것(글자는 실제 그려진 자리)의
        // 사각형을 모아 서로 · 위쪽 막대 · 오토 스위치 · 규칙 아이콘과 겹치는 쌍을 셈. 결과는 report.txt와 overlap.txt
        struct Box { public Rect R; public string Name; }

        static IEnumerable<(string name, Encounter enc, int wave)> OverlapCases()
        {
            for (int s = 0; s < ChallengeRun.StageCount; s++)
                for (int w = 0; w < 3; w++)
                {
                    var enc = Encounters.Challenge(s);
                    if (w < enc.WaveCount) yield return ($"도전{s + 1}-{w + 1}", enc, w);
                }
            for (int c = 0; c < Story.Chapters.Length; c++)
                for (int w = 0; w < Story.Chapters[c].BuildEncounter().WaveCount; w++)
                    yield return ($"스토리{c + 1}-{w + 1}", Story.Chapters[c].BuildEncounter(), w);
            var seen = new HashSet<string>(); // 여정: 적 구성이 같은 것은 한 번만
            for (int act = 1; act <= 2; act++)
                for (int seed = 1; seed <= 4; seed++)
                {
                    var map = JourneyMap.Generate(seed, act);
                    foreach (var n in map.Nodes.Where(n => n.Kind == NodeKind.Battle || n.Kind == NodeKind.Elite || n.Kind == NodeKind.Boss))
                        for (int w = 0; w < Encounters.ForNode(n).WaveCount; w++)
                        {
                            var enc = Encounters.ForNode(n);
                            if (seen.Add(string.Join("/", enc.WaveUnits(w).Select(u => System.Text.RegularExpressions.Regex.Replace(u.Name, " [A-Z]$", "")).OrderBy(x => x)))) yield return ($"여정{act}막 {string.Join("·", enc.WaveUnits(w).Select(u => u.Name))}", enc, w);
                        }
                }
        }

        static IEnumerator OverlapCheck()
        {
            string[] states = { "기본", "예고+두 줄", "예고+세 줄", "일부 쓰러짐" };
            var pairs = new int[4]; var bars = new int[4]; var bursts = new int[4]; var outside = new int[4]; var bad = new int[4];
            var sb = new StringBuilder();
            int cases = 0, crowded = 0;
            string tapNote = "";
            float far = 0f, down = 0f; string farAt = "", downAt = "";
            var shots4 = new HashSet<string> { "도전9-3", "도전10-1", "도전11-3", "도전8-3", "도전12-3", "도전4-3", "스토리6-2", "스토리7-1", "스토리5-3" };
            foreach (var (name, enc, wave) in OverlapCases())
            {
                CloseAll();
                yield return 0.05f;
                var run = MidRun(1);
                run.FixedEncounter = new Encounter { Name = enc.Name, Kind = enc.Kind, Enemies = enc.WaveUnits(wave), TargetIndex = Encounters.FirstTarget(enc.WaveUnits(wave)) };
                BattleView.StartRun(run);
                yield return 0.25f;
                var view = Object.FindFirstObjectByType<BattleView>();
                var b = view.Battle;
                double end = EditorApplication.timeSinceStartup + 6;
                while (b.InWaveBreak && EditorApplication.timeSinceStartup < end) yield return null;
                cases++;
                if (b.Enemies.Count >= 4) crowded++;
                for (int st = 0; st < 4; st++)
                {
                    if (st == 3)
                    {
                        if (b.Enemies.Count < 2) break;
                        for (int i = 0; i < b.Enemies.Count; i += 2) b.DealDamage(b.Enemies[i], b.Enemies[i].Hp + b.Enemies[i].Shield + 99999, DamageType.None, null);
                    }
                    double until = EditorApplication.timeSinceStartup + (st == 0 ? 0.35 : 0.5);
                    while (EditorApplication.timeSinceStartup < until)
                    {
                        foreach (var e in b.Enemies.Where(x => x.Alive))
                        {
                            if (st == 0) { e.Gauge = 0f; continue; }
                            e.Gauge = e.GaugeMax - 1f; // 공격 예고가 모두 동시에
                            e.Statuses[Status.Shock] = 9f; e.Statuses[Status.Corrode] = 9f;
                            if (st == 2) { e.Statuses[Status.Crack] = 9f; e.AttackHalved = true; }
                        }
                        yield return null;
                    }
                    var found = MeasureOverlap(view, ref far, ref farAt, ref down, ref downAt, name);
                    pairs[st] += found.pairs; bars[st] += found.bars; bursts[st] += found.bursts; outside[st] += found.outside;
                    if (found.text.Length > 0) { bad[st]++; sb.AppendLine($"[겹침] {name} ({b.Enemies.Count}기) {states[st]}: {found.text}"); }
                    if (st == 1 && name == "도전10-1") // 접은 특성: 적을 누르면 전체 설명
                    {
                        var folded = Object.FindObjectsByType<UnitView>(FindObjectsSortMode.InstanceID).First(v => v.Unit.Gimmick != Gimmick.None);
                        // 실제로 누른 것처럼: 이름표 한가운데에서 맨 위에 걸리는 것을 찾아 클릭을 보냄
                        var hudRt = (RectTransform)typeof(UnitView).GetField("hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(folded);
                        var es = UnityEngine.EventSystems.EventSystem.current;
                        var tap = new UnityEngine.EventSystems.PointerEventData(es) { position = hudRt.TransformPoint(new Vector3(0f, 90f, 0f)) };
                        var hits = new List<UnityEngine.EventSystems.RaycastResult>();
                        es.RaycastAll(tap, hits);
                        if (hits.Count > 0) UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, tap, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
                        yield return 0.15f;
                        bool opened = Object.FindObjectsByType<Image>(FindObjectsSortMode.None).Any(x => x.name == "EnemyInfo");
                        tapNote = $"  이름표 누르기: {folded.Unit.Name} → 대상 {(b.Target == folded.Unit ? "지정됨" : "[지정 안 됨]")} · 특성 설명 {(opened ? "열림" : "[안 열림] 맨 위 = " + (hits.Count > 0 ? hits[0].gameObject.name : "없음"))}";
                        shots++; ScreenCapture.CaptureScreenshot($"{dir}/overlap_설명.png");
                        var clip = TextClipScan.Scan();
                        if (clip.Contains("EnemyInfo")) sb.AppendLine("[설명 창 글자] " + clip);
                        yield return 0.2f;
                        folded.OnPointerClick(null);
                    }
                    if (shots4.Contains(name)) { yield return 0f; foreach (var e in b.Enemies.Where(x => x.Alive && st > 0)) e.Gauge = e.GaugeMax - 1f; shots++; ScreenCapture.CaptureScreenshot($"{dir}/overlap_{name}_{st}.png"); yield return 0.15f; }
                }
            }
            CloseAll();
            yield return 0.1f;
            var sum = new StringBuilder($"== battle_overlap\n  구성 {cases}개 (적 4기 이상 {crowded}개)\n");
            for (int st = 0; st < 4; st++) sum.AppendLine($"  {states[st]}: 적끼리 겹친 쌍 {pairs[st]} · 위쪽 막대 · 오토 · 규칙 아이콘과 {bars[st]} · 즉시 피해 숫자와 {bursts[st]} · 화면 밖 {outside[st]} · 문제 있는 구성 {bad[st]}");
            sum.AppendLine($"  이름표가 몸 가운데에서 가장 멀리: 옆으로 {far:0} ({farAt}) · 머리보다 아래로 {down:0} ({downAt})");
            if (tapNote != "") sum.AppendLine(tapNote);
            report.Append(sum);
            File.WriteAllText(dir + "/overlap.txt", sum.ToString() + sb);
        }

        static (int pairs, int bars, int bursts, int outside, string text) MeasureOverlap(BattleView view, ref float far, ref string farAt, ref float down, ref string downAt, string at)
        {
            const System.Reflection.BindingFlags priv = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            Canvas.ForceUpdateCanvases();
            var canvas = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).First(c => c.name == "BattleCanvas");
            float k = 1f / canvas.scaleFactor;
            var text = new StringBuilder();
            var all = new List<(UnitView v, List<Box> boxes)>();
            foreach (var v in Object.FindObjectsByType<UnitView>(FindObjectsSortMode.InstanceID).Where(x => x.Unit != null && x.Unit.IsEnemy))
            {
                var hud = (RectTransform)typeof(UnitView).GetField("hud", priv).GetValue(v);
                if (hud == null) continue;
                var boxes = Boxes(hud, k);
                all.Add((v, boxes));
                if (boxes.Count == 0) continue;
                var nameBox = boxes.Where(x => x.Name == "GaugeBg").Select(x => x.R).DefaultIfEmpty(boxes[0].R).First();
                var foot = v.Rt.position * k;
                float dx = Mathf.Abs(nameBox.center.x - foot.x), dy = foot.y - v.BodySize / 2f + v.ArtTop - boxes.Min(x => x.R.yMin);
                if (dx > far) { far = dx; farAt = at + " " + v.Unit.Name; }
                if (dy > down) { down = dy; downAt = at + " " + v.Unit.Name; }
            }
            int pairs = 0, bars = 0, bursts = 0, outside = 0;
            for (int i = 0; i < all.Count; i++)
                for (int j = i + 1; j < all.Count; j++)
                    if (Hit(all[i].boxes, all[j].boxes, out string what)) { pairs++; text.Append($" <{all[i].v.Unit.Name} × {all[j].v.Unit.Name}: {what}>"); }
            var stage = canvas.GetComponentsInChildren<RectTransform>().First(t => t.name == "UI");
            foreach (var bar in new[] { "TopInfo", "BossHpBg", "Auto", "RuleIcons", "Burst", "BurstLabel" })
            {
                var rt = stage.Find(bar) as RectTransform;
                if (rt == null || !rt.gameObject.activeInHierarchy) continue;
                var boxes = Boxes(rt, k);
                foreach (var a in all) if (Hit(a.boxes, boxes, out string what)) { if (bar.StartsWith("Burst")) bursts++; else bars++; text.Append($" <{a.v.Unit.Name} × {bar}: {what}>"); }
            }
            float right = Screen.width * k, top = Screen.height * k;
            foreach (var a in all)
                foreach (var x in a.boxes)
                    if (x.R.xMin < -1f || x.R.xMax > right + 1f || x.R.yMax > top + 1f) { outside++; text.Append($" <{a.v.Unit.Name} 화면 밖: {x.Name}>"); break; }
            return (pairs, bars, bursts, outside, text.ToString());
        }

        /// <summary>root 아래에 실제로 보이는 그림 · 글자의 사각형 (캔버스 단위). 글자는 칸이 아니라 그려진 자리. 번지는 빛(Glow)은 뺌</summary>
        static List<Box> Boxes(RectTransform root, float k)
        {
            var list = new List<Box>();
            foreach (var g in root.GetComponentsInChildren<Graphic>())
            {
                if (!g.isActiveAndEnabled || g.color.a < 0.05f || g.name.Contains("Glow")) continue;
                Vector3 a, b;
                if (g is Text t)
                {
                    var verts = t.cachedTextGenerator.verts;
                    float u = 1f / t.pixelsPerUnit;
                    Vector2 lo = new Vector2(1e9f, 1e9f), hi = new Vector2(-1e9f, -1e9f);
                    for (int i = 0; i + 3 < verts.Count - 4; i += 4)
                    {
                        Vector2 p = verts[i].position, q = verts[i + 2].position;
                        if (Mathf.Abs(p.x - q.x) < 0.5f) continue;
                        lo = Vector2.Min(lo, Vector2.Min(p, q)); hi = Vector2.Max(hi, Vector2.Max(p, q));
                    }
                    if (hi.x < lo.x) continue;
                    a = t.transform.TransformPoint(lo * u); b = t.transform.TransformPoint(hi * u);
                }
                else
                {
                    var r = g.rectTransform.rect;
                    if (r.width < 1f || r.height < 1f) continue;
                    a = g.transform.TransformPoint(r.min); b = g.transform.TransformPoint(r.max);
                }
                list.Add(new Box { Name = g.name, R = Rect.MinMaxRect(Mathf.Min(a.x, b.x) * k, Mathf.Min(a.y, b.y) * k, Mathf.Max(a.x, b.x) * k, Mathf.Max(a.y, b.y) * k) });
            }
            return list;
        }

        static bool Hit(List<Box> a, List<Box> b, out string what)
        {
            foreach (var x in a)
                foreach (var y in b)
                {
                    float w = Mathf.Min(x.R.xMax, y.R.xMax) - Mathf.Max(x.R.xMin, y.R.xMin), h = Mathf.Min(x.R.yMax, y.R.yMax) - Mathf.Max(x.R.yMin, y.R.yMin);
                    if (w > 2f && h > 2f) { what = $"{x.Name}/{y.Name} {w:0}x{h:0}"; return true; }
                }
            what = null;
            return false;
        }

        /// <summary>손패를 끌어서 순서 바꾸기 · 내기: 첫 카드를 각 자리로 끌었을 때 그 자리에 들어가는지, 선 위에서 놓으면 나가는지 실제 끌기 이벤트로 확인</summary>
        static IEnumerator DragCheck(BattleView view)
        {
            var b = view.Battle;
            var views = Object.FindObjectsByType<CardView>(FindObjectsSortMode.None).Where(v => v.Card != null && b.Hand.Contains(v.Card)).OrderBy(v => b.Hand.IndexOf(v.Card)).ToList();
            if (views.Count < 2) { report.AppendLine("== battle_drag\n  [끌기 확인 못 함] 손패 " + views.Count); yield break; }
            var canvas = views[0].GetComponentInParent<Canvas>().rootCanvas;
            var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var slots = views.Select(v => RectTransformUtility.WorldToScreenPoint(cam, v.transform.position)).ToList();
            var first = views[0];
            var e = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left, position = slots[0] };
            first.OnBeginDrag(e);
            int wrong = 0;
            for (int i = slots.Count - 1; i >= 0; i--)
            {
                e.position = slots[i];
                first.OnDrag(e);
                if (b.Hand.IndexOf(first.Card) != i) { wrong++; report.AppendLine($"  [끌어 놓을 자리가 다름] {i}번째 자리 → {b.Hand.IndexOf(first.Card)}번째"); }
                yield return null;
            }
            e.position = slots[0];
            first.OnEndDrag(e);
            yield return 0.3f;
            var playable = views.FirstOrDefault(v => b.Hand.Contains(v.Card) && b.CanPlay(v.Card));
            string played = "낼 수 있는 카드 없음";
            if (playable != null)
            {
                e.position = slots[0];
                playable.OnBeginDrag(e);
                e.position = new Vector2(Screen.width * 0.5f, Screen.height * 0.6f);
                playable.OnDrag(e);
                yield return 0.1f;
                playable.OnEndDrag(e);
                played = b.Hand.Contains(playable.Card) ? "[선 위에서 놓았는데 안 나감]" : "선 위에서 놓으면 나감";
            }
            report.AppendLine($"== battle_drag\n  손패 {slots.Count}장 · 자리 틀림 {wrong} · {played} · 카드 간격 {slots[1].x - slots[0].x:0}px");
            yield return 0.5f;
        }

        static IEnumerator Battles()
        {
            CloseAll();
            yield return 0.1f;
            var run = MidRun(6);
            var node = run.Map.Nodes.First(n => n.Kind == NodeKind.Elite && n.Layer > 6);
            run.Map.CurrentId = node.Id; run.Map.CurrentCleared = false; node.Visited = true;
            BattleView.StartRun(run);
            yield return 0.4f;
            var view = Object.FindFirstObjectByType<BattleView>();
            var b = view.Battle;
            double end = EditorApplication.timeSinceStartup + 6;
            while (b.InWaveBreak && EditorApplication.timeSinceStartup < end) yield return null;
            if (WantShot("battle", "start")) yield return Shot("battle_start", 0.9f);
            b.Draw(5); // 손패가 많을 때
            if (WantShot("battle", "hand")) yield return Shot("battle_hand", 1.0f);
            if (WantShot("battle", "drag")) { yield return 1.0f; yield return DragCheck(view); }
            if (WantShot("battle", "cutin")) // 컷인: 그림의 왼쪽 끝이 화면 안에 보이지 않는지
            {
                var cut = Object.FindFirstObjectByType<CutinView>();
                foreach (var id in new[] { CardLibrary.Cast, CardLibrary.Rose })
                {
                    cut.Flash(id);
                    yield return Shot("battle_cutin_" + id, 0.3f);
                    yield return 1.0f;
                }
                cut.Hide();
                yield return 0.1f;
            }
            // 2026-12-15: 카드 코스트 증감 표시 (빨간 ▲ · 초록 ▼). 손패 앞 카드 +2, 코스트가 있는 다음 카드 -1을 잠깐 걸고 찍은 뒤 되돌림
            if (WantShot("battle", "costdelta") && b.Hand.Count >= 2)
            {
                var upCard = b.Hand[0];
                var downCard = b.Hand.Skip(1).FirstOrDefault(c => b.EffectiveCost(c) > 0);
                upCard.HandCostMod += 2;
                // 명부 상태 아이콘 · 일시정지 상세도 같이 보이게: 앞 두 아군에게 감전 · 보호막 (점검용 전투라 되돌리지 않음)
                var al = b.Allies.Where(x => x.Char != null && x.Alive).ToList();
                if (al.Count > 0) { al[0].Statuses[Status.Shock] = 3f; al[0].Shield += 20; }
                if (al.Count > 1) al[1].Statuses[Status.Corrode] = 0.6f;
                if (downCard != null) downCard.HandCostMod -= 1;
                yield return Shot("battle_costdelta", 0.4f);
                // 2026-12-15: 코스트 대기 막 (압력계처럼 돌며 걷힘). 코스트를 1.3으로 낮춰 여러 장이 서로 다른 만큼 걷힌 모습 + [카드 남은 시간] 끈 모습 (메모리에서만, 저장 안 함)
                if (WantShot("battle", "wait"))
                {
                    b.Cost = 1.3f;
                    yield return Shot("battle_wait", 0.5f);
                    GameSettings.Current.cardWaitSeconds = false;
                    yield return Shot("battle_wait_off", 0.4f);
                    GameSettings.Current.cardWaitSeconds = true;
                }
                upCard.HandCostMod -= 2;
                if (downCard != null) downCard.HandCostMod += 1;
            }
            // 2026-12-29: 콜스틴 숙련도 표시: 진공관 상태 아이콘 · 노랑 할인의 소수 코스트 · 손패의 [복사본] · 적의 '받는 피해' 표시. 점검용 전투라 진공관 상태만 되돌림
            if (WantShot("battle", "colstin"))
            {
                b.RedBoost = 0.4f; b.BlueMul = 0.6f; b.GreenBoost = 0.1f; b.YellowMul = 0.6f; b.AmpDraw = 1; b.AmpCharge = 6;
                foreach (var e in b.Enemies.Where(x => x.Alive).Take(2)) { e.Statuses[Status.Shock] = 5f; e.TubeMarks.Add(new TubeMark { On = new List<Status> { Status.Shock }, Pct = 0.4f }); }
                var src = b.Hand.FirstOrDefault(c => c.Def.CanCopy && c.Def.Cost > 0);
                if (src != null) { b.Deck.Insert(0, new CardInstance { Uid = 990001, Def = src.Def.Copy(), Zone = Zone.Deck }); b.Draw(1); }
                b.Cost = 9f;
                yield return Shot("battle_colstin", 0.9f);
                b.RedBoost = 0f; b.BlueMul = 1f; b.GreenBoost = 0f; b.YellowMul = 1f; b.AmpDraw = 0; b.AmpCharge = 0;
            }
            // 2026-12-15: 오버클럭이 걸린 동안의 화면 가장자리 열기 (모바일은 화면 양 끝까지 · 걸리는 순간 번쩍인 뒤 옅게)
            if (WantShot("battle", "overclock")) { b.OverclockTimer = 8f; yield return Shot("battle_overclock", 1.2f); b.OverclockTimer = 0f; yield return 0.5f; }
            if (WantShot("battle", "pause") && Click("Pause")) yield return Shot("battle_pause", 0.5f);
            // 2026-12-15: 조작법은 일시정지에서 설정 안으로 옮김 → battle_settings_end (설정 맨 아래)에서 봄
            if (WantShot("battle", "codex") && Click("전체 카드")) { yield return Shot("battle_codex", 0.5f); Click("닫기"); yield return 0.2f; }
            if (WantShot("battle", "contribution") && Click("기여도")) { yield return Shot("battle_contribution", 0.5f); Click("닫기"); yield return 0.2f; }
            // 2026-12-15: 일시정지의 [설정]에 오토 설정이 합쳐짐 → 설정 화면과, 거기서 연 오토 설정 (닫으면 설정으로 돌아옴)
            if (WantShot("battle", "settings") && Click("설정"))
            {
                yield return Shot("battle_settings", 0.5f);
                var sc = Object.FindObjectsByType<ScrollRect>(FindObjectsSortMode.None).FirstOrDefault(x => x.name == "SettingsScroll");
                if (sc != null) { sc.verticalNormalizedPosition = 0f; yield return Shot("battle_settings_end", 0.3f); }
                if (Click("오토 설정 열기")) { yield return Shot("battle_settings_auto", 0.6f); Click("닫기"); yield return 0.3f; }
                Click("닫기"); yield return 0.2f;
            }
            if (WantShot("battle", "end"))
            {
                Click("계속");
                yield return 0.2f;
                end = EditorApplication.timeSinceStartup + 20;
                while (b.Result == BattleResult.None && EditorApplication.timeSinceStartup < end)
                {
                    if (!b.InWaveBreak) foreach (var e in b.Enemies.Where(x => x.Alive).ToList()) b.DealDamage(e, e.Hp + e.Shield + 9999, DamageType.None, null);
                    yield return 0.1f;
                }
                yield return Shot("battle_end", 2.6f);
            }
            CloseAll();
            yield return 0.1f;

            // 나유시우스 파티 (덱 아래의 리사이클 글) · 튜토리얼 안내 자리
            if (WantShot("battle", "nayu"))
            {
                var preset = new PartyPreset { members = new List<string> { CardLibrary.Nayu, CardLibrary.Cast, CardLibrary.Mari, CardLibrary.Rose }, leader = CardLibrary.Nayu };
                preset.Normalize();
                var r2 = preset.CreateRun(-1, prototype: true);
                BattleView.StartRun(r2);
                yield return Shot("battle_nayu", 5.0f);
                CloseAll();
                yield return 0.1f;
            }
            if (WantShot("battle", "many")) // 한 웨이브에 적 4 ~ 6기 (세이브 데이터 도전)
            {
                var saves = SaveStore.Load().saves;
                var team = saves.GroupBy(s => s.charId).Select(g => g.First()).Take(4).ToList();
                if (team.Count > 0)
                {
                    BattleView.StartRun(RunState.FromSaves(team, 9));
                    yield return Shot("battle_many", 5.0f);
                    CloseAll();
                    yield return 0.1f;
                }
            }
            if (WantShot("battle", "overlap")) yield return OverlapCheck();
            if (WantShot("battle", "boss"))
            {
                var r3 = MidRun(6);
                var boss = r3.Map.Nodes.First(n => n.Kind == NodeKind.Boss);
                r3.Map.CurrentId = boss.Id; r3.Map.CurrentCleared = false; boss.Visited = true;
                BattleView.StartRun(r3);
                yield return 0.4f;
                var b3 = Object.FindFirstObjectByType<BattleView>().Battle;
                end = EditorApplication.timeSinceStartup + 40;
                while (b3.Wave < b3.WaveCount - 1 && EditorApplication.timeSinceStartup < end)
                {
                    if (!b3.InWaveBreak) foreach (var e in b3.Enemies.Where(x => x.Alive).ToList()) b3.DealDamage(e, e.Hp + e.Shield + 9999, DamageType.None, null);
                    yield return 0.1f;
                }
                while (b3.InWaveBreak && EditorApplication.timeSinceStartup < end) yield return null;
                yield return Shot("battle_boss", 1.5f);
                CloseAll();
                yield return 0.1f;
            }
            if (WantShot("battle", "tutorial"))
            {
                Tutorials.Start(Tutorials.Basics);
                yield return 2.5f;
                for (int i = 0; i < 4; i++)
                {
                    yield return Shot("battle_tutorial" + i, 0.6f);
                    if (!Click("다음")) break;
                }
                CloseAll();
                yield return 0.1f;
            }
        }

        // ───────────────────────────── 전투 중 선택 창 ─────────────────────────────
        static IEnumerator Modals()
        {
            CloseAll();
            yield return 0.1f;
            var run = MidRun(6);
            var node = run.Map.Nodes.First(n => n.Kind == NodeKind.Battle && n.Layer > 6);
            run.Map.CurrentId = node.Id; run.Map.CurrentCleared = false; node.Visited = true;
            BattleView.StartRun(run);
            yield return 0.4f;
            var b = Object.FindFirstObjectByType<BattleView>().Battle;
            double end = EditorApplication.timeSinceStartup + 6;
            while (b.InWaveBreak && EditorApplication.timeSinceStartup < end) yield return null;
            b.Draw(4);
            yield return 0.8f;
            if (WantShot("modal", "divine"))
            {
                b.Choices.Enqueue(new DivineChoice { Card = run.Party[0].Cards.First(c => c.Id == "c_load") });
                yield return Shot("modal_divine", 0.6f);
                b.ResolveDivine(DivineKind.Power);
                yield return 0.2f;
            }
            if (WantShot("modal", "joker"))
            {
                b.DiscardCommand(); // 버린 패에도 고를 카드가 있게
                yield return 0.8f;
                b.RequestJoker(false);
                yield return Shot("modal_joker", 0.6f);
                b.ResolveJoker(null);
                yield return 0.2f;
            }
            if (WantShot("modal", "discard"))
            {
                b.RequestDiscardPick(2);
                yield return Shot("modal_discard", 0.6f);
            }
            CloseAll();
            yield return 0.1f;
        }

        // ───────────────────────────── 튜토리얼 (끝까지 자동 진행하며 단계마다 한 장) ─────────────────────────────
        static IEnumerator TutorialRuns()
        {
            foreach (var id in new[] { Tutorials.Basics, Tutorials.Growth, Tutorials.Auto, Tutorials.Journey, Tutorials.TrialId(CardLibrary.Cast) })
                if (WantShot("tutorial", id)) yield return TutorialRun(id);
        }

        static IEnumerator TutorialRun(string id)
        {
            CloseAll();
            yield return 0.2f;
            Tutorials.Start(id);
            yield return 1.2f;
            var battle = Object.FindFirstObjectByType<BattleView>();
            var map = Object.FindFirstObjectByType<JourneyMapView>();
            const System.Reflection.BindingFlags priv = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            TutorialGuide G() => battle != null ? battle.TutorialGuideForCheck : map != null ? (TutorialGuide)typeof(JourneyMapView).GetField("guide", priv).GetValue(map) : null;
            var guide = G();
            if (guide == null) { report.AppendLine($"  (튜토리얼 안내가 없음: {id})"); yield break; }
            for (int n = 0; n < 40 && !guide.Finished; n++)
            {
                var s = guide.Current;
                int at = guide.Index;
                yield return Shot($"tutorial_{id}_{at:00}", 0.7f);
                report.AppendLine($"  [{at}] {s.Title}{(s.Task != null ? " (할 일)" : "")}");
                var hit = s.Target?.Invoke();
                if (hit.HasValue && (hit.Value.xMin < MobileUI.SafeL - 20f || hit.Value.xMax > MobileUI.SafeR + 20f || hit.Value.width < 10f))
                    report.AppendLine($"    [강조가 화면 밖] {hit.Value}");
                if (s.Free) break;
                if (s.Task == null) { guide.Next(); yield return 0.1f; continue; }
                double end = EditorApplication.timeSinceStartup + 25;
                string shown = ModalTitle();
                while (guide.Index == at && !guide.Finished && EditorApplication.timeSinceStartup < end)
                {
                    if (!guide.Busy) TutorialAct(s, battle != null ? battle.Battle : null, map, priv);
                    yield return 0.5f;
                    if (guide.Index == at && !guide.Busy && ModalTitle() != shown) // 한 단계 안에서 창이 바뀜 (결과 창 → 장비 장착)
                    {
                        shown = ModalTitle();
                        if (shown != "") yield return Shot($"tutorial_{id}_{at:00}_{shown}", 0.8f);
                    }
                }
                if (guide.Index == at && !guide.Finished) { report.AppendLine($"    [넘어가지 않음] {s.Title}"); break; }
            }
            CloseAll();
            yield return 0.1f;
        }

        /// <summary>지금 떠 있는 여정 창의 종류 (결과 = result, 장비 장착 = loot, 없으면 빈 글)</summary>
        static string ModalTitle()
        {
            var b = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(x => x.isActiveAndEnabled).Select(x => x.name).ToList();
            return b.Contains("Extract") ? "loot" : b.Contains("Ok") ? "result" : "";
        }

        /// <summary>그 단계의 할 일을 한 번 해 봄 (0.5초마다 불림)</summary>
        static void TutorialAct(GuideStep s, Battle b, JourneyMapView map, System.Reflection.BindingFlags priv)
        {
            Button Named(string name) => Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(x => x.isActiveAndEnabled && x.interactable && x.name == name);
            Button With(string text, string name = null) => Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .FirstOrDefault(x => x.isActiveAndEnabled && x.interactable && (name == null || x.name == name) && x.GetComponentsInChildren<Text>().Any(t => t.text.Contains(text)));
            if (b != null)
            {
                if (b.CurrentChoice is DivineChoice) { if (s.Title.Contains("고르기")) b.ResolveDivine(DivineKind.CostCut); return; }
                if (s.Card != null) { var c = b.Hand.FirstOrDefault(x => s.Card(x) && b.CanPlay(x)); if (c != null) b.Play(c); return; }
                if (s.Leader) { b.UseLeader(); return; }
                if (s.Discard) { b.DiscardCommand(); return; }
                if (s.Title == "적과 공격 대상") { Object.FindObjectsByType<UnitView>(FindObjectsSortMode.None).First(v => v.Unit.Name == "훈련 드론").OnPointerClick(null); return; }
                if (s.Title == "오토 켜기" || s.Title == "오토 끄기") Named("Auto")?.onClick.Invoke();
                else if (s.AutoEdit) s.Action?.Invoke();
                else if (s.Title == "슬롯 고르기") With("슬롯 1", "Tab")?.onClick.Invoke();
                else if (s.Title == "규칙 추가") Named("Add")?.onClick.Invoke();
                else if (s.Title == "카드 고르기") (With("장전 사격", "Opt") ?? Named("Card"))?.onClick.Invoke();
                else if (s.Title == "이 오토 사용하기") Named("Use")?.onClick.Invoke();
                else if (s.Title == "닫기") Named("Close")?.onClick.Invoke();
                return;
            }
            if (map == null) return;
            if (s.Depart != null)
            {
                var m = (JourneyMap)typeof(JourneyMapView).GetField("map", priv).GetValue(map);
                var node = m.Reachable().FirstOrDefault(s.Depart);
                if (node != null) typeof(JourneyMapView).GetMethod("Depart", priv).Invoke(map, new object[] { node });
                return;
            }
            var go = Named("Ok") ?? With("여기에 장착") ?? (s.Title == "이벤트" ? With("부품을 받는다") : s.Title == "상점" ? Named("Leave") : s.Title == "정비소" ? With("부품 조립") : Named("PartyButton"));
            go?.onClick.Invoke();
        }

        // ───────────────────────────── 스토리 대화 ─────────────────────────────
        static IEnumerator Stories()
        {
            CloseAll();
            yield return 0.1f;
            StoryDialogView.Open("1장 · 계약서 한 장", new[] { new StoryLine(CardLibrary.Cast, "여기서부터는 우리가 맡는다. 뒤는 부탁할게.") }, () => { });
            yield return Shot("story_left", 2.2f);
            CloseAll();
            yield return 0.1f;
            StoryDialogView.Open("3장 · 샘플 손상", new[] { new StoryLine(CardLibrary.Iso, "조각을 봉합하는 중이니까, 움직이지 말아 줄래요?") }, () => { });
            yield return Shot("story_right", 2.2f);
            CloseAll();
            yield return 0.1f;
        }
    }
}
