using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 숙련도 점검 (2026-12-09). UnityEngine을 쓰지 않아 콘솔과 에디터 양쪽에서 돎.
    /// 1) 로제타 단계표 (Docs/Characters/Rosetta_숙련도.md)의 수치가 RosettaProf와 같은지
    /// 2) 0 · 5 · 30단계에서 로제타 카드 · 패시브가 표대로 작동하는지 (5단계 = 지금 수치)
    /// 3) 숙련도 획득표 · 단계 곡선
    /// 4) 기본덱 자동 여정 (고정 5전): 모두 0 / 5 / 30단계일 때 승률
    /// </summary>
    public static class ProficiencyCheck
    {
        static int fails;
        static Action<string> log;

        static void Check(bool ok, string what)
        {
            if (ok) return;
            fails++;
            log("  실패: " + what);
        }

        static bool Near(float a, float v, float eps = 0.0011f) => Math.Abs(a - v) < eps;

        public static int Run(int journeys, Action<string> logger)
        {
            fails = 0;
            log = logger;
            CardLibrary.AllDerivatives().ToList();
            var _ = CardLibrary.EngineCard; _ = CardLibrary.CapsuleCard; _ = CardLibrary.FullRepairCard; _ = CardLibrary.DensityCard;
            var __ = Equipment.All; var ___ = CardLibrary.Tubes;
            Tables();
            Rewards();
            Units();
            if (journeys > 0) Journeys(journeys);
            log($"숙련도 점검 끝: 실패 {fails}건");
            return fails;
        }

        // ───────────────────────────── 1) 단계표 ─────────────────────────────
        static void Tables()
        {
            log("[로제타 단계표]");
            // 패시브 (사용자 표)
            var speed = new Dictionary<int, float> { { 0, .10f }, { 1, .12f }, { 4, .18f }, { 5, .30f }, { 9, .34f }, { 10, .34f }, { 14, .38f }, { 19, .42f }, { 20, .42f }, { 24, .44f }, { 25, .44f }, { 29, .45f }, { 30, .45f } };
            var cost = new Dictionary<int, float> { { 0, .2f }, { 4, 1f }, { 5, 1f }, { 9, 1.4f }, { 14, 1.8f }, { 19, 2.2f }, { 24, 2.4f }, { 26, 2.425f }, { 29, 2.5f }, { 30, 2.5f } };
            foreach (var kv in speed) Check(Near(RosettaProf.PassiveSpeed(kv.Key), kv.Value), $"패시브 속도 {kv.Key}단계 {RosettaProf.PassiveSpeed(kv.Key)} (표 {kv.Value})");
            foreach (var kv in cost) Check(Near(RosettaProf.PassiveCost(kv.Key), kv.Value), $"패시브 코스트 {kv.Key}단계 {RosettaProf.PassiveCost(kv.Key)} (표 {kv.Value})");
            int[] eng = { 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 2 };
            for (int lv = 0; lv <= 10; lv++) Check(RosettaProf.PassiveEngines(lv) == eng[lv], $"패시브 최신 기관 {lv}단계");
            Check(RosettaProf.PassiveEngines(15) == 3 && RosettaProf.PassiveEngines(20) == 4 && RosettaProf.PassiveEngines(25) == 5 && RosettaProf.PassiveEngines(30) == 5, "패시브 최신 기관 15~30단계");

            Check(Near(RosettaProf.TuneRefund(0, false), .2f) && Near(RosettaProf.TuneRefund(5, false), 1f) && Near(RosettaProf.TuneRefund(29, false), 2.5f), "압력 조절 강화 전 회복");
            Check(Near(RosettaProf.TuneRefund(9, true), 1.6f) && Near(RosettaProf.TuneRefund(24, true), 3.1f) && Near(RosettaProf.TuneRefund(29, true), 3.25f), "압력 조절 강화 후 회복");
            Check(RosettaProf.TuneHandCount(9) == 0 && RosettaProf.TuneHandCount(10) == 1 && RosettaProf.TuneHandCount(20) == 3 && RosettaProf.TuneHandCount(25) == int.MaxValue, "압력 조절 손패 장수");

            Check(Near(RosettaProf.ValveCost(0, false), 1.2f) && Near(RosettaProf.ValveCost(5, false), 2f) && Near(RosettaProf.ValveCost(19, false), 3.2f) && Near(RosettaProf.ValveCost(29, false), 3.5f), "밸브 개방 강화 전");
            Check(Near(RosettaProf.ValveCost(0, true), 2.2f) && Near(RosettaProf.ValveCost(5, true), 3f) && Near(RosettaProf.ValveCost(14, true), 4.2f) && Near(RosettaProf.ValveCost(29, true), 5.25f), "밸브 개방 강화 후");
            Check(RosettaProf.ValveEngines(4, true) == 0 && RosettaProf.ValveEngines(5, true) == 1 && RosettaProf.ValveEngines(10, false) == 1 && RosettaProf.ValveEngines(20, true) == 3, "밸브 개방 최신 기관");
            Check(Near(RosettaProf.ValveLeaderCut(15, false), .5f) && Near(RosettaProf.ValveLeaderCut(25, false), 1f) && Near(RosettaProf.ValveLeaderCut(25, true), 1.5f) && RosettaProf.ValveLeaderCut(14, true) == 0f, "밸브 개방 과압 배출");

            Check(Near(RosettaProf.UpdateSeconds(0, false), 6f) && Near(RosettaProf.UpdateSeconds(5, false), 10f) && Near(RosettaProf.UpdateSeconds(30, false), 10f) && Near(RosettaProf.UpdateSeconds(0, true), 11f) && Near(RosettaProf.UpdateSeconds(30, true), 15f), "기관 최신화 지속 시간");
            Check(Near(RosettaProf.UpdateGain(0, false), .03f, 1e-5f) && Near(RosettaProf.UpdateGain(5, false), .05f, 1e-5f) && Near(RosettaProf.UpdateGain(29, false), .0875f, 1e-5f), "기관 최신화 강화 전 회복");
            Check(Near(RosettaProf.UpdateGain(0, true), .06f, 1e-5f) && Near(RosettaProf.UpdateGain(9, true), .13f, 1e-5f) && Near(RosettaProf.UpdateGain(29, true), .2125f, 1e-5f), "기관 최신화 강화 후 회복");
            Check(Near(RosettaProf.UpdateLeaderCut(25, false), .025f, 1e-5f) && Near(RosettaProf.UpdateLeaderCut(25, true), .05f, 1e-5f), "기관 최신화 25단계");

            Check(Near(RosettaProf.OverclockSeconds(0), 11f) && Near(RosettaProf.OverclockSeconds(5), 15f) && Near(RosettaProf.OverclockSeconds(30), 15f), "오버클럭 지속 시간");
            Check(Near(RosettaProf.OverclockRegen(5), 0f) && Near(RosettaProf.OverclockRegen(9), .08f) && Near(RosettaProf.OverclockRegen(19), .24f) && Near(RosettaProf.OverclockRegen(29), .30f), "오버클럭 자연 회복");
            Check(RosettaProf.OverclockCut(14, 3) == 1 && RosettaProf.OverclockCut(15, 3) == 2 && RosettaProf.OverclockCut(15, 2) == 1 && RosettaProf.OverclockCut(25, 1) == 2 && RosettaProf.OverclockCut(25, 3) == 3, "오버클럭 코스트 감소");
            Check(Near(RosettaProf.EngineCost(5), .1f) && Near(RosettaProf.EngineCost(9), .14f) && Near(RosettaProf.EngineCost(29), .25f), "최신 기관");
            Check(Near(Proficiency.HpMul(0), .88f) && Near(Proficiency.HpMul(5), 1f) && Near(Proficiency.HpMul(19), 1.18f) && Near(Proficiency.HpMul(30), 1.225f), "체력 배율");
        }

        // ───────────────────────────── 3) 획득 ─────────────────────────────
        static void Rewards()
        {
            log("[숙련도 획득 · 단계]");
            Check(Proficiency.JourneyReward(1, false, 1) == 1 && Proficiency.JourneyReward(8, false, 1) == 128 && Proficiency.JourneyReward(16, false, 1) == 4374, "실패 보상 표");
            Check(Proficiency.JourneyReward(21, false, 1) == 33_218 && Proficiency.JourneyReward(29, false, 1) == 851_351, "21 · 29스테이지");
            Check(Proficiency.JourneyReward(30, false, 1) == 1_277_027 && Proficiency.JourneyReward(30, true, 1) == 2_554_054, "30스테이지");
            for (int st = 9; st <= 30; st++)
                if (st != 16) Check(Proficiency.JourneyFail[st] == (long)Math.Floor(Proficiency.JourneyFail[st - 1] * 1.5 + 0.5), $"{st}스테이지 = 앞 × 1.5");
            Check(Proficiency.JourneyReward(3, false, 2) == 8, "난이도 2 = 2배");
            Check(Proficiency.ChallengeReward(13) == 13_000_000, "도전 13스테이지");
            Check(Proficiency.LevelForExp(0) == 0 && Proficiency.LevelForExp(299) == 4 && Proficiency.LevelForExp(300) == 5 && Proficiency.LevelForExp(long.MaxValue) == 30, "단계 곡선");
            var book = new ProficiencyBook();
            var g = Proficiency.Grant(book, CardLibrary.DefaultPartyIds, 4 * Proficiency.TutorialFirstClear);
            Check(g.Count == 4 && g.All(x => x.LevelBefore == 0 && x.LevelAfter == 5), "튜토리얼 4개 = 5단계");
            for (int lv = 0; lv < Proficiency.MaxLevel; lv++) Check(Proficiency.LevelExp[lv] < Proficiency.LevelExp[lv + 1], $"필요 숙련도가 {lv}→{lv + 1}에서 늘지 않음");
        }

        // ───────────────────────────── 2) 작동 ─────────────────────────────
        static Battle Make(int roseLevel, int seed = 7)
        {
            var run = RunState.FromIds(new[] { CardLibrary.Rose, CardLibrary.Mari }, CardLibrary.Mari);
            run.Levels[CardLibrary.Rose] = roseLevel;
            var b = Battle.CreatePrototype(seed, run);
            b.EnemiesHold = true;
            foreach (var e in b.Enemies) { e.MaxHp = 100000; e.Hp = 100000; }
            b.Cost = 5f;
            b.DeckInsertOverride = d => int.MaxValue; // 넣은 파생 카드는 맨 아래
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

        static void Units()
        {
            log("[작동]");
            // 숙련도를 모르는 여정 = 5단계
            {
                var run = RunState.FromIds(new[] { CardLibrary.Rose }, CardLibrary.Rose);
                Check(run.LevelOf(CardLibrary.Rose) == 5 && run.MaxHpOf(run.Party[0]) == 190, "숙련도 없는 여정 = 5단계 · 체력 190");
                run.Levels[CardLibrary.Rose] = 0;
                Check(run.MaxHpOf(run.Party[0]) == 167, $"0단계 체력 {run.MaxHpOf(run.Party[0])} (167)");
            }
            foreach (int lv in new[] { 0, 5, 30 })
            {
                // 밸브 개방: 코스트 −1 + 회복 + 패시브, 최신 기관
                var b = Make(lv);
                Top(b, "m_curtain");
                var v = Take(b, "r_valve");
                float cost = b.Cost;
                b.Play(v);
                float want = cost - 1 + RosettaProf.ValveCost(lv, false) + RosettaProf.PassiveCost(lv);
                Check(Near(b.Cost, want), $"{lv}단계 밸브 개방 코스트 {cost} → {b.Cost} ({want})");
                int eng = RosettaProf.PassiveEngines(lv) + RosettaProf.ValveEngines(lv, false);
                Check(InDeck(b, CardLibrary.EngineId) == eng, $"{lv}단계 밸브 개방 최신 기관 {InDeck(b, CardLibrary.EngineId)}장 ({eng})");
                Check(Near(b.NaturalDrawSpeed, 1f + RosettaProf.PassiveSpeed(lv)), $"{lv}단계 자연 드로우 속도 {b.NaturalDrawSpeed}");
                if (lv == 30) Check(b.ValveSurgeTimer > 0f, "30단계 밸브 개방: 자연 회복 2배 시간");

                // 압력 조절: 뽑은 카드 0코스트 (0단계는 -1)
                var t = Make(lv);
                Top(t, "m_curtain");
                Take(t, "m_aid"); // 손패에 다른 카드 하나 (2코스트)
                var tune = Take(t, "r_tune");
                t.Play(tune);
                var got = t.Hand.FirstOrDefault(c => c.Def.Id == "m_curtain");
                int baseCost = got != null ? t.BaseCost(got.Def) : -1;
                int wantCost = lv >= 5 ? 0 : Math.Max(0, baseCost - 1);
                Check(got != null && t.EffectiveCost(got) == wantCost, $"{lv}단계 압력 조절: 뽑은 카드 코스트 {(got != null ? t.EffectiveCost(got) : -1)} ({wantCost})");
                var aid = t.Hand.FirstOrDefault(c => c.Def.Id == "m_aid");
                int aidWant = lv >= 25 ? Math.Max(0, t.BaseCost(aid.Def) - 1) : t.BaseCost(aid.Def);
                Check(aid != null && t.EffectiveCost(aid) == aidWant, $"{lv}단계 압력 조절: 손패의 다른 카드 코스트 {t.EffectiveCost(aid)} ({aidWant})");

                // 오버클럭 (리더가 아닐 때 덱의 카드로): 지속 시간 · 상한, 스필디 기간 갱신으로도 15초를 넘지 않음
                var o = Make(lv);
                var oc = Take(o, "r_overclock");
                if (oc != null)
                {
                    o.Play(oc);
                    Check(Near(o.OverclockTimer, RosettaProf.OverclockSeconds(lv)), $"{lv}단계 오버클럭 {o.OverclockTimer}초");
                    o.StartOverclock(99f);
                    Check(o.OverclockTimer <= RosettaProf.OverclockHardCap + 0.001f, $"{lv}단계 오버클럭 상한 {o.OverclockTimer}");
                    o.OverclockTimer = 20f; // 스필디 기간 갱신으로 늘어난 시간 (예외): 다시 켜도 줄지 않음
                    o.StartOverclock(RosettaProf.OverclockSeconds(lv));
                    Check(Near(o.OverclockTimer, 20f), $"{lv}단계 기간 갱신으로 늘어난 오버클럭 {o.OverclockTimer} (20)");
                }

                // 기관 최신화: 단계별 지속 시간 (스필디 기간 갱신 같은 연장은 지금처럼 그대로 됨)
                var u = Make(lv);
                u.Play(Take(u, "r_update"));
                Check(Near(u.UpdateTimer, RosettaProf.UpdateSeconds(lv, false)), $"{lv}단계 기관 최신화 {u.UpdateTimer}초");
                // 파생 카드 소멸: 코스트 회복 (30단계: 캡슐 효과가 한 번 더 → 마리엔 캡슐 회복 2번)
                u.AddToDeck(CardLibrary.CapsuleCard, 1);
                Top(u, "d_capsule");
                float before = u.Cost;
                int ex = u.DerivativesExhausted;
                u.DrawOne(DrawSource.Natural);
                Check(u.DerivativesExhausted == ex + 1, $"{lv}단계 소멸은 한 번만 셈 ({u.DerivativesExhausted - ex})");
                Check(u.Cost - before >= RosettaProf.UpdateGain(lv, false) - 0.0001f, $"{lv}단계 기관 최신화 코스트 {u.Cost - before}");
            }
            // 30단계: 코스트 한도 없음
            {
                var b = Make(30);
                b.Cost = 14.5f;
                b.GainCost(5f);
                Check(b.Cost > 15.1f, $"30단계 코스트 한도 돌파 {b.Cost}");
                var b5 = Make(5);
                b5.Cost = 14.5f;
                b5.GainCost(5f);
                Check(Near(b5.Cost, 15f), $"5단계 코스트 한도 {b5.Cost}");
            }
            Engine();
        }

        /// <summary>[최신 기관]을 뽑을 패 맨 위에 하나 넣고 자연 드로우로 터뜨림</summary>
        static void BurstEngine(Battle b)
        {
            b.AddToDeckTop(CardLibrary.EngineCard, 1);
            b.DrawOne(DrawSource.Natural);
        }

        // [최신 기관] 이정표 (10 우선 투입 · 15 증기 피스톤 · 20 순환 · 25 고철 소각 · 30 직결)
        static void Engine()
        {
            log("[최신 기관 이정표]");
            foreach (int lv in new[] { 5, 10 })
            {
                var b = Make(lv);
                b.DeckInsertOverride = null;
                int upper = 0, trials = 60;
                for (int i = 0; i < trials; i++)
                {
                    int n = b.Deck.Count;
                    b.AddToDeck(CardLibrary.EngineCard, 1);
                    int at = b.Deck.FindIndex(x => x.Def.Id == CardLibrary.EngineId);
                    if (at <= n / 2) upper++;
                    b.Deck.RemoveAt(at);
                }
                if (lv >= 10) Check(upper == trials, $"10단계 우선 투입: 위쪽 절반 {upper}/{trials}");
                else Check(upper < trials, $"5단계는 무작위 자리 (위쪽 절반 {upper}/{trials})");
            }
            foreach (int lv in new[] { 5, 15 })
            {
                var b = Make(lv);
                BurstEngine(b);
                float want = RosettaProf.EnginePiston(lv);
                Check(Near(b.PistonOf(CardLibrary.Mari), want), $"{lv}단계 증기 피스톤: 마리엔 {b.PistonOf(CardLibrary.Mari)} ({want})");
                Check(b.PistonOf(CardLibrary.Rose) == 0f, "증기 피스톤은 로제타에게 가지 않음");
                if (lv < 15) continue;
                BurstEngine(b);
                Check(Near(b.PistonOf(CardLibrary.Mari), 0.1f), $"증기 피스톤 쌓임 {b.PistonOf(CardLibrary.Mari)} (0.1)");
                // 보호막 카드: 방열 커튼 보호막 30 → 33 (+10%), 피스톤을 다 씀
                var curtain = Take(b, "m_curtain");
                b.Cost = 10f;
                var rose = b.Allies.First(a => a.Char.Id == CardLibrary.Rose);
                int shield = rose.Shield;
                b.Play(curtain);
                int gained = rose.Shield - shield;
                int plain = (int)Math.Ceiling(30 * 1.25); // 마리엔 치유증폭 +25%
                Check(gained > plain && b.PistonOf(CardLibrary.Mari) == 0f, $"증기 피스톤: 방열 커튼 보호막 {gained} (피스톤 없이 {plain}) · 남은 피스톤 {b.PistonOf(CardLibrary.Mari)}");
            }
            foreach (int lv in new[] { 5, 20 })
            {
                var b = Make(lv);
                int back = 0, n = 300;
                for (int i = 0; i < n; i++)
                {
                    int before = b.Deck.Count(x => x.Def.Id == CardLibrary.EngineId);
                    BurstEngine(b);
                    int after = b.Deck.Count(x => x.Def.Id == CardLibrary.EngineId);
                    if (after > before) back++;
                    b.Deck.RemoveAll(x => x.Def.Id == CardLibrary.EngineId); // 돌아간 것은 치움 (다음 시도와 섞이지 않게)
                    foreach (var h in b.Hand) { h.Zone = Zone.Deck; b.Deck.Add(h); } // 뽑은 카드는 뽑을 패로 되돌림 (뽑을 패가 바닥나지 않게)
                    b.Hand.Clear();
                }
                if (lv >= 20) Check(back > n * 0.1 && back < n * 0.3, $"20단계 순환 {back}/{n} (약 20%)");
                else Check(back == 0, $"5단계 순환 없음 ({back})");
            }
            foreach (int lv in new[] { 5, 25 })
            {
                var b = Make(lv);
                b.Generate(CardLibrary.Curse);
                b.Generate(CardLibrary.Junk);
                BurstEngine(b);
                bool junk = b.Hand.Any(h => h.Def.IsJunk), curse = b.Hand.Any(h => h.Def.IsCurse);
                if (lv >= 25) Check(!junk && curse, $"25단계 고철 소각: 고철 더미 먼저 (고철 {junk} · 저주 {curse})");
                else Check(junk && curse, "5단계는 소각 없음");
            }
            foreach (int lv in new[] { 5, 30 })
            {
                var b = Make(lv);
                int guard = 0;
                while (!b.NaturalDrawPaused && b.Deck.Count > 0 && guard++ < 40) // 뽑을 패의 카드로 손패를 채움 (고철 더미는 시간이 지나면 사라져서 쓰지 않음)
                {
                    var c = b.Deck[0];
                    b.Deck.RemoveAt(0);
                    c.Zone = Zone.Hand;
                    b.Hand.Add(c);
                }
                b.AddToDeckTop(CardLibrary.EngineCard, 1);
                int ex = b.DerivativesExhausted;
                b.Tick(BattleConfig.DrawInterval + 1f);
                bool fired = b.DerivativesExhausted > ex;
                if (lv >= 30) Check(fired, "30단계 직결: 손패가 가득 차도 [최신 기관]이 뽑혀서 발동");
                else Check(!fired, "5단계: 손패가 가득 차면 자연 드로우 멈춤");
            }
        }

        // ───────────────────────────── 4) 자동 여정 ─────────────────────────────
        static void Journeys(int journeys)
        {
            log("[기본덱 자동 여정 · 고정 5전] 단계\t완주\t보스 평균 초\t남은 체력%");
            foreach (int lv in new[] { 0, 5, 15, 30 })
            {
                int full = 0; double bossSec = 0, hp = 0; int bossWins = 0;
                for (int j = 0; j < journeys; j++)
                {
                    var p = new PartyPreset { members = CardLibrary.DefaultPartyIds.ToList(), leader = CardLibrary.DefaultLeaderId };
                    p.Normalize();
                    p.SetPick(CardLibrary.Cast, "c_shock");
                    var run = p.CreateRun(-1, prototype: false);
                    run.UseFixedLevels(lv);
                    int n = Encounters.JourneyLength;
                    for (int k = 1; k <= n; k++)
                    {
                        var b = Battle.CreatePrototype(j * 1000 + k, run);
                        b.Start();
                        var ai = new AutoPlayer();
                        int guard = 0;
                        while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 300000) { ai.Update(b, 0.05f); b.Tick(0.05f); }
                        if (b.Result != BattleResult.Victory) break;
                        if (k == n) { full++; bossWins++; bossSec += b.Time; hp += b.Allies.Sum(a => a.Hp) / (float)b.Allies.Sum(a => a.MaxHp); }
                    }
                }
                log($"  {lv}\t{full}/{journeys}\t{bossSec / Math.Max(1, bossWins):0}\t{100 * hp / Math.Max(1, bossWins):0}");
            }
        }
    }
}
