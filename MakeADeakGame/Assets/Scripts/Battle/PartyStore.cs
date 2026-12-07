using UnityEngine;

namespace SteamPunkCard.Battle
{
    /// <summary>저장 파티 20개(파티마다 오토 설정 포함)를 PlayerPrefs에 JSON으로 저장 / 불러오기</summary>
    public static class PartyStore
    {
        public const string Key = "SteamPunkCard.Parties.v1";

        public static PartyBook Load()
        {
            PartyBook book = null;
            var json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { book = JsonUtility.FromJson<PartyBook>(json); }
                catch (System.Exception e) { Debug.LogWarning($"[PartyStore] 저장된 파티를 읽지 못해 초기화합니다: {e.Message}"); }
            }
            if (book == null)
            {
                // 처음 실행: 1번 슬롯에 기본덱을 만들고, 예전에 저장한 오토 설정(파티 구분 없던 시절)을 옮겨 옴
                book = PartyBook.CreateInitial(PlayerPrefs.HasKey(AutoPresetStore.Key) ? AutoPresetStore.Load() : null);
                Save(book);
                return book;
            }
            book.EnsureSlots();
            bool migrated = book.MigrateDefaultParty();
            foreach (var p in book.parties) migrated |= p.auto.MigrateDerivativeGroup();
            if (migrated) Save(book);
            return book;
        }

        public static void Save(PartyBook book)
        {
            book.EnsureSlots();
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(book));
            PlayerPrefs.Save();
        }

        /// <summary>저장 파티 slot의 오토. slot이 음수면 기본 오토</summary>
        public static IAutoBrain BrainFor(int slot)
        {
            if (slot < 0) return new AutoPlayer();
            var book = Load();
            return slot < book.parties.Count ? book.parties[slot].auto.CreateActiveBrain() : new AutoPlayer();
        }
    }
}
