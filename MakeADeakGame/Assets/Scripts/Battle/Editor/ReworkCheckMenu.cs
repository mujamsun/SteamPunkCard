using System;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 기본덱 개편 점검 (2026-12-05). 메뉴: SteamPunkCard > 기본덱 개편 점검
    /// 새 규칙(로제타 패시브 · 최신 기관 · 기관 최신화 · 방호 강화 · 밀도 증가 · 약점 저격 · 색 진공관 · 대량 발주)과
    /// 기본 전투 튜토리얼 대본, 기본덱 자동 여정을 확인하고 결과를 Logs/ReworkCheck.txt와 Console에 남김 (ReworkCheck.Run)
    /// </summary>
    public static class ReworkCheckMenu
    {
        /// <summary>
        /// 에디터를 띄우지 않고 명령줄에서 돌릴 때:
        /// Unity.exe -batchmode -nographics -projectPath (프로젝트) -executeMethod SteamPunkCard.Battle.EditorTools.ReworkCheckMenu.RunBatch -logFile (로그)
        /// </summary>
        public static void RunBatch()
        {
            int fails = Execute(20);
            EditorApplication.Exit(fails > 0 ? 1 : 0);
        }

        [MenuItem("SteamPunkCard/기본덱 개편 점검")]
        public static void Run()
        {
            int fails = Execute(10);
            if (fails > 0) Debug.LogError("[ReworkCheck] 실패 " + fails + "건 · Logs/ReworkCheck.txt");
        }

        static int Execute(int journeys)
        {
            var sb = new StringBuilder();
            int fails;
            try
            {
                fails = ReworkCheck.Run(journeys, line => sb.AppendLine(line));
                // 스토리 모드 (렌탈덱 = 기본덱 4명): 개편 뒤에도 장마다 이기는지
                sb.AppendLine("[스토리 점검]");
                fails += StoryCheck.Run(Math.Max(3, journeys / 4), line => sb.AppendLine(line));
            }
            catch (Exception e) { fails = 1; sb.AppendLine("예외로 중단: " + e); }
            string text = "실패 " + fails + "건" + Environment.NewLine + sb;
            Debug.Log("[ReworkCheck] 끝: " + text);
            System.IO.Directory.CreateDirectory("Logs");
            System.IO.File.WriteAllText("Logs/ReworkCheck.txt", text);
            return fails;
        }
    }
}
