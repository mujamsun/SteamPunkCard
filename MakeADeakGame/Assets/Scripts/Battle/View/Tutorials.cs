using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 튜토리얼 목록 (2026-11-29). 메인 메뉴 [튜토리얼] → 목록 화면에서 고름. 모두 기본 덱 파티(카스틸★ · 콜스틴 · 마리엔 · 로제타, 시작 덱 12장).
    ///   basics   기본 전투       카드 사용 · 코스트 · 파생 카드(뽑히면 발동) · 카드 종류 · 자연 드로우 · 특성 · 리더 스킬 · 버리기 (BattleView.Tutorial, 2026-12-05 기본덱 개편에 맞춰 새로 짬)
    ///   growth   발현 · 강화 · 초강화  여정에서 카드를 모으고 키우는 법 (BattleView.Tutorial)
    ///   auto     오토 전투 · 오토 설정  AUTO 켜기, 규칙을 직접 짜서 써 보기 (BattleView.Tutorial)
    ///   journey  여정            지도 · 이벤트 · 상점 · 정비소 · 장비 · 전투 보상 (JourneyMapView.Tutorial)
    /// 튜토리얼 여정은 세이브 데이터 · 여정 기록 · 오토 설정을 남기지 않음. 끝까지 하면 완료 표시만 남음 (PlayerPrefs)
    /// </summary>
    public static class Tutorials
    {
        public const string Basics = "basics", Growth = "growth", Auto = "auto", Journey = "journey";
        public static readonly string[] All = { Basics, Growth, Auto, Journey };

        // ───────── 전투원 체험 (2026-12-08 사용자 요청) ─────────
        // id = "trial_" + 전투원 id. 그 전투원(리더)과 그 전투원의 카드 전부로 훈련장에서 상호작용 안내(CharacterGuides)를 하나씩 써 봄.
        // 위의 All(튜토리얼 목록 · 완료 수)에는 넣지 않음: 전투원 보기의 [상호작용] 탭에서 시작 (튜토리얼 목록 오른쪽 위 [전투원별 체험]으로도 감)
        const string TrialPrefix = "trial_";
        public static string TrialId(string charId) => TrialPrefix + charId;
        public static bool IsTrial(string id) => id != null && id.StartsWith(TrialPrefix);
        public static string TrialChar(string id) => IsTrial(id) ? id.Substring(TrialPrefix.Length) : null;

        static string TrialName(string id) => CardLibrary.Character(TrialChar(id))?.Name ?? "전투원";

        public static string Title(string id)
        {
            if (IsTrial(id)) return $"{TrialName(id)} 체험";
            switch (id)
            {
                case Growth: return "발현 · 강화 · 초강화";
                case Auto: return "오토 전투 · 오토 설정";
                case Journey: return "여정";
                default: return "기본 전투";
            }
        }

        public static string Desc(string id)
        {
            if (IsTrial(id)) return CharacterGuides.Of(TrialChar(id))?.Summary ?? "";
            switch (id)
            {
                case Growth: return "여정에서 카드를 1장씩 모으는 발현, 카드를 키우는 강화 · 초강화";
                case Auto: return "AUTO로 맡겨 보고, 오토 규칙을 직접 짜서 써 봐요";
                case Journey: return "지도 · 이벤트 · 상점 · 정비소 · 장비 · 전투 보상";
                default: return "카드 사용 · 코스트 · 파생 카드 · 자연 드로우 · 특성 · 리더 스킬";
            }
        }

        /// <summary>말풍선 위에 붙는 짧은 이름</summary>
        public static string Short(string id)
        {
            if (IsTrial(id)) return $"{TrialName(id)} 체험";
            switch (id)
            {
                case Growth: return "발현 · 강화";
                case Auto: return "오토";
                case Journey: return "여정";
                default: return "기본 전투";
            }
        }

        // 기본 전투는 처음 만든 키를 그대로 씀 (예전에 완료한 기록 유지)
        static string DoneKey(string id) => id == Basics ? "SteamPunkCard.TutorialDone" : "SteamPunkCard.TutorialDone." + id;
        public static bool IsDone(string id) => PlayerPrefs.GetInt(DoneKey(id), 0) == 1;
        public static int DoneCount => All.Count(IsDone);

        /// <summary>튜토리얼 완료 기록. 처음 끝낸 튜토리얼이면 튜토리얼 파티(기본덱 4명)가 숙련도 100씩 받음 (2026-12-09). 받은 숙련도를 돌려줌 (없으면 null)</summary>
        public static List<ProficiencyGain> MarkDone(string id)
        {
            if (id == null) return null;
            bool first = !IsDone(id);
            PlayerPrefs.SetInt(DoneKey(id), 1);
            PlayerPrefs.Save();
            if (!first) return null;
            LastGains = ProficiencyStore.Grant(CardLibrary.DefaultPartyIds, Proficiency.TutorialFirstClear);
            return LastGains;
        }

        /// <summary>마지막으로 튜토리얼을 처음 끝내고 받은 숙련도 (완료 화면 표시용)</summary>
        public static List<ProficiencyGain> LastGains;

        /// <summary>튜토리얼 시작: 전투 튜토리얼은 전투 화면, 여정 튜토리얼은 지도 화면으로</summary>
        public static void Start(string id)
        {
            var run = CreateRun(id);
            if (id == Journey) JourneyMapView.Open(run);
            else BattleView.StartRun(run);
        }

        /// <summary>기본 덱 파티 + 기본덱 시작 카드 (전파 증폭 · 방열 커튼 · 압력 조절 · 약점 저격)</summary>
        public static RunState CreateRun(string id)
        {
            if (IsTrial(id)) return CreateTrialRun(id);
            var picks = new Dictionary<string, string>
            {
                { CardLibrary.Cols, "k_amp" }, { CardLibrary.Mari, "m_curtain" },
                { CardLibrary.Rose, "r_tune" }, { CardLibrary.Cast, "c_shock" },
            };
            var run = RunState.NewJourney(CardLibrary.DefaultPartyIds, CardLibrary.DefaultLeaderId, picks);
            run.TutorialId = id;
            run.UseFixedLevels(); // 튜토리얼은 숙련도와 상관없이 기준 단계(지금 수치)로 (2026-12-09)
            if (id == Journey) { run.Map = JourneyTutorialMap(); run.Cogs = 150; }
            else run.FixedEncounter = Encounters.Tutorial(id == Auto ? 900 : 2400);
            return run;
        }

        /// <summary>
        /// 전투원 체험: 그 전투원이 리더, 그 전투원의 카드(필살기는 리더 스킬이라 빠짐)를 원래 장수대로 전부. 안내에 같이 나오는 전투원은 정해 둔 카드만.
        /// 적은 기본 전투 튜토리얼의 훈련장 (체험이 끝날 때까지 정해진 단계에서만 움직임)
        /// </summary>
        static RunState CreateTrialRun(string id)
        {
            string charId = TrialChar(id);
            var guide = CharacterGuides.Of(charId);
            var ids = new List<string> { charId };
            if (guide != null) ids.AddRange(guide.Partners.Keys);
            var run = RunState.FromIds(ids, charId);
            run.Owned = new Dictionary<string, int>();
            var me = run.Party.First(ch => ch.Id == charId);
            foreach (var d in me.Cards)
                if (run.InCardPool(me, d)) run.Owned[d.Id] = d.Copies;
            if (guide != null)
                foreach (var p in guide.Partners)
                    foreach (var kv in p.Value) run.Owned[kv.Key] = kv.Value;
            run.TutorialId = id;
            run.FixedEncounter = Encounters.Tutorial(3000, 600);
            return run;
        }

        /// <summary>
        /// 여정 튜토리얼 지도: 보통 지도를 만든 뒤 한 갈래만 1층 이벤트(떠돌이 기술자) → 2층 상점 → 3층 정비소로 바꿈.
        /// 나머지 칸은 그대로라 진짜 지도처럼 보이지만, 튜토리얼 동안에는 정해진 칸으로만 출발할 수 있음
        /// </summary>
        static JourneyMap JourneyTutorialMap()
        {
            var map = JourneyMap.Generate(20261129);
            var first = map.LayerNodes(0).ToList();
            var ev = first[first.Count / 2];
            ev.Kind = NodeKind.Event;
            ev.EventId = "tinker";
            var shop = map.Node(ev.Next[0]);
            shop.Kind = NodeKind.Shop;
            shop.WithShop = false;
            var ws = map.Node(shop.Next[0]);
            ws.Kind = NodeKind.Workshop;
            ws.WithShop = false;
            ws.EventId = JourneyEvents.WorkshopId;
            return map;
        }

        /// <summary>여정 튜토리얼 지도에서 정해 둔 칸 (이벤트 → 상점 → 정비소)</summary>
        public static MapNode[] JourneyPath(JourneyMap map)
        {
            var ev = map.LayerNodes(0).First(n => n.Kind == NodeKind.Event && n.EventId == "tinker");
            var shop = map.Node(ev.Next[0]);
            var ws = map.Node(shop.Next[0]);
            return new[] { ev, shop, ws };
        }
    }
}
