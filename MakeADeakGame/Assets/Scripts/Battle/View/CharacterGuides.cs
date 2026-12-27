using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 전투원별 상호작용 안내 (2026-12-08 사용자 요청). 같은 데이터를 두 곳에서 씀:
    ///   · 전투원 보기의 [상호작용] 탭: 카드 · 파생 카드 · 특성 · 리더 스킬이 무엇을 만들고 무엇을 키우는지 연결선으로 한눈에 (MainMenuView.Guide)
    ///   · 전투원 체험 튜토리얼: 절마다 그 카드를 직접 써 보는 말풍선 단계 (BattleView.Trial)
    /// 줄(Row)은 "칸, 화살표 글, 칸, 화살표 글, 칸 …". 칸은 카드 id 또는 "#글"(특성 · 자원 같은 개념). "|"는 같은 줄에서 새 묶음을 시작.
    /// 나유시우스는 최종 보상이라 체험 · 안내에서 뺌
    /// </summary>
    public sealed class CharacterGuide
    {
        public string CharId;
        public string Summary;
        /// <summary>체험에 같이 나오는 전투원과 그 전투원이 덱에 넣는 카드 (스필디: 지속 효과를 받을 카스틸)</summary>
        public Dictionary<string, Dictionary<string, int>> Partners = new Dictionary<string, Dictionary<string, int>>();
        /// <summary>체험 시작 체력 비율 (회복 · 보호막을 보여 줄 전투원은 다친 채로)</summary>
        public float StartHpPct = 1f;
        public List<GuideSection> Sections = new List<GuideSection>();
    }

    public sealed class GuideSection
    {
        public string Title;
        public string Text;
        public List<string[]> Rows = new List<string[]>();
        /// <summary>체험: 이 절에서 써 보는 카드 (null = 설명만)</summary>
        public string Try;
        /// <summary>체험: 이 절에서 리더 스킬을 써 봄</summary>
        public bool TryLeader;
        /// <summary>체험: 이 절의 단계에 들어갈 때 (덱 순서 · 자원 준비)</summary>
        public Action<Battle> Prep;
        /// <summary>체험: 지금 상태를 한 줄로 (말풍선 끝에 붙음)</summary>
        public Func<Battle, string> Live;
        /// <summary>체험: 카드를 쓴 뒤 적의 공격을 한 번 받아 봄</summary>
        public bool WatchHit;
        /// <summary>체험: 카드를 쓴 뒤 이어지는 설명 단계 (ThenAction을 먼저 실행하고 결과를 설명)</summary>
        public Action<Battle> ThenAction;
        public Func<Battle, string> Then;
    }

    public static class CharacterGuides
    {
        static Dictionary<string, CharacterGuide> all;

        public static CharacterGuide Of(string charId)
        {
            if (all == null) Build();
            return charId != null && all.TryGetValue(charId, out var g) ? g : null;
        }

        public static bool Has(string charId) => Of(charId) != null;

        // ───────── 카드 찾기 (안내 그림 · 체험) ─────────
        static Dictionary<string, CardDef> cards;

        /// <summary>id로 카드 정의 (전투원 카드 · 필살기 · 파생 카드). 없으면 null</summary>
        public static CardDef Card(string id)
        {
            if (cards == null)
            {
                cards = new Dictionary<string, CardDef>();
                foreach (var ch in CardLibrary.AllCharacters())
                {
                    foreach (var d in ch.Cards) cards[d.Id] = d;
                    foreach (var d in ch.Derivatives) cards[d.Id] = d;
                }
            }
            return id != null && cards.TryGetValue(id, out var def) ? def : null;
        }

        // ───────── 체험 연출 도우미 ─────────
        /// <summary>뽑을 패의 그 카드를 전부 맨 위로 모음 (뽑으면 연달아 터지는 장면을 보여 줄 때)</summary>
        public static void DeckToTop(Battle b, Func<CardDef, bool> match)
        {
            var list = b.Deck.Where(c => match(c.Def)).ToList();
            foreach (var c in list) b.Deck.Remove(c);
            b.Deck.InsertRange(0, list);
        }

        static void TopAndDraw(Battle b, string id)
        {
            DeckToTop(b, d => d.Id == id);
            b.Draw(1);
        }

        static string[] R(params string[] items) => items;

        static void Add(CharacterGuide g) => all[g.CharId] = g;

        static void Build()
        {
            all = new Dictionary<string, CharacterGuide>();
            Add(Castil());
            Add(Marien());
            Add(Rosetta());
            Add(Colstin());
            Add(Isoka());
            Add(Beasty());
            Add(Lucif());
            Add(Spildi());
        }

        // ───────────────────────────── 카스틸 ─────────────────────────────
        static CharacterGuide Castil() => new CharacterGuide
        {
            CharId = CardLibrary.Cast,
            Summary = "관통 피해 메인 딜러. 카드가 [밀도 증가]를 덱에 넣고, 밀도 증가가 터질 때마다 [탄약 응집]이 쌓여 리더 스킬 [전탄 발사]가 커져요.",
            Sections =
            {
                new GuideSection
                {
                    Title = "[밀도 증가] 넣기",
                    Text = "[장전 사격]은 관통 피해를 주고 [밀도 증가] 4장을 뽑을 패에 넣어요. 밀도 증가는 손에 들어오지 않고 뽑히는 순간 터져서 [탄약 응집] +1, 그리고 대신 1장을 뽑아요.",
                    Rows = { R("c_load", "관통 45 · 4장 넣음", CardLibrary.DensityId, "뽑히면 바로 발동", "#탄약 응집 +1 · 1장 드로우") },
                    Try = "c_load",
                    ThenAction = b => TopAndDraw(b, CardLibrary.DensityId),
                    Then = b => $"체험이라 밀도 증가를 덱 맨 위로 모아 1장 뽑았어요. 연달아 터지면서 [탄약 응집]이 {b.Overcharge}이 됐어요. 카스틸 아래 게이지를 보세요.\n원래는 덱의 무작위 위치에 들어가서, 덱을 굴릴수록 하나씩 터져요.",
                },
                new GuideSection
                {
                    Title = "[탄약 응집]이 하는 일",
                    Text = "특성 [포신 예열]: 탄약 응집이 5 이상이면 카스틸 카드의 피해 +35%. 카스틸이 리더면 탄약 응집이 1 쌓일 때마다 리더 스킬 대기시간이 3초 줄어요.",
                    Rows =
                    {
                        R("#탄약 응집 5 이상", "포신 예열", "#카스틸 카드 피해 +35%"),
                        R("#탄약 응집 +1", "리더일 때", "#전탄 발사 대기시간 -3초"),
                    },
                    Live = b => $"지금 탄약 응집 {b.Overcharge}" + (b.Overcharge >= 5 ? " · 포신 예열 켜짐" : ""),
                },
                new GuideSection
                {
                    Title = "[화약 증량] · 전탄 발사 준비",
                    Text = "[화약 증량]은 [밀도 증가] 6장을 넣고, 다음 [전탄 발사]의 피해를 +75% 키워요. 여러 장 쓰면 더해져요.",
                    Rows = { R("c_compress", "6장 넣음", CardLibrary.DensityId, "|", "c_compress", "다음 1회 피해 +75%", "c_cannon") },
                    Try = "c_compress",
                },
                new GuideSection
                {
                    Title = "[약점 저격] · 터뜨린 만큼 세짐",
                    Text = $"[약점 저격]의 피해는 {CardLibrary.ShockBase} + (이번 전투에서 소멸한 파생 카드 수 × {CardLibrary.ShockPerExhaust}). 맞은 적은 [감전]: 관통 피해를 50% 더 받아요. 카스틸의 카드는 모두 관통이에요.",
                    Rows = { R("#소멸한 파생 카드", $"1장당 피해 +{CardLibrary.ShockPerExhaust}", "c_shock", "감전 5초", "#관통 피해 +50%") },
                    Try = "c_shock",
                    Live = b => $"지금 소멸한 파생 카드 {b.DerivativesExhausted}장 → 기본 피해 {CardLibrary.ShockDamage(b, false)}",
                },
                new GuideSection
                {
                    Title = "리더 스킬 [전탄 발사]",
                    Text = "모든 적에게 관통 피해 200, [탄약 응집] 1당 +35%, 화약 증량의 추가 피해도 더해져요. 쓰고 나면 탄약 응집과 화약 증량 효과를 전부 써 버려요.",
                    Rows = { R("#탄약 응집", "1당 피해 +35%", "c_cannon", "사용 후", "#탄약 응집 · 화약 증량 소모") },
                    TryLeader = true,
                    Live = b => $"지금 탄약 응집 {b.Overcharge}",
                },
            },
        };

        // ───────────────────────────── 마리엔 ─────────────────────────────
        static CharacterGuide Marien() => new CharacterGuide
        {
            CharId = CardLibrary.Mari,
            StartHpPct = 0.45f,
            Summary = "회복 · 보호막 서포터. [구급 캡슐]을 덱에 넣어 두면 뽑힐 때마다 저절로 회복하고, 캡슐이 소멸할 때마다 리더 스킬이 빨리 돌아와요.",
            Sections =
            {
                new GuideSection
                {
                    Title = "[구급 캡슐] 넣기",
                    Text = "[응급 준비]는 [구급 캡슐] 4장을 뽑을 패에 넣어요. 캡슐은 손에 들어오지 않고 뽑히는 순간 터져서 체력 비율이 가장 낮은 아군을 35 회복하고, 대신 1장을 뽑아요.",
                    Rows = { R("m_aid", "4장 넣음", "d_capsule", "뽑히면 바로 발동", "#가장 다친 아군 회복 35 · 1장 드로우") },
                    Try = "m_aid",
                    ThenAction = b => TopAndDraw(b, "d_capsule"),
                    Then = b => "체험이라 캡슐을 덱 맨 위로 모아 1장 뽑았어요. 캡슐이 연달아 터지면서 회복하고, 마지막에 진짜 카드 1장이 손에 들어왔어요.\n" +
                                "캡슐이 대신 뽑아 주는 드로우 때문에 손패가 늘어나요. 원래는 덱의 무작위 위치에 들어가요.",
                },
                new GuideSection
                {
                    Title = "[방열 커튼] · 바로 다음 캡슐",
                    Text = "[방열 커튼]은 모든 아군에게 보호막 30, 그리고 캡슐 2장을 뽑을 패 맨 위에 넣어요. 다음에 뽑는 카드가 곧바로 캡슐이에요.",
                    Rows = { R("m_curtain", "모든 아군", "#보호막 30", "|", "m_curtain", "맨 위에 2장", "d_capsule") },
                    Try = "m_curtain",
                },
                new GuideSection
                {
                    Title = "[방호 강화] · 소멸할 때마다 보호막",
                    Text = "[방호 강화]를 켜 두면 10초 동안 파생 카드가 1장 소멸할 때마다 모든 아군이 보호막 10을 얻어요. 캡슐이 터질수록 보호막이 쌓여요.",
                    Rows = { R("m_guard", "10초 동안", "#파생 카드 소멸마다 모든 아군 보호막 10"), R("d_capsule", "터지고 소멸", "#보호막 10") },
                    Try = "m_guard",
                    ThenAction = b => TopAndDraw(b, "d_capsule"),
                    Then = b => "방호 강화가 켜진 채로 맨 위의 캡슐을 뽑았어요. 캡슐이 터질 때마다 회복과 함께 보호막도 들어왔어요.",
                },
                new GuideSection
                {
                    Title = "특성 [증기식 치유증폭]",
                    Text = "마리엔이 파티에 있으면 모든 아군이 받는 회복과 보호막이 25%(올림) 늘어요. 다른 전투원의 회복 · 보호막에도 붙어요.",
                    Rows = { R("#모든 회복 · 보호막", "+25%", "#파티 전원") },
                },
                new GuideSection
                {
                    Title = "리더 스킬 [긴급 의료보급]",
                    Text = "뽑을 패의 [구급 캡슐]을 전부 손으로 가져와 모두 바로 발동시켜요. 캡슐이 없으면 대신 모든 아군 30 회복 · 보호막 15. 리더면 파생 카드가 소멸할 때마다 대기시간이 3초 줄어요.",
                    Rows = { R("#파생 카드 소멸", "1장당 -3초", "m_kit", "덱의 캡슐 전부", "d_capsule") },
                    TryLeader = true,
                    Live = b => $"지금 뽑을 패의 캡슐 {b.Deck.Count(c => c.Def.Id == "d_capsule")}장",
                },
            },
        };

        // ───────────────────────────── 로제타 ─────────────────────────────
        static CharacterGuide Rosetta() => new CharacterGuide
        {
            CharId = CardLibrary.Rose,
            Summary = "코스트 서포터. 로제타의 카드를 쓸 때마다 특성이 1장 드로우 · 코스트 1을 주고 [최신 기관]을 덱에 넣어서, 카드를 쓸수록 덱이 빨리 돌아요.",
            Sections =
            {
                new GuideSection
                {
                    Title = "특성 [증기 저장 탱크]",
                    Text = "[밸브 개방] 자체는 코스트 2 회복뿐이지만, 로제타의 카드라서 특성이 1장 드로우 · 코스트 1 회복 · [최신 기관] 1장을 덤으로 줘요. 자연 드로우와 자연 코스트 회복도 30% 빨라요.",
                    Rows = { R("r_valve", "코스트 2", "#로제타 카드 사용", "특성", "#1장 드로우 · 코스트 1 · 최신 기관 1장") },
                    Try = "r_valve",
                },
                new GuideSection
                {
                    Title = "[최신 기관] · 특성이 한 번 더",
                    Text = "[최신 기관]도 뽑히면 손에 들어오지 않고 바로 터져요 (코스트 0.1). 그리고 로제타의 카드를 쓴 것으로 쳐서 특성이 다시 1장 드로우 · 코스트 1 회복을 줘요.",
                    Rows = { R(CardLibrary.EngineId, "뽑히면 바로 발동", "#로제타 카드 사용으로 셈", "특성", "#1장 드로우 · 코스트 1") },
                    ThenAction = b => TopAndDraw(b, CardLibrary.EngineId),
                    Then = b => "덱 맨 위로 모은 [최신 기관]을 1장 뽑아 봤어요. 터지면서 특성이 다시 1장을 뽑고 코스트를 돌려줬어요.",
                },
                new GuideSection
                {
                    Title = "[압력 조절] · 뽑은 카드를 0코스트로",
                    Text = "[압력 조절]은 1장 드로우하고, 이 효과로 뽑은 카드는 손에 있는 동안 코스트 0이 돼요 (이미 0이면 대신 코스트 1 회복). 그다음 특성으로 뽑는 1장은 원래 코스트예요.",
                    Rows = { R("r_tune", "1장 드로우", "#뽑은 카드 코스트 0") },
                    Try = "r_tune",
                },
                new GuideSection
                {
                    Title = "[기관 최신화] · 소멸하면 코스트",
                    Text = $"[기관 최신화]를 켜 두면 {CardLibrary.UpdateSeconds:0}초 동안 파생 카드가 1장 소멸할 때마다 코스트 {CardLibrary.UpdateGain:0.##}을 돌려받아요. 최신 기관 · 캡슐 · 밀도 증가 · 진공관 모두 해당돼요.",
                    Rows = { R("r_update", $"{CardLibrary.UpdateSeconds:0}초 동안", $"#파생 카드 소멸마다 코스트 {CardLibrary.UpdateGain:0.##}"), R(CardLibrary.EngineId, "터지고 소멸", $"#코스트 {CardLibrary.UpdateGain:0.##}") },
                    Try = "r_update",
                },
                new GuideSection
                {
                    Title = "리더 스킬 [오버클럭 증기관]",
                    Text = "15초 동안 모든 카드 코스트 -1. 리더면 카드를 1장 쓸 때마다 (뽑혀서 터진 파생 카드 포함) 대기시간이 5초 줄어요. 로제타의 카드라 특성도 함께 발동해요.",
                    Rows = { R("#카드 1장 사용", "-5초", "r_overclock", "15초 동안", "#모든 카드 코스트 -1") },
                    TryLeader = true,
                },
            },
        };

        // ───────────────────────────── 콜스틴 ─────────────────────────────
        static CharacterGuide Colstin() => new CharacterGuide
        {
            CharId = CardLibrary.Cols,
            Summary = "드로우 · 짤딜. 카드를 뽑을 때마다 적에게 관통 5. 콜스틴의 카드로 뽑으면 뽑은 카드 색의 [진공관]이 덱에 들어가서, 나중에 뽑히면 또 터져요.",
            Sections =
            {
                new GuideSection
                {
                    Title = "특성 [방전 회로]",
                    Text = "카드를 1장 뽑을 때마다 무작위 적에게 관통 피해 5 (자연 드로우 포함). 그리고 콜스틴의 카드로 뽑으면 코스트 1을 쓰고 (코스트가 없으면 무료) 뽑은 카드와 같은 색의 [진공관]을 덱에 넣어요.",
                    Rows =
                    {
                        R("#카드 1장 뽑기", "방전", "#무작위 적 관통 5"),
                        R("k_signal", "1장 드로우 · 코스트 1", "#뽑은 카드 색의 진공관 1장"),
                    },
                    Try = "k_signal",
                },
                new GuideSection
                {
                    Title = "[진공관] 색 효과",
                    Text = "진공관도 뽑히면 손에 들어오지 않고 바로 터지고, 대신 1장을 뽑아요. 터질 때마다 색에 맞는 강화가 남아서, 다음 빨강 카드의 피해 · 다음에 받는 피해 · 다음 카드의 코스트 등이 좋아져요 (쌓을수록 커져요).",
                    Rows =
                    {
                        R("d_tube_red", "터지면", "#관통 20 · 다음 빨강 카드 +10%", "|", "d_tube_blue", "터지면", "#모든 아군 보호막 10 · 다음에 받는 피해 -10%"),
                        R("d_tube_green", "터지면", "#아군 2명 회복 25", "|", "d_tube_yellow", "터지면", "#코스트 1.5 · 다음 카드 코스트 -10%"),
                        R("d_tube_purple", "터지면", "#상태이상 2종 5초 · 그동안 받는 피해 +10%"),
                    },
                    ThenAction = b => { DeckToTop(b, CardLibrary.IsTube); b.Draw(1); },
                    Then = b => "덱에 들어간 진공관을 맨 위로 모아 1장 뽑아 봤어요. 진공관이 터지며 색 효과가 나고, 대신 뽑은 카드에서 또 방전 피해가 났어요.",
                },
                new GuideSection
                {
                    Title = "[전파 증폭] → 노랑 카드",
                    Text = "[전파 증폭]은 다음에 쓰는 노랑 카드(리더 스킬 포함)의 드로우를 +1 해요. 드로우가 없는 노랑 카드면 1장 드로우를 붙여요. 노랑이 아닌 카드에는 쓰이지 않고 기다려요.",
                    Rows = { R("k_amp", "다음 노랑 카드", "#드로우 +1", "예)", "k_signal") },
                    Try = "k_amp",
                },
                new GuideSection
                {
                    Title = "증폭된 [신호 교신]",
                    Text = "이번 신호 교신은 증폭이 붙어 2장을 뽑아요. 콜스틴의 카드로 뽑은 2장이라 진공관도 2장 들어가요.",
                    Rows = { R("k_amp", "+1", "k_signal", "2장 드로우", "#진공관 2장") },
                    Try = "k_signal",
                },
                new GuideSection
                {
                    Title = "[대량 발주] · 쓸수록 싸짐",
                    Text = "[대량 발주]는 2장 드로우. 손에 있는 동안 아군이 코스트를 쓸 때마다 (방전 회로가 코스트를 쓸 때 포함) 이 카드의 코스트가 1씩 줄어요.",
                    Rows = { R("#아군이 코스트를 씀", "-1", "k_order", "2장 드로우", "#진공관 2장") },
                    Try = "k_order",
                },
                new GuideSection
                {
                    Title = "리더 스킬 [우회 통신]",
                    Text = "코스트를 0으로 만든 채 2장을 뽑고 코스트를 되돌려요. 코스트가 0인 동안 뽑으니 방전 회로의 진공관이 코스트 없이 들어가요. 리더면 능력 드로우 1장마다 대기시간 1초 감소.",
                    Rows = { R("#능력 드로우 1장", "-1초", "k_bypass", "코스트 0인 채로 2장", "#진공관 무료") },
                    TryLeader = true,
                },
            },
        };

        // ───────────────────────────── 이소카 ─────────────────────────────
        static CharacterGuide Isoka() => new CharacterGuide
        {
            CharId = CardLibrary.Iso,
            StartHpPct = 0.4f,
            Summary = "지속 회복 힐러. [연쇄 수복]이 다음 연쇄 수복을 끌어오고, 손에 5장이 모이면 [완전 수복]으로 합쳐져 파티 전체를 크게 회복해요.",
            Sections =
            {
                new GuideSection
                {
                    Title = "[연쇄 수복] · 다음 장 끌어오기",
                    Text = "[연쇄 수복]은 체력 비율이 가장 낮은 아군을 최대 체력의 20% 회복하고, 5초 동안 매초 3% 더 회복시켜요 (중첩 가능). 그리고 뽑을 패에서 다음 연쇄 수복 1장을 가져와요.",
                    Rows = { R("s_chain", "가장 다친 아군", "#20% 회복 + 5초 지속 회복"), R("s_chain", "뽑을 패에서", "s_chain") },
                    Try = "s_chain",
                },
                new GuideSection
                {
                    Title = "5장이 모이면 [완전 수복]",
                    Text = "손에 연쇄 수복 5장이 모이면 [완전 수복] 1장으로 합쳐져요. 모든 아군이 최대 체력의 35% 회복 + 5초 지속 회복, 그리고 3장 드로우. 쓰고 나면 다시 연쇄 수복 5장으로 돌아가요.",
                    Rows = { R("s_chain", "손에 5장", CardLibrary.FullRepairId, "사용", "#모든 아군 35% 회복 · 3장 드로우") },
                    Prep = b => { while (b.FetchToHand(d => d.Id == CardLibrary.ChainId, allowDiscard: true) != null && !b.Hand.Any(h => h.Def.Id == CardLibrary.FullRepairId)) { } },
                    Try = CardLibrary.FullRepairId,
                },
                new GuideSection
                {
                    Title = "특성 [회복 전이 · 과잉 수복]",
                    Text = "아군이 회복하면 이소카가 그 회복량의 1/4만큼 추가로 회복해요. 그리고 최대 체력을 넘친 회복은 전부 보호막이 돼요 (상한 없음).",
                    Rows = { R("#아군 회복", "1/4", "#이소카 추가 회복"), R("#최대 체력을 넘친 회복", "전부", "#보호막") },
                },
                new GuideSection
                {
                    Title = "리더 스킬 [불사 연결]",
                    Text = "20초 동안 받는 회복 +50%, 이 동안 아군이 쓰러지면 최대 체력 20%로 버텨요. 이 동안 연쇄 수복은 버린 패에서도 다음 장을 가져와요. 리더면 아군이 공격받을 때마다 대기시간 5초 감소.",
                    Rows = { R("#아군이 공격받음", "-5초", "s_link", "20초 동안", "#받는 회복 +50% · 전투 불능 방지"), R("s_link", "버린 패에서도", "s_chain") },
                    TryLeader = true,
                },
            },
        };

        // ───────────────────────────── 비스티 ─────────────────────────────
        static CharacterGuide Beasty() => new CharacterGuide
        {
            CharId = CardLibrary.Beast,
            Summary = $"[연료]를 {BattleConfig.HammerFuelNeed} 모아 리더 스킬 [난망질]로 한 방. 난망질로 친 적 수만큼 [접목]이 쌓여서 여정 내내 파티의 피해가 늘어요.",
            Sections =
            {
                new GuideSection
                {
                    Title = "[연료] 모으기",
                    Text = "[연료 주입]은 연료 +12 · 1장 드로우. 연료는 이 전투 안에서만 쌓이고, 난망질을 쓰면 전부 피해로 바뀌어요.",
                    Rows = { R("b_fuel", "+12 · 1장 드로우", "#연료"), R("b_crack", "+12", "#연료", "|", "b_boost", "남은 코스트 × 3", "#연료") },
                    Try = "b_fuel",
                    Live = b => $"지금 연료 {b.Fuel}/{BattleConfig.HammerFuelNeed}",
                },
                new GuideSection
                {
                    Title = "[설상가상] · 균열",
                    Text = "[설상가상]은 체력이 가장 적은 적에게 [균열](5초)을 걸고 연료 +12. 균열은 타격 피해가 약점이 되고, 난망질은 타격이에요.",
                    Rows = { R("b_crack", "체력이 가장 적은 적", "#균열 (타격 약점)", "난망질은 타격", "b_hammer") },
                    Try = "b_crack",
                },
                new GuideSection
                {
                    Title = "[과급유] · 남은 코스트를 연료로",
                    Text = "[과급유]는 연료 +3, 그리고 코스트를 최대 4까지 더 써서 쓴 수의 3배만큼 연료를 더해요. 4를 다 쓰면 난망질 카드를 손으로 가져와요 (리더일 때는 리더 스킬이라 해당 없음).",
                    Rows = { R("b_boost", "코스트 최대 4 추가 소모", "#소모 1당 연료 3") },
                    Prep = b => b.Cost = Math.Max(b.Cost, 6f),
                    Try = "b_boost",
                    Live = b => $"지금 연료 {b.Fuel}/{BattleConfig.HammerFuelNeed}",
                },
                new GuideSection
                {
                    Title = "리더 스킬 [난망질]",
                    Text = $"연료 {BattleConfig.HammerFuelNeed} 이상일 때만. 연료와 코스트를 전부 써서 (연료 + 코스트 + 10)의 타격 피해로 체력이 가장 적은 적을 ([접목] + 3)회 쳐요. 친 적 1명당 접목 +1.",
                    Rows = { R($"#연료 {BattleConfig.HammerFuelNeed} 이상", "연료 + 코스트 + 10", "b_hammer", "(접목 + 3)회 타격", "#친 적 1명당 접목 +1") },
                    Prep = b => { if (b.Fuel < BattleConfig.HammerFuelNeed) b.AddFuel(BattleConfig.HammerFuelNeed - b.Fuel); },
                    TryLeader = true,
                    Live = b => $"체험이라 모자란 연료를 채웠어요 · 연료 {b.Fuel} · 코스트 {b.Cost:0}",
                },
                new GuideSection
                {
                    Title = "특성 [접목광]",
                    Text = "[접목] 1당 모든 아군의 피해가 타격 1회마다 +1. 접목은 여정 동안 유지되고, 적이 쓰러지거나 아군이 쓰러질 때, 전투가 끝날 때 남은 연료로도 쌓여요.",
                    Rows = { R("#접목 1", "타격 1회마다", "#모든 아군 피해 +1"), R("#적이 쓰러짐 · 아군이 쓰러짐", "+1", "#접목") },
                    Live = b => $"지금 접목 {b.Graft}",
                },
            },
        };

        // ───────────────────────────── 루시프 ─────────────────────────────
        static CharacterGuide Lucif() => new CharacterGuide
        {
            CharId = CardLibrary.Luci,
            StartHpPct = 0.6f,
            Summary = "피해 반전 탱커. [반전]으로 적의 공격을 회복으로 바꾸고, 버틴 체력 + 보호막을 그대로 [등가 역전] 피해로 되돌려요.",
            Sections =
            {
                new GuideSection
                {
                    Title = "[위상 반전] · 공격을 회복으로",
                    Text = "[위상 반전]은 [반전] +1. 적의 다음 공격 1회는 아군이 받는 피해가 0이 되고, 맞은 아군은 0이 된 만큼 회복해요. 여러 번 쓰면 쌓여요.",
                    Rows = { R("l_invert", "+1", "#반전", "적의 공격 1회", "#피해 0 → 그만큼 회복") },
                    Try = "l_invert",
                    WatchHit = true,
                },
                new GuideSection
                {
                    Title = "특성 [역류 밸브]",
                    Text = "[반전]으로 회복한 양이 최대 체력을 넘치면 넘친 만큼 보호막이 돼요. 이소카의 과잉 수복과 함께면 보호막이 한 번 더 들어가요.",
                    Rows = { R("#반전 회복이 최대 체력을 넘침", "넘친 만큼", "#보호막") },
                },
                new GuideSection
                {
                    Title = "[결손 환산] · 잃은 만큼 보호막",
                    Text = "[결손 환산]은 모든 아군에게 (최대 체력 − 현재 체력)만큼 보호막. 체력이 75% 이상인 아군은 대신 현재 체력의 25%를 더 받아요.",
                    Rows = { R("l_deficit", "모든 아군", "#잃은 체력만큼 보호막") },
                    Try = "l_deficit",
                },
                new GuideSection
                {
                    Title = "[정적 변심] · 게이지 뒤집기",
                    Text = "[정적 변심]은 행동 게이지가 가장 높은 적의 게이지를 뒤집어요 (90% → 10%). 그리고 [동결] 5초: 동결된 적은 참격이 약점이고, 등가 역전은 참격이에요. 게이지가 낮은 적에게 쓰면 오히려 빨라지니 조심!",
                    Rows = { R("l_static", "게이지가 가장 높은 적", "#90% → 10% · 동결", "참격 약점", "l_equal") },
                    Prep = b => { var e = b.AliveEnemies().OrderByDescending(x => x.MaxHp).FirstOrDefault(); if (e != null) e.Gauge = e.GaugeMax * 0.9f; },
                    Try = "l_static",
                },
                new GuideSection
                {
                    Title = "리더 스킬 [등가 역전]",
                    Text = "대상에게 (모든 아군의 현재 체력 + 보호막 합계)만큼 참격 피해. 고정 피해라 적의 받는 피해 감소를 무시해요. 리더면 아군이 회복하거나 보호막을 얻을 때마다 대기시간 5초 감소.",
                    Rows = { R("#아군 체력 + 보호막 합계", "그대로", "l_equal", "참격 · 고정 피해", "#대상에게"), R("#회복 · 보호막을 얻음", "-5초", "l_equal") },
                    TryLeader = true,
                    Live = b => $"지금 합계 {b.AliveAllies().Sum(a => a.Hp + a.Shield)}",
                },
            },
        };

        // ───────────────────────────── 스필디 ─────────────────────────────
        static CharacterGuide Spildi() => new CharacterGuide
        {
            CharId = CardLibrary.Spil,
            Partners = { { CardLibrary.Cast, new Dictionary<string, int> { { "c_load", 2 } } } },
            Summary = "지속 효과 서포터. 스필디의 카드를 쓸 때마다 파티의 지속 효과 시간이 모두 갱신되고, 리더 스킬로 지속 효과를 2배로 키워요. 체험에서는 카스틸이 장전 사격 2장을 들고 함께해요.",
            Sections =
            {
                new GuideSection
                {
                    Title = "[내실 강화] · 덱을 빨리",
                    Text = "[내실 강화]: 15초 동안 자연 드로우 대기시간 -40%, 자연 코스트 회복 ×1.75. 아군 모두에게 걸리는 지속 효과예요.",
                    Rows = { R("p_inner", "15초 동안", "#자연 드로우 -40% · 코스트 회복 ×1.75") },
                    Try = "p_inner",
                },
                new GuideSection
                {
                    Title = "[잔향 산란] · 한 번 더",
                    Text = "[잔향 산란]: 15초 동안 아군 카드(리더 스킬 포함)의 피해 · 회복 · 보호막이 그 수치의 30%로 한 번 더 들어가요.",
                    Rows = { R("p_echo", "15초 동안", "#피해 · 회복 · 보호막 30% 한 번 더", "예)", "c_load") },
                    Try = "p_echo",
                },
                new GuideSection
                {
                    Title = "잔향 확인 · [장전 사격]",
                    Text = "잔향 산란이 켜진 채로 카스틸의 [장전 사격]을 써 봐요. 관통 45 뒤에 30%짜리 피해가 한 번 더 들어가요.",
                    Rows = { R("p_echo", "켜진 동안", "c_load", "관통 45", "#+ 잔향 14") },
                    Try = "c_load",
                },
                new GuideSection
                {
                    Title = "[임계 가압] · 코스트가 곧 피해",
                    Text = "[임계 가압]: 15초 동안 모든 아군의 피해 + (보유 코스트 × 3)%. 이 동안 코스트가 15 이상이어도 자연 회복이 느려지지 않아요. 코스트를 쌓아 두고 켜면 좋아요.",
                    Rows = { R("p_critical", "15초 동안", "#피해 + 보유 코스트 × 3%") },
                    Prep = b => b.Cost = Math.Max(b.Cost, 12f),
                    Try = "p_critical",
                    Live = b => $"체험이라 코스트를 {b.Cost:0}까지 채웠어요 → 피해 +{Math.Ceiling(b.Cost * CardLibrary.CriticalPct):0}%",
                },
                new GuideSection
                {
                    Title = "특성 [기간 갱신]",
                    Text = "스필디의 카드나 리더 스킬을 쓰면, 걸려 있는 지속 효과 중 가장 오래 남은 시간 + 3초로 모든 지속 효과의 시간을 맞춰요. 오버클럭 · 기관 최신화 · 방호 강화 · 불사 연결 같은 다른 전투원의 지속 효과도 해당돼요.",
                    Rows = { R("#스필디 카드 사용", "가장 긴 남은 시간 + 3초", "#모든 지속 효과 갱신") },
                },
                new GuideSection
                {
                    Title = "리더 스킬 [효과 확장]",
                    Text = "지금 걸려 있는 지속 효과의 이로운 효과를 전부 2배로 (그 효과가 끝날 때까지). 잔향 산란은 수치 2배에 한 번 더. 리더면 지속 효과를 얻거나 갱신될 때마다 대기시간 5초 감소.",
                    Rows = { R("#지속 효과를 얻음 · 갱신", "-5초", "p_extend", "지금 걸린 효과", "#전부 2배") },
                    TryLeader = true,
                },
            },
        };
    }
}
