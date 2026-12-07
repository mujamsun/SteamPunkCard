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

        /// <summary>캐릭터 선택 화면에 나오는 순서</summary>
        public static readonly string[] AllCharacterIds = { Nayu, Rose, Mari, Cast, Cols, Iso, Beast };

        /// <summary>기본덱 구성 (처음 시작하는 사람용): 콜스틴(드로우 · 짤딜) · 마리엔(회복) · 로제타(코스트) · 카스틸(메인 딜)</summary>
        public static readonly string[] DefaultPartyIds = { Cols, Mari, Rose, Cast };
        /// <summary>기본덱 리더</summary>
        public const string DefaultLeaderId = Cols;
        /// <summary>기본덱의 시작 카드 (전투원마다 기본 카드 외 1장). 여기 없는 전투원은 첫 후보:
        /// 콜스틴 전파 증폭 · 마리엔 방열 커튼 · 로제타 압력 조절. 카스틸은 증기 압축 대신 바로 피해를 주는 감전탄
        /// (증기 압축은 대구경 증기포가 덱에 있어야 값을 함. 2026-11-20 시뮬레이션에서 보스전이 더 빨랐음)</summary>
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
                case Cols: return Colstin();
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
                default: return null; // 주황(트리플)을 뽑으면 파생 카드가 생기지 않음
            }
        }

        /// <summary>트리플의 재료: 나유시우스의 색별 파생 카드 5종 (같은 카드 3장이 손에 모이면 합쳐짐)</summary>
        public static bool IsTripleMaterial(CardDef def) => TripleMaterialIds.Contains(def.Id);

        static readonly HashSet<string> TripleMaterialIds = new HashSet<string> { "d_deal", "d_press", "d_revi", "d_redraw", "d_trick" };

        public const string TripleId = "d_triple";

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
                Rgb = 0x6C5BD9, MaxHp = 200,
                PassiveName = "트리플 리사이클 부스터",
                PassiveDesc = "리사이클(뽑을 카드가 없어 버린 패를 섞어 덱으로 돌려놓기) 3회마다 모든 전투원의 주는 피해 · 받는 회복량 · 받는 보호막량 +1 (이번 여정 동안 영구)\n" +
                              "카드를 1장 뽑을 때마다 (자연 드로우 포함) 모든 적에게 피해 5", // 2026-11-20 추가
                LeaderCooldown = 50f, LeaderReducePerDraw = 5f,
                LeaderConditionDesc = "재사용 대기시간 50초, 능력 드로우 1장마다 5초 감소",
            };

            ch.Cards.Add(new CardDef
            {
                Id = "n_draw", Name = "드로우", Owner = Nayu, Color = CardColor.Yellow, Cost = 0, Copies = 2,
                // 2026-11-20: 뽑은 카드 색마다 파생 카드 생성 추가
                Desc = "코스트 1 회복, 1장 드로우. 뽑은 카드 색마다 파생 카드 1장 생성",
                DescEpiphany = "코스트 2 회복, 2장 드로우. 뽑은 카드 색마다 파생 카드 1장 생성",
                OnPlay = (b, c) => { bool epi = b.IsEpiphany(c.Def); b.GainCost(epi ? 2 : 1); b.GenerateByColors(b.Draw(epi ? 2 : 1)); },
            });

            ch.Cards.Add(new CardDef
            {
                // 2026-11-20: 강화 효과(코스트 1 회복 · 파생 카드 생성)를 기본 효과로 내리고, 강화하면 이 카드의 코스트가 0
                Id = "n_joker", Name = "조커", Owner = Nayu, Color = CardColor.Yellow, Cost = 1, CostEpiphany = 0, Copies = 2,
                Desc = "코스트 1 회복, 뽑을 패 또는 버린 패에서 1장을 골라 가져오고 (드로우 취급), 그 카드 색의 파생 카드 1장 생성",
                DescEpiphany = "이 카드의 코스트가 0이 됨. 코스트 1 회복, 뽑을 패 또는 버린 패에서 1장을 골라 가져오고 (드로우 취급), 그 카드 색의 파생 카드 1장 생성",
                OnPlay = (b, c) =>
                {
                    b.GainCost(1);
                    b.RequestJoker(b.IsEpiphany(c.Def)); // 파생 카드는 강화와 상관없이 ResolveJoker에서 생성
                },
            });

            ch.Cards.Add(new CardDef
            {
                Id = "n_shuffle", Name = "셔플", Owner = Nayu, Color = CardColor.Yellow, Cost = 2, Copies = 1,
                // 2026-11-20: 모든 드로우에 뽑은 카드 색마다 파생 카드 생성 추가
                Desc = "손패를 전부 버리고 그 장수만큼 드로우, 같은 수만큼 코스트 회복\n버려지거나 덱으로 돌아갈 때: 2장 드로우, 코스트 5\n손에 있는 동안: 손패 한도 +3\n이 카드로 뽑은 카드 색마다 파생 카드 1장 생성",
                DescEpiphany = "손패를 전부 버리고 그 장수 +1만큼 드로우, 같은 수만큼 코스트 회복\n버려지거나 덱으로 돌아갈 때: 3장 드로우, 코스트 7\n손에 있는 동안: 손패 한도 +4\n이 카드로 뽑은 카드 색마다 파생 카드 1장 생성",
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
                Desc = "손패를 왼쪽부터 덱 맨 위에 넣고 3장 드로우, 코스트 3 회복. 뽑은 카드 색마다 파생 카드 1장 생성",
                OnPlay = (b, c) => b.Reshuffle(c == null),
            };
            ch.Cards.Add(ch.LeaderCard);
            return ch;
        }

        static void ShuffleLeaveHand(Battle b, CardInstance c)
        {
            bool epi = b.IsEpiphany(c.Def);
            b.GenerateByColors(b.Draw(epi ? 3 : 2));
            b.GainCost(epi ? 7 : 5);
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
                        e.Gauge = System.Math.Max(0f, e.Gauge - e.GaugeMax * 0.15f);
                    }
                    b.Draw(1);
                    b.GainCost(1);
                },
            });

            // 트리플: 같은 파생 카드 3장이 손에 모이면 합쳐져서 생김 (Battle.TryFuseTriple). 다른 파생 카드처럼 쓰면 소멸, 버려지거나 덱으로 돌아가면 덱 순환에 남음
            Add(new CardDef
            {
                Id = TripleId, Name = "트리플", Color = CardColor.Orange,
                Desc = "같은 파생 카드 3장이 손에 모이면 합쳐져서 생김. 모든 적에게 피해 231, 모든 아군 보호막 231 · 체력 231 회복, " +
                       "모든 적에게 감전·동결·부식·균열 부여 (15초), 모든 적의 행동 게이지를 최대치의 45%만큼 줄임, 코스트 6 회복",
                OnPlay = (b, c) =>
                {
                    foreach (var e in b.AliveEnemies().ToList()) b.DealDamage(e, 231, DamageType.None, c);
                    foreach (var a in b.AliveAllies()) b.AddShield(a, 231);
                    foreach (var a in b.AliveAllies()) b.Heal(a, 231);
                    foreach (var e in b.AliveEnemies())
                    {
                        foreach (Status s in new[] { Status.Shock, Status.Freeze, Status.Corrode, Status.Crack })
                            b.ApplyStatus(e, s, 15f);
                        e.Gauge = System.Math.Max(0f, e.Gauge - e.GaugeMax * 0.45f);
                    }
                    b.GainCost(6);
                },
            });
        }

        // ───────────────────────────── 로제타: 코스트 서포터 ─────────────────────────────
        static CharacterDef Rosetta()
        {
            var ch = new CharacterDef
            {
                Id = Rose, Name = "로제타", Title = "증기압 조율사 · 코스트 서포터", BasicCardId = "r_valve",
                Quote = "압력은 낮추고, 효율은 올리고. 계산은 끝났어요.",
                Rgb = 0xE0A030, MaxHp = 190,
                PassiveName = "증기 저장 탱크", PassiveDesc = "자연 드로우 속도와 자연 코스트 회복 속도 +30%",
                LeaderCooldown = 30f, LeaderReducePerCardPlayed = 5f,
                LeaderConditionDesc = "재사용 대기시간 30초, 카드를 1장 사용할 때마다 5초 감소",
            };
            ch.Derivatives.Add(EngineCard);

            // 압력 조절: 1장 뽑고 그 카드를 공짜로. 강화되면 이 카드 자신도 0코스트
            ch.Cards.Add(new CardDef
            {
                Id = "r_tune", Name = "압력 조절", Owner = Rose, Color = CardColor.Yellow, Cost = 1, CostEpiphany = 0, Copies = 2,
                Desc = "1장 드로우. 그 카드의 코스트가 0이 됨 (손에 있는 동안). 이미 코스트가 0인 카드를 뽑았으면 대신 코스트 1 회복",
                DescEpiphany = "이 카드의 코스트가 0이 됨. 1장 드로우. 그 카드의 코스트가 0이 됨 (손에 있는 동안). 이미 코스트가 0인 카드를 뽑았으면 대신 코스트 1 회복",
                OnPlay = (b, c) =>
                {
                    foreach (var drawn in b.Draw(1)) b.MakeFreeOrRefund(drawn);
                },
            });
            ch.Cards.Add(new CardDef
            {
                Id = "r_valve", Name = "밸브 개방", Owner = Rose, Color = CardColor.Yellow, Cost = 1, CostEpiphany = 0, Copies = 2,
                // 초강화는 코스트 절감만 고를 수 있음. 강화되면 이미 0코스트라, 코스트 절감은 "사용 시 코스트 1 회복"으로 바뀜
                ForcedDivine = DivineKind.CostCut,
                Desc = "코스트 3 회복, 1장 드로우", DescEpiphany = "이 카드의 코스트가 0이 됨. 코스트 4 회복, 1장 드로우",
                OnPlay = (b, c) => { b.GainCost(b.IsEpiphany(c.Def) ? 4 : 3); b.Draw(1); },
            });

            // 기관 최신화: 파생 카드 [최신 기관]을 뽑을 패에 섞어 넣음
            ch.Cards.Add(new CardDef
            {
                Id = "r_update", Name = "기관 최신화", Owner = Rose, Color = CardColor.Yellow, Cost = 0, Copies = 1,
                Desc = "파생 카드 [최신 기관] 3장을 뽑을 패에 넣음, 1장 드로우",
                DescEpiphany = "파생 카드 [최신 기관] 3장을 뽑을 패에 넣고, 추가로 1장을 손에 넣음, 1장 드로우",
                OnPlay = (b, c) =>
                {
                    b.AddToDeck(EngineCard, 3);
                    if (b.IsEpiphany(c.Def)) b.Generate(EngineCard);
                    b.Draw(1); // 최신 기관을 넣은 뒤에 뽑으므로 방금 넣은 최신 기관이 나올 수도 있음
                },
            });

            ch.LeaderCard = new CardDef
            {
                Id = "r_overclock", Name = "오버클럭 증기관", Owner = Rose, Color = CardColor.Purple, Cost = 0, Copies = 1,
                IsLeaderCard = true,
                Desc = "15초 동안 모든 카드 코스트 -1, 1장 드로우",
                OnPlay = (b, c) => { b.StartOverclock(15f); b.Draw(1); },
            };
            ch.Cards.Add(ch.LeaderCard);
            return ch;
        }

        static CardDef engineCard;

        /// <summary>로제타의 파생 카드 [최신 기관] (기관 최신화가 만듦)</summary>
        public static CardDef EngineCard => engineCard ?? (engineCard = new CardDef
        {
            Id = "d_engine", Name = "최신 기관", Owner = Rose, Color = CardColor.Yellow, Cost = 0,
            IsDerivative = true, ExhaustOnPlay = true,
            Desc = "1장 드로우, 코스트 2 회복",
            OnPlay = (b, c) => { b.Draw(1); b.GainCost(2); },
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
        static CharacterDef Marien()
        {
            var ch = new CharacterDef
            {
                Id = Mari, Name = "마리엔", Title = "야전 의무관 · 구급 캡슐", BasicCardId = "m_aid",
                Quote = "준비는 해도 해도 모자란 법이에요.",
                Rgb = 0x3FBF7F, MaxHp = 210,
                PassiveName = "증기식 치유증폭",
                PassiveDesc = "모든 아군이 받는 모든 회복량 25%(올림) 증가",
                LeaderCooldown = 30f, LeaderReducePerDerivativeExhaust = 3f,
                LeaderConditionDesc = "재사용 대기시간 30초, 파생 카드가 소멸할 때마다 3초 감소 (구급 캡슐 발동 포함)",
            };
            ch.Derivatives.Add(CapsuleCard);

            ch.Cards.Add(new CardDef
            {
                Id = "m_aid", Name = "응급 준비", Owner = Mari, Color = CardColor.Green, Cost = 1, Copies = 2,
                Desc = "파생 카드 [구급 캡슐] 2장을 뽑을 패에 넣음, 1장 드로우",
                DescEpiphany = "파생 카드 [구급 캡슐] 4장을 뽑을 패에 넣음, 1장 드로우",
                OnPlay = (b, c) =>
                {
                    b.AddToDeck(CapsuleCard, b.IsEpiphany(c.Def) ? 4 : 2);
                    b.Draw(1); // 캡슐을 넣은 뒤에 뽑으므로 방금 넣은 캡슐이 바로 터질 수 있음
                },
            });
            ch.Cards.Add(new CardDef
            {
                Id = "m_curtain", Name = "방열 커튼", Owner = Mari, Color = CardColor.Blue, Cost = 2, Copies = 2,
                Desc = "모든 아군 보호막 20. [구급 캡슐] 1장을 뽑을 패 맨 위에 넣음",
                DescEpiphany = "모든 아군 보호막 30. [구급 캡슐] 2장을 뽑을 패 맨 위에 넣음",
                OnPlay = (b, c) =>
                {
                    bool epi = b.IsEpiphany(c.Def);
                    foreach (var a in b.AliveAllies()) b.AddShield(a, epi ? 30 : 20);
                    b.AddToDeckTop(CapsuleCard, epi ? 2 : 1);
                },
            });
            ch.Cards.Add(new CardDef
            {
                Id = "m_guard", Name = "방호 강화", Owner = Mari, Color = CardColor.Purple, Cost = 1, Copies = 1,
                Desc = "다음 파생 카드 5장이 소멸할 때까지, 파생 카드가 소멸할 때마다 모든 아군 보호막 15. 지속 중에 다시 쓰면 남은 횟수 +5",
                DescEpiphany = "다음 파생 카드 7장이 소멸할 때까지, 파생 카드가 소멸할 때마다 모든 아군 보호막 20. 지속 중에 다시 쓰면 남은 횟수 +7",
                OnPlay = (b, c) =>
                {
                    bool epi = b.IsEpiphany(c.Def);
                    b.AddGuardCharges(epi ? 7 : 5, epi ? 20 : 15);
                },
            });
            ch.LeaderCard = new CardDef
            {
                Id = "m_kit", Name = "긴급 의료보급", Owner = Mari, Color = CardColor.Green, Cost = 2, Copies = 1,
                IsLeaderCard = true,
                Desc = "뽑을 패의 [구급 캡슐]을 전부 손으로 가져옴 (드로우 취급이라 모두 바로 발동). 가져올 캡슐이 없으면 대신 모든 아군 30 회복 · 보호막 15",
                OnPlay = (b, c) =>
                {
                    if (b.FetchAllFromDeck(d => d.Id == CapsuleId) > 0) return;
                    foreach (var a in b.AliveAllies()) { b.Heal(a, 30); b.AddShield(a, 15); }
                },
            };
            ch.Cards.Add(ch.LeaderCard);
            return ch;
        }

        const string CapsuleId = "d_capsule";
        static CardDef capsuleCard;

        /// <summary>마리엔의 파생 카드 [구급 캡슐]: 손에 들어오지 않고 뽑히는 순간 발동 → 소멸 → 1장 드로우</summary>
        public static CardDef CapsuleCard => capsuleCard ?? (capsuleCard = new CardDef
        {
            Id = CapsuleId, Name = "구급 캡슐", Owner = Mari, Color = CardColor.Green, Cost = 0,
            IsDerivative = true, ExhaustOnPlay = true,
            Desc = "뽑히면 손에 들어오지 않고 바로 발동: 체력 비율이 가장 낮은 아군 25 회복 (모두 체력이 가득이면 대신 보호막이 가장 적은 아군 보호막 10). 소멸하고 1장 드로우",
            OnDrawn = (b, c) =>
            {
                var hurt = b.AliveAllies().Where(a => a.Hp < a.MaxHp).OrderBy(a => a.HpRatio).FirstOrDefault();
                if (hurt != null) b.Heal(hurt, 25);
                else b.AddShield(b.AliveAllies().OrderBy(a => a.Shield).FirstOrDefault(), 10);
            },
        });

        // ───────────────────────────── 카스틸: 강화 중첩 메인 딜러 ─────────────────────────────
        static CharacterDef Castil()
        {
            var ch = new CharacterDef
            {
                Id = Cast, Name = "카스틸", Title = "중포병 · 메인 딜러", BasicCardId = "c_load",
                Quote = "압력 충전 완료. 귀 막아.",
                Rgb = 0xD8454A, MaxHp = 230,
                PassiveName = "포신 예열",
                PassiveDesc = "[과충전] 5 이상이면 카스틸 카드의 피해 +20%",
                LeaderCooldown = 60f, LeaderReducePerOvercharge = 5f,
                LeaderConditionDesc = "재사용 대기시간 60초, [과충전]이 1 쌓일 때마다 5초 감소",
            };
            ch.Cards.Add(new CardDef
            {
                Id = "c_load", Name = "장전 사격", Owner = Cast, Color = CardColor.Red, Cost = 1, Copies = 2,
                DamageType = DamageType.Pierce,
                Desc = "대상에게 관통 피해 30, [과충전] +1", DescEpiphany = "대상에게 관통 피해 30, [과충전] +2",
                OnPlay = (b, c) =>
                {
                    b.DealDamage(b.CurrentTarget(), 30, DamageType.Pierce, c);
                    b.AddOvercharge(b.IsEpiphany(c.Def) ? 2 : 1);
                },
            });
            ch.Cards.Add(new CardDef
            {
                Id = "c_compress", Name = "증기 압축", Owner = Cast, Color = CardColor.Purple, Cost = 2, Copies = 2,
                Desc = "[과충전] +3", DescEpiphany = "[과충전] +4, 1장 드로우",
                OnPlay = (b, c) =>
                {
                    bool epi = b.IsEpiphany(c.Def);
                    b.AddOvercharge(epi ? 4 : 3);
                    if (epi) b.Draw(1);
                },
            });
            // 감전탄: 체력이 가장 적은 적에게 피해를 주고 나서 감전 → 이어지는 관통 피해(장전 사격, 콜스틴 방전 회로)가 약점
            ch.Cards.Add(new CardDef
            {
                Id = "c_shock", Name = "감전탄", Owner = Cast, Color = CardColor.Red, Cost = 2, Copies = 1,
                DamageType = DamageType.Pierce,
                Desc = "현재 체력이 가장 적은 적에게 관통 피해 60, 감전 부여 (5초), [과충전] +2",
                DescEpiphany = "현재 체력이 가장 적은 적에게 관통 피해 75, 감전 부여 (10초), [과충전] +3",
                OnPlay = (b, c) =>
                {
                    bool epi = b.IsEpiphany(c.Def);
                    var t = b.LowestHpEnemy();
                    b.DealDamage(t, epi ? 75 : 60, DamageType.Pierce, c);
                    b.ApplyStatus(t, Status.Shock, epi ? 10f : BattleConfig.StatusDuration);
                    b.AddOvercharge(epi ? 3 : 2);
                },
            });
            ch.LeaderCard = new CardDef
            {
                Id = "c_cannon", Name = "대구경 증기포", Owner = Cast, Color = CardColor.Red, Cost = 9, Copies = 1,
                IsLeaderCard = true, DamageType = DamageType.Burn,
                Desc = "모든 적에게 소각 피해 100. [과충전] 1당 피해 +35%, 사용 후 [과충전] 전부 소모",
                OnPlay = (b, c) =>
                {
                    int dmg = (int)System.Math.Round(100 * (1f + 0.35f * b.Overcharge));
                    foreach (var e in b.AliveEnemies()) b.DealDamage(e, dmg, DamageType.Burn, c);
                    b.ConsumeOvercharge();
                },
            };
            ch.Cards.Add(ch.LeaderCard);
            return ch;
        }

        // ───────────────────────────── 콜스틴: 드로우 · 짤딜 · 남는 코스트를 효과로 ─────────────────────────────
        static CharacterDef Colstin()
        {
            var ch = new CharacterDef
            {
                Id = Cols, Name = "콜스틴", Title = "무전 통신병 · 방전 회로", BasicCardId = "k_signal",
                Quote = "하나만 하라고? 묻고 더블로 가!",
                Rgb = 0xA6D93A, MaxHp = 200,
                PassiveName = "방전 회로",
                // 전투 중 도감 칸(폭 약 440)에 다 들어가게 짧게. 자세한 규칙은 Docs/Characters/Colstin.md
                PassiveDesc = "카드를 1장 뽑을 때마다 무작위 적에게 관통 피해 3 (자연 드로우 포함).\n" +
                              "콜스틴의 카드 · 리더 스킬로 뽑은 카드는 색마다 추가 효과 (1장당 코스트 1, 코스트가 없으면 무료):\n" +
                              "빨강: 무작위 적에게 관통 피해 20\n" +
                              "파랑: 모든 아군 보호막 50\n" +
                              "초록: 체력 비율이 가장 낮은 아군 50 회복\n" +
                              "노랑: 코스트 2 회복 (한 번에 여러 장 뽑을 때 이 코스트는 다른 카드의 색 효과에 쓰이지 않음)\n" +
                              "보라: 모든 적에게 아직 걸리지 않은 상태이상 중 무작위 1개 (5초). 모두 걸려 있으면 지속시간 갱신",
                LeaderCooldown = 30f, LeaderReducePerDraw = 5f,
                LeaderConditionDesc = "재사용 대기시간 30초, 능력 드로우 1장마다 5초 감소",
            };

            ch.Cards.Add(new CardDef
            {
                Id = "k_signal", Name = "신호 교신", Owner = Cols, Color = CardColor.Yellow, Cost = 0, Copies = 2, // 2026-11-20: 1 → 0코스트
                Desc = "1장 드로우", DescEpiphany = "2장 드로우", // 2026-11-20: 2 / 3장 → 1 / 2장
                OnPlay = (b, c) => b.Draw(b.IsEpiphany(c.Def) ? 2 : 1),
            });
            ch.Cards.Add(new CardDef
            {
                Id = "k_amp", Name = "전파 증폭", Owner = Cols, Color = CardColor.Purple, Cost = 0, Copies = 2, // 2026-11-20: 1 → 0코스트
                // 늘어난 드로우는 그 카드의 효과로 취급. 여러 번 쓰면 더해짐
                // 나유시우스 카드는 뽑은 카드 색마다 파생 카드를 만들어서, 늘어난 드로우만큼 파생 카드도 늘어남:
                // 드로우 · 셔플 · 리셔플은 1장 더 뽑고 그 색의 파생 카드도 1장 더, 조커는 1장 더 가져오고 가져온 카드마다 파생 카드 1장 (2026-11-20 나유시우스 개편)
                // 증폭은 그 카드의 첫 드로우에만 붙음: 리셔플에 건 증폭은 리셔플의 3장 드로우가 가져가서, 셔플이 덱으로 돌아갈 때의 드로우는 늘지 않음
                Desc = "다음에 쓰는 노랑 카드(리더 스킬 포함)의 드로우 +1. 드로우가 없는 카드면 1장 드로우를 붙임",
                DescEpiphany = "다음에 쓰는 노랑 카드(리더 스킬 포함)의 드로우 +2. 드로우가 없는 카드면 2장 드로우를 붙임",
                OnPlay = (b, c) => b.AddAmp(b.IsEpiphany(c.Def) ? 2 : 1),
            });
            ch.Cards.Add(new CardDef
            {
                Id = "k_order", Name = "대량 발주", Owner = Cols, Color = CardColor.Yellow, Cost = 5, Copies = 1,
                DiscountOnCostSpent = true,
                // 2026-11-20: 3 / 5장 → 2 / 3장
                Desc = "2장 드로우\n손에 있는 동안: 아군이 코스트를 쓸 때마다 이 카드의 코스트 -1",
                DescEpiphany = "3장 드로우\n손에 있는 동안: 아군이 코스트를 쓸 때마다 이 카드의 코스트 -1",
                OnPlay = (b, c) => b.Draw(b.IsEpiphany(c.Def) ? 3 : 2),
            });
            ch.LeaderCard = new CardDef
            {
                Id = "k_bypass", Name = "우회 통신", Owner = Cols, Color = CardColor.Yellow, Cost = 0, Copies = 1, // 2026-11-20: 1 → 0코스트
                IsLeaderCard = true,
                Desc = "코스트를 0으로 만들고 2장 드로우한 뒤, 코스트를 원래 값 + 2로 되돌림 (방전 회로의 색 효과가 코스트 없이 발동)",
                OnPlay = (b, c) => b.DrawOffTheBooks(2, bonus: 2), // 2026-11-20: 4장 → 2장, 되돌릴 때 +2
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
            Desc = "연쇄 수복 5장이 손에 모이면 합쳐져서 생김. 모든 아군이 최대 체력의 35%(올림) 회복하고, 5초 동안 매초 최대 체력의 3%(올림) 회복. " +
                   "사용하면 연쇄 수복 5장으로 돌아가 버린 패로 가고, 그중 1장을 손으로 가져옴 (드로우 취급)",
            OnPlay = (b, c) =>
            {
                foreach (var a in b.AliveAllies())
                {
                    b.Heal(a, (int)System.Math.Ceiling(a.MaxHp * 0.35));
                    b.AddHealOverTime(a, c.Def, 0.03f, 5, reduceDamage: false);
                }
                b.SplitFused(c);
                b.FetchToHand(d => d.Id == ChainId, allowDiscard: true);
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
                Rgb = 0x4FB8C8, MaxHp = 200,
                PassiveName = "회복 전이 · 과잉 수복",
                PassiveDesc = "회복 전이: 아군이 회복하면, 이소카가 그 회복량 합계의 1/4만큼(올림) 추가로 회복 (이 추가 회복은 다시 전이되지 않음)\n" +
                              "과잉 수복: 아군이 받는 회복이 최대 체력을 넘으면 넘친 만큼 전부 보호막이 됨 (상한 없음)",
                LeaderCooldown = 100f, LeaderReducePerAllyHit = 5f,
                LeaderConditionDesc = "재사용 대기시간 100초, 아군이 공격받을 때마다 5초 감소 (광역 공격은 맞은 아군 1명당)",
            };
            ch.Derivatives.Add(FullRepairCard);

            // 연쇄 수복: 지속 회복 (중첩 가능) + 다음 연쇄 수복을 가져옴. id는 예전 연쇄 수술 그대로 (저장된 오토 규칙 · 시작 카드 호환)
            ch.Cards.Add(new CardDef
            {
                Id = ChainId, Name = "연쇄 수복", Owner = Iso, Color = CardColor.Green, Cost = 1, Copies = 5,
                Desc = "체력 비율이 가장 낮은 아군이 최대 체력의 20%(올림) 회복하고, 5초 동안 매초 최대 체력의 3%(올림) 회복 (중첩 가능). 뽑을 패에서 [연쇄 수복] 1장을 드로우. " +
                       "[불사 연결] 지속 중에는 뽑을 패에 없으면 버린 패에서 가져옴\n손에 5장이 모이면 [완전 수복]으로 합쳐짐",
                DescEpiphany = "체력 비율이 가장 낮은 아군이 최대 체력의 50%(올림) 회복하고, 5초 동안 매초 최대 체력의 5%(올림) 회복 (중첩 가능). 회복 지속 시간 동안 그 아군이 받는 피해 50%(올림) 감소 · 상태이상을 받지 않음. " +
                               "뽑을 패에서 [연쇄 수복] 1장을 드로우. [불사 연결] 지속 중에는 뽑을 패에 없으면 버린 패에서 가져옴\n손에 5장이 모이면 [완전 수복]으로 합쳐짐",
                OnPlay = (b, c) =>
                {
                    bool epi = b.IsEpiphany(c.Def);
                    var target = b.LowestAlly();
                    if (target != null)
                    {
                        b.Heal(target, (int)System.Math.Ceiling(target.MaxHp * (epi ? 0.50 : 0.20))); // 즉시 회복 (강화 50%, 2026-11-20: 25 → 50%)
                        b.AddHealOverTime(target, c.Def, epi ? 0.05f : 0.03f, 5, reduceDamage: epi, statusImmune: epi);
                    }
                    // 지금 사용한 이 카드는 아직 버린 패에 들어가기 전이라, 버린 패에서 가져오는 건 먼저 쓴 다른 연쇄 수복
                    b.FetchToHand(d => d.Id == ChainId, allowDiscard: b.LinkTimer > 0f);
                },
            });

            // 불사 연결: 리더 스킬 (리더가 아니면 2코스트 필살기)
            ch.LeaderCard = new CardDef
            {
                Id = "s_link", Name = "불사 연결", Owner = Iso, Color = CardColor.Green, Cost = 2, Copies = 1,
                IsLeaderCard = true,
                Desc = "12초 동안 모든 아군이 받는 회복량 50%(올림) 증가. 이 동안 아군이 전투 불능이 되면 대신 최대 체력의 20%(올림)로 버티고 이소카가 현재 체력의 20%(내림)를 잃음. " +
                       "이 동안 [연쇄 수복]은 뽑을 패에 다음 장이 없으면 버린 패에서 가져옴. " +
                       "뽑을 패 → 버린 패 순서로 [연쇄 수복] 1장을 찾아 손으로 가져옴 (드로우 취급)",
                OnPlay = (b, c) =>
                {
                    b.StartUndyingLink(12f);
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
                // 2026-11-20: 막타 금지 추가 (다른 아군이 적을 먼저 잡아 [접목]이 쌓이지 않던 문제)
                PassiveDesc = "[접목] 1당 모든 아군이 가하는 피해 +1 (타격 1회마다). [접목]은 난망질로 타격한 적 1명당 +1, 여정 동안 유지\n" +
                              "비스티가 살아 있는 동안 다른 아군의 피해로는 적이 쓰러지지 않고 체력 1이 남음",
                LeaderCooldown = 0f,
                LeaderConditionDesc = $"재사용 대기시간 없음, [연료] {need} 이상이면 사용 가능",
            };

            // 연료 주입: 기본 카드
            ch.Cards.Add(new CardDef
            {
                Id = "b_fuel", Name = "연료 주입", Owner = Beast, Color = CardColor.Yellow, Cost = 2, Copies = 2,
                Desc = "[연료] +2, 1장 드로우", DescEpiphany = "[연료] +3, 1장 드로우",
                OnPlay = (b, c) =>
                {
                    b.AddFuel(b.IsEpiphany(c.Def) ? 3 : 2);
                    b.Draw(1);
                },
            });

            // 설상가상: 난망질의 첫 대상(현재 체력이 가장 적은 적)에게 균열 → 타격 피해 약점
            ch.Cards.Add(new CardDef
            {
                Id = "b_crack", Name = "설상가상", Owner = Beast, Color = CardColor.Purple, Cost = 2, Copies = 2,
                Desc = "현재 체력이 가장 적은 적에게 균열 부여 (5초), [연료] +2",
                DescEpiphany = "모든 적에게 균열 부여 (10초), [연료] +2",
                OnPlay = (b, c) =>
                {
                    if (b.IsEpiphany(c.Def))
                        foreach (var e in b.AliveEnemies()) b.ApplyStatus(e, Status.Crack, 10f);
                    else
                        b.ApplyStatus(b.LowestHpEnemy(), Status.Crack);
                    b.AddFuel(2);
                },
            });

            // 과급유: 남은 코스트를 연료로 바꿈 (카드 코스트 1을 낸 뒤 남은 코스트에서 추가 소모)
            ch.Cards.Add(new CardDef
            {
                Id = "b_boost", Name = "과급유", Owner = Beast, Color = CardColor.Purple, Cost = 1, Copies = 1,
                Desc = "[연료] +1. 코스트를 최대 3까지 가능한 만큼 추가로 소모하고, 소모한 만큼 [연료] 추가. " +
                       "추가로 3을 다 소모했으면 뽑을 패 → 버린 패 순서로 [난망질]을 찾아 손으로 가져옴 (드로우 취급)",
                DescEpiphany = "[연료] +2. 코스트를 최대 3까지 가능한 만큼 추가로 소모하고, 소모한 수의 2배만큼 [연료] 추가. " +
                               "추가로 3을 다 소모했으면 뽑을 패 → 버린 패 순서로 [난망질]을 찾아 손으로 가져옴 (드로우 취급)",
                OnPlay = (b, c) =>
                {
                    bool epi = b.IsEpiphany(c.Def);
                    b.AddFuel(epi ? 2 : 1);
                    int burned = b.BurnCost(3);
                    b.AddFuel(burned * (epi ? 2 : 1));
                    // 카드 코스트 1 + 추가 소모 3 = 4코스트를 다 썼으면 난망질을 손으로. 비스티가 리더면 난망질이 덱에 없어서 아무 일도 없음
                    if (burned >= 3) b.FetchToHand(d => d.Id == "b_hammer", allowDiscard: true);
                },
            });

            // 난망질: 리더 스킬 (리더가 아니면 10코스트 필살기). 비스티의 유일한 공격 수단
            ch.LeaderCard = new CardDef
            {
                Id = "b_hammer", Name = "난망질", Owner = Beast, Color = CardColor.Red, Cost = 10, Copies = 1,
                IsLeaderCard = true, DamageType = DamageType.Blunt,
                Desc = $"[연료] {need} 이상일 때만 사용 가능. [연료]와 코스트를 전부 소모하고, (소모한 수의 합 + 10)의 타격 피해로 현재 체력이 가장 적은 적을 ([접목] + 1 + 체력 1로 버티는 적 수)회 타격. " +
                       "대상이 쓰러지면 남은 적 중 체력이 가장 적은 적에게 이어서 타격. 타격한 적 1명당 [접목] +1",
                CanUse = b => b.Fuel >= need,
                UseHint = b => $"연료 {b.Fuel}/{need}",
                OnPlay = (b, c) => // c는 리더 스킬일 때 null
                {
                    // 일반 카드일 때는 카드 코스트 10을 이미 낸 뒤라 남은 코스트만 소모됨
                    int dmg = b.ConsumeAllFuel() + b.BurnAllCost() + 10;
                    // 비스티 패시브(막타 금지)로 체력 1로 버티는 적은 타격 횟수와 상관없이 전부 마무리: 버티는 적 1명당 타격 +1 (2026-11-20)
                    // 체력이 가장 적은 적부터 치므로 버티는 적이 먼저 맞고, 남은 타격은 그다음 적으로 이어짐
                    int hits = b.Graft + 1 + b.AliveEnemies().Count(e => e.Hp + e.Shield <= 1);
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
    }
}
