using UnityEngine;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 나유시우스 합류 기록 (2026-11-27). 최종 보스 "인괴의 예술가 아멜칸토"를 한 번이라도 쓰러뜨리면 PlayerPrefs에 남고,
    /// 그때부터 파티 화면에서 나유시우스를 넣을 수 있음. 전투 프로토타입은 잠금과 상관없이 모든 전투원을 쓸 수 있음
    /// </summary>
    public static class NayuUnlock
    {
        public const string Key = "SteamPunkCard.NayuUnlocked.v1";

        public static bool Unlocked => PlayerPrefs.GetInt(Key, 0) != 0;

        /// <summary>잠금이 걸리는 전투원인지 (지금은 나유시우스뿐)</summary>
        public static bool IsLocked(string charId) => charId == CardLibrary.Nayu && !Unlocked;

        /// <summary>합류 기록을 남김. 이번에 처음 합류했으면 true</summary>
        public static bool Grant()
        {
            if (Unlocked) return false;
            PlayerPrefs.SetInt(Key, 1);
            PlayerPrefs.Save();
            return true;
        }
    }
}
