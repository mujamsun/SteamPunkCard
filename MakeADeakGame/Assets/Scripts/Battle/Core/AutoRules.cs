using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle
{
    /// <summary>오토 전투 두뇌. 기본 오토(AutoPlayer)와 플레이어가 짠 규칙 오토(RuleAutoPlayer)가 구현.</summary>
    public interface IAutoBrain
    {
        string Name { get; }
        void Update(Battle b, float dt);
        /// <summary>초강화에서 이 오토가 고를 선택지. 실제 게임에서는 오토여도 멈추고 플레이어가 고르며,
        /// 이 값은 선택 화면의 "오토 추천" 표시에 쓰임 (시뮬레이션에서는 Update가 바로 이 값으로 고름)</summary>
        DivineKind PickDivine(CardDef def);
    }

    public enum AutoCondition
    {
        Always,             // 항상
        CostAtLeast,        // 보유 코스트 N 이상
        CostAtMost,         // 보유 코스트 N 이하
        KeepCostAfter,      // 사용 후 코스트 N 이상 남음
        LowestAllyHpBelow,  // 아군 최저 체력 N% 이하
        OverchargeAtLeast,  // 탄약 응집 N 이상
        OverchargeAtMost,   // 탄약 응집 N 이하
        HandAtLeast,        // 손패 N장 이상
        HandAtMost,         // 손패 N장 이하
        BossGaugeAtLeast,   // 보스 행동 게이지 N% 이상
        OverclockOff,       // 오버클럭이 꺼져 있을 때
        LeaderCooldownAtLeast, // 리더 스킬 대기 N초 이상
        TargetWeak,         // 대상이 이 카드의 약점 상태일 때
        // 저장 데이터에 숫자로 들어가므로 새 조건은 항상 맨 뒤에 추가
        FuelAtLeast,        // 연료 N 이상 (비스티)
        FuelAtMost,         // 연료 N 이하
        InversionAtMost,    // [반전] N 이하 (루시프)
        TopEnemyGaugeAtLeast, // 행동 게이지가 가장 높은 적의 게이지 N% 이상 (루시프 정적 변심)
        CardBuffOff,        // 이 카드의 지속 효과가 꺼져 있을 때 (오버클럭 · 불사 연결 · 스필디 카드. 지속 효과가 없는 카드는 항상)
        PartyBuffsAtLeast,  // 아군 전체 지속 효과가 N개 이상 걸려 있을 때 (스필디 효과 확장)
        PartyBuffEndsWithin, // 아군 전체 지속 효과 중 하나가 N초 안에 끝날 때 (스필디 기간 갱신)
        SameCardAtLeast,    // 손에 이 카드(묶음이면 묶음에 맞는 카드)가 N장 이상 (2026-11-29)
    }

    /// <summary>카드를 낼 때 오토가 고를 대상 적 (프리셋에 하나, 2026-11-29). 저장 데이터에 숫자로 들어가므로 새 값은 맨 뒤에</summary>
    public enum AutoTargetPick { Current, LowestHp, WeakFirst, HighestGauge }

    public enum AutoLeaderMode { WhenReady, OnlyWithShuffle, Manual }
    // 저장 데이터에 숫자로 들어가므로 새 값은 항상 맨 뒤에 추가
    public enum AutoJokerPick { ShuffleFirst, RuleOrder, HighestCost, UltimateFirst, Random, Specific }
    public enum AutoDivinePick { Recommended, DiscardCost, CostCut, Power } // 2026-12-05: 추가 드로우 삭제 (저장된 4는 자동 추천으로 읽힘)

    [Serializable]
    public class AutoRule
    {
        public string target = AutoTargets.Any;   // 카드 id 또는 "@any", "@derivative", "@red" …
        public AutoCondition condition = AutoCondition.Always;
        public int value;
        public bool enabled = true;
        /// <summary>두 번째 조건 (2026-11-29). hasSecond가 켜져 있을 때만 봄. joinOr = 또는, 아니면 그리고</summary>
        public bool hasSecond;
        public bool joinOr;
        public AutoCondition condition2 = AutoCondition.Always;
        public int value2;

        public AutoRule() { }
        public AutoRule(string target, AutoCondition condition = AutoCondition.Always, int value = 0)
        {
            this.target = target;
            this.condition = condition;
            this.value = value;
        }
    }

    [Serializable]
    public class AutoPreset
    {
        public const int MaxRules = 40;
        public const int JokerCardSlots = 3;

        public string name = "슬롯";
        public List<AutoRule> rules = new List<AutoRule>();
        public AutoLeaderMode leaderMode = AutoLeaderMode.WhenReady;
        public bool shuffleLeftBeforeLeader = true;
        public AutoJokerPick jokerPick = AutoJokerPick.ShuffleFirst;
        /// <summary>조커로 가져올 카드를 직접 고름 (jokerPick = Specific일 때). 카드 id를 1순위부터, 빈 칸은 ""</summary>
        public List<string> jokerCards = new List<string>();
        public AutoDivinePick divinePick = AutoDivinePick.Recommended;
        /// <summary>카드를 낼 때 고를 대상 적 (2026-11-29)</summary>
        public AutoTargetPick targetPick = AutoTargetPick.Current;

        // ───────── 버리기 명령 (2026-11-29). 하나라도 맞으면 버리기 명령이 준비됐을 때 사용 ─────────
        /// <summary>최종 보스(아멜칸토)의 손패 소멸 직전에 버려서 버린 패로 살림</summary>
        public bool discardOnPurge = true;
        /// <summary>손에 저주가 N장 이상인데 낼 코스트가 없을 때</summary>
        public bool discardCurse = true;
        public int discardCurseN = 2;
        /// <summary>손패가 N장 이상인데 규칙에 맞는 낼 카드가 없을 때</summary>
        public bool discardHand = true;
        public int discardHandN = 12;
        /// <summary>버리기 장비(폐기 환원로 · 고속 분류기)를 낀 전투원이 있으면 준비될 때마다</summary>
        public bool discardWithGear = true;

        /// <summary>조커 카드 칸을 JokerCardSlots개로 맞춤 (예전 저장 데이터에는 이 목록이 없음)</summary>
        public List<string> EnsureJokerCards()
        {
            if (jokerCards == null) jokerCards = new List<string>();
            while (jokerCards.Count < JokerCardSlots) jokerCards.Add("");
            return jokerCards;
        }

        /// <summary>기본 오토와 비슷하게 동작하는 시작용 규칙. availableIds를 주면 그 카드에 대한 규칙만 남김 (파티에 없는 캐릭터 규칙은 뺌)</summary>
        public static List<AutoRule> TemplateRules(ICollection<string> availableIds = null)
        {
            var all = new List<AutoRule>
            {
                new AutoRule(CardLibrary.TripleId), // 나유시우스 트리플 (같은 파생 카드 3장이 합쳐진 0코스트 카드)
                new AutoRule(CardLibrary.FullRepairId), // 이소카 완전 수복 (연쇄 수복 5장이 합쳐진 0코스트 카드)
                new AutoRule("d_trick"),
                new AutoRule("d_deal"),
                new AutoRule("d_redraw"),
                new AutoRule("d_press"),
                new AutoRule("d_revi"),
                new AutoRule("m_kit", AutoCondition.LowestAllyHpBelow, 60),
                new AutoRule("s_link", AutoCondition.LowestAllyHpBelow, 40),
                new AutoRule("s_chain", AutoCondition.LowestAllyHpBelow, 70),
                // 루시프: [반전]이 비면 바로 채우고, 게이지가 60% 넘은 적은 뒤집어서 10~40%로. 결손 환산은 아군이 꽤 다쳤을 때
                new AutoRule("l_invert", AutoCondition.InversionAtMost, 0),
                new AutoRule("l_static", AutoCondition.TopEnemyGaugeAtLeast, 60),
                new AutoRule("l_deficit", AutoCondition.LowestAllyHpBelow, 60),
                new AutoRule("l_equal"),
                new AutoRule("c_cannon", AutoCondition.OverchargeAtLeast, 6),
                // 비스티: 난망질은 연료 60 이상이어야 낼 수 있어서 조건 없이 두면 준비되는 대로 사용. 설상가상은 그 직전에
                new AutoRule("b_crack", AutoCondition.FuelAtLeast, BattleConfig.HammerFuelNeed - BattleConfig.CrackFuelGain), // 설상가상이 연료 12라 48부터
                new AutoRule("b_hammer"),
                // 손패가 찼거나 (7장 이상) 코스트가 넘치면 엔진 카드보다 공격 먼저.
                // 드로우가 많은 파티는 이게 없으면 드로우 카드만 돌리다가 공격 카드를 한 번도 못 냄 (2026-11-20 시뮬레이션)
                new AutoRule("c_shock", AutoCondition.HandAtLeast, BattleConfig.BaseHandLimit),
                new AutoRule("c_load", AutoCondition.HandAtLeast, BattleConfig.BaseHandLimit),
                new AutoRule("c_shock", AutoCondition.CostAtLeast, (int)BattleConfig.CostSoftCap),
                new AutoRule("c_load", AutoCondition.CostAtLeast, (int)BattleConfig.CostSoftCap),
                new AutoRule("r_overclock", AutoCondition.OverclockOff),
                // 스필디: 효과 확장은 지속 효과가 2개 이상 걸렸을 때. 카드 3종은 꺼져 있으면 켜고, 지속 효과가 곧 끝나면 아무거나 써서 기간 갱신
                new AutoRule("p_extend", AutoCondition.PartyBuffsAtLeast, 2),
                new AutoRule("p_inner", AutoCondition.CardBuffOff),
                new AutoRule("p_echo", AutoCondition.CardBuffOff),
                new AutoRule("p_critical", AutoCondition.CardBuffOff),
                new AutoRule("p_inner", AutoCondition.PartyBuffEndsWithin, 4),
                new AutoRule("p_echo", AutoCondition.PartyBuffEndsWithin, 4),
                new AutoRule("p_critical", AutoCondition.PartyBuffEndsWithin, 4),
                new AutoRule("r_update", AutoCondition.CardBuffOff), // 2026-12-05: 기관 최신화는 지속 효과 (파생 카드가 소멸할 때마다 코스트 회복)
                new AutoRule("r_valve", AutoCondition.CostAtMost, 10),
                new AutoRule("n_draw"),
                // 콜스틴: 전파 증폭을 먼저 써서 다음 드로우 카드에 얹음. 대량 발주는 내고도 코스트가 3 남을 때 (손에 있으면 점점 싸짐)
                new AutoRule("k_amp"),
                new AutoRule("k_signal"),
                new AutoRule("k_bypass"),
                new AutoRule("k_order", AutoCondition.KeepCostAfter, 3),
                new AutoRule("b_fuel"),
                new AutoRule("b_boost", AutoCondition.CostAtLeast, 5),
                new AutoRule("n_joker"),
                new AutoRule("r_tune"),
                // 마리엔: 방호 강화(지속 효과)를 먼저 켜 두고 응급 준비로 캡슐을 넣으면 캡슐이 터질 때마다 보호막도 나옴
                new AutoRule("m_guard", AutoCondition.CardBuffOff),
                new AutoRule("m_aid"),
                new AutoRule("c_shock"),
                new AutoRule("c_compress", AutoCondition.OverchargeAtMost, 8),
                new AutoRule("m_curtain", AutoCondition.BossGaugeAtLeast, 60),
                new AutoRule("l_invert", AutoCondition.InversionAtMost, 1),
                new AutoRule("c_load"),
                // 셔플은 리더 스킬(리셔플)로 돌려받는 게 기본이라 맨 아래, 손패가 거의 비었을 때만 직접 사용
                new AutoRule("n_shuffle", AutoCondition.HandAtMost, 2),
                // 손패가 거의 가득이면 (12장 이상) 아무 카드나 내서 자리를 비움. 손패가 15장이면 새로 뽑은 카드가 전부 버린 패로 가서 공격 카드가 손에 못 들어옴
                new AutoRule(AutoTargets.Any, AutoCondition.HandAtLeast, 12),
            };
            if (availableIds == null) // 기본덱 기준
            {
                var party = CardLibrary.PrototypeParty();
                availableIds = party.SelectMany(ch => ch.Cards).Concat(CardLibrary.DerivativesOf(party)).Select(d => d.Id).ToList();
            }
            var list = all.Where(r => r.target.StartsWith("@") || availableIds.Contains(r.target)).ToList(); // 묶음 대상(@any 등)은 파티와 상관없이 남김
            if (list.Count > MaxRules) list = list.Take(MaxRules).ToList();
            return list;
        }
    }

    [Serializable]
    public class AutoPresetBook
    {
        public const int SlotCount = 3;
        public List<AutoPreset> slots = new List<AutoPreset>();
        public int active = -1; // -1 = 기본 오토

        public void EnsureSlots()
        {
            if (slots == null) slots = new List<AutoPreset>();
            while (slots.Count < SlotCount) slots.Add(new AutoPreset { name = $"슬롯 {slots.Count + 1}" });
            if (active >= SlotCount) active = -1;
        }

        static readonly string[] DerivativeOrder = { "d_trick", "d_deal", "d_redraw", "d_press", "d_revi" };

        /// <summary>
        /// 예전 저장 데이터의 "모든 파생 카드" 규칙을 파생 카드 5종 각각의 규칙으로 풀어 줌.
        /// 조건·값·켜기 상태는 그대로 복사. 바뀐 게 있으면 true
        /// </summary>
        public bool MigrateDerivativeGroup()
        {
            bool changed = false;
            foreach (var p in slots)
            {
                if (p?.rules == null) continue;
                for (int i = p.rules.Count - 1; i >= 0; i--)
                {
                    var r = p.rules[i];
                    if (r == null || r.target != AutoTargets.Derivative) continue;
                    p.rules.RemoveAt(i);
                    int insert = i;
                    foreach (var id in DerivativeOrder)
                    {
                        if (p.rules.Count >= AutoPreset.MaxRules) break;
                        p.rules.Insert(insert++, new AutoRule(id, r.condition, r.value) { enabled = r.enabled });
                    }
                    changed = true;
                }
            }
            return changed;
        }

        public IAutoBrain CreateActiveBrain()
        {
            EnsureSlots();
            return active < 0 ? (IAutoBrain)new AutoPlayer() : new RuleAutoPlayer(slots[active]);
        }
    }

    /// <summary>규칙 대상: 특정 카드 id 또는 묶음</summary>
    public static class AutoTargets
    {
        public const string Any = "@any";
        public const string Derivative = "@derivative";
        public const string Red = "@red";
        public const string Blue = "@blue";
        public const string Green = "@green";
        public const string Yellow = "@yellow";
        public const string Purple = "@purple";

        // 고르기 창에 보이는 묶음. 파생 카드는 묶음 대신 하나하나 고르게 함 (Derivative는 예전 저장 데이터 호환용으로만 남김)
        public static readonly string[] Groups = { Any, Red, Blue, Green, Yellow, Purple };

        public static bool Matches(string target, CardDef def)
        {
            switch (target)
            {
                case Any: return true;
                case Derivative: return def.IsDerivative;
                case Red: return def.Color == CardColor.Red;
                case Blue: return def.Color == CardColor.Blue;
                case Green: return def.Color == CardColor.Green;
                case Yellow: return def.Color == CardColor.Yellow;
                case Purple: return def.Color == CardColor.Purple;
                default: return def.Id == target;
            }
        }

        public static string Label(string target, IEnumerable<CardDef> known)
        {
            switch (target)
            {
                case Any: return "아무 카드";
                case Derivative: return "모든 파생 카드";
                case Red: return "빨강 카드";
                case Blue: return "파랑 카드";
                case Green: return "초록 카드";
                case Yellow: return "노랑 카드";
                case Purple: return "보라 카드";
            }
            var def = known.FirstOrDefault(d => d.Id == target);
            return def != null ? def.Name : target;
        }
    }

    /// <summary>조건 이름과 값 범위 (편집 화면용)</summary>
    public static class AutoConditionInfo
    {
        public static string Label(AutoCondition c, int v)
        {
            switch (c)
            {
                case AutoCondition.Always: return "항상";
                case AutoCondition.CostAtLeast: return $"보유 코스트 {v} 이상";
                case AutoCondition.CostAtMost: return $"보유 코스트 {v} 이하";
                case AutoCondition.KeepCostAfter: return $"사용 후 코스트 {v} 이상 남을 때";
                case AutoCondition.LowestAllyHpBelow: return $"아군 최저 체력 {v}% 이하";
                case AutoCondition.OverchargeAtLeast: return $"탄약 응집 {v} 이상";
                case AutoCondition.OverchargeAtMost: return $"탄약 응집 {v} 이하";
                case AutoCondition.HandAtLeast: return $"손패 {v}장 이상";
                case AutoCondition.HandAtMost: return $"손패 {v}장 이하";
                case AutoCondition.BossGaugeAtLeast: return $"보스 행동 게이지 {v}% 이상";
                case AutoCondition.OverclockOff: return "오버클럭이 꺼져 있을 때";
                case AutoCondition.LeaderCooldownAtLeast: return $"리더 스킬 대기 {v}초 이상";
                case AutoCondition.TargetWeak: return "대상이 약점 상태일 때";
                case AutoCondition.FuelAtLeast: return $"연료 {v} 이상";
                case AutoCondition.FuelAtMost: return $"연료 {v} 이하";
                case AutoCondition.InversionAtMost: return $"반전 {v} 이하";
                case AutoCondition.TopEnemyGaugeAtLeast: return $"가장 높은 적 행동 게이지 {v}% 이상";
                case AutoCondition.CardBuffOff: return "이 카드의 지속 효과가 꺼져 있을 때";
                case AutoCondition.PartyBuffsAtLeast: return $"아군 전체 지속 효과 {v}개 이상";
                case AutoCondition.PartyBuffEndsWithin: return $"아군 전체 지속 효과가 {v}초 안에 끝날 때";
                case AutoCondition.SameCardAtLeast: return $"손에 이 카드 {v}장 이상";
                default: return c.ToString();
            }
        }

        public static bool HasValue(AutoCondition c) =>
            c != AutoCondition.Always && c != AutoCondition.OverclockOff && c != AutoCondition.TargetWeak && c != AutoCondition.CardBuffOff;

        /// <summary>(최소, 최대, 증감 단위, 기본값)</summary>
        public static (int min, int max, int step, int def) Range(AutoCondition c)
        {
            switch (c)
            {
                case AutoCondition.CostAtLeast:
                case AutoCondition.CostAtMost: return (0, 40, 1, 5);
                case AutoCondition.KeepCostAfter: return (0, 20, 1, 9);
                case AutoCondition.LowestAllyHpBelow:
                case AutoCondition.BossGaugeAtLeast:
                case AutoCondition.TopEnemyGaugeAtLeast: return (0, 100, 10, 50);
                case AutoCondition.InversionAtMost: return (0, 10, 1, 0);
                case AutoCondition.PartyBuffsAtLeast: return (1, 6, 1, 2);
                case AutoCondition.PartyBuffEndsWithin: return (1, 20, 1, 4);
                case AutoCondition.OverchargeAtLeast:
                case AutoCondition.OverchargeAtMost: return (0, 20, 1, 5);
                case AutoCondition.HandAtLeast:
                case AutoCondition.HandAtMost: return (0, 15, 1, 4);
                case AutoCondition.SameCardAtLeast: return (1, 15, 1, 2);
                case AutoCondition.LeaderCooldownAtLeast: return (0, 50, 5, 20);
                case AutoCondition.FuelAtLeast:
                case AutoCondition.FuelAtMost: return (0, BattleConfig.HammerFuelNeed * 2, 3, BattleConfig.HammerFuelNeed - BattleConfig.CrackFuelGain); // 2026-11-21: 연료 3배에 맞춰 0~40 (1씩) → 0~120 (3씩)
                default: return (0, 0, 1, 0);
            }
        }

        public static string LeaderLabel(AutoLeaderMode m)
        {
            switch (m)
            {
                case AutoLeaderMode.WhenReady: return "준비되면 바로 사용";
                case AutoLeaderMode.OnlyWithShuffle: return "셔플이 손에 있을 때만";
                default: return "사용 안 함 (직접 누름)";
            }
        }

        public static string JokerLabel(AutoJokerPick p)
        {
            switch (p)
            {
                case AutoJokerPick.ShuffleFirst: return "셔플 우선";
                case AutoJokerPick.RuleOrder: return "규칙 순서대로";
                case AutoJokerPick.HighestCost: return "가장 비싼 카드";
                case AutoJokerPick.UltimateFirst: return "필살기 우선";
                case AutoJokerPick.Specific: return "직접 고른 카드";
                default: return "무작위";
            }
        }

        public static string TargetLabel(AutoTargetPick p)
        {
            switch (p)
            {
                case AutoTargetPick.LowestHp: return "체력이 가장 낮은 적";
                case AutoTargetPick.WeakFirst: return "약점인 적 우선";
                case AutoTargetPick.HighestGauge: return "행동 게이지가 가장 높은 적";
                default: return "지금 대상 그대로";
            }
        }

        public static string DivineLabel(AutoDivinePick p)
        {
            switch (p)
            {
                case AutoDivinePick.DiscardCost: return "항상 버려짐 / 돌아감 회수";
                case AutoDivinePick.CostCut: return "항상 코스트 절감";
                case AutoDivinePick.Power: return "항상 계수 강화";
                default: return "자동 추천";
            }
        }
    }

    /// <summary>
    /// 플레이어가 짠 규칙으로 움직이는 오토.
    /// 규칙을 위에서부터 확인해서, 조건을 만족하고 낼 수 있는 첫 카드를 사용 (손패 왼쪽부터 찾음).
    /// </summary>
    public class RuleAutoPlayer : IAutoBrain
    {
        public float Interval = 0.45f;
        readonly AutoPreset preset;
        readonly Random rng = new Random();
        float timer;

        public RuleAutoPlayer(AutoPreset preset)
        {
            this.preset = preset;
        }

        public string Name => preset.name;

        public void Update(Battle b, float dt)
        {
            if (b.Result != BattleResult.None) return;

            if (b.CurrentChoice is JokerChoice) { b.ResolveJoker(PickJoker(b)); return; }
            if (b.CurrentChoice is DivineChoice dc) { b.ResolveDivine(PickDivine(dc.Card)); return; }
            if (b.CurrentChoice is DiscardPickChoice) { b.ResolveDiscardPick(AutoPlayer.PickDiscard(b)); return; }

            // 버리기: 최종 보스 손패 소멸 예고 (타이머와 상관없이 터지기 직전에)
            if (preset.discardOnPurge && b.PurgeTimer > 0f && b.PurgeTimer <= AutoPlayer.PurgeDiscardAt && b.Hand.Count > 0 && b.DiscardReady)
            {
                b.DiscardCommand();
                return;
            }

            timer -= dt;
            if (timer > 0f) return;
            timer = Interval;

            if (b.DiscardReady && b.Hand.Count > 0 && WantsDiscard(b)) { b.DiscardCommand(); return; }

            // 저주: 낼 수 있으면 바로 냄 (손에 있으면 코스트 회복 · 드로우가 절반씩 느려짐)
            var curse = b.Hand.FirstOrDefault(c => c.Def.IsCurse && b.CanPlay(c));
            if (curse != null) { b.Play(curse); return; }

            if (b.LeaderReady && WantsLeader(b))
            {
                if (preset.shuffleLeftBeforeLeader)
                {
                    var shuffle = b.Hand.FirstOrDefault(c => c.Def.Id == "n_shuffle");
                    if (shuffle != null) b.MoveInHand(shuffle, 0);
                }
                b.UseLeader();
                return;
            }

            var card = Choose(b);
            if (card != null) b.Play(card);
        }

        /// <summary>규칙의 버리기 조건 (최종 보스 예고는 Update에서 따로)</summary>
        bool WantsDiscard(Battle b)
        {
            if (preset.discardCurse && b.CursesInHand >= Math.Max(1, preset.discardCurseN) && !b.Hand.Any(c => c.Def.IsCurse && b.CanPlay(c))) return true;
            if (preset.discardWithGear && b.Run.HasEquips && b.AliveAllies().Any(a => a.Char != null &&
                    b.Run.EquipsOf(a.Char.Id).Any(e => e.DiscardCost > 0f || e.DiscardCooldownCut > 0f))) return true;
            if (preset.discardHand && b.Hand.Count >= Math.Max(1, preset.discardHandN) && Choose(b) == null) return true;
            return false;
        }

        /// <summary>대상 적 규칙: 피해를 주는 카드를 낼 때 그 카드에 맞는 적으로 대상을 바꿈</summary>
        void AimFor(Battle b, CardInstance c)
        {
            if (preset.targetPick == AutoTargetPick.Current || c.Def.DamageType == DamageType.None) return;
            var alive = b.Enemies.Where(e => e.Alive).ToList();
            if (alive.Count == 0) return;
            Unit pick = null;
            switch (preset.targetPick)
            {
                case AutoTargetPick.LowestHp: pick = alive.OrderBy(e => e.Hp + e.Shield).First(); break;
                case AutoTargetPick.HighestGauge: pick = alive.OrderByDescending(e => e.GaugeMax > 0f ? e.Gauge / e.GaugeMax : 0f).First(); break;
                case AutoTargetPick.WeakFirst:
                    var type = c.Def.DamageType;
                    pick = alive.Where(e => e.Statuses.ContainsKey(Battle.WeakStatus(type)) || e.WeakType == type)
                                .OrderByDescending(e => (e.Statuses.ContainsKey(Battle.WeakStatus(type)) ? 2 : 0) + (e.WeakType == type ? 1 : 0))
                                .ThenBy(e => e.Hp + e.Shield).FirstOrDefault();
                    break;
            }
            if (pick != null) b.Target = pick;
        }

        bool WantsLeader(Battle b)
        {
            switch (preset.leaderMode)
            {
                case AutoLeaderMode.WhenReady: return true;
                case AutoLeaderMode.OnlyWithShuffle: // 나유시우스가 리더가 아니면 셔플과 무관하므로 준비되면 사용
                    return b.Leader.Id != CardLibrary.Nayu || b.Hand.Any(c => c.Def.Id == "n_shuffle");
                default: return false;
            }
        }

        CardInstance Choose(Battle b)
        {
            foreach (var rule in preset.rules)
            {
                if (rule == null || !rule.enabled) continue;
                foreach (var c in b.Hand)
                {
                    if (!AutoTargets.Matches(rule.target, c.Def)) continue;
                    if (!b.CanPlay(c)) continue;
                    var before = b.Target;
                    AimFor(b, c); // 대상 조건(대상이 약점 상태일 때 등)도 바꾼 대상으로 봄
                    if (!ConditionMet(rule, b, c)) { b.Target = before; continue; }
                    return c;
                }
            }
            return null;
        }

        public static bool ConditionMet(AutoRule r, Battle b, CardInstance c)
        {
            bool first = Check(r.condition, r.value, r, b, c);
            if (!r.hasSecond) return first;
            bool second = Check(r.condition2, r.value2, r, b, c);
            return r.joinOr ? first || second : first && second;
        }

        static bool Check(AutoCondition cond, int v, AutoRule r, Battle b, CardInstance c)
        {
            switch (cond)
            {
                case AutoCondition.Always: return true;
                case AutoCondition.CostAtLeast: return b.Cost >= v;
                case AutoCondition.CostAtMost: return b.Cost <= v;
                case AutoCondition.KeepCostAfter: return b.Cost - b.EffectiveCost(c) >= v;
                case AutoCondition.LowestAllyHpBelow:
                    {
                        var low = b.LowestAlly();
                        return low != null && low.HpRatio * 100f <= v;
                    }
                case AutoCondition.OverchargeAtLeast: return b.Overcharge >= v;
                case AutoCondition.OverchargeAtMost: return b.Overcharge <= v;
                case AutoCondition.HandAtLeast: return b.Hand.Count >= v;
                case AutoCondition.HandAtMost: return b.Hand.Count <= v;
                case AutoCondition.BossGaugeAtLeast:
                    {
                        var boss = b.Enemies.FirstOrDefault(e => e.IsBoss && e.Alive);
                        return boss != null && boss.Gauge / boss.GaugeMax * 100f >= v;
                    }
                case AutoCondition.OverclockOff: return b.OverclockTimer <= 0f;
                case AutoCondition.LeaderCooldownAtLeast: return b.LeaderCooldown >= v;
                case AutoCondition.TargetWeak:
                    {
                        var t = b.CurrentTarget();
                        return t != null && c.Def.DamageType != DamageType.None && t.Statuses.ContainsKey(Battle.WeakStatus(c.Def.DamageType));
                    }
                case AutoCondition.FuelAtLeast: return b.Fuel >= v;
                case AutoCondition.FuelAtMost: return b.Fuel <= v;
                case AutoCondition.InversionAtMost: return b.Inversion <= v;
                case AutoCondition.TopEnemyGaugeAtLeast:
                    {
                        var top = b.HighestGaugeEnemy();
                        return top != null && top.Gauge / top.GaugeMax * 100f >= v;
                    }
                case AutoCondition.CardBuffOff:
                    {
                        var k = AutoPlayer.BuffOfCard(c.Def.Id);
                        return k == null || b.BuffRemaining(k.Value) <= 0f;
                    }
                case AutoCondition.PartyBuffsAtLeast: return b.ActivePartyBuffs().Count >= v;
                case AutoCondition.PartyBuffEndsWithin: return AutoPlayer.SoonestBuffEnd(b) <= v;
                case AutoCondition.SameCardAtLeast:
                    {
                        int n = 0;
                        foreach (var h in b.Hand)
                            if (r.target.StartsWith("@") ? AutoTargets.Matches(r.target, h.Def) : h.Def.Id == c.Def.Id) n++;
                        return n >= v;
                    }
                default: return false;
            }
        }

        CardInstance PickJoker(Battle b)
        {
            var pool = b.Deck.Concat(b.Discard).ToList();
            if (pool.Count == 0) return null;
            switch (preset.jokerPick)
            {
                case AutoJokerPick.ShuffleFirst:
                    return pool.FirstOrDefault(c => c.Def.Id == "n_shuffle") ?? pool.OrderByDescending(c => c.Def.Cost).First();
                case AutoJokerPick.RuleOrder:
                    foreach (var rule in preset.rules)
                    {
                        if (rule == null || !rule.enabled) continue;
                        var hit = pool.FirstOrDefault(c => AutoTargets.Matches(rule.target, c.Def));
                        if (hit != null) return hit;
                    }
                    return pool[0];
                case AutoJokerPick.HighestCost:
                    return pool.OrderByDescending(c => c.Def.Cost).First();
                case AutoJokerPick.UltimateFirst:
                    return pool.FirstOrDefault(c => c.Def.IsLeaderCard) ?? pool.OrderByDescending(c => c.Def.Cost).First();
                case AutoJokerPick.Specific: // 직접 고른 카드를 1순위부터 찾고, 하나도 없으면 가장 비싼 카드
                    foreach (var id in preset.EnsureJokerCards())
                    {
                        if (string.IsNullOrEmpty(id)) continue;
                        var hit = pool.FirstOrDefault(c => c.Def.Id == id);
                        if (hit != null) return hit;
                    }
                    return pool.OrderByDescending(c => c.Def.Cost).First();
                default:
                    return pool[rng.Next(pool.Count)];
            }
        }

        public DivineKind PickDivine(CardDef def)
        {
            if (def.ForcedDivine != DivineKind.None) return def.ForcedDivine; // 선택지가 하나뿐인 카드
            switch (preset.divinePick)
            {
                case AutoDivinePick.DiscardCost: return DivineKind.DiscardCost;
                case AutoDivinePick.CostCut: return DivineKind.CostCut;
                case AutoDivinePick.Power: return DivineKind.Power;
                default: return AutoPlayer.RecommendDivine(def);
            }
        }
    }
}
