using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 기본덱 개편 점검 (2026-12-05). UnityEngine을 쓰지 않아 콘솔(_balance_sim, `Sim.dll rework`)과 에디터 배치 모드 양쪽에서 돎.
    /// 1) 새 규칙이 카드 설명대로 작동하는지 하나씩
    ///    로제타 패시브 · 최신 기관 · 기관 최신화 / 마리엔 방호 강화 / 카스틸 밀도 증가 · 약점 저격 / 콜스틴 진공관 · 대량 발주 / 스필디 연동
    /// 2) 기본 전투 튜토리얼의 대본(덱 순서 · 단계마다 손에 있어야 하는 카드)이 그대로 진행되는지
    /// 3) 기본덱 자동 여정 (오토, 고정 5전): 승률 · 보스전 시간 · 멈춤 여부
    /// </summary>
    public static class ReworkCheck
    {
        static int fails;
        static Action<string> log;

        static void Check(bool ok, string what)
        {
            if (ok) return;
            fails++;
            log("  실패: " + what);
        }

        static void Touch()
        {
            CardLibrary.AllDerivatives().ToList();
            var _ = CardLibrary.EngineCard; _ = CardLibrary.CapsuleCard; _ = CardLibrary.FullRepairCard; _ = CardLibrary.DensityCard;
            var __ = Equipment.All; var ___ = CardLibrary.Tubes;
        }

        /// <summary>전투원 id 목록으로 전투를 만듦 (프로토타입 덱: 카드 전부 원래 장수). 시작 손패 없이, 적은 움직이지 않게</summary>
        static Battle Make(string[] ids, string leader, int seed = 7)
        {
            var run = RunState.FromIds(ids, leader);
            var b = Battle.CreatePrototype(seed, run);
            b.EnemiesHold = true;
            foreach (var e in b.Enemies) { e.MaxHp = 100000; e.Hp = 100000; e.WeakType = DamageType.None; e.ResistType = DamageType.None; }
            b.Cost = 10f;
            return b;
        }

        static CardInstance Take(Battle b, string id)
        {
            var c = b.Deck.FirstOrDefault(x => x.Def.Id == id) ?? b.Discard.FirstOrDefault(x => x.Def.Id == id);
            if (c == null) return b.Hand.FirstOrDefault(x => x.Def.Id == id);
            b.Deck.Remove(c); b.Discard.Remove(c);
            c.Zone = Zone.Hand;
            b.Hand.Add(c);
            return c;
        }

        /// <summary>뽑을 패에서 그 카드들을 맨 위로 (ids 순서대로 위에서부터)</summary>
        static void Top(Battle b, params string[] ids)
        {
            for (int i = ids.Length - 1; i >= 0; i--)
            {
                var c = b.Deck.FirstOrDefault(x => x.Def.Id == ids[i]);
                if (c == null) continue;
                b.Deck.Remove(c);
                b.Deck.Insert(0, c);
            }
        }

        static int InDeck(Battle b, string id) => b.Deck.Count(x => x.Def.Id == id);
        static bool Near(float a, float v) => Math.Abs(a - v) < 0.011f;

        public static int Run(int journeys, Action<string> logger)
        {
            fails = 0;
            log = logger;
            Touch();
            Units();
            TutorialScript();
            if (journeys > 0) Journeys(journeys);
            log($"기본덱 개편 점검 끝: 실패 {fails}건");
            return fails;
        }

        // ───────────────────────────── 1) 규칙 하나씩 ─────────────────────────────
        static void Units()
        {
            log("[규칙]");
            var rm = new[] { CardLibrary.Rose, CardLibrary.Mari };

            // 로제타 밸브 개방: 코스트 1 내고 2 회복 + 패시브 (1장 드로우, 코스트 1, 최신 기관 1장)
            {
                var b = Make(rm, CardLibrary.Mari);
                b.DeckInsertOverride = d => int.MaxValue; // 넣은 파생 카드는 맨 아래 (바로 뽑히지 않게)
                Top(b, "m_curtain");
                var v = Take(b, "r_valve");
                int hand = b.Hand.Count;
                float cost = b.Cost;
                Check(b.Play(v), "밸브 개방 사용");
                Check(Near(b.Cost, cost - 1 + 2 + 1), $"밸브 개방 코스트 {cost} → {b.Cost} (−1 +2 +패시브 1 이어야 함)");
                Check(b.Hand.Count == hand - 1 + 1 && b.Hand.Any(c => c.Def.Id == "m_curtain"), "밸브 개방: 패시브로 1장 드로우");
                Check(InDeck(b, CardLibrary.EngineId) == 1, $"밸브 개방: 최신 기관 {InDeck(b, CardLibrary.EngineId)}장 (1장이어야 함)");
            }
            // 강화된 밸브 개방: 0코스트, 3 회복, 최신 기관 2장 (패시브 1 + 강화 1)
            {
                var b = Make(rm, CardLibrary.Mari);
                b.DeckInsertOverride = d => int.MaxValue;
                Top(b, "m_curtain");
                var v = Take(b, "r_valve");
                b.ForceEpiphany(v.Def, false);
                float cost = b.Cost;
                b.Play(v);
                Check(Near(b.Cost, cost + 3 + 1), $"강화 밸브 개방 코스트 {cost} → {b.Cost} (+3 +패시브 1)");
                Check(InDeck(b, CardLibrary.EngineId) == 2, $"강화 밸브 개방: 최신 기관 {InDeck(b, CardLibrary.EngineId)}장 (2장)");
            }
            // 최신 기관: 뽑히면 바로 발동 (코스트 0.1) → 패시브 (1장 드로우 · 코스트 1), 덱에 더 넣지 않음
            {
                var b = Make(rm, CardLibrary.Mari);
                b.AddToDeck(CardLibrary.EngineCard, 1);
                Top(b, CardLibrary.EngineId, "m_aid");
                int hand = b.Hand.Count, ex = b.DerivativesExhausted;
                float cost = b.Cost;
                b.DrawOne(DrawSource.Natural);
                Check(b.Hand.Count == hand + 1 && b.Hand.Any(c => c.Def.Id == "m_aid"), "최신 기관: 손에 들어오지 않고 패시브로 1장 드로우");
                Check(Near(b.Cost, cost + 0.1f + 1f), $"최신 기관 코스트 {cost} → {b.Cost} (+0.1 +1)");
                Check(InDeck(b, CardLibrary.EngineId) == 0 && b.DerivativesExhausted == ex + 1, "최신 기관: 소멸하고 덱에 다시 생기지 않음");
            }
            // 압력 조절: 카드 효과로 뽑은 카드만 0코스트, 이어서 특성으로 뽑은 카드는 원래 코스트 (2026-12-27)
            {
                var b = Make(rm, CardLibrary.Mari);
                b.DeckInsertOverride = d => int.MaxValue;
                Top(b, "m_curtain", "m_guard");
                var t = Take(b, "r_tune");
                b.Play(t);
                var got = b.Hand.FirstOrDefault(c => c.Def.Id == "m_curtain");
                Check(got != null && b.EffectiveCost(got) == 0, "압력 조절: 카드 효과로 뽑은 방열 커튼이 0코스트");
                var second = b.Hand.FirstOrDefault(c => c.Def.Id == "m_guard");
                Check(second != null && b.EffectiveCost(second) == b.BaseCost(second.Def) && b.BaseCost(second.Def) > 0, "압력 조절: 이어서 특성으로 뽑은 방호 강화는 원래 코스트");
                Check(!b.TuneDrawing, "압력 조절: 표시가 남아 있음");
                // 다음 로제타 카드로 뽑은 카드는 공짜가 아님
                Top(b, "m_aid");
                b.Play(Take(b, "r_valve"));
                var aid = b.Hand.FirstOrDefault(c => c.Def.Id == "m_aid");
                Check(aid != null && b.EffectiveCost(aid) == 2, "밸브 개방으로 뽑은 카드는 원래 코스트");
            }
            // 기관 최신화: 10초 동안 파생 카드 소멸마다 코스트 0.05 (강화 15초 · 0.1), 끝나면 멈춤. 수치는 CardLibrary 값과 비교 (2026-12-05 같은 날 0.25 / 0.5에서 너프)
            {
                var b = Make(rm, CardLibrary.Mari);
                b.DeckInsertOverride = d => int.MaxValue;
                Top(b, "m_curtain");
                var u = Take(b, "r_update");
                Check(b.BaseCost(u.Def) == 1, "기관 최신화 1코스트");
                b.Play(u);
                Check(Near(b.UpdateTimer, 10f) && b.ActivePartyBuffs().Contains(PartyBuff.EngineUpdate), $"기관 최신화 {b.UpdateTimer}초 (10초 · 지속 효과 목록)");
                b.AddToDeck(CardLibrary.CapsuleCard, 1);
                Top(b, "d_capsule", "m_aid");
                float cost = b.Cost;
                b.DrawOne(DrawSource.Natural);
                Check(Near(CardLibrary.UpdateGain, 0.05f) && Math.Abs(b.Cost - cost - CardLibrary.UpdateGain) < 0.002f, $"기관 최신화: 캡슐 소멸에 코스트 {b.Cost - cost:0.###} (0.05)");
                b.Tick(10.5f);
                Check(b.UpdateTimer <= 0f, "기관 최신화 10초 뒤 종료");
                var u2 = Take(b, "r_update");
                b.ForceEpiphany(u2.Def, false);
                Check(b.BaseCost(u2.Def) == 0, "강화 기관 최신화 0코스트");
                b.Play(u2);
                Check(Near(b.UpdateTimer, 15f) && Math.Abs(b.UpdateGain - 0.1f) < 0.002f, $"강화 기관 최신화 {b.UpdateTimer}초 · {b.UpdateGain} (15초 · 0.1)");
            }
            // 오버클럭 (리더 스킬): 드로우 · 코스트는 패시브로만
            {
                var b = Make(rm, CardLibrary.Rose);
                b.DeckInsertOverride = d => int.MaxValue;
                b.LeaderCooldown = 0f;
                int hand = b.Hand.Count;
                float cost = b.Cost;
                Check(b.UseLeader(), "오버클럭 리더 스킬 사용");
                Check(b.Hand.Count == hand + 1 && Near(b.Cost, cost + 1f) && InDeck(b, CardLibrary.EngineId) == 1, "오버클럭: 패시브 1장 드로우 · 코스트 1 · 최신 기관 1장");
            }

            // 마리엔 방호 강화: 1코스트, 구급 캡슐 1장, 10초 동안 파생 카드 소멸마다 모든 아군 보호막 10 (+치유증폭 25% = 13)
            {
                var b = Make(rm, CardLibrary.Rose);
                b.DeckInsertOverride = d => int.MaxValue;
                var g = Take(b, "m_guard");
                Check(b.BaseCost(g.Def) == 1, "방호 강화 1코스트");
                b.Play(g);
                Check(Near(b.GuardTimer, 10f) && InDeck(b, "d_capsule") == 1 && b.GuardShield == 10, $"방호 강화: {b.GuardTimer}초 · 캡슐 {InDeck(b, "d_capsule")}장 · 보호막 {b.GuardShield}");
                Top(b, "d_capsule", "m_aid");
                int before = b.Allies[0].Shield;
                b.DrawOne(DrawSource.Natural);
                // 캡슐 자신의 보호막(체력이 가득이라 보호막 25)은 보호막이 가장 적은 아군 1명에게만 → 다른 1명은 방호 강화 몫만
                int min = b.Allies.Min(a => a.Shield);
                Check(min == 13, $"방호 강화: 캡슐 소멸에 보호막 {min} (10 + 25% = 13이어야 함)");
                b.Tick(10.5f);
                Check(b.GuardTimer <= 0f, "방호 강화 10초 뒤 종료");
                var g2 = Take(b, "m_guard");
                b.ForceEpiphany(g2.Def, false);
                Check(b.BaseCost(g2.Def) == 0, "강화 방호 강화 0코스트");
                b.Play(g2);
                Check(Near(b.GuardTimer, 15f) && b.GuardShield == 15, $"강화 방호 강화 {b.GuardTimer}초 · 보호막 {b.GuardShield}");
            }

            // 스필디: 기간 갱신 · 효과 확장이 기관 최신화 · 방호 강화에 적용
            {
                var b = Make(new[] { CardLibrary.Rose, CardLibrary.Mari, CardLibrary.Spil }, CardLibrary.Spil);
                b.DeckInsertOverride = d => int.MaxValue;
                b.Play(Take(b, "r_update"));
                b.Play(Take(b, "m_guard"));
                b.Tick(4f);
                b.Play(Take(b, "p_inner")); // 내실 강화 15초 → 기간 갱신: 전부 15 + 3
                Check(Near(b.UpdateTimer, 18f) && Near(b.GuardTimer, 18f), $"기간 갱신: 기관 최신화 {b.UpdateTimer:0.#} · 방호 강화 {b.GuardTimer:0.#} (18초)");
                b.LeaderCooldown = 0f;
                b.UseLeader();
                Check(b.IsAmplified(PartyBuff.EngineUpdate) && b.IsAmplified(PartyBuff.Guard), "효과 확장: 기관 최신화 · 방호 강화 2배 표시");
                Check(Math.Abs(b.UpdateGain - 0.1f) < 0.002f && b.GuardShield == 20, $"효과 확장: 코스트 {b.UpdateGain} (0.05의 2배 = 0.1) · 보호막 {b.GuardShield} (20)");
            }

            var cm = new[] { CardLibrary.Cast, CardLibrary.Mari };
            // 카스틸: 탄약 응집 대신 밀도 증가를 덱에. 밀도 증가 = 뽑히면 탄약 응집 +1, 1장 드로우
            {
                var b = Make(cm, CardLibrary.Mari);
                b.DeckInsertOverride = d => int.MaxValue;
                b.Play(Take(b, "c_load"));
                Check(b.Overcharge == 0 && InDeck(b, CardLibrary.DensityId) == 4, $"장전 사격: 탄약 응집 {b.Overcharge} · 밀도 증가 {InDeck(b, CardLibrary.DensityId)}장 (0 · 4)");
                b.Play(Take(b, "c_compress"));
                Check(InDeck(b, CardLibrary.DensityId) == 10 && Near(b.CannonBoost, 0.75f), $"화약 증량: 밀도 증가 {InDeck(b, CardLibrary.DensityId)}장 (10) · 전탄 발사 +{b.CannonBoost}");
                // 맨 위에 밀도 증가 3장 + 보통 카드 → 1장 드로우에 3장이 이어서 터지고 1장이 손에
                var dens = b.Deck.Where(x => x.Def.Id == CardLibrary.DensityId).Take(3).ToList();
                foreach (var d in dens) { b.Deck.Remove(d); b.Deck.Insert(0, d); }
                var real = b.Deck.First(x => !x.Def.IsDerivative);
                b.Deck.Remove(real); b.Deck.Insert(3, real);
                int hand = b.Hand.Count;
                b.DrawOne(DrawSource.Natural);
                Check(b.Overcharge == 3 && b.Hand.Count == hand + 1 && b.Hand.Contains(real), $"밀도 증가 3장: 탄약 응집 {b.Overcharge} (3) · 손패 +{b.Hand.Count - hand} (1)");
                Check(b.DerivativesExhausted == 3, $"소멸한 파생 카드 {b.DerivativesExhausted} (3)");
            }
            // 약점 저격: 50 + 소멸한 파생 카드 수 × 5 (강화 75 + × 10), 밀도 증가 6 / 8장
            {
                var b = Make(cm, CardLibrary.Mari);
                b.DeckInsertOverride = d => int.MaxValue;
                b.DerivativesExhausted = 4;
                var e = b.LowestHpEnemy();
                int hp = e.Hp;
                var s = Take(b, "c_shock");
                b.Play(s);
                Check(hp - e.Hp == 70, $"약점 저격 피해 {hp - e.Hp} (50 + 4 × 5 = 70)");
                Check(InDeck(b, CardLibrary.DensityId) == 6, $"약점 저격: 밀도 증가 {InDeck(b, CardLibrary.DensityId)}장 (6)");
                e.Statuses.Clear();
                var s2 = Take(b, "c_shock");
                b.ForceEpiphany(s2.Def, false);
                hp = e.Hp;
                b.Play(s2);
                Check(hp - e.Hp == 115, $"강화 약점 저격 피해 {hp - e.Hp} (75 + 4 × 10 = 115)");
                Check(InDeck(b, CardLibrary.DensityId) == 14, $"강화 약점 저격: 밀도 증가 +8 → {InDeck(b, CardLibrary.DensityId)}장 (14)");
            }

            var km = new[] { CardLibrary.Cols, CardLibrary.Mari, CardLibrary.Cast };
            // 콜스틴: 자기 카드로 뽑으면 코스트 1 + 그 색 진공관. 자연 드로우는 진공관 없음
            {
                var b = Make(km, CardLibrary.Mari);
                b.DeckInsertOverride = d => int.MaxValue;
                Top(b, "c_load", "m_curtain");
                float cost = b.Cost;
                b.Play(Take(b, "k_signal"));
                Check(Near(b.Cost, cost - 1f) && InDeck(b, "d_tube_red") == 1, $"신호 교신으로 빨강 카드: 코스트 {b.Cost - cost:0.#} (−1) · 빨강 진공관 {InDeck(b, "d_tube_red")}장");
                b.DrawOne(DrawSource.Natural);
                Check(InDeck(b, "d_tube_blue") == 0, "자연 드로우는 진공관이 생기지 않음");
                // 코스트가 없으면 무료
                b.Cost = 0.4f;
                Top(b, "m_aid");
                b.Play(Take(b, "k_signal"));
                Check(Near(b.Cost, 0.4f) && InDeck(b, "d_tube_green") == 1, $"코스트가 없으면 무료로 초록 진공관: 코스트 {b.Cost}");
            }
            // 진공관 5종 (5단계): 뽑히면 발동 + 1장 드로우. 2026-12-27: 콜스틴이 뽑아도 5단계에서는 효과 1번 (10단계부터 2번)
            {
                var b = Make(km, CardLibrary.Mari);
                b.DeckInsertOverride = d => int.MaxValue;
                b.AddToDeck(CardLibrary.Tube(CardColor.Yellow), 2);
                Top(b, "d_tube_yellow", "m_aid");
                int hand = b.Hand.Count;
                float cost = b.Cost;
                b.DrawOne(DrawSource.Natural);
                Check(Near(b.Cost, cost + 1.5f) && b.Hand.Count == hand + 1, $"노랑 진공관 (자연 드로우): 코스트 +{b.Cost - cost:0.#} (1.5) · 손패 +{b.Hand.Count - hand} (1)");
                Top(b, "d_tube_yellow", "m_curtain", "c_load");
                var sig = Take(b, "k_signal");
                hand = b.Hand.Count; cost = b.Cost;
                int tubes = b.CircuitCount;
                b.Play(sig); // 손 −1, 진공관 발동 (+1.5) → 대신 드로우 1장
                Check(Near(b.Cost, cost + 1.5f), $"콜스틴이 뽑은 노랑 진공관: 코스트 +{b.Cost - cost:0.#} (1.5, 코스트 소모 없음)");
                Check(b.Hand.Count == hand - 1 + 1, $"콜스틴이 뽑은 진공관: 손패 {b.Hand.Count - hand:+0;-0} (신호 교신 −1, 대신 드로우 1장)");
                Check(b.CircuitCount == tubes, "진공관의 대신 드로우로는 진공관이 또 생기지 않음");

                var e = b.Enemies[0];
                foreach (var x in b.Enemies.Skip(1)) x.Hp = 0;
                b.AddToDeck(CardLibrary.Tube(CardColor.Red), 1);
                Top(b, "d_tube_red");
                int hp = e.Hp;
                b.DrawOne(DrawSource.Natural);
                Check(hp - e.Hp >= 20 + 5, $"빨강 진공관: 피해 {hp - e.Hp} (방전 5 + 관통 20 이상)");
                b.AddToDeck(CardLibrary.Tube(CardColor.Blue), 1);
                Top(b, "d_tube_blue");
                int sh = b.Allies.Min(a => a.Shield);
                b.DrawOne(DrawSource.Natural);
                Check(b.Allies.Min(a => a.Shield) - sh == 13, $"파랑 진공관: 보호막 +{b.Allies.Min(a => a.Shield) - sh} (10 + 25%)");
                b.AddToDeck(CardLibrary.Tube(CardColor.Purple), 1);
                Top(b, "d_tube_purple");
                b.DrawOne(DrawSource.Natural);
                Check(e.Statuses.Count >= 2, $"보라 진공관: 상태이상 {e.Statuses.Count}종 (2종)");
                var hurt = b.Allies[0];
                hurt.Hp = hurt.MaxHp - 100;
                b.AddToDeck(CardLibrary.Tube(CardColor.Green), 1);
                Top(b, "d_tube_green");
                int hp0 = hurt.Hp;
                b.DrawOne(DrawSource.Natural);
                Check(hurt.Hp - hp0 == 32, $"초록 진공관: 회복 {hurt.Hp - hp0} (25 + 25% = 32)");
            }
            // 콜스틴이 뽑은 밀도 증가 (5단계): 탄약 응집 +1, 1장 드로우
            {
                var b = Make(km, CardLibrary.Mari);
                b.DeckInsertOverride = d => int.MaxValue;
                b.AddToDeck(CardLibrary.DensityCard, 1);
                Top(b, CardLibrary.DensityId, "m_curtain", "m_aid");
                var sig = Take(b, "k_signal");
                int hand = b.Hand.Count;
                b.Play(sig);
                Check(b.Overcharge == 1 && b.Hand.Count == hand - 1 + 1, $"콜스틴이 뽑은 밀도 증가: 탄약 응집 {b.Overcharge} (1) · 손패 {b.Hand.Count - hand:+0;-0} (0)");
            }
            // 강화 대량 발주: 2장 드로우 → 2장을 맨 위로 → 2장 드로우 (같은 2장을 두 번 뽑음 = 진공관 4개)
            {
                var b = Make(km, CardLibrary.Mari);
                b.DeckInsertOverride = d => int.MaxValue;
                Top(b, "c_load", "m_curtain", "m_aid");
                var o = Take(b, "k_order");
                b.ForceEpiphany(o.Def, false);
                o.HandCostMod = -5;
                int hand = b.Hand.Count, tubes = b.CircuitCount;
                b.Play(o);
                Check(b.Hand.Count == hand - 1 + 2 && b.Hand.Any(c => c.Def.Id == "c_load") && b.Hand.Any(c => c.Def.Id == "m_curtain"), $"강화 대량 발주: 손패 {b.Hand.Count - hand:+0;-0} (+1), 같은 2장이 손에");
                Check(b.CircuitCount - tubes == 4 && InDeck(b, "d_tube_red") == 2 && InDeck(b, "d_tube_blue") == 2, $"강화 대량 발주: 진공관 {b.CircuitCount - tubes}개 (빨강 2 · 파랑 2)");
            }
            // 2026-12-05 2차: 전파 증폭 강화 = 드로우 +1 + 무작위 진공관 1장 · 응급 준비 4 / 6장 (드로우 없음) · 방열 커튼 2 / 3장 · 초강화 추가 드로우 삭제
            {
                var b = Make(km, CardLibrary.Mari);
                b.DeckInsertOverride = d => int.MaxValue;
                b.Cost = 10f;
                var a = Take(b, "k_amp");
                b.ForceEpiphany(a.Def, false);
                int tubes = b.Deck.Count(x => CardLibrary.IsTube(x.Def));
                b.Play(a);
                Check(b.AmpDraw == 1 && b.Deck.Count(x => CardLibrary.IsTube(x.Def)) == tubes + 1, $"강화 전파 증폭: 드로우 +{b.AmpDraw} (1) · 진공관 +{b.Deck.Count(x => CardLibrary.IsTube(x.Def)) - tubes} (1)");
                b.AmpDraw = 0;

                var aid1 = Take(b, "m_aid");
                int hand = b.Hand.Count;
                b.Play(aid1);
                Check(InDeck(b, "d_capsule") == 4 && b.Hand.Count == hand - 1, $"응급 준비: 캡슐 {InDeck(b, "d_capsule")}장 (4) · 손패 {b.Hand.Count - hand:+0;-0} (−1, 드로우 없음)");
                var aid = Take(b, "m_aid");
                b.ForceEpiphany(aid.Def, false);
                b.Play(aid);
                Check(InDeck(b, "d_capsule") == 10, $"강화 응급 준비: 캡슐 {InDeck(b, "d_capsule")}장 (4 + 6 = 10)");

                b.Cost = 10f;
                b.Play(Take(b, "m_curtain"));
                Check(b.Deck[0].Def.Id == "d_capsule" && b.Deck[1].Def.Id == "d_capsule" && InDeck(b, "d_capsule") == 12, $"방열 커튼: 맨 위에 캡슐 2장 (전부 {InDeck(b, "d_capsule")}장 = 12)");
                var cur = Take(b, "m_curtain");
                b.ForceEpiphany(cur.Def, false);
                b.Cost = 10f;
                b.Play(cur);
                Check(InDeck(b, "d_capsule") == 15, $"강화 방열 커튼: 캡슐 +3 → {InDeck(b, "d_capsule")}장 (15)");

                Check(!Enum.IsDefined(typeof(DivineKind), 4) && Story.RentalSaves().All(s => s.epiphanies.All(e => e.divine != 4)), "초강화 추가 드로우가 남아 있음");
                var cols = Story.RentalSaves().First(s => s.charId == CardLibrary.Cols);
                Check(cols.epiphanies.All(e => e.divine == (int)DivineKind.CostCut), "렌탈 덱 콜스틴 초강화가 전부 코스트 절감");
                Check(DivineSave.Read(4) == DivineKind.CostCut, "예전 저장의 추가 드로우(4)는 코스트 절감으로 읽힘");
            }
            // 뽑히면 발동하는 카드가 덱에 수백 장 이어져 있어도 끝까지 처리 (호출 깊이 한도)
            {
                var b = Make(cm, CardLibrary.Mari);
                b.DeckInsertOverride = d => 0;
                b.AddToDeck(CardLibrary.DensityCard, 600);
                int hand = b.Hand.Count;
                b.DrawOne(DrawSource.Natural);
                Check(b.Overcharge == 600 && InDeck(b, CardLibrary.DensityId) == 0, $"밀도 증가 600장 연쇄: 탄약 응집 {b.Overcharge} · 남은 {InDeck(b, CardLibrary.DensityId)}장");
                Check(b.Hand.Count == hand + 1, $"밀도 증가 600장 연쇄 뒤 손패 +{b.Hand.Count - hand} (1)");
            }
        }

        // ───────────────────────────── 2) 기본 전투 튜토리얼 대본 ─────────────────────────────
        /// <summary>BattleView.Tutorial의 BasicsDeckOrder · TutorialInsertIndex와 같은 값이어야 함 (화면 코드는 여기서 못 불러서 따로 적음)</summary>
        static readonly string[] BasicsDeckOrder =
        {
            "c_load", "r_valve", "k_signal",
            "m_curtain", "c_shock", "r_tune", "r_valve",
            "k_amp", "k_signal", "c_load", "m_aid", "m_aid",
        };

        static void TutorialScript()
        {
            log("[튜토리얼 대본]");
            var picks = new Dictionary<string, string>
            {
                { CardLibrary.Cols, "k_amp" }, { CardLibrary.Mari, "m_curtain" }, { CardLibrary.Rose, "r_tune" }, { CardLibrary.Cast, "c_shock" },
            };
            var run = RunState.NewJourney(CardLibrary.DefaultPartyIds, CardLibrary.DefaultLeaderId, picks);
            run.TutorialId = "basics";
            run.FixedEncounter = Encounters.Tutorial(2400);
            var b = Battle.CreatePrototype(1, run);
            var rest = b.Deck.ToList();
            b.Deck.Clear();
            foreach (var id in BasicsDeckOrder)
            {
                var c = rest.FirstOrDefault(x => x.Def.Id == id);
                if (c == null) { Check(false, "덱에 없는 카드: " + id); continue; }
                rest.Remove(c);
                b.Deck.Add(c);
            }
            b.Deck.AddRange(rest);
            Check(rest.Count == 0, $"튜토리얼 덱 12장이 순서표와 다름 (남은 {rest.Count}장)");
            b.LeaderCooldown = 30f;
            b.EnemiesHold = true;
            b.DeckInsertOverride = d => CardLibrary.IsTube(d) ? 0 : int.MaxValue; // 진공관은 맨 위 (다음 드로우에 바로 보여 줌), 나머지 파생 카드는 맨 아래
            b.Start();
            b.PendingEpiphany.Clear(); b.PendingDivine.Clear(); b.PendingFlash.Clear();

            bool Has(string id) => b.Hand.Any(c => c.Def.Id == id);
            CardInstance H(string id) => b.Hand.FirstOrDefault(c => c.Def.Id == id);
            void Wait(string id) { int g = 0; while (H(id) != null && b.EffectiveCost(H(id)) > b.Cost + 0.0001f && g++ < 4000) b.Tick(0.02f); }

            Check(Has("c_load") && Has("r_valve") && Has("k_signal") && b.Hand.Count == 3, "시작 손패: 장전 사격 · 밸브 개방 · 신호 교신");
            Check(b.Play(H("c_load")), "장전 사격 사용");
            Check(InDeck(b, CardLibrary.DensityId) == 4 && Near(b.Cost, 1f), $"장전 사격 뒤: 밀도 증가 {InDeck(b, CardLibrary.DensityId)}장 · 코스트 {b.Cost}");
            Check(b.Play(H("r_valve")), "밸브 개방 사용");
            Check(Has("m_curtain") && Near(b.Cost, 3f) && InDeck(b, CardLibrary.EngineId) == 1, $"밸브 개방 뒤: 방열 커튼이 손에 · 코스트 {b.Cost} (3) · 최신 기관 {InDeck(b, CardLibrary.EngineId)}장");
            Check(b.Play(H("k_signal")), "신호 교신 사용");
            Check(Has("c_shock") && Near(b.Cost, 2f) && b.Deck.Count > 0 && b.Deck[0].Def.Id == "d_tube_red", $"신호 교신 뒤: 약점 저격이 손에 · 코스트 {b.Cost} (2) · 덱 맨 위 {(b.Deck.Count > 0 ? b.Deck[0].Def.Name : "없음")} (빨강 진공관)");
            // 자연 드로우: 빨강 진공관이 터지고 압력 조절이 손에
            int nat = b.Stats.NaturalDraws, ex = b.DerivativesExhausted, guard = 0;
            while (b.Stats.NaturalDraws == nat && guard++ < 4000) b.Tick(0.02f);
            Check(b.Stats.NaturalDraws == nat + 1 && b.DerivativesExhausted == ex + 1 && Has("r_tune"), $"자연 드로우: 빨강 진공관 발동 · 압력 조절이 손에 (소멸 {b.DerivativesExhausted - ex})");
            b.Tick(1.4f); // 적의 공격을 지켜보는 시간
            Wait("m_curtain");
            Check(b.Play(H("m_curtain")), "방열 커튼 사용");
            Check(b.Deck[0].Def.Id == "d_capsule" && b.Deck[1].Def.Id == "d_capsule", "방열 커튼 뒤: 덱 맨 위 2장이 구급 캡슐");
            Wait("r_tune");
            Check(b.Play(H("r_tune")), "압력 조절 사용");
            Check(Has("r_valve") && b.EffectiveCost(H("r_valve")) == 0 && InDeck(b, "d_capsule") == 0, "압력 조절 뒤: 캡슐 2장이 터지고 밸브 개방이 0코스트로 손에");
            Wait("c_shock");
            int exNow = b.DerivativesExhausted;
            var low = b.LowestHpEnemy();
            int hp = low.Hp;
            Check(b.Play(H("c_shock")), "약점 저격 사용");
            log($"  약점 저격: 소멸한 파생 카드 {exNow}장 → 기본 피해 {CardLibrary.ShockBase + exNow * CardLibrary.ShockPerExhaust}, 실제 {hp - low.Hp}");
            Check(InDeck(b, CardLibrary.DensityId) == 10, $"약점 저격 뒤: 밀도 증가 {InDeck(b, CardLibrary.DensityId)}장 (10)");
            // 밀도 증가 연쇄: 튜토리얼이 밀도 증가를 덱 맨 위로 모아 두고 밸브 개방(0코스트)의 로제타 특성으로 1장 드로우
            foreach (var d in b.Deck.Where(x => x.Def.Id == CardLibrary.DensityId).ToList()) { b.Deck.Remove(d); b.Deck.Insert(0, d); }
            Check(b.Play(H("r_valve")), "밸브 개방 사용");
            Check(b.Overcharge == 10 && InDeck(b, CardLibrary.DensityId) == 0, $"밀도 증가 연쇄: 탄약 응집 {b.Overcharge} (10) · 남은 밀도 증가 {InDeck(b, CardLibrary.DensityId)}장");
            Check(b.LeaderCooldown <= 0.01f, $"리더 스킬 대기시간 {b.LeaderCooldown:0.0}초 (탄약 응집 10 = −30초로 준비돼야 함)");
            b.LeaderCooldown = 0f;
            int total = b.Enemies.Where(e => e.Alive).Sum(e => e.Hp);
            Check(b.UseLeader(), "전탄 발사 사용");
            log($"  전탄 발사: 적 체력 합계 {total} → {b.Enemies.Where(e => e.Alive).Sum(e => e.Hp)}, 손패 {string.Join(" · ", b.Hand.Select(c => c.Def.Name))}");
            Check(b.Overcharge == 0, "전탄 발사 뒤 탄약 응집 0");
            // 실전: 오토로 끝까지
            b.EnemiesHold = false;
            b.DeckInsertOverride = null;
            var ai = new AutoPlayer();
            guard = 0;
            while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 400000) { ai.Update(b, 0.05f); b.Tick(0.05f); }
            Check(b.Result == BattleResult.Victory, $"튜토리얼 실전 결과 {b.Result} ({b.Time:0}초)");
            log($"  실전 끝: {b.Result} · {b.Time:0}초 · 남은 체력 {string.Join(" / ", b.Allies.Select(a => a.Hp + "/" + a.MaxHp))}");
        }

        // ───────────────────────────── 3) 기본덱 자동 여정 ─────────────────────────────
        static void Journeys(int journeys)
        {
            log("[기본덱 자동 여정] 전투\t승\t평균 초\t최대 초\t남은 체력%\t덱에 넣은 진공관\t소멸한 파생 카드\t최대 손패");
            int n = Encounters.JourneyLength;
            var wins = new int[n + 1]; var secs = new double[n + 1]; var worst = new float[n + 1]; var hpLeft = new double[n + 1];
            var tubes = new double[n + 1]; var exh = new double[n + 1]; var hand = new int[n + 1];
            int full = 0, wipes = 0, timeouts = 0;
            var dmg = new Dictionary<string, long>();
            for (int j = 0; j < journeys; j++)
            {
                var p = new PartyPreset { members = CardLibrary.DefaultPartyIds.ToList(), leader = CardLibrary.DefaultLeaderId };
                p.Normalize();
                p.SetPick(CardLibrary.Cast, "c_shock");
                var run = p.CreateRun(-1, prototype: false);
                for (int k = 1; k <= n; k++)
                {
                    var b = Battle.CreatePrototype(j * 1000 + k, run);
                    b.Start();
                    var ai = new AutoPlayer();
                    int guard = 0;
                    while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 300000) { ai.Update(b, 0.05f); b.Tick(0.05f); }
                    if (b.Result != BattleResult.Victory) { if (b.Time >= 600f) timeouts++; else wipes++; break; }
                    wins[k]++; secs[k] += b.Time; worst[k] = Math.Max(worst[k], b.Time);
                    hpLeft[k] += b.Allies.Sum(a => a.Hp) / (float)b.Allies.Sum(a => a.MaxHp);
                    tubes[k] += b.CircuitCount; exh[k] += b.DerivativesExhausted; hand[k] = Math.Max(hand[k], b.MaxHandSeen);
                    if (k == n) full++;
                }
                foreach (var kv in run.RunStats.ByChar) { dmg.TryGetValue(kv.Key, out var v); dmg[kv.Key] = v + kv.Value.Damage; }
            }
            for (int k = 1; k <= n; k++)
            {
                int w = Math.Max(1, wins[k]);
                log($"  {k}\t{wins[k]}/{journeys}\t{secs[k] / w:0}\t{worst[k]:0}\t{100 * hpLeft[k] / w:0}\t{tubes[k] / w:0.0}\t{exh[k] / w:0.0}\t{hand[k]}");
            }
            log($"  완주 {full}/{journeys} · 전멸 {wipes} · 시간 초과 {timeouts} · 피해 {string.Join(" ", dmg.OrderByDescending(x => x.Value).Select(x => $"{x.Key}:{x.Value / journeys}"))}");
            Check(timeouts == 0, $"시간 초과 {timeouts}건 (600초 안에 끝나지 않은 전투)");
        }
    }
}
