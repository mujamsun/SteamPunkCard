using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TS = SteamPunkCard.Battle.View.UIKit.TypeStyle;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 메인 메뉴 · 영혼석으로 전투원 해금 (2026-12-01, 사용자 요청). 규칙 · 계산은 Core/SoulUnlock.
    /// - 전투원 보기 위 줄 오른쪽: 가진 영혼석 · 다음 해금 비용, 잠긴 전투원을 보고 있으면 [해금 · 영혼석 N개] (모자라면 누를 수 없고 몇 개 모자란지)
    /// - 잠긴 전투원도 소개 · 카드 탭은 그대로 볼 수 있음 (뭘 살지 고를 수 있게)
    /// - 잠긴 전투원은 파티 편성에서 넣을 수 없고, 이미 저장된 파티에 들어 있으면 그 파티로는 출발할 수 없음 (파티는 그대로 둠: 해금하면 다시 쓸 수 있게)
    /// 전투 프로토타입은 잠금 없음 (나유시우스와 같은 규칙)
    /// </summary>
    public partial class MainMenuView
    {
        /// <summary>영혼석 · 해금 목록. 화면을 다시 그릴 때마다 새로 읽음 (세이브 탭 · 여정 끝에서도 같은 저장 데이터를 고침)</summary>
        SaveBook soulBook;

        void ReloadSouls() => soulBook = SaveStore.Load();

        /// <summary>영혼석으로 해금해야 하는데 아직 안 한 전투원</summary>
        bool SoulLocked(string charId) => !prototype && !SoulUnlock.IsUnlocked(soulBook, charId);

        /// <summary>지금 파티에 넣을 수 없는 전투원 (영혼석 잠금 또는 나유시우스의 최종 보스 잠금)</summary>
        bool CharLocked(string charId) => !prototype && (NayuUnlock.IsLocked(charId) || SoulLocked(charId));

        /// <summary>이 파티에 들어 있는 잠긴 전투원의 이름들. 없으면 빈 목록</summary>
        List<string> LockedMemberNames(PartyPreset p) =>
            p.members.Where(CharLocked).Select(id => CardLibrary.Character(id)?.Name ?? id).ToList();

        /// <summary>목록 · 칸에 붙이는 짧은 잠금 표시</summary>
        string LockTag(string charId) =>
            SoulLocked(charId) ? $"잠김 · 영혼석 {SoulUnlock.NextCost(soulBook)}개" : "잠김 · 최종 보스 보상";

        /// <summary>이름 끝 글자의 받침에 맞는 조사 (이소카 → 를, 스필디 → 를, 콜스틴 → 을)</summary>
        static string Josa(string word, string withFinal, string withoutFinal)
        {
            if (string.IsNullOrEmpty(word)) return withFinal;
            char c = word[word.Length - 1];
            if (c < 0xAC00 || c > 0xD7A3) return withFinal;
            return (c - 0xAC00) % 28 != 0 ? withFinal : withoutFinal;
        }

        /// <summary>잠긴 전투원의 초상을 어둡게</summary>
        static void DimPortrait(RectTransform portrait)
        {
            foreach (var g in portrait.GetComponentsInChildren<Graphic>()) g.color *= new Color(0.25f, 0.25f, 0.3f, 1f);
        }

        /// <summary>전투원 보기 위 줄 오른쪽: 영혼석 · 다음 해금 비용 · (잠긴 전투원이면) 해금 버튼</summary>
        void BuildUnlockBar(RectTransform root, CharacterDef ch)
        {
            int stones = soulBook.soulStones, cost = SoulUnlock.NextCost(soulBook), lack = SoulUnlock.Shortage(soulBook);
            string have = $"<color={MenuKit.AccentHex}><b>{stones}</b></color>"; // 가진 영혼석: 보석 아이콘 + 개수 (2026-12-18)
            // 2026-12-13 HIG 글자 크기: 터치는 36 (컴퓨터 24), 해금 버튼은 글자가 들어가게 넓힘
            bool touch = MobileUI.Active;
            int stoneF = UIKit.FontSize(MenuKit.Headline, TS.Footnote);
            float lineH = touch ? 50f : 34f;
            if (!SoulLocked(ch.Id))
            {
                // 살 것이 없는 전투원: 가진 영혼석과 다음 비용만
                bool anyLeft = !prototype && SoulUnlock.LockedIds(soulBook).Count > 0;
                string next = prototype ? "" : anyLeft ? $"   <color={MenuKit.Text2Hex}>다음 해금 {cost}개</color>" : $"   <color={MenuKit.Text2Hex}>전투원을 모두 해금했어요</color>";
                MenuKit.LeadIcon(TouchType.Sans(MenuKit.Label(root, have + next, stoneF, MenuKit.Text, new Vector2(EdgeR, MenuKit.NavY), new Vector2(700, lineH), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f))), MenuKit.IconGem, MenuKit.GemTint);
                return;
            }

            float bw = touch ? 440f : 340f;
            string id = ch.Id;
            var buy = MenuKit.IconButton(root, Glyph.Lock, $"해금 · 영혼석 {cost}개", MenuKit.Kind.Primary,
                new Vector2(EdgeR, MenuKit.NavY), new Vector2(bw, MenuKit.BarH), () => OpenUnlockSheet(id), new Vector2(1, 0.5f), UIKit.FontSize(22, TS.Footnote));
            buy.name = "UnlockButton";
            MenuKit.SetEnabled(buy, lack == 0);
            string note = lack > 0 ? $"   <color={MenuKit.WarnHex}>{lack}개 모자라요</color>" : "";
            MenuKit.LeadIcon(TouchType.Sans(MenuKit.Label(root, have + note, stoneF, MenuKit.Text, new Vector2(EdgeR - bw - 24, MenuKit.NavY), new Vector2(560, lineH), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f))), MenuKit.IconGem, MenuKit.GemTint);
        }

        /// <summary>해금 확인 창 (화면 점검 스크립트에서도 씀)</summary>
        public void OpenUnlockSheet(string charId)
        {
            ReloadSouls();
            var ch = CardLibrary.Character(charId);
            if (ch == null || !SoulLocked(charId)) return;
            int stones = soulBook.soulStones, cost = SoulUnlock.NextCost(soulBook);
            if (stones < cost) { Toast($"영혼석이 {cost - stones}개 모자라요 (해금 {cost}개 · 가진 영혼석 {stones}개)", MenuKit.Warn); return; }

            CloseSheet();
            // 2026-12-13 HIG 글자 크기: 터치는 물음 42 · 본문 36 · 안내 30 (컴퓨터 24 · 20 · 16), 버튼 높이 122. 창은 글이 들어가게 넓히고 높임
            bool touch = MobileUI.Active;
            float w = touch ? 1100f : 940f;
            float bh = touch ? 122f : 72f, h = touch ? 484f + bh : 388f + bh;
            var panel = MenuKit.Sheet(modalLayer, $"{ch.Name} 해금", new Vector2(w, h), CloseSheet, out sheet, "해금 창");
            MenuKit.Face(panel, ch, 124, new Vector2(40 + 80, h - 210), MenuKit.Accent);
            // 글은 위에서부터 쌓음 (폭에 맞춰 줄바꿈)
            const float tx = 224f;
            float tw = w - tx - 40f;
            float y = touch ? 132f : 122f;
            int bodyF = UIKit.FontSize(MenuKit.Body, TS.Footnote);
            y += MenuKit.Block(panel, $"영혼석 <color={MenuKit.AccentHex}><b>{cost}개</b></color>로 {ch.Name}{Josa(ch.Name, "을", "를")} 해금할까요?", UIKit.FontSize(MenuKit.Headline, TS.Subhead), MenuKit.Text, tx, y, tw) + 18;
            y += MenuKit.Block(panel, $"가진 영혼석 {stones}개 → {stones - cost}개", bodyF, MenuKit.Text2, tx, y, tw) + 8;
            y += MenuKit.Block(panel, $"다음 해금 비용 {SoulUnlock.CostAfter(soulBook.unlockPurchases + 1)}개 (해금할 때마다 1개씩 늘어나요)", bodyF, MenuKit.Text2, tx, y, tw) + 16;
            MenuKit.Block(panel, "해금하면 파티 편성에서 바로 넣을 수 있어요. 해금은 되돌릴 수 없어요.", UIKit.FontSize(MenuKit.Caption, TS.Caption2), MenuKit.Text3, tx, y, tw);
            MenuKit.IconButton(panel, Glyph.Check, "해금하기", MenuKit.Kind.Primary, new Vector2(w - 40, 40 + bh / 2), new Vector2(touch ? 340 : 300, bh), () => BuyUnlock(charId), new Vector2(1, 0.5f), UIKit.FontSize(24, TS.Subhead)).name = "UnlockConfirm";
            MenuKit.Button(panel, "취소", MenuKit.Kind.Secondary, new Vector2(w - 40 - (touch ? 340 : 300) - 16, 40 + bh / 2), new Vector2(touch ? 220 : 180, bh), CloseSheet, new Vector2(1, 0.5f), UIKit.FontSize(MenuKit.Body, TS.Subhead));
        }

        /// <summary>해금: 저장 데이터를 새로 읽어 영혼석을 빼고 바로 저장. 성공하면 true (화면 점검 스크립트에서도 씀)</summary>
        public bool BuyUnlock(string charId)
        {
            var b = SaveStore.Load();
            var ch = CardLibrary.Character(charId);
            bool ok = SoulUnlock.TryBuy(b, charId);
            if (ok) SaveStore.Save(b);
            CloseSheet();
            Rebuild();
            if (ok) Toast($"{ch?.Name ?? charId} 해금! 파티 편성에서 넣을 수 있어요 · 남은 영혼석 {b.soulStones}개", MenuKit.Accent);
            else Toast("해금하지 못했어요 (영혼석이 모자라거나 이미 해금한 전투원이에요)", MenuKit.Warn);
            return ok;
        }
    }
}
