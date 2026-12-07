using System;
using System.Collections.Generic;
using System.Linq;

namespace SteamPunkCard.Battle
{
    /// <summary>저장된 파티 1개: 이름, 파티원 4명, 리더, 이 파티 전용 오토 설정</summary>
    [Serializable]
    public class PartyPreset
    {
        public string name = "";
        public List<string> members = new List<string>();
        public string leader = "";
        /// <summary>전투원마다 기본 카드 외에 고른 시작 카드 1장 (카드 id, 파티원 1명당 1개)</summary>
        public List<string> picks = new List<string>();
        public AutoPresetBook auto = new AutoPresetBook();

        public bool IsEmpty => members == null || members.Count == 0;
        public bool IsComplete => members != null && members.Count == PartyBook.PartySize && members.Contains(leader);

        public void Normalize()
        {
            if (members == null) members = new List<string>();
            members = members.Where(id => CardLibrary.Character(id) != null).Distinct().Take(PartyBook.PartySize).ToList();
            if (!members.Contains(leader)) leader = members.Count > 0 ? members[0] : "";
            if (picks == null) picks = new List<string>();
            // 파티원마다 고를 수 있는 카드 1장만 남기고, 없으면 첫 후보로
            var fixedPicks = new List<string>();
            foreach (var id in members)
            {
                var options = EligiblePicks(id, leader);
                var cur = picks.FirstOrDefault(p => options.Any(o => o.Id == p));
                if (cur == null && options.Count > 0)
                {
                    string preferred = CardLibrary.Character(id)?.DefaultPickId;
                    cur = options.Any(o => o.Id == preferred) ? preferred : options[0].Id;
                }
                if (cur != null) fixedPicks.Add(cur);
            }
            picks = fixedPicks;
            if (auto == null) auto = new AutoPresetBook();
            auto.EnsureSlots();
        }

        /// <summary>시작 카드로 고를 수 있는 카드: 기본 카드, 파생 카드, (리더라면) 리더 카드를 뺀 나머지</summary>
        public static List<CardDef> EligiblePicks(string charId, string leaderId)
        {
            var ch = CardLibrary.Character(charId);
            if (ch == null) return new List<CardDef>();
            return ch.Cards.Where(d => !d.IsDerivative && d.Id != ch.BasicCardId && !(charId == leaderId && d.IsLeaderCard)).ToList();
        }

        public string PickOf(string charId)
        {
            var options = EligiblePicks(charId, leader);
            return picks.FirstOrDefault(p => options.Any(o => o.Id == p));
        }

        public void SetPick(string charId, string cardId)
        {
            var options = EligiblePicks(charId, leader);
            if (options.All(o => o.Id != cardId)) return;
            picks.RemoveAll(p => options.Any(o => o.Id == p));
            picks.Add(cardId);
        }

        public void Add(string id)
        {
            if (members.Contains(id) || members.Count >= PartyBook.PartySize) return;
            members.Add(id);
            if (string.IsNullOrEmpty(leader)) leader = id;
        }

        public void Remove(string id)
        {
            members.Remove(id);
            if (leader == id) leader = members.Count > 0 ? members[0] : "";
        }

        public void FillDefault()
        {
            members = CardLibrary.DefaultPartyIds.ToList();
            leader = CardLibrary.DefaultLeaderId;
            picks = CardLibrary.DefaultPartyPicks.ToList(); // 나머지 전투원의 시작 카드는 Normalize가 첫 후보로 채움
        }

        /// <summary>2026-11-20 이전의 기본덱 그대로인 파티 (이름 기본덱 · 나유시우스 리더 · 로제타 · 마리엔 · 카스틸)</summary>
        public bool IsLegacyDefault =>
            name == PartyBook.DefaultPartyName && leader == CardLibrary.Nayu && members != null
            && members.Count == CardLibrary.LegacyDefaultPartyIds.Length && CardLibrary.LegacyDefaultPartyIds.All(members.Contains);

        /// <summary>2026-11-21 이전의 기본덱 그대로인 파티 (이름 기본덱 · 콜스틴 리더 · 마리엔 · 로제타 · 카스틸)</summary>
        public bool IsColstinLedDefault =>
            name == PartyBook.DefaultPartyName && leader == CardLibrary.Cols && members != null
            && members.Count == CardLibrary.DefaultPartyIds.Length && CardLibrary.DefaultPartyIds.All(members.Contains);

