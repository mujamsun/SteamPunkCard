using UnityEngine;

namespace SteamPunkCard.Battle
{
    /// <summary>플레이어가 짠 오토 프리셋을 PlayerPrefs에 JSON으로 저장 / 불러오기</summary>
    public static class AutoPresetStore
    {
        public const string Key = "SteamPunkCard.AutoPresets.v1";

        public static AutoPresetBook Load()
        {
            AutoPresetBook book = null;
            var json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { book = JsonUtility.FromJson<AutoPresetBook>(json); }
                catch (System.Exception e) { Debug.LogWarning($"[AutoPresetStore] 저장된 오토 프리셋을 읽지 못해 초기화합니다: {e.Message}"); }
            }
            if (book == null) book = new AutoPresetBook();
            book.EnsureSlots();
            if (book.MigrateDerivativeGroup()) Save(book); // "모든 파생 카드" → 파생 카드 5종 각각
            return book;
        }

        public static void Save(AutoPresetBook book)
        {
            book.EnsureSlots();
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(book));
            PlayerPrefs.Save();
        }

        public static IAutoBrain LoadActiveBrain() => Load().CreateActiveBrain();
    }
}
