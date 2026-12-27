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
            // Unity 안에서는 저장된 숙련도(ProficiencyStore)가 연결돼 있음 → 점검하는 동안만 끊어서 "숙련도 모름 = 5단계" 기준으로 봄
            var savedSource = RunState.LevelSource;
            RunState.LevelSource = null;
            try
            {
                CardLibrary.AllDerivatives().ToList();
                var _ = CardLibrary.EngineCard; _ = CardLibrary.CapsuleCard; _ = CardLibrary.FullRepairCard; _ = CardLibrary.DensityCard;
                var __ = Equipment.All; var ___ = CardLibrary.Tubes;
                Tables();
                Rewards();
                Units();
                MarienTables();
                MarienUnits();
                CastilTables();
                CastilUnits();
                ColstinTables();
                ColstinUnits();
                ColstinTexts();
                DerivativeSweep();
                if (journeys > 0) Journeys(journeys);
            }
            finally { RunState.LevelSource = savedSource; }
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

        // ───────────────────────────── 마리엔 (2026-12-09, Docs/Characters/Marien_숙련도.md) ─────────────────────────────
        static void MarienTables()
        {
            log("[마리엔 단계표]");
            Check(Near(MarienProf.Amp(0), .15f) && Near(MarienProf.Amp(4), .25f) && Near(MarienProf.Amp(5), .25f) && Near(MarienProf.Amp(9), .30f) && Near(MarienProf.Amp(24), .425f) && Near(MarienProf.Amp(30), .4375f), "치유증폭 0 · 4 · 5 · 9 · 24 · 30단계");
            Check(!MarienProf.AmpShields(4) && MarienProf.AmpShields(5), "시그니처: 보호막 증폭은 5단계부터");
            Check(MarienProf.PassiveCapsules(9) == 0 && MarienProf.PassiveCapsules(10) == 1 && MarienProf.PassiveCapsules(20) == 2, "패시브 캡슐 생성 10 · 20단계");
            Check(MarienProf.CriticalBelow(14) == 0f && Near(MarienProf.CriticalBelow(15), .3f) && Near(MarienProf.CriticalBelow(25), .5f), "위급 증폭 15 · 25단계");
            int[] aid = { 2, 2, 3, 3, 4, 4 };
            for (int lv = 0; lv <= 5; lv++) Check(MarienProf.AidCapsules(lv, false) == aid[lv] && MarienProf.AidCapsules(lv, true) == aid[lv] + 2, $"응급 준비 캡슐 {lv}단계");
            Check(MarienProf.AidCapsules(30, false) == 4 && MarienProf.AidCapsules(30, true) == 6, "응급 준비 캡슐은 5단계에서 멈춤");
            Check(MarienProf.AidBonus(5, false) == 0 && MarienProf.AidBonus(9, false) == 12 && MarienProf.AidBonus(19, false) == 36 && MarienProf.AidBonus(24, false) == 48 && MarienProf.AidBonus(30, false) == 60, "응급 처치 강화 전 (끝까지 +3)");
            Check(MarienProf.AidBonus(9, true) == 20 && MarienProf.AidBonus(30, true) == 100, "응급 처치 강화 후 (끝까지 +5)");
            Check(Near(MarienProf.PrepAmp(10, false), .1f) && Near(MarienProf.PrepAmp(25, false), .4f) && Near(MarienProf.PrepAmp(25, true), .6f), "처치 준비");
            int[] curtain = { 20, 23, 25, 28, 30, 30, 32, 33, 34, 35 };
            for (int lv = 0; lv <= 9; lv++) Check(MarienProf.CurtainShield(lv, false) == curtain[lv], $"방열 커튼 {lv}단계 {MarienProf.CurtainShield(lv, false)} ({curtain[lv]})");
            Check(MarienProf.CurtainShield(24, false) == 48 && MarienProf.CurtainShield(30, false) == 49, "방열 커튼 24 · 30단계 (올림)");
            Check(MarienProf.CurtainShield(0, true) == 30 && MarienProf.CurtainShield(5, true) == 40 && MarienProf.CurtainShield(19, true) == 63 && MarienProf.CurtainShield(30, true) == 69, "방열 커튼 강화 후");
            Check(Near(MarienProf.HeatCut(10, false), .1f) && Near(MarienProf.HeatCut(25, false), .25f) && Near(MarienProf.HeatCut(25, true), .375f), "열 차단");
            Check(Near(MarienProf.GuardSeconds(0, false), 6f) && Near(MarienProf.GuardSeconds(5, false), 10f) && Near(MarienProf.GuardSeconds(30, false), 10f) && Near(MarienProf.GuardSeconds(0, true), 11f) && Near(MarienProf.GuardSeconds(30, true), 15f), "방호 강화 지속 시간 (5단계 상한)");
            Check(MarienProf.GuardShield(0, false) == 6 && MarienProf.GuardShield(5, false) == 10 && MarienProf.GuardShield(29, false) == 18 && MarienProf.GuardShield(30, true) == 27, "방호 강화 보호막");
            Check(MarienProf.KitHeal(0) == 20 && MarienProf.KitHeal(5) == 30 && MarienProf.KitHeal(30) == 49 && MarienProf.KitShield(0) == 10 && MarienProf.KitShield(5) == 15 && MarienProf.KitShield(30) == 25, "긴급 의료보급 캡슐 없을 때");
            Check(MarienProf.CapsuleHeal(0) == 25 && MarienProf.CapsuleHeal(5) == 35 && MarienProf.CapsuleHeal(19) == 50 && MarienProf.CapsuleHeal(30) == 54, "구급 캡슐 회복");
            Check(MarienProf.CapsuleShield(0) == 15 && MarienProf.CapsuleShield(5) == 25 && MarienProf.CapsuleShield(30) == 44, "구급 캡슐 보호막");
            Check(MarienProf.Smoke(9) == 0f && Near(MarienProf.Smoke(10), .01f, .0001f) && Near(MarienProf.Smoke(20), .02f, .0001f), "증기 연막 1% · 2%");
            Check(MarienProf.SecondTarget(14) == 0f && Near(MarienProf.SecondTarget(15), .5f) && Near(MarienProf.SecondTarget(25), 1f), "2명 처치");
        }

        /// <summary>로제타 · 마리엔 · 카스틸 파티, 마리엔 단계 lv (로제타 · 카스틸은 5단계)</summary>
        static Battle MakeM(int lv, int seed = 11)
        {
            var run = RunState.FromIds(new[] { CardLibrary.Rose, CardLibrary.Mari, CardLibrary.Cast }, CardLibrary.Mari);
            run.Levels[CardLibrary.Mari] = lv;
            var b = Battle.CreatePrototype(seed, run);
            b.EnemiesHold = true;
            foreach (var e in b.Enemies) { e.MaxHp = 100000; e.Hp = 100000; }
            b.Cost = 9f;
            b.DeckInsertOverride = d => int.MaxValue;
            return b;
        }

        static Unit Ally(Battle b, string id) => b.Allies.First(a => a.Char.Id == id);

        static void MarienUnits()
        {
            log("[마리엔 작동]");
            foreach (int lv in new[] { 0, 4, 5, 10, 15, 20, 25, 30 })
            {
                // 구급 캡슐: 다친 아군 회복 (치유증폭 · 위급 증폭)
                var b = MakeM(lv);
                var rose = Ally(b, CardLibrary.Rose);
                rose.Hp = 1;
                b.AddToDeck(CardLibrary.CapsuleCard, 1);
                Top(b, CardLibrary.CapsuleId);
                b.DrawOne(DrawSource.Natural);
                int h = MarienProf.CapsuleHeal(lv);
                float rate = MarienProf.Amp(lv) * (MarienProf.CriticalBelow(lv) > 0f ? 2f : 1f);
                int want = 1 + h + (int)Math.Ceiling(h * rate - 0.0001);
                Check(rose.Hp == Math.Min(rose.MaxHp, want), $"{lv}단계 캡슐 회복 1 → {rose.Hp} ({want})");

                // 방열 커튼: 보호막 (5단계부터 증폭), 커튼 몫 기록 · 열 차단 · 캡슐 생성
                var c = MakeM(lv);
                int capsBefore = InDeck(c, CardLibrary.CapsuleId);
                c.Play(Take(c, "m_curtain"));
                var cast = Ally(c, CardLibrary.Cast);
                int cs = MarienProf.CurtainShield(lv, false);
                int sw = cs + (lv >= 5 ? (int)Math.Ceiling(cs * MarienProf.Amp(lv) - 0.0001) : 0);
                Check(cast.Shield == sw && cast.CurtainShield == sw, $"{lv}단계 방열 커튼 보호막 {cast.Shield} · 커튼 {cast.CurtainShield} ({sw})");
                Check(Near(c.HeatCutNow, MarienProf.HeatCut(lv, false)), $"{lv}단계 열 차단 {c.HeatCutNow}");
                Check(InDeck(c, CardLibrary.CapsuleId) == capsBefore + 2 + MarienProf.PassiveCapsules(lv), $"{lv}단계 커튼 뒤 캡슐 {InDeck(c, CardLibrary.CapsuleId)}");
                // 커튼 몫은 마지막에 깎임: 다른 보호막 10을 더한 뒤 피해 20 → 커튼 몫 10만 깎임
                cast.Shield += 10;
                cast.Hp = cast.MaxHp;
                c.DealDamage(cast, 20, DamageType.None, null);
                Check(cast.CurtainShield == sw - 10, $"{lv}단계 커튼 보호막은 마지막에 깎임 ({cast.CurtainShield}, {sw - 10})");

                // 응급 준비: 캡슐 장수 · 응급 처치 · 처치 준비 · 30단계 돌아가는 캡슐
                var a = MakeM(lv);
                int before = InDeck(a, CardLibrary.CapsuleId);
                a.Play(Take(a, "m_aid"));
                Check(InDeck(a, CardLibrary.CapsuleId) == before + MarienProf.AidCapsules(lv, false) + MarienProf.PassiveCapsules(lv), $"{lv}단계 응급 준비 캡슐 {InDeck(a, CardLibrary.CapsuleId) - before}");
                Check(a.AidPending == MarienProf.AidBonus(lv, false), $"{lv}단계 응급 처치 {a.AidPending}");
                Check(Near(a.PrepAmpNow, MarienProf.PrepAmp(lv, false)), $"{lv}단계 처치 준비 {a.PrepAmpNow}");
                int returning = a.Deck.Count(x => x.ReturnsLeft > 0);
                Check(returning == (lv >= 30 ? MarienProf.AidCapsules(lv, false) : 0), $"{lv}단계 돌아가는 캡슐 {returning}");
                if (lv >= 30)
                {
                    var r = a.Deck.First(x => x.ReturnsLeft > 0);
                    a.Deck.Remove(r); a.Deck.Insert(0, r);
                    int ex = a.DerivativesExhausted;
                    a.DrawOne(DrawSource.Natural);
                    Check(a.Deck.Contains(r) && r.ReturnsLeft == 0 && a.DerivativesExhausted == ex, "30단계 캡슐이 맨 아래로 돌아감 (소멸로 세지 않음)");
                }
                // 응급 처치는 다음 회복 1번에 더해짐
                if (a.AidPending > 0)
                {
                    var ar = Ally(a, CardLibrary.Rose);
                    ar.Hp = 1;
                    int pend = a.AidPending;
                    a.Heal(ar, 10);
                    Check(a.AidPending == 0 && ar.Hp > 1 + 10 + pend, $"{lv}단계 응급 처치가 다음 회복에 더해짐 ({ar.Hp - 1})");
                }

                // 방호 강화: 지속 시간 · 보호막, 30단계는 카드 사용도 소멸로 셈
                var g = MakeM(lv);
                g.Play(Take(g, "m_guard"));
                Check(Near(g.GuardTimer, MarienProf.GuardSeconds(lv, false)), $"{lv}단계 방호 강화 {g.GuardTimer}초");
                var gr = Ally(g, CardLibrary.Rose);
                int s0 = gr.Shield;
                g.Play(Take(g, "r_valve"));
                Check((gr.Shield > s0) == (lv >= 30), $"{lv}단계 방호 강화: 카드 사용이 소멸로 셈 = {gr.Shield > s0}");

                // 긴급 의료보급 (리더 스킬): 30단계 부활
                var k = MakeM(lv);
                var kr = Ally(k, CardLibrary.Rose);
                kr.Hp = 0;
                k.Leader.LeaderCard.OnPlay(k, null);
                Check(kr.Alive == (lv >= 30), $"{lv}단계 긴급 의료보급 부활 = {kr.Alive}");
            }

            // 증기 연막 (10단계~) · 아멜칸토 게이지 보호
            {
                var b = MakeM(10);
                var e = b.Enemies.First(x => x.Alive && x.GaugeMax > 0f);
                foreach (var x in b.Enemies) x.Gauge = 0f;
                e.Gauge = e.GaugeMax * 0.5f;
                b.AddToDeck(CardLibrary.CapsuleCard, 1);
                Top(b, CardLibrary.CapsuleId);
                b.DrawOne(DrawSource.Natural);
                Check(Near(e.Gauge / e.GaugeMax, 0.49f, 0.0005f), $"10단계 증기 연막: 게이지 50% → {e.Gauge / e.GaugeMax * 100f:0.##}%");

                var run = RunState.FromIds(new[] { CardLibrary.Rose, CardLibrary.Mari, CardLibrary.Cast }, CardLibrary.Mari);
                run.Levels[CardLibrary.Mari] = 20;
                run.FixedEncounter = Encounters.FinalBoss();
                var f = Battle.CreatePrototype(3, run);
                f.EnemiesHold = true;
                var boss = f.Enemies.First(x => x.Rules != null);
                Check(boss.Rules.GaugeGuard, "아멜칸토 게이지 보호");
                boss.Gauge = boss.GaugeMax * 0.8f;
                f.PushGauge(boss, 0.5f);
                f.FlipGauge(boss);
                f.AddToDeck(CardLibrary.CapsuleCard, 1);
                Top(f, CardLibrary.CapsuleId);
                f.DrawOne(DrawSource.Natural);
                Check(Near(boss.Gauge / boss.GaugeMax, 0.8f, 0.0005f), $"아멜칸토 게이지가 줄지 않음 ({boss.Gauge / boss.GaugeMax * 100f:0.##}%)");
                boss.Gauge = boss.GaugeMax * 0.2f;
                f.FlipGauge(boss);
                Check(Near(boss.Gauge / boss.GaugeMax, 0.8f, 0.0005f), $"아멜칸토 게이지가 느는 반전은 그대로 ({boss.Gauge / boss.GaugeMax * 100f:0.##}%)");
            }

            // 30단계 비상 개봉 · 커튼 보호막 이월 (웨이브 1개 전투를 이김)
            {
                var run = RunState.FromIds(new[] { CardLibrary.Rose, CardLibrary.Mari, CardLibrary.Cast }, CardLibrary.Mari);
                run.Levels[CardLibrary.Mari] = 30;
                run.FixedEncounter = Encounters.Tutorial(50);
                var b = Battle.CreatePrototype(5, run);
                b.EnemiesHold = true;
                b.Cost = 9f;
                b.Play(Take(b, "m_curtain"));
                var rose = Ally(b, CardLibrary.Rose);
                rose.Hp = 1;
                int caps = InDeck(b, CardLibrary.CapsuleId);
                foreach (var e in b.Enemies.ToList()) b.DealDamage(e, 999999, DamageType.None, null, fixedDamage: true);
                for (int i = 0; i < 20 && b.Result == BattleResult.None; i++) b.Tick(0.05f); // 승리 판정은 다음 진행에서
                Check(b.Result == BattleResult.Victory, $"비상 개봉 시험 전투 승리 ({b.Result}, 웨이브 {b.WaveCount})");
                Check(caps > 0 && InDeck(b, CardLibrary.CapsuleId) == 0 && rose.Hp > 1, $"30단계 비상 개봉: 남은 캡슐 {caps}장 → {InDeck(b, CardLibrary.CapsuleId)}, 로제타 체력 {rose.Hp}");
                Check(run.CarriedShield.Count > 0 && run.CarriedShield.Values.All(v => v > 0), $"30단계 커튼 보호막 이월 {run.CarriedShield.Count}명");
                var next = Battle.CreatePrototype(6, run);
                Check(next.Allies.All(x => x.Shield > 0 && x.CurtainShield == x.Shield) && run.CarriedShield.Count == 0, "다음 전투 시작 때 커튼 보호막");
            }
        }

        // ───────────────────────────── 카스틸 (2026-12-11, Docs/Characters/Castil_숙련도.md) ─────────────────────────────
        static void CastilTables()
        {
            log("[카스틸 단계표]");
            var pre = new Dictionary<int, float> { { 0, .15f }, { 4, .35f }, { 5, .35f }, { 9, .45f }, { 14, .55f }, { 19, .65f }, { 24, .70f }, { 29, .725f }, { 30, .725f } };
            foreach (var kv in pre) Check(Near(CastilProf.PreheatPct(kv.Key), kv.Value), $"포신 예열 {kv.Key}단계 {CastilProf.PreheatPct(kv.Key)} (표 {kv.Value})");
            Check(!CastilProf.PreheatAllCards(4) && CastilProf.PreheatAllCards(5), "예열: 0~4단계는 기본 카드만");
            Check(CastilProf.PreheatTiers(29, 12) == 1 && CastilProf.PreheatTiers(30, 12) == 4 && CastilProf.PreheatTiers(30, 2) == 0 && CastilProf.PreheatTiers(5, 4) == 0 && CastilProf.PreheatTiers(5, 5) == 1, "예열 단 수 (30단계 문턱 3 · 상한 없음)");
            Check(CastilProf.UltDensity(9) == 0 && CastilProf.UltDensity(10) == 1 && CastilProf.CardDensity(14) == 0 && CastilProf.CardDensity(15) == 1 && CastilProf.ExhaustPerDensity(19) == 0 && CastilProf.ExhaustPerDensity(20) == 2 && !CastilProf.DoubleFire(24) && CastilProf.DoubleFire(25), "패시브 이정표 10 · 15 · 20 · 25");

            var load = new Dictionary<int, int> { { 0, 33 }, { 4, 45 }, { 5, 45 }, { 9, 51 }, { 14, 57 }, { 19, 63 }, { 24, 66 }, { 30, 68 } };
            var loadE = new Dictionary<int, int> { { 0, 48 }, { 5, 60 }, { 9, 69 }, { 14, 78 }, { 19, 87 }, { 24, 92 }, { 30, 94 } };
            foreach (var kv in load) Check(CastilProf.LoadDamage(kv.Key, false) == kv.Value, $"장전 사격 {kv.Key}단계 {CastilProf.LoadDamage(kv.Key, false)} (표 {kv.Value})");
            foreach (var kv in loadE) Check(CastilProf.LoadDamage(kv.Key, true) == kv.Value, $"장전 사격 강화 후 {kv.Key}단계 {CastilProf.LoadDamage(kv.Key, true)} (표 {kv.Value})");
            Check(CastilProf.LoadDensity(0, false) == 2 && CastilProf.LoadDensity(5, false) == 4 && CastilProf.LoadDensity(15, false) == 6 && CastilProf.LoadDensity(20, false) == 8, "장전 사격 밀도 증가 2 · 4 · 6 · 8");
            Check(CastilProf.LoadDensity(0, true) == 3 && CastilProf.LoadDensity(5, true) == 6 && CastilProf.LoadDensity(15, true) == 9 && CastilProf.LoadDensity(20, true) == 12, "장전 사격 강화 후 밀도 증가 3 · 6 · 9 · 12");
            Check(CastilProf.LoadExtraShots(9, false) == 0 && CastilProf.LoadExtraShots(10, false) == 1 && CastilProf.LoadExtraShots(20, false) == 2 && CastilProf.LoadExtraShots(10, true) == 2 && CastilProf.LoadExtraShots(20, true) == 4, "추가 사격 1 · 2 / 2 · 4");
            Check(CastilProf.LoadStack(24, false) == 0 && CastilProf.LoadStack(25, false) == 50 && CastilProf.LoadStack(25, true) == 75, "연속 장전 +50 / +75");

            Check(Near(CastilProf.PowderBonus(0, false), .55f) && Near(CastilProf.PowderBonus(5, false), .75f) && Near(CastilProf.PowderBonus(19, false), 1.05f) && Near(CastilProf.PowderBonus(24, false), 1.10f) && Near(CastilProf.PowderBonus(30, false), 1.125f), "화약 증량 보너스 강화 전");
            Check(Near(CastilProf.PowderBonus(0, true), .80f) && Near(CastilProf.PowderBonus(5, true), 1f) && Near(CastilProf.PowderBonus(19, true), 1.45f) && Near(CastilProf.PowderBonus(24, true), 1.525f) && Near(CastilProf.PowderBonus(30, true), 1.5625f), "화약 증량 보너스 강화 후");
            Check(CastilProf.PowderDensity(0, false) == 3 && CastilProf.PowderDensity(5, false) == 6 && CastilProf.PowderDensity(15, false) == 8 && CastilProf.PowderDensity(0, true) == 4 && CastilProf.PowderDensity(5, true) == 8 && CastilProf.PowderDensity(15, true) == 12, "화약 증량 밀도 증가 3 · 6 · 8 / 4 · 8 · 12");
            Check(CastilProf.PowderShare(9) == 0f && Near(CastilProf.PowderShare(10), .5f) && Near(CastilProf.PowderFuse(20, false), .05f) && Near(CastilProf.PowderFuse(20, true), .10f) && Near(CastilProf.PowderKeep(25), .5f) && !CastilProf.PowderFinal(29) && CastilProf.PowderFinal(30), "화약 배분 · 도화선 · 예비 장약 · 최종 장약");

            var shock = new Dictionary<int, int> { { 0, 30 }, { 4, 50 }, { 5, 50 }, { 9, 60 }, { 19, 80 }, { 24, 85 }, { 30, 88 } };
            var shockE = new Dictionary<int, int> { { 0, 55 }, { 5, 75 }, { 9, 90 }, { 19, 120 }, { 24, 128 }, { 30, 131 } };
            foreach (var kv in shock) Check(CastilProf.ShockBase(kv.Key, false) == kv.Value, $"약점 저격 {kv.Key}단계 {CastilProf.ShockBase(kv.Key, false)} (표 {kv.Value})");
            foreach (var kv in shockE) Check(CastilProf.ShockBase(kv.Key, true) == kv.Value, $"약점 저격 강화 후 {kv.Key}단계 {CastilProf.ShockBase(kv.Key, true)} (표 {kv.Value})");
            Check(CastilProf.ShockPerExhaust(9, false) == 5 && CastilProf.ShockPerExhaust(10, false) == 6 && CastilProf.ShockPerExhaust(20, false) == 7 && CastilProf.ShockPerExhaust(9, true) == 10 && CastilProf.ShockPerExhaust(10, true) == 12 && CastilProf.ShockPerExhaust(20, true) == 15, "약점 저격 배수");
            Check(CastilProf.ShockSeconds(4, true) == 0f && Near(CastilProf.ShockSeconds(5, false), 5f) && Near(CastilProf.ShockSeconds(30, true), 10f), "약점 저격 감전 0~4단계 없음 · 5 / 10초");
            Check(CastilProf.ShockDensity(24, false) == 6 && CastilProf.ShockDensity(25, false) == 8 && CastilProf.ShockDensity(24, true) == 8 && CastilProf.ShockDensity(25, true) == 12, "약점 저격 밀도 증가 25단계");

            var cannon = new Dictionary<int, int> { { 0, 140 }, { 3, 185 }, { 4, 200 }, { 5, 200 }, { 9, 230 }, { 14, 260 }, { 19, 290 }, { 24, 305 }, { 30, 313 } };
            foreach (var kv in cannon) Check(CastilProf.CannonBase(kv.Key) == kv.Value, $"전탄 발사 {kv.Key}단계 {CastilProf.CannonBase(kv.Key)} (표 {kv.Value})");
            Check(Near(CastilProf.CannonPerOvercharge(9), .35f) && Near(CastilProf.CannonPerOvercharge(10), .5f) && Near(CastilProf.CannonPerOvercharge(20), .7f), "응집 1당 35 · 50 · 70%");
            Check(!CastilProf.CannonAllEnemies(4) && CastilProf.CannonAllEnemies(5), "전탄 발사 0~4단계 단일");
            Check(CastilProf.DensityGain(29, 50) == 1 && CastilProf.DensityGain(30, 0) == 2 && CastilProf.DensityGain(30, 10) == 2 && CastilProf.DensityGain(30, 25) == 3 && CastilProf.DensityGain(30, 100) == 10, "연쇄 응집 (10%, 올림, 최소 2)");
            Check(Near(CastilProf.PierceSeconds(10), 3f) && CastilProf.BarrelEngrave(15) == 1 && Near(CastilProf.ScopeMul(20), 1.3f) && CastilProf.CaseEngrave(25) == 1 && CastilProf.PierceSeconds(9) == 0f && CastilProf.ScopeMul(19) == 1f, "탄약 응집 이정표");
        }

        /// <summary>카스틸 · 로제타 · 마리엔 파티 (카스틸 리더), 카스틸 단계 lv. 적은 버티기만 하고 약점 · 내성 타입이 없음</summary>
        static Battle MakeC(int lv, int seed = 13)
        {
            var run = RunState.FromIds(new[] { CardLibrary.Cast, CardLibrary.Rose, CardLibrary.Mari }, CardLibrary.Cast);
            run.Levels[CardLibrary.Cast] = lv;
            var b = Battle.CreatePrototype(seed, run);
            b.EnemiesHold = true;
            foreach (var e in b.Enemies) { e.MaxHp = 100000; e.Hp = 100000; e.WeakType = DamageType.None; e.ResistType = DamageType.None; }
            b.Cost = 2f;
            b.DeckInsertOverride = d => int.MaxValue;
            return b;
        }

        static int EnemyLoss(Battle b) => b.Enemies.Sum(e => e.MaxHp - e.Hp);

        static void CastilUnits()
        {
            log("[카스틸 작동]");
            {
                var run = RunState.FromIds(new[] { CardLibrary.Cast }, CardLibrary.Cast);
                run.Levels[CardLibrary.Cast] = 0;
                Check(run.MaxHpOf(run.Party[0]) == 202, $"0단계 체력 {run.MaxHpOf(run.Party[0])} (202)");
                run.Levels[CardLibrary.Cast] = 30;
                Check(run.MaxHpOf(run.Party[0]) == 282, $"30단계 체력 {run.MaxHpOf(run.Party[0])} (282)");
            }
            foreach (int lv in new[] { 0, 4, 5, 10, 15, 20, 25, 30 })
            {
                // 장전 사격: 피해 × (1 + 추가 사격), 밀도 증가 (+ 15단계 패시브 1장)
                var b = MakeC(lv);
                int before = InDeck(b, CardLibrary.DensityId);
                b.Play(Take(b, "c_load"));
                int shots = 1 + CastilProf.LoadExtraShots(lv, false);
                Check(EnemyLoss(b) == CastilProf.LoadDamage(lv, false) * shots, $"{lv}단계 장전 사격 피해 {EnemyLoss(b)} ({CastilProf.LoadDamage(lv, false)} × {shots})");
                int dens = CastilProf.LoadDensity(lv, false) + CastilProf.CardDensity(lv);
                Check(InDeck(b, CardLibrary.DensityId) - before == dens, $"{lv}단계 장전 사격 밀도 증가 {InDeck(b, CardLibrary.DensityId) - before} ({dens})");
                Check(b.LoadStackBonus == CastilProf.LoadStack(lv, false), $"{lv}단계 연속 장전 {b.LoadStackBonus}");

                // 포신 예열: 응집 5 → 장전 사격은 모든 단계에서, 약점 저격은 5단계부터
                var p = MakeC(lv);
                p.Overcharge = 5;
                p.Cost = 3f;
                var low = p.LowestHpEnemy();
                int hp0 = low.Hp;
                p.Play(Take(p, "c_shock"));
                int sd = CastilProf.ShockBase(lv, false) + p.DerivativesExhausted * CastilProf.ShockPerExhaust(lv, false);
                double exact = sd * (lv >= 5 ? 1.0 + CastilProf.PreheatPct(lv) : 1.0);
                int want = (int)Math.Round(exact);
                // 딱 .5에 걸리면 float 계산 순서 · 런타임(Unity Mono / .NET)에 따라 반올림이 위아래로 갈림 → 그때만 ±1 허용
                Check(hp0 - low.Hp == want || Math.Abs(exact - Math.Floor(exact) - 0.5) < 0.001 && Math.Abs(hp0 - low.Hp - exact) <= 0.5001, $"{lv}단계 약점 저격 피해 {hp0 - low.Hp} ({want}, 예열 {(lv >= 5 ? "적용" : "없음")})");
                Check(low.Statuses.ContainsKey(Status.Shock) == (lv >= 5), $"{lv}단계 약점 저격 감전 {(low.Statuses.ContainsKey(Status.Shock) ? "있음" : "없음")}");

                // 밀도 증가가 터짐: 응집 · 관통탄 · 각인 · 조준경
                var d = MakeC(lv);
                d.Overcharge = 20;
                d.AddToDeck(CardLibrary.DensityCard, 1);
                Top(d, CardLibrary.DensityId);
                d.DrawOne(DrawSource.Natural);
                Check(d.Overcharge == 20 + CastilProf.DensityGain(lv, 20), $"{lv}단계 밀도 증가 응집 {d.Overcharge} ({20 + CastilProf.DensityGain(lv, 20)})");
                Check(Near(d.PierceTimer, CastilProf.PierceSeconds(lv)) && d.BarrelEngraveBonus == CastilProf.BarrelEngrave(lv) && d.CaseEngraveBonus == CastilProf.CaseEngrave(lv), $"{lv}단계 관통탄 {d.PierceTimer} · 포신 각인 {d.BarrelEngraveBonus} · 탄피 각인 {d.CaseEngraveBonus}");
                Check((d.ScopeTarget != null) == (lv >= 20), $"{lv}단계 조준경 {(d.ScopeTarget != null ? d.ScopeTarget.Name : "없음")}");

                // 리더 스킬 전탄 발사: 0~4단계 단일 · 예열 없음, 5단계~ 모든 적, 25단계~ 2발 (첫 발은 응집을 소모하지 않음)
                var c = MakeC(lv);
                c.Overcharge = 10;
                c.LeaderCooldown = 0f;
                int ocUsed = 10;
                foreach (var e in c.Enemies) e.Statuses.Clear();
                int densBefore = InDeck(c, CardLibrary.DensityId);
                bool used = c.UseLeader();
                int perHit = CastilProf.Round(CastilProf.CannonBase(lv) * (1f + CastilProf.CannonPerOvercharge(lv) * ocUsed));
                float pre = lv >= 5 ? 1f + CastilProf.PreheatTiers(lv, ocUsed) * CastilProf.PreheatPct(lv) : 1f;
                int hit = (int)Math.Round(perHit * pre);
                int fires = CastilProf.DoubleFire(lv) ? 2 : 1;
                int targets = CastilProf.CannonAllEnemies(lv) ? c.Enemies.Count : 1;
                Check(used && EnemyLoss(c) == hit * fires * targets, $"{lv}단계 리더 전탄 발사 {EnemyLoss(c)} ({hit} × {fires}발 × {targets}명)");
                Check(c.Overcharge == 0, $"{lv}단계 전탄 발사 뒤 응집 {c.Overcharge}");
                int reload = CastilProf.CannonReload(lv) > 0f ? 5 : 0;
                Check(InDeck(c, CardLibrary.DensityId) - densBefore == reload + CastilProf.UltDensity(lv), $"{lv}단계 전탄 발사 뒤 밀도 증가 {InDeck(c, CardLibrary.DensityId) - densBefore} ({reload} + {CastilProf.UltDensity(lv)})");
                Check(Near(c.CannonCasing, ocUsed * CastilProf.CannonCasing(lv)), $"{lv}단계 탄피 {c.CannonCasing}");
            }

            // 두 번 쏘기 (25단계): 코스트 4면 장전 사격 2번 (두 번째는 연속 장전 +50), 코스트 3이면 1번
            {
                var b = MakeC(25);
                b.Cost = 4f;
                b.Play(Take(b, "c_load"));
                int d = CastilProf.LoadDamage(25, false), shots = 1 + CastilProf.LoadExtraShots(25, false);
                Check(b.Cost < 0.01f && EnemyLoss(b) == d * shots + (d + 50) * shots && b.LoadStackBonus == 100, $"두 번 쏘기: 코스트 {b.Cost} · 피해 {EnemyLoss(b)} ({d * shots + (d + 50) * shots}) · 연속 장전 {b.LoadStackBonus}");
                var o = MakeC(25);
                o.Cost = 3f;
                o.Play(Take(o, "c_load"));
                Check(Near(o.Cost, 1f) && o.LoadStackBonus == 50, $"두 번 쏘기: 코스트가 모자라면 1번 ({o.Cost}, {o.LoadStackBonus})");
            }
            // 화약 증량 30단계 최종 장약: 보너스가 최종 피해에 곱해짐
            {
                var b = MakeC(30);
                b.Overcharge = 9;
                b.CannonBoost = 1f;
                b.LeaderCooldown = 0f;
                b.UseLeader();
                float pre = 1f + 3 * CastilProf.PreheatPct(30);
                int first = (int)Math.Round(CastilProf.Round(313f * (1f + 0.7f * 9) * 2f) * pre);
                Check(b.Enemies.All(e => e.MaxHp - e.Hp == first * 2), $"최종 장약: 적마다 {b.Enemies[0].MaxHp - b.Enemies[0].Hp} ({first} × 2발)");
                Check(Near(b.CannonBoost, .5f), $"예비 장약: 보너스 {b.CannonBoost} (0.5)");
            }
            // 관통탄 (10단계): 관통 내성인 적에게도 내성 없이
            {
                var b = MakeC(10);
                var t = b.CurrentTarget();
                t.ResistType = DamageType.Pierce;
                b.AddToDeck(CardLibrary.DensityCard, 1);
                Top(b, CardLibrary.DensityId);
                b.DrawOne(DrawSource.Natural);
                int hp0 = t.Hp;
                b.Cost = 2f;
                b.Play(Take(b, "c_load"));
                int shot = CastilProf.LoadDamage(10, false);
                Check(hp0 - t.Hp == shot * 2, $"관통탄: 내성 적에게 {hp0 - t.Hp} ({shot * 2})");
                b.PierceTimer = 0f;
                hp0 = t.Hp;
                b.Cost = 2f;
                b.Play(Take(b, "c_load"));
                Check(hp0 - t.Hp == (int)Math.Round(shot * 0.7f) * 2, $"관통탄 끝: 내성 적에게 {hp0 - t.Hp} ({(int)Math.Round(shot * 0.7f) * 2})");
            }
            // 조준경 (20단계): 표식이 붙은 적은 카스틸의 피해 × 1.3
            {
                var b = MakeC(20);
                b.Enemies[0].Hp = 50000;
                b.AddToDeck(CardLibrary.DensityCard, 1);
                Top(b, CardLibrary.DensityId);
                b.DrawOne(DrawSource.Natural);
                Check(b.ScopeTarget == b.Enemies[0], "조준경: 체력이 가장 적은 적");
                b.Target = b.Enemies[0];
                int hp0 = b.Enemies[0].Hp;
                b.Cost = 2f;
                b.Play(Take(b, "c_load"));
                int shot = (int)Math.Round(CastilProf.LoadDamage(20, false) * 1.3f);
                Check(hp0 - b.Enemies[0].Hp == shot * 3, $"조준경: {hp0 - b.Enemies[0].Hp} ({shot} × 3)");
            }
            // 약점 저격 되돌이 (15단계): 감전된 적을 맞히면 2초 뒤 손으로, 손에 있는 동안 감전 없음
            {
                var b = MakeC(15);
                var low = b.LowestHpEnemy();
                b.ApplyStatus(low, Status.Shock, 5f);
                b.Cost = 3f;
                var s = Take(b, "c_shock");
                b.Play(s);
                Check(s.Zone == Zone.Discard, "되돌이: 쓴 뒤 버림 더미");
                for (int i = 0; i < 50; i++) b.Tick(0.05f);
                Check(s.Zone == Zone.Hand && s.ReturnedShot, $"되돌이: 2초 뒤 손 ({s.Zone}, {s.ReturnedShot})");
                foreach (var e in b.Enemies) e.Statuses.Clear();
                b.Cost = 3f;
                b.Play(s);
                Check(!b.Enemies.Any(e => e.Statuses.ContainsKey(Status.Shock)) && !s.ReturnedShot, "되돌아온 카드는 감전을 걸지 않음");
            }
            // 약점 저격 30단계: 뽑혀 손에 들어오면 체력이 가장 적은 적에게 감전
            {
                var b = MakeC(30);
                Top(b, "c_shock");
                b.DrawOne(DrawSource.Natural);
                Check(b.LowestHpEnemy().Statuses.ContainsKey(Status.Shock), "약점 저격 30단계: 뽑히면 감전");
            }
            // 패시브 15 · 20단계: 카드 → 밀도 증가, 파생 카드 2장 소멸 → 밀도 증가
            {
                var b = MakeC(20);
                b.Cost = 9f;
                int before = InDeck(b, CardLibrary.DensityId);
                b.Play(Take(b, "m_aid"));
                Check(InDeck(b, CardLibrary.DensityId) - before == 1, $"패시브 15단계: 마리엔 카드 → 밀도 증가 {InDeck(b, CardLibrary.DensityId) - before}");
                foreach (var cap in b.AddToDeck(CardLibrary.CapsuleCard, 2)) { b.Deck.Remove(cap); b.Deck.Insert(0, cap); }
                before = InDeck(b, CardLibrary.DensityId);
                b.DrawOne(DrawSource.Natural);
                Check(InDeck(b, CardLibrary.DensityId) - before == 1, $"패시브 20단계: 캡슐 2장 소멸 → 밀도 증가 {InDeck(b, CardLibrary.DensityId) - before}");
            }
            // 장전 사격 30단계 자동 장전: 밀도 증가 20장째에 장전 사격이 손으로
            {
                var b = MakeC(30);
                foreach (var h in b.Hand.Where(h => h.Def.Id == "c_load").ToList()) { b.Hand.Remove(h); h.Zone = Zone.Discard; b.Discard.Add(h); }
                b.DensityBursts = 19;
                b.AddToDeck(CardLibrary.DensityCard, 1);
                Top(b, CardLibrary.DensityId);
                b.DeckInsertOverride = d => 0;
                int inHand = b.Hand.Count(h => h.Def.Id == "c_load");
                b.DrawOne(DrawSource.Natural);
                Check(b.Hand.Count(h => h.Def.Id == "c_load") >= inHand + 1, $"자동 장전: 손의 장전 사격 {inHand} → {b.Hand.Count(h => h.Def.Id == "c_load")}");
            }
            // 전탄 발사 30단계 초과 피해 이월
            {
                var b = MakeC(30);
                b.Enemies[0].Hp = 1;
                b.Overcharge = 9;
                b.LeaderCooldown = 0f;
                b.UseLeader();
                float pre = 1f + 3 * CastilProf.PreheatPct(30);
                int hit = (int)Math.Round(CastilProf.Round(313f * (1f + 0.7f * 9)) * pre);
                int others = b.Enemies[1].MaxHp - b.Enemies[1].Hp;
                Check(!b.Enemies[0].Alive && others > hit * 2, $"초과 피해 이월: 남은 적 피해 {others} (전탄 발사 2발 {hit * 2}보다 큼)");
            }
            // 끝없는 밀도 증가 (30단계 · 패시브 20): 한 프레임에 처리하는 수에 한도 → 멈추지 않고 돌아옴
            {
                var b = MakeC(30);
                b.DeckInsertOverride = null;
                b.AddToDeck(CardLibrary.DensityCard, 2000);
                Top(b, CardLibrary.DensityId);
                var sw = System.Diagnostics.Stopwatch.StartNew();
                b.DrawOne(DrawSource.Natural);
                for (int i = 0; i < 20 && b.Result == BattleResult.None; i++) b.Tick(0.05f);
                Check(sw.ElapsedMilliseconds < 20000, $"밀도 증가 2000장: {sw.ElapsedMilliseconds}ms 안에 돌아옴 (응집 {b.Overcharge}, 터짐 {b.DensityBursts})");
            }
        }

        // ───────────────────────────── 콜스틴 (2026-12-27, Docs/Characters/Colstin_숙련도.md) ─────────────────────────────
        static void ColstinTables()
        {
            log("[콜스틴 단계표]");
            void Ints(string what, Func<int, int> f, params int[] pairs)
            {
                for (int i = 0; i < pairs.Length; i += 2) Check(f(pairs[i]) == pairs[i + 1], $"{what} {pairs[i]}단계 {f(pairs[i])} (표 {pairs[i + 1]})");
            }
            void Floats(string what, Func<int, float> f, params float[] pairs)
            {
                for (int i = 0; i < pairs.Length; i += 2) Check(Near(f((int)pairs[i]), pairs[i + 1]), $"{what} {pairs[i]}단계 {f((int)pairs[i])} (표 {pairs[i + 1]})");
            }
            Ints("방전 회로 피해", ColstinProf.Discharge, 0, 1, 1, 2, 4, 5, 5, 5, 6, 6, 9, 9, 10, 9, 14, 13, 19, 17, 24, 21, 29, 25, 30, 25);
            Ints("진공관 장수", ColstinProf.CircuitTubes, 4, 0, 5, 1, 19, 1, 20, 2, 30, 2);
            Ints("파생 카드 발동", ColstinProf.DerivativeTimes, 5, 1, 9, 1, 10, 2, 24, 2, 25, 3);
            Ints("빨강", ColstinProf.TubeRed, 0, 4, 4, 4, 5, 20, 9, 28, 14, 36, 19, 44, 24, 52, 29, 60, 30, 60);
            Ints("파랑", ColstinProf.TubeBlue, 0, 2, 5, 10, 9, 14, 14, 18, 19, 22, 24, 26, 30, 30);
            Ints("초록", ColstinProf.TubeGreen, 0, 5, 5, 25, 6, 27, 9, 30, 14, 35, 19, 40, 24, 44, 29, 48, 30, 48);
            Floats("노랑", ColstinProf.TubeYellow, 0, .3f, 5, 1.5f, 9, 1.8f, 14, 2.1f, 19, 2.4f, 24, 2.55f, 29, 2.625f, 30, 2.625f);
            Ints("보라 관통", ColstinProf.TubePurplePierce, 0, 0, 5, 0, 6, 1, 10, 5, 11, 6, 30, 25);
            Floats("빨강 강화", ColstinProf.RedBoost, 4, 0f, 5, .1f, 10, .2f, 15, .3f, 20, .4f, 25, .5f, 30, 1f);
            Floats("파랑 배율", ColstinProf.BlueMul, 4, 1f, 5, .9f, 10, .8f, 15, .7f, 20, .6f, 25, .5f, 30, .25f);
            Floats("노랑 배율", ColstinProf.YellowMul, 4, 1f, 5, .9f, 10, .8f, 20, .6f, 29, .5f, 30, .25f);
            Floats("보라 받는 피해", ColstinProf.PurpleVuln, 4, 0f, 5, .1f, 25, .5f, 30, .75f);
            Floats("초록 다음 회복", ColstinProf.GreenBoost, 19, 0f, 20, .1f, 25, .2f, 30, .4f);
            Floats("신호 교신 방전 +", lv => ColstinProf.SignalDischarge(lv, false), 5, 0f, 9, 4f, 14, 8f, 19, 12f, 24, 14f, 29, 15f);
            Floats("강화 신호 교신 방전 +", lv => ColstinProf.SignalDischarge(lv, true), 5, 0f, 9, 6f, 14, 12f, 19, 18f, 24, 21f, 29, 22.5f);
            Floats("신호 교신 코스트 회복", ColstinProf.SignalRefund, 0, 0f, 1, .2f, 4, .8f, 5, 0f);
            Floats("전파 증폭 코스트", lv => ColstinProf.AmpRefund(lv, false), 5, 0f, 9, .2f, 14, .4f, 19, .6f, 24, .7f, 29, .75f);
            Floats("강화 전파 증폭 코스트", lv => ColstinProf.AmpRefund(lv, true), 9, .3f, 14, .6f, 19, .9f, 24, 1.05f, 29, 1.125f);
            Floats("전파 증폭 시간", ColstinProf.AmpSeconds, 0, 4f, 4, 8f, 5, 0f);
            Ints("대량 발주 코스트", ColstinProf.OrderCost, 0, 7, 1, 7, 2, 6, 3, 6, 4, 5, 30, 5);
            Floats("대량 발주 자연 드로우", lv => ColstinProf.OrderDrawCut(lv, false), 5, 0f, 9, .16f, 14, .32f, 19, .48f, 24, .56f, 29, .6f);
            Floats("강화 대량 발주 자연 드로우", lv => ColstinProf.OrderDrawCut(lv, true), 9, .24f, 14, .48f, 19, .72f, 24, .84f, 29, .9f);
            Floats("우회 통신 되돌리기", ColstinProf.BypassReturn, 0, -2f, 1, -1.5f, 4, 0f, 5, 0f, 9, 1f, 14, 2f, 19, 3f, 24, 3.5f, 29, 3.75f, 30, 3.75f);
        }

        /// <summary>콜스틴 · 마리엔 · 카스틸 파티 (마리엔 리더: 드로우로 리더 대기시간이 엮이지 않게). 콜스틴 단계 lv, 나머지 5단계. 적은 버티기만 하고 약점 · 내성이 없음</summary>
        static Battle MakeK(int lv, string leader = null, int seed = 17)
        {
            var run = RunState.FromIds(new[] { CardLibrary.Cols, CardLibrary.Mari, CardLibrary.Cast }, leader ?? CardLibrary.Mari);
            run.Levels[CardLibrary.Cols] = lv;
            var b = Battle.CreatePrototype(seed, run);
            b.EnemiesHold = true;
            foreach (var e in b.Enemies) { e.MaxHp = 1000000; e.Hp = 1000000; e.WeakType = DamageType.None; e.ResistType = DamageType.None; }
            b.Cost = 8f;
            b.DeckInsertOverride = d => int.MaxValue;
            return b;
        }

        static int TubesIn(Battle b) => b.Deck.Count(x => CardLibrary.IsTube(x.Def));
        static CardInstance Epi(Battle b, string id) { var c = Take(b, id); b.ForceEpiphany(c.Def, false); return c; }
        static void BurstTube(Battle b, CardColor color)
        {
            b.AddToDeckTop(CardLibrary.Tube(color), 1);
            b.DrawOne(DrawSource.Natural);
        }

        static void ColstinUnits()
        {
            log("[콜스틴 작동]");
            var levels = new[] { 0, 4, 5, 9, 10, 15, 20, 25, 30 };
            // 패시브: 드로우 피해 · 진공관 장수와 코스트 · 자연 드로우 (전 대역)
            foreach (int lv in levels)
            {
                var b = MakeK(lv);
                Top(b, "m_aid", "m_curtain");
                int hp = EnemyLoss(b);
                b.DrawOne(DrawSource.Natural);
                Check(EnemyLoss(b) - hp == ColstinProf.Discharge(lv), $"{lv}단계 자연 드로우 피해 {EnemyLoss(b) - hp} ({ColstinProf.Discharge(lv)})");
                Check(TubesIn(b) == (lv >= 30 ? 1 : 0) && Near(b.Cost, lv >= 30 ? 7f : 8f), $"{lv}단계 자연 드로우 진공관 {TubesIn(b)} · 코스트 {b.Cost}");
                var sig = Take(b, "k_signal");
                Check(b.BaseCost(sig.Def) == (lv < 5 ? 1 : 0), $"{lv}단계 신호 교신 코스트 {b.BaseCost(sig.Def)}");
                float cost = b.Cost; int tubes = TubesIn(b); hp = EnemyLoss(b);
                b.Play(sig);
                int n = ColstinProf.CircuitTubes(lv);
                Check(TubesIn(b) - tubes == n, $"{lv}단계 신호 교신 진공관 {TubesIn(b) - tubes} ({n})");
                float want = -n - (lv < 5 ? 1 : 0) + ColstinProf.SignalRefund(lv);
                Check(Near(b.Cost - cost, want), $"{lv}단계 신호 교신 코스트 {b.Cost - cost} ({want})");
                int dmg = (int)Math.Ceiling(ColstinProf.Discharge(lv) + ColstinProf.SignalDischarge(lv, false) - 0.001f) * (lv >= 15 ? b.Enemies.Count(e => e.Alive) : 1);
                Check(EnemyLoss(b) - hp == dmg, $"{lv}단계 신호 교신 방전 피해 {EnemyLoss(b) - hp} ({dmg})");
                bool top = b.Deck.Count > 0 && CardLibrary.IsTube(b.Deck[0].Def), top2 = b.Deck.Count > 1 && CardLibrary.IsTube(b.Deck[1].Def);
                Check(top == (lv >= 10) && top2 == (lv >= 20), $"{lv}단계 직송: 맨 위 {top} · 둘째 {top2}");
                Check(sig.Zone == (lv >= 30 ? Zone.Deck : Zone.Discard) && (lv < 30 || b.Deck[b.Deck.Count - 1] == sig), $"{lv}단계 신호 교신이 간 곳 {sig.Zone}");
                // 코스트가 모자라면 무료
                b.Cost = 0.5f;
                Top(b, "c_load");
                int red = InDeck(b, "d_tube_red");
                var s2 = Take(b, "k_signal");
                if (lv >= 5) { b.Play(s2); Check(Near(b.Cost, 0.5f) && InDeck(b, "d_tube_red") - red == n, $"{lv}단계 코스트가 모자라면 무료: 코스트 {b.Cost}"); }
            }
            // 광역 송출 25단계: 상태이상에 걸린 적은 2배 (강화 후 3배), 강화 후 이중 회선 · 무한 교신 코스트 -1
            foreach (int lv in new[] { 20, 25, 30 })
            {
                var b = MakeK(lv);
                var sick = b.Enemies[0];
                b.ApplyStatus(sick, Status.Freeze, 99f);
                Top(b, "m_aid", "m_curtain");
                int hp = sick.MaxHp - sick.Hp;
                var sig = Epi(b, "k_signal");
                b.Play(sig);
                float one = ColstinProf.Discharge(lv) + ColstinProf.SignalDischarge(lv, true);
                int want = 2 * (int)Math.Ceiling(one * (lv >= 25 ? 3f : 1f) - 0.001f);
                Check(sick.MaxHp - sick.Hp - hp == want, $"강화 {lv}단계 상태이상 적의 방전 피해 {sick.MaxHp - sick.Hp - hp} ({want})");
                Check(b.Deck.Take(2).All(x => x.DualLine), $"강화 {lv}단계 이중 회선 표시");
                var aid = b.Hand.FirstOrDefault(x => x.Def.Id == "m_aid");
                Check(aid != null && b.EffectiveCost(aid) == b.BaseCost(aid.Def) - (lv >= 30 ? 1 : 0), $"강화 {lv}단계 다시 뽑은 카드 코스트 {(aid != null ? b.EffectiveCost(aid) : -1)}");
                if (lv >= 30 && aid != null)
                {
                    b.Cost = 10f;
                    b.Play(aid);
                    Check(aid.CarryCostMod == 0, "강화 30단계: 쓰고 나면 코스트 -1이 사라짐");
                }
            }
            // 진공관 기본 · 부가 효과
            foreach (int lv in levels)
            {
                float K = 1f + MarienProf.Amp(5);
                var b = MakeK(lv);
                int hp = EnemyLoss(b);
                BurstTube(b, CardColor.Red);
                int zaps = 2 * ColstinProf.Discharge(lv);
                Check(EnemyLoss(b) - hp == ColstinProf.TubeRed(lv) + zaps, $"{lv}단계 빨강 진공관 {EnemyLoss(b) - hp} ({ColstinProf.TubeRed(lv)} + 방전 {zaps})");
                Check(Near(b.RedBoost, ColstinProf.RedBoost(lv)), $"{lv}단계 다음 빨강 카드 +{b.RedBoost}");
                BurstTube(b, CardColor.Red);
                if (lv >= 5)
                {
                    Check(Near(b.RedBoost, 2 * ColstinProf.RedBoost(lv)), $"{lv}단계 빨강 누적은 더하기 {b.RedBoost}");
                    var tgt = b.CurrentTarget();
                    int before = tgt.Hp;
                    b.Cost = 10f; // 노랑 할인은 아직 없음
                    b.Play(Take(b, "c_load"));
                    int want = (int)Math.Ceiling(CastilProf.LoadDamage(5, false) * (1f + 2 * ColstinProf.RedBoost(lv)) - 0.001f);
                    Check(before - tgt.Hp == want, $"{lv}단계 빨강 강화된 장전 사격 {before - tgt.Hp} ({want})");
                    Check(Near(b.RedBoost, 0f), $"{lv}단계 빨강 강화를 다 씀 ({b.RedBoost})");
                }
                b = MakeK(lv);
                int sh = b.Allies[0].Shield;
                BurstTube(b, CardColor.Blue);
                BurstTube(b, CardColor.Blue);
                int blue = 2 * (ColstinProf.TubeBlue(lv) + (int)Math.Ceiling(ColstinProf.TubeBlue(lv) * MarienProf.Amp(5) - 0.0001));
                Check(b.Allies[0].Shield - sh == blue, $"{lv}단계 파랑 진공관 2장 보호막 {b.Allies[0].Shield - sh} ({blue})");
                float mul = ColstinProf.BlueMul(lv) * ColstinProf.BlueMul(lv);
                Check(Near(b.BlueMul, mul), $"{lv}단계 파랑 누적은 곱하기 {b.BlueMul} ({mul})");
                {
                    var foe = b.Enemies.First(e => e.Alive);
                    foreach (var o in b.Enemies.Where(e => e != foe)) { o.Hp = 0; }
                    foe.AoeEvery = 0; foe.AttackDamage = 100; foe.Rules = null;
                    var sums = b.Allies.Sum(a => a.Hp + a.Shield);
                    b.EnemiesHold = false;
                    foe.Gauge = foe.GaugeMax;
                    b.DrawTimer = 99f;
                    b.Tick(0.01f);
                    b.EnemiesHold = true;
                    int lost = sums - b.Allies.Sum(a => a.Hp + a.Shield), wantLost = (int)Math.Floor(100 * mul + 0.001f);
                    Check(lost == wantLost && Near(b.BlueMul, 1f), $"{lv}단계 파랑: 100 피해가 {lost} ({wantLost}) · 남은 배율 {b.BlueMul}");
                }
                b = MakeK(lv);
                foreach (var a in b.Allies) a.Hp = 10;
                BurstTube(b, CardColor.Green);
                int healed = b.Allies.Count(a => a.Hp > 10), who = Math.Min(b.Allies.Count, ColstinProf.GreenTargets(lv));
                int each = 10 + (int)Math.Ceiling(ColstinProf.TubeGreen(lv) * K - 0.0001f);
                Check(healed == who && b.Allies.Where(a => a.Hp > 10).All(a => a.Hp == each), $"{lv}단계 초록 진공관: {healed}명 ({who}) · 체력 {b.Allies.Max(a => a.Hp)} ({each})");
                BurstTube(b, CardColor.Green);
                Check(Near(b.GreenBoost, 2 * ColstinProf.GreenBoost(lv)), $"{lv}단계 다음 회복 +{b.GreenBoost} (진공관끼리는 소모 안 함)");
                if (lv >= 20)
                {
                    var a = b.Allies[0]; a.Hp = 10;
                    float g = b.GreenBoost;
                    b.Heal(a, 20);
                    int boosted = 20 + (int)Math.Ceiling(20 * g - 0.001f), want = 10 + boosted + (int)Math.Ceiling(boosted * MarienProf.Amp(5) - 0.0001);
                    Check(a.Hp == want && b.GreenBoost == 0f, $"{lv}단계 늘어난 회복 {a.Hp - 10} ({want - 10})");
                }
                b = MakeK(lv);
                b.Cost = 5f;
                Top(b, "m_aid");
                BurstTube(b, CardColor.Yellow);
                Check(Near(b.Cost, 5f + ColstinProf.TubeYellow(lv) - (lv >= 30 ? 0f : 0f)), $"{lv}단계 노랑 진공관 코스트 {b.Cost}");
                BurstTube(b, CardColor.Yellow);
                b.Cost = 10f;
                float ym = ColstinProf.YellowMul(lv) * ColstinProf.YellowMul(lv);
                var free = lv >= 5 ? Take(b, "k_signal") : null;
                if (free != null) { Top(b, "m_curtain"); b.Play(free); Check(Near(b.YellowMul, ym), $"{lv}단계 0코스트 카드는 할인을 소모하지 않음 {b.YellowMul} ({ym})"); }
                b.Cost = 10f;
                var load = Take(b, "c_load");
                Check(Near(b.PayCost(load), (float)Math.Round(2f * ym, 3), 0.002f), $"{lv}단계 할인된 장전 사격 코스트 {b.PayCost(load)} ({2f * ym})");
                b.Play(load);
                Check(Near(b.Cost, 10f - (float)Math.Round(2f * ym, 3), 0.002f) && b.YellowMul == 1f, $"{lv}단계 할인을 다 씀: 코스트 {b.Cost}");
                b = MakeK(lv);
                foreach (var o in b.Enemies.Skip(1)) o.Hp = 0;
                var foe2 = b.Enemies[0];
                BurstTube(b, CardColor.Purple);
                Check(foe2.Statuses.Count == 2 && foe2.Statuses.Values.All(v => Near(v, lv < 5 ? 1f : 5f)), $"{lv}단계 보라 진공관 상태이상 {foe2.Statuses.Count}종");
                Check(foe2.TubeMarks.Count == (lv >= 5 ? 1 : 0), $"{lv}단계 보라 중첩 {foe2.TubeMarks.Count}");
                if (lv >= 5)
                {
                    double v0 = Battle.TubeVuln(foe2, DamageType.None);
                    Check(Math.Abs(v0 - (1 + ColstinProf.PurpleVuln(lv))) < 0.001, $"{lv}단계 보라 받는 피해 ×{v0}");
                    BurstTube(b, CardColor.Purple);
                    Check(foe2.TubeMarks.Count == 2 && Math.Abs(Battle.TubeVuln(foe2, DamageType.None) - v0 * v0) < 0.001, $"{lv}단계 보라 중첩은 곱하기");
                    if (lv >= 30)
                    {
                        var on = foe2.TubeMarks[0].On[0];
                        var type = new[] { DamageType.Slash, DamageType.Burn, DamageType.Pierce, DamageType.Blunt }.First(t => Battle.WeakStatus(t) == on);
                        Check(Battle.TubeVuln(foe2, type) > v0 * v0 * 1.5, "30단계 보라: 그 상태이상의 약점이면 더");
                    }
                    b.DrawTimer = 99f;
                    for (int i = 0; i < 60; i++) { b.DrawTimer = 99f; b.Tick(0.1f); }
                    Check(foe2.Statuses.Count == 0 && foe2.TubeMarks.Count == 0, $"{lv}단계 상태이상이 풀리면 보라 중첩도 사라짐 ({foe2.TubeMarks.Count})");
                }
            }
            // 패시브 10 · 25단계: 콜스틴이 뽑은 파생 카드의 효과 2번 · 3번, 드로우는 1장
            foreach (int lv in levels)
            {
                var b = MakeK(lv);
                b.AddToDeckTop(CardLibrary.DensityCard, 1);
                b.Deck.Insert(1, Take2(b, "m_aid"));
                var sig = Take(b, "k_signal");
                Top(b, CardLibrary.DensityId, "m_aid");
                int hand = b.Hand.Count;
                b.Play(sig);
                Check(b.Overcharge == ColstinProf.DerivativeTimes(lv) && b.Hand.Count == hand, $"{lv}단계 콜스틴이 뽑은 밀도 증가: 응집 {b.Overcharge} ({ColstinProf.DerivativeTimes(lv)}) · 손패 {b.Hand.Count - hand:+0;-0;0}");
            }
            // 패시브 15단계: 진공관이 5번 뽑을 때마다 진공관 1장
            foreach (int lv in new[] { 14, 15 })
            {
                var b = MakeK(lv);
                b.AddToDeckTop(CardLibrary.Tube(CardColor.Blue), 5);
                int count = b.CircuitCount; float cost = b.Cost;
                b.DrawOne(DrawSource.Natural);
                Check(b.CircuitCount - count == (lv >= 15 ? 1 : 0) && Near(cost - b.Cost, lv >= 15 ? 1f : 0f), $"{lv}단계 진공관 5번 드로우 → 진공관 {b.CircuitCount - count} · 코스트 {b.Cost - cost}");
                Check(InDeck(b, "d_tube_blue") == (lv >= 15 ? 1 : 0), $"{lv}단계 직전에 소모된 파랑과 같은 색");
            }
            // 전파 증폭: 시간 · 코스트 회복 · 진공관 · 축전 · 더블 / 트리플
            foreach (int lv in levels)
                foreach (bool epi in new[] { false, true })
                {
                    string at = $"{(epi ? "강화 " : "")}{lv}단계 전파 증폭";
                    var b = MakeK(lv);
                    var amp = epi ? Epi(b, "k_amp") : Take(b, "k_amp");
                    int tubes = TubesIn(b);
                    b.Play(amp);
                    Check(b.AmpDraw == 1 && TubesIn(b) - tubes == ColstinProf.AmpTubes(lv, epi), $"{at}: 드로우 +{b.AmpDraw} · 진공관 {TubesIn(b) - tubes} ({ColstinProf.AmpTubes(lv, epi)})");
                    b.Cost = 10f;
                    b.Play(Take(b, "m_aid")); // 축전 1장
                    Check(b.AmpCharge == ColstinProf.AmpCharge(lv, epi), $"{at} 축전 {b.AmpCharge} ({ColstinProf.AmpCharge(lv, epi)})");
                    foreach (var o in b.Enemies.Skip(1)) o.Hp = 0;
                    b.Cost = 10f;
                    // 대량 발주로 봄 (신호 교신은 직송한 진공관을 늘어난 드로우가 바로 뽑아서 수가 달라짐)
                    var o1 = Take(b, "k_order");
                    o1.HandCostMod = -9;
                    Top(b, "c_load", "m_curtain", "c_shock");
                    int hp = EnemyLoss(b), circuits = b.CircuitCount, hand = b.Hand.Count;
                    b.Play(o1);
                    int rep = ColstinProf.AmpRepeat(lv, epi), n = ColstinProf.CircuitTubes(lv);
                    int zap = ColstinProf.Discharge(lv) + ColstinProf.AmpCharge(lv, epi);
                    Check(b.Hand.Count == hand + 2 + (lv >= 30 ? 1 : 0) && EnemyLoss(b) - hp == zap * rep * 3, $"{at} → 대량 발주: 손패 {b.Hand.Count - hand:+0;-0;0} · 방전 {EnemyLoss(b) - hp} ({zap * rep * 3})");
                    Check(b.CircuitCount - circuits == 3 * n * rep, $"{at} → 진공관 {b.CircuitCount - circuits} ({3 * n * rep})");
                    float want = 10f + ColstinProf.AmpRefund(lv, epi);
                    for (int i = 3 * (rep > 2 ? 1 : rep); i > 0 && n > 0 && want >= n; i--) want -= n; // 모자라면 그때부터 무료
                    Check(Near(b.Cost, want), $"{at} → 코스트 {b.Cost} ({want})");
                    Check(b.AmpDraw == 0 && b.AmpCharge == 0, $"{at}이 다 쓰임");
                    b.Play(epi ? Take(b, "k_amp") : Take(b, "k_amp"));
                    b.DrawTimer = 99f;
                    for (int i = 0; i < 85; i++) b.Tick(0.1f);
                    Check((b.AmpDraw > 0) == (lv >= 5), $"{at}: 8.5초 뒤 드로우 +{b.AmpDraw}");
                }
            // 대량 발주: 코스트 · 자연 드로우 당기기 · 복사본 · 손패로
            foreach (int lv in levels)
                foreach (bool epi in new[] { false, true })
                {
                    string at = $"{(epi ? "강화 " : "")}{lv}단계 대량 발주";
                    var b = MakeK(lv);
                    Top(b, "m_aid", "c_shock"); // 응급 준비보다 약점 저격이 비쌈
                    var o = epi ? Epi(b, "k_order") : Take(b, "k_order");
                    Check(b.BaseCost(o.Def) == (lv >= 4 ? 5 : lv >= 2 ? 6 : 7), $"{at} 코스트 {b.BaseCost(o.Def)}");
                    b.DrawTimer = 5f;
                    int hand = b.Hand.Count;
                    b.Play(o);
                    Check(Near(b.DrawTimer, 5f * (1f - ColstinProf.OrderDrawCut(lv, epi))), $"{at} 자연 드로우까지 {b.DrawTimer}");
                    Check(b.Hand.Count == hand + 1 + (lv >= 30 ? 1 : 0) && o.Zone == (lv >= 30 ? Zone.Hand : Zone.Discard), $"{at}: 손패 {b.Hand.Count - hand:+0;-0;0} · 간 곳 {o.Zone}");
                    var copies = b.Deck.Where(x => x.Def.IsCopy).ToList();
                    int want = lv < 10 ? 0 : lv < 20 ? 1 : 2 * ColstinProf.OrderCopiesEach(lv, epi);
                    Check(copies.Count == want, $"{at} 복사본 {copies.Count} ({want})");
                    if (lv >= 15 && lv < 20) Check(copies.All(x => x.Def.Id == "c_shock"), $"{at}: 비싼 카드를 복사");
                    Check(copies.All(x => x.Def.IsDerivative && x.Def.ExhaustOnPlay && b.EffectiveCost(x) == Math.Max(0, b.BaseCost(x.Def) - ColstinProf.OrderCopyCut(lv, epi))), $"{at} 복사본의 코스트 · 성질");
                }
            // 복사본: 콜스틴이 뽑으면 효과 2번 · 3번, 소멸로 셈, 복사본을 쓰면 원래 주인의 특성은 받지 않음
            foreach (int lv in new[] { 10, 25 })
            {
                var b = MakeK(lv);
                var src = Take(b, "m_aid");
                var copy = b.AddToDeck(src.Def.Copy(), 1)[0];
                b.Deck.Remove(copy); b.Deck.Insert(0, copy);
                b.Play(Take(b, "k_signal"));
                Check(copy.Zone == Zone.Hand, $"{lv}단계 복사본이 손에");
                b.Cost = 10f;
                int caps = InDeck(b, CardLibrary.CapsuleId), ex = b.DerivativesExhausted;
                float cost = b.PayCost(copy);
                b.Play(copy);
                int put = InDeck(b, CardLibrary.CapsuleId) - caps;
                Check(put == 4 * ColstinProf.DerivativeTimes(lv), $"{lv}단계 콜스틴이 뽑은 응급 준비 복사본: 캡슐 {put} ({4 * ColstinProf.DerivativeTimes(lv)})");
                Check(copy.Zone == Zone.Exhausted && b.DerivativesExhausted == ex + 1 && Near(b.Cost, 10f - cost), $"{lv}단계 복사본은 소멸 {copy.Zone} · 코스트 {b.Cost}");
            }
            // 마이너스 발주 (강화 30단계)
            {
                var b = MakeK(30);
                var o = Epi(b, "k_order");
                o.HandCostMod = -5;
                b.Cost = 10f;
                b.Play(Take(b, "m_aid"));
                Check(o.HandCostMod == -6 && b.EffectiveCost(o) == 0 && b.OrderOvershoot(o) == 1, $"마이너스 발주: 할인 {o.HandCostMod} · 0 아래 {b.OrderOvershoot(o)}");
                var n = MakeK(29);
                var o2 = Epi(n, "k_order");
                o2.HandCostMod = -5;
                n.Cost = 10f;
                n.Play(Take(n, "m_aid"));
                Check(o2.HandCostMod == -5 && n.OrderOvershoot(o2) == 0, "29단계는 0에서 멈춤");
            }
            // 우회 통신: 되돌리는 코스트 · 즉시 송신 · 전파 방해 · 전면 송신
            foreach (int lv in levels)
            {
                var b = MakeK(lv, CardLibrary.Cols);
                b.LeaderCooldown = 0f;
                b.Cost = 6f;
                Top(b, "m_curtain", "m_curtain");
                foreach (var e in b.Enemies) { e.Gauge = e.GaugeMax * 0.5f; }
                float gauge = b.Enemies.Sum(e => e.Gauge / e.GaugeMax);
                int ex = b.DerivativesExhausted, tubes = TubesIn(b), hand = b.Hand.Count;
                Check(b.UseLeader(), $"{lv}단계 우회 통신 사용");
                int made = 2 * ColstinProf.CircuitTubes(lv), now = lv >= 30 ? made : Math.Min(made, ColstinProf.BypassInstant(lv));
                Check(b.Hand.Count == hand + 2 && Near(b.Cost, 6f + ColstinProf.BypassReturn(lv)), $"{lv}단계 우회 통신 코스트 {b.Cost} ({6f + ColstinProf.BypassReturn(lv)})");
                Check(b.DerivativesExhausted - ex == now && TubesIn(b) - tubes == (lv >= 30 ? made : made - now), $"{lv}단계 즉시 송신 {b.DerivativesExhausted - ex} ({now}) · 덱에 {TubesIn(b) - tubes}");
                float moved = gauge - b.Enemies.Sum(e => e.Gauge / e.GaugeMax);
                Check(Near(moved, 2 * ColstinProf.BypassJam(lv), 0.002f), $"{lv}단계 전파 방해 {moved} ({2 * ColstinProf.BypassJam(lv)})");
            }
            // 30단계 무한 교신 · 상시 발주 · 전 대역 · 트리플이 겹쳐도 멈추지 않음
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var run = RunState.FromIds(new[] { CardLibrary.Cols, CardLibrary.Mari, CardLibrary.Iso, CardLibrary.Rose }, CardLibrary.Cols); // 카스틸은 적이 바로 쓰러져서 뺌
                run.UseFixedLevels(30);
                var b = Battle.CreatePrototype(5, run);
                foreach (var id in new[] { "k_signal", "k_amp", "k_order" }) b.ForceEpiphany(b.Deck.First(x => x.Def.Id == id).Def, false);
                b.EnemiesHold = true;
                foreach (var e in b.Enemies) { e.MaxHp = 2000000000; e.Hp = 2000000000; }
                b.Start();
                var ai = new AutoPlayer();
                int most = 0;
                for (int i = 0; i < 1200 && b.Result == BattleResult.None; i++)
                {
                    ai.Update(b, 0.05f); b.Tick(0.05f);
                    most = Math.Max(most, b.Deck.Count);
                    foreach (var e in b.Enemies.Where(x => x.Alive)) e.Hp = e.MaxHp; // 쓰러지지 않게 채움
                    if (sw.ElapsedMilliseconds > 60000) break;
                }
                log($"  30단계 강화 콜스틴 60초: {sw.ElapsedMilliseconds}ms · 전투 시간 {b.Time:0.0}초 · 덱 최대 {most}장 · 진공관 {b.CircuitCount} · 결과 {b.Result}");
                Check(sw.ElapsedMilliseconds < 60000, "30단계 강화 콜스틴이 너무 느림");
            }
        }

        static CardInstance Take2(Battle b, string id) { var c = b.Deck.First(x => x.Def.Id == id); b.Deck.Remove(c); return c; }

        /// <summary>0~30단계 콜스틴 문구가 수치 · 이정표와 맞는지</summary>
        static void ColstinTexts()
        {
            log("[콜스틴 문구 0~30단계]");
            var keep = RunState.LevelSource;
            try
            {
                for (int lv = 0; lv <= 30; lv++)
                {
                    int at = lv;
                    RunState.LevelSource = id => at;
                    var ch = CardLibrary.Character(CardLibrary.Cols);
                    CardDef C(string id) => ch.Cards.First(c => c.Id == id);
                    Check(ch.PassiveDesc.Contains($"관통 피해 {ColstinProf.Discharge(lv)} ") && ch.PassiveDesc.Contains("전 대역") == (lv >= 30) && ch.PassiveDesc.Contains("번 더 발동") == (lv >= 10), $"{lv}단계 패시브 문구 ({ch.PassiveDesc})");
                    var sig = C("k_signal"); var amp = C("k_amp"); var ord = C("k_order");
                    Check(sig.Cost == (lv < 5 ? 1 : 0) && ord.Cost == ColstinProf.OrderCost(lv), $"{lv}단계 카드에 적힌 코스트 {sig.Cost} · {ord.Cost}");
                    Check(sig.Desc.Contains("직송") == (lv >= 10) && sig.Desc.Contains("광역 송출") == (lv >= 15) && sig.Desc.Contains("무한 교신") == (lv >= 30) && !sig.Desc.Contains("이중 회선") && sig.DescEpiphany.Contains("이중 회선") == (lv >= 20), $"{lv}단계 신호 교신 문구");
                    Check(amp.Desc.Contains("축전") == (lv >= 15) && amp.Desc.Contains("더블") == (lv >= 30) && amp.DescEpiphany.Contains("트리플") == (lv >= 30) && amp.DescEpiphany.Contains("[진공관]"), $"{lv}단계 전파 증폭 문구");
                    Check(ord.Desc.Contains("[복사본]") == (lv >= 10) && ord.Desc.Contains("가장 비싼") == (lv >= 15 && lv < 20) && ord.Desc.Contains("상시 발주") == (lv >= 30) && ord.DescEpiphany.Contains("0 아래로도") == (lv >= 30), $"{lv}단계 대량 발주 문구");
                    Check(ch.LeaderCard.Desc.Contains("즉시 송신") == (lv >= 10 && lv < 30) && ch.LeaderCard.Desc.Contains("전파 방해") == (lv >= 15) && ch.LeaderCard.Desc.Contains("전면 송신") == (lv >= 30), $"{lv}단계 우회 통신 문구");
                    Check(CardLibrary.Tubes[0].Desc.Contains($"관통 피해 {ColstinProf.TubeRed(lv)}.") && CardLibrary.Tubes[0].Desc.Contains("다음에") == (lv >= 5), $"{lv}단계 빨강 진공관 문구");
                    if (lv == 4 || lv == 5 || lv == 25 || lv == 30)
                    {
                        log($"  {lv}단계 패시브: {ch.PassiveDesc.Replace("\n", " / ")}");
                        foreach (var c in new[] { sig, amp, ord }) log($"    {c.Name}: {c.Desc.Replace("\n", " / ")}\n      강화: {c.DescEpiphany.Replace("\n", " / ")}");
                        log($"    {ch.LeaderCard.Name}: {ch.LeaderCard.Desc}");
                        foreach (var t in CardLibrary.Tubes) log($"    {t.Name}: {t.Desc}");
                    }
                }
            }
            finally { RunState.LevelSource = keep; CardLibrary.Character(CardLibrary.Cols); }
        }

        // ───────────────────────────── 4) 자동 여정 ─────────────────────────────
        // ───────────────────────────── 파생 카드 0~30단계 (2026-12-16) ─────────────────────────────
        /// <summary>
        /// 숙련도 탭에 보이는 파생 카드 문구(그 단계로 만든 카드 설명)와 실제 전투 효과가 0~30단계 전부에서 맞는지.
        /// [최신 기관]: 5단계 전에는 아무 카드도 넣지 않음 · 발동 코스트 회복 · 증기 피스톤 / 문구의 이정표 4개가 단계표와 같은 단계에서 켜짐.
        /// [구급 캡슐]: 회복량 · 문구의 회복 · 보호막 · 연막 · 두 명 처치 · 비상 개봉. [밀도 증가]: 응집 · 관통탄 · 각인 · 조준경과 문구
        /// </summary>
        static void DerivativeSweep()
        {
            log("[파생 카드 0~30단계 · 문구와 효과]");
            int before = fails;
            var keep = RunState.LevelSource;
            string Desc(string charId, CardDef d, int lv)
            {
                try { RunState.LevelSource = id => lv; CardLibrary.Character(charId); return d.Desc; }
                finally { RunState.LevelSource = keep; CardLibrary.Character(charId); }
            }
            for (int lv = Proficiency.MinLevel; lv <= Proficiency.MaxLevel; lv++)
            {
                // ── 로제타 [최신 기관] ──
                string eng = Desc(CardLibrary.Rose, CardLibrary.EngineCard, lv);
                int engines = 0;
                foreach (var id in new[] { "r_valve", "r_tune", "r_update", "r_overclock" })
                {
                    var b = Make(lv);
                    b.Cost = 10f;
                    var c = Take(b, id);
                    if (c == null) continue;
                    b.Play(c);
                    engines += InDeck(b, CardLibrary.EngineId);
                }
                if (lv < 5) Check(engines == 0, $"{lv}단계: [최신 기관]이 생기지 않아야 함 ({engines}장)");
                else Check(engines > 0, $"{lv}단계: 로제타 카드를 쓰면 [최신 기관]이 생겨야 함");
                {
                    var b = Make(lv);
                    float cost = b.Cost;
                    BurstEngine(b);
                    float want = RosettaProf.EngineCost(lv) + RosettaProf.PassiveCost(lv);
                    Check(Near(b.Cost - cost, want), $"{lv}단계 최신 기관 발동 코스트 +{b.Cost - cost} (발동 {RosettaProf.EngineCost(lv)} + 패시브 {RosettaProf.PassiveCost(lv)})");
                    Check(Near(b.PistonOf(CardLibrary.Mari), RosettaProf.EnginePiston(lv)), $"{lv}단계 증기 피스톤 {b.PistonOf(CardLibrary.Mari)} ({RosettaProf.EnginePiston(lv)})");
                }
                Check(eng.Contains($"코스트 {RosettaProf.N(RosettaProf.EngineCost(lv))} 회복"), $"{lv}단계 최신 기관 문구의 코스트 회복 ({eng})");
                Check(eng.Contains("위쪽 절반") == RosettaProf.EnginePriority(lv), $"{lv}단계 최신 기관 문구: 우선 투입");
                Check(eng.Contains("다음 카드") == (RosettaProf.EnginePiston(lv) > 0f), $"{lv}단계 최신 기관 문구: 증기 피스톤");
                Check(eng.Contains("돌아감") == (RosettaProf.EngineReturnChance(lv) > 0f), $"{lv}단계 최신 기관 문구: 순환");
                Check(eng.Contains("고철 더미") == RosettaProf.EngineBurnJunk(lv), $"{lv}단계 최신 기관 문구: 고철 소각");
                Check(eng.Contains("가득 차 있어도") == RosettaProf.EngineDirect(lv), $"{lv}단계 최신 기관 문구: 직결");

                // ── 마리엔 [구급 캡슐] ──
                string cap = Desc(CardLibrary.Mari, CardLibrary.CapsuleCard, lv);
                {
                    var b = MakeM(lv);
                    var rose = Ally(b, CardLibrary.Rose);
                    rose.Hp = 1;
                    b.AddToDeck(CardLibrary.CapsuleCard, 1);
                    Top(b, CardLibrary.CapsuleId);
                    b.DrawOne(DrawSource.Natural);
                    int h = MarienProf.CapsuleHeal(lv);
                    float rate = MarienProf.Amp(lv) * (MarienProf.CriticalBelow(lv) > 0f ? 2f : 1f);
                    int want = 1 + h + (int)Math.Ceiling(h * rate - 0.0001);
                    Check(rose.Hp == Math.Min(rose.MaxHp, want), $"{lv}단계 캡슐 회복 1 → {rose.Hp} ({want})");
                }
                Check(cap.Contains($"아군 {MarienProf.CapsuleHeal(lv)} 회복") && cap.Contains($"보호막 {MarienProf.CapsuleShield(lv)}"), $"{lv}단계 캡슐 문구의 회복 · 보호막 ({cap})");
                Check(cap.Contains("행동 게이지") == (MarienProf.Smoke(lv) > 0f) && (MarienProf.Smoke(lv) == 0f || cap.Contains($"-{MarienProf.Pct(MarienProf.Smoke(lv))}")), $"{lv}단계 캡슐 문구: 증기 연막");
                Check(cap.Contains("두 번째로") == (MarienProf.SecondTarget(lv) > 0f), $"{lv}단계 캡슐 문구: 두 명 처치");
                Check(cap.Contains("남은 캡슐") == MarienProf.EmergencyOpen(lv), $"{lv}단계 캡슐 문구: 비상 개봉");

                // ── 카스틸 [밀도 증가] ──
                string den = Desc(CardLibrary.Cast, CardLibrary.DensityCard, lv);
                {
                    var d = MakeC(lv);
                    d.Overcharge = 20;
                    d.AddToDeck(CardLibrary.DensityCard, 1);
                    Top(d, CardLibrary.DensityId);
                    d.DrawOne(DrawSource.Natural);
                    Check(d.Overcharge == 20 + CastilProf.DensityGain(lv, 20), $"{lv}단계 밀도 증가 응집 {d.Overcharge} ({20 + CastilProf.DensityGain(lv, 20)})");
                    Check(Near(d.PierceTimer, CastilProf.PierceSeconds(lv)) && d.BarrelEngraveBonus == CastilProf.BarrelEngrave(lv) && d.CaseEngraveBonus == CastilProf.CaseEngrave(lv),
                        $"{lv}단계 관통탄 {d.PierceTimer} · 포신 각인 {d.BarrelEngraveBonus} · 탄피 각인 {d.CaseEngraveBonus}");
                    Check((d.ScopeTarget != null) == (CastilProf.ScopeMul(lv) > 1f), $"{lv}단계 조준경 {(d.ScopeTarget != null ? d.ScopeTarget.Name : "없음")}");
                }
                Check(den.Contains("내성") == (CastilProf.PierceSeconds(lv) > 0f), $"{lv}단계 밀도 증가 문구: 관통탄");
                Check(den.Contains("전탄 발사 기본 피해") == (CastilProf.BarrelEngrave(lv) > 0), $"{lv}단계 밀도 증가 문구: 포신 각인");
                Check(den.Contains("조준 표식") == (CastilProf.ScopeMul(lv) > 1f), $"{lv}단계 밀도 증가 문구: 조준경");
                Check(den.Contains("카스틸 카드 피해") == (CastilProf.CaseEngrave(lv) > 0), $"{lv}단계 밀도 증가 문구: 탄피 각인");
                Check(den.Contains("10%") == (lv >= 30), $"{lv}단계 밀도 증가 문구: 연쇄 응집");
            }
            log($"  0~30단계 31개 × 파생 카드 3종: 실패 {fails - before}건");
        }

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
