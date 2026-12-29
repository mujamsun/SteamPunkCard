using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle
{
    /// <summary>
    /// 전투원과 카드 정의.
    /// 나유시우스: Docs/Characters/Nayusius.md
    /// 로제타 / 카스틸: 프로토타입용 (기본덱, Docs/Characters/PrototypeParty.md)
    /// 콜스틴: Docs/Characters/Colstin.md
    /// 마리엔: Docs/Characters/Marien.md
    /// 이소카: Docs/Characters/Isoka.md
    /// 비스티: Docs/Characters/Beasty.md
    /// 루시프: Docs/Characters/Lucif.md
    /// 스필디: Docs/Characters/Spildi.md
    /// </summary>
    public static class CardLibrary
    {
        public const string Nayu = "nayu";
        public const string Rose = "rose";
        public const string Mari = "mari";
        public const string Cast = "cast";
        public const string Iso = "iso";
        public const string Beast = "beast";
        public const string Cols = "cols";
        public const string Luci = "luci";
        public const string Spil = "spil";

        /// <summary>캐릭터 선택 화면에 나오는 순서</summary>
        public static readonly string[] AllCharacterIds = { Nayu, Rose, Mari, Cast, Cols, Iso, Beast, Luci, Spil };

        /// <summary>기본덱 구성 (처음 시작하는 사람용): 카스틸(메인 딜, 리더) · 콜스틴(드로우 · 짤딜) · 마리엔(회복) · 로제타(코스트)</summary>
        public static readonly string[] DefaultPartyIds = { Cast, Cols, Mari, Rose };
        /// <summary>기본덱 리더 (2026-11-21: 콜스틴 → 카스틸)</summary>
        public const string DefaultLeaderId = Cast;
        /// <summary>기본덱의 시작 카드 (전투원마다 기본 카드 외 1장). 여기 없는 전투원은 첫 후보:
        /// 콜스틴 전파 증폭 · 마리엔 방열 커튼 · 로제타 압력 조절. 카스틸은 화약 증량 대신 바로 피해를 주는 약점 저격
        /// (화약 증량은 전탄 발사가 덱에 있어야 값을 함. 2026-11-20 시뮬레이션에서 보스전이 더 빨랐음)</summary>
        public static readonly string[] DefaultPartyPicks = { "c_shock" };
        /// <summary>2026-11-20 이전의 기본덱 (저장된 기본덱을 새 구성으로 옮길 때 확인용)</summary>
        public static readonly string[] LegacyDefaultPartyIds = { Nayu, Rose, Mari, Cast };

        /// <summary>id로 캐릭터 정의를 새로 만듦 (부를 때마다 새 인스턴스)</summary>
        public static CharacterDef Character(string id)
        {
            switch (id)
            {
                case Nayu: return Nayusius();
                case Rose: return Rosetta();
                case Mari: return Marien();
                case Cast: return Castil();
                case Iso: return Isoka();
                case Beast: return Beasty();
                case Cols: return Colstin(DescLevel(Cols));
                case Luci: return Lucif();
                case Spil: return Spildi();
                default: return null;
            }
        }

        public static List<CharacterDef> AllCharacters() => AllCharacterIds.Select(Character).ToList();

        static Dictionary<string, CardDef> derivatives;

        public static CardDef Derivative(CardColor color)
        {
            EnsureDerivatives();
            switch (color)
            {
                case CardColor.Red: return derivatives["d_deal"];
                case CardColor.Blue: return derivatives["d_press"];
                case CardColor.Green: return derivatives["d_revi"];
                case CardColor.Yellow: return derivatives["d_redraw"];
                case CardColor.Purple: return derivatives["d_trick"];
                case CardColor.Orange: return derivatives[TripleId]; // 2026-11-21: 주황(트리플)을 뽑으면 트리플 1장 생성
                default: return null;
            }
        }

        /// <summary>트리플의 재료: 나유시우스의 색별 파생 카드 5종 (같은 카드 3장이 손에 모이면 합쳐짐)</summary>
        public static bool IsTripleMaterial(CardDef def) => TripleMaterialIds.Contains(def.Id);

        static readonly HashSet<string> TripleMaterialIds = new HashSet<string> { "d_deal", "d_press", "d_revi", "d_redraw", "d_trick" };

        public const string TripleId = "d_triple";

        // ───────── 저주 (2026-11-29) ─────────
        public const string CurseId = "x_curse";
        public const float CurseHitPct = 0.13f;   // 뽑힐 때 · 낼 때 무작위 아군이 받는 고정 피해 (최대 체력 비율, 올림)
        public const float CurseSlow = 0.5f;      // 손에 있는 저주 1장마다 코스트 회복 · 자연 드로우 속도 × 0.5 (장수만큼 곱함)

        static CardDef curse;
        /// <summary>저주 카드: 이벤트의 큰 보상과 함께 여정 덱에 들어옴. 주인 없음, 내면 버린 패로 감 (다시 돌아옴)</summary>
        public static CardDef Curse => curse ?? (curse = new CardDef
        {
            Id = CurseId, Name = "저주받은 톱니", Owner = null, Color = CardColor.Black, Cost = 2, IsCurse = true,
            Desc = $"[저주] 뽑을 때와 낼 때 무작위 아군이 최대 체력 {CurseHitPct * 100:0}% 고정 피해. " +
                   $"손에 있는 동안 모든 아군 균열, 코스트 회복 · 자연 드로우 속도 절반 (저주 장수만큼 곱함)",
            OnPlay = (b, c) => b.CurseHit(),
        });

        // ───────── 고철 더미 (2막 기믹 적, 2026-11-29) ─────────
        // ───────── 녹슨 낙인 (녹 낙인기가 넣는 저주, 2026-11-30) ─────────
        public const string BrandId = "x_brand";
        static CardDef brand;
        /// <summary>저주받은 톱니와 같은 저주 효과에 "사용 시 소멸". 이번 전투에만 있음 (여정 덱에 들어가지 않음)</summary>
        public static CardDef Brand => brand ?? (brand = new CardDef
        {
            Id = BrandId, Name = "녹슨 낙인", Owner = null, Color = CardColor.Black, Cost = 1, IsCurse = true, ExhaustOnPlay = true,
            Desc = $"[저주 · 사용 시 소멸] 뽑을 때와 낼 때 무작위 아군이 최대 체력 {CurseHitPct * 100:0}% 고정 피해. " +
                   "손에 있는 동안 모든 아군 균열, 코스트 회복 · 자연 드로우 속도 절반 (저주 장수만큼 곱함). 이번 전투에만 있음",
            OnPlay = (b, c) => b.CurseHit(),
        });

        public const string JunkId = "x_junk";
        public const float JunkSeconds = 12f;
        static CardDef junk;
        public static CardDef Junk => junk ?? (junk = new CardDef
        {
            Id = JunkId, Name = "고철 더미", Owner = null, Color = CardColor.Black, Cost = 0, IsJunk = true,
            Desc = $"[방해] 낼 수 없음. 손패 칸만 차지하다가 {JunkSeconds:0}초 뒤 사라짐 (버려도 사라짐)",
            CanUse = b => false, UseHint = b => "낼 수 없음",
        });

        // ───────── 공용 카드 (2026-11-29, 기획 문서 3-3 "손패가 많을 때 강해지는 카드") ─────────
        // 상점 · 이벤트에서만 얻고, 장비처럼 붙일 전투원을 고름 (그 전투원의 카드가 됨: 주인이 쓰러지면 못 냄, 기여도 · 장비 효과도 그 전투원 것)
        public const string OverhandId = "x_overhand", OverguardId = "x_overguard";
        public static readonly string[] CommonIds = { OverhandId, OverguardId };
        public const float OverhandPerCard = 0.30f;   // 과적 압쇄: 손패 한도를 넘은 1장당 피해 +30%
        public const int OverguardBase = 10, OverguardPerCard = 10;

        /// <summary>손패가 자연 드로우 한도(7장)를 넘은 장수 (낸 카드는 이미 손에서 빠진 뒤)</summary>
        public static int HandOver(Battle b) => System.Math.Max(0, b.Hand.Count - BattleConfig.BaseHandLimit);

        static CardDef MakeCommon(string id)
        {
            switch (id)
            {
                case OverhandId:
                    return new CardDef
                    {
                        Id = OverhandId, Name = "과적 압쇄", Color = CardColor.Red, Cost = 2, DamageType = DamageType.Blunt, IsCommon = true,
                        Desc = $"[공용] 대상에게 타격 피해 60. 낼 때 손패가 {BattleConfig.BaseHandLimit}장을 넘은 장수만큼 피해 +{OverhandPerCard * 100:0}%. " +
                               "낸 뒤 넘은 장수만큼 손패에서 골라 버림",
                        OnPlay = (b, c) =>
                        {
                            int over = HandOver(b);
                            b.DealDamage(b.CurrentTarget(), (int)System.Math.Round(60 * (1f + OverhandPerCard * over)), DamageType.Blunt, c);
                            if (over > 0) b.RequestDiscardPick(over);
                        },
                    };
                case OverguardId:
                    return new CardDef
                    {
                        Id = OverguardId, Name = "적재 방벽", Color = CardColor.Blue, Cost = 2, IsCommon = true,
                        Desc = $"[공용] 모든 아군 보호막 {OverguardBase} + 손패가 {BattleConfig.BaseHandLimit}장을 넘은 1장당 {OverguardPerCard}",
                        OnPlay = (b, c) =>
                        {
                            int amount = OverguardBase + OverguardPerCard * HandOver(b);
                            foreach (var a in b.AliveAllies()) b.AddShield(a, amount);
                        },
                    };
                default: return null;
            }
        }

        static readonly Dictionary<string, CardDef> commonCache = new Dictionary<string, CardDef>();

        /// <summary>공용 카드. ownerId를 주면 그 전투원 카드로 (전투원마다 따로 만든 정의), null이면 화면 표시용</summary>
        public static CardDef Common(string id, string ownerId = null)
        {
            string key = id + "|" + (ownerId ?? "");
            if (commonCache.TryGetValue(key, out var def)) return def;
            def = MakeCommon(id);
            if (def == null) return null;
            def.Owner = ownerId;
            commonCache[key] = def;
            return def;
        }

        /// <summary>나유시우스의 [트리플] (같은 파생 카드 3장 융합, 2026-11-20)</summary>
        public static CardDef TripleCard
        {
            get { EnsureDerivatives(); return derivatives[TripleId]; }
        }

        public static IEnumerable<CardDef> AllDerivatives()
        {
            EnsureDerivatives();
            return derivatives.Values;
        }

        /// <summary>기본덱 파티</summary>
        public static List<CharacterDef> PrototypeParty() => DefaultPartyIds.Select(Character).ToList();

        // ───────────────────────────── 나유시우스 ─────────────────────────────
        static CharacterDef Nayusius()
        {
            var ch = new CharacterDef
            {
                Id = Nayu, Name = "나유시우스", Title = "특등 전투원 · 순환 엔진", BasicCardId = "n_draw",
                Quote = "귀찮은 일은 이 몸에게 맡겨 주시길... 물론 중요한 일은 자네의 몫이라네!",
                Rgb = 0x6C5BD9, MaxHp = 333, // 2026-11-20: 200 → 333
                PassiveName = "트리플 리사이클 부스터",
                PassiveDesc = "리사이클(뽑을 카드가 없어 버린 패를 섞어 덱으로 돌려놓기) 3회마다 모든 전투원의 주는 피해 · 받는 회복량 · 받는 보호막량 +1 (이번 여정 동안 영구)\n" +
                              "카드를 1장 뽑을 때마다 (자연 드로우 포함) 모든 적에게 피해 5\n" + // 2026-11-20 추가
                              "한계 돌파: 파티의 코스트가 15를 넘어서도 회복됨 (나유시우스가 없으면 코스트는 15에서 더 오르지 않음)", // 2026-11-26 추가
                LeaderCooldown = 50f, LeaderReducePerDraw = 5f,
                LeaderConditionDesc = "재사용 대기시간 50초, 능력 드로우 1장마다 5초 감소",
            };

            ch.Cards.Add(new CardDef
            {
                Id = "n_draw", Name = "드로우", Owner = Nayu, Color = CardColor.Yellow, Cost = 0, Copies = 2,
                // 2026-11-20: 뽑은 카드 색마다 파생 카드 생성 추가
                // 2026-11-21: 코스트 회복 대신 뽑은 카드를 0코스트로 만들고 그 카드의 원래 코스트만큼 회복 (원래 0이면 1)
                Desc = "1장 드로우. 뽑은 카드의 코스트가 0이 되고 (손에 있는 동안), 그 카드의 원래 코스트만큼 코스트 회복 (원래 0이면 1). 뽑은 카드 색마다 파생 카드 1장 생성",
                DescEpiphany = "2장 드로우. 뽑은 카드의 코스트가 0이 되고 (손에 있는 동안), 그 카드의 원래 코스트만큼 코스트 회복 (원래 0이면 1). 뽑은 카드 색마다 파생 카드 1장 생성",
                OnPlay = (b, c) =>
                {
                    var drawn = b.Draw(b.IsEpiphany(c.Def) ? 2 : 1);
                    foreach (var d in drawn) b.MakeFreeAndRefund(d);
                    b.GenerateByColors(drawn);
                },
            });

            ch.Cards.Add(new CardDef
            {
                // 2026-11-20: 강화 효과(코스트 1 회복 · 파생 카드 생성)를 기본 효과로 내리고, 강화하면 이 카드의 코스트가 0
                // 2026-11-21: 0코스트, 코스트 회복 대신 가져온 카드를 0코스트로 만들고 원래 코스트만큼 회복 (원래 0이면 1). 강화하면 2장
                Id = "n_joker", Name = "조커", Owner = Nayu, Color = CardColor.Yellow, Cost = 0, Copies = 2,
                Desc = "뽑을 패 또는 버린 패에서 1장을 골라 가져옴 (드로우 취급). 가져온 카드의 코스트가 0이 되고 (손에 있는 동안), 그 카드의 원래 코스트만큼 코스트 회복 (원래 0이면 1). 그 카드 색의 파생 카드 1장 생성",
                DescEpiphany = "뽑을 패 또는 버린 패에서 2장을 골라 가져옴 (드로우 취급). 가져온 카드마다 코스트가 0이 되고 (손에 있는 동안), 그 카드의 원래 코스트만큼 코스트 회복 (원래 0이면 1). 그 카드 색의 파생 카드 1장씩 생성",
                OnPlay = (b, c) =>
                {
                    b.RequestJoker(b.IsEpiphany(c.Def)); // 가져오기 · 0코스트 · 회복 · 파생 카드는 ResolveJoker에서
                },
            });

            ch.Cards.Add(new CardDef
            {
                Id = "n_shuffle", Name = "셔플", Owner = Nayu, Color = CardColor.Yellow, Cost = 2, Copies = 1,
                // 2026-11-20: 모든 드로우에 뽑은 카드 색마다 파생 카드 생성 추가
                Desc = "손패를 전부 버리고 그 장수만큼 드로우, 같은 수만큼 코스트 회복\n버려지거나 덱으로 돌아갈 때: 3장 드로우, 코스트 6\n손에 있는 동안: 손패 한도 +3\n이 카드로 뽑은 카드 색마다 파생 카드 1장 생성",
                DescEpiphany = "손패를 전부 버리고 그 장수 +1만큼 드로우, 같은 수만큼 코스트 회복\n버려지거나 덱으로 돌아갈 때: 4장 드로우, 코스트 8\n손에 있는 동안: 손패 한도 +4\n이 카드로 뽑은 카드 색마다 파생 카드 1장 생성",
                OnPlay = (b, c) =>
                {
                    var others = b.Hand.ToList();
                    foreach (var o in others) b.DiscardFromHand(o);
                    int n = others.Count + (b.IsEpiphany(c.Def) ? 1 : 0);
                    b.GenerateByColors(b.Draw(n));
                    b.GainCost(n);
                },
                OnDiscard = ShuffleLeaveHand,
                OnReturnToDeck = ShuffleLeaveHand,
                HandLimitBonus = (b, c) => b.IsEpiphany(c.Def) ? 4 : 3,
            });

            ch.LeaderCard = new CardDef
            {
                Id = "n_reshuffle", Name = "리셔플", Owner = Nayu, Color = CardColor.Yellow, Cost = 6, Copies = 1,
                IsLeaderCard = true,
                Desc = "손패를 왼쪽부터 덱 맨 위에 넣고 4장 드로우, 코스트 3 회복. 뽑은 카드 색마다 파생 카드 1장 생성",
                OnPlay = (b, c) => b.Reshuffle(c == null),
            };
            ch.Cards.Add(ch.LeaderCard);
            return ch;
        }

        static void ShuffleLeaveHand(Battle b, CardInstance c)
        {
            bool epi = b.IsEpiphany(c.Def);
            b.GenerateByColors(b.Draw(epi ? 4 : 3)); // 2026-11-20: 2 / 3장 → 3 / 4장
            b.GainCost(epi ? 8 : 6); // 2026-11-20: 5 / 7 → 6 / 8
        }

        static void EnsureDerivatives()
        {
            if (derivatives != null) return;
            derivatives = new Dictionary<string, CardDef>();
            void Add(CardDef d)
            {
                d.Owner = Nayu; d.IsDerivative = true; d.ExhaustOnPlay = true; d.Cost = 0;
                derivatives[d.Id] = d;
            }

            Add(new CardDef
            {
                Id = "d_deal", Name = "딜", Color = CardColor.Red,
                Desc = "모든 적에게 피해 77, 1장 드로우, 코스트 1 회복", // 2026-11-20: 10 → 77
                OnPlay = (b, c) => { foreach (var e in b.AliveEnemies()) b.DealDamage(e, 77, DamageType.None, c); b.Draw(1); b.GainCost(1); },
            });
            Add(new CardDef
            {
                Id = "d_press", Name = "카드 프레스", Color = CardColor.Blue,
                Desc = "모든 아군 보호막 77, 1장 드로우, 코스트 1 회복", // 2026-11-20: 15 → 77
                OnPlay = (b, c) => { foreach (var a in b.AliveAllies()) b.AddShield(a, 77); b.Draw(1); b.GainCost(1); },
            });
            Add(new CardDef
            {
                Id = "d_revi", Name = "리바이", Color = CardColor.Green,
                Desc = "모든 아군 체력 77 회복, 1장 드로우, 코스트 1 회복", // 2026-11-20: 20 → 77
                OnPlay = (b, c) => { foreach (var a in b.AliveAllies()) b.Heal(a, 77); b.Draw(1); b.GainCost(1); },
            });
            Add(new CardDef
            {
                Id = "d_redraw", Name = "리드로우", Color = CardColor.Yellow,
                Desc = "코스트 2 회복, 2장 드로우",
                OnPlay = (b, c) => { b.GainCost(2); b.Draw(2); },
            });
            Add(new CardDef
            {
                Id = "d_trick", Name = "트릭", Color = CardColor.Purple,
                // 2026-11-20: 행동 게이지 -15% (최대치 기준) 추가
                Desc = "무작위 적 1명에게 감전·동결·부식·균열 부여 (내성 무시)하고 행동 게이지를 최대치의 15%만큼 줄임, 1장 드로우, 코스트 1 회복",
                OnPlay = (b, c) =>
                {
                    var e = b.RandomEnemy();
                    if (e != null)
                    {
                        foreach (Status s in new[] { Status.Shock, Status.Freeze, Status.Corrode, Status.Crack })
                            b.ApplyStatus(e, s);
                        b.PushGauge(e, 0.15f); // 게이지 보호(아멜칸토)면 막힘
                    }
                    b.Draw(1);
                    b.GainCost(1);
                },
            });

            // 트리플: 같은 파생 카드 3장이 손에 모이면 합쳐져서 생김 (Battle.TryFuseTriple). 다른 파생 카드처럼 쓰면 소멸, 버려지거나 덱으로 돌아가면 덱 순환에 남음
            Add(new CardDef
            {
                Id = TripleId, Name = "트리플", Color = CardColor.Orange,
                Desc = "같은 파생 카드 3장이 손에 모이면 합쳐져서 생김. 모든 적에게 피해 77 × 3, 모든 아군 보호막 77 × 3 · 체력 77 × 3 회복, " +
                       "모든 적에게 감전·동결·부식·균열 부여 (15초), 모든 적의 행동 게이지를 최대치의 45%만큼 줄임, 코스트 6 회복",
                OnPlay = (b, c) =>
                {
                    // 2026-11-21: 231 한 번 → 77을 3번 (타격 · 보호막 · 회복마다 접목 · 리사이클 보너스 · 치유증폭이 따로 붙음)
                    for (int i = 0; i < 3; i++)
                    {
                        foreach (var e in b.AliveEnemies().ToList()) b.DealDamage(e, 77, DamageType.None, c);
                        foreach (var a in b.AliveAllies()) b.AddShield(a, 77);
                        foreach (var a in b.AliveAllies()) b.Heal(a, 77);
                    }
                    foreach (var e in b.AliveEnemies())
                    {
                        foreach (Status s in new[] { Status.Shock, Status.Freeze, Status.Corrode, Status.Crack })
                            b.ApplyStatus(e, s, 15f);
                        b.PushGauge(e, 0.45f); // 게이지 보호(아멜칸토)면 막힘
                    }
                    b.GainCost(6);
                },
            });
        }

        // ───────────────────────────── 로제타: 코스트 서포터 ─────────────────────────────
        /// <summary>카드 설명을 쓸 숙련도 단계: 게임에서는 내 숙련도 (ProficiencyStore), 시뮬레이션 · 에디터는 기준 단계</summary>
        public static int DescLevel(string charId) => Proficiency.Clamp(RunState.LevelSource?.Invoke(charId) ?? Proficiency.BaseLevel);

        static string Eng(int n) => n > 0 ? $" [최신 기관] {n}장을 덱에 넣음." : "";

        /// <summary>
        /// 로제타. 2026-12-09 숙련도: 수치는 RosettaProf (단계표 Docs/Characters/Rosetta_숙련도.md). 효과는 전투 중 Run의 로제타 단계로 계산하고,
        /// 설명 문구는 만들 때의 단계(lv, 보통 내 숙련도)로 씀
        /// </summary>
        static CharacterDef Rosetta() => Rosetta(DescLevel(Rose));

        static CharacterDef Rosetta(int lv)
        {
            string N(float v) => RosettaProf.N(v);
            int engines = RosettaProf.PassiveEngines(lv);
            var ch = new CharacterDef
            {
                Id = Rose, Name = "로제타", Title = "증기압 조율사 · 코스트 서포터", BasicCardId = "r_valve",
                Quote = "압력은 낮추고, 효율은 올리고. 계산은 끝났어요.",
                Rgb = 0xE0A030, MaxHp = 190,
                PassiveName = "증기 저장 탱크",
                // 2026-12-05 기본덱 개편 (사용자 요청): 카드마다 있던 "1장 드로우 · 코스트 1 회복"을 전부 빼서 패시브로 옮김 (Battle.RosettaAfterUse)
                PassiveDesc = $"자연 드로우 속도와 자연 코스트 회복 속도 +{RosettaProf.PassiveSpeed(lv) * 100f:0.##}%\n" +
                              $"로제타의 카드를 사용하면 (리더 스킬 · 뽑혀서 발동한 [최신 기관] 포함) 1장 드로우, 코스트 {N(RosettaProf.PassiveCost(lv))} 회복." +
                              (engines > 0 ? $"\n사용한 카드가 [최신 기관]이 아니면 [최신 기관] {engines}장을 덱에 넣음" : "") +
                              (RosettaProf.NoCostLimit(lv) ? "\n코스트가 한도를 넘어도 회복함" : ""),
                LeaderCooldown = 30f, LeaderReducePerCardPlayed = 5f,
                LeaderConditionDesc = "재사용 대기시간 30초, 카드를 1장 사용할 때마다 5초 감소 (뽑혀서 발동한 파생 카드 포함)",
            };
            ch.Derivatives.Add(EngineCard);
            EngineCard.Desc = $"뽑히면 손에 들어오지 않고 바로 발동: 코스트 {N(RosettaProf.EngineCost(lv))} 회복." +
                              (RosettaProf.EnginePiston(lv) > 0f ? $" 로제타가 아닌 무작위 아군 1명의 다음 카드(피해 · 보호막 · 회복이 있는 카드) +{RosettaProf.EnginePiston(lv) * 100f:0}% (쌓임)." : "") +
                              (RosettaProf.EngineBurnJunk(lv) ? " 손패의 고철 더미 · 저주 1장을 없앰." : "") + " 소멸" +
                              (RosettaProf.EngineReturnChance(lv) > 0f ? $" ({RosettaProf.EngineReturnChance(lv) * 100f:0}% 확률로 뽑을 패 맨 아래로 한 번 돌아감)" : "") + "\n" +
                              "로제타의 카드를 사용한 것으로 셈 → [증기 저장 탱크] 발동" +
                              (RosettaProf.EnginePriority(lv) ? "\n덱에 들어갈 때 뽑을 패 위쪽 절반에 들어감" : "") +
                              (RosettaProf.EngineDirect(lv) ? "\n손패가 가득 차 있어도 뽑을 차례가 오면 발동" : "");

            // 압력 조절: 카드 효과로 뽑은 카드를 공짜로. 강화되면 이 카드 자신도 0코스트
            // 2026-11-23 너프: 2장 → 1장 드로우, 코스트 회복 2 → 1
            // 2026-12-05: 이 카드의 1장 드로우 · 코스트 1 회복은 패시브가 대신 함 → 그 패시브 드로우로 뽑은 카드를 0코스트로
            // 2026-12-27 (사용자): 카드 자체 1장 드로우를 다시 넣고, 그 카드만 0코스트로. 특성 드로우로 뽑은 카드는 원래 코스트
            // 2026-12-09 숙련도: 드로우 장수는 늘리지 않음 (사용자). 10단계부터 손패의 다른 카드 코스트 감소 (강화 후 같은 장수에서 -2)
            string TuneText(bool epi)
            {
                string drawn = RosettaProf.TuneMakesFree(lv) ? "코스트가 0이 됨" : "코스트 -1";
                int hand = RosettaProf.TuneHandCount(lv);
                string handText = hand <= 0 ? "" : $" 손패의 {(hand == int.MaxValue ? "모든 카드" : $"다른 카드 {hand}장 (코스트가 높은 순)")} 코스트 -{RosettaProf.TuneHandCut(epi)} (손에 있는 동안).";
                float free = RosettaProf.TuneFreePlayRefund(lv, epi);
                return (epi ? "이 카드의 코스트가 0이 됨. " : "") + handText.TrimStart() + (handText.Length > 0 ? " " : "") +
                       $"1장 드로우, 이 효과로 뽑은 카드의 {drawn} (손에 있는 동안). 이미 코스트가 0인 카드는 대신 코스트 {N(RosettaProf.TuneRefund(lv, epi))} 회복." +
                       (free > 0f ? $" 이렇게 0코스트가 된 카드를 쓰면 코스트 {N(free)} 회복." : "") + Eng(RosettaProf.TuneEngines(lv, epi));
            }
            ch.Cards.Add(new CardDef
            {
                Id = "r_tune", Name = "압력 조절", Owner = Rose, Color = CardColor.Yellow, Cost = 1, CostEpiphany = 0, Copies = 2,
                Desc = TuneText(false), DescEpiphany = TuneText(true),
                OnPlay = (b, c) =>
                {
                    bool epi = b.IsEpiphany(c.Def);
                    int rl = b.RoseLevel;
                    b.TuneCutHand(RosettaProf.TuneHandCount(rl), RosettaProf.TuneHandCut(epi), epi); // 드로우 전에: 뽑을 카드는 대상이 아님
                    b.TuneDraw(epi);
                    int n = RosettaProf.TuneEngines(rl, epi);
                    if (n > 0) b.AddToDeck(EngineCard, n);
                },
            });

            // 밸브 개방. 2026-12-05: 코스트 3 / 4 회복 + 1장 드로우 → 2 / 3 회복 (1장 드로우 · 코스트 1은 패시브로)
            // 2026-12-09 숙련도: 15단계 과압 배출 (리더 대기시간 감소), 30단계 자연 코스트 회복 2배
            string ValveText(bool epi)
            {
                float cut = RosettaProf.ValveLeaderCut(lv, epi), surge = RosettaProf.ValveSurgeSeconds(lv, epi);
                return (epi ? "이 카드의 코스트가 0이 됨. " : "") + $"코스트 {N(RosettaProf.ValveCost(lv, epi))} 회복." + Eng(RosettaProf.ValveEngines(lv, epi)) +
                       (cut > 0f ? $" 리더 스킬 대기시간 {N(cut)}초 감소." : "") +
                       (surge > 0f ? $" {surge:0}초 동안 자연 코스트 회복 2배." : "");
            }
            ch.Cards.Add(new CardDef
            {
                Id = "r_valve", Name = "밸브 개방", Owner = Rose, Color = CardColor.Yellow, Cost = 1, CostEpiphany = 0, Copies = 2,
                // 초강화는 코스트 절감만 고를 수 있음. 강화되면 이미 0코스트라, 코스트 절감은 "사용 시 코스트 1 회복"으로 바뀜
                ForcedDivine = DivineKind.CostCut,
                Desc = ValveText(false), DescEpiphany = ValveText(true),
                OnPlay = (b, c) =>
                {
                    bool epi = b.IsEpiphany(c.Def);
                    int rl = b.RoseLevel;
                    b.GainCost(RosettaProf.ValveCost(rl, epi));
                    int n = RosettaProf.ValveEngines(rl, epi);
                    if (n > 0) b.AddToDeck(EngineCard, n);
                    b.CutLeaderCooldown(RosettaProf.ValveLeaderCut(rl, epi));
                    float surge = RosettaProf.ValveSurgeSeconds(rl, epi);
                    if (surge > 0f) b.ValveSurgeTimer = System.Math.Max(b.ValveSurgeTimer, surge);
                },
            });

            // 기관 최신화 (2026-12-05 개편): 시간제 지속 효과. 파생 카드가 소멸할 때마다 코스트 회복 (스필디 기간 갱신 · 효과 확장 대상)
            // 2026-12-09 숙련도: 지속 시간은 5단계 값이 상한. 15단계 과급 · 25단계 리더 단축 · 30단계 전면 최신화 (Battle)
            string UpdateText(bool epi)
            {
                float mul = RosettaProf.UpdateEngineMul(lv, epi), leader = RosettaProf.UpdateLeaderCut(lv, epi);
                return (epi ? "이 카드의 코스트가 0이 됨. " : "") +
                       $"{RosettaProf.UpdateSeconds(lv, epi):0}초 동안 파생 카드가 1장 소멸할 때마다 코스트 {N(RosettaProf.UpdateGain(lv, epi))} 회복" +
                       (leader > 0f ? $" · 리더 스킬 대기시간 {N(leader)}초 감소" : "") + "." +
                       (mul > 1f ? $" 지속 중 [최신 기관]의 코스트 회복 {N(mul)}배." : "") +
                       (RosettaProf.FullUpdate(lv) ? " 지속 중 파생 카드가 소멸하면 그 카드 효과가 한 번 더 발동 (특성은 발동하지 않음" + (epi ? ", 이때 이 카드의 코스트 회복도 한 번 더)." : ").") : "") +
                       Eng(RosettaProf.UpdateEngines(lv, epi));
            }
            ch.Cards.Add(new CardDef
            {
                Id = "r_update", Name = "기관 최신화", Owner = Rose, Color = CardColor.Yellow, Cost = 1, CostEpiphany = 0, Copies = 1, // 2026-11-21: 0 → 1코스트 (강화 0)
                Desc = UpdateText(false), DescEpiphany = UpdateText(true),
                OnPlay = (b, c) =>
                {
                    bool epi = b.IsEpiphany(c.Def);
                    int rl = b.RoseLevel;
                    b.StartEngineUpdate(RosettaProf.UpdateSeconds(rl, epi), epi);
                    int n = RosettaProf.UpdateEngines(rl, epi);
                    if (n > 0) b.AddToDeck(EngineCard, n);
                },
            });

            // 필살기: 리더 스킬로 쓰든 덱의 카드로 쓰든 효과가 같음 (2026-12-09 사용자). 남은 시간은 15초를 넘지 않음 (스필디 기간 갱신만 예외)
            int ocEngines = RosettaProf.OverclockEngines(lv);
            float ocRegen = RosettaProf.OverclockRegen(lv);
            string ocCut = lv >= 25 ? "-2 (코스트 3 이상은 -3)" : lv >= 15 ? "-1 (코스트 3 이상은 -2)" : "-1";
            ch.LeaderCard = new CardDef
            {
                Id = "r_overclock", Name = "오버클럭 증기관", Owner = Rose, Color = CardColor.Purple, Cost = 0, Copies = 1,
                IsLeaderCard = true,
                Desc = $"{RosettaProf.OverclockSeconds(lv):0}초 동안 모든 카드 코스트 {ocCut}" + // 2026-12-05: 1장 드로우 · 코스트 1 회복은 패시브로
                       (ocRegen > 0f ? $", 자연 코스트 회복 +{ocRegen * 100f:0.#}%" : "") +
                       (RosettaProf.OverclockNegativeCost(lv) ? ". 0 아래로 깎인 코스트는 그 카드를 쓸 때 회복" : "") +
                       ". 남은 시간은 15초를 넘지 않음 (스필디 기간 갱신은 예외)." + Eng(ocEngines),
                OnPlay = (b, c) =>
                {
                    int rl = b.RoseLevel;
                    b.StartOverclock(RosettaProf.OverclockSeconds(rl));
                    int n = RosettaProf.OverclockEngines(rl);
                    if (n > 0) b.AddToDeck(EngineCard, n);
                },
            };
            ch.Cards.Add(ch.LeaderCard);
            return ch;
        }

        // ───────── 기본덱 개편 (2026-12-05) 수치. 밸런스 시뮬레이션에서 바꿔 보려고 static ─────────
        /// <summary>기관 최신화: 지속시간 · 파생 카드 1장이 소멸할 때 회복하는 코스트 (강화 전 / 후)</summary>
        // 같은 날 너프 (사용자 요청): 0.25 / 0.5 → 0.05 / 0.1 (밀도 증가가 한 번에 여러 장 터지면서 코스트가 너무 많이 돌아옴)
        public static float UpdateSeconds = 10f, UpdateSecondsEpi = 15f, UpdateGain = 0.05f, UpdateGainEpi = 0.1f;
        /// <summary>방호 강화: 지속시간 · 파생 카드 1장이 소멸할 때 모든 아군이 얻는 보호막 (강화 전 / 후). 2026-12-09부터 실제 수치는 MarienProf (이 값은 5단계와 같음, 점검용)</summary>
        public static float GuardSeconds = 10f, GuardSecondsEpi = 15f;
        public static int GuardShieldBase = 10, GuardShieldEpi = 15;
        /// <summary>약점 저격: 기본 피해 · 이번 전투에서 소멸한 파생 카드 1장당 피해 (강화 전 / 후)</summary>
        public static int ShockBase = 50, ShockBaseEpi = 75, ShockPerExhaust = 5, ShockPerExhaustEpi = 10;

        public const string EngineId = "d_engine";
        static CardDef engineCard;

        /// <summary>
        /// 로제타의 파생 카드 [최신 기관] (로제타의 카드를 쓸 때마다 패시브가 덱에 넣음).
        /// 2026-12-05: 구급 캡슐처럼 뽑히면 바로 발동. 대신 뽑는 1장은 로제타 패시브의 드로우가 맡음 (DrawnDraws = 0)
        /// </summary>
        public static CardDef EngineCard => engineCard ?? (engineCard = new CardDef
        {
            Id = EngineId, Name = "최신 기관", Owner = Rose, Color = CardColor.Yellow, Cost = 0,
            IsDerivative = true, ExhaustOnPlay = true, DrawnDraws = 0,
            Desc = "뽑히면 손에 들어오지 않고 바로 발동: 코스트 0.1 회복. 소멸\n" +
                   "로제타의 카드를 사용한 것으로 셈 → [증기 저장 탱크] 발동",
            OnDrawn = (b, c) => { b.GainCost(b.EngineBurstCost()); b.EngineMilestones(); }, // 숙련도: 5단계 0.1 · 30단계 0.25, 기관 최신화 15단계 과급, 15 · 25단계 이정표
        });

        /// <summary>파티가 만들 수 있는 파생 카드 전부: 나유시우스가 있으면 색별 파생 카드 5종 + 전투원마다 가진 파생 카드</summary>
        public static List<CardDef> DerivativesOf(IEnumerable<CharacterDef> party)
        {
            var list = new List<CardDef>();
            var chars = party.ToList();
            if (chars.Any(ch => ch.Id == Nayu)) list.AddRange(AllDerivatives());
            foreach (var ch in chars) list.AddRange(ch.Derivatives);
            return list;
        }

        // ───────────────────────────── 마리엔: 구급 캡슐 · 치유 증폭 ─────────────────────────────
        // id는 개편 전 그대로 (m_aid = 응급 준비, m_kit = 긴급 의료보급): 저장된 오토 규칙 · 시작 카드 호환
        /// <summary>
        /// 마리엔. 2026-12-09 숙련도: 수치는 MarienProf (단계표 Docs/Characters/Marien_숙련도.md). 효과는 전투 중 Run의 마리엔 단계로 계산하고,
        /// 설명 문구는 만들 때의 단계(lv, 보통 내 숙련도)로 씀
        /// </summary>
        static CharacterDef Marien() => Marien(DescLevel(Mari));

        static CharacterDef Marien(int lv)
        {
            string Pct(float v) => MarienProf.Pct(v);
            int passiveCaps = MarienProf.PassiveCapsules(lv);
            float below = MarienProf.CriticalBelow(lv);
            var ch = new CharacterDef
            {
                Id = Mari, Name = "마리엔", Title = "야전 의무관 · 구급 캡슐", BasicCardId = "m_aid",
                Quote = "준비는 해도 해도 모자란 법이에요.",
                Rgb = 0x8EE8C4, MaxHp = 210, // 2026-11-30 사용자 요청: 테마색을 마리엔 그림의 민트(리본 · 완장)로 (예전 0x3FBF7F)
                PassiveName = "증기식 치유증폭",
                // 2026-11-20 버프: 보호막 추가. 2026-12-09 숙련도: 보호막은 5단계(시그니처)부터
                PassiveDesc = $"모든 아군이 받는 모든 회복량{(MarienProf.AmpShields(lv) ? "과 보호막" : "")} {Pct(MarienProf.Amp(lv))}(올림) 증가" +
                              (below > 0f ? $"\n체력 {Pct(below)} 미만인 아군은 증폭률 2배" : "") +
                              (passiveCaps > 0 ? $"\n마리엔의 카드를 사용하면 [구급 캡슐] {passiveCaps}장을 뽑을 패에 넣음" : "") +
                              (MarienProf.LifeBoost(lv) > 0f ? $"\n회복이 최대 체력을 넘으면 넘친 양의 {Pct(MarienProf.LifeBoost(lv))}(올림)만큼 그 전투 동안 최대 체력 증가" : ""),
                LeaderCooldown = 20f, LeaderReducePerDerivativeExhaust = 3f, // 2026-11-20 버프: 30 → 20초
                LeaderConditionDesc = "재사용 대기시간 20초, 파생 카드가 소멸할 때마다 3초 감소 (뽑혀서 발동한 파생 카드 포함)",
            };
            ch.Derivatives.Add(CapsuleCard);
            float smoke = MarienProf.Smoke(lv), second = MarienProf.SecondTarget(lv);
            CapsuleCard.Desc = $"뽑히면 손에 들어오지 않고 바로 발동: 체력 비율이 가장 낮은 아군 {MarienProf.CapsuleHeal(lv)} 회복" +
                               (second > 0f ? $" · 두 번째로 낮은 아군 {Pct(second)}" : "") +
                               $" (모두 체력이 가득이면 대신 보호막이 가장 적은 아군 보호막 {MarienProf.CapsuleShield(lv)}" + (second > 0f ? $" · 두 번째로 적은 아군 {Pct(second)}" : "") + ")." +
                               (smoke > 0f ? $" 다음에 행동할 적의 행동 게이지 -{Pct(smoke)}." : "") +
                               " 소멸하고 1장 드로우" +
                               (MarienProf.EmergencyOpen(lv) ? "\n승리로 끝난 전투에서 뽑을 패에 남은 캡슐은 모두 발동" : "");

            // 응급 준비. 2026-12-05 사용자 요청: 1장 드로우 삭제, 캡슐 2 / 4장 → 4 / 6장
            // 2026-12-09 숙련도: 캡슐 장수는 5단계까지만 자람. 6단계~ 응급 처치 (다음 회복 +, 쌓임), 10단계~ 처치 준비, 30단계 돌아가는 캡슐
            string AidText(bool epi)
            {
                int bonus = MarienProf.AidBonus(lv, epi);
                float prep = MarienProf.PrepAmp(lv, epi);
                int ret = MarienProf.AidReturnShield(lv, epi);
                return $"파생 카드 [구급 캡슐] {MarienProf.AidCapsules(lv, epi)}장을 뽑을 패에 넣음." +
                       (bonus > 0 ? $" 아군이 받는 다음 회복 1번 +{bonus} (쌓임)." : "") +
                       (prep > 0f ? $" {MarienProf.PrepSeconds:0}초 동안 치유증폭 +{Pct(prep)}p." : "") +
                       (MarienProf.AidReturn(lv) ? " 이렇게 넣은 캡슐은 발동한 뒤 소멸하지 않고 뽑을 패 맨 아래로 1번 돌아감" + (ret > 0 ? $" (돌아갈 때 보호막이 가장 적은 아군 보호막 {ret})." : ".") : "");
            }
            ch.Cards.Add(new CardDef
            {
                Id = "m_aid", Name = "응급 준비", Owner = Mari, Color = CardColor.Green, Cost = 2, Copies = 2, // 2026-11-21: 1 → 2코스트
                Desc = AidText(false), DescEpiphany = AidText(true),
                OnPlay = (b, c) =>
                {
                    bool epi = b.IsEpiphany(c.Def);
                    int ml = b.MariLevel;
                    var added = b.AddToDeck(CapsuleCard, MarienProf.AidCapsules(ml, epi));
                    if (MarienProf.AidReturn(ml))
                        foreach (var cap in added) { cap.ReturnsLeft = 1; cap.ReturnShield = MarienProf.AidReturnShield(ml, epi); }
                    b.AidPending += MarienProf.AidBonus(ml, epi);
                    b.StartPrep(MarienProf.PrepSeconds, MarienProf.PrepAmp(ml, epi));
                },
            });

            // 방열 커튼. 2026-11-20 버프: 보호막 20 / 30 → 30 / 40. 2026-12-05 사용자 요청: 캡슐 1 / 2장 → 2 / 3장
            // 2026-12-09 숙련도: 보호막 단계별 (올림), 커튼 보호막은 마지막에 깎임, 10단계~ 열 차단, 30단계 다음 전투로 이어짐
            string CurtainText(bool epi)
            {
                float heat = MarienProf.HeatCut(lv, epi);
                return $"모든 아군 보호막 {MarienProf.CurtainShield(lv, epi)} (다른 보호막이 다 깎인 뒤에 깎임). [구급 캡슐] {(epi ? 3 : 2)}장을 뽑을 패 맨 위에 넣음." +
                       (heat > 0f ? $" {MarienProf.HeatSeconds:0}초 동안 모든 아군 받는 피해 -{Pct(heat)} (열 차단)." : "") +
                       (MarienProf.CurtainCarry(lv) ? " 이 보호막은 전투가 끝나도 다음 전투로 이어짐" + (epi ? " (이어질 때 치유증폭을 한 번 더 받음)." : ".") : "");
            }
            ch.Cards.Add(new CardDef
            {
                Id = "m_curtain", Name = "방열 커튼", Owner = Mari, Color = CardColor.Blue, Cost = 3, Copies = 2, // 2026-11-21: 2 → 3코스트
                Desc = CurtainText(false), DescEpiphany = CurtainText(true),
                OnPlay = (b, c) =>
                {
                    bool epi = b.IsEpiphany(c.Def);
                    int ml = b.MariLevel;
                    int shield = MarienProf.CurtainShield(ml, epi);
                    foreach (var a in b.AliveAllies()) b.AddShield(a, shield, curtain: true);
                    b.AddToDeckTop(CapsuleCard, epi ? 3 : 2);
                    b.StartHeat(MarienProf.HeatSeconds, MarienProf.HeatCut(ml, epi));
                    if (epi) b.CurtainEpiUsed = true;
                },
            });

            // 방호 강화. 2026-12-05 기본덱 개편 (사용자 요청): 횟수제 → 시간제 지속 효과 + 구급 캡슐 1장. 스필디 기간 갱신 · 효과 확장 대상
            // 2026-12-09 숙련도: 지속 시간은 5단계 값이 상한. 10단계~ 가장 다친 아군 회복, 15단계~ 그 아군 보호막 배율, 30단계 카드 사용도 소멸로 셈
            string GuardText(bool epi)
            {
                int heal = MarienProf.GuardHeal(lv, epi);
                float focus = MarienProf.GuardFocus(lv, epi);
                return (epi ? "이 카드의 코스트가 0이 됨. " : "") +
                       $"[구급 캡슐] 1장을 뽑을 패에 넣음. {MarienProf.GuardSeconds(lv, epi):0}초 동안 파생 카드가 1장 소멸할 때마다 모든 아군 보호막 {MarienProf.GuardShield(lv, epi)}" +
                       (focus > 1f ? $" (체력 비율이 가장 낮은 아군은 {focus:0.##}배)" : "") +
                       (heal > 0 ? $", 체력 비율이 가장 낮은 아군 {heal} 회복" : "") + "." +
                       (MarienProf.GuardCountsCards(lv) ? " 지속 중 아군이 카드를 손에서 쓰는 것도 소멸 1번으로 셈" + (epi ? ", 파생 카드 소멸은 2번으로 셈." : ".") : "");
            }
            ch.Cards.Add(new CardDef
            {
                Id = "m_guard", Name = "방호 강화", Owner = Mari, Color = CardColor.Purple, Cost = 1, CostEpiphany = 0, Copies = 1, // 2026-11-21: 1 → 2 → 0코스트
                Desc = GuardText(false), DescEpiphany = GuardText(true),
                OnPlay = (b, c) =>
                {
                    bool epi = b.IsEpiphany(c.Def);
                    b.StartGuard(MarienProf.GuardSeconds(b.MariLevel, epi), epi);
                    b.AddToDeck(CapsuleCard, 1);
                },
            });

            // 필살기: 리더 스킬로 쓰든 덱의 카드로 쓰든 효과가 같음 (리더 스킬일 때 c는 null)
            // 2026-12-09 숙련도: 캡슐이 없을 때 회복 · 보호막 단계별, 10단계~ 가져온 캡슐마다 보호막, 15단계~ 가져온 캡슐 배율, 30단계 쓰러진 아군 모두 부활
            int perCap = MarienProf.KitPerCapsuleShield(lv);
            float kitMul = MarienProf.KitCapsuleMul(lv), revive = MarienProf.KitRevive(lv);
            ch.LeaderCard = new CardDef
            {
                Id = "m_kit", Name = "긴급 의료보급", Owner = Mari, Color = CardColor.Green, Cost = 3, Copies = 1, // 2026-11-21: 2 → 3코스트
                IsLeaderCard = true,
                Desc = (revive > 0f ? $"쓰러진 아군을 모두 최대 체력 {Pct(revive)}(올림)로 일으킴. " : "") +
                       "뽑을 패의 [구급 캡슐]을 전부 손으로 가져옴 (드로우 취급이라 모두 바로 발동" + (kitMul > 1f ? $", 회복 · 보호막 {kitMul:0.##}배" : "") + ")." +
                       (perCap > 0 ? $" 가져온 캡슐 1장마다 모든 아군 보호막 {perCap}." : "") +
                       $" 가져올 캡슐이 없으면 대신 모든 아군 {MarienProf.KitHeal(lv)} 회복 · 보호막 {MarienProf.KitShield(lv)}",
                OnPlay = (b, c) =>
                {
                    int ml = b.MariLevel;
                    b.ReviveAll(MarienProf.KitRevive(ml));
                    int n = b.FetchCapsulesForKit();
                    if (n > 0)
                    {
                        int shield = MarienProf.KitPerCapsuleShield(ml) * n;
                        if (shield > 0) foreach (var a in b.AliveAllies()) b.AddShield(a, shield);
                        return;
                    }
                    int heal = MarienProf.KitHeal(ml), sh = MarienProf.KitShield(ml);
                    foreach (var a in b.AliveAllies()) { b.Heal(a, heal); b.AddShield(a, sh); }
                },
            };
            ch.Cards.Add(ch.LeaderCard);
            return ch;
        }

        public const string CapsuleId = "d_capsule";
        static CardDef capsuleCard;

        /// <summary>마리엔의 파생 카드 [구급 캡슐]: 손에 들어오지 않고 뽑히는 순간 발동 → 소멸 → 1장 드로우. 효과는 Battle.CapsuleBurst (마리엔 단계별)</summary>
        public static CardDef CapsuleCard => capsuleCard ?? (capsuleCard = new CardDef
        {
            Id = CapsuleId, Name = "구급 캡슐", Owner = Mari, Color = CardColor.Green, Cost = 0,
            IsDerivative = true, ExhaustOnPlay = true,
            // 2026-11-20 버프: 회복 25 → 35, 보호막 10 → 25. 설명은 Marien(lv)이 단계에 맞춰 다시 씀
            Desc = "뽑히면 손에 들어오지 않고 바로 발동: 체력 비율이 가장 낮은 아군 35 회복 (모두 체력이 가득이면 대신 보호막이 가장 적은 아군 보호막 25). 소멸하고 1장 드로우",
            OnDrawn = (b, c) => b.CapsuleBurst(),
        });

        // ───────────────────────────── 카스틸: 강화 중첩 메인 딜러 ─────────────────────────────
        static CharacterDef Castil() => Castil(DescLevel(Cast));

        /// <summary>
        /// 카스틸. 2026-12-11 숙련도: 수치는 CastilProf (단계표 Docs/Characters/Castil_숙련도.md), 효과는 Battle (BattleCastil.cs).
        /// 효과는 전투 중 Run의 카스틸 단계로 계산하고, 설명 문구는 만들 때의 단계(lv, 보통 내 숙련도)로 씀
        /// </summary>
        static CharacterDef Castil(int lv)
        {
            string Pct(float v) => CastilProf.Pct(v);
            int th = CastilProf.PreheatThreshold(lv);
            var ch = new CharacterDef
            {
                Id = Cast, Name = "카스틸", Title = "사수 · 메인 딜러", BasicCardId = "c_load", // 2026-11-29: 직함 중포병 → 사수
                Quote = "장전 완료. 귀 막아.", // 2026-11-29: "압력 충전 완료. 귀 막아." → 일반 사수에 맞게
                Rgb = 0xD8454A, MaxHp = 230,
                PassiveName = "포신 예열",
                // 2026-11-21: 20 → 35%. 2026-12-11 숙련도: 0~4단계는 장전 사격에만, 30단계 문턱 3 · 단 수 상한 없음
                PassiveDesc = $"[탄약 응집] {th} 이상이면 카스틸 {(CastilProf.PreheatAllCards(lv) ? "카드" : "기본 카드(장전 사격)")}의 피해 +{Pct(CastilProf.PreheatPct(lv))}" +
                              (lv >= 30 ? $"\n응집이 {th}의 몇 배인지만큼 예열이 겹침 (단마다 +{Pct(CastilProf.PreheatPct(lv))}, 상한 없음)" : "") +
                              (CastilProf.UltDensity(lv) > 0 ? "\n아군이 필살기나 리더 스킬을 쓰면 [밀도 증가] 1장을 뽑을 패에 넣음" : "") +
                              (CastilProf.CardDensity(lv) > 0 ? "\n아군이 파생 카드가 아닌 카드를 쓸 때마다 [밀도 증가] 1장을 뽑을 패에 넣음" : "") +
                              (CastilProf.ExhaustPerDensity(lv) > 0 ? $"\n아군의 파생 카드가 {CastilProf.ExhaustPerDensity(lv)}장 소멸할 때마다 [밀도 증가] 1장을 뽑을 패에 넣음" : "") +
                              (CastilProf.DoubleFire(lv) ? "\n두 번 쏘기: 카스틸의 카드를 쓸 때 코스트를 2배 낼 수 있으면 2배를 내고 효과를 한 번 더 (전탄 발사는 첫 발에 응집을 소모하지 않음). 리더 스킬은 언제나 2번" : ""),
                LeaderCooldown = 60f, LeaderReducePerOvercharge = 3f, // 2026-11-21: 탄약 응집 1당 5 → 3초
                LeaderConditionDesc = "재사용 대기시간 60초, [탄약 응집]이 1 쌓일 때마다 3초 감소",
            };
            ch.Derivatives.Add(DensityCard);
            DensityCard.Desc = "뽑히면 손에 들어오지 않고 바로 발동: [탄약 응집] " +
                               (lv >= 30 ? "+ 지금 응집의 10% (올림, 최소 2)" : "+1") + "." +
                               (CastilProf.PierceSeconds(lv) > 0f ? $" {CastilProf.PierceSeconds(lv):0}초 동안 카스틸의 피해가 적의 피해 타입 내성을 받지 않음 (남아 있으면 연장)." : "") +
                               (CastilProf.BarrelEngrave(lv) > 0 ? " 이번 전투의 전탄 발사 기본 피해 +1." : "") +
                               (CastilProf.ScopeMul(lv) > 1f ? $" 체력이 가장 적은 적에게 조준 표식 (카스틸의 피해 +{Pct(CastilProf.ScopeMul(lv) - 1f)}, 한 번에 한 명)." : "") +
                               (CastilProf.CaseEngrave(lv) > 0 ? " 이번 전투의 카스틸 카드 피해 +1." : "") +
                               " 소멸하고 1장 드로우";

            // 2026-12-05 기본덱 개편 (사용자 요청): 카드가 주던 [탄약 응집]을 전부 빼고, 그 수만큼 파생 카드 [밀도 증가]를 뽑을 패에 넣음
            // (밀도 증가는 뽑히면 바로 발동: 탄약 응집 +1, 1장 드로우 → 탄약 응집이 덱을 돌리는 만큼 쌓임)
            // 장전 사격. 2026-11-21: 1 → 2코스트, 피해 30 → 45 / 60. 2026-12-11 숙련도: 10단계~ 추가 사격, 25단계 연속 장전, 30단계 자동 장전
            string LoadText(bool epi)
            {
                int extra = CastilProf.LoadExtraShots(lv, epi), stack = CastilProf.LoadStack(lv, epi);
                return $"대상에게 관통 피해 {CastilProf.LoadDamage(lv, epi)}" +
                       (extra > 0 ? $", 같은 피해로 {extra}발 더 (대상이 쓰러지면 다음 적에게)" : "") +
                       $", [밀도 증가] {CastilProf.LoadDensity(lv, epi)}장을 뽑을 패에 넣음." +
                       (stack > 0 ? $" 쓸 때마다 이번 전투의 장전 사격 피해 +{stack}." : "") +
                       (CastilProf.AutoLoad(lv) ? $" [밀도 증가]가 {CastilProf.AutoLoadEvery}장 발동할 때마다 장전 사격 1장을 손으로 가져옴" + (epi ? " (손에 넣지 않고 코스트 없이 바로 발동)." : ".") : "");
            }
            ch.Cards.Add(new CardDef
            {
                Id = "c_load", Name = "장전 사격", Owner = Cast, Color = CardColor.Red, Cost = 2, Copies = 2,
                DamageType = DamageType.Pierce,
                Desc = LoadText(false), DescEpiphany = LoadText(true),
                OnPlay = (b, c) => b.FireLoad(c, b.IsEpiphany(c.Def)),
            });
            // 화약 증량. 2026-11-21: 2 → 3코스트. 2026-12-02 사용자 요청: 강화의 1장 드로우 제거 (카스틸은 드로우 없음)
            // 2026-12-11 숙련도 (A안 화약고): 10단계 화약 배분, 20단계 도화선, 25단계 예비 장약, 30단계 최종 장약
            string PowderText(bool epi)
            {
                float fuse = CastilProf.PowderFuse(lv, epi);
                return $"[밀도 증가] {CastilProf.PowderDensity(lv, epi)}장을 뽑을 패에 넣음. 다음 전탄 발사의 피해 +{Pct(CastilProf.PowderBonus(lv, epi))} (여러 장 쓰면 더해짐)." +
                       (CastilProf.PowderShare(lv) > 0f ? " 보너스가 걸려 있는 동안 장전 사격 · 약점 저격 피해도 보너스의 절반만큼 증가." : "") +
                       (fuse > 0f ? $" 보너스가 걸려 있는 동안 [밀도 증가]가 발동할 때마다 보너스 +{Pct(fuse)}." : "") +
                       (CastilProf.PowderKeep(lv) > 0f ? " 전탄 발사가 보너스의 절반을 남김." : "") +
                       (CastilProf.PowderFinal(lv) ? " 보너스는 최종 피해에 따로 곱해짐." : "");
            }
            ch.Cards.Add(new CardDef
            {
                Id = "c_compress", Name = "화약 증량", Owner = Cast, Color = CardColor.Purple, Cost = 3, Copies = 2,
                Desc = PowderText(false), DescEpiphany = PowderText(true),
                OnPlay = (b, c) => b.FirePowder(b.IsEpiphany(c.Def)),
            });
            // 약점 저격: 체력이 가장 적은 적에게 피해를 주고 나서 감전 → 이어지는 관통 피해(장전 사격, 콜스틴 방전 회로)가 약점
            // 2026-12-05: 피해 100 / 135 → 50 + 소멸한 파생 카드 수 × 5 / 75 + × 10. 2026-11-21: 2 → 3코스트
            // 2026-12-11 숙련도: 0~4단계 감전 없음, 10 · 20단계 배수, 15단계 되돌이, 25단계 밀도 증가, 30단계 뽑히면 감전
            string ShockText(bool epi)
            {
                float sec = CastilProf.ShockSeconds(lv, epi), onDraw = CastilProf.ShockOnDraw(lv, epi);
                return $"현재 체력이 가장 적은 적에게 관통 피해 {CastilProf.ShockBase(lv, epi)} + (이번 전투에서 소멸한 파생 카드 수 × {CastilProf.ShockPerExhaust(lv, epi)})" +
                       (sec > 0f ? $", 감전 부여 ({sec:0}초)" : "") +
                       $", [밀도 증가] {CastilProf.ShockDensity(lv, epi)}장을 뽑을 패에 넣음." +
                       (CastilProf.ShockReturn(lv) ? $" 약점을 찌르거나 감전된 적을 맞히면 {CastilProf.ShockReturnDelay:0}초 뒤 이 카드가 손으로 돌아옴 (드로우 취급, 손에 있는 동안 감전 없음" + (epi ? ", 피해 2배)." : ").") : "") +
                       (onDraw > 0f ? $" 이 카드가 뽑혀 손에 들어오면 체력이 가장 적은 적에게 감전 {onDraw:0}초." : "");
            }
            ch.Cards.Add(new CardDef
            {
                Id = "c_shock", Name = "약점 저격", Owner = Cast, Color = CardColor.Red, Cost = 3, Copies = 1,
                DamageType = DamageType.Pierce,
                Desc = ShockText(false), DescEpiphany = ShockText(true),
                OnPlay = (b, c) => b.FireShock(c, b.IsEpiphany(c.Def)),
            });
            // 전탄 발사. 2026-11-21: 9 → 5 → 7 → 9코스트, 기본 피해 100 → 200, 소각 → 관통 (약점 저격의 감전이 약점)
            // 2026-12-11 숙련도: 0~4단계 단일, 10 · 20단계 응집당 %, 15단계 탄피, 25단계 재장전, 30단계 초과 피해 이월
            float casing = CastilProf.CannonCasing(lv), reload = CastilProf.CannonReload(lv);
            ch.LeaderCard = new CardDef
            {
                Id = "c_cannon", Name = "전탄 발사", Owner = Cast, Color = CardColor.Red, Cost = 9, Copies = 1,
                IsLeaderCard = true, DamageType = DamageType.Pierce,
                Desc = $"{(CastilProf.CannonAllEnemies(lv) ? "모든 적" : "대상")}에게 관통 피해 {CastilProf.CannonBase(lv)}. [탄약 응집] 1당 피해 +{Pct(CastilProf.CannonPerOvercharge(lv))}, 화약 증량의 추가 피해가 " +
                       (CastilProf.PowderFinal(lv) ? "최종 피해에 곱해짐" : "더해짐") + ". 사용 후 [탄약 응집]과 화약 증량 효과 전부 소모" +
                       (CastilProf.PowderKeep(lv) > 0f ? " (화약 증량 효과는 절반 남음)" : "") + "." +
                       (casing > 0f ? $" 소모한 응집 1당 다음 전탄 발사 피해 +{Pct(casing)}." : "") +
                       (reload > 0f ? $" 소모한 응집의 {Pct(reload)}(올림)만큼 [밀도 증가]를 뽑을 패에 넣음." : "") +
                       (CastilProf.CannonOverkill(lv) ? " 쓰러진 적에게 넘친 피해는 살아 있는 적에게 똑같이 나눠 줌 (남은 적이 없으면 다음 웨이브 적에게)." : ""),
                OnPlay = (b, c) => b.FireCannon(c),
            };
            ch.Cards.Add(ch.LeaderCard);
            return ch;
        }

        /// <summary>약점 저격이 지금 주는 기본 피해 (배율 전). 카스틸 단계 · 화약 배분 · 탄피 각인 포함 (BattleCastil.ShockShotDamage). 화면 표시 · 오토 판단에도 씀</summary>
        public static int ShockDamage(Battle b, bool epi) => b.ShockShotDamage(null, epi);

        public const string DensityId = "d_density";

        /// <summary>
        /// 카스틸의 파생 카드 [밀도 증가] (2026-12-05): 카스틸 카드가 주던 탄약 응집 수만큼 뽑을 패에 들어감.
        /// 구급 캡슐처럼 뽑히면 손에 들어오지 않고 바로 발동: 탄약 응집 +1 → 소멸 → 1장 드로우
        /// </summary>
        public static readonly CardDef DensityCard = new CardDef
        {
            Id = DensityId, Name = "밀도 증가", Owner = Cast, Color = CardColor.Red, Cost = 0,
            IsDerivative = true, ExhaustOnPlay = true,
            Desc = "뽑히면 손에 들어오지 않고 바로 발동: [탄약 응집] +1. 소멸하고 1장 드로우",
            OnDrawn = (b, c) => b.DensityBurst(), // 2026-12-11 숙련도: 응집 · 관통탄 · 각인 · 조준경 · 자동 장전 (BattleCastil)
        };

        // ───────── 콜스틴의 파생 카드 [색 진공관] 5종 (2026-12-05) ─────────
        // 콜스틴이 자기 카드 효과로 카드를 뽑을 때마다 그 카드 색의 진공관이 덱에 들어가고 (Battle.Circuit),
        // 진공관은 구급 캡슐처럼 뽑히면 바로 발동 → 소멸 → 1장 드로우. 2026-12-27 숙련도: 효과는 Battle.TubeEffect · ColstinProf, 문구는 TubeText (Colstin(lv)가 단계에 맞게 다시 씀)
        static CardDef MakeTube(string id, string name, CardColor color) => new CardDef
        {
            Id = id, Name = name, Owner = Cols, Color = color, Cost = 0,
            IsDerivative = true, ExhaustOnPlay = true,
            Desc = TubeDesc(color, Proficiency.BaseLevel),
            OnDrawn = (b, c) => b.TubeEffect(c),
        };

        public static readonly CardDef[] Tubes =
        {
            MakeTube("d_tube_red", "빨강 진공관", CardColor.Red),
            MakeTube("d_tube_blue", "파랑 진공관", CardColor.Blue),
            MakeTube("d_tube_green", "초록 진공관", CardColor.Green),
            MakeTube("d_tube_yellow", "노랑 진공관", CardColor.Yellow),
            MakeTube("d_tube_purple", "보라 진공관", CardColor.Purple),
        };

        static string TubeDesc(CardColor color, int lv) => $"뽑히면 손에 들어오지 않고 바로 발동: {TubeText(color, lv)} 소멸하고 1장 드로우";

        /// <summary>진공관의 단계별 효과 문구 (기본 효과 + 5단계부터의 부가 효과)</summary>
        public static string TubeText(CardColor color, int lv)
        {
            string Pct(float v) => ColstinProf.Pct(v);
            bool extra = lv >= 5;
            switch (color)
            {
                case CardColor.Red:
                    return $"무작위 적에게 관통 피해 {ColstinProf.TubeRed(lv)}." +
                           (extra ? $" 다음에 쓰는 빨강 카드의 피해 +{Pct(ColstinProf.RedBoost(lv))} (누적)." : "");
                case CardColor.Blue:
                    return $"모든 아군 보호막 {ColstinProf.TubeBlue(lv)}." +
                           (extra ? $" 다음에 아군이 받는 피해 -{Pct(1f - ColstinProf.BlueMul(lv))} (누적)." : "");
                case CardColor.Green:
                    int n = ColstinProf.GreenTargets(lv);
                    return (n == int.MaxValue ? "모든 아군" : n > 1 ? $"체력 비율이 낮은 아군 {n}명" : "체력 비율이 가장 낮은 아군") + $" {ColstinProf.TubeGreen(lv)} 회복." +
                           (ColstinProf.GreenBoost(lv) > 0f ? $" 다음에 아군이 받는 회복량 +{Pct(ColstinProf.GreenBoost(lv))} (누적)." : "");
                case CardColor.Yellow:
                    return $"코스트 {ColstinProf.N(ColstinProf.TubeYellow(lv))} 회복." +
                           (extra ? $" 다음에 쓰는 카드의 코스트 -{Pct(1f - ColstinProf.YellowMul(lv))} (누적)." : "");
                default:
                    return $"무작위 적 1명에게 아직 걸리지 않은 상태이상 중 무작위 2개 ({ColstinProf.TubePurpleSeconds(lv):0}초, 모두 걸려 있으면 지속시간 갱신)." +
                           (ColstinProf.TubePurplePierce(lv) > 0 ? $" 관통 피해 {ColstinProf.TubePurplePierce(lv)}." : "") +
                           (extra ? $" 그 상태이상이 남아 있는 동안 받는 피해 +{Pct(ColstinProf.PurpleVuln(lv))} (중첩)." : "") +
                           (ColstinProf.PurpleWeakBonus(lv) > 0f ? $" 그 상태이상의 약점으로 맞으면 +{Pct(ColstinProf.PurpleWeakBonus(lv))} 더." : "");
            }
        }

        /// <summary>그 색의 진공관 (주황 · 검정은 없음 → null)</summary>
        public static CardDef Tube(CardColor color)
        {
            switch (color)
            {
                case CardColor.Red: return Tubes[0];
                case CardColor.Blue: return Tubes[1];
                case CardColor.Green: return Tubes[2];
                case CardColor.Yellow: return Tubes[3];
                case CardColor.Purple: return Tubes[4];
                default: return null;
            }
        }

        public static bool IsTube(CardDef def) => def != null && System.Array.IndexOf(Tubes, def) >= 0;

        // ───────────────────────────── 콜스틴: 드로우 · 짤딜 · 남는 코스트를 효과로 ─────────────────────────────
        /// <summary>
        /// 콜스틴. 2026-12-27 숙련도: 수치는 ColstinProf (단계표 Docs/Characters/Colstin_숙련도.md), 효과는 Battle (BattleColstin.cs).
        /// 효과는 전투 중 Run의 콜스틴 단계로 계산하고, 설명 문구는 만들 때의 단계(lv, 보통 내 숙련도)로 씀
        /// </summary>
        static CharacterDef Colstin(int lv)
        {
            string N(float v) => ColstinProf.N(v);
            string Pct(float v) => ColstinProf.Pct(v);
            int tubes = ColstinProf.CircuitTubes(lv), times = ColstinProf.DerivativeTimes(lv), per = ColstinProf.DerivativeDrawsPerTube(lv);
            var ch = new CharacterDef
            {
                Id = Cols, Name = "콜스틴", Title = "무전 통신병 · 방전 회로", BasicCardId = "k_signal",
                Quote = "하나만 하라고? 묻고 더블로 가!",
                Rgb = 0xA6D93A, MaxHp = 200,
                PassiveName = "방전 회로",
                // 전투 중 도감 칸(폭 약 440)에 다 들어가게 짧게. 진공관 수치는 진공관 카드 설명에
                PassiveDesc = $"카드를 1장 뽑을 때마다 무작위 적에게 관통 피해 {ColstinProf.Discharge(lv)} (자연 드로우 포함)." +
                              (tubes > 0 ? $"\n콜스틴의 카드 · 리더 스킬로 카드를 뽑으면 코스트 {ColstinProf.CircuitCost(lv)}{(tubes == 2 ? "를" : "을")} 쓰고 (모자라면 무료) 그 카드 색의 [진공관] {tubes}장을 덱에 넣음." : "") +
                              (times > 1 ? $"\n콜스틴의 카드 효과로 뽑은 파생 카드는 효과를 {times - 1}번 더 발동 (드로우 제외)." : "") +
                              (per > 0 ? $"\n콜스틴의 파생 카드 효과로 {per}번 드로우할 때마다 코스트 1을 쓰고, 직전에 소모된 파생 카드와 같은 색의 [진공관] 1장을 덱에 넣음." : "") +
                              (ColstinProf.FullBand(lv) ? "\n전 대역: 자연 드로우와 다른 아군의 드로우로 뽑은 카드도 코스트 1을 쓰고 그 색의 [진공관] 1장을 덱에 넣음 (파생 카드의 드로우 제외)." : ""),
                LeaderCooldown = 30f, LeaderReducePerDraw = 1f, // 2026-11-20 너프: 드로우 1장당 5 → 1초
                LeaderConditionDesc = "재사용 대기시간 30초, 능력 드로우 1장마다 1초 감소",
            };
            foreach (var t in Tubes) t.Desc = TubeDesc(t.Color, lv);
            ch.Derivatives.AddRange(Tubes);

            // 신호 교신. 2026-11-20: 1 → 0코스트. 2026-11-29 사용자 요청: 강화 = 뽑은 카드를 뽑을 패 맨 위로 → 1장 드로우 (같은 카드를 두 번 뽑아 방전 회로가 두 번)
            string SignalText(bool epi)
            {
                float plus = ColstinProf.SignalDischarge(lv, epi), sick = ColstinProf.SignalSickMul(lv, epi);
                int direct = ColstinProf.SignalDirect(lv);
                return (epi ? "1장 드로우, 뽑은 카드를 뽑을 패 맨 위에 넣음" + (ColstinProf.SignalReturnCut(lv) > 0 ? $" (그 카드의 코스트 -{ColstinProf.SignalReturnCut(lv)}, 쓸 때까지 유지)" : "") + ", 1장 드로우" : "1장 드로우") +
                       (ColstinProf.SignalRefund(lv) > 0f ? $", 코스트 {N(ColstinProf.SignalRefund(lv))} 회복" : "") + "." +
                       (plus > 0f ? $" 이 카드로 뽑을 때 방전 회로 피해 +{N(plus)}." : "") +
                       (ColstinProf.SignalAll(lv) ? " 광역 송출: 그 피해를 모든 적에게" + (sick > 1f ? $", 상태이상에 걸린 적에게는 {N(sick)}배." : ".") : "") +
                       (direct > 0 ? $" 직송: 이 카드로 넣는 [진공관]{(direct == int.MaxValue ? "을 모두" : $" {direct}장을")} 뽑을 패 맨 위에." : "") +
                       (ColstinProf.SignalDual(lv, epi) ? " 이중 회선: 직송한 [진공관]은 무작위 다른 색의 효과도 냄." : "") +
                       (ColstinProf.SignalLoops(lv) ? " 무한 교신: 쓰면 버린 패 대신 뽑을 패 맨 아래로 돌아감." : "");
            }
            ch.Cards.Add(new CardDef
            {
                Id = "k_signal", Name = "신호 교신", Owner = Cols, Color = CardColor.Yellow, Cost = ColstinProf.SignalCost(lv), Copies = 2,
                Desc = SignalText(false), DescEpiphany = SignalText(true),
                OnPlay = (b, c) => b.SendSignal(b.IsEpiphany(c.Def)),
            });

            // 전파 증폭. 2026-11-20: 1 → 0코스트. 늘어난 드로우는 그 카드의 효과로 취급하고, 여러 번 쓰면 더해짐. 증폭은 그 카드의 첫 드로우에만 붙음
            // 나유시우스 카드는 뽑은 카드 색마다 파생 카드를 만들어서, 늘어난 드로우만큼 파생 카드도 늘어남
            string AmpText(bool epi)
            {
                float sec = ColstinProf.AmpSeconds(lv), refund = ColstinProf.AmpRefund(lv, epi);
                int put = ColstinProf.AmpTubes(lv, epi), charge = ColstinProf.AmpCharge(lv, epi), repeat = ColstinProf.AmpRepeat(lv, epi);
                return (sec > 0f ? $"{sec:0}초 안에" : "다음에") + " 쓰는 노랑 카드(리더 스킬 포함)의 드로우 +1. 드로우가 없는 카드면 1장 드로우를 붙임." +
                       (refund > 0f ? $" 증폭이 쓰일 때 코스트 {N(refund)} 회복." : "") +
                       (put > 0 ? $" 무작위 색 [진공관] {put}장을 뽑을 패에 넣음." : "") +
                       (charge > 0 ? $" 축전: 증폭이 쓰일 때까지 아군이 손에서 카드를 쓸 때마다, 증폭이 붙은 카드의 방전 회로 피해 +{charge}." : "") +
                       (repeat > 1 ? $" {(repeat > 2 ? "트리플" : "더블")}: 증폭이 붙은 카드로 뽑은 카드는 방전 회로를 {repeat}번 일으킴" + (repeat > 2 ? " (더 넣는 [진공관]은 코스트 없음)." : ".") : "");
            }
            ch.Cards.Add(new CardDef
            {
                Id = "k_amp", Name = "전파 증폭", Owner = Cols, Color = CardColor.Purple, Cost = 0, Copies = 2,
                Desc = AmpText(false), DescEpiphany = AmpText(true),
                OnPlay = (b, c) => b.AmpUp(b.IsEpiphany(c.Def)),
            });

            // 대량 발주. 2026-12-05 사용자 요청: 강화 = 2장 드로우 → 뽑은 2장을 뽑을 패 맨 위로 → 2장 드로우 (같은 2장을 두 번 뽑아 방전 회로가 네 번)
            string OrderText(bool epi)
            {
                float cut = ColstinProf.OrderDrawCut(lv, epi);
                int kinds = ColstinProf.OrderCopyKinds(lv), each = ColstinProf.OrderCopiesEach(lv, epi), cheap = ColstinProf.OrderCopyCut(lv, epi);
                return (epi ? "2장 드로우, 뽑은 2장을 뽑을 패 맨 위에 넣음, 2장 드로우." : "2장 드로우.") +
                       (cut > 0f ? $" 다음 자연 드로우까지 남은 시간 -{Pct(cut)}." : "") +
                       (kinds > 0 ? $" 뽑은 카드 {(kinds == int.MaxValue ? "모두" : ColstinProf.OrderCopiesDearest(lv) ? "중 가장 비싼 1장" : "중 무작위 1장")}의 [복사본]을 " +
                                    (kinds == int.MaxValue ? $"{each}장씩" : "1장") + " 덱에 넣음" +
                                    (cheap > 0 ? $" (복사본의 코스트 -{cheap})." : ".") +
                                    " 복사본은 쓰면 소멸하는 콜스틴의 파생 카드 (필살기 · 콜스틴 카드 · 파생 카드는 복사하지 않음)." : "") +
                       (ColstinProf.OrderStays(lv) ? " 상시 발주: 쓰면 버린 패 대신 손패로 돌아옴 (할인은 초기화)." : "") +
                       "\n손에 있는 동안: 아군이 코스트를 쓸 때마다 이 카드의 코스트 -1" +
                       (ColstinProf.OrderNegative(lv, epi) ? ". 0 아래로도 내려가고, 0 아래로 깎인 만큼 쓸 때 코스트 회복" : "");
            }
            ch.Cards.Add(new CardDef
            {
                Id = "k_order", Name = "대량 발주", Owner = Cols, Color = CardColor.Yellow, Cost = ColstinProf.OrderCost(lv), Copies = 1,
                DiscountOnCostSpent = true,
                Desc = OrderText(false), DescEpiphany = OrderText(true),
                OnPlay = (b, c) => b.PlaceOrder(b.IsEpiphany(c.Def)),
            });

            float back = ColstinProf.BypassReturn(lv), jam = ColstinProf.BypassJam(lv);
            int instant = ColstinProf.BypassInstant(lv);
            ch.LeaderCard = new CardDef
            {
                Id = "k_bypass", Name = "우회 통신", Owner = Cols, Color = CardColor.Yellow, Cost = 0, Copies = 1, // 2026-11-20: 1 → 0코스트, 4장 → 2장
                IsLeaderCard = true,
                Desc = "코스트를 0으로 만들고 2장 드로우한 뒤, 코스트를 " + (back == 0f ? "원래 값으로 되돌림" : $"원래 값보다 {N(System.Math.Abs(back))} {(back > 0f ? "많게" : "적게")} 되돌림") +
                       (tubes > 0 ? " (방전 회로의 [진공관]이 코스트 없이 덱에 들어감)." : ".") +
                       (ColstinProf.BypassAll(lv) ? " 전면 송신: 이번에 넣는 [진공관]이 모두 바로 발동하고, 덱에도 그대로 들어감."
                           : instant > 0 ? $" 즉시 송신: 이번에 넣는 [진공관] 중 {instant}장은 덱 대신 바로 발동 (대신 드로우 없음)." : "") +
                       (jam > 0f ? $" 전파 방해: 이번에 뽑은 카드 1장마다 무작위 적의 행동 게이지 -{Pct(jam)}." : ""),
                OnPlay = (b, c) => b.Bypass(),
            };
            ch.Cards.Add(ch.LeaderCard);
            return ch;
        }


        // ───────────────────────────── 이소카: 지속 회복 · 전투 불능 방지 ─────────────────────────────
        public const string ChainId = "s_chain";
        public const string FullRepairId = "s_full";
        static CardDef fullRepairCard;

        /// <summary>
        /// 이소카의 [완전 수복]: 손패에 연쇄 수복 5장이 모이면 합쳐져서 생김 (Battle.TryFuseChains).
        /// 사용하면 연쇄 수복 5장으로 돌아가 버린 패로 가고, 그중 1장을 손으로 가져옴. 사용하지 않고 버려지거나 덱으로 돌아가도 5장으로 돌아감
        /// </summary>
        public static CardDef FullRepairCard => fullRepairCard ?? (fullRepairCard = new CardDef
        {
            Id = FullRepairId, Name = "완전 수복", Owner = Iso, Color = CardColor.Green, Cost = 0,
            ExhaustOnPlay = true, // 껍데기 카드라 사용하면 사라지고, 연쇄 수복 5장이 버린 패로 돌아감
            Desc = "연쇄 수복 5장이 손에 모이면 합쳐져서 생김. 모든 아군이 최대 체력의 35%(올림) 회복하고, 5초 동안 매초 최대 체력의 3%(올림) 회복.\n" +
                   "[연쇄 수복]이 강화돼 있으면 대신: 모든 아군이 최대 체력의 50%(올림) 회복하고, 5초 동안 매초 최대 체력의 10%(올림) 회복. 그 5초 동안 받는 피해 50%(올림) 감소 · 상태이상을 받지 않음.\n" +
                   "사용하면 연쇄 수복 5장으로 돌아가 버린 패로 가고, 그중 1장을 손으로 가져옴 (드로우 취급). 그다음 3장 드로우",
            OnPlay = (b, c) =>
            {
                // 2026-11-20: 연쇄 수복이 강화돼 있으면 50% + 매초 10% 5초 + 강화 연쇄 수복의 내성 (피해 50% 감소 · 상태이상 면역)
                var chainDef = c.Fused != null && c.Fused.Count > 0 ? c.Fused[0].Def : null;
                bool epi = chainDef != null && b.IsEpiphany(chainDef);
                foreach (var a in b.AliveAllies())
                    b.Heal(a, (int)System.Math.Ceiling(a.MaxHp * (epi ? 0.50 : 0.35)));
                // 아군 모두에게 걸리는 지속 회복: 스필디 기간 갱신 · 효과 확장의 대상 (2026-11-24)
                b.AddPartyHealOverTime(c.Def, epi ? 0.10f : 0.03f, 5, reduceDamage: epi, statusImmune: epi);
                b.SplitFused(c);
                b.FetchToHand(d => d.Id == ChainId, allowDiscard: true);
                b.Draw(3); // 2026-11-21: 5장을 모은 보상 (2026-11-27: 코스트 3 회복 제거)
            },
            OnDiscard = (b, c) => b.SplitFused(c),
            OnReturnToDeck = (b, c) => b.SplitFused(c),
        });

        static CharacterDef Isoka()
        {
            var ch = new CharacterDef
            {
                Id = Iso, Name = "이소카", Title = "봉합 전문의 · 지속 회복", BasicCardId = "s_chain",
                Quote = "...샘플 손상 확인. 봉합 개시",
                Rgb = 0x4FB8C8, MaxHp = 150, // 2026-11-21: 200 → 150
                PassiveName = "회복 전이 · 과잉 수복",
                PassiveDesc = "회복 전이: 아군이 회복하면, 이소카가 그 회복량 합계의 1/4만큼(올림) 추가로 회복 (이 추가 회복은 다시 전이되지 않음)\n" +
                              "과잉 수복: 아군이 받는 회복이 최대 체력을 넘으면 넘친 만큼 전부 보호막이 됨 (상한 없음). " +
                              "루시프의 [반전] 회복이 넘치면 루시프 쪽 보호막과 중첩 (넘친 양만큼 보호막이 한 번 더)",
                LeaderCooldown = 60f, LeaderReducePerAllyHit = 5f, // 2026-11-21: 100 → 60초
                LeaderConditionDesc = "재사용 대기시간 60초, 아군이 공격받을 때마다 5초 감소 (광역 공격은 맞은 아군 1명당)",
            };
            ch.Derivatives.Add(FullRepairCard);

            // 연쇄 수복: 지속 회복 (중첩 가능) + 다음 연쇄 수복을 가져옴. id는 예전 연쇄 수술 그대로 (저장된 오토 규칙 · 시작 카드 호환)
            ch.Cards.Add(new CardDef
            {
                Id = ChainId, Name = "연쇄 수복", Owner = Iso, Color = CardColor.Green, Cost = 1, Copies = 5,
                Desc = "체력 비율이 가장 낮은 아군이 최대 체력의 20%(올림) 회복하고, 5초 동안 매초 최대 체력의 3%(올림) 회복 (중첩 가능). 뽑을 패에서 [연쇄 수복] 1장을 드로우. " +
                       "[불사 연결] 지속 중에는 뽑을 패에 없으면 버린 패에서 가져옴\n손에 5장이 모이면 [완전 수복]으로 합쳐짐",
                DescEpiphany = "체력 비율이 가장 낮은 아군이 최대 체력의 25%(올림) 회복하고, 5초 동안 매초 최대 체력의 5%(올림) 회복 (중첩 가능). 회복 지속 시간 동안 그 아군이 받는 피해 50%(올림) 감소 · 상태이상을 받지 않음. " +
                               "뽑을 패에서 [연쇄 수복] 1장을 드로우. [불사 연결] 지속 중에는 뽑을 패에 없으면 버린 패에서 가져옴\n손에 5장이 모이면 강화된 [완전 수복]으로 합쳐짐",
                OnPlay = (b, c) =>
                {
                    bool epi = b.IsEpiphany(c.Def);
                    var target = b.LowestAlly();
                    if (target != null)
                    {
                        b.Heal(target, (int)System.Math.Ceiling(target.MaxHp * (epi ? 0.25 : 0.20))); // 즉시 회복 (강화 25%. 2026-11-20: 50% → 다시 25%, 대신 완전 수복이 강화됨)
                        b.AddHealOverTime(target, c.Def, epi ? 0.05f : 0.03f, 5, reduceDamage: epi, statusImmune: epi);
                    }
                    // 지금 사용한 이 카드는 아직 버린 패에 들어가기 전이라, 버린 패에서 가져오는 건 먼저 쓴 다른 연쇄 수복
                    b.FetchToHand(d => d.Id == ChainId, allowDiscard: b.LinkTimer > 0f); // 2026-11-27: 가져왔을 때 코스트 1 회복 제거
                },
            });

            // 불사 연결: 리더 스킬 (리더가 아니면 0코스트 필살기)
            ch.LeaderCard = new CardDef
            {
                Id = "s_link", Name = "불사 연결", Owner = Iso, Color = CardColor.Green, Cost = 0, Copies = 1, // 2026-11-21: 2 → 0코스트, 12 → 20초
                IsLeaderCard = true,
                Desc = "20초 동안 모든 아군이 받는 회복량 50%(올림) 증가. 이 동안 아군이 전투 불능이 되면 대신 최대 체력의 20%(올림)로 버티고 이소카가 현재 체력의 20%(내림)를 잃음. " +
                       "이 동안 [연쇄 수복]은 뽑을 패에 다음 장이 없으면 버린 패에서 가져옴. " +
                       "뽑을 패 → 버린 패 순서로 [연쇄 수복] 1장을 찾아 손으로 가져옴 (드로우 취급)",
                OnPlay = (b, c) =>
                {
                    b.StartUndyingLink(20f);
                    b.FetchToHand(d => d.Id == ChainId, allowDiscard: true);
                },
            };
            ch.Cards.Add(ch.LeaderCard);
            return ch;
        }

        // ───────────────────────────── 비스티: 연료를 모아 필살기 한 방 · 여정 성장형 ─────────────────────────────
        static CharacterDef Beasty()
        {
            const int need = BattleConfig.HammerFuelNeed;
            var ch = new CharacterDef
            {
                Id = Beast, Name = "비스티", Title = "폐철 접목광 · 필살 일격", BasicCardId = "b_fuel",
                DefaultPickId = "b_hammer", // 리더가 아닐 때 난망질을 들고 시작하지 않으면 공격 수단이 없음
                Quote = "무럭!무럭! 자라라! 우리 공주님! 아빠가 꼭 멋지게 키워서 우리 공주님 필요할때만 휘두를게! 키히히히!",
                Rgb = 0xC46A3A, MaxHp = 220,
                PassiveName = "접목광",
                // 2026-11-20: 막타 금지를 빼고, 적이 쓰러지면 누가 잡았든 [접목] +1 (다른 아군이 적을 먼저 잡아 [접목]이 쌓이지 않던 문제)
                PassiveDesc = "[접목] 1당 모든 아군이 가하는 피해 +1 (타격 1회마다). [접목]은 난망질로 타격한 적 1명당 +1, 여정 동안 유지\n" +
                              "비스티가 살아 있는 동안 적이 쓰러질 때마다 (누가 잡았든) [접목] +1. 아군이 전투 불능이 될 때마다 (비스티 자신 포함) [접목] +1\n" +
                              $"전투가 끝날 때 남은 [연료] {BattleConfig.FuelPerGraftAtEnd}당 [접목] +1 (최대 {BattleConfig.EndGraftMax})", // 2026-11-21: 연료 충전 피해(연료 1당 모든 적에게 1 × 3타)를 뺌
                LeaderCooldown = 0f,
                LeaderConditionDesc = $"재사용 대기시간 없음, [연료] {need} 이상이면 사용 가능",
            };

            // 연료 주입: 기본 카드
            ch.Cards.Add(new CardDef
            {
                Id = "b_fuel", Name = "연료 주입", Owner = Beast, Color = CardColor.Yellow, Cost = 2, Copies = 2,
                Desc = "[연료] +12, 1장 드로우", DescEpiphany = "[연료] +18, 1장 드로우", // 2026-11-20: 2 / 3 → 4 / 6, 11-21: 3배 (12 / 18)
                OnPlay = (b, c) =>
                {
                    b.AddFuel(b.IsEpiphany(c.Def) ? 18 : 12);
                    b.Draw(1);
                },
            });

            // 설상가상: 난망질의 첫 대상(현재 체력이 가장 적은 적)에게 균열 → 타격 피해 약점
            ch.Cards.Add(new CardDef
            {
                Id = "b_crack", Name = "설상가상", Owner = Beast, Color = CardColor.Purple, Cost = 2, Copies = 2,
                Desc = $"현재 체력이 가장 적은 적에게 균열 부여 (5초), [연료] +{BattleConfig.CrackFuelGain}", // 2026-11-20: 연료 2 → 4, 11-21: 3배 (12)
                DescEpiphany = $"모든 적에게 균열 부여 (10초), [연료] +{BattleConfig.CrackFuelGain}",
                OnPlay = (b, c) =>
                {
                    if (b.IsEpiphany(c.Def))
                        foreach (var e in b.AliveEnemies()) b.ApplyStatus(e, Status.Crack, 10f);
                    else
                        b.ApplyStatus(b.LowestHpEnemy(), Status.Crack);
                    b.AddFuel(BattleConfig.CrackFuelGain);
                },
            });

            // 과급유: 남은 코스트를 연료로 바꿈 (카드 코스트 1을 낸 뒤 남은 코스트에서 추가 소모)
            ch.Cards.Add(new CardDef
            {
                Id = "b_boost", Name = "과급유", Owner = Beast, Color = CardColor.Purple, Cost = 1, Copies = 1,
                Desc = "[연료] +3. 코스트를 최대 4까지 가능한 만큼 추가로 소모하고, 소모한 수의 3배만큼 [연료] 추가. " + // 2026-11-21: 연료 3배
                       "추가로 4를 다 소모했으면 뽑을 패 → 버린 패 순서로 [난망질]을 찾아 손으로 가져옴 (드로우 취급)",
                DescEpiphany = "[연료] +6. 코스트를 최대 4까지 가능한 만큼 추가로 소모하고, 소모한 수의 6배만큼 [연료] 추가. " +
                               "추가로 4를 다 소모했으면 뽑을 패 → 버린 패 순서로 [난망질]을 찾아 손으로 가져옴 (드로우 취급)",
                OnPlay = (b, c) =>
                {
                    bool epi = b.IsEpiphany(c.Def);
                    b.AddFuel(epi ? 6 : 3);
                    int burned = b.BurnCost(4); // 2026-11-20: 추가 소모 최대 3 → 4
                    b.AddFuel(burned * (epi ? 6 : 3));
                    // 카드 코스트 1 + 추가 소모 4 = 5코스트를 다 썼으면 난망질을 손으로. 비스티가 리더면 난망질이 덱에 없어서 아무 일도 없음
                    if (burned >= 4) b.FetchToHand(d => d.Id == "b_hammer", allowDiscard: true);
                },
            });

            // 난망질: 리더 스킬 (리더가 아니면 10코스트 필살기). 비스티의 유일한 공격 수단
            ch.LeaderCard = new CardDef
            {
                Id = "b_hammer", Name = "난망질", Owner = Beast, Color = CardColor.Red, Cost = 10, Copies = 1,
                IsLeaderCard = true, DamageType = DamageType.Blunt,
                Desc = $"[연료] {need} 이상일 때만 사용 가능. [연료]와 코스트를 전부 소모하고, (소모한 [연료] + 소모한 코스트 + 10)의 타격 피해로 현재 체력이 가장 적은 적을 ([접목] + 3 + 체력 1로 버티는 적 수)회 타격. " +
                       "대상이 쓰러지면 남은 적 중 체력이 가장 적은 적에게 이어서 타격. 타격한 적 1명당 [접목] +1",
                CanUse = b => b.Fuel >= need,
                UseHint = b => $"연료 {b.Fuel}/{need}",
                OnPlay = (b, c) => // c는 리더 스킬일 때 null
                {
                    // 일반 카드일 때는 카드 코스트 10을 이미 낸 뒤라 남은 코스트만 소모됨
                    int dmg = b.ConsumeAllFuel() + b.BurnAllCost() + 10; // 2026-11-20: 연료 × 3으로 계산 → 2026-11-21: 연료 얻는 양이 3배가 돼서 연료 × 1로 (같은 카드 장수면 피해는 전과 같음)
                    // 체력 1 이하로 버티는 적은 타격 횟수와 상관없이 전부 마무리: 버티는 적 1명당 타격 +1 (2026-11-20, 막타 금지용으로 넣었고 막타 금지를 뺀 뒤에도 유지)
                    // 체력이 가장 적은 적부터 치므로 버티는 적이 먼저 맞고, 남은 타격은 그다음 적으로 이어짐
                    int hits = b.Graft + 3 + b.AliveEnemies().Count(e => e.Hp + e.Shield <= 1);
                    var struck = new HashSet<Unit>();
                    Unit t = null;
                    for (int i = 0; i < hits; i++)
                    {
                        if (t == null || !t.Alive) t = b.LowestHpEnemy();
                        if (t == null) break; // 적이 모두 쓰러지면 남은 타격은 사라짐
                        struck.Add(t);
                        b.DealDamage(t, dmg, DamageType.Blunt, c);
                    }
                    b.AddGraft(struck.Count);
                },
            };
            ch.Cards.Add(ch.LeaderCard);
            return ch;
        }

        // ───────────────────────────── 루시프: 피해 반전 · 버틴 만큼 되갚음 ─────────────────────────────
        static CharacterDef Lucif()
        {
            var ch = new CharacterDef
            {
                Id = Luci, Name = "루시프", Title = "역류 밸브 기사 · 피해 반전", BasicCardId = "l_invert",
                DefaultPickId = "l_equal", // 리더가 아닐 때 등가 역전을 들고 시작하지 않으면 공격 수단이 없음 (비스티와 같은 이유)
                Quote = "너무 틀에 빠진대로만 하면 제미 없잖아? 그.러.니.까? 제미있게 해볼까?",
                Rgb = 0xC850A0, MaxHp = 310, // 2026-11-21: 260 → 310
                PassiveName = "역류 밸브",
                PassiveDesc = "[반전]으로 회복한 양이 최대 체력을 넘치면 넘친 만큼 보호막 (이소카의 과잉 수복과 중첩: 둘 다 있으면 넘친 양만큼 보호막이 한 번 더)",
                LeaderCooldown = 50f, LeaderReducePerAllyRestore = 5f,
                LeaderConditionDesc = "재사용 대기시간 50초, 아군이 회복하거나 보호막을 얻을 때마다 5초 감소",
            };

            // 위상 반전: [반전] 충전. 적의 공격 1회(광역이면 맞은 아군 전부)마다 1 소모 (Battle.DamageAlly)
            ch.Cards.Add(new CardDef
            {
                Id = "l_invert", Name = "위상 반전", Owner = Luci, Color = CardColor.Blue, Cost = 2, Copies = 2,
                Desc = "[반전] +1: 적의 다음 공격 1회에 대해 아군이 받는 피해를 모두 0으로 하고, 맞은 아군은 0이 된 수치만큼 회복 (광역은 맞은 아군 각자). " +
                       "반전으로 회복한 양이 최대 체력을 넘치면 넘친 만큼 보호막 (이소카의 과잉 수복과 중첩). 여러 번 쓰면 중첩",
                DescEpiphany = "[반전] +2: 적의 다음 공격 2회에 대해 아군이 받는 피해를 모두 0으로 하고, 맞은 아군은 0이 된 수치만큼 회복 (광역은 맞은 아군 각자). " +
                               "반전으로 회복한 양이 최대 체력을 넘치면 넘친 만큼 보호막 (이소카의 과잉 수복과 중첩). 여러 번 쓰면 중첩",
                OnPlay = (b, c) => b.AddInversion(b.IsEpiphany(c.Def) ? 2 : 1),
            });

            // 결손 환산: 잃은 체력만큼 보호막. 체력이 75% 이상이라 잃은 체력이 적은 아군은 현재 체력 비례로 더 받음
            ch.Cards.Add(new CardDef
            {
                Id = "l_deficit", Name = "결손 환산", Owner = Luci, Color = CardColor.Blue, Cost = 2, Copies = 1,
                Desc = "모든 아군이 (최대 체력 − 현재 체력)만큼 보호막. 그 아군의 체력이 최대 체력의 75%(내림) 이상이면 추가로 현재 체력의 25%(올림)만큼 보호막",
                DescEpiphany = "모든 아군이 (최대 체력 − 현재 체력)과 그 수의 20%(올림)를 더한 만큼 보호막. 그 아군의 체력이 최대 체력의 75%(내림) 이상이면 추가로 현재 체력의 30%(올림)만큼 보호막",
                OnPlay = (b, c) =>
                {
                    bool epi = b.IsEpiphany(c.Def);
                    foreach (var a in b.AliveAllies())
                    {
                        int amount = DeficitShield(a, epi);
                        if (amount > 0) b.AddShield(a, amount);
                    }
                },
            });

            // 정적 변심: 행동 게이지 뒤집기. 게이지가 낮은 적에게 쓰면 오히려 공격이 빨라지는 양날 카드
            ch.Cards.Add(new CardDef
            {
                Id = "l_static", Name = "정적 변심", Owner = Luci, Color = CardColor.Purple, Cost = 1, Copies = 1,
                Desc = "행동 게이지가 가장 높은 적의 행동 게이지를 뒤집음 (90% → 10%, 20% → 80%). 그 적에게 동결 부여 (5초)",
                DescEpiphany = "행동 게이지가 가장 높은 적의 행동 게이지를 뒤집음 (90% → 10%, 20% → 80%). 그 적에게 동결 부여 (10초), 1장 드로우",
                OnPlay = (b, c) =>
                {
                    bool epi = b.IsEpiphany(c.Def);
                    var t = b.HighestGaugeEnemy();
                    if (t != null)
                    {
                        b.FlipGauge(t);
                        b.ApplyStatus(t, Status.Freeze, epi ? 10f : BattleConfig.StatusDuration);
                    }
                    if (epi) b.Draw(1);
                },
            });

            // 등가 역전: 리더 스킬 (리더가 아니면 5코스트 필살기). 루시프의 유일한 공격 수단. 참격이라 정적 변심의 동결이 약점
            ch.LeaderCard = new CardDef
            {
                Id = "l_equal", Name = "등가 역전", Owner = Luci, Color = CardColor.Red, Cost = 5, Copies = 1,
                IsLeaderCard = true, DamageType = DamageType.Slash, FixedDamage = true,
                // 2026-11-21: "사용 후 모든 아군의 보호막 전부 소모"를 뺌 (보호막이 그대로 남음). 2026-11-29: 고정 피해 추가
                Desc = "대상에게 (모든 아군의 현재 체력 + 보호막 합계)만큼 참격 피해. [고정 피해] 적의 받는 피해 감소를 무시",
                OnPlay = (b, c) => // c는 리더 스킬일 때 null → 고정 피해를 직접 넘김
                {
                    int dmg = b.AliveAllies().Sum(a => a.Hp + a.Shield);
                    b.DealDamage(b.CurrentTarget(), dmg, DamageType.Slash, c, fixedDamage: true);
                },
            };
            ch.Cards.Add(ch.LeaderCard);
            return ch;
        }

        // ───────────────────────────── 스필디: 아군 전체 지속 효과 · 기간 갱신 (2026-11-24) ─────────────────────────────
        /// <summary>스필디 카드 3종의 지속시간</summary>
        public static float SpildiBuffSeconds = 15f;
        /// <summary>패시브 기간 갱신: 가장 오래 남은 지속 효과의 남은 시간에 더하는 초</summary>
        public static float RenewBonusSeconds = 3f;
        /// <summary>스필디 카드 3종이 뽑는 장수</summary>
        public static int SpildiCardDraw = 0; // 2026-11-26: 1 → 0 (드로우 제거, B안)
        /// <summary>잔향 산란 · 임계 가압만 따로 (-1이면 SpildiCardDraw와 같음) · 두 카드의 코스트</summary>
        public static int SpildiSkillDraw = -1, SpildiSkillCost = 0;
        /// <summary>2026-11-27: 강화된 카드 3종이 뽑는 장수 · 효과 확장을 필살기로 쓰면 뽑는 장수 (리더 스킬로 쓸 때는 없음)</summary>
        public static int SpildiEpiDraw = 1, SpildiUltDraw = 1;
        static int SpildiDraw(Battle b, CardDef d, bool skill) => b.IsEpiphany(d) ? SpildiEpiDraw : skill && SpildiSkillDraw >= 0 ? SpildiSkillDraw : SpildiCardDraw;
        /// <summary>효과 확장 (리더 스킬) 대기시간과 지속 효과 1개당 단축</summary>
        public static float SpildiLeaderCooldown = 40f, SpildiLeaderReduce = 5f;
        // 수치 (강화 전 / 강화 후). 밸런스 시뮬레이션에서 바꿔 보려고 상수 대신 static (게임 중에는 바꾸지 않음)
        public static float InnerCut = 0.4f, InnerCutEpi = 0.5f;         // 내실 강화 자연 드로우 대기시간 감소
        public static float InnerRegen = 0.75f, InnerRegenEpi = 1f;      // 내실 강화 자연 코스트 회복 증가분 (×1.75 / ×2)
        public static float EchoPct = 0.3f, EchoPctEpi = 0.5f;           // 잔향 산란 추가 발동 비율
        public static float CriticalPct = 3f, CriticalPctEpi = 5f;       // 임계 가압 코스트 1당 피해 %

        static CharacterDef Spildi()
        {
            var ch = new CharacterDef
            {
                Id = Spil, Name = "스필디", Title = "계약 집행관 · 지속 연장", BasicCardId = "p_inner",
                Quote = "계약을 체결하시죠. 한 가지 주의 사항은, 필요시에 따라 계약 기간은 연장될 수 있다는 겁니다.",
                Rgb = 0x5B86E5, MaxHp = 200,
                PassiveName = "기간 갱신",
                PassiveDesc = "스필디의 카드나 리더 스킬을 사용하면, 아군 모두에게 걸린 지속 효과 중 가장 오래 남은 효과의 남은 시간 + 3초로 " +
                              "아군 모두에게 걸린 지속 효과의 남은 시간을 전부 갱신\n" +
                              "(대상: 오버클럭 · 기관 최신화 · 방호 강화 · 불사 연결 · 완전 수복의 지속 회복 · 내실 강화 · 잔향 산란 · 임계 가압)",
                LeaderCooldown = SpildiLeaderCooldown, LeaderReducePerPartyBuff = SpildiLeaderReduce,
                LeaderConditionDesc = "재사용 대기시간 40초, 아군 모두에게 걸리는 지속 효과를 얻거나 지속 시간이 갱신될 때마다 5초 감소 (효과 1개당)",
            };

            // 내실 강화: 기본 카드. 자연 드로우 · 자연 코스트 회복 가속 (로제타 패시브와 함께 쓰는 카드)
            ch.Cards.Add(new CardDef
            {
                Id = "p_inner", Name = "내실 강화", Owner = Spil, Color = CardColor.Purple, Cost = 0, Copies = 1,
                Desc = "15초 동안 자연 드로우 대기시간 -40% (다른 자연 드로우 속도 증가와 더함), 자연 코스트 회복 속도 ×1.75 (곱함)",
                DescEpiphany = "15초 동안 자연 드로우 대기시간 -50% (다른 자연 드로우 속도 증가와 더함), 자연 코스트 회복 속도 ×2 (곱함). 1장 드로우",
                OnPlay = (b, c) => { b.StartSpildiBuff(PartyBuff.Inner, SpildiBuffSeconds, b.IsEpiphany(c.Def)); b.DrawIfAny(SpildiDraw(b, c.Def, false)); },
            });

            // 잔향 산란: 아군 카드의 피해 · 회복 · 보호막이 한 번 더 (Battle.Echo)
            ch.Cards.Add(new CardDef
            {
                Id = "p_echo", Name = "잔향 산란", Owner = Spil, Color = CardColor.Purple, Cost = SpildiSkillCost, Copies = 1,
                Desc = "15초 동안 아군 카드(리더 스킬 포함)의 피해 · 회복 · 보호막이 그 수치의 30%(올림)로 한 번 더 발동\n" +
                       "[효과 확장]을 받으면 수치 2배에 한 번 더 발동 (60%로 2번)",
                DescEpiphany = "15초 동안 아군 카드(리더 스킬 포함)의 피해 · 회복 · 보호막이 그 수치의 50%(올림)로 한 번 더 발동\n" +
                               "[효과 확장]을 받으면 수치 2배에 한 번 더 발동 (100%로 2번). 1장 드로우",
                OnPlay = (b, c) => { b.StartSpildiBuff(PartyBuff.Echo, SpildiBuffSeconds, b.IsEpiphany(c.Def)); b.DrawIfAny(SpildiDraw(b, c.Def, true)); },
            });

            // 임계 가압: 보유 코스트만큼 아군 피해 증가 + 과압 감속 무시 (고압덱)
            ch.Cards.Add(new CardDef
            {
                Id = "p_critical", Name = "임계 가압", Owner = Spil, Color = CardColor.Purple, Cost = SpildiSkillCost, Copies = 1,
                Desc = "15초 동안 모든 아군이 가하는 피해 + (보유 코스트 × 3)%(올림). 이 동안 코스트가 15 이상이어도 자연 코스트 회복이 느려지지 않음 (코스트 15를 넘길 수 있는 건 나유시우스가 있을 때만)",
                DescEpiphany = "15초 동안 모든 아군이 가하는 피해 + (보유 코스트 × 5)%(올림). 이 동안 코스트가 15 이상이어도 자연 코스트 회복이 느려지지 않음 (코스트 15를 넘길 수 있는 건 나유시우스가 있을 때만). 1장 드로우",
                OnPlay = (b, c) => { b.StartSpildiBuff(PartyBuff.Critical, SpildiBuffSeconds, b.IsEpiphany(c.Def)); b.DrawIfAny(SpildiDraw(b, c.Def, true)); },
            });

            // 효과 확장: 리더 스킬 (리더가 아니면 0코스트 필살기)
            ch.LeaderCard = new CardDef
            {
                Id = "p_extend", Name = "효과 확장", Owner = Spil, Color = CardColor.Purple, Cost = 0, Copies = 1,
                IsLeaderCard = true,
                Desc = "지금 아군 모두에게 걸려 있는 지속 효과의 이로운 효과를 전부 2배로 (그 효과가 끝날 때까지). " +
                       "예) 오버클럭 코스트 -2 · 불사 연결 받는 회복 +100%, 버틸 때 최대 체력 40% · 완전 수복 지속 회복 2배 · " +
                       "내실 강화 대기시간 감소 · 코스트 회복 증가분 2배 · 잔향 산란 수치 2배에 한 번 더 · 임계 가압 코스트 1당 피해 2배 · " +
                       "기관 최신화 코스트 회복 2배 · 방호 강화 보호막 2배\n" +
                       "필살기로 사용하면 1장 드로우 (리더 스킬로 쓸 때는 드로우 없음)",
                OnPlay = (b, c) => { b.AmplifyPartyBuffs(); if (c != null) b.DrawIfAny(SpildiUltDraw); }, // c == null이면 리더 스킬
            };
            ch.Cards.Add(ch.LeaderCard);
            return ch;
        }

        /// <summary>결손 환산이 그 아군에게 줄 보호막 (마리엔 치유증폭 · 리사이클 보너스 전). 오토 판단에도 씀</summary>
        public static int DeficitShield(Unit a, bool epi)
        {
            int missing = a.MaxHp - a.Hp;
            int amount = epi ? missing + (int)System.Math.Ceiling(missing * 0.2) : missing;
            if (a.Hp >= (int)System.Math.Floor(a.MaxHp * 0.75)) amount += (int)System.Math.Ceiling(a.Hp * (epi ? 0.30 : 0.25));
            return amount;
        }
    }
}
