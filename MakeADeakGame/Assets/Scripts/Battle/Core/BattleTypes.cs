using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle
{
    /// <summary>전투 수치. 기획 문서 3-3, 3-4의 초안 값.</summary>
    public static class BattleConfig
    {
        public const int StartHand = 3;
        public const float StartCost = 3f;
        public const float CostRegen = 0.35f;        // 초당 자연 회복
        public const float CostSoftCap = 15f;        // 이 이상이면 자연 회복 감속
        public const float DrawInterval = 8f;        // 자연 드로우 간격
        public const float RosePassiveBonus = 0.30f; // 로제타 패시브: 자연 드로우 속도 · 자연 코스트 회복 속도 +30%
        public const int BaseHandLimit = 7;          // 자연 드로우에만 적용
        public const int AbsoluteHandCap = 15;       // 넘는 카드는 버린 패로
        public const float DiscardCommandCooldown = 30f;
        public const float EpiphanyChance = 0.10f;   // 전투 시작 시 아직 강화되지 않은 카드 종류마다
        public const float FlashChance = 0.20f;      // 전투 시작 시 덱의 카드 종류마다: 주인 캐릭터에게 아직 다 모으지 못한 카드가 있으면 발현 대기
        public const float DivineChance = 0.10f;    // 전투 시작 시 강화됐지만 초강화가 없는 카드 종류마다
        public const float StatusDuration = 5f;
        public const float WeakMultiplier = 1.5f;
        // ───────── 상태이상 상성 (2026-11-29, 기획 문서 3-6) ─────────
        public const float CorrodeDamageTaken = 1.2f;  // 부식: 받는 피해 +20%
        public const float CorrodeBurstPct = 0.03f;    // 부식 상태에서 소각으로 맞으면 최대 체력 3% 폭발 (올림) 후 부식 해제
        public const float TypeWeakMul = 1.3f;         // 적의 약점 피해 타입: 받는 피해 +30%
        public const float TypeResistMul = 0.7f;       // 적의 내성 피해 타입: 받는 피해 -30%
        public const float AllyStatusSeconds = 3f;     // 적이 아군에게 거는 상태이상 지속시간
        public const float CrackDamageTaken = 1.1f;  // 균열: 받는 피해 +10%
        public const float CrackWeakGaugeLoss = 0.2f; // 균열 상태에서 타격(약점)으로 맞을 때마다 행동 게이지 -20% (최대치 기준)
        public const int HammerFuelNeed = 60;        // 비스티 난망질: [연료]가 이만큼 있어야 사용 가능 (카드 · 리더 스킬 공통). 2026-11-20: 10 → 20, 11-21: 연료 얻는 양을 전부 3배로 하면서 20 → 60
        public const int CrackFuelGain = 12;         // 비스티 설상가상이 주는 [연료]. 오토가 "설상가상을 쓰면 난망질 조건이 차는 때"를 잴 때도 씀 (2026-11-21: 4 → 12)
        public const int FuelPerGraftAtEnd = 30;     // 비스티 접목광: 전투가 끝날 때 남은 [연료] 이만큼당 [접목] +1 (2026-11-21: 연료 3배에 맞춰 10 → 30)
        public const int EndGraftMax = 2;            // 위 보너스의 상한
        public const float WaveIntroSeconds = 1.8f;  // 웨이브가 여러 개인 전투: 웨이브가 시작되기 전 알림이 뜨는 시간 (이 동안 전투는 멈춤)
    }

    public enum CardColor { Red, Blue, Green, Yellow, Purple, Orange, Black } // 검정: 저주 카드 (2026-11-29). 색 효과 없음 // 주황: 나유시우스 [트리플] 전용 (2026-11-20). 저장 값이 바뀌지 않게 맨 뒤에 추가

    /// <summary>참격 / 소각 / 관통 / 타격</summary>
    public enum DamageType { None, Slash, Burn, Pierce, Blunt }

    /// <summary>감전 / 동결 / 부식 / 균열</summary>
    public enum Status { Shock, Freeze, Corrode, Crack }

    // 2026-12-05 사용자 요청: 초강화 "추가 드로우 (사용 시 1장 드로우)" 삭제. 저장값 4는 예전 추가 드로우 → 코스트 절감으로 읽음 (DivineSave.Read)
    public enum DivineKind { None, DiscardCost, CostCut, Power }

    public static class DivineSave
    {
        public static DivineKind Read(int saved) => saved >= 0 && saved <= (int)DivineKind.Power ? (DivineKind)saved : DivineKind.CostCut;
    }

    public enum Zone { Deck, Hand, Discard, Exhausted, Limbo }

    public enum DrawSource { Natural, Ability, DeckPick, DiscardPick, Generated }

    public enum BattleResult { None, Victory, Defeat }

    /// <summary>
    /// 아군 모두에게 걸리는 지속 효과 (2026-11-24, 스필디 패시브 기간 갱신 · 리더 스킬 효과 확장의 대상).
    /// 오버클럭(로제타) · 불사 연결(이소카) · 완전 수복의 지속 회복(이소카) · 내실 강화 · 잔향 산란 · 임계 가압(스필디)
    /// </summary>
    // 2026-12-05 기본덱 개편: 기관 최신화(로제타) · 방호 강화(마리엔)도 시간제 지속 효과가 됨 (저장 값이 바뀌지 않게 맨 뒤에 추가)
    public enum PartyBuff { Overclock, Link, FullRepair, Inner, Echo, Critical, EngineUpdate, Guard, Heat, Prep } // Heat · Prep = 마리엔 열 차단 · 처치 준비 (2026-12-09 숙련도)

    public class CardDef
    {
        public string Id;
        public string Name;
        public string Owner;            // 캐릭터 id
        public CardColor Color;
        public int Cost;
        /// <summary>강화 후의 코스트 (-1이면 강화 전과 같음). 예: 로제타 압력 조절은 강화되면 0</summary>
        public int CostEpiphany = -1;
        /// <summary>초강화에서 고를 수 있는 선택지가 이것 하나뿐인 카드 (None이면 4종 모두). 예: 로제타 밸브 개방은 코스트 절감만</summary>
        public DivineKind ForcedDivine = DivineKind.None;
        public int Copies = 1;
        public DamageType DamageType;
        /// <summary>고정 피해 (2026-11-29): 적의 받는 피해 감소(최종 보스 아멜칸토)를 무시. 피해 타입(약점) · 균열 등 다른 배율은 그대로</summary>
        public bool FixedDamage;
        public bool IsLeaderCard;       // 리더로 지정되면 리더 스킬이 되는 카드 (강화 없음)
        public bool IsDerivative;       // 파생 카드
        public bool ExhaustOnPlay;      // 손에서 사용하면 소멸
        /// <summary>저주 카드 (2026-11-29). 주인 없음 · 강화 없음 · 복제 불가. 효과는 Battle의 저주 처리 참고</summary>
        public bool IsCurse;
        /// <summary>공용 카드 (2026-11-29). 상점 · 이벤트에서 얻고 붙일 전투원을 고름. 강화 없음</summary>
        public bool IsCommon;
        /// <summary>고철 더미 (2막 적이 손패에 넣음, 2026-11-29). 낼 수 없고 시간이 지나거나 버려지면 사라짐</summary>
        public bool IsJunk;
        public string Desc;
        public string DescEpiphany;

        public Action<Battle, CardInstance> OnPlay;
        public Action<Battle, CardInstance> OnDiscard;       // 버려질 때
        public Action<Battle, CardInstance> OnReturnToDeck;  // 손패에서 덱으로 돌아갈 때
        public Func<Battle, CardInstance, int> HandLimitBonus; // 손에 있는 동안
        /// <summary>뽑힐 때 발동 (마리엔 구급 캡슐). 이 효과가 있는 카드는 손에 들어오지 않고 바로 발동한 뒤 소멸하고, 대신 1장 드로우</summary>
        public Action<Battle, CardInstance> OnDrawn;
        /// <summary>
        /// 뽑히면 바로 발동하는 카드(OnDrawn)가 소멸한 뒤 대신 뽑는 장수 (2026-12-05). 구급 캡슐 · 밀도 증가 · 색 진공관 = 1.
        /// 최신 기관 = 0 (로제타 패시브 [자동 급수]의 1장 드로우가 그 자리를 채움)
        /// </summary>
        public int DrawnDraws = 1;
        /// <summary>손에 있는 동안 아군이 코스트를 쓸 때마다 이 카드의 코스트 -1 (콜스틴 대량 발주)</summary>
        public bool DiscountOnCostSpent;
        /// <summary>사용 조건 (없으면 항상 가능). 손패 카드일 때도, 리더 스킬일 때도 적용</summary>
        public Func<Battle, bool> CanUse;
        /// <summary>사용 조건을 못 채웠을 때 화면에 보여 줄 진행 상황 (예: "연료 9/60")</summary>
        public Func<Battle, string> UseHint;

        public bool CanEpiphany => !IsLeaderCard && !IsDerivative && !IsCurse && !IsCommon && !IsJunk;

        // ───────── [복사본] (콜스틴 대량 발주 10단계 복제 발주, 2026-12-27) ─────────
        /// <summary>[복사본]이면 원래 카드. 그림 · 효과 · 코스트 · 강화는 원래 카드와 같고, 콜스틴의 파생 카드로 취급 (원래 주인의 특성은 받지 않음)</summary>
        public CardDef CopyOf { get; private set; }
        public bool IsCopy => CopyOf != null;
        /// <summary>복사할 수 있는 카드: 필살기 · 콜스틴 카드 · 파생 카드 · 저주 · 고철은 안 됨</summary>
        public bool CanCopy => !IsLeaderCard && !IsDerivative && !IsCurse && !IsJunk && Owner != CardLibrary.Cols;
        CardDef copy;

        /// <summary>이 카드의 [복사본] 정의 (한 번 만들어 계속 씀)</summary>
        public CardDef Copy()
        {
            if (copy != null) return copy;
            copy = (CardDef)MemberwiseClone();
            copy.CopyOf = this;
            copy.IsDerivative = true;
            copy.ExhaustOnPlay = true;
            return copy;
        }
    }

    public class CardInstance
    {
        public int Uid;
        public CardDef Def;
        public Zone Zone;
        public int HandCostMod;         // 손에 있는 동안만 유지되는 코스트 증감
        /// <summary>손을 떠나 덱으로 갔다 와도 유지되는 코스트 증감. 쓰면 지움 (콜스틴 [복사본] · 신호 교신 강화 30단계)</summary>
        public int CarryCostMod;
        /// <summary>[복사본]을 쓸 때 효과를 처리하는 횟수 (콜스틴의 카드 효과로 뽑았으면 패시브 10단계 2 · 25단계 3)</summary>
        public int DerivTimes = 1;
        /// <summary>이중 회선으로 직송된 진공관: 무작위 다른 색의 효과도 냄 (신호 교신 강화 20단계)</summary>
        public bool DualLine;
        /// <summary>손에서 쓴 뒤 갈 곳. CardPlayed 이벤트 직전에 정해짐 (버린 패 · 소멸 · 뽑을 패 · 손패)</summary>
        public Zone AfterPlay = Zone.Discard;
        /// <summary>로제타 압력 조절로 0코스트가 됨 (30단계: 이 카드를 쓰면 코스트 회복). 손에 들어올 때 지움</summary>
        public float TuneRefund;
        /// <summary>마리엔 응급 준비 30단계로 넣은 캡슐: 발동한 뒤 소멸하지 않고 뽑을 패 맨 아래로 돌아가는 남은 횟수</summary>
        public int ReturnsLeft;
        /// <summary>돌아갈 때 보호막이 가장 적은 아군에게 주는 보호막 (강화된 응급 준비 30단계)</summary>
        public int ReturnShield;
        /// <summary>카스틸 약점 저격 되돌이(15단계)로 손에 돌아온 카드: 손에 있는 동안 감전 없음 (강화 후는 피해 2배). 손에 들어올 때 지움</summary>
        public bool ReturnedShot;
        /// <summary>로제타 [최신 기관] 20단계 순환으로 한 번 덱에 돌아감 (다시 돌아가지 않음)</summary>
        public bool EngineReturned;
        public float JunkLeft;          // 고철 더미: 손에서 사라질 때까지 남은 시간
        /// <summary>이 카드로 합쳐진 카드들 (이소카 완전 수복 = 연쇄 수복 5장). 합쳐진 동안 그 카드들은 어느 더미에도 없음</summary>
        public List<CardInstance> Fused;

        public override string ToString() => $"{Def.Name}#{Uid}";
    }

    /// <summary>보라 진공관 1장의 중첩: On에 남은 상태이상이 다 풀리면 사라짐 (Battle.RemoveStatus)</summary>
    public class TubeMark
    {
        public List<Status> On;
        public float Pct;
        /// <summary>On의 약점을 찌른 피해면 더해지는 몫 (30단계)</summary>
        public float WeakPct;
    }

    public class EpiphanyState
    {
        public bool Epiphany;
        public DivineKind Divine;
    }

    /// <summary>
    /// 여정(로그라이크 런) 동안 유지되는 상태. 전투가 바뀌어도 그대로 이어짐.
    /// 강화 결과, 나유시우스 패시브의 리사이클 누적이 여기에 저장됨.
    /// </summary>
    public class RunState
    {
        public readonly List<CharacterDef> Party;
        /// <summary>리더 전투원 id. 리더가 파티에서 제외되면 플레이어가 다른 전투원을 골라 새 리더로 지정하고, 이후에도 그대로 유지</summary>
        public string LeaderId;
        /// <summary>이 여정을 시작한 저장 파티 번호 (0부터). 파티마다 오토가 따로 저장됨. -1 = 저장 파티 없음 (시뮬레이션 등)</summary>
        public int PartySlot = -1;
        public readonly Dictionary<string, EpiphanyState> Epiphanies = new Dictionary<string, EpiphanyState>();
        public int RecycleProgress;
        public int RecycleNeed = 3;
        public int RecycleBonus;
        /// <summary>비스티의 [접목]. 여정 동안 유지되고, 난망질로 타격한 대상 1명당 +1</summary>
        public int Graft;
        public int BattlesWon;
        /// <summary>튜토리얼 (2026-11-29): 메인 메뉴의 [튜토리얼]로 시작한 여정이면 그 튜토리얼 id (View.Tutorials). 끝나면 세이브 데이터 없이 메인 메뉴로</summary>
        public string TutorialId;
        public bool IsTutorial => TutorialId != null;
        /// <summary>정해진 적 구성 (튜토리얼). null이면 지도 · 여정 순서대로</summary>
        public Encounter FixedEncounter;
        /// <summary>세이브 데이터 도전 스테이지 (2026-11-30). null이면 보통 여정</summary>
        public ChallengeRun Challenge;

        /// <summary>
        /// 세이브 데이터로 도전 스테이지 파티를 만듦 (2026-11-30). 세이브마다 그 전투원의 카드 장수 · 강화 · 초강화 · 장비 · 공용 카드를 그대로 가져옴.
        /// 리더는 첫 세이브의 전투원. 세이브 데이터 자체는 바뀌지 않음 (끝날 때 저장 · 영혼석 정산도 하지 않음).
        /// 2026-12-01: 스테이지 하나 = 전투 하나. 스테이지마다 이 함수로 파티를 새로 만듦 (체력 · 누적 수치가 이어지지 않음). stage는 0부터
        /// </summary>
        public static RunState FromSaves(IList<CharSave> saves, int stage)
        {
            var run = FromSaveList(saves);
            run.Challenge = new ChallengeRun
            {
                Stage = Math.Max(0, Math.Min(ChallengeRun.StageCount - 1, stage)),
                Saves = saves.ToList(),
            };
            return run;
        }

        /// <summary>스토리 모드 (2026-12-02). null이면 스토리가 아님</summary>
        public StoryRun Story;

        /// <summary>
        /// 세이브 목록 그대로 파티를 만듦 (도전 스테이지 · 스토리 모드가 같이 씀). 첫 세이브의 전투원이 리더.
        /// 세이브 데이터는 바뀌지 않고, 끝날 때 저장 · 영혼석 정산도 하지 않음
        /// </summary>
        public static RunState FromSaveList(IList<CharSave> saves)
        {
            var run = FromIds(saves.Select(s => s.charId), saves.Count > 0 ? saves[0].charId : null);
            run.Owned = new Dictionary<string, int>();
            foreach (var s in saves)
            {
                var ch = run.Party.Find(c => c.Id == s.charId);
                if (ch == null) continue;
                foreach (var card in s.cards) run.Owned[card.id] = card.count;
                foreach (var e in s.epiphanies)
                {
                    var def = ch.Card(e.id);
                    if (def == null) continue;
                    var st = run.EpiState(def);
                    st.Epiphany = e.epiphany;
                    st.Divine = DivineSave.Read(e.divine);
                }
                foreach (var id in s.equips)
                {
                    var eq = Equipment.Get(id);
                    if (eq != null) run.Equip(ch, eq);
                }
                foreach (var id in s.commons) run.AddCommonCard(id, ch.Id);
            }
            run.SaveSettled = true; // 도전 · 스토리는 세이브를 새로 만들지 않음
            return run;
        }
        /// <summary>이번 여정에서 끝난 전투들의 기여도 합계</summary>
        public readonly Contribution RunStats = new Contribution();

        /// <summary>전투원 id → 남은 체력. 전투가 끝날 때 저장하고 다음 전투를 이 체력으로 시작 (없으면 최대 체력).
        /// 보호막은 이어지지 않음. 0이면 파티에서 제외 (다음 전투에 나오지 않고 카드도 덱에 들어가지 않음)</summary>
        public readonly Dictionary<string, int> AllyHp = new Dictionary<string, int>();
        /// <summary>마리엔 방열 커튼 30단계: 앞 전투에서 남아 다음 전투로 이어지는 커튼 보호막 (전투원 id → 양)</summary>
        public readonly Dictionary<string, int> CarriedShield = new Dictionary<string, int>();
        /// <summary>이어지는 보호막이 강화된 커튼에서 나옴 (다음 전투 시작 때 치유증폭을 한 번 더 받음)</summary>
        public bool CarriedShieldAmp;

        public const float ReviveHpRatio = 0.10f;

        // ───────── 여정 지도 · 톱니 · 장비 (2026-11-21) ─────────
        /// <summary>갈림길 지도. null이면 지도 없는 여정 (전투 프로토타입, 시뮬레이션의 고정 5전)</summary>
        public JourneyMap Map;
        /// <summary>이 여정의 난이도 1~20 (2026-12-08). 지도가 없는 여정(프로토타입 · 도전 · 스토리 · 튜토리얼 전투)은 1</summary>
        public int Difficulty => Map != null ? Map.Difficulty : JourneyDifficulty.Min;
        /// <summary>여정 재화. 전투 승리 · 이벤트 · 장비 추출로 얻고 정비소와 이벤트에서 씀</summary>
        public int Cogs;
        /// <summary>바로 앞 전투에서 얻은 톱니 (결과 화면 표시용)</summary>
        public int LastCogsGained;
        /// <summary>얻었지만 아직 누구에게 줄지 정하지 않은 장비. 지도 화면이 장비 화면을 띄워 장착하거나 추출</summary>
        public EquipDef PendingLoot;
        /// <summary>전투원 id → 장착한 장비 (최대 Equipment.Slots개, 부위 구분 없음)</summary>
        public readonly Dictionary<string, List<EquipDef>> Equips = new Dictionary<string, List<EquipDef>>();
        static readonly List<EquipDef> NoEquips = new List<EquipDef>();

        public bool HasEquips => Equips.Count > 0;

        /// <summary>장비 id → 여정 동안 쌓인 횟수 (사냥 기록계: 그 장비를 낀 채로 이긴 전투 수)</summary>
        public readonly Dictionary<string, int> EquipCharges = new Dictionary<string, int>();

        public int EquipCharge(string equipId) => equipId != null && EquipCharges.TryGetValue(equipId, out var n) ? n : 0;

        /// <summary>화면에 보여 줄 장비 한 줄: 체력 + 효과 + (여정 동안 쌓이는 장비면) 지금 수치. brief면 짧은 설명 (좁은 칸용)</summary>
        public string EquipText(EquipDef e, bool brief = false)
        {
            string s = (e.Hp > 0 ? $"체력 +{e.Hp} · " : "") + (brief && !string.IsNullOrEmpty(e.Short) ? e.Short : e.Desc);
            if (e.WinDamagePct > 0f)
                s += $" (지금 +{EquipCharge(e.Id) * e.WinDamagePct * 100f:0}%)";
            return s;
        }

        public List<EquipDef> EquipsOf(string charId) =>
            charId != null && Equips.TryGetValue(charId, out var list) ? list : NoEquips;

        /// <summary>그 전투원이 낀 장비의 수치 합계</summary>
        public float EquipSum(string charId, Func<EquipDef, float> f)
        {
            if (Equips.Count == 0 || charId == null || !Equips.TryGetValue(charId, out var list)) return 0f;
            float sum = 0f;
            for (int i = 0; i < list.Count; i++) sum += f(list[i]);
            return sum;
        }

        /// <summary>장비 체력을 더한 최대 체력</summary>
        public int MaxHpOf(CharacterDef ch) => BaseMaxHpOf(ch) + (int)EquipSum(ch.Id, e => e.Hp);
        /// <summary>숙련도 단계를 반영한 기본 최대 체력 (장비 제외). 5단계 = 카드에 적힌 체력</summary>
        public int BaseMaxHpOf(CharacterDef ch) => (int)Math.Round(ch.MaxHp * Proficiency.HpMul(LevelOf(ch.Id)));

        /// <summary>
        /// 장비 장착. slot이 -1이면 빈 칸에, 0 이상이면 그 칸의 장비와 교체하고 빼낸 장비를 돌려줌 (없으면 null).
        /// 체력 장비는 지금 체력도 같이 올려 줌 (제외된 전투원은 그대로 0)
        /// </summary>
        public EquipDef Equip(CharacterDef ch, EquipDef def, int slot = -1)
        {
            if (ch == null || def == null || !Party.Contains(ch)) return null;
            if (!Equips.TryGetValue(ch.Id, out var list)) Equips[ch.Id] = list = new List<EquipDef>();
            bool excluded = IsExcluded(ch);
            int hpBefore = StartHp(ch);
            EquipDef removed = null;
            if (slot >= 0 && slot < list.Count) { removed = list[slot]; list[slot] = def; }
            else if (list.Count < Equipment.Slots) list.Add(def);
            else { removed = list[0]; list[0] = def; }
            // 빼낸 장비는 추출되므로 여정 동안 쌓인 수치도 사라짐 (같은 장비를 다른 전투원이 아직 끼고 있으면 그대로)
            if (removed != null && removed != def && !Equips.Values.Any(l => l.Contains(removed))) EquipCharges.Remove(removed.Id);
            if (!excluded)
            {
                int hp = hpBefore + def.Hp - (removed != null ? removed.Hp : 0);
                AllyHp[ch.Id] = Math.Max(1, Math.Min(hp, MaxHpOf(ch)));
            }
            return removed;
        }

        /// <summary>참전 중인 전투원 모두 최대 체력의 pct만큼(올림) 회복. 실제로 오른 체력 합계를 돌려줌</summary>
        public int HealActive(float pct)
        {
            int total = 0;
            foreach (var ch in ActiveParty())
            {
                int max = MaxHpOf(ch), hp = StartHp(ch);
                int after = Math.Min(max, hp + (int)Math.Ceiling(max * pct));
                AllyHp[ch.Id] = after;
                total += after - hp;
            }
            return total;
        }

        /// <summary>참전 중인 전투원 모두 지금 체력의 pct만큼(내림) 잃음. 1 아래로는 내려가지 않음. 잃은 체력 합계를 돌려줌</summary>
        public int DamageActive(float pct)
        {
            int total = 0;
            foreach (var ch in ActiveParty())
            {
                int hp = StartHp(ch);
                int after = Math.Max(1, hp - (int)Math.Floor(hp * pct));
                AllyHp[ch.Id] = after;
                total += hp - after;
            }
            return total;
        }

        public CharacterDef OwnerOf(CardDef d) => Party.Find(ch => ch.Id == d.Owner) ?? Party[0];

        /// <summary>이벤트로 카드 1장 얻기 (발현과 같은 규칙: 원래 장수까지만). 정식 여정에서만</summary>
        public bool CollectCard(CardDef d)
        {
            if (Owned == null || d == null || IsComplete(d)) return false;
            Owned[d.Id] = OwnedCount(d) + 1;
            return true;
        }

        // ───────── 카드 제거 · 복제 (2026-11-29, 상점) ─────────
        /// <summary>여정 동안 카드를 복제할 수 있는 최대 횟수 (상점 · 이벤트 · 보스 보상 등 어디서 하든 합쳐서)</summary>
        public const int MaxDuplicates = 3;
        /// <summary>이번 여정에서 복제한 횟수</summary>
        public int DuplicatesUsed;
        /// <summary>여정 끝 세이브 정산(저장 / 영혼석)을 이미 함. 한 여정은 한 번만 정산 (2026-11-30: 선택 창이 두 번 처리되어 영혼석으로 바꾼 전투원이 저장까지 된 버그)</summary>
        public bool SaveSettled;
        public int DuplicatesLeft => Math.Max(0, MaxDuplicates - DuplicatesUsed);
        /// <summary>상점에서 카드를 제거한 횟수 (다음 제거 가격 = 이 값 × 15 톱니)</summary>
        public int ShopRemovals;
        /// <summary>상점의 카드 복제 상품이 이번 여정에서 이미 한 번 진열됨 (여정당 한 번만 등장)</summary>
        public bool DuplicateOfferSeen;

        /// <summary>여정 덱에 1장 이상 들어 있는 카드 (참전 중인 전투원만, 파생 · 리더 카드 제외)</summary>
        public List<CardDef> DeckCards()
        {
            var list = new List<CardDef>();
            if (Owned == null) return list;
            foreach (var ch in ActiveParty())
                foreach (var d in ch.Cards)
                    if (InCardPool(ch, d) && OwnedCount(d) > 0) list.Add(d);
            if (CurseCount > 0) list.Add(CardLibrary.Curse);
            return list;
        }

        // ───────── 저주 (2026-11-29) ─────────
        /// <summary>여정 덱에 든 저주 카드 장수 (Owned에 CardLibrary.CurseId로 저장)</summary>
        public int CurseCount => Owned == null ? 0 : OwnedCount(CardLibrary.Curse);

        public void AddCurse(int count = 1)
        {
            if (Owned == null || count <= 0) return;
            Owned[CardLibrary.CurseId] = CurseCount + count;
        }

        /// <summary>
        /// 이벤트 · 상점에서 받은 초강화 (강화도 함께 받음). 초강화 종류는 다음 전투가 시작될 때 고름 (전투의 초강화 선택 창을 그대로 씀)
        /// </summary>
        public readonly List<CardDef> PendingDivine = new List<CardDef>();

        /// <summary>초강화를 받을 수 있는 카드: 다 모았고 아직 초강화되지 않은 것 (강화는 안 됐어도 됨: 함께 받음)</summary>
        public List<CardDef> DivineCandidates()
        {
            var list = new List<CardDef>();
            foreach (var ch in Party)
                foreach (var def in ch.Cards)
                    if (def.CanEpiphany && IsComplete(def) && EpiState(def).Divine == DivineKind.None && !PendingDivine.Contains(def)) list.Add(def);
            return list;
        }

        /// <summary>강화 + 초강화 (초강화 종류는 다음 전투 시작 때 선택)</summary>
        public bool GrantDivine(CardDef def)
        {
            if (def == null || !DivineCandidates().Contains(def)) return false;
            EpiState(def).Epiphany = true;
            PendingDivine.Add(def);
            return true;
        }

        // ───────── 장비 여러 개 (2026-11-29, 수상한 거래) ─────────
        /// <summary>PendingLoot 다음에 정리할 장비. PendingLoot를 정리하면 PromoteLoot로 하나씩 올라옴</summary>
        public readonly List<EquipDef> LootQueue = new List<EquipDef>();

        /// <summary>여정 덱에 든 공용 카드 (2026-11-29). 붙인 전투원이 참전 중일 때만 덱에 들어감</summary>
        public readonly List<CommonCardEntry> CommonCards = new List<CommonCardEntry>();

        /// <summary>1막 보스를 잡은 뒤 다음 막으로: 참전 중인 전투원 체력 15% 회복 후 새 지도 (2026-11-29)</summary>
        public const float ActHealPct = 0.15f;

        public bool AdvanceAct(int seed)
        {
            if (Map == null || !Map.ActCleared) return false;
            HealActive(ActHealPct);
            Map = JourneyMap.Generate(seed, Map.Act + 1, Map.Difficulty); // 난이도는 다음 막으로 이어짐
            return true;
        }

        public void AddCommonCard(string id, string ownerId)
        {
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(ownerId)) return;
            CommonCards.Add(new CommonCardEntry { Id = id, Owner = ownerId });
        }

        /// <summary>이번 여정에서 한 번이라도 얻은 장비 id (장착 · 추출 · 교체로 빼낸 것 모두). 44종을 다 얻기 전에는 다시 나오지 않음 (2026-11-29)</summary>
        public readonly HashSet<string> EquipSeen = new HashSet<string>();

        /// <summary>지금 들고 있거나 정리 대기 중인 장비 id</summary>
        public HashSet<string> EquipHeld()
        {
            var held = new HashSet<string>(Equips.Values.SelectMany(l => l).Select(e => e.Id));
            if (PendingLoot != null) held.Add(PendingLoot.Id);
            foreach (var e in LootQueue) held.Add(e.Id);
            return held;
        }

        /// <summary>새로 나올 수 있는 장비: 얻은 적 없는 것 → 다 얻었으면 지금 들고 있지 않은 것 → 그것도 없으면 전부</summary>
        public List<EquipDef> FreshEquipPool()
        {
            var held = EquipHeld();
            var pool = Equipment.All.Where(e => !held.Contains(e.Id) && !EquipSeen.Contains(e.Id)).ToList();
            if (pool.Count == 0) pool = Equipment.All.Where(e => !held.Contains(e.Id)).ToList();
            if (pool.Count == 0) pool = Equipment.All.ToList();
            return pool;
        }

        /// <summary>PendingLoot가 비었으면 대기 중인 장비를 올림. 올라온 게 있으면 true</summary>
        public bool PromoteLoot()
        {
            if (PendingLoot != null) return true;
            if (LootQueue.Count == 0) return false;
            PendingLoot = LootQueue[0];
            LootQueue.RemoveAt(0);
            return true;
        }

        /// <summary>참전 중인 전투원 모두 최대 체력의 pct만큼 잃음 (쓰러지지 않음). 잃은 합계</summary>
        public int DamageActiveMax(float pct)
        {
            int total = 0;
            foreach (var ch in ActiveParty())
            {
                int hp = StartHp(ch);
                int after = Math.Max(1, hp - (int)Math.Ceiling(MaxHpOf(ch) * pct));
                AllyHp[ch.Id] = after;
                total += hp - after;
            }
            return total;
        }

        /// <summary>여정 덱에서 카드 1장을 뺌. 제한 없음 (0장까지). 이미 받은 강화는 그대로</summary>
        public bool RemoveCard(CardDef d)
        {
            if (Owned == null || d == null || OwnedCount(d) <= 0) return false;
            Owned[d.Id] = OwnedCount(d) - 1;
            return true;
        }

        /// <summary>복제할 수 있는 카드: 덱에 있는 카드 중 필살기(리더 카드)가 아닌 것. 원래 장수를 넘겨도 됨</summary>
        public bool CanDuplicate(CardDef d) => Owned != null && d != null && DuplicatesLeft > 0 && !d.IsLeaderCard && !d.IsDerivative && !d.IsCurse && OwnedCount(d) > 0;

        public List<CardDef> DuplicateCandidates() => DuplicatesLeft > 0 ? DeckCards().FindAll(CanDuplicate) : new List<CardDef>();

        /// <summary>카드 1장 복제 (원래 장수를 넘길 수 있음). 여정당 MaxDuplicates번까지</summary>
        public bool DuplicateCard(CardDef d)
        {
            if (!CanDuplicate(d)) return false;
            Owned[d.Id] = OwnedCount(d) + 1;
            DuplicatesUsed++;
            return true;
        }

        public int StartHp(CharacterDef ch)
        {
            int max = MaxHpOf(ch);
            return AllyHp.TryGetValue(ch.Id, out var hp) ? Math.Max(0, Math.Min(hp, max)) : max;
        }

        /// <summary>전투 불능으로 끝나 파티에서 제외된 전투원</summary>
        public bool IsExcluded(CharacterDef ch) => StartHp(ch) <= 0;

        /// <summary>다음 전투에 나가는 전투원</summary>
        public List<CharacterDef> ActiveParty() => Party.FindAll(ch => !IsExcluded(ch));

        public List<CharacterDef> ExcludedParty() => Party.FindAll(IsExcluded);

        /// <summary>회복 이벤트: 제외된 전투원을 최대 체력 10%(올림)로 부활시켜 파티에 복귀</summary>
        public bool Revive(CharacterDef ch)
        {
            if (ch == null || !IsExcluded(ch)) return false;
            AllyHp[ch.Id] = Math.Max(1, (int)Math.Ceiling(MaxHpOf(ch) * ReviveHpRatio));
            return true;
        }

        /// <summary>리더가 제외돼 다음 전투 전에 새 리더를 골라야 함</summary>
        public bool NeedsNewLeader => IsExcluded(Leader) && ActiveParty().Count > 0;

        public bool SetLeader(CharacterDef ch)
        {
            if (ch == null || IsExcluded(ch) || !Party.Contains(ch)) return false;
            LeaderId = ch.Id;
            return true;
        }

        /// <summary>
        /// 여정 덱: 카드 id → 모은 장수. 여정은 기본 카드(장수대로) + 고른 카드 1장으로 시작하고, 발현으로 1장씩 모음.
        /// null이면 전투 프로토타입 (모든 카드를 원래 장수대로 들고 시작, 모두 다 모은 것으로 취급)
        /// </summary>
        public Dictionary<string, int> Owned;
        public bool IsPrototype => Owned == null;

        public int OwnedCount(CardDef d)
        {
            if (Owned == null) return d.Copies;
            return Owned.TryGetValue(d.Id, out var n) ? n : 0;
        }

        /// <summary>원래 장수를 다 모은 카드. 다 모은 카드만 강화를 받을 수 있음</summary>
        public bool IsComplete(CardDef d) => OwnedCount(d) >= d.Copies;

        /// <summary>여정 덱에 들어갈 수 있는 카드 (파생 카드, 리더의 리더 카드 제외)</summary>
        public bool InCardPool(CharacterDef ch, CardDef d) => !d.IsDerivative && !(ch.Id == LeaderId && d.IsLeaderCard);

        /// <summary>그 전투원의 카드 중 아직 다 모으지 못한 것 (발현 보상 후보)</summary>
        public List<CardDef> IncompleteCards(string ownerId)
        {
            var ch = Party.Find(c => c.Id == ownerId);
            var list = new List<CardDef>();
            if (ch == null || Owned == null) return list;
            foreach (var d in ch.Cards)
                if (InCardPool(ch, d) && !IsComplete(d)) list.Add(d);
            return list;
        }

        /// <summary>정식 여정: 기본 카드(원래 장수대로) + 전투원마다 고른 카드 1장</summary>
        public static RunState NewJourney(IList<string> memberIds, string leaderId, IDictionary<string, string> picks, int partySlot = -1)
        {
            var run = FromIds(memberIds, leaderId, partySlot);
            run.Owned = new Dictionary<string, int>();
            foreach (var ch in run.Party)
            {
                var basic = ch.Card(ch.BasicCardId);
                if (basic != null) run.Owned[basic.Id] = basic.Copies;
                if (picks != null && picks.TryGetValue(ch.Id, out var pickId))
                {
                    var pick = ch.Card(pickId);
                    if (pick != null && run.InCardPool(ch, pick) && pick.Id != ch.BasicCardId) run.Owned[pick.Id] = 1;
                }
            }
            return run;
        }

        public RunState(List<CharacterDef> party, string leaderId = null)
        {
            Party = party;
            LeaderId = leaderId ?? (party.Count > 0 ? party[0].Id : null);
            if (LevelSource != null) // 숙련도 단계는 여정을 만들 때 한 번 읽어 둠 (여정 중에는 바뀌지 않음)
                foreach (var ch in party) Levels[ch.Id] = Proficiency.Clamp(LevelSource(ch.Id));
        }

        // ───────── 숙련도 단계 (2026-12-09) ─────────
        /// <summary>전투원 id → 실효 숙련도 단계. 게임에서는 ProficiencyStore가 채움. null이면(시뮬레이션 · 에디터) 모두 Proficiency.BaseLevel</summary>
        public static Func<string, int> LevelSource;
        /// <summary>이 여정의 전투원 단계. 없는 전투원은 Proficiency.BaseLevel (= 지금 게임 수치)</summary>
        public readonly Dictionary<string, int> Levels = new Dictionary<string, int>();
        public int LevelOf(string charId) => charId != null && Levels.TryGetValue(charId, out var lv) ? lv : Proficiency.BaseLevel;
        /// <summary>모두 같은 단계로 (렌탈덱 · 튜토리얼은 기준 단계로 싸움)</summary>
        public void UseFixedLevels(int level = Proficiency.BaseLevel)
        {
            Levels.Clear();
            foreach (var ch in Party) Levels[ch.Id] = Proficiency.Clamp(level);
        }
        /// <summary>이 여정의 숙련도를 이미 받음 (두 번 받지 않게)</summary>
        public bool ProficiencySettled;
        /// <summary>이 여정 · 스테이지에서 받은 숙련도 (결과 화면 표시용)</summary>
        public List<ProficiencyGain> ProficiencyGains;

        public CharacterDef Leader => Party.Find(ch => ch.Id == LeaderId) ?? (Party.Count > 0 ? Party[0] : null);

        /// <summary>기본덱 (콜스틴 리더 · 마리엔 · 로제타 · 카스틸)</summary>
        public static RunState NewPrototypeRun() => new RunState(CardLibrary.PrototypeParty(), CardLibrary.DefaultLeaderId);

        /// <summary>캐릭터 id 목록으로 새 여정</summary>
        public static RunState FromIds(IEnumerable<string> memberIds, string leaderId, int partySlot = -1)
        {
            var party = new List<CharacterDef>();
            foreach (var id in memberIds)
            {
                var ch = CardLibrary.Character(id);
                if (ch != null) party.Add(ch);
            }
            return new RunState(party, leaderId) { PartySlot = partySlot };
        }

        public EpiphanyState EpiState(CardDef def)
        {
            if (!Epiphanies.TryGetValue(def.Id, out var s))
            {
                s = new EpiphanyState();
                Epiphanies[def.Id] = s;
            }
            return s;
        }

        /// <summary>강화를 받을 수 있는 카드 (다 모았고 아직 강화되지 않은 것). ownerId를 주면 그 전투원 카드만</summary>
        public List<CardDef> EpiphanyCandidates(string ownerId = null)
        {
            var list = new List<CardDef>();
            foreach (var ch in Party)
            {
                if (ownerId != null && ch.Id != ownerId) continue;
                foreach (var def in ch.Cards)
                    if (def.CanEpiphany && IsComplete(def) && !EpiState(def).Epiphany) list.Add(def);
            }
            return list;
        }

        // ───────── 이벤트 보상 ─────────
        /// <summary>선택형 카드 강화</summary>
        public bool GrantCardEpiphany(CardDef def)
        {
            if (def == null || !def.CanEpiphany) return false;
            var st = EpiState(def);
            if (st.Epiphany) return false;
            st.Epiphany = true;
            return true;
        }

        /// <summary>무작위 카드 강화</summary>
        public CardDef GrantRandomCardEpiphany(Random rng)
        {
            var list = EpiphanyCandidates();
            if (list.Count == 0) return null;
            var def = list[rng.Next(list.Count)];
            GrantCardEpiphany(def);
            return def;
        }

        /// <summary>전투원 강화: 그 전투원의 아직 강화되지 않은 카드 중 하나가 강화.
        /// ownerId가 null이면 전투원도 무작위</summary>
        public CardDef GrantCombatantEpiphany(string ownerId, Random rng)
        {
            if (ownerId == null)
            {
                var owners = Party.FindAll(ch => EpiphanyCandidates(ch.Id).Count > 0);
                if (owners.Count == 0) return null;
                ownerId = owners[rng.Next(owners.Count)].Id;
            }
            var list = EpiphanyCandidates(ownerId);
            if (list.Count == 0) return null;
            var def = list[rng.Next(list.Count)];
            GrantCardEpiphany(def);
            return def;
        }
    }

    public class CharacterDef
    {
        public string Id;
        public string Name;
        public string Title;
        public string Quote;
        public uint Rgb;
        public int MaxHp;
        public string PassiveName;
        public string PassiveDesc;
        public List<CardDef> Cards = new List<CardDef>();
        public CardDef LeaderCard;
        public float LeaderCooldown;         // 리더 스킬 기본 대기시간
        public float LeaderReducePerDraw;    // 능력 드로우 1장당 단축 (나유시우스 · 콜스틴)
        public float LeaderReducePerCardPlayed;  // 카드 1장 사용당 단축 (로제타)
        public float LeaderReducePerDerivativeExhaust; // 파생 카드가 소멸할 때마다 단축 (마리엔)
        public float LeaderReducePerOvercharge;  // [탄약 응집] 1스택당 단축 (카스틸)
        public float LeaderReducePerAllyHit; // 아군이 공격받을 때마다 단축, 광역이면 맞은 아군 1명당 (이소카)
        public float LeaderReducePerAllyRestore; // 아군이 회복하거나 보호막을 얻을 때마다 단축, 1명당 (루시프)
        public float LeaderReducePerPartyBuff;   // 아군 모두에게 걸리는 지속 효과를 얻거나 지속시간이 갱신될 때마다 단축, 효과 1개당 (스필디)
        public string LeaderConditionDesc;
        /// <summary>기본 카드: 여정을 시작할 때 원래 장수대로 들고 감</summary>
        public string BasicCardId;
        /// <summary>시작 카드를 아직 고르지 않았을 때의 기본 선택 (비어 있거나 고를 수 없으면 첫 후보).
        /// 비스티처럼 필살기가 유일한 공격 수단인 전투원은 필살기를 기본으로</summary>
        public string DefaultPickId;
        /// <summary>이 전투원의 카드가 만들어 내는 파생 카드 (화면 표시 · 오토 규칙 대상용). 나유시우스의 색별 파생 카드는 CardLibrary.AllDerivatives()</summary>
        public readonly List<CardDef> Derivatives = new List<CardDef>();

        public CardDef Card(string id) => Cards.Find(d => d.Id == id);
    }

    /// <summary>지속 회복 (이소카 연쇄 수복). 1초마다 최대 체력의 Pct만큼(올림) 회복, 여러 개가 중첩됨</summary>
    public class HealOverTime
    {
        public CardDef Source;
        public float Pct;
        public int TicksLeft;
        public float Timer = 1f;
        public bool ReduceDamage;   // 지속 시간 동안 받는 피해 50% 감소 (강화 후)
        public bool StatusImmune;   // 지속 시간 동안 상태이상을 받지 않음 (강화 후)
        /// <summary>아군 모두에게 걸린 지속 회복 (완전 수복). 스필디 기간 갱신 · 효과 확장의 대상</summary>
        public bool PartyWide;
    }

    public class Unit
    {
        public string Id;
        public string Name;
        public uint Rgb;
        public bool IsEnemy;
        public bool IsBoss;
        public int MaxHp;
        public int Hp;
        public int Shield;
        /// <summary>Shield 중 마리엔 방열 커튼으로 얻은 몫 (2026-12-09). 다른 보호막이 다 깎인 뒤에 깎임 (항상 Shield 이하)</summary>
        public int CurtainShield;
        public CharacterDef Char;
        public readonly List<HealOverTime> Hots = new List<HealOverTime>();
        /// <summary>아군 전용. 콜스틴 방전 회로(파랑): 다음에 받는 피해를 1로 만드는 횟수 (중첩)</summary>
        public int Barrier;
        /// <summary>아군 전용. 장비 (자가 수복 도금): 마지막 회복 뒤로 흐른 시간</summary>
        public float EquipRegenTimer;

        // 적 전용
        /// <summary>콜스틴 방전 회로(보라): 다음 공격의 피해가 50%(내림)</summary>
        public bool AttackHalved;
        public float Gauge;
        public float GaugeMax;
        public int Actions;
        public int AttackDamage;
        public int AoeDamage;
        public int AoeEvery;            // N번째 행동마다 광역 공격 (0이면 광역 없음)
        public string AttackName = "공격";
        public string AoeName = "광역 공격";
        public bool IsElite;            // 정예 (화면에서 조금 크게)
        /// <summary>최종 보스 규칙 (아멜칸토). 살아 있는 동안 전투 전체에 걸림. null이면 보통 적</summary>
        public BossRules Rules;
        public readonly Dictionary<Status, float> Statuses = new Dictionary<Status, float>();
        /// <summary>적: 콜스틴 보라 진공관이 남긴 중첩. 건 상태이상이 하나라도 남아 있는 동안 받는 피해 증가</summary>
        public readonly List<TubeMark> TubeMarks = new List<TubeMark>();
        /// <summary>적: 이 피해 타입으로 맞으면 +30% / -30% (None이면 없음)</summary>
        public DamageType WeakType = DamageType.None, ResistType = DamageType.None;
        /// <summary>적: 단일 공격 · 광역 공격이 맞은 아군에게 거는 상태이상 (null이면 없음)</summary>
        public Status? AttackStatus, AoeStatus;
        /// <summary>2막 기믹 적 (2026-11-29)</summary>
        public Gimmick Gimmick;
        /// <summary>감시 장치: 우리가 낸 카드 장수 (Gimmick.Watcher)</summary>
        public int WatchCount;
        /// <summary>2막 보스 커맨드 포지션 유닛 - CPU의 규칙 (null이면 보통 적)</summary>
        public CpuCore Cpu;

        public bool Alive => Hp > 0;
        public float HpRatio => MaxHp <= 0 ? 0f : (float)Hp / MaxHp;
    }

    /// <summary>규칙이 있는 보스의 행동 하나</summary>
    public enum BossMoveKind { Aoe, PurgeHand }

    public class BossMove
    {
        public BossMoveKind Kind;
        public string Name;
        /// <summary>광역 공격: 맞는 아군마다 이 피해</summary>
        public int Damage;
        /// <summary>광역 공격 뒤 자힐: 최대 체력의 이 비율만큼(올림) 회복 (0이면 없음)</summary>
        public float HealPct;
    }

    /// <summary>
    /// 최종 보스 규칙 (인괴의 예술가 아멜칸토, 2026-11-27). 이 규칙을 가진 적이 살아 있는 동안 전투 전체에 걸림.
    /// 비율은 모두 "깎는 양을 올림": 피해 10에 90% 감소면 9를 깎아 1, 회복 25에 50% 감소면 13을 깎아 12
    /// </summary>
    public class BossRules
    {
        /// <summary>손패 카드 코스트 +N</summary>
        public int HandCostUp;
        /// <summary>상태이상 (감전 · 동결 · 부식 · 균열)을 받지 않음</summary>
        public bool StatusImmune;
        /// <summary>보스가 받는 피해 감소 비율 (깎는 양 올림)</summary>
        public float DamageTakenCut;
        /// <summary>버프 차단: 아군 모두에게 걸리는 지속 효과(오버클럭 · 불사 연결 · 내실 강화 · 잔향 산란 · 임계 가압),
        /// 지속 회복(연쇄 수복 · 완전 수복), 마리엔 방호 강화가 아예 걸리지 않음 (카드는 쓰이고 효과만 사라짐)</summary>
        public bool BlockBuffs;
        /// <summary>아군이 받는 회복 · 보호막 감소 비율 (깎는 양 올림)</summary>
        public float RestoreCut;
        /// <summary>게이지 보호 (2026-12-09): 행동 게이지가 줄어들지 않음 (균열 밀어내기 · 게이지 반전 · 증기 연막 등). 늘어나는 것은 그대로</summary>
        public bool GaugeGuard;
        /// <summary>자연 드로우 속도 · 자연 코스트 회복 속도에 곱하는 값 (0.5 = 절반)</summary>
        public float NaturalSpeedMul = 1f;
        /// <summary>손패 소멸 경고 글자가 떠 있는 시간(초)</summary>
        public float PurgeWarn = 2f;
        /// <summary>손패 소멸: 경고 글자가 사라지고 이만큼(초) 뒤에 손패를 전부 소멸 (덱 · 버린 패로 돌아가지 않음)</summary>
        public float PurgeDelay = 1f;
        /// <summary>이 전투의 버리기 명령 쿨다운(초). 0이면 보통 (30초)</summary>
        public float DiscardCooldown;
        /// <summary>손패 소멸로 흡수한 카드 1장당 보스가 최대 체력의 이 비율만큼(올림) 회복</summary>
        public float PurgeHealPct;
        /// <summary>행동 순서 (행동 게이지가 찰 때마다 하나씩, 끝나면 처음부터)</summary>
        public readonly List<BossMove> Pattern = new List<BossMove>();

        public BossMove MoveAt(int action) => Pattern.Count == 0 ? null : Pattern[(action - 1) % Pattern.Count];
        public bool IsAoeName(string name) => Pattern.Any(m => m.Kind == BossMoveKind.Aoe && m.Name == name);

        /// <summary>깎는 양을 올림으로 계산한 뒤 남는 값</summary>
        public static int Cut(int amount, float pct) => amount <= 0 || pct <= 0f ? amount : Math.Max(0, amount - (int)Math.Ceiling(amount * pct - 0.0001));
    }

    /// <summary>2막 기믹 적: 공격할 때 · 살아 있는 동안 덱 · 손패 · 코스트를 방해 (레조넌스 계열 기믹 유형 참고, 2026-11-29)</summary>
    public enum Gimmick { None, Junk, Drain, Seal, Watcher, Leak, Shredder, Brander } // 2026-11-30: 손패 분쇄기 · 녹 낙인기 추가 (맨 뒤에)

    /// <summary>
    /// 커맨드 포지션 유닛 - CPU (2막 보스, 2026-11-29 사용자 설계).
    /// · 피해를 받을 때마다 받는 피해 감소 +5% (피해는 내림). 100%가 되면 행동 게이지와 상관없이: 손패에서 가장 많은 색의 카드를 전부 버리고,
    ///   아군 전원에게 보호막 무시 피해 100, 감소는 0%로 돌아감
    /// · 공격하면 무작위 아군 1명에게 무작위 상태이상을 다음 공격을 받을 때까지 검. 다음 공격은 그 아군에게 약점으로 (+50%)
    /// </summary>
    public class CpuCore
    {
        public float Step = 0.05f;
        public float Cut;
        public int OverloadDamage = 100;
        public float MarkMul = 1.5f;
        public bool OverloadPending;
        public Unit Marked;
        public Status MarkedStatus;
    }

    /// <summary>
    /// 세이브 데이터 도전 (2026-11-30 사용자 요청, 2026-12-01: 3연전 → 스테이지 13개). 세이브로 짠 파티가 스테이지 하나에 도전하고,
    /// 스테이지 하나 = 3웨이브 전투 하나. 스테이지마다 파티를 새로 만들어서 (RunState.FromSaves) 체력 · 누적 수치가 이어지지 않음.
    /// 적은 모두 여정 끝 수치의 2배 (Encounters.Challenge). 깬 기록은 ChallengeStore(PlayerPrefs)에, 보상은 없음
    /// </summary>
    public class ChallengeRun
    {
        public const int StageCount = 13;
        /// <summary>적 층 보정의 기준 = 여정에서 가장 깊은 층 (0부터. 29 = 2막 15층 = 30층)</summary>
        public const int Depth = 2 * JourneyMap.Layers - 1;
        /// <summary>여정 끝 수치에 곱하는 값 (체력 · 공격력. 모든 스테이지 · 모든 적 · 보스에 똑같이)</summary>
        public const float Power = 2f;
        /// <summary>이 도전의 스테이지 (0부터)</summary>
        public int Stage;
        /// <summary>이 스테이지의 전투를 이겼음</summary>
        public bool Cleared;
        /// <summary>파티를 만든 세이브 (다음 스테이지 · 다시 도전에서 같은 파티를 새로 만듦)</summary>
        public List<CharSave> Saves = new List<CharSave>();
        public bool IsLastStage => Stage >= StageCount - 1;

        public Encounter CurrentEncounter() => Encounters.Challenge(Stage);

        public void OnBattleWon() => Cleared = true;
    }

    /// <summary>
    /// 스토리 모드의 전투 하나 (2026-12-02). 장(章) 하나 = 전투 하나이고, 장마다 파티를 새로 만들어서 체력 · 누적 수치가 이어지지 않음.
    /// 적은 Story.Chapters[Chapter]의 구성 (RunState.FixedEncounter에 넣어 둠). 깬 기록은 StoryStore(PlayerPrefs)에
    /// </summary>
    public class StoryRun
    {
        /// <summary>장 번호 (0부터, Story.Chapters의 순서)</summary>
        public int Chapter;
        /// <summary>true = 렌탈덱, false = 내 세이브 데이터 파티</summary>
        public bool Rental;
        /// <summary>파티를 만든 세이브 (다시 도전할 때 같은 파티를 새로 만듦)</summary>
        public List<CharSave> Saves = new List<CharSave>();
    }

    public abstract class PendingChoice { }

    public class JokerChoice : PendingChoice
    {
        public bool Epiphany;
    }

    public class DivineChoice : PendingChoice
    {
        public CardDef Card;
    }

    /// <summary>손패에서 버릴 카드를 Left장 고름 (과적 압쇄, 2026-11-29). 고르는 동안 전투가 멈춤</summary>
    public class DiscardPickChoice : PendingChoice
    {
        public int Left;
    }

    /// <summary>여정 덱에 든 공용 카드 1장 (카드 id + 붙인 전투원)</summary>
    [Serializable]
    public class CommonCardEntry
    {
        public string Id;
        public string Owner;
    }
}
