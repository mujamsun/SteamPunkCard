using System;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 여정 점검 (2026-11-22). 메뉴: SteamPunkCard > 여정 점검 (지도 · 웨이브 · MVP)
    /// 지도 생성 규칙, 웨이브 진행, 최고의 아군 점수를 확인하고 지도 여정을 자동으로 돌려 본 뒤 결과를 Console에 [JourneyCheck]로 남김.
    /// 전용 스레드에서 돌고, 스크립트를 다시 컴파일하면 바로 중단됨
    /// </summary>
    [InitializeOnLoad]
    public static class JourneyCheckMenu
    {
        static volatile bool running;
        static Thread worker;

        static JourneyCheckMenu()
        {
            CompilationPipeline.compilationStarted += _ => JourneyCheck.Cancel = true;
            AssemblyReloadEvents.beforeAssemblyReload += () => { JourneyCheck.Cancel = true; var t = worker; if (t != null && t.IsAlive) t.Join(3000); };
            EditorApplication.quitting += () => JourneyCheck.Cancel = true;
        }

        /// <summary>
        /// 에디터를 띄우지 않고 명령줄에서 돌릴 때:
        /// Unity.exe -batchmode -projectPath (프로젝트) -executeMethod SteamPunkCard.Battle.EditorTools.JourneyCheckMenu.RunBatch -logFile (로그)
        /// 결과는 Logs/JourneyCheck.txt에도 남고, 실패가 있으면 종료 코드 1
        /// </summary>
        public static void RunBatch()
        {
            var sb = new StringBuilder();
            int fails;
            System.IO.Directory.CreateDirectory("Logs");
            System.IO.File.WriteAllText("Logs/JourneyCheck.progress.txt", "");
            JourneyCheck.Progress = name => System.IO.File.AppendAllText("Logs/JourneyCheck.progress.txt", name + Environment.NewLine);
            try { fails = JourneyCheck.Run(40, line => sb.AppendLine(line)); }
            catch (Exception e) { fails = 1; sb.AppendLine("예외로 중단: " + e); }
            string text = "실패 " + fails + "건" + Environment.NewLine + sb;
            Debug.Log("[JourneyCheck] 끝: " + text);
            System.IO.File.WriteAllText("Logs/JourneyCheck.txt", text);
            EditorApplication.Exit(fails > 0 ? 1 : 0);
        }

        [MenuItem("SteamPunkCard/여정 점검 (지도 · 웨이브 · MVP)")]
        public static void Run()
        {
            if (running) { Debug.LogWarning("[JourneyCheck] 이미 돌아가는 중"); return; }
            if (EditorApplication.isCompiling) { Debug.LogWarning("[JourneyCheck] 스크립트 컴파일이 끝난 뒤에 다시 눌러 주세요"); return; }
            running = true;
            Debug.Log("[JourneyCheck] 시작 (몇 분 걸려요. 결과는 Console에 [JourneyCheck]로 남아요)");
            worker = new Thread(() =>
            {
                var sb = new StringBuilder();
                var started = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    int fails = JourneyCheck.Run(40, line => sb.AppendLine(line));
                    string text = "[JourneyCheck] 끝: 실패 " + fails + "건 · " + (int)started.Elapsed.TotalSeconds + "초" + Environment.NewLine + sb;
                    try { System.IO.Directory.CreateDirectory("Logs"); System.IO.File.WriteAllText("Logs/JourneyCheck.txt", text); } catch (Exception) { }
                    if (fails > 0) Debug.LogError(text);
                    else Debug.Log(text);
                }
                catch (Exception e) { Debug.LogError("[JourneyCheck] 예외로 중단: " + e + Environment.NewLine + sb); }
                finally { running = false; }
            }, 16 * 1024 * 1024) { IsBackground = true, Name = "JourneyCheck", Priority = System.Threading.ThreadPriority.BelowNormal };
            worker.Start();
        }
    }
}
