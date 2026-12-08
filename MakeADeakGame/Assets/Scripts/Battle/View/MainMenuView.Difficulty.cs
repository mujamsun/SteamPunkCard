using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 메인 메뉴 · 여정 난이도 고르기 (2026-12-08, 사용자 요청: 난이도 1~20).
    /// 전투 진입 화면의 [여정 시작] 바로 위에 ‹ 난이도 N › 줄과 그 단계에서 새로 붙는 규칙 한 줄. 가운데를 누르면 20단계 규칙표.
    /// 난이도 N으로 여정 30층을 돌파하면 N+1이 열림 (DifficultyStore). 규칙 · 수치는 Core/JourneyDifficulty. 전투 프로토타입에는 없음
    /// </summary>
    public partial class MainMenuView
    {
        void BuildDifficultyPicker(RectTransform root)
        {
            int level = DifficultyStore.Selected, open = DifficultyStore.Unlocked;
            const float right = 1860f, y = 228f, w = 420f, arrowW = 72f, h = 64f;

            var prev = MenuKit.Button(root, "‹", MenuKit.Kind.Secondary, new Vector2(right - w, y), new Vector2(arrowW, h), () => StepDifficulty(-1), new Vector2(0, 0.5f), 34);
            MenuKit.SetEnabled(prev, level > JourneyDifficulty.Min);
            var next = MenuKit.Button(root, "›", MenuKit.Kind.Secondary, new Vector2(right, y), new Vector2(arrowW, h), () => StepDifficulty(1), new Vector2(1, 0.5f), 34);
            MenuKit.SetEnabled(next, level < open);

            var mid = MenuKit.Button(root, $"<b>난이도 {level}</b><size={MenuKit.Caption}>  / {open}</size>", MenuKit.Kind.Plain,
                new Vector2(right - w / 2, y), new Vector2(w - arrowW * 2 - 16, h), OpenDifficultySheet, new Vector2(0.5f, 0.5f), MenuKit.Headline);
            mid.GetComponentInChildren<Text>().supportRichText = true;

            var rule = JourneyDifficulty.RuleAt(level);
            string line = level <= JourneyDifficulty.Min
                ? $"<color={MenuKit.Text2Hex}>지금까지의 여정 그대로 · 30층을 돌파하면 다음 난이도가 열려요</color>"
                : $"<color={MenuKit.AccentHex}>{rule.Title}</color> <color={MenuKit.Text2Hex}>· {JourneyDifficulty.StatLine(level)}</color>";
            MenuKit.Label(root, line, MenuKit.Caption, MenuKit.Text2, new Vector2(right, y - 48), new Vector2(720, 24), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
        }

        void StepDifficulty(int dir)
        {
            DifficultyStore.Selected = DifficultyStore.Selected + dir;
            Rebuild();
        }

        /// <summary>20단계 규칙표: 왼쪽 1~10, 오른쪽 11~20. 열린 단계는 누르면 그 단계로 고름</summary>
        void OpenDifficultySheet()
        {
            if (renaming) { StopRename(true); Rebuild(); }
            CloseSheet();
            int level = DifficultyStore.Selected, open = DifficultyStore.Unlocked;
            const float w = 1560f, rowH = 60f, rowGap = 6f, colW = 730f;
            const int perCol = 10;
            float h = 170 + perCol * (rowH + rowGap) + 40;
            var panel = MenuKit.Sheet(modalLayer, "여정 난이도", new Vector2(w, h), CloseSheet, out sheet);
            MenuKit.Label(panel, $"단계가 오를 때마다 아래 규칙이 하나씩 쌓여요. 난이도 N으로 30층을 돌파하면 N+1이 열려요. (지금 {open}단계까지 열림)",
                MenuKit.Caption, MenuKit.Text2, new Vector2(40, h - 112), new Vector2(w - 80, 24));
            for (int i = 0; i < JourneyDifficulty.Max; i++)
            {
                int lv = i + 1;
                var r = JourneyDifficulty.RuleAt(lv);
                bool unlocked = lv <= open, on = lv == level;
                float x = 40 + (i / perCol) * (colW + 20), top = h - 150 - (i % perCol) * (rowH + rowGap);
                var row = UIKit.Img("Lv" + lv, panel, UIKit.RoundRectSmall, on ? MenuKit.Surface3 : MenuKit.Surface2, true);
                UIKit.Place(row.rectTransform, new Vector2(x, top), new Vector2(colW, rowH), new Vector2(0, 1));
                if (unlocked) MenuKit.Clickable(row, () => { DifficultyStore.Selected = lv; CloseSheet(); Rebuild(); });
                if (on) MenuKit.SelectionBar(row.transform);
                Color c = unlocked ? MenuKit.Text : MenuKit.Text3;
                MenuKit.Label(row.transform, $"<b>{lv}</b>", MenuKit.Headline, on ? MenuKit.Accent : c, new Vector2(18, rowH / 2), new Vector2(50, 30), TextAnchor.MiddleCenter);
                MenuKit.Label(row.transform, $"<b>{r.Title}</b>", MenuKit.Body, c, new Vector2(78, rowH / 2), new Vector2(150, 28));
                MenuKit.Label(row.transform, unlocked ? r.Desc : $"<color={MenuKit.Text3Hex}>잠김 · {r.Desc}</color>", MenuKit.Caption, MenuKit.Text2, new Vector2(232, rowH / 2), new Vector2(colW - 250, 44));
            }
        }
    }
}
