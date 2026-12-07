using System;
using System.Collections.Generic;

namespace SteamPunkCard.Battle
{
    /// <summary>전투원 1명의 기여도 수치</summary>
    public class CharStats
    {
        public int Damage;      // 가한 피해 (적 체력이 실제로 줄어든 양, 초과 피해 제외)
        public int Heal;        // 준 회복량 (실제로 오른 체력)
        public int Shield;      // 준 보호막
        public float Cost;      // 회복한 코스트 (카드 효과 + 패시브)
        public int Drawn;       // 능력으로 드로우한 카드 (자연 드로우 제외)
        public int Generated;   // 만든 카드 (파생 카드)
        public int Played;      // 사용한 카드 (리더 스킬 제외)
        public int LeaderUses;  // 리더 스킬 사용
        public int Taken;       // 받은 피해 (보호막으로 막은 양 포함)

        public void Add(CharStats o)
        {
            Damage += o.Damage; Heal += o.Heal; Shield += o.Shield; Cost += o.Cost;
            Drawn += o.Drawn; Generated += o.Generated; Played += o.Played; LeaderUses += o.LeaderUses; Taken += o.Taken;
        }
    }

    /// <summary>전투원 1명의 종합 점수 (최고의 아군을 뽑을 때)</summary>
    public class MvpEntry
    {
        public string Id;
        /// <summary>종합 점수. 파티 전원의 점수를 더하면 100</summary>
        public float Score;
        /// <summary>부문별 점유율 (0~1): 그 부문의 파티 합계 중 이 전투원의 몫</summary>
        public float Attack, Guard, Engine, Front;
    }

    /// <summary>
    /// 최고의 아군 (2026-11-22). 피해만 보지 않고 네 부문을 모두 셈:
    /// - 공격: 가한 피해
    /// - 수호: 준 회복량 + 준 보호막
    /// - 운영: 회복한 코스트 + 드로우한 카드 + 만든 카드 × 0.5
    /// - 버팀: 받은 피해 (대신 맞아 준 몫)
    /// 부문마다 파티 합계 중 그 전투원의 몫(점유율)을 구하고, 부문 비중(공격 40 · 수호 25 · 운영 25 · 버팀 10)을 곱해 더함.
    /// 파티 전체로도 거의 일어나지 않은 부문은 비중을 줄임 (회복이 5뿐인 전투에서 그 5를 준 전투원이 수호 25점을 다 가져가지 않게):
    /// 수호 · 버팀은 합계가 파티 최대 체력의 25%, 운영은 합계 10이 되어야 비중을 다 받음
    /// </summary>
    public static class Mvp
    {
        public const float AttackWeight = 40f, GuardWeight = 25f, EngineWeight = 25f, FrontWeight = 10f;
        /// <summary>수호 · 버팀: 합계가 파티 최대 체력의 이 비율이 되면 비중을 다 받음</summary>
        public const float HpShareForFullWeight = 0.25f;
        /// <summary>운영: 합계가 이만큼이면 비중을 다 받음</summary>
        public const float EngineForFullWeight = 10f;

        static float AttackOf(CharStats s) => s.Damage;
        static float GuardOf(CharStats s) => s.Heal + s.Shield;
        static float EngineOf(CharStats s) => s.Cost + s.Drawn + s.Generated * 0.5f;
        static float FrontOf(CharStats s) => s.Taken;

        /// <summary>점수가 높은 순서. 같으면 피해가 많은 쪽, 그것도 같으면 ids에서 앞쪽</summary>
        public static List<MvpEntry> Rank(Contribution stats, IList<string> ids, int partyMaxHp)
        {
            var list = new List<MvpEntry>();
            if (stats == null || ids == null || ids.Count == 0) return list;
            float ta = 0f, tg = 0f, te = 0f, tf = 0f;
            foreach (var id in ids)
            {
                var s = stats.Of(id);
                ta += AttackOf(s); tg += GuardOf(s); te += EngineOf(s); tf += FrontOf(s);
            }
            float hpFull = Math.Max(1f, partyMaxHp * HpShareForFullWeight);
            float wa = ta > 0f ? AttackWeight : 0f;
            float wg = GuardWeight * Math.Min(1f, tg / hpFull);
            float we = EngineWeight * Math.Min(1f, te / EngineForFullWeight);
            float wf = FrontWeight * Math.Min(1f, tf / hpFull);
            float wsum = wa + wg + we + wf;
            foreach (var id in ids)
            {
                var s = stats.Of(id);
                var e = new MvpEntry
                {
                    Id = id,
                    Attack = ta > 0f ? AttackOf(s) / ta : 0f,
                    Guard = tg > 0f ? GuardOf(s) / tg : 0f,
                    Engine = te > 0f ? EngineOf(s) / te : 0f,
                    Front = tf > 0f ? FrontOf(s) / tf : 0f,
                };
                e.Score = wsum > 0f ? (wa * e.Attack + wg * e.Guard + we * e.Engine + wf * e.Front) / wsum * 100f : 100f / ids.Count;
                list.Add(e);
            }
            var order = new List<string>(ids);
            list.Sort((x, y) =>
            {
                int byScore = y.Score.CompareTo(x.Score);
                if (byScore != 0) return byScore;
                int byDamage = stats.Of(y.Id).Damage.CompareTo(stats.Of(x.Id).Damage);
                return byDamage != 0 ? byDamage : order.IndexOf(x.Id).CompareTo(order.IndexOf(y.Id));
            });
            return list;
        }
    }

    /// <summary>
    /// 전투원별 기여도. 효과는 그 효과를 낸 카드의 주인에게 기록됨
    /// (파생 카드 = 나유시우스, 리더 스킬 = 리더, 지속 회복 = 카드 주인, 회복 전이 = 이소카, 과잉 회복 보호막 = 이소카, 치유증폭으로 늘어난 회복 · 방호 강화 보호막 = 마리엔, 자연 코스트 회복 +30% = 로제타,
    /// 방전 회로의 피해 · 회복 · 드로우와 차폐(파랑)로 막은 피해 = 콜스틴. 막은 피해는 보호막 칸에 기록).
    /// 자연 드로우와 기본 자연 코스트 회복은 누구의 것도 아니라 따로 셈.
    /// </summary>
    public class Contribution
    {
        public readonly Dictionary<string, CharStats> ByChar = new Dictionary<string, CharStats>();
        public int NaturalDraws;
        public float NaturalCost;
        public int CommandDraws;    // 버리기 명령으로 뽑은 카드
        public int Battles;         // 여정 누적일 때 전투 수
        public float Seconds;       // 전투 시간 합계

        /// <summary>id가 null이면 null (누구의 것도 아닌 효과)</summary>
        public CharStats Of(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!ByChar.TryGetValue(id, out var s)) ByChar[id] = s = new CharStats();
            return s;
        }

        public void Merge(Contribution o)
        {
            foreach (var kv in o.ByChar) Of(kv.Key).Add(kv.Value);
            NaturalDraws += o.NaturalDraws;
            NaturalCost += o.NaturalCost;
            CommandDraws += o.CommandDraws;
            Battles += o.Battles;
            Seconds += o.Seconds;
        }
    }
}
