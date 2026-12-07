using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 영혼석 · 전투원 해금 확인용 메뉴 (2026-12-01). 저장 데이터(PlayerPrefs)를 직접 고침.
    /// 플레이 중에 눌렀다면 메인 메뉴 화면을 한 번 옮겨야(뒤로 갔다 오기) 바뀐 값이 보임
    /// </summary>
    public static class SoulUnlockMenu
    {
        const string Root = "SteamPunkCard/영혼석 (디버그)/";

        [MenuItem(Root + "영혼석 +1")]
        static void AddOne() => Add(1);

        [MenuItem(Root + "영혼석 +4")]
        static void AddFour() => Add(4);

        [MenuItem(Root + "영혼석 0개로")]
        static void ClearStones()
        {
            var book = SaveStore.Load();
            book.soulStones = 0;
            SaveStore.Save(book);
            Report(book, "영혼석을 0개로 했습니다");
        }

        [MenuItem(Root + "해금 초기화 (영혼석은 그대로)")]
        static void ResetUnlocks()
        {
            var book = SaveStore.Load();
            book.unlocked.Clear();
            book.unlockPurchases = 0;
            SaveStore.Save(book);
            Report(book, "해금을 초기화했습니다");
        }

        [MenuItem(Root + "상태 출력")]
        static void Print() => Report(SaveStore.Load(), "지금 상태");

        static void Add(int n)
        {
            var book = SaveStore.Load();
            book.soulStones += n;
            SaveStore.Save(book);
            Report(book, $"영혼석 +{n}");
        }

        static void Report(SaveBook book, string what)
        {
            string names = book.unlocked.Count == 0 ? "없음" : string.Join(" · ", book.unlocked.Select(id => CardLibrary.Character(id)?.Name ?? id));
            string locked = string.Join(" · ", SoulUnlock.LockedIds(book).Select(id => CardLibrary.Character(id)?.Name ?? id));
            Debug.Log($"[영혼석] {what} → 영혼석 {book.soulStones}개 · 해금 {book.unlockPurchases}번 ({names}) · 다음 해금 {SoulUnlock.NextCost(book)}개 · 잠긴 전투원: {(locked.Length == 0 ? "없음" : locked)}");
        }
    }
}
