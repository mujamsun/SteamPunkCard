using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace SteamPunkCard.Battle.EditorTools
{
    /// <summary>
    /// 장비 점검 (2026-11-22, 장비 11종 → 44종). UnityEngine을 쓰지 않아서 콘솔 시뮬레이션(_balance_sim, equip 모드)에서도 그대로 돌아감.
    /// 1. 효과마다 단위 확인  2. 장비 1개씩 끼고 고정 5전 여정  3. 전투원마다 무작위 장비 3개를 끼고 여정
    /// 에디터에서는 메뉴 SteamPunkCard > 장비 점검 (EquipCheckMenu)
    /// </summary>
    public static class EquipCheck
    {
        public static volatile bool Cancel;
        /// <summary>확인 묶음 하나를 시작할 때마다 그 이름으로 불림 (어디서 멈추거나 죽었는지 찾을 때)</summary>
        public static Action<string> Progress;
        static Action<string> log;
        static int fails;
        static readonly object gate = new object();

        static void Say(string s) { lock (gate) log(s); }

        static void Check(bool ok, string what)
        {
            if (ok) return;
            lock (gate) { fails++; if (fails <= 40) log("FAIL: " + what); }
        }

        static void Case(string name, Action body)
        {
            if (Cancel) return;
            Progress?.Invoke(name);
            try { body(); }
            catch (Exception e) { Check(false, $"{name}: {e.GetType().Name} {e.Message}\n{e.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}"); }
        }

        /// <summary>실패한 확인의 수를 돌려줌</summary>
        public static int Run(int journeys, Action<string> output)
        {
            log = output;
            fails = 0;
            Cancel = false;
            // 지연 초기화되는 정적 카드를 여러 스레드가 동시에 만들지 않게 미리 만들어 둠
            CardLibrary.AllDerivatives().ToList(); var _ = CardLibrary.EngineCard; _ = CardLibrary.CapsuleCard; _ = CardLibrary.FullRepairCard;

            Check(Equipment.All.Select(e => e.Id).Distinct().Count() == Equipment.All.Count, "duplicate equip id");
            Check(Equipment.All.Select(e => e.Name).Distinct().Count() == Equipment.All.Count, "duplicate equip name");
            foreach (var e in Equipment.All)
                Check(!string.IsNullOrEmpty(e.Short) && e.Short.Length <= 22 && !string.IsNullOrEmpty(e.Desc), $"short text of {e.Id}: {e.Short}");
            Say($"[equip] {Equipment.All.Count}종: " + string.Join(", ", Equipment.All.GroupBy(e => e.Role).Select(g => $"{g.Key} {g.Count()}")));

            Units();
            Say($"[equip] unit checks done, fails={fails}");
            if (!Cancel) Single(journeys);
            if (!Cancel) Mixed(journeys);
            Say(Cancel ? "[equip] 중단됨" : $"[equip] all done, total fails={fails}");
            return fails;
        }

        // ───────────────────────── 헬퍼 ─────────────────────────
        static RunState NewRun(string[] ids = null, string leader = null)
        {
            var p = new PartyPreset { members = (ids ?? CardLibrary.DefaultPartyIds).ToList(), leader = leader ?? CardLibrary.DefaultLeaderId };
            p.Normalize();
            return p.CreateRun(-1, prototype: false);
        }

        static RunState With(string who, params string[] equips)
        {
            var run = NewRun();
            var ch = run.Party.Find(c => c.Id == who);
            foreach (var id in equips) { var def = Equipment.Get(id); Check(def != null, "no such equip " + id); run.Equip(ch, def); }
            return run;
        }

        /// <summary>모든 카드를 원래 장수대로 가진 여정으로</summary>
        static RunState Full(RunState run)
        {
            foreach (var ch in run.Party) foreach (var d in ch.Cards) if (run.InCardPool(ch, d)) run.Owned[d.Id] = d.Copies;
            return run;
        }

        /// <summary>카드를 내지 않고 시간만 흘림 (적만 행동)</summary>
        static void Idle(Battle b, float seconds)
        {
            for (float t = 0; t < seconds && b.Result == BattleResult.None; t += 0.05f) b.Tick(0.05f);
        }

        static bool Auto(Battle b)
        {
            var ai = new AutoPlayer();
            int guard = 0;
            while (b.Result == BattleResult.None && b.Time < 600f && guard++ < 300000 && !Cancel) { ai.Update(b, 0.05f); b.Tick(0.05f); }
            return b.Result == BattleResult.Victory;
        }

        static CardInstance Take(Battle b, string cardId) =>
            b.Hand.FirstOrDefault(h => h.Def.Id == cardId) ?? b.FetchToHand(d => d.Id == cardId, true);

        static Unit Ally(Battle b, string id) => b.Allies.First(a => a.Char.Id == id);

        static CardInstance AnyCard(Battle b, string owner) => b.Deck.Concat(b.Discard).Concat(b.Hand).First(c => c.Def.Owner == owner && !c.Def.IsDerivative); // 2026-12-05: 덱에 섞인 파생 카드(밀도 증가 등)는 제외 (파생 카드의 피해에는 주인 장비가 안 붙음)

        // ───────────────────────── 1. 단위 확인 ─────────────────────────
        static void Units()
        {
            Case("특화 노즐", () =>
            {
                var b = Battle.CreatePrototype(7, With("cast", "eq_nozzle"));
                Check(b.DealDamage(b.Enemies[0], 40, DamageType.Pierce, AnyCard(b, "cast")) == 48, "nozzle typed");
                Check(b.DealDamage(b.Enemies[0], 40, DamageType.None, AnyCard(b, "cast")) == 40, "nozzle untyped");
            });
            Case("역류 가압기", () =>
            {
                var b = Battle.CreatePrototype(7, With("cast", "eq_backflow"));
                var u = Ally(b, "cast");
                Check(u.MaxHp == 230 && u.Hp == 230 - 34, $"backflow hp {u.Hp}/{u.MaxHp}");
                Check(b.DealDamage(b.Enemies[0], 40, DamageType.None, AnyCard(b, "cast")) == 56, "backflow dmg");
            });
            Case("과열 배기관", () =>
            {
                var b = Battle.CreatePrototype(7, With("rose", "eq_exhaust"));
                Check(Math.Abs(b.Cost - 1f) < 0.001f, $"exhaust cost {b.Cost}");
                Check(b.DealDamage(b.Enemies[0], 50, DamageType.None, AnyCard(b, "cast")) == 56, "exhaust dmg");
                var b2 = Battle.CreatePrototype(7, With("rose", "eq_exhaust", "eq_exhaust"));
                Check(b2.Cost >= 0f, "exhaust cost negative");
            });
            Case("확장 카드 걸이 · 대형 감압기", () =>
            {
                var b0 = Battle.CreatePrototype(7, Full(NewRun()));
                var b = Battle.CreatePrototype(7, Full(With("mari", "eq_rack", "eq_reducer")));
                Check(b.HandLimit == b0.HandLimit + 1, "rack");
                var order = b.Deck.First(c => c.Def.Id == "k_order");
                Check(b.EffectiveCost(order) == 4 && b0.EffectiveCost(b0.Deck.First(c => c.Def.Id == "k_order")) == 5, $"reducer {b.EffectiveCost(order)}");
                Check(b.EffectiveCost(b.Deck.First(c => c.Def.Id == "c_load")) == 2, "reducer cheap card");
            });
            Case("지정 배송관", () =>
            {
                var run = Full(With("cols", "eq_courier"));
                int ok = 0;
                for (int seed = 1; seed <= 30; seed++)
                {
                    var b = Battle.CreatePrototype(seed, run); b.Start();
                    if (b.Hand.Any(h => h.Def.Id == "k_order")) ok++;
                }
                Check(ok == 30, $"courier {ok}/30");
            });
            Case("고속 분류기 · 폐기 환원로", () =>
            {
                var b = Battle.CreatePrototype(7, With("mari", "eq_sorter", "eq_scrap")); b.Start();
                float cost = b.Cost;
                Check(b.DiscardCommand(), "discard command");
                Check(Math.Abs(b.DiscardCooldown - 20f) < 0.001f, $"sorter {b.DiscardCooldown}");
                Check(b.Cost >= cost + 2f - 0.001f, $"scrap {cost} -> {b.Cost}");
                var b3 = Battle.CreatePrototype(7, With("mari", "eq_sorter", "eq_sorter", "eq_sorter")); b3.Start();
                b3.DiscardCommand();
                Check(Math.Abs(b3.DiscardCooldown - Equipment.DiscardCooldownFloor) < 0.001f, $"sorter floor {b3.DiscardCooldown}");
            });
            Case("전도 코일", () =>
            {
                var b = Battle.CreatePrototype(7, Full(With("cast", "eq_coil"))); b.Start();
                var c = Take(b, "c_shock"); b.Cost = 20;
                var target = b.CurrentTarget();
                Check(c != null && b.Play(c), "coil play");
                Check(target.Statuses.TryGetValue(Status.Shock, out var left) && Math.Abs(left - 7f) < 0.01f, $"coil {left}");
            });
            Case("흡열 도관 · 연속 가압기 · 도탄 사출기", () =>
            {
                var b = Battle.CreatePrototype(7, With("cast", "eq_siphon", "eq_ramp", "eq_ricochet")); b.Start();
                var u = Ally(b, "cast"); u.Hp = 100;
                int hp0 = b.Enemies.Sum(x => x.Hp + x.Shield);
                var c = Take(b, "c_load"); b.Cost = 20;
                Check(c != null && b.Play(c), "load play");
                int dealt = hp0 - b.Enemies.Sum(x => x.Hp + x.Shield);
                Check(dealt >= 45 + 8, $"ricochet dealt {dealt}");
                Check(u.Hp > 100, $"siphon hp {u.Hp}");
                Check(b.EquipText("cast", Equipment.Get("eq_ramp")).Contains("지금 +3%"), "ramp text: " + b.EquipText("cast", Equipment.Get("eq_ramp")));
                int d = b.DealDamage(b.Enemies.First(x => x.Alive), 100, DamageType.None, AnyCard(b, "cast"));
                Check(d == 103, $"ramp dmg {d}");
            });
            Case("연동 급지기", () =>
            {
                var run = With("cast", "eq_linkfeed"); run.Owned["c_load"] = 2;
                var b = Battle.CreatePrototype(7, run); b.Start();
                // 2026-12-05: 장전 사격이 밀도 증가를 덱에 넣고, 밀도 증가는 뽑히면 터져서 그것도 1장 쓴 것으로 셈.
                // 여기서는 "카드 4장 = 1장 드로우"만 보려고 밀도 증가를 맨 아래에 넣고, 4장째의 드로우가 장전 사격을 뽑게 함
                b.DeckInsertOverride = d => int.MaxValue;
                int draws = 0;
                for (int i = 0; i < 4; i++)
                {
                    var card = Take(b, "c_load"); b.Cost = 20;
                    if (i == 3)
                    {
                        var spare = b.Discard.FirstOrDefault(x => x.Def.Id == "c_load");
                        if (spare != null) { b.Discard.Remove(spare); spare.Zone = Zone.Deck; b.Deck.Insert(0, spare); }
                    }
                    int before = b.Hand.Count + b.Exhausted.Count;
                    Check(card != null && b.Play(card), "linkfeed play " + i);
                    if (i == 3) draws = b.Hand.Count + b.Exhausted.Count - (before - 1);
                }
                Check(draws == 1, $"linkfeed draws {draws}");
            });
            Case("과압 차단기", () =>
            {
                var b = Battle.CreatePrototype(7, With("cast", "eq_limiter"));
                var u = Ally(b, "cast"); int maxHit = 0, maxOther = 0;
                b.Damaged += (t, dmg, weak) => { if (t == u) maxHit = Math.Max(maxHit, dmg); else if (!t.IsEnemy) maxOther = Math.Max(maxOther, dmg); };
                b.Start(); foreach (var en in b.Enemies) { en.AttackDamage = 90; en.AoeDamage = 90; }
                Idle(b, 60);
                int cap = (int)Math.Ceiling(u.MaxHp * 0.12f);
                Check(maxHit > 0 && maxHit <= cap && maxOther == 90, $"limiter {maxHit} (cap {cap}), other {maxOther}");
            });
            Case("비상 태엽 · 응급 주입기", () =>
            {
                var b = Battle.CreatePrototype(7, With("cast", "eq_spring", "eq_injector"));
                var notes = new List<string>(); b.UnitNote += (t, s) => notes.Add(s);
                b.Start(); foreach (var en in b.Enemies) { en.AttackDamage = 60; en.AoeDamage = 60; }
                Idle(b, 300);
                Check(notes.Count(s => s == "비상 태엽") == 1, $"spring {notes.Count(s => s == "비상 태엽")}");
                Check(notes.Count(s => s == "응급 주입") == 1, $"injector {notes.Count(s => s == "응급 주입")}");
                Check(b.EquipText("cast", Equipment.Get("eq_spring")).Contains("사용함"), "spring text");
            });
            Case("편향 장갑", () =>
            {
                int dodged = 0, hit = 0;
                for (int seed = 1; seed <= 40; seed++)
                {
                    var b = Battle.CreatePrototype(seed, With("cast", "eq_deflect"));
                    var u = Ally(b, "cast");
                    b.UnitNote += (t, s) => { if (s == "편향") dodged++; };
                    b.Damaged += (t, dmg, weak) => { if (t == u) hit++; };
                    b.Start(); Idle(b, 120);
                }
                double rate = dodged / (double)Math.Max(1, dodged + hit);
                Check(rate > 0.10 && rate < 0.20, $"deflect rate {rate:0.000} ({dodged}/{dodged + hit})");
            });
            Case("가시 장갑판", () =>
            {
                var b = Battle.CreatePrototype(7, With("mari", "eq_thorns")); b.Start();
                int hp0 = b.Enemies.Sum(x => x.Hp);
                Idle(b, 60);
                Check(b.Enemies.Sum(x => x.Hp) < hp0 && b.Stats.Of("mari").Damage > 0, "thorns");
            });
            Case("대리 수신관", () =>
            {
                var b = Battle.CreatePrototype(7, With("cast", "eq_proxy")); int covers = 0;
                b.UnitNote += (t, s) => { if (s == "대신 받음") { covers++; Check(t.Char.Id == "cast", "cover target"); } };
                var b0 = Battle.CreatePrototype(7, NewRun());
                b.Start(); b0.Start(); Idle(b, 40); Idle(b0, 40);
                int lost = b.Allies.Sum(a => a.MaxHp - a.Hp), lost0 = b0.Allies.Sum(a => a.MaxHp - a.Hp);
                Check(covers > 0 && lost == lost0, $"proxy covers {covers}, lost {lost} vs {lost0}");
            });
            Case("초동 방벽", () =>
            {
                var b = Battle.CreatePrototype(7, With("rose", "eq_bulwark")); var b0 = Battle.CreatePrototype(7, NewRun());
                b.Start(); b0.Start(); Idle(b, 14); Idle(b0, 14);
                int lost = b.Allies.Sum(a => a.MaxHp - a.Hp), lost0 = b0.Allies.Sum(a => a.MaxHp - a.Hp);
                Check(lost0 > 0 && lost < lost0, $"bulwark {lost} vs {lost0}");
            });
            Case("자가 수복 도금 · 정기 점검 시계", () =>
            {
                var b = Battle.CreatePrototype(7, With("cast", "eq_regen", "eq_timer")); int heals = 0, big = 0;
                var u = Ally(b, "cast");
                b.Healed += (t, h, s) => { if (t == u && h > 0) heals++; if (h >= 20) big++; };
                b.Start(); foreach (var a in b.Allies) a.Hp = a.MaxHp / 2;
                foreach (var en in b.Enemies) { en.AttackDamage = 0; en.AoeDamage = 0; }
                Idle(b, 30.5f);
                Check(heals >= 10, $"regen heals {heals}");
                Check(big >= 4, $"timer heals {big}");
            });
            Case("사냥 기록계", () =>
            {
                var run = With("cast", "eq_tally");
                var b = Battle.CreatePrototype(7, run); b.Start();
                Check(Auto(b), "tally battle");
                Check(run.EquipCharge("eq_tally") == 1, $"tally charge {run.EquipCharge("eq_tally")}");
                Check(run.EquipText(Equipment.Get("eq_tally")).Contains("지금 +6%"), "tally text");
                var b2 = Battle.CreatePrototype(8, run);
                Check(b2.DealDamage(b2.Enemies[0], 100, DamageType.None, AnyCard(b2, "cast")) == 106, "tally dmg");
                var cast = run.Party.Find(c => c.Id == "cast");
                run.Equip(cast, Equipment.Get("eq_gauge"), 0); // 기록계를 빼냄
                Check(run.EquipCharge("eq_tally") == 0, "tally reset on removal");
            });
            Case("쌓이는 장비 상한 없음", () =>
            {
                // 사냥 기록계 20승 = +120%
                var run = With("cast", "eq_tally"); run.EquipCharges["eq_tally"] = 20;
                var b = Battle.CreatePrototype(7, run);
                Check(b.DealDamage(b.Enemies[0], 100, DamageType.None, AnyCard(b, "cast")) == 220, "tally uncapped");
                Check(run.EquipText(Equipment.Get("eq_tally")).Contains("지금 +120%"), "tally uncapped text");

                // 연속 가압기: 장전 사격 20장 = +60%
                var b2 = Battle.CreatePrototype(7, With("cast", "eq_ramp")); b2.Start();
                foreach (var en in b2.Enemies) { en.MaxHp = en.Hp = 1000000; en.AttackDamage = 0; en.AoeDamage = 0; }
                for (int i = 0; i < 20; i++) { var card = Take(b2, "c_load"); b2.Cost = 20; Check(card != null && b2.Play(card), "ramp play " + i); }
                Check(b2.EquipText("cast", Equipment.Get("eq_ramp")).Contains("지금 +60%"), "ramp uncapped: " + b2.EquipText("cast", Equipment.Get("eq_ramp")));

                // 반동 축전기: 12번 넘게 맞으면 +48%를 넘음
                var b3 = Battle.CreatePrototype(7, With("cast", "eq_recoil", "eq_heart", "eq_heart")); int hits = 0;
                var u = Ally(b3, "cast");
                b3.Damaged += (t, dmg, weak) => { if (t == u) hits++; };
                b3.Start(); foreach (var en in b3.Enemies) { en.AttackDamage = 1; en.AoeDamage = 1; }
                Idle(b3, 400);
                Check(hits > 10 && b3.EquipText("cast", Equipment.Get("eq_recoil")).Contains($"지금 +{hits * 6}%"), $"recoil uncapped: {hits}번, " + b3.EquipText("cast", Equipment.Get("eq_recoil")));

                // 출력 증폭기: 리더 스킬 8번 = +48%
                var b4 = Battle.CreatePrototype(7, With("rose", "eq_surge")); b4.Start();
                foreach (var en in b4.Enemies) { en.MaxHp = en.Hp = 1000000; en.AttackDamage = 0; en.AoeDamage = 0; }
                int used = 0;
                for (int i = 0; i < 8; i++) { b4.LeaderCooldown = 0f; if (b4.LeaderReady && b4.UseLeader()) used++; }
                Check(used == 8 && b4.EquipText("rose", Equipment.Get("eq_surge")).Contains("지금 +48%"), $"surge uncapped: {used}번, " + b4.EquipText("rose", Equipment.Get("eq_surge")));
            });
            Case("보존식 통조림", () =>
            {
                var run = With("cast", "eq_ration"); run.AllyHp["cast"] = 100;
                var b = Battle.CreatePrototype(7, run); b.Start();
                var u = Ally(b, "cast");
                int lowest = 100, healed = 0;
                b.Damaged += (t, dmg, weak) => { if (t == u) lowest = Math.Min(lowest, u.Hp); };
                b.Healed += (t, h, s) => { if (t == u) healed += h; };
                Check(Auto(b), "ration battle");
                Check(healed >= Math.Min(u.MaxHp - lowest, (int)Math.Ceiling(u.MaxHp * 0.12f)) && run.AllyHp["cast"] == u.Hp, $"ration healed {healed}, hp {u.Hp}");
            });
            Case("행운의 톱니", () =>
            {
                int pend = 0, pend0 = 0;
                for (int seed = 1; seed <= 300; seed++)
                {
                    var b = Battle.CreatePrototype(seed, Full(With("rose", "eq_lucky"))); b.Start(); pend += b.PendingEpiphany.Count;
                    var b0 = Battle.CreatePrototype(seed, Full(NewRun())); b0.Start(); pend0 += b0.PendingEpiphany.Count;
                }
                Check(pend > pend0 * 1.6 && pend < pend0 * 2.4, $"lucky {pend} vs {pend0}");
            });
            Case("지휘 축압기 · 지휘 증기 나팔 · 출력 증폭기", () =>
            {
                var b = Battle.CreatePrototype(7, With("rose", "eq_accumulator", "eq_horn", "eq_surge")); b.Start();
                foreach (var a in b.Allies) a.Hp = a.MaxHp / 2;
                b.LeaderCooldown = 0f; b.Cost = 0f;
                int hp0 = b.Allies.Sum(a => a.Hp);
                Check(b.LeaderReady, "leader not ready for test");
                if (!b.LeaderReady) return;
                b.UseLeader();
                Check(b.Cost >= 2f - 0.001f, $"accumulator {b.Cost}");
                Check(b.Allies.Sum(a => a.Hp) >= hp0 + 12 * 4, $"horn {b.Allies.Sum(a => a.Hp) - hp0}");
                Check(b.EquipText("rose", Equipment.Get("eq_surge")).Contains("지금 +6%"), "surge text");
            });
            Case("잔열 회수기", () =>
            {
                var b = Battle.CreatePrototype(7, With("rose", "eq_reclaim")); b.Start();
                b.Cost = 0f;
                var e = b.Enemies[0];
                b.DealDamage(e, e.Hp + e.Shield + 500, DamageType.None, null);
                Check(!e.Alive && Math.Abs(b.Cost - 2f) < 0.001f, $"reclaim {b.Cost}");
            });
            Case("순환 계수기", () =>
            {
                var b = Battle.CreatePrototype(7, With("rose", "eq_counter")); b.Start();
                var b0 = Battle.CreatePrototype(7, NewRun()); b0.Start();
                b.Cost = 0f; b0.Cost = 0f;
                b.Draw(10); b0.Draw(10);
                Check(b.Cost >= b0.Cost + 1f - 0.001f && b.Cost <= b0.Cost + 2f + 0.001f, $"counter {b.Cost} vs {b0.Cost}");
            });
            Case("재장전 태엽", () =>
            {
                var br = Battle.CreatePrototype(7, With("rose", "eq_reload")); br.Start();
                int recycles = 0, safety = 0;
                while (recycles < 3 && safety++ < 400)
                {
                    foreach (var h in br.Hand.ToList()) br.DiscardFromHand(h, false);
                    int before = br.RecycleCount, held = br.Hand.Count + br.Exhausted.Count;
                    br.Draw(1);
                    if (br.RecycleCount > before) { recycles++; Check(br.Hand.Count + br.Exhausted.Count >= held + 2, $"reload drew {br.Hand.Count + br.Exhausted.Count - held}"); }
                }
                Check(recycles >= 3, $"reload recycles {recycles}");
                // 손패가 꽉 찬 채로 뽑아도 끝나야 함 (끝나지 않으면 여기서 멈추거나 스택이 넘침)
                var bh = Battle.CreatePrototype(7, With("rose", "eq_reload", "eq_reload")); bh.Start();
                int fill = 0;
                while (bh.Hand.Count < BattleConfig.AbsoluteHandCap && fill++ < 200) bh.Generate(CardLibrary.EngineCard);
                for (int i = 0; i < 60; i++) bh.DrawOne(DrawSource.Ability);
                Check(bh.Hand.Count == BattleConfig.AbsoluteHandCap, $"reload full hand {bh.Hand.Count}");
            });
        }

        // ───────────────────────── 2. 장비 1개씩 ─────────────────────────
        static readonly (string label, string[] ids, string leader)[] Parties =
        {
            ("기본덱", null, null),
            ("카스틸★ 로제타 마리엔 비스티", new[] { "cast", "rose", "mari", "beast" }, "cast"),
            ("루시프★ 로제타 이소카 마리엔", new[] { "rose", "iso", "mari", "luci" }, "luci"),
            ("콜스틴★ 이소카 비스티 카스틸", new[] { "cols", "iso", "beast", "cast" }, "cols"),
        };

        class Res { public int Full, Wipes, Timeouts; public double BossSec, EndHp; public string Who; }

        static Res Journeys(string[] ids, string leader, int J, Action<RunState, Random> gear)
        {
            var r = new Res();
            for (int j = 0; j < J && !Cancel; j++)
            {
                var run = NewRun(ids, leader);
                gear?.Invoke(run, new Random(4000 + j));
                bool full = true;
                for (int k = 1; k <= Encounters.JourneyLength; k++)
                {
                    if (run.NeedsNewLeader) run.SetLeader(run.ActiveParty()[0]);
                    var b = Battle.CreatePrototype(j * 1000 + k, run);
                    b.Start();
                    if (!Auto(b)) { full = false; if (b.Time >= 600f) r.Timeouts++; else r.Wipes++; break; }
                    foreach (var a in b.Allies) Check(a.Hp <= a.MaxHp && a.MaxHp == run.MaxHpOf(a.Char), "hp range");
                    Check(!float.IsNaN(b.Cost) && b.Cost >= -0.001f, $"cost range {b.Cost:R} ({string.Join(",", ids ?? CardLibrary.DefaultPartyIds)} 리더 {leader}, 여정 {j} 전투 {k}, 장비 {string.Join("/", run.Equips.Values.SelectMany(l => l).Select(q => q.Id))})");
                    if (k == Encounters.JourneyLength) { r.BossSec += b.Time; r.EndHp += b.Allies.Sum(a => a.Hp) / (double)b.Allies.Sum(a => a.MaxHp); }
                }
                if (full) r.Full++;
            }
            return r;
        }

        static void Single(int J)
        {
            var items = new List<EquipDef> { null };
            items.AddRange(Equipment.All);
            var table = new Res[items.Count, Parties.Length];
            Jobs(items.Count * Parties.Length, n =>
            {
                int i = n / Parties.Length, p = n % Parties.Length;
                var def = items[i];
                string who = "";
                var res = Journeys(Parties[p].ids, Parties[p].leader, J, (run, rng) =>
                {
                    if (def == null) return;
                    var ch = Equipment.Recommend(run, def);
                    who = ch.Name;
                    run.Equip(ch, def);
                });
                res.Who = who;
                table[i, p] = res;
            });
            if (Cancel) return;
            var lines = new List<string>
            {
                $"[single] 장비 1개만 끼고 고정 5전 여정 {J}회 (추천 전투원에게). 칸마다: 완주 · 보스전 초 · 끝 체력% · 착용자",
                "장비\t" + string.Join("\t", Parties.Select(p => p.label)),
            };
            for (int i = 0; i < items.Count; i++)
            {
                var cells = new List<string>();
                for (int p = 0; p < Parties.Length; p++)
                {
                    var r = table[i, p];
                    cells.Add($"{r.Full}/{J} {(r.Full > 0 ? r.BossSec / r.Full : 0):0}초 {(r.Full > 0 ? 100 * r.EndHp / r.Full : 0):0}%{(r.Timeouts > 0 ? $" T{r.Timeouts}" : "")} {r.Who}");
                }
                lines.Add((items[i]?.Name ?? "(장비 없음)") + "\t" + string.Join("\t", cells));
            }
            Say(string.Join("\n", lines));
        }

        // ───────────────────────── 3. 무작위 12개 ─────────────────────────
        static void Mixed(int J)
        {
            var all = CardLibrary.AllCharacterIds;
            var jobs = new List<(string[] ids, string leader)>();
            for (int a = 0; a < all.Length; a++) for (int b = a + 1; b < all.Length; b++) for (int c = b + 1; c < all.Length; c++) for (int d = c + 1; d < all.Length; d++)
            {
                var ids = new[] { all[a], all[b], all[c], all[d] };
                foreach (var L in ids) jobs.Add((ids, L));
            }
            int per = Math.Max(2, J / 6);
            int full = 0, wipes = 0, timeouts = 0, full0 = 0;
            Jobs(jobs.Count, n =>
            {
                var job = jobs[n];
                var r = Journeys(job.ids, job.leader, per, (run, rng) =>
                {
                    foreach (var ch in run.Party)
                        for (int s = 0; s < Equipment.Slots; s++) run.Equip(ch, Equipment.All[rng.Next(Equipment.All.Count)]);
                });
                var r0 = Journeys(job.ids, job.leader, per, null);
                lock (gate) { full += r.Full; wipes += r.Wipes; timeouts += r.Timeouts; full0 += r0.Full; }
            });
            if (Cancel) return;
            int total = jobs.Count * per;
            Say($"[mixed] {jobs.Count}구성 × {per}여정, 전투원마다 무작위 장비 3개: 완주 {full}/{total} (전멸 {wipes} · 시간초과 {timeouts}), 장비 없이 {full0}/{total}");
        }

        /// <summary>일 count개를 전용 스레드 몇 개에 나눠서 돌림 (에디터에서 스레드 풀을 쓰면 스크립트 컴파일이 밀려서 멈춘 것처럼 보임)</summary>
        static void Jobs(int count, Action<int> body)
        {
            int next = -1;
            Exception error = null;
            var threads = new List<Thread>();
            int n = Math.Max(1, Math.Min(8, Environment.ProcessorCount - 2));
            for (int t = 0; t < n; t++)
            {
                var th = new Thread(() =>
                {
                    try
                    {
                        int i;
                        while (!Cancel && (i = Interlocked.Increment(ref next)) < count) body(i);
                    }
                    catch (Exception e) { lock (gate) error = error ?? e; }
                }, 16 * 1024 * 1024) { IsBackground = true, Name = "EquipCheck worker", Priority = System.Threading.ThreadPriority.BelowNormal };
                threads.Add(th);
                th.Start();
            }
            foreach (var th in threads) th.Join();
            if (error != null) Check(false, $"worker: {error.GetType().Name} {error.Message}\n{error.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}");
        }
    }
}
