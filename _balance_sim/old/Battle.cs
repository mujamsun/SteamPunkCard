using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 실시간 카드 전투 로직. UnityEngine에 의존하지 않아서 콘솔에서도 시뮬레이션할 수 있음.
    /// 화면 쪽은 이벤트를 구독해서 연출만 담당.
    /// </summary>
    public class Battle
    {
        // ───────── 상태 ─────────
        public readonly Random Rng;
        public readonly List<Unit> Allies = new List<Unit>();
        public readonly List<Unit> Enemies = new List<Unit>();
        public readonly List<CardInstance> Deck = new List<CardInstance>();     // [0] = 맨 위
        public readonly List<CardInstance> Hand = new List<CardInstance>();     // [0] = 왼쪽
        public readonly List<CardInstance> Discard = new List<CardInstance>();
        public readonly List<CardInstance> Exhausted = new List<CardInstance>();
        public readonly Queue<PendingChoice> Choices = new Queue<PendingChoice>();
        public readonly Dictionary<string, int> ComboCounts = new Dictionary<string, int>();
        public readonly RunState Run;

        /// <summary>이번 전투에서 사용하거나 능력으로 버리면 강화가 일어나는 카드 종류 (전투 시작 시 추첨, 카드가 반짝임)</summary>
        public readonly HashSet<string> PendingEpiphany = new HashSet<string>();
        /// <summary>이번 전투에서 초강화가 일어나는 카드 종류 (이미 강화된 카드만 대상)</summary>
        public readonly HashSet<string> PendingDivine = new HashSet<string>();
        /// <summary>이번 전투의 번뜩임: 이 카드(키)를 사용하면 → 같은 캐릭터의 그 카드(값) 1장을 얻음 (전투 시작 시 추첨)</summary>
        public readonly Dictionary<string, CardDef> PendingFlash = new Dictionary<string, CardDef>();
        /// <summary>번뜩임 발현 (사용한 카드, 얻은 카드)</summary>
        public event Action<CardDef, CardDef> FlashTriggered;

        // 여정 동안 유지되는 값은 RunState에 저장
        public Dictionary<string, EpiphanyState> Epiphanies => Run.Epiphanies;
        public int RecycleProgress { get => Run.RecycleProgress; set => Run.RecycleProgress = value; }
        public int RecycleNeed { get => Run.RecycleNeed; set => Run.RecycleNeed = value; }
        public int RecycleBonus { get => Run.RecycleBonus; set => Run.RecycleBonus = value; }
        /// <summary>비스티 [접목] (여정 동안 유지)</summary>
        public int Graft => Run.Graft;
        /// <summary>비스티 패시브 접목광: [접목] 1당 모든 아군이 가하는 피해 +1 (비스티가 전투에 있고 살아 있을 때)</summary>
        public int GraftBonus => HasCharacter(CardLibrary.Beast) ? Run.Graft : 0;

        public float Cost;
        public float DrawTimer;
        public float Time;
        public float LeaderCooldown;
        public float DiscardCooldown;
        public float OverclockTimer;
        public float LinkTimer;           // 이소카 불사 연결 남은 시간
        public int UndyingSaves;          // 불사 연결로 전투 불능을 막은 횟수 (통계용)
        public int Overcharge;
        public int Fuel;                  // 비스티 [연료]: 이 전투 안에서만 쌓이고 소모됨
        public int GuardCharges;          // 마리엔 방호 강화: 남은 횟수 (파생 카드가 소멸할 때마다 1 소모)
        public int GuardShield;           // 마리엔 방호 강화: 1회마다 모든 아군이 얻는 보호막
        public int AmpDraw;               // 콜스틴 전파 증폭: 다음에 쓰는 노랑 카드(노랑 리더 스킬)에 더해질 드로우 장수
        public int CircuitCount;          // 콜스틴 방전 회로: 색 효과가 발동한 횟수 (통계용)
        public float CircuitCostSpent;    // 콜스틴 방전 회로: 색 효과로 쓴 코스트 합계 (통계용)
        public int RecycleCount;
        public int TotalDamage;
        public int LeaderUses;
        public int MaxHandSeen;
        public Unit Target;
        public BattleResult Result;
        public CharacterDef Leader;
        public Encounter Encounter;

        /// <summary>이번 전투의 전투원별 기여도</summary>
        public readonly Contribution Stats = new Contribution();
        // 지금 처리 중인 효과의 주인 (캐릭터 id). 비어 있으면 누구의 것도 아닌 효과 (자연 드로우, 버리기 명령 등)
        readonly Stack<string> sources = new Stack<string>();
        string Src => sources.Count > 0 ? sources.Peek() : null;
        CharStats SrcStats => Stats.Of(Src);

        int nextUid = 1;
        bool suppressLeaderReduce;
        int capsuleDrawDepth;         // 구급 캡슐의 대신 드로우 중: 능력 드로우로 세지만 리더 대기시간(드로우 조건)은 줄이지 않음
        int ampActive;                // 지금 처리 중인 노랑 카드에 걸린 전파 증폭 장수: 그 카드의 첫 드로우에 더해지고, 드로우가 없는 카드면 효과가 끝난 뒤 따로 뽑음
        int circuitDepth;             // 방전 회로의 색 효과를 처리하는 중: 이때 뽑은 카드는 다시 색 효과를 일으키지 않음
        int drawBatchDepth;           // 여러 장을 한 번에 뽑는 중 (Draw)
        float circuitBank;            // 이번에 한꺼번에 뽑는 동안 방전 회로 노랑 효과로 회복한 코스트: 같은 드로우의 다른 색 효과가 이 몫을 쓰지 않음
        CharacterDef resolvingLeader; // 리더 스킬 효과를 처리하는 동안만 설정
        int healTransferPool;             // 이소카 회복 전이: 이번 효과에서 아군이 회복한 양 합계

        // ───────── 이벤트 (화면 연출용) ─────────
        public event Action<CardInstance, DrawSource> CardEnteredHand;
        public event Action<CardInstance, DrawSource> CardOverflowed;   // 손패 절대 상한 초과로 버린 패행
        public event Action<CardInstance, bool> CardPlayed;            // bool = 소멸
        public event Action<CardInstance> CardDiscarded;
        public event Action<CardInstance> CardReturnedToDeck;
        public event Action<CardInstance> CardBurst;                   // 뽑히자마자 발동하고 소멸 (구급 캡슐)
        public event Action<CardInstance, bool> CircuitTriggered;      // 콜스틴 방전 회로의 색 효과 (뽑힌 카드, 코스트를 썼는지)
        public event Action<List<CardInstance>, CardInstance> CardsFused; // 손패의 카드들이 합쳐짐 (합쳐진 카드들, 새 카드). 새 카드는 이어서 CardEnteredHand로 들어옴
        public event Action<Unit, string> UnitNote;                    // 유닛 위에 띄울 짧은 글 (차폐, 게이지 초기화 등)
        public event Action<int> Recycled;
        public event Action<CharacterDef> LeaderSkillUsed;
        public event Action<CardDef> UltimateUsed;
        public event Action<CardDef, bool> EpiphanyTriggered;           // bool = 초강화
        public event Action<CardDef, DivineKind> DivineChosen;
        public event Action<Unit, int, bool> Damaged;                  // bool = 약점
        public event Action<Unit, int, int> Healed;                    // 회복량, 보호막 전환량
        public event Action<Unit, int> Shielded;
        public event Action<Unit, Status> StatusApplied;
        public event Action<Unit> UnitDied;
        public event Action<Unit, string> EnemyActed;
        public event Action<string> Toast;
        public event Action ChoiceChanged;
        public event Action<BattleResult> Ended;

        public Battle(int seed, RunState run)
        {
            Rng = new Random(seed);
            Run = run ?? RunState.NewPrototypeRun();
        }

        // ───────── 생성 ─────────
        /// <summary>run을 넘기면 같은 여정의 다음 전투 (강화·리사이클 누적 유지), null이면 새 여정</summary>
        public static Battle CreatePrototype(int seed, RunState run = null)
        {
            var b = new Battle(seed, run);
            var party = b.Run.Party;
            // 리더: 여정에 지정된 전투원. 제외된 상태로 들어오면 (새 리더를 안 고른 경우) 남은 첫 전투원이 리더
            if (b.Run.NeedsNewLeader) b.Run.SetLeader(b.Run.ActiveParty()[0]);
            b.Leader = b.Run.Leader;

            foreach (var ch in b.Run.ActiveParty()) // 전투 불능으로 제외된 전투원은 나오지 않고 카드도 덱에 없음
            {
                b.Allies.Add(new Unit
                {
                    Id = ch.Id, Name = ch.Name, Rgb = ch.Rgb, MaxHp = ch.MaxHp, Hp = b.Run.StartHp(ch), Char = ch, // 여정 체력 이어받기
                });
                foreach (var def in ch.Cards)
                {
                    if (def == b.Leader.LeaderCard) continue; // 리더 카드는 덱에서 빠지고 리더 스킬이 됨
                    // 정식 여정이면 모은 장수만큼, 프로토타입이면 원래 장수대로
                    int copies = b.Run.OwnedCount(def);
                    for (int i = 0; i < copies; i++) b.Deck.Add(b.NewInstance(def, Zone.Deck));
                }
            }
            b.ShuffleList(b.Deck);

            // 프로토타입은 항상 같은 적, 정식 여정은 몇 번째 전투인지에 따라 (이긴 횟수 + 1)
            b.Encounter = b.Run.IsPrototype ? Encounters.Prototype() : Encounters.ForJourney(b.Run.BattlesWon + 1);
            b.Enemies.AddRange(b.Encounter.Enemies);

            b.Cost = BattleConfig.StartCost;
            b.DrawTimer = BattleConfig.DrawInterval;
            b.LeaderCooldown = b.Leader.LeaderCooldown;
            b.Target = b.Enemies[System.Math.Min(b.Encounter.TargetIndex, b.Enemies.Count - 1)];
            return b;
        }

        /// <summary>화면이 이벤트를 구독한 뒤 호출. 강화를 추첨하고 시작 손패를 뽑음.</summary>
        public void Start()
        {
            RollBattleEpiphanies();
            for (int i = 0; i < BattleConfig.StartHand; i++) DrawOne(DrawSource.Natural);
        }

        /// <summary>
        /// 카제나 방식: 전투 시작 시 덱의 카드 종류마다 이번 전투에 무엇이 일어날지 정함. 카드 1종에 하나만.
        /// - 번뜩임 (정식 여정만): 주인 캐릭터에게 아직 다 모으지 못한 카드가 있으면 20% → "이 카드를 쓰면 그 카드 1장을 얻음"
        /// - 강화: 다 모았고 아직 강화되지 않은 카드 10% → 반짝이고, 사용하거나 능력으로 버려지면 강화
        /// - 초강화: 이미 강화된 카드(초강화 없음) 10% → 초강화 대기
        /// </summary>
        void RollBattleEpiphanies()
        {
            PendingEpiphany.Clear();
            PendingDivine.Clear();
            PendingFlash.Clear();
            var seen = new HashSet<string>();
            var promised = new Dictionary<string, int>(); // 이번 전투에서 보상으로 약속된 장수 (같은 카드가 장수를 넘게 약속되지 않게)
            foreach (var c in Deck)
            {
                var def = c.Def;
                if (def.IsDerivative || !seen.Add(def.Id)) continue;

                if (!Run.IsPrototype)
                {
                    var pool = Run.IncompleteCards(def.Owner)
                        .Where(d => Run.OwnedCount(d) + (promised.TryGetValue(d.Id, out var p) ? p : 0) < d.Copies).ToList();
                    if (pool.Count > 0 && Rng.NextDouble() < BattleConfig.FlashChance)
                    {
                        var reward = pool[Rng.Next(pool.Count)];
                        PendingFlash[def.Id] = reward;
                        promised.TryGetValue(reward.Id, out var already);
                        promised[reward.Id] = already + 1;
                        continue;
                    }
                }

                if (!def.CanEpiphany || !Run.IsComplete(def)) continue; // 다 모은 카드만 강화
                var st = EpiState(def);
                if (!st.Epiphany)
                {
                    if (Rng.NextDouble() < BattleConfig.EpiphanyChance) PendingEpiphany.Add(def.Id);
                }
                else if (st.Divine == DivineKind.None)
                {
                    if (Rng.NextDouble() < BattleConfig.DivineChance) PendingDivine.Add(def.Id);
                }
            }

            var names = Deck.Select(c => c.Def).Distinct()
                .Where(d => PendingEpiphany.Contains(d.Id) || PendingDivine.Contains(d.Id) || PendingFlash.ContainsKey(d.Id))
                .Select(d => PendingFlash.TryGetValue(d.Id, out var r) ? $"{d.Name}(번뜩임→{r.Name})"
                    : PendingDivine.Contains(d.Id) ? d.Name + "(초강화)" : d.Name).ToList();
            if (names.Count > 0) Toast?.Invoke("이번 전투에 반짝이는 카드: " + string.Join(", ", names));
        }

        public bool IsPendingEpiphany(CardDef def) => PendingEpiphany.Contains(def.Id);
        public bool IsPendingDivine(CardDef def) => PendingDivine.Contains(def.Id);
        /// <summary>이 카드를 쓰면 번뜩임으로 얻는 카드 (없으면 null)</summary>
        public CardDef FlashRewardOf(CardDef def) => PendingFlash.TryGetValue(def.Id, out var r) ? r : null;

        /// <summary>번뜩임: 반짝이는 카드를 사용하면 약속된 카드 1장을 얻음. 여정 덱에 1장 추가되고 바로 손으로 들어옴</summary>
        void ManifestFlash(CardDef trigger)
        {
            if (!PendingFlash.TryGetValue(trigger.Id, out var reward)) return;
            PendingFlash.Remove(trigger.Id);
            if (Run.IsComplete(reward)) // 이미 다 모았으면 같은 캐릭터의 다른 카드로
            {
                var alt = Run.IncompleteCards(reward.Owner);
                if (alt.Count == 0) return;
                reward = alt[Rng.Next(alt.Count)];
            }
            Run.Owned[reward.Id] = Run.OwnedCount(reward) + 1;
            FlashTriggered?.Invoke(trigger, reward);
            sources.Push(trigger.Owner);
            Generate(reward);
            sources.Pop();
            Toast?.Invoke(Run.IsComplete(reward)
                ? $"번뜩임: {reward.Name} {reward.Copies}/{reward.Copies}장 다 모음! 이제 강화를 받을 수 있어요"
                : $"번뜩임: {reward.Name} {Run.OwnedCount(reward)}/{reward.Copies}장");
        }

        CardInstance NewInstance(CardDef def, Zone zone)
        {
            return new CardInstance { Uid = nextUid++, Def = def, Zone = zone };
        }

        // ───────── 조회 ─────────
        public bool IsWaitingChoice => Choices.Count > 0;
        public PendingChoice CurrentChoice => Choices.Count > 0 ? Choices.Peek() : null;
        public bool HasCharacter(string id) => Allies.Any(a => a.Char.Id == id && a.Alive);
        public IEnumerable<Unit> AliveEnemies() => Enemies.Where(e => e.Alive).ToList();
        public IEnumerable<Unit> AliveAllies() => Allies.Where(a => a.Alive).ToList();

        public Unit RandomEnemy()
        {
            var list = Enemies.Where(e => e.Alive).ToList();
            return list.Count == 0 ? null : list[Rng.Next(list.Count)];
        }

        public Unit CurrentTarget()
        {
            if (Target == null || !Target.Alive) Target = Enemies.FirstOrDefault(e => e.Alive);
            return Target;
        }

        public Unit LowestAlly()
        {
            return Allies.Where(a => a.Alive).OrderBy(a => a.HpRatio).FirstOrDefault();
        }

        public EpiphanyState EpiState(CardDef def) => Run.EpiState(def);

        public bool IsEpiphany(CardDef def) => def.CanEpiphany && EpiState(def).Epiphany;
        public DivineKind DivineOf(CardDef def) => def.CanEpiphany ? EpiState(def).Divine : DivineKind.None;

        public int HandLimit
        {
            get
            {
                int bonus = 0;
                foreach (var c in Hand)
                    if (c.Def.HandLimitBonus != null) bonus += c.Def.HandLimitBonus(this, c);
                return BattleConfig.BaseHandLimit + bonus;
            }
        }

        public bool NaturalDrawPaused => Hand.Count >= HandLimit;

        /// <summary>자연 드로우 속도 배율 (로제타 패시브: +30%). 드로우 타이머가 이 배율로 빨리 줄어듦</summary>
        public float NaturalDrawSpeed => HasCharacter(CardLibrary.Rose) ? 1f + BattleConfig.RosePassiveBonus : 1f;
        /// <summary>다음 자연 드로우까지 실제로 남은 시간(초)</summary>
        public float SecondsToNextDraw => Math.Max(0f, DrawTimer) / NaturalDrawSpeed;

        public float CostRegenRate
        {
            get
            {
                float rate = BattleConfig.CostRegen * (HasCharacter(CardLibrary.Rose) ? 1f + BattleConfig.RosePassiveBonus : 1f);
                if (Cost >= BattleConfig.CostSoftCap)
                    rate /= 3f + (float)Math.Floor(Cost - BattleConfig.CostSoftCap);
                return rate;
            }
        }

        /// <summary>초강화 "코스트 절감"을 빼고 계산한 코스트</summary>
        public int RawCost(CardInstance c)
        {
            return Math.Max(0, BaseCost(c.Def) + c.HandCostMod - (OverclockTimer > 0 ? 1 : 0));
        }

        /// <summary>카드에 적힌 코스트. 강화되면 코스트가 바뀌는 카드는 강화 후 값</summary>
        public int BaseCost(CardDef def) => def.CostEpiphany >= 0 && IsEpiphany(def) ? def.CostEpiphany : def.Cost;

        public int EffectiveCost(CardInstance c)
        {
            int raw = RawCost(c);
            if (DivineOf(c.Def) == DivineKind.CostCut) return raw == 0 ? 0 : raw - 1;
            return raw;
        }

        /// <summary>코스트 절감이 쓸 데가 없어 "사용 시 코스트 1 회복"으로 바뀌는 상황</summary>
        public bool RefundsOnPlay(CardInstance c) => DivineOf(c.Def) == DivineKind.CostCut && RawCost(c) == 0;

        public bool OwnerAlive(CardInstance c)
        {
            if (c.Def.IsDerivative || string.IsNullOrEmpty(c.Def.Owner)) return true;
            return HasCharacter(c.Def.Owner);
        }

        /// <summary>카드 자체의 사용 조건을 채웠는지 (예: 난망질은 [연료] 10 이상). 조건이 없는 카드는 항상 true</summary>
        public bool UseConditionMet(CardDef def) => def.CanUse == null || def.CanUse(this);

        public bool CanPlay(CardInstance c)
        {
            return Result == BattleResult.None && !IsWaitingChoice && c.Zone == Zone.Hand
                   && OwnerAlive(c) && UseConditionMet(c.Def) && EffectiveCost(c) <= Cost + 0.0001f;
        }

        public bool LeaderAlive => Leader != null && HasCharacter(Leader.Id);

        public bool LeaderReady => Leader != null && Leader.LeaderCard != null && LeaderCooldown <= 0f
                                   && LeaderAlive && UseConditionMet(Leader.LeaderCard)
                                   && Result == BattleResult.None && !IsWaitingChoice;

        public bool DiscardReady => DiscardCooldown <= 0f && Result == BattleResult.None && !IsWaitingChoice;

        // ───────── 시간 진행 ─────────
        public void Tick(float dt)
        {
            if (Result != BattleResult.None || IsWaitingChoice) return;
            Time += dt;

            float regen = CostRegenRate * dt;
            Cost += regen;
            if (HasCharacter(CardLibrary.Rose)) // 로제타 패시브: 자연 회복 +30% 몫은 로제타 기여
            {
                float roseShare = regen * (BattleConfig.RosePassiveBonus / (1f + BattleConfig.RosePassiveBonus));
                Stats.Of(CardLibrary.Rose).Cost += roseShare;
                Stats.NaturalCost += regen - roseShare;
            }
            else Stats.NaturalCost += regen;

            if (!NaturalDrawPaused)
            {
                DrawTimer -= dt * NaturalDrawSpeed;
                if (DrawTimer <= 0f)
                {
                    DrawTimer = BattleConfig.DrawInterval;
                    DrawOne(DrawSource.Natural);
                }
            }

            if (LeaderCooldown > 0f) LeaderCooldown = Math.Max(0f, LeaderCooldown - dt);
            if (DiscardCooldown > 0f) DiscardCooldown = Math.Max(0f, DiscardCooldown - dt);
            if (OverclockTimer > 0f)
            {
                OverclockTimer -= dt;
                if (OverclockTimer <= 0f) { OverclockTimer = 0f; Toast?.Invoke("오버클럭 종료"); }
            }
            if (LinkTimer > 0f)
            {
                LinkTimer -= dt;
                if (LinkTimer <= 0f) { LinkTimer = 0f; Toast?.Invoke("불사 연결 종료"); }
            }

            // 지속 회복 (연쇄 수복)
            foreach (var a in Allies)
            {
                if (!a.Alive) { a.Hots.Clear(); continue; }
                for (int i = a.Hots.Count - 1; i >= 0; i--)
                {
                    var h = a.Hots[i];
                    h.Timer -= dt;
                    while (h.Timer <= 0f && h.TicksLeft > 0)
                    {
                        h.Timer += 1f;
                        h.TicksLeft--;
                        sources.Push(h.Source?.Owner);
                        Heal(a, (int)Math.Ceiling(a.MaxHp * h.Pct));
                        sources.Pop();
                    }
                    if (h.TicksLeft <= 0) a.Hots.RemoveAt(i);
                }
            }
            FlushHealTransfer();

            foreach (var e in Enemies)
            {
                if (!e.Alive) continue;
                foreach (var s in e.Statuses.Keys.ToList())
                {
                    e.Statuses[s] -= dt;
                    if (e.Statuses[s] <= 0f) e.Statuses.Remove(s);
                }
                float speed = e.Statuses.ContainsKey(Status.Freeze) ? 0f : e.Statuses.ContainsKey(Status.Shock) ? 0.7f : 1f;
                e.Gauge += dt * speed;
                if (e.Gauge >= e.GaugeMax)
                {
                    e.Gauge = 0f;
                    EnemyAct(e);
                    if (Result != BattleResult.None) return;
                }
            }
            CheckEnd();
        }

        void EnemyAct(Unit e)
        {
            e.Actions++;
            var targets = Allies.Where(a => a.Alive).ToList();
            if (targets.Count == 0) return;

            // 콜스틴 방전 회로(보라): 이번 공격의 피해 50%(내림). 광역 공격이면 맞는 아군 모두에게 적용
            bool halved = e.AttackHalved;
            e.AttackHalved = false;

            if (e.AoeEvery > 0 && e.Actions % e.AoeEvery == 0)
            {
                EnemyActed?.Invoke(e, e.AoeName);
                int dmg = halved ? e.AoeDamage / 2 : e.AoeDamage;
                foreach (var t in targets) DamageAlly(t, dmg);
            }
            else
            {
                var t = targets[Rng.Next(targets.Count)];
                EnemyActed?.Invoke(e, e.AttackName);
                DamageAlly(t, halved ? e.AttackDamage / 2 : e.AttackDamage);
            }
        }

        void DamageAlly(Unit t, int dmg)
        {
            if (!t.Alive) return;

            // 이소카 리더 스킬: 아군이 공격받을 때마다 대기시간 감소 (광역이면 맞은 아군 1명당)
            if (Leader != null && LeaderAlive) ReduceLeaderCooldown(Leader.LeaderReducePerAllyHit);

            // 강화된 연쇄 수복: 회복 지속 시간 동안 받는 피해 50%(올림) 감소 (여러 개여도 50%)
            if (t.Hots.Any(h => h.ReduceDamage)) dmg -= (int)Math.Ceiling(dmg * 0.5);

            // 콜스틴 방전 회로(파랑): 이번에 받는 피해가 1이 됨 (1회 소모). 막은 양은 콜스틴의 보호막 기여로 기록
            if (t.Barrier > 0)
            {
                t.Barrier--;
                if (dmg > 1)
                {
                    Stats.Of(CardLibrary.Cols).Shield += Math.Min(dmg, t.Hp + t.Shield) - 1;
                    dmg = 1;
                }
            }

            var taken = Stats.Of(t.Char?.Id);
            if (taken != null) taken.Taken += Math.Min(dmg, t.Hp + t.Shield);
            ApplyDamage(t, dmg);
            Damaged?.Invoke(t, dmg, false);
            if (!t.Alive && LinkTimer > 0f) SaveByUndyingLink(t);
            if (!t.Alive)
            {
                t.Hots.Clear();
                UnitDied?.Invoke(t);
                Toast?.Invoke($"{t.Name} 전투 불능");
            }
            CheckEnd();
        }

        /// <summary>불사 연결: 전투 불능 대신 최대 체력 20%(올림)로 버티고, 이소카가 현재 체력의 20%(내림)를 잃음</summary>
        void SaveByUndyingLink(Unit t)
        {
            t.Hp = Math.Max(1, (int)Math.Ceiling(t.MaxHp * 0.2));
            UndyingSaves++;
            Toast?.Invoke($"불사 연결: {t.Name} 전투 불능 방지");
            Healed?.Invoke(t, t.Hp, 0);

            var iso = Allies.FirstOrDefault(a => a.Char != null && a.Char.Id == CardLibrary.Iso && a.Alive);
            if (iso == null) return;
            int loss = (int)Math.Floor(iso.Hp * 0.2);
            if (loss <= 0) return;
            iso.Hp = Math.Max(1, iso.Hp - loss);
            Damaged?.Invoke(iso, loss, false);
        }

        static void ApplyDamage(Unit t, int dmg)
        {
            int absorbed = Math.Min(t.Shield, dmg);
            t.Shield -= absorbed;
            t.Hp = Math.Max(0, t.Hp - (dmg - absorbed));
        }

        void CheckEnd()
        {
            if (Result != BattleResult.None) return;
            if (Enemies.All(e => !e.Alive)) { Result = BattleResult.Victory; Run.BattlesWon++; }
            else if (Allies.All(a => !a.Alive)) Result = BattleResult.Defeat;
            if (Result == BattleResult.None) return;
            foreach (var a in Allies) Run.AllyHp[a.Char.Id] = a.Hp; // 다음 전투는 깎인 체력에서 시작
            Stats.Battles = 1;
            Stats.Seconds = Time;
            Run.RunStats.Merge(Stats); // 여정 누적 기여도
            Ended?.Invoke(Result);
        }

        // ───────── 드로우 ─────────
        public List<CardInstance> Draw(int n)
        {
            n += TakeAmp(); // 전파 증폭: 지금 처리 중인 노랑 카드의 첫 드로우에 더해짐
            var list = new List<CardInstance>();
            drawBatchDepth++;
            try
            {
                for (int i = 0; i < n; i++)
                {
                    var c = DrawOne(DrawSource.Ability);
                    if (c == null) break;
                    list.Add(c);
                }
            }
            finally
            {
                // 한 번에 뽑기가 끝나면 노랑 효과로 회복한 코스트도 이제 보통 코스트 (다음 드로우부터는 색 효과에 쓰일 수 있음)
                if (--drawBatchDepth == 0) circuitBank = 0f;
            }
            return list;
        }

        public CardInstance DrawOne(DrawSource src)
        {
            if (Deck.Count == 0)
            {
                if (Discard.Count == 0) return null;
                Recycle();
            }
            var c = Deck[0];
            Deck.RemoveAt(0);
            return Receive(c, src);
        }

        /// <summary>뽑은 카드를 손으로. 뽑힐 때 발동하는 카드(구급 캡슐)는 손에 들어오지 않고 터진 뒤, 대신 뽑은 카드를 돌려줌</summary>
        CardInstance Receive(CardInstance c, DrawSource src)
        {
            if (c.Def.OnDrawn != null)
            {
                CountDraw(src);
                Discharge(c, src);
                RecycleBoosterShock();
                return BurstOnDraw(c);
            }
            PutIntoHand(c, src);
            CountDraw(src);
            Discharge(c, src);
            RecycleBoosterShock();
            return c;
        }

        // ───────── 콜스틴: 방전 회로 · 전파 증폭 ─────────
        /// <summary>
        /// 콜스틴 패시브 방전 회로. 카드를 1장 뽑을 때마다 (자연 드로우 · 가져오기 포함) 무작위 적에게 관통 피해 3.
        /// 콜스틴 자신의 카드 효과나 리더 스킬로 뽑은 카드는 색에 따라 추가 효과 (코스트 1 소모, 코스트가 1 미만이면 소모 없이 발동).
        /// 노랑 효과로 뽑은 카드는 카드 효과가 아니라 패시브로 뽑은 것이라 색 효과가 다시 일어나지 않음
        /// </summary>
        void Discharge(CardInstance c, DrawSource src)
        {
            if (!HasCharacter(CardLibrary.Cols)) return;
            bool ownDraw = src != DrawSource.Natural && circuitDepth == 0 && Src == CardLibrary.Cols;
            sources.Push(CardLibrary.Cols);
            try
            {
                DealDamage(RandomEnemy(), 3, DamageType.Pierce, null);
                if (ownDraw) Circuit(c);
            }
            finally { sources.Pop(); }
        }

        void Circuit(CardInstance c)
        {
            if (c.Def.Color == CardColor.Orange) return; // 주황(트리플)은 색 효과가 없어서 코스트도 내지 않음
            circuitDepth++;
            try
            {
                // 같은 드로우에서 노랑 효과로 회복한 코스트(circuitBank)는 빼고 셈: 그 몫으로는 내지 않고, 모자라면 무료로 발동
                bool paid = Cost - circuitBank >= 1f - 0.0001f;
                if (paid)
                {
                    Cost = Math.Max(0f, Cost - 1f);
                    CircuitCostSpent += 1f;
                    OnCostSpent();
                }
                CircuitCount++;
                CircuitTriggered?.Invoke(c, paid);
                switch (c.Def.Color)
                {
                    case CardColor.Red:
                        DealDamage(RandomEnemy(), 20, DamageType.Pierce, null);
                        break;
                    case CardColor.Blue: // 모든 아군 보호막 50 (2026-11-20, 원래 차폐: 다음에 받는 피해 1)
                        foreach (var a in AliveAllies()) AddShield(a, 50);
                        break;
                    case CardColor.Green:
                        Heal(LowestAlly(), 50);
                        break;
                    case CardColor.Yellow: // 코스트 2 회복 (2026-11-20, 원래 1장 드로우). 여러 장을 한 번에 뽑는 중이면 이 2는 남은 카드의 색 효과에 쓰이지 않음
                        GainCost(2f);
                        if (drawBatchDepth > 0) circuitBank += 2f;
                        break;
                    default: // 보라: 모든 적에게 무작위 상태이상 5초 (2026-11-20, 원래 행동 게이지 -10%)
                        foreach (var e in AliveEnemies()) RandomNewStatus(e, BattleConfig.StatusDuration);
                        break;
                }
            }
            finally { circuitDepth--; }
        }

        static readonly Status[] AllStatuses = (Status[])Enum.GetValues(typeof(Status));

        /// <summary>
        /// 그 적에게 아직 걸려 있지 않은 상태이상 중 무작위 1개를 duration초 동안 부여 (콜스틴 방전 회로 보라).
        /// 이미 모든 상태이상이 걸려 있으면 대신 전부의 지속시간을 duration으로 갱신 (남은 시간이 더 길면 그대로)
        /// </summary>
        void RandomNewStatus(Unit e, float duration)
        {
            if (e == null || !e.Alive) return;
            var missing = AllStatuses.Where(s => !e.Statuses.ContainsKey(s)).ToList();
            if (missing.Count > 0) ApplyStatus(e, missing[Rng.Next(missing.Count)], duration);
            else foreach (var s in AllStatuses) ApplyStatus(e, s, duration);
        }

        /// <summary>나유시우스 패시브 트리플 리사이클 부스터: 카드를 1장 뽑을 때마다 (자연 드로우 · 가져오기 포함) 모든 적에게 피해 5 (2026-11-20)</summary>
        void RecycleBoosterShock()
        {
            if (!HasCharacter(CardLibrary.Nayu)) return;
            sources.Push(CardLibrary.Nayu);
            try
            {
                foreach (var e in AliveEnemies().ToList()) DealDamage(e, 5, DamageType.None, null);
            }
            finally { sources.Pop(); }
        }

        /// <summary>콜스틴 전파 증폭: 다음에 쓰는 노랑 카드의 드로우 +n (여러 번 쓰면 더해짐)</summary>
        public void AddAmp(int n)
        {
            AmpDraw += n;
            Toast?.Invoke($"전파 증폭: 다음 노랑 카드의 드로우 +{AmpDraw}");
        }

        /// <summary>노랑 카드(또는 노랑 리더 스킬)를 쓰기 시작할 때: 쌓인 전파 증폭을 이 카드에 걸어 둠</summary>
        void ArmAmp(CardDef def)
        {
            if (def.Color != CardColor.Yellow || AmpDraw <= 0) return;
            ampActive = AmpDraw;
            AmpDraw = 0;
        }

        int TakeAmp()
        {
            int n = ampActive;
            ampActive = 0;
            return n;
        }

        /// <summary>카드 효과가 끝났는데 전파 증폭이 남아 있으면 (드로우가 없는 카드) 그 카드의 효과로 따로 드로우</summary>
        void FlushAmp()
        {
            if (ampActive > 0) Draw(0);
        }

        /// <summary>아군이 코스트를 쓸 때마다 (카드 사용 · 추가 소모 · 방전 회로): 손에 있는 대량 발주의 코스트 -1</summary>
        void OnCostSpent()
        {
            foreach (var h in Hand)
                if (h.Def.DiscountOnCostSpent && BaseCost(h.Def) + h.HandCostMod > 0) h.HandCostMod--;
        }

        void CountDraw(DrawSource src)
        {
            if (src != DrawSource.Natural) OnAbilityDraw();
            else Stats.NaturalDraws++;
        }

        /// <summary>구급 캡슐: 발동 → 소멸 → 1장 드로우 (캡슐 주인의 능력 드로우). 대신 뽑은 카드를 돌려줌 (없으면 null)</summary>
        CardInstance BurstOnDraw(CardInstance c)
        {
            c.Zone = Zone.Exhausted;
            Exhausted.Add(c);
            CardBurst?.Invoke(c);
            sources.Push(c.Def.Owner);
            try
            {
                c.Def.OnDrawn(this, c);
                OnDerivativeExhausted();
                // 대신 뽑는 1장은 캡슐이 차지했던 드로우를 채우는 것이라 리더 스킬의 "능력 드로우 1장마다 -5초"(나유시우스 · 콜스틴)에 넣지 않음
                // (넣으면 캡슐 1장이 드로우 2장으로 세져서 리셔플이 끝없이 돌아옴, 2026-11-20 시뮬레이션)
                capsuleDrawDepth++;
                try { return DrawOne(DrawSource.Ability); }
                finally { capsuleDrawDepth--; }
            }
            finally { sources.Pop(); }
        }

        /// <summary>파생 카드가 소멸할 때 (손에서 사용 · 캡슐 발동): 마리엔 리더 대기시간 단축, 방호 강화 보호막</summary>
        void OnDerivativeExhausted()
        {
            if (Leader != null) ReduceLeaderCooldown(Leader.LeaderReducePerDerivativeExhaust);
            if (GuardCharges <= 0) return;
            GuardCharges--;
            sources.Push(CardLibrary.Mari); // 방호 강화 보호막은 마리엔 기여
            foreach (var a in AliveAllies()) AddShield(a, GuardShield);
            sources.Pop();
            if (GuardCharges == 0) Toast?.Invoke("방호 강화 종료");
        }

        /// <summary>마리엔 방호 강화: 남은 횟수에 n을 더하고, 1회 보호막을 shield로</summary>
        public void AddGuardCharges(int n, int shield)
        {
            GuardCharges += n;
            GuardShield = shield;
            Toast?.Invoke($"방호 강화: 파생 카드 {GuardCharges}장이 소멸할 때까지 모든 아군 보호막 {shield}");
        }

        void PutIntoHand(CardInstance c, DrawSource src)
        {
            c.HandCostMod = 0;
            if (Hand.Count >= BattleConfig.AbsoluteHandCap)
            {
                c.Zone = Zone.Discard;
                Discard.Add(c);
                CardOverflowed?.Invoke(c, src);
                return;
            }
            c.Zone = Zone.Hand;
            Hand.Add(c);
            if (Hand.Count > MaxHandSeen) MaxHandSeen = Hand.Count;
            CardEnteredHand?.Invoke(c, src);
            TryFuseChains();
            TryFuseTriple();
        }

        // ───────── 나유시우스: 트리플 (같은 파생 카드 3장 융합) ─────────
        public const int TripleFuseCount = 3;

        /// <summary>
        /// 손패에 나유시우스의 같은 색별 파생 카드(딜 · 카드 프레스 · 리바이 · 리드로우 · 트릭)가 3장 모이면 합쳐서 [트리플] 1장으로 (2026-11-20).
        /// 합쳐진 3장은 사라짐 (소멸로 세지 않음: 방호 강화 · 마리엔 리더 대기시간에 들어가지 않음). 완전 수복과 달리 다시 나뉘지 않음
        /// </summary>
        void TryFuseTriple()
        {
            var group = Hand.Where(h => CardLibrary.IsTripleMaterial(h.Def)).GroupBy(h => h.Def.Id).FirstOrDefault(g => g.Count() >= TripleFuseCount);
            if (group == null) return;
            var parts = group.Take(TripleFuseCount).ToList();
            foreach (var p in parts)
            {
                Hand.Remove(p);
                p.HandCostMod = 0;
                p.Zone = Zone.Limbo;
            }
            var fused = NewInstance(CardLibrary.TripleCard, Zone.Limbo);
            CardsFused?.Invoke(parts, fused);
            Toast?.Invoke($"{parts[0].Def.Name} {TripleFuseCount}장이 합쳐져 트리플이 됨");
            PutIntoHand(fused, DrawSource.Generated);
        }

        // ───────── 이소카: 완전 수복 (연쇄 수복 5장 융합) ─────────
        public const int ChainFuseCount = 5;

        /// <summary>손패에 연쇄 수복이 5장 모이면 합쳐서 완전 수복 1장으로. 합쳐진 5장은 완전 수복이 손을 떠날 때 돌아옴</summary>
        void TryFuseChains()
        {
            var parts = Hand.Where(h => h.Def.Id == CardLibrary.ChainId).Take(ChainFuseCount).ToList();
            if (parts.Count < ChainFuseCount) return;
            foreach (var p in parts)
            {
                Hand.Remove(p);
                p.HandCostMod = 0;
                p.Zone = Zone.Limbo;
            }
            var fused = NewInstance(CardLibrary.FullRepairCard, Zone.Limbo);
            fused.Fused = parts;
            CardsFused?.Invoke(parts, fused);
            Toast?.Invoke($"연쇄 수복 {ChainFuseCount}장이 합쳐져 완전 수복이 됨");
            PutIntoHand(fused, DrawSource.Generated);
        }

        /// <summary>
        /// 완전 수복을 다시 연쇄 수복 5장으로 되돌림. 사용했을 때 (어느 더미에도 없음) → 버린 패로,
        /// 버려졌을 때 → 버린 패의 그 자리에, 리셔플로 덱에 돌아갔을 때 → 덱의 그 자리에. 손에 다시 들어와 있으면 그대로 둠
        /// </summary>
        public void SplitFused(CardInstance c)
        {
            if (c?.Fused == null || c.Zone == Zone.Hand) return;
            var parts = c.Fused;
            c.Fused = null;
            List<CardInstance> pile;
            Zone zone;
            int at;
            if (c.Zone == Zone.Deck && Deck.Contains(c)) { pile = Deck; zone = Zone.Deck; at = Deck.IndexOf(c); Deck.RemoveAt(at); }
            else if (c.Zone == Zone.Discard && Discard.Contains(c)) { pile = Discard; zone = Zone.Discard; at = Discard.IndexOf(c); Discard.RemoveAt(at); }
            else { pile = Discard; zone = Zone.Discard; at = Discard.Count; }
            if (c.Zone == Zone.Deck || c.Zone == Zone.Discard) c.Zone = Zone.Limbo; // 껍데기 카드는 사라짐
            foreach (var p in parts) p.Zone = zone;
            pile.InsertRange(at, parts);
        }

        void OnAbilityDraw()
        {
            var s = SrcStats;
            if (s != null) s.Drawn++;
            else Stats.CommandDraws++; // 주인 없는 능력 드로우 = 버리기 명령
            if (suppressLeaderReduce || capsuleDrawDepth > 0 || Leader == null) return;
            ReduceLeaderCooldown(Leader.LeaderReducePerDraw);
        }

        /// <summary>리더 스킬 대기시간 단축. 리더 스킬 자신의 효과로는 줄지 않음 (규칙 해석 3번을 모든 리더에 적용)</summary>
        void ReduceLeaderCooldown(float seconds)
        {
            if (seconds <= 0f || Leader == null || resolvingLeader != null || suppressLeaderReduce) return;
            if (LeaderCooldown > 0f) LeaderCooldown = Math.Max(0f, LeaderCooldown - seconds);
        }

        void Recycle()
        {
            var list = new List<CardInstance>(Discard);
            Discard.Clear();
            ShuffleList(list);
            foreach (var c in list) c.Zone = Zone.Deck;
            Deck.AddRange(list);
            RecycleCount++;
            Recycled?.Invoke(list.Count);

            if (HasCharacter(CardLibrary.Nayu))
            {
                RecycleProgress++;
                if (RecycleProgress >= RecycleNeed)
                {
                    RecycleProgress = 0;
                    RecycleBonus++;
                    // 3회마다 고정 (순환이 생각보다 느려서 증가 규칙은 뺌)
                    Toast?.Invoke($"트리플 리사이클 부스터 +{RecycleBonus}");
                }
            }
        }

        public CardInstance Generate(CardDef def)
        {
            var c = NewInstance(def, Zone.Limbo);
            PutIntoHand(c, DrawSource.Generated);
            var s = SrcStats;
            if (s != null) s.Generated++;
            return c;
        }

        public void GenerateByColor(CardColor color)
        {
            var def = CardLibrary.Derivative(color);
            if (def != null) Generate(def); // 주황(트리플)을 뽑으면 파생 카드가 생기지 않음
        }

        /// <summary>뽑은 카드 색마다 나유시우스의 파생 카드 1장 (드로우 · 셔플 · 리셔플)</summary>
        public void GenerateByColors(IEnumerable<CardInstance> drawn)
        {
            foreach (var d in drawn) GenerateByColor(d.Def.Color);
        }

        // ───────── 카드 사용 ─────────
        public bool Play(CardInstance c)
        {
            if (!CanPlay(c)) return false;

            int cost = EffectiveCost(c);
            bool refund = RefundsOnPlay(c);
            Cost -= cost;
            Hand.Remove(c);
            c.HandCostMod = 0;
            c.Zone = Zone.Limbo;
            if (cost > 0) OnCostSpent();

            ComboCounts.TryGetValue(c.Def.Name, out int n);
            ComboCounts[c.Def.Name] = n + 1;
            if (Leader != null) ReduceLeaderCooldown(Leader.LeaderReducePerCardPlayed); // 로제타 리더: 사용한 카드 1장당

            bool exhaust = c.Def.ExhaustOnPlay;
            CardPlayed?.Invoke(c, exhaust);
            if (c.Def.IsLeaderCard) UltimateUsed?.Invoke(c.Def);

            sources.Push(c.Def.Owner);
            var played = Stats.Of(c.Def.Owner);
            if (played != null) played.Played++;
            ArmAmp(c.Def);
            c.Def.OnPlay?.Invoke(this, c);
            FlushAmp();
            if (DivineOf(c.Def) == DivineKind.ExtraDraw) Draw(1);
            if (refund) GainCost(1);
            sources.Pop();

            if (exhaust)
            {
                c.Zone = Zone.Exhausted;
                Exhausted.Add(c);
                if (c.Def.IsDerivative) OnDerivativeExhausted();
            }
            else { c.Zone = Zone.Discard; Discard.Add(c); }

            ManifestEpiphany(c.Def);
            ManifestFlash(c.Def); // 번뜩임은 카드를 사용했을 때만 (버려질 때는 아님)
            FlushHealTransfer();
            CheckEnd();
            return true;
        }

        /// <summary>반짝이는 카드를 사용하거나 능력으로 버렸을 때 강화 발현.
        /// 결과는 RunState에 저장되어 여정 동안 유지되고, 같은 카드는 전부 공유</summary>
        void ManifestEpiphany(CardDef def)
        {
            if (PendingEpiphany.Remove(def.Id))
            {
                EpiState(def).Epiphany = true;
                EpiphanyTriggered?.Invoke(def, false);
            }
            else if (PendingDivine.Remove(def.Id))
            {
                EpiphanyTriggered?.Invoke(def, true);
                Choices.Enqueue(new DivineChoice { Card = def });
                ChoiceChanged?.Invoke();
            }
        }

        /// <summary>테스트용: 강화를 바로 부여 (divine이면 초강화 선택까지)</summary>
        public void ForceEpiphany(CardDef def, bool divine)
        {
            if (!def.CanEpiphany) return;
            var st = EpiState(def);
            PendingEpiphany.Remove(def.Id);
            PendingDivine.Remove(def.Id);
            if (!st.Epiphany)
            {
                st.Epiphany = true;
                EpiphanyTriggered?.Invoke(def, false);
            }
            if (divine && st.Divine == DivineKind.None)
            {
                EpiphanyTriggered?.Invoke(def, true);
                Choices.Enqueue(new DivineChoice { Card = def });
                ChoiceChanged?.Invoke();
            }
        }

        public void ResolveDivine(DivineKind kind)
        {
            if (!(CurrentChoice is DivineChoice dc)) return;
            Choices.Dequeue();
            if (dc.Card.ForcedDivine != DivineKind.None) kind = dc.Card.ForcedDivine; // 선택지가 하나뿐인 카드
            EpiState(dc.Card).Divine = kind;
            DivineChosen?.Invoke(dc.Card, kind);
            ChoiceChanged?.Invoke();
        }

        /// <summary>손패에서 버림. byAbility = 카드·리더 스킬 등 능력에 의한 버림 (버리기 명령은 false)</summary>
        public void DiscardFromHand(CardInstance c, bool byAbility = true)
        {
            if (!Hand.Remove(c)) return;
            c.HandCostMod = 0;
            c.Zone = Zone.Discard;
            Discard.Add(c);
            CardDiscarded?.Invoke(c);
            sources.Push(c.Def.Owner); // 버려질 때 효과는 버려진 카드 주인의 기여
            c.Def.OnDiscard?.Invoke(this, c);
            if (DivineOf(c.Def) == DivineKind.DiscardCost) GainCost(1);
            sources.Pop();
            if (byAbility) ManifestEpiphany(c.Def); // 능력으로 버려질 때도 강화 발현
        }

        /// <summary>버리기 명령: 고른 카드를 버리고 버린 장수의 절반(올림)만큼 드로우</summary>
        public bool DiscardCommand(List<CardInstance> cards)
        {
            if (!DiscardReady || cards == null || cards.Count == 0) return false;
            var valid = cards.Where(c => c.Zone == Zone.Hand).ToList();
            if (valid.Count == 0) return false;
            DiscardCooldown = BattleConfig.DiscardCommandCooldown;
            foreach (var c in valid) DiscardFromHand(c, false);
            Draw((valid.Count + 1) / 2);
            return true;
        }

        public void MoveInHand(CardInstance c, int index)
        {
            if (!Hand.Remove(c)) return;
            index = Math.Max(0, Math.Min(index, Hand.Count));
            Hand.Insert(index, c);
        }

        // ───────── 리더 스킬 ─────────
        public bool UseLeader()
        {
            if (!LeaderReady) return false;
            LeaderCooldown = Leader.LeaderCooldown;
            LeaderUses++;
            ComboCounts.TryGetValue(Leader.LeaderCard.Name, out int n);
            ComboCounts[Leader.LeaderCard.Name] = n + 1;
            LeaderSkillUsed?.Invoke(Leader);
            resolvingLeader = Leader;
            sources.Push(Leader.Id);
            Stats.Of(Leader.Id).LeaderUses++;
            try
            {
                ArmAmp(Leader.LeaderCard); // 전파 증폭은 노랑 카드가 리더 스킬이 된 경우에도 걸림
                Leader.LeaderCard.OnPlay?.Invoke(this, null);
                FlushAmp();
            }
            finally { ampActive = 0; sources.Pop(); resolvingLeader = null; }
            FlushHealTransfer();
            CheckEnd();
            return true;
        }

        /// <summary>리셔플: 손패를 왼쪽부터 덱 맨 위에 넣고 3장 드로우, 뽑은 색마다 파생 카드 생성.
        /// 셔플의 "덱으로 돌아갈 때"는 리셔플 효과가 끝난 뒤 처리 (캐릭터 시트 규칙 해석 2번)</summary>
        public void Reshuffle(bool asLeaderSkill)
        {
            var returned = new List<CardInstance>(Hand);
            Hand.Clear();
            for (int i = returned.Count - 1; i >= 0; i--)
            {
                var r = returned[i];
                r.HandCostMod = 0;
                r.Zone = Zone.Deck;
                Deck.Insert(0, r);
            }
            foreach (var r in returned) CardReturnedToDeck?.Invoke(r);

            suppressLeaderReduce = asLeaderSkill; // 규칙 해석 3번: 자기 드로우로는 대기시간이 줄지 않음
            var drawn = Draw(3);
            suppressLeaderReduce = false;
            GainCost(3);

            GenerateByColors(drawn);
            foreach (var r in returned)
            {
                bool recover = DivineOf(r.Def) == DivineKind.DiscardCost; // 초강화 "버려짐 / 돌아감 회수"는 덱으로 돌아갈 때도 발동
                if (r.Def.OnReturnToDeck == null && !recover) continue;
                sources.Push(r.Def.Owner); // 덱으로 돌아갈 때 효과는 그 카드 주인의 기여
                r.Def.OnReturnToDeck?.Invoke(this, r);
                if (recover) GainCost(1);
                sources.Pop();
            }
        }

        // ───────── 조커 ─────────
        public void RequestJoker(bool epiphany)
        {
            if (Deck.Count == 0 && Discard.Count == 0) return;
            int times = 1 + TakeAmp(); // 전파 증폭: 가져오는 장수가 늘어남 (1장씩 차례로 고름)
            for (int i = 0; i < times; i++) Choices.Enqueue(new JokerChoice { Epiphany = epiphany });
            ChoiceChanged?.Invoke();
        }

        public void ResolveJoker(CardInstance pick)
        {
            if (!(CurrentChoice is JokerChoice jc)) return;
            Choices.Dequeue();
            if (pick != null)
            {
                DrawSource src;
                if (Deck.Remove(pick)) src = DrawSource.DeckPick;
                else if (Discard.Remove(pick)) src = DrawSource.DiscardPick;
                else src = DrawSource.Ability;

                if (src != DrawSource.Ability)
                {
                    sources.Push(CardLibrary.Nayu); // 조커 선택은 카드 사용 뒤에 처리돼서 주인을 따로 지정
                    Receive(pick, src);
                    GenerateByColor(pick.Def.Color); // 2026-11-20: 강화 효과였던 파생 카드 생성이 기본 효과로
                    sources.Pop();
                }
            }
            ChoiceChanged?.Invoke();
        }

        // ───────── 효과 ─────────
        public void GainCost(float amount)
        {
            Cost += amount;
            var s = SrcStats;
            if (s != null) s.Cost += amount;
        }

        /// <summary>로제타 압력 조절: 손에 있는 카드의 코스트를 0으로 (손에 있는 동안). 지금 내는 코스트가 이미 0이면 대신 코스트 1 회복</summary>
        public void MakeFreeOrRefund(CardInstance c)
        {
            if (c == null || c.Zone != Zone.Hand) return; // 손패 절대 상한을 넘어 버린 패로 간 카드는 제외
            if (EffectiveCost(c) == 0) { GainCost(1); return; }
            c.HandCostMod = -BaseCost(c.Def);
        }

        /// <summary>파생 카드를 뽑을 패의 무작위 위치에 넣음 (전투가 끝나면 사라짐)</summary>
        public void AddToDeck(CardDef def, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var c = NewInstance(def, Zone.Deck);
                Deck.Insert(Rng.Next(Deck.Count + 1), c);
                var s = SrcStats;
                if (s != null) s.Generated++;
            }
            if (count > 0) Toast?.Invoke($"{def.Name} {count}장을 뽑을 패에 넣음");
        }

        /// <summary>파생 카드를 뽑을 패 맨 위에 넣음</summary>
        public void AddToDeckTop(CardDef def, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Deck.Insert(0, NewInstance(def, Zone.Deck));
                var s = SrcStats;
                if (s != null) s.Generated++;
            }
            if (count > 0) Toast?.Invoke($"{def.Name} {count}장을 뽑을 패 맨 위에 넣음");
        }

        /// <summary>콜스틴 우회 통신: 코스트를 0으로 만들고 n장 드로우한 뒤 코스트를 원래 값 + bonus로 되돌림.
        /// 코스트가 0인 동안 뽑으므로 방전 회로의 색 효과가 코스트 없이 발동. 그 사이에 얻은 코스트(노랑 효과 등)도 더해짐</summary>
        public List<CardInstance> DrawOffTheBooks(int n, int bonus = 0)
        {
            float saved = Cost;
            Cost = 0f;
            try { return Draw(n); }
            finally
            {
                Cost += saved;
                if (bonus > 0) GainCost(bonus); // 되돌릴 때 더 받는 몫은 그 효과 주인(콜스틴)의 코스트 기여
            }
        }

        public void StartOverclock(float seconds)
        {
            OverclockTimer = Math.Max(OverclockTimer, seconds);
            Toast?.Invoke($"오버클럭: {seconds:0}초 동안 모든 카드 코스트 -1");
        }

        public void AddOvercharge(int n)
        {
            Overcharge += n;
            if (n > 0 && Leader != null) ReduceLeaderCooldown(n * Leader.LeaderReducePerOvercharge); // 카스틸 리더: 스택 1당
        }
        public void ConsumeOvercharge() => Overcharge = 0;

        // ───────── 비스티: 연료 · 접목 ─────────
        public void AddFuel(int n) => Fuel += n;

        /// <summary>[연료]를 전부 소모하고 소모한 양을 돌려줌</summary>
        public int ConsumeAllFuel()
        {
            int n = Fuel;
            Fuel = 0;
            return n;
        }

        /// <summary>코스트를 정수 단위로 최대 max까지 소모하고, 소모한 수를 돌려줌 (소수는 내림)</summary>
        public int BurnCost(int max)
        {
            int n = Math.Max(0, Math.Min(max, (int)Math.Floor(Cost + 0.0001f)));
            Cost = Math.Max(0f, Cost - n);
            if (n > 0) OnCostSpent();
            return n;
        }

        /// <summary>코스트를 전부 소모 (0이 됨). 돌려주는 값은 정수로 내린 수</summary>
        public int BurnAllCost()
        {
            int n = Math.Max(0, (int)Math.Floor(Cost + 0.0001f));
            Cost = 0f;
            if (n > 0) OnCostSpent();
            return n;
        }

        public void AddGraft(int n)
        {
            if (n <= 0) return;
            Run.Graft += n;
            Toast?.Invoke($"접목 +{n} → {Run.Graft} (모든 아군이 가하는 피해 +{Run.Graft}, 난망질 {Run.Graft + 1}회 타격)");
        }

        /// <summary>현재 체력이 가장 적은 적 (같으면 앞에 있는 적)</summary>
        public Unit LowestHpEnemy() => Enemies.Where(e => e.Alive).OrderBy(e => e.Hp).FirstOrDefault();

        public static Status WeakStatus(DamageType t)
        {
            switch (t)
            {
                case DamageType.Slash: return Status.Freeze;
                case DamageType.Burn: return Status.Corrode;
                case DamageType.Pierce: return Status.Shock;
                default: return Status.Crack;
            }
        }

        public int DealDamage(Unit t, int baseAmount, DamageType type, CardInstance src)
        {
            if (t == null || !t.Alive) return 0;
            float amt = baseAmount;
            if (src != null && DivineOf(src.Def) == DivineKind.Power) amt = (float)Math.Ceiling(amt * 1.4f);
            amt += RecycleBonus + GraftBonus; // 나유시우스 리사이클 보너스 + 비스티 접목광
            string owner = src != null ? (src.Def.IsDerivative ? null : src.Def.Owner) : Src; // 카드 없이 들어온 피해는 지금 효과의 주인 것 (리더 스킬 = 리더, 방전 회로 = 콜스틴)
            if (owner == CardLibrary.Cast && Overcharge >= 5) amt *= 1.2f;
            bool weak = type != DamageType.None && t.Statuses.ContainsKey(WeakStatus(type));
            if (weak) amt *= BattleConfig.WeakMultiplier;
            // 균열 (기획 문서 3-6): 받는 피해 +10%. 피해 타입과 상관없이 적용되고 약점 배율과 곱해짐
            bool cracked = t.Statuses.ContainsKey(Status.Crack);
            if (cracked) amt *= BattleConfig.CrackDamageTaken;

            int dmg = (int)Math.Round(amt);
            int hpBefore = t.Hp + t.Shield;
            // 비스티 패시브 접목광: 비스티가 살아 있으면 다른 아군의 피해로는 적이 쓰러지지 않고 체력 1이 남음 (막타는 난망질 몫 → [접목])
            // 비스티가 전투 불능이면 풀림 (아무도 적을 쓰러뜨리지 못하는 상황을 막음)
            if ((src?.Def.Owner ?? Src) != CardLibrary.Beast && HasCharacter(CardLibrary.Beast))
                dmg = Math.Min(dmg, Math.Max(0, hpBefore - 1));
            ApplyDamage(t, dmg);
            // 균열 상태에서 약점(타격)으로 맞으면 행동 게이지가 최대치의 20%만큼 밀림 (0 아래로는 안 내려감)
            if (weak && cracked && type == DamageType.Blunt && t.GaugeMax > 0f)
                t.Gauge = Math.Max(0f, t.Gauge - t.GaugeMax * BattleConfig.CrackWeakGaugeLoss);
            TotalDamage += dmg;
            var who = Stats.Of(src?.Def.Owner ?? Src);
            if (who != null) who.Damage += Math.Min(dmg, hpBefore); // 초과 피해는 빼고
            Damaged?.Invoke(t, dmg, weak);
            if (!t.Alive)
            {
                UnitDied?.Invoke(t);
                if (Target == t) Target = Enemies.FirstOrDefault(e => e.Alive);
            }
            return dmg;
        }

        /// <param name="transfer">이소카 회복 전이로 생긴 회복이면 true (다시 전이되지 않음)</param>
        public void Heal(Unit u, int amount, bool transfer = false)
        {
            if (u == null || !u.Alive) return;
            amount += RecycleBonus;
            // 마리엔 패시브 증기식 치유증폭: 받는 회복량 25%(올림) 증가. 불사 연결(+50%)보다 먼저 적용
            int baseAmount = amount;
            int marienBonus = HasCharacter(CardLibrary.Mari) ? (int)Math.Ceiling(amount * 0.25) : 0;
            amount += marienBonus;
            if (LinkTimer > 0f) amount += (int)Math.Ceiling(amount * 0.5); // 불사 연결: 받는 회복량 50%(올림) 증가
            int heal = Math.Min(u.MaxHp - u.Hp, amount);
            if (!transfer && heal > 0) healTransferPool += heal;
            u.Hp += heal;
            // 치유증폭으로 늘어난 몫은 마리엔 기여 (실제로 오른 체력을 늘어난 비율로 나눔)
            int marienShare = marienBonus > 0 && heal > 0 ? (int)Math.Round((double)heal * marienBonus / (baseAmount + marienBonus)) : 0;
            var who = transfer ? Stats.Of(CardLibrary.Iso) : SrcStats; // 회복 전이는 이소카 패시브의 기여
            if (who != null) who.Heal += heal - marienShare;
            if (marienShare > 0) Stats.Of(CardLibrary.Mari).Heal += marienShare;
            int over = amount - heal;
            int toShield = 0;
            // 과잉 수복: 이소카 패시브. 넘친 회복이 전부 보호막이 됨 (상한 없음, 2026-11-20)
            if (over > 0 && HasCharacter(CardLibrary.Iso))
            {
                toShield = over;
                u.Shield += toShield;
                Stats.Of(CardLibrary.Iso).Shield += toShield;
            }
            Healed?.Invoke(u, heal, toShield);
        }

        /// <summary>이소카 회복 전이: 한 번의 효과(카드 1장, 리더 스킬, 지속 회복 1틱)에서 아군이 회복한 양 합계의 1/4(올림)을 이소카가 추가로 회복</summary>
        void FlushHealTransfer()
        {
            int pool = healTransferPool;
            healTransferPool = 0;
            if (pool <= 0) return;
            var iso = Allies.FirstOrDefault(a => a.Char != null && a.Char.Id == CardLibrary.Iso && a.Alive);
            if (iso == null) return;
            Heal(iso, (pool + 3) / 4, transfer: true);
        }

        public void AddHealOverTime(Unit u, CardDef source, float pct, int seconds, bool reduceDamage, bool statusImmune = false)
        {
            if (u == null || !u.Alive) return;
            u.Hots.Add(new HealOverTime { Source = source, Pct = pct, TicksLeft = seconds, ReduceDamage = reduceDamage, StatusImmune = statusImmune });
        }

        public void StartUndyingLink(float seconds)
        {
            LinkTimer = Math.Max(LinkTimer, seconds);
            Toast?.Invoke($"불사 연결: {seconds:0}초 동안 받는 회복량 +50%, 전투 불능 방지");
        }

        /// <summary>뽑을 패(위에서부터) → (allowDiscard면) 버린 패 순서로 조건에 맞는 카드 1장을 찾아 손으로 가져옴. 드로우 취급</summary>
        public CardInstance FetchToHand(Func<CardDef, bool> match, bool allowDiscard)
        {
            var pick = Deck.FirstOrDefault(c => match(c.Def));
            var src = DrawSource.DeckPick;
            if (pick != null) Deck.Remove(pick);
            else if (allowDiscard)
            {
                pick = Discard.FirstOrDefault(c => match(c.Def));
                if (pick != null) { Discard.Remove(pick); src = DrawSource.DiscardPick; }
            }
            if (pick == null) return null;
            return Receive(pick, src);
        }

        /// <summary>뽑을 패에서 조건에 맞는 카드를 전부 손으로 가져옴 (1장씩 드로우 취급). 가져온 장수를 돌려줌</summary>
        public int FetchAllFromDeck(Func<CardDef, bool> match)
        {
            int n = 0;
            CardInstance pick;
            while ((pick = Deck.FirstOrDefault(c => match(c.Def))) != null)
            {
                Deck.Remove(pick);
                Receive(pick, DrawSource.DeckPick);
                n++;
            }
            return n;
        }

        public void AddShield(Unit u, int amount)
        {
            if (u == null || !u.Alive) return;
            amount += RecycleBonus;
            u.Shield += amount;
            var who = SrcStats;
            if (who != null) who.Shield += amount;
            Shielded?.Invoke(u, amount);
        }

        /// <param name="duration">지속시간(초). 이미 더 길게 걸려 있으면 줄이지 않음</param>
        public void ApplyStatus(Unit e, Status s, float duration = BattleConfig.StatusDuration)
        {
            if (e == null || !e.Alive) return;
            if (e.Hots.Any(h => h.StatusImmune)) return; // 강화된 연쇄 수복: 회복 지속 시간 동안 상태이상을 받지 않음
            e.Statuses[s] = e.Statuses.TryGetValue(s, out var left) ? Math.Max(left, duration) : duration;
            StatusApplied?.Invoke(e, s);
        }

        public void ShuffleList<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Rng.Next(i + 1);
                var tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
