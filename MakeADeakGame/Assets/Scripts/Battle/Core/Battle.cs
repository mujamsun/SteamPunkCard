using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 실시간 카드 전투 로직. UnityEngine에 의존하지 않아서 콘솔에서도 시뮬레이션할 수 있음.
    /// 화면 쪽은 이벤트를 구독해서 연출만 담당.
    /// </summary>
    public partial class Battle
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
        /// <summary>이번 전투의 발현: 이 카드(키)를 사용하면 → 같은 캐릭터의 그 카드(값) 1장을 얻음 (전투 시작 시 추첨)</summary>
        public readonly Dictionary<string, CardDef> PendingFlash = new Dictionary<string, CardDef>();
        /// <summary>발현 발동 (사용한 카드, 얻은 카드)</summary>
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
        /// <summary>마지막 버리기 명령에 걸린 쿨다운 전체 길이 (화면의 쿨다운 게이지용)</summary>
        public float DiscardCooldownTotal = BattleConfig.DiscardCommandCooldown;
        public float OverclockTimer;
        public float LinkTimer;           // 이소카 불사 연결 남은 시간
        public int UndyingSaves;          // 불사 연결로 전투 불능을 막은 횟수 (통계용)
        // 스필디 (2026-11-24): 카드 3종의 남은 시간과, 걸 때 강화된 카드였는지 (효과가 끝나면 false로)
        public float InnerTimer, EchoTimer, CriticalTimer;
        public bool InnerEpi, EchoEpi, CriticalEpi;
        /// <summary>효과 확장으로 이로운 효과가 2배가 된 지속 효과 (그 효과가 끝나면 풀림)</summary>
        readonly HashSet<PartyBuff> amplified = new HashSet<PartyBuff>();
        public int RenewCount;            // 기간 갱신이 발동한 횟수 (통계용)
        int echoDepth;                    // 잔향 산란의 추가 발동을 처리하는 중 (추가 발동은 다시 추가 발동하지 않음)
        /// <summary>카드 효과를 처리하는 중이면 그때의 sources 깊이, 아니면 -1. 이 깊이에서 직접 일어난 피해 · 회복 · 보호막만 "카드의" 효과 (패시브 · 장비는 한 단계 더 깊음)</summary>
        int cardFrameDepth = -1;
        /// <summary>기여도를 이 전투원에게 돌림 (잔향 산란의 추가 발동 = 스필디 기여)</summary>
        string creditOverride;
        public int Overcharge;
        /// <summary>카스틸 화약 증량: 다음 전탄 발사의 피해 추가 비율 (0.75 = +75%, 여러 번 쓰면 더해짐, 전탄 발사를 쓰면 0)</summary>
        public float CannonBoost;
        public int Fuel;                  // 비스티 [연료]: 이 전투 안에서만 쌓이고 소모됨
        /// <summary>루시프 [반전]: 남은 횟수. 적의 공격 1회(광역이면 맞은 아군 전부)마다 1 소모하고, 그 공격의 피해를 0으로 만든 뒤 그만큼 회복 (중첩, 상한 없음)</summary>
        public int Inversion;
        // 2026-12-05 기본덱 개편: 방호 강화 · 기관 최신화는 시간제 지속 효과 (스필디 기간 갱신 · 효과 확장 대상)
        /// <summary>마리엔 방호 강화: 남은 시간. 이 동안 파생 카드가 소멸할 때마다 모든 아군 보호막 GuardShield</summary>
        public float GuardTimer;
        public bool GuardEpi;
        /// <summary>로제타 기관 최신화: 남은 시간. 이 동안 파생 카드가 소멸할 때마다 코스트 UpdateGain 회복</summary>
        public float UpdateTimer;
        public bool UpdateEpi;
        /// <summary>방호 강화: 파생 카드 1장이 소멸할 때 모든 아군이 얻는 보호막 (마리엔 단계별, 5단계 10 · 강화 15. 효과 확장이면 2배)</summary>
        public int GuardShield => MarienProf.GuardShield(MariLevel, GuardEpi) * (IsAmplified(PartyBuff.Guard) ? 2 : 1);

        // ───────── 마리엔 숙련도 (2026-12-09, MarienProf) ─────────
        /// <summary>마리엔의 숙련도 단계. 여정에 숙련도가 없으면 5 (= 지금 수치)</summary>
        public int MariLevel => Run.LevelOf(CardLibrary.Mari);
        /// <summary>방열 커튼 열 차단: 남은 시간 · 받는 피해 감소율 (효과 확장이면 2배)</summary>
        public float HeatTimer, HeatPct;
        public float HeatCutNow => HeatTimer > 0f ? Math.Min(1f, HeatPct * (IsAmplified(PartyBuff.Heat) ? 2f : 1f)) : 0f;
        /// <summary>응급 준비 처치 준비: 남은 시간 · 치유증폭에 더하는 비율 (효과 확장이면 2배)</summary>
        public float PrepTimer, PrepPct;
        public float PrepAmpNow => PrepTimer > 0f ? PrepPct * (IsAmplified(PartyBuff.Prep) ? 2f : 1f) : 0f;
        /// <summary>응급 준비 응급 처치: 아군이 받는 다음 회복 1번에 더할 양 (쌓임)</summary>
        public int AidPending;
        /// <summary>긴급 의료보급이 캡슐을 가져오는 중일 때 캡슐 회복 · 보호막 배율 (15단계 1.5 · 25단계 2)</summary>
        float kitFetchMul = 1f;
        /// <summary>이번 전투에서 강화된 방열 커튼을 썼음 (30단계: 다음 전투로 이어진 보호막이 치유증폭을 한 번 더 받음)</summary>
        public bool CurtainEpiUsed;
        /// <summary>전투가 끝날 때 남은 캡슐을 터뜨리는 중 (비상 개봉, 30단계)</summary>
        bool emergencyOpening;
        /// <summary>기관 최신화: 파생 카드 1장이 소멸할 때 회복하는 코스트 (0.25, 강화 0.5. 효과 확장이면 2배)</summary>
        public float UpdateGain => RosettaProf.UpdateGain(RoseLevel, UpdateEpi) * (IsAmplified(PartyBuff.EngineUpdate) ? 2f : 1f);

        // ───────── 숙련도 (2026-12-09) ─────────
        /// <summary>로제타의 숙련도 단계 (RosettaProf 단계표). 여정에 숙련도가 없으면 5 (= 지금 수치)</summary>
        public int RoseLevel => Run.LevelOf(CardLibrary.Rose);
        /// <summary>로제타 패시브의 자연 드로우 · 자연 코스트 회복 보너스 (로제타가 없으면 0)</summary>
        public float RosePassiveBonus => HasCharacter(CardLibrary.Rose) ? RosettaProf.PassiveSpeed(RoseLevel) : 0f;
        /// <summary>로제타 밸브 개방 30단계: 남은 시간 동안 자연 코스트 회복 2배</summary>
        public float ValveSurgeTimer;
        /// <summary>기관 최신화 30단계 전면 최신화의 추가 발동을 처리하는 중 (추가 발동은 다시 추가 발동하지 않음)</summary>
        bool replayingDerivative;
        /// <summary>[최신 기관] 15단계 증기 피스톤: 전투원 id → 다음 카드(피해 · 보호막 · 회복이 있는 카드)에 더할 비율. 쌓이고 상한 없음</summary>
        readonly Dictionary<string, float> pistons = new Dictionary<string, float>();
        public float PistonOf(string charId) => charId != null && pistons.TryGetValue(charId, out var v) ? v : 0f;
        /// <summary>지금 내는 카드에 걸린 증기 피스톤 (0이면 없음) · 그 카드가 피해 · 보호막 · 회복을 냈는지</summary>
        float activePiston;
        bool pistonHit;
        /// <summary>지금 내는 카드가 직접 낸 피해 · 보호막 · 회복이면 증기 피스톤 배율 (잔향 산란 · 패시브 · 장비처럼 한 단계 깊은 효과는 제외)</summary>
        float PistonMul()
        {
            if (activePiston <= 0f || echoDepth > 0 || cardFrameDepth < 0 || sources.Count != cardFrameDepth) return 1f;
            pistonHit = true;
            return 1f + activePiston;
        }
        /// <summary>이번 전투에서 소멸한 파생 카드 수 (손에서 사용 · 뽑혀서 발동). 카스틸 약점 저격의 피해에 씀</summary>
        public int DerivativesExhausted;
        public int AmpDraw;               // 콜스틴 전파 증폭: 다음에 쓰는 노랑 카드(노랑 리더 스킬)에 더해질 드로우 장수
        public int CircuitCount;          // 콜스틴 방전 회로: 덱에 넣은 진공관 수 (통계용. 2026-12-05 전에는 색 효과가 발동한 횟수)
        public float CircuitCostSpent;    // 콜스틴 방전 회로: 진공관을 넣느라 쓴 코스트 합계 (통계용)
        public int RecycleCount;
        public int TotalDamage;
        public int LeaderUses;
        public int MaxHandSeen;
        /// <summary>튜토리얼 (2026-11-29): true면 적의 행동 게이지가 차지 않음 (시간 · 상태이상은 그대로 흐름)</summary>
        public bool EnemiesHold;
        public Unit Target;
        public BattleResult Result;
        public CharacterDef Leader;
        public Encounter Encounter;

        // 웨이브 (2026-11-22): 지금 웨이브의 적이 모두 쓰러지면 알림이 뜨는 동안 멈췄다가 다음 웨이브의 적이 나옴
        /// <summary>지금 몇 번째 웨이브인지 (0부터)</summary>
        public int Wave;
        public int WaveCount = 1;
        /// <summary>웨이브 알림이 끝날 때까지 남은 시간. 0보다 크면 전투가 멈춰 있고 카드 · 리더 스킬 · 버리기 명령을 쓸 수 없음</summary>
        public float WaveBreak;
        bool waveSpawnPending;        // 알림이 끝나면 다음 웨이브의 적으로 바꿔야 함
        public bool InWaveBreak => WaveBreak > 0f;
        /// <summary>알림이 뜰 웨이브 (0부터): 다음 웨이브를 기다리는 중이면 그 웨이브, 아니면 지금 웨이브</summary>
        public int IncomingWave => waveSpawnPending ? Wave + 1 : Wave;
        /// <summary>웨이브 알림 시작 (웨이브 번호, 전체 웨이브 수). 첫 웨이브는 전투가 시작될 때</summary>
        public event Action<int, int> WaveIncoming;
        /// <summary>다음 웨이브의 적이 나옴 (웨이브 번호). 첫 웨이브에서는 불리지 않음</summary>
        public event Action<int> WaveStarted;

        /// <summary>이번 전투의 전투원별 기여도</summary>
        public readonly Contribution Stats = new Contribution();
        // 지금 처리 중인 효과의 주인 (캐릭터 id). 비어 있으면 누구의 것도 아닌 효과 (자연 드로우, 버리기 명령 등)
        readonly SourceStack sources = new SourceStack();
        string Src => sources.Count > 0 ? sources.Peek() : null;

        /// <summary>
        /// sources에 넣을 때마다 번호를 붙임 (2026-11-28). 화면 연출(ImpactGate)이 "이 피해 · 회복 · 보호막이 어느 카드 · 캡슐 · 방전에서 나왔는지" 알려고 씀.
        /// 전투 계산에는 쓰지 않음
        /// </summary>
        sealed class SourceStack : Stack<string>
        {
            readonly Stack<int> ids = new Stack<int>();
            int last;
            public new void Push(string s) { base.Push(s); ids.Push(++last); }
            public new string Pop() { ids.Pop(); return base.Pop(); }
            public int Top => ids.Count > 0 ? ids.Peek() : 0;
            public int Next => last + 1;
            public bool Has(int id) => ids.Contains(id);
        }
        /// <summary>지금 처리 중인 효과의 번호 (0 = 아무 효과도 처리 중이 아님)</summary>
        public int ScopeId => sources.Top;
        /// <summary>다음에 시작될 효과의 번호. CardPlayed · CardBurst · LeaderSkillUsed는 효과가 시작되기 바로 전에 불리므로 그 효과가 이 번호를 받음</summary>
        public int NextScopeId => sources.Next;
        /// <summary>그 번호의 효과가 아직 처리 중인지</summary>
        public bool ScopeOpen(int id) => id > 0 && sources.Has(id);
        CharStats SrcStats => Stats.Of(Src);

        int nextUid = 1;
        bool suppressLeaderReduce;
        int capsuleDrawDepth;         // 뽑히면 발동하는 카드(구급 캡슐 등)의 대신 드로우 중: 능력 드로우로 세지만 리더 대기시간(드로우 조건)은 줄이지 않고, 방전 회로의 진공관도 생기지 않음
        int burstDepth;               // 뽑히면 발동하는 카드가 겹쳐 터지는 깊이 (덱에 그런 카드가 수백 장 이어져 있어도 호출이 끝없이 깊어지지 않게 함)
        readonly Queue<string> deferredBurstDraws = new Queue<string>(); // 깊이 한도를 넘어 미뤄 둔 대신 드로우 (그 드로우의 주인 id). 맨 바깥에서 차례로 처리
        int ampActive;                // 지금 처리 중인 노랑 카드에 걸린 전파 증폭 장수: 그 카드의 첫 드로우에 더해지고, 드로우가 없는 카드면 효과가 끝난 뒤 따로 뽑음
        int drawBatchDepth;           // 여러 장을 한 번에 뽑는 중 (Draw)
        float circuitBank;            // 이번에 한꺼번에 뽑는 동안 방전 회로 노랑 효과로 회복한 코스트: 같은 드로우의 다른 색 효과가 이 몫을 쓰지 않음
        CharacterDef resolvingLeader; // 리더 스킬 효과를 처리하는 동안만 설정
        int healTransferPool;             // 이소카 회복 전이: 이번 효과에서 아군이 회복한 양 합계

        // 장비 (2026-11-22): 이번 전투 동안만 유지되는 값
        readonly Dictionary<string, int> equipPlays = new Dictionary<string, int>();   // 전투원 id → 쓴 카드 장수 (파생 카드 제외). 연속 가압기 · 연동 급지기
        readonly Dictionary<string, int> linkFeedBursts = new Dictionary<string, int>(); // 전투원 id → 터진 구급 캡슐 수. 연동 급지기만 셈 (2026-12-02)
        readonly Dictionary<string, int> equipHits = new Dictionary<string, int>();    // 전투원 id → 공격받은 횟수. 반동 축전기
        readonly HashSet<string> equipOnce = new HashSet<string>();                    // 전투당 1번인 효과가 이미 발동함 ("전투원 id/효과")
        readonly Dictionary<string, float> lifestealBank = new Dictionary<string, float>(); // 전투원 id → 아직 회복으로 바꾸지 않은 흡열 도관 몫
        int equipLeaderStacks;        // 리더 스킬을 쓴 횟수 (출력 증폭기)
        float drawCostBank;           // 순환 계수기: 뽑은 카드가 코스트 1이 될 때까지 쌓인 몫
        bool recycleDrawing;          // 재장전 태엽의 드로우를 처리하는 중 (이 드로우로 일어난 리사이클은 다시 드로우를 주지 않음)
        bool timedHealDone;           // 정기 점검 시계가 이미 발동함

        // ───────── 이벤트 (화면 연출용) ─────────
        public event Action<CardInstance, DrawSource> CardEnteredHand;
        public event Action<CardInstance, DrawSource> CardOverflowed;   // 손패 절대 상한 초과로 버린 패행
        public event Action<CardInstance, bool> CardPlayed;            // bool = 소멸
        public event Action<CardInstance> CardDiscarded;
        public event Action<CardInstance> CardReturnedToDeck;
        public event Action<CardInstance> CardBurst;                   // 뽑히자마자 발동하고 소멸 (구급 캡슐)
        public event Action<CardInstance, bool, Unit> CircuitTriggered; // 색 진공관이 터져 색 효과가 발동 (터진 진공관, 항상 false (코스트는 진공관을 넣을 때 냄), 대상: 빨강 · 보라 = 적, 초록 = 아군, 파랑 · 노랑 = null). 2026-12-05 전에는 콜스틴이 뽑는 순간 발동했음
        public event Action<CardInstance, CardDef, bool> TubeAdded;     // 콜스틴 방전 회로: 자기 카드로 뽑은 카드의 색 진공관이 덱에 들어감 (뽑힌 카드, 진공관, 코스트를 썼는지)
        public event Action<Unit> DischargeZapped;                     // 콜스틴 방전 회로: 드로우마다 관통 피해 3을 맞는 적 (피해보다 먼저)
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
                    Id = ch.Id, Name = ch.Name, Rgb = ch.Rgb, MaxHp = b.Run.MaxHpOf(ch), Hp = b.Run.StartHp(ch), Char = ch, // 여정 체력 이어받기 (최대 체력은 장비 포함)
                    Shield = (int)b.Run.EquipSum(ch.Id, e => e.StartShield),
                });
                foreach (var def in ch.Cards)
                {
                    if (def == b.Leader.LeaderCard) continue; // 리더 카드는 덱에서 빠지고 리더 스킬이 됨
                    // 정식 여정이면 모은 장수만큼, 프로토타입이면 원래 장수대로
                    int copies = b.Run.OwnedCount(def);
                    for (int i = 0; i < copies; i++) b.Deck.Add(b.NewInstance(def, Zone.Deck));
                }
            }
            foreach (var e in b.Run.CommonCards) // 공용 카드: 붙인 전투원이 참전 중이면 그 전투원의 카드로
                if (b.Run.ActiveParty().Any(ch => ch.Id == e.Owner))
                {
                    var def = CardLibrary.Common(e.Id, e.Owner);
                    if (def != null) b.Deck.Add(b.NewInstance(def, Zone.Deck));
                }
            if (!b.Run.IsPrototype) // 저주 (2026-11-29): 여정 덱에 든 장수만큼
                for (int i = 0; i < b.Run.CurseCount; i++) b.Deck.Add(b.NewInstance(CardLibrary.Curse, Zone.Deck));
            b.ShuffleList(b.Deck);

            // 마리엔 방열 커튼 30단계: 앞 전투에서 남은 커튼 보호막이 이어짐. 강화된 커튼이었으면 치유증폭을 한 번 더 받음 (올림)
            if (b.Run.CarriedShield.Count > 0)
            {
                foreach (var a in b.Allies)
                {
                    if (a.Char == null || !b.Run.CarriedShield.TryGetValue(a.Char.Id, out int keep) || keep <= 0) continue;
                    if (b.Run.CarriedShieldAmp) keep += (int)Math.Ceiling(keep * b.MarienAmpRate(a, true) - 0.0001);
                    a.Shield += keep;
                    a.CurtainShield += keep;
                }
                b.Run.CarriedShield.Clear();
            }

            if (b.Run.HasEquips) // 장비 (역류 가압기): 전투 시작 시 현재 체력을 잃음 (내림, 1 아래로는 내려가지 않음)
                foreach (var a in b.Allies)
                {
                    float loss = b.Run.EquipSum(a.Char.Id, q => q.StartHpLossPct);
                    if (loss > 0f) a.Hp = Math.Max(1, a.Hp - (int)Math.Floor(a.Hp * Math.Min(0.9f, loss)));
                }

            // 프로토타입은 항상 같은 적. 정식 여정은 지도에서 고른 칸의 적, 지도가 없으면 (시뮬레이션) 몇 번째 전투인지에 따라 (이긴 횟수 + 1)
            // 튜토리얼처럼 적 구성이 정해진 여정이면 그것을 씀
            b.Encounter = b.Run.Challenge != null ? b.Run.Challenge.CurrentEncounter() // 세이브 데이터 도전 스테이지 (2026-11-30)
                : b.Run.FixedEncounter != null ? b.Run.FixedEncounter
                : b.Run.IsPrototype ? Encounters.Prototype()
                : b.Run.Map != null && b.Run.Map.Current != null ? b.Run.Map.CurrentEncounter()
                : Encounters.ForJourney(b.Run.BattlesWon + 1);
            b.Enemies.AddRange(b.Encounter.Enemies);
            b.WaveCount = b.Encounter.WaveCount;

            b.Cost = Math.Max(0f, BattleConfig.StartCost + b.EquipParty(e => e.StartCost)); // 과열 배기관은 시작 코스트를 줄임
            b.DrawTimer = BattleConfig.DrawInterval;
            b.LeaderCooldown = b.Leader.LeaderCooldown * (1f - Math.Min(Equipment.LeaderCooldownCap, b.EquipParty(e => e.LeaderCooldownPct)));
            b.Target = b.Enemies[System.Math.Min(b.Encounter.TargetIndex, b.Enemies.Count - 1)];
            return b;
        }

        /// <summary>화면이 이벤트를 구독한 뒤 호출. 강화를 추첨하고 시작 손패를 뽑음.</summary>
        public void Start()
        {
            RollBattleEpiphanies();
            int startHand = BattleConfig.StartHand + (int)EquipParty(e => e.StartHand);
            for (int i = 0; i < startHand; i++) DrawOne(DrawSource.Natural);
            if (Run.HasEquips) EquipStartFetch();
            if (Run.PendingDivine.Count > 0) // 이벤트에서 받은 초강화: 종류를 지금 고름
            {
                foreach (var def in Run.PendingDivine)
                    if (EpiState(def).Divine == DivineKind.None) Choices.Enqueue(new DivineChoice { Card = def });
                Run.PendingDivine.Clear();
                ChoiceChanged?.Invoke();
            }
            if (WaveCount > 1) // 웨이브가 하나뿐인 전투 (고정 5전 · 전투 프로토타입)는 알림 없이 바로 시작
            {
                WaveBreak = BattleConfig.WaveIntroSeconds;
                WaveIncoming?.Invoke(0, WaveCount);
            }
        }

        /// <summary>웨이브 알림이 끝났을 때: 다음 웨이브의 적으로 바꿈. 쓰러진 앞 웨이브의 적은 사라짐</summary>
        void SpawnNextWave()
        {
            waveSpawnPending = false;
            Wave++;
            Enemies.Clear();
            Enemies.AddRange(Encounter.WaveUnits(Wave));
            Target = Enemies[Encounters.FirstTarget(Enemies)];
            var arrived = Rules; // 규칙이 있는 보스(아멜칸토)가 뒤 웨이브로 나옴 (도전 13스테이지, 2026-12-01)
            if (arrived != null) ApplyRulesOnArrival(arrived);
            WaveStarted?.Invoke(Wave);
            CastilOnWaveStart(); // 카스틸 전탄 발사 30단계: 이월한 초과 피해
        }

        /// <summary>
        /// 규칙이 있는 보스(아멜칸토)가 2번째 뒤의 웨이브로 나올 때 (도전 13스테이지, 2026-12-01). 혼자 나오는 원래 전투는 빈손으로 시작하므로,
        /// 앞 웨이브에서 쌓아 온 것에도 그 규칙을 적용해서 원래 전투보다 약해지지 않게 함:
        /// · 버프 차단 → 걸려 있던 지속 효과 · 지속 회복 · 방호 강화가 모두 사라짐
        /// · 회복 · 보호막 감소 → 쌓아 둔 보호막도 같은 비율(깎는 양 올림)로 깎임
        /// · 버리기 쿨다운 → 남은 쿨다운이 이 전투의 쿨다운보다 길면 거기까지로 (손패 소멸 대응용 규칙이라 원래 전투의 조건에 맞춤)
        /// </summary>
        void ApplyRulesOnArrival(BossRules r)
        {
            if (r.BlockBuffs)
            {
                bool any = ActivePartyBuffs().Count > 0 || Allies.Any(a => a.Hots.Count > 0);
                OverclockTimer = LinkTimer = InnerTimer = EchoTimer = CriticalTimer = GuardTimer = UpdateTimer = HeatTimer = PrepTimer = 0f;
                HeatPct = PrepPct = 0f;
                InnerEpi = EchoEpi = CriticalEpi = GuardEpi = UpdateEpi = false;
                amplified.Clear();
                foreach (var a in Allies) a.Hots.Clear();
                if (any) Toast?.Invoke("버프 차단: 걸려 있던 지속 효과가 모두 사라짐");
            }
            if (r.RestoreCut > 0f)
                foreach (var a in Allies)
                    if (a.Shield > 0) { a.Shield = BossRules.Cut(a.Shield, r.RestoreCut); a.CurtainShield = Math.Min(a.CurtainShield, a.Shield); }
            if (r.DiscardCooldown > 0f && DiscardCooldown > r.DiscardCooldown)
                DiscardCooldown = DiscardCooldownTotal = r.DiscardCooldown;
        }

        /// <summary>장비 (지정 배송관): 전투 시작 시 착용자의 카드 중 코스트가 가장 높은 것을 뽑을 패에서 가져옴 (드로우 취급)</summary>
        void EquipStartFetch()
        {
            foreach (var a in AliveAllies())
            {
                string id = a.Char.Id;
                int n = (int)Run.EquipSum(id, q => q.StartFetch);
                for (int i = 0; i < n; i++)
                {
                    var pick = Deck.Where(c => !c.Def.IsDerivative && c.Def.Owner == id).OrderByDescending(c => BaseCost(c.Def)).FirstOrDefault();
                    if (pick == null) break;
                    Deck.Remove(pick);
                    UnitNote?.Invoke(a, "지정 배송");
                    sources.Push(id);
                    try { Receive(pick, DrawSource.DeckPick); }
                    finally { sources.Pop(); }
                }
            }
        }

        /// <summary>파티 효과 장비의 합계: 살아 있는 전투원이 낀 장비만 셈 (착용자가 쓰러지면 효과가 끊김)</summary>
        public float EquipParty(Func<EquipDef, float> f)
        {
            if (!Run.HasEquips) return 0f;
            float sum = 0f;
            foreach (var a in Allies)
                if (a.Alive && a.Char != null) sum += Run.EquipSum(a.Char.Id, f);
            return sum;
        }

        /// <summary>
        /// 카제나 방식: 전투 시작 시 덱의 카드 종류마다 이번 전투에 무엇이 일어날지 정함. 카드 1종에 하나만.
        /// - 발현 (정식 여정만): 주인 캐릭터에게 아직 다 모으지 못한 카드가 있으면 20% → "이 카드를 쓰면 그 카드 1장을 얻음"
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
            float luck = EquipParty(q => q.LuckPct); // 장비 (행운의 톱니): 세 확률에 모두 더해짐
            foreach (var c in Deck)
            {
                var def = c.Def;
                if (def.IsDerivative || !seen.Add(def.Id)) continue;

                if (!Run.IsPrototype)
                {
                    var pool = Run.IncompleteCards(def.Owner)
                        .Where(d => Run.OwnedCount(d) + (promised.TryGetValue(d.Id, out var p) ? p : 0) < d.Copies).ToList();
                    if (pool.Count > 0 && Rng.NextDouble() < BattleConfig.FlashChance + luck)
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
                    if (Rng.NextDouble() < BattleConfig.EpiphanyChance + luck) PendingEpiphany.Add(def.Id);
                }
                else if (st.Divine == DivineKind.None)
                {
                    if (Rng.NextDouble() < BattleConfig.DivineChance + luck) PendingDivine.Add(def.Id);
                }
            }

            var names = Deck.Select(c => c.Def).Distinct()
                .Where(d => PendingEpiphany.Contains(d.Id) || PendingDivine.Contains(d.Id) || PendingFlash.ContainsKey(d.Id))
                .Select(d => PendingFlash.TryGetValue(d.Id, out var r) ? $"{d.Name}(발현→{r.Name})"
                    : PendingDivine.Contains(d.Id) ? d.Name + "(초강화)" : d.Name).ToList();
            if (names.Count > 0) Toast?.Invoke("이번 전투에 반짝이는 카드: " + string.Join(", ", names));
        }

        public bool IsPendingEpiphany(CardDef def) => PendingEpiphany.Contains(def.Id);
        public bool IsPendingDivine(CardDef def) => PendingDivine.Contains(def.Id);
        /// <summary>이 카드를 쓰면 발현으로 얻는 카드 (없으면 null)</summary>
        public CardDef FlashRewardOf(CardDef def) => PendingFlash.TryGetValue(def.Id, out var r) ? r : null;

        /// <summary>발현: 반짝이는 카드를 사용하면 약속된 카드 1장을 얻음. 여정 덱에 1장 추가되고 바로 손으로 들어옴</summary>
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
                ? $"발현: {reward.Name} {reward.Copies}/{reward.Copies}장 다 모음! 이제 강화를 받을 수 있어요"
                : $"발현: {reward.Name} {Run.OwnedCount(reward)}/{reward.Copies}장");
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
                return BattleConfig.BaseHandLimit + bonus + (int)EquipParty(e => e.HandLimit); // 장비 (확장 카드 걸이)
            }
        }

        public bool NaturalDrawPaused => Hand.Count >= HandLimit;

        /// <summary>자연 드로우 속도 배율 (로제타 패시브: +30%). 드로우 타이머가 이 배율로 빨리 줄어듦.
        /// 스필디 내실 강화의 "대기시간 -40%"는 속도 +66.7%(= 1/0.6 - 1)로 바꿔 로제타 패시브 +30%와 더함 (합연산). 대기시간 -100% 이상이면 매 틱 1장</summary>
        public float NaturalDrawSpeed
        {
            get
            {
                float bonus = RosePassiveBonus; // 로제타 패시브 (숙련도 단계별, 5단계 +30%)
                float cut = InnerDrawCut;
                if (cut > 0f) bonus += cut >= 0.999f ? 100000f : cut / (1f - cut);
                float slow = Rules?.NaturalSpeedMul ?? 1f; // 최종 보스 (아멜칸토): 자연 드로우 속도 25% 감소
                return (1f + bonus) * (1f + EquipParty(e => e.DrawSpeedPct)) * slow * CurseMul;
            }
        }
        /// <summary>다음 자연 드로우까지 실제로 남은 시간(초)</summary>
        public float SecondsToNextDraw => Math.Max(0f, DrawTimer) / NaturalDrawSpeed;

        /// <summary>내실 강화: 자연 드로우 대기시간 감소 비율 (0.4 = -40%. 효과 확장이면 2배)</summary>
        public float InnerDrawCut => InnerTimer > 0f ? (InnerEpi ? CardLibrary.InnerCutEpi : CardLibrary.InnerCut) * (IsAmplified(PartyBuff.Inner) ? 2f : 1f) : 0f;
        /// <summary>내실 강화: 자연 코스트 회복 배율 (1.75배. 효과 확장이면 늘어난 몫이 2배 → 2.5배)</summary>
        public float InnerRegenMul => InnerTimer > 0f ? 1f + (InnerEpi ? CardLibrary.InnerRegenEpi : CardLibrary.InnerRegen) * (IsAmplified(PartyBuff.Inner) ? 2f : 1f) : 1f;
        /// <summary>임계 가압: 지금 아군이 가하는 피해에 더해지는 비율 (보유 코스트 × 3%, 올림. 효과 확장이면 코스트 1당 2배)</summary>
        public float CriticalDamagePct => CriticalTimer > 0f
            ? (float)Math.Ceiling(Math.Max(0f, Cost) * (CriticalEpi ? CardLibrary.CriticalPctEpi : CardLibrary.CriticalPct) * (IsAmplified(PartyBuff.Critical) ? 2f : 1f) - 0.0001f) / 100f : 0f;

        public float CostRegenRate
        {
            get
            {
                float rate = BattleConfig.CostRegen * (1f + RosePassiveBonus);
                if (OverclockTimer > 0f) rate *= 1f + RosettaProf.OverclockRegen(RoseLevel); // 오버클럭 6단계~: 지속 중 자연 코스트 회복 +
                if (ValveSurgeTimer > 0f) rate *= 2f; // 밸브 개방 30단계
                rate *= 1f + EquipParty(e => e.CostRegenPct); // 장비 (보조 보일러)
                rate *= InnerRegenMul; // 스필디 내실 강화 (곱연산)
                if (Cost >= BattleConfig.CostSoftCap && CriticalTimer <= 0f) // 스필디 임계 가압 중에는 과압 감속 없음
                    rate /= 3f + (float)Math.Floor(Cost - BattleConfig.CostSoftCap);
                rate *= Rules?.NaturalSpeedMul ?? 1f; // 최종 보스 (아멜칸토): 자연 코스트 회복 속도 25% 감소
                rate *= CurseMul; // 저주: 손에 있는 장수만큼 절반씩
                for (int i = 0; i < Enemies.Count; i++) // 2막 증기 누출기: 살아 있는 동안 -25% (여럿이면 곱함)
                    if (Enemies[i].Alive && Enemies[i].Gimmick == Gimmick.Leak) rate *= 0.75f;
                return rate;
            }
        }

        // ───────── 저주 (2026-11-29) ─────────
        /// <summary>손에 든 저주 카드 장수</summary>
        // ───────── 2막 기믹 적 · CPU (2026-11-29) ─────────
        /// <summary>색 봉인 드론: 이 색의 카드를 SealTimer초 동안 못 냄</summary>
        public CardColor SealedColor;
        public float SealTimer;

        void TickAct2(float dt)
        {
            if (SealTimer > 0f) SealTimer = Math.Max(0f, SealTimer - dt);
            // 고철 더미: 시간이 지나면 손에서 사라짐
            for (int i = Hand.Count - 1; i >= 0; i--)
            {
                var c = Hand[i];
                if (!c.Def.IsJunk) continue;
                c.JunkLeft -= dt;
                if (c.JunkLeft <= 0f) RemoveJunk(c);
            }
            // CPU 과부하 (피해 감소 100%): 행동 게이지와 상관없이 바로
            foreach (var e in Enemies.ToList())
                if (e.Alive && e.Cpu != null && e.Cpu.OverloadPending && Result == BattleResult.None) CpuOverload(e);
        }

        void RemoveJunk(CardInstance c)
        {
            if (!Hand.Remove(c)) return;
            c.Zone = Zone.Exhausted;
            Exhausted.Add(c);
            CardDiscarded?.Invoke(c);
        }

        /// <summary>기믹 적이 공격한 뒤의 방해</summary>
        void GimmickAfterAttack(Unit e)
        {
            switch (e.Gimmick)
            {
                case Gimmick.Junk:
                    var j = NewInstance(CardLibrary.Junk, Zone.Limbo);
                    j.JunkLeft = CardLibrary.JunkSeconds;
                    sources.Push(null);
                    try { PutIntoHand(j, DrawSource.Generated); }
                    finally { sources.Pop(); }
                    UnitNote?.Invoke(e, "고철 투척");
                    break;
                case Gimmick.Drain:
                    Cost = Math.Max(0f, Cost - 1.5f);
                    UnitNote?.Invoke(e, "코스트 -1.5");
                    break;
                case Gimmick.Seal:
                    var colors = Hand.Where(c => !c.Def.IsJunk && !c.Def.IsCurse).Select(c => c.Def.Color).Distinct().ToList();
                    if (colors.Count == 0) break;
                    SealedColor = colors[Rng.Next(colors.Count)];
                    SealTimer = 4f;
                    UnitNote?.Invoke(e, "색 봉인");
                    Toast?.Invoke($"{e.Name}: {ColorName(SealedColor)} 카드 4초 봉인");
                    break;
                case Gimmick.Shredder: // 손패 1장 무작위로 버림 (이소카 면역이 걸린 전투원의 카드는 버려지지 않음)
                    var pool = Hand.Where(c => !OwnerImmune(c)).ToList();
                    if (pool.Count == 0) { if (Hand.Count > 0) UnitNote?.Invoke(e, "면역"); break; }
                    var shred = pool[Rng.Next(pool.Count)];
                    DiscardFromHand(shred, false);
                    UnitNote?.Invoke(e, "손패 분쇄");
                    Toast?.Invoke($"{e.Name}: {shred.Def.Name} 버려짐");
                    break;
                case Gimmick.Brander: // 사용 시 소멸 저주를 손패나 덱에 (반반)
                    var brand = NewInstance(CardLibrary.Brand, Zone.Limbo);
                    if (Rng.Next(2) == 0)
                    {
                        sources.Push(null);
                        try { PutIntoHand(brand, DrawSource.Generated); }
                        finally { sources.Pop(); }
                        UnitNote?.Invoke(e, "낙인 (손패)");
                    }
                    else
                    {
                        brand.Zone = Zone.Deck;
                        Deck.Insert(Rng.Next(Deck.Count + 1), brand);
                        UnitNote?.Invoke(e, "낙인 (덱)");
                    }
                    break;
            }
        }

        /// <summary>
        /// 이소카의 해로운 효과 면역(강화 연쇄 수복 · 완전 수복의 지속 회복)이 카드 주인에게 걸려 있음 (2026-11-30 사용자 요청).
        /// 이 동안 그 전투원의 카드는 적 때문에 버려지지 않고 적 때문에 코스트가 오르지 않음. 최종 보스(아멜칸토)의 규칙은 예외 (약화하지 않음)
        /// </summary>
        public bool OwnerImmune(CardInstance c)
        {
            if (c?.Def == null || string.IsNullOrEmpty(c.Def.Owner)) return false;
            for (int i = 0; i < Allies.Count; i++)
                if (Allies[i].Char != null && Allies[i].Char.Id == c.Def.Owner) return Allies[i].Alive && Allies[i].Hots.Any(h => h.StatusImmune);
            return false;
        }

        static string ColorName(CardColor c)
        {
            switch (c)
            {
                case CardColor.Red: return "빨강";
                case CardColor.Blue: return "파랑";
                case CardColor.Green: return "초록";
                case CardColor.Yellow: return "노랑";
                case CardColor.Purple: return "보라";
                case CardColor.Orange: return "주황";
                default: return "검정";
            }
        }

        /// <summary>감시 장치: 카드를 낼 때마다 셈, 8장마다 행동 게이지가 바로 참</summary>
        void WatchCardPlayed()
        {
            foreach (var e in Enemies)
            {
                if (!e.Alive || e.Gimmick != Gimmick.Watcher) continue;
                if (++e.WatchCount < 8) continue;
                e.WatchCount = 0;
                e.Gauge = e.GaugeMax;
                UnitNote?.Invoke(e, "감시 경보");
            }
        }

        /// <summary>CPU 과부하: 손패에서 가장 많은 색을 전부 버리고 아군 전원 보호막 무시 피해 100, 감소 0%로</summary>
        void CpuOverload(Unit e)
        {
            var cpu = e.Cpu;
            cpu.OverloadPending = false;
            cpu.Cut = 0f;
            EnemyActed?.Invoke(e, "과부하 방출");
            var top = Hand.GroupBy(c => c.Def.Color).OrderByDescending(g => g.Count()).ThenBy(_ => Rng.Next()).FirstOrDefault();
            if (top != null)
            {
                var gone = top.Where(c => !OwnerImmune(c)).ToList(); // 이소카 면역이 걸린 전투원의 카드는 버려지지 않음 (2026-11-30)
                foreach (var c in gone) DiscardFromHand(c, false);
                UnitNote?.Invoke(e, $"{ColorName(top.Key)} {gone.Count}장 버림");
            }
            foreach (var t in Allies.Where(a => a.Alive).ToList())
            {
                if (Result != BattleResult.None) break;
                int shield = t.Shield;
                t.Shield = 0; // 보호막 무시
                DamageAlly(t, cpu.OverloadDamage, false, e, covered: true);
                t.Shield = shield;
            }
        }

        /// <summary>CPU 공격 뒤: 무작위 아군에게 무작위 상태이상 (다음 공격을 받을 때까지), 그 아군이 다음 공격의 표적</summary>
        void CpuMark(Unit e)
        {
            var alive = Allies.Where(a => a.Alive).ToList();
            if (alive.Count == 0) return;
            var t = alive[Rng.Next(alive.Count)];
            var s = AllStatuses[Rng.Next(AllStatuses.Length)];
            ApplyStatus(t, s, 9999f);
            if (!t.Statuses.ContainsKey(s)) return; // 면역 (이소카 강화 연쇄 수복 등)
            e.Cpu.Marked = t;
            e.Cpu.MarkedStatus = s;
            UnitNote?.Invoke(t, "표적");
        }

        public int CursesInHand
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Hand.Count; i++) if (Hand[i].Def.IsCurse) n++;
                return n;
            }
        }

        /// <summary>저주 때문에 곱해지는 코스트 회복 · 자연 드로우 속도 (1장 0.5, 2장 0.25 …)</summary>
        public float CurseMul
        {
            get
            {
                int n = CursesInHand;
                return n == 0 ? 1f : (float)Math.Pow(CardLibrary.CurseSlow, n);
            }
        }


        /// <summary>저주가 손에 있으면 모든 아군에게 균열 (받는 피해 +10%)</summary>
        void TickCurseCrack()
        {
            if (CursesInHand == 0) return; // 저주가 손에서 사라지면 남은 0.5초 안에 저절로 풀림
            foreach (var a in Allies)
                if (a.Alive) a.Statuses[Status.Crack] = Math.Max(a.Statuses.TryGetValue(Status.Crack, out var left) ? left : 0f, 0.5f);
        }

        /// <summary>저주: 무작위 아군이 최대 체력 13% 고정 피해 (피해 감소 · 균열 · 회피 무시, 보호막이 먼저 막음)</summary>
        public void CurseHit()
        {
            var alive = AliveAllies().ToList();
            if (alive.Count == 0) return;
            var t = alive[Rng.Next(alive.Count)];
            int dmg = Math.Max(1, (int)Math.Ceiling(t.MaxHp * CardLibrary.CurseHitPct));
            var taken = Stats.Of(t.Char?.Id);
            if (taken != null) taken.Taken += Math.Min(dmg, t.Hp + t.Shield);
            ApplyDamage(t, dmg);
            UnitNote?.Invoke(t, "저주");
            Damaged?.Invoke(t, dmg, false);
            if (!t.Alive && LinkTimer > 0f) SaveByUndyingLink(t);
            CheckEnd();
        }

        /// <summary>초강화 "코스트 절감"을 빼고 계산한 코스트</summary>
        public int RawCost(CardInstance c) => Math.Max(0, UnclampedCost(c));

        /// <summary>오버클럭이 깎는 코스트 (로제타 단계별: 1, 15단계~ 코스트 3 이상 2, 25단계~ 2 · 3. 효과 확장 +1)</summary>
        public int OverclockCut(CardInstance c) =>
            OverclockTimer > 0 ? RosettaProf.OverclockCut(RoseLevel, BaseCost(c.Def)) + (IsAmplified(PartyBuff.Overclock) ? 1 : 0) : 0;

        /// <summary>오버클럭 30단계: 0 아래로 깎인 코스트 (오버클럭이 깎은 몫까지만). 이 카드를 쓰면 이만큼 회복</summary>
        public int OverclockOvershoot(CardInstance c)
        {
            if (OverclockTimer <= 0f || !RosettaProf.OverclockNegativeCost(RoseLevel)) return 0;
            return Math.Min(OverclockCut(c), Math.Max(0, -UnclampedCost(c)));
        }

        int UnclampedCost(CardInstance c)
        {
            int cut = OverclockCut(c);
            if (Run.HasEquips && BaseCost(c.Def) >= Equipment.BigCostMin) cut += (int)EquipParty(e => e.BigCostCut); // 장비 (대형 감압기)
            int up = Rules?.HandCostUp ?? 0; // 최종 보스 (아멜칸토): 손패 코스트 +2
            if (!OwnerImmune(c)) // 이소카 면역이 걸린 전투원의 카드는 적 때문에 코스트가 오르지 않음 (2026-11-30)
            {
                if (OwnerHas(c, Status.Shock)) up += 1; // 감전 (적이 건 것): 그 전투원의 카드 코스트 +1
                if (OwnerCpuMarked(c)) up += CpuMarkCostUp; // CPU 표적 (2026-11-30): 다음 공격을 받을 때까지 그 전투원의 카드 코스트 +2
            }
            return BaseCost(c.Def) + c.HandCostMod + up - cut;
        }

        /// <summary>CPU가 표적으로 삼은 아군의 카드에 붙는 코스트</summary>
        public const int CpuMarkCostUp = 2;

        /// <summary>이 아군이 살아 있는 CPU의 표적인지 (CPU가 다음 공격으로 그 아군을 치면 풀림)</summary>
        public bool IsCpuMarked(Unit ally)
        {
            if (ally == null) return false;
            for (int i = 0; i < Enemies.Count; i++)
                if (Enemies[i].Alive && Enemies[i].Cpu != null && Enemies[i].Cpu.Marked == ally) return true;
            return false;
        }

        bool OwnerCpuMarked(CardInstance c)
        {
            if (c?.Def == null || string.IsNullOrEmpty(c.Def.Owner) || c.Def.IsDerivative) return false;
            for (int i = 0; i < Allies.Count; i++)
                if (Allies[i].Char != null && Allies[i].Char.Id == c.Def.Owner) return IsCpuMarked(Allies[i]);
            return false;
        }

        /// <summary>카드 주인 전투원에게 그 상태이상이 걸려 있음 (적이 아군에게 거는 상태이상)</summary>
        public bool OwnerHas(CardInstance c, Status s)
        {
            if (c?.Def == null || string.IsNullOrEmpty(c.Def.Owner) || c.Def.IsDerivative) return false;
            for (int i = 0; i < Allies.Count; i++)
                if (Allies[i].Char != null && Allies[i].Char.Id == c.Def.Owner) return Allies[i].Statuses.ContainsKey(s);
            return false;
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

        /// <summary>카드 자체의 사용 조건을 채웠는지 (예: 난망질은 [연료] 60 이상). 조건이 없는 카드는 항상 true</summary>
        public bool UseConditionMet(CardDef def) => def.CanUse == null || def.CanUse(this);

        public bool CanPlay(CardInstance c)
        {
            return Result == BattleResult.None && !IsWaitingChoice && !InWaveBreak && c.Zone == Zone.Hand
                   && OwnerAlive(c) && !OwnerHas(c, Status.Freeze) && !(SealTimer > 0f && c.Def.Color == SealedColor) && UseConditionMet(c.Def) && EffectiveCost(c) <= Cost + 0.0001f; // 동결된 전투원의 카드는 못 냄
        }

        /// <summary>카드 · 리더 스킬 · 버리기를 모두 막는 전투 상태의 이유. 막는 게 없으면 null (2026-11-30)</summary>
        public string ActionBlockReason()
        {
            if (Result == BattleResult.Victory) return "전투가 끝났어요 (승리)";
            if (Result == BattleResult.Defeat) return "전투가 끝났어요 (패배)";
            if (Result != BattleResult.None) return "전투가 끝났어요";
            if (IsWaitingChoice) return "선택을 먼저 끝내 주세요";
            if (InWaveBreak) return $"다음 웨이브 준비 중 ({WaveBreak:0.0}초)";
            return null;
        }

        /// <summary>이 카드를 지금 못 내는 이유. CanPlay와 같은 순서로 검사하고, 낼 수 있으면 null (2026-11-30)</summary>
        public string PlayBlockReason(CardInstance c)
        {
            string common = ActionBlockReason();
            if (common != null) return common;
            if (c.Zone != Zone.Hand) return "손패에 없는 카드예요";
            if (!OwnerAlive(c)) return "주인이 전투 불능이에요";
            if (OwnerHas(c, Status.Freeze)) return "주인이 동결돼서 카드를 낼 수 없어요";
            if (SealTimer > 0f && c.Def.Color == SealedColor) return $"{ColorName(SealedColor)} 카드 봉인 중 ({SealTimer:0.0}초)";
            if (!UseConditionMet(c.Def))
                return $"사용 조건 부족{(c.Def.UseHint != null ? $" ({c.Def.UseHint(this)})" : "")}";
            if (EffectiveCost(c) > Cost + 0.0001f) return $"코스트 부족 ({EffectiveCost(c)} 필요 · 지금 {Math.Floor(Cost + 0.0001f):0})";
            return null;
        }

        public bool LeaderAlive => Leader != null && HasCharacter(Leader.Id);

        public bool LeaderReady => Leader != null && Leader.LeaderCard != null && LeaderCooldown <= 0f
                                   && LeaderAlive && UseConditionMet(Leader.LeaderCard)
                                   && Result == BattleResult.None && !IsWaitingChoice && !InWaveBreak;

        public bool DiscardReady => DiscardCooldown <= 0f && Result == BattleResult.None && !IsWaitingChoice && !InWaveBreak;

        // ───────── 시간 진행 ─────────
        public void Tick(float dt)
        {
            if (Result != BattleResult.None || IsWaitingChoice) return;
            if (WaveBreak > 0f) // 웨이브 알림: 전투 시간은 흐르지 않음
            {
                WaveBreak -= dt;
                if (WaveBreak > 0f) return;
                WaveBreak = 0f;
                if (waveSpawnPending) SpawnNextWave();
                return;
            }
            Time += dt;
            burstsThisTick = 0;
            if (deferredBurstDraws.Count > 0 && burstDepth == 0 && !flushingBurstDraws) FlushBurstDraws(); // 앞 프레임에서 한도로 미룬 대신 드로우
            TickCastil(dt); // 카스틸 관통탄 · 약점 저격 되돌이
            if (Result != BattleResult.None) return;
            TickPurge(dt); // 최종 보스 (아멜칸토): 예고한 손패 소멸

            float regen = AddCostCapped(CostRegenRate * dt); // 나유시우스가 없으면 15에서 멈춤
            float restRegen = regen;
            float innerMul = InnerRegenMul;
            if (innerMul > 1f) // 스필디 내실 강화: 곱해서 늘어난 몫은 스필디 기여
            {
                float spilShare = regen * (innerMul - 1f) / innerMul;
                Stats.Of(CardLibrary.Spil).Cost += spilShare;
                restRegen -= spilShare;
            }
            if (HasCharacter(CardLibrary.Rose)) // 로제타 패시브: 자연 회복 +30% 몫은 로제타 기여
            {
                float roseBonus = RosePassiveBonus;
                float roseShare = restRegen * (roseBonus / (1f + roseBonus));
                Stats.Of(CardLibrary.Rose).Cost += roseShare;
                restRegen -= roseShare;
            }
            Stats.NaturalCost += restRegen;

            // [최신 기관] 30단계 직결: 손패가 가득 차 있어도 뽑을 패 맨 위가 [최신 기관]이면 자연 드로우가 돎 (손에 들어오지 않고 발동)
            bool engineDirect = NaturalDrawPaused && Deck.Count > 0 && Deck[0].Def.Id == CardLibrary.EngineId && RosettaProf.EngineDirect(RoseLevel);
            if (!NaturalDrawPaused || engineDirect)
            {
                DrawTimer -= dt * NaturalDrawSpeed;
                if (DrawTimer <= 0f)
                {
                    DrawTimer = BattleConfig.DrawInterval;
                    DrawOne(DrawSource.Natural);
                }
            }

            if (LeaderCooldown > 0f) LeaderCooldown = Math.Max(0f, LeaderCooldown - dt);
            if (ValveSurgeTimer > 0f) ValveSurgeTimer = Math.Max(0f, ValveSurgeTimer - dt);
            if (DiscardCooldown > 0f) DiscardCooldown = Math.Max(0f, DiscardCooldown - dt);
            if (OverclockTimer > 0f)
            {
                OverclockTimer -= dt;
                if (OverclockTimer <= 0f) { OverclockTimer = 0f; amplified.Remove(PartyBuff.Overclock); Toast?.Invoke("오버클럭 종료"); }
            }
            if (LinkTimer > 0f)
            {
                LinkTimer -= dt;
                if (LinkTimer <= 0f) { LinkTimer = 0f; amplified.Remove(PartyBuff.Link); Toast?.Invoke("불사 연결 종료"); }
            }
            if (TickBuffTimer(ref InnerTimer, dt)) { InnerEpi = false; amplified.Remove(PartyBuff.Inner); Toast?.Invoke("내실 강화 종료"); }
            if (TickBuffTimer(ref EchoTimer, dt)) { EchoEpi = false; amplified.Remove(PartyBuff.Echo); Toast?.Invoke("잔향 산란 종료"); }
            if (TickBuffTimer(ref CriticalTimer, dt)) { CriticalEpi = false; amplified.Remove(PartyBuff.Critical); Toast?.Invoke("임계 가압 종료"); }
            if (TickBuffTimer(ref GuardTimer, dt)) { GuardEpi = false; amplified.Remove(PartyBuff.Guard); Toast?.Invoke("방호 강화 종료"); }
            if (TickBuffTimer(ref UpdateTimer, dt)) { UpdateEpi = false; amplified.Remove(PartyBuff.EngineUpdate); Toast?.Invoke("기관 최신화 종료"); }
            if (TickBuffTimer(ref HeatTimer, dt)) { HeatPct = 0f; amplified.Remove(PartyBuff.Heat); Toast?.Invoke("열 차단 종료"); }
            if (TickBuffTimer(ref PrepTimer, dt)) { PrepPct = 0f; amplified.Remove(PartyBuff.Prep); Toast?.Invoke("처치 준비 종료"); }

            // 지속 회복 (연쇄 수복 · 완전 수복). 카드가 건 회복이라 잔향 산란의 추가 발동 대상
            bool partyHotAmp = IsAmplified(PartyBuff.FullRepair);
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
                        int savedFrame = cardFrameDepth;
                        cardFrameDepth = sources.Count;
                        try { Heal(a, (int)Math.Ceiling(a.MaxHp * h.Pct * (h.PartyWide && partyHotAmp ? 2f : 1f))); } // 효과 확장: 완전 수복 지속 회복 2배
                        finally { cardFrameDepth = savedFrame; sources.Pop(); }
                    }
                    if (h.TicksLeft <= 0) a.Hots.RemoveAt(i);
                }
            }
            if (partyHotAmp && BuffRemaining(PartyBuff.FullRepair) <= 0f) amplified.Remove(PartyBuff.FullRepair);
            if (Run.HasEquips) EquipTick(dt);
            FlushHealTransfer();
            TickAct2(dt);
            if (Result != BattleResult.None) return;
            foreach (var a in Allies) // 아군 상태이상 (적이 건 것 · 저주 균열)도 시간이 지나면 풀림
            {
                if (a.Statuses.Count == 0) continue;
                foreach (var st in a.Statuses.Keys.ToList())
                {
                    a.Statuses[st] -= dt;
                    if (a.Statuses[st] <= 0f) a.Statuses.Remove(st);
                }
            }
            TickCurseCrack();

            foreach (var e in Enemies)
            {
                if (!e.Alive) continue;
                foreach (var s in e.Statuses.Keys.ToList())
                {
                    e.Statuses[s] -= dt;
                    if (e.Statuses[s] <= 0f) e.Statuses.Remove(s);
                }
                if (EnemiesHold) continue; // 튜토리얼: 설명하는 동안 적의 행동 게이지가 차지 않음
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

            // 규칙이 있는 보스 (아멜칸토): 정해진 순서대로. 공격은 전부 광역이고 (일격은 광역 뒤 자힐), 손패 소멸 예고는 공격이 아님
            var move = e.Rules?.MoveAt(e.Actions);
            if (move != null && move.Kind != BossMoveKind.Aoe)
            {
                BossSpecial(e, move);
                return;
            }

            // 콜스틴 방전 회로(보라): 이번 공격의 피해 50%(내림). 광역 공격이면 맞는 아군 모두에게 적용
            bool halved = e.AttackHalved;
            e.AttackHalved = false;

            // 루시프 [반전]: 이번 공격 1회를 뒤집음 (광역이면 맞은 아군 전부)
            bool inverted = Inversion > 0;
            if (inverted) Inversion--;

            if (move != null || e.AoeEvery > 0 && e.Actions % e.AoeEvery == 0)
            {
                EnemyActed?.Invoke(e, move != null ? move.Name : e.AoeName);
                int raw = move != null ? move.Damage : e.AoeDamage;
                int dmg = halved ? raw / 2 : raw;
                foreach (var t in targets)
                {
                    if (Result != BattleResult.None) break; // 가시 장갑판의 반격으로 전투가 끝났으면 남은 아군은 맞지 않음
                    if (DamageAlly(t, dmg, inverted, e) && e.AoeStatus.HasValue && t.Alive) ApplyStatus(t, e.AoeStatus.Value, BattleConfig.AllyStatusSeconds);
                }
                if (move != null && move.HealPct > 0f && Result == BattleResult.None) BossHeal(e, move.HealPct); // 아멜칸토 일격: 때린 뒤 자힐
            }
            else
            {
                var t = targets[Rng.Next(targets.Count)];
                int raw = halved ? e.AttackDamage / 2 : e.AttackDamage;
                if (e.Cpu != null && e.Cpu.Marked != null && e.Cpu.Marked.Alive) // CPU: 표적에게 약점 공격 (+50%), 표적의 상태이상은 맞으면 풀림
                {
                    t = e.Cpu.Marked;
                    raw = (int)Math.Ceiling(raw * e.Cpu.MarkMul);
                    t.Statuses.Remove(e.Cpu.MarkedStatus);
                    e.Cpu.Marked = null;
                    UnitNote?.Invoke(t, "약점 공격");
                }
                EnemyActed?.Invoke(e, e.AttackName);
                if (DamageAlly(t, raw, inverted, e) && e.AttackStatus.HasValue && t.Alive)
                    ApplyStatus(t, e.AttackStatus.Value, BattleConfig.AllyStatusSeconds); // 2026-11-29: 적의 상태이상 공격
                if (Result == BattleResult.None)
                {
                    if (e.Cpu != null) CpuMark(e);
                    if (e.Gimmick != Gimmick.None) GimmickAfterAttack(e);
                }
            }
            if (inverted) FlushHealTransfer(); // 반전 회복도 이소카 회복 전이 대상
        }

        // ───────── 최종 보스 규칙 (아멜칸토, 2026-11-27) ─────────
        /// <summary>지금 전투에 걸린 보스 규칙 (규칙이 있는 적이 살아 있을 때만)</summary>
        public BossRules Rules
        {
            get
            {
                for (int i = 0; i < Enemies.Count; i++)
                    if (Enemies[i].Rules != null && Enemies[i].Alive) return Enemies[i].Rules;
                return null;
            }
        }

        bool BuffsBlocked => Rules != null && Rules.BlockBuffs;

        /// <summary>버프 차단 중이면 알리고 true</summary>
        bool BlockBuff(string name)
        {
            if (!BuffsBlocked) return false;
            Toast?.Invoke($"버프 차단: {name}");
            return true;
        }

        /// <summary>손패 소멸까지 남은 시간 (0 = 예고 없음). 화면이 경고를 띄울 때 씀</summary>
        public float PurgeTimer;
        Unit purgeBy;
        float purgeGrace; // 경고 글자가 사라진 뒤 소멸까지 남겨 둔 시간
        /// <summary>손패 소멸 경고 글자를 띄워 둘 남은 시간 (0이면 경고가 사라짐. 그 뒤 purgeGrace초 뒤에 소멸)</summary>
        public float PurgeWarnLeft => PurgeTimer > 0f ? Math.Max(0f, PurgeTimer - purgeGrace) : 0f;
        /// <summary>손패 소멸 예고 (보스, 소멸까지 남은 초)</summary>
        public event Action<Unit, float> HandPurgeWarned;
        /// <summary>손패 소멸 (보스, 사라진 카드들)</summary>
        public event Action<Unit, List<CardInstance>> HandPurged;
        /// <summary>손패 소멸로 사라진 카드 장수 (통계 · 시뮬레이션용)</summary>
        public int PurgedCards;

        /// <summary>보스 자힐: 최대 체력의 pct만큼(올림). 아군 회복 감소와 상관없음</summary>
        void BossHeal(Unit e, float pct)
        {
            if (e == null || !e.Alive || pct <= 0f) return;
            int heal = Math.Min(e.MaxHp - e.Hp, (int)Math.Ceiling(e.MaxHp * pct - 0.0001));
            if (heal <= 0) return;
            e.Hp += heal;
            Healed?.Invoke(e, heal, 0);
        }

        /// <summary>보스의 공격이 아닌 행동: 손패 소멸 예고</summary>
        void BossSpecial(Unit e, BossMove m)
        {
            EnemyActed?.Invoke(e, m.Name);
            switch (m.Kind)
            {
                case BossMoveKind.PurgeHand:
                {
                    // 경고 글자(PurgeWarn초)가 사라지고 PurgeDelay초 뒤에 소멸. 경고 글자는 화면이 PurgeWarnLeft를 보고 띄움
                    purgeGrace = Math.Max(0f, e.Rules.PurgeDelay);
                    float total = Math.Max(0f, e.Rules.PurgeWarn) + purgeGrace;
                    PurgeTimer = Math.Max(0.0001f, total);
                    purgeBy = e;
                    HandPurgeWarned?.Invoke(e, total);
                    break;
                }
            }
        }

        /// <summary>예고 시간이 지나면: 손패를 전부 소멸 (덱 · 버린 패로 돌아가지 않고, 버려질 때 · 소멸할 때 효과도 없음)</summary>
        void TickPurge(float dt)
        {
            if (PurgeTimer <= 0f) return;
            PurgeTimer -= dt;
            if (PurgeTimer > 0f) return;
            PurgeTimer = 0f;
            var by = purgeBy;
            purgeBy = null;
            if (by == null || !by.Alive) return; // 보스가 그 사이에 쓰러졌으면 없던 일
            var gone = Hand.ToList();
            Hand.Clear();
            foreach (var c in gone)
            {
                c.HandCostMod = 0;
                c.Zone = Zone.Exhausted;
                Exhausted.Add(c);
            }
            PurgedCards += gone.Count;
            UnitNote?.Invoke(by, gone.Count > 0 ? $"손패 {gone.Count}장 흡수" : "손패 소멸 (빈 손)");
            HandPurged?.Invoke(by, gone);
            // 흡수한 카드 1장당 최대 체력 1%(올림) 회복 (손에 보이던 장수 기준, 합쳐진 카드도 1장)
            if (gone.Count > 0 && by.Rules != null) BossHeal(by, by.Rules.PurgeHealPct * gone.Count);
        }

        /// <param name="attacker">공격한 적 (가시 장갑판의 반격 대상)</param>
        /// <param name="covered">대리 수신관으로 다른 아군의 피해를 대신 받는 중: 공격받은 것으로 세지 않고, 다시 넘기지도 않음</param>
        /// <returns>피해가 실제로 들어갔으면 true (반전 · 회피면 false)</returns>
        bool DamageAlly(Unit t, int dmg, bool inverted = false, Unit attacker = null, bool covered = false)
        {
            if (!t.Alive) return false;

            // 이소카 리더 스킬: 아군이 공격받을 때마다 대기시간 감소 (광역이면 맞은 아군 1명당). 반전된 공격도 공격받은 것
            if (!covered && Leader != null && LeaderAlive) ReduceLeaderCooldown(Leader.LeaderReducePerAllyHit);

            // 루시프 [반전]: 받는 피해를 0으로 하고 그 수치만큼 회복. 피해가 0이라 강화 연쇄 수복 감소 · 콜스틴 차폐는 쓰이지 않음
            if (inverted)
            {
                UnitNote?.Invoke(t, "반전");
                sources.Push(CardLibrary.Luci); // 반전 회복과 넘친 보호막은 루시프의 기여
                try { Heal(t, dmg, inversion: true); }
                finally { sources.Pop(); }
                return false;
            }

            // 균열 (저주 등으로 아군에게 걸림): 받는 피해 +10% (올림). 대신 받는 몫에는 다시 곱하지 않음
            if (!covered && t.Statuses.ContainsKey(Status.Crack)) dmg = (int)Math.Ceiling(dmg * BattleConfig.CrackDamageTaken - 0.0001);
            // 부식 (적이 건 것): 받는 피해 +20% (올림)
            if (!covered && t.Statuses.ContainsKey(Status.Corrode)) dmg = (int)Math.Ceiling(dmg * BattleConfig.CorrodeDamageTaken - 0.0001);

            bool gear = Run.HasEquips && t.Char != null;
            string tid = t.Char?.Id;
            if (gear && !covered)
            {
                // 장비 (반동 축전기): 공격받은 횟수
                equipHits.TryGetValue(tid, out int hits);
                equipHits[tid] = hits + 1;
                // 장비 (편향 장갑): 확률로 이번 공격의 피해를 받지 않음
                float dodge = Run.EquipSum(tid, q => q.DodgeChance);
                if (dodge > 0f && Rng.NextDouble() < dodge)
                {
                    UnitNote?.Invoke(t, "편향");
                    return false;
                }
            }

            // 강화된 연쇄 수복: 회복 지속 시간 동안 받는 피해 50%(올림) 감소 (여러 개여도 50%)
            // 효과 확장을 받은 강화 완전 수복의 지속 회복이면 감소량도 2배 (100%)
            if (t.Hots.Any(h => h.ReduceDamage && h.PartyWide) && IsAmplified(PartyBuff.FullRepair)) dmg = 0;
            else if (t.Hots.Any(h => h.ReduceDamage)) dmg -= (int)Math.Ceiling(dmg * 0.5);

            // 장비 (증기 완충 갑주): 착용자가 받는 피해 감소 (내림). 초동 방벽: 전투 시작 후 15초 동안 모든 아군. 둘을 더하고 합쳐서 60%까지
            float equipCut = Run.EquipSum(tid, q => q.DamageTakenPct);
            if (gear && Time < Equipment.EarlyGuardSeconds) equipCut += EquipParty(q => q.EarlyGuardPct);
            if (equipCut > 0f) dmg -= (int)Math.Floor(dmg * Math.Min(Equipment.DamageTakenCap, equipCut));

            // 마리엔 방열 커튼 열 차단 (10단계~): 모든 아군 받는 피해 감소. 줄어든 피해는 올림 (2026-12-09 사용자)
            float heat = HeatCutNow;
            if (heat > 0f && dmg > 0) dmg = (int)Math.Ceiling(dmg * (1f - heat) - 0.0001f);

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

            if (gear)
            {
                // 장비 (대리 수신관): 다른 아군이 낀 수신관이 이 피해의 일부를 대신 받음 (내림). 대신 받는 쪽의 피해 감소도 적용됨
                if (!covered && dmg > 1)
                {
                    var cover = Allies.FirstOrDefault(a => a != t && a.Alive && a.Char != null && Run.EquipSum(a.Char.Id, q => q.CoverPct) > 0f);
                    if (cover != null)
                    {
                        int move = (int)Math.Floor(dmg * Math.Min(Equipment.CoverCap, Run.EquipSum(cover.Char.Id, q => q.CoverPct)));
                        if (move > 0)
                        {
                            dmg -= move;
                            UnitNote?.Invoke(cover, "대신 받음");
                            DamageAlly(cover, move, false, attacker, covered: true);
                        }
                    }
                }
                // 장비 (과압 차단기): 한 번에 받는 피해 상한 (최대 체력 비율, 올림). 여러 개면 가장 낮은 상한
                float cap = 0f;
                var worn = Run.EquipsOf(tid);
                for (int i = 0; i < worn.Count; i++)
                    if (worn[i].HitCapPct > 0f && (cap <= 0f || worn[i].HitCapPct < cap)) cap = worn[i].HitCapPct;
                if (cap > 0f) dmg = Math.Min(dmg, Math.Max(1, (int)Math.Ceiling(t.MaxHp * cap)));
            }

            var taken = Stats.Of(t.Char?.Id);
            if (taken != null) taken.Taken += Math.Min(dmg, t.Hp + t.Shield);
            ApplyDamage(t, dmg);
            Damaged?.Invoke(t, dmg, false);
            if (!t.Alive && LinkTimer > 0f) SaveByUndyingLink(t);
            if (gear && !t.Alive)
            {
                // 장비 (비상 태엽): 전투당 1번, 쓰러지는 대신 최대 체력의 일부로 버팀
                float stand = Run.EquipSum(tid, q => q.LastStandPct);
                if (stand > 0f && equipOnce.Add(tid + "/stand"))
                {
                    t.Hp = Math.Max(1, (int)Math.Ceiling(t.MaxHp * Math.Min(1f, stand)));
                    UnitNote?.Invoke(t, "비상 태엽");
                    Healed?.Invoke(t, t.Hp, 0);
                }
            }
            if (gear && t.Alive)
            {
                // 장비 (응급 주입기): 전투당 1번, 체력이 30% 아래로 떨어지면 회복
                if (t.Hp < t.MaxHp * Equipment.LowHpThreshold)
                {
                    float shot = Run.EquipSum(tid, q => q.LowHpHealPct);
                    if (shot > 0f && equipOnce.Add(tid + "/shot"))
                    {
                        UnitNote?.Invoke(t, "응급 주입");
                        sources.Push(tid);
                        try { Heal(t, (int)Math.Ceiling(t.MaxHp * shot)); }
                        finally { sources.Pop(); }
                    }
                }
                // 장비 (가시 장갑판): 공격한 적에게 관통 피해 (착용자의 피해로 기록)
                if (!covered && attacker != null && attacker.Alive)
                {
                    int thorns = (int)Run.EquipSum(tid, q => q.Thorns);
                    if (thorns > 0)
                    {
                        sources.Push(tid);
                        try { DealDamage(attacker, thorns, DamageType.Pierce, null); }
                        finally { sources.Pop(); }
                    }
                }
            }
            if (!t.Alive)
            {
                t.Hots.Clear();
                UnitDied?.Invoke(t);
                Toast?.Invoke($"{t.Name} 전투 불능");
                // 비스티 패시브 접목광: 아군이 전투 불능이 되면 [접목] +1 (비스티가 파티에 있으면. 비스티 자신이 쓰러져도 오름, 2026-11-20)
                if (Allies.Any(a => a.Char != null && a.Char.Id == CardLibrary.Beast)) AddGraft(1);
            }
            CheckEnd();
            return true;
        }

        /// <summary>불사 연결: 전투 불능 대신 최대 체력 20%(올림)로 버티고, 이소카가 현재 체력의 20%(내림)를 잃음.
        /// 효과 확장을 받으면 40%로 버팀 (이소카가 잃는 체력은 이로운 효과가 아니라 그대로)</summary>
        void SaveByUndyingLink(Unit t)
        {
            t.Hp = Math.Max(1, (int)Math.Ceiling(t.MaxHp * (IsAmplified(PartyBuff.Link) ? 0.4 : 0.2)));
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
            t.CurtainShield = Math.Min(t.CurtainShield, t.Shield); // 커튼 보호막은 다른 보호막이 다 깎인 뒤에 깎임
            t.Hp = Math.Max(0, t.Hp - (dmg - absorbed));
        }

        void CheckEnd()
        {
            if (Result != BattleResult.None) return;
            bool enemiesDown = Enemies.All(e => !e.Alive);
            bool alliesDown = Allies.All(a => !a.Alive);
            if (enemiesDown && Wave + 1 >= WaveCount)
            {
                Result = BattleResult.Victory;
                Run.BattlesWon++;
                Run.Map?.OnBattleWon(Run, Rng); // 지도 여정: 톱니, 정예면 장비
                Run.Challenge?.OnBattleWon();   // 도전 스테이지: 이 스테이지 클리어 (기록은 화면 쪽이 ChallengeStore에)
            }
            else if (alliesDown) Result = BattleResult.Defeat;
            else if (enemiesDown && !waveSpawnPending)
            {
                // 다음 웨이브가 남음: 알림이 뜨는 동안 멈췄다가 Tick에서 적을 바꿈 (적 목록을 도는 중에 바꾸지 않게 여기서는 표시만)
                waveSpawnPending = true;
                WaveBreak = BattleConfig.WaveIntroSeconds;
                WaveIncoming?.Invoke(Wave + 1, WaveCount);
            }
            if (Result == BattleResult.None) return;
            if (Result == BattleResult.Victory && Run.HasEquips) EquipOnVictory();
            if (Result == BattleResult.Victory) MarienOnVictory(); // 비상 개봉 · 커튼 보호막 이월 (30단계)
            foreach (var a in Allies) Run.AllyHp[a.Char.Id] = a.Hp; // 다음 전투는 깎인 체력에서 시작
            // 비스티 패시브 접목광: 전투가 끝나면 남은 [연료] 30당 [접목] +1 (최대 2). 비스티가 파티에 있으면 쓰러져 있어도
            // (2026-11-20, 11-21: 최대 2 → 1 → 다시 2. 같은 날 연료 3배에 맞춰 10당 → 30당)
            if (Allies.Any(a => a.Char != null && a.Char.Id == CardLibrary.Beast))
                AddGraft(Math.Min(BattleConfig.EndGraftMax, Fuel / BattleConfig.FuelPerGraftAtEnd));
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
                    if (c == null)
                    {
                        if (Deck.Count == 0 && Discard.Count == 0) break; // 더 뽑을 카드가 없음
                        continue; // 뽑히면 발동하는 카드만 터지고 대신 뽑은 카드가 없음 (대신 드로우가 없는 카드 · 미뤄진 드로우)
                    }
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
            bool recycled = false;
            if (Deck.Count == 0)
            {
                if (Discard.Count == 0) return null;
                Recycle();
                recycled = true;
            }
            var c = Deck[0];
            Deck.RemoveAt(0);
            var got = Receive(c, src);
            // 장비 (재장전 태엽): 뽑을 패가 리사이클될 때마다 드로우. 이 드로우 때문에 다시 리사이클돼도 한 번 더 뽑지는 않음
            // (손패가 15장으로 꽉 차 있으면 뽑은 카드가 바로 버린 패로 가서 리사이클이 끝없이 이어질 수 있음)
            if (recycled && !recycleDrawing && Run.HasEquips && Result == BattleResult.None)
            {
                int extra = (int)EquipParty(e => e.RecycleDraw);
                if (extra > 0)
                {
                    recycleDrawing = true;
                    sources.Push(null); // 누구의 기여도 아님
                    try { for (int i = 0; i < extra; i++) if (DrawOne(DrawSource.Ability) == null) break; }
                    finally { sources.Pop(); recycleDrawing = false; }
                }
            }
            return got;
        }

        /// <summary>뽑은 카드를 손으로. 뽑힐 때 발동하는 카드(구급 캡슐)는 손에 들어오지 않고 터진 뒤, 대신 뽑은 카드를 돌려줌</summary>
        CardInstance Receive(CardInstance c, DrawSource src)
        {
            bool colsDraw = IsColstinDraw(src);
            if (c.Def.OnDrawn != null)
            {
                CountDraw(src);
                Discharge(c, colsDraw);
                RecycleBoosterShock();
                // 콜스틴이 자기 카드 효과로 뽑은 "뽑히면 바로 발동하는 파생 카드"는 효과를 한 번 더 처리 (2026-12-05)
                return BurstOnDraw(c, colsDraw ? 2 : 1);
            }
            PutIntoHand(c, src);
            CountDraw(src);
            Discharge(c, colsDraw);
            RecycleBoosterShock();
            if (c.Def.IsCurse) { CurseHit(); TickCurseCrack(); } // 저주: 뽑을 때도 고정 피해
            return c;
        }

        // ───────── 콜스틴: 방전 회로 · 전파 증폭 ─────────
        /// <summary>
        /// 콜스틴 패시브 방전 회로. 카드를 1장 뽑을 때마다 (자연 드로우 · 가져오기 포함) 무작위 적에게 관통 피해 3.
        /// 2026-12-05 개편: 콜스틴 자신의 카드 효과나 리더 스킬로 뽑은 카드는 코스트 1을 쓰고 (코스트가 1 미만이면 무료)
        /// 그 카드 색의 [진공관]을 덱에 넣음. 색 효과는 그 진공관이 뽑힐 때 발동 (TubeEffect).
        /// 뽑힌 카드가 "뽑히면 바로 발동하는 파생 카드"면 진공관 대신 그 카드의 효과를 한 번 더 처리 (Receive)
        /// </summary>
        void Discharge(CardInstance c, bool colsDraw)
        {
            if (!HasCharacter(CardLibrary.Cols)) return;
            sources.Push(CardLibrary.Cols);
            try
            {
                var e = RandomEnemy();
                if (e != null) DischargeZapped?.Invoke(e);
                DealDamage(e, 3, DamageType.Pierce, null);
                if (colsDraw && c.Def.OnDrawn == null) Circuit(c);
            }
            finally { sources.Pop(); }
        }

        /// <summary>
        /// 이 드로우가 콜스틴 자신의 카드 효과 · 리더 스킬로 뽑는 것인지. 자연 드로우와,
        /// 뽑히면 발동하는 카드가 소멸한 뒤 대신 뽑는 드로우(진공관 자신의 대신 드로우 포함)는 아님
        /// </summary>
        bool IsColstinDraw(DrawSource src) =>
            src != DrawSource.Natural && capsuleDrawDepth == 0 && Src == CardLibrary.Cols && HasCharacter(CardLibrary.Cols);

        void Circuit(CardInstance c)
        {
            var tube = CardLibrary.Tube(c.Def.Color);
            if (tube == null) return; // 주황(트리플) · 검정(저주)은 진공관이 없어서 코스트도 내지 않음
            // 같은 드로우에서 노랑 진공관으로 회복한 코스트(circuitBank)는 빼고 셈: 그 몫으로는 내지 않고, 모자라면 무료
            bool paid = Cost - circuitBank >= 1f - 0.0001f;
            if (paid)
            {
                Cost = Math.Max(0f, Cost - 1f);
                CircuitCostSpent += 1f;
                OnCostSpent();
            }
            CircuitCount++;
            Deck.Insert(DeckInsertIndex(tube), NewInstance(tube, Zone.Deck));
            var s = Stats.Of(CardLibrary.Cols);
            if (s != null) s.Generated++;
            TubeAdded?.Invoke(c, tube, paid);
        }

        /// <summary>
        /// 색 진공관이 뽑혀서 발동 (CardLibrary의 진공관 5종 OnDrawn). 효과는 개편 전 방전 회로의 색 효과 그대로:
        /// 빨강 무작위 적 관통 20 · 파랑 모든 아군 보호막 10 · 초록 체력 비율이 가장 낮은 아군 25 회복 · 노랑 코스트 1.5 · 보라 무작위 적 상태이상 2종 5초
        /// </summary>
        public void TubeEffect(CardInstance c)
        {
            // 대상을 먼저 골라 화면 연출에 넘김 (이벤트 처리에서는 난수를 쓰지 않음)
            var col = c.Def.Color;
            Unit target = col == CardColor.Red || col == CardColor.Purple ? RandomEnemy() : col == CardColor.Green ? LowestAlly() : null;
            CircuitTriggered?.Invoke(c, false, target); // 코스트는 진공관을 덱에 넣을 때 이미 냄
            switch (col)
            {
                case CardColor.Red:
                    DealDamage(target, 20, DamageType.Pierce, null); // 카드 없이 넘김: 예전처럼 콜스틴의 피해 (장비 적용)
                    break;
                case CardColor.Blue:
                    foreach (var a in AliveAllies()) AddShield(a, 10);
                    break;
                case CardColor.Green:
                    Heal(target, 25);
                    break;
                case CardColor.Yellow: // 여러 장을 한 번에 뽑는 중이면 이 1.5는 같은 드로우의 진공관 값(코스트 1)에 쓰이지 않음
                    GainCost(1.5f);
                    if (drawBatchDepth > 0) circuitBank += 1.5f;
                    break;
                default: // 보라
                    RandomNewStatus(target, BattleConfig.StatusDuration, 2);
                    break;
            }
        }

        static readonly Status[] AllStatuses = (Status[])Enum.GetValues(typeof(Status));

        /// <summary>
        /// 그 적에게 아직 걸려 있지 않은 상태이상 중 무작위 1개를 duration초 동안 부여 (콜스틴 방전 회로 보라).
        /// 이미 모든 상태이상이 걸려 있으면 대신 전부의 지속시간을 duration으로 갱신 (남은 시간이 더 길면 그대로)
        /// </summary>
        /// <summary>아직 걸리지 않은 상태이상 중 무작위 count종을 부여. 남은 게 count보다 적으면 남은 것만, 모두 걸려 있으면 전부 지속시간 갱신</summary>
        void RandomNewStatus(Unit e, float duration, int count = 1)
        {
            if (e == null || !e.Alive) return;
            var missing = AllStatuses.Where(s => !e.Statuses.ContainsKey(s)).ToList();
            if (missing.Count == 0) { foreach (var s in AllStatuses) ApplyStatus(e, s, duration); return; }
            for (int i = 0; i < count && missing.Count > 0; i++)
            {
                int k = Rng.Next(missing.Count);
                ApplyStatus(e, missing[k], duration);
                missing.RemoveAt(k);
            }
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
            if (Run.HasEquips)
            {
                // 장비 (순환 계수기): 카드를 N장 뽑을 때마다 코스트 +1 (자연 드로우 · 가져오기 포함)
                float per = EquipParty(e => e.DrawsPerCost > 0 ? 1f / e.DrawsPerCost : 0f);
                if (per > 0f)
                {
                    drawCostBank += per;
                    while (drawCostBank >= 0.9999f) { drawCostBank = Math.Max(0f, drawCostBank - 1f); EquipCost(1f); }
                }
            }
        }

        /// <summary>뽑히면 발동하는 카드가 겹쳐 터질 수 있는 깊이. 넘으면 대신 드로우를 미뤄 뒀다가 맨 바깥에서 차례로 처리</summary>
        const int MaxBurstDepth = 100;
        bool flushingBurstDraws;

        /// <summary>
        /// 뽑히면 바로 발동하는 파생 카드 (구급 캡슐 · 최신 기관 · 밀도 증가 · 색 진공관): 발동(times번) → 소멸 → 대신 드로우 (그 카드 주인의 능력 드로우).
        /// 처음 대신 뽑은 카드를 돌려줌 (없으면 null). 2026-12-05: 이렇게 터진 것도 그 카드를 "사용한" 것으로 셈
        /// (로제타 패시브 자동 급수 · 로제타 리더 대기시간 · 장비 연동 급지기)
        /// </summary>
        CardInstance BurstOnDraw(CardInstance c, int times)
        {
            // 마리엔 응급 준비 30단계: 이 카드로 넣은 캡슐은 소멸하지 않고 뽑을 패 맨 아래로 1번 돌아감 (돌아갈 때는 소멸로 세지 않음)
            bool returning = c.ReturnsLeft > 0;
            if (returning) c.Zone = Zone.Limbo;
            else
            {
                c.Zone = Zone.Exhausted;
                Exhausted.Add(c);
            }
            CardBurst?.Invoke(c);
            burstsThisTick++;
            string owner = c.Def.Owner;
            sources.Push(owner);
            int savedFrame = cardFrameDepth;
            burstDepth++;
            try
            {
                cardFrameDepth = sources.Count; // 발동도 카드 효과 (잔향 산란 대상)
                try { for (int i = 0; i < times; i++) c.Def.OnDrawn(this, c); }
                finally { cardFrameDepth = savedFrame; }
                if (returning)
                {
                    c.ReturnsLeft--;
                    c.Zone = Zone.Deck;
                    Deck.Add(c); // 맨 아래
                    if (c.ReturnShield > 0) AddShield(AliveAllies().OrderBy(a => a.Shield).FirstOrDefault(), c.ReturnShield); // 강화 후 30단계
                }
                else
                {
                    OnDerivativeExhausted();
                    ReplayDerivative(c, true); // 기관 최신화 30단계
                    EngineReturn(c); // [최신 기관] 20단계 순환
                }
                if (Leader != null) ReduceLeaderCooldown(Leader.LeaderReducePerCardPlayed); // 로제타 리더: 사용한 카드 1장당
                if (Run.HasEquips) EquipOnCapsuleBurst(owner); // 연동 급지기: 터진 것도 1장 쓴 것으로 셈 (2026-12-02 캡슐, 12-05 뽑히면 발동하는 카드 전부)
                int draws = c.Def.DrawnDraws * times;
                // 로제타 패시브 자동 급수: 최신 기관이 터진 것도 로제타 카드를 쓴 것 → 1장 드로우, 코스트 1 회복 (최신 기관이라 덱에 더 넣지는 않음)
                if (owner == CardLibrary.Rose && HasCharacter(CardLibrary.Rose)) { draws++; GainCost(RosettaProf.PassiveCost(RoseLevel)); }
                // 대신 뽑는 카드는 터진 카드가 차지했던 드로우를 채우는 것이라 리더 스킬의 "능력 드로우 1장마다" 단축(나유시우스 · 콜스틴)에 넣지 않음
                // (넣으면 캡슐 1장이 드로우 2장으로 세져서 리셔플이 끝없이 돌아옴, 2026-11-20 시뮬레이션)
                CardInstance first = null;
                capsuleDrawDepth++;
                try
                {
                    for (int i = 0; i < draws; i++)
                    {
                        if (burstDepth > MaxBurstDepth || burstsThisTick >= BurstBudgetPerTick) { deferredBurstDraws.Enqueue(owner); continue; }
                        var got = DrawOne(DrawSource.Ability);
                        if (first == null) first = got;
                    }
                }
                finally { capsuleDrawDepth--; }
                return first;
            }
            finally
            {
                sources.Pop();
                burstDepth--;
                if (burstDepth == 0 && !flushingBurstDraws && deferredBurstDraws.Count > 0) FlushBurstDraws();
            }
        }

        /// <summary>깊이 한도 때문에 미뤄 둔 대신 드로우를 차례로 처리 (이 드로우로 다시 터진 카드가 미룬 것도 같은 줄에 이어서)</summary>
        void FlushBurstDraws()
        {
            flushingBurstDraws = true;
            try
            {
                while (deferredBurstDraws.Count > 0 && Result == BattleResult.None && burstsThisTick < BurstBudgetPerTick)
                {
                    sources.Push(deferredBurstDraws.Dequeue());
                    capsuleDrawDepth++;
                    try { DrawOne(DrawSource.Ability); }
                    finally { capsuleDrawDepth--; sources.Pop(); }
                }
                if (Result != BattleResult.None) deferredBurstDraws.Clear(); // 한도로 멈췄으면 남은 것은 다음 프레임 (Tick)
            }
            finally { flushingBurstDraws = false; }
        }

        /// <summary>
        /// 로제타 패시브 자동 급수 (2026-12-05): 로제타의 카드(리더 스킬 포함)를 사용하면 1장 드로우, 코스트 1 회복, [최신 기관] 1장을 덱에 넣음.
        /// 최신 기관이 뽑혀서 발동한 경우는 BurstOnDraw에서 처리 (덱에 더 넣지 않음). 뽑은 카드를 돌려줌 (압력 조절이 그 카드를 0코스트로)
        /// </summary>
        List<CardInstance> RosettaOnUse(CardDef used)
        {
            if (used == null || used.Owner != CardLibrary.Rose || !HasCharacter(CardLibrary.Rose)) return null;
            var drawn = Draw(1);
            int lv = RoseLevel;
            GainCost(RosettaProf.PassiveCost(lv)); // 숙련도: 0단계 0.2 · 5단계 1 · 30단계 2.5
            int engines = RosettaProf.PassiveEngines(lv); // 0~4단계 없음 · 5단계 1장 · 25단계 5장
            if (used.Id != CardLibrary.EngineId && engines > 0) AddToDeck(CardLibrary.EngineCard, engines); // 최신 기관은 보통 뽑히면 발동하지만 (BurstOnDraw), 손에 생긴 최신 기관을 낸 경우에도 더 넣지 않음
            return drawn;
        }

        /// <summary>압력 조절: 이 카드로 발동한 자동 급수가 뽑는 카드를 0코스트로 (이미 0이면 코스트 1 회복). 카드 효과가 끝나면 꺼짐</summary>
        public bool FreeNextRosettaDraw;
        /// <summary>FreeNextRosettaDraw를 건 압력 조절이 강화된 카드였음 (돌려받는 코스트가 다름)</summary>
        public bool FreeNextRosettaDrawEpi;

        /// <summary>카드 · 리더 스킬 효과가 끝난 뒤: 로제타의 카드였으면 자동 급수, 압력 조절이면 그때 뽑은 카드를 0코스트로</summary>
        void RosettaAfterUse(CardDef used)
        {
            var drawn = RosettaOnUse(used);
            if (!FreeNextRosettaDraw) return;
            FreeNextRosettaDraw = false;
            if (drawn != null) foreach (var d in drawn) MakeFreeOrRefund(d, FreeNextRosettaDrawEpi);
        }

        /// <summary>파생 카드가 소멸할 때 (손에서 사용 · 뽑혀서 발동): 마리엔 리더 대기시간 단축, 기관 최신화 코스트 회복, 방호 강화 보호막</summary>
        void OnDerivativeExhausted()
        {
            DerivativesExhausted++;
            if (Leader != null) ReduceLeaderCooldown(Leader.LeaderReducePerDerivativeExhaust);
            if (UpdateTimer > 0f)
            {
                sources.Push(CardLibrary.Rose); // 기관 최신화의 코스트는 로제타 기여
                GainCost(UpdateGain);
                sources.Pop();
                if (Leader != null) ReduceLeaderCooldown(RosettaProf.UpdateLeaderCut(RoseLevel, UpdateEpi)); // 기관 최신화 25단계
            }
            if (GuardTimer > 0f)
                for (int i = MarienProf.GuardPerExhaust(MariLevel, GuardEpi); i > 0; i--) GuardPulse(); // 강화 후 30단계: 2번으로 셈
            CastilOnDerivativeExhausted(); // 카스틸 패시브 20단계
        }

        /// <summary>
        /// 방호 강화 1번 발동: 모든 아군 보호막 GuardShield. 마리엔 단계별로 체력 비율이 가장 낮은 아군은 회복(10단계~) · 보호막 배율(15단계~).
        /// 효과 확장이면 보호막 · 회복 2배
        /// </summary>
        void GuardPulse()
        {
            int lv = MariLevel;
            sources.Push(CardLibrary.Mari); // 방호 강화는 마리엔 기여
            try
            {
                var alive = AliveAllies().ToList();
                var hurt = alive.OrderBy(a => a.HpRatio).FirstOrDefault();
                int heal = MarienProf.GuardHeal(lv, GuardEpi) * (IsAmplified(PartyBuff.Guard) ? 2 : 1);
                if (heal > 0 && hurt != null) Heal(hurt, heal);
                int shield = GuardShield;
                float focus = MarienProf.GuardFocus(lv, GuardEpi);
                foreach (var a in alive) AddShield(a, a == hurt && focus > 1f ? (int)Math.Ceiling(shield * focus - 0.0001f) : shield);
            }
            finally { sources.Pop(); }
        }

        /// <summary>
        /// 카드를 손에서 쓴 뒤 (효과가 끝난 다음): 마리엔 패시브 10단계~ 마리엔의 카드면 [구급 캡슐] 생성 (리더 스킬은 아님),
        /// 방호 강화 30단계 지속 중이면 카드 사용도 소멸 1번으로 셈 (방호 강화 효과에만)
        /// </summary>
        void MarienAfterPlay(CardDef used)
        {
            if (used == null) return;
            int lv = MariLevel;
            if (used.Owner == CardLibrary.Mari && !used.IsDerivative && HasCharacter(CardLibrary.Mari))
            {
                int n = MarienProf.PassiveCapsules(lv);
                if (n > 0)
                {
                    sources.Push(CardLibrary.Mari);
                    try { AddToDeck(CardLibrary.CapsuleCard, n); }
                    finally { sources.Pop(); }
                }
            }
            if (GuardTimer > 0f && MarienProf.GuardCountsCards(lv)) GuardPulse();
        }

        /// <summary>마리엔 방호 강화 (2026-12-05: 횟수제 → 시간제): seconds초 동안 파생 카드가 소멸할 때마다 모든 아군 보호막. 이미 걸려 있으면 남은 시간이 더 긴 쪽</summary>
        public void StartGuard(float seconds, bool epi)
        {
            if (BlockBuff("방호 강화")) return; // 최종 보스 (아멜칸토)
            GuardTimer = Math.Max(GuardTimer, seconds);
            GuardEpi |= epi;
            Toast?.Invoke($"방호 강화: {seconds:0}초 동안 파생 카드가 소멸할 때마다 모든 아군 보호막 {GuardShield}");
            OnPartyBuffGained(1);
        }

        /// <summary>로제타 기관 최신화 (2026-12-05): seconds초 동안 파생 카드가 소멸할 때마다 코스트 회복. 이미 걸려 있으면 남은 시간이 더 긴 쪽</summary>
        public void StartEngineUpdate(float seconds, bool epi)
        {
            if (BlockBuff("기관 최신화")) return;
            UpdateTimer = Math.Max(UpdateTimer, seconds);
            UpdateEpi |= epi;
            Toast?.Invoke($"기관 최신화: {seconds:0}초 동안 파생 카드가 소멸할 때마다 코스트 {UpdateGain:0.##} 회복");
            OnPartyBuffGained(1);
        }

        void PutIntoHand(CardInstance c, DrawSource src)
        {
            c.HandCostMod = 0;
            c.TuneRefund = 0f;
            if (Hand.Count >= BattleConfig.AbsoluteHandCap)
            {
                c.Zone = Zone.Discard;
                Discard.Add(c);
                CardOverflowed?.Invoke(c, src);
                return;
            }
            c.Zone = Zone.Hand;
            c.ReturnedShot = false;
            Hand.Add(c);
            if (Hand.Count > MaxHandSeen) MaxHandSeen = Hand.Count;
            CardEnteredHand?.Invoke(c, src);
            CastilOnEnterHand(c, src); // 약점 저격 30단계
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
            if (def != null) Generate(def); // 주황(트리플)을 뽑으면 트리플 1장 (2026-11-21)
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
            float tuneRefund = c.TuneRefund + OverclockOvershoot(c); // 로제타 30단계: 압력 조절로 0코스트가 된 카드 · 오버클럭으로 0 아래로 깎인 코스트
            Cost -= cost;
            Hand.Remove(c);
            c.HandCostMod = 0;
            c.TuneRefund = 0f;
            c.Zone = Zone.Limbo;
            if (cost > 0) OnCostSpent();

            WatchCardPlayed(); // 2막 감시 장치
            ComboCounts.TryGetValue(c.Def.Name, out int n);
            ComboCounts[c.Def.Name] = n + 1;
            if (Leader != null) ReduceLeaderCooldown(Leader.LeaderReducePerCardPlayed); // 로제타 리더: 사용한 카드 1장당

            bool exhaust = c.Def.ExhaustOnPlay;
            CardPlayed?.Invoke(c, exhaust);
            if (c.Def.IsLeaderCard) UltimateUsed?.Invoke(c.Def);

            sources.Push(c.Def.Owner);
            var played = Stats.Of(c.Def.Owner);
            if (played != null) played.Played++;
            int savedFrame = cardFrameDepth;
            cardFrameDepth = sources.Count; // 여기서 직접 일어난 피해 · 회복 · 보호막 = 이 카드의 효과 (잔향 산란)
            activePiston = PistonOf(c.Def.Owner); // 증기 피스톤: 이 카드가 피해 · 보호막 · 회복을 내면 그 수치에 더하고 다 씀
            pistonHit = false;
            try
            {
                ArmAmp(c.Def);
                int times = CastilTimes(c, cost); // 카스틸 25단계 두 번 쏘기: 코스트를 한 번 더 내고 효과 2번
                for (int i = 0; i < times; i++)
                {
                    cannonHold = times > 1 && i == 0; // 첫 발의 전탄 발사는 응집 · 화약 보너스를 소모하지 않음
                    c.Def.OnPlay?.Invoke(this, c);
                }
                cannonHold = false;
                c.ReturnedShot = false; // 약점 저격 되돌이: 손을 떠나면 감전이 다시 붙음
                RosettaAfterUse(c.Def); // 로제타 패시브 자동 급수 (전파 증폭이 걸려 있으면 이 드로우에 붙음)
                FlushAmp();
                if (refund) GainCost(1);
                if (tuneRefund > 0f) { sources.Push(CardLibrary.Rose); GainCost(tuneRefund); sources.Pop(); }
                if (c.Def.Owner == CardLibrary.Spil) RenewPartyBuffs(); // 스필디 패시브 기간 갱신: 카드 효과가 끝난 뒤
                MarienAfterPlay(c.Def); // 마리엔 패시브 캡슐 생성 (10단계~) · 방호 강화 30단계 (카드 사용도 소멸로 셈)
                CastilAfterPlay(c.Def); // 카스틸 패시브 15단계 (카드 → 밀도 증가) · 10단계 (필살기 → 밀도 증가)
            }
            finally
            {
                cardFrameDepth = savedFrame;
                if (pistonHit && c.Def.Owner != null) pistons.Remove(c.Def.Owner); // 수치가 있는 카드였으면 피스톤을 다 씀 (없으면 다음 카드로)
                activePiston = 0f;
                pistonHit = false;
            }
            if (Run.HasEquips && !c.Def.IsDerivative && !c.Def.IsCurse) EquipOnCardPlayed(c.Def.Owner);
            sources.Pop();

            if (exhaust)
            {
                c.Zone = Zone.Exhausted;
                Exhausted.Add(c);
                if (c.Def.IsDerivative) { OnDerivativeExhausted(); ReplayDerivative(c, false); }
            }
            else { c.Zone = Zone.Discard; Discard.Add(c); }

            ManifestEpiphany(c.Def);
            ManifestFlash(c.Def); // 발현은 카드를 사용했을 때만 (버려질 때는 아님)
            FlushLifesteal();
            FlushHealTransfer();
            CheckEnd();
            return true;
        }

        /// <summary>반짝이는 카드를 사용하거나 능력으로 버렸을 때 강화 발동.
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

        /// <summary>손패에서 count장을 골라 버리게 함 (과적 압쇄). 고르는 동안 전투가 멈춤</summary>
        public void RequestDiscardPick(int count)
        {
            if (count <= 0 || Hand.Count == 0) return;
            Choices.Enqueue(new DiscardPickChoice { Left = Math.Min(count, Hand.Count) });
            ChoiceChanged?.Invoke();
        }

        /// <summary>버릴 카드 1장을 고름 (능력에 의한 버림). 다 고르면 선택이 끝남</summary>
        public void ResolveDiscardPick(CardInstance c)
        {
            if (!(CurrentChoice is DiscardPickChoice dp)) return;
            if (c != null && Hand.Contains(c))
            {
                DiscardFromHand(c, true);
                dp.Left--;
            }
            if (c == null || dp.Left <= 0 || Hand.Count == 0) Choices.Dequeue();
            ChoiceChanged?.Invoke();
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
            if (c != null && c.Def.IsJunk) { RemoveJunk(c); return; } // 고철 더미는 버리면 사라짐
            if (!Hand.Remove(c)) return;
            c.HandCostMod = 0;
            c.Zone = Zone.Discard;
            Discard.Add(c);
            CardDiscarded?.Invoke(c);
            sources.Push(c.Def.Owner); // 버려질 때 효과는 버려진 카드 주인의 기여
            c.Def.OnDiscard?.Invoke(this, c);
            if (DivineOf(c.Def) == DivineKind.DiscardCost) GainCost(1);
            sources.Pop();
            if (byAbility) ManifestEpiphany(c.Def); // 능력으로 버려질 때도 강화 발동
        }

        /// <summary>버리기 명령: 손패를 전부 버리고 버린 장수의 절반(올림)만큼 드로우 (2026-11-27: 고르는 방식에서 바꿈)</summary>
        public bool DiscardCommand()
        {
            if (!DiscardReady || Hand.Count == 0) return false;
            var valid = Hand.ToList(); // 2026-11-27: 고르지 않고 손패 전부
            // 장비 (고속 분류기): 대기시간 감소 (10초 아래로는 줄지 않음). 최종 보스 (아멜칸토) 전투는 기본 쿨다운이 10초
            float baseCd = Rules != null && Rules.DiscardCooldown > 0f ? Rules.DiscardCooldown : BattleConfig.DiscardCommandCooldown;
            DiscardCooldown = Math.Max(Math.Min(Equipment.DiscardCooldownFloor, baseCd), baseCd - EquipParty(e => e.DiscardCooldownCut));
            DiscardCooldownTotal = DiscardCooldown;
            foreach (var c in valid) DiscardFromHand(c, false);
            Draw((valid.Count + 1) / 2);
            EquipCost(EquipParty(e => e.DiscardCost)); // 장비 (폐기 환원로)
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
            int savedFrame = cardFrameDepth;
            try
            {
                cardFrameDepth = sources.Count; // 리더 스킬도 카드 효과 (잔향 산란)
                ArmAmp(Leader.LeaderCard); // 전파 증폭은 노랑 카드가 리더 스킬이 된 경우에도 걸림
                int times = Leader.Id == CardLibrary.Cast && CastilProf.DoubleFire(CastLevel) ? 2 : 1; // 카스틸 25단계: 리더 스킬은 언제나 2번
                for (int i = 0; i < times; i++)
                {
                    cannonHold = times > 1 && i == 0;
                    Leader.LeaderCard.OnPlay?.Invoke(this, null);
                }
                cannonHold = false;
                RosettaAfterUse(Leader.LeaderCard); // 로제타 패시브 자동 급수: 리더 스킬도 로제타의 카드
                FlushAmp();
                // 스필디 패시브 기간 갱신 (리더 스킬 처리 중이라 이 갱신으로는 리더 대기시간이 줄지 않음)
                if (Leader.Id == CardLibrary.Spil) RenewPartyBuffs();
                cardFrameDepth = savedFrame;
                if (Run.HasEquips) EquipOnLeaderUsed(); // 리더 스킬 처리 중이라 이 회복으로는 리더 대기시간이 줄지 않음
                CastilAfterLeader(); // 카스틸 패시브 10단계: 리더 스킬 → 밀도 증가
            }
            finally { cardFrameDepth = savedFrame; ampActive = 0; sources.Pop(); resolvingLeader = null; }
            FlushLifesteal();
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
            var drawn = Draw(4); // 2026-11-20: 3 → 4장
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
            int times = (epiphany ? 2 : 1) + TakeAmp(); // 강화하면 2장 (2026-11-21). 전파 증폭: 가져오는 장수가 늘어남 (1장씩 차례로 고름)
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
                    MakeFreeAndRefund(pick); // 2026-11-21: 가져온 카드 0코스트 + 원래 코스트만큼 회복 (원래 0이면 1)
                    GenerateByColor(pick.Def.Color); // 2026-11-20: 강화 효과였던 파생 카드 생성이 기본 효과로
                    sources.Pop();
                }
            }
            ChoiceChanged?.Invoke();
        }

        // ───────── 효과 ─────────
        public void GainCost(float amount)
        {
            amount = AddCostCapped(amount);
            var s = SrcStats;
            if (s != null) s.Cost += amount;
        }

        /// <summary>코스트가 오를 수 있는 한계 (2026-11-26). 나유시우스 패시브 "한계 돌파"가 있으면 없음, 아니면 15 (과압 시작점)</summary>
        public float CostLimit => HasCharacter(CardLibrary.Nayu) || HasCharacter(CardLibrary.Rose) && RosettaProf.NoCostLimit(RoseLevel)
            ? float.MaxValue : BattleConfig.CostSoftCap; // 로제타 30단계 한계 돌파도 한도 없음
        /// <summary>한계까지만 코스트를 더하고, 실제로 더한 양을 돌려줌. 이미 한계 위면(나유시우스가 쓰러지기 전에 모은 코스트) 그대로 둠</summary>
        float AddCostCapped(float amount)
        {
            if (amount <= 0f) { Cost += amount; return amount; }
            float add = Math.Min(amount, Math.Max(0f, CostLimit - Cost));
            Cost += add;
            return add;
        }

        /// <summary>0장이면 아무것도 하지 않는 드로우 (스필디 카드: 드로우 장수를 시뮬레이션에서 바꿔 봄)</summary>
        public void DrawIfAny(int n) { if (n > 0) Draw(n); }

        /// <summary>로제타 압력 조절: 손에 있는 카드의 코스트를 0으로 (손에 있는 동안). 지금 내는 코스트가 이미 0이면 대신 코스트 1 회복</summary>
        public void MakeFreeOrRefund(CardInstance c, bool epi = false)
        {
            if (c == null || c.Zone != Zone.Hand) return; // 손패 절대 상한을 넘어 버린 패로 간 카드는 제외
            int lv = RoseLevel;
            if (EffectiveCost(c) == 0) { GainCost(RosettaProf.TuneRefund(lv, epi)); return; } // 숙련도: 0단계 0.2 · 5단계 1 · 30단계 2.5 (강화 후 3.25)
            if (RosettaProf.TuneMakesFree(lv)) c.HandCostMod = -BaseCost(c.Def);
            else c.HandCostMod -= Math.Min(1, RawCost(c)); // 0~4단계: 코스트 -1
            if (RawCost(c) == 0) c.TuneRefund = RosettaProf.TuneFreePlayRefund(lv, epi);
        }

        /// <summary>압력 조절 10단계~: 손패에서 코스트가 높은 카드부터 count장 코스트 -cut (0 아래로는 안 내려감, 손에 있는 동안)</summary>
        public void TuneCutHand(int count, int cut, bool epi)
        {
            if (count <= 0 || cut <= 0) return;
            float refund = RosettaProf.TuneFreePlayRefund(RoseLevel, epi);
            foreach (var h in Hand.Where(h => RawCost(h) > 0).OrderByDescending(RawCost).Take(count).ToList())
            {
                h.HandCostMod -= Math.Min(cut, RawCost(h));
                if (RawCost(h) == 0) h.TuneRefund = refund;
            }
        }

        /// <summary>리더 스킬 대기시간 감소 (카드 효과에서 부름: 밸브 개방 과압 배출)</summary>
        public void CutLeaderCooldown(float seconds) => ReduceLeaderCooldown(seconds);

        /// <summary>[최신 기관]이 뽑혀서 발동할 때 회복하는 코스트: 단계별 값 × 기관 최신화 15단계 과급</summary>
        public float EngineBurstCost()
        {
            int lv = RoseLevel;
            float mul = UpdateTimer > 0f ? RosettaProf.UpdateEngineMul(lv, UpdateEpi) : 1f;
            return RosettaProf.EngineCost(lv) * mul;
        }

        /// <summary>[최신 기관]이 뽑혀서 발동할 때의 단계 효과 (카드 효과라 전면 최신화의 추가 발동에도 나옴): 15단계 증기 피스톤 · 25단계 고철 소각</summary>
        public void EngineMilestones()
        {
            int lv = RoseLevel;
            float piston = RosettaProf.EnginePiston(lv);
            if (piston > 0f)
            {
                var others = Allies.Where(a => a.Alive && a.Char != null && a.Char.Id != CardLibrary.Rose).ToList();
                if (others.Count > 0)
                {
                    var who = others[Rng.Next(others.Count)].Char.Id;
                    pistons[who] = PistonOf(who) + piston;
                }
            }
            if (RosettaProf.EngineBurnJunk(lv))
            {
                var junk = Hand.FirstOrDefault(h => h.Def.IsJunk) ?? Hand.FirstOrDefault(h => h.Def.IsCurse);
                if (junk != null) { RemoveJunk(junk); Toast?.Invoke($"고철 소각: {junk.Def.Name}"); }
            }
        }

        /// <summary>[최신 기관] 20단계 순환: 소멸한 [최신 기관]이 확률로 뽑을 패 맨 아래로 (한 장은 한 번만)</summary>
        void EngineReturn(CardInstance c)
        {
            if (c == null || c.Def.Id != CardLibrary.EngineId || c.EngineReturned || c.Zone != Zone.Exhausted) return;
            float chance = RosettaProf.EngineReturnChance(RoseLevel);
            if (chance <= 0f || Rng.NextDouble() >= chance) return;
            Exhausted.Remove(c);
            c.EngineReturned = true;
            c.Zone = Zone.Deck;
            Deck.Add(c);
        }

        /// <summary>
        /// 기관 최신화 30단계 전면 최신화: 지속 중 파생 카드가 소멸하면 그 카드 효과만 한 번 더 (2026-12-09 사용자: 특성은 안 터짐).
        /// 로제타 패시브 · 리더 단축 · 소멸 판정 · 장비는 다시 일어나지 않음. 강화된 기관 최신화면 그 코스트 회복도 한 번 더
        /// </summary>
        void ReplayDerivative(CardInstance c, bool drawn)
        {
            if (replayingDerivative || c == null || !c.Def.IsDerivative || UpdateTimer <= 0f || !RosettaProf.FullUpdate(RoseLevel)) return;
            var effect = drawn ? c.Def.OnDrawn : c.Def.OnPlay;
            replayingDerivative = true;
            sources.Push(c.Def.Owner);
            int savedFrame = cardFrameDepth;
            try
            {
                cardFrameDepth = sources.Count;
                effect?.Invoke(this, c);
            }
            finally { cardFrameDepth = savedFrame; sources.Pop(); replayingDerivative = false; }
            if (UpdateEpi)
            {
                sources.Push(CardLibrary.Rose);
                GainCost(UpdateGain);
                sources.Pop();
            }
        }

        /// <summary>나유시우스 드로우 · 조커 (2026-11-21): 손에 들어온 카드의 코스트를 0으로 (손에 있는 동안) 하고, 그 카드의 원래 코스트만큼 코스트 회복. 원래 코스트가 0이면 1</summary>
        public void MakeFreeAndRefund(CardInstance c)
        {
            if (c == null || c.Zone != Zone.Hand) return; // 손패 상한으로 버려졌거나 융합 · 바로 발동(구급 캡슐)된 카드는 제외
            int baseCost = BaseCost(c.Def);
            GainCost(baseCost > 0 ? baseCost : 1);
            if (baseCost > 0) c.HandCostMod = -baseCost;
        }

        /// <summary>
        /// 튜토리얼 (2026-12-05): 파생 카드가 뽑을 패에 들어갈 자리를 정함 (0 = 맨 위, 뽑을 패 장수 이상 = 맨 아래). null이면 무작위.
        /// 기본 덱 카드가 거의 다 파생 카드를 덱에 넣게 돼서, 무작위면 튜토리얼이 설명하는 순서대로 뽑히지 않음
        /// </summary>
        public Func<CardDef, int> DeckInsertOverride;

        int DeckInsertIndex(CardDef def)
        {
            if (DeckInsertOverride != null) return Math.Max(0, Math.Min(Deck.Count, DeckInsertOverride(def)));
            if (def.Id == CardLibrary.EngineId && RosettaProf.EnginePriority(RoseLevel)) return Rng.Next(Deck.Count / 2 + 1); // [최신 기관] 10단계 우선 투입: 위쪽 절반
            return Rng.Next(Deck.Count + 1);
        }

        /// <summary>파생 카드를 뽑을 패의 무작위 위치에 넣음 (전투가 끝나면 사라짐)</summary>
        public List<CardInstance> AddToDeck(CardDef def, int count)
        {
            var added = new List<CardInstance>();
            for (int i = 0; i < count; i++)
            {
                var c = NewInstance(def, Zone.Deck);
                Deck.Insert(DeckInsertIndex(def), c);
                added.Add(c);
                var s = SrcStats;
                if (s != null) s.Generated++;
            }
            if (count > 0) Toast?.Invoke($"{def.Name} {count}장을 뽑을 패에 넣음");
            return added;
        }

        /// <summary>손에 있는 카드 1장을 뽑을 패 맨 위로 되돌림 (신호 교신 강화). 손에 없으면 (합쳐짐 · 넘쳐서 버린 패로 감) false.
        /// 덱으로 돌아갈 때 효과(완전 수복 분리 · 초강화 회수)는 리셔플과 같이 처리</summary>
        public bool ReturnToDeckTop(CardInstance c)
        {
            if (c == null || !Hand.Remove(c)) return false;
            c.HandCostMod = 0;
            c.Zone = Zone.Deck;
            Deck.Insert(0, c);
            CardReturnedToDeck?.Invoke(c);
            bool recover = DivineOf(c.Def) == DivineKind.DiscardCost;
            if (c.Def.OnReturnToDeck != null || recover)
            {
                sources.Push(c.Def.Owner);
                c.Def.OnReturnToDeck?.Invoke(this, c);
                if (recover) GainCost(1);
                sources.Pop();
            }
            return true;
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
                Cost = Math.Max(saved, Math.Min(Cost + saved, CostLimit)); // 원래 코스트는 그대로, 그 사이에 얻은 몫은 한계까지
                if (bonus > 0) GainCost(bonus); // 되돌릴 때 더 받는 몫은 그 효과 주인(콜스틴)의 코스트 기여
            }
        }

        /// <summary>오버클럭 남은 시간 상한: 로제타 단계별 지속 시간 (5단계부터 15초). 다시 켜도 넘지 않음. 스필디 기간 갱신만 예외 (SetBuffRemaining)</summary>
        float OverclockCap => RosettaProf.OverclockSeconds(RoseLevel);

        public void StartOverclock(float seconds)
        {
            if (BlockBuff("오버클럭")) return;
            OverclockTimer = Math.Max(OverclockTimer, Math.Min(seconds, OverclockCap)); // 켤 때는 15초를 넘지 않음 (스필디 기간 갱신으로 늘어난 시간은 줄이지 않음)
            int cut = RosettaProf.OverclockCut(RoseLevel, 0) + (IsAmplified(PartyBuff.Overclock) ? 1 : 0);
            Toast?.Invoke($"오버클럭: {OverclockTimer:0}초 동안 모든 카드 코스트 -{cut}");
            OnPartyBuffGained(1);
        }

        public void AddOvercharge(int n)
        {
            Overcharge = (int)Math.Max(0, Math.Min(OverchargeCap, (long)Overcharge + n)); // 상한은 int 넘침 방지용 (카스틸 30단계 연쇄 응집)
            if (n > 0 && Leader != null) ReduceLeaderCooldown(n * Leader.LeaderReducePerOvercharge); // 카스틸 리더: 스택 1당
        }
        public void ConsumeOvercharge() => Overcharge = 0;

        // ───────── 비스티: 연료 · 접목 ─────────
        public void AddFuel(int n)
        {
            if (n <= 0) return;
            Fuel += n;
            // 2026-11-21: 패시브의 연료 충전 피해 ([연료] 1을 얻을 때마다 모든 적에게 피해 1을 3번)를 뺌. 대신 연료 얻는 양이 전부 3배
        }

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
            Toast?.Invoke($"접목 +{n} → {Run.Graft} (모든 아군이 가하는 피해 +{Run.Graft}, 난망질 {Run.Graft + 3}회 타격)");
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

        /// <param name="fixedDamage">고정 피해: 적의 받는 피해 감소를 무시 (카드가 없는 리더 스킬은 이 값으로, 카드는 CardDef.FixedDamage로도 켜짐)</param>
        /// <param name="raw">배율을 하나도 받지 않는 피해 (카스틸 30단계 초과 피해 이월: 이미 배율을 받은 피해를 나눠 줌). 보스 · CPU의 받는 피해 감소는 그대로</param>
        public int DealDamage(Unit t, int baseAmount, DamageType type, CardInstance src, bool fixedDamage = false, bool raw = false)
        {
            if (t == null || !t.Alive) return 0;
            float amt = baseAmount;
            bool weak = false, cracked = false, corroded = false, equipped = false;
            float crit = 0f;
            string owner = src != null ? (src.Def.IsDerivative ? null : src.Def.Owner) : Src; // 카드 없이 들어온 피해는 지금 효과의 주인 것 (리더 스킬 = 리더, 방전 회로 = 콜스틴)
            if (!raw)
            {
                if (src != null && DivineOf(src.Def) == DivineKind.Power) amt = (float)Math.Ceiling(amt * 1.4f);
                amt += RecycleBonus + GraftBonus; // 나유시우스 리사이클 보너스 + 비스티 접목광
                if (t.IsEnemy) amt *= PistonMul(); // 로제타 [최신 기관] 15단계 증기 피스톤 (적에게 주는 피해만)
                // 카스틸 패시브 포신 예열 (5단계 +35%, 숙련도로 단 수 · % · 걸리는 카드가 바뀜) · 조준경 (20단계)
                if (owner == CardLibrary.Cast) amt *= CastilDamageMul(src, t);
                equipped = owner != null && Run.HasEquips && HasCharacter(owner); // 장비: 착용자가 살아 있을 때 그 전투원의 피해에 적용
                if (equipped) amt *= 1f + EquipDamageBonus(owner, type);
                if (Run.HasEquips) amt *= 1f + EquipPartyDamageBonus(); // 장비 (과열 배기관 · 출력 증폭기): 모든 아군의 피해
                crit = t.IsEnemy ? CriticalDamagePct : 0f; // 스필디 임계 가압: 보유 코스트 × 3%
                if (crit > 0f) amt *= 1f + crit;
                weak = type != DamageType.None && t.Statuses.ContainsKey(WeakStatus(type));
                if (weak) amt *= BattleConfig.WeakMultiplier;
                if (weak && equipped) amt *= 1f + Run.EquipSum(owner, e => e.WeakDamagePct);
                // 균열 (기획 문서 3-6): 받는 피해 +10%. 피해 타입과 상관없이 적용되고 약점 배율과 곱해짐
                cracked = t.Statuses.ContainsKey(Status.Crack);
                if (cracked) amt *= BattleConfig.CrackDamageTaken;
                // 2026-11-29 상태이상 상성: 부식 = 받는 피해 +20%, 적마다 약점 · 내성 피해 타입 ±30%
                corroded = t.Statuses.ContainsKey(Status.Corrode);
                if (corroded) amt *= BattleConfig.CorrodeDamageTaken;
                if (type != DamageType.None && t.WeakType == type) amt *= BattleConfig.TypeWeakMul;
                if (type != DamageType.None && t.ResistType == type && !CastilIgnoresResist(owner)) amt *= BattleConfig.TypeResistMul; // 카스틸 관통탄 (10단계): 내성 무시
            }
            bool frozen = t.Statuses.ContainsKey(Status.Freeze), shocked = t.Statuses.ContainsKey(Status.Shock);

            int dmg = amt >= MaxHitDamage ? MaxHitDamage : (int)Math.Round(amt); // 상한은 int 넘침 방지용
            bool fixedHit = fixedDamage || src != null && src.Def.FixedDamage;
            if (t.Rules != null && t.Rules.DamageTakenCut > 0f)
            {
                if (!fixedHit) dmg = BossRules.Cut(dmg, t.Rules.DamageTakenCut); // 최종 보스 (아멜칸토): 받는 피해 80%(올림) 감소
                else UnitNote?.Invoke(t, "고정 피해"); // 고정 피해는 감소를 무시
            }
            if (t.Cpu != null) // CPU: 받는 피해 감소 (내림), 맞을 때마다 +5%. 100%가 되면 과부하 예약
            {
                dmg = (int)Math.Floor(dmg * (1f - t.Cpu.Cut) + 0.0001f);
                t.Cpu.Cut = Math.Min(1f, t.Cpu.Cut + t.Cpu.Step);
                if (t.Cpu.Cut >= 1f - 0.0001f) t.Cpu.OverloadPending = true;
            }
            int hpBefore = t.Hp + t.Shield;
            ApplyDamage(t, dmg);
            // 균열 상태에서 약점(타격)으로 맞으면 행동 게이지가 최대치의 20%만큼 밀림 (0 아래로는 안 내려감)
            if (weak && cracked && type == DamageType.Blunt && t.GaugeMax > 0f)
                PushGauge(t, BattleConfig.CrackWeakGaugeLoss);
            // 동결 상태에서 약점(참격)으로 맞으면 동결이 깨짐 (파쇄)
            if (weak && frozen && type == DamageType.Slash) { t.Statuses.Remove(Status.Freeze); UnitNote?.Invoke(t, "파쇄"); }
            // 감전 상태에서 약점(관통)으로 맞으면 적 줄에서 바로 옆 적에게 감전이 옮음 (남은 시간 그대로)
            if (weak && shocked && type == DamageType.Pierce && t.IsEnemy && t.Statuses.TryGetValue(Status.Shock, out var shockLeft))
            {
                int at = Enemies.IndexOf(t);
                foreach (int k in new[] { at - 1, at + 1 })
                    if (k >= 0 && k < Enemies.Count && Enemies[k].Alive && !Enemies[k].Statuses.ContainsKey(Status.Shock))
                    {
                        ApplyStatus(Enemies[k], Status.Shock, shockLeft);
                        UnitNote?.Invoke(Enemies[k], "감전 전이");
                    }
            }
            // 부식 상태에서 약점(소각)으로 맞으면 최대 체력 3% 폭발 (올림, 보스 피해 감소를 받음) 후 부식 해제
            int burst = 0;
            if (weak && corroded && type == DamageType.Burn && t.Alive)
            {
                t.Statuses.Remove(Status.Corrode);
                burst = Math.Max(1, (int)Math.Ceiling(t.MaxHp * BattleConfig.CorrodeBurstPct));
                if (t.Rules != null && t.Rules.DamageTakenCut > 0f && !fixedHit) burst = BossRules.Cut(burst, t.Rules.DamageTakenCut);
                int before = t.Hp + t.Shield;
                ApplyDamage(t, burst);
                burst = Math.Min(burst, before);
                UnitNote?.Invoke(t, "부식 폭발");
            }
            TotalDamage = SatAdd(TotalDamage, dmg);
            var who = Stats.Of(creditOverride ?? src?.Def.Owner ?? Src);
            TotalDamage = SatAdd(TotalDamage, burst);
            int counted = Math.Min(dmg, hpBefore) + burst; // 초과 피해는 빼고 (부식 폭발 포함)
            if (crit > 0f && who != Stats.Of(CardLibrary.Spil))
            {
                // 임계 가압으로 늘어난 몫은 스필디 기여 (늘어난 비율로 나눔)
                int share = (int)Math.Round(counted * crit / (1f + crit));
                Stats.Of(CardLibrary.Spil).Damage += share;
                counted -= share;
            }
            if (who != null) who.Damage = SatAdd(who.Damage, counted);
            if (equipped)
            {
                // 장비 (흡열 도관): 준 피해(초과 피해 제외)의 일부를 모아 뒀다가 카드 1장이 끝날 때 한 번에 회복
                float steal = Run.EquipSum(owner, e => e.LifestealPct);
                if (steal > 0f)
                {
                    lifestealBank.TryGetValue(owner, out float bank);
                    lifestealBank[owner] = bank + Math.Min(dmg, hpBefore) * steal;
                }
            }
            Damaged?.Invoke(t, dmg, weak);
            if (!t.Alive)
            {
                UnitDied?.Invoke(t);
                if (Target == t) Target = Enemies.FirstOrDefault(e => e.Alive);
                if (Run.HasEquips && Enemies.Contains(t)) EquipCost(EquipParty(e => e.KillCost)); // 장비 (잔열 회수기)
                // 비스티 패시브 접목광: 적이 쓰러지면 누가 잡았든 [접목] +1 (비스티가 살아 있을 때, 2026-11-20 막타 금지 대신)
                if (Enemies.Contains(t) && HasCharacter(CardLibrary.Beast)) AddGraft(1);
            }
            // 스필디 잔향 산란: 카드 피해가 적힌 수치의 30%로 한 번 더 (대상이 이미 쓰러졌으면 사라짐)
            if (t.IsEnemy && EchoActive && !raw) Echo(baseAmount, v => { if (t.Alive) DealDamage(t, v, type, src, fixedHit); });
            return dmg;
        }

        static int SatAdd(int a, int b) => (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, (long)a + b));

        /// <param name="transfer">이소카 회복 전이로 생긴 회복이면 true (다시 전이되지 않음)</param>
        /// <param name="inversion">루시프 [반전]으로 생긴 회복이면 true (넘친 만큼 보호막, 이소카 과잉 수복과 중첩)</param>
        public void Heal(Unit u, int amount, bool transfer = false, bool inversion = false)
        {
            if (u == null || !u.Alive) return;
            int written = amount; // 카드에 적힌 회복량 (잔향 산란은 이 값의 30%로 한 번 더)
            if (!transfer && !u.IsEnemy && amount > 0) amount = (int)Math.Ceiling(amount * PistonMul()); // 증기 피스톤
            amount += RecycleBonus;
            // 마리엔 응급 준비 응급 처치 (6단계~): 아군이 받는 다음 회복 1번에 쌓아 둔 양을 더함 (치유증폭 전)
            if (!u.IsEnemy && AidPending > 0 && amount > 0) { amount += AidPending; AidPending = 0; }
            // 장비 (응급 수복 키트): 착용자의 효과로 주는 회복량 증가 (올림). 회복 전이는 제외
            if (!transfer && Run.HasEquips && Src != null && HasCharacter(Src))
                amount += (int)Math.Ceiling(amount * Run.EquipSum(Src, e => e.HealPct));
            // 마리엔 패시브 증기식 치유증폭: 받는 회복량 증가 (올림, 5단계 25%). 불사 연결(+50%)보다 먼저 적용
            int baseAmount = amount;
            int marienBonus = !u.IsEnemy ? (int)Math.Ceiling(amount * MarienAmpRate(u, false) - 0.0001) : 0;
            amount += marienBonus;
            if (LinkTimer > 0f) amount += (int)Math.Ceiling(amount * (IsAmplified(PartyBuff.Link) ? 1.0 : 0.5)); // 불사 연결: 받는 회복량 50%(올림) 증가 (효과 확장이면 100%)
            var rules = u.IsEnemy ? null : Rules;
            if (rules != null && rules.RestoreCut > 0f) // 최종 보스 (아멜칸토): 아군이 받는 회복 50%(올림) 감소. 늘어난 몫(마리엔)도 같은 비율로 줄어듦
            {
                int before = amount;
                amount = BossRules.Cut(amount, rules.RestoreCut);
                if (before > 0) marienBonus = (int)Math.Floor((double)marienBonus * amount / before);
                baseAmount = amount - marienBonus;
            }
            int heal = Math.Min(u.MaxHp - u.Hp, amount);
            if (!transfer && heal > 0) healTransferPool += heal;
            u.Hp += heal;
            // 치유증폭으로 늘어난 몫은 마리엔 기여 (실제로 오른 체력을 늘어난 비율로 나눔)
            int marienShare = marienBonus > 0 && heal > 0 ? (int)Math.Round((double)heal * marienBonus / (baseAmount + marienBonus)) : 0;
            var who = transfer ? Stats.Of(CardLibrary.Iso) : creditOverride != null ? Stats.Of(creditOverride) : SrcStats; // 회복 전이는 이소카 패시브의 기여
            if (who != null) who.Heal += heal - marienShare;
            if (marienShare > 0) Stats.Of(CardLibrary.Mari).Heal += marienShare;
            int over = amount - heal;
            // 마리엔 패시브 30단계 생명 증폭: 넘친 회복의 25%(올림)만큼 그 전투 동안 최대 체력 증가 (이소카 · 루시프의 보호막 전환과 따로)
            if (over > 0 && !u.IsEnemy && HasCharacter(CardLibrary.Mari))
            {
                float boost = MarienProf.LifeBoost(MariLevel);
                if (boost > 0f) u.MaxHp += (int)Math.Ceiling(over * boost - 0.0001);
            }
            int toShield = 0;
            // 과잉 수복: 이소카 패시브. 넘친 회복이 전부 보호막이 됨 (상한 없음, 2026-11-20)
            if (over > 0 && HasCharacter(CardLibrary.Iso))
            {
                toShield = over;
                u.Shield += toShield;
                Stats.Of(CardLibrary.Iso).Shield += toShield;
            }
            // 루시프 [반전]: 반전 회복이 넘친 만큼 보호막. 이소카 과잉 수복과 따로 더해짐 (둘 다 있으면 넘친 양의 2배)
            if (over > 0 && inversion)
            {
                u.Shield += over;
                toShield += over;
                Stats.Of(CardLibrary.Luci).Shield += over;
            }
            Healed?.Invoke(u, heal, toShield);
            if (!u.IsEnemy && (heal > 0 || toShield > 0)) OnAllyRestored();
            if (!transfer && !inversion && EchoActive) Echo(written, v => Heal(u, v));
        }

        /// <summary>루시프 리더: 아군이 회복하거나 보호막을 얻을 때마다 (1명당, 회복 1번에 보호막 전환이 같이 나와도 1번) 대기시간 감소</summary>
        void OnAllyRestored()
        {
            if (Leader != null) ReduceLeaderCooldown(Leader.LeaderReducePerAllyRestore);
        }

        // ───────── 루시프 ─────────
        public void AddInversion(int n)
        {
            if (n <= 0) return;
            Inversion += n;
            var luci = Allies.FirstOrDefault(a => a.Char != null && a.Char.Id == CardLibrary.Luci && a.Alive);
            if (luci != null) UnitNote?.Invoke(luci, $"반전 ×{Inversion}");
        }

        /// <summary>행동 게이지 비율이 가장 높은 적 (정적 변심)</summary>
        public Unit HighestGaugeEnemy() =>
            Enemies.Where(e => e.Alive && e.GaugeMax > 0f).OrderByDescending(e => e.Gauge / e.GaugeMax).FirstOrDefault();

        /// <summary>행동 게이지를 뒤집음 (90% → 10%). 게이지가 0이었으면 가득 차서 바로 행동함</summary>
        public void FlipGauge(Unit e)
        {
            if (e == null || !e.Alive || e.GaugeMax <= 0f) return;
            float before = e.Gauge / e.GaugeMax;
            float flipped = Math.Max(0f, Math.Min(e.GaugeMax, e.GaugeMax - e.Gauge));
            if (flipped < e.Gauge && GaugeGuarded(e)) return; // 게이지 보호 (아멜칸토): 줄어드는 반전만 막음, 늘어나는 반전은 그대로
            e.Gauge = flipped;
            UnitNote?.Invoke(e, $"게이지 반전 {before * 100f:0}% → {e.Gauge / e.GaugeMax * 100f:0}%");
        }

        /// <summary>게이지 보호 (2026-12-09 아멜칸토): 행동 게이지가 줄어들지 않음 (늘어나는 것은 괜찮음). 막히면 알리고 true</summary>
        bool GaugeGuarded(Unit e)
        {
            if (e?.Rules == null || !e.Rules.GaugeGuard) return false;
            UnitNote?.Invoke(e, "게이지 보호");
            return true;
        }

        /// <summary>적의 행동 게이지를 최대치의 fraction만큼 밀어냄 (0 아래로는 안 내려감). 게이지 보호(아멜칸토)면 아무 일도 없음</summary>
        public void PushGauge(Unit e, float fraction)
        {
            if (e == null || !e.Alive || e.GaugeMax <= 0f || fraction <= 0f || GaugeGuarded(e)) return;
            e.Gauge = Math.Max(0f, e.Gauge - e.GaugeMax * fraction);
        }

        // ───────── 마리엔 숙련도 효과 (2026-12-09, MarienProf) ─────────
        /// <summary>
        /// 이 아군이 받는 회복(shield면 보호막)에 붙는 치유증폭 비율. 마리엔이 살아 있어야 함. 보호막은 5단계(시그니처)부터.
        /// 증폭률 + 처치 준비, 위급 증폭(15단계~)이면 합친 값의 2배
        /// </summary>
        float MarienAmpRate(Unit u, bool shield)
        {
            if (u == null || u.IsEnemy || !HasCharacter(CardLibrary.Mari)) return 0f;
            int lv = MariLevel;
            if (shield && !MarienProf.AmpShields(lv)) return 0f;
            float rate = MarienProf.Amp(lv) + PrepAmpNow;
            float below = MarienProf.CriticalBelow(lv);
            if (below > 0f && u.HpRatio < below) rate *= 2f;
            return rate;
        }

        /// <summary>
        /// [구급 캡슐] 1장의 효과 (뽑혀서 발동 · 긴급 의료보급으로 가져옴 · 비상 개봉): 체력 비율이 가장 낮은 아군 회복,
        /// 모두 가득이면 보호막이 가장 적은 아군 보호막. 15단계~ 두 번째 대상, 10단계~ 증기 연막 (다음에 행동할 적의 게이지 감소)
        /// </summary>
        public void CapsuleBurst()
        {
            int lv = MariLevel;
            int heal = (int)Math.Ceiling(MarienProf.CapsuleHeal(lv) * kitFetchMul - 0.0001f);
            int shield = (int)Math.Ceiling(MarienProf.CapsuleShield(lv) * kitFetchMul - 0.0001f);
            float second = MarienProf.SecondTarget(lv);
            var hurt = AliveAllies().Where(a => a.Hp < a.MaxHp).OrderBy(a => a.HpRatio).ToList();
            if (hurt.Count > 0)
            {
                Heal(hurt[0], heal);
                if (second > 0f)
                {
                    if (hurt.Count > 1) Heal(hurt[1], (int)Math.Ceiling(heal * second - 0.0001f));
                    else AddShield(AliveAllies().Where(a => a != hurt[0]).OrderBy(a => a.Shield).FirstOrDefault(), (int)Math.Ceiling(shield * second - 0.0001f));
                }
            }
            else
            {
                var byShield = AliveAllies().OrderBy(a => a.Shield).ToList();
                if (byShield.Count > 0) AddShield(byShield[0], shield);
                if (second > 0f && byShield.Count > 1) AddShield(byShield[1], (int)Math.Ceiling(shield * second - 0.0001f));
            }
            float smoke = MarienProf.Smoke(lv);
            if (smoke > 0f && !emergencyOpening) PushGauge(HighestGaugeEnemy(), smoke);
        }

        /// <summary>긴급 의료보급: 뽑을 패의 캡슐을 전부 가져옴 (15단계~ 가져온 캡슐 배율). 가져온 장수를 돌려줌</summary>
        public int FetchCapsulesForKit()
        {
            float saved = kitFetchMul;
            kitFetchMul = MarienProf.KitCapsuleMul(MariLevel);
            try { return FetchAllFromDeck(d => d.Id == CardLibrary.CapsuleId); }
            finally { kitFetchMul = saved; }
        }

        /// <summary>긴급 의료보급 30단계: 쓰러진 아군을 모두 최대 체력의 pct(올림)로 일으킴. 그 아군의 카드는 덱에 그대로 있어서 다시 쓸 수 있게 됨</summary>
        public int ReviveAll(float pct)
        {
            if (pct <= 0f) return 0;
            int n = 0;
            foreach (var a in Allies)
            {
                if (a.Alive || a.Char == null) continue;
                a.Hp = Math.Max(1, (int)Math.Ceiling(a.MaxHp * pct - 0.0001f));
                a.Shield = a.CurtainShield = 0;
                a.Statuses.Clear();
                n++;
                UnitNote?.Invoke(a, "부활");
                Healed?.Invoke(a, a.Hp, 0);
            }
            if (n > 0) Toast?.Invoke($"긴급 의료보급: 쓰러진 아군 {n}명이 일어남");
            return n;
        }

        /// <summary>방열 커튼 열 차단 (10단계~): seconds초 동안 모든 아군 받는 피해 감소. 다시 걸면 큰 쪽 · 긴 쪽 (늘어나지 않음)</summary>
        public void StartHeat(float seconds, float pct)
        {
            if (pct <= 0f || BlockBuff("열 차단")) return;
            HeatTimer = Math.Max(HeatTimer, seconds);
            HeatPct = Math.Max(HeatPct, pct);
            Toast?.Invoke($"열 차단: {HeatTimer:0}초 동안 모든 아군 받는 피해 -{HeatCutNow * 100f:0.#}%");
            OnPartyBuffGained(1);
        }

        /// <summary>응급 준비 처치 준비 (10단계~): seconds초 동안 치유증폭 + pct. 다시 걸면 큰 쪽 · 긴 쪽 (늘어나지 않음)</summary>
        public void StartPrep(float seconds, float pct)
        {
            if (pct <= 0f || BlockBuff("처치 준비")) return;
            PrepTimer = Math.Max(PrepTimer, seconds);
            PrepPct = Math.Max(PrepPct, pct);
            Toast?.Invoke($"처치 준비: {PrepTimer:0}초 동안 치유증폭 +{PrepAmpNow * 100f:0.#}%p");
            OnPartyBuffGained(1);
        }

        /// <summary>
        /// 승리로 끝난 전투 (CheckEnd): 구급 캡슐 30단계 비상 개봉 = 뽑을 패에 남은 캡슐이 모두 발동 (대신 뽑기 · 소멸 효과 없음),
        /// 방열 커튼 30단계 = 남은 커튼 보호막을 다음 전투로
        /// </summary>
        void MarienOnVictory()
        {
            int lv = MariLevel;
            if (MarienProf.EmergencyOpen(lv) && HasCharacter(CardLibrary.Mari))
            {
                var left = Deck.Where(c => c.Def.Id == CardLibrary.CapsuleId).ToList();
                if (left.Count > 0)
                {
                    emergencyOpening = true;
                    sources.Push(CardLibrary.Mari);
                    try
                    {
                        foreach (var c in left)
                        {
                            Deck.Remove(c);
                            c.Zone = Zone.Exhausted;
                            Exhausted.Add(c);
                            CapsuleBurst();
                        }
                    }
                    finally { sources.Pop(); emergencyOpening = false; }
                    Toast?.Invoke($"비상 개봉: 남은 [구급 캡슐] {left.Count}장 발동");
                }
            }
            Run.CarriedShield.Clear();
            if (MarienProf.CurtainCarry(lv))
            {
                foreach (var a in Allies)
                {
                    int keep = Math.Min(a.CurtainShield, a.Shield);
                    if (a.Alive && keep > 0 && a.Char != null) Run.CarriedShield[a.Char.Id] = keep;
                }
                Run.CarriedShieldAmp = CurtainEpiUsed;
            }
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
            if (BlockBuff("지속 회복")) return; // 최종 보스 (아멜칸토): 지속 회복은 아예 걸리지 않음
            u.Hots.Add(new HealOverTime { Source = source, Pct = pct, TicksLeft = seconds, ReduceDamage = reduceDamage, StatusImmune = statusImmune });
        }

        public void StartUndyingLink(float seconds)
        {
            if (BlockBuff("불사 연결")) return;
            LinkTimer = Math.Max(LinkTimer, seconds);
            Toast?.Invoke($"불사 연결: {seconds:0}초 동안 받는 회복량 +{(IsAmplified(PartyBuff.Link) ? 100 : 50)}%, 전투 불능 방지");
            OnPartyBuffGained(1);
        }

        // ───────── 스필디: 아군 모두에게 걸리는 지속 효과 (2026-11-24) ─────────
        static readonly PartyBuff[] AllPartyBuffs = (PartyBuff[])Enum.GetValues(typeof(PartyBuff));

        /// <summary>남은 시간을 dt만큼 줄이고, 이번에 끝났으면 true</summary>
        static bool TickBuffTimer(ref float timer, float dt)
        {
            if (timer <= 0f) return false;
            timer -= dt;
            if (timer > 0f) return false;
            timer = 0f;
            return true;
        }

        /// <summary>효과 확장으로 이로운 효과가 2배가 된 지속 효과인지</summary>
        public bool IsAmplified(PartyBuff k) => amplified.Contains(k);

        /// <summary>그 지속 효과의 남은 시간 (꺼져 있으면 0). 완전 수복은 아군에게 걸린 지속 회복 중 가장 늦게 끝나는 것</summary>
        public float BuffRemaining(PartyBuff k)
        {
            switch (k)
            {
                case PartyBuff.Overclock: return OverclockTimer;
                case PartyBuff.Link: return LinkTimer;
                case PartyBuff.Inner: return InnerTimer;
                case PartyBuff.Echo: return EchoTimer;
                case PartyBuff.Critical: return CriticalTimer;
                case PartyBuff.EngineUpdate: return UpdateTimer;
                case PartyBuff.Guard: return GuardTimer;
                case PartyBuff.Heat: return HeatTimer;
                case PartyBuff.Prep: return PrepTimer;
                default:
                    float max = 0f;
                    foreach (var a in Allies)
                    {
                        if (!a.Alive) continue;
                        foreach (var h in a.Hots)
                            if (h.PartyWide && h.TicksLeft > 0) max = Math.Max(max, h.Timer + h.TicksLeft - 1);
                    }
                    return max;
            }
        }

        /// <summary>남은 시간을 seconds로 (줄이지는 않음). 완전 수복의 지속 회복은 마지막 회복이 seconds 안에 오도록 회복 횟수를 늘림</summary>
        void SetBuffRemaining(PartyBuff k, float seconds)
        {
            switch (k)
            {
                case PartyBuff.Overclock: OverclockTimer = Math.Max(OverclockTimer, seconds); break; // 스필디 기간 갱신은 오버클럭 15초 상한의 예외 (2026-12-09 사용자)
                case PartyBuff.Link: LinkTimer = Math.Max(LinkTimer, seconds); break;
                case PartyBuff.Inner: InnerTimer = Math.Max(InnerTimer, seconds); break;
                case PartyBuff.Echo: EchoTimer = Math.Max(EchoTimer, seconds); break;
                case PartyBuff.Critical: CriticalTimer = Math.Max(CriticalTimer, seconds); break;
                case PartyBuff.EngineUpdate: UpdateTimer = Math.Max(UpdateTimer, seconds); break;
                case PartyBuff.Guard: GuardTimer = Math.Max(GuardTimer, seconds); break;
                case PartyBuff.Heat: HeatTimer = Math.Max(HeatTimer, seconds); break;
                case PartyBuff.Prep: PrepTimer = Math.Max(PrepTimer, seconds); break;
                default:
                    foreach (var a in Allies)
                    {
                        if (!a.Alive) continue;
                        foreach (var h in a.Hots)
                            if (h.PartyWide && h.TicksLeft > 0)
                                h.TicksLeft = Math.Max(h.TicksLeft, 1 + (int)Math.Floor(seconds - h.Timer + 0.0001f));
                    }
                    break;
            }
        }

        /// <summary>지금 걸려 있는 아군 전체 지속 효과</summary>
        public List<PartyBuff> ActivePartyBuffs()
        {
            var list = new List<PartyBuff>();
            foreach (var k in AllPartyBuffs) if (BuffRemaining(k) > 0f) list.Add(k);
            return list;
        }

        public static string PartyBuffName(PartyBuff k)
        {
            switch (k)
            {
                case PartyBuff.Overclock: return "오버클럭";
                case PartyBuff.Link: return "불사 연결";
                case PartyBuff.FullRepair: return "완전 수복";
                case PartyBuff.Inner: return "내실 강화";
                case PartyBuff.Echo: return "잔향 산란";
                case PartyBuff.EngineUpdate: return "기관 최신화";
                case PartyBuff.Guard: return "방호 강화";
                case PartyBuff.Heat: return "열 차단";
                case PartyBuff.Prep: return "처치 준비";
                default: return "임계 가압";
            }
        }

        /// <summary>스필디 리더: 아군 전체 지속 효과를 얻거나 갱신될 때마다 (효과 1개당) 대기시간 감소. 리더 스킬 처리 중에는 줄지 않음</summary>
        void OnPartyBuffGained(int count)
        {
            if (count > 0 && Leader != null) ReduceLeaderCooldown(count * Leader.LeaderReducePerPartyBuff);
        }

        /// <summary>기간 갱신이 발동함 (갱신된 남은 시간, 갱신된 효과 수). 화면 연출용</summary>
        public event Action<float, int> PartyBuffsRenewed;

        /// <summary>
        /// 스필디 패시브 기간 갱신: 지금 걸린 아군 전체 지속 효과 중 가장 오래 남은 효과의 남은 시간 + 3초로 전부 갱신.
        /// 스필디의 카드 · 리더 스킬 효과가 끝난 뒤 (그 카드가 방금 건 효과도 포함). 스필디가 쓰러져 있으면 없음
        /// </summary>
        void RenewPartyBuffs()
        {
            if (!HasCharacter(CardLibrary.Spil)) return;
            var active = ActivePartyBuffs();
            if (active.Count == 0) return;
            float t = 0f;
            foreach (var k in active) t = Math.Max(t, BuffRemaining(k));
            t += CardLibrary.RenewBonusSeconds;
            foreach (var k in active) SetBuffRemaining(k, t);
            RenewCount++;
            OnPartyBuffGained(active.Count);
            PartyBuffsRenewed?.Invoke(t, active.Count);
            var spil = Allies.FirstOrDefault(a => a.Char != null && a.Char.Id == CardLibrary.Spil && a.Alive);
            if (spil != null) UnitNote?.Invoke(spil, $"기간 갱신 {t:0.0}초 ×{active.Count}");
        }

        /// <summary>스필디 효과 확장: 지금 걸린 아군 전체 지속 효과의 이로운 효과를 2배로 (그 효과가 끝날 때까지). 2배가 된 효과 수를 돌려줌</summary>
        public int AmplifyPartyBuffs()
        {
            var active = ActivePartyBuffs();
            int n = 0;
            foreach (var k in active) if (amplified.Add(k)) n++;
            Toast?.Invoke(active.Count == 0 ? "효과 확장: 걸려 있는 지속 효과가 없음"
                : $"효과 확장: {string.Join(" · ", active.Select(PartyBuffName))} 효과 2배");
            return n;
        }

        /// <summary>스필디 카드 3종의 지속 효과를 걺 (이미 걸려 있으면 남은 시간이 더 긴 쪽, 강화는 한 번이라도 강화된 카드로 걸었으면 유지)</summary>
        public void StartSpildiBuff(PartyBuff k, float seconds, bool epi)
        {
            if (BlockBuff(PartyBuffName(k))) return;
            switch (k)
            {
                case PartyBuff.Inner:
                    InnerTimer = Math.Max(InnerTimer, seconds); InnerEpi |= epi;
                    Toast?.Invoke($"내실 강화: {seconds:0}초 동안 자연 드로우 대기시간 -{InnerDrawCut * 100f:0}%, 자연 코스트 회복 ×{InnerRegenMul:0.##}");
                    break;
                case PartyBuff.Echo:
                    EchoTimer = Math.Max(EchoTimer, seconds); EchoEpi |= epi;
                    Toast?.Invoke($"잔향 산란: {seconds:0}초 동안 카드의 피해 · 회복 · 보호막이 {EchoPct * 100f:0}%로 한 번 더");
                    break;
                case PartyBuff.Critical:
                    CriticalTimer = Math.Max(CriticalTimer, seconds); CriticalEpi |= epi;
                    Toast?.Invoke($"임계 가압: {seconds:0}초 동안 아군 피해 + 보유 코스트 × {CriticalPerCost:0}%, 과압 감속 없음");
                    break;
                default: return;
            }
            OnPartyBuffGained(1);
        }

        /// <summary>잔향 산란: 추가 발동 수치 비율 (30%, 강화 50%. 효과 확장이면 2배)</summary>
        public float EchoPct => (EchoEpi ? CardLibrary.EchoPctEpi : CardLibrary.EchoPct) * (IsAmplified(PartyBuff.Echo) ? 2f : 1f);
        /// <summary>잔향 산란: 추가 발동 횟수 (효과 확장이면 한 번 더)</summary>
        public int EchoTimes => IsAmplified(PartyBuff.Echo) ? 2 : 1;
        /// <summary>임계 가압: 보유 코스트 1당 피해 % (3, 강화 5. 효과 확장이면 2배)</summary>
        public float CriticalPerCost => (CriticalEpi ? CardLibrary.CriticalPctEpi : CardLibrary.CriticalPct) * (IsAmplified(PartyBuff.Critical) ? 2f : 1f);

        /// <summary>지금 처리 중인 피해 · 회복 · 보호막이 잔향 산란으로 한 번 더 발동할 수 있는지 (카드 · 리더 스킬 · 카드가 건 지속 회복에서 직접 나온 것만)</summary>
        bool EchoActive => EchoTimer > 0f && echoDepth == 0 && cardFrameDepth >= 0 && sources.Count == cardFrameDepth;

        /// <summary>잔향 산란의 추가 발동: 적힌 수치의 EchoPct(올림)로 EchoTimes번. 추가 발동은 다시 추가 발동하지 않고, 기여도는 스필디</summary>
        void Echo(int written, Action<int> again)
        {
            if (written <= 0) return;
            int v = (int)Math.Ceiling(written * EchoPct - 0.0001f);
            if (v <= 0) return;
            int times = EchoTimes;
            echoDepth++;
            string savedCredit = creditOverride;
            creditOverride = CardLibrary.Spil;
            try { for (int i = 0; i < times && Result == BattleResult.None; i++) again(v); }
            finally { echoDepth--; creditOverride = savedCredit; }
        }

        /// <summary>아군 모두에게 지속 회복 (완전 수복). 아군 전체 지속 효과로 셈 (스필디 기간 갱신 · 효과 확장 대상)</summary>
        public void AddPartyHealOverTime(CardDef source, float pct, int seconds, bool reduceDamage, bool statusImmune = false)
        {
            if (BlockBuff("완전 수복 지속 회복")) return; // 최종 보스 (아멜칸토): 지속 회복은 아예 걸리지 않음
            int n = 0;
            foreach (var a in AliveAllies())
            {
                a.Hots.Add(new HealOverTime { Source = source, Pct = pct, TicksLeft = seconds, ReduceDamage = reduceDamage, StatusImmune = statusImmune, PartyWide = true });
                n++;
            }
            if (n > 0) OnPartyBuffGained(1);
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

        /// <param name="curtain">마리엔 방열 커튼의 보호막: 다른 보호막이 다 깎인 뒤에 깎이고, 30단계면 다음 전투로 이어짐</param>
        public void AddShield(Unit u, int amount, bool curtain = false)
        {
            if (u == null || !u.Alive) return;
            int written = amount;
            if (!u.IsEnemy && amount > 0) amount = (int)Math.Ceiling(amount * PistonMul()); // 증기 피스톤
            amount += RecycleBonus;
            // 마리엔 패시브 증기식 치유증폭: 아군이 받는 보호막도 증가 (올림, 5단계 시그니처부터, 2026-11-20 추가). 늘어난 몫은 마리엔 기여
            int marienBonus = !u.IsEnemy ? (int)Math.Ceiling(amount * MarienAmpRate(u, true) - 0.0001) : 0;
            var rules = u.IsEnemy ? null : Rules;
            if (rules != null && rules.RestoreCut > 0f) // 최종 보스 (아멜칸토): 아군이 받는 보호막 50%(올림) 감소
            {
                int total = amount + marienBonus;
                int left = BossRules.Cut(total, rules.RestoreCut);
                marienBonus = total > 0 ? (int)Math.Floor((double)marienBonus * left / total) : 0;
                amount = left - marienBonus;
                if (left <= 0) { UnitNote?.Invoke(u, "보호막 차단"); return; }
            }
            u.Shield += amount + marienBonus;
            if (curtain) u.CurtainShield += amount + marienBonus;
            var who = creditOverride != null ? Stats.Of(creditOverride) : SrcStats;
            if (who != null) who.Shield += amount;
            if (marienBonus > 0) Stats.Of(CardLibrary.Mari).Shield += marienBonus;
            Shielded?.Invoke(u, amount + marienBonus);
            if (!u.IsEnemy && amount + marienBonus > 0) OnAllyRestored();
            if (EchoActive) Echo(written, v => AddShield(u, v));
        }

        /// <param name="duration">지속시간(초). 이미 더 길게 걸려 있으면 줄이지 않음</param>
        public void ApplyStatus(Unit e, Status s, float duration = BattleConfig.StatusDuration)
        {
            if (e == null || !e.Alive) return;
            if (e.Hots.Any(h => h.StatusImmune)) return; // 강화된 연쇄 수복: 회복 지속 시간 동안 상태이상을 받지 않음
            if (e.Rules != null && e.Rules.StatusImmune) { UnitNote?.Invoke(e, "면역"); return; } // 최종 보스 (아멜칸토): 모든 상태이상 면역
            // 장비 (전도 코일): 착용자가 거는 상태이상의 지속시간 증가
            if (e.IsEnemy && Run.HasEquips && Src != null && HasCharacter(Src)) duration += Run.EquipSum(Src, q => q.StatusSeconds);
            e.Statuses[s] = e.Statuses.TryGetValue(s, out var left) ? Math.Max(left, duration) : duration;
            StatusApplied?.Invoke(e, s);
        }

        // ───────── 장비 (2026-11-22에 늘어난 효과들) ─────────
        /// <summary>착용자의 피해 배율에 더해지는 값: 피해 % + 피해 타입 % + 전투 · 여정 동안 쌓이는 % (쌓이는 몫은 상한 없음)</summary>
        float EquipDamageBonus(string owner, DamageType type)
        {
            var list = Run.EquipsOf(owner);
            float sum = 0f;
            for (int i = 0; i < list.Count; i++)
            {
                var q = list[i];
                sum += q.DamagePct;
                if (q.TypedDamagePct > 0f && type != DamageType.None) sum += q.TypedDamagePct;
                if (q.RampPct > 0f && equipPlays.TryGetValue(owner, out int plays)) sum += plays * q.RampPct;
                if (q.HitRampPct > 0f && equipHits.TryGetValue(owner, out int hits)) sum += hits * q.HitRampPct;
                if (q.WinDamagePct > 0f) sum += Run.EquipCharge(q.Id) * q.WinDamagePct;
            }
            return sum;
        }

        /// <summary>모든 아군의 피해 배율에 더해지는 값 (살아 있는 착용자의 파티 효과)</summary>
        float EquipPartyDamageBonus()
        {
            float sum = 0f;
            foreach (var a in Allies)
            {
                if (!a.Alive || a.Char == null) continue;
                var list = Run.EquipsOf(a.Char.Id);
                for (int i = 0; i < list.Count; i++)
                {
                    var q = list[i];
                    sum += q.PartyDamagePct;
                    if (q.LeaderDamagePct > 0f) sum += equipLeaderStacks * q.LeaderDamagePct;
                }
            }
            return sum;
        }

        /// <summary>장비가 주는 코스트. 누구의 기여도 아니라서 기여도에는 적지 않음</summary>
        void EquipCost(float amount)
        {
            if (amount > 0f) AddCostCapped(amount);
        }

        /// <summary>착용자의 카드(파생 카드 제외)를 1장 쓴 뒤: 도탄 사출기 · 연동 급지기. 쓴 장수는 연속 가압기가 씀</summary>
        void EquipOnCardPlayed(string owner)
        {
            if (string.IsNullOrEmpty(owner) || !HasCharacter(owner)) return;
            equipPlays.TryGetValue(owner, out int plays);
            equipPlays[owner] = ++plays;
            linkFeedBursts.TryGetValue(owner, out int bursts);
            var list = Run.EquipsOf(owner);
            for (int i = 0; i < list.Count; i++)
            {
                var q = list[i];
                if (q.PlayPing > 0) DealDamage(RandomEnemy(), q.PlayPing, DamageType.Pierce, null);
                if (q.PlaysPerDraw > 0 && (plays + bursts) % q.PlaysPerDraw == 0) Draw(1);
            }
        }

        /// <summary>
        /// 연동 급지기 (2026-12-02 사용자 결정): 착용자의 구급 캡슐이 터진 것도 카드 1장을 쓴 것으로 셈.
        /// 연동 급지기만 해당 (연속 가압기 · 도탄 사출기는 그대로 파생 카드를 세지 않음) → 쓴 장수(equipPlays)와 따로 셈
        /// </summary>
        void EquipOnCapsuleBurst(string owner)
        {
            if (string.IsNullOrEmpty(owner) || !HasCharacter(owner)) return;
            var list = Run.EquipsOf(owner);
            int feeders = 0;
            for (int i = 0; i < list.Count; i++) if (list[i].PlaysPerDraw > 0) feeders++;
            if (feeders == 0) return;
            linkFeedBursts.TryGetValue(owner, out int bursts);
            linkFeedBursts[owner] = ++bursts;
            equipPlays.TryGetValue(owner, out int plays);
            for (int i = 0; i < list.Count; i++)
                if (list[i].PlaysPerDraw > 0 && (plays + bursts) % list[i].PlaysPerDraw == 0) Draw(1);
        }

        /// <summary>리더 스킬을 1번 쓴 뒤: 지휘 축압기 · 지휘 증기 나팔 · 출력 증폭기</summary>
        void EquipOnLeaderUsed()
        {
            sources.Push(null); // 누구의 기여도 아님
            try
            {
                EquipCost(EquipParty(q => q.LeaderCost));
                int heal = (int)EquipParty(q => q.LeaderHeal);
                if (heal > 0)
                    foreach (var a in AliveAllies()) Heal(a, heal);
            }
            finally { sources.Pop(); }
            equipLeaderStacks++;
        }

        /// <summary>시간이 흐를 때: 자가 수복 도금 · 정기 점검 시계 · 흡열 도관</summary>
        void EquipTick(float dt)
        {
            foreach (var a in Allies)
            {
                if (!a.Alive || a.Char == null) continue;
                int regen = (int)Run.EquipSum(a.Char.Id, q => q.RegenAmount);
                if (regen <= 0) continue;
                a.EquipRegenTimer += dt;
                while (a.EquipRegenTimer >= Equipment.RegenEvery)
                {
                    a.EquipRegenTimer -= Equipment.RegenEvery;
                    if (a.Hp >= a.MaxHp) continue; // 체력이 가득이면 회복하지 않음 (이소카 과잉 수복으로 보호막이 끝없이 쌓이지 않게)
                    sources.Push(a.Char.Id);
                    try { Heal(a, regen); }
                    finally { sources.Pop(); }
                }
            }

            if (!timedHealDone && Time >= Equipment.TimedHealAt)
            {
                timedHealDone = true;
                float pct = EquipParty(q => q.TimedHealPct);
                if (pct > 0f)
                {
                    Toast?.Invoke("정기 점검 시계: 모든 아군 회복");
                    sources.Push(null);
                    try { foreach (var a in AliveAllies()) Heal(a, (int)Math.Ceiling(a.MaxHp * pct)); }
                    finally { sources.Pop(); }
                }
            }
            FlushLifesteal();
        }

        /// <summary>흡열 도관: 모아 둔 몫을 정수만큼 회복으로 바꿈 (남은 소수는 다음으로). 카드 1장 · 리더 스킬 1번 · 시간 진행마다 한 번</summary>
        void FlushLifesteal()
        {
            if (lifestealBank.Count == 0) return;
            foreach (var id in lifestealBank.Keys.ToList())
            {
                float bank = lifestealBank[id];
                int heal = (int)Math.Floor(bank + 0.0001f);
                if (heal <= 0) continue;
                lifestealBank[id] = Math.Max(0f, bank - heal);
                var u = Allies.FirstOrDefault(a => a.Alive && a.Char != null && a.Char.Id == id);
                if (u == null) continue;
                sources.Push(id);
                try { Heal(u, heal); }
                finally { sources.Pop(); }
            }
        }

        /// <summary>전투에서 이겼을 때 (체력을 여정에 저장하기 전): 보존식 통조림 · 사냥 기록계. 살아 있는 착용자만</summary>
        void EquipOnVictory()
        {
            var charged = new HashSet<string>();
            foreach (var a in Allies)
            {
                if (!a.Alive || a.Char == null) continue;
                var list = Run.EquipsOf(a.Char.Id);
                for (int i = 0; i < list.Count; i++)
                {
                    var q = list[i];
                    if (q.WinHealPct > 0f)
                    {
                        int heal = Math.Min(a.MaxHp - a.Hp, (int)Math.Ceiling(a.MaxHp * q.WinHealPct));
                        if (heal > 0) { a.Hp += heal; Healed?.Invoke(a, heal, 0); }
                    }
                    if (q.WinDamagePct > 0f && charged.Add(q.Id)) Run.EquipCharges[q.Id] = Run.EquipCharge(q.Id) + 1;
                }
            }
        }

        /// <summary>화면에 보여 줄 장비 한 줄. 전투 동안 쌓이는 장비는 지금 수치를 덧붙임</summary>
        public string EquipText(string charId, EquipDef q)
        {
            string s = Run.EquipText(q);
            if (q.RampPct > 0f)
                s += $" (지금 +{(equipPlays.TryGetValue(charId, out int plays) ? plays : 0) * q.RampPct * 100f:0}%)";
            if (q.HitRampPct > 0f)
                s += $" (지금 +{(equipHits.TryGetValue(charId, out int hits) ? hits : 0) * q.HitRampPct * 100f:0}%)";
            if (q.LeaderDamagePct > 0f)
                s += $" (지금 +{equipLeaderStacks * q.LeaderDamagePct * 100f:0}%)";
            if (q.LastStandPct > 0f && equipOnce.Contains(charId + "/stand")) s += " (이번 전투에 사용함)";
            if (q.LowHpHealPct > 0f && equipOnce.Contains(charId + "/shot")) s += " (이번 전투에 사용함)";
            return s;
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
