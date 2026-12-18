using System;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 설정 화면 (2026-12-01). 전투 일시정지 화면의 [설정]에서 열림 (BattleView.OpenSettings).
    /// 컷인을 리더 · 일반 전투원별로 [모든 카드 / 필살기만 / 끔], 그 밖의 연출(SD 시전 동작 · 카드 이펙트 · 흔들림 · 숫자 · 알림)을 고름.
    /// 고르는 즉시 GameSettings에 저장되고 바로 적용됨. 전투 규칙 · 수치에는 영향 없음.
    /// 항목을 더할 때: GameSettingsData에 필드 → 여기 Build에 줄 하나 → 그 값을 읽는 연출 코드
    /// </summary>
    public class SettingsView
    {
        const float PanelH = 980f, RowGap = 8f;
        static float PanelW => MobileUI.PanelW(1500f, 0.78f, 1500f, 2200f); // 2026-12-13 반응형: 긴 휴대폰에서는 창도 넓게 (설명이 덜 꺾임)
        /// <summary>구역 제목 줄의 높이 · 고르는 칸 하나의 폭. 터치 (2026-12-13, HIG 글자 크기): 제목 55가 들어가는 높이, 칸 글자가 36~44로 들어가는 폭</summary>
        static float HeadH => MobileUI.Active ? 78f : 54f;
        static float SegW => MobileUI.Active ? 184f : 150f;
        /// <summary>한 줄의 높이: 터치면 고르는 칸(98)이 들어가게 (설명이 길어 여러 줄이면 Row가 그만큼 더 키움)</summary>
        static float RowH => MobileUI.Active ? MenuKit.SegH + 8f + 16f : 76f;

        static readonly string[] CutinLabels = { "모든 카드", "필살기만", "끔" };
        static readonly string[] OnOff = { "켬", "끔" };

        readonly RectTransform layer;
        readonly string leaderName;
        readonly Action onClosed;
        readonly string autoName;   // 지금 쓰는 오토 이름 (전투 중에만)
        readonly Action openAuto;   // 오토 설정 열기 (전투 중에만, 2026-12-15 일시정지의 [설정]과 [오토 설정]을 합침)
        readonly string autoBlocked; // 오토 설정을 열 수 없는 까닭 (있으면 버튼이 흐려지고 설명 자리에 이 글)
        readonly string controlsHelp; // 조작법 글 (전투 중에만, 2026-12-15 일시정지에서 옮겨 옴)
        GameObject root;
        ScrollRect scroll;
        RectTransform body;
        float y;

        /// <param name="leaderName">지금 리더 전투원 이름 (리더 컷인 줄에 보여 줌). 전투 밖에서 열면 null</param>
        /// <param name="autoName">지금 쓰는 오토 이름. openAuto와 함께 주면 맨 위에 '오토 전투' 줄이 생김</param>
        /// <param name="openAuto">오토 설정 화면 열기 (설정 화면은 여는 쪽이 닫음)</param>
        /// <param name="autoBlocked">오토 설정을 열 수 없는 까닭 (예: 저장 파티로 시작하지 않은 여정). null이면 열 수 있음</param>
        /// <param name="controlsHelp">조작법 글. 주면 맨 아래에 '조작법' 칸이 생김</param>
        public SettingsView(RectTransform layer, string leaderName, Action onClosed, string autoName = null, Action openAuto = null, string autoBlocked = null, string controlsHelp = null)
        {
            this.layer = layer;
            this.leaderName = leaderName;
            this.onClosed = onClosed;
            this.autoName = autoName;
            this.openAuto = openAuto;
            this.autoBlocked = autoBlocked;
            this.controlsHelp = controlsHelp;
            Build(0f);
        }

        public void Close()
        {
            if (root != null) Object.Destroy(root);
            root = null;
            onClosed?.Invoke();
        }

        /// <summary>값이 바뀌면 통째로 다시 그림 (스크롤 위치는 유지)</summary>
        void Rebuild()
        {
            float at = scroll != null && scroll.content != null ? scroll.content.anchoredPosition.y : 0f;
            if (root != null) Object.Destroy(root);
            Build(at);
        }

        void Build(float scrollY)
        {
            var s = GameSettings.Current;
            // 창 밖을 눌러도 닫히지 않게 (Sheet에 onClose를 안 넘김), 닫기 버튼은 단축키를 적어서 직접 만듦. 그 왼쪽에 [기본값으로]
            var panel = MenuKit.Sheet(layer, "설정", new Vector2(PanelW, PanelH), null, out root);
            // 터치 (2026-12-13): 위 줄 버튼 96 (창의 [닫기]와 같은 크기 190 × 96), 안내 글 30은 제목 옆에 들어가지 않아서 위 줄 아래에 따로 한 줄
            bool touch = MobileUI.Active;
            float closeW = touch ? 190f : 230f, resetW = touch ? 240f : 170f, topH = touch ? 96f : 56f, topY = PanelH - (touch ? 55f : 56f);
            int topFont = UIKit.FontSize(MenuKit.Body, UIKit.TypeStyle.Footnote);
            MenuKit.IconButton(panel, Glyph.Close, "닫기 (S / Esc)", MenuKit.Kind.Secondary, new Vector2(PanelW - 30, topY), new Vector2(closeW, topH), Close, new Vector2(1, 0.5f), topFont, "닫기");
            MenuKit.Button(panel, "기본값으로", MenuKit.Kind.Secondary, new Vector2(PanelW - 30 - closeW - 12, topY), new Vector2(resetW, topH), () =>
            {
                GameSettings.ResetToDefaults();
                Rebuild();
            }, new Vector2(1, 0.5f), topFont);
            string about = openAuto != null ? "오토 전투와 연출을 바꿔요 (전투 규칙 · 수치는 그대로). 고르면 바로 저장되고 적용돼요"
                                            : "연출만 바꿔요 (전투 규칙 · 수치는 그대로). 고르면 바로 저장되고 적용돼요";
            if (touch) MenuKit.Label(panel, about, UIKit.Pt(UIKit.TypeStyle.Caption2), MenuKit.Text2, new Vector2(48, PanelH - 104f - 24f), new Vector2(PanelW - 96, 36));
            else MenuKit.Label(panel, about, MenuKit.Caption, MenuKit.Text2, new Vector2(150, PanelH - 58), new Vector2(740, 24));

            float viewH = PanelH - 104f - 30f - (touch ? 48f : 0f);
            scroll = MenuKit.Scroll("SettingsScroll", panel, new Vector2(40, 30), new Vector2(PanelW - 80, viewH), out body);
            y = 0f;

            if (openAuto != null) // 전투 중: 오토 설정을 여기서 엶 (2026-12-15 사용자 요청: 설정과 오토 설정을 하나로)
            {
                Head("오토 전투");
                ButtonRow("오토 설정" + (string.IsNullOrEmpty(autoName) ? "" : $"  <size={UIKit.FontSize(MenuKit.Caption, UIKit.TypeStyle.Caption2)}><color={MenuKit.AccentHex}>지금: {autoName}</color></size>"),
                    autoBlocked ?? "오토가 낼 카드의 순서 · 조건 · 대상, 조커로 가져올 카드, 버리기 조건을 짜요. 파티마다 따로 저장돼요" + (MobileUI.Active ? "" : " (전투 중 O 키로도 열려요)"),
                    "오토 설정 열기", openAuto, autoBlocked == null);
            }

            // 터치 조작 (2026-12-07 모바일, MobileUI): 손패 · 버튼을 크게, 길게 눌러 정보 보기
            Head("조작");
            Row("화면 모드", "모바일: 큰 손패 · 버튼, 길게 누르면 정보만 보기. 자동: 휴대폰 · 태블릿이면 모바일\n메인 메뉴에서는 설정을 닫으면 바로, 전투 중에는 다음 화면부터 바뀌어요",
                new[] { "자동", "모바일", "컴퓨터" }, (int)s.touchUi, i => s.touchUi = (TouchUiMode)i);

            Head("컷인");
            Row("리더 컷인" + (string.IsNullOrEmpty(leaderName) ? "" : $"  <size={UIKit.FontSize(MenuKit.Caption, UIKit.TypeStyle.Caption2)}><color={MenuKit.AccentHex}>★ 지금 리더: {leaderName}</color></size>"),
                "리더 전투원의 카드와 리더 스킬. [필살기만]이면 리더 스킬을 쓸 때만 나와요",
                CutinLabels, (int)s.leaderCutin, i => s.leaderCutin = (CutinMode)i);
            Row("일반 전투원 컷인", "리더가 아닌 전투원의 카드. [필살기만]이면 그 전투원의 필살기 카드에서만 나와요",
                CutinLabels, (int)s.memberCutin, i => s.memberCutin = (CutinMode)i);
            Toggle("대기 컷인 미리 보기", MobileUI.Pick("손패 카드나 리더 스킬 버튼에 마우스를 올리면 컷인이 미리 들어와요. 끄면 카드를 집거나 낼 때만 나와요",
                    "손패 카드나 리더 스킬 버튼을 누르고 있으면 컷인이 미리 들어와요. 끄면 카드를 집거나 낼 때만 나와요"),
                s.cutinHover, on => s.cutinHover = on);
            Toggle("컷인 뒤 어둡게", "컷인이 떠 있는 동안 전장을 어둡게 덮어요",
                s.cutinDim, on => s.cutinDim = on);

            Head("전투원 · 이펙트");
            Toggle("SD 시전 동작", "카드를 낼 때 전투원이 공격 · 스킬 동작을 해요. 맞는 동작은 그대로예요",
                s.sdCastPose, on => s.sdCastPose = on);
            Row("카드 이펙트", "간단히: 손패 카드 위 장식 입자를 끄고 입자 수를 줄여요\n끔: 캐릭터 전용 이펙트와 입자 없이 게이지 같은 상태 표시만 남아요",
                new[] { "전체", "간단히", "끔" }, (int)s.cardFx, i => s.cardFx = (FxLevel)i);
            Row("타격 흔들림", "맞은 유닛이 떨리는 정도와 카스틸 사격의 화면 흔들림",
                new[] { "전체", "약하게", "끔" }, (int)s.shake, i => s.shake = (ShakeLevel)i);
            Row("피해 표시 시점", "닿는 순간: 탄 · 캡슐 같은 이펙트가 닿을 때 체력바와 숫자가 바뀌어요\n바로: 카드를 낸 순간 바뀌어요",
                new[] { "닿는 순간", "바로" }, s.impactSync ? 0 : 1, i => s.impactSync = i == 0);

            Head("화면 알림");
            Toggle("피해 · 회복 숫자", "유닛 위로 떠오르는 피해 · 회복 · 보호막 숫자. 상태이상 · 격파 글자는 그대로예요",
                s.damageNumbers, on => s.damageNumbers = on);
            Toggle("스킬 이름 띠", "리더 스킬 · 필살기를 쓰면 왼쪽에서 들어오는 이름 띠",
                s.skillBanner, on => s.skillBanner = on);
            Toggle("카드 남은 시간", "코스트가 모자란 카드 위의 모래시계와 남은 초. 끄면 어두운 막이 압력계처럼 돌며 걷히는 것만 보여요",
                s.cardWaitSeconds, on => s.cardWaitSeconds = on);
            Row("웨이브 알림", "한 줄: 화면을 가리지 않고 위쪽에 한 줄로만 알려요 (다음 웨이브까지 기다리는 시간은 같아요)",
                new[] { "화면 전체", "한 줄" }, s.waveBanner ? 0 : 1, i => s.waveBanner = i == 0);

            if (!string.IsNullOrEmpty(controlsHelp)) // 전투 조작법 (2026-12-15: 일시정지 화면에서 옮겨 옴)
            {
                Head("조작법");
                TextBlock(controlsHelp);
            }

            MenuKit.FinishScroll(scroll, y + 8f, scrollY);
        }

        void Head(string text)
        {
            if (y > 0f) y += 10f;
            var t = UIKit.Label("Head", body, text, UIKit.FontSize(MenuKit.Headline, UIKit.TypeStyle.Title3), MenuKit.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Top(t.rectTransform, 8f, y, new Vector2(600f, HeadH));
            y += HeadH;
        }

        /// <summary>한 줄: 왼쪽에 이름 + 설명, 오른쪽에 버튼 하나 (다른 화면으로 감)</summary>
        void ButtonRow(string title, string note, string button, Action onClick, bool enabled = true)
        {
            bool touch = MobileUI.Active;
            float w = PanelW - 80f - 20f, btnW = touch ? 420f : 260f, btnH = touch ? MenuKit.SegH : 56f, padX = 24f;
            float textW = w - btnW - 60f;
            var bg = UIKit.Img("Row", body, null, MenuKit.Surface2, true);
            SteamKit.Skin(bg, MenuKit.RowLook("설정 줄"), MenuKit.LineDim);
            int noteSize = touch ? UIKit.Pt(UIKit.TypeStyle.Caption2) : MenuKit.Caption, titleSize = touch ? UIKit.Pt(UIKit.TypeStyle.Subhead) : MenuKit.Body;
            float titleH = touch ? 52f : 28f, between = touch ? 4f : 6f, padY = touch ? 16f : 12f;
            var noteText = UIKit.Label("Note", bg.transform, note, noteSize, MenuKit.Text2, TextAnchor.UpperLeft);
            noteText.rectTransform.sizeDelta = new Vector2(textW, 10f);
            float noteH = Mathf.Ceil(noteText.preferredHeight);
            float h = Mathf.Max(RowH, padY + titleH + between + noteH + padY);
            MenuKit.Top(bg.rectTransform, 0f, y, new Vector2(w, h));
            float blockH = titleH + between + noteH, blockTop = h / 2f + blockH / 2f;
            MenuKit.Label(bg.transform, title, titleSize, MenuKit.Text, new Vector2(padX, blockTop - titleH / 2f), new Vector2(textW, titleH), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Place(noteText.rectTransform, new Vector2(padX, blockTop - titleH - between), new Vector2(textW, noteH), new Vector2(0f, 1f));
            var b = MenuKit.IconButton(bg.transform, Glyph.WindKey, button, MenuKit.Kind.Primary, new Vector2(w - 14f, h / 2f), new Vector2(btnW, btnH), onClick,
                new Vector2(1f, 0.5f), UIKit.FontSize(MenuKit.Body, UIKit.TypeStyle.Subhead));
            if (touch) TouchGrow.Skip(b);
            if (!enabled) MenuKit.SetEnabled(b, false);
            y += h + RowGap;
        }

        /// <summary>글만 있는 칸 (조작법): 폭에 맞춰 줄바꿈하고 높이는 글 높이만큼</summary>
        void TextBlock(string text)
        {
            bool touch = MobileUI.Active;
            float w = PanelW - 80f - 20f, padX = 24f, padY = touch ? 18f : 12f;
            var bg = UIKit.Img("Block", body, null, MenuKit.Surface2, true);
            SteamKit.Skin(bg, MenuKit.RowLook("설정 줄"), MenuKit.LineDim);
            var t = UIKit.Label("Text", bg.transform, text, touch ? UIKit.Pt(UIKit.TypeStyle.Footnote) : MenuKit.Caption + 1, MenuKit.Text, TextAnchor.UpperLeft);
            t.lineSpacing = 1.25f;
            t.rectTransform.sizeDelta = new Vector2(w - padX * 2f, 10f);
            float h = Mathf.Ceil(t.preferredHeight) + padY * 2f;
            MenuKit.Top(bg.rectTransform, 0f, y, new Vector2(w, h));
            UIKit.Place(t.rectTransform, new Vector2(padX, h - padY), new Vector2(w - padX * 2f, h - padY * 2f), new Vector2(0f, 1f));
            y += h + RowGap;
        }

        void Toggle(string title, string note, bool on, Action<bool> set) =>
            Row(title, note, OnOff, on ? 0 : 1, i => set(i == 0));

        /// <summary>한 줄: 왼쪽에 이름 + 설명, 오른쪽에 고르는 칸. 고르면 저장하고 다시 그림</summary>
        void Row(string title, string note, string[] labels, int selected, Action<int> set)
        {
            float w = PanelW - 80f - 20f; // 오른쪽 스크롤 막대 자리
            if (MobileUI.Active) { RowTouch(w, title, note, labels, selected, set); return; }
            bool twoLines = note.Contains("\n");
            float h = twoLines ? RowH + 20f : RowH;
            var bg = UIKit.Img("Row", body, null, MenuKit.Surface2, true);
            MenuKit.Top(bg.rectTransform, 0f, y, new Vector2(w, h));
            SteamKit.Skin(bg, MenuKit.RowLook("설정 줄"), MenuKit.LineDim);
            float segTotal = SegW * labels.Length + 8f;
            float noteH = twoLines ? 44f : 22f;
            // 이름 · 설명은 줄 가운데에 모아서 (터치에서 줄이 높아져도 떨어져 보이지 않게)
            float mid = h / 2f, blockH = 28f + 6f + noteH;
            MenuKit.Label(bg.transform, title, MenuKit.Body, MenuKit.Text, new Vector2(24f, mid + blockH / 2f - 14f), new Vector2(w - segTotal - 60f, 28f),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Label(bg.transform, note, MenuKit.Caption, MenuKit.Text2, new Vector2(24f, mid - blockH / 2f + noteH / 2f), new Vector2(w - segTotal - 60f, noteH),
                TextAnchor.MiddleLeft);
            MenuKit.Segmented(bg.transform, new Vector2(w - 14f - segTotal, h / 2f), SegW, labels, selected, i =>
            {
                if (i == selected) return;
                set(i);
                GameSettings.Save();
                Rebuild();
            });
            y += h + RowGap;
        }

        /// <summary>
        /// 터치 화면의 한 줄 (2026-12-13, HIG 글자 크기): 이름 42 · 설명 30. 설명은 고르는 칸 왼쪽 폭에 맞춰 줄바꿈하고 (대개 두 줄, 긴 것은 네 줄),
        /// 줄 높이는 글 높이에 맞춰 늘어남 (적어도 고르는 칸 98 + 위아래 여백)
        /// </summary>
        void RowTouch(float w, string title, string note, string[] labels, int selected, Action<int> set)
        {
            const float padX = 24f, padY = 16f, titleH = 52f, between = 4f;
            float segTotal = SegW * labels.Length + 8f, textW = w - segTotal - 60f;
            var bg = UIKit.Img("Row", body, null, MenuKit.Surface2, true);
            SteamKit.Skin(bg, MenuKit.RowLook("설정 줄"), MenuKit.LineDim);
            // 설명: 폭을 정하고 높이를 잼 (MenuKit.Block과 같은 방식)
            var noteText = UIKit.Label("Note", bg.transform, note, UIKit.Pt(UIKit.TypeStyle.Caption2), MenuKit.Text2, TextAnchor.UpperLeft);
            noteText.rectTransform.sizeDelta = new Vector2(textW, 10f);
            float noteH = Mathf.Ceil(noteText.preferredHeight);
            float h = Mathf.Max(RowH, padY + titleH + between + noteH + padY);
            MenuKit.Top(bg.rectTransform, 0f, y, new Vector2(w, h));
            // 이름 · 설명은 줄 가운데에 모아서 (좌하단 좌표)
            float blockH = titleH + between + noteH, blockTop = h / 2f + blockH / 2f;
            MenuKit.Label(bg.transform, title, UIKit.Pt(UIKit.TypeStyle.Subhead), MenuKit.Text, new Vector2(padX, blockTop - titleH / 2f), new Vector2(textW, titleH), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Place(noteText.rectTransform, new Vector2(padX, blockTop - titleH - between), new Vector2(textW, noteH), new Vector2(0f, 1f));
            MenuKit.Segmented(bg.transform, new Vector2(w - 14f - segTotal, h / 2f), SegW, labels, selected, i =>
            {
                if (i == selected) return;
                set(i);
                GameSettings.Save();
                Rebuild();
            });
            y += h + RowGap;
        }
    }
}
