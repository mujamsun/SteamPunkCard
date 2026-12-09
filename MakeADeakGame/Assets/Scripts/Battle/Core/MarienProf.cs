using System;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 마리엔 숙련도 단계표 (2026-12-09, Docs/Characters/Marien_숙련도.md). 5단계 = 지금 게임 수치.
    /// 시그니처(5단계): 치유증폭이 보호막에도 걸림. 회복 · 보호막의 소수점은 올림. 지속 시간은 5단계 값이 상한 (늘리는 것은 스필디 기간 갱신뿐).
    /// </summary>
    public static class MarienProf
    {
        static int Up(float v) => (int)Math.Ceiling(v - 0.0001f);

        /// <summary>5단계 뒤 이정표가 아닌 단계 수 (6~lv). 30단계 = 20. 응급 처치처럼 칸 크기가 끝까지 같은 수치에 씀</summary>
        static int FlatSteps(int lv)
        {
            int n = 0;
            for (int k = 6; k <= Math.Min(lv, Proficiency.MaxLevel); k++) if (!Proficiency.IsMilestone(k)) n++;
            return n;
        }

        // ───────── 패시브 [증기식 치유증폭] ─────────
        /// <summary>증폭률: 0단계 15% · 5단계 25% · 30단계 43.75%</summary>
        public static float Amp(int lv) => Proficiency.Curve(lv, 0.25f, 0.025f);
        /// <summary>시그니처: 5단계부터 보호막에도 증폭</summary>
        public static bool AmpShields(int lv) => lv >= 5;
        /// <summary>마리엔의 카드를 손에서 쓸 때마다 생성하는 [구급 캡슐]: 10단계 1장 · 20단계 2장</summary>
        public static int PassiveCapsules(int lv) => lv >= 20 ? 2 : lv >= 10 ? 1 : 0;
        /// <summary>위급 증폭: 이 체력 비율 미만인 아군은 증폭률 2배. 15단계 30% · 25단계 50%</summary>
        public static float CriticalBelow(int lv) => lv >= 25 ? 0.5f : lv >= 15 ? 0.3f : 0f;
        /// <summary>30단계 생명 증폭: 넘친 회복의 이만큼(올림) 그 전투 동안 최대 체력 증가</summary>
        public static float LifeBoost(int lv) => lv >= 30 ? 0.25f : 0f;

        // ───────── 응급 준비 ─────────
        /// <summary>넣는 캡슐: 강화 전 0단계 2 → 5단계 4 / 강화 후 4 → 6 (칸마다 +0.5 내림). 6단계부터 그대로</summary>
        public static int AidCapsules(int lv, bool epi)
        {
            int at5 = epi ? 6 : 4;
            if (lv >= 5) return at5;
            return (int)Math.Floor(at5 - 0.5f * (4 - Math.Max(0, lv)) + 0.0001f);
        }
        /// <summary>응급 처치: 다음 회복 1번 +N (쌓임). 6단계부터 칸마다 +3 (강화 후 +5), 끝까지 같은 크기 → 30단계 60 / 100</summary>
        public static int AidBonus(int lv, bool epi) => FlatSteps(lv) * (epi ? 5 : 3);
        /// <summary>처치 준비: 치유증폭 +%p. 10 · 15 · 20 · 25단계 10 · 20 · 30 · 40%p (강화 후 1.5배)</summary>
        public static float PrepAmp(int lv, bool epi) => (lv >= 25 ? 0.4f : lv >= 20 ? 0.3f : lv >= 15 ? 0.2f : lv >= 10 ? 0.1f : 0f) * (epi ? 1.5f : 1f);
        public const float PrepSeconds = 5f;
        /// <summary>30단계: 이 카드로 넣은 캡슐은 발동한 뒤 뽑을 패 맨 아래로 1번 돌아감</summary>
        public static bool AidReturn(int lv) => lv >= 30;
        /// <summary>30단계 강화 후: 돌아갈 때 보호막이 가장 적은 아군 보호막</summary>
        public static int AidReturnShield(int lv, bool epi) => lv >= 30 && epi ? 10 : 0;

        // ───────── 방열 커튼 ─────────
        /// <summary>모든 아군 보호막 (올림): 강화 전 20 · 30 · 49 / 강화 후 30 · 40 · 69</summary>
        public static int CurtainShield(int lv, bool epi) => Up(Proficiency.Curve(lv, epi ? 40f : 30f, 2.5f, 0f, epi ? Proficiency.EpiPost : 1f));
        /// <summary>열 차단: 모든 아군 받는 피해 감소. 10 · 15 · 20 · 25단계 10 · 15 · 20 · 25% (강화 후 1.5배)</summary>
        public static float HeatCut(int lv, bool epi) => (lv >= 25 ? 0.25f : lv >= 20 ? 0.2f : lv >= 15 ? 0.15f : lv >= 10 ? 0.1f : 0f) * (epi ? 1.5f : 1f);
        public const float HeatSeconds = 3f;
        /// <summary>30단계: 커튼 보호막이 다음 전투로 이어짐</summary>
        public static bool CurtainCarry(int lv) => lv >= 30;

        // ───────── 방호 강화 ─────────
        /// <summary>지속 시간 (= 상한): 강화 전 6초 → 10초 / 강화 후 11초 → 15초</summary>
        public static float GuardSeconds(int lv, bool epi) => Proficiency.Curve(lv, epi ? 15f : 10f, 1f, 0f, 0f);
        /// <summary>소멸 1번마다 모든 아군 보호막 (올림): 강화 전 6 · 10 · 18 / 강화 후 11 · 15 · 27</summary>
        public static int GuardShield(int lv, bool epi) => Up(Proficiency.Curve(lv, epi ? 15f : 10f, 1f, 0f, epi ? Proficiency.EpiPost : 1f));
        /// <summary>소멸마다 체력 비율이 가장 낮은 아군 회복: 10단계 5 (강화 후 8) · 20단계 10 (15)</summary>
        public static int GuardHeal(int lv, bool epi) => lv >= 20 ? (epi ? 15 : 10) : lv >= 10 ? (epi ? 8 : 5) : 0;
        /// <summary>가장 다친 아군이 받는 보호막 배율: 15단계 1.5 (강화 후 1.75) · 25단계 2 (2.5)</summary>
        public static float GuardFocus(int lv, bool epi) => lv >= 25 ? (epi ? 2.5f : 2f) : lv >= 15 ? (epi ? 1.75f : 1.5f) : 1f;
        /// <summary>30단계: 지속 중 아군이 카드를 손에서 쓸 때마다 소멸 1번으로 셈 (방호 강화 효과에만)</summary>
        public static bool GuardCountsCards(int lv) => lv >= 30;
        /// <summary>30단계 강화 후: 파생 카드 소멸은 2번으로 셈 (방호 강화 효과에만)</summary>
        public static int GuardPerExhaust(int lv, bool epi) => lv >= 30 && epi ? 2 : 1;

        // ───────── 필살기 긴급 의료보급 (리더 스킬 · 덱의 카드 공통) ─────────
        /// <summary>캡슐이 없을 때 모든 아군 회복 (올림): 20 · 30 · 49</summary>
        public static int KitHeal(int lv) => Up(Proficiency.Curve(lv, 30f, 2.5f));
        /// <summary>캡슐이 없을 때 모든 아군 보호막 (올림): 10 · 15 · 25</summary>
        public static int KitShield(int lv) => Up(Proficiency.Curve(lv, 15f, 1.25f));
        /// <summary>가져온 캡슐 1장마다 모든 아군 보호막: 10단계 3 · 20단계 6</summary>
        public static int KitPerCapsuleShield(int lv) => lv >= 20 ? 6 : lv >= 10 ? 3 : 0;
        /// <summary>가져온 캡슐의 회복 · 보호막 배율: 15단계 1.5 · 25단계 2</summary>
        public static float KitCapsuleMul(int lv) => lv >= 25 ? 2f : lv >= 15 ? 1.5f : 1f;
        /// <summary>30단계: 쓰러진 아군을 모두 최대 체력의 이만큼(올림)으로 일으킴 (명수 · 횟수 제한 없음)</summary>
        public static float KitRevive(int lv) => lv >= 30 ? 0.25f : 0f;

        // ───────── 파생 카드 [구급 캡슐] ─────────
        /// <summary>회복 (올림): 25 · 35 · 54</summary>
        public static int CapsuleHeal(int lv) => Up(Proficiency.Curve(lv, 35f, 2.5f));
        /// <summary>모두 가득일 때 보호막 (올림): 15 · 25 · 44</summary>
        public static int CapsuleShield(int lv) => Up(Proficiency.Curve(lv, 25f, 2.5f));
        /// <summary>증기 연막: 캡슐이 터질 때 다음에 행동할 적의 행동 게이지 감소. 10단계 1% · 20단계 2% (아멜칸토는 게이지 보호로 막힘)</summary>
        public static float Smoke(int lv) => lv >= 20 ? 0.02f : lv >= 10 ? 0.01f : 0f;
        /// <summary>2명 처치: 두 번째 대상이 받는 비율. 15단계 50% · 25단계 100%</summary>
        public static float SecondTarget(int lv) => lv >= 25 ? 1f : lv >= 15 ? 0.5f : 0f;
        /// <summary>30단계 비상 개봉: 승리로 끝난 전투에서 뽑을 패에 남은 캡슐이 모두 발동</summary>
        public static bool EmergencyOpen(int lv) => lv >= 30;

        public static string Pct(float v) => (v * 100f).ToString("0.##") + "%";
    }
}
