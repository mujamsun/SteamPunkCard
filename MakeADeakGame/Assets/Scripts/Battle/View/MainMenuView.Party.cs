using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 메인 메뉴 · 파티 편성 화면: 위에 파티원 4칸 (리더 지정 · 빼기), 아래에 전투원 목록 (눌러서 넣기 / 빼기).
    /// 전투원의 패시브 · 카드 설명은 여기에 두지 않고 [전투원 보기]로, 시작 카드는 전투 진입창에서 고름
    /// </summary>
    public partial class MainMenuView
    {
        const int NameMaxLength = 16;
        const int RosterColumns = 9;

        // 파티 이름 바꾸기 (Input System 문자 입력을 직접 받음)
        bool renaming;
        TouchTextEntry touchEntry; // 이름 바꾸기 중인 화면 키보드 (휴대폰 · 태블릿, 2026-12-07)
        string renameBuffer = "", composition = "";
        Text nameText;
        float rosterScrollY; // 전투원 목록이 위로 밀려 올라간 양 (화면을 다시 그려도 유지)

        void BuildParty(RectTransform root)
        {
            MenuKit.NavBar(root, "파티 편성", Back);
            var p = Sel;
            MenuKit.Button(root, CornerLabel("저장 파티", p.name), MenuKit.Kind.Secondary, new Vector2(1860, MenuKit.NavY), new Vector2(430, MenuKit.ButtonH), OpenPartySheet, new Vector2(1, 0.5f));
            MenuKit.Button(root, "전투원 보기", MenuKit.Kind.Secondary, new Vector2(1418, MenuKit.NavY), new Vector2(200, MenuKit.ButtonH), () => Go(Page.Characters), new Vector2(1, 0.5f));

            // 파티 이름
            var nameBg = UIKit.Img("NameBg", root, UIKit.RoundRectSmall, renaming ? UIKit.Hex(0x2F3A55) : MenuKit.Surface2, true);
            UIKit.Place(nameBg.rectTransform, new Vector2(60, 904), new Vector2(520, MenuKit.ButtonH), new Vector2(0, 0.5f));
            if (renaming) UIKit.AddOutline(nameBg, MenuKit.Accent, 2f);
            MenuKit.Clickable(nameBg, () => { if (!renaming) StartRename(); });
            nameText = UIKit.Label("Name", nameBg.transform, "", MenuKit.Headline, MenuKit.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Stretch(nameText.rectTransform, 8);
            nameText.rectTransform.offsetMin = new Vector2(20, 4);
            nameText.supportRichText = false;
            RefreshNameText();
            MenuKit.Button(root, renaming ? "확정" : "이름 바꾸기", MenuKit.Kind.Secondary, new Vector2(592, 904), new Vector2(180, MenuKit.ButtonH),
                () => { if (renaming) { StopRename(true); Rebuild(); } else StartRename(); });
            if (renaming)
                MenuKit.Label(root, touchEntry != null ? "화면 키보드로 입력하고 [완료] 또는 [확정]" : "글자를 입력하세요 · Enter 확정 · Esc 취소", MenuKit.Caption, MenuKit.Text2, new Vector2(792, 904), new Vector2(560, 24));

            // 파티원 4칸
            const float sy = 496f, sw = 304f, sh = 364f, sgap = 16f;
            for (int i = 0; i < PartyBook.PartySize; i++)
            {
                float x = 60 + i * (sw + sgap);
                if (i >= p.members.Count)
                {
                    var empty = Ornate.Tag(MenuKit.Panel(root, new Vector2(x, sy), new Vector2(sw, sh), new Color(1, 1, 1, 0.03f)), "party.empty");
                    MenuKit.Label(empty, "빈 자리", MenuKit.Headline, MenuKit.Text3, new Vector2(sw / 2, sh / 2 + 18), new Vector2(sw - 20, 34), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
                    MenuKit.Label(empty, "아래에서 전투원을 눌러 넣어요", MenuKit.Caption, MenuKit.Text3, new Vector2(sw / 2, sh / 2 - 18), new Vector2(sw - 20, 24), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                    continue;
                }
                var ch = CardLibrary.Character(p.members[i]);
                string id = ch.Id;
                bool isLeader = id == p.leader;
                var slot = Ornate.Tag(MenuKit.Panel(root, new Vector2(x, sy), new Vector2(sw, sh)), "party.slot" + i);
                // 예전에 저장한 파티에 잠긴 전투원이 들어 있는 경우 (2026-12-01): 자리는 그대로 두고 잠김 표시. 이 파티로는 출발할 수 없음 (해금하거나 빼야 함)
                bool slotLocked = CharLocked(id);
                var slotPortrait = CharacterArt.Portrait(slot, ch, 160);
                UIKit.Place(slotPortrait, new Vector2(sw / 2, sh - 108), new Vector2(160, 160));
                if (slotLocked) DimPortrait(slotPortrait);
                MenuKit.Label(slot, ch.Name, MenuKit.Headline, MenuKit.Text, new Vector2(sw / 2, sh - 224), new Vector2(sw - 20, 34), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
                MenuKit.Label(slot, slotLocked ? LockTag(id) + " · 출발 불가" : ch.Title.Split('·')[0].Trim(), MenuKit.Caption, slotLocked ? MenuKit.Warn : MenuKit.Text2,
                    new Vector2(sw / 2, sh - 256), new Vector2(sw - 20, 24), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                float bw = (sw - 16 * 2 - 12) / 2f;
                if (isLeader)
                    MenuKit.Label(slot, "★ 리더", MenuKit.Body, MenuKit.Accent, new Vector2(16 + bw / 2, 44), new Vector2(bw, 30), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
                else
                    MenuKit.Button(slot, "리더로", MenuKit.Kind.Secondary, new Vector2(16, 44), new Vector2(bw, 56), () => { Sel.leader = id; Save(); Rebuild(); });
                MenuKit.Button(slot, "빼기", MenuKit.Kind.Destructive, new Vector2(16 + bw + 12, 44), new Vector2(bw, 56), () => { Sel.Remove(id); Save(); Rebuild(); });
            }

            // 오른쪽: 리더 스킬 · 덱 요약 · 한꺼번에 채우기 / 비우기
            const float rx = 1340f, rw = 520f;
            var info = Ornate.Tag(MenuKit.Panel(root, new Vector2(rx, sy), new Vector2(rw, sh)), "party.info");
            var leader = p.IsEmpty ? null : CardLibrary.Character(p.leader);
            MenuKit.Label(info, "리더 스킬", MenuKit.Caption, MenuKit.Text2, new Vector2(28, sh - 36), new Vector2(rw - 56, 24));
            if (leader?.LeaderCard != null)
            {
                MenuKit.Label(info, leader.LeaderCard.Name, MenuKit.Headline, MenuKit.Accent, new Vector2(28, sh - 70), new Vector2(rw - 56, 34), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Label(info, leader.LeaderConditionDesc, MenuKit.Caption, MenuKit.Text2, new Vector2(28, sh - 96), new Vector2(rw - 56, 96), TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0, 1));
            }
            else MenuKit.Label(info, "리더가 없어요", MenuKit.Body, MenuKit.Text3, new Vector2(28, sh - 70), new Vector2(rw - 56, 30));
            MenuKit.Label(info, DeckSummary(p), MenuKit.Body, MenuKit.Text, new Vector2(28, 160), new Vector2(rw - 56, 60), TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0, 1));
            MenuKit.Button(info, "기본덱으로 채우기", MenuKit.Kind.Secondary, new Vector2(20, 44), new Vector2(280, 56), () =>
            {
                Sel.FillDefault();
                if (Sel.name.StartsWith("파티 ")) Sel.name = PartyBook.DefaultPartyName;
                Save();
                Rebuild();
            });
            MenuKit.Button(info, "모두 빼기", MenuKit.Kind.Destructive, new Vector2(312, 44), new Vector2(188, 56), () => { Sel.members.Clear(); Sel.leader = ""; Save(); Rebuild(); });

            // 전투원 목록
            MenuKit.Label(root, "전투원", MenuKit.Headline, MenuKit.Text, new Vector2(60, 448), new Vector2(120, 34), TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Label(root, $"파티원 {p.members.Count}/{PartyBook.PartySize}명 · 눌러서 넣거나 빼요", MenuKit.Caption, MenuKit.Text2, new Vector2(160, 446), new Vector2(700, 24));
            BuildRoster(root, p);
        }

        /// <summary>전투원 목록: 한 줄에 9명, 넘치면 세로 스크롤. 파티에 있는 전투원은 강조색 테두리 + "✓ 파티"</summary>
        void BuildRoster(RectTransform root, PartyPreset p)
        {
            const float viewW = 1800f, viewH = 360f, gap = 12f, tileH = 264f;
            float tileW = (viewW - 16f - (RosterColumns - 1) * gap) / RosterColumns;
            int rows = (roster.Count + RosterColumns - 1) / RosterColumns;
            float contentH = rows * tileH + (rows - 1) * gap + 8f;
            var scroll = MenuKit.Scroll("RosterViewport", root, new Vector2(60, 60), new Vector2(viewW, viewH), out var body);
            MenuKit.FinishScroll(scroll, contentH, rosterScrollY);
            scroll.onValueChanged.AddListener(_ => rosterScrollY = body.anchoredPosition.y);

            for (int i = 0; i < roster.Count; i++)
            {
                var ch = roster[i];
                string id = ch.Id;
                bool inParty = p.members.Contains(id);
                // 잠금 (전투 프로토타입은 잠금 없음): 나유시우스 = 최종 보스 아멜칸토를 쓰러뜨려야 합류, 그 밖의 전투원 = 영혼석으로 해금 (2026-12-01)
                bool locked = CharLocked(id), soulLocked = SoulLocked(id);
                var tile = UIKit.Img("Tile_" + id, body, UIKit.RoundRectSmall, inParty ? MenuKit.Surface3 : MenuKit.Surface2, true);
                MenuKit.Top(tile.rectTransform, 4 + (i % RosterColumns) * (tileW + gap), 4 + (i / RosterColumns) * (tileH + gap), new Vector2(tileW, tileH));
                if (inParty) UIKit.AddOutline(tile, MenuKit.Accent, 2f);
                MenuKit.Clickable(tile, () =>
                {
                    if (Sel.members.Contains(id)) Sel.Remove(id);
                    else if (soulLocked)
                    {
                        // 영혼석 잠금: 해금 버튼이 있는 전투원 보기로 데려감 (뒤로 가면 다시 파티 편성)
                        codexChar = id; codexTab = 0; codexCard = null;
                        Go(Page.Characters);
                        Toast($"{ch.Name}은(는) 잠겨 있어요 · 영혼석 {SoulUnlock.NextCost(soulBook)}개로 해금할 수 있어요", MenuKit.Warn);
                        return;
                    }
                    else if (locked) { Toast($"{ch.Name}은(는) 최종 보스 {Encounters.FinalBossName}를 쓰러뜨리면 합류해요", MenuKit.Warn); return; }
                    else if (Sel.members.Count >= PartyBook.PartySize) { Toast($"파티가 가득 찼어요 ({PartyBook.PartySize}명). 먼저 한 명을 빼 주세요", MenuKit.Warn); return; }
                    else Sel.Add(id);
                    Save();
                    Rebuild();
                });
                var portrait = CharacterArt.Portrait(tile.transform, ch, 132);
                UIKit.Place(portrait, new Vector2(tileW / 2, tileH - 88), new Vector2(132, 132));
                if (locked)
                {
                    DimPortrait(portrait);
                    if (!inParty)
                        MenuKit.Label(tile.transform, LockTag(id), MenuKit.Caption, MenuKit.Text3, new Vector2(tileW / 2, 40), new Vector2(tileW - 8, 24), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
                }
                MenuKit.Label(tile.transform, ch.Name, MenuKit.Body, MenuKit.Text, new Vector2(tileW / 2, 76), new Vector2(tileW - 8, 30), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
                if (inParty) // 예전에 저장한 파티에 잠긴 전투원이 남아 있으면 경고색으로 (누르면 빠짐)
                    MenuKit.Label(tile.transform, locked ? "✓ 파티 · 잠김" : id == p.leader ? "✓ 파티 · ★ 리더" : "✓ 파티", MenuKit.Caption, locked ? MenuKit.Warn : MenuKit.Accent,
                        new Vector2(tileW / 2, 40), new Vector2(tileW - 8, 24), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
            }
        }

        string DeckSummary(PartyPreset p)
        {
            if (p.IsEmpty) return $"<color={MenuKit.Text3Hex}>덱이 비어 있어요</color>";
            var byColor = DeckCards(p).GroupBy(e => e.def.Color).OrderBy(g => g.Key)
                .Select(g => $"<color=#{ColorUtility.ToHtmlStringRGB(UIKit.CardColorOf(g.Key))}>{MenuKit.ColorName(g.Key)} {g.Sum(e => e.copies)}</color>");
            return $"<b>{(prototype ? "덱" : "시작 덱")} {DeckSize(p)}장</b>\n<size={MenuKit.Caption}>{string.Join("  ·  ", byColor)}</size>";
        }

        // ───────────────────────────── 이름 바꾸기 ─────────────────────────────
        void StartRename()
        {
            if (renaming) return;
            renaming = true;
            renameBuffer = Sel.name ?? "";
            composition = "";
            touchEntry = TouchTextEntry.Open(renameBuffer, NameMaxLength); // 휴대폰 · 태블릿이면 화면 키보드 (PC는 null)
            var kb = touchEntry == null ? Keyboard.current : null; // 화면 키보드가 열렸으면 글자는 거기서만 받음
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
            if (!commit || book == null) return;
            var n = renameBuffer.Trim();
            if (n.Length == 0) return;
            Sel.name = n;
            Save();
        }

        void OnTextInput(char ch)
        {
            if (!renaming || char.IsControl(ch)) return;
            if (renameBuffer.Length < NameMaxLength) renameBuffer += ch;
            composition = "";
            RefreshNameText();
        }

        void OnComposition(IMECompositionString s)
        {
            composition = s.ToString();
            RefreshNameText();
        }

        void RefreshNameText()
        {
            if (nameText == null) return;
            if (!renaming) { nameText.text = Sel.name; return; }
            bool caret = Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f;
            nameText.text = renameBuffer + composition + (caret ? "|" : " ");
        }

        void UpdateRename(Keyboard kb)
        {
            if (touchEntry != null) // 휴대폰 화면 키보드: 키보드 장치가 없어도 돌아감
            {
                renameBuffer = touchEntry.Text;
                if (renameBuffer.Length > NameMaxLength) renameBuffer = renameBuffer.Substring(0, NameMaxLength);
                RefreshNameText();
                int st = touchEntry.Poll();
                if (st != 0) { StopRename(st > 0); Rebuild(); }
                return;
            }
            RefreshNameText();
            if (kb == null) return;
            if (string.IsNullOrEmpty(composition) && kb.backspaceKey.wasPressedThisFrame && renameBuffer.Length > 0)
                renameBuffer = renameBuffer.Substring(0, renameBuffer.Length - 1);
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) { StopRename(true); Rebuild(); }
            else if (kb.escapeKey.wasPressedThisFrame) { StopRename(false); Rebuild(); }
        }
    }
}
