using UnityEngine;

namespace SteamPunkCard.Battle
{
    /// <summary>세이브 데이터 · 영혼석을 PlayerPrefs에 JSON으로 저장 / 불러오기 (2026-11-29)</summary>
    public static class SaveStore
    {
        public const string Key = "SteamPunkCard.Saves.v1";

        public static SaveBook Load()
        {
            var json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var book = JsonUtility.FromJson<SaveBook>(json);
                    if (book != null)
                    {
                        if (book.saves == null) book.saves = new System.Collections.Generic.List<CharSave>();
                        SoulUnlock.Normalize(book); // 예전 저장 데이터(해금 목록 없음)는 빈 목록으로 (2026-12-01)
                        return book;
                    }
                }
                catch (System.Exception e) { Debug.LogWarning($"[SaveStore] 세이브 데이터를 읽지 못했습니다: {e.Message}"); }
            }
            return new SaveBook();
        }

        public static void Save(SaveBook book)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(book));
            PlayerPrefs.Save();
        }
    }
}
