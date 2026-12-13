using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static SteamPunkCard.Battle.View.TutorialGuide;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 여정 튜토리얼 (2026-11-29): 여정 지도에서 지도 · 이벤트 · 상점 · 정비소 · 장비 · 전투 보상을 직접 해 보며 배움.
    /// 지도는 Tutorials.CreateRun이 만든 것 (1층 이벤트 → 2층 상점 → 3층 정비소 갈래). 튜토리얼 동안에는 시킨 칸으로만 출발할 수 있고,
    /// 전투 칸에는 들어가지 않음 (전투는 기본 전투 튜토리얼에서). 끝나면 세이브 데이터 없이 메인 메뉴로
    /// </summary>
    public partial class JourneyMapView
    {
        TutorialGuide guide;   // null = 보통 여정
        MapNode[] tutPath;     // 이벤트 → 상점 → 정비소
        bool tutLootGiven;

        void JourneyTutorialBegin()
        {
            tutPath = Tutorials.JourneyPath(map);
            guide = new TutorialGuide(this, stage, Tutorials.Short(Tutorials.Journey), JourneySteps(), () => JourneyTutorialQuit(true), JourneyTutorialFinished, Toast);
            guide.Begin();
        }

        /// <summary>지금 단계에서 이 칸으로 출발할 수 있음. 못 하면 할 일을 다시 알려 줌</summary>
        bool JourneyTutorialAllowsDepart(MapNode n)
        {
            if (guide == null) return true;
            var s = guide.Current;
            if (s != null && !guide.Busy && s.Depart != null && s.Depart(n)) return true;
            guide.Nudge();
            return false;
        }

        // ───────────────────────────── 강조할 곳 ─────────────────────────────
        // 2026-12-09 새 배치: 자리를 숫자로 적어 두지 않고 화면에 실제로 놓인 것을 찾아서 가리킴 (휴대폰에서 양 끝으로 넓어져도 맞음)
        /// <summary>지도 판 (가로로 미는 지도 + 범례)</summary>
        Rect? MapRect() => guide.Find(contentLayer, "MapPanel", null, 0, 0f);
        /// <summary>오른쪽 상세 시트 (고른 칸의 적 · 보상 + [출발])</summary>
        Rect? SheetRect() => sheet == null ? (Rect?)null : guide.StageRect((RectTransform)sheet.transform, 0f);
        Rect? HeaderRect() => guide.Find(contentLayer, "Header", null, 0, 4f);
        Rect? PartyButtonRect() => guide.Find(contentLayer, "PartyButton");

        /// <summary>그 칸으로 가려면 지금 눌러야 하는 곳: 아직 안 골랐으면 지도의 그 칸, 골랐으면 시트 아래의 [출발]</summary>
        Rect? ChoiceRect(MapNode n)
        {
            if (n.Id == selectedId && sheet != null) return guide.Find(sheet.transform, "Depart");
            return nodeUis.TryGetValue(n.Id, out var ui) && ui.Root != null ? guide.StageRect(ui.Root, 10f) : (Rect?)null;
        }

        /// <summary>그 칸으로 가는 할 일 문구 (칸을 고르기 → [출발])</summary>
        string DepartTask(MapNode n, string what) => n.Id == selectedId ? "오른쪽 아래 [출발]을 누르세요" : $"지도에서 {what} 칸을 누르세요";

        /// <summary>지금 열린 창 (가운데 창 · 파티 창이면 그 창, 이벤트 · 상점 장면이면 오른쪽의 고르는 칸)</summary>
        Rect? ModalRect() => modal == null ? null : guide.Find(modal.transform, "Panel") ?? guide.Find(modal.transform, "Column", null, 0, 0f);

        // ───────────────────────────── 단계 ─────────────────────────────
        List<GuideStep> JourneySteps()
        {
            var s = new List<GuideStep>();
            s.Add(new GuideStep
            {
                Title = "여정 지도",
                Body = () => $"여정은 {Key("2막 × 15층")} 지도를 한 칸씩 골라 올라가는 거예요. 왼쪽에서 출발해 오른쪽 끝의 보스까지 가요.\n" +
                             "선으로 이어진 다음 층 칸으로만 갈 수 있어서, 어느 갈래로 갈지가 여정의 선택이에요.\n" +
                             "8층에는 모든 길이 만나는 중간 정비소, 14층에는 정비소 + 상점이 있어요.\n" +
                             MobileUI.Pick("지도는 끌거나 휠을 굴려 앞뒤 층을 볼 수 있고, 아래 진행 띠에 지금 어디쯤인지 나와요.", "지도는 끌어서 앞뒤 층을 볼 수 있고, 아래 진행 띠에 지금 어디쯤인지 나와요."),
                Target = MapRect, Dim = true,
            });
            s.Add(new GuideStep
            {
                Title = "칸의 종류",
                Body = () => "칸은 종류마다 메달 모양과 색이 달라요 (지도 아래 범례).\n" +
                             $"{Key("전투")}: 이기면 톱니 +{JourneyMap.CogsBattle}   {Key("정예")}: 더 센 적 · 톱니 +{JourneyMap.CogsElite} · 장비 1개\n" +
                             $"{Key("?")} 이벤트: 가 봐야 알아요 (강화 · 카드 · 장비 · 회복 · 톱니)   {Key("정비소")}: 수리 · 개조 · 부품 조립\n" +
                             $"{Key("상점")}: 카드 · 장비 구매, 카드 제거   {Key("보스")}: 막의 마지막 (톱니 +{JourneyMap.CogsBoss})",
                Target = MapRect, Dim = true,
            });
            s.Add(new GuideStep
            {
                Title = "위 줄",
                Body = () => $"파티 체력은 {Key("전투가 끝나도 이어져요")} (보호막은 초기화). 쓰러진 채 끝난 전투원은 빠지고, 정비소 · 이벤트로 복귀시켜요.\n" +
                             $"{Key("톱니")}는 여정 재화예요. 전투 · 이벤트로 얻고 상점 · 정비소에서 써요. 튜토리얼이라 {run.Cogs}개를 드렸어요.",
                Target = HeaderRect, Dim = true,
            });
            s.Add(new GuideStep
            {
                Title = "다음 칸 고르기",
                Body = () => "황동 고리가 빛나는 칸이 지금 갈 수 있는 칸이에요. 칸을 누르면 오른쪽 시트에 자세한 내용이 나와요.\n" +
                             "전투 칸은 웨이브마다 적 · 체력 · 공격과 약점 · 보상이 보이고, 이벤트 칸은 \"?\"로만 보여요.\n" +
                             "고른 칸으로 가려면 오른쪽 아래의 [출발] (고른 칸을 한 번 더 눌러도 돼요).",
                Task = () => DepartTask(tutPath[0], "이벤트(?)"),
                Target = () => ChoiceRect(tutPath[0]),
                Depart = n => n == tutPath[0],
                Done = () => map.Current == tutPath[0], After = 0.3f,
            });
            s.Add(new GuideStep
            {
                Title = "이벤트",
                Body = () => "이벤트마다 선택지가 있어요. 톱니를 내는 선택지도 있고, 카드나 전투원을 고르는 선택지도 있어요.\n" +
                             "떠돌이 기술자: [카드를 맡긴다]는 다 모은 카드 1종 강화, [부품을 받는다]는 톱니 +40.",
                Task = () => modal != null && map.CurrentCleared ? "[확인]을 누르세요" : "선택지 하나를 고르세요",
                Target = ModalRect,
                Done = () => map.CurrentCleared && modal == null, After = 0.4f,
            });
            s.Add(new GuideStep
            {
                Title = "상점으로",
                Body = () => "다음 층으로 올라가요. 상점 칸에 들어가면 주인이 서비스 톱니를 줘요.",
                Task = () => DepartTask(tutPath[1], "상점"),
                Target = () => ChoiceRect(tutPath[1]),
                Depart = n => n == tutPath[1],
                Done = () => map.Current == tutPath[1], After = 0.3f,
            });
            s.Add(new GuideStep
            {
                Title = "상점",
                Body = () => "진열된 카드 · 장비 4개 (첫 상품은 반값), 카드 1장 제거, 가끔 여정에 한 번뿐인 카드 복제가 나와요.\n" +
                             "카드를 사면 그 카드를 1장 모은 것과 같아요. 장비를 사면 누구에게 장착할지 골라요.\n" +
                             "가격은 지나온 칸이 많을수록 올라요.",
                Task = () => run.PendingLoot != null ? "산 장비를 받을 전투원의 '여기에 장착' 칸을 누르세요" : "원하는 상품을 사거나 [나가기]를 누르세요",
                Target = ModalRect,
                Done = () => map.CurrentCleared && modal == null, After = 0.4f,
            });
            s.Add(new GuideStep
            {
                Title = "정비소로",
                Body = () => "정비소는 체력을 고치거나 카드를 강화하거나 장비를 만드는 곳이에요.",
                Task = () => DepartTask(tutPath[2], "정비소"),
                Target = () => ChoiceRect(tutPath[2]),
                Depart = n => n == tutPath[2],
                Done = () => map.Current == tutPath[2], After = 0.3f,
            });
            s.Add(new GuideStep
            {
                Title = "정비소",
                Body = () => $"{Key("수리")}: 체력 {JourneyEvents.WorkshopHeal * 100:0}% 회복 + 빠진 전투원 복귀   {Key("개조")}: 다 모은 카드 1종 강화\n" +
                             $"{Key("부품 조립")}: 톱니 60으로 장비 1개   {Key("지나가기")}: 톱니 +{JourneyEvents.PassCogs}   — 하나만 골라요.",
                Task = () => modal != null && map.CurrentCleared ? "[확인]을 누르세요" : "[부품 조립]을 골라 장비를 얻어 보세요",
                Target = ModalRect,
                Done = () => map.CurrentCleared, After = 0.3f,
            });
            s.Add(new GuideStep
            {
                Title = "장비",
                Body = () => (tutLootGiven ? "정예 전투를 이기면 받는 것처럼, 장비 하나를 드릴게요.\n" : "") +
                             $"장비는 전투원마다 {Equipment.Slots}칸 (부위 구분 없음). 체력과 효과가 붙고, '추천' 표시가 어울리는 전투원이에요.\n" +
                             $"이미 꽉 찬 칸을 누르면 교체, 원하지 않으면 {Key("추출")}해서 톱니 +{Equipment.ExtractValue}.\n" +
                             "파티 전체에 걸리는 장비는 착용자가 전투에서 쓰러지면 효과가 끊겨요.",
                Task = () => run.PendingLoot == null && modal != null ? "[확인]을 누르세요" : "장비를 받을 전투원의 '여기에 장착' 칸을 누르세요",
                Target = ModalRect,
                Avoid = () => modal == null ? null : guide.FindAll(modal.transform, "Slot") ?? ModalRect(), // 말풍선이 장착 칸을 덮지 않게
                Enter = () =>
                {
                    // 부품 조립을 고르지 않았으면 장비를 하나 줌 (장비 화면을 꼭 보여 주려고)
                    if (!run.PromoteLoot()) { run.PendingLoot = Equipment.Roll(rng, run); tutLootGiven = true; }
                    if (modal == null) Resume();
                },
                Done = () => run.PendingLoot == null && run.LootQueue.Count == 0 && modal == null, After = 0.4f,
            });
            s.Add(new GuideStep
            {
                Title = "파티 · 장비",
                Body = () => "낀 장비와 전투원마다 모은 카드 · 강화는 [파티 · 장비]에서 언제든 볼 수 있어요.",
                Task = () => "[파티 · 장비]를 누르세요",
                Target = PartyButtonRect,
                Done = () => partySheetOpen, After = 0.4f,
            });
            s.Add(new GuideStep
            {
                Title = "파티 창",
                Body = () => "전투원마다 체력 · 장비 3칸 · 모은 카드와 강화가 보여요. 아래에는 덱 장수와 평균 코스트.\n" +
                             MobileUI.Pick("창 밖을 누르거나 [닫기] · Esc로 닫아요.", "창 밖을 누르거나 [닫기]로 닫아요."),
                Target = ModalRect,
                Skip = () => !partySheetOpen,
            });
            s.Add(new GuideStep
            {
                Title = "전투 칸",
                Body = () => "전투 칸을 고르고 [출발 · 전투]를 누르면 전투가 시작돼요. 한 판에 웨이브가 2~3개 이어지고, 층이 깊을수록 적이 세져요.\n" +
                             $"이기면 톱니를 받고 지도로 돌아와요 (정예는 장비도). 파티가 전멸하면 여정이 끝나요.\n" +
                             $"15층 보스를 쓰러뜨리면 2막으로 (체력 {RunState.ActHealPct * 100:0}% 회복), 2막 보스까지 이기면 여정 클리어.\n" +
                             "여정이 끝나면 세이브 데이터로 남길 전투원을 골라요. 전투하는 법은 [기본 전투] 튜토리얼에서 배워요.",
                Target = SheetRect, Dim = true,
                Enter = () => { if (partySheetOpen) ClosePartySheet(); },
            });
            s.Add(new GuideStep
            {
                Title = "여정 튜토리얼 끝",
                Body = () => "지도에서 칸을 골라 올라가고, 이벤트 · 상점 · 정비소에서 덱과 장비를 키우며, 전투에서 톱니를 모아요.\n" +
                             "발현 · 강화로 카드를 키우는 법은 [발현 · 강화 · 초강화] 튜토리얼에서 배워요.",
                NextLabel = "튜토리얼 끝내기",
            });
            return s;
        }

        void JourneyTutorialFinished()
        {
            var gains = Tutorials.MarkDone(Tutorials.Journey);
            CloseModal();
            if (gains != null && gains.Count > 0) Toast("튜토리얼 첫 완료 · " + ProficiencyStore.GainLine(gains), SteamKit.BrassHi); // 숙련도 (2026-12-09)
            // 터치 (2026-12-13): 글자 13pt (길면 11pt까지), 창과 버튼을 키움 (버튼 높이 112)
            bool t = Touch;
            float w = t ? 1500f : 1100f, h = t ? 700f : 480f;
            var panel = ModalPanel("튜토리얼 완료! · 여정", new Vector2(w, h), out modal, "튜토리얼 완료");
            var text = UIKit.Label("Recap", panel,
                "배운 것 정리\n" +
                $"• {Key("지도")}: 2막 × 15층. 선으로 이어진 다음 칸으로만 이동\n" +
                $"• {Key("칸")}: 전투(톱니) · 정예(톱니 + 장비) · 이벤트 · 정비소 · 상점 · 보스\n" +
                $"• {Key("톱니")}: 여정 재화. 상점 · 정비소 · 이벤트에서 씀\n" +
                $"• {Key("장비")}: 전투원마다 3칸. 원하지 않으면 추출해서 톱니로\n" +
                $"• {Key("체력")}은 전투 사이에 이어짐. 전멸하면 여정 끝 → 세이브 데이터",
                Fs(21, TFoot), MenuKit.Text, TextAnchor.UpperLeft);
            text.lineSpacing = 1.25f;
            if (t)
            {
                UIKit.Place(text.rectTransform, new Vector2(70, h - 124f), new Vector2(w - 140f, h - 124f - 170f), new Vector2(0, 1));
                FitLine(text, UIKit.MinFont);
            }
            else UIKit.Place(text.rectTransform, new Vector2(60, 390), new Vector2(980, 250), new Vector2(0, 1));
            float by = t ? 90f : 60f, bh = t ? 112f : 64f;
            var toList = MenuKit.Button(panel, "튜토리얼 목록", MenuKit.Kind.Secondary, new Vector2(50, by), new Vector2(t ? 360f : 240f, bh), () => JourneyTutorialQuit(true), null, Fs(20, TSub));
            TouchFont(toList, TSub);
            var toMain = MenuKit.Button(panel, "메인 화면으로", MenuKit.Kind.Primary, new Vector2(w - 50f, by), new Vector2(t ? 400f : 280f, bh), () => JourneyTutorialQuit(false), new Vector2(1, 0.5f), Fs(22, TBody));
            TouchFont(toMain, TBody);
        }

        /// <summary>튜토리얼을 그만두고 메인 메뉴로 (세이브 데이터 없음). toList면 튜토리얼 목록</summary>
        void JourneyTutorialQuit(bool toList)
        {
            MainMenuView.Open(BattleBootstrap.IsPrototypeScene, toList ? MainMenuView.Page.Tutorials : MainMenuView.Page.Hub);
            Destroy(gameObject);
        }
    }
}
