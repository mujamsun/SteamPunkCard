using System;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 로제타 숙련도 단계표 (2026-12-09, Docs/Characters/Rosetta_숙련도.md). 5단계 = 지금 게임 수치.
    /// 0~4단계에는 [최신 기관]이 없음 (패시브 · 카드 모두 넣지 않음). 지속 시간은 5단계 값이 상한.
    /// </summary>
    public static class RosettaProf
    {
        // ───────── 패시브 [증기 저장 탱크] (사용자 작성) ─────────
        /// <summary>자연 드로우 · 자연 코스트 회복 속도 보너스: 0단계 10% · 5단계 30% · 30단계 45%</summary>
        public static float PassiveSpeed(int lv) => Proficiency.Curve(lv, 0.30f, 0.02f, 0.12f);
        /// <summary>로제타의 카드를 쓸 때 코스트 회복: 0단계 0.2 · 5단계 1 · 30단계 2.5</summary>
        public static float PassiveCost(int lv) => Proficiency.Curve(lv, 1f, 0.2f);
        /// <summary>로제타의 카드를 쓸 때 덱에 넣는 [최신 기관]: 0~4 = 0 · 5 = 1 · 10 = 2 · 15 = 3 · 20 = 4 · 25 이상 = 5</summary>
        public static int PassiveEngines(int lv) => lv < 5 ? 0 : Math.Min(5, lv / 5);
        /// <summary>30단계 한계 돌파: 코스트가 한도를 넘어도 회복</summary>
        public static bool NoCostLimit(int lv) => lv >= 30;

        // ───────── 압력 조절 ─────────
        /// <summary>이 카드의 효과로 뽑은 카드: 5단계부터 코스트 0, 그 전에는 코스트 -1</summary>
        public static bool TuneMakesFree(int lv) => lv >= 5;
        /// <summary>뽑은 카드가 이미 0코스트면 코스트 회복: 0단계 0.2 · 5단계 1 · 30단계 2.5 (강화 후 3.25)</summary>
        public static float TuneRefund(int lv, bool epi) => Proficiency.Curve(lv, 1f, 0.2f, 0f, epi ? Proficiency.EpiPost : 1f);
        /// <summary>손패의 다른 카드 코스트 감소 장수: 10 = 1 · 15 = 2 · 20 = 3 · 25 이상 = 손패 전부 (int.MaxValue)</summary>
        public static int TuneHandCount(int lv) => lv >= 25 ? int.MaxValue : lv >= 20 ? 3 : lv >= 15 ? 2 : lv >= 10 ? 1 : 0;
        /// <summary>손패 코스트 감소 폭: 강화 전 1 · 강화 후 2 (같은 장수)</summary>
        public static int TuneHandCut(bool epi) => epi ? 2 : 1;
        /// <summary>30단계: 압력 조절로 0코스트가 된 카드를 쓰면 코스트 회복</summary>
        public static float TuneFreePlayRefund(int lv, bool epi) => lv >= 30 ? (epi ? 1.5f : 1f) : 0f;
        public static int TuneEngines(int lv, bool epi) => epi && lv >= 5 ? 1 : 0;

        // ───────── 밸브 개방 ─────────
        /// <summary>코스트 회복: 강화 전 0단계 1.2 · 5단계 2 · 30단계 3.5 / 강화 후 2.2 · 3 · 5.25</summary>
        public static float ValveCost(int lv, bool epi) => epi ? Proficiency.Curve(lv, 3f, 0.2f, 0f, Proficiency.EpiPost) : Proficiency.Curve(lv, 2f, 0.2f);
        /// <summary>[최신 기관]: 강화 전 10단계 1 · 20단계 2 / 강화 후 5단계 1 · 10단계 2 · 20단계 3</summary>
        public static int ValveEngines(int lv, bool epi)
        {
            if (lv < 5) return 0;
            int n = epi ? 1 : 0;
            if (lv >= 10) n++;
            if (lv >= 20) n++;
            return n;
        }
        /// <summary>과압 배출: 쓸 때 리더 스킬 대기시간 감소. 15단계 0.5초 (강화 후 0.75) · 25단계 1초 (1.5)</summary>
        public static float ValveLeaderCut(int lv, bool epi) => (lv >= 25 ? 1f : lv >= 15 ? 0.5f : 0f) * (epi ? 1.5f : 1f);
        /// <summary>30단계: 쓰고 나서 이 시간 동안 자연 코스트 회복 2배 (강화 전 3초 · 강화 후 5초)</summary>
        public static float ValveSurgeSeconds(int lv, bool epi) => lv >= 30 ? (epi ? 5f : 3f) : 0f;

        // ───────── 기관 최신화 ─────────
        /// <summary>지속 시간 (= 상한): 강화 전 0단계 6초 → 5단계 10초 / 강화 후 11초 → 15초. 5단계 뒤로는 그대로</summary>
        public static float UpdateSeconds(int lv, bool epi) => Proficiency.Curve(lv, epi ? 15f : 10f, 1f, 0f, 0f);
        /// <summary>파생 카드 1장이 소멸할 때 코스트 회복: 강화 전 0.03 · 0.05 · 0.0875 / 강화 후 0.06 · 0.1 · 0.2125</summary>
        public static float UpdateGain(int lv, bool epi) => epi ? Proficiency.Curve(lv, 0.1f, 0.01f, 0f, Proficiency.EpiPost) : Proficiency.Curve(lv, 0.05f, 0.005f);
        /// <summary>켜질 때 [최신 기관]: 강화 전 10단계 1 · 20단계 2 / 강화 후 5단계 1 · 10단계 2 · 20단계 3</summary>
        public static int UpdateEngines(int lv, bool epi) => ValveEngines(lv, epi);
        /// <summary>15단계 과급: 지속 중 [최신 기관]의 발동 코스트 회복 배율 (강화 전 1.5 · 강화 후 2)</summary>
        public static float UpdateEngineMul(int lv, bool epi) => lv >= 15 ? (epi ? 2f : 1.5f) : 1f;
        /// <summary>25단계: 지속 중 파생 카드 1장 소멸마다 리더 대기시간 감소 (강화 전 0.025초 · 강화 후 0.05초)</summary>
        public static float UpdateLeaderCut(int lv, bool epi) => lv >= 25 ? (epi ? 0.05f : 0.025f) : 0f;
        /// <summary>30단계 전면 최신화: 지속 중 파생 카드가 소멸하면 그 카드 효과만 한 번 더 (특성은 안 터짐)</summary>
        public static bool FullUpdate(int lv) => lv >= 30;

        // ───────── 필살기 오버클럭 증기관 (리더 스킬 · 덱의 카드 공통) ─────────
        /// <summary>어떤 경우에도 남은 시간이 넘지 않는 값</summary>
        public const float OverclockHardCap = 15f;
        /// <summary>지속 시간 (= 상한): 0단계 11초 → 5단계 15초</summary>
        public static float OverclockSeconds(int lv) => Math.Min(OverclockHardCap, Proficiency.Curve(lv, 15f, 1f, 0f, 0f));
        /// <summary>지속 중 모든 카드 코스트 감소 (효과 확장은 Battle에서 +1): 1, 15단계부터 코스트 3 이상 2, 25단계부터 모두 2 · 코스트 3 이상 3</summary>
        public static int OverclockCut(int lv, int baseCost)
        {
            int cut = lv >= 25 ? 2 : 1;
            if (lv >= 15 && baseCost >= 3) cut++;
            return cut;
        }
        /// <summary>지속 중 자연 코스트 회복 보너스: 5단계까지 0 · 9단계 8% · 30단계 30%</summary>
        public static float OverclockRegen(int lv) => lv <= 5 ? 0f : 0.04f * Proficiency.PostSteps(lv);
        /// <summary>켜질 때 [최신 기관]: 10단계 1 · 20단계 2</summary>
        public static int OverclockEngines(int lv) => lv >= 20 ? 2 : lv >= 10 ? 1 : 0;
        /// <summary>30단계: 0 아래로 깎인 코스트만큼 쓸 때 회복</summary>
        public static bool OverclockNegativeCost(int lv) => lv >= 30;

        // ───────── 파생 카드 [최신 기관] ─────────
        /// <summary>뽑혀서 발동할 때 코스트 회복: 5단계 0.1 · 30단계 0.25 (5단계 전에는 생기지 않지만, 생기면 0.1)</summary>
        public static float EngineCost(int lv) => lv < 5 ? 0.1f : Proficiency.Curve(lv, 0.1f, 0.02f);
        /// <summary>10단계 우선 투입: 덱에 들어갈 때 뽑을 패 위쪽 절반 안에</summary>
        public static bool EnginePriority(int lv) => lv >= 10;
        /// <summary>15단계 증기 피스톤: 발동할 때 로제타가 아닌 무작위 아군 1명의 다음 카드 (피해 · 보호막 · 회복이 있는 카드) +5%. 쌓이고 상한 없음</summary>
        public static float EnginePiston(int lv) => lv >= 15 ? 0.05f : 0f;
        /// <summary>20단계 순환: 소멸할 때 이 확률로 뽑을 패 맨 아래로 (한 장은 한 번만)</summary>
        public static float EngineReturnChance(int lv) => lv >= 20 ? 0.2f : 0f;
        /// <summary>25단계 고철 소각: 발동할 때 손패의 고철 더미 · 저주 1장을 없앰 (고철 더미 먼저)</summary>
        public static bool EngineBurnJunk(int lv) => lv >= 25;
        /// <summary>30단계 직결: 손패가 가득 차 자연 드로우가 멈춰 있어도, 뽑을 패 맨 위가 [최신 기관]이면 자연 드로우가 돌아 뽑혀서 발동</summary>
        public static bool EngineDirect(int lv) => lv >= 30;

        public static string N(float v) => v.ToString("0.###");
    }
}
