using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 오토 설정 화면. 파티마다 따로 저장되는 오토 설정(기본 오토 + 슬롯 3개)을 편집하고, 사용할 오토를 고름.
    /// 바꿀 때마다 onSave로 바로 저장.
    /// </summary>
    public class AutoEditor
    {
        static readonly AutoCondition[] Conditions = (AutoCondition[])Enum.GetValues(typeof(AutoCondition));

        readonly RectTransform layer;
        readonly List<CardDef> knownCards;
        readonly Action onClosed;
        readonly Action onSave;
        readonly AutoPresetBook book;
        readonly string partyName;
        int viewSlot;
        GameObject root, picker;

        // 규칙 목록 (스크롤). 다시 그려도 스크롤 위치가 유지되게 기억해 둠
        const float RowHeight = 36f, RowPad = 4f, ListWidth = 1045f, ListHeight = 668f;
        RectTransform ruleBody, ruleViewport;
        float savedScroll;
        bool scrollToEnd;
        // 끌어서 순서 바꾸기
        int dragFrom = -1, dropIndex = -1;
        RectTransform dragRow, dropLine;

        public bool IsOpen => root != null;
        /// <summary>튜토리얼 안내용 (2026-11-29): 보고 있는 탭 (-1 = 기본 오토), 화면 루트, 카드 고르기 창이 열려 있음</summary>
        public int ViewSlot => viewSlot;
        public Transform Root => root != null ? root.transform : null;
        public bool PickerOpen => picker != null;

        // 프리셋 이름 바꾸기 (2026-11-29). 한글 입력(IME)을 받으려고 파티 이름 바꾸기와 같은 방식
        const int NameMaxLength = 16;
        bool renaming;
        TouchTextEntry touchEntry; // 이름 바꾸기 중인 화면 키보드 (휴대폰 · 태블릿)
        string renameBuffer = "", composition = "";
        Text titleText;

        /// <param name="book">편집할 파티의 오토 설정</param>
        /// <param name="onSave">바뀔 때마다 호출 (파티 저장)</param>
        public AutoEditor(RectTransform layer, List<CardDef> knownCards, AutoPresetBook book, string partyName, Action onSave, Action onClosed)
        {
            this.layer = layer;
            this.knownCards = knownCards;
            this.onClosed = onClosed;
            this.onSave = onSave;
            this.book = book;
            this.partyName = partyName;
            book.EnsureSlots();
            viewSlot = book.active;
            Build();
        }

        public void Close()
        {
            if (renaming) { StopRename(false); Rebuild(); return; } // 이름 바꾸기부터 취소
            if (picker != null) { Object.Destroy(picker); picker = null; return; } // 카드 고르기 창부터 닫음
            if (root != null) Object.Destroy(root);
            root = null;
            onClosed?.Invoke();
        }

        void Changed()
        {
            book.EnsureSlots();
            onSave?.Invoke();
            Rebuild();
        }

        void Rebuild()
        {
            if (ruleBody != null) savedScroll = ruleBody.anchoredPosition.y;
            if (root != null) Object.Destroy(root);
            Build();
        }

        // ───────────────────────────── 화면 ─────────────────────────────
        void Build()
        {
            var dim = UIKit.Img("AutoEditor", layer, null, new Color(0, 0, 0, 0.75f));
            UIKit.Stretch(dim.rectTransform); MobileUI.Bleed(dim); // 넓은 화면: 무대 밖 좌우까지 덮음
            dim.raycastTarget = true;
            root = dim.gameObject;
            ruleBody = ruleViewport = dragRow = dropLine = null;
            dragFrom = dropIndex = -1;

            var panel = Ornate.Tag(UIKit.Img("Panel", dim.transform, UIKit.RoundRect, UIKit.Neutral(0x181B24), true), "auto.editor").rectTransform;
            UIKit.Hairline(panel.GetComponent<Image>());
            UIKit.Place(panel, new Vector2(960, 540), new Vector2(1580, 960));

            titleText = Label(panel, string.IsNullOrEmpty(partyName) ? "오토 설정" : $"오토 설정 · {partyName}", 32, new Vector2(790, 920), new Vector2(1000, 44), TextAnchor.MiddleCenter, FontStyle.Bold);
            if (viewSlot >= 0)
            {
                var rename = UIKit.Btn("Rename", panel, renaming ? "저장 (Enter)" : "슬롯 이름 바꾸기", renaming ? UIKit.Hex(0x2E7D4F) : UIKit.Neutral(0x30343F), Color.white, 17);
                UIKit.Place((RectTransform)rename.transform, new Vector2(1550, 920), new Vector2(200, 40), new Vector2(1, 0.5f));
                rename.onClick.AddListener(() => { if (renaming) { StopRename(true); Rebuild(); } else StartRename(); });
                if (renaming) RefreshRename();
            }
            Label(panel, "이 파티 전용 오토예요. 규칙을 위에서부터 확인해서, 조건을 만족하고 지금 낼 수 있는 첫 카드를 사용해요 (같은 규칙에 맞는 카드가 여럿이면 손패 왼쪽부터). 바꾸면 바로 저장돼요.",
                16, new Vector2(790, 884), new Vector2(1480, 24), TextAnchor.MiddleCenter, FontStyle.Normal, new Color(1, 1, 1, 0.7f));

            // 탭: 기본 오토 + 슬롯 3개
            for (int i = -1; i < AutoPresetBook.SlotCount; i++)
            {
                int slot = i;
                string name = slot < 0 ? "기본 오토" : book.slots[slot].name;
                bool viewing = viewSlot == slot;
                bool active = book.active == slot;
                var tab = UIKit.Btn("Tab", panel, name + (active ? "  <color=#7CFF9B>● 사용 중</color>" : ""),
                    viewing ? UIKit.Hex(0x4A3F7A) : UIKit.Neutral(0x2A2E3A), Color.white, 20);
                UIKit.Place((RectTransform)tab.transform, new Vector2(40 + (slot + 1) * 280, 830), new Vector2(270, 50), new Vector2(0, 0.5f));
                tab.onClick.AddListener(() => { viewSlot = slot; ruleBody = null; savedScroll = 0f; Rebuild(); });
            }

            if (book.active != viewSlot)
            {
                var use = UIKit.Btn("Use", panel, "이 오토 사용하기", UIKit.Hex(0x2E7D4F), Color.white, 20);
                UIKit.Place((RectTransform)use.transform, new Vector2(1540, 830), new Vector2(300, 50), new Vector2(1, 0.5f));
                use.onClick.AddListener(() => { book.active = viewSlot; Changed(); });
            }

            if (viewSlot < 0) BuildDefaultInfo(panel);
            else BuildSlot(panel, book.slots[viewSlot]);

            var close = UIKit.Btn("Close", panel, "닫기 (Esc)", UIKit.Neutral(0x30343F), Color.white, 20);
            UIKit.Place((RectTransform)close.transform, new Vector2(1430, 44), new Vector2(220, 52));
            close.onClick.AddListener(Close);
        }

        void BuildDefaultInfo(RectTransform panel)
        {
            Label(panel,
                "<b>기본 오토</b> (코드로 작성된 규칙 · 수정할 수 없음)\n\n" +
                "1. 리더 스킬이 준비되면 셔플을 맨 왼쪽으로 옮기고 바로 사용\n" +
                "2. 파생 카드: 트릭 → 딜 → 리드로우 → 카드 프레스 → 리바이 (뽑히면 바로 발동하는 파생 카드는 오토와 상관없이 저절로 발동)\n" +
                "3. 아군 최저 체력 50% 미만: 만능 수리 키트 / 불사 연결 / 응급 증기\n" +
                "    연쇄 수복: 80% 미만이고 지속 회복이 없으면 1장, 55% 미만(불사 연결 중에는 75%)이면 3개까지 겹침\n" +
                $"4. 탄약 응집 6 이상: 전탄 발사 · 연료 {BattleConfig.HammerFuelNeed} 이상: 설상가상(첫 대상에게 균열) → 난망질\n" +
                $"    연료 주입은 바로, 과급유는 코스트 5 이상일 때, 설상가상은 연료 {BattleConfig.HammerFuelNeed - BattleConfig.CrackFuelGain} 이상일 때\n" +
                "5. 오버클럭 · 기관 최신화: 꺼져 있으면 바로 사용\n" +
                "    스필디: 꺼진 지속 효과 카드는 바로, 아군 지속 효과가 4초 안에 끝나면 아무 스필디 카드로 기간 갱신, 효과 확장은 2배가 안 된 지속 효과가 있을 때\n" +
                "6. 밸브 개방(코스트 10 미만) → 드로우 → 조커 → 압력 조절\n" +
                "7. 화약 증량(탄약 응집 9 미만) → 방열 커튼(보스 광역기 직전) → 장전 사격\n" +
                "8. 셔플: 나유시우스가 리더면 리셔플용으로 들고 있다가 손패 2장 이하 · 리더 스킬 대기 20초 초과일 때만, 아니면 손패 3장 이상일 때 사용\n" +
                "9. 나유시우스가 리더가 아니면 리셔플은 코스트 8 이상일 때 일반 카드로 사용\n" +
                "10. 손패가 자연 드로우 한도에 닿으면 남는 카드 중 가장 싼 것부터 사용\n\n" +
                "<color=#FFD36B>직접 짜려면 위의 슬롯 탭을 고르세요. 슬롯에서 [기본 오토 템플릿 불러오기]로 비슷한 규칙부터 시작할 수 있어요.</color>",
                20, new Vector2(80, 760), new Vector2(1420, 600), TextAnchor.UpperLeft, FontStyle.Normal, Color.white, new Vector2(0, 1));
        }

        void BuildSlot(RectTransform panel, AutoPreset preset)
        {
            var rules = preset.rules;
            var head = UIKit.Hex(0xFFD36B);

            // 머리글 (목록은 패널 x 30에서 시작)
            Label(panel, "≡ 끌기", 15, new Vector2(34, 770), new Vector2(56, 24), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            Label(panel, "사용", 16, new Vector2(90, 770), new Vector2(70, 24), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            Label(panel, "카드 (누르면 고르기)", 16, new Vector2(170, 770), new Vector2(250, 24), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            Label(panel, MobileUI.Pick("조건 (좌클릭 다음 · 우클릭 이전)", "조건 (누르면 다음 · 길게 누르면 이전)"), 16, new Vector2(430, 770), new Vector2(340, 24), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            Label(panel, "값", 16, new Vector2(770, 770), new Vector2(150, 24), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            Label(panel, "위 · 아래 · 삭제", 16, new Vector2(930, 770), new Vector2(150, 24), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));

            if (rules.Count == 0)
                Label(panel, "규칙이 없어요. 오른쪽에서 [규칙 추가] 또는 [기본 오토 템플릿 불러오기]를 눌러 보세요.\n규칙이 없으면 오토는 카드를 내지 않고 리더 스킬과 선택 창만 처리해요.",
                    18, new Vector2(40, 700), new Vector2(1020, 60), TextAnchor.UpperLeft, FontStyle.Normal, new Color(1, 1, 1, 0.6f), new Vector2(0, 1));

            BuildRuleList(panel, rules);
            Label(panel, $"규칙 {rules.Count}/{AutoPreset.MaxRules}개 · {MobileUI.Pick("마우스 휠", "위아래로 밀어서")}로 스크롤 · ≡ 칸을 잡고 끌면 순서가 바뀌어요 · 조건 옆 [+]로 두 번째 조건 (그리고 / 또는)",
                14, new Vector2(34, 60), new Vector2(1040, 20), TextAnchor.MiddleLeft, FontStyle.Normal, new Color(1, 1, 1, 0.55f), new Vector2(0, 0.5f));

            // 오른쪽: 공통 설정
            float x = 1100;
            Label(panel, "리더 스킬", 18, new Vector2(x, 770), new Vector2(420, 24), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            Cycler(panel, AutoConditionInfo.LeaderLabel(preset.leaderMode), new Vector2(x, 732), new Vector2(430, 40), dir =>
            {
                preset.leaderMode = Cycle(preset.leaderMode, dir);
                Changed();
            });
            ToggleBtn(panel, preset.shuffleLeftBeforeLeader, "리더 스킬 전에 셔플을 맨 왼쪽으로", new Vector2(x, 688), 430, () => { preset.shuffleLeftBeforeLeader = !preset.shuffleLeftBeforeLeader; Changed(); });

            Label(panel, "조커로 가져올 카드", 18, new Vector2(x, 642), new Vector2(420, 24), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            Cycler(panel, AutoConditionInfo.JokerLabel(preset.jokerPick), new Vector2(x, 604), new Vector2(430, 40), dir =>
            {
                preset.jokerPick = Cycle(preset.jokerPick, dir);
                Changed();
            });
            // 직접 고른 카드 (1 → 2 → 3순위). 칸을 눌러 카드를 고르면 방식이 "직접 고른 카드"로 바뀜
            var jokerCards = preset.EnsureJokerCards();
            bool specific = preset.jokerPick == AutoJokerPick.Specific;
            for (int s = 0; s < AutoPreset.JokerCardSlots; s++)
            {
                int si = s;
                string id = jokerCards[s];
                bool empty = string.IsNullOrEmpty(id);
                string cardName = empty ? "+ 고르기" : AutoTargets.Label(id, knownCards);
                var jb = UIKit.Btn("JokerCard", panel, $"<size=12><color=#B8AA9B>{s + 1}순위</color></size>\n{cardName}",
                    specific ? UIKit.Hex(0x3A3150) : UIKit.Neutral(0x23262F), specific ? Color.white : new Color(1, 1, 1, 0.5f), 15);
                UIKit.Place((RectTransform)jb.transform, new Vector2(x + s * 146, 558), new Vector2(138, 44), new Vector2(0, 0.5f));
                if (!empty) AddStripe(jb.transform, TargetColorKnown(id));
                jb.onClick.AddListener(() => OpenCardPicker($"조커로 가져올 카드 ({si + 1}순위)", jokerCards[si], false, true, picked =>
                {
                    jokerCards[si] = picked;
                    preset.jokerPick = AutoJokerPick.Specific;
                    Changed();
                }));
            }

            Label(panel, "초강화 선택", 18, new Vector2(x, 514), new Vector2(200, 24), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            Cycler(panel, AutoConditionInfo.DivineLabel(preset.divinePick), new Vector2(x, 478), new Vector2(430, 38), dir =>
            {
                preset.divinePick = Cycle(preset.divinePick, dir);
                Changed();
            });

            Label(panel, "카드를 낼 대상 적", 18, new Vector2(x, 438), new Vector2(420, 24), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            Cycler(panel, AutoConditionInfo.TargetLabel(preset.targetPick), new Vector2(x, 402), new Vector2(430, 38), dir =>
            {
                preset.targetPick = Cycle(preset.targetPick, dir);
                Changed();
            });

            Label(panel, "버리기 명령 (하나라도 맞으면 사용)", 18, new Vector2(x, 362), new Vector2(430, 24), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            ToggleBtn(panel, preset.discardOnPurge, "최종 보스 손패 소멸 직전", new Vector2(x, 326), 430, () => { preset.discardOnPurge = !preset.discardOnPurge; Changed(); });
            ToggleBtn(panel, preset.discardCurse, $"손에 저주 {preset.discardCurseN}장 이상 · 낼 코스트 없음", new Vector2(x, 284), 330, () => { preset.discardCurse = !preset.discardCurse; Changed(); });
            SmallBtn(panel, "-", new Vector2(x + 340, 284), () => { preset.discardCurseN = Mathf.Max(1, preset.discardCurseN - 1); Changed(); });
            SmallBtn(panel, "+", new Vector2(x + 388, 284), () => { preset.discardCurseN = Mathf.Min(15, preset.discardCurseN + 1); Changed(); });
            ToggleBtn(panel, preset.discardHand, $"손패 {preset.discardHandN}장 이상 · 낼 카드 없음", new Vector2(x, 242), 330, () => { preset.discardHand = !preset.discardHand; Changed(); });
            SmallBtn(panel, "-", new Vector2(x + 340, 242), () => { preset.discardHandN = Mathf.Max(1, preset.discardHandN - 1); Changed(); });
            SmallBtn(panel, "+", new Vector2(x + 388, 242), () => { preset.discardHandN = Mathf.Min(15, preset.discardHandN + 1); Changed(); });
            ToggleBtn(panel, preset.discardWithGear, "버리기 장비를 꼈으면 준비될 때마다", new Vector2(x, 200), 430, () => { preset.discardWithGear = !preset.discardWithGear; Changed(); });

            var add = UIKit.Btn("Add", panel, $"규칙 추가 ({rules.Count}/{AutoPreset.MaxRules})", UIKit.Hex(0x3A3150), Color.white, 17);
            UIKit.Place((RectTransform)add.transform, new Vector2(x, 142), new Vector2(210, 44), new Vector2(0, 0.5f));
            add.interactable = rules.Count < AutoPreset.MaxRules;
            add.onClick.AddListener(() =>
            {
                if (rules.Count >= AutoPreset.MaxRules) return;
                rules.Add(new AutoRule(AutoTargets.Any));
                scrollToEnd = true; // 새 규칙은 맨 아래에 생기니 거기로 스크롤
                Changed();
            });

            var template = UIKit.Btn("Template", panel, "기본 오토 템플릿 (덮어씀)", UIKit.Hex(0x3A3150), Color.white, 17);
            UIKit.Place((RectTransform)template.transform, new Vector2(x + 220, 142), new Vector2(210, 44), new Vector2(0, 0.5f));
            template.onClick.AddListener(() =>
            {
                preset.rules = AutoPreset.TemplateRules(knownCards.Select(d => d.Id).ToList());
                preset.leaderMode = AutoLeaderMode.WhenReady;
                preset.shuffleLeftBeforeLeader = true;
                preset.jokerPick = AutoJokerPick.ShuffleFirst;
                preset.divinePick = AutoDivinePick.Recommended;
                ruleBody = null; savedScroll = 0f;
                Changed();
            });

            var clear = UIKit.Btn("Clear", panel, "규칙 모두 지우기", UIKit.Hex(0x6B2328), Color.white, 17);
            UIKit.Place((RectTransform)clear.transform, new Vector2(x, 90), new Vector2(210, 44), new Vector2(0, 0.5f));
            clear.onClick.AddListener(() => { preset.rules.Clear(); Changed(); });
        }

        /// <summary>■ / □ 켜고 끄는 버튼</summary>
        static void ToggleBtn(RectTransform parent, bool on, string text, Vector2 pos, float width, Action onClick)
        {
            var b = UIKit.Btn("Toggle", parent, (on ? "<color=#7CFF9B>■</color> " : "□ ") + text, UIKit.Neutral(0x2A2E3A), on ? Color.white : new Color(1, 1, 1, 0.6f), 16);
            UIKit.Place((RectTransform)b.transform, pos, new Vector2(width, 38), new Vector2(0, 0.5f));
            b.onClick.AddListener(() => onClick());
        }

        // ───────────────────────────── 규칙 목록 (스크롤 + 끌어서 순서 바꾸기) ─────────────────────────────
        /// <summary>규칙 한 줄의 높이: 두 번째 조건이 있으면 두 줄</summary>
        static float RowH(AutoRule r) => r != null && r.hasSecond ? RowHeight * 2f : RowHeight;

        /// <summary>i번째 규칙 줄의 윗변 (목록 내용 맨 위에서부터, 위쪽 여백 제외)</summary>
        static float RowTop(List<AutoRule> rules, int i)
        {
            float y = 0f;
            for (int k = 0; k < i && k < rules.Count; k++) y += RowH(rules[k]);
            return y;
        }

        void BuildRuleList(RectTransform panel, List<AutoRule> rules)
        {
            var viewport = UIKit.Rect("Rules", panel);
            UIKit.Place(viewport, new Vector2(30, 82), new Vector2(ListWidth, ListHeight), new Vector2(0, 0));
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(0, 0, 0, 0); // 휠 스크롤을 받기 위한 투명 배경

            var body = UIKit.Rect("Body", viewport);
            body.anchorMin = new Vector2(0, 1);
            body.anchorMax = new Vector2(1, 1);
            body.pivot = new Vector2(0.5f, 1);
            float bodyHeight = RowTop(rules, rules.Count) + RowPad * 2f;
            body.sizeDelta = new Vector2(0, bodyHeight);
            float maxScroll = Mathf.Max(0f, bodyHeight - ListHeight);
            body.anchoredPosition = new Vector2(0, scrollToEnd ? maxScroll : Mathf.Clamp(savedScroll, 0f, maxScroll));
            scrollToEnd = false;

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = body;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = false;
            scroll.scrollSensitivity = 30f;

            ruleBody = body;
            ruleViewport = viewport;

            for (int i = 0; i < rules.Count; i++)
            {
                var rule = rules[i];
                int idx = i;
                var dimColor = rule.enabled ? Color.white : new Color(1, 1, 1, 0.4f);
                float h = RowH(rule);
                float cy = h - 20.5f; // 첫 줄의 세로 가운데 (줄 아래 끝이 0)

                var row = UIKit.Rect("Row", body);
                row.anchorMin = row.anchorMax = new Vector2(0, 1);
                row.pivot = new Vector2(0, 1);
                row.anchoredPosition = new Vector2(0, -(RowPad + RowTop(rules, i)));
                row.sizeDelta = new Vector2(ListWidth, h - 5f);

                // 끌기 손잡이 (번호)
                var handle = UIKit.Img("Handle", row, UIKit.RoundRectSmall, UIKit.Neutral(0x30343F), true);
                handle.raycastTarget = true;
                UIKit.Place(handle.rectTransform, new Vector2(4, cy), new Vector2(50, 31), new Vector2(0, 0.5f));
                var ht = UIKit.Label("Text", handle.transform, $"≡ {i + 1}", 17, dimColor, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Stretch(ht.rectTransform, 2);
                var drag = handle.gameObject.AddComponent<DragRelay>();
                drag.OnBegin = _ => BeginDrag(idx, row, rules);
                drag.OnHeld = (screen, cam) => HoldDrag(screen, cam, rules);
                drag.OnEnd = () => EndDrag(rules);

                var toggle = UIKit.Btn("Enabled", row, rule.enabled ? "ON" : "OFF", rule.enabled ? UIKit.Hex(0x2E7D4F) : UIKit.Neutral(0x3A3D46), Color.white, 16);
                UIKit.Place((RectTransform)toggle.transform, new Vector2(60, cy), new Vector2(70, 31), new Vector2(0, 0.5f));
                toggle.onClick.AddListener(() => { rule.enabled = !rule.enabled; Changed(); });

                var cardBtn = UIKit.Btn("Card", row, AutoTargets.Label(rule.target, knownCards), UIKit.Neutral(0x2A2E3A), dimColor, 18);
                UIKit.Place((RectTransform)cardBtn.transform, new Vector2(140, cy), new Vector2(250, 31), new Vector2(0, 0.5f));
                AddStripe(cardBtn.transform, TargetColorKnown(rule.target));
                cardBtn.onClick.AddListener(() => OpenCardPicker("규칙이 볼 카드를 고르세요", rule.target, true, false, picked => { rule.target = picked; Changed(); }));

                ConditionCells(row, cy, rule.condition, rule.value, dimColor,
                    c => { rule.condition = c; rule.value = AutoConditionInfo.Range(c).def; Changed(); },
                    v => { rule.value = v; Changed(); }, rule.hasSecond ? 330f : 285f);
                if (!rule.hasSecond)
                    SmallBtn(row, "+", new Vector2(690, cy), () =>
                    {
                        rule.hasSecond = true;
                        rule.condition2 = AutoCondition.CostAtLeast;
                        rule.value2 = AutoConditionInfo.Range(rule.condition2).def;
                        Changed();
                    }, UIKit.Hex(0x3A3150));

                SmallBtn(row, "▲", new Vector2(900, cy), () => { if (idx > 0) { rules.RemoveAt(idx); rules.Insert(idx - 1, rule); Changed(); } });
                SmallBtn(row, "▼", new Vector2(945, cy), () => { if (idx < rules.Count - 1) { rules.RemoveAt(idx); rules.Insert(idx + 1, rule); Changed(); } });
                SmallBtn(row, "×", new Vector2(990, cy), () => { rules.RemoveAt(idx); Changed(); }, UIKit.Hex(0x6B2328));

                if (rule.hasSecond) // 둘째 줄: 그리고 / 또는 + 두 번째 조건
                {
                    float cy2 = cy - RowHeight;
                    var join = UIKit.Btn("Join", row, rule.joinOr ? "└ <b>또는</b>  (둘 중 하나라도)" : "└ <b>그리고</b>  (둘 다 맞을 때)",
                        rule.joinOr ? UIKit.Hex(0x3A3150) : UIKit.Hex(0x23303A), dimColor, 16);
                    UIKit.Place((RectTransform)join.transform, new Vector2(140, cy2), new Vector2(250, 31), new Vector2(0, 0.5f));
                    join.onClick.AddListener(() => { rule.joinOr = !rule.joinOr; Changed(); });
                    ConditionCells(row, cy2, rule.condition2, rule.value2, dimColor,
                        c => { rule.condition2 = c; rule.value2 = AutoConditionInfo.Range(c).def; Changed(); },
                        v => { rule.value2 = v; Changed(); }, 330f);
                    SmallBtn(row, "×", new Vector2(990, cy2), () => { rule.hasSecond = false; Changed(); }, UIKit.Hex(0x4A2A30));
                }
            }
        }

        /// <summary>조건 칸 (좌클릭 다음 · 우클릭 이전) + 값 칸 (- 값 +)</summary>
        void ConditionCells(RectTransform row, float cy, AutoCondition cond, int value, Color dimColor, Action<AutoCondition> setCond, Action<int> setValue, float width)
        {
            Cycler(row, AutoConditionInfo.Label(cond, value), new Vector2(400, cy), new Vector2(width, 31), dir =>
            {
                int ci = Array.IndexOf(Conditions, cond);
                setCond(Conditions[(ci + dir + Conditions.Length) % Conditions.Length]);
            });
            if (!AutoConditionInfo.HasValue(cond)) return;
            var range = AutoConditionInfo.Range(cond);
            SmallBtn(row, "-", new Vector2(740, cy), () => setValue(Mathf.Max(range.min, value - range.step)));
            Label(row, value.ToString(), 20, new Vector2(785, cy), new Vector2(60, 31), TextAnchor.MiddleCenter, FontStyle.Bold, dimColor, new Vector2(0, 0.5f));
            SmallBtn(row, "+", new Vector2(850, cy), () => setValue(Mathf.Min(range.max, value + range.step)));
        }

        void BeginDrag(int index, RectTransform row, List<AutoRule> rules)
        {
            if (ruleBody == null) return;
            dragFrom = dropIndex = index;
            dragRow = row;
            row.SetAsLastSibling(); // 다른 줄 위에 그려지게
            var cg = row.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0.8f;
            cg.blocksRaycasts = false;

            var line = UIKit.Img("DropLine", ruleBody, null, UIKit.Hex(0xFFD36B));
            dropLine = line.rectTransform;
            dropLine.anchorMin = dropLine.anchorMax = new Vector2(0, 1);
            dropLine.pivot = new Vector2(0, 0.5f);
            dropLine.sizeDelta = new Vector2(ListWidth, 3f);
            dropLine.anchoredPosition = new Vector2(0, -(RowPad + RowTop(rules, index)) + 2.5f);
        }

        /// <summary>끄는 동안 매 프레임: 줄이 포인터를 따라가고, 놓일 자리에 노란 선을 그림. 목록 위아래 끝 근처면 자동 스크롤</summary>
        void HoldDrag(Vector2 screen, Camera cam, List<AutoRule> rules)
        {
            if (dragRow == null || ruleBody == null || ruleViewport == null) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(ruleViewport, screen, cam, out var inView))
            {
                // 목록 영역의 왼쪽 아래가 (0, 0)
                float maxScroll = Mathf.Max(0f, ruleBody.sizeDelta.y - ListHeight);
                float scrollY = ruleBody.anchoredPosition.y;
                if (inView.y < 50f) scrollY += 700f * Time.unscaledDeltaTime;
                else if (inView.y > ListHeight - 50f) scrollY -= 700f * Time.unscaledDeltaTime;
                ruleBody.anchoredPosition = new Vector2(0, Mathf.Clamp(scrollY, 0f, maxScroll));
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(ruleBody, screen, cam, out var local)) return;
            float fromTop = Mathf.Clamp(-local.y, 0f, ruleBody.sizeDelta.y); // 목록 내용의 맨 위에서부터의 거리
            dragRow.anchoredPosition = new Vector2(12f, -(fromTop - RowHeight * 0.5f));
            // 놓일 자리: 줄 가운데보다 위면 그 줄 앞
            int count = rules.Count;
            dropIndex = count;
            for (int k = 0; k < count; k++)
                if (fromTop - RowPad < RowTop(rules, k) + RowH(rules[k]) * 0.5f) { dropIndex = k; break; }
            if (dropLine != null) dropLine.anchoredPosition = new Vector2(0, -(RowPad + RowTop(rules, dropIndex)) + 2.5f);
        }

        void EndDrag(List<AutoRule> rules)
        {
            int from = dragFrom, to = dropIndex;
            dragFrom = dropIndex = -1;
            dragRow = null;
            if (from < 0 || from >= rules.Count || to < 0) { Rebuild(); return; }
            int insert = to > from ? to - 1 : to; // 자기 자신을 빼고 나면 뒤쪽 자리는 한 칸 당겨짐
            if (insert == from) { Rebuild(); return; } // 제자리에 놓음
            var rule = rules[from];
            rules.RemoveAt(from);
            rules.Insert(Mathf.Clamp(insert, 0, rules.Count), rule);
            Changed();
        }

        // ───────────────────────────── 슬롯 이름 바꾸기 ─────────────────────────────
        /// <summary>호스트 화면이 매 프레임 부름. 이름을 바꾸는 중이면 키 입력을 여기서 다 처리하고 true (Esc도 여기서 취소로 씀)</summary>
        public bool HandleKeys(Keyboard kb)
        {
            if (!renaming) return false;
            if (touchEntry != null) // 휴대폰 화면 키보드 (2026-12-07 모바일)
            {
                renameBuffer = touchEntry.Text;
                if (renameBuffer.Length > NameMaxLength) renameBuffer = renameBuffer.Substring(0, NameMaxLength);
                int st = touchEntry.Poll();
                if (st != 0) { StopRename(st > 0); Rebuild(); }
                else RefreshRename();
                return true;
            }
            if (kb == null) return false;
            RefreshRename();
            if (string.IsNullOrEmpty(composition) && kb.backspaceKey.wasPressedThisFrame && renameBuffer.Length > 0)
                renameBuffer = renameBuffer.Substring(0, renameBuffer.Length - 1);
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) { StopRename(true); Rebuild(); }
            else if (kb.escapeKey.wasPressedThisFrame) { StopRename(false); Rebuild(); }
            return true;
        }

        void StartRename()
        {
            if (renaming || viewSlot < 0) return;
            renaming = true;
            renameBuffer = book.slots[viewSlot].name ?? "";
            composition = "";
            touchEntry = TouchTextEntry.Open(renameBuffer, NameMaxLength); // 휴대폰 · 태블릿이면 화면 키보드 (PC는 null)
            var kb = touchEntry == null ? Keyboard.current : null; // 화면 키보드가 열렸으면 글자는 거기서만 받음 (두 번 들어가지 않게)
            if (kb != null)
            {
                kb.onTextInput += OnTextInput;
                kb.onIMECompositionChange += OnComposition;
                kb.SetIMEEnabled(true);
            }
            Rebuild();
        }

        void StopRename(bool commit)
        {
            if (!renaming) return;
            renaming = false;
            if (touchEntry != null) { touchEntry.Close(); touchEntry = null; }
            var kb = Keyboard.current;
            if (kb != null)
            {
                kb.onTextInput -= OnTextInput;
                kb.onIMECompositionChange -= OnComposition;
                kb.SetIMEEnabled(false);
            }
            composition = "";
            if (!commit || viewSlot < 0) return;
            var n = renameBuffer.Trim();
            if (n.Length == 0) return;
            book.slots[viewSlot].name = n;
            onSave?.Invoke();
        }

        void OnTextInput(char ch)
        {
            if (!renaming || char.IsControl(ch)) return;
            if (renameBuffer.Length < NameMaxLength) renameBuffer += ch;
            composition = "";
            RefreshRename();
        }

        void OnComposition(IMECompositionString str)
        {
            composition = str.ToString();
            RefreshRename();
        }

        void RefreshRename()
        {
            if (titleText == null || !renaming) return;
            bool caret = Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f;
            titleText.text = $"<size=20><color=#B8AA9B>슬롯 이름{(touchEntry != null ? "" : " (Enter 저장 · Esc 취소)")}</color></size>  {renameBuffer}{composition}{(caret ? "|" : " ")}";
        }

        // ───────────────────────────── 카드 고르기 ─────────────────────────────
        /// <param name="groups">"아무 카드", "빨강 카드" 같은 묶음도 고를 수 있게</param>
        /// <param name="allowNone">"비우기"(빈 값 "")도 고를 수 있게</param>
        void OpenCardPicker(string title, string current, bool groups, bool allowNone, Action<string> onPick)
        {
            if (picker != null) Object.Destroy(picker);
            var dim = UIKit.Img("CardPicker", layer, null, new Color(0, 0, 0, 0.6f));
            UIKit.Stretch(dim.rectTransform); MobileUI.Bleed(dim); // 넓은 화면: 무대 밖 좌우까지 덮음
            dim.raycastTarget = true;
            picker = dim.gameObject;

            var panel = Ornate.Tag(UIKit.Img("Panel", dim.transform, UIKit.RoundRect, UIKit.Neutral(0x1E2230), true), "auto.option").rectTransform;
            UIKit.Hairline(panel.GetComponent<Image>());
            UIKit.Place(panel, new Vector2(960, 540), new Vector2(1300, 760));
            Label(panel, title, 28, new Vector2(650, 720), new Vector2(1200, 40), TextAnchor.MiddleCenter, FontStyle.Bold);

            var area = UIKit.Rect("Grid", panel);
            UIKit.Place(area, new Vector2(650, 680), new Vector2(1240, 560), new Vector2(0.5f, 1f));
            var grid = area.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(240, 50);
            grid.spacing = new Vector2(8, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;

            var options = new List<(string id, string label, Color color)>();
            if (allowNone) options.Add(("", "<color=#B8AA9B>(비우기)</color>", new Color(0.4f, 0.4f, 0.45f)));
            if (groups)
                foreach (var g in AutoTargets.Groups) options.Add((g, "<b>" + AutoTargets.Label(g, knownCards) + "</b>", TargetColor(g)));
            foreach (var def in knownCards)
            {
                string owner = def.IsDerivative ? "파생" : CardView.OwnerName(def.Owner);
                options.Add((def.Id, $"{def.Name} <size=13><color=#B8AA9B>{owner}</color></size>", UIKit.CardColorOf(def.Color)));
            }

            foreach (var o in options)
            {
                bool selected = o.id == (current ?? "");
                var btn = UIKit.Btn("Opt", area, o.label, selected ? UIKit.Hex(0x4A3F7A) : UIKit.Neutral(0x2A2E3A), Color.white, 17);
                AddStripe(btn.transform, o.color);
                string id = o.id;
                btn.onClick.AddListener(() =>
                {
                    Object.Destroy(picker);
                    picker = null;
                    onPick(id);
                });
            }

            var cancel = UIKit.Btn("Cancel", panel, "취소", UIKit.Neutral(0x30343F), Color.white, 18);
            UIKit.Place((RectTransform)cancel.transform, new Vector2(650, 44), new Vector2(180, 46));
            cancel.onClick.AddListener(() => { Object.Destroy(picker); picker = null; });
        }

        // ───────────────────────────── 헬퍼 ─────────────────────────────
        static T Cycle<T>(T value, int dir) where T : Enum
        {
            var all = (T[])Enum.GetValues(typeof(T));
            int i = Array.IndexOf(all, value);
            return all[(i + dir + all.Length) % all.Length];
        }

        static Color TargetColor(string target)
        {
            switch (target)
            {
                case AutoTargets.Red: return UIKit.CardColorOf(CardColor.Red);
                case AutoTargets.Blue: return UIKit.CardColorOf(CardColor.Blue);
                case AutoTargets.Green: return UIKit.CardColorOf(CardColor.Green);
                case AutoTargets.Yellow: return UIKit.CardColorOf(CardColor.Yellow);
                case AutoTargets.Purple: return UIKit.CardColorOf(CardColor.Purple);
                case AutoTargets.Any: return new Color(0.8f, 0.8f, 0.85f);
                case AutoTargets.Derivative: return new Color(1f, 1f, 1f);
            }
            foreach (var d in CardLibrary.AllDerivatives()) if (d.Id == target) return UIKit.CardColorOf(d.Color);
            return new Color(0.6f, 0.6f, 0.65f);
        }

        Color TargetColorKnown(string target)
        {
            var def = knownCards.FirstOrDefault(d => d.Id == target);
            return def != null ? UIKit.CardColorOf(def.Color) : TargetColor(target);
        }

        void AddStripe(Transform btn, Color color)
        {
            var stripe = UIKit.Img("Stripe", btn, null, color);
            stripe.rectTransform.anchorMin = new Vector2(0, 0);
            stripe.rectTransform.anchorMax = new Vector2(0, 1);
            stripe.rectTransform.pivot = new Vector2(0, 0.5f);
            stripe.rectTransform.sizeDelta = new Vector2(8, -8);
            stripe.rectTransform.anchoredPosition = new Vector2(4, 0);
        }

        static Text Label(RectTransform parent, string text, int size, Vector2 pos, Vector2 boxSize, TextAnchor anchor, FontStyle style,
            Color? color = null, Vector2? pivot = null)
        {
            var t = UIKit.Label("Label", parent, text, size, color ?? Color.white, anchor, style);
            UIKit.Place(t.rectTransform, pos, boxSize, pivot);
            return t;
        }

        static void SmallBtn(RectTransform parent, string text, Vector2 pos, Action onClick, Color? bg = null)
        {
            var b = UIKit.Btn("Small", parent, text, bg ?? UIKit.Neutral(0x30343F), Color.white, 18);
            UIKit.Place((RectTransform)b.transform, pos, new Vector2(40, 31), new Vector2(0, 0.5f));
            b.onClick.AddListener(() => onClick());
        }

        /// <summary>좌클릭이면 다음 값, 우클릭이면 이전 값</summary>
        static RectTransform Cycler(RectTransform parent, string text, Vector2 pos, Vector2 size, Action<int> onCycle)
        {
            var img = UIKit.Img("Cycler", parent, UIKit.RoundRectSmall, UIKit.Neutral(0x2A2E3A), true);
            img.raycastTarget = true;
            UIKit.Place(img.rectTransform, pos, size, new Vector2(0, 0.5f));
            var t = UIKit.Label("Text", img.transform, $"◀  {text}  ▶", 17, Color.white);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 11; t.resizeTextMaxSize = 17; // 긴 조건 이름은 글자를 줄여 한 줄에
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; // 두 줄이 안 들어가니 한 줄이 될 때까지 줄어듦
            UIKit.Stretch(t.rectTransform, 4);
            var relay = img.gameObject.AddComponent<ClickRelay>();
            var press = PressTimer.On(img); // 터치에는 우클릭이 없어서 길게 누르면 이전 값 (2026-12-07 모바일)
            MobileUI.ExpandHit(img, 4f);
            relay.OnClick = button =>
            {
                if (button == PointerEventData.InputButton.Left) onCycle(PressTimer.EatClick(press) ? -1 : 1);
                else if (button == PointerEventData.InputButton.Right) onCycle(-1);
            };
            return img.rectTransform;
        }
    }
}
