using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 여정이 끝날 때 세이브 데이터로 남길 전투원을 고르는 창 (2026-11-29).
    /// 고른 전투원은 세이브 데이터 하나씩, 고르지 않은 전투원은 1명당 영혼석 1개. [저장하고 끝내기]를 누르면 onDone
    /// </summary>
    public static class SaveSelect
    {
        /// <summary>지금 떠 있는 선택 창 (같은 창이 겹쳐 뜨지 않게)</summary>
        static GameObject openRoot;

        public static void Open(RectTransform layer, RunState run, Action onDone)
        {
            ProficiencyStore.SettleJourney(run); // 숙련도 (2026-12-09): 여정 포기도 여기서 받음 (이미 받았으면 그대로)
            if (run == null || run.IsPrototype || run.IsTutorial || run.SaveSettled) { onDone?.Invoke(); return; } // 튜토리얼 · 이미 정산한 여정은 묻지 않음
            if (openRoot != null) return; // 이미 떠 있음 (끝내기 버튼을 연달아 눌러도 창은 하나)
            var picked = run.Party.Select(_ => true).ToList();
            string partyName = PartyName(run);
            var now = DateTime.Now;
            var saves = run.Party.Select(ch => CharSave.From(run, ch, partyName, now)).ToList();
            // 영혼석은 30층(1막 + 2막)을 모두 돌파한 여정에서만 생김 (2026-11-30 사용자 요청). 그 전에 끝나면 남기지 않은 전투원은 그냥 사라짐
            bool stonesAllowed = run.Map != null && run.Map.JourneyCleared;
            GameObject root = null;

            void Build()
            {
                if (root != null) Object.Destroy(root);
                var dim = UIKit.Img("SaveSelect", layer, null, new Color(0, 0, 0, 0.8f));
                UIKit.Stretch(dim.rectTransform); MobileUI.Bleed(dim); // 넓은 화면: 무대 밖 좌우까지 덮음
                dim.raycastTarget = true;
                root = dim.gameObject;
                openRoot = root;
                int stones = picked.Count(p => !p);
                string stoneLine = stonesAllowed
                    ? $"30층을 모두 돌파했어요! 고르지 않은 전투원은 1명당 <color={MenuKit.AccentHex}>영혼석 1개</color>가 돼요 (지금 {stones}개)."
                    : $"고르지 않은 전투원은 기록 없이 사라져요. <color={MenuKit.Text3Hex}>영혼석은 30층을 모두 돌파한 여정에서만 생겨요.</color>";
                string prof = ProficiencyStore.GainLine(run.ProficiencyGains); // 숙련도 (2026-12-09)
                if (prof.Length > 0) stoneLine += $"\n<color={MenuKit.AccentHex}>{prof}</color>";

                // 터치 (2026-12-13, HIG 글자 크기): 창 1500, 제목 61 · 안내 33 · 이름 42 · 칸 설명 30, 칸 330 × 310, 대표 버튼 480 × 144.
                // 아래에서부터 쌓음: 버튼 36~180 · 칸 204~514 · 안내 글 · 제목
                bool touch = MobileUI.Active;
                float W = MobileUI.PanelW(1240f, 0.8f, 1500f, 2200f), bh = touch ? 144f : MenuKit.H(64);
                float gap = 18f, tileW = touch ? (W - 80f - (run.Party.Count - 1) * gap) / Mathf.Max(1, run.Party.Count) : 270f, tileH = touch ? 310f : 300f;
                float tilesY = touch ? 36 + bh + 24 : 66 + bh;
                float descH = touch ? (prof.Length > 0 ? 160f : 120f) : (prof.Length > 0 ? 84f : 56f);
                float H = touch ? tilesY + tileH + 20 + descH + 16 + 92 : 576f + bh;
                var panelImg = SteamKit.Frame("Panel", dim.transform, MenuKit.PanelLook("세이브 고르기"), MenuKit.Surface, SteamKit.Brass);
                panelImg.raycastTarget = true;
                var panel = panelImg.rectTransform;
                UIKit.Place(panel, new Vector2(960, 540), new Vector2(W, H));
                MenuKit.Label(panel, "여정 끝 · 세이브 데이터", UIKit.FontSize(MenuKit.Title, UIKit.TypeStyle.Title2), MenuKit.Text, new Vector2(W / 2, H - (touch ? 54 : 50)), new Vector2(W - 60, touch ? 72 : 44), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
                var desc = MenuKit.Label(panel, $"남길 전투원을 고르세요. 전투원의 카드 · 장비 · 강화 · 공용 카드가 기록돼요.\n{stoneLine}",
                    UIKit.FontSize(MenuKit.Body, UIKit.TypeStyle.Caption1), MenuKit.Text2, new Vector2(W / 2, touch ? tilesY + tileH + 20 + descH / 2 : H - 112), new Vector2(W - 80, descH), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                if (touch) MenuKit.Fit(desc); // 숙련도 줄이 길면 30까지 줄어듦

                float x0 = (W - run.Party.Count * tileW - (run.Party.Count - 1) * gap) / 2f;
                for (int i = 0; i < run.Party.Count; i++)
                {
                    int idx = i;
                    var ch = run.Party[i];
                    bool on = picked[i];
                    var tile = MenuKit.Tile(panel, new Vector2(x0 + i * (tileW + gap), tilesY), new Vector2(tileW, tileH), on ? MenuKit.Surface3 : MenuKit.Surface2,
                        () => { picked[idx] = !picked[idx]; Build(); }, on, "남길 전투원");
                    var face = MenuKit.Face(tile, ch, touch ? 110 : 100, new Vector2(tileW / 2, tileH - 86), on ? MenuKit.Accent : SteamKit.BrassDark);
                    if (!on) foreach (var g in face.GetComponentsInChildren<Graphic>()) g.color *= new Color(0.5f, 0.5f, 0.5f, 1f);
                    // 고름 표시: 색만이 아니라 표시 칸으로도 (✓)
                    float boxD = touch ? 44f : 34f, boxPad = touch ? 16f : 20f;
                    var box = MenuKit.Plate(tile, "Check", new Vector2(tileW - boxPad, tileH - boxPad), new Vector2(boxD, boxD), "고름 표시", on ? SteamKit.Brass : new Color(0, 0, 0, 0.3f), on ? SteamKit.BrassHi : MenuKit.LineSoft, new Vector2(1, 1));
                    if (on) MenuKit.Icon(box.transform, Glyph.Check, touch ? 28 : 22, SteamKit.OnBrass, new Vector2(boxD / 2, boxD / 2));
                    MenuKit.Fit(MenuKit.Label(tile, ch.Name, UIKit.FontSize(MenuKit.Headline, UIKit.TypeStyle.Subhead), on ? MenuKit.Text : MenuKit.Text3,
                        new Vector2(tileW / 2, touch ? 124 : tileH - 172), new Vector2(tileW - 20, touch ? 52 : 32), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f)));
                    var s = saves[i];
                    MenuKit.Label(tile, on ? $"카드 {s.CardCount}장 · 장비 {s.equips.Count}개\n강화 {s.epiphanies.Count(e => e.epiphany)}종 · 공용 {s.commons.Count}장" : stonesAllowed ? $"<color={MenuKit.AccentHex}>영혼석 1개로</color>" : $"<color={MenuKit.Text3Hex}>남기지 않음</color>",
                        UIKit.FontSize(MenuKit.Caption, UIKit.TypeStyle.Caption2), MenuKit.Text2, new Vector2(tileW / 2, touch ? 54 : 60), new Vector2(tileW - 20, touch ? 80 : 56), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                }

                // 2026-12-15 사용자 요청: [전체 선택] · [전체 해제] (왼쪽 아래, 대표 버튼과 같은 줄). 이미 그 상태면 흐리게
                float allW = touch ? 330f : 190f;
                var selAll = MenuKit.IconButton(panel, Glyph.Check, "전체 선택", MenuKit.Kind.Secondary, new Vector2(40, 36 + bh / 2), new Vector2(allW, bh), () =>
                {
                    for (int i = 0; i < picked.Count; i++) picked[i] = true;
                    Build();
                }, null, UIKit.FontSize(MenuKit.Body, UIKit.TypeStyle.Footnote));
                MenuKit.SetEnabled(selAll, picked.Any(p => !p));
                var selNone = MenuKit.IconButton(panel, Glyph.Close, "전체 해제", MenuKit.Kind.Secondary, new Vector2(40 + allW + 16, 36 + bh / 2), new Vector2(allW, bh), () =>
                {
                    for (int i = 0; i < picked.Count; i++) picked[i] = false;
                    Build();
                }, null, UIKit.FontSize(MenuKit.Body, UIKit.TypeStyle.Footnote));
                MenuKit.SetEnabled(selNone, picked.Any(p => p));

                MenuKit.IconButton(panel, Glyph.Check, "저장하고 끝내기", MenuKit.Kind.Primary, new Vector2(W - 40, 36 + bh / 2), new Vector2(touch ? 480 : 340, bh), () =>
                {
                    if (run.SaveSettled) return; // 같은 여정을 두 번 정산하지 않음 (영혼석으로 바꾼 전투원이 저장까지 되던 버그)
                    run.SaveSettled = true;
                    var book = SaveStore.Load();
                    for (int i = 0; i < saves.Count; i++)
                        if (picked[i]) book.saves.Add(saves[i]);  // 고른 전투원만 저장
                        else if (stonesAllowed) book.soulStones++; // 남기지 않은 전투원: 30층을 모두 돌파했을 때만 영혼석 (저장은 하지 않음)
                    SaveStore.Save(book);
                    Object.Destroy(root);
                    openRoot = null;
                    onDone?.Invoke();
                }, new Vector2(1, 0.5f), UIKit.FontSize(22, UIKit.TypeStyle.Body));
            }

            Build();
        }

        static string PartyName(RunState run)
        {
            if (run.PartySlot < 0) return "";
            var book = PartyStore.Load();
            return run.PartySlot < book.parties.Count ? book.parties[run.PartySlot].name : "";
        }
    }
}
