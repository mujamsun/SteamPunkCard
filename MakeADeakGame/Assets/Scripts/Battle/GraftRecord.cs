using UnityEngine;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 비스티 [접목] 최고 기록. 여정이 끝나도 지금까지 얻은 가장 높은 값이 PlayerPrefs에 남음.
    /// 새 여정은 접목 0에서 시작하고, 이 기록은 세이브 데이터(고정 스테이지)가 생기면 거기서 쓸 값.
    /// </summary>
    public static class GraftRecord
    {
        public const string Key = "SteamPunkCard.GraftBest.v1";

        public static int Best => PlayerPrefs.GetInt(Key, 0);

        /// <summary>지금 접목이 기록보다 높으면 저장. 기록을 새로 썼으면 true</summary>
        public static bool Report(int graft)
        {
            if (graft <= Best) return false;
            PlayerPrefs.SetInt(Key, graft);
            PlayerPrefs.Save();
            return true;
        }
    }
}
