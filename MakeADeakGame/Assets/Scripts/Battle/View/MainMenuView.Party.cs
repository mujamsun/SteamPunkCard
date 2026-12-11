using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 메인 메뉴 · 파티 편성 화면: 위에 파티원 4칸 (리더 지정 · 빼기), 아래에 전투원 목록 (눌러서 넣기 / 빼기).
    /// 전투원의 패시브 · 카드 설명은 여기에 두지 않고 [전투원 보기]로.
    /// 2026-12-09 설계안 02: 칸마다 그 캐릭터의 테두리 · 초상 고리, 시작 카드(누르면 교체) · 장비 칸을 칸 안에서 바로 보여 줌.
    /// 오른쪽 열에 저장 파티 · 이름 · 리더 스킬 · 오토 조작 · [이 파티로 출발]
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
            // 설계안 02 (2026-12-09): 전투원 칸 4개(세로 카드) + 아래 명단, 오른쪽에 저장 파티 · 리더 스킬 · 오토 · [이 파티로 출발]
            var w = Wide(root, "Party");
            float L = EdgeL, R = EdgeR, bot = Bot;
            MenuKit.NavBar(w, "파티 편성", Back, L);
            var p = Sel;
            if (renaming)
                MenuKit.Label(w, touchEntry != null ? "화면 키보드로 입력하고 [완료] 또는 [확정]" : "글자를 입력하세요 · Enter 확정 · Esc 취소", MenuKit.Caption, MenuKit.Text2,
                    new Vector2(R, MenuKit.NavY), new Vector2(560, 24), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));

            const float cw = 460f, top = 940f, gap = 12f;
            float cx = R - cw, lw = cx - 24f - L;

            // ── 오른쪽 열: 위에서부터 저장 파티 · 이름 · (리더 스킬) · 채우기 / 비우기 · 오토 · 출발 ──
            float selH = MenuKit.H(72), nameH = MenuKit.H(60), rowH = MenuKit.H(56), goH = MenuKit.H(88);
            float y = top;
            // 저장 파티 고르기
            var pick = MenuKit.Button(w, "", MenuKit.Kind.Secondary, new Vector2(cx, y - selH), new Vector2(cw, selH), OpenPartySheet, Vector2.zero, MenuKit.Body, "저장 파티");
            TouchGrow.Skip(pick);
            MenuKit.Label(pick.transform, $"저장 파티 {book.selected + 1} / {book.parties.Count}", MenuKit.Caption, MenuKit.Text3, new Vector2(34, selH / 2 + 15), new Vector2(cw - 110, 22));
            MenuKit.Fit(MenuKit.Label(pick.transform, MenuKit.Escape(p.name), 22, MenuKit.Text, new Vector2(34, selH / 2 - 13), new Vector2(cw - 110, 30), TextAnchor.MiddleLeft, FontStyle.Bold));
            MenuKit.Icon(pick.transform, MenuKit.IconChevronDown, 20, MenuKit.Accent, new Vector2(cw - 44, selH / 2));
            y -= selH + gap;

            // 파티 이름 (누르면 바꾸기)
            const float renameW = 170f;
            var nameBg = MenuKit.Plate(w, "NameBg", new Vector2(cx, y - nameH), new Vector2(cw - renameW - 10, nameH), "이름 칸",
                renaming ? MenuKit.Surface3 : MenuKit.Surface2, renaming ? MenuKit.Accent : MenuKit.LineDim);
            MenuKit.Clickable(nameBg, () => { if (!renaming) StartRename(); });
            nameText = UIKit.Label("Name", nameBg.transform, "", 22, MenuKit.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Stretch(nameText.rectTransform, 8);
            nameText.rectTransform.offsetMin = new Vector2(20, 4);
            nameText.supportRichText = false;
            MenuKit.Fit(nameText);
            RefreshNameText();
            MenuKit.Button(w, renaming ? "확정" : "이름 바꾸기", MenuKit.Kind.Secondary, new Vector2(R, y - nameH / 2), new Vector2(renameW, nameH),
                () => { if (renaming) { StopRename(true); Rebuild(); } else StartRename(); }, new Vector2(1, 0.5f));
            y -= nameH + gap;

            // 아래에서부터: 출발 · 오토 · 채우기 / 비우기
            float by = bot;
            var lockedNames = LockedMemberNames(p);
            bool ready = p.IsComplete && lockedNames.Count == 0;
            var go = MenuKit.IconButton(w, Glyph.Play, prototype ? "이 파티로 전투" : "이 파티로 출발", MenuKit.Kind.Primary, new Vector2(cx, by), new Vector2(cw, goH), StartJourney, Vector2.zero, 26);
            go.name = "StartButton";
            MenuKit.SetEnabled(go, ready);
            by += goH + gap;
            string autoName = p.auto.active < 0 ? "기본 오토" : p.auto.slots[p.auto.active].name;
            var auto = MenuKit.Button(w, "", MenuKit.Kind.Secondary, new Vector2(cx, by), new Vector2(cw, rowH), OpenAutoSheet, Vector2.zero, MenuKit.Body, "오토 조작");
            TouchGrow.Skip(auto);
            MenuKit.Icon(auto.transform, Glyph.WindKey, Mathf.Min(34f, rowH * 0.5f), MenuKit.Text, new Vector2(42, rowH / 2));
            MenuKit.Label(auto.transform, "오토 조작", MenuKit.Body, MenuKit.Text, new Vector2(70, rowH / 2), new Vector2(110, 28));
            MenuKit.Fit(MenuKit.Label(auto.transform, MenuKit.Escape(autoName), MenuKit.Caption, MenuKit.Text2, new Vector2(cw - 34, rowH / 2), new Vector2(cw - 230, 24), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f)));
            by += rowH + gap;
            const float clearW = 170f;
            MenuKit.Button(w, "기본덱으로 채우기", MenuKit.Kind.Secondary, new Vector2(cx, by + rowH / 2), new Vector2(cw - clearW - 10, rowH), () =>
            {
                Sel.FillDefault();
                if (Sel.name.StartsWith("파티 ")) Sel.name = PartyBook.DefaultPartyName;
                Save();
                Rebuild();
            });
            MenuKit.Button(w, "모두 빼기", MenuKit.Kind.Destructive, new Vector2(R, by + rowH / 2), new Vector2(clearW, rowH), () => { Sel.members.Clear(); Sel.leader = ""; Save(); Rebuild(); }, new Vector2(1, 0.5f));
            by += rowH + gap;

            // 사이: 리더 스킬 · 덱 요약
            float ih = y - by;
            var info = MenuKit.Panel(w, new Vector2(cx, by), new Vector2(cw, ih), null, "리더 스킬");
            var leader = p.IsEmpty ? null : CardLibrary.Character(p.leader);
            MenuKit.Label(info, "리더 스킬", MenuKit.Caption, MenuKit.Text3, new Vector2(26, ih - 34), new Vector2(cw - 52, 24));
            if (leader?.LeaderCard != null)
            {
                MenuKit.Fit(MenuKit.Label(info, leader.LeaderCard.Name, MenuKit.Headline, MenuKit.Accent, new Vector2(26, ih - 68), new Vector2(cw - 52, 34), TextAnchor.MiddleLeft, FontStyle.Bold));
                MenuKit.Fit(MenuKit.Label(info, leader.LeaderConditionDesc, MobileUI.Pick(MenuKit.Caption, 18), MenuKit.Text2, new Vector2(26, ih - 92), new Vector2(cw - 52, Mathf.Max(30f, ih - 92 - 104)), TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0, 1)));
            }
            else MenuKit.Label(info, "리더가 없어요", MenuKit.Body, MenuKit.Text3, new Vector2(26, ih - 68), new Vector2(cw - 52, 30));
            MenuKit.Fit(MenuKit.Label(info, lockedNames.Count > 0 ? $"<color={MenuKit.WarnHex}>잠긴 전투원: {string.Join(" · ", lockedNames)}\n해금하거나 파티에서 빼 주세요</color>" : DeckSummary(p),
                MenuKit.Body, MenuKit.Text, new Vector2(26, 18), new Vector2(cw - 52, 80), TextAnchor.LowerLeft, FontStyle.Normal, new Vector2(0, 0)));

            // ── 왼쪽: 전투원 칸 4개 + 아래 명단 ──
            const float rosterH = 214f, sgap = 14f;
            float sy = bot + rosterH + 14f, sh = top - sy;
            float sw = (lw - sgap * (PartyBook.PartySize - 1)) / PartyBook.PartySize;
            for (int i = 0; i < PartyBook.PartySize; i++)
                BuildPartySlot(w, p, i, new Vector2(L + i * (sw + sgap), sy), new Vector2(sw, sh));

            MenuKit.Label(w, "전투원", MenuKit.Headline, MenuKit.Text, new Vector2(L, bot + rosterH - 16), new Vector2(120, 34), TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Label(w, $"파티원 {p.members.Count}/{PartyBook.PartySize}명 · 눌러서 넣거나 빼요", MenuKit.Caption, MenuKit.Text2, new Vector2(L + 100, bot + rosterH - 18), new Vector2(700, 24));
            BuildRoster(w, p, new Vector2(L, bot), new Vector2(lw, rosterH - 36));
        }

        /// <summary>
        /// 전투원 칸 하나 (세로 카드): 그 캐릭터의 카드 테두리(SteamKit.CardLook) · 초상 고리, 이름 · 체력 · 역할,
        /// 시작 카드 칸(누르면 교체) · 장비 칸 3개, 맨 아래에 [리더로] [빼기]
        /// </summary>
        void BuildPartySlot(Transform parent, PartyPreset p, int index, Vector2 pos, Vector2 size)
        {
            float sw = size.x, sh = size.y;
            if (index >= p.members.Count)
            {
                var empty = MenuKit.Panel(parent, pos, size, new Color(1, 1, 1, 0.03f), "빈 자리");
                SteamKit.LineColor(empty, MenuKit.LineDim);
                MenuKit.Icon(empty, MenuKit.IconBust, 72, new Color(SteamKit.Ink3.r, SteamKit.Ink3.g, SteamKit.Ink3.b, 0.3f), new Vector2(sw / 2, sh / 2 + 70));
                MenuKit.Label(empty, "빈 자리", MenuKit.Headline, MenuKit.Text3, new Vector2(sw / 2, sh / 2 - 4), new Vector2(sw - 20, 34), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
                MenuKit.Label(empty, "아래에서 전투원을 눌러 넣어요", MenuKit.Caption, MenuKit.Text3, new Vector2(sw / 2, sh / 2 - 40), new Vector2(sw - 20, 24), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                return;
            }
            var ch = CardLibrary.Character(p.members[index]);
            string id = ch.Id;
            bool isLeader = id == p.leader;
            // 예전에 저장한 파티에 잠긴 전투원이 들어 있는 경우 (2026-12-01): 자리는 그대로 두고 잠김 표시. 이 파티로는 출발할 수 없음 (해금하거나 빼야 함)
            bool slotLocked = CharLocked(id);
            var rgb = UIKit.Hex(ch.Rgb);
            var soft = Color.Lerp(rgb, Color.white, 0.3f);

            var slotImg = UIKit.Img("Slot_" + id, parent, null, MenuKit.Surface, true);
            UIKit.Place(slotImg.rectTransform, pos, size, Vector2.zero);
            SteamKit.Skin(slotImg, SteamKit.CardLook(id), isLeader ? MenuKit.Accent : Color.Lerp(rgb, SteamKit.Brass, 0.45f));
            var slot = slotImg.rectTransform;

            // 아래에서부터 자리를 정함 (조작은 아래)
            float bh = MenuKit.H(56), ch2 = MenuKit.H(64);
            float yBtn = 16f, yEq = yBtn + bh + 12f, yCard = yEq + 30f + 10f, yRole = yCard + ch2 + 24f, yName = yRole + 30f;
            float faceBottom = yName + 26f, faceTop = sh - 22f;
            float ringD = Mathf.Min(faceTop - faceBottom, sw * 0.62f, 240f), faceD = ringD / 1.28f;
            var faceCenter = new Vector2(sw / 2, (faceTop + faceBottom) / 2f);

            var glow = UIKit.Img("Glow", slot, UIKit.Glow, new Color(rgb.r, rgb.g, rgb.b, 0.18f));
            UIKit.Place(glow.rectTransform, faceCenter, new Vector2(Mathf.Min(sw - 16, ringD * 1.5f), Mathf.Min(faceTop - faceBottom + 20, ringD * 1.5f)));
            var face = MenuKit.Face(slot, ch, faceD, faceCenter, isLeader ? MenuKit.Accent : SteamKit.Brass);
            if (slotLocked) { DimPortrait(face); MenuKit.Icon(slot, Glyph.Lock, faceD * 0.36f, MenuKit.Text, faceCenter); }
            if (isLeader)
            {
                var chip = SteamKit.Chip(slot, "★ 리더", SteamKit.Brass, SteamKit.OnBrass, MenuKit.Caption, out _);
                var cs = chip.sizeDelta;
                UIKit.Place(chip, new Vector2(16, sh - 30), cs, new Vector2(0, 0.5f));
            }

            int hp = (int)System.Math.Round(ch.MaxHp * Proficiency.HpMul(ProficiencyStore.LevelOf(id)));
            MenuKit.Fit(MenuKit.Label(slot, ch.Name, MenuKit.Headline, MenuKit.Text, new Vector2(18, yName), new Vector2(sw - 36 - 96, 34), TextAnchor.MiddleLeft, FontStyle.Bold));
            MenuKit.Label(slot, $"체력 {hp}", MenuKit.Caption, MenuKit.Text2, new Vector2(sw - 18, yName - 2), new Vector2(96, 24), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            MenuKit.Fit(MenuKit.Label(slot, slotLocked ? LockTag(id) + " · 출발 불가" : ch.Title.Split('·')[0].Trim(), MenuKit.Caption, slotLocked ? MenuKit.Warn : soft,
                new Vector2(18, yRole), new Vector2(sw - 36, 24)));

            // 시작 카드 칸: 코스트 · 이름. 누르면 시작 카드 화면 (프로토타입은 고르지 않으니 전투원 보기의 카드 탭으로)
            var card = prototype ? null : ch.Card(p.PickOf(id) ?? "");
            var cardColor = card != null ? UIKit.CardColorOf(card.Color) : SteamKit.Ink3;
            var cardBox = MenuKit.Plate(slot, "StartCard", new Vector2(14, yCard), new Vector2(sw - 28, ch2), "시작 카드 칸", MenuKit.Bg, new Color(cardColor.r, cardColor.g, cardColor.b, 0.75f));
            MenuKit.Label(cardBox.transform, prototype ? "들고 가는 카드" : "시작 카드", MenuKit.Caption, MenuKit.Text3, new Vector2(16, ch2 - 19), new Vector2(sw - 90, 22));
            if (prototype)
            {
                int kinds = ch.Cards.Count(d => !(isLeader && d.IsLeaderCard));
                MenuKit.Label(cardBox.transform, $"<b>{kinds}종 전부</b>", MenuKit.Body, MenuKit.Text, new Vector2(16, ch2 / 2 - 12), new Vector2(sw - 90, 28));
                MenuKit.Clickable(cardBox, () => { codexChar = id; codexTab = 1; codexCard = null; GoTab(Page.Characters); });
            }
            else if (card != null)
            {
                MenuKit.Label(cardBox.transform, $"<b>{card.Cost}</b>", 22, MenuKit.Accent, new Vector2(16, ch2 / 2 - 12), new Vector2(26, 28));
                MenuKit.Fit(MenuKit.Label(cardBox.transform, card.Name, MenuKit.Body, MenuKit.Text, new Vector2(42, ch2 / 2 - 12), new Vector2(sw - 28 - 42 - 44, 28), TextAnchor.MiddleLeft, FontStyle.Bold));
                MenuKit.Clickable(cardBox, () => OpenCardSwap(id));
            }
            else MenuKit.Label(cardBox.transform, "기본 카드만", MenuKit.Body, MenuKit.Text3, new Vector2(16, ch2 / 2 - 12), new Vector2(sw - 90, 28)); // 이소카가 리더일 때
            if (prototype || card != null)
                MenuKit.Icon(cardBox.transform, Glyph.Back, 18, MenuKit.Text3, new Vector2(sw - 28 - 24, ch2 / 2)).rectTransform.localScale = new Vector3(-1, 1, 1);

            // 장비 칸: 장비는 여정에서 얻으므로 편성 화면에서는 빈 칸 (칸 수만 보여 줌)
            MenuKit.Label(slot, $"장비 0/{Equipment.Slots}", MenuKit.Caption, MenuKit.Text3, new Vector2(18, yEq + 15), new Vector2(100, 22));
            float pipX = 118f, pipW = (sw - 16f - pipX - 6f * (Equipment.Slots - 1)) / Equipment.Slots;
            for (int k = 0; k < Equipment.Slots; k++)
            {
                var pip = UIKit.Img("EquipSlot", slot, SteamKit.Sprites(FrameLook.All(Corner.Chamfer, 3f, 0f)).Fill, SteamKit.Track, true);
                UIKit.Place(pip.rectTransform, new Vector2(pipX + k * (pipW + 6f), yEq + 9), new Vector2(pipW, 12), Vector2.zero);
            }

            // 리더 지정 · 빼기
            float bw = (sw - 28f - 10f) / 2f;
            if (isLeader)
            {
                var mark = MenuKit.Plate(slot, "LeaderMark", new Vector2(14, yBtn), new Vector2(bw, bh), "리더 표시", new Color(0, 0, 0, 0), MenuKit.LineSoft);
                MenuKit.Label(mark.transform, "★ 리더", MenuKit.Body, MenuKit.Accent, new Vector2(bw / 2, bh / 2), new Vector2(bw, 30), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
            }
            else
                MenuKit.Button(slot, "리더로", MenuKit.Kind.Secondary, new Vector2(14, yBtn + bh / 2), new Vector2(bw, bh), () => { Sel.leader = id; Save(); Rebuild(); });
            MenuKit.Button(slot, "빼기", MenuKit.Kind.Destructive, new Vector2(14 + bw + 10, yBtn + bh / 2), new Vector2(bw, bh), () => { Sel.Remove(id); Save(); Rebuild(); });
        }

        /// <summary>전투원 명단: 한 줄에 9명, 넘치면 세로 스크롤. 파티에 있는 전투원은 황동 테두리 + "✓ 파티". 얼굴에는 캐릭터 고리</summary>
        void BuildRoster(Transform parent, PartyPreset p, Vector2 pos, Vector2 view)
        {
            const float gap = 8f;
            float tileH = view.y - 8f;
            float tileW = (view.x - 16f - (RosterColumns - 1) * gap) / RosterColumns;
            int rows = (roster.Count + RosterColumns - 1) / RosterColumns;
            float contentH = rows * tileH + (rows - 1) * gap + 8f;
            var scroll = MenuKit.Scroll("RosterViewport", parent, pos, view, out var body);
            MenuKit.FinishScroll(scroll, contentH, rosterScrollY);
            scroll.onValueChanged.AddListener(_ => rosterScrollY = body.anchoredPosition.y);
            float faceD = Mathf.Min(78f, tileW * 0.56f, (tileH - 70f) / 1.28f);

            for (int i = 0; i < roster.Count; i++)
            {
                var ch = roster[i];
                string id = ch.Id;
                bool inParty = p.members.Contains(id);
                // 잠금 (전투 프로토타입은 잠금 없음): 나유시우스 = 최종 보스 아멜칸토를 쓰러뜨려야 합류, 그 밖의 전투원 = 영혼석으로 해금 (2026-12-01)
                bool locked = CharLocked(id), soulLocked = SoulLocked(id);
                var tile = UIKit.Img("Tile_" + id, body, null, inParty ? MenuKit.Surface3 : MenuKit.Surface2, true);
                MenuKit.Top(tile.rectTransform, 4 + (i % RosterColumns) * (tileW + gap), 4 + (i / RosterColumns) * (tileH + gap), new Vector2(tileW, tileH));
                SteamKit.Skin(tile, MenuKit.RowLook("명단 칸"), inParty ? MenuKit.Accent : MenuKit.LineDim);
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
                var faceCenter = new Vector2(tileW / 2, tileH - 10f - faceD * 0.64f);
                var portrait = MenuKit.Face(tile.transform, ch, faceD, faceCenter, inParty ? MenuKit.Accent : SteamKit.Brass);
                if (locked)
                {
                    DimPortrait(portrait);
                    MenuKit.Icon(tile.transform, Glyph.Lock, faceD * 0.42f, MenuKit.Text, faceCenter);
                }
                MenuKit.Fit(MenuKit.Label(tile.transform, ch.Name, MenuKit.Body, locked ? MenuKit.Text2 : MenuKit.Text, new Vector2(tileW / 2, 44), new Vector2(tileW - 8, 28), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f)));
                // 상태 한 줄 (색만이 아니라 글자 · 기호로도). 예전에 저장한 파티에 잠긴 전투원이 남아 있으면 경고색으로 (누르면 빠짐)
                string state = inParty ? (locked ? "✓ 파티 · 잠김" : id == p.leader ? "✓ 파티 · ★ 리더" : "✓ 파티")
                    : soulLocked ? $"영혼석 {SoulUnlock.NextCost(soulBook)}개" : locked ? "최종 보스 보상" : "";
                if (state.Length > 0)
                    MenuKit.Fit(MenuKit.Label(tile.transform, state, MenuKit.Caption, inParty ? (locked ? MenuKit.Warn : MenuKit.Accent) : MenuKit.Text3,
                        new Vector2(tileW / 2, 18), new Vector2(tileW - 6, 22), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f)));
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
