using System;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 카스틸 숙련도 단계표 (2026-12-11, Docs/Characters/Castil_숙련도.md). 5단계 = 지금 게임 수치.
    /// 피해의 소수점은 반올림, .5는 올림 (Math.Round는 .5를 짝수 쪽으로 보내서 따로 셈). [밀도 증가] 장수는 이정표에서 늘어남 (대신 뽑기라 손패 장수는 그대로).
    /// </summary>
    public static class CastilProf
    {
        /// <summary>반올림, .5는 올림</summary>
        public static int Round(float v) => (int)Math.Floor(v + 0.5f + 0.0001f);

        // ───────── 패시브 [포신 예열] ─────────
        /// <summary>예열 피해 (한 단): 0단계 15% · 5단계 35% · 30단계 72.5%</summary>
        public static float PreheatPct(int lv) => Proficiency.Curve(lv, 0.35f, 0.05f);
        /// <summary>5단계 미만이면 예열은 기본 카드(장전 사격)에만 걸림</summary>
        public static bool PreheatAllCards(int lv) => lv >= 5;
        /// <summary>예열 문턱 (탄약 응집): 5, 30단계 3</summary>
        public static int PreheatThreshold(int lv) => lv >= 30 ? 3 : 5;
        /// <summary>예열 단 수: 30단계 전에는 문턱을 넘으면 1단, 30단계는 응집 ÷ 문턱 (상한 없음, 단마다 더함)</summary>
        public static int PreheatTiers(int lv, int overcharge)
        {
            int th = PreheatThreshold(lv);
            if (overcharge < th) return 0;
            return lv >= 30 ? overcharge / th : 1;
        }
        /// <summary>10단계: 아군이 필살기 · 리더 스킬을 쓰면 [밀도 증가] 1장</summary>
        public static int UltDensity(int lv) => lv >= 10 ? 1 : 0;
        /// <summary>15단계: 아군이 파생 카드가 아닌 카드를 쓸 때마다 [밀도 증가] 1장</summary>
        public static int CardDensity(int lv) => lv >= 15 ? 1 : 0;
        /// <summary>20단계: 아군의 파생 카드가 이만큼 소멸할 때마다 [밀도 증가] 1장 (0 = 없음)</summary>
        public static int ExhaustPerDensity(int lv) => lv >= 20 ? 2 : 0;
        /// <summary>25단계 두 번 쏘기: 코스트 2배를 낼 수 있으면 카스틸 카드 효과 2번, 리더 스킬은 언제나 2번</summary>
        public static bool DoubleFire(int lv) => lv >= 25;

        // ───────── 장전 사격 (기본 카드) ─────────
        /// <summary>피해 (배율 전): 강화 전 33 · 45 · 68 / 강화 후 48 · 60 · 94</summary>
        public static int LoadDamage(int lv, bool epi) => Round(Proficiency.Curve(lv, epi ? 60f : 45f, 3f, 0f, epi ? Proficiency.EpiPost : 1f));
        /// <summary>[밀도 증가]: 강화 전 2 · 4 · 6(15) · 8(20) / 강화 후 3 · 6 · 9 · 12</summary>
        public static int LoadDensity(int lv, bool epi)
        {
            int n = lv >= 20 ? 8 : lv >= 15 ? 6 : lv >= 5 ? 4 : 2;
            return epi ? n * 3 / 2 : n;
        }
        /// <summary>추가 사격 (피해의 100%): 10단계 1발 · 20단계 2발 / 강화 후 2 · 4발</summary>
        public static int LoadExtraShots(int lv, bool epi) => (lv >= 20 ? 2 : lv >= 10 ? 1 : 0) * (epi ? 2 : 1);
        /// <summary>25단계 연속 장전: 장전 사격 효과가 발동할 때마다 이번 전투의 모든 장전 사격 피해 +50 (강화 후 +75)</summary>
        public static int LoadStack(int lv, bool epi) => lv >= 25 ? (epi ? 75 : 50) : 0;
        /// <summary>30단계 자동 장전: [밀도 증가]가 이번 전투에서 이만큼 발동할 때마다 장전 사격을 손으로 (강화 후: 바로 발동)</summary>
        public static bool AutoLoad(int lv) => lv >= 30;
        public const int AutoLoadEvery = 20;

        // ───────── 화약 증량 (A안 화약고) ─────────
        /// <summary>다음 전탄 발사 피해 +: 강화 전 55% · 75% · 112.5% / 강화 후 80% · 100% · 156.25%</summary>
        public static float PowderBonus(int lv, bool epi) => Proficiency.Curve(lv, epi ? 1f : 0.75f, 0.05f, 0f, epi ? Proficiency.EpiPost : 1f);
        /// <summary>[밀도 증가]: 강화 전 3 · 6 · 8(15) / 강화 후 4 · 8 · 12</summary>
        public static int PowderDensity(int lv, bool epi) => epi ? (lv >= 15 ? 12 : lv >= 5 ? 8 : 4) : (lv >= 15 ? 8 : lv >= 5 ? 6 : 3);
        /// <summary>10단계 화약 배분: 화약 보너스가 걸려 있는 동안 장전 사격 · 약점 저격 피해 + 보너스의 이만큼</summary>
        public static float PowderShare(int lv) => lv >= 10 ? 0.5f : 0f;
        /// <summary>20단계 도화선: 화약 보너스가 걸려 있는 동안 [밀도 증가]가 발동할 때마다 보너스 + (강화 후 2배)</summary>
        public static float PowderFuse(int lv, bool epi) => lv >= 20 ? (epi ? 0.10f : 0.05f) : 0f;
        /// <summary>25단계 예비 장약: 전탄 발사가 보너스를 이만큼 남김</summary>
        public static float PowderKeep(int lv) => lv >= 25 ? 0.5f : 0f;
        /// <summary>30단계 최종 장약: 화약 보너스가 응집 배율에 더해지지 않고 최종 피해에 따로 곱해짐</summary>
        public static bool PowderFinal(int lv) => lv >= 30;

        // ───────── 약점 저격 ─────────
        /// <summary>기본 피해: 강화 전 30 · 50 · 88 / 강화 후 55 · 75 · 131</summary>
        public static int ShockBase(int lv, bool epi) => Round(Proficiency.Curve(lv, epi ? 75f : 50f, 5f, 0f, epi ? Proficiency.EpiPost : 1f));
        /// <summary>소멸한 파생 카드 1장당 추가 피해 (배수): 강화 전 5 · 6(10) · 7(20) / 강화 후 10 · 12 · 15</summary>
        public static int ShockPerExhaust(int lv, bool epi) => epi ? (lv >= 20 ? 15 : lv >= 10 ? 12 : 10) : (lv >= 20 ? 7 : lv >= 10 ? 6 : 5);
        /// <summary>감전 (초): 0~4단계 없음, 5단계부터 5 (강화 후 10). 상한 = 5단계 값</summary>
        public static float ShockSeconds(int lv, bool epi) => lv >= 5 ? (epi ? 10f : 5f) : 0f;
        /// <summary>[밀도 증가]: 강화 전 6 · 8(25) / 강화 후 8 · 12</summary>
        public static int ShockDensity(int lv, bool epi) => epi ? (lv >= 25 ? 12 : 8) : (lv >= 25 ? 8 : 6);
        /// <summary>15단계 되돌이: 약점을 찌르거나 감전된 적을 맞히면 2초 뒤 손으로 (드로우 취급). 돌아온 카드는 손에 있는 동안 감전 없음</summary>
        public static bool ShockReturn(int lv) => lv >= 15;
        public const float ShockReturnDelay = 2f;
        /// <summary>강화 후: 되돌이로 돌아온 카드의 피해 배율</summary>
        public static float ShockReturnMul(bool epi) => epi ? 2f : 1f;
        /// <summary>30단계: 이 카드가 뽑혀 손에 들어올 때 체력이 가장 적은 적에게 감전 (5초 · 강화 후 10초)</summary>
        public static float ShockOnDraw(int lv, bool epi) => lv >= 30 ? (epi ? 10f : 5f) : 0f;

        // ───────── 필살기 전탄 발사 (리더 스킬 · 덱의 카드 공통) ─────────
        /// <summary>기본 피해: 140 · 200 · 313</summary>
        public static int CannonBase(int lv) => Round(Proficiency.Curve(lv, 200f, 15f));
        /// <summary>응집 1당 피해: 35% · 10단계 50% · 20단계 70%</summary>
        public static float CannonPerOvercharge(int lv) => lv >= 20 ? 0.70f : lv >= 10 ? 0.50f : 0.35f;
        /// <summary>5단계부터 모든 적 (0~4단계는 지금 대상 1명)</summary>
        public static bool CannonAllEnemies(int lv) => lv >= 5;
        /// <summary>15단계 탄피: 소모한 응집 1당 다음 전탄 발사 피해 + (다음 1번, 소수점 올림)</summary>
        public static float CannonCasing(int lv) => lv >= 15 ? 0.01f : 0f;
        /// <summary>25단계 재장전: 소모한 응집의 이만큼(올림) [밀도 증가]를 뽑을 패에</summary>
        public static float CannonReload(int lv) => lv >= 25 ? 0.5f : 0f;
        /// <summary>30단계 초과 피해 이월</summary>
        public static bool CannonOverkill(int lv) => lv >= 30;

        // ───────── 파생 카드 [밀도 증가] · 탄약 응집 ─────────
        /// <summary>10단계 관통탄: 터질 때마다 이 시간만큼 카스틸의 피해가 적의 피해 타입 내성을 받지 않음 (남아 있으면 연장)</summary>
        public static float PierceSeconds(int lv) => lv >= 10 ? 3f : 0f;
        /// <summary>15단계 포신 각인: 터질 때마다 이번 전투의 전탄 발사 기본 피해 +1</summary>
        public static int BarrelEngrave(int lv) => lv >= 15 ? 1 : 0;
        /// <summary>20단계 조준경: 터질 때마다 체력이 가장 적은 적에게 표식. 표식이 붙은 적은 카스틸의 피해를 이만큼 더 받음 (약점 판정 아님)</summary>
        public static float ScopeMul(int lv) => lv >= 20 ? 1.3f : 1f;
        /// <summary>25단계 탄피 각인: 터질 때마다 이번 전투의 카스틸 모든 카드 피해 +1</summary>
        public static int CaseEngrave(int lv) => lv >= 25 ? 1 : 0;
        /// <summary>터질 때 오르는 응집: 1, 30단계 연쇄 응집 = 지금 응집의 10% (올림, 최소 2)</summary>
        public static int DensityGain(int lv, int overcharge) =>
            lv >= 30 ? Math.Max(2, (int)Math.Ceiling(overcharge * 0.1 - 0.0001)) : 1;

        public static string Pct(float v) => (v * 100f).ToString("0.##") + "%";
    }
}
