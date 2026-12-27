using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 카스틸 숙련도 효과 (2026-12-11, CastilProf · Docs/Characters/Castil_숙련도.md).
    /// 수치는 CastilProf, 여기는 전투 안의 상태와 발동 시점. 모든 값은 이 전투 동안만 (전투마다 새 Battle).
    /// </summary>
    public partial class Battle
    {
        /// <summary>카스틸의 숙련도 단계. 여정에 숙련도가 없으면 5 (= 지금 수치)</summary>
        public int CastLevel => Run.LevelOf(CardLibrary.Cast);

        /// <summary>탄약 응집 상한 (int 넘침 방지용 안전장치. 30단계 연쇄 응집은 기하급수로 늘어남)</summary>
        public const int OverchargeCap = 100_000_000;
        /// <summary>한 번에 들어가는 피해의 상한 (int 넘침 방지용 안전장치)</summary>
        public const int MaxHitDamage = 1_000_000_000;
        /// <summary>효과 하나가 한 번에 뽑을 패에 넣는 [밀도 증가]의 상한 (안전장치: 30단계 응집이 억 단위가 되면 재장전이 카드를 수천만 장 만들게 됨)</summary>
        public const int MaxDensityPerAdd = 200;
        /// <summary>
        /// 한 프레임(Tick 한 번)에 처리하는 "뽑히면 발동하는 카드"의 수. 넘으면 남은 대신 드로우는 다음 프레임으로 미룸.
        /// 고단계 카스틸은 밀도 증가가 밀도 증가를 더 넣어서 끝없이 이어질 수 있음 (무한 루프는 콘셉트) → 게임이 멈추지 않고 시간에 걸쳐 돌게 함
        /// </summary>
        public const int BurstBudgetPerTick = 3000;
        int burstsThisTick;

        /// <summary>관통탄 (10단계): 남은 시간 동안 카스틸의 피해가 적의 피해 타입 내성을 받지 않음</summary>
        public float PierceTimer;
        /// <summary>조준경 (20단계): 표식이 붙은 적 (한 번에 한 명). 카스틸의 피해 × 1.3 (약점 판정 아님)</summary>
        public Unit ScopeTarget;
        /// <summary>포신 각인 (15단계): 전탄 발사 기본 피해 + (이번 전투)</summary>
        public int BarrelEngraveBonus;
        /// <summary>탄피 각인 (25단계): 카스틸 모든 카드 피해 + (이번 전투)</summary>
        public int CaseEngraveBonus;
        /// <summary>연속 장전 (장전 사격 25단계): 이번 전투의 장전 사격 피해 +</summary>
        public int LoadStackBonus;
        /// <summary>이번 전투에서 [밀도 증가]가 터진 수 (장전 사격 30단계 자동 장전)</summary>
        public int DensityBursts;
        /// <summary>탄피 (전탄 발사 15단계): 다음 전탄 발사 피해 + (앞 발사에서 소모한 응집 × 1%)</summary>
        public float CannonCasing;
        /// <summary>강화된 화약 증량을 썼음 (도화선 +10%)</summary>
        public bool PowderEpi;
        /// <summary>초과 피해 이월 (전탄 발사 30단계): 웨이브의 적이 모두 쓰러져 남은 초과 피해. 다음 웨이브 적이 나오자마자 나눠 맞음</summary>
        public int OverkillCarry;
        /// <summary>두 번 쏘기의 첫 발: 전탄 발사가 응집 · 화약 보너스를 소모하지 않음</summary>
        bool cannonHold;
        int castExhaustCount;

        class ShockReturnEntry { public CardInstance Card; public float Left; }
        readonly List<ShockReturnEntry> shockReturns = new List<ShockReturnEntry>();

        /// <summary>화약 배분 (10단계): 장전 사격 · 약점 저격 피해 배율에 더하는 몫 (화약 보너스의 절반)</summary>
        public float PowderShareNow => CannonBoost > 0f ? CannonBoost * CastilProf.PowderShare(CastLevel) : 0f;

        /// <summary>지금 포신 예열 단 수 (UI)</summary>
        public int PreheatTiersNow => CastilProf.PreheatTiers(CastLevel, Overcharge);

        // ───────── 피해 배율 ─────────
        /// <summary>카스틸의 피해에 곱하는 배율: 포신 예열 (단마다 더함, 0~4단계는 기본 카드에만) × 조준경</summary>
        float CastilDamageMul(CardInstance src, Unit t)
        {
            int lv = CastLevel;
            float m = 1f;
            bool basic = src != null && src.Def.Id == "c_load";
            if (CastilProf.PreheatAllCards(lv) || basic)
            {
                int tiers = CastilProf.PreheatTiers(lv, Overcharge);
                if (tiers > 0) m *= 1f + tiers * CastilProf.PreheatPct(lv);
            }
            if (t != null && t == ScopeTarget) m *= CastilProf.ScopeMul(lv);
            return m;
        }

        bool CastilIgnoresResist(string owner) => owner == CardLibrary.Cast && PierceTimer > 0f;

        // ───────── 카드 효과 ─────────
        /// <summary>장전 사격: 지금 대상에게 관통 피해 (+ 추가 사격), [밀도 증가], 연속 장전</summary>
        public void FireLoad(CardInstance c, bool epi)
        {
            int lv = CastLevel;
            int dmg = CastilProf.Round((CastilProf.LoadDamage(lv, epi) + LoadStackBonus + CaseEngraveBonus) * (1f + PowderShareNow));
            var t = CurrentTarget();
            if (t != null)
            {
                DealDamage(t, dmg, DamageType.Pierce, c);
                for (int i = CastilProf.LoadExtraShots(lv, epi); i > 0; i--)
                {
                    if (!t.Alive) t = NextEnemyAfter(t);
                    if (t == null) break;
                    DealDamage(t, dmg, DamageType.Pierce, c);
                }
            }
            AddToDeck(CardLibrary.DensityCard, CastilProf.LoadDensity(lv, epi));
            LoadStackBonus += CastilProf.LoadStack(lv, epi);
        }

        /// <summary>적 줄에서 t 다음의 살아 있는 적 (끝이면 앞에서부터)</summary>
        Unit NextEnemyAfter(Unit t)
        {
            int at = t != null ? Enemies.IndexOf(t) : -1;
            for (int k = 1; k <= Enemies.Count; k++)
            {
                var e = Enemies[((at + k) % Enemies.Count + Enemies.Count) % Enemies.Count];
                if (e.Alive) return e;
            }
            return null;
        }

        /// <summary>화약 증량: [밀도 증가] + 다음 전탄 발사 피해 보너스 (여러 장 쓰면 더해짐)</summary>
        public void FirePowder(bool epi)
        {
            int lv = CastLevel;
            AddToDeck(CardLibrary.DensityCard, CastilProf.PowderDensity(lv, epi));
            CannonBoost += CastilProf.PowderBonus(lv, epi);
            PowderEpi |= epi;
        }

        /// <summary>약점 저격이 지금 주는 기본 피해 (배율 전). 화면 표시 · 오토 판단에도 씀</summary>
        public int ShockShotDamage(CardInstance c, bool epi)
        {
            int lv = CastLevel;
            float d = CastilProf.ShockBase(lv, epi) + DerivativesExhausted * CastilProf.ShockPerExhaust(lv, epi) + CaseEngraveBonus;
            if (c != null && c.ReturnedShot) d *= CastilProf.ShockReturnMul(epi);
            return CastilProf.Round(d * (1f + PowderShareNow));
        }

        /// <summary>약점 저격: 체력이 가장 적은 적에게 관통 피해, 감전 (5단계~), [밀도 증가], 되돌이 (15단계~)</summary>
        public void FireShock(CardInstance c, bool epi)
        {
            int lv = CastLevel;
            var t = LowestHpEnemy();
            bool returned = c != null && c.ReturnedShot;
            int dmg = ShockShotDamage(c, epi);
            // 되돌이 조건은 맞기 직전: 감전된 적이거나 관통이 약점인 적
            bool mark = t != null && (t.Statuses.ContainsKey(Status.Shock) || t.WeakType == DamageType.Pierce);
            DealDamage(t, dmg, DamageType.Pierce, c);
            float sec = CastilProf.ShockSeconds(lv, epi);
            if (sec > 0f && !returned) ApplyStatus(t, Status.Shock, sec);
            AddToDeck(CardLibrary.DensityCard, CastilProf.ShockDensity(lv, epi));
            if (c != null && mark && CastilProf.ShockReturn(lv) && !shockReturns.Any(r => r.Card == c))
                shockReturns.Add(new ShockReturnEntry { Card = c, Left = CastilProf.ShockReturnDelay });
        }

        /// <summary>
        /// 전탄 발사 (리더 스킬이면 c = null). 기본 피해 (+ 포신 각인 · 탄피 각인) × (1 + 응집 × 응집당 % + 탄피) 에 화약 보너스를 더함 (30단계는 따로 곱함).
        /// 두 번 쏘기의 첫 발은 응집 · 보너스를 소모하지 않음
        /// </summary>
        public void FireCannon(CardInstance c)
        {
            int lv = CastLevel;
            float baseD = CastilProf.CannonBase(lv) + BarrelEngraveBonus + CaseEngraveBonus;
            float mul = 1f + CastilProf.CannonPerOvercharge(lv) * Overcharge + CannonCasing;
            double f = CastilProf.PowderFinal(lv) ? (double)baseD * mul * (1f + CannonBoost) : (double)baseD * (mul + CannonBoost);
            if (f > MaxHitDamage) f = MaxHitDamage;
            int dmg = CannonCasing > 0f ? (int)Math.Ceiling(f - 0.0001) : (int)Math.Floor(f + 0.5 + 0.0001); // 탄피: 소수점 올림
            var targets = CastilProf.CannonAllEnemies(lv) ? AliveEnemies().ToList() : new List<Unit> { CurrentTarget() };
            long overkill = 0;
            foreach (var e in targets)
            {
                if (e == null || !e.Alive) continue;
                int before = e.Hp + e.Shield;
                int dealt = DealDamage(e, dmg, DamageType.Pierce, c);
                if (!e.Alive) overkill += Math.Max(0, dealt - before);
            }
            if (overkill > 0 && CastilProf.CannonOverkill(lv)) SpreadOverkill((int)Math.Min(MaxHitDamage, overkill));
            if (cannonHold) return;

            int used = Overcharge;
            ConsumeOvercharge();
            CannonBoost *= CastilProf.PowderKeep(lv); // 예비 장약 (25단계): 절반 남김
            if (CannonBoost <= 0f) PowderEpi = false;
            CannonCasing = used * CastilProf.CannonCasing(lv);
            float reload = CastilProf.CannonReload(lv);
            if (reload > 0f && used > 0) AddDensity((int)Math.Ceiling(used * reload - 0.0001f)); // 재장전 (25단계)
        }

        /// <summary>초과 피해 이월 (30단계): 살아 있는 적에게 똑같이 나눔. 남은 적이 없으면 다음 웨이브로 (다음 웨이브까지만)</summary>
        void SpreadOverkill(int amount)
        {
            var alive = AliveEnemies().ToList();
            if (alive.Count == 0)
            {
                if (Wave < WaveCount - 1) OverkillCarry = (int)Math.Min(MaxHitDamage, (long)OverkillCarry + amount);
                return;
            }
            int each = Math.Max(1, amount / alive.Count);
            sources.Push(CardLibrary.Cast);
            try { foreach (var e in alive) DealDamage(e, each, DamageType.None, null, raw: true); }
            finally { sources.Pop(); }
        }

        /// <summary>다음 웨이브의 적이 나왔을 때: 이월해 둔 초과 피해를 나눠 맞힘</summary>
        void CastilOnWaveStart()
        {
            if (OverkillCarry <= 0) return;
            int n = OverkillCarry;
            OverkillCarry = 0;
            SpreadOverkill(n);
            if (OverkillCarry > 0 && Wave >= WaveCount - 1) OverkillCarry = 0;
        }

        // ───────── 파생 카드 [밀도 증가] ─────────
        /// <summary>[밀도 증가]가 뽑혀서 터짐: 응집 (30단계 연쇄 응집), 관통탄 · 각인 · 조준경, 도화선, 자동 장전</summary>
        public void DensityBurst()
        {
            int lv = CastLevel;
            AddOvercharge(CastilProf.DensityGain(lv, Overcharge));
            DensityBursts++;
            PierceTimer += CastilProf.PierceSeconds(lv); // 남아 있으면 그대로 연장
            BarrelEngraveBonus += CastilProf.BarrelEngrave(lv);
            CaseEngraveBonus += CastilProf.CaseEngrave(lv);
            if (CastilProf.ScopeMul(lv) > 1f)
            {
                var mark = LowestHpEnemy();
                if (mark != null && mark != ScopeTarget) UnitNote?.Invoke(mark, "조준");
                ScopeTarget = mark;
            }
            if (CannonBoost > 0f) CannonBoost += CastilProf.PowderFuse(lv, PowderEpi); // 도화선 (화약 증량 20단계)
            if (CastilProf.AutoLoad(lv) && DensityBursts % CastilProf.AutoLoadEvery == 0) AutoLoad();
        }

        /// <summary>장전 사격 30단계 자동 장전: 장전 사격 1장을 뽑을 패 → 버림 더미 순으로 찾아 손으로 (드로우 취급). 강화 후면 손에 넣지 않고 코스트 없이 바로 발동</summary>
        void AutoLoad()
        {
            if (!HasCharacter(CardLibrary.Cast) || Result != BattleResult.None) return;
            var c = Deck.FirstOrDefault(x => x.Def.Id == "c_load");
            DrawSource src = DrawSource.DeckPick;
            if (c != null) Deck.Remove(c);
            else
            {
                c = Discard.FirstOrDefault(x => x.Def.Id == "c_load");
                if (c == null) return;
                Discard.Remove(c);
                src = DrawSource.DiscardPick;
            }
            sources.Push(CardLibrary.Cast);
            int savedFrame = cardFrameDepth;
            try
            {
                if (!IsEpiphany(c.Def)) { Receive(c, src); return; }
                c.Zone = Zone.Limbo;
                var castil = Allies.FirstOrDefault(a => a.Char.Id == CardLibrary.Cast);
                if (castil != null) UnitNote?.Invoke(castil, "자동 장전");
                cardFrameDepth = sources.Count; // 카드 효과 (잔향 산란)
                int times = CastilProf.DoubleFire(CastLevel) ? 2 : 1; // 0코스트라 두 번 쏘기
                for (int i = 0; i < times && Result == BattleResult.None; i++) c.Def.OnPlay?.Invoke(this, c);
                c.Zone = Zone.Discard;
                Discard.Add(c);
            }
            finally { cardFrameDepth = savedFrame; sources.Pop(); }
        }

        /// <summary>카스틸 효과로 [밀도 증가]를 뽑을 패에 (한 번에 MaxDensityPerAdd장까지)</summary>
        void AddDensity(int n)
        {
            if (n <= 0) return;
            sources.Push(CardLibrary.Cast);
            try { AddToDeck(CardLibrary.DensityCard, Math.Min(n, MaxDensityPerAdd)); }
            finally { sources.Pop(); }
        }

        // ───────── 패시브 · 두 번 쏘기 ─────────
        /// <summary>카스틸 카드를 손에서 쓸 때 효과 횟수. 25단계: 코스트를 한 번 더 낼 수 있으면 내고 2번 (0코스트는 언제나 2번)</summary>
        int CastilTimes(CardInstance c, float cost)
        {
            if (c.Def.Owner != CardLibrary.Cast || c.Def.IsDerivative || !CastilProf.DoubleFire(CastLevel)) return 1;
            if (cost > 0)
            {
                if (Cost + 0.0001f < cost) return 1;
                Cost -= cost;
                OnCostSpent();
            }
            return 2;
        }

        /// <summary>카드를 손에서 쓴 뒤: 패시브 15단계 (파생 카드가 아닌 카드 → 밀도 증가 1장), 10단계 (필살기 → 1장)</summary>
        void CastilAfterPlay(CardDef used)
        {
            if (used == null || !HasCharacter(CardLibrary.Cast)) return;
            int lv = CastLevel;
            if (!used.IsDerivative && !used.IsCurse && !used.IsJunk) AddDensity(CastilProf.CardDensity(lv));
            if (used.IsLeaderCard) AddDensity(CastilProf.UltDensity(lv));
        }

        /// <summary>리더 스킬을 쓴 뒤: 패시브 10단계 → 밀도 증가 1장</summary>
        void CastilAfterLeader()
        {
            if (HasCharacter(CardLibrary.Cast)) AddDensity(CastilProf.UltDensity(CastLevel));
        }

        /// <summary>파생 카드가 소멸할 때: 패시브 20단계 (2장마다 밀도 증가 1장)</summary>
        void CastilOnDerivativeExhausted()
        {
            int per = CastilProf.ExhaustPerDensity(CastLevel);
            if (per <= 0 || !HasCharacter(CardLibrary.Cast)) return;
            if (++castExhaustCount % per == 0) AddDensity(1);
        }

        /// <summary>카드가 손에 들어올 때: 약점 저격 30단계 (뽑혀 들어오면 체력이 가장 적은 적에게 감전)</summary>
        void CastilOnEnterHand(CardInstance c, DrawSource src)
        {
            if (c.Def.Id != "c_shock" || src == DrawSource.Generated || !HasCharacter(CardLibrary.Cast)) return;
            float sec = CastilProf.ShockOnDraw(CastLevel, IsEpiphany(c.Def));
            if (sec <= 0f) return;
            sources.Push(CardLibrary.Cast);
            try { ApplyStatus(LowestHpEnemy(), Status.Shock, sec); }
            finally { sources.Pop(); }
        }

        void TickCastil(float dt)
        {
            if (PierceTimer > 0f) PierceTimer = Math.Max(0f, PierceTimer - dt);
            if (shockReturns.Count == 0) return;
            for (int i = shockReturns.Count - 1; i >= 0; i--)
            {
                var r = shockReturns[i];
                r.Left -= dt;
                if (r.Left > 0f) continue;
                shockReturns.RemoveAt(i);
                ReturnShock(r.Card);
                if (Result != BattleResult.None) return;
            }
        }

        /// <summary>되돌이 (약점 저격 15단계): 버림 더미(또는 뽑을 패)의 그 카드를 손으로 (드로우 취급). 손에 있는 동안 감전 없음</summary>
        void ReturnShock(CardInstance c)
        {
            if (c == null || !HasCharacter(CardLibrary.Cast)) return;
            DrawSource src;
            if (c.Zone == Zone.Discard && Discard.Remove(c)) src = DrawSource.DiscardPick;
            else if (c.Zone == Zone.Deck && Deck.Remove(c)) src = DrawSource.DeckPick;
            else return; // 이미 손에 있거나 소멸 · 처리 중
            sources.Push(CardLibrary.Cast);
            try { Receive(c, src); }
            finally { sources.Pop(); }
            if (c.Zone == Zone.Hand) c.ReturnedShot = true;
        }

        /// <summary>카스틸 칸에 띄우는 상태 (UI): 응집 · 예열 단 · 각인 · 관통탄 · 연속 장전</summary>
        public string CastilStatusText()
        {
            var parts = new List<string>();
            int lv = CastLevel;
            int tiers = PreheatTiersNow;
            if (Overcharge > 0)
                parts.Add($"탄약 응집 {Overcharge}" + (tiers > 0 ? $" (포신 예열 {(tiers > 1 ? tiers + "단 " : "")}+{CastilProf.Pct(tiers * CastilProf.PreheatPct(lv))}{(CastilProf.PreheatAllCards(lv) ? "" : ", 장전 사격만")})" : ""));
            if (BarrelEngraveBonus > 0) parts.Add($"포신 각인 +{BarrelEngraveBonus}");
            if (CaseEngraveBonus > 0) parts.Add($"탄피 각인 +{CaseEngraveBonus}");
            if (LoadStackBonus > 0) parts.Add($"연속 장전 +{LoadStackBonus}");
            if (PierceTimer > 0f) parts.Add($"관통탄 {PierceTimer:0.0}초");
            if (CannonCasing > 0f) parts.Add($"탄피 +{CastilProf.Pct(CannonCasing)}");
            return string.Join(" · ", parts);
        }
    }
}
