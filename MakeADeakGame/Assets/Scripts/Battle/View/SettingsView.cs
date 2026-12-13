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
        GameObject root;
        ScrollRect scroll;
        RectTransform body;
        float y;

        /// <param name="leaderName">지금 리더 전투원 이름 (리더 컷인 줄에 보여 줌). 전투 밖에서 열면 null</param>
        public SettingsView(RectTransform layer, string leaderName, Action onClosed)
        {
            this.layer = layer;
            this.leaderName = leaderName;
            this.onClosed = onClosed;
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
            const string about = "연출만 바꿔요 (전투 규칙 · 수치는 그대로). 고르면 바로 저장되고 적용돼요";
            if (touch) MenuKit.Label(panel, about, UIKit.Pt(UIKit.TypeStyle.Caption2), MenuKit.Text2, new Vector2(48, PanelH - 104f - 24f), new Vector2(PanelW - 96, 36));
            else MenuKit.Label(panel, about, MenuKit.Caption, MenuKit.Text2, new Vector2(150, PanelH - 58), new Vector2(740, 24));

            float viewH = PanelH - 104f - 30f - (touch ? 48f : 0f);
            scroll = MenuKit.Scroll("SettingsScroll", panel, new Vector2(40, 30), new Vector2(PanelW - 80, viewH), out body);
            y = 0f;

            // 터치 조작 (2026-12-07 모바일, MobileUI): 손패 · 버튼을 크게, 길게 눌러 정보 보기
            Head("조작");
            Row("화면 모드", "모바일: 큰 손패 · 버튼, 길게 누르면 정보만 보기. 자동: 휴대폰 · 태블릿이면 모바일\n전투 중에 바꾸면 다음 화면부터 적용돼요. 메인 메뉴 첫 화면의 버튼은 바로 바뀌어요",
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
            Row("웨이브 알림", "한 줄: 화면을 가리지 않고 위쪽에 한 줄로만 알려요 (다음 웨이브까지 기다리는 시간은 같아요)",
                new[] { "화면 전체", "한 줄" }, s.waveBanner ? 0 : 1, i => s.waveBanner = i == 0);

            MenuKit.FinishScroll(scroll, y + 8f, scrollY);
        }

        void Head(string text)
        {
            if (y > 0f) y += 10f;
            var t = UIKit.Label("Head", body, text, UIKit.FontSize(MenuKit.Headline, UIKit.TypeStyle.Title3), MenuKit.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Top(t.rectTransform, 8f, y, new Vector2(600f, HeadH));
            y += HeadH;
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
