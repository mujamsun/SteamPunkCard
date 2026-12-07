using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using UnityEditor;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 점검 메뉴를 파일로 시작 (2026-11-22). 에디터 창이 다른 창에 가려 메뉴를 누를 수 없을 때,
    /// 프로젝트의 Logs 폴더에 아래 이름의 파일을 만들면 1초 안에 그 점검이 시작됨 (파일은 지워짐). 결과는 Console · Editor.log에 남음.
    /// - Logs/HangCheck.request    → 멈춤 찾기 (무작위 플레이)
    /// - Logs/EquipCheck.request   → 장비 점검
    /// - Logs/JourneyCheck.request → 여정 점검 (지도 · 웨이브 · MVP)
    /// - Logs/Tune.request         → 적 세기 비교. 파일 내용: "여정 수  층체력,층공격,보스체력,보스공격  …" (예: "20 0.04,0.02,1,1 0.12,0.08,2,1.5").
    ///                               값마다 지도 여정을 자동으로 돌려 Logs/Tune.txt에 적고, 끝나면 원래 값으로 되돌림 (마지막 줄 DONE)
    /// - Logs/SpilTune.request     → 스필디 수치 비교. 내용: "판 수  이름:키=값,…  …" → _balance_sim/spiltune.tsv (RankSimMenu.RunSpilTune)
    /// 화면 점검은 VisualCheck가 Logs/VisualCheck.request를 직접 봄
    /// </summary>
    [InitializeOnLoad]
    static class CheckRequests
    {
        static double nextPoll;
        static volatile bool tuning;

        static CheckRequests()
        {
            EditorApplication.update += Poll;
        }

        static void Poll()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now < nextPoll) return;
            nextPoll = now + 1.0;
            if (EditorApplication.isCompiling) return;
            Take("Logs/HangCheck.request", HangCheckMenu.Run);
            Take("Logs/EquipCheck.request", EquipCheckMenu.Run);
            Take("Logs/JourneyCheck.request", JourneyCheckMenu.Run);
            if (File.Exists("Logs/SpilTune.request")) // 스필디 수치 비교 (RankSimMenu.RunSpilTune)
            {
                string spec = File.ReadAllText("Logs/SpilTune.request");
                File.Delete("Logs/SpilTune.request");
                RankSimMenu.RunSpilTune(spec);
            }
            if (File.Exists("Logs/RankQuick.request")) // 가벼운 전체 순위 (RankSimMenu.RunQuick)
            {
                string spec = File.ReadAllText("Logs/RankQuick.request").Trim();
                File.Delete("Logs/RankQuick.request");
                RankSimMenu.RunQuick(int.TryParse(spec, out int j) ? j : 10);
            }
            if (!tuning && File.Exists("Logs/Tune.request"))
            {
                string text = File.ReadAllText("Logs/Tune.request");
                File.Delete("Logs/Tune.request");
                tuning = true;
                new Thread(() => Tune(text), 16 * 1024 * 1024) { IsBackground = true, Name = "Tune", Priority = System.Threading.ThreadPriority.BelowNormal }.Start();
            }
        }

        static void Take(string path, Action run)
        {
            if (!File.Exists(path)) return;
            File.Delete(path);
            run();
        }

        static void Tune(string text)
        {
            float hp0 = Encounters.DepthHp, dmg0 = Encounters.DepthDamage, bossHp0 = Encounters.MapBossHp, bossDmg0 = Encounters.MapBossDamage;
            var sb = new StringBuilder();
            try
            {
                var parts = text.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                int journeys = int.Parse(parts[0]);
                foreach (var spec in parts.Skip(1))
                {
                    var v = spec.Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
                    Encounters.DepthHp = v[0]; Encounters.DepthDamage = v[1]; Encounters.MapBossHp = v[2]; Encounters.MapBossDamage = v[3];
                    sb.AppendLine("=== " + spec + " ===");
                    JourneyCheck.RunJourneys(journeys, line => sb.AppendLine(line));
                    File.WriteAllText("Logs/Tune.txt", sb.ToString());
                    if (JourneyCheck.Cancel) break;
                }
                sb.AppendLine(JourneyCheck.Cancel ? "CANCELLED" : "DONE");
            }
            catch (Exception e) { sb.AppendLine("FAIL " + e); }
            finally
            {
                Encounters.DepthHp = hp0; Encounters.DepthDamage = dmg0; Encounters.MapBossHp = bossHp0; Encounters.MapBossDamage = bossDmg0;
                try { File.WriteAllText("Logs/Tune.txt", sb.ToString()); } catch (Exception) { }
                tuning = false;
            }
        }
    }
}