        /// <summary>
        /// 이 파티로 새 여정을 만듦 (리더가 맨 앞).
        /// prototype이면 전투 프로토타입 (모든 카드를 장수대로), 아니면 정식 여정 (기본 카드 + 고른 카드 1장)
        /// </summary>
        public RunState CreateRun(int slot, bool prototype)
        {
            Normalize();
            var ordered = members.OrderBy(id => id == leader ? 0 : 1).ToList();
            if (prototype) return RunState.FromIds(ordered, leader, slot);
            var pickMap = new Dictionary<string, string>();
            foreach (var id in members) { var p = PickOf(id); if (p != null) pickMap[id] = p; }
            return RunState.NewJourney(ordered, leader, pickMap, slot);
        }
    }

    /// <summary>저장 파티 20개 + 마지막으로 고른 파티</summary>
    [Serializable]
    public class PartyBook
    {
        public const int SlotCount = 20;
        public const int PartySize = 4;
        public const string DefaultPartyName = "기본덱";

        /// <summary>지금 기본덱 구성의 판 번호. 기본덱이 바뀌면 올림 (저장된 예전 기본덱을 한 번만 새 구성으로 옮김)</summary>
        public const int CurrentDefaultVersion = 3; // 3: 기본덱 리더 콜스틴 → 카스틸 (2026-11-21)

        public List<PartyPreset> parties = new List<PartyPreset>();
        public int selected;
        /// <summary>이 저장 데이터가 마지막으로 맞춘 기본덱 판 번호 (예전 저장 데이터는 0)</summary>
        public int defaultVersion;

        /// <summary>
        /// 기본덱이 콜스틴 · 마리엔 · 로제타 · 카스틸로 바뀜 (2026-11-20), 리더가 카스틸로 바뀜 (2026-11-21). 예전 기본덱을 손대지 않고 그대로 둔 파티만 새 구성으로 옮김.
        /// 파티에 저장된 오토 슬롯은 그대로 두고, 직접 짠 규칙을 쓰고 있었다면 기본 오토로 돌려놓음 (예전 규칙은 새 파티의 카드를 모름). 바뀐 게 있으면 true
        /// </summary>
        public bool MigrateDefaultParty()
        {
            if (defaultVersion >= CurrentDefaultVersion) return false;
            defaultVersion = CurrentDefaultVersion;
            foreach (var p in parties)
            {
                if (p == null) continue;
                if (p.IsColstinLedDefault)
                {
                    // 구성은 같고 리더만 카스틸로. 시작 카드와 오토 설정은 그대로 (Normalize가 리더 카드였던 전탄 발사 등을 정리)
                    p.leader = CardLibrary.DefaultLeaderId;
                    p.Normalize();
                    continue;
                }
                if (!p.IsLegacyDefault) continue;
                p.FillDefault();
                if (p.auto != null) p.auto.active = -1;
                p.Normalize();
            }
            return true;
        }

        public void EnsureSlots()
        {
            if (parties == null) parties = new List<PartyPreset>();
            while (parties.Count < SlotCount) parties.Add(new PartyPreset { name = $"파티 {parties.Count + 1}" });
            if (parties.Count > SlotCount) parties.RemoveRange(SlotCount, parties.Count - SlotCount);
            for (int i = 0; i < parties.Count; i++)
            {
                if (parties[i] == null) parties[i] = new PartyPreset();
                if (string.IsNullOrWhiteSpace(parties[i].name)) parties[i].name = $"파티 {i + 1}";
                parties[i].Normalize();
            }
            if (selected < 0 || selected >= SlotCount) selected = 0;
        }

        /// <summary>처음 실행할 때: 1번 = 기본덱 (콜스틴 리더 · 마리엔 · 로제타 · 카스틸)</summary>
        public static PartyBook CreateInitial(AutoPresetBook legacyAuto)
        {
            var book = new PartyBook { defaultVersion = CurrentDefaultVersion };
            book.EnsureSlots();
            var p = book.parties[0];
            p.name = DefaultPartyName;
            p.FillDefault();
            if (legacyAuto != null) p.auto = legacyAuto; // 예전 오토 설정은 기본덱으로 옮김
            p.Normalize();
            return book;
        }

        public PartyPreset Selected => parties[Math.Max(0, Math.Min(selected, parties.Count - 1))];
    }
}
