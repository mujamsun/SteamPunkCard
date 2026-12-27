using System;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 콜스틴 숙련도 단계표 (2026-12-27 사용자 확정, Docs/Characters/Colstin_숙련도.md).
    /// 다른 전투원과 달리 5단계가 예전 수치와 다름: 드로우마다 관통 3 → 5, 파생 카드 "한 번 더"는 10단계부터, 진공관에 색마다 부가 효과.
    /// 전투 안의 상태와 발동 시점은 BattleColstin.cs
    /// </summary>
    public static class ColstinProf
    {
        /// <summary>6단계부터 lv까지 5의 배수가 아닌 단계의 수 (9단계 4 · 14단계 8 · 30단계 20)</summary>
        static int PostCount(int lv) => lv <= 5 ? 0 : lv - lv / 5 - 4;
        static float Post(int lv, float s, bool epi = false) => lv <= 5 ? 0f : s * (epi ? Proficiency.EpiPost : 1f) * Proficiency.PostSteps(lv);

        // ───────── 패시브 [방전 회로] ─────────
        /// <summary>카드를 1장 뽑을 때마다 무작위 적에게 관통 피해: 0단계 1, 5의 배수가 아닌 단계마다 +1 (5단계 5 · 30단계 25)</summary>
        public static int Discharge(int lv) => 1 + lv - lv / 5;
        /// <summary>콜스틴의 카드(파생 카드 제외) · 리더 스킬로 뽑을 때 넣는 [진공관]: 5단계 1 · 20단계 2</summary>
        public static int CircuitTubes(int lv) => lv >= 20 ? 2 : lv >= 5 ? 1 : 0;
        /// <summary>그때 쓰는 코스트 (모자라면 무료): 5단계 1 · 20단계 2</summary>
        public static int CircuitCost(int lv) => CircuitTubes(lv);
        /// <summary>콜스틴의 카드 효과로 뽑은 파생 카드의 효과를 처리하는 횟수: 10단계 2 · 25단계 3 (대신 드로우는 늘 1번)</summary>
        public static int DerivativeTimes(int lv) => lv >= 25 ? 3 : lv >= 10 ? 2 : 1;
        /// <summary>15단계: 콜스틴의 파생 카드 효과로 이만큼 뽑을 때마다 [진공관] 1장 (0 = 없음)</summary>
        public static int DerivativeDrawsPerTube(int lv) => lv >= 15 ? 5 : 0;
        /// <summary>30단계 전 대역: 자연 드로우 · 다른 아군의 드로우로 뽑은 카드도 코스트 1을 쓰고 [진공관] 1장</summary>
        public static bool FullBand(int lv) => lv >= 30;

        // ───────── [진공관] 기본 효과 (0~4단계는 5단계의 0.2배) ─────────
        public static int TubeRed(int lv) => lv < 5 ? 4 : 20 + 2 * PostCount(lv);
        public static int TubeBlue(int lv) => lv < 5 ? 2 : 10 + PostCount(lv);
        /// <summary>6~19단계 한 칸 1.25, 21단계부터 1. 소수점 올림</summary>
        public static int TubeGreen(int lv)
        {
            if (lv < 5) return 5;
            int n = PostCount(lv);
            return (int)Math.Ceiling(25f + 1.25f * Math.Min(n, 12) + Math.Max(0, n - 12) - 0.0001f);
        }
        public static float TubeYellow(int lv) => lv < 5 ? 0.3f : 1.5f + Post(lv, 0.15f);
        public static float TubePurpleSeconds(int lv) => lv < 5 ? 1f : BattleConfig.StatusDuration;
        /// <summary>보라 진공관의 추가 관통 피해 = 단계 - 5 (이정표 단계에서도 오름)</summary>
        public static int TubePurplePierce(int lv) => Math.Max(0, lv - 5);

        // ───────── [진공관] 부가 효과 (5단계부터, 5의 배수마다) ─────────
        static readonly float[] BoostTier = { 0f, 0.1f, 0.2f, 0.3f, 0.4f, 0.5f };
        static float Boost(int lv, float at30) => lv >= 30 ? at30 : BoostTier[Math.Max(0, lv) / 5];
        /// <summary>빨강: 다음에 쓰는 빨강 카드의 피해 + (누적은 더하기)</summary>
        public static float RedBoost(int lv) => Boost(lv, 1f);
        /// <summary>파랑: 다음에 아군이 받는 피해 배율 (누적은 곱하기)</summary>
        public static float BlueMul(int lv) => 1f - Boost(lv, 0.75f);
        /// <summary>초록: 회복하는 아군 수 (15단계부터 모두 = int.MaxValue)</summary>
        public static int GreenTargets(int lv) => lv >= 15 ? int.MaxValue : lv >= 10 ? 3 : lv >= 5 ? 2 : 1;
        /// <summary>초록: 다음에 아군이 받는 회복량 + (누적은 더하기)</summary>
        public static float GreenBoost(int lv) => lv >= 30 ? 0.4f : lv >= 25 ? 0.2f : lv >= 20 ? 0.1f : 0f;
        /// <summary>노랑: 다음에 쓰는 카드의 코스트 배율 (누적은 곱하기, 소수 그대로)</summary>
        public static float YellowMul(int lv) => 1f - Boost(lv, 0.75f);
        /// <summary>보라: 건 상태이상이 남아 있는 동안 받는 피해 + (진공관 1장당 1중첩, 중첩은 곱하기)</summary>
        public static float PurpleVuln(int lv) => Boost(lv, 0.75f);
        /// <summary>보라 30단계: 그 상태이상의 약점을 찌른 피해면 더</summary>
        public static float PurpleWeakBonus(int lv) => lv >= 30 ? 1f : 0f;

        // ───────── 신호 교신 ─────────
        public static int SignalCost(int lv) => lv < 5 ? 1 : 0;
        /// <summary>1~4단계: 쓸 때 코스트 회복 (4단계 0.8). 5단계부터는 0코스트라 없음</summary>
        public static float SignalRefund(int lv) => lv < 5 ? 0.2f * lv : 0f;
        /// <summary>이 카드로 뽑을 때 방전 회로 피해 +: 9단계 4 · 30단계 15 (강화 후 6 · 22.5)</summary>
        public static float SignalDischarge(int lv, bool epi) => Post(lv, 2f, epi);
        /// <summary>직송: 이 카드로 넣는 진공관을 뽑을 패 맨 위에. 10단계 1장 · 20단계 전부</summary>
        public static int SignalDirect(int lv) => lv >= 20 ? int.MaxValue : lv >= 10 ? 1 : 0;
        /// <summary>이중 회선 (강화 후 20단계): 직송한 진공관은 무작위 다른 색의 효과도 냄</summary>
        public static bool SignalDual(int lv, bool epi) => epi && lv >= 20;
        /// <summary>광역 송출 (15단계): 방전 회로 피해가 모든 적에게</summary>
        public static bool SignalAll(int lv) => lv >= 15;
        /// <summary>광역 송출 25단계: 상태이상에 걸린 적에게 배율 (강화 전 2 · 강화 후 3)</summary>
        public static float SignalSickMul(int lv, bool epi) => lv >= 25 ? (epi ? 3f : 2f) : 1f;
        /// <summary>무한 교신 (30단계): 쓰면 뽑을 패 맨 아래로</summary>
        public static bool SignalLoops(int lv) => lv >= 30;
        /// <summary>강화 후 30단계: 뽑은 카드를 맨 위에 넣을 때 그 카드의 코스트 - (쓸 때까지)</summary>
        public static int SignalReturnCut(int lv) => lv >= 30 ? 1 : 0;

        // ───────── 전파 증폭 ─────────
        /// <summary>증폭이 남는 시간: 0단계 4초 · 4단계 8초 · 5단계부터 쓸 때까지 (0 = 제한 없음)</summary>
        public static float AmpSeconds(int lv) => lv < 5 ? 4f + lv : 0f;
        /// <summary>증폭이 쓰일 때 코스트 회복: 9단계 0.2 · 30단계 0.75 (강화 후 0.3 · 1.125)</summary>
        public static float AmpRefund(int lv, bool epi) => Post(lv, 0.1f, epi);
        /// <summary>쓸 때 넣는 무작위 색 [진공관]: 강화 전 10단계 1 · 20단계 2 / 강화 후 0단계 1 · 10단계 2 · 20단계 3</summary>
        public static int AmpTubes(int lv, bool epi) => (epi ? 1 : 0) + (lv >= 20 ? 2 : lv >= 10 ? 1 : 0);
        /// <summary>축전: 증폭을 건 뒤 아군이 손에서 쓴 카드 1장당 방전 회로 피해 +. 15단계 2 · 25단계 4 (강화 후 3 · 6)</summary>
        public static int AmpCharge(int lv, bool epi) => lv >= 25 ? (epi ? 6 : 4) : lv >= 15 ? (epi ? 3 : 2) : 0;
        /// <summary>30단계 더블 · 트리플: 증폭이 붙은 카드로 뽑은 카드는 방전 회로를 이만큼 일으킴 (강화 전 2 · 강화 후 3)</summary>
        public static int AmpRepeat(int lv, bool epi) => lv >= 30 ? (epi ? 3 : 2) : 1;

        // ───────── 대량 발주 ─────────
        public static int OrderCost(int lv) => lv >= 4 ? 5 : lv >= 2 ? 6 : 7;
        /// <summary>쓰면 다음 자연 드로우까지 남은 시간이 이만큼 줄어듦: 9단계 16% · 30단계 60% (강화 후 24% · 90%)</summary>
        public static float OrderDrawCut(int lv, bool epi) => Post(lv, 0.08f, epi);
        /// <summary>복제 발주: 복사하는 카드 수 (10단계 1 · 20단계 뽑은 카드 모두 = int.MaxValue)</summary>
        public static int OrderCopyKinds(int lv) => lv >= 20 ? int.MaxValue : lv >= 10 ? 1 : 0;
        /// <summary>15단계: 무작위 대신 가장 비싼 카드를 복사</summary>
        public static bool OrderCopiesDearest(int lv) => lv >= 15;
        /// <summary>카드마다 [복사본] 장수: 25단계 대량 인쇄 2 (강화 후 3)</summary>
        public static int OrderCopiesEach(int lv, bool epi) => lv >= 25 ? (epi ? 3 : 2) : 1;
        /// <summary>강화 후 [복사본]의 코스트 -: 10단계 1 · 20단계 2</summary>
        public static int OrderCopyCut(int lv, bool epi) => !epi ? 0 : lv >= 20 ? 2 : lv >= 10 ? 1 : 0;
        /// <summary>상시 발주 (30단계): 쓰면 손패로 돌아옴 (할인은 초기화)</summary>
        public static bool OrderStays(int lv) => lv >= 30;
        /// <summary>마이너스 발주 (강화 후 30단계): 할인이 0 아래로도 내려가고, 그만큼 쓸 때 코스트 회복</summary>
        public static bool OrderNegative(int lv, bool epi) => epi && lv >= 30;

        // ───────── 필살기 우회 통신 (리더 스킬 · 덱의 카드 공통) ─────────
        /// <summary>되돌릴 때 원래 코스트에 더하는 값: 0단계 -2 · 5단계 0 · 30단계 +3.75</summary>
        public static float BypassReturn(int lv) => Proficiency.Curve(lv, 0f, 0.5f);
        /// <summary>즉시 송신: 이번에 넣는 진공관 중 덱 대신 바로 발동하는 장수. 10단계 1 · 20단계 3</summary>
        public static int BypassInstant(int lv) => lv >= 20 ? 3 : lv >= 10 ? 1 : 0;
        /// <summary>전면 송신 (30단계): 모두 바로 발동하고 덱에도 그대로 들어감</summary>
        public static bool BypassAll(int lv) => lv >= 30;
        /// <summary>전파 방해: 이번에 뽑은 카드 1장마다 무작위 적의 행동 게이지 -. 15단계 5% · 25단계 10%</summary>
        public static float BypassJam(int lv) => lv >= 25 ? 0.1f : lv >= 15 ? 0.05f : 0f;

        // ───────── 문구 ─────────
        public static string N(float v) => v.ToString("0.###");
        public static string Pct(float v) => (v * 100f).ToString("0.#") + "%";
    }
}
