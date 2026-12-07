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
    /// 튜토리얼 점검 (2026-12-05). 메뉴: SteamPunkCard > 튜토리얼 점검 (기본 전투 자동 진행 스크린샷)
    ///
    /// 플레이를 켜고 기본 전투 튜토리얼을 시작한 뒤, 단계마다 스크린샷을 찍고 그 단계가 시키는 조작(카드 사용 · 리더 스킬 · 버리기 · 대상 지정)을
    /// 대신 해서 실전 단계까지 넘김. 단계가 넘어가지 않으면 (대본과 덱 순서가 어긋남) FAIL로 끝남.
    /// 결과: Logs/TutorialCheck/NN_단계번호.png + done.txt (단계 제목 · 그때의 손패 · 코스트 · 탄약 응집). 화면 점검(VisualCheck)과 같은 방식
    /// </summary>
    [InitializeOnLoad]
    public static class TutorialCheck
    {
        const string OutDir = "Logs/TutorialCheck";
        const string ActiveKey = "SteamPunkCard.TutorialCheck.Active";
        const string RestartKey = "SteamPunkCard.TutorialCheck.Restart";

        static readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
        static readonly StringBuilder report = new StringBuilder();
        static double waitUntil;
        static int shots;

        static TutorialCheck()
        {
            EditorApplication.update += Update;
            EditorApplication.playModeStateChanged += OnPlayMode;
            if (EditorApplication.isPlaying && SessionState.GetBool(ActiveKey, false) && stack.Count == 0) Begin();
        }

        [MenuItem("SteamPunkCard/튜토리얼 점검 (기본 전투 자동 진행 스크린샷)")]
        public static void Request()
        {
            if (SessionState.GetBool(ActiveKey, false)) { Debug.LogWarning("[TutorialCheck] 이미 돌아가는 중"); return; }
            if (EditorApplication.isCompiling) { Debug.LogWarning("[TutorialCheck] 스크립트 컴파일이 끝난 뒤에 다시 눌러 주세요"); return; }
            SessionState.SetBool(ActiveKey, true);
            Debug.Log("[TutorialCheck] 시작: 플레이를 켜고 스크린샷을 " + OutDir + "에 남겨요 (1분쯤)");
            if (EditorApplication.isPlaying)
            {
                SessionState.SetBool(RestartKey, true);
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

        static void Begin()
        {
            stack.Clear();
            report.Length = 0;
            shots = 0;
            waitUntil = 0;
            stack.Push(Script());
        }

        static void Update()
        {
            if (stack.Count == 0) return;
            double now = EditorApplication.timeSinceStartup;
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
            string text = (error == null ? "OK" : "FAIL " + error) + Environment.NewLine + "스크린샷 " + shots + "장" + Environment.NewLine + report;
            try { Directory.CreateDirectory(OutDir); File.WriteAllText(OutDir + "/done.txt", text); } catch (Exception) { }
            if (error == null) Debug.Log("[TutorialCheck] 끝: " + text); else Debug.LogError("[TutorialCheck] 끝: " + text);
            if (EditorApplication.isPlaying) EditorApplication.delayCall += () => EditorApplication.isPlaying = false;
        }

        static IEnumerator Until(Func<bool> done, float maxSeconds, string what)
        {
            double end = EditorApplication.timeSinceStartup + maxSeconds;
            while (!done())
            {
                if (EditorApplication.timeSinceStartup > end) throw new Exception("기다리다 시간 초과: " + what);
                yield return null;
            }
        }

        static IEnumerator Script()
        {
            if (Directory.Exists(OutDir))
                foreach (var f in Directory.GetFiles(OutDir)) File.Delete(f);
            Directory.CreateDirectory(OutDir);
            Application.runInBackground = true; // 에디터 창이 뒤에 있어도 프레임이 흐르게
            yield return 1.2f; // 씬이 뜨고 부트스트랩이 메인 메뉴를 만들 때까지
            foreach (var v in Object.FindObjectsByType<MainMenuView>(FindObjectsSortMode.None)) Object.Destroy(v.gameObject);
            foreach (var v in Object.FindObjectsByType<JourneyMapView>(FindObjectsSortMode.None)) Object.Destroy(v.gameObject);
            foreach (var v in Object.FindObjectsByType<BattleView>(FindObjectsSortMode.None)) Object.Destroy(v.gameObject);
            yield return 0.2f;

            Tutorials.Start(Tutorials.Basics);
            BattleView view = null;
            yield return Until(() => (view = Object.FindFirstObjectByType<BattleView>()) != null && view.Battle != null && view.TutorialGuideForCheck != null, 10f, "튜토리얼 전투 화면");
            var guide = view.TutorialGuideForCheck;
            var b = view.Battle;
            yield return 0.8f;

            int last = -1, steps = 0;
            while (!guide.Finished && steps++ < 60)
            {
                var s = guide.Current;
                last = guide.Index;
                yield return 0.45f; // 말풍선이 자리 잡을 때까지
                shots++;
                ScreenCapture.CaptureScreenshot($"{OutDir}/{shots:00}_step{last:00}.png", 1);
                report.AppendLine($"{shots:00} [{last}] {s.Title}{(s.Task != null ? " (할 일)" : "")} · 코스트 {b.Cost:0.0} · 탄약 응집 {b.Overcharge} · 소멸 {b.DerivativesExhausted} · 덱 {b.Deck.Count} · 손패 {string.Join(", ", b.Hand.Select(c => c.Def.Name))}");
                yield return 0.3f; // 스크린샷은 프레임 끝에 찍힘
                if (s.Free) break; // 실전: 여기까지 왔으면 대본은 끝

                if (s.Task == null) { guide.Next(); continue; }
                if (s.Card != null)
                {
                    CardInstance pick = null;
                    yield return Until(() => (pick = b.Hand.FirstOrDefault(c => s.Card(c) && b.CanPlay(c))) != null, 25f, $"[{last}] {s.Title}: 낼 카드가 손에 없거나 코스트 부족");
                    b.Play(pick);
                }
                else if (s.Leader) { if (!b.UseLeader()) throw new Exception($"[{last}] {s.Title}: 리더 스킬을 쓸 수 없음 (대기시간 {b.LeaderCooldown:0.0}초)"); }
                else if (s.Discard) b.DiscardCommand();
                else if (b.Enemies.Any(e => e.Id == "t_drone") && s.Title.Contains("공격 대상")) b.Target = b.Enemies.First(e => e.Id == "t_drone");
                // 그 밖의 할 일(자연 드로우 · 적의 공격 지켜보기)은 시간이 흐르면 끝남
                int at = last;
                yield return Until(() => guide.Finished || guide.Index != at, 30f, $"[{last}] {s.Title}: 단계가 넘어가지 않음");
            }
            if (guide.Finished || guide.Current == null || !guide.Current.Free) throw new Exception("실전 단계까지 가지 못함");
            report.AppendLine($"실전 단계 도착: 리더 대기시간 {b.LeaderCooldown:0.0}초 · 적 체력 {string.Join(" / ", b.Enemies.Select(e => e.Name + " " + e.Hp))}");

            // 전투 중 도감 (일시정지 → 전체 카드)에서 콜스틴 · 카스틸의 파생 카드와 특성 글이 칸에 들어가는지
            yield return 0.6f;
            shots++;
            ScreenCapture.CaptureScreenshot($"{OutDir}/{shots:00}_free.png", 1);
            yield return 0.4f;
        }
    }
}
