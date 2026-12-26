using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle
{
    /// <summary>한 전투의 적 구성</summary>
    public class Encounter
    {
        public string Name;
        public string Kind;          // 일반 / 정예 / 보스
        public List<Unit> Enemies = new List<Unit>();   // 첫 웨이브
        public int TargetIndex;      // 처음 대상으로 잡을 적
        /// <summary>2번째 웨이브부터 (2026-11-22). 앞 웨이브의 적이 모두 쓰러지면 다음 웨이브가 나옴. 비어 있으면 웨이브 1개짜리 전투</summary>
        public List<List<Unit>> MoreWaves = new List<List<Unit>>();

        public int WaveCount => 1 + MoreWaves.Count;
        public List<Unit> WaveUnits(int wave) => wave <= 0 ? Enemies : MoreWaves[wave - 1];
    }

    /// <summary>
    /// 적 구성표.
    /// - 전투 프로토타입: 항상 강철 증기룡 + 정찰 드론 2 (모든 카드를 들고 시작하는 덱 기준)
    /// - 정식 여정: 5전 (일반 3 → 정예 → 보스). 시작 덱 12장에서 발현으로 카드가 늘어나는 속도에 맞춘 초안
    /// </summary>
    public static class Encounters
    {
        public const int JourneyLength = 5;

        static Unit Drone(string id, string name, int hp, float gauge, float start, int dmg) => new Unit
        {
            Id = id, Name = name, Rgb = 0x7A8CA0, IsEnemy = true, MaxHp = hp, Hp = hp,
            GaugeMax = gauge, Gauge = start, AttackDamage = dmg, AttackName = "기관총",
            WeakType = DamageType.Pierce, ResistType = DamageType.Slash, AttackStatus = Status.Shock, // 2026-11-29: 관통 약점 · 참격 내성 · 공격에 감전
        };

        public static Encounter Prototype()
        {
            var e = new Encounter { Name = "강철 증기룡", Kind = "보스", TargetIndex = 1 };
            e.Enemies.Add(Drone("drone1", "정찰 드론 A", 280, 4.5f, 1.0f, 14));
            e.Enemies.Add(new Unit
            {
                Id = "boss", Name = "강철 증기룡", Rgb = 0xB0503C, IsEnemy = true, IsBoss = true, MaxHp = 2600, Hp = 2600,
                GaugeMax = 6.5f, Gauge = 0f, AttackDamage = 40, AttackName = "증기 꼬리치기", AoeDamage = 34, AoeEvery = 3, AoeName = "압력 폭발",
                WeakType = DamageType.Slash, ResistType = DamageType.Burn, AoeStatus = Status.Crack, // 2026-11-29: 참격 약점 · 소각 내성 · 광역에 균열
            });
            e.Enemies.Add(Drone("drone2", "정찰 드론 B", 280, 4.5f, 2.5f, 14));
            return e;
        }

        /// <summary>
        /// 튜토리얼 (2026-11-29): 훈련 드론(관통 약점) + 훈련용 증기 골렘. 오토 튜토리얼은 골렘 900 (8초 오토 관찰로는 안 쓰러지고, 직접 짠 규칙 + 리더 스킬로는 끝나게). 기본 덱 12장으로 배우는 동안 쓰러지지 않을 만큼 약하게.
        /// 드론은 약점 저격 + 전탄 발사로 쓰러지고, 골렘은 전탄 발사(포신 예열 +35%, 드론에서 옮은 감전 +50%로 약 1800)를 맞고도 550쯤 남아 마지막 실전에서 마무리함
        /// </summary>
        public static Encounter Tutorial(int golemHp = 2400, int droneHp = 300)
        {
            var e = new Encounter { Name = "훈련장", Kind = "튜토리얼", TargetIndex = 1 };
            e.Enemies.Add(new Unit
            {
                Id = "t_drone", Name = "훈련 드론", Rgb = 0x7A8CA0, IsEnemy = true, MaxHp = droneHp, Hp = droneHp,
                GaugeMax = 5f, Gauge = 0f, AttackDamage = 8, AttackName = "연습탄",
                WeakType = DamageType.Pierce,
            });
            e.Enemies.Add(new Unit
            {
                Id = "t_golem", Name = "훈련용 증기 골렘", Rgb = 0x8C7A5A, IsEnemy = true, IsElite = true, MaxHp = golemHp, Hp = golemHp,
                GaugeMax = 7f, Gauge = 0f, AttackDamage = 16, AttackName = "증기 주먹",
            });
            return e;
        }

        /// <summary>정식 여정의 n번째 전투 (1부터). 보스를 넘기면 보스가 조금씩 강해지며 반복</summary>
        public static Encounter ForJourney(int n)
        {
            switch (n)
            {
                case 1:
                {
                    var e = new Encounter { Name = "정찰 드론 편대", Kind = "일반" };
                    e.Enemies.Add(Drone("d1", "정찰 드론 A", 120, 4.5f, 1.0f, 12));
                    e.Enemies.Add(Drone("d2", "정찰 드론 B", 120, 4.5f, 2.5f, 12));
                    return e;
                }
                case 2:
                {
                    var e = new Encounter { Name = "순찰 보행기", Kind = "일반" };
                    e.Enemies.Add(Drone("d1", "정찰 드론", 120, 4.5f, 2.0f, 12));
                    e.Enemies.Add(new Unit
                    {
                        Id = "walker", Name = "순찰 보행기", Rgb = 0x8C7A5A, IsEnemy = true, IsElite = true, MaxHp = 340, Hp = 340,
                        GaugeMax = 5.5f, Gauge = 0f, AttackDamage = 20, AttackName = "다리 찍기", AoeDamage = 15, AoeEvery = 4, AoeName = "증기 분사",
                        WeakType = DamageType.Blunt, AoeStatus = Status.Crack, // 2026-11-29: 타격 약점 · 광역에 균열
                    });
                    e.TargetIndex = 1;
                    return e;
                }
                case 3:
                {
                    var e = new Encounter { Name = "증기 경비대", Kind = "일반" };
                    e.Enemies.Add(Guard("g1", "경비 기갑병 A", 1.0f));
                    e.Enemies.Add(Drone("d1", "정찰 드론", 140, 4.5f, 2.5f, 12));
                    e.Enemies.Add(Guard("g2", "경비 기갑병 B", 3.0f));
                    return e;
                }
                case 4:
                {
                    var e = new Encounter { Name = "정예: 압력 기사", Kind = "정예", TargetIndex = 1 };
                    e.Enemies.Add(Drone("d1", "호위 드론 A", 160, 4.5f, 1.5f, 13));
                    e.Enemies.Add(new Unit
                    {
                        Id = "knight", Name = "압력 기사", Rgb = 0xA0603C, IsEnemy = true, IsElite = true, MaxHp = 950, Hp = 950,
                        GaugeMax = 6.0f, Gauge = 0f, AttackDamage = 30, AttackName = "증기 창", AoeDamage = 24, AoeEvery = 3, AoeName = "과압 방출",
                        ResistType = DamageType.Slash, AttackStatus = Status.Freeze, // 2026-11-29: 참격 내성 · 공격에 동결
                    });
                    e.Enemies.Add(Drone("d2", "호위 드론 B", 160, 4.5f, 3.0f, 13));
                    return e;
                }
                default:
                {
                    // 5 = 보스. 그 뒤로는 체력 · 공격력이 전투마다 15%씩 늘어남
                    var e = Prototype();
                    e.Name = n == JourneyLength ? "보스: 강철 증기룡" : $"보스: 강철 증기룡 (연장 {n - JourneyLength})";
                    float scale = 1f + 0.15f * (n - JourneyLength);
                    foreach (var u in e.Enemies)
                    {
                        u.MaxHp = u.Hp = (int)(u.MaxHp * scale);
                        u.AttackDamage = (int)(u.AttackDamage * scale);
                        u.AoeDamage = (int)(u.AoeDamage * scale);
                    }
                    return e;
                }
            }
        }

        // ───────────────────────────── 최종 보스 (2026-11-27) ─────────────────────────────
        public const string FinalBossName = "인괴의 예술가 아멜칸토";
        /// <summary>아멜칸토 수치. 시뮬레이션에서 바꿔 가며 돌리려고 상수가 아니라 변수</summary>
        /// 2026-11-27 강화: 체력 3000 → 15000, 따로 있던 자힐(3%) 패턴을 없애고 일격(광역 100) + 자힐 1%로 합침, 손패 소멸로 흡수한 카드 1장당 1% 회복
        public static int FinalHp = 15000, FinalAoe = 40, FinalAoeBig = 70, FinalStrike = 100;
        public static float FinalGauge = 7f, FinalHealPct = 0.01f, FinalPurgeHealPct = 0.01f, FinalDiscardCooldown = 10f;
        /// 2026-11-28 완화: 받는 피해 감소 90% → 80%, 자연 드로우 · 자연 코스트 회복 속도 절반 → 25% 감소 (×0.75)
        public static float FinalDamageCut = 0.8f, FinalNaturalSpeed = 0.75f;

        /// <summary>
        /// 최종 보스: 인괴의 예술가 아멜칸토 (강철 증기룡을 쓰러뜨린 뒤 도전, 이기면 나유시우스 합류).
        /// 혼자 나오는 웨이브 1개짜리 전투. 살아 있는 동안 손패 코스트 +2 · 모든 상태이상 면역 · 받는 피해 80%(올림) 감소 ·
        /// 모든 버프 차단 (지속 효과 · 지속 회복 · 방호 강화) · 아군 회복 · 보호막 50%(올림) 감소 · 자연 드로우 · 자연 코스트 회복 속도 25% 감소.
        /// 버리기 명령 쿨다운은 10초.
        /// 행동 (2026-12-06: 공격은 전부 덧칠 일격): 일격(광역 100 + 자힐 1%) → 일격 → 손패 소멸 예고(경고 2초가 사라지고 1초 뒤 손패 전부 흡수, 1장당 1% 회복) → 일격 → 일격 순서로 반복
        /// </summary>
        public static Encounter FinalBoss(int difficulty = JourneyDifficulty.Min)
        {
            var rules = new BossRules
            {
                HandCostUp = 2, StatusImmune = true, DamageTakenCut = FinalDamageCut, BlockBuffs = true, RestoreCut = 0.5f, NaturalSpeedMul = FinalNaturalSpeed,
                GaugeGuard = true, // 2026-12-09 사용자: 행동 게이지 보호 (줄어들지 않음, 늘어나는 것은 괜찮음)
                PurgeWarn = 2f, PurgeDelay = 1f, PurgeHealPct = FinalPurgeHealPct,
                DiscardCooldown = FinalDiscardCooldown, // 버리기 명령 쿨다운 30초 → 10초 (손패 소멸 대응용)
            };
            // 2026-12-06 사용자 요청: 모든 공격을 덧칠 일격으로 (예전: 인괴 협주 40 → 덧칠 일격 → 화폭 지우기 → 인괴 협주 40 → 걸작의 종장 70).
            // 화폭 지우기는 피해를 주는 공격이 아니라 손패 소멸이라 그대로 둠. FinalAoe · FinalAoeBig는 이제 행동 순서에 쓰이지 않음 (시뮬 인자 자리만 남김)
            for (int i = 0; i < 5; i++)
                rules.Pattern.Add(i == 2 ? new BossMove { Kind = BossMoveKind.PurgeHand, Name = "화폭 지우기" }
                    : new BossMove { Kind = BossMoveKind.Aoe, Name = "덧칠 일격", Damage = FinalStrike, HealPct = FinalHealPct });
            var e = new Encounter { Name = "최종 보스: " + FinalBossName, Kind = "보스" };
            e.Enemies.Add(new Unit
            {
                Id = "amelcanto", Name = "아멜칸토", Rgb = 0x9A3A5C, IsEnemy = true, IsBoss = true, MaxHp = FinalHp, Hp = FinalHp,
                GaugeMax = FinalGauge, Gauge = 0f, AttackName = "덧칠 일격", AoeName = "덧칠 일격", Rules = rules,
            });
            JourneyDifficulty.Apply(new[] { e.Enemies }, difficulty, new Random(7)); // 여정 난이도 (2026-12-08): 체력 · 덧칠 일격 피해만 늘어남 (1단계 = 그대로)
            return e;
        }

        // ───────── 2막 (2026-11-29) ─────────
        public const string CpuName = "커맨드 포지션 유닛 - CPU";

        /// <summary>2막 보스. 기본 수치는 강철 증기룡과 같은 틀 (체력 2600 · 공격 40)에 지도 보스 보정이 곱해짐. 광역 공격 대신 과부하 방출</summary>
        public static Encounter CpuBoss()
        {
            var e = new Encounter { Name = CpuName, Kind = "보스" };
            e.Enemies.Add(new Unit
            {
                Id = "cpu", Name = "CPU", Rgb = 0x3C7FB0, IsEnemy = true, IsBoss = true, MaxHp = 2600, Hp = 2600,
                GaugeMax = 6.0f, Gauge = 0f, AttackDamage = 40, AttackName = "지휘 사격", Cpu = new CpuCore(),
            });
            return e;
        }

        /// <summary>기믹 적으로 바꿈: 이름 앞에 기믹 이름을 붙이고 효과를 켬 (체력 · 공격 수치는 그대로)</summary>
        public static void MakeGimmick(Unit u, Gimmick g)
        {
            u.Gimmick = g;
            u.Name = GimmickName(g);
            u.Rgb = 0x6E5A8C;
        }

        /// <summary>기믹 종류 수 (None 제외)</summary>
        public const int GimmickCount = 7;

        // ───────────────────────────── 세이브 데이터 도전 (2026-11-30, 2026-12-01: 3웨이브 스테이지 13개) ─────────────────────────────
        /// <summary>
        /// 도전 스테이지의 웨이브 구성 (한 줄 = 한 스테이지 = 3웨이브). 칸 하나가 적 1기:
        ///   s 소형 드론 · d 정찰 드론 · h 호위 드론 · g 경비 기갑병 · w 순찰 보행기(정예) · k 압력 기사(정예)
        ///   뒤에 대문자가 붙으면 그 몸을 가진 2막 기믹 적: J 고철 투척기 · D 코스트 흡수기 · S 색 봉인 드론 · W 감시 장치 · L 증기 누출기 · R 손패 분쇄기 · B 녹 낙인기
        ///   DRAGON 강철 증기룡 + 정찰 드론 2 (1막 보스 웨이브 그대로) · CPU 커맨드 포지션 유닛 (2막 보스) · AMEL 아멜칸토 (최종 보스, 혼자)
        /// 여정의 웨이브는 적이 많아야 3기 → 도전은 4~6기 (아멜칸토만 혼자). 세기는 모든 스테이지가 똑같이 여정 끝의 2배이고,
        /// 뒤로 갈수록 적의 수 → 정예 → 기믹 적의 수 → 보스가 늘어남. 13스테이지는 게임의 모든 보스가 차례로 나오는 보스 러시
        /// </summary>
        static readonly (string name, string[] waves)[] ChallengeStages =
        {
            ("드론 대편대",       new[] { "s s s s",        "d d s s",         "g d d dJ" }),
            ("검문소 증원",       new[] { "d d d s",        "g d d sS",        "g g d dD" }),
            ("보행기 순찰대",     new[] { "d d d sL",       "g g d dJ",        "w g d dR" }),
            ("증기 경비 여단",    new[] { "d d d s sS",     "g g d d dD",      "w g g d gW" }),
            ("압력 기사단",       new[] { "g g d d dB",     "w g d d gL",      "k h h g gJ" }),
            ("방해 공작대",       new[] { "g g d dS dD",    "w g g gR dL",     "k w h gW gB" }),
            ("강철 증기룡 토벌",  new[] { "g g d gJ dS",    "w w g gD gL",     "DRAGON gR gW" }),
            ("쌍기사 근위대",     new[] { "w g g gW dD",    "k g g gB dS",     "k k h gJ gL" }),
            ("기계 군단",         new[] { "g g g d gS dD",  "w w g g gR dL",   "k w g g gW gB" }),
            ("지휘 중추 CPU",     new[] { "w g g d gJ dD",  "k w g gS gL gR",  "CPU h h gW gB" }),
            ("증기룡 친위대",     new[] { "w w g g gD gS",  "k k g gJ gL gB",  "DRAGON k gR gW" }),
            ("쌍두 지휘부",       new[] { "k w g g gS gD",  "DRAGON h gL gB",  "CPU k gW gR gJ" }),
            ("보스 러시",         new[] { "DRAGON k gL gR", "CPU k gW gB gD",  "AMEL" }),
        };

        /// <summary>
        /// 세이브 데이터 도전의 스테이지 (0부터, 13개). 스테이지 하나 = 3웨이브 전투 하나, 같은 스테이지는 언제나 같은 구성.
        /// 모든 적의 체력 · 공격력 = 여정 끝 수치 × ChallengeRun.Power(2배):
        /// · 보통 적 · 정예 · 기믹 적: 여정에서 가장 깊은 층(30층)의 층 보정 × 2
        /// · 강철 증기룡(과 그 호위 드론) · CPU: 지도 보스 보정 × 2. CPU의 과부하 방출 피해도 2배
        /// · 아멜칸토: 여정의 최종 보스 수치(지도 보정 없음) × 2 = 체력과 모든 공격의 피해가 2배. 전용 규칙(BossRules)은 그대로
        /// </summary>
        public static Encounter Challenge(int stage)
        {
            stage = Math.Max(0, Math.Min(ChallengeStages.Length - 1, stage));
            var (name, specs) = ChallengeStages[stage];
            return FromSpec(name, specs, ChallengeRun.Depth, ChallengeRun.Power);
        }

        /// <summary>
        /// 웨이브 구성표(ChallengeStages와 같은 표기)로 전투를 만듦. 도전 스테이지와 스토리 모드(2026-12-02)가 같이 씀.
        /// depth = 층 보정의 기준 층 (0부터), power = 그 위에 곱하는 값 (체력 · 공격력. 보스 · 아멜칸토에도 곱함)
        /// </summary>
        public static Encounter FromSpec(string name, string[] specs, int depth, float power)
        {
            var waves = new List<List<Unit>>();
            for (int w = 0; w < specs.Length; w++) waves.Add(SpecWave(specs[w], w, depth, power));
            var all = waves.SelectMany(x => x).ToList();
            var enc = new Encounter
            {
                Name = name,
                Kind = all.Any(u => u.IsBoss) ? "보스" : all.Any(u => u.IsElite) ? "정예" : "일반",
                Enemies = waves[0],
                TargetIndex = FirstTarget(waves[0]),
            };
            for (int w = 1; w < waves.Count; w++) enc.MoreWaves.Add(waves[w]);
            return enc;
        }

        static List<Unit> SpecWave(string spec, int wave, int depth, float power)
        {
            float depthHp = 1f + DepthHp * depth, depthDmg = 1f + DepthDamage * depth;
            var units = new List<Unit>();
            int lined = 0; // 보스 웨이브에 딸려 오지 않은 적의 수 (행동 게이지를 엇갈리게)
            foreach (var token in spec.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                List<Unit> part;
                switch (token)
                {
                    case "DRAGON": part = Prototype().Enemies; Scale(part, MapBossHp, MapBossDamage); break;
                    case "CPU": part = CpuBoss().Enemies; Scale(part, MapBossHp, MapBossDamage); break;
                    case "AMEL": part = FinalBoss().Enemies; break; // 여정에서도 지도 보스 보정이 없음
                    default:
                        var body = ChallengeBody(token[0]);
                        body.Gauge = lined++ * 0.9f % 3.6f;
                        part = new List<Unit> { body };
                        Scale(part, depthHp, depthDmg);
                        if (token.Length > 1) MakeGimmick(body, ChallengeGimmick(token[1]));
                        break;
                }
                Scale(part, power, power); // 도전은 여정 끝 수치의 2배
                foreach (var x in part)
                {
                    if (x.Cpu != null) x.Cpu.OverloadDamage = (int)Math.Round(x.Cpu.OverloadDamage * power);
                    if (x.Rules != null) // 아멜칸토의 공격은 행동 순서표에 있음. 자힐 · 흡수 회복은 최대 체력의 비율이라 체력과 함께 늘어남
                        foreach (var m in x.Rules.Pattern) m.Damage = (int)Math.Round(m.Damage * power);
                }
                units.AddRange(part);
            }
            // 같은 이름이 여럿이면 A · B · C를 붙임 (원래 붙어 있던 글자는 떼고 다시)
            foreach (var x in units)
                if (x.Name.Length > 2 && x.Name[x.Name.Length - 2] == ' ' && x.Name[x.Name.Length - 1] >= 'A' && x.Name[x.Name.Length - 1] <= 'Z')
                    x.Name = x.Name.Substring(0, x.Name.Length - 2);
            foreach (var same in units.GroupBy(x => x.Name).Where(x => x.Count() > 1).ToList())
            {
                int k = 0;
                foreach (var x in same) x.Name += " " + (char)('A' + k++);
            }
            for (int i = 0; i < units.Count; i++) units[i].Id = $"w{wave + 1}_{i}_{units[i].Id}";
            return units;
        }

        static Unit ChallengeBody(char c)
        {
            switch (c)
            {
                case 's': return Drone("s", "소형 드론", 80, 4.5f, 0f, 9);
                case 'd': return Drone("d", "정찰 드론", 120, 4.5f, 0f, 12);
                case 'h': return Drone("h", "호위 드론", 160, 4.5f, 0f, 13);
                case 'g': return Guard("g", "경비 기갑병", 0f);
                case 'w': return ForJourney(2).Enemies.First(u => u.Id == "walker");
                case 'k': return ForJourney(4).Enemies.First(u => u.Id == "knight");
                case 't': return Tutorial().Enemies.First(u => u.Id == "t_drone");   // 훈련 드론 (스토리 프롤로그, 2026-12-02)
                case 'o': return Tutorial(600).Enemies.First(u => u.Id == "t_golem"); // 훈련용 증기 골렘 (정예)
                default: throw new ArgumentException($"도전 스테이지: 모르는 적 '{c}'");
            }
        }

        static Gimmick ChallengeGimmick(char c)
        {
            switch (c)
            {
                case 'J': return Gimmick.Junk;
                case 'D': return Gimmick.Drain;
                case 'S': return Gimmick.Seal;
                case 'W': return Gimmick.Watcher;
                case 'L': return Gimmick.Leak;
                case 'R': return Gimmick.Shredder;
                case 'B': return Gimmick.Brander;
                default: throw new ArgumentException($"도전 스테이지: 모르는 기믹 '{c}'");
            }
        }

        public static string GimmickName(Gimmick g)
        {
            switch (g)
            {
                case Gimmick.Shredder: return "손패 분쇄기";
                case Gimmick.Brander: return "녹 낙인기";
                case Gimmick.Junk: return "고철 투척기";
                case Gimmick.Drain: return "코스트 흡수기";
                case Gimmick.Seal: return "색 봉인 드론";
                case Gimmick.Watcher: return "감시 장치";
                case Gimmick.Leak: return "증기 누출기";
                default: return "";
            }
        }

        public static string GimmickDesc(Gimmick g)
        {
            switch (g)
            {
                case Gimmick.Shredder: return "공격하면 손패 1장을 무작위로 버림";
                case Gimmick.Brander: return "공격하면 녹슨 낙인(사용 시 소멸 저주)을 손패나 덱에";
                case Gimmick.Junk: return "공격하면 손패에 고철 더미 (낼 수 없음, 12초 뒤 사라짐)";
                case Gimmick.Drain: return "공격하면 코스트 1.5를 빼앗음";
                case Gimmick.Seal: return "공격하면 손패의 한 색을 4초 동안 봉인";
                case Gimmick.Watcher: return "카드를 8장 낼 때마다 행동 게이지가 바로 참";
                case Gimmick.Leak: return "살아 있는 동안 코스트 회복 -25%";
                default: return "";
            }
        }

        static Unit Guard(string id, string name, float start) => new Unit
        {
            Id = id, Name = name, Rgb = 0x6A7A8C, IsEnemy = true, MaxHp = 300, Hp = 300,
            GaugeMax = 5.5f, Gauge = start, AttackDamage = 20, AttackName = "방패 밀치기",
            WeakType = DamageType.Burn, AttackStatus = Status.Corrode, // 2026-11-29: 소각 약점 · 공격에 부식
        };

        // ───────────────────────────── 여정 지도 (2026-11-21) ─────────────────────────────

        /// <summary>일반 전투는 난이도마다 적 구성이 이만큼 있음 (0 = 고정 5전과 같은 구성)</summary>
        public const int NormalVariants = 2;

        /// <summary>한 전투의 웨이브는 최대 3개</summary>
        public const int MaxWaves = 3;
        /// <summary>
        /// 지도의 층이 하나 깊어질 때마다 적 체력 · 공격력이 이만큼 늘어남 (보스 웨이브 제외. 15층의 앞 웨이브는 체력 6.6배 · 공격력 2.7배).
        /// 2026-11-22: 여정이 15층으로 길어지면서 카드 · 강화가 훨씬 많이 쌓여 +4% / +2%로는 보스 뒤에도 체력이 94~100% 남았음
        /// → 여러 값을 자동 여정으로 비교해서 +40% / +12%로 (Docs/GameDesign_CoreLoop.md 3-8). 비교할 때 바꿔 가며 돌리려고 상수가 아니라 변수
        /// </summary>
        public static float DepthHp = 0.40f, DepthDamage = 0.12f;
        /// <summary>지도 여정의 보스 웨이브(강철 증기룡과 호위 드론)에 곱하는 값: 체력 5배 (2600 → 13000) · 공격력 2배. 지도가 없는 고정 5전의 보스는 그대로</summary>
        public static float MapBossHp = 5f, MapBossDamage = 2f;

        /// <summary>
        /// 지도 칸의 적 구성 (2026-11-22: 웨이브 2~3개). overtime은 보스를 잡은 뒤의 연장전 횟수.
        /// 마지막 웨이브가 그 칸의 "본대"이고, 앞 웨이브는 그보다 한 단계씩 약한 무리:
        /// - 일반 (난이도 t): … → t-1 → t
        /// - 정예: … → 난이도 2 → 정예 (압력 기사)
        /// - 보스: 난이도 2 → 난이도 3 → 보스 (강철 증기룡)
        /// 같은 칸은 몇 번을 불러도 같은 구성 (칸의 Seed로 정함)
        /// </summary>
        public static Encounter ForNode(MapNode node, int overtime = 0, int difficulty = JourneyDifficulty.Min)
        {
            if (node == null) return ForJourney(1);
            var rng = new Random(node.Seed);
            int waves = Math.Max(1, Math.Min(MaxWaves, node.Waves));
            float hp = 1f + DepthHp * node.Depth, dmg = 1f + DepthDamage * node.Depth; // 2막은 1막 층 보정에 이어서 (16~30층)

            Encounter last;
            int lastTier;       // 마지막 웨이브를 난이도로 치면 (앞 웨이브는 여기서 한 단계씩 내려감)
            switch (node.Kind)
            {
                case NodeKind.Boss:
                    last = node.Act >= 2 ? CpuBoss() : ForJourney(JourneyLength + overtime); // 보스는 층 보정 대신 지도 보스 보정 + 연장전 보정. 2막 보스는 CPU
                    Scale(last.Enemies, MapBossHp, MapBossDamage);
                    if (node.Act >= 2 && overtime > 0) Scale(last.Enemies, 1f + 0.15f * overtime, 1f + 0.15f * overtime); // CPU는 ForJourney의 연장전 보정을 거치지 않아서 따로 (2026-11-30: 연장전 · 도전 보스)
                    lastTier = 4;
                    hp *= 1f + 0.15f * overtime;
                    dmg *= 1f + 0.15f * overtime;
                    break;
                case NodeKind.Elite:
                    last = ForJourney(4);
                    Scale(last.Enemies, hp, dmg);
                    lastTier = 3;
                    break;
                default:
                    last = Normal(node.Tier, node.Variant);
                    Scale(last.Enemies, hp, dmg);
                    lastTier = Math.Max(1, Math.Min(3, node.Tier));
                    break;
            }

            var all = new List<List<Unit>>();
            for (int i = 0; i < waves - 1; i++)
            {
                var pack = Pack(lastTier - (waves - 1 - i), rng);
                Scale(pack, hp, dmg);
                all.Add(pack);
            }
            all.Add(last.Enemies);
            for (int i = 0; i < all.Count; i++)
                foreach (var u in all[i]) u.Id = $"w{i + 1}_{u.Id}";

            // 여정 난이도 (2026-12-08): 적 증원. 증원 적도 그 칸의 층 보정을 받음
            if (difficulty > JourneyDifficulty.Min)
            {
                var drng = new Random(unchecked(node.Seed * 31 + difficulty));
                for (int i = 0; i < all.Count; i++)
                {
                    var wave = all[i];
                    var add = new List<Unit>();
                    if (JourneyDifficulty.Has(difficulty, JourneyDifficulty.EliteEscort) && wave.Any(u => u.IsElite && !u.IsBoss))
                        add.Add(Drone("dx", "호위 드론", 160, 4.5f, 0.8f, 13));
                    if (JourneyDifficulty.Has(difficulty, JourneyDifficulty.BossGuard) && wave.Any(u => u.IsBoss))
                    {
                        var knight = ForJourney(4).Enemies.First(u => u.Id == "knight");
                        knight.Id = "kx"; knight.Gauge = 1.5f;
                        add.Add(knight);
                    }
                    if (JourneyDifficulty.Has(difficulty, JourneyDifficulty.Reinforce) && i == all.Count - 1) add.Add(Guard("gx", "증원 기갑병", 2.0f));
                    if (add.Count == 0) continue;
                    Scale(add, hp, dmg);
                    foreach (var u in add) u.Id = $"w{i + 1}_{u.Id}";
                    wave.AddRange(add);
                }
                JourneyDifficulty.Apply(all, difficulty, drng);
            }

            int gimmicks = JourneyDifficulty.GimmicksPerWave(node.Act, node.Kind, difficulty); // 2막: 웨이브마다 보스가 아닌 적 1기가 기믹 적으로 (2026-11-29). 난이도 7부터 1막 정예 · 보스도, 14부터 2막 1기 더
            foreach (var wave in all)
                for (int g = 0; g < gimmicks; g++)
                {
                    var cands = wave.Where(u => !u.IsBoss && u.Cpu == null && u.Gimmick == Gimmick.None).ToList();
                    if (cands.Count == 0) break;
                    MakeGimmick(cands[rng.Next(cands.Count)], (Gimmick)(1 + rng.Next(GimmickCount))); // 2026-11-30: 손패 분쇄기 · 녹 낙인기 포함 7종
                }
            var enc = new Encounter { Name = last.Name, Kind = last.Kind, Enemies = all[0] };
            for (int i = 1; i < all.Count; i++) enc.MoreWaves.Add(all[i]);
            enc.TargetIndex = all.Count == 1 ? last.TargetIndex : FirstTarget(all[0]);
            return enc;
        }

        /// <summary>앞 웨이브로 나오는 무리. tier 0 이하는 소형 드론 2기, 1~3은 일반 전투의 그 난이도 구성 중 하나</summary>
        static List<Unit> Pack(int tier, Random rng)
        {
            if (tier <= 0)
                return new List<Unit>
                {
                    Drone("s1", "소형 드론 A", 80, 4.5f, 1.0f, 9),
                    Drone("s2", "소형 드론 B", 80, 4.5f, 2.5f, 9),
                };
            return Normal(Math.Min(3, tier), rng.Next(NormalVariants)).Enemies;
        }

        static void Scale(List<Unit> units, float hp, float dmg)
        {
            foreach (var u in units)
            {
                u.MaxHp = u.Hp = Math.Max(1, (int)Math.Round(u.MaxHp * hp));
                u.AttackDamage = (int)Math.Round(u.AttackDamage * dmg);
                u.AoeDamage = (int)Math.Round(u.AoeDamage * dmg);
            }
        }

        /// <summary>웨이브가 시작될 때 처음 대상으로 잡을 적: 보스 → 정예 → 맨 앞</summary>
        public static int FirstTarget(List<Unit> units)
        {
            int i = units.FindIndex(u => u.IsBoss);
            if (i < 0) i = units.FindIndex(u => u.IsElite);
            return Math.Max(0, i);
        }

        // ───────── 웨이브 알림 문구 ─────────
        /// <summary>웨이브 알림의 큰 글자. 마지막 웨이브는 항상 FINAL WAVE</summary>
        public static string WaveTitle(int wave, int total)
        {
            if (wave >= total - 1) return "FINAL WAVE";
            return wave == 0 ? "FIRST WAVE" : "SECOND WAVE";
        }

        /// <summary>웨이브 알림의 작은 글자: 전투 종류(일반 / 정예 / 보스)와 몇 번째 웨이브인지에 따라 "go"가 들어간 한마디</summary>
        public static string WaveCheer(string kind, int wave, int total)
        {
            int at = wave >= total - 1 ? 2 : wave == 0 ? 0 : 1; // 처음 / 중간 / 마지막
            string[] lines;
            if (kind == "보스") lines = new[] { "HERE WE GO", "NO GOING BACK", "GO ALL OUT" };
            else if (kind == "정예") lines = new[] { "READY, SET, GO", "DON'T LET GO", "GO FOR BROKE" };
            else lines = new[] { "EASY TO GO", "JUST KEEP GOING", "ONE MORE TO GO" };
            return lines[at];
        }

        /// <summary>
        /// 일반 전투. tier 1~3은 고정 5전의 1~3전과 같은 세기이고, variant 1은 체력 · 공격력 합이 비슷한 다른 구성
        /// </summary>
        public static Encounter Normal(int tier, int variant)
        {
            tier = Math.Max(1, Math.Min(3, tier));
            if (variant <= 0) return ForJourney(tier);
            switch (tier)
            {
                case 1:
                {
                    var e = new Encounter { Name = "드론 삼각 편대", Kind = "일반" };
                    e.Enemies.Add(Drone("d1", "소형 드론 A", 80, 4.5f, 0.5f, 9));
                    e.Enemies.Add(Drone("d2", "소형 드론 B", 80, 4.5f, 2.0f, 9));
                    e.Enemies.Add(Drone("d3", "소형 드론 C", 80, 4.5f, 3.5f, 9));
                    return e;
                }
                case 2:
                {
                    var e = new Encounter { Name = "검문소 초병", Kind = "일반", TargetIndex = 1 };
                    e.Enemies.Add(Drone("d1", "정찰 드론", 130, 4.5f, 2.0f, 12));
                    e.Enemies.Add(Guard("g1", "경비 기갑병", 0.5f));
                    return e;
                }
                default:
                {
                    var e = new Encounter { Name = "보행기 호위대", Kind = "일반", TargetIndex = 1 };
                    e.Enemies.Add(Guard("g1", "경비 기갑병", 2.5f));
                    e.Enemies.Add(new Unit
                    {
                        Id = "walker", Name = "순찰 보행기", Rgb = 0x8C7A5A, IsEnemy = true, IsElite = true, MaxHp = 340, Hp = 340,
                        GaugeMax = 5.5f, Gauge = 0f, AttackDamage = 20, AttackName = "다리 찍기", AoeDamage = 15, AoeEvery = 4, AoeName = "증기 분사",
                        WeakType = DamageType.Blunt, AoeStatus = Status.Crack, // 2026-11-29: 타격 약점 · 광역에 균열
                    });
                    e.Enemies.Add(Drone("d1", "정찰 드론", 120, 4.5f, 1.5f, 12));
                    return e;
                }
            }
        }
    }
}
