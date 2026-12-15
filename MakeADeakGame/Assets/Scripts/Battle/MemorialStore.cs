using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SteamPunkCard.Battle
{
    /// <summary>기록관에 모이는 컷신 하나 (2026-12-15). 이름 · 그림은 스토리를 쓰면서 사용자와 함께 정함</summary>
    public sealed class Memorial
    {
        /// <summary>저장에 쓰는 이름 (바꾸지 않음)</summary>
        public string Id;
        /// <summary>목록에 보이는 장면 이름</summary>
        public string Title;
        /// <summary>그림: Resources 아래 경로, 확장자 없이 (예: "Memorials/xxx"). 1920×1080 권장</summary>
        public string Image;
        /// <summary>어느 이야기에서 보는 장면인지 (목록의 작은 글자, 비워도 됨)</summary>
        public string Source;
    }

    /// <summary>
    /// 기록관 (메모리얼 저장소, 2026-12-15 사용자 요청): 프라이빗 스토리에서 본 컷신을 모아 다시 보고, 해금한 컷신을 로비 배경으로 고름.
    /// 컷신은 아직 없음 → All은 빈 목록. 컷신이 생기면 All에 넣고, 그 장면을 본 곳에서 Unlock(id)를 부름.
    /// 해금 · 고른 배경은 PlayerPrefs에 저장 (StoryStore와 같은 방식)
    /// </summary>
    public static class MemorialStore
    {
        /// <summary>컷신 목록 (보여 줄 순서). 아직 비어 있음: 장면 이름 · 그림은 스토리와 함께 정해서 넣음</summary>
        public static readonly Memorial[] All =
        {
        };

        /// <summary>해금한 컷신 id들 (쉼표로 이음)</summary>
        public const string UnlockedKey = "SteamPunkCard.MemorialUnlocked.v1";
        /// <summary>로비 배경으로 고른 컷신 id. 비어 있으면 기본 배경 (작업실 그림)</summary>
        public const string WallpaperKey = "SteamPunkCard.LobbyWallpaper.v1";

        public static Memorial Get(string id) => id == null ? null : All.FirstOrDefault(m => m.Id == id);

        static HashSet<string> Unlocked()
        {
            var raw = PlayerPrefs.GetString(UnlockedKey, "");
            return new HashSet<string>(raw.Split(',').Where(s => s.Length > 0));
        }

        public static bool IsUnlocked(string id) => id != null && Unlocked().Contains(id);

        public static int UnlockedCount
        {
            get
            {
                var set = Unlocked();
                return All.Count(m => set.Contains(m.Id));
            }
        }

        /// <summary>컷신을 봤을 때 부름: 기록관에 남음. 처음 해금이면 true</summary>
        public static bool Unlock(string id)
        {
            if (Get(id) == null) return false;
            var set = Unlocked();
            if (!set.Add(id)) return false;
            PlayerPrefs.SetString(UnlockedKey, string.Join(",", set));
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>로비 배경으로 고른 컷신 (해금했고 목록에 있을 때만). 없으면 null = 기본 배경</summary>
        public static Memorial Wallpaper
        {
            get
            {
                var m = Get(PlayerPrefs.GetString(WallpaperKey, ""));
                return m != null && IsUnlocked(m.Id) ? m : null;
            }
        }

        /// <summary>로비 배경을 고름. null이면 기본 배경으로</summary>
        public static void SetWallpaper(string id)
        {
            if (id != null && !IsUnlocked(id)) return;
            PlayerPrefs.SetString(WallpaperKey, id ?? "");
            PlayerPrefs.Save();
        }

        /// <summary>컷신 그림 (없으면 null)</summary>
        public static Texture2D Picture(Memorial m)
        {
            if (m == null || string.IsNullOrEmpty(m.Image)) return null;
            var tex = Resources.Load<Texture2D>(m.Image);
            if (tex != null) return tex;
            var s = Resources.Load<Sprite>(m.Image);
            return s != null ? s.texture : null;
        }
    }
}
