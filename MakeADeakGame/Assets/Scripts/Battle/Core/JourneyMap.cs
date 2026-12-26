using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle
{
    /// <summary>여정 지도의 칸 종류 (기획 문서 3-8). 상점은 2026-11-29에 추가</summary>
    public enum NodeKind { Battle, Elite, Event, Workshop, Boss, Shop }

    public class MapNode
    {
        public int Id;
        public int Layer;       // 0부터. 마지막 층은 보스 1칸
        public int Row;         // 0 = 아래, JourneyMap.Rows - 1 = 위
        public NodeKind Kind;
        public int Tier;        // 일반 전투의 난이도 (1~3)
        public int Variant;     // 같은 난이도 안의 적 구성
        public string EventId;  // 이벤트 칸: 들어가면 일어날 이벤트 (지도에서는 "?"로만 보임)
        public int Waves = 1;   // 전투 칸: 웨이브 수 (1~3)
        public int Seed;        // 전투 칸: 앞 웨이브의 적 구성을 정하는 값 (같은 칸은 항상 같은 적)
        public int Act = 1;     // 몇 막의 지도인지 (2026-11-29: 여정 = 15층 지도 × 2막)
        /// <summary>여정 전체에서 몇 번째 층인지 (0부터). 적 체력 · 공격 층 보정에 씀 (2막은 1막에 이어서)</summary>
        public int Depth => (Act - 1) * JourneyMap.Layers + Layer;
        public bool Visited;
        /// <summary>정비소 칸에 상점이 붙어 있음 (보스 직전 층): 정비 작업 1개를 고른 뒤 이어서 상점을 씀</summary>
        public bool WithShop;
        /// <summary>WithShop 칸에서 정비 작업을 끝냄 (이제 상점 차례)</summary>
        public bool WorkshopDone;
        /// <summary>상점: 처음 들어갈 때 만든 진열 (다시 열어도 같은 물건)</summary>
        public ShopState Shop;
        public readonly List<int> Next = new List<int>();

        /// <summary>지금 이 칸에서 상점 화면을 띄워야 함</summary>
        public bool InShop => Kind == NodeKind.Shop || (WithShop && WorkshopDone);

        public bool IsFight => Kind == NodeKind.Battle || Kind == NodeKind.Elite || Kind == NodeKind.Boss;
    }

    /// <summary>
    /// 갈림길 여정 지도. 15층 × 최대 5줄 (2026-11-22: 7층 × 3줄에서 늘림), 선으로 이어진 다음 층 칸으로만 이동.
    /// 층마다 칸 수가 다름: 1층 3칸 · 보통 4~5칸 · 8층은 중간 정비소 1칸 · 9층 3칸 · 14층 정비소 5칸 · 15층 보스 1칸.
    /// 어느 길로 가도 전투 5번 (1층 · 4층 · 9층 · 11층 · 보스)과 중간 정비소는 반드시 거침.
    /// UnityEngine에 의존하지 않아서 콘솔에서도 돌릴 수 있음.
    /// </summary>
    public class JourneyMap
    {
        public const int Layers = 15;
        public const int Rows = 5;
        /// <summary>중간 정비소가 있는 층 (0부터). 이 층은 1칸뿐이라 모든 길이 여기서 만남</summary>
        public const int RestLayer = 7;
        /// <summary>한 칸에서 갈 수 있는 다음 칸은 이만큼까지</summary>
        public const int MaxBranches = 3;
        public const int CogsBattle = 20, CogsElite = 40, CogsBoss = 80;
        /// <summary>여정의 막 수 (2026-11-29). 1막 보스 = 강철 증기룡, 2막 보스 = 커맨드 포지션 유닛 - CPU</summary>
        public const int ActCount = 2;
        public int Act = 1;
        /// <summary>여정 난이도 1~20 (2026-12-08, JourneyDifficulty). 다음 막 지도로 그대로 이어짐</summary>
        public int Difficulty = JourneyDifficulty.Min;
        public bool IsLastAct => Act >= ActCount;
        /// <summary>마지막 막이 아닌 막의 보스를 잡음 → 다음 막으로 갈 차례</summary>
        public bool ActCleared => BossCleared && !IsLastAct;

        public readonly List<MapNode> Nodes = new List<MapNode>();
        /// <summary>지금 서 있는 칸 (-1 = 아직 출발 전)</summary>
        public int CurrentId = -1;
        /// <summary>지금 칸의 일을 끝냈는지 (전투 = 승리, 이벤트 = 선택 완료). 끝내야 다음 칸을 고를 수 있음</summary>
        public bool CurrentCleared = true;
        /// <summary>보스를 잡은 뒤 이어서 한 연장전 횟수 (보스 체력 · 공격력 +15%씩)</summary>
        public int Overtime;
        /// <summary>이 지도 앞에 이미 지나온 칸 수 (여정이 지도 여러 장으로 이어질 때. 지금은 지도 1장이라 0). 복제 인쇄기 등장 조건에 씀</summary>
        public int NodeOffset;

        public MapNode Current => CurrentId < 0 ? null : Nodes[CurrentId];
        public MapNode Node(int id) => id >= 0 && id < Nodes.Count ? Nodes[id] : null;
        public IEnumerable<MapNode> LayerNodes(int layer) => Nodes.Where(n => n.Layer == layer);
        public bool BossCleared => Current != null && Current.Kind == NodeKind.Boss && CurrentCleared;

        // ───────── 최종 보스 (2026-11-27) ─────────
        /// <summary>보스 칸에서 강철 증기룡 대신 최종 보스(아멜칸토)와 싸우는 중</summary>
        public bool FinalBossFight;
        /// <summary>이번 여정에서 최종 보스를 쓰러뜨림 (나유시우스 합류)</summary>
        public bool FinalBossDefeated;
        /// <summary>마지막 막의 보스를 한 번이라도 잡음 = 여정 30층을 모두 돌파 (2026-11-30: 영혼석은 이때만 생김, 사용자 요청)</summary>
        public bool JourneyCleared;
        /// <summary>최종 보스에 도전할 수 있음: 강철 증기룡을 쓰러뜨렸고 아직 최종 보스를 못 이김</summary>
        public bool CanChallengeFinal => IsLastAct && BossCleared && !FinalBossDefeated && !FinalBossFight;

        /// <summary>최종 보스 전투로 들어감 (보스 칸을 다시 전투 중으로)</summary>
        public bool StartFinalBoss()
        {
            if (!CanChallengeFinal) return false;
            FinalBossFight = true;
            CurrentCleared = false;
            return true;
        }
        /// <summary>지금 몇 층인지 (1부터, 출발 전이면 0)</summary>
        public int Floor => Current == null ? 0 : Current.Layer + 1;

        /// <summary>지금 갈 수 있는 칸</summary>
        public List<MapNode> Reachable()
        {
            if (!CurrentCleared) return new List<MapNode>();
            if (Current == null) return LayerNodes(0).ToList();
            return Current.Next.Select(Node).ToList();
        }

        public bool CanEnter(MapNode n) => n != null && Reachable().Contains(n);

        /// <summary>칸에 들어감. 전투 칸이면 이어서 전투를 시작하고 (이기면 Battle이 OnBattleWon을 부름), 이벤트 칸이면 선택을 끝낸 뒤 Clear</summary>
        public bool Enter(MapNode n)
        {
            if (!CanEnter(n)) return false;
            CurrentId = n.Id;
            n.Visited = true;
            CurrentCleared = false;
            return true;
        }

        public void Clear() => CurrentCleared = true;

        /// <summary>지금 칸의 적 구성 (부를 때마다 새로 만듦)</summary>
        public Encounter CurrentEncounter() => FinalBossFight ? Encounters.FinalBoss(Difficulty) : Encounters.ForNode(Current, Overtime, Difficulty);

        /// <summary>전투 승리 보상: 톱니, 정예면 장비 1개. Battle.CheckEnd에서 부름</summary>
        public void OnBattleWon(RunState run, Random rng)
        {
            var n = Current;
            if (n == null) return;
            CurrentCleared = true;
            if (FinalBossFight) { FinalBossFight = false; FinalBossDefeated = true; }
            if (n.Kind == NodeKind.Boss && IsLastAct) JourneyCleared = true; // 30층(1막 + 2막)을 모두 돌파
            int cogs = n.Kind == NodeKind.Boss ? CogsBoss : n.Kind == NodeKind.Elite ? CogsElite : CogsBattle;
            run.Cogs += cogs;
            run.LastCogsGained = cogs;
            if (n.Kind == NodeKind.Elite && Overtime == 0) run.PendingLoot = Equipment.Roll(rng, run);
        }

        // ───────────────────────────── 생성 ─────────────────────────────
        public static JourneyMap Generate(int seed, int act = 1, int difficulty = JourneyDifficulty.Min)
        {
            var rng = new Random(seed);
            difficulty = JourneyDifficulty.Clamp(difficulty);
            var map = new JourneyMap { Act = Math.Max(1, act), NodeOffset = (Math.Max(1, act) - 1) * Layers, Difficulty = difficulty };
            JourneyDifficulty.Current = difficulty;
            var eventBag = new List<string>();

            for (int layer = 0; layer < Layers; layer++)
            {
                var rows = RowsOf(layer, rng);
                var kinds = new NodeKind[rows.Length];
                for (int i = 0; i < rows.Length; i++) kinds[i] = RollKind(layer, rng);
                Guarantee(layer, kinds, rng);
                for (int i = 0; i < rows.Length; i++) map.Add(layer, rows[i], kinds[i], TierOf(layer, rng), rng, eventBag);
            }

            for (int layer = 0; layer < Layers - 1; layer++) map.Link(layer, rng);
            return map;
        }

        /// <summary>그 층에 칸이 놓이는 줄 (아래 0 ~ 위 Rows - 1)</summary>
        static int[] RowsOf(int layer, Random rng)
        {
            int mid = Rows / 2;
            if (layer == Layers - 1 || layer == RestLayer) return new[] { mid };                 // 보스 · 중간 정비소
            if (layer == 0 || layer == RestLayer + 1) return new[] { mid - 1, mid, mid + 1 };    // 출발 직후 · 중간 정비소 직후
            if (layer == Layers - 2 || rng.Next(3) != 0) return Enumerable.Range(0, Rows).ToArray();
            int drop = rng.Next(2) == 0 ? 0 : Rows - 1;                                          // 3번에 1번은 맨 아래나 맨 위 줄이 빈 4칸
            return Enumerable.Range(0, Rows).Where(r => r != drop).ToArray();
        }

        void Add(int layer, int row, NodeKind kind, int tier, Random rng, List<string> eventBag)
        {
            var n = new MapNode { Id = Nodes.Count, Layer = layer, Row = row, Kind = kind, Tier = tier, Seed = rng.Next(1, int.MaxValue), Act = Act };
            if (kind == NodeKind.Battle) n.Variant = rng.Next(Encounters.NormalVariants);
            if (kind == NodeKind.Event)
            {
                // 같은 이벤트가 연달아 나오지 않게 주머니에서 하나씩 꺼냄
                if (eventBag.Count == 0) eventBag.AddRange(JourneyEvents.RandomIds.OrderBy(_ => rng.Next()));
                n.EventId = eventBag[eventBag.Count - 1];
                eventBag.RemoveAt(eventBag.Count - 1);
                // 복제 인쇄기 (2026-11-29): 여정 전체에서 13칸을 지난 뒤의 ? 칸에서만 5% 확률
                if (NodeOffset + layer >= JourneyEvents.PrinterFromNode && rng.NextDouble() < JourneyEvents.PrinterChance) n.EventId = "printer";
            }
            if (kind == NodeKind.Workshop) n.EventId = JourneyEvents.WorkshopId;
            if (kind == NodeKind.Workshop && layer == Layers - 2) n.WithShop = true; // 보스 직전: 정비 + 상점
            n.Waves = JourneyDifficulty.Waves(kind, WavesOf(kind, layer, rng), Difficulty); // 난이도 8부터 일반 · 정예 웨이브 +1
            Nodes.Add(n);
        }

        /// <summary>전투 칸의 웨이브 수. 일반: 1~2층 2개, 그 뒤로 2~3개 (깊을수록 3개가 많음) · 정예: 중간 정비소 전 2개, 뒤 3개 · 보스 3개</summary>
        static int WavesOf(NodeKind kind, int layer, Random rng)
        {
            switch (kind)
            {
                case NodeKind.Boss: return 3;
                case NodeKind.Elite: return layer < RestLayer ? 2 : 3;
                case NodeKind.Battle:
                    if (layer <= 1) return 2;
                    return rng.Next(10) < (layer < RestLayer ? 4 : 6) ? 3 : 2;
                default: return 1;
            }
        }

        static int TierOf(int layer, Random rng)
        {
            if (layer <= 1) return 1;
            if (layer <= 3) return 2;
            if (layer == 4) return rng.Next(2) == 0 ? 2 : 3;
            return 3;
        }

        static NodeKind RollKind(int layer, Random rng)
        {
            if (layer == Layers - 1) return NodeKind.Boss;
            if (layer == Layers - 2 || layer == RestLayer) return NodeKind.Workshop;   // 보스 직전은 전부 정비소, 중간 정비소
            switch (layer)
            {
                case 0: return NodeKind.Battle;
                case 1: return Pick(rng, (NodeKind.Battle, 5), (NodeKind.Event, 3));
                case 2: return Pick(rng, (NodeKind.Battle, 4), (NodeKind.Event, 3), (NodeKind.Workshop, 2), (NodeKind.Shop, 1));
                case 3: return Pick(rng, (NodeKind.Battle, 5), (NodeKind.Elite, 4));      // 이벤트 없음: 어느 길이든 여기서 한 번은 싸움
                case 4: return Pick(rng, (NodeKind.Battle, 4), (NodeKind.Event, 3), (NodeKind.Workshop, 1), (NodeKind.Elite, 1), (NodeKind.Shop, 1));
                case 5: return Pick(rng, (NodeKind.Battle, 4), (NodeKind.Event, 3), (NodeKind.Workshop, 2), (NodeKind.Shop, 1));
                case 6: return Pick(rng, (NodeKind.Battle, 5), (NodeKind.Event, 3), (NodeKind.Elite, 2));
                case 8: return NodeKind.Battle;                                             // 중간 정비소 직후: 반드시 싸움
                case 9: return Pick(rng, (NodeKind.Battle, 4), (NodeKind.Event, 3), (NodeKind.Workshop, 2), (NodeKind.Shop, 1));
                case 10: return Pick(rng, (NodeKind.Battle, 5), (NodeKind.Elite, 4));     // 이벤트 없음
                case 11: return Pick(rng, (NodeKind.Battle, 3), (NodeKind.Event, 3), (NodeKind.Workshop, 2), (NodeKind.Elite, 2), (NodeKind.Shop, 1));
                default: return Pick(rng, (NodeKind.Battle, 4), (NodeKind.Event, 4), (NodeKind.Elite, 1), (NodeKind.Shop, 1));
            }
        }

        /// <summary>층마다 꼭 있어야 하는 칸: 2층 전투 1칸 이상 · 4층과 11층은 정예 1칸 이상에 일반 전투도 1칸 이상</summary>
        static void Guarantee(int layer, NodeKind[] kinds, Random rng)
        {
            if (layer == 1)
            {
                if (!kinds.Contains(NodeKind.Battle)) kinds[rng.Next(kinds.Length)] = NodeKind.Battle;
            }
            else if (layer == 3 || layer == 10)
            {
                if (!kinds.Contains(NodeKind.Elite)) kinds[rng.Next(kinds.Length)] = NodeKind.Elite;
                if (kinds.All(k => k == NodeKind.Elite)) kinds[rng.Next(kinds.Length)] = NodeKind.Battle; // 정예를 피할 길도 하나는 남김
            }
        }

        static NodeKind Pick(Random rng, params (NodeKind kind, int weight)[] table)
        {
            int roll = rng.Next(table.Sum(t => t.weight));
            foreach (var t in table)
            {
                if (roll < t.weight) return t.kind;
                roll -= t.weight;
            }
            return table[0].kind;
        }

        /// <summary>
        /// 한 층의 칸들을 다음 층과 이음. 층마다 칸 수와 줄이 달라도 되고, 선이 서로 엇갈리지 않게 함.
        /// 모든 칸은 나가는 선과 들어오는 선이 하나 이상이고, 나가는 선은 MaxBranches개까지.
        /// </summary>
        void Link(int layer, Random rng)
        {
            var from = LayerNodes(layer).OrderBy(n => n.Row).ToList();
            var to = LayerNodes(layer + 1).OrderBy(n => n.Row).ToList();
            var links = new bool[from.Count, to.Count]; // [이 층의 아래에서 몇 번째, 다음 층의 아래에서 몇 번째]

            // (i → j)를 더해도 이미 있는 선과 엇갈리지 않는지
            bool Fits(int i, int j)
            {
                for (int a = 0; a < from.Count; a++)
                    for (int b = 0; b < to.Count; b++)
                        if (links[a, b] && ((a < i && b > j) || (a > i && b < j))) return false;
                return true;
            }
            int Out(int i)
            {
                int n = 0;
                for (int b = 0; b < to.Count; b++) if (links[i, b]) n++;
                return n;
            }
            int Gap(int i, int j) => Math.Abs(from[i].Row - to[j].Row);

            // 1. 칸마다 줄이 가장 가까운 다음 칸 하나 (거리가 같으면 무작위)
            for (int i = 0; i < from.Count; i++)
            {
                int at = i;
                int j = Enumerable.Range(0, to.Count).OrderBy(b => Gap(at, b)).ThenBy(_ => rng.Next()).First(b => Fits(at, b));
                links[i, j] = true;
            }
            // 2. 들어오는 선이 없는 다음 칸은, 엇갈리지 않게 이을 수 있는 칸 중 줄이 가장 가까운 칸에서
            for (int j = 0; j < to.Count; j++)
            {
                bool any = false;
                for (int i = 0; i < from.Count; i++) any |= links[i, j];
                if (any) continue;
                int at = j;
                int pick = Enumerable.Range(0, from.Count).Where(i => Fits(i, at)).OrderBy(i => Out(i)).ThenBy(i => Gap(i, at)).First();
                links[pick, j] = true;
            }
            // 3. 갈림길: 한 줄 차이 이내의 다른 칸으로 35% 확률로 선을 더함
            for (int i = 0; i < from.Count; i++)
                for (int j = 0; j < to.Count; j++)
                    if (!links[i, j] && Gap(i, j) <= 1 && Out(i) < MaxBranches && rng.NextDouble() < 0.35 && Fits(i, j)) links[i, j] = true;

            for (int i = 0; i < from.Count; i++)
                for (int j = 0; j < to.Count; j++)
                    if (links[i, j]) from[i].Next.Add(to[j].Id);
        }
    }

    // ───────────────────────────── 이벤트 ─────────────────────────────

    /// <summary>선택지를 고른 뒤 한 번 더 골라야 하는 것</summary>
    public enum EventPick { None, EpiphanyCard, CollectCard, EpiphanyMember, ReviveMember, RemoveCard, DuplicateCard, CommonMember }

    public class EventOption
    {
        public string Label;
        public string Desc;
        /// <summary>카드가 전부 강화돼서 강화가 초강화로 바뀌었을 때의 설명 (JourneyEvents.EpiCardDivine). 없으면 바뀌지 않는 선택지</summary>
        public string DivineDesc;
        public int Cost;                 // 톱니
        public EventPick Pick;
        /// <summary>(여정, 난수, 고른 것: CardDef 또는 CharacterDef) → 결과 문구</summary>
        public Func<RunState, Random, object, string> Apply;
        /// <summary>추가 조건 (없으면 톱니와 고를 대상만 확인)</summary>
        public Func<RunState, bool> Extra;

        public bool Available(RunState run) =>
            run.Cogs >= Cost && (Extra == null || Extra(run)) && (Pick == EventPick.None || JourneyEvents.Candidates(run, Pick).Count > 0);

        /// <summary>고를 수 없는 이유 (화면 표시용). 고를 수 있으면 null</summary>
        public string BlockedReason(RunState run)
        {
            if (run.Cogs < Cost) return $"톱니 부족 ({run.Cogs}/{Cost})";
            if (Pick == EventPick.EpiphanyCard || Pick == EventPick.EpiphanyMember)
            {
                if (JourneyEvents.Candidates(run, Pick).Count == 0)
                    return Pick == EventPick.EpiphanyCard && JourneyEvents.EpiCardDivine(run)
                        ? "강화 · 초강화할 수 있는 카드가 없음 (다 모은 카드만)"
                        : "강화할 수 있는 카드가 없음 (다 모은 카드만 강화)";
            }
            else if (Pick == EventPick.CollectCard)
            {
                if (JourneyEvents.Candidates(run, Pick).Count == 0) return "모을 카드가 남아 있지 않음";
            }
            else if (Pick == EventPick.ReviveMember)
            {
                if (JourneyEvents.Candidates(run, Pick).Count == 0) return "제외된 전투원 없음";
            }
            else if (Pick == EventPick.RemoveCard)
            {
                if (JourneyEvents.Candidates(run, Pick).Count == 0) return "덱에 카드가 없음";
            }
            else if (Pick == EventPick.DuplicateCard)
            {
                if (run.DuplicatesLeft <= 0) return $"이번 여정의 복제 {RunState.MaxDuplicates}번을 다 씀";
                if (JourneyEvents.Candidates(run, Pick).Count == 0) return "복제할 수 있는 카드가 없음";
            }
            if (Extra != null && !Extra(run)) return "지금은 고를 수 없음";
            return null;
        }
    }

    public class EventDef
    {
        public string Id;
        public string Title;
        public string Text;
        public List<EventOption> Options = new List<EventOption>();
    }

    /// <summary>
    /// 여정 지도의 이벤트 칸(?)과 정비소. 선택지 하나를 고르면 칸이 끝남.
    /// 강화 · 부활은 RunState의 이벤트 보상 함수를 그대로 씀 (기획 문서 3-7 "이벤트 보상").
    /// </summary>
    public static class JourneyEvents
    {
        public const string WorkshopId = "workshop";
        public const float WorkshopHeal = 0.30f, SpringHeal = 0.25f, OverloadLoss = 0.15f;
        /// <summary>아무것도 하지 않고 지나치면 받는 톱니 (2026-11-29)</summary>
        public const int PassCogs = 15;

        static EventOption Pass(string label = "지나간다") => new EventOption
        {
            Label = label, Desc = $"아무것도 하지 않음 · 톱니 +{PassCogs}",
            Apply = (run, rng, pick) => { run.Cogs += PassCogs; return $"그냥 지나갔다. 톱니 +{PassCogs}"; },
        };

        /// <summary>? 칸에서 나오는 이벤트</summary>
        public static readonly string[] RandomIds = { "tinker", "cargo", "spring", "broker", "overload", "archive", "scrapper", "deal" };
        /// <summary>복제 인쇄기: 주머니에 넣지 않고, 여정 전체에서 이 칸 수를 지난 뒤의 ? 칸에서 확률로만 나옴</summary>
        public const int PrinterFromNode = 13;
        public const double PrinterChance = 0.05;
        public const float PrinterLoss = 0.13f;
        public const int PrinterCurses = 4;
        public const int DealCogs = 130;

        public static EventDef Get(string id)
        {
            switch (id)
            {
                case WorkshopId: return Workshop();
                case "tinker": return Tinker();
                case "cargo": return Cargo();
                case "spring": return Spring();
                case "broker": return Broker();
                case "overload": return Overload();
                case "archive": return Archive();
                case "scrapper": return Scrapper();
                case "printer": return Printer();
                case "deal": return Deal();
                default: return null;
            }
        }

        /// <summary>고를 대상 목록 (CardDef 또는 CharacterDef)</summary>
        public static List<object> Candidates(RunState run, EventPick pick)
        {
            switch (pick)
            {
                case EventPick.EpiphanyCard:
                    // 강화할 카드가 다 강화돼 있으면 초강화할 카드 (2026-12-08 사용자 요청)
                    return (EpiCardDivine(run) ? run.DivineCandidates() : run.EpiphanyCandidates())
                        .Where(d => !run.IsExcluded(run.OwnerOf(d))).Cast<object>().ToList();
                case EventPick.CollectCard:
                    return run.ActiveParty().SelectMany(ch => run.IncompleteCards(ch.Id)).Cast<object>().ToList();
                case EventPick.EpiphanyMember:
                    if (EpiCardDivine(run)) // 전부 강화됨 → 그 전투원의 카드 무작위 초강화
                        return run.ActiveParty().Where(ch => ActiveDivineCandidates(run, ch.Id).Count > 0).Cast<object>().ToList();
                    return run.ActiveParty().Where(ch => run.EpiphanyCandidates(ch.Id).Count > 0).Cast<object>().ToList();
                case EventPick.ReviveMember:
                    return run.ExcludedParty().Cast<object>().ToList();
                case EventPick.RemoveCard:
                    return run.DeckCards().Cast<object>().ToList();
                case EventPick.DuplicateCard:
                    return run.DuplicateCandidates().Cast<object>().ToList();
                case EventPick.CommonMember:
                    return run.ActiveParty().Cast<object>().ToList();
                default:
                    return new List<object>();
            }
        }

        /// <summary>선택지를 실행하고 결과 문구를 돌려줌. 톱니를 내고, 지도 칸을 끝냄</summary>
        public static string Choose(RunState run, EventOption opt, object pick, Random rng)
        {
            if (opt == null || !opt.Available(run)) return null;
            run.Cogs -= opt.Cost;
            string result = opt.Apply(run, rng, pick);
            var cur = run.Map?.Current;
            if (cur != null && cur.WithShop && !cur.WorkshopDone) cur.WorkshopDone = true; // 보스 직전 정비소: 이어서 상점 (상점을 나가야 칸이 끝남)
            else run.Map?.Clear();
            return result;
        }

        // ───────── 공용 효과 ─────────
        /// <summary>
        /// "카드 1종을 골라 강화" 선택지가 초강화로 바뀌었는지 (2026-12-08 사용자 요청):
        /// 참전 중인 전투원의 다 모은 카드가 전부 강화돼 있으면, 그 선택지는 고른 카드를 초강화 (종류는 다음 전투 시작 때 고름)
        /// </summary>
        public static bool EpiCardDivine(RunState run) =>
            !run.EpiphanyCandidates().Any(d => !run.IsExcluded(run.OwnerOf(d)));

        /// <summary>강화 선택지가 지금 초강화로 바뀌어 있는지 (화면에서 설명 색을 바꿀 때)</summary>
        public static bool IsDivineNow(RunState run, EventOption opt) =>
            (opt.Pick == EventPick.EpiphanyCard || opt.DivineDesc != null) && EpiCardDivine(run);

        /// <summary>선택지 설명 (화면용). 강화 선택지가 초강화로 바뀌었으면 그 설명</summary>
        public static string DescOf(RunState run, EventOption opt) =>
            !IsDivineNow(run, opt) ? opt.Desc
            : opt.DivineDesc ?? "카드가 전부 강화돼 있음 → 다 모은 카드 1종을 골라 초강화 (초강화 종류는 다음 전투 시작 때 고름)";

        /// <summary>초강화를 받을 수 있는 참전 전투원 카드 (ownerId를 주면 그 전투원 카드만)</summary>
        public static List<CardDef> ActiveDivineCandidates(RunState run, string ownerId = null) =>
            run.DivineCandidates().Where(d => (ownerId == null || d.Owner == ownerId) && !run.IsExcluded(run.OwnerOf(d))).ToList();

        /// <summary>
        /// 무작위 강화 1종. 참전 전투원 카드가 전부 강화돼 있으면 무작위 초강화 (EpiCardDivine, 2026-12-08 사용자 요청).
        /// ownerId를 주면 그 전투원 카드만. 결과 문구용 이름 ("○○ 강화" / "○○ 초강화"), 없으면 null
        /// </summary>
        static string GrantRandomUpgrade(RunState run, Random rng, string ownerId = null)
        {
            if (EpiCardDivine(run))
            {
                var pool = ActiveDivineCandidates(run, ownerId);
                if (pool.Count == 0) return null;
                var d = pool[rng.Next(pool.Count)];
                return run.GrantDivine(d) ? d.Name + " 초강화" : null;
            }
            var def = ownerId != null ? run.GrantCombatantEpiphany(ownerId, rng) : run.GrantRandomCardEpiphany(rng);
            return def != null ? def.Name + " 강화" : null;
        }

        static string EpiCard(RunState run, Random rng, object pick)
        {
            var def = pick as CardDef;
            if (def != null && run.EpiState(def).Epiphany) // 이미 강화된 카드 = 초강화 (EpiCardDivine)
                return run.GrantDivine(def) ? $"{def.Name} 초강화! (종류는 다음 전투에서 선택)" : "초강화할 카드가 없었다.";
            return def != null && run.GrantCardEpiphany(def) ? $"{def.Name} 강화!" : "강화할 카드가 없었다.";
        }

        static string Collect(RunState run, Random rng, object pick)
        {
            var def = pick as CardDef;
            if (def == null || !run.CollectCard(def)) return "모을 카드가 없었다.";
            return run.IsComplete(def)
                ? $"{def.Name} {def.Copies}/{def.Copies}장 · 다 모음! 이제 강화를 받을 수 있어요."
                : $"{def.Name} 1장 획득 ({run.OwnedCount(def)}/{def.Copies}장)";
        }

        static string Loot(RunState run, Random rng)
        {
            run.PendingLoot = Equipment.Roll(rng, run);
            return $"장비 발견: {run.PendingLoot.Name}";
        }

        // ───────── 정비소 ─────────
        static EventDef Workshop() => new EventDef
        {
            Id = WorkshopId, Title = "정비소",
            Text = "증기 배관이 얽힌 작은 정비소. 한 가지 작업만 맡길 시간이 있다.",
            Options =
            {
                new EventOption
                {
                    Label = "수리",
                    Desc = $"참전 중인 전투원 체력 {WorkshopHeal * 100:0}% 회복 · 제외된 전투원은 체력 {RunState.ReviveHpRatio * 100:0}%로 복귀",
                    Apply = (run, rng, pick) =>
                    {
                        int healed = run.HealActive(WorkshopHeal); // 먼저 회복하고 복귀시켜서, 복귀한 전투원은 10% 그대로
                        int back = 0;
                        foreach (var ch in run.ExcludedParty()) if (run.Revive(ch)) back++;
                        return $"수리 완료: 체력 {healed} 회복" + (back > 0 ? $" · 전투원 {back}명 복귀" : "");
                    },
                },
                new EventOption { Label = "개조", Desc = "다 모은 카드 1종을 골라 강화", Pick = EventPick.EpiphanyCard, Apply = EpiCard },
                new EventOption
                {
                    Label = "부품 조립", Cost = 60, Desc = "장비 1개 획득",
                    Apply = (run, rng, pick) => Loot(run, rng),
                },
                Pass(),
            },
        };

        // ───────── ? 칸 ─────────
        static EventDef Tinker() => new EventDef
        {
            Id = "tinker", Title = "떠돌이 기술자",
            Text = "공구 가방을 멘 기술자가 길을 막고 선다. \"카드 한 종류, 손봐 드릴까? 아니면 남는 부품이라도 가져가.\"",
            Options =
            {
                new EventOption { Label = "카드를 맡긴다", Desc = "다 모은 카드 1종을 골라 강화", Pick = EventPick.EpiphanyCard, Apply = EpiCard },
                new EventOption { Label = "부품을 받는다", Desc = "톱니 +40", Apply = (run, rng, pick) => { run.Cogs += 40; return "톱니 +40"; } },
                Pass(),
            },
        };

        static EventDef Cargo() => new EventDef
        {
            Id = "cargo", Title = "버려진 화물칸",
            Text = "선로 옆에 탈선한 화물칸이 누워 있다. 자물쇠는 녹슬었지만 안에서 무언가 반짝인다.",
            Options =
            {
                new EventOption { Label = "화물칸을 뒤진다", Desc = "장비 1개 획득", Apply = (run, rng, pick) => Loot(run, rng) },
                new EventOption { Label = "고철만 챙긴다", Desc = "톱니 +45", Apply = (run, rng, pick) => { run.Cogs += 45; return "톱니 +45"; } },
                Pass(),
            },
        };

        static EventDef Spring() => new EventDef
        {
            Id = "spring", Title = "증기 온천",
            Text = "터진 배관에서 따뜻한 증기가 피어오른다. 잠깐 쉬어 가기 좋은 곳이다.",
            Options =
            {
                new EventOption
                {
                    Label = "쉬어 간다", Desc = $"참전 중인 전투원 체력 {SpringHeal * 100:0}% 회복",
                    Apply = (run, rng, pick) => $"체력 {run.HealActive(SpringHeal)} 회복",
                },
                new EventOption
                {
                    Label = "쓰러진 동료를 깨운다", Desc = $"제외된 전투원 1명이 체력 {RunState.ReviveHpRatio * 100:0}%로 복귀",
                    Pick = EventPick.ReviveMember,
                    Apply = (run, rng, pick) =>
                    {
                        var ch = pick as CharacterDef;
                        return ch != null && run.Revive(ch) ? $"{ch.Name} 복귀 (체력 {run.StartHp(ch)})" : "깨울 동료가 없었다.";
                    },
                },
                Pass(),
            },
        };

        static EventDef Broker() => new EventDef
        {
            Id = "broker", Title = "암시장 중개상",
            Text = "외투 안쪽에 설계도를 주렁주렁 매단 중개상. \"톱니만 있으면 뭐든 구해 드리지.\"",
            Options =
            {
                new EventOption { Label = "설계도를 산다", Cost = 40, Desc = "아직 다 모으지 못한 카드 1장을 골라 획득", Pick = EventPick.CollectCard, Apply = Collect },
                new EventOption
                {
                    Label = "특별 개조를 맡긴다", Cost = 60, Desc = "전투원 1명을 골라, 그 전투원의 카드 1종 무작위 강화", Pick = EventPick.EpiphanyMember,
                    DivineDesc = "카드가 전부 강화돼 있음 → 전투원 1명을 골라, 그 전투원의 카드 1종 무작위 초강화 (초강화 종류는 다음 전투 시작 때 고름)",
                    Apply = (run, rng, pick) =>
                    {
                        var ch = pick as CharacterDef;
                        var got = ch == null ? null : GrantRandomUpgrade(run, rng, ch.Id);
                        return got == null ? "강화할 카드가 없었다."
                            : $"{ch.Name}의 {got}!" + (got.EndsWith("초강화") ? " (종류는 다음 전투에서 선택)" : "");
                    },
                },
                new EventOption
                {
                    Label = "공용 설계도를 산다", Cost = 50, Desc = "공용 카드 1장(무작위)을 고른 전투원의 카드로 추가", Pick = EventPick.CommonMember,
                    Apply = (run, rng, pick) =>
                    {
                        var ch = pick as CharacterDef;
                        if (ch == null) return "받을 전투원이 없었다.";
                        var id = CardLibrary.CommonIds[rng.Next(CardLibrary.CommonIds.Length)];
                        run.AddCommonCard(id, ch.Id);
                        return $"{CardLibrary.Common(id).Name} → {ch.Name}의 카드로 추가";
                    },
                },
                Pass(),
            },
        };

        static EventDef Overload() => new EventDef
        {
            Id = "overload", Title = "과부하 실험 장치",
            Text = "누군가 두고 간 실험 장치가 위태롭게 떨고 있다. 레버를 당기면 무슨 일이든 일어날 것 같다.",
            Options =
            {
                new EventOption
                {
                    Label = "레버를 당긴다",
                    Desc = $"참전 중인 전투원 모두 지금 체력의 {OverloadLoss * 100:0}%를 잃음 (쓰러지지 않음) · 무작위 카드 2종 강화 (강화할 카드가 다 떨어지면 나머지는 초강화)",
                    DivineDesc = $"참전 중인 전투원 모두 지금 체력의 {OverloadLoss * 100:0}%를 잃음 (쓰러지지 않음) · 카드가 전부 강화돼 있음 → 무작위 카드 2종 초강화 (초강화 종류는 다음 전투 시작 때 고름)",
                    Extra = run => EpiCardDivine(run) ? ActiveDivineCandidates(run).Count > 0 : run.EpiphanyCandidates().Count > 0,
                    Apply = (run, rng, pick) =>
                    {
                        int lost = run.DamageActive(OverloadLoss);
                        var names = new List<string>();
                        for (int i = 0; i < 2; i++) // 하나씩: 마지막 강화 카드를 강화한 뒤 두 번째는 초강화가 될 수 있음
                        {
                            var got = GrantRandomUpgrade(run, rng);
                            if (got != null) names.Add(got);
                        }
                        return $"체력 {lost} 잃음 · " + (names.Count > 0 ? string.Join(", ", names) + "!" + (names.Any(s => s.EndsWith("초강화")) ? " (초강화 종류는 다음 전투에서 선택)" : "") : "강화할 카드가 없었다.");
                    },
                },
                Pass("건드리지 않는다"),
            },
        };

        static EventDef Archive() => new EventDef
        {
            Id = "archive", Title = "설계 도면 보관소",
            Text = "먼지 쌓인 서랍마다 오래된 설계 도면이 가득하다. 쓸 만한 것을 찾을 시간은 많지 않다.",
            Options =
            {
                new EventOption
                {
                    Label = "도면을 찾는다", Desc = "아직 다 모으지 못한 카드 중 무작위 2장 획득",
                    Extra = run => Candidates(run, EventPick.CollectCard).Count > 0,
                    Apply = (run, rng, pick) =>
                    {
                        var names = new List<string>();
                        for (int i = 0; i < 2; i++)
                        {
                            var pool = Candidates(run, EventPick.CollectCard);
                            if (pool.Count == 0) break;
                            var def = (CardDef)pool[rng.Next(pool.Count)];
                            if (run.CollectCard(def)) names.Add($"{def.Name} ({run.OwnedCount(def)}/{def.Copies})");
                        }
                        return names.Count > 0 ? "획득: " + string.Join(", ", names) : "쓸 만한 도면이 없었다.";
                    },
                },
                new EventOption { Label = "서랍 속 부품을 챙긴다", Desc = "톱니 +30", Apply = (run, rng, pick) => { run.Cogs += 30; return "톱니 +30"; } },
                Pass(),
            },
        };

        // ───────── 카드 제거 · 복제 · 저주 (2026-11-29) ─────────
        static EventDef Scrapper() => new EventDef
        {
            Id = "scrapper", Title = "고철 분쇄기",
            Text = "녹슨 분쇄기가 덜컹거리며 돌아간다. 필요 없는 설계도 한 장쯤은 갈아 버려도 될 것 같다.",
            Options =
            {
                new EventOption
                {
                    Label = "카드를 갈아 버린다", Desc = "여정 덱에서 카드 1장을 골라 제거 (무료)", Pick = EventPick.RemoveCard,
                    Apply = (run, rng, pick) =>
                    {
                        var def = pick as CardDef;
                        return def != null && run.RemoveCard(def) ? $"{def.Name} 1장 제거 (남은 {run.OwnedCount(def)}장)" : "갈아 버릴 카드가 없었다.";
                    },
                },
                new EventOption
                {
                    Label = "저주를 갈아 버린다", Desc = "저주받은 톱니 1장 제거",
                    Extra = run => run.CurseCount > 0,
                    Apply = (run, rng, pick) => run.RemoveCard(CardLibrary.Curse) ? $"저주 1장 제거 (남은 저주 {run.CurseCount}장)" : "저주가 없었다.",
                },
                Pass(),
            },
        };

        static EventDef Printer() => new EventDef
        {
            Id = "printer", Title = "복제 인쇄기",
            Text = "검은 증기를 내뿜는 거대한 인쇄기. 무엇이든 똑같이 찍어 내지만, 그 대가는 결코 가볍지 않다.",
            Options =
            {
                new EventOption
                {
                    Label = "인쇄기를 돌린다",
                    Desc = $"참전 중인 전투원 모두 최대 체력의 {PrinterLoss * 100:0}%를 잃음 (쓰러지지 않음) · 저주 {PrinterCurses}장 추가 · 카드 1장 복제 (원래 장수를 넘길 수 있음, 필살기 제외)",
                    Pick = EventPick.DuplicateCard,
                    Apply = (run, rng, pick) =>
                    {
                        var def = pick as CardDef;
                        if (def == null || !run.DuplicateCard(def)) return "복제할 카드가 없었다.";
                        int lost = run.DamageActiveMax(PrinterLoss);
                        run.AddCurse(PrinterCurses);
                        return $"{def.Name} 복제! ({run.OwnedCount(def)}장 · 여정 복제 {run.DuplicatesUsed}/{RunState.MaxDuplicates}) · 체력 {lost} 잃음 · 저주 {PrinterCurses}장";
                    },
                },
                Pass(),
            },
        };

        static EventDef Deal() => new EventDef
        {
            Id = "deal", Title = "수상한 거래",
            Text = "그림자 속에서 낮은 목소리가 들린다. \"좋은 물건이 있지. 값은... 조금 불길한 걸로 받겠네.\"",
            Options =
            {
                new EventOption
                {
                    Label = "장비 상자를 받는다", Desc = "장비 2개 획득 · 저주 1장 추가",
                    Apply = (run, rng, pick) =>
                    {
                        var a = Equipment.Roll(rng, run);
                        if (run.PendingLoot == null) run.PendingLoot = a; else run.LootQueue.Add(a);
                        var b = Equipment.Roll(rng, run); // 첫 장비는 이미 얻은 것으로 기록돼서 겹치지 않음
                        run.LootQueue.Add(b);
                        run.AddCurse(1);
                        return $"장비 발견: {a.Name}, {b.Name} · 저주 1장";
                    },
                },
                new EventOption
                {
                    Label = "금지된 개조를 받는다", Desc = "다 모은 카드 무작위 2종 초강화 (강화도 함께, 초강화 종류는 다음 전투 시작 때 고름) · 저주 1장 추가",
                    Extra = run => run.DivineCandidates().Count > 0,
                    Apply = (run, rng, pick) =>
                    {
                        var names = new List<string>();
                        for (int i = 0; i < 2; i++)
                        {
                            var pool = run.DivineCandidates();
                            if (pool.Count == 0) break;
                            var def = pool[rng.Next(pool.Count)];
                            if (run.GrantDivine(def)) names.Add(def.Name);
                        }
                        run.AddCurse(1);
                        return (names.Count > 0 ? string.Join(", ", names) + " 초강화! (종류는 다음 전투에서 선택)" : "개조할 카드가 없었다.") + " · 저주 1장";
                    },
                },
                new EventOption
                {
                    Label = "톱니 꾸러미를 받는다", Desc = $"톱니 +{DealCogs} · 저주 1장 추가",
                    Apply = (run, rng, pick) => { run.Cogs += DealCogs; run.AddCurse(1); return $"톱니 +{DealCogs} · 저주 1장"; },
                },
                Pass(),
            },
        };
    }

    // ───────────────────────────── 상점 (2026-11-29) ─────────────────────────────

    public enum ShopItemKind { Card, Equip, Remove, Duplicate, Common }

    public class ShopItem
    {
        public ShopItemKind Kind;
        public CardDef Card;   // Card: 진열된 카드
        public EquipDef Equip; // Equip: 진열된 장비
        public int Price;
        public bool Discount;  // 첫 번째 진열 상품 반값
        public bool Sold;
        /// <summary>제거 · 복제: 살 때 덱의 카드를 골라야 함</summary>
        public bool NeedsPick => Kind == ShopItemKind.Remove || Kind == ShopItemKind.Duplicate || Kind == ShopItemKind.Common;
    }

    public class ShopState
    {
        /// <summary>들어올 때 받은 서비스 톱니</summary>
        public int Service;
        public readonly List<ShopItem> Items = new List<ShopItem>();
    }

    /// <summary>
    /// 상점 칸 (기획 문서 3-8 "상점: 카드 구매, 제거"). 2026-11-29 사용자 지정 규칙:
    /// · 들어가면 서비스로 톱니 20 + (지나온 칸 수)
    /// · 아직 다 모으지 못한 카드 또는 장비 4개 진열 (같은 물건 두 번 없음), 가격 20 + (지나온 칸 수), 첫 번째 진열 상품은 반값 (내림)
    /// · 카드 1장 제거: 상점마다 1번, 가격 15 × (지금까지 상점에서 제거한 횟수), 제한 없이 아무 카드나
    /// · 카드 복제: 여정 동안 단 한 번 3% 확률로 진열, 가격 = 서비스를 받은 뒤 가진 톱니 전부. 필살기(리더 카드)는 복제 불가, 원래 장수는 넘길 수 있음
    ///   (복제는 어디서 하든 여정당 RunState.MaxDuplicates번까지)
    /// · 톱니가 남는 만큼 여러 개 살 수 있고, [나가기]를 눌러야 칸이 끝남
    /// </summary>
    public static class JourneyShop
    {
        public const int ServiceBase = 20, PriceBase = 20, RemoveStep = 15, StockCount = 4;
        public const double DuplicateChance = 0.03;

        /// <summary>지금 칸에 오기 전까지 지나온 칸 수</summary>
        public static int NodesPassed(JourneyMap map) => map == null ? 0 : Math.Max(0, map.Nodes.Count(n => n.Visited) - 1);

        /// <summary>상점에 들어감. 처음이면 서비스 톱니를 주고 진열을 만듦 (같은 칸을 다시 열면 그대로)</summary>
        public static ShopState Enter(RunState run, MapNode node, Random rng)
        {
            if (node.Shop != null) return node.Shop;
            int passed = NodesPassed(run.Map);
            var shop = new ShopState { Service = ServiceBase + passed };
            node.Shop = shop;
            run.Cogs += shop.Service;
            int price = PriceBase + passed;

            var cards = run.ActiveParty().SelectMany(ch => run.IncompleteCards(ch.Id)).Distinct()
                .Concat(CardLibrary.CommonIds.Select(id => CardLibrary.Common(id))) // 공용 카드도 같은 칸에 진열 (2026-11-29)
                .OrderBy(_ => rng.Next()).ToList();
            var gear = run.FreshEquipPool().OrderBy(_ => rng.Next()).ToList(); // 이번 여정에서 얻은 적 없는 장비 먼저

            for (int i = 0; i < StockCount && (cards.Count > 0 || gear.Count > 0); i++)
            {
                bool card = cards.Count > 0 && (gear.Count == 0 || rng.Next(2) == 0);
                var item = new ShopItem { Kind = !card ? ShopItemKind.Equip : cards[0].IsCommon ? ShopItemKind.Common : ShopItemKind.Card, Price = price };
                if (card) { item.Card = cards[0]; cards.RemoveAt(0); }
                else { item.Equip = gear[0]; gear.RemoveAt(0); }
                shop.Items.Add(item);
            }
            if (shop.Items.Count > 0) { shop.Items[0].Discount = true; shop.Items[0].Price = price / 2; }

            shop.Items.Add(new ShopItem { Kind = ShopItemKind.Remove, Price = RemoveStep * run.ShopRemovals });
            if (!run.DuplicateOfferSeen && run.DuplicatesLeft > 0 && rng.NextDouble() < DuplicateChance)
            {
                run.DuplicateOfferSeen = true;
                shop.Items.Add(new ShopItem { Kind = ShopItemKind.Duplicate, Price = run.Cogs });
            }
            return shop;
        }

        /// <summary>제거 · 복제 상품에서 고를 수 있는 카드</summary>
        public static List<CardDef> PickCandidates(RunState run, ShopItem item) =>
            item.Kind == ShopItemKind.Remove ? run.DeckCards()
            : item.Kind == ShopItemKind.Duplicate ? run.DuplicateCandidates()
            : new List<CardDef>();

        /// <summary>살 수 없는 이유 (화면 표시용). 살 수 있으면 null</summary>
        public static string BlockedReason(RunState run, ShopItem item)
        {
            if (item.Sold) return item.Kind == ShopItemKind.Remove ? "이 상점에서는 이미 제거함" : "판매 완료";
            if (run.Cogs < item.Price) return $"톱니 부족 ({run.Cogs}/{item.Price})";
            switch (item.Kind)
            {
                case ShopItemKind.Card: return run.IsComplete(item.Card) ? "이미 다 모은 카드" : null;
                case ShopItemKind.Common: return run.ActiveParty().Count == 0 ? "붙일 전투원이 없음" : null;
                case ShopItemKind.Equip: return run.PendingLoot != null ? "먼저 얻은 장비를 정리하세요" : null;
                case ShopItemKind.Remove: return run.DeckCards().Count == 0 ? "덱에 카드가 없음" : null;
                case ShopItemKind.Duplicate:
                    if (run.DuplicatesLeft <= 0) return $"이번 여정의 복제 {RunState.MaxDuplicates}번을 다 씀";
                    return run.DuplicateCandidates().Count == 0 ? "복제할 수 있는 카드가 없음" : null;
            }
            return null;
        }

        /// <summary>상품을 삼. 제거 · 복제는 pick(덱의 카드)이 필요. 장비는 RunState.PendingLoot로 들어가고 화면이 장착 창을 띄움. 실패하면 null</summary>
        public static string Buy(RunState run, ShopItem item, CardDef pick = null, CharacterDef member = null)
        {
            if (item == null || BlockedReason(run, item) != null) return null;
            string result;
            switch (item.Kind)
            {
                case ShopItemKind.Card:
                    if (!run.CollectCard(item.Card)) return null;
                    result = run.IsComplete(item.Card)
                        ? $"{item.Card.Name} {item.Card.Copies}/{item.Card.Copies}장 · 다 모음! 이제 강화를 받을 수 있어요."
                        : $"{item.Card.Name} 1장 획득 ({run.OwnedCount(item.Card)}/{item.Card.Copies}장)";
                    break;
                case ShopItemKind.Equip:
                    run.PendingLoot = item.Equip;
                    run.EquipSeen.Add(item.Equip.Id);
                    result = $"장비 구매: {item.Equip.Name}";
                    break;
                case ShopItemKind.Common:
                    if (member == null || !run.ActiveParty().Contains(member)) return null;
                    run.AddCommonCard(item.Card.Id, member.Id);
                    result = $"{item.Card.Name} → {member.Name}의 카드로 추가";
                    break;
                case ShopItemKind.Remove:
                    if (!run.RemoveCard(pick)) return null;
                    run.ShopRemovals++;
                    result = $"{pick.Name} 1장 제거 (남은 {run.OwnedCount(pick)}장)";
                    break;
                case ShopItemKind.Duplicate:
                    if (!run.DuplicateCard(pick)) return null;
                    result = $"{pick.Name} 복제! ({run.OwnedCount(pick)}장 · 이번 여정 복제 {run.DuplicatesUsed}/{RunState.MaxDuplicates})";
                    break;
                default: return null;
            }
            run.Cogs -= item.Price;
            item.Sold = true;
            return result;
        }

        /// <summary>상점을 나감 (칸이 끝남)</summary>
        public static void Leave(RunState run) => run.Map?.Clear();

        /// <summary>
        /// 자동 진행 (콘솔 시뮬레이션 · 여정 점검): 들어가서 살 수 있는 카드 · 장비를 앞에서부터 사고 나감. 제거 · 복제는 하지 않음.
        /// 산 장비는 onLoot로 바로 처리 (장착 또는 추출)
        /// </summary>
        public static void AutoVisit(RunState run, MapNode node, Random rng, Action<EquipDef> onLoot)
        {
            var shop = Enter(run, node, rng);
            foreach (var item in shop.Items)
            {
                if (item.NeedsPick || BlockedReason(run, item) != null) continue;
                if (Buy(run, item) == null) continue;
                if (item.Kind == ShopItemKind.Equip && run.PendingLoot != null)
                {
                    var loot = run.PendingLoot;
                    run.PendingLoot = null;
                    onLoot?.Invoke(loot);
                }
            }
            Leave(run);
        }
    }
}
