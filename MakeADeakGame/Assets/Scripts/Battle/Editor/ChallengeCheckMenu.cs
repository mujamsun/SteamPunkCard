using System;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEngine;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 세이브 데이터 도전 점검 (2026-12-01). 메뉴: SteamPunkCard > 도전 점검 (13스테이지)
    /// 스테이지 13개의 구성(3웨이브 · 적 수 · 여정 끝의 2배)과 진행(웨이브 3개 → 승리, 13스테이지의 아멜칸토 규칙)을 확인하고,
    /// 여정을 끝까지 깬 파티의 세이브로 스테이지마다 오토 도전을 돌려 본 뒤 결과를 Console과 Logs/ChallengeCheck.txt에 남김 (JourneyCheck.RunChallenge).
    /// 전용 스레드에서 돌고, 스크립트를 다시 컴파일하면 중단됨 (JourneyCheckMenu가 JourneyCheck.Cancel을 켬)
    /// </summary>
    public static class ChallengeCheckMenu
    {
        static volatile bool running;

        [MenuItem("SteamPunkCard/도전 점검 (13스테이지)")]
        public static void Run() => Start(4);

        /// <summary>구성 · 진행만 (실전 오토 도전 없이, 1분 안쪽)</summary>
        [MenuItem("SteamPunkCard/도전 점검 (구성 · 진행만)")]
        public static void RunQuick() => Start(0);

        static void Start(int journeys)
        {
            if (running) { Debug.LogWarning("[ChallengeCheck] 이미 돌아가는 중"); return; }
            if (EditorApplication.isCompiling) { Debug.LogWarning("[ChallengeCheck] 스크립트 컴파일이 끝난 뒤에 다시 눌러 주세요"); return; }
            running = true;
            Debug.Log("[ChallengeCheck] 시작 (결과는 Console에 [ChallengeCheck]로, Logs/ChallengeCheck.txt에도 남아요)");
            var worker = new Thread(() =>
            {
                var sb = new StringBuilder();
                var started = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    try { System.IO.Directory.CreateDirectory("Logs"); System.IO.File.WriteAllText("Logs/ChallengeCheck.txt", "running"); } catch (Exception) { }
                    int fails = JourneyCheck.RunChallenge(journeys, line => sb.AppendLine(line));
                    string text = "[ChallengeCheck] 끝: 실패 " + fails + "건 · " + (int)started.Elapsed.TotalSeconds + "초" + Environment.NewLine + sb;
                    try { System.IO.File.WriteAllText("Logs/ChallengeCheck.txt", text); } catch (Exception) { }
                    if (fails > 0) Debug.LogError(text);
                    else Debug.Log(text);
                }
                catch (Exception e)
                {
                    try { System.IO.File.WriteAllText("Logs/ChallengeCheck.txt", "예외로 중단: " + e + Environment.NewLine + sb); } catch (Exception) { }
                    Debug.LogError("[ChallengeCheck] 예외로 중단: " + e + Environment.NewLine + sb);
                }
                finally { running = false; }
            }, 16 * 1024 * 1024) { IsBackground = true, Name = "ChallengeCheck", Priority = System.Threading.ThreadPriority.BelowNormal };
            worker.Start();
        }
    }
}
