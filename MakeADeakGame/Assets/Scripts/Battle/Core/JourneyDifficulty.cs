using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle
{
    /// <summary>난이도 단계 하나에서 새로 붙는 규칙 (화면 표시용)</summary>
    public class DifficultyRule
    {
        public int Level;
        public string Title;
        public string Desc;
    }

    /// <summary>
    /// 여정 난이도 1~20 (2026-12-08 사용자 요청: "여정에서 난이도 시스템 만들어서 점점 더 강하게").
    /// 1단계 = 지금까지의 여정 그대로. 2단계부터 적 체력 · 공격력이 단계마다 늘고, 정해진 단계에서 새 규칙이 하나씩 붙음 (아래 단계 규칙은 모두 유지).
    /// 해금: 난이도 N으로 여정 30층(1막 + 2막)을 돌파하면 N+1이 열림 (기록은 DifficultyStore).
    /// 적용 위치: 지도 칸의 적 구성(Encounters.ForNode) · 웨이브 수(JourneyMap.Generate) · 최종 보스(Encounters.FinalBoss).
    /// 세이브 데이터 도전 · 스토리 · 튜토리얼에는 걸리지 않음. UnityEngine에 의존하지 않음
    /// </summary>
    public static class JourneyDifficulty
    {
        public const int Min = 1, Max = 20;

        /// <summary>
        /// 지금(또는 마지막으로) 진행 중인 여정의 난이도 (1~20). JourneyMap.Generate가 지도를 만들 때마다 그 지도의 난이도로 맞춤
        /// (여정 시작 · 다음 막 · 튜토리얼 지도 = 1). 숙련도 등 다른 시스템은 이 값을 읽으면 됨.
        /// 끝난 여정의 난이도가 꼭 필요하면 RunState.Difficulty (= run.Map.Difficulty)가 더 정확함
        /// </summary>
        public static int Current { get; set; } = Min;

        public static int Clamp(int level) => Math.Max(Min, Math.Min(Max, level));

        // ───────── 수치 ─────────
        /// <summary>단계마다 적 체력 +5% (20단계 = 1.95배). 시뮬로 맞춰 가려고 상수가 아니라 변수</summary>
        public static float HpPerLevel = 0.05f;
        /// <summary>단계마다 적 공격력 +2.5% (20단계 = 1.475배, 19단계 광란까지 더하면 1.62배)</summary>
        public static float DamagePerLevel = 0.025f;
        /// <summary>19단계 광란: 공격력에 더 곱하는 값</summary>
        public static float FuryMul = 1.10f;

        public static float HpMul(int level) => 1f + HpPerLevel * (Clamp(level) - 1);
        public static float DamageMul(int level) => (1f + DamagePerLevel * (Clamp(level) - 1)) * (Clamp(level) >= Fury ? FuryMul : 1f);

        // ───────── 단계별 규칙 (단계 번호) ─────────
        public const int EliteArmor = 3, Haste1 = 4, BossPressure = 5, StatusAll = 6, GimmickAct1 = 7, ExtraWave = 8, Ambush = 9,
            EliteEscort = 10, ResistAll = 11, Barrage = 12, Haste2 = 13, GimmickAct2 = 14, BossGuard = 15, ArmorAll = 16,
            EliteNoWeak = 17, BossTitan = 18, Fury = 19, Reinforce = 20;

        public static bool Has(int level, int rule) => Clamp(level) >= rule;

        public static readonly DifficultyRule[] Rules =
        {
            new DifficultyRule { Level = 1, Title = "기본", Desc = "지금까지의 여정 그대로" },
            new DifficultyRule { Level = 2, Title = "강해지는 적", Desc = "단계마다 적 체력 +7% · 공격력 +4%" },
            new DifficultyRule { Level = EliteArmor, Title = "정예 장갑", Desc = "정예 적이 최대 체력 15%의 보호막을 두르고 나옴" },
            new DifficultyRule { Level = Haste1, Title = "가속 기관", Desc = "모든 적의 행동 게이지가 5% 빨리 참" },
            new DifficultyRule { Level = BossPressure, Title = "보스 과압", Desc = "보스가 최대 체력 10%의 보호막 · 행동 10% 빨라짐" },
            new DifficultyRule { Level = StatusAll, Title = "오염된 탄두", Desc = "상태이상이 없던 적의 공격에도 상태이상이 붙음" },
            new DifficultyRule { Level = GimmickAct1, Title = "방해 공작", Desc = "1막 정예 · 보스 전투에도 웨이브마다 기믹 적 1기" },
            new DifficultyRule { Level = ExtraWave, Title = "증원 파도", Desc = "일반 · 정예 전투의 웨이브 +1 (최대 3)" },
            new DifficultyRule { Level = Ambush, Title = "매복", Desc = "적이 행동 게이지 25%를 채운 채로 나옴" },
            new DifficultyRule { Level = EliteEscort, Title = "근위 호위", Desc = "정예가 나오는 웨이브에 호위 드론 1기 추가" },
            new DifficultyRule { Level = ResistAll, Title = "적응 장갑", Desc = "내성이 없던 적에게 무작위 피해 타입 내성" },
            new DifficultyRule { Level = Barrage, Title = "탄막", Desc = "광역 공격이 없던 적이 4번째 행동마다 광역 공격 (단일 공격의 75%)" },
            new DifficultyRule { Level = Haste2, Title = "과급기", Desc = "모든 적의 행동 게이지가 추가로 5% 빨리 참" },
            new DifficultyRule { Level = GimmickAct2, Title = "이중 방해", Desc = "2막 웨이브마다 기믹 적 1기 더" },
            new DifficultyRule { Level = BossGuard, Title = "보스 친위대", Desc = "보스 웨이브에 압력 기사(정예)가 함께 나옴" },
            new DifficultyRule { Level = ArmorAll, Title = "전면 장갑", Desc = "모든 적이 보호막 10% 추가 (정예 25% · 보스 20%)" },
            new DifficultyRule { Level = EliteNoWeak, Title = "약점 보강", Desc = "정예 적의 약점이 사라짐" },
            new DifficultyRule { Level = BossTitan, Title = "거신", Desc = "보스 체력 +25% · 보스 행동 추가 10% 빨라짐" },
            new DifficultyRule { Level = Fury, Title = "광란", Desc = "모든 적 공격력 추가 +10%" },
            new DifficultyRule { Level = Reinforce, Title = "총력전", Desc = "모든 전투의 마지막 웨이브에 경비 기갑병 1기 증원" },
        };

        /// <summary>그 단계에서 새로 붙는 규칙 (1~20단계 모두 하나씩)</summary>
        public static DifficultyRule RuleAt(int level) => Rules.FirstOrDefault(r => r.Level == Clamp(level)) ?? Rules[0];

        /// <summary>화면용 한 줄: 체력 · 공격력 배율</summary>
        public static string StatLine(int level) => Clamp(level) <= Min ? "적 능력치 기본" : $"적 체력 ×{HpMul(level):0.00} · 공격력 ×{DamageMul(level):0.00}";

        /// <summary>그 전투의 기믹 적 수 (웨이브마다). 2막은 원래 1기 · 7단계부터 1막 정예 · 보스도 1기 · 14단계부터 2막 1기 더</summary>
        public static int GimmicksPerWave(int act, NodeKind kind, int level)
        {
            if (act >= 2) return Has(level, GimmickAct2) ? 2 : 1;
            return Has(level, GimmickAct1) && (kind == NodeKind.Elite || kind == NodeKind.Boss) ? 1 : 0;
        }

        /// <summary>웨이브 수 보정 (지도를 만들 때 한 번). 보스는 원래 3웨이브</summary>
        public static int Waves(NodeKind kind, int waves, int level)
        {
            if (Has(level, ExtraWave) && (kind == NodeKind.Battle || kind == NodeKind.Elite)) waves++;
            return Math.Min(Encounters.MaxWaves, waves);
        }

        // ───────── 적에게 적용 ─────────
        /// <summary>
        /// 다 만든 지도 전투의 적 전원에게 난이도를 적용 (체력 · 공격력 배율 → 단계 규칙). 1단계면 아무것도 바꾸지 않음.
        /// rng는 칸의 Seed에서 만든 것 (같은 칸은 늘 같은 결과)
        /// </summary>
        public static void Apply(IEnumerable<List<Unit>> waves, int level, Random rng)
        {
            level = Clamp(level);
            if (level <= Min) return;
            foreach (var wave in waves)
                foreach (var u in wave) ApplyUnit(u, level, rng);
        }

        static void ApplyUnit(Unit u, int level, Random rng)
        {
            bool boss = u.IsBoss, elite = u.IsElite && !u.IsBoss;
            bool special = u.Rules != null || u.Cpu != null; // 전용 규칙이 있는 보스는 공격 방식을 바꾸지 않음

            float hp = HpMul(level) * (boss && Has(level, BossTitan) ? 1.25f : 1f);
            float dmg = DamageMul(level);
            u.MaxHp = u.Hp = Math.Max(1, (int)Math.Round(u.MaxHp * hp));
            u.AttackDamage = (int)Math.Round(u.AttackDamage * dmg);
            u.AoeDamage = (int)Math.Round(u.AoeDamage * dmg);
            if (u.Cpu != null) u.Cpu.OverloadDamage = (int)Math.Round(u.Cpu.OverloadDamage * dmg);
            if (u.Rules != null) foreach (var m in u.Rules.Pattern) m.Damage = (int)Math.Round(m.Damage * dmg);
            if (u.Rules != null) return; // 아멜칸토: 체력 · 공격력만 (전용 규칙이 이미 전투 전체를 덮음)

            // 행동 속도
            float speed = 1f;
            if (Has(level, Haste1)) speed *= 0.95f;
            if (Has(level, Haste2)) speed *= 0.95f;
            if (boss && Has(level, BossPressure)) speed *= 0.9f;
            if (boss && Has(level, BossTitan)) speed *= 0.9f;
            u.GaugeMax *= speed;
            if (Has(level, Ambush)) u.Gauge = Math.Min(u.GaugeMax * 0.95f, u.Gauge + u.GaugeMax * 0.25f);

            // 보호막
            float shield = 0f;
            if (elite && Has(level, EliteArmor)) shield += 0.15f;
            if (boss && Has(level, BossPressure)) shield += 0.10f;
            if (Has(level, ArmorAll)) shield += 0.10f;
            if (shield > 0f) u.Shield += (int)Math.Round(u.MaxHp * shield);

            // 상태이상 · 내성 · 약점
            if (Has(level, StatusAll) && !special && u.AttackStatus == null) u.AttackStatus = (Status)rng.Next(4);
            if (Has(level, ResistAll) && u.ResistType == DamageType.None)
            {
                var pool = new[] { DamageType.Slash, DamageType.Burn, DamageType.Pierce, DamageType.Blunt }.Where(t => t != u.WeakType).ToArray();
                u.ResistType = pool[rng.Next(pool.Length)];
            }
            if (elite && Has(level, EliteNoWeak)) u.WeakType = DamageType.None;

            // 탄막: 광역 공격이 없던 적
            if (Has(level, Barrage) && !special && u.AoeEvery <= 0 && u.AttackDamage > 0)
            {
                u.AoeEvery = 4;
                u.AoeDamage = (int)Math.Round(u.AttackDamage * 0.75f);
                u.AoeName = "탄막 " + u.AttackName;
            }
        }
    }
}
