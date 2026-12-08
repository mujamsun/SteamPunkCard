using UnityEngine;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 여정 난이도 기록 (2026-12-08). PlayerPrefs에 "열린 가장 높은 단계"와 "마지막으로 고른 단계"를 남김.
    /// 난이도 N으로 여정 30층(1막 + 2막 보스)을 돌파하면 N+1이 열림. 규칙은 JourneyDifficulty
    /// </summary>
    public static class DifficultyStore
    {
        public const string UnlockedKey = "SteamPunkCard.Difficulty.Unlocked.v1";
        public const string SelectedKey = "SteamPunkCard.Difficulty.Selected.v1";

        /// <summary>고를 수 있는 가장 높은 단계 (처음에는 1)</summary>
        public static int Unlocked => JourneyDifficulty.Clamp(PlayerPrefs.GetInt(UnlockedKey, JourneyDifficulty.Min));

        public static bool IsUnlocked(int level) => level >= JourneyDifficulty.Min && level <= Unlocked;

        /// <summary>여정 시작 화면에서 고른 단계 (열린 단계 안으로 맞춤)</summary>
        public static int Selected
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(SelectedKey, JourneyDifficulty.Min), JourneyDifficulty.Min, Unlocked);
            set { PlayerPrefs.SetInt(SelectedKey, Mathf.Clamp(value, JourneyDifficulty.Min, Unlocked)); PlayerPrefs.Save(); }
        }

        /// <summary>그 단계로 여정을 돌파함. 다음 단계가 새로 열렸으면 true (새로 열린 단계를 바로 고른 상태로 둠)</summary>
        public static bool MarkCleared(int level)
        {
            level = JourneyDifficulty.Clamp(level);
            if (level >= JourneyDifficulty.Max || level < Unlocked) return false;
            PlayerPrefs.SetInt(UnlockedKey, level + 1);
            PlayerPrefs.SetInt(SelectedKey, level + 1);
            PlayerPrefs.Save();
            return true;
        }
    }
}
