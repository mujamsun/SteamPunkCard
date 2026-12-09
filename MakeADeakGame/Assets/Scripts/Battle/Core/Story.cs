using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle
{
    /// <summary>대사 한 줄. Who = 전투원 id (CardLibrary.Cast 등) · 그 밖의 이름("???" 등)은 그대로 보임 · null이면 해설</summary>
    public class StoryLine
    {
        public string Who;
        public string Text;
        public StoryLine(string who, string text) { Who = who; Text = text; }
    }

    /// <summary>스토리의 장(章) 하나 = 전투 앞 대화 → 전투 하나 → 전투 뒤 대화</summary>
    public class StoryChapter
    {
        /// <summary>"프롤로그" · "1장" · "종장"</summary>
        public string Label;
        public string Title;
        /// <summary>이 장의 중심 인물 (전투원 id). 장 목록의 얼굴 그림</summary>
        public string Focus;
        /// <summary>장 고르기 화면의 한 줄 소개</summary>
        public string Summary;
        public string EncounterName;
        /// <summary>웨이브 구성 (Encounters.ChallengeStages와 같은 표기)</summary>
        public string[] Waves;
        /// <summary>적 층 보정의 기준 층 (0부터) · 그 위에 곱하는 값</summary>
        public int Depth;
        public float Power = 1f;
        public StoryLine[] Intro, Outro;

        public Encounter BuildEncounter() => Encounters.FromSpec(EncounterName, Waves, Depth, Power);
    }

    /// <summary>
    /// 스토리 모드 (2026-12-02 사용자 요청). 메인 메뉴 [스토리] → 장을 고르고 [렌탈덱] 또는 [내 세이브 데이터 파티]로 들어감.
    /// 장 하나 = 대화 → 전투 → 대화. 앞 장을 깨면 다음 장이 열림 (StoryStore).
    /// 주인공은 렌탈덱 4명(카스틸 분대)이고 나머지 전투원은 장마다 한 명씩 대화로 나옴.
    /// ⚠️ 줄거리 · 대사 · 인물 역할은 틀을 확인하려고 넣은 초안. 사용자가 정하면 Chapters만 바꾸면 됨
    /// 적 세기 (Depth · Power)는 2026-12-02 렌탈덱 기본 오토 10판씩으로 맞춤: 프롤로그 ~ 4장은 10/10 · 남은 체력 91~99%, 5장은 10/10 · 55%.
    /// 렌탈덱이 워낙 세서 (40층 보정의 무리도 20초대) 층 보정을 더 올려도 전투가 길어지지 않고, 보스 배율을 1.5 이상으로 올리면 갑자기 전멸이 섞임 (4장 8/10 · 7/10).
    /// 종장(아멜칸토)은 여정의 최종 보스 수치 그대로 (약화 없음): 기본 오토로는 0/10. 2026-12-02 사용자 결정: 그대로 둠 (스토리용 약화판을 만들지 않음)
    /// UnityEngine에 의존하지 않음 (콘솔 시뮬레이션에서도 씀)
    /// </summary>
    public static class Story
    {
        const string Cast = CardLibrary.Cast, Rose = CardLibrary.Rose, Mari = CardLibrary.Mari, Cols = CardLibrary.Cols;
        const string Spil = CardLibrary.Spil, Beast = CardLibrary.Beast, Iso = CardLibrary.Iso, Luci = CardLibrary.Luci, Nayu = CardLibrary.Nayu;

        static StoryLine L(string who, string text) => new StoryLine(who, text);

        public static readonly StoryChapter[] Chapters =
        {
            new StoryChapter
            {
                Label = "프롤로그", Title = "분대 집합", Focus = Cast,
                Summary = "새 장비를 받은 카스틸 분대가 훈련장에서 손발을 맞춘다.",
                EncounterName = "훈련장", Waves = new[] { "t t", "t t o" }, Depth = 6, Power = 1f,
                Intro = new[]
                {
                    L(null, "증기 도시 외곽, 분대 훈련장. 새 장비 상자가 네 개 놓여 있다."),
                    L(Cols, "대장! 상자 벌써 다 열어 봤어요. 제 건 배송관이랑 증폭기! 둘 다 동시에 써도 되죠?"),
                    L(Rose, "하나씩 쓰셔도 효율은 충분해요. 보일러 압력은 제가 맞춰 둘게요."),
                    L(Mari, "캡슐은 넉넉히 챙겼어요. …아니, 조금 더 챙길게요. 준비는 해도 해도 모자란 법이에요."),
                    L(Cast, "말은 그만. 표적 올라온다."),
                    L(Cast, "장전 완료. 귀 막아."),
                },
                Outro = new[]
                {
                    L(Rose, "계산대로예요. 새 장비, 실전에서도 쓸 수 있겠어요."),
                    L(Cols, "어, 잠깐만요. 무전 들어와요. …의뢰? 우리 분대를 콕 집어서?"),
                    L(Cast, "받아."),
                },
            },
            new StoryChapter
            {
                Label = "1장", Title = "계약서 한 장", Focus = Spil,
                Summary = "스필디가 내민 계약서. 폐쇄 구역의 기계들이 명령 없이 움직이고 있다.",
                EncounterName = "정찰 드론 편대", Waves = new[] { "s s s", "d d s", "d d h" }, Depth = 16, Power = 1f,
                Intro = new[]
                {
                    L(Spil, "카스틸 분대 여러분. 계약을 체결하시죠."),
                    L(Spil, "내용은 간단합니다. 폐쇄된 공장 구역의 경비 기계가 명령 없이 움직이는 이유를 조사할 것."),
                    L(Cast, "기간."),
                    L(Spil, "원인을 찾을 때까지. 한 가지 주의 사항은, 필요시에 따라 계약 기간은 연장될 수 있다는 겁니다."),
                    L(Cols, "대장, 구역 입구에 드론 신호가 잡혀요. 하나, 둘… 많은데요?"),
                    L(Cast, "서명은 돌아와서 한다. 가자."),
                },
                Outro = new[]
                {
                    L(Cols, "드론 기록 떠 봤는데요, 명령을 보낸 곳이 없어요. 그런데 다 같은 쪽을 보고 있었어요."),
                    L(Rose, "누가 조종한 게 아니라, 무언가를 지키고 있었다는 뜻이네요."),
                    L(Spil, "좋은 출발입니다. 계약은… 연장하겠습니다."),
                },
            },
            new StoryChapter
            {
                Label = "2장", Title = "공주님의 망치", Focus = Beast,
                Summary = "길을 막은 순찰 보행기 앞에서, 망치를 '공주님'이라 부르는 정비공을 만난다.",
                EncounterName = "순찰 보행기", Waves = new[] { "d d s", "g d d", "w g d" }, Depth = 22, Power = 1f,
                Intro = new[]
                {
                    L(null, "구역 안쪽 길목. 커다란 보행기가 길을 막고 서 있다. 그 발치에 누군가 쪼그려 앉아 있다."),
                    L(Beast, "쉿! 우리 공주님 주무신다! …아, 깼네. 키히히히!"),
                    L(Mari, "공주님이요? 다친 분이 계신가요?"),
                    L(Beast, "여기, 이 망치! 저 보행기 다리 관절을 먹이면 무럭무럭 자랄 텐데 말이지."),
                    L(Cast, "비켜 있어. 저건 우리가 치운다."),
                    L(Beast, "관절은 남겨 줘! 아빠가 꼭 멋지게 키울 거니까!"),
                },
                Outro = new[]
                {
                    L(Beast, "키히히히! 관절이 통째로 남았네! 사수 양반, 솜씨 좋아!"),
                    L(Rose, "이 보행기, 정비 기록이 최근이에요. 폐쇄 구역인데 누가 손을 보고 있어요."),
                    L(Beast, "안쪽 연구동에 말 없는 의사 선생이 하나 있지. 기계든 사람이든 꿰매 놓는."),
                },
            },
            new StoryChapter
            {
                Label = "3장", Title = "샘플 손상", Focus = Iso,
                Summary = "경비대가 지키는 연구동. 이소카는 기계 속에서 나온 '조각'을 봉합하고 있다.",
                EncounterName = "증기 경비대", Waves = new[] { "g g d", "w g d", "k h h" }, Depth = 28, Power = 1f,
                Intro = new[]
                {
                    L(null, "연구동 앞. 경비 기갑병들이 문을 등지고 서 있다. 안에서 희미한 불빛이 샌다."),
                    L(Cols, "안에 한 명 있어요. 통신은 안 받는데, 살아 있어요."),
                    L(Mari, "경비대가 저 사람을 가둔 걸까요, 지키는 걸까요…"),
                    L(Cast, "열어 보면 안다. 정면으로 간다."),
                },
                Outro = new[]
                {
                    L(Iso, "…샘플 손상 확인. 봉합 개시."),
                    L(Mari, "저기, 그건 부품이 아니네요. 꿰매고 계신 그거…"),
                    L(Iso, "…기계 안에서 나왔다. 부품이 아니다. 누군가의 작품. 조각."),
                    L(Rose, "기계마다 한 조각씩 들어 있었다면, 다 모았을 때 완성되는 무언가가 있겠네요."),
                    L(Iso, "…큰 것은 용의 안에 있다."),
                },
            },
            new StoryChapter
            {
                Label = "4장", Title = "뒤집힌 판", Focus = Luci,
                Summary = "잠든 강철 증기룡을 깨운 사람이 있다. 루시프는 그저 재미있어 보인다.",
                EncounterName = "강철 증기룡", Waves = new[] { "g g d", "k g d", "DRAGON" }, Depth = 26, Power = 1.3f,
                Intro = new[]
                {
                    L(null, "중앙 격납고. 강철 증기룡이 몸을 일으키고 있다. 난간 위에 누군가 걸터앉아 다리를 흔든다."),
                    L(Luci, "어, 왔네? 조금만 늦었으면 혼자 구경할 뻔했잖아."),
                    L(Cols, "저 사람이 깨웠어요! 기동 신호가 저기서 나왔어요!"),
                    L(Luci, "너무 틀에 빠진 대로만 하면 재미없잖아? 조사, 보고, 끝. 그.러.니.까?"),
                    L(Luci, "재미있게 해 볼까?"),
                    L(Cast, "…전원, 전투 준비."),
                },
                Outro = new[]
                {
                    L(Luci, "와, 진짜 잡았네. 판을 뒤집어 놨더니 더 재미있어졌어."),
                    L(Rose, "용 안의 조각이 사라졌어요. 쓰러지는 순간 어딘가로 신호가 갔어요."),
                    L(Luci, "힌트 하나. 기계들은 지키던 게 아니야. 배달하던 거지. 위쪽으로."),
                    L(Cols, "위쪽… 지휘 중추요?"),
                },
            },
            new StoryChapter
            {
                Label = "5장", Title = "지휘 중추", Focus = Cast,
                Summary = "모든 기계에 명령을 내리던 곳. 커맨드 포지션 유닛 - CPU.",
                EncounterName = Encounters.CpuName, Waves = new[] { "w g g dJ", "k w gS gD", "CPU h h" }, Depth = 24, Power = 1f,
                Intro = new[]
                {
                    L(null, "지휘탑 최상층. 벽을 가득 채운 연산 장치가 낮게 울린다."),
                    L(Rose, "명령이 없던 게 아니었어요. 명령이 하나뿐이었던 거예요. '조각을 모아라.'"),
                    L(Mari, "다들 체력은 괜찮아요? 캡슐은 충분해요. …아마도요."),
                    L(Cols, "CPU가 우리를 봤어요! 맞을 때마다 단단해지는 타입이에요, 조심!"),
                    L(Cast, "단단해지기 전에 끝낸다. 장전."),
                },
                Outro = new[]
                {
                    L(null, "연산 장치가 멈춘다. 꺼진 화면 한가운데에 서명 하나가 남아 있다."),
                    L(Rose, "…'아멜칸토'. 사람 이름이에요."),
                    L(Spil, "수고하셨습니다. 조사 계약은 여기까지입니다."),
                    L(Spil, "다만 서명의 주인을 만나실 생각이라면, 새 계약서가 필요하겠군요."),
                    L(Cast, "…준비해 둬."),
                },
            },
            new StoryChapter
            {
                Label = "종장", Title = "걸작의 종장", Focus = Nayu,
                Summary = "조각이 모이는 곳. 인괴의 예술가 아멜칸토가 마지막 작품을 기다린다.",
                EncounterName = "최종 보스: " + Encounters.FinalBossName, Waves = new[] { "AMEL" }, Depth = 0, Power = 1f,
                Intro = new[]
                {
                    L(null, "지휘탑 아래, 지도에 없는 층. 문 앞에 모자를 눌러쓴 사내가 기다리고 있다."),
                    L(Nayu, "오, 드디어 오셨군. 귀찮은 길 안내는 이 몸에게 맡겨 주시길."),
                    L(Cast, "누구지."),
                    L(Nayu, "지나가던 마술사라네. 문은 이 몸이 열지. 물론 중요한 일은 자네들의 몫이라네!"),
                    L(null, "문이 열린다. 수많은 조각으로 이루어진 형체가 붓을 든 채 돌아본다."),
                    L("아멜칸토", "…마지막 재료가 제 발로 왔군. 걸작에는 종장이 필요하지."),
                },
                Outro = new[]
                {
                    L(null, "형체가 조각으로 흩어진다. 붓 한 자루만 바닥에 남는다."),
                    L(Mari, "다들… 무사한 거죠? 정말로요?"),
                    L(Cols, "대장, 계약 완료 보고 넣을게요. 그리고 다음 의뢰도 세 건 들어왔는데, 한꺼번에 받죠!"),
                    L(Nayu, "훌륭한 무대였네. 다음 귀찮은 일이 생기면 이 몸을 부르시게."),
                    L(Cast, "…장전은 해 둔다."),
                },
            },
        };

        // ───────────────────────────── 렌탈덱 ─────────────────────────────
        /// <summary>
        /// 렌탈덱 (사용자 지정, 2026-12-02): 카스틸★ · 로제타 · 마리엔 · 콜스틴. 모든 카드를 원래 장수대로 들고, 강화할 수 있는 카드 12종이 전부 초강화.
        /// 강화하면 이미 0코스트인 카드(로제타 3종 · 방호 강화)의 "코스트 절감"은 기존 규칙대로 "사용 시 코스트 1 회복"이 됨
        /// </summary>
        public static List<CharSave> RentalSaves() => new List<CharSave>
        {
            Rent(Cast, new[] { "eq_nozzle", "eq_piston", "eq_backflow" },
                ("c_load", DivineKind.Power), ("c_compress", DivineKind.CostCut), ("c_shock", DivineKind.Power)),
            Rent(Rose, new[] { "eq_boiler", "eq_feeder", "eq_accumulator" },
                ("r_valve", DivineKind.CostCut), ("r_tune", DivineKind.CostCut), ("r_update", DivineKind.CostCut)),
            Rent(Mari, new[] { "eq_kit", "eq_rack", "eq_linkfeed" },
                ("m_aid", DivineKind.CostCut), ("m_curtain", DivineKind.CostCut), ("m_guard", DivineKind.CostCut)),
            Rent(Cols, new[] { "eq_counter", "eq_courier", "eq_surge" },
                // 2026-12-05 사용자 요청: 추가 드로우 → 코스트 절감 (신호 교신 · 전파 증폭은 0코스트라 사용 시 코스트 1 회복)
                ("k_signal", DivineKind.CostCut), ("k_amp", DivineKind.CostCut), ("k_order", DivineKind.CostCut)),
        };

        static CharSave Rent(string charId, string[] equips, params (string card, DivineKind kind)[] divines)
        {
            var ch = CardLibrary.Character(charId);
            var s = new CharSave { charId = charId, partyName = "렌탈덱", date = "", cleared = true };
            foreach (var d in ch.Cards)
            {
                if (d.IsDerivative) continue;
                s.cards.Add(new SavedCard { id = d.Id, count = d.Copies });
                if (!d.CanEpiphany) continue;
                var pick = divines.FirstOrDefault(x => x.card == d.Id);
                s.epiphanies.Add(new SavedEpiphany { id = d.Id, epiphany = true, divine = (int)(pick.card != null ? pick.kind : DivineKind.None) });
            }
            s.equips.AddRange(equips);
            s.maxHp = ch.MaxHp + equips.Sum(id => Equipment.Get(id)?.Hp ?? 0);
            return s;
        }

        /// <summary>초강화 종류의 화면용 이름 (렌탈덱 소개)</summary>
        public static string DivineName(DivineKind k)
        {
            switch (k)
            {
                case DivineKind.Power: return "피해 +40%";
                case DivineKind.CostCut: return "코스트 -1";
                case DivineKind.DiscardCost: return "버려지면 코스트 1";
                default: return "";
            }
        }

        /// <summary>강화된 코스트가 0인 카드의 코스트 절감은 "사용 시 코스트 1 회복"으로 보여 줌</summary>
        public static string DivineName(DivineKind k, CardDef def)
        {
            if (k == DivineKind.CostCut && def != null && (def.CostEpiphany >= 0 ? def.CostEpiphany : def.Cost) == 0) return "코스트 1 회복";
            return DivineName(k);
        }

        /// <summary>
        /// 장 하나의 전투를 시작할 여정 상태. ownSaves가 null이거나 비어 있으면 렌탈덱, 아니면 그 세이브로 짠 파티 (첫 번째가 리더).
        /// 장마다 새로 만들어서 체력 · 누적 수치가 이어지지 않음
        /// </summary>
        public static RunState CreateRun(int chapter, IList<CharSave> ownSaves = null)
        {
            chapter = Math.Max(0, Math.Min(Chapters.Length - 1, chapter));
            bool rental = ownSaves == null || ownSaves.Count == 0;
            var saves = rental ? RentalSaves() : ownSaves.ToList();
            var run = RunState.FromSaveList(saves);
            run.Story = new StoryRun { Chapter = chapter, Rental = rental, Saves = saves };
            if (rental) run.UseFixedLevels(); // 렌탈덱은 숙련도 기준 단계(지금 수치)로 싸움 (2026-12-09)
            run.FixedEncounter = Chapters[chapter].BuildEncounter();
            return run;
        }
    }
}
