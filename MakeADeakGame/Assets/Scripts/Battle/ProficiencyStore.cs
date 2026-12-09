using System.Collections.Generic;
using UnityEngine;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 전투원 숙련도를 PlayerPrefs에 JSON으로 저장 / 불러오기 (2026-12-09). 계산 규칙은 Proficiency (Core).
    /// 게임이 켜지면 RunState.LevelSource를 이쪽으로 연결 → 여정을 만들 때 전투원 단계를 읽어 감
    /// </summary>
    public static class ProficiencyStore
    {
        public const string Key = "SteamPunkCard.Proficiency.v1";

        static ProficiencyBook cache;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            cache = null;
            RunState.LevelSource = LevelOf;
        }

        public static ProficiencyBook Load()
        {
            if (cache != null) return cache;
            var json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { cache = JsonUtility.FromJson<ProficiencyBook>(json); }
                catch (System.Exception e) { Debug.LogWarning($"[ProficiencyStore] 숙련도를 읽지 못했습니다: {e.Message}"); }
            }
            if (cache == null) cache = new ProficiencyBook();
            if (cache.chars == null) cache.chars = new List<CharProficiency>();
            return cache;
        }

        public static void Save(ProficiencyBook book)
        {
            cache = book;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(book));
            PlayerPrefs.Save();
        }

        public static long ExpOf(string charId) => Load().ExpOf(charId);

        /// <summary>실효 단계 (전투에 쓰는 단계)</summary>
        public static int LevelOf(string charId) => Proficiency.EffectiveLevel(Load(), charId);

        /// <summary>숙련도 지급 + 저장. 지급 규칙은 Proficiency.Grant 한 곳</summary>
        public static List<ProficiencyGain> Grant(IEnumerable<string> charIds, long amount)
        {
            var book = Load();
            var gains = Proficiency.Grant(book, charIds, amount);
            if (gains.Count > 0) Save(book);
            return gains;
        }

        /// <summary>끝난 정식 여정의 숙련도를 파티 4명에게 (한 번만). 받은 것을 run.ProficiencyGains에 남김</summary>
        public static List<ProficiencyGain> SettleJourney(RunState run)
        {
            if (run == null || run.ProficiencySettled || !Proficiency.EarnsJourneyExp(run)) return run?.ProficiencyGains;
            run.ProficiencySettled = true;
            long amount = Proficiency.JourneyReward(run, out _, out _);
            run.ProficiencyGains = Grant(run.Party.ConvertAll(c => c.Id), amount);
            return run.ProficiencyGains;
        }

        /// <summary>세이브 데이터 도전 스테이지를 깸: 스테이지 번호 × 100만 (깰 때마다, 한 번의 승리에 한 번)</summary>
        public static List<ProficiencyGain> SettleChallenge(RunState run)
        {
            if (run?.Challenge == null || run.ProficiencySettled || !run.Challenge.Cleared) return run?.ProficiencyGains;
            run.ProficiencySettled = true;
            run.ProficiencyGains = Grant(run.Party.ConvertAll(c => c.Id), Proficiency.ChallengeReward(run.Challenge.Stage + 1));
            return run.ProficiencyGains;
        }

        /// <summary>결과 화면 한 줄: "숙련도 +N · 로제타 4→6단계 …"</summary>
        public static string GainLine(List<ProficiencyGain> gains)
        {
            if (gains == null || gains.Count == 0) return "";
            var ups = new List<string>();
            foreach (var g in gains)
                if (g.LevelAfter > g.LevelBefore) ups.Add($"{CardLibrary.Character(g.CharId)?.Name ?? g.CharId} {g.LevelBefore}→{g.LevelAfter}단계");
            return $"숙련도 +{Proficiency.Format(gains[0].Amount)}씩" + (ups.Count > 0 ? " · " + string.Join(" · ", ups) : "");
        }
    }
}
