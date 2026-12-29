using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 콜스틴: 방전 회로 · [진공관] · 신호 교신 · 전파 증폭 · 대량 발주 · 우회 통신 (2026-12-27 숙련도, Docs/Characters/Colstin_숙련도.md).
    /// 수치는 ColstinProf, 여기는 전투 안의 상태와 발동 시점
    /// </summary>
    public partial class Battle
    {
        /// <summary>콜스틴의 숙련도 단계. 여정에 숙련도가 없으면 5</summary>
        public int ColsLevel => Run.LevelOf(CardLibrary.Cols);

        // ───────── 진공관 부가 효과로 쌓인 값 (다음에 쓰일 때 한꺼번에 소모) ─────────
        /// <summary>빨강: 다음에 쓰는 빨강 카드의 피해 + (0.3 = +30%)</summary>
        public float RedBoost;
        /// <summary>파랑: 다음에 아군이 받는 피해 배율 (1 = 없음)</summary>
        public float BlueMul = 1f;
        /// <summary>초록: 다음에 아군이 받는 회복량 +</summary>
        public float GreenBoost;
        /// <summary>노랑: 다음에 쓰는 카드의 코스트 배율 (1 = 없음)</summary>
        public float YellowMul = 1f;

        float activeRed;              // 지금 처리 중인 빨강 카드 · 빨강 리더 스킬에 걸린 몫
        bool redHit;                  // 그 카드가 피해를 줘서 다 씀
        bool tubeHealing;             // 진공관의 회복 (다음 회복량 +를 소모하지 않음)

        // ───────── 전파 증폭 ─────────
        /// <summary>0~4단계: 증폭이 사라질 때까지 남은 시간 (0 = 제한 없음)</summary>
        public float AmpTimer;
        /// <summary>축전: 증폭이 붙을 카드의 방전 회로 피해에 더할 몫 (지금까지 쌓인 값)</summary>
        public int AmpCharge;
        int ampChargeRate;            // 아군이 손에서 쓴 카드 1장당 쌓이는 축전
        float ampRefund;              // 증폭이 쓰일 때 회복할 코스트
        int ampRepeat = 1;            // 30단계 더블 · 트리플
        bool ampFreeRepeat;           // 트리플: 두 번째 · 세 번째 진공관은 코스트 없음
        bool ampOn;                   // 지금 처리 중인 카드에 증폭이 붙음
        int ampOnCharge, ampOnRepeat = 1;
        bool ampOnFree;

        // ───────── 신호 교신 · 우회 통신이 뽑는 동안 ─────────
        bool signalOn, signalEpi;
        int signalDirect;             // 직송할 수 있는 남은 진공관 수
        bool bypassOn;
        int bypassInstant;            // 즉시 송신할 수 있는 남은 진공관 수

        // ───────── 패시브 15단계 · [복사본] ─────────
        int colsDerivDraws;           // 콜스틴의 파생 카드 효과로 뽑은 수
        CardColor? colsDerivDrawColor; // 바로 다음 드로우가 콜스틴의 파생 카드가 뽑는 것이면 그 (방금 소모된) 카드의 색
        CardDef copyPlaying;          // 지금 처리 중인 [복사본]
        int derivPlayDepth;           // 손에서 쓴 파생 카드의 효과를 처리 중 (전 대역은 이때의 드로우를 세지 않음)
        bool suppressDraws;           // [복사본]의 두 번째 · 세 번째 효과: 드로우 제외

        void TickColstin(float dt)
        {
            if (AmpTimer <= 0f || AmpDraw <= 0) return;
            AmpTimer -= dt;
            if (AmpTimer > 0f) return;
            AmpTimer = 0f;
            AmpDraw = 0;
            Toast?.Invoke("전파 증폭이 사라짐");
        }

        // ───────────────────────────── 코스트 ─────────────────────────────
        /// <summary>단계에 따라 코스트가 다른 콜스틴 카드 (그 밖에는 -1). 전투에서는 카드 정의의 값 대신 이 여정의 단계로 셈</summary>
        int ColstinBaseCost(CardDef def)
        {
            if (def.Owner != CardLibrary.Cols) return -1;
            return def.Id == "k_signal" ? ColstinProf.SignalCost(ColsLevel) : def.Id == "k_order" ? ColstinProf.OrderCost(ColsLevel) : -1;
        }

        /// <summary>
        /// 이 카드를 쓸 때 실제로 내는 코스트. EffectiveCost(정수)에 노랑 진공관의 할인을 곱한 값이라 소수일 수 있음 (5코스트의 10% 할인 = 4.5)
        /// </summary>
        public float PayCost(CardInstance c)
        {
            int cost = EffectiveCost(c);
            return cost <= 0 ? 0f : YellowMul >= 1f ? cost : (float)Math.Round(cost * YellowMul, 3);
        }

        /// <summary>마이너스 발주 (대량 발주 강화 후 30단계): 0 아래로 깎인 할인. 쓸 때 이만큼 회복 (오버클럭이 깎은 몫은 따로)</summary>
        public int OrderOvershoot(CardInstance c)
        {
            if (c.Def.Id != "k_order" || !ColstinProf.OrderNegative(ColsLevel, IsEpiphany(c.Def))) return 0;
            int own = -(BaseCost(c.Def) + c.HandCostMod + c.CarryCostMod);
            return Math.Max(0, Math.Min(own, -UnclampedCost(c) - OverclockOvershoot(c)));
        }

        // ───────────────────────────── 방전 회로 ─────────────────────────────
        /// <summary>
        /// 콜스틴 패시브 방전 회로. 카드를 1장 뽑을 때마다 (자연 드로우 · 가져오기 포함) 무작위 적에게 관통 피해.
        /// 5단계부터 콜스틴의 카드(파생 카드 제외) · 리더 스킬로 뽑은 카드는 코스트를 쓰고 (모자라면 무료) 그 색의 [진공관]을 덱에 넣음.
        /// 뽑힌 카드가 "뽑히면 바로 발동하는 파생 카드"면 진공관은 없고, 10단계부터 그 카드의 효과를 더 처리 (Receive)
        /// </summary>
        void Discharge(CardInstance c, DrawSource src, bool colsDraw)
        {
            var derivColor = colsDerivDrawColor;
            colsDerivDrawColor = null;
            if (!HasCharacter(CardLibrary.Cols)) return;
            int lv = ColsLevel;
            bool direct = src != DrawSource.Natural && capsuleDrawDepth == 0; // 지금 처리 중인 카드 · 리더 스킬이 직접 뽑음
            if (derivColor == null && direct && copyPlaying != null) derivColor = copyPlaying.Color;
            bool signal = colsDraw && signalOn, amped = direct && ampOn;
            bool band = !colsDraw && capsuleDrawDepth == 0 && derivPlayDepth == 0 && ColstinProf.FullBand(lv);
            sources.Push(CardLibrary.Cols);
            try
            {
                int times = amped ? ampOnRepeat : 1; // 30단계 더블 · 트리플
                for (int i = 0; i < times; i++)
                {
                    Zap(lv, signal, amped ? ampOnCharge : 0);
                    if (c.Def.OnDrawn != null) continue;
                    bool free = i > 0 && ampOnFree;
                    if (colsDraw) Circuit(c, c.Def.Color, ColstinProf.CircuitTubes(lv), ColstinProf.CircuitCost(lv), free, own: true);
                    else if (band) Circuit(c, c.Def.Color, 1, 1, free, own: false);
                }
                if (colsDraw && bypassOn && ColstinProf.BypassJam(lv) > 0f) PushGauge(RandomEnemy(), ColstinProf.BypassJam(lv)); // 전파 방해
                int per = ColstinProf.DerivativeDrawsPerTube(lv);
                if (derivColor != null && per > 0 && ++colsDerivDraws >= per)
                {
                    colsDerivDraws = 0;
                    Circuit(c, derivColor.Value, 1, 1, false, own: false);
                }
            }
            finally { sources.Pop(); }
        }

        /// <summary>방전 회로의 피해 1번. 신호 교신으로 뽑는 중이면 피해 + · 광역 송출, 증폭이 붙은 카드면 축전</summary>
        void Zap(int lv, bool signal, int charge)
        {
            float dmg = ColstinProf.Discharge(lv) + charge + (signal ? ColstinProf.SignalDischarge(lv, signalEpi) : 0f);
            float sick = signal ? ColstinProf.SignalSickMul(lv, signalEpi) : 1f;
            var targets = signal && ColstinProf.SignalAll(lv) ? AliveEnemies() : new[] { RandomEnemy() };
            foreach (var e in targets)
            {
                if (e == null || !e.Alive) continue;
                DischargeZapped?.Invoke(e);
                DealDamage(e, (int)Math.Ceiling(dmg * (e.Statuses.Count > 0 ? sick : 1f) - 0.0001f), DamageType.Pierce, null);
            }
        }

        /// <summary>
        /// 이 드로우가 콜스틴 자신의 카드 효과 · 리더 스킬로 뽑는 것인지. 자연 드로우와,
        /// 뽑히면 발동하는 카드가 소멸한 뒤 대신 뽑는 드로우(진공관 자신의 대신 드로우 포함)는 아님
        /// </summary>
        bool IsColstinDraw(DrawSource src) =>
            src != DrawSource.Natural && capsuleDrawDepth == 0 && derivPlayDepth == 0 && Src == CardLibrary.Cols && HasCharacter(CardLibrary.Cols);

        /// <param name="own">콜스틴의 카드 · 리더 스킬이 넣는 진공관 (직송 · 즉시 송신의 대상)</param>
        void Circuit(CardInstance drawn, CardColor color, int tubes, int cost, bool free, bool own)
        {
            var tube = CardLibrary.Tube(color);
            if (tube == null || tubes <= 0) return; // 주황(트리플) · 검정(저주)은 진공관이 없어서 코스트도 내지 않음
            // 같은 드로우에서 노랑 진공관으로 회복한 코스트(circuitBank)는 빼고 셈: 그 몫으로는 내지 않고, 모자라면 무료
            bool paid = !free && Cost - circuitBank >= cost - 0.0001f;
            if (paid)
            {
                Cost = Math.Max(0f, Cost - cost);
                CircuitCostSpent += cost;
                OnCostSpent();
            }
            for (int i = 0; i < tubes; i++)
            {
                CircuitCount++;
                var s = Stats.Of(CardLibrary.Cols);
                if (s != null) s.Generated++;
                bool all = own && bypassOn && ColstinProf.BypassAll(ColsLevel);
                bool now = all || own && bypassOn && bypassInstant > 0;
                if (now && !all) bypassInstant--;
                if (!now || all)
                {
                    var inst = NewInstance(tube, Zone.Deck);
                    if (own && signalOn && signalDirect > 0) // 직송: 뽑을 패 맨 위
                    {
                        signalDirect--;
                        inst.DualLine = ColstinProf.SignalDual(ColsLevel, signalEpi);
                        Deck.Insert(0, inst);
                    }
                    else Deck.Insert(DeckInsertIndex(tube), inst);
                    TubeAdded?.Invoke(drawn, tube, paid && i == 0);
                }
                if (now) BurstOnDraw(NewInstance(tube, Zone.Limbo), 1, noDraw: true); // 즉시 송신: 바로 발동하고 소멸, 대신 드로우 없음
            }
        }

        // ───────────────────────────── 진공관 ─────────────────────────────
        /// <summary>색 진공관이 뽑혀서 발동 (CardLibrary의 진공관 5종 OnDrawn). 이중 회선으로 직송된 진공관은 무작위 다른 색의 효과도 냄</summary>
        public void TubeEffect(CardInstance c)
        {
            TubeColorEffect(c);
            if (!c.DualLine) return;
            var others = CardLibrary.Tubes.Where(t => t != c.Def).ToList();
            TubeColorEffect(NewInstance(others[Rng.Next(others.Count)], Zone.Limbo));
        }

        void TubeColorEffect(CardInstance c)
        {
            int lv = ColsLevel;
            // 대상을 먼저 골라 화면 연출에 넘김 (이벤트 처리에서는 난수를 쓰지 않음)
            var col = c.Def.Color;
            Unit target = col == CardColor.Red || col == CardColor.Purple ? RandomEnemy() : col == CardColor.Green ? LowestAlly() : null;
            CircuitTriggered?.Invoke(c, false, target); // 코스트는 진공관을 덱에 넣을 때 이미 냄
            switch (col)
            {
                case CardColor.Red:
                    DealDamage(target, ColstinProf.TubeRed(lv), DamageType.Pierce, null); // 카드 없이 넘김: 콜스틴의 피해 (장비 적용)
                    RedBoost += ColstinProf.RedBoost(lv);
                    break;
                case CardColor.Blue:
                    foreach (var a in AliveAllies()) AddShield(a, ColstinProf.TubeBlue(lv));
                    BlueMul *= ColstinProf.BlueMul(lv);
                    break;
                case CardColor.Green:
                    tubeHealing = true;
                    try
                    {
                        foreach (var a in AliveAllies().OrderBy(a => a.HpRatio).Take(ColstinProf.GreenTargets(lv)).ToList())
                            Heal(a, ColstinProf.TubeGreen(lv));
                    }
                    finally { tubeHealing = false; }
                    GreenBoost += ColstinProf.GreenBoost(lv);
                    break;
                case CardColor.Yellow: // 여러 장을 한 번에 뽑는 중이면 이 코스트는 같은 드로우의 진공관 값에 쓰이지 않음
                    float gain = ColstinProf.TubeYellow(lv);
                    GainCost(gain);
                    if (drawBatchDepth > 0) circuitBank += gain;
                    YellowMul *= ColstinProf.YellowMul(lv);
                    break;
                default: // 보라
                    if (target == null) break;
                    var put = RandomNewStatus(target, ColstinProf.TubePurpleSeconds(lv), 2);
                    put.RemoveAll(s => !target.Statuses.ContainsKey(s)); // 면역이면 걸리지 않음 → 받는 피해 증가도 없음
                    if (put.Count > 0 && ColstinProf.PurpleVuln(lv) > 0f)
                        target.TubeMarks.Add(new TubeMark { On = put, Pct = ColstinProf.PurpleVuln(lv), WeakPct = ColstinProf.PurpleWeakBonus(lv) });
                    if (ColstinProf.TubePurplePierce(lv) > 0) DealDamage(target, ColstinProf.TubePurplePierce(lv), DamageType.Pierce, null);
                    break;
            }
        }

        /// <summary>
        /// 아직 걸리지 않은 상태이상 중 무작위 count종을 부여. 남은 게 count보다 적으면 남은 것만, 모두 걸려 있으면 전부 지속시간 갱신 (남은 시간이 더 길면 그대로).
        /// 건 상태이상을 돌려줌
        /// </summary>
        List<Status> RandomNewStatus(Unit e, float duration, int count = 1)
        {
            var put = new List<Status>();
            if (e == null || !e.Alive) return put;
            var missing = AllStatuses.Where(s => !e.Statuses.ContainsKey(s)).ToList();
            if (missing.Count == 0)
            {
                foreach (var s in AllStatuses) { ApplyStatus(e, s, duration); put.Add(s); }
                return put;
            }
            for (int i = 0; i < count && missing.Count > 0; i++)
            {
                int k = Rng.Next(missing.Count);
                ApplyStatus(e, missing[k], duration);
                put.Add(missing[k]);
                missing.RemoveAt(k);
            }
            return put;
        }

        /// <summary>적에게서 상태이상이 풀림: 보라 진공관 중첩에서도 뺌 (건 상태이상이 다 풀린 중첩은 사라짐)</summary>
        static void RemoveStatus(Unit e, Status s)
        {
            e.Statuses.Remove(s);
            for (int i = e.TubeMarks.Count - 1; i >= 0; i--)
                if (e.TubeMarks[i].On.Remove(s) && e.TubeMarks[i].On.Count == 0) e.TubeMarks.RemoveAt(i);
        }

        /// <summary>보라 진공관: 건 상태이상이 남아 있는 동안 받는 피해 배율 (중첩은 곱하기). 30단계는 그 상태이상의 약점을 찌르면 더</summary>
        public static double TubeVuln(Unit t, DamageType type)
        {
            double mul = 1.0;
            foreach (var m in t.TubeMarks)
                mul *= 1.0 + m.Pct + (m.WeakPct > 0f && type != DamageType.None && m.On.Contains(WeakStatus(type)) ? m.WeakPct : 0f);
            return mul;
        }

        // ───────── 빨강: 다음 빨강 카드의 피해 ─────────
        void BeginRed(CardDef def)
        {
            activeRed = def.Color == CardColor.Red && !def.IsDerivative ? RedBoost : 0f;
            redHit = false;
        }

        void EndRed()
        {
            if (redHit) { RedBoost -= activeRed; if (RedBoost < 0.0001f) RedBoost = 0f; }
            activeRed = 0f;
            redHit = false;
        }

        /// <summary>지금 내는 빨강 카드 · 빨강 리더 스킬이 직접 낸 피해의 배율 (패시브 · 장비 · 잔향 산란은 제외, PistonMul과 같은 기준)</summary>
        float RedMul()
        {
            if (activeRed <= 0f || echoDepth > 0 || cardFrameDepth < 0 || sources.Count != cardFrameDepth) return 1f;
            redHit = true;
            return 1f + activeRed;
        }

        // ───────────────────────────── 신호 교신 ─────────────────────────────
        /// <summary>1장 드로우. 강화 후: 뽑은 카드를 뽑을 패 맨 위에 넣고 다시 1장 드로우 (같은 카드를 두 번 뽑아 방전 회로가 두 번)</summary>
        public void SendSignal(bool epi)
        {
            int lv = ColsLevel;
            if (ColstinProf.SignalRefund(lv) > 0f) GainCost(ColstinProf.SignalRefund(lv));
            signalOn = true;
            signalEpi = epi;
            signalDirect = ColstinProf.SignalDirect(lv);
            try
            {
                var drawn = Draw(1);
                if (!epi) return;
                // 전파 증폭으로 여러 장 뽑았으면 첫 장만. 손에 없으면 (합쳐짐 · 넘침) 넣지 않고 드로우만
                if (drawn.Count > 0 && ReturnToDeckTop(drawn[0])) drawn[0].CarryCostMod -= ColstinProf.SignalReturnCut(lv);
                Draw(1);
            }
            finally { signalOn = false; }
        }

        // ───────────────────────────── 전파 증폭 ─────────────────────────────
        /// <summary>다음에 쓰는 노랑 카드의 드로우 +1 (여러 번 쓰면 더해짐). 단계에 따라 코스트 회복 · 무작위 진공관 · 축전 · 더블 / 트리플</summary>
        public void AmpUp(bool epi)
        {
            int lv = ColsLevel;
            if (AmpDraw <= 0) { AmpCharge = 0; ampChargeRate = 0; ampRefund = 0f; ampRepeat = 1; ampFreeRepeat = false; }
            AmpDraw++;
            AmpTimer = ColstinProf.AmpSeconds(lv);
            ampRefund += ColstinProf.AmpRefund(lv, epi);
            ampChargeRate += ColstinProf.AmpCharge(lv, epi);
            ampRepeat = Math.Max(ampRepeat, ColstinProf.AmpRepeat(lv, epi));
            ampFreeRepeat |= ampRepeat > 2;
            Toast?.Invoke($"전파 증폭: 다음 노랑 카드의 드로우 +{AmpDraw}");
            for (int i = ColstinProf.AmpTubes(lv, epi); i > 0; i--) AddToDeck(CardLibrary.Tubes[Rng.Next(CardLibrary.Tubes.Length)], 1);
        }

        /// <summary>노랑 카드(또는 노랑 리더 스킬)를 쓰기 시작할 때: 쌓인 전파 증폭을 이 카드에 걸어 둠</summary>
        void ArmAmp(CardDef def)
        {
            if (def.Color != CardColor.Yellow || AmpDraw <= 0) return;
            ampActive = AmpDraw;
            ampOn = true;
            ampOnCharge = AmpCharge;
            ampOnRepeat = ampRepeat;
            ampOnFree = ampFreeRepeat;
            AmpDraw = 0;
            AmpCharge = 0;
            AmpTimer = 0f;
            if (ampRefund > 0f)
            {
                sources.Push(CardLibrary.Cols);
                try { GainCost(ampRefund); }
                finally { sources.Pop(); }
            }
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

        // ───────────────────────────── 대량 발주 ─────────────────────────────
        /// <summary>2장 드로우. 강화 후: 뽑은 2장을 뽑을 패 맨 위에 넣고 다시 2장 드로우. 단계에 따라 자연 드로우를 당기고, 뽑은 카드의 [복사본]을 덱에 넣음</summary>
        public void PlaceOrder(bool epi)
        {
            int lv = ColsLevel;
            var drawn = Draw(2);
            var got = new List<CardInstance>(drawn);
            if (epi)
            {
                // 이 카드가 뽑은 2장만 (전파 증폭으로 더 뽑은 카드는 손에 남음). 나중에 뽑은 카드부터 넣어서 다시 뽑는 순서가 처음과 같게.
                // 손에 없는 카드(합쳐짐 · 넘침 · 뽑히자마자 발동)는 넣지 않고 드로우만
                for (int i = Math.Min(2, drawn.Count) - 1; i >= 0; i--) ReturnToDeckTop(drawn[i]);
                foreach (var d in Draw(2)) if (!got.Contains(d)) got.Add(d);
            }
            float cut = ColstinProf.OrderDrawCut(lv, epi);
            if (cut > 0f) DrawTimer = Math.Max(0f, DrawTimer * (1f - cut));
            CopyCards(got, lv, epi);
        }

        /// <summary>복제 발주: 뽑은 카드의 [복사본]을 덱의 무작위 위치에. 필살기 · 콜스틴 카드 · 파생 카드 · 저주는 복사하지 않음</summary>
        void CopyCards(List<CardInstance> drawn, int lv, bool epi)
        {
            int kinds = ColstinProf.OrderCopyKinds(lv);
            if (kinds <= 0) return;
            var can = drawn.Where(c => c.Fused == null && c.Def.CanCopy).ToList();
            if (can.Count == 0) return;
            if (kinds < can.Count)
            {
                var pick = ColstinProf.OrderCopiesDearest(lv) ? can.OrderByDescending(c => BaseCost(c.Def)).First() : can[Rng.Next(can.Count)];
                can = new List<CardInstance> { pick };
            }
            int each = ColstinProf.OrderCopiesEach(lv, epi);
            foreach (var c in can)
                for (int i = 0; i < each; i++)
                {
                    var copy = NewInstance(c.Def.Copy(), Zone.Deck);
                    copy.CarryCostMod = -ColstinProf.OrderCopyCut(lv, epi);
                    Deck.Insert(DeckInsertIndex(copy.Def), copy);
                    var s = SrcStats;
                    if (s != null) s.Generated++;
                }
            Toast?.Invoke($"복제 발주: {string.Join(" · ", can.Select(c => c.Def.Name))} [복사본] {can.Count * each}장을 뽑을 패에 넣음");
        }

        /// <summary>손에서 쓴 카드가 갈 곳: 보통 버린 패. 무한 교신은 뽑을 패 맨 아래, 상시 발주는 손패</summary>
        Zone AfterPlayZone(CardInstance c)
        {
            if (c.Def.ExhaustOnPlay) return Zone.Exhausted;
            if (c.Def.Id == "k_signal" && ColstinProf.SignalLoops(ColsLevel)) return Zone.Deck;
            if (c.Def.Id == "k_order" && ColstinProf.OrderStays(ColsLevel)) return Zone.Hand;
            return Zone.Discard;
        }

        /// <summary>
        /// 카드를 손에서 쓸 때의 효과. [복사본]을 콜스틴의 카드 효과로 뽑았으면 효과를 더 처리하고 (패시브 10 · 25단계), 더한 몫은 드로우하지 않음
        /// </summary>
        void PlayCopy(CardInstance c)
        {
            var savedCopy = copyPlaying;
            copyPlaying = c.Def;
            try
            {
                for (int i = 0; i < Math.Max(1, c.DerivTimes); i++)
                {
                    suppressDraws = i > 0;
                    c.Def.OnPlay?.Invoke(this, c);
                }
            }
            finally { suppressDraws = false; copyPlaying = savedCopy; }
        }

        // ───────────────────────────── 우회 통신 ─────────────────────────────
        /// <summary>코스트를 0으로 만들고 2장 드로우한 뒤 되돌림. 즉시 송신 · 전파 방해 · 전면 송신은 뽑는 동안 (Discharge · Circuit)</summary>
        public void Bypass()
        {
            int lv = ColsLevel;
            bypassOn = true;
            bypassInstant = ColstinProf.BypassInstant(lv);
            try { DrawOffTheBooks(2, ColstinProf.BypassReturn(lv)); }
            finally { bypassOn = false; bypassInstant = 0; }
        }
    }
}
