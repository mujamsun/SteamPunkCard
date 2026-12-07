using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 영혼석으로 전투원 해금 (2026-12-01, 사용자 요청).
    /// - 처음부터 쓸 수 있는 전투원: 기본덱 4명 (카스틸 · 콜스틴 · 마리엔 · 로제타)
    /// - 나유시우스: 최종 보스 보상 (NayuUnlock). 영혼석으로 살 수 없음
    /// - 나머지 전투원: 아무나 골라서 영혼석으로 해금. 비용은 4개에서 시작해 한 번 살 때마다 1개씩 늘어남 (4 → 5 → 6 → …)
    /// 규칙 · 계산만 있고 UnityEngine에 의존하지 않음 (저장은 SaveStore). 잠금은 메인 메뉴의 파티 편성 · 여정 시작에만 걸림:
    /// 튜토리얼의 고정 파티, 에디터 점검 메뉴, 밸런스 시뮬레이션, 전투 프로토타입은 잠금과 상관없음
    /// </summary>
    public static class SoulUnlock
    {
        /// <summary>첫 해금 비용 (영혼석)</summary>
        public const int BaseCost = 4;
        /// <summary>한 번 해금할 때마다 늘어나는 비용</summary>
        public const int CostStep = 1;

        /// <summary>영혼석으로 해금하는 전투원인지 (기본덱 4명과 나유시우스를 뺀 나머지)</summary>
        public static bool IsPurchasable(string charId) =>
            !string.IsNullOrEmpty(charId) && charId != CardLibrary.Nayu
            && CardLibrary.AllCharacterIds.Contains(charId) && !CardLibrary.DefaultPartyIds.Contains(charId);

        /// <summary>영혼석으로 해금하는 전투원 전부 (화면에 나오는 순서)</summary>
        public static List<string> PurchasableIds() => CardLibrary.AllCharacterIds.Where(IsPurchasable).ToList();

        /// <summary>영혼석 잠금이 풀려 있는지. 해금 대상이 아닌 전투원은 언제나 true (나유시우스의 잠금은 NayuUnlock이 따로 봄)</summary>
        public static bool IsUnlocked(SaveBook book, string charId) =>
            !IsPurchasable(charId) || (book?.unlocked != null && book.unlocked.Contains(charId));

        /// <summary>지금까지 n번 해금했을 때 다음 해금 비용</summary>
        public static int CostAfter(int purchases) => BaseCost + CostStep * (purchases < 0 ? 0 : purchases);

        /// <summary>다음 해금 비용 (어떤 전투원을 사든 같음)</summary>
        public static int NextCost(SaveBook book) => CostAfter(book?.unlockPurchases ?? 0);

        /// <summary>다음 해금까지 모자란 영혼석 (충분하면 0)</summary>
        public static int Shortage(SaveBook book)
        {
            int lack = NextCost(book) - (book?.soulStones ?? 0);
            return lack > 0 ? lack : 0;
        }

        /// <summary>아직 해금하지 않은 전투원</summary>
        public static List<string> LockedIds(SaveBook book) => PurchasableIds().Where(id => !IsUnlocked(book, id)).ToList();

        public static bool CanBuy(SaveBook book, string charId) =>
            book != null && IsPurchasable(charId) && !IsUnlocked(book, charId) && book.soulStones >= NextCost(book);

        /// <summary>해금: 영혼석을 빼고 목록에 넣음 (저장은 부른 쪽에서). 살 수 없으면 아무것도 바꾸지 않고 false</summary>
        public static bool TryBuy(SaveBook book, string charId)
        {
            if (!CanBuy(book, charId)) return false;
            if (book.unlocked == null) book.unlocked = new List<string>();
            book.soulStones -= NextCost(book);
            book.unlocked.Add(charId);
            book.unlockPurchases++;
            return true;
        }

        /// <summary>
        /// 불러온 저장 데이터를 정리: 없는 목록 채우기, 모르는 id · 중복 빼기, 음수 바로잡기.
        /// 해금 횟수는 해금 목록보다 적을 수 없음 (손으로 고친 데이터 대비). 바뀐 게 있으면 true
        /// </summary>
        public static bool Normalize(SaveBook book)
        {
            if (book == null) return false;
            bool changed = false;
            if (book.unlocked == null) { book.unlocked = new List<string>(); changed = true; }
            var clean = book.unlocked.Where(IsPurchasable).Distinct().ToList();
            if (clean.Count != book.unlocked.Count) { book.unlocked = clean; changed = true; }
            if (book.unlockPurchases < book.unlocked.Count) { book.unlockPurchases = book.unlocked.Count; changed = true; }
            if (book.soulStones < 0) { book.soulStones = 0; changed = true; }
            return changed;
        }
    }
}
