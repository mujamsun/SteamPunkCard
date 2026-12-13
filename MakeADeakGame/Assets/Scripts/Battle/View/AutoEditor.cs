using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using TS = SteamPunkCard.Battle.View.UIKit.TypeStyle;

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
        // 2026-12-13 HIG 글자 크기: 터치는 모든 글자가 30 이상이라 줄 높이 36 → 106 (칸 높이 88), 목록이 화면 폭을 다 씀 (공통 설정은 따로 넘겨 봄, BuildTouch)
        const float RowPad = 4f;
        static float RowHeight => MobileUI.Pick(36f, 106f);
        /// <summary>규칙 줄 안의 버튼 · 칸 높이</summary>
        static float CellH => MobileUI.Pick(31f, 88f);
        /// <summary>터치 창의 폭: 화면에서 쓸 수 있는 폭 전부 (적어도 1880). 1880보다 넓으면 남는 폭(Extra)을 카드 · 조건 칸이 나눠 가짐 (2026-12-13 반응형)</summary>
        static float TouchW => Mathf.Max(1880f, MobileUI.EdgeR - MobileUI.EdgeL + 30f);
        static float Extra => MobileUI.Active ? TouchW - 1880f : 0f;
        static float ListWidth => MobileUI.Pick(1045f, 1800f + Extra);
        static float ListHeight => MobileUI.Pick(668f, 578f);
        // 규칙 줄의 칸 자리 (줄 왼쪽 끝에서부터의 x · 폭). 터치는 버튼 사이를 20 이상 띄움 (TouchGrow가 누르는 범위를 122까지 넓혀도 이웃 버튼의 그림을 덮지 않게)
        static float WHandle => MobileUI.Pick(50f, 96f);
        static float XToggle => MobileUI.Pick(60f, 112f);
        static float WToggle => MobileUI.Pick(70f, 100f);
        static float XCard => MobileUI.Pick(140f, 224f);
        static float WCard => MobileUI.Pick(250f, 320f + Extra * 0.28f);
        static float XCond => MobileUI.Pick(400f, 556f + Extra * 0.28f);
        static float WCond => MobileUI.Pick(285f, 432f + Extra * 0.57f);
        static float WCondWide => MobileUI.Pick(330f, 536f + Extra * 0.57f);
        static float XPlus => MobileUI.Pick(690f, 1008f + Extra * 0.85f);
        static float XMinus => MobileUI.Pick(740f, 1112f + Extra * 0.85f);
        static float XValue => MobileUI.Pick(785f, 1196f + Extra * 0.85f);
        static float WValue => MobileUI.Pick(60f, 72f);
        static float XValuePlus => MobileUI.Pick(850f, 1268f + Extra * 0.85f);
        static float XUp => MobileUI.Pick(900f, 1484f + Extra);
        static float XDown => MobileUI.Pick(945f, 1588f + Extra);
        static float XDel => MobileUI.Pick(990f, 1692f + Extra);
        static float SmallW => MobileUI.Pick(40f, 84f);
        /// <summary>터치: 슬롯 탭 안에서 [규칙 목록] 대신 [공통 설정]을 보고 있음 (컴퓨터는 두 가지가 한 화면에 나란히)</summary>
        bool settingsPage;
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

            var panel = SteamKit.Frame("Panel", dim.transform, SteamKit.PanelLook("오토 설정"), SteamKit.Panel, SteamKit.Brass).rectTransform; // 2026-12-09 증기 계기판 UI
            if (MobileUI.Active) { BuildTouch(panel); return; } // 터치 화면은 배치가 다름 (2026-12-13 HIG 글자 크기)
            UIKit.Place(panel, new Vector2(960, 540), new Vector2(1580, 960));

            titleText = Label(panel, string.IsNullOrEmpty(partyName) ? "오토 설정" : $"오토 설정 · {partyName}", 32, new Vector2(790, 920), new Vector2(1000, 44), TextAnchor.MiddleCenter, FontStyle.Bold);
            if (viewSlot >= 0)
            {
                var rename = UIKit.Btn("Rename", panel, renaming ? "저장 (Enter)" : "슬롯 이름 바꾸기", renaming ? UIKit.Hex(0x2E7D4F) : UIKit.Neutral(0x30343F), Color.white, 17);
                UIKit.Place((RectTransform)rename.transform, new Vector2(1550, 920), new Vector2(200, 40), new Vector2(1, 0.5f));
                rename.onClick.AddListener(() => { if (renaming) { StopRename(true); Rebuild(); } else StartRename(); });
                if (renaming) RefreshRename();
            }
            Label(panel, HelpText, 16, new Vector2(790, 884), new Vector2(1480, 24), TextAnchor.MiddleCenter, FontStyle.Normal, new Color(1, 1, 1, 0.7f));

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

        const string HelpText = "이 파티 전용 오토예요. 규칙을 위에서부터 확인해서, 조건을 만족하고 지금 낼 수 있는 첫 카드를 사용해요 (같은 규칙에 맞는 카드가 여럿이면 손패 왼쪽부터). 바꾸면 바로 저장돼요.";

        // ───────────────────────────── 터치 화면 (2026-12-13 HIG 글자 크기) ─────────────────────────────
        /// <summary>
        /// 터치 배치: 글자가 전부 30 이상 · 누르는 칸 높이 88~96이라 컴퓨터 배치(규칙 18줄 + 오른쪽 공통 설정)가 한 화면에 안 들어감.
        /// 창을 화면 가득 (TouchW x 1060) 쓰고, 위에서부터 제목 줄(이름 바꾸기 · 닫기) → 설명 두 줄 → 탭 줄(기본 오토 · 슬롯 3개 · 이 오토 사용하기)
        /// → 규칙 목록 (화면 폭 전부, 세로 스크롤) → 아래 줄 (규칙 추가 · 템플릿 · 모두 지우기 · [공통 설정 보기]).
        /// 공통 설정(리더 스킬 · 조커 · 초강화 · 대상 · 버리기 명령)은 아래 줄 오른쪽 버튼으로 규칙 목록과 바꿔 봄 (세 열).
        /// 버튼 이름(Tab · Use · Add · Card · Row · Close)은 컴퓨터와 같음: 튜토리얼이 이름으로 찾음
        /// </summary>
        void BuildTouch(RectTransform panel)
        {
            const float H = 1060f, barH = 96f;
            float W = TouchW;
            UIKit.Place(panel, new Vector2(Extra > 0f ? MobileUI.CenterX : 960f, 540), new Vector2(W, H));
            int capF = UIKit.Pt(TS.Caption2);
            float topY = H - 16f - barH / 2f;

            // 제목 줄: 제목 (왼쪽) · 슬롯 이름 바꾸기 · 닫기 (오른쪽 위)
            const float closeW = 240f, renameW = 320f;
            titleText = Label(panel, string.IsNullOrEmpty(partyName) ? "오토 설정" : $"오토 설정 · {partyName}", UIKit.Pt(TS.Title3),
                new Vector2(40, topY), new Vector2(W - 80 - closeW - renameW - 32, 66), TextAnchor.MiddleLeft, FontStyle.Bold, null, new Vector2(0, 0.5f));
            var close = UIKit.Btn("Close", panel, "닫기 (Esc)", UIKit.Neutral(0x30343F), Color.white, UIKit.Pt(TS.Subhead));
            UIKit.Place((RectTransform)close.transform, new Vector2(W - 40, topY), new Vector2(closeW, barH), new Vector2(1, 0.5f));
            close.onClick.AddListener(Close);
            if (viewSlot >= 0)
            {
                var rename = UIKit.Btn("Rename", panel, renaming ? "저장 (Enter)" : "슬롯 이름 바꾸기", renaming ? UIKit.Hex(0x2E7D4F) : UIKit.Neutral(0x30343F), Color.white, UIKit.Pt(TS.Caption1));
                UIKit.Place((RectTransform)rename.transform, new Vector2(W - 40 - closeW - 16, topY), new Vector2(renameW, barH), new Vector2(1, 0.5f));
                rename.onClick.AddListener(() => { if (renaming) { StopRename(true); Rebuild(); } else StartRename(); });
                if (renaming) RefreshRename();
            }

            // 설명 (두 줄)
            float helpY = topY - barH / 2f - 8f - 38f;
            Label(panel, HelpText, capF, new Vector2(40, helpY), new Vector2(W - 80, 76), TextAnchor.MiddleLeft, FontStyle.Normal, new Color(1, 1, 1, 0.7f), new Vector2(0, 0.5f));

            // 탭: 기본 오토 + 슬롯 3개, 오른쪽 끝에 [이 오토 사용하기]
            float tabY = helpY - 38f - 10f - barH / 2f;
            const float useW = 380f;
            float tabW = Mathf.Min(460f, (W - 80f - useW - 4 * 12f) / 4f);
            for (int i = -1; i < AutoPresetBook.SlotCount; i++)
            {
                int slot = i;
                string name = slot < 0 ? "기본 오토" : book.slots[slot].name;
                bool viewing = viewSlot == slot;
                bool active = book.active == slot;
                var tab = UIKit.Btn("Tab", panel, name + (active ? "  <color=#7CFF9B>● 사용 중</color>" : ""),
                    viewing ? UIKit.Hex(0x4A3F7A) : UIKit.Neutral(0x2A2E3A), Color.white, capF);
                UIKit.Place((RectTransform)tab.transform, new Vector2(40 + (slot + 1) * (tabW + 12), tabY), new Vector2(tabW, barH), new Vector2(0, 0.5f));
                tab.onClick.AddListener(() => { viewSlot = slot; ruleBody = null; savedScroll = 0f; Rebuild(); });
            }
            if (book.active != viewSlot)
            {
                var use = UIKit.Btn("Use", panel, "이 오토 사용하기", UIKit.Hex(0x2E7D4F), Color.white, UIKit.Pt(TS.Footnote));
                UIKit.Place((RectTransform)use.transform, new Vector2(W - 40, tabY), new Vector2(useW, barH), new Vector2(1, 0.5f));
                use.onClick.AddListener(() => { book.active = viewSlot; Changed(); });
            }

            float contentTop = tabY - barH / 2f - 8f; // 탭 줄 아래: 여기서부터 규칙 목록 · 공통 설정 · 기본 오토 설명
            if (viewSlot < 0)
            {
                // 기본 오토 설명: 글이 길어서 스크롤 칸에
                var info = MenuKit.Scroll("DefaultInfo", panel, new Vector2(40, 30), new Vector2(W - 80, contentTop - 30f), out var body);
                MenuKit.FinishScroll(info, MenuKit.Block(body, DefaultInfoText, UIKit.Pt(TS.Caption1), Color.white, 0, 0, W - 80 - 24) + 10);
                return;
            }

            var preset = book.slots[viewSlot];
            var rules = preset.rules;
            // 아래 줄: 규칙 추가 · 템플릿 · 모두 지우기 (규칙 목록을 볼 때만) + 오른쪽 끝에 규칙 목록 ⇄ 공통 설정
            const float botY = 20f + 48f;
            if (!settingsPage)
            {
                var add = UIKit.Btn("Add", panel, $"규칙 추가 ({rules.Count}/{AutoPreset.MaxRules})", UIKit.Hex(0x3A3150), Color.white, capF);
                UIKit.Place((RectTransform)add.transform, new Vector2(40, botY), new Vector2(300, barH), new Vector2(0, 0.5f));
                add.interactable = rules.Count < AutoPreset.MaxRules;
                add.onClick.AddListener(() => AddRule(rules));
                var template = UIKit.Btn("Template", panel, "기본 오토 템플릿 (덮어씀)", UIKit.Hex(0x3A3150), Color.white, capF);
                UIKit.Place((RectTransform)template.transform, new Vector2(356, botY), new Vector2(390, barH), new Vector2(0, 0.5f));
                template.onClick.AddListener(() => LoadTemplate(preset));
                var clear = UIKit.Btn("Clear", panel, "규칙 모두 지우기", UIKit.Hex(0x6B2328), Color.white, capF);
                UIKit.Place((RectTransform)clear.transform, new Vector2(762, botY), new Vector2(290, barH), new Vector2(0, 0.5f));
                clear.onClick.AddListener(() => { preset.rules.Clear(); Changed(); });
            }
            var page = UIKit.Btn("Page", panel, settingsPage ? "규칙 목록 보기" : "공통 설정 보기", UIKit.Neutral(0x30343F), Color.white, UIKit.Pt(TS.Footnote));
            UIKit.Place((RectTransform)page.transform, new Vector2(W - 40, botY), new Vector2(360, barH), new Vector2(1, 0.5f));
            page.onClick.AddListener(() => { settingsPage = !settingsPage; Rebuild(); });

            if (settingsPage) { BuildSettingsTouch(panel, preset, contentTop); return; }

            // 규칙 목록: 머리글 한 줄 + 목록 (목록 맨 아래에 쓰는 법 안내가 한 줄 붙음, BuildRuleList)
            var head = UIKit.Hex(0xFFD36B);
            const float lx = 40f;
            float headY = contentTop - 20f;
            Label(panel, "≡ 끌기", capF, new Vector2(lx + 4, headY), new Vector2(106, 40), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            Label(panel, "사용", capF, new Vector2(lx + XToggle, headY), new Vector2(110, 40), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            Label(panel, "카드 (누르면 고르기)", capF, new Vector2(lx + XCard, headY), new Vector2(330, 40), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            Label(panel, "조건 (누르면 다음 · 길게 누르면 이전)", capF, new Vector2(lx + XCond, headY), new Vector2(550, 40), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            Label(panel, "값", capF, new Vector2(lx + XMinus, headY), new Vector2(240, 40), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            Label(panel, "위 · 아래 · 삭제", capF, new Vector2(lx + XUp, headY), new Vector2(300, 40), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            BuildRuleList(panel, rules, new Vector2(lx, botY + 48f + 12f));
            if (rules.Count == 0) // 목록 맨 위에는 쓰는 법 안내 한 줄이 있으니 그 아래에 (버튼이 아래 줄에 있어서 "오른쪽에서" → "아래에서")
                Label(panel, "규칙이 없어요. 아래에서 [규칙 추가] 또는 [기본 오토 템플릿]을 눌러 보세요.\n규칙이 없으면 오토는 카드를 내지 않고 리더 스킬과 선택 창만 처리해요.",
                    capF, new Vector2(lx + 8, headY - 20f - 80f), new Vector2(1700, 90), TextAnchor.UpperLeft, FontStyle.Normal, new Color(1, 1, 1, 0.6f), new Vector2(0, 1));
        }

        /// <summary>터치: 공통 설정 쪽 (세 열). 리더 스킬 · 초강화 / 조커 · 대상 적 / 버리기 명령</summary>
        void BuildSettingsTouch(RectTransform panel, AutoPreset preset, float top)
        {
            var head = UIKit.Hex(0xFFD36B);
            int headF = UIKit.Pt(TS.Caption1), capF = UIKit.Pt(TS.Caption2);
            const float ch = 84f, step = 94f, labelH = 44f;
            float colW = (TouchW - 80f - 2 * 60f) / 3f;
            float[] colX = { 40f, 40f + colW + 60f, 40f + (colW + 60f) * 2f };
            float labelY = top - 10f - labelH / 2f;         // 열의 첫 머리글 (가운데)
            float firstY = labelY - labelH / 2f - 8f - ch / 2f; // 그 아래 첫 칸 (가운데)
            var cell = new Vector2(colW, ch);

            // 1열: 리더 스킬 · 초강화 선택
            float x = colX[0], y = firstY;
            Label(panel, "리더 스킬", headF, new Vector2(x, labelY), new Vector2(colW, labelH), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            Cycler(panel, AutoConditionInfo.LeaderLabel(preset.leaderMode), new Vector2(x, y), cell, dir => { preset.leaderMode = Cycle(preset.leaderMode, dir); Changed(); });
            y -= step;
            ToggleBtn(panel, preset.shuffleLeftBeforeLeader, "리더 스킬 전에 셔플을 맨 왼쪽으로", new Vector2(x, y), colW, () => { preset.shuffleLeftBeforeLeader = !preset.shuffleLeftBeforeLeader; Changed(); }, ch, capF);
            y -= ch / 2f + 22f + labelH / 2f;
            Label(panel, "초강화 선택", headF, new Vector2(x, y), new Vector2(colW, labelH), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            y -= labelH / 2f + 8f + ch / 2f;
            Cycler(panel, AutoConditionInfo.DivineLabel(preset.divinePick), new Vector2(x, y), cell, dir => { preset.divinePick = Cycle(preset.divinePick, dir); Changed(); });

            // 2열: 조커로 가져올 카드 (방식 + 직접 고른 카드 1 → 2 → 3순위) · 카드를 낼 대상 적
            x = colX[1]; y = firstY;
            Label(panel, "조커로 가져올 카드", headF, new Vector2(x, labelY), new Vector2(colW, labelH), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            Cycler(panel, AutoConditionInfo.JokerLabel(preset.jokerPick), new Vector2(x, y), cell, dir => { preset.jokerPick = Cycle(preset.jokerPick, dir); Changed(); });
            var jokerCards = preset.EnsureJokerCards();
            bool specific = preset.jokerPick == AutoJokerPick.Specific;
            for (int s = 0; s < AutoPreset.JokerCardSlots; s++)
            {
                int si = s;
                string id = jokerCards[s];
                bool empty = string.IsNullOrEmpty(id);
                y -= step;
                // 컴퓨터는 작은 칸 셋을 가로로 (순위는 작은 글자로 윗줄), 터치는 열 폭 전부를 쓰는 칸 셋을 세로로 (순위 · 카드 이름 한 줄)
                var jb = UIKit.Btn("JokerCard", panel, $"<color=#B8AA9B>{s + 1}순위</color>   {(empty ? "+ 고르기" : AutoTargets.Label(id, knownCards))}",
                    specific ? UIKit.Hex(0x3A3150) : UIKit.Neutral(0x23262F), specific ? Color.white : new Color(1, 1, 1, 0.5f), capF);
                UIKit.Place((RectTransform)jb.transform, new Vector2(x, y), cell, new Vector2(0, 0.5f));
                if (!empty) AddStripe(jb.transform, TargetColorKnown(id));
                jb.onClick.AddListener(() => OpenCardPicker($"조커로 가져올 카드 ({si + 1}순위)", jokerCards[si], false, true, picked =>
                {
                    jokerCards[si] = picked;
                    preset.jokerPick = AutoJokerPick.Specific;
                    Changed();
                }));
            }
            y -= ch / 2f + 22f + labelH / 2f;
            Label(panel, "카드를 낼 대상 적", headF, new Vector2(x, y), new Vector2(colW, labelH), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            y -= labelH / 2f + 8f + ch / 2f;
            Cycler(panel, AutoConditionInfo.TargetLabel(preset.targetPick), new Vector2(x, y), cell, dir => { preset.targetPick = Cycle(preset.targetPick, dir); Changed(); });

            // 3열: 버리기 명령
            x = colX[2]; y = firstY;
            float numW = colW - 2f * (SmallW + 20f); // 장수를 고르는 줄: 켜고 끄는 칸 + [-] [+]
            Label(panel, "버리기 명령 (하나라도 맞으면 사용)", headF, new Vector2(x, labelY), new Vector2(colW, labelH), TextAnchor.MiddleLeft, FontStyle.Bold, head, new Vector2(0, 0.5f));
            ToggleBtn(panel, preset.discardOnPurge, "최종 보스 손패 소멸 직전", new Vector2(x, y), colW, () => { preset.discardOnPurge = !preset.discardOnPurge; Changed(); }, ch, capF);
            y -= step;
            ToggleBtn(panel, preset.discardCurse, $"손에 저주 {preset.discardCurseN}장 이상 · 낼 코스트 없음", new Vector2(x, y), numW, () => { preset.discardCurse = !preset.discardCurse; Changed(); }, ch, capF);
            SmallBtn(panel, "-", new Vector2(x + numW + 20f, y), () => { preset.discardCurseN = Mathf.Max(1, preset.discardCurseN - 1); Changed(); }, null, ch);
            SmallBtn(panel, "+", new Vector2(x + numW + 40f + SmallW, y), () => { preset.discardCurseN = Mathf.Min(15, preset.discardCurseN + 1); Changed(); }, null, ch);
            y -= step;
            ToggleBtn(panel, preset.discardHand, $"손패 {preset.discardHandN}장 이상 · 낼 카드 없음", new Vector2(x, y), numW, () => { preset.discardHand = !preset.discardHand; Changed(); }, ch, capF);
            SmallBtn(panel, "-", new Vector2(x + numW + 20f, y), () => { preset.discardHandN = Mathf.Max(1, preset.discardHandN - 1); Changed(); }, null, ch);
            SmallBtn(panel, "+", new Vector2(x + numW + 40f + SmallW, y), () => { preset.discardHandN = Mathf.Min(15, preset.discardHandN + 1); Changed(); }, null, ch);
            y -= step;
            ToggleBtn(panel, preset.discardWithGear, "버리기 장비를 꼈으면 준비될 때마다", new Vector2(x, y), colW, () => { preset.discardWithGear = !preset.discardWithGear; Changed(); }, ch, capF);
        }

        void AddRule(List<AutoRule> rules)
        {
            if (rules.Count >= AutoPreset.MaxRules) return;
            rules.Add(new AutoRule(AutoTargets.Any));
            scrollToEnd = true; // 새 규칙은 맨 아래에 생기니 거기로 스크롤
            Changed();
        }

        void LoadTemplate(AutoPreset preset)
        {
            preset.rules = AutoPreset.TemplateRules(knownCards.Select(d => d.Id).ToList());
            preset.leaderMode = AutoLeaderMode.WhenReady;
            preset.shuffleLeftBeforeLeader = true;
            preset.jokerPick = AutoJokerPick.ShuffleFirst;
            preset.divinePick = AutoDivinePick.Recommended;
            ruleBody = null; savedScroll = 0f;
            Changed();
        }

        static string DefaultInfoText =>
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
                "<color=#FFD36B>직접 짜려면 위의 슬롯 탭을 고르세요. 슬롯에서 [기본 오토 템플릿 불러오기]로 비슷한 규칙부터 시작할 수 있어요.</color>";

        void BuildDefaultInfo(RectTransform panel)
        {
            Label(panel, DefaultInfoText, 20, new Vector2(80, 760), new Vector2(1420, 600), TextAnchor.UpperLeft, FontStyle.Normal, Color.white, new Vector2(0, 1));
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

            BuildRuleList(panel, rules, new Vector2(30, 82));
            Label(panel, RuleHint(rules), 14, new Vector2(34, 60), new Vector2(1040, 20), TextAnchor.MiddleLeft, FontStyle.Normal, new Color(1, 1, 1, 0.55f), new Vector2(0, 0.5f));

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
            add.onClick.AddListener(() => AddRule(rules));

            var template = UIKit.Btn("Template", panel, "기본 오토 템플릿 (덮어씀)", UIKit.Hex(0x3A3150), Color.white, 17);
            UIKit.Place((RectTransform)template.transform, new Vector2(x + 220, 142), new Vector2(210, 44), new Vector2(0, 0.5f));
            template.onClick.AddListener(() => LoadTemplate(preset));

            var clear = UIKit.Btn("Clear", panel, "규칙 모두 지우기", UIKit.Hex(0x6B2328), Color.white, 17);
            UIKit.Place((RectTransform)clear.transform, new Vector2(x, 90), new Vector2(210, 44), new Vector2(0, 0.5f));
            clear.onClick.AddListener(() => { preset.rules.Clear(); Changed(); });
        }

        /// <summary>규칙 목록을 쓰는 법 한 줄 (컴퓨터: 목록 아래 · 터치: 목록 맨 끝)</summary>
        static string RuleHint(List<AutoRule> rules) =>
            $"규칙 {rules.Count}/{AutoPreset.MaxRules}개 · {MobileUI.Pick("마우스 휠", "위아래로 밀어서")}로 스크롤 · ≡ 칸을 잡고 끌면 순서가 바뀌어요 · 조건 옆 [+]로 두 번째 조건 (그리고 / 또는)";

        /// <summary>■ / □ 켜고 끄는 버튼</summary>
        static void ToggleBtn(RectTransform parent, bool on, string text, Vector2 pos, float width, Action onClick, float height = 38f, int font = 16)
        {
            var b = UIKit.Btn("Toggle", parent, (on ? "<color=#7CFF9B>■</color> " : "□ ") + text, UIKit.Neutral(0x2A2E3A), on ? Color.white : new Color(1, 1, 1, 0.6f), font);
            UIKit.Place((RectTransform)b.transform, pos, new Vector2(width, height), new Vector2(0, 0.5f));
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

        /// <param name="origin">목록의 왼쪽 아래 (창 좌표)</param>
        void BuildRuleList(RectTransform panel, List<AutoRule> rules, Vector2 origin)
        {
            bool touch = MobileUI.Active;
            var viewport = UIKit.Rect("Rules", panel);
            UIKit.Place(viewport, origin, new Vector2(ListWidth, ListHeight), new Vector2(0, 0));
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(0, 0, 0, 0); // 휠 스크롤을 받기 위한 투명 배경

            var body = UIKit.Rect("Body", viewport);
            body.anchorMin = new Vector2(0, 1);
            body.anchorMax = new Vector2(1, 1);
            body.pivot = new Vector2(0.5f, 1);
            float hintH = touch ? 56f : 0f; // 터치: 쓰는 법 안내 한 줄이 목록 맨 끝에 붙음 (컴퓨터는 목록 아래에 따로)
            float bodyHeight = RowTop(rules, rules.Count) + RowPad * 2f + hintH;
            body.sizeDelta = new Vector2(0, bodyHeight);
            if (touch)
            {
                var hint = UIKit.Label("Hint", body, RuleHint(rules), UIKit.Pt(TS.Caption2), new Color(1, 1, 1, 0.55f), TextAnchor.MiddleLeft);
                hint.rectTransform.anchorMin = new Vector2(0, 0);
                hint.rectTransform.anchorMax = new Vector2(1, 0);
                hint.rectTransform.pivot = new Vector2(0.5f, 0);
                hint.rectTransform.offsetMin = new Vector2(8, 4);
                hint.rectTransform.offsetMax = new Vector2(-8, 4 + 44);
            }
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
                float cellH = CellH, rowGap = RowHeight - cellH; // 칸 높이, 줄 사이 틈 (컴퓨터 31 · 5, 터치 88 · 18)
                float cy = h - rowGap - cellH / 2f; // 첫 줄의 세로 가운데 (줄 아래 끝이 0)
                // 글자 (2026-12-13 HIG): 터치는 30부터 (TouchGrow가 칸이 허락하면 44까지 키움), 컴퓨터는 예전 그대로
                int cellF = UIKit.FontSize(16, TS.Caption2);

                var row = UIKit.Rect("Row", body);
                row.anchorMin = row.anchorMax = new Vector2(0, 1);
                row.pivot = new Vector2(0, 1);
                row.anchoredPosition = new Vector2(0, -(RowPad + RowTop(rules, i)));
                row.sizeDelta = new Vector2(ListWidth, h - rowGap);

                // 끌기 손잡이 (번호)
                var handle = UIKit.Img("Handle", row, UIKit.RoundRectSmall, UIKit.Neutral(0x30343F), true);
                handle.raycastTarget = true;
                UIKit.Place(handle.rectTransform, new Vector2(4, cy), new Vector2(WHandle, cellH), new Vector2(0, 0.5f));
                var ht = UIKit.Label("Text", handle.transform, $"≡ {i + 1}", UIKit.FontSize(17, TS.Caption2), dimColor, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Stretch(ht.rectTransform, 2);
                var drag = handle.gameObject.AddComponent<DragRelay>();
                drag.OnBegin = _ => BeginDrag(idx, row, rules);
                drag.OnHeld = (screen, cam) => HoldDrag(screen, cam, rules);
                drag.OnEnd = () => EndDrag(rules);

                var toggle = UIKit.Btn("Enabled", row, rule.enabled ? "ON" : "OFF", rule.enabled ? UIKit.Hex(0x2E7D4F) : UIKit.Neutral(0x3A3D46), Color.white, cellF);
                UIKit.Place((RectTransform)toggle.transform, new Vector2(XToggle, cy), new Vector2(WToggle, cellH), new Vector2(0, 0.5f));
                toggle.onClick.AddListener(() => { rule.enabled = !rule.enabled; Changed(); });

                var cardBtn = UIKit.Btn("Card", row, AutoTargets.Label(rule.target, knownCards), UIKit.Neutral(0x2A2E3A), dimColor, UIKit.FontSize(18, TS.Caption2));
                UIKit.Place((RectTransform)cardBtn.transform, new Vector2(XCard, cy), new Vector2(WCard, cellH), new Vector2(0, 0.5f));
                AddStripe(cardBtn.transform, TargetColorKnown(rule.target));
                cardBtn.onClick.AddListener(() => OpenCardPicker("규칙이 볼 카드를 고르세요", rule.target, true, false, picked => { rule.target = picked; Changed(); }));

                ConditionCells(row, cy, rule.condition, rule.value, dimColor,
                    c => { rule.condition = c; rule.value = AutoConditionInfo.Range(c).def; Changed(); },
                    v => { rule.value = v; Changed(); }, rule.hasSecond ? WCondWide : WCond);
                if (!rule.hasSecond)
                    SmallBtn(row, "+", new Vector2(XPlus, cy), () =>
                    {
                        rule.hasSecond = true;
                        rule.condition2 = AutoCondition.CostAtLeast;
                        rule.value2 = AutoConditionInfo.Range(rule.condition2).def;
                        Changed();
                    }, UIKit.Hex(0x3A3150));

                SmallBtn(row, "▲", new Vector2(XUp, cy), () => { if (idx > 0) { rules.RemoveAt(idx); rules.Insert(idx - 1, rule); Changed(); } });
                SmallBtn(row, "▼", new Vector2(XDown, cy), () => { if (idx < rules.Count - 1) { rules.RemoveAt(idx); rules.Insert(idx + 1, rule); Changed(); } });
                SmallBtn(row, "×", new Vector2(XDel, cy), () => { rules.RemoveAt(idx); Changed(); }, UIKit.Hex(0x6B2328));

                if (rule.hasSecond) // 둘째 줄: 그리고 / 또는 + 두 번째 조건
                {
                    float cy2 = cy - RowHeight;
                    var join = UIKit.Btn("Join", row, rule.joinOr ? "└ <b>또는</b>  (둘 중 하나라도)" : "└ <b>그리고</b>  (둘 다 맞을 때)",
                        rule.joinOr ? UIKit.Hex(0x3A3150) : UIKit.Hex(0x23303A), dimColor, cellF);
                    UIKit.Place((RectTransform)join.transform, new Vector2(XCard, cy2), new Vector2(WCard, cellH), new Vector2(0, 0.5f));
                    join.onClick.AddListener(() => { rule.joinOr = !rule.joinOr; Changed(); });
                    ConditionCells(row, cy2, rule.condition2, rule.value2, dimColor,
                        c => { rule.condition2 = c; rule.value2 = AutoConditionInfo.Range(c).def; Changed(); },
                        v => { rule.value2 = v; Changed(); }, WCondWide);
                    SmallBtn(row, "×", new Vector2(XDel, cy2), () => { rule.hasSecond = false; Changed(); }, UIKit.Hex(0x4A2A30));
                }
            }
        }

        /// <summary>조건 칸 (좌클릭 다음 · 우클릭 이전) + 값 칸 (- 값 +)</summary>
        void ConditionCells(RectTransform row, float cy, AutoCondition cond, int value, Color dimColor, Action<AutoCondition> setCond, Action<int> setValue, float width)
        {
            Cycler(row, AutoConditionInfo.Label(cond, value), new Vector2(XCond, cy), new Vector2(width, CellH), dir =>
            {
                int ci = Array.IndexOf(Conditions, cond);
                setCond(Conditions[(ci + dir + Conditions.Length) % Conditions.Length]);
            });
            if (!AutoConditionInfo.HasValue(cond)) return;
            var range = AutoConditionInfo.Range(cond);
            SmallBtn(row, "-", new Vector2(XMinus, cy), () => setValue(Mathf.Max(range.min, value - range.step)));
            Label(row, value.ToString(), UIKit.FontSize(20, TS.Footnote), new Vector2(XValue, cy), new Vector2(WValue, CellH), TextAnchor.MiddleCenter, FontStyle.Bold, dimColor, new Vector2(0, 0.5f));
            SmallBtn(row, "+", new Vector2(XValuePlus, cy), () => setValue(Mathf.Min(range.max, value + range.step)));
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
            dropLine.anchoredPosition = new Vector2(0, -(RowPad + RowTop(rules, index)) + (RowHeight - CellH) * 0.5f); // 줄 사이 틈의 가운데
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
            if (dropLine != null) dropLine.anchoredPosition = new Vector2(0, -(RowPad + RowTop(rules, dropIndex)) + (RowHeight - CellH) * 0.5f);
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
            titleText.text = $"<size={UIKit.FontSize(20, TS.Caption2)}><color=#B8AA9B>슬롯 이름{(touchEntry != null ? "" : " (Enter 저장 · Esc 취소)")}</color></size>  {renameBuffer}{composition}{(caret ? "|" : " ")}";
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

            // 2026-12-13 HIG 글자 크기: 터치는 글자 30 이상 · 칸 348x88이라 창을 화면 가득 쓰고, 칸이 많으면 세로 스크롤 (컴퓨터는 240x50 칸이 한 화면에 다 들어감)
            bool touch = MobileUI.Active;
            int pickCols = touch ? Mathf.FloorToInt((TouchW - 80f + 10f) / 358f) : 5; // 터치: 화면 폭에 들어가는 만큼 여러 열
            float pw = touch ? TouchW - 20f : 1300f, ph = touch ? 1040f : 760f;
            var panel = SteamKit.Frame("Panel", dim.transform, SteamKit.PanelLook("오토 고르기"), SteamKit.Panel2, SteamKit.Brass).rectTransform;
            UIKit.Place(panel, new Vector2(Extra > 0f ? MobileUI.CenterX : 960f, 540), new Vector2(pw, ph));
            Label(panel, title, UIKit.FontSize(28, TS.Subhead), new Vector2(pw / 2f, ph - (touch ? 52 : 40)), new Vector2(pw - 100, touch ? 56 : 40), TextAnchor.MiddleCenter, FontStyle.Bold);

            RectTransform area;
            if (touch)
            {
                // 스크롤 칸: 위 = 제목 아래, 아래 = [취소] 위. 내용(Grid)의 높이는 칸 수에 맞춰 저절로 정해짐
                const float cancelH = 104f;
                float gridW = pickCols * 358f - 10f;
                float viewBot = 24f + cancelH + 16f, viewTop = ph - 96f;
                var viewport = UIKit.Rect("GridView", panel);
                UIKit.Place(viewport, new Vector2((pw - gridW) / 2f, viewBot), new Vector2(gridW, viewTop - viewBot), Vector2.zero);
                viewport.gameObject.AddComponent<RectMask2D>();
                viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0); // 빈 곳에서도 끌기를 받게
                area = UIKit.Rect("Grid", viewport);
                area.anchorMin = new Vector2(0, 1);
                area.anchorMax = new Vector2(1, 1);
                area.pivot = new Vector2(0.5f, 1);
                area.anchoredPosition = Vector2.zero;
                area.sizeDelta = Vector2.zero;
                var fitter = area.gameObject.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                var scroll = viewport.gameObject.AddComponent<ScrollRect>();
                scroll.content = area;
                scroll.viewport = viewport;
                scroll.horizontal = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 30f;
            }
            else
            {
                area = UIKit.Rect("Grid", panel);
                UIKit.Place(area, new Vector2(650, 680), new Vector2(1240, 560), new Vector2(0.5f, 1f));
            }
            var grid = area.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = touch ? new Vector2(348, 88) : new Vector2(240, 50);
            grid.spacing = touch ? new Vector2(10, 18) : new Vector2(8, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = pickCols;

            int optF = UIKit.FontSize(17, TS.Caption2), ownerF = UIKit.FontSize(13, TS.Caption2);
            var options = new List<(string id, string label, Color color)>();
            if (allowNone) options.Add(("", "<color=#B8AA9B>(비우기)</color>", new Color(0.4f, 0.4f, 0.45f)));
            if (groups)
                foreach (var g in AutoTargets.Groups) options.Add((g, "<b>" + AutoTargets.Label(g, knownCards) + "</b>", TargetColor(g)));
            foreach (var def in knownCards)
            {
                string owner = def.IsDerivative ? "파생" : CardView.OwnerName(def.Owner);
                options.Add((def.Id, $"{def.Name} <size={ownerF}><color=#B8AA9B>{owner}</color></size>", UIKit.CardColorOf(def.Color)));
            }

            if (touch)
            {
                // 2026-12-13 반응형: 칸들이 창을 채우게. 다섯 줄쯤으로 나뉘는 열 수를 고르고, 남는 폭 · 높이는 칸이 나눠 가짐 (칸이 많으면 예전처럼 88 높이로 스크롤)
                var view = ((RectTransform)area.parent).sizeDelta;
                int cols = Mathf.Clamp(Mathf.CeilToInt(options.Count / 5f), 4, pickCols), rows = Mathf.CeilToInt(options.Count / (float)cols);
                grid.constraintCount = cols;
                grid.cellSize = new Vector2((view.x - (cols - 1) * 10f) / cols, Mathf.Clamp((view.y - (rows - 1) * 18f) / rows, 88f, 160f));
                if (grid.cellSize.x >= 420f) { optF = UIKit.Pt(TS.Footnote); }
            }
            foreach (var o in options)
            {
                bool selected = o.id == (current ?? "");
                var btn = UIKit.Btn("Opt", area, o.label, selected ? UIKit.Hex(0x4A3F7A) : UIKit.Neutral(0x2A2E3A), Color.white, optF);
                TouchGrow.Skip(btn); // 칸 크기는 GridLayoutGroup이 정함 (터치: 글자는 30 그대로, 긴 이름은 두 줄)
                AddStripe(btn.transform, o.color);
                string id = o.id;
                btn.onClick.AddListener(() =>
                {
                    Object.Destroy(picker);
                    picker = null;
                    onPick(id);
                });
            }

            var cancel = UIKit.Btn("Cancel", panel, "취소", UIKit.Neutral(0x30343F), Color.white, UIKit.FontSize(18, TS.Subhead));
            UIKit.Place((RectTransform)cancel.transform, touch ? new Vector2(pw / 2f, 24f + 52f) : new Vector2(650, 44), touch ? new Vector2(320, 104) : new Vector2(180, 46));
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

        /// <param name="height">칸 높이 (안 주면 규칙 줄의 칸 높이)</param>
        static void SmallBtn(RectTransform parent, string text, Vector2 pos, Action onClick, Color? bg = null, float height = -1f)
        {
            var b = UIKit.Btn("Small", parent, text, bg ?? UIKit.Neutral(0x30343F), Color.white, UIKit.FontSize(18, TS.Footnote));
            UIKit.Place((RectTransform)b.transform, pos, new Vector2(SmallW, height > 0f ? height : CellH), new Vector2(0, 0.5f));
            b.onClick.AddListener(() => onClick());
        }

        /// <summary>좌클릭이면 다음 값, 우클릭이면 이전 값</summary>
        static RectTransform Cycler(RectTransform parent, string text, Vector2 pos, Vector2 size, Action<int> onCycle)
        {
            var img = UIKit.Img("Cycler", parent, UIKit.RoundRectSmall, UIKit.Neutral(0x2A2E3A), true);
            img.raycastTarget = true;
            UIKit.Place(img.rectTransform, pos, size, new Vector2(0, 0.5f));
            // 글자 (2026-12-13 HIG): 터치는 36, 긴 이름은 30까지 줄고 그래도 길면 두 줄 (칸 높이 84~88). 컴퓨터는 17에서 12까지 (예전 최소 11 → 12)
            int font = UIKit.FontSize(17, TS.Footnote);
            var t = UIKit.Label("Text", img.transform, $"◀  {text}  ▶", font, Color.white);
            t.resizeTextForBestFit = true; t.resizeTextMinSize = UIKit.FontSize(11, TS.Caption2); t.resizeTextMaxSize = font; // 긴 조건 이름은 글자를 줄여 한 줄에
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
