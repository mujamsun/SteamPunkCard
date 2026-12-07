using System.Linq;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 기본 오토 (코드로 작성, 수정 불가). 플레이어가 짜는 오토는 RuleAutoPlayer.
    /// 2026-11-20에 기본덱(콜스틴 리더 · 마리엔 · 로제타 · 카스틸) 기준으로 새로 짬. 다른 전투원이 섞인 파티도 그대로 돌아감.
    ///
    /// 한 번에 카드 1장 (0.45초마다). 위에서부터 먼저 해당하는 것을 사용:
    ///  0. 리더 스킬이 준비됐으면 사용. 손패가 찼으면 (7장 이상) 그 전에 공격 카드부터, 콜스틴은 손에 전파 증폭이 있으면 먼저 써서 우회 통신에 얹음
    ///  1. 전파 증폭이 걸려 있으면 콜스틴의 드로우 카드에 먼저 씀
    ///  2. 파생 카드
    ///  3. 급한 회복
    ///  4. 필살기 (전탄 발사 · 난망질)
    ///  5. 손패가 찼거나 코스트가 15 이상이면 공격 카드부터
    ///  6. 엔진 (코스트 · 드로우): 로제타 → 콜스틴 → 마리엔
    ///  7. 공격 준비 (약점 저격 → 화약 증량 → 장전 사격)
    ///  8. 그 밖 (셔플 · 리셔플 · 손패가 한도에 닿으면 싼 카드부터)
    ///
    /// 드로우가 많은 파티는 뽑는 속도가 내는 속도(0.45초에 1장)보다 빨라서 손패가 금방 참.
    /// 이때 드로우 카드와 리더 스킬만 돌리면 공격 카드가 손에서 밀려 한 번도 안 나가므로 (2026-11-20 시뮬레이션), 손패가 차면 공격이 먼저
    /// </summary>
    public class AutoPlayer : IAutoBrain
    {
        public float Interval = 0.45f;
        /// <summary>손패 소멸까지 이만큼(초) 남으면 남은 손패를 버리기 명령으로 버림</summary>
        public const float PurgeDiscardAt = 0.3f;
        float timer;

        public string Name => "기본 오토";

        public void Update(Battle b, float dt)
        {
            if (b.Result != BattleResult.None) return;

            if (b.CurrentChoice is JokerChoice) { b.ResolveJoker(PickJoker(b)); return; }
            if (b.CurrentChoice is DivineChoice dc) { b.ResolveDivine(RecommendDivine(dc.Card)); return; }
            if (b.CurrentChoice is DiscardPickChoice) { b.ResolveDiscardPick(PickDiscard(b)); return; }

            // 최종 보스 (아멜칸토) 손패 소멸 예고: 그 사이에 낼 수 있는 만큼 내고, 터지기 직전에 남은 손패를 버려서 버린 패로 살림
            if (b.PurgeTimer > 0f && b.PurgeTimer <= PurgeDiscardAt && b.Hand.Count > 0 && b.DiscardReady)
            {
                b.DiscardCommand();
                return;
            }

            timer -= dt;
            if (timer > 0f) return;
            timer = Interval;

            // 저주: 손에 있는 동안 코스트 회복 · 드로우가 절반씩 느려지므로 낼 수 있으면 바로 냄 (2026-11-29)
            var curse = b.Hand.FirstOrDefault(c => c.Def.IsCurse && b.CanPlay(c));
            if (curse != null) { b.Play(curse); return; }

            if (TryLeader(b)) return;

            var card = Choose(b);
            if (card != null) b.Play(card);
        }

        /// <summary>과적 압쇄로 버릴 카드: 저주 → 버려질 때 효과가 있는 카드 → 가장 싼 카드</summary>
        public static CardInstance PickDiscard(Battle b) =>
            b.Hand.FirstOrDefault(c => c.Def.IsCurse)
            ?? b.Hand.FirstOrDefault(c => c.Def.OnDiscard != null)
            ?? b.Hand.OrderBy(c => b.EffectiveCost(c)).FirstOrDefault();

        static CardInstance Find(Battle b, string id) => b.Hand.FirstOrDefault(c => c.Def.Id == id && b.CanPlay(c));

        static bool IsLeader(Battle b, string id) => b.Leader != null && b.Leader.Id == id;

        /// <summary>손패가 참 (자연 드로우 기본 한도 7장 이상): 더 뽑는 것보다 손에 있는 공격 카드를 내는 게 먼저</summary>
        static bool Crowded(Battle b) => b.Hand.Count >= BattleConfig.BaseHandLimit;

        static bool CannonInHand(Battle b) => b.Hand.Any(c => c.Def.Id == "c_cannon");

        /// <summary>손에 있는 난망질이 연료 조건을 채움 (코스트만 모이면 됨)</summary>
        static bool HammerArmed(Battle b) => b.Fuel >= BattleConfig.HammerFuelNeed && b.Hand.Any(c => c.Def.Id == "b_hammer");

        /// <summary>필살기에 낼 코스트를 모으는 중이면 코스트가 드는 다른 카드를 아낌</summary>
        static bool Saving(Battle b) => (b.Overcharge >= 6 && CannonInHand(b)) || HammerArmed(b);

        // ───────── 0. 리더 스킬 ─────────
        /// <summary>리더 스킬을 쓰거나, 쓰기 직전에 먼저 낼 카드를 냄. 이번 차례를 썼으면 true</summary>
        static bool TryLeader(Battle b)
        {
            if (!b.LeaderReady) return false;

            // 손패가 찼으면 리더 스킬보다 공격 카드 먼저 (나유시우스는 아래에서 따로: 리셔플은 손패를 돌려보내니 손패 장수와 상관없이)
            if (Crowded(b) && !Saving(b) && b.Leader.Id != CardLibrary.Nayu)
            {
                var atk = Attack(b, CannonInHand(b));
                if (atk != null) { b.Play(atk); return true; }
            }

            switch (b.Leader.Id)
            {
                case CardLibrary.Cols:
                {
                    // 우회 통신은 코스트 없이 색 효과가 터지는 드로우라, 전파 증폭을 얹으면 드로우와 색 효과가 1번씩 더 나옴 (손에 있는 만큼 전부)
                    var amp = Find(b, "k_amp");
                    if (amp != null) { b.Play(amp); return true; }
                    break;
                }
                case CardLibrary.Mari:
                    // 긴급 의료보급은 회복이 중심이라 모든 아군 체력이 80% 이상이면 아껴 둠
                    if (HoldMarienLeader(b)) return false;
                    break;
                case CardLibrary.Beast:
                {
                    // 난망질 전에 첫 대상(체력이 가장 적은 적)에게 균열부터
                    var crack = CrackBeforeHammer(b, 0);
                    if (crack != null) { b.Play(crack); return true; }
                    break;
                }
                case CardLibrary.Luci:
                {
                    // 등가 역전은 (체력 + 보호막) 합계라 직전에 보호막을 올리면 그만큼 피해가 늘어남.
                    // 대상이 행동 게이지가 가장 높은 적이고 아직 동결이 아니면 정적 변심으로 동결(참격 약점) + 게이지 뒤집기부터
                    var prep = LucifPrep(b);
                    if (prep != null) { b.Play(prep); return true; }
                    break;
                }
                case CardLibrary.Spil:
                {
                    // 효과 확장은 지금 걸린 지속 효과만 2배로 함 → 꺼진 스필디 카드가 손에 있으면 먼저 켜고, 2배로 할 효과가 없으면 아껴 둠
                    var off = SpildiOffCard(b);
                    if (off != null) { b.Play(off); return true; }
                    if (UnamplifiedBuffs(b) == 0) return false;
                    break;
                }
                case CardLibrary.Nayu:
                {
                    // 리셔플은 손패를 덱으로 돌려보내니, 낼 수 있는 공격 카드는 먼저 씀
                    // (드로우가 많은 파티는 리셔플이 몇 초마다 돌아와서, 이게 없으면 공격 카드를 계속 덱으로 돌려보내기만 함)
                    var atk = Find(b, "c_shock") ?? Find(b, "c_load") ?? (b.Overcharge >= 6 ? Find(b, "c_cannon") : null);
                    if (atk != null) { b.Play(atk); return true; }
                    var shuffle = b.Hand.FirstOrDefault(c => c.Def.Id == "n_shuffle");
                    if (shuffle != null) b.MoveInHand(shuffle, 0); // 셔플을 맨 왼쪽에 두면 다시 손으로 돌아옴
                    break;
                }
            }
            b.UseLeader();
            return true;
        }

        /// <summary>등가 역전 직전에 낼 카드: 정적 변심(대상이 게이지 최고 적 · 동결 아님 · 게이지 50% 이상) → 결손 환산(보호막 합계 60 이상)</summary>
        static CardInstance LucifPrep(Battle b)
        {
            var target = b.CurrentTarget();
            var top = b.HighestGaugeEnemy();
            if (target != null && top == target && !target.Statuses.ContainsKey(Status.Freeze) && target.Gauge >= target.GaugeMax * 0.5f)
            {
                var st = Find(b, "l_static");
                if (st != null) return st;
            }
            var def = Find(b, "l_deficit");
            return def != null && DeficitGain(b, def) >= 60 ? def : null;
        }

        /// <summary>결손 환산을 지금 쓰면 모든 아군이 얻는 보호막 합계 (치유증폭 전)</summary>
        static int DeficitGain(Battle b, CardInstance c) => b.AliveAllies().Sum(a => CardLibrary.DeficitShield(a, b.IsEpiphany(c.Def)));

        static bool HoldMarienLeader(Battle b)
        {
            var low = b.LowestAlly();
            return low == null || low.HpRatio >= 0.8f;
        }

        /// <summary>난망질 직전에 쓸 설상가상. 첫 대상에게 균열이 없고, 쓰고 나서도 난망질에 낼 코스트(keepCost)가 남을 때만</summary>
        static CardInstance CrackBeforeHammer(Battle b, int keepCost)
        {
            var low = b.LowestHpEnemy();
            if (low == null || low.Statuses.ContainsKey(Status.Crack)) return null;
            var crack = Find(b, "b_crack");
            return crack != null && b.Cost - b.EffectiveCost(crack) >= keepCost ? crack : null;
        }

        // ───────── 카드 고르기 ─────────
        static CardInstance Choose(Battle b)
        {
            bool colsLeader = IsLeader(b, CardLibrary.Cols);
            bool nayuLeader = IsLeader(b, CardLibrary.Nayu);
            bool beastLeader = IsLeader(b, CardLibrary.Beast);
            bool handFull = b.Hand.Count >= b.HandLimit;
            bool crowded = Crowded(b);

            // 1. 전파 증폭이 걸려 있으면 콜스틴의 드로우 카드에 먼저 (늘어난 드로우에도 방전 회로의 색 효과가 붙음).
            //    콜스틴이 리더고 우회 통신이 곧 돌아오면, 다른 노랑 카드가 증폭을 가져가지 않게 잠깐 아낌
            // 0.5 비스티: 체력 1로 버티는 적이 있으면 연료 카드부터 (2026-11-20 막타 금지 때 추가, 막타 금지를 뺀 뒤에는 거의 안 걸림).
            //     뽑을 패와 버린 패가 비면 0코스트 드로우 카드가 자기 자신만 계속 다시 뽑아서, 이게 없으면 연료 카드까지 차례가 안 옴
            if (b.HasCharacter(CardLibrary.Beast) && b.Fuel < BattleConfig.HammerFuelNeed && b.AliveEnemies().Any(e => e.Hp + e.Shield <= 1))
            {
                var fuel = Find(b, "b_fuel") ?? (b.Cost >= 5f ? Find(b, "b_boost") : null) ?? Find(b, "b_crack");
                if (fuel != null) return fuel;
            }

            bool holdYellow = false;
            if (b.AmpDraw > 0)
            {
                var own = Find(b, "k_order") ?? Find(b, "k_signal") ?? Find(b, "k_bypass");
                if (own != null) return own;
                holdYellow = colsLeader && b.LeaderAlive && b.LeaderCooldown <= 4f && !handFull;
            }
            CardInstance F(string id)
            {
                var c = Find(b, id);
                return c != null && holdYellow && c.Def.Color == CardColor.Yellow ? null : c;
            }

            // 2. 파생 카드 (0코스트, 드로우 포함). 이소카 완전 수복도 0코스트에 넘친 회복이 보호막이 되니 바로
            foreach (var id in new[] { CardLibrary.TripleId, CardLibrary.FullRepairId, "d_trick", "d_deal", "d_redraw", "d_press", "d_revi" })
            {
                var d = F(id);
                if (d != null) return d;
            }

            // 3. 급한 회복
            var low = b.LowestAlly();
            if (low != null && low.HpRatio < 0.5f)
            {
                int hurt = b.Allies.Count(a => a.Alive && a.HpRatio < 0.7f);
                // 마리엔: 긴급 의료보급(뽑을 패의 캡슐을 전부 터뜨림), 방열 커튼(보호막 + 캡슐을 맨 위에)
                var heal = hurt >= 2 ? Find(b, "m_kit") ?? Find(b, "s_link") ?? Find(b, "m_curtain") : Find(b, "m_curtain") ?? Find(b, "m_kit");
                if (heal != null) return heal;
            }
            // 이소카 연쇄 수복 (지속 회복, 다음 장을 끌어옴): 체력이 조금 빠진 아군에게 지속 회복이 없으면 1장, 많이 빠졌으면 3개까지 겹침.
            // 불사 연결 중에는 버린 패에서도 돌아오고 회복량이 늘어나니 더 적극적으로
            if (low != null)
            {
                bool linked = b.LinkTimer > 0f;
                bool want = (low.HpRatio < 0.8f && low.Hots.Count == 0)
                            || (low.HpRatio < (linked ? 0.75f : 0.55f) && low.Hots.Count < 3);
                if (want) { var chain = Find(b, "s_chain"); if (chain != null) return chain; }
            }

            // 3.5 루시프: [반전]이 비어 있으면 채움. 게이지가 60% 넘은 적은 뒤집음 (낮을 때 쓰면 오히려 빨라짐)
            if (b.Inversion == 0) { var inv = Find(b, "l_invert"); if (inv != null) return inv; }
            {
                var top = b.HighestGaugeEnemy();
                if (top != null && top.Gauge >= top.GaugeMax * 0.6f) { var st = Find(b, "l_static"); if (st != null) return st; }
            }

            // 4. 필살기: 전탄 발사는 탄약 응집이 충분히 쌓였을 때
            bool cannonInHand = CannonInHand(b);
            if (b.Overcharge >= 6)
            {
                var cannon = Find(b, "c_cannon");
                if (cannon != null) return cannon;
            }
            // 난망질: 연료가 찼으면 설상가상(첫 대상에게 균열) → 난망질
            var hammerInHand = b.Hand.FirstOrDefault(c => c.Def.Id == "b_hammer");
            bool hammerArmed = HammerArmed(b);
            if (hammerArmed)
            {
                var crack = CrackBeforeHammer(b, b.EffectiveCost(hammerInHand));
                if (crack != null) return crack;
                if (b.CanPlay(hammerInHand)) return hammerInHand;
            }

            // 등가 역전 (루시프가 리더가 아닐 때의 5코스트 필살기): 결손 환산으로 보호막을 올린 뒤
            if (!IsLeader(b, CardLibrary.Luci))
            {
                var eq = Find(b, "l_equal");
                if (eq != null)
                {
                    var prep = LucifPrep(b);
                    if (prep != null && b.Cost - b.EffectiveCost(prep) >= b.EffectiveCost(eq)) return prep;
                    return eq;
                }
            }

            bool saving = Saving(b);

            // 5. 손패가 찼거나 코스트가 기준선(15) 이상이면 더 모을 이유가 없으니 엔진 카드보다 공격 먼저
            //    (드로우 · 코스트 엔진이 스스로 돌아가는 파티는 이게 없으면 엔진 카드만 계속 쓰고 공격을 안 함)
            if (b.Cost >= BattleConfig.CostSoftCap || (crowded && !saving))
            {
                var atk = Attack(b, cannonInHand);
                if (atk != null) return atk;
            }

            // 6. 엔진
            // 로제타: 오버클럭은 꺼져 있으면 바로, 기관 최신화(파생 카드가 소멸할 때마다 코스트 회복)는 꺼져 있을 때, 밸브 개방은 코스트가 넉넉하지 않을 때
            // (2026-12-05: 로제타 카드는 무엇을 쓰든 패시브로 1장 드로우 · 코스트 1 회복 · 최신 기관 1장)
            if (b.OverclockTimer <= 0f) { var oc = Find(b, "r_overclock"); if (oc != null) return oc; }
            // 스필디 (0코스트, 강화되면 1장 드로우): 꺼진 지속 효과 카드는 바로, 켜져 있어도 아군 지속 효과가 4초 안에 끝나면 아무 스필디 카드로 기간 갱신.
            // 효과 확장(리더가 아닐 때의 필살기)은 아직 2배가 안 된 지속 효과가 2개 이상일 때
            {
                var sp = SpildiOffCard(b);
                if (sp != null) return sp;
                if (!IsLeader(b, CardLibrary.Spil) && UnamplifiedBuffs(b) >= 2) { var ex = Find(b, "p_extend"); if (ex != null) return ex; }
                if (SoonestBuffEnd(b) <= 4f)
                {
                    var renew = Find(b, "p_inner") ?? Find(b, "p_echo") ?? Find(b, "p_critical");
                    if (renew != null) return renew;
                }
            }
            if (b.UpdateTimer <= 0f) { var update = F("r_update"); if (update != null) return update; }
            // 손패가 찼을 때는 코스트가 바닥일 때만 밸브 개방을 먼저 (드로우는 이미 넘치니 콜스틴의 드로우 카드가 먼저)
            if (b.Cost < (crowded ? 4f : 10f)) { var v = F("r_valve"); if (v != null) return v; }
            { var draw = F("n_draw"); if (draw != null) return draw; }

            // 콜스틴: 드로우 1장마다 짤딜, 뽑은 카드 색마다 코스트 1로 추가 효과 → 남는 코스트를 쓰는 곳.
            // 전파 증폭은 얹을 드로우 카드가 손에 있을 때 (리더면 우회 통신에 얹으려고 들고 있다가, 손이 차면 사용)
            if (!saving)
            {
                bool ownDrawInHand = b.Hand.Any(c => c.Def.Id == "k_signal" || c.Def.Id == "k_order" || c.Def.Id == "k_bypass");
                if (ownDrawInHand || !colsLeader || handFull) { var amp = Find(b, "k_amp"); if (amp != null) return amp; }
                { var sig = F("k_signal"); if (sig != null) return sig; }
                { var by = F("k_bypass"); if (by != null) return by; } // 리더가 아닐 때의 1코스트 필살기
                // 대량 발주는 아군이 코스트를 쓸수록 싸지니 2 이하로 내려가면 사용. 코스트가 넉넉하면 바로
                var order = F("k_order");
                if (order != null && (b.EffectiveCost(order) <= 2 || b.Cost >= 10f)) return order;
            }
            if (crowded && b.Cost < 10f) { var v = F("r_valve"); if (v != null) return v; }

            { var joker = F("n_joker"); if (joker != null) return joker; } // 2026-11-21: 0코스트라 코스트를 모으는 중에도
            // 압력 조절: 1장 뽑고 그 카드를 공짜로 만드니 낼 수 있으면 사용 (강화되면 0코스트라 필살기 코스트를 모으는 중에도)
            { var t = F("r_tune"); if (t != null && (!saving || b.EffectiveCost(t) == 0)) return t; }

            if (!saving)
            {
                // 마리엔: 방호 강화가 꺼져 있으면 먼저 켜고, 응급 준비로 캡슐을 넣음 (캡슐은 뽑히면 회복 + 드로우)
                if (b.GuardTimer <= 0f) { var g = Find(b, "m_guard"); if (g != null) return g; }
                { var aid = Find(b, "m_aid"); if (aid != null) return aid; }

                // 비스티 연료: 연료 주입은 바로, 과급유는 추가 소모 4를 다 채울 수 있을 때 (코스트 5 이상),
                // 설상가상은 균열을 살리려고 연료가 거의 찼을 때 (리더가 아닌데 난망질이 손에 없으면 연료용으로 바로)
                { var fuel = F("b_fuel"); if (fuel != null) return fuel; }
                if (b.Cost >= 5f) { var boost = Find(b, "b_boost"); if (boost != null) return boost; }
                if (b.Fuel >= BattleConfig.HammerFuelNeed - BattleConfig.CrackFuelGain || (!beastLeader && hammerInHand == null))
                {
                    var crack = Find(b, "b_crack");
                    if (crack != null) return crack;
                }

                // 7. 공격 준비. 보스의 광역 공격이 다가오면 방열 커튼 먼저
                var boss = b.Enemies.FirstOrDefault(e => e.IsBoss && e.Alive);
                if (boss != null && boss.Actions % 3 == 2 && boss.Gauge > boss.GaugeMax * 0.6f)
                {
                    var curtain = Find(b, "m_curtain");
                    if (curtain != null) return curtain;
                }
                // 루시프: 아군이 많이 다쳤으면 결손 환산, [반전]은 1 이하일 때 하나 더
                { var def = Find(b, "l_deficit"); if (def != null && DeficitGain(b, def) >= 150) return def; }
                if (b.Inversion <= 1) { var inv = Find(b, "l_invert"); if (inv != null) return inv; }
                var atk = Attack(b, cannonInHand);
                if (atk != null) return atk;
            }

            // 8. 셔플: 나유시우스가 리더면 리셔플용으로 들고 있다가 손이 거의 비었을 때만, 아니면 손패가 3장 이상일 때 바로 사용
            if (nayuLeader ? b.Hand.Count <= 2 && b.LeaderCooldown > 20f : b.Hand.Count >= 3)
            {
                var sh = F("n_shuffle");
                if (sh != null) return sh;
            }

            // 리셔플이 리더 스킬이 아니면 6코스트 일반 카드: 코스트가 넉넉할 때 사용
            if (!nayuLeader && b.Cost >= 8f) { var rs = F("n_reshuffle"); if (rs != null) return rs; }

            // 손패가 자연 드로우 한도에 닿으면 드로우가 멈추니, 남는 카드 중 가장 싼 것부터 사용 (필살기는 모아 둔 경우 제외)
            if (handFull)
            {
                var spill = b.Hand.Where(c => b.CanPlay(c) && !(c.Def.Id == "c_cannon" && b.Overcharge < 6))
                    .OrderBy(c => b.EffectiveCost(c)).FirstOrDefault();
                if (spill != null) return spill;
            }
            return null;
        }

        /// <summary>
        /// 카스틸 공격 카드. 약점 저격(피해 + 감전 + 탄약 응집 2) → 대상이 감전이면 장전 사격(관통 약점) → 화약 증량 → 장전 사격.
        /// 전탄 발사가 손에 없으면 탄약 응집을 9 넘게 쌓을 이유가 적어서 화약 증량은 9 미만일 때만
        /// </summary>
        static CardInstance Attack(Battle b, bool cannonInHand)
        {
            var shock = Find(b, "c_shock");
            if (shock != null) return shock;
            var load = Find(b, "c_load");
            var target = b.CurrentTarget();
            if (load != null && target != null && target.Statuses.ContainsKey(Status.Shock)) return load;
            if (b.Overcharge < 9 || cannonInHand) { var comp = Find(b, "c_compress"); if (comp != null) return comp; }
            return load;
        }

        // ───────── 스필디 ─────────
        /// <summary>카드가 거는 아군 전체 지속 효과 (없으면 null). 규칙 오토의 "이 카드의 지속 효과가 꺼져 있을 때"에도 씀</summary>
        public static PartyBuff? BuffOfCard(string id)
        {
            switch (id)
            {
                case "r_overclock": return PartyBuff.Overclock;
                case "r_update": return PartyBuff.EngineUpdate;
                case "m_guard": return PartyBuff.Guard;
                case "s_link": return PartyBuff.Link;
                case CardLibrary.FullRepairId: return PartyBuff.FullRepair;
                case "p_inner": return PartyBuff.Inner;
                case "p_echo": return PartyBuff.Echo;
                case "p_critical": return PartyBuff.Critical;
                default: return null;
            }
        }

        /// <summary>걸려 있는 아군 전체 지속 효과 중 가장 빨리 끝나는 것의 남은 시간 (하나도 없으면 무한대)</summary>
        public static float SoonestBuffEnd(Battle b)
        {
            float min = float.PositiveInfinity;
            foreach (var k in b.ActivePartyBuffs()) min = System.Math.Min(min, b.BuffRemaining(k));
            return min;
        }

        /// <summary>아직 효과 확장을 받지 않은 아군 전체 지속 효과 수</summary>
        static int UnamplifiedBuffs(Battle b) => b.ActivePartyBuffs().Count(k => !b.IsAmplified(k));

        /// <summary>손에 있는 스필디 카드 중 지속 효과가 꺼져 있는 것 (잔향 산란 → 내실 강화 → 임계 가압)</summary>
        static CardInstance SpildiOffCard(Battle b)
        {
            foreach (var id in new[] { "p_echo", "p_inner", "p_critical" })
            {
                var c = Find(b, id);
                if (c != null && b.BuffRemaining(BuffOfCard(id).Value) <= 0f) return c;
            }
            return null;
        }

        static CardInstance PickJoker(Battle b)
        {
            var pool = b.Deck.Concat(b.Discard).ToList();
            if (pool.Count == 0) return null;
            // 2026-11-21: 가져온 카드는 0코스트가 되고 원래 코스트만큼 코스트를 돌려주니 전탄 발사 → 가장 비싼 카드
            return pool.FirstOrDefault(c => c.Def.Id == "c_cannon")
                   ?? pool.OrderByDescending(c => b.BaseCost(c.Def)).First();
        }

        public DivineKind PickDivine(CardDef def) => RecommendDivine(def);

        public static DivineKind RecommendDivine(CardDef def)
        {
            if (def.ForcedDivine != DivineKind.None) return def.ForcedDivine;
            if (def.DamageType != DamageType.None) return DivineKind.Power;
            return DivineKind.CostCut; // 2026-12-05: 추가 드로우 삭제 → 드로우 카드도 코스트 절감
        }
    }
}
