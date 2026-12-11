using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static SteamPunkCard.Battle.View.TutorialGuide;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 전투원 체험 튜토리얼 (2026-12-08 사용자 요청). CharacterGuides의 절을 차례로 말풍선 단계로 만듦:
    ///   절마다 [써 볼 카드를 손에 쥐여 주고 코스트를 채움 → 직접 사용] → (적의 공격 보기) → (결과 설명)
    ///   카드가 없는 절은 설명만, 리더 스킬 절은 대기시간을 채워 두고 직접 사용. 마지막은 자유 연습 + [체험 끝내기].
    /// 전투 규칙은 보통 전투와 같음. 체험이 바꾸는 것: 써 볼 카드를 손으로 가져옴(드로우 취급), 코스트 채움, 시작 체력, 리더 대기시간
    /// </summary>
    public partial class BattleView
    {
        CharacterGuide trialGuide;
        readonly Dictionary<string, int> trialPlays = new Dictionary<string, int>();

        bool IsTrial => Tutorials.IsTrial(tutorialId);

        /// <summary>TutorialPrepare에서: 체험이면 시작 체력을 정함 (회복 · 보호막을 보여 줄 전투원은 다친 채로)</summary>
        void TrialPrepare()
        {
            trialGuide = CharacterGuides.Of(Tutorials.TrialChar(tutorialId));
            if (trialGuide == null) return;
            if (trialGuide.StartHpPct < 1f)
                foreach (var a in Battle.Allies) a.Hp = Mathf.Max(1, Mathf.CeilToInt(a.MaxHp * trialGuide.StartHpPct));
        }

        int TrialPlayed(string id) => trialPlays.TryGetValue(id, out int n) ? n : 0;

        /// <summary>써 볼 카드를 손으로 (뽑을 패 → 버린 패 순서, 드로우 취급). 이미 손에 있으면 그대로</summary>
        void TrialEnsureInHand(string id)
        {
            if (HandCard(id) != null) return;
            Battle.FetchToHand(d => d.Id == id, allowDiscard: true);
        }

        /// <summary>체험이라 그 카드를 바로 낼 수 있게 코스트를 채움 (모자랄 때만)</summary>
        void TrialTopUp(string id)
        {
            var c = HandCard(id);
            if (c == null) return;
            float need = Battle.EffectiveCost(c);
            if (Battle.Cost < need) Battle.Cost = need;
        }

        Rect? TrialLeaderRect() => leaderButtonRt != null ? tutorial.StageRect(leaderButtonRt, 14f) : LeaderRect();

        Rect? TrialUnitRect() => UnitRect(AllyUnit(trialGuide.CharId)) ?? AlliesRect();

        static string CardName(string id) => CharacterGuides.Card(id)?.Name ?? id;

        List<GuideStep> TrialSteps()
        {
            Battle.CardPlayed += (c, exhaust) => trialPlays[c.Def.Id] = TrialPlayed(c.Def.Id) + 1;
            var g = trialGuide;
            var ch = Battle.Run.Party.First(c => c.Id == g.CharId);
            string who = g.CharId;
            var s = new List<GuideStep>();

            s.Add(new GuideStep
            {
                Title = $"{ch.Name} 체험",
                Body = () => g.Summary + "\n" +
                             $"카드를 하나씩 직접 써 보면서 무엇이 무엇을 만들고 키우는지 확인해요. 써 볼 카드는 {Key("손에 쥐여 주고")}, 모자란 코스트는 {Key("채워 드려요")}.\n" +
                             "설명하는 동안은 시간이 멈춰 있고, 적은 보여 줄 때만 움직여요.\n" +
                             Small("전투원 보기 → [상호작용] 탭에서 같은 내용을 그림으로 다시 볼 수 있어요"),
                Target = AlliesRect, Dim = true, Who = who,
                NextLabel = "시작",
            });

            foreach (var sec in g.Sections)
            {
                var section = sec;
                string Body() => section.Text + (section.Live != null ? "\n" + Key(section.Live(Battle)) : "");
                if (section.Try != null)
                {
                    string id = section.Try;
                    int atEnter = 0;
                    s.Add(new GuideStep
                    {
                        Title = section.Title,
                        Body = Body,
                        Task = () => $"[{CardName(id)}]을 위로 끌어 올리거나 눌러서 사용하세요",
                        Target = () => CardRect(id), Who = who,
                        Enter = () =>
                        {
                            section.Prep?.Invoke(Battle);
                            TrialEnsureInHand(id);
                            TrialTopUp(id);
                            atEnter = TrialPlayed(id);
                        },
                        Skip = () => HandCard(id) == null && !Battle.Deck.Concat(Battle.Discard).Any(c => c.Def.Id == id) && section.Prep == null,
                        Card = c => c.Def.Id == id,
                        Done = () => TrialPlayed(id) > atEnter, After = 1.6f,
                    });
                }
                else if (section.TryLeader)
                {
                    s.Add(new GuideStep
                    {
                        Title = section.Title,
                        Body = Body,
                        Task = () => "리더 스킬 버튼을 누르거나 위로 끌어 올리세요" + (touch ? "" : " (단축키 V)"),
                        Target = TrialLeaderRect, Who = who,
                        Leader = true,
                        Enter = () =>
                        {
                            section.Prep?.Invoke(Battle);
                            tutLeaderUsed = false;
                            if (Battle.LeaderCooldown > 0f) Battle.LeaderCooldown = 0f; // 체험: 대기시간을 채워 둠
                        },
                        Done = () => tutLeaderUsed, After = 2.2f,
                    });
                }
                else
                {
                    s.Add(new GuideStep
                    {
                        Title = section.Title,
                        Body = Body,
                        Target = TrialUnitRect, Dim = true, Who = who,
                        Enter = () => section.Prep?.Invoke(Battle),
                    });
                }

                if (section.WatchHit)
                    s.Add(new GuideStep
                    {
                        Title = "적의 공격 받아 보기",
                        Body = () => "골렘의 행동 게이지가 곧 가득 차요. 공격이 들어올 때 아군 체력이 어떻게 되는지 보세요.",
                        Task = () => "적의 공격을 지켜보세요",
                        Target = () => UnitRect(tutGolem) ?? UnitRect(tutDrone),
                        Skip = () => (tutGolem == null || !tutGolem.Alive) && (tutDrone == null || !tutDrone.Alive),
                        RunTime = () => true, Enemies = true,
                        Enter = () =>
                        {
                            tutAllyHit = false;
                            hitHp = Battle.AliveAllies().Sum(a => a.Hp + a.Shield);
                            hitInversion = Battle.Inversion;
                            var attacker = tutGolem != null && tutGolem.Alive ? tutGolem : tutDrone;
                            foreach (var e in Battle.Enemies) if (e != attacker) e.Gauge = 0f;
                            if (attacker != null) attacker.Gauge = Mathf.Max(attacker.Gauge, attacker.GaugeMax - 1.2f);
                        },
                        // 반전이면 피해가 0이라 맞은 것으로 안 셀 수 있어서, 체력 · 보호막 변화나 반전 소모로도 끝냄
                        Done = () => tutAllyHit || Battle.AliveAllies().Sum(a => a.Hp + a.Shield) != hitHp || Battle.Inversion < hitInversion,
                        After = 1.5f,
                    });

                if (section.Then != null)
                    s.Add(new GuideStep
                    {
                        Title = section.Title,
                        Body = () => section.Then(Battle),
                        Target = TrialUnitRect, Who = who,
                        Enter = () => section.ThenAction?.Invoke(Battle),
                    });
            }

            s.Add(new GuideStep
            {
                Title = "자유 연습",
                Body = () => $"{ch.Name}의 상호작용은 여기까지예요! 이제 모든 조작이 풀리고 적도 움직여요.\n" +
                             "배운 순서대로 직접 이어 써 보세요. 다 봤으면 말풍선의 [체험 끝내기]를 누르면 돼요.",
                Who = who,
                NextLabel = "자유 연습 시작",
            });
            s.Add(new GuideStep
            {
                Title = "자유 연습",
                Body = () => "자유롭게 써 보세요. 적을 모두 쓰러뜨리거나 [체험 끝내기]를 누르면 끝나요.",
                Free = true, Compact = true,
                ActionLabel = "체험 끝내기", Action = TutorialFinished,
            });
            return s;
        }

        int hitHp, hitInversion;

        /// <summary>체험 완료 창의 정리 글: 절 제목을 차례로</summary>
        string TrialRecap()
        {
            var g = trialGuide;
            if (g == null) return "";
            var lines = g.Sections.Select(sec => "• " + Key(sec.Title) + "  " + FirstSentence(sec.Text));
            return "배운 것 정리\n" + string.Join("\n", lines);
        }

        /// <summary>설명 글의 첫 문장만 (완료 창 한 줄용)</summary>
        static string FirstSentence(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            int cut = text.IndexOf(". ", System.StringComparison.Ordinal);
            string first = cut > 0 ? text.Substring(0, cut + 1) : text;
            return first.Length > 70 ? first.Substring(0, 68) + "…" : first;
        }
    }
}
