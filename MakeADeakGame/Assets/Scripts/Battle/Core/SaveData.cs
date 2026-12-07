using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 세이브 데이터 (기획 문서 3-10, 2026-11-29). 여정이 끝날 때 플레이어가 고른 전투원마다 하나씩 남음:
    /// 그 전투원의 카드(모은 장수 · 제거 · 복제 반영) + 장착 장비 + 강화 결과 + 붙인 공용 카드.
    /// 고르지 않은 전투원은 1명당 영혼석 1개. 고정 스테이지에서 들고 가는 덱은 나중 작업 (지금은 기록 · 보기 · 지우기까지).
    /// UnityEngine에 의존하지 않음 (저장은 SaveStore가 PlayerPrefs로)
    /// </summary>
    [Serializable]
    public class SaveBook
    {
        public List<CharSave> saves = new List<CharSave>();
        /// <summary>영혼석 (메타 재화). 전투원 해금에 씀 (SoulUnlock, 2026-12-01)</summary>
        public int soulStones;
        /// <summary>영혼석으로 해금한 전투원 id (2026-12-01). 예전 저장 데이터에는 없음 = 아무도 해금하지 않음</summary>
        public List<string> unlocked = new List<string>();
        /// <summary>영혼석으로 해금한 횟수. 다음 해금 비용 = SoulUnlock.BaseCost + 이 값 (누구를 사든 같음)</summary>
        public int unlockPurchases;
    }

    [Serializable]
    public class SavedCard
    {
        public string id;
        public int count;
    }

    [Serializable]
    public class SavedEpiphany
    {
        public string id;
        public bool epiphany;
        public int divine; // DivineKind
    }

    [Serializable]
    public class CharSave
    {
        public string charId;
        public string partyName;
        public string date;        // "2026-11-29 14:05"
        public bool cleared;       // 여정을 끝까지 마침 (마지막 막 보스 격파)
        public int floor;          // 여정 전체에서 도달한 층 (1부터)
        public int maxHp;          // 장비 포함 최대 체력 (기록 시점)
        public List<SavedCard> cards = new List<SavedCard>();
        public List<string> equips = new List<string>();
        public List<SavedEpiphany> epiphanies = new List<SavedEpiphany>();
        public List<string> commons = new List<string>(); // 붙인 공용 카드 id (장수만큼)

        public int CardCount => cards.Sum(c => c.count) + commons.Count;

        /// <summary>여정 상태에서 한 전투원의 세이브를 만듦</summary>
        public static CharSave From(RunState run, CharacterDef ch, string partyName, DateTime now)
        {
            var map = run.Map;
            var s = new CharSave
            {
                charId = ch.Id,
                partyName = partyName ?? "",
                date = now.ToString("yyyy-MM-dd HH:mm"),
                cleared = map != null && map.IsLastAct && map.BossCleared,
                floor = map?.Current != null ? map.Current.Depth + 1 : 0,
                maxHp = run.MaxHpOf(ch),
            };
            foreach (var d in ch.Cards)
            {
                if (!run.InCardPool(ch, d)) continue;
                int n = run.OwnedCount(d);
                if (n > 0) s.cards.Add(new SavedCard { id = d.Id, count = n });
                if (run.Epiphanies.TryGetValue(d.Id, out var st) && (st.Epiphany || st.Divine != DivineKind.None))
                    s.epiphanies.Add(new SavedEpiphany { id = d.Id, epiphany = st.Epiphany, divine = (int)st.Divine });
            }
            s.equips.AddRange(run.EquipsOf(ch.Id).Select(e => e.Id));
            s.commons.AddRange(run.CommonCards.Where(e => e.Owner == ch.Id).Select(e => e.Id));
            return s;
        }

        /// <summary>화면용 한 줄 요약</summary>
        public string Summary()
        {
            var ch = CardLibrary.Character(charId);
            string where = cleared ? "여정 완주" : $"{floor}층까지";
            return $"{ch?.Name ?? charId} · {where} · 카드 {CardCount}장 · 장비 {equips.Count}개 · 강화 {epiphanies.Count(e => e.epiphany)}종";
        }
    }
}
