using UnityEngine;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 세이브 데이터 도전의 진행 기록 (2026-12-01). 스테이지 13개는 순서대로 열림: n번을 깨면 n+1번이 열림.
    /// PlayerPrefs에 깬 스테이지(비트)와 스테이지마다 가장 빨리 깬 전투 시간을 남김. 도전은 보상이 없어서 기록은 이것뿐
    /// </summary>
    public static class ChallengeStore
    {
        /// <summary>깬 스테이지: n번째 비트(0부터)가 스테이지 n+1</summary>
        public const string ClearedKey = "SteamPunkCard.ChallengeCleared.v1";
        /// <summary>뒤에 스테이지 번호(0부터)를 붙임. 가장 빨리 깬 전투 시간(초)</summary>
        public const string BestKey = "SteamPunkCard.ChallengeBest.v1.";

        static int Mask => PlayerPrefs.GetInt(ClearedKey, 0);

        /// <param name="stage">0부터</param>
        public static bool IsCleared(int stage) => stage >= 0 && stage < ChallengeRun.StageCount && (Mask & (1 << stage)) != 0;

        /// <summary>도전할 수 있는 스테이지인지: 1스테이지는 처음부터, 그 뒤는 바로 앞 스테이지를 깼을 때</summary>
        public static bool IsUnlocked(int stage) => stage == 0 || stage > 0 && stage < ChallengeRun.StageCount && IsCleared(stage - 1);

        public static int ClearedCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < ChallengeRun.StageCount; i++) if (IsCleared(i)) n++;
                return n;
            }
        }

        /// <summary>처음 들어가면 고를 스테이지: 아직 못 깬 스테이지 중 열려 있는 것 (다 깼으면 마지막)</summary>
        public static int NextStage
        {
            get
            {
                for (int i = 0; i < ChallengeRun.StageCount; i++) if (!IsCleared(i)) return i;
                return ChallengeRun.StageCount - 1;
            }
        }

        /// <summary>가장 빨리 깬 전투 시간(초). 깬 적이 없으면 0</summary>
        public static float BestSeconds(int stage) => PlayerPrefs.GetFloat(BestKey + stage, 0f);

        /// <summary>스테이지를 깼다고 기록. 처음 깬 것이면 true</summary>
        public static bool MarkCleared(int stage, float seconds)
        {
            if (stage < 0 || stage >= ChallengeRun.StageCount) return false;
            bool first = !IsCleared(stage);
            if (first) PlayerPrefs.SetInt(ClearedKey, Mask | (1 << stage));
            float best = BestSeconds(stage);
            if (seconds > 0f && (best <= 0f || seconds < best)) PlayerPrefs.SetFloat(BestKey + stage, seconds);
            PlayerPrefs.Save();
            return first;
        }
    }
}
