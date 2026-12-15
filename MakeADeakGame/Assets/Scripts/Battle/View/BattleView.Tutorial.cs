using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static SteamPunkCard.Battle.View.TutorialGuide;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 전투 튜토리얼 (2026-11-29): 기본 전투 · 발현 · 강화 · 초강화 · 오토 전투 (목록은 Tutorials).
    /// 기본 덱 파티로 실제 전투를 하면서, 단계마다 말풍선(TutorialGuide)이 "이 카드를 써 보세요 / 이 버튼을 눌러 보세요"를 시키고
    /// 플레이어가 실제로 해야 넘어감.
    /// - 설명 단계는 시간이 멈춰 있고, 할 일 단계는 시킨 조작만 됨 (다른 카드 · 버튼은 막고 할 일을 다시 알려 줌)
    /// - 적은 정해진 단계와 실전에서만 움직임 (Battle.EnemiesHold)
    /// - 전투 규칙은 보통 전투와 같음. 바꾸는 것은 덱 순서, 리더 대기시간 시작값, 전투 시작 반짝임(튜토리얼이 정한 것만)
    /// </summary>
    public partial class BattleView
    {
        TutorialGuide tutorial;        // null = 보통 전투
        string tutorialId;
        readonly HashSet<string> tutPlayed = new HashSet<string>();
        int tutNaturalAtEnter;
        bool tutAllyHit, tutLeaderUsed, tutFlashed, tutEpiDone, tutDivined;
        float tutWatchFrom;
        DivineKind tutDivineKind;
        Unit tutDrone, tutGolem;
        AutoPresetBook tutAutoBook;    // 오토 튜토리얼에서 짜는 오토 (저장하지 않음)

        /// <summary>에디터의 튜토리얼 점검(TutorialCheck)이 단계를 넘겨 가며 확인할 때 씀</summary>
        public TutorialGuide TutorialGuideForCheck => tutorial;

        GuideStep TutCur => tutorial?.Current;
        bool TutorialFree => TutCur != null && TutCur.Free;

        /// <summary>전투 시간이 흐름 (보통 전투는 항상). 튜토리얼이 끝나 완료 창이 떠 있으면 멈춤</summary>
        bool TutorialTimeRuns => tutorial == null || (TutCur != null && (TutCur.Free || (TutCur.RunTime != null && TutCur.RunTime())));

        bool TutorialAllowsAuto => tutorial == null || (TutCur != null && (TutCur.Free || TutCur.Auto));

        /// <summary>지금 단계에서 이 카드를 낼 수 있음. 못 내면 할 일을 다시 알려 줌</summary>
        bool TutorialAllowsCard(CardInstance c)
        {
            if (tutorial == null || TutorialFree) return true;
            var s = TutCur;
            if (s != null && !tutorial.Busy && s.Card != null && s.Card(c)) return true;
            tutorial.Nudge();
            return false;
        }

        /// <summary>오토 · 오토 설정 · 리더 스킬 · 버리기를 지금 단계에서 막음 (막으면 true, 할 일을 다시 알려 줌)</summary>
        bool TutorialBlocks(string what)
        {
            if (tutorial == null || TutorialFree) return false;
            var s = TutCur;
            bool ok = s != null && !tutorial.Busy && (what == "리더 스킬" && s.Leader || what == "버리기" && s.Discard
                                                     || what == "오토" && s.Auto || what == "오토 설정" && s.AutoEdit);
            if (!ok) tutorial.Nudge();
            return !ok;
        }

        // ───────────────────────────── 준비 ─────────────────────────────
        /// <summary>뽑는 순서 (왼쪽이 맨 위). 앞의 3장이 시작 손패</summary>
        // 2026-12-05 기본덱 개편에 맞춰 새로 짬. 같은 순서를 Editor/ReworkCheck.cs(TutorialScript)가 그대로 돌려 봄 → 여기를 바꾸면 거기도 같이
        static readonly string[] BasicsDeckOrder =
        {
            "c_load", "r_valve", "k_signal",       // 시작 손패
            "m_curtain",                           // 밸브 개방 → 로제타 특성(1장 드로우)으로 뽑음
            "c_shock",                             // 신호 교신으로 뽑음 (빨강 → 빨강 진공관이 덱 맨 위에)
            "r_tune",                              // 자연 드로우: 빨강 진공관이 터지고 대신 뽑음
            "r_valve",                             // 압력 조절 → 구급 캡슐 2장(방열 커튼이 맨 위에 넣음)이 연달아 터지고 대신 뽑음 → 0코스트 → 밀도 증가 연쇄를 일으킴
            "k_amp", "k_signal", "c_load", "m_aid", "m_aid",
        };
        static readonly string[] GrowthDeckOrder = { "c_load", "k_signal", "k_signal", "r_valve", "m_aid", "c_shock" };

        /// <summary>
        /// 튜토리얼 동안 파생 카드가 덱에 들어가는 자리 (Battle.DeckInsertOverride): 진공관은 맨 위 (다음 드로우에 바로 터지는 걸 보여 줌),
        /// 나머지(밀도 증가 · 최신 기관 · 구급 캡슐)는 맨 아래 → 대본의 카드가 정해진 순서대로 뽑힘. 실전 단계부터는 원래대로 무작위
        /// </summary>
        static int TutorialInsertIndex(CardDef d) => CardLibrary.IsTube(d) ? 0 : int.MaxValue;

        /// <summary>뽑을 패의 그 카드를 전부 맨 위로 (튜토리얼이 "연달아 터지는" 장면을 만들 때)</summary>
        void TutorialDeckToTop(string id)
        {
            var list = Battle.Deck.Where(c => c.Def.Id == id).ToList();
            foreach (var c in list) Battle.Deck.Remove(c);
            Battle.Deck.InsertRange(0, list);
        }

        int TutorialInDeck(string id) => Battle.Deck.Count(c => c.Def.Id == id);

        /// <summary>BattleView.Start: 전투를 만든 직후, 시작 손패를 뽑기 전에</summary>
        void TutorialPrepare()
        {
            tutorialId = Battle.Run.TutorialId;
            autoOn = false; // 앞 전투에서 켜 둔 오토가 튜토리얼을 대신 하지 않게
            string[] order = tutorialId == Tutorials.Basics ? BasicsDeckOrder : tutorialId == Tutorials.Growth ? GrowthDeckOrder : null;
            if (order != null)
            {
                var rest = Battle.Deck.ToList();
                Battle.Deck.Clear();
                foreach (var id in order)
                {
                    var c = rest.FirstOrDefault(x => x.Def.Id == id);
                    if (c == null) continue;
                    rest.Remove(c);
                    Battle.Deck.Add(c);
                }
                Battle.Deck.AddRange(rest);
            }
            // 기본 전투: 원래 60초인 리더 대기시간을 30초로 (장전 사격 + 약점 저격이 넣은 밀도 증가 10장 = 탄약 응집 10 = -30초로 딱 준비됨).
            // 오토 · 발현 튜토리얼은 그대로 60초 (오토 관찰 8초 동안 전탄 발사로 전투가 끝나지 않게)
            if (tutorialId == Tutorials.Basics) Battle.LeaderCooldown = 30f;
            if (order != null) Battle.DeckInsertOverride = TutorialInsertIndex; // 대본이 있는 튜토리얼 (기본 전투 · 발현)만. 오토 튜토리얼은 실전과 같이 무작위
            Battle.EnemiesHold = true;
            if (IsTrial) TrialPrepare(); // 전투원 체험 (BattleView.Trial)
            tutDrone = Battle.Enemies.FirstOrDefault(e => e.Id == "t_drone");
            tutGolem = Battle.Enemies.FirstOrDefault(e => e.Id == "t_golem");
        }

        /// <summary>BattleView.Start: Battle.Start (시작 손패) 뒤에</summary>
        void TutorialBegin()
        {
            // 전투 시작 추첨(발현 · 강화 · 초강화)은 튜토리얼이 정한 것만: 아무 카드나 반짝이면 설명이 헷갈림
            Battle.PendingEpiphany.Clear();
            Battle.PendingDivine.Clear();
            Battle.PendingFlash.Clear();
            Battle.CardPlayed += (c, exhaust) => tutPlayed.Add(c.Def.Id);
            Battle.Damaged += (u, dmg, weak) => { if (!u.IsEnemy) tutAllyHit = true; };
            Battle.LeaderSkillUsed += ch => tutLeaderUsed = true;
            Battle.FlashTriggered += (trigger, reward) => tutFlashed = true;
            Battle.EpiphanyTriggered += (def, divine) => { if (!divine) tutEpiDone = true; };
            Battle.DivineChosen += (def, kind) => { tutDivined = true; tutDivineKind = kind; };

            List<GuideStep> steps;
            if (tutorialId == Tutorials.Growth)
            {
                // 이번 전투 추첨 결과를 정해 둠: 장전 사격 = 발현(화약 증량), 신호 교신 = 강화
                var cast = Battle.Run.Party.First(ch => ch.Id == CardLibrary.Cast);
                Battle.PendingFlash["c_load"] = cast.Card("c_compress");
                Battle.PendingEpiphany.Add("k_signal");
                steps = GrowthSteps();
            }
            else if (tutorialId == Tutorials.Auto) steps = AutoSteps();
            else if (IsTrial && trialGuide != null) steps = TrialSteps();
            else steps = BasicsSteps();
            tutorial = new TutorialGuide(this, stage, Tutorials.Short(tutorialId), steps, TutorialQuit, TutorialFinished, Toast);
            tutorial.Begin();
        }

        /// <summary>BattleView.Update 끝에서 매 프레임</summary>
        void TutorialUpdate()
        {
            var s = TutCur;
            Battle.EnemiesHold = s == null || (!s.Free && !s.Enemies);
            if (s != null && s.Free && Battle.DeckInsertOverride != null) Battle.DeckInsertOverride = null; // 실전: 파생 카드는 원래대로 덱의 무작위 위치에
            // 일시정지 · 전체 카드 · 기여도 · 결과 화면이 열려 있으면 말풍선을 숨김 (오토 설정 화면은 튜토리얼이 위에서 안내)
            bool hide = (userPaused && autoEditor == null) || codexOverlay != null || contribution != null || ended;
            tutorial.Update(hide);
        }

        // ───────────────────────────── 강조할 곳 (stage 좌표) ─────────────────────────────
        // 2026-12-09 증기 계기판 UI: HUD 자리가 바뀌어서 (압력계 · 덱 다이얼 왼쪽 아래, 일시정지 왼쪽 위, 오토 오른쪽 위) 고정 좌표 대신 BattleView의 배치 값에서 계산
        Rect? CostRect() => Rect.MinMaxRect(GaugePos.x - gaugeD / 2f - 12f, GaugePos.y - gaugeD / 2f - gaugeD * 0.18f, GaugePos.x + gaugeD / 2f + 12f, GaugePos.y + gaugeD / 2f + 12f);
        Rect? DeckRect() => touch ? Rect.MinMaxRect(DeckPos.x - deckD / 2f - 20f, DeckPos.y - deckD / 2f, DeckPos.x + deckD / 2f + 20f, DeckPos.y + deckD / 2f + 6f) // 터치: 바로 아래에 드로우 막대가 있음
            : Rect.MinMaxRect(DeckPos.x - deckD / 2f - 34f, DeckPos.y - deckD / 2f - 50f, DeckPos.x + deckD / 2f + 34f, DeckPos.y + deckD / 2f + 12f);
        /// <summary>덱이 어디 있는지 (안내 글). 터치는 2026-12-13에 버리기 버튼 위로 옮김</summary>
        string DeckWhere => touch ? "오른쪽 아래, 버리기 버튼 위" : "왼쪽 아래";
        Rect? DrawRect() => Rect.MinMaxRect(drawBarPos.x - 140f, drawBarPos.y - 14f, drawBarPos.x + 140f, drawBarPos.y + drawTextH + 24f);
        Rect? LeaderRect() { float r = LeaderDialR * leaderK; return Rect.MinMaxRect(LeaderPos.x - r - 10f, LeaderPos.y - r - 34f, LeaderPos.x + r + 10f, LeaderPos.y + r + 10f); }
        Rect? DiscardRect() => Rect.MinMaxRect(DiscardPos.x - discardR - 14f, DiscardPos.y - discardR - 34f, DiscardPos.x + discardR + 14f, DiscardPos.y + discardR + 30f);
        Rect? PauseRect() => Rect.MinMaxRect(pausePos.x - pauseD / 2f - 8f, pausePos.y - pauseD / 2f - 8f, pausePos.x + pauseD / 2f + 8f, pausePos.y + pauseD / 2f + 8f);
        Rect? AutoButtonRect() => Rect.MinMaxRect(autoPos.x - autoSize.x / 2f - 8f, autoPos.y - autoSize.y / 2f - 8f, autoPos.x + autoSize.x / 2f + 8f, autoPos.y + autoSize.y / 2f + 8f);

        Unit AllyUnit(string id) => Battle.Allies.FirstOrDefault(a => a.Id == id);
        CardInstance HandCard(string id) => Battle.Hand.FirstOrDefault(c => c.Def.Id == id);
        bool Played(string id) => tutPlayed.Contains(id);

        Rect? HandRect()
        {
            Rect? r = null;
            foreach (var c in Battle.Hand)
                if (views.TryGetValue(c.Uid, out var v)) r = Union(r, tutorial.StageRect(v.Rt, 8f));
            return r ?? Rect.MinMaxRect(300, 40, 1480, 330);
        }

        Rect? CardRect(string id)
        {
            var c = HandCard(id);
            return c != null && views.TryGetValue(c.Uid, out var v) ? tutorial.StageRect(v.Rt, 10f) : (Rect?)null;
        }

        Rect? UnitRect(Unit u)
        {
            if (u == null || !unitViews.TryGetValue(u, out var v) || v == null) return null;
            float half = Mathf.Max(v.BodySize * 0.7f, 80f), bottom = v.HomePos.y - v.BodySize / 2f;
            return Rect.MinMaxRect(v.HomePos.x - half, bottom - 44f, v.HomePos.x + half, bottom + v.ArtTop + 36f);
        }

        Rect? AlliesRect()
        {
            Rect? r = null;
            foreach (var a in Battle.Allies) { var ur = UnitRect(a); if (ur.HasValue) r = Union(r, ur.Value); }
            return r;
        }

        /// <summary>그 카드를 내려면 코스트를 더 모아야 함 (모으는 동안 시간을 흐르게 함)</summary>
        bool NeedsCost(string id)
        {
            var c = HandCard(id);
            return c != null && Battle.EffectiveCost(c) > Battle.Cost + 0.0001f;
        }

        string PlayTask(string id, string name) => NeedsCost(id)
            ? $"코스트가 {Battle.EffectiveCost(HandCard(id))}이 될 때까지 기다린 뒤 [{name}]을 사용하세요 (시간이 흘러요)"
            : $"[{name}]을 위로 끌어 올리거나 눌러서 사용하세요";

        // ───────────────────────────── 기본 전투 ─────────────────────────────
        List<GuideStep> BasicsSteps()
        {
            var s = new List<GuideStep>();
            s.Add(new GuideStep
            {
                Title = "기본 덱 튜토리얼",
                Body = () => "기본 덱 파티로 전투 규칙을 직접 조작하며 배워요.\n" +
                             $"왼쪽이 우리 파티: {Key("카스틸")}(★ 리더) · {Key("콜스틴")} · {Key("마리엔")} · {Key("로제타")}.\n" +
                             "네 명의 카드가 하나의 덱(12장)으로 섞여 있고, 전투는 턴 없이 실시간으로 흘러가요.\n" +
                             "지금은 설명하는 동안 시간이 멈춰 있어요.",
                Target = AlliesRect, Dim = true,
            });
            s.Add(new GuideStep
            {
                Title = "적과 공격 대상",
                Body = () => "오른쪽이 적이에요. 빨간 고리가 둘린 적이 지금 공격 대상이에요.\n" +
                             $"적 아래에 약점 · 내성이 보여요. 훈련 드론은 {Key("관통")} 피해가 약점이라 30% 더 아파요.",
                Task = () => "훈련 드론을 눌러 공격 대상으로 정하세요",
                Target = () => UnitRect(tutDrone),
                Skip = () => tutDrone == null,
                Done = () => Battle.Target == tutDrone, After = 0.5f,
            });
            s.Add(new GuideStep
            {
                Title = "카드 사용",
                Body = () => $"아래가 손패예요. 카드를 {Key("위로 끌어 올리거나 눌러서")} 사용해요.\n" +
                             $"카드 왼쪽 위 작은 압력계가 {Key("코스트")}예요. 붉은 칸 수만큼 코스트를 내야 카드를 쓸 수 있어요.\n" +
                             "카스틸의 [장전 사격]: 코스트 2, 대상에게 관통 피해 45, 그리고 [밀도 증가] 4장을 덱에 넣어요.",
                Task = () => PlayTask("c_load", "장전 사격"),
                Target = () => CardRect("c_load"), Who = CardLibrary.Cast,
                Card = c => c.Def.Id == "c_load",
                Done = () => Played("c_load"), After = 1.4f,
            });
            s.Add(new GuideStep
            {
                Title = "파생 카드",
                Body = () => $"방금 덱({DeckWhere})에 [밀도 증가] {TutorialInDeck(CardLibrary.DensityId)}장이 들어갔어요. 이렇게 카드 효과로만 생기는 카드를 {Key("파생 카드")}라고 해요.\n" +
                             $"기본 덱의 파생 카드는 뽑히는 순간 {Key("손에 들어오지 않고 바로 발동")}해요. 그리고 사라지고({Key("소멸")}), 대신 1장을 더 뽑아 줘요.\n" +
                             "[밀도 증가]: 카스틸의 [탄약 응집] +1. 덱을 굴려서 많이 뽑을수록 탄약 응집이 쌓여요.\n" +
                             Small("파생 카드는 전투가 끝나면 모두 사라져요"),
                Target = DeckRect, Dim = true, Who = CardLibrary.Cast,
            });
            s.Add(new GuideStep
            {
                Title = "전투원 특성 · 카스틸",
                Body = () => $"전투원마다 파티에 있기만 하면 늘 적용되는 {Key("특성")}(패시브)이 있어요.\n" +
                             "카스틸 [포신 예열]: [탄약 응집]이 5 이상이면 카스틸 카드의 피해 +35%.\n" +
                             "탄약 응집은 카스틸 아래 게이지에 쌓여요. 아직 밀도 증가를 뽑지 않아서 지금은 0이에요.",
                Target = () => UnitRect(AllyUnit(CardLibrary.Cast)), Dim = true, Who = CardLibrary.Cast,
            });
            s.Add(new GuideStep
            {
                Title = "리더 스킬 대기시간",
                Body = () => $"오른쪽 아래 원이 {Key("리더 스킬")}이에요. 리더 카스틸의 필살기 [전탄 발사]는 덱에 들어가지 않고,\n" +
                             $"대기시간이 끝나면 {Key("코스트 없이")} 쓸 수 있어요. 원이 다 차면 준비된 거예요.\n" +
                             "카스틸이 리더면 [탄약 응집]이 1 쌓일 때마다 대기시간이 3초 줄어요. 밀도 증가를 많이 터뜨릴수록 빨리 준비돼요.\n" +
                             Small("원래 대기시간은 60초인데, 튜토리얼이라 30초에서 시작했어요"),
                Target = LeaderRect, Dim = true, Who = CardLibrary.Cast,
            });
            s.Add(new GuideStep
            {
                Title = "코스트",
                Body = () => $"왼쪽 아래 압력계가 {Key("코스트")}예요. 칸 하나가 코스트 1이고 바늘이 지금 값을 가리켜요. 3에서 시작해서 장전 사격에 2를 써서 지금 {Battle.Cost:0}이에요.\n" +
                             "코스트는 시간이 흐르면 저절로 조금씩 차오르고, 15에서 멈춰요.\n" +
                             "코스트가 모자란 카드는 낼 수 없어요. 그래서 코스트를 돌려주는 카드가 중요해요.",
                Target = CostRect, Dim = true,
            });
            s.Add(new GuideStep
            {
                Title = "코스트 회복 카드",
                Body = () => $"{Col(CardColor.Yellow, "노랑")} 카드는 코스트와 드로우를 만들어 덱을 굴리는 '엔진'이에요.\n" +
                             $"로제타의 [밸브 개방]: 코스트 1을 내고 {Key("코스트 2 회복")}.",
                Task = () => PlayTask("r_valve", "밸브 개방"),
                Target = () => CardRect("r_valve"), Who = CardLibrary.Rose,
                Card = c => c.Def.Id == "r_valve",
                Done = () => Played("r_valve"), After = 1.3f,
            });
            s.Add(new GuideStep
            {
                Title = "전투원 특성 · 로제타",
                Body = () => $"코스트가 {Battle.Cost:0}이 되고 카드도 1장 들어왔죠? 밸브 개방이 준 건 코스트 2뿐이에요. 나머지는 로제타의 특성이에요.\n" +
                             $"로제타 [증기 저장 탱크]: {Key("로제타의 카드를 쓸 때마다")} 1장 드로우 + 코스트 1 회복, 그리고 파생 카드 [최신 기관] 1장을 덱에 넣어요.\n" +
                             "[최신 기관]도 뽑히면 바로 발동: 코스트 0.1 회복, 그리고 로제타의 카드를 쓴 것으로 쳐서 다시 1장 드로우 · 코스트 1 회복.\n" +
                             Small("자연 드로우와 자연 코스트 회복이 30% 빨라지는 것도 이 특성이에요"),
                Target = () => UnitRect(AllyUnit(CardLibrary.Rose)), Dim = true, Who = CardLibrary.Rose,
            });
            s.Add(new GuideStep
            {
                Title = "전투원 특성 · 콜스틴",
                Body = () => "카드를 뽑을 때 적의 체력이 조금씩 깎였죠? 콜스틴 특성 [방전 회로]예요.\n" +
                             "카드를 1장 뽑을 때마다 무작위 적에게 관통 피해 3 (시작 손패 · 자연 드로우 포함).\n" +
                             $"그리고 {Key("콜스틴의 카드로")} 카드를 뽑으면 코스트 1을 쓰고, 뽑은 카드와 같은 색의 파생 카드 {Key("[진공관]")}을 덱에 넣어요.",
                Target = () => UnitRect(AllyUnit(CardLibrary.Cols)), Dim = true, Who = CardLibrary.Cols,
            });
            s.Add(new GuideStep
            {
                Title = "카드 종류",
                Body = () => "카드 색이 곧 카드의 종류예요.\n" +
                             $"{Col(CardColor.Red, "빨강")} 공격 · {Col(CardColor.Blue, "파랑")} 방어(보호막) · {Col(CardColor.Green, "초록")} 회복 · " +
                             $"{Col(CardColor.Yellow, "노랑")} 자원(드로우 · 코스트) · {Col(CardColor.Purple, "보라")} 특수(강화 · 상태이상)\n" +
                             "검정은 저주처럼 손패만 차지하는 나쁜 카드예요.\n" +
                             $"지금 손패: {Col(CardColor.Yellow, "노랑")} [신호 교신] · {Col(CardColor.Blue, "파랑")} [방열 커튼]",
                Target = HandRect, Dim = true,
            });
            s.Add(new GuideStep
            {
                Title = "콜스틴의 드로우",
                Body = () => "콜스틴의 [신호 교신]: 코스트 0, 1장 드로우.\n" +
                             $"콜스틴의 카드로 뽑으니 [방전 회로]가 진공관을 만들어요. 이번에 뽑힐 카드는 {Col(CardColor.Red, "빨강")}이라, 코스트 1을 쓰고 [빨강 진공관]이 덱에 들어가요.",
                Task = () => PlayTask("k_signal", "신호 교신"),
                Target = () => CardRect("k_signal"), Who = CardLibrary.Cols,
                Card = c => c.Def.Id == "k_signal",
                Done = () => Played("k_signal"), After = 1.5f,
            });
            // 자연 드로우 · 적의 행동: 먼저 시간을 멈춘 채 설명하고, [다음]을 누르면 시간을 흐르게 해서 직접 봄
            s.Add(new GuideStep
            {
                Title = "자연 드로우",
                Body = () => $"카드 효과가 아니어도, 시간이 흐르면 덱({DeckWhere})에서 1장씩 뽑아요. 이게 {Key("자연 드로우")}예요 (8초마다, 로제타 특성으로 30% 빠름).\n" +
                             $"손패가 {Key("7장 이상")}이면 자연 드로우는 멈춰요. 카드 효과로 뽑는 건 7장을 넘겨도 돼요.\n" +
                             "지금 덱 맨 위에는 방금 들어간 [빨강 진공관]이 있어요. [다음]을 누르면 시간을 흐르게 할게요.",
                Target = DeckRect, Dim = true, Who = CardLibrary.Rose,
            });
            s.Add(new GuideStep
            {
                Title = "자연 드로우 지켜보기",
                Body = () => "지금은 시간이 흐르고 있어요. 버리기 위의 드로우 막대가 다 차면 덱에서 1장을 뽑고, 압력계의 코스트도 한 칸씩 차오르는 걸 보세요.",
                Task = () => $"자연 드로우를 기다리세요 · 다음 드로우 {Battle.SecondsToNextDraw:0.0}초",
                Target = DrawRect, Who = CardLibrary.Rose, // 2026-12-13: 드로우 표시가 덱 아래에서 버리기 위로 옮겨 감
                RunTime = () => true,
                // 뽑힌 카드가 진공관이면 손에 들어오지 않으므로 손패가 아니라 자연 드로우 횟수로 셈
                Enter = () => tutNaturalAtEnter = Battle.Stats.NaturalDraws,
                Done = () => Battle.Stats.NaturalDraws > tutNaturalAtEnter, After = 1.1f,
            });
            s.Add(new GuideStep
            {
                Title = "진공관",
                Body = () => "방금 자연 드로우로 뽑힌 건 [빨강 진공관]이었어요. 뽑히자마자 터져서 무작위 적에게 관통 피해 20, 그리고 대신 1장을 더 뽑았어요.\n" +
                             $"진공관은 색마다 달라요: {Col(CardColor.Red, "빨강")} 피해 20 · {Col(CardColor.Blue, "파랑")} 모든 아군 보호막 10 · {Col(CardColor.Green, "초록")} 회복 25 · " +
                             $"{Col(CardColor.Yellow, "노랑")} 코스트 1.5 · {Col(CardColor.Purple, "보라")} 상태이상 2종\n" +
                             $"콜스틴이 {Key("자기 카드로")} 진공관 같은 '뽑히면 발동하는 파생 카드'를 뽑으면, 그 효과가 한 번 더 발동해요.\n" +
                             Small("튜토리얼이라 진공관을 덱 맨 위에 넣었어요. 원래 파생 카드는 덱의 무작위 위치에 들어가요"),
                Target = () => UnitRect(AllyUnit(CardLibrary.Cols)), Dim = true, Who = CardLibrary.Cols,
            });
            s.Add(new GuideStep
            {
                Title = "적의 행동",
                Body = () => $"적 아래의 {Key("행동 게이지")}가 다 차면 적이 공격해요.\n" +
                             "턴이 없는 실시간 전투라서, 가만히 있으면 계속 맞아요.\n" +
                             "[다음]을 누르면 잠깐 시간을 흐르게 하고 적을 움직여 볼게요.",
                Target = () => UnitRect(tutGolem), Dim = true,
                Skip = () => tutGolem == null || !tutGolem.Alive,
            });
            s.Add(new GuideStep
            {
                Title = "적의 공격 지켜보기",
                Body = () => "골렘의 행동 게이지가 곧 가득 차요. 공격을 받으면 아군 체력이 줄어요.",
                Task = () => "적의 공격을 지켜보세요",
                Target = () => UnitRect(tutGolem),
                Skip = () => tutGolem == null || !tutGolem.Alive,
                RunTime = () => true, Enemies = true,
                Enter = () =>
                {
                    tutAllyHit = false;
                    if (tutDrone != null) tutDrone.Gauge = 0f;
                    if (tutGolem != null) tutGolem.Gauge = Mathf.Max(0f, tutGolem.GaugeMax - 1.4f);
                },
                Done = () => tutAllyHit, After = 1.2f,
            });
            s.Add(new GuideStep
            {
                Title = "방어 카드",
                Body = () => $"맞았으니 막아 봐요. {Col(CardColor.Blue, "파랑")} 카드는 방어예요.\n" +
                             $"마리엔의 [방열 커튼]: 코스트 3, 모든 아군 {Key("보호막")} 30. 보호막은 체력보다 먼저 피해를 받아 줘요.\n" +
                             "그리고 파생 카드 [구급 캡슐] 2장을 덱 맨 위에 넣어요.",
                Task = () => PlayTask("m_curtain", "방열 커튼"),
                Target = () => CardRect("m_curtain"), Who = CardLibrary.Mari,
                RunTime = () => NeedsCost("m_curtain"),
                Card = c => c.Def.Id == "m_curtain",
                Done = () => Played("m_curtain"), After = 1.4f,
            });
            s.Add(new GuideStep
            {
                Title = "구급 캡슐 · 마리엔 특성",
                Body = () => "[구급 캡슐]도 뽑히면 바로 발동하는 파생 카드예요: 체력 비율이 가장 낮은 아군을 35 회복 (모두 체력이 가득이면 보호막 25)하고 1장 더 뽑아 줘요.\n" +
                             "마리엔 특성 [증기식 치유증폭]: 모든 회복과 보호막 +25%. 방금 보호막도 30보다 많이 들어갔어요.\n" +
                             Small("마리엔의 [방호 강화]를 켜 두면 10초 동안 파생 카드가 소멸할 때마다 모든 아군이 보호막 10을 얻어요"),
                Target = () => UnitRect(AllyUnit(CardLibrary.Mari)), Dim = true, Who = CardLibrary.Mari,
            });
            s.Add(new GuideStep
            {
                Title = "캡슐 뽑기",
                Body = () => $"로제타의 [압력 조절]: 코스트 1. 이 카드를 써서 로제타 특성으로 뽑은 카드는 손에 있는 동안 {Key("코스트가 0")}이 돼요.\n" +
                             "덱 맨 위에 구급 캡슐이 2장 있으니 뽑자마자 연달아 터지고, 캡슐이 대신 뽑아 준 카드가 0코스트가 될 거예요.",
                Task = () => PlayTask("r_tune", "압력 조절"),
                Target = () => CardRect("r_tune"), Who = CardLibrary.Rose,
                RunTime = () => NeedsCost("r_tune"),
                Card = c => c.Def.Id == "r_tune",
                Done = () => Played("r_tune"), After = 1.8f,
            });
            s.Add(new GuideStep
            {
                Title = "상태이상과 약점",
                Body = () => $"카스틸의 [약점 저격]: 코스트 3, 체력이 가장 적은 적에게 관통 피해 + {Key("감전")}(5초), [밀도 증가] 6장을 덱에.\n" +
                             $"피해는 {CardLibrary.ShockBase} + (이번 전투에서 소멸한 파생 카드 수 × {CardLibrary.ShockPerExhaust}). 지금까지 {Battle.DerivativesExhausted}장이 소멸해서 {CardLibrary.ShockDamage(Battle, false)}이에요. 파생 카드를 많이 터뜨릴수록 세져요.\n" +
                             "감전된 적은 관통 피해를 50% 더 받고, 관통으로 때리면 감전이 바로 옆 적에게도 옮아요. 카스틸의 카드는 모두 관통이에요.",
                Task = () => PlayTask("c_shock", "약점 저격"),
                Target = () => CardRect("c_shock"), Who = CardLibrary.Cast,
                RunTime = () => NeedsCost("c_shock"),
                Card = c => c.Def.Id == "c_shock",
                Done = () => Played("c_shock"), After = 1.5f,
            });
            s.Add(new GuideStep
            {
                Title = "파생 카드 연쇄",
                Body = () => "[밸브 개방]이 압력 조절 덕분에 0코스트가 됐어요: 코스트 2 회복, 그리고 로제타 특성으로 1장 드로우.\n" +
                             $"덱에는 [밀도 증가]가 {TutorialInDeck(CardLibrary.DensityId)}장 쌓여 있고, 튜토리얼이 이걸 덱 맨 위로 모아 뒀어요.\n" +
                             $"1장만 뽑아도 밀도 증가가 터지고 → 대신 1장 → 또 밀도 증가… {Key("연달아 터지면서")} [탄약 응집]이 쌓여요. 카스틸 아래 게이지를 보세요.",
                Task = () => PlayTask("r_valve", "밸브 개방"),
                Target = () => CardRect("r_valve"), Who = CardLibrary.Rose,
                Skip = () => HandCard("r_valve") == null,
                RunTime = () => NeedsCost("r_valve"),
                Enter = () => TutorialDeckToTop(CardLibrary.DensityId),
                Card = c => c.Def.Id == "r_valve",
                Done = () => Played("r_valve"), After = 2.0f,
            });
            s.Add(new GuideStep
            {
                Title = "리더 스킬",
                Body = () => "탄약 응집이 쌓여서 리더 스킬 대기시간이 끝났어요. 버튼이 빛나죠?\n" +
                             "[전탄 발사]: 모든 적에게 관통 피해 200, [탄약 응집] 1당 피해 +35%. 쓰고 나면 탄약 응집을 전부 써 버려요.\n" +
                             $"지금 탄약 응집 {Battle.Overcharge}" + (Battle.Overcharge >= 5 ? " + 포신 예열(+35%)" : "") +
                             $" → 적마다 피해 약 {Mathf.RoundToInt(200f * (1f + 0.35f * Battle.Overcharge + Battle.CannonBoost) * (Battle.Overcharge >= 5 ? 1.35f : 1f))}!",
                Task = () => "리더 스킬 버튼을 누르세요" + (touch ? "" : " (단축키 V)"),
                Target = LeaderRect, Who = CardLibrary.Cast,
                Leader = true,
                Enter = () => { tutLeaderUsed = false; if (Battle.LeaderCooldown > 0f) Battle.LeaderCooldown = 0f; }, // 대기시간이 조금 남았으면 채워 둠 (단계를 건너뛰지 않게)
                Done = () => tutLeaderUsed, After = 2.4f,
            });
            s.Add(new GuideStep
            {
                Title = "버리기",
                Body = () => $"손패가 마음에 들지 않으면 {Key("버리기")}: 손패를 전부 버리고, 버린 장수의 절반(올림)만큼 새로 뽑아요. 한 번 쓰면 30초 기다려야 해요.\n" +
                             "쓴 카드와 버린 카드는 버린 패(버리기 버튼 귀퉁이의 숫자)에 모이고, 덱이 비면 버린 패를 섞어 다시 덱이 돼요.",
                Task = () => "버리기 버튼을 누르세요" + (touch ? "" : " (단축키 D)"),
                Target = DiscardRect,
                Discard = true,
                Skip = () => Battle.Hand.Count == 0 || !Battle.DiscardReady,
                Done = () => Battle.DiscardCooldown > 0f, After = 1.3f,
            });
            s.Add(new GuideStep
            {
                Title = "일시정지와 정보",
                Body = () => (touch ? $"왼쪽 위 {Key("일시정지")} 버튼으" : $"{Key("Space")}(또는 왼쪽 위 일시정지 버튼)") + "로 일시정지해요. 멈춘 동안 손패를 끌어 순서를 바꾸거나, 카드를 눌러 정보를 볼 수 있어요.\n" +
                             $"일시정지 화면의 [전체 카드]{(touch ? "" : "(C)")}에서 전투원 특성 · 리더 스킬 · 모든 카드를 다시 볼 수 있어요.\n" +
                             $"오른쪽 위 {Key("오토")} 스위치{(touch ? "" : "(A)")}를 켜면 오토가 대신 싸워요. 자세한 건 [오토 전투] 튜토리얼에서 배워요.",
                Target = PauseRect, Dim = true,
            });
            s.Add(new GuideStep
            {
                Title = "실전",
                Body = () => "기본은 여기까지예요! 이제 직접 싸워 보세요.\n" +
                             "모든 조작이 풀리고 적도 계속 움직여요. 코스트를 보면서 공격 · 방어 · 회복 카드를 쓰고, 리더 스킬이 차면 터뜨리세요.\n" +
                             "남은 적을 모두 쓰러뜨리면 튜토리얼 완료예요.",
                NextLabel = "실전 시작",
            });
            s.Add(new GuideStep { Title = "실전", Body = () => "남은 적을 모두 쓰러뜨리세요. 이제 모든 조작을 쓸 수 있어요.", Free = true, Compact = true });
            return s;
        }

        // ───────────────────────────── 발현 · 강화 · 초강화 ─────────────────────────────
        CardDef CompressDef => Battle.Run.Party.First(ch => ch.Id == CardLibrary.Cast).Card("c_compress");

        List<GuideStep> GrowthSteps()
        {
            var s = new List<GuideStep>();
            s.Add(new GuideStep
            {
                Title = "카드를 모으고 키우기",
                Body = () => $"여정은 전투원마다 {Key("기본 카드 + 시작 카드 1장")}만 들고 시작해요 (기본 덱은 12장).\n" +
                             $"나머지 카드는 여정 중에 모으고, 모은 카드를 키워요: {Key("발현")} · {Key("강화")} · {Key("초강화")}.\n" +
                             "전투가 시작될 때 덱의 카드 종류마다 이번 전투에 일어날 일을 추첨해서, 당첨된 카드가 반짝여요.\n" +
                             "이번 전투는 튜토리얼이라 당첨 결과를 미리 정해 뒀어요.",
                Target = HandRect, Dim = true,
            });
            s.Add(new GuideStep
            {
                Title = "발현",
                Body = () => $"카드 위에 하늘색 {Key("★ 발현")}이 붙은 [장전 사격]이 보이죠?\n" +
                             "발현: 이번 전투에 이 카드를 쓰면, 같은 전투원의 아직 다 모으지 못한 카드 1장을 얻어요 (전투 시작 추첨 20%).\n" +
                             $"무엇을 얻을지는 카드{(touch ? "를 길게 누르면" : "에 마우스를 올리면")} 보여요. 지금은 카스틸의 [화약 증량]이에요.\n" +
                             "발현은 카드를 사용해야만 일어나요 (버려질 때는 일어나지 않아요).",
                Task = () => PlayTask("c_load", "장전 사격"),
                Target = () => CardRect("c_load"), Who = CardLibrary.Cast,
                Card = c => c.Def.Id == "c_load",
                Done = () => tutFlashed, After = 1.8f,
            });
            s.Add(new GuideStep
            {
                Title = "발현으로 얻은 카드",
                Body = () => "[화약 증량] 1장이 바로 손으로 들어왔고, 여정 덱에도 계속 남아요.\n" +
                             $"화약 증량은 원래 2장인 카드라 지금 {Battle.Run.OwnedCount(CompressDef)}/2장이에요. " +
                             $"원래 장수를 {Key("다 모은 카드만")} 강화를 받을 수 있어요.",
                Target = () => CardRect("c_compress"), Dim = true, Who = CardLibrary.Cast,
            });
            s.Add(new GuideStep
            {
                Title = "강화",
                Body = () => $"노란 {Key("★ 강화")}가 붙은 [신호 교신]은 이번 전투에 강화를 받을 수 있는 카드예요 (다 모은 카드만, 전투 시작 추첨 10%).\n" +
                             "반짝이는 카드를 사용하거나 카드 효과로 버리면 강화돼요 (버리기 명령으로 버리면 안 돼요).\n" +
                             "강화된 [신호 교신]은 뽑은 카드를 덱 맨 위에 올리고 한 번 더 뽑아요 (같은 카드를 두 번 뽑아서 [방전 회로]가 두 번).",
                Task = () => PlayTask("k_signal", "신호 교신"),
                Target = () => CardRect("k_signal"), Who = CardLibrary.Cols,
                Card = c => c.Def.Id == "k_signal",
                Done = () => tutEpiDone, After = 1.6f,
            });
            s.Add(new GuideStep
            {
                Title = "같은 카드는 함께 강화",
                Body = () => "강화는 카드 종류마다 하나: 손에 남은 [신호 교신]도, 덱에 있는 것도 전부 강화됐어요 (테두리가 바뀌었죠).\n" +
                             "효과는 강화된 다음 사용부터 적용되고, 강화는 여정이 끝날 때까지 유지돼요.\n" +
                             "반짝임은 그 전투에서만 — 쓰지 않고 전투가 끝나면 사라지고, 다음 전투에서 다시 추첨해요.",
                Target = () => CardRect("k_signal"), Dim = true, Who = CardLibrary.Cols,
                Skip = () => HandCard("k_signal") == null,
            });
            s.Add(new GuideStep
            {
                Title = "초강화",
                Body = () => $"이미 강화된 카드는 분홍 {Key("★ 초강화")}로 반짝일 수 있어요 (전투 시작 추첨 10%).\n" +
                             "초강화가 반짝이는 카드를 사용하거나 카드 효과로 버리면, 전투가 멈추고 초강화 4가지 중 하나를 골라요.\n" +
                             "이번엔 손에 남은 강화된 [신호 교신]에 초강화를 붙여 뒀어요.",
                Task = () => PlayTask("k_signal", "신호 교신"),
                Target = () => CardRect("k_signal"), Who = CardLibrary.Cols,
                Skip = () => HandCard("k_signal") == null,
                Enter = () => Battle.PendingDivine.Add("k_signal"),
                Card = c => c.Def.Id == "k_signal",
                Done = () => Battle.CurrentChoice is DivineChoice || tutDivined, After = 0.4f,
            });
            s.Add(new GuideStep
            {
                Title = "초강화 고르기",
                Body = () => $"{Key("버려짐 / 돌아감 회수")}: 버려지거나 덱으로 돌아갈 때 코스트 1 회복\n" +
                             $"{Key("코스트 절감")}: 코스트 -1 (이미 0이면 대신 사용할 때 코스트 1 회복)\n" +
                             $"{Key("계수 강화")}: 피해 +40%\n" +
                             "오토 전투 중이어도 초강화는 멈추고 직접 골라요.",
                Task = () => "초강화 하나를 고르세요",
                Target = () => tutorial.Find(modalLayer, "Panel"),
                Skip = () => !(Battle.CurrentChoice is DivineChoice) && !tutDivined,
                Done = () => tutDivined, After = 1.2f,
            });
            s.Add(new GuideStep
            {
                Title = "초강화 완료",
                Body = () => $"[신호 교신]에 초강화 [{DivineName(tutDivineKind)}]가 붙었어요. 같은 카드는 전부 같은 초강화를 써요.\n" +
                             "강화처럼 여정이 끝날 때까지 유지돼요.",
                Target = HandRect, Dim = true,
                Skip = () => !tutDivined,
            });
            s.Add(new GuideStep
            {
                Title = "전투 밖에서 모으기",
                Body = () => "카드와 강화는 전투 밖에서도 얻어요.\n" +
                             "· 이벤트: 떠돌이 기술자(강화) · 암시장(카드 구매 · 특별 개조) · 설계 도면 보관소(카드 2장) 등\n" +
                             "· 정비소 [개조]: 다 모은 카드 1종 강화   · 상점: 카드 · 장비 구매, 카드 제거\n" +
                             "일시정지 → [전체 카드]에서 카드마다 보유 장수(1/2장)와 강화 상태를 볼 수 있어요.\n" +
                             Small("장비 [행운의 톱니]를 끼면 전투 시작 추첨 확률이 모두 +10%p"),
                NextLabel = "튜토리얼 끝내기",
            });
            return s;
        }

        // ───────────────────────────── 오토 전투 · 오토 설정 ─────────────────────────────
        AutoPreset TutSlot => tutAutoBook != null && tutAutoBook.slots.Count > 0 ? tutAutoBook.slots[0] : null;
        Transform EditorRoot => autoEditor != null ? autoEditor.Root : null;

        List<GuideStep> AutoSteps()
        {
            var s = new List<GuideStep>();
            s.Add(new GuideStep
            {
                Title = "오토 전투",
                Body = () => $"오른쪽 위 {Key("오토")} 스위치를 켜면 오토가 카드 · 리더 스킬 · 버리기를 대신 써요. 끄면 바로 직접 조작으로 돌아와요.\n" +
                             "오토는 파티마다 따로 저장되고, 기본 오토 말고도 규칙을 직접 짠 오토를 3개까지 만들 수 있어요.\n" +
                             "오토를 켜 두면 다음 전투도 오토로 시작해요.",
                Target = AutoButtonRect, Dim = true,
            });
            s.Add(new GuideStep
            {
                Title = "오토 켜기",
                Body = () => touch ? "오른쪽 위 [오토] 스위치를 누르세요." : "오른쪽 위 [오토] 스위치를 누르거나 A 키를 누르세요.",
                Task = () => touch ? "오토를 켜세요" : "오토를 켜세요 (A)",
                Target = AutoButtonRect, Auto = true,
                Done = () => autoOn, After = 0.5f,
            });
            s.Add(new GuideStep
            {
                Title = "오토가 싸우는 모습",
                Body = () => "지금은 '기본 오토'예요: 코드로 짠 규칙대로 리더 스킬이 준비되면 쓰고, 코스트 · 드로우 카드부터 굴린 뒤 공격 카드를 써요.\n" +
                             "시간과 적이 움직이고 있어요.",
                Task = () => $"오토가 싸우는 걸 지켜보세요 · {Mathf.Max(0f, tutWatchFrom + 8f - Battle.Time):0}초",
                Target = HandRect, Auto = true, RunTime = () => true, Enemies = true,
                Enter = () => tutWatchFrom = Battle.Time,
                Done = () => Battle.Time >= tutWatchFrom + 8f || (tutGolem != null && tutGolem.HpRatio < 0.5f), After = 0.3f, // 골렘이 반 넘게 깎이면 일찍 끝냄 (오토 설정 전에 전투가 끝나지 않게)
            });
            s.Add(new GuideStep
            {
                Title = "오토 끄기",
                Body = () => "이번엔 오토 규칙을 직접 짜 볼 거예요. 먼저 오토를 끄세요.",
                Task = () => touch ? "오토를 끄세요" : "오토를 끄세요 (A)",
                Target = AutoButtonRect, Auto = true,
                Skip = () => !autoOn,
                Done = () => !autoOn, After = 0.4f,
            });
            s.Add(new GuideStep
            {
                Title = "오토 설정 열기",
                Body = () => (touch ? "오토 설정은 일시정지 화면의 [설정] 맨 위 [오토 설정 열기]로 열어요.\n" : $"오토 설정은 전투 중 {Key("O")} 키, 또는 일시정지 화면의 [설정] 맨 위 [오토 설정 열기]로 열어요.\n") +
                             "메인 화면 → 전투 진입 → [오토 조작]에서도 파티의 오토를 고를 수 있어요.",
                Task = () => touch ? "아래 버튼으로 오토 설정을 여세요" : "오토 설정을 여세요 (O 또는 아래 버튼)",
                ActionLabel = "오토 설정 열기 (O)", Action = TutorialOpenAutoEditor,
                AutoEdit = true,
                Done = () => autoEditor != null, After = 0.4f,
            });
            s.Add(new GuideStep
            {
                Title = "기본 오토와 슬롯",
                Body = () => $"위쪽 탭: {Key("기본 오토")}(코드로 짠 규칙 · 고칠 수 없음)와 직접 짜는 {Key("슬롯 1 · 2 · 3")}.\n" +
                             "초록 '● 사용 중'이 붙은 탭이 지금 전투에서 쓰는 오토예요.",
                Target = () => tutorial.FindAll(EditorRoot, "Tab"), Dim = true,
                Skip = () => autoEditor == null,
            });
            s.Add(new GuideStep
            {
                Title = "슬롯 고르기",
                Body = () => "[슬롯 1]을 눌러 내 규칙을 짤 칸을 여세요.",
                Task = () => "[슬롯 1] 탭을 누르세요",
                Target = () => tutorial.Find(EditorRoot, "Tab", null, 1),
                Skip = () => autoEditor == null,
                Done = () => autoEditor != null && autoEditor.ViewSlot == 0, After = 0.4f,
            });
            s.Add(new GuideStep
            {
                Title = "규칙 추가",
                Body = () => "규칙 하나 = '어떤 카드를 · 어떤 조건일 때 · 낼지'예요. 오토는 규칙을 위에서부터 확인해서,\n" +
                             "조건을 만족하고 지금 낼 수 있는 첫 카드를 내요.",
                Task = () => "[규칙 추가]를 누르세요",
                Target = () => tutorial.Find(EditorRoot, "Add"),
                Skip = () => autoEditor == null,
                Done = () => TutSlot != null && TutSlot.rules.Count > 0, After = 0.4f,
            });
            s.Add(new GuideStep
            {
                Title = "카드 고르기",
                Body = () => "새 규칙의 카드 칸을 누르면 고르는 창이 떠요. 카드 하나, 또는 색 · 전투원 · 파생 카드 묶음으로 고를 수 있어요.",
                Task = () => "카드 칸을 눌러 [장전 사격]을 고르세요",
                Target = () => autoEditor != null && autoEditor.PickerOpen ? null : tutorial.Find(EditorRoot, "Card"),
                Skip = () => autoEditor == null,
                Done = () => TutSlot != null && TutSlot.rules.Any(r => r.target == "c_load"), After = 0.5f,
            });
            s.Add(new GuideStep
            {
                Title = "조건과 순서",
                Body = () => $"조건 칸을 누르면 바뀌어요 ({(touch ? "누르면 다음 · 길게 누르면 이전" : "좌클릭 다음 · 우클릭 이전")}), 값은 옆의 - + 로 정해요.\n" +
                             "예: 코스트 N 이상 · 아군 최저 체력 N% 이하 · 탄약 응집 N 이상 · 보스 행동 게이지 N% 이상.\n" +
                             "[+]로 두 번째 조건(그리고 / 또는)을 붙이고, ≡ 칸을 끌거나 ▲ ▼로 순서를 바꿔요. 위에 있는 규칙이 먼저예요.",
                Target = () => tutorial.Find(EditorRoot, "Row"), Dim = true,
                Skip = () => autoEditor == null,
            });
            s.Add(new GuideStep
            {
                Title = "공통 설정",
                Body = () => (touch ? "[공통 설정 보기]에는 규칙과 따로 정하는 것들이 있어요: 리더" : "오른쪽은 규칙과 따로 정하는 것들: 리더") +
                             " 스킬을 언제 쓸지 · 조커로 가져올 카드 · 초강화 선택 · 카드를 낼 대상 적 ·\n" +
                             "버리기 명령을 쓸 때. [기본 오토 템플릿]을 누르면 기본 오토와 비슷한 규칙부터 시작할 수 있어요.",
                Target = () => touch ? tutorial.Find(EditorRoot, "Page") : Rect.MinMaxRect(1262, 120, 1712, 862), Dim = true,
                Skip = () => autoEditor == null,
            });
            s.Add(new GuideStep
            {
                Title = "이 오토 사용하기",
                Body = () => "규칙을 짰으면 이 슬롯을 전투에서 쓰도록 정해요.",
                Task = () => "[이 오토 사용하기]를 누르세요",
                Target = () => tutorial.Find(EditorRoot, "Use"),
                Skip = () => autoEditor == null || tutAutoBook.active == 0,
                Done = () => tutAutoBook.active == 0, After = 0.4f,
            });
            s.Add(new GuideStep
            {
                Title = "닫기",
                Body = () => "바꾼 내용은 바로 저장돼요 (튜토리얼에서 짠 오토는 저장하지 않아요).",
                Task = () => touch ? "[닫기]를 누르세요" : "[닫기]를 누르세요 (Esc)",
                Target = () => tutorial.Find(EditorRoot, "Close"),
                Skip = () => autoEditor == null,
                Done = () => autoEditor == null, After = 0.4f,
            });
            s.Add(new GuideStep
            {
                Title = "내가 만든 오토로 싸우기",
                Body = () => "이제 오토를 켜면 방금 짠 규칙(장전 사격만 냄)대로 싸워요. 리더 스킬은 공통 설정대로 준비되면 써요.\n" +
                             "직접 조작해도 되고, 오토에 맡겨도 돼요. 남은 적을 쓰러뜨리면 튜토리얼 완료예요.",
                NextLabel = "실전 시작",
            });
            s.Add(new GuideStep { Title = "실전", Body = () => (touch ? "오토를 켜서" : "오토(A)를 켜서") + " 내 오토로 싸워 보세요. 직접 조작해도 돼요.", Free = true, Compact = true });
            return s;
        }

        /// <summary>오토 튜토리얼의 오토 설정 화면: 저장하지 않는 빈 오토로 엶. 닫으면 그 오토를 이번 전투에 씀</summary>
        void TutorialOpenAutoEditor()
        {
            if (autoEditor != null || ended) return;
            if (tutAutoBook == null) tutAutoBook = new AutoPresetBook();
            var known = Battle.Run.Party.SelectMany(ch => ch.Cards)
                .Where(d => !(d.IsLeaderCard && d.Owner == Battle.Leader.Id))
                .Concat(CardLibrary.DerivativesOf(Battle.Run.Party)).ToList();
            autoEditor = new AutoEditor(modalLayer, known, tutAutoBook, "튜토리얼", null, () =>
            {
                autoEditor = null;
                auto = tutAutoBook.CreateActiveBrain();
                Toast($"오토: {auto.Name}", UIKit.Hex(0x7CFF9B));
            });
        }

        // ───────────────────────────── 끝 ─────────────────────────────
        /// <summary>실전 없이 끝나는 튜토리얼(발현 · 강화)의 마지막 [튜토리얼 끝내기]</summary>
        void TutorialFinished()
        {
            ToastProficiency(Tutorials.MarkDone(tutorialId));
            BuildTutorialEndPanel(true);
        }

        IEnumerator TutorialEnd(BattleResult result)
        {
            yield return new WaitForSecondsRealtime(1.2f);
            if (modal != null) Destroy(modal);
            modal = null;
            userPaused = false;
            ClosePauseUi();
            CloseContribution();
            if (autoEditor != null) autoEditor.Close();
            bool win = result == BattleResult.Victory;
            if (win) ToastProficiency(Tutorials.MarkDone(tutorialId));
            BuildTutorialEndPanel(win);
        }

        /// <summary>튜토리얼을 처음 끝내고 받은 숙련도를 알림 (2026-12-09)</summary>
        void ToastProficiency(List<ProficiencyGain> gains)
        {
            if (gains != null && gains.Count > 0) Toast("튜토리얼 첫 완료 · " + ProficiencyStore.GainLine(gains), UIKit.Hex(0xFFE08A));
        }

        string TutorialRecap()
        {
            if (IsTrial) return TrialRecap();
            switch (tutorialId)
            {
                case Tutorials.Growth:
                    return "배운 것 정리\n" +
                           $"• {Key("발현")} (★ 하늘색): 쓰면 같은 전투원의 아직 다 모으지 못한 카드 1장을 얻음. 전투 시작 추첨 20%\n" +
                           $"• {Key("강화")} (★ 노랑): 다 모은 카드만. 쓰거나 카드 효과로 버리면 강화. 같은 카드 전부 · 여정 동안 유지. 10%\n" +
                           $"• {Key("초강화")} (★ 분홍): 강화된 카드만. 4가지 중 하나를 직접 고름. 10%\n" +
                           "• 반짝임은 그 전투에서만. 이벤트 · 정비소 [개조] · 상점으로도 카드와 강화를 얻어요";
                case Tutorials.Auto:
                    return "배운 것 정리\n" +
                           $"• {Key("오토")}{(touch ? "" : " (A)")}: 오토가 대신 싸움. 켜 두면 다음 전투도 오토\n" +
                           $"• {Key("오토 설정")} ({(touch ? "" : "O · ")}일시정지 화면의 [설정]): 기본 오토 + 직접 짜는 슬롯 3개, 파티마다 따로 저장\n" +
                           $"• {Key("규칙")}: 카드 + 조건. 위에서부터 확인해서 조건이 맞고 낼 수 있는 첫 카드를 냄\n" +
                           (touch ? "• [공통 설정 보기]:" : "• 오른쪽 공통 설정:") + " 리더 스킬 · 조커 · 초강화 · 대상 적 · 버리기 명령. [이 오토 사용하기]로 고름";
                default:
                    return "배운 것 정리\n" +
                           $"• {Key("카드")}: 위로 끌어 올리거나 눌러서 사용. 왼쪽 위 작은 압력계가 코스트\n" +
                           $"• {Key("코스트")}: 시간이 흐르면 차고 15에서 멈춤. 노랑 카드로 더 회복\n" +
                           $"• {Key("자연 드로우")}: 8초마다 1장. 손패 7장 이상이면 멈춤 (카드 효과 드로우는 넘겨도 됨)\n" +
                           $"• {Key("카드 종류")}: {Col(CardColor.Red, "빨강")} 공격 · {Col(CardColor.Blue, "파랑")} 방어 · {Col(CardColor.Green, "초록")} 회복 · {Col(CardColor.Yellow, "노랑")} 자원 · {Col(CardColor.Purple, "보라")} 특수\n" +
                           $"• {Key("파생 카드")}: 카드 효과로 덱에 들어감. 밀도 증가 · 최신 기관 · 진공관 · 구급 캡슐은 뽑히면 바로 발동하고 소멸\n" +
                           $"• {Key("특성")}: 전투원마다 늘 켜져 있는 패시브. 일시정지 → [전체 카드]에서 다시 보기\n" +
                           $"• {Key("리더 스킬")}: 대기시간이 끝나면 코스트 없이{(touch ? "" : " (V)")}. 리더마다 대기시간이 줄어드는 조건이 달라요\n" +
                           (touch ? $"• {Key("버리기")} · {Key("일시정지")} · {Key("오토")}: 화면의 버튼. {Key("길게 누르면")} 카드 · 리더 스킬 정보만 보기"
                                  : $"• {Key("버리기")} (D) · {Key("일시정지")} (Space) · {Key("오토")} (A)");
            }
        }

        void BuildTutorialEndPanel(bool win)
        {
            const float W = 1100f, H = 560f;
            var panel = ModalPanel(win ? $"튜토리얼 완료! · {Tutorials.Title(tutorialId)}" : "패배 · 다시 해 볼까요?", new Vector2(W, H), out var root);
            endOverlay = root;
            string recap = win ? TutorialRecap()
                : "파티가 모두 쓰러졌어요. 코스트를 보면서 파랑(보호막) · 초록(회복) 카드로 버티고, 리더 스킬이 차면 바로 써 보세요.";
            ZoomModal(panel);
            var body = UIKit.Label("Recap", panel, recap, Mf(21), MenuKit.Text, TextAnchor.UpperLeft);
            body.lineSpacing = 1.25f;
            UIKit.Place(body.rectTransform, new Vector2(60, H - 90), new Vector2(W - 120, H - 210), new Vector2(0, 1));
            MenuKit.Button(panel, IsTrial ? "전투원 보기" : "튜토리얼 목록", MenuKit.Kind.Secondary, new Vector2(50, 60), new Vector2(240, 64), () => TutorialQuit(true));
            if (win)
                MenuKit.Button(panel, "메인 화면으로", MenuKit.Kind.Primary, new Vector2(W - 50, 60), new Vector2(280, 64), () => TutorialQuit(false), new Vector2(1, 0.5f), 22);
            else
                MenuKit.Button(panel, "다시 하기", MenuKit.Kind.Primary, new Vector2(W - 50, 60), new Vector2(240, 64), () =>
                {
                    StopAllCoroutines();
                    Tutorials.Start(tutorialId);
                    Destroy(gameObject);
                }, new Vector2(1, 0.5f), 22);
        }

        /// <summary>튜토리얼을 그만두고 튜토리얼 목록으로 (세이브 데이터 · 여정 기록 없음)</summary>
        void TutorialQuit() => TutorialQuit(true);

        void TutorialQuit(bool toList)
        {
            StopAllCoroutines();
            if (autoEditor != null) autoEditor.Close();
            if (IsTrial && toList) // 전투원 체험은 그 전투원의 [상호작용] 탭으로 돌아감
                MainMenuView.OpenGuide(BattleBootstrap.IsPrototypeScene, Tutorials.TrialChar(tutorialId));
            else
                MainMenuView.Open(BattleBootstrap.IsPrototypeScene, toList ? MainMenuView.Page.Tutorials : MainMenuView.Page.Hub);
            Destroy(gameObject);
        }
    }
}
