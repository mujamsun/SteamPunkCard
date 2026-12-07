using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle
{
    /// <summary>장비를 누구에게 주면 좋은지 고를 때 쓰는 분류</summary>
    public enum EquipRole { Attack, Defense, Support, Engine }

    /// <summary>
    /// 장비 (기획 문서 3-2: 부위 무관 3칸). 여정 중 정예 전투 · 이벤트 · 정비소에서 얻어 전투원 1명에게 장착.
    /// 체력과 착용자 효과는 그 전투원에게만, 파티 효과는 착용자가 전투에 살아 있는 동안 파티 전체에 적용.
    /// 수치가 0인 칸은 그 효과가 없는 것. 효과를 실제로 적용하는 곳은 Battle.cs의 "장비" 표시가 붙은 줄들
    /// </summary>
    public class EquipDef
    {
        public string Id;
        public string Name;
        public string Desc;
        /// <summary>지도 화면의 장비 칸처럼 좁은 곳에 쓰는 짧은 설명</summary>
        public string Short;
        public EquipRole Role;

        // ── 착용자 ──
        public int Hp;                  // 최대 체력 +
        public float DamagePct;         // 착용자의 카드가 주는 피해 +
        public float WeakDamagePct;     // 약점 상태의 적에게 주는 피해 + (약점 배율과 곱해짐)
        public float DamageTakenPct;    // 받는 피해 - (내림)
        public float HealPct;           // 착용자의 카드가 주는 회복량 + (올림)
        public int StartShield;         // 전투 시작 시 보호막

        // ── 착용자 · 공격 (2026-11-22) ──
        public float TypedDamagePct;    // 피해 타입(참격 · 소각 · 관통 · 타격)이 있는 피해 +
        // 쌓이는 장비 4종(아래 3개 + 파티의 LeaderDamagePct)은 2026-11-22에 상한을 없앰: 쌓이는 만큼 끝없이 오름
        public float RampPct;           // 착용자의 카드를 쓸 때마다 착용자의 피해 + (전투 동안, 상한 없음)
        public float HitRampPct;        // 착용자가 공격받을 때마다 착용자의 피해 + (전투 동안, 상한 없음)
        public float WinDamagePct;      // 전투에서 이길 때마다 착용자의 피해 + (여정 동안, 상한 없음. RunState.EquipCharges에 누적)
        public float LifestealPct;      // 착용자가 준 피해의 이만큼 착용자 회복 (카드 1장 · 리더 스킬 1번마다 모아서 한 번에, 내림)
        public float StartHpLossPct;    // 전투 시작 시 착용자가 현재 체력의 이만큼 잃음 (내림)
        public int PlayPing;            // 착용자의 카드를 쓸 때마다 무작위 적에게 관통 피해
        public float StatusSeconds;     // 착용자가 거는 상태이상 지속시간 +

        // ── 착용자 · 방어 (2026-11-22) ──
        public float HitCapPct;         // 한 번에 받는 피해 상한 (최대 체력 비율, 올림)
        public float LastStandPct;      // 전투당 1번: 쓰러질 피해를 받으면 최대 체력의 이만큼으로 버팀
        public int RegenAmount;         // Equipment.RegenEvery초마다 회복 (체력이 가득이면 회복하지 않음)
        public float LowHpHealPct;      // 전투당 1번: 체력이 Equipment.LowHpThreshold 아래로 떨어지면 최대 체력의 이만큼 회복
        public int Thorns;              // 착용자를 공격한 적에게 관통 피해
        public float DodgeChance;       // 공격받을 때 피해를 받지 않을 확률
        public float CoverPct;          // 다른 아군이 받는 피해의 이만큼을 착용자가 대신 받음 (내림)
        public float WinHealPct;        // 전투에서 이기면 최대 체력의 이만큼 회복 (올림)

        // ── 착용자 · 카드 (2026-11-22) ──
        public int StartFetch;          // 전투 시작 시 착용자의 카드 중 코스트가 가장 높은 것을 뽑을 패에서 가져옴
        public int PlaysPerDraw;        // 착용자의 카드를 이만큼 쓸 때마다 1장 드로우

        // ── 파티 (착용자가 살아 있는 동안) ──
        public float CostRegenPct;      // 자연 코스트 회복 +
        public float DrawSpeedPct;      // 자연 드로우 속도 +
        public int StartCost;           // 전투 시작 코스트 + (음수면 줄어듦)
        public int StartHand;           // 시작 손패 +
        public float LeaderCooldownPct; // 전투 시작 시 리더 스킬 대기시간 -

        // ── 파티 (2026-11-22) ──
        public float PartyDamagePct;    // 모든 아군이 주는 피해 +
        public float LeaderDamagePct;   // 리더 스킬을 쓸 때마다 모든 아군이 주는 피해 + (전투 동안, 상한 없음)
        public float EarlyGuardPct;     // 전투 시작 후 Equipment.EarlyGuardSeconds초 동안 모든 아군이 받는 피해 -
        public float TimedHealPct;      // 전투 시작 Equipment.TimedHealAt초 뒤 1번, 모든 아군이 최대 체력의 이만큼 회복
        public int LeaderHeal;          // 리더 스킬을 쓸 때마다 모든 아군 회복
        public float LeaderCost;        // 리더 스킬을 쓸 때마다 코스트 +
        public float KillCost;          // 적이 쓰러질 때마다 코스트 +
        public float DiscardCost;       // 버리기 명령을 쓸 때마다 코스트 +
        public float DiscardCooldownCut; // 버리기 명령 대기시간 - (초)
        public int HandLimit;           // 손패 한도(자연 드로우 한도) +
        public int DrawsPerCost;        // 카드를 이만큼 뽑을 때마다 코스트 +1
        public int RecycleDraw;         // 뽑을 패가 리사이클될 때마다 드로우
        public int BigCostCut;          // 코스트가 Equipment.BigCostMin 이상인 카드의 코스트 -
        public float LuckPct;           // 전투 시작 시 발현 · 강화 · 초강화 확률 + (0.10 = 10%p)
    }

    public static class Equipment
    {
        public const int Slots = 3;
        /// <summary>장비 1개를 추출(분해)하면 얻는 톱니</summary>
        public const int ExtractValue = 30;
        /// <summary>받는 피해 감소 장비를 여러 개 껴도 이 이상은 줄지 않음</summary>
        public const float DamageTakenCap = 0.6f;
        /// <summary>리더 스킬 대기시간 감소 상한</summary>
        public const float LeaderCooldownCap = 0.5f;
        /// <summary>자가 수복 도금: 회복 간격(초)</summary>
        public const float RegenEvery = 3f;
        /// <summary>응급 주입기: 체력이 이 비율 아래로 떨어지면 발동</summary>
        public const float LowHpThreshold = 0.3f;
        /// <summary>초동 방벽: 전투 시작 후 이 시간 동안</summary>
        public const float EarlyGuardSeconds = 15f;
        /// <summary>정기 점검 시계: 전투 시작 후 이 시간이 지나면</summary>
        public const float TimedHealAt = 25f;
        /// <summary>대형 감압기: 코스트가 이 이상인 카드만</summary>
        public const int BigCostMin = 5;
        /// <summary>고속 분류기를 여러 개 껴도 버리기 명령 대기시간은 이 아래로 줄지 않음</summary>
        public const float DiscardCooldownFloor = 10f;
        /// <summary>대리 수신관을 여러 개 껴도 대신 받는 비율은 이 이상 늘지 않음</summary>
        public const float CoverCap = 0.5f;

        static List<EquipDef> all;

        public static List<EquipDef> All => all ?? (all = Build());

        public static EquipDef Get(string id) => All.Find(e => e.Id == id);

        static List<EquipDef> Build() => new List<EquipDef>
        {
            // ───────── 2026-11-21: 처음 11종 ─────────
            new EquipDef { Id = "eq_gauge", Short = "피해 +15%", Name = "황동 압력계", Role = EquipRole.Attack, Hp = 40, DamagePct = 0.15f,
                Desc = "착용자의 카드가 주는 피해 +15%" },
            new EquipDef { Id = "eq_scope", Short = "약점 상태의 적에게 피해 +25%", Name = "정밀 조준경", Role = EquipRole.Attack, Hp = 20, WeakDamagePct = 0.25f,
                Desc = "착용자의 카드가 약점 상태의 적에게 주는 피해 +25%" },
            new EquipDef { Id = "eq_piston", Short = "피해 +25%", Name = "가속 피스톤", Role = EquipRole.Attack, DamagePct = 0.25f,
                Desc = "착용자의 카드가 주는 피해 +25%" },
            new EquipDef { Id = "eq_armor", Short = "받는 피해 -15%", Name = "증기 완충 갑주", Role = EquipRole.Defense, Hp = 80, DamageTakenPct = 0.15f,
                Desc = "착용자가 받는 피해 -15%" },
            new EquipDef { Id = "eq_plate", Short = "전투 시작 보호막 40", Name = "방열 코팅판", Role = EquipRole.Defense, Hp = 60, StartShield = 40,
                Desc = "전투 시작 시 착용자에게 보호막 40" },
            new EquipDef { Id = "eq_kit", Short = "주는 회복량 +20%", Name = "응급 수복 키트", Role = EquipRole.Support, Hp = 50, HealPct = 0.20f,
                Desc = "착용자의 카드가 주는 회복량 +20%" },
            new EquipDef { Id = "eq_boiler", Short = "파티 코스트 회복 +15%", Name = "보조 보일러", Role = EquipRole.Engine, Hp = 40, CostRegenPct = 0.15f,
                Desc = "파티: 자연 코스트 회복 +15%" },
            new EquipDef { Id = "eq_feeder", Short = "파티 드로우 속도 +15%", Name = "태엽 급지기", Role = EquipRole.Engine, Hp = 40, DrawSpeedPct = 0.15f,
                Desc = "파티: 자연 드로우 속도 +15%" },
            new EquipDef { Id = "eq_tank", Short = "파티 시작 코스트 +3", Name = "예비 증기통", Role = EquipRole.Engine, Hp = 30, StartCost = 3,
                Desc = "파티: 전투 시작 코스트 +3" },
            new EquipDef { Id = "eq_satchel", Short = "파티 시작 손패 +1장", Name = "설계도 가방", Role = EquipRole.Engine, Hp = 30, StartHand = 1,
                Desc = "파티: 시작 손패 +1장" },
            new EquipDef { Id = "eq_plug", Short = "파티 리더 스킬 첫 대기시간 -25%", Name = "점화 플러그", Role = EquipRole.Engine, Hp = 30, LeaderCooldownPct = 0.25f,
                Desc = "파티: 전투 시작 시 리더 스킬 대기시간 -25%" },

            // ───────── 2026-11-22: 공격 8종 ─────────
            new EquipDef { Id = "eq_nozzle", Short = "타입이 있는 피해 +20%", Name = "특화 노즐", Role = EquipRole.Attack, Hp = 30, TypedDamagePct = 0.20f,
                Desc = "착용자의 참격 · 소각 · 관통 · 타격 피해 +20%" },
            new EquipDef { Id = "eq_ramp", Short = "카드를 쓸 때마다 피해 +3%", Name = "연속 가압기", Role = EquipRole.Attack, Hp = 30, RampPct = 0.03f,
                Desc = "착용자의 카드를 쓸 때마다 착용자의 피해 +3% (전투 동안, 상한 없음)" },
            new EquipDef { Id = "eq_tally", Short = "이길 때마다 피해 +6%", Name = "사냥 기록계", Role = EquipRole.Attack, Hp = 30, WinDamagePct = 0.06f,
                Desc = "전투에서 이길 때마다 착용자의 피해 +6% (여정 동안, 상한 없음)" },
            new EquipDef { Id = "eq_siphon", Short = "준 피해의 5% 회복", Name = "흡열 도관", Role = EquipRole.Attack, Hp = 40, LifestealPct = 0.05f,
                Desc = "착용자가 준 피해의 5%만큼 착용자 회복" },
            new EquipDef { Id = "eq_backflow", Short = "피해 +40%, 시작 체력 -15%", Name = "역류 가압기", Role = EquipRole.Attack, DamagePct = 0.40f, StartHpLossPct = 0.15f,
                Desc = "착용자의 피해 +40%. 전투 시작 시 착용자가 현재 체력의 15%를 잃음" },
            new EquipDef { Id = "eq_recoil", Short = "맞을 때마다 피해 +6%", Name = "반동 축전기", Role = EquipRole.Attack, Hp = 60, HitRampPct = 0.06f,
                Desc = "착용자가 공격받을 때마다 착용자의 피해 +6% (전투 동안, 상한 없음)" },
            new EquipDef { Id = "eq_ricochet", Short = "카드를 쓸 때마다 관통 피해 8", Name = "도탄 사출기", Role = EquipRole.Attack, Hp = 30, PlayPing = 8,
                Desc = "착용자의 카드를 쓸 때마다 무작위 적에게 관통 피해 8" },
            new EquipDef { Id = "eq_coil", Short = "거는 상태이상 +2초", Name = "전도 코일", Role = EquipRole.Attack, Hp = 30, StatusSeconds = 2f,
                Desc = "착용자가 거는 상태이상의 지속시간 +2초" },

            // ───────── 2026-11-22: 방어 9종 ─────────
            new EquipDef { Id = "eq_limiter", Short = "한 번에 받는 피해 최대 12%", Name = "과압 차단기", Role = EquipRole.Defense, Hp = 40, HitCapPct = 0.12f,
                Desc = "착용자가 한 번에 받는 피해는 최대 체력의 12%까지" },
            new EquipDef { Id = "eq_spring", Short = "전투마다 1번 쓰러지지 않음", Name = "비상 태엽", Role = EquipRole.Defense, Hp = 40, LastStandPct = 0.30f,
                Desc = "전투마다 1번, 쓰러질 피해를 받아도 최대 체력의 30%로 버팀" },
            new EquipDef { Id = "eq_regen", Short = "3초마다 체력 4 회복", Name = "자가 수복 도금", Role = EquipRole.Defense, Hp = 50, RegenAmount = 4,
                Desc = "3초마다 착용자 체력 4 회복" },
            new EquipDef { Id = "eq_injector", Short = "전투마다 1번 위급할 때 회복", Name = "응급 주입기", Role = EquipRole.Defense, Hp = 50, LowHpHealPct = 0.25f,
                Desc = "전투마다 1번, 체력이 30% 아래로 떨어지면 최대 체력의 25% 회복" },
            new EquipDef { Id = "eq_thorns", Short = "공격한 적에게 피해 15", Name = "가시 장갑판", Role = EquipRole.Defense, Hp = 60, Thorns = 15,
                Desc = "착용자를 공격한 적에게 관통 피해 15" },
            new EquipDef { Id = "eq_deflect", Short = "15% 확률로 피해 없음", Name = "편향 장갑", Role = EquipRole.Defense, Hp = 40, DodgeChance = 0.15f,
                Desc = "착용자가 공격받을 때 15% 확률로 피해를 받지 않음" },
            new EquipDef { Id = "eq_proxy", Short = "아군 피해의 25%를 대신 받음", Name = "대리 수신관", Role = EquipRole.Defense, Hp = 100, CoverPct = 0.25f,
                Desc = "다른 아군이 받는 피해의 25%를 착용자가 대신 받음" },
            new EquipDef { Id = "eq_heart", Short = "다른 효과 없음", Name = "무쇠 심장", Role = EquipRole.Defense, Hp = 130,
                Desc = "다른 효과 없이 최대 체력만 크게 오름" },
            new EquipDef { Id = "eq_ration", Short = "이기면 체력 12% 회복", Name = "보존식 통조림", Role = EquipRole.Defense, Hp = 40, WinHealPct = 0.12f,
                Desc = "전투에서 이기면 착용자가 최대 체력의 12% 회복" },

            // ───────── 2026-11-22: 기관 16종 ─────────
            new EquipDef { Id = "eq_reclaim", Short = "파티 적이 쓰러질 때마다 코스트 +2", Name = "잔열 회수기", Role = EquipRole.Engine, Hp = 30, KillCost = 2f,
                Desc = "파티: 적이 쓰러질 때마다 코스트 +2" },
            new EquipDef { Id = "eq_scrap", Short = "파티 버리기 명령마다 코스트 +2", Name = "폐기 환원로", Role = EquipRole.Engine, Hp = 30, DiscardCost = 2f,
                Desc = "파티: 버리기 명령을 쓸 때마다 코스트 +2" },
            new EquipDef { Id = "eq_sorter", Short = "파티 버리기 명령 대기 -10초", Name = "고속 분류기", Role = EquipRole.Engine, Hp = 30, DiscardCooldownCut = 10f,
                Desc = "파티: 버리기 명령 대기시간 -10초" },
            new EquipDef { Id = "eq_rack", Short = "파티 손패 한도 +1장", Name = "확장 카드 걸이", Role = EquipRole.Engine, Hp = 30, HandLimit = 1,
                Desc = "파티: 손패 한도 +1장" },
            new EquipDef { Id = "eq_counter", Short = "파티 10장 뽑을 때마다 코스트 +1", Name = "순환 계수기", Role = EquipRole.Engine, Hp = 30, DrawsPerCost = 10,
                Desc = "파티: 카드를 10장 뽑을 때마다 코스트 +1" },
            new EquipDef { Id = "eq_reload", Short = "파티 리사이클마다 1장 드로우", Name = "재장전 태엽", Role = EquipRole.Engine, Hp = 30, RecycleDraw = 1,
                Desc = "파티: 뽑을 패가 리사이클될 때마다 1장 드로우" },
            new EquipDef { Id = "eq_accumulator", Short = "파티 리더 스킬마다 코스트 +2", Name = "지휘 축압기", Role = EquipRole.Engine, Hp = 30, LeaderCost = 2f,
                Desc = "파티: 리더 스킬을 쓸 때마다 코스트 +2" },
            new EquipDef { Id = "eq_reducer", Short = "파티 코스트 5 이상 카드 -1", Name = "대형 감압기", Role = EquipRole.Engine, Hp = 30, BigCostCut = 1,
                Desc = "파티: 코스트 5 이상인 카드의 코스트 -1" },
            new EquipDef { Id = "eq_lucky", Short = "파티 강화 확률 +10%p", Name = "행운의 톱니", Role = EquipRole.Engine, Hp = 30, LuckPct = 0.10f,
                Desc = "파티: 발현 · 강화 · 초강화가 일어날 확률 +10%p" },
            new EquipDef { Id = "eq_surge", Short = "파티 리더 스킬마다 피해 +6%", Name = "출력 증폭기", Role = EquipRole.Engine, Hp = 30, LeaderDamagePct = 0.06f,
                Desc = "파티: 리더 스킬을 쓸 때마다 모든 아군의 피해 +6% (전투 동안, 상한 없음)" },
            new EquipDef { Id = "eq_exhaust", Short = "파티 피해 +12%, 시작 코스트 -2", Name = "과열 배기관", Role = EquipRole.Engine, Hp = 30, StartCost = -2, PartyDamagePct = 0.12f,
                Desc = "파티: 모든 아군의 피해 +12%. 전투 시작 코스트 -2" },
            new EquipDef { Id = "eq_bulwark", Short = "파티 첫 15초 받는 피해 -30%", Name = "초동 방벽", Role = EquipRole.Engine, Hp = 40, EarlyGuardPct = 0.30f,
                Desc = "파티: 전투 시작 후 15초 동안 모든 아군이 받는 피해 -30%" },
            new EquipDef { Id = "eq_timer", Short = "파티 25초 뒤 체력 15% 회복", Name = "정기 점검 시계", Role = EquipRole.Engine, Hp = 40, TimedHealPct = 0.15f,
                Desc = "파티: 전투 시작 25초 뒤 1번, 모든 아군이 최대 체력의 15% 회복" },
            new EquipDef { Id = "eq_horn", Short = "파티 리더 스킬마다 체력 12 회복", Name = "지휘 증기 나팔", Role = EquipRole.Engine, Hp = 40, LeaderHeal = 12,
                Desc = "파티: 리더 스킬을 쓸 때마다 모든 아군 체력 12 회복" },
            new EquipDef { Id = "eq_courier", Short = "시작할 때 가장 비싼 카드를 가져옴", Name = "지정 배송관", Role = EquipRole.Engine, Hp = 30, StartFetch = 1,
                Desc = "전투 시작 시 착용자의 가장 비싼 카드 1장을 뽑을 패에서 가져옴" },
            new EquipDef { Id = "eq_linkfeed", Short = "카드 4장마다 1장 드로우", Name = "연동 급지기", Role = EquipRole.Engine, Hp = 30, PlaysPerDraw = 4,
                Desc = "착용자의 카드를 4장 쓸 때마다 1장 드로우 (뽑혀서 바로 발동한 파생 카드도 1장으로 셈)" }, // 2026-12-02: 캡슐 포함. 2026-12-05: 최신 기관 · 밀도 증가 · 색 진공관도
        };

        /// <summary>전리품 1개. 이번 여정에서 얻은 적 없는 장비 중에서 고르고 (44종을 다 얻었으면 지금 들고 있지 않은 것), 얻은 것으로 기록 (2026-11-29)</summary>
        public static EquipDef Roll(Random rng, RunState run)
        {
            var pool = run.FreshEquipPool();
            var pick = pool[rng.Next(pool.Count)];
            run.EquipSeen.Add(pick.Id);
            return pick;
        }

        /// <summary>
        /// 이 장비를 주면 좋은 전투원 (장비 화면의 "추천"). 빈 칸이 있는 참전 전투원 중에서 고르고, 모두 꽉 찼으면 null.
        /// 공격 = 빨강 카드가 가장 많은 전투원, 지원 = 초록 카드가 가장 많은 전투원, 방어 = 최대 체력이 가장 낮은 전투원,
        /// 엔진(파티 효과) = 장비가 가장 적은 전투원 (같으면 체력이 많은 쪽: 착용자가 쓰러지면 효과가 끊김).
        /// 대리 수신관은 방어 장비지만 피해를 대신 받는 장비라 체력이 가장 많은 전투원
        /// </summary>
        public static CharacterDef Recommend(RunState run, EquipDef def)
        {
            var open = run.ActiveParty().Where(ch => run.EquipsOf(ch.Id).Count < Slots).ToList();
            if (open.Count == 0 || def == null) return null;
            if (def.CoverPct > 0f) return open.OrderByDescending(ch => run.MaxHpOf(ch)).First();
            switch (def.Role)
            {
                case EquipRole.Attack:
                    return open.OrderByDescending(ch => ColorCount(run, ch, CardColor.Red)).ThenBy(ch => run.EquipsOf(ch.Id).Count).First();
                case EquipRole.Support:
                    return open.OrderByDescending(ch => ColorCount(run, ch, CardColor.Green)).ThenBy(ch => run.EquipsOf(ch.Id).Count).First();
                case EquipRole.Defense:
                    return open.OrderBy(ch => run.MaxHpOf(ch)).First();
                default:
                    return open.OrderBy(ch => run.EquipsOf(ch.Id).Count).ThenByDescending(ch => run.StartHp(ch)).First();
            }
        }

        /// <summary>그 전투원이 지금 들고 있는 그 색 카드 장수 (리더면 리더 스킬도 1장으로 침)</summary>
        static int ColorCount(RunState run, CharacterDef ch, CardColor color)
        {
            int n = 0;
            foreach (var d in ch.Cards)
            {
                if (d.Color != color) continue;
                if (d.IsLeaderCard && ch.Id == run.LeaderId) n += 1;
                else n += run.OwnedCount(d);
            }
            return n;
        }
    }
}
