using System;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 장비 점검 (2026-11-22). 메뉴: SteamPunkCard > 장비 점검 (44종)
    /// 장비 효과가 설명대로 작동하는지 하나씩 확인하고, 장비를 1개씩 · 무작위로 여러 개 끼고 자동 여정을 돌려 본 뒤 결과를 Console에 [EquipCheck]로 남김.
    /// 전용 스레드에서 돌고, 스크립트를 다시 컴파일하면 바로 중단됨 (순위 시뮬레이션 · 멈춤 찾기와 같은 방식)
    /// </summary>
    [InitializeOnLoad]
    public static class EquipCheckMenu
    {
        static volatile bool running;
        static Thread worker;

        static EquipCheckMenu()
        {
            CompilationPipeline.compilationStarted += _ => EquipCheck.Cancel = true;
            AssemblyReloadEvents.beforeAssemblyReload += () => { EquipCheck.Cancel = true; var t = worker; if (t != null && t.IsAlive) t.Join(3000); };
            EditorApplication.quitting += () => EquipCheck.Cancel = true;
        }

        /// <summary>
        /// 에디터를 띄우지 않고 명령줄에서 돌릴 때:
        /// Unity.exe -batchmode -projectPath (프로젝트) -executeMethod SteamPunkCard.Battle.EditorTools.EquipCheckMenu.RunBatch -logFile (로그)
        /// 결과는 Logs/EquipCheck.txt에도 남고, 실패가 있으면 종료 코드 1
        /// </summary>
        public static void RunBatch()
        {
            var sb = new StringBuilder();
            int fails;
            System.IO.Directory.CreateDirectory("Logs");
            System.IO.File.WriteAllText("Logs/EquipCheck.progress.txt", "");
            EquipCheck.Progress = name => System.IO.File.AppendAllText("Logs/EquipCheck.progress.txt", name + Environment.NewLine);
            try { fails = EquipCheck.Run(30, line => sb.AppendLine(line)); }
            catch (Exception e) { fails = 1; sb.AppendLine("예외로 중단: " + e); }
            string text = "실패 " + fails + "건" + Environment.NewLine + sb;
            Debug.Log("[EquipCheck] 끝: " + text);
            System.IO.Directory.CreateDirectory("Logs");
            System.IO.File.WriteAllText("Logs/EquipCheck.txt", text);
            EditorApplication.Exit(fails > 0 ? 1 : 0);
        }

        [MenuItem("SteamPunkCard/장비 점검 (44종)")]
        public static void Run()
        {
            if (running) { Debug.LogWarning("[EquipCheck] 이미 돌아가는 중"); return; }
            if (EditorApplication.isCompiling) { Debug.LogWarning("[EquipCheck] 스크립트 컴파일이 끝난 뒤에 다시 눌러 주세요"); return; }
            running = true;
            Debug.Log("[EquipCheck] 시작 (1~2분 걸려요. 결과는 Console에 [EquipCheck]로 남아요)");
            worker = new Thread(() =>
            {
                var sb = new StringBuilder();
                var started = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    int fails = EquipCheck.Run(30, line => sb.AppendLine(line));
                    string text = $"[EquipCheck] 끝: 실패 {fails}건 · {started.Elapsed.TotalSeconds:0}초\n{sb}";
                    if (fails > 0) Debug.LogError(text);
                    else Debug.Log(text);
                }
                catch (Exception e) { Debug.LogError($"[EquipCheck] 예외로 중단: {e}\n{sb}"); }
                finally { running = false; }
            }, 16 * 1024 * 1024) { IsBackground = true, Name = "EquipCheck", Priority = System.Threading.ThreadPriority.BelowNormal };
            worker.Start();
        }
    }
}
