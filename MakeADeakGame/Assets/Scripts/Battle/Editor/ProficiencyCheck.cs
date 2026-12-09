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
