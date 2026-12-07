using UnityEngine;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 스토리 모드의 진행 기록 (2026-12-02). 장은 순서대로 열림: n번째 장을 깨면 n+1번째가 열림.
    /// PlayerPrefs에 깬 장(비트)과 마지막으로 고른 덱(렌탈덱 / 내 세이브 파티)을 남김
    /// </summary>
    public static class StoryStore
    {
        /// <summary>깬 장: n번째 비트(0부터)가 Story.Chapters[n]</summary>
        public const string ClearedKey = "SteamPunkCard.StoryCleared.v1";
        /// <summary>0 = 렌탈덱, 1 = 내 세이브 데이터 파티</summary>
        public const string DeckKey = "SteamPunkCard.StoryDeck.v1";

        static int Count => Story.Chapters.Length;
        static int Mask => PlayerPrefs.GetInt(ClearedKey, 0);

        /// <param name="chapter">0부터</param>
        public static bool IsCleared(int chapter) => chapter >= 0 && chapter < Count && (Mask & (1 << chapter)) != 0;

        /// <summary>들어갈 수 있는 장인지: 프롤로그는 처음부터, 그 뒤는 바로 앞 장을 깼을 때</summary>
        public static bool IsUnlocked(int chapter) => chapter == 0 || chapter > 0 && chapter < Count && IsCleared(chapter - 1);

        public static int ClearedCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Count; i++) if (IsCleared(i)) n++;
                return n;
            }
        }

        /// <summary>처음 들어가면 고를 장: 아직 못 깬 장 중 맨 앞 (다 깼으면 마지막)</summary>
        public static int NextChapter
        {
            get
            {
                for (int i = 0; i < Count; i++) if (!IsCleared(i)) return i;
                return Count - 1;
            }
        }

        /// <summary>장을 깼다고 기록. 처음 깬 것이면 true</summary>
        public static bool MarkCleared(int chapter)
        {
            if (chapter < 0 || chapter >= Count) return false;
            bool first = !IsCleared(chapter);
            if (first)
            {
                PlayerPrefs.SetInt(ClearedKey, Mask | (1 << chapter));
                PlayerPrefs.Save();
            }
            return first;
        }

        public static bool UseOwnDeck
        {
            get => PlayerPrefs.GetInt(DeckKey, 0) == 1;
            set { PlayerPrefs.SetInt(DeckKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }
    }
}
