using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 메인 메뉴 (2026-11-27, 예전 PartySelectView를 화면 여러 개로 나눔). 한 화면에 대표 기능 하나만 두고 나머지는 버튼으로 넘어감:
    ///   첫 화면      전투 진입(대표) · 파티 편성 · 전투원 보기 · 장비 도감
    ///   전투 진입    전투원 1명 + 시작 카드(설명 없이) · 구석에 저장 파티 / 오토 조작 선택 · [여정 시작]
    ///   시작 카드    지금 카드의 설명 + 갈아 끼울 카드들(설명 없이) → 누르면 옆에 설명과 [시작 카드로 선택하기]
    ///   파티 편성    파티원 4칸 + 전투원 목록 (MainMenuView.Party.cs)
    ///   전투원 보기 · 장비 도감 (MainMenuView.Codex.cs)
    /// 화면 규칙(색 · 글자 크기 · 버튼)은 MenuKit. 바꿀 때마다 PartyStore(PlayerPrefs)에 바로 저장.
    /// </summary>
    public partial class MainMenuView : MonoBehaviour
    {
        public enum Page { Hub, Entry, CardSwap, Party, Characters, Equipment, Saves, Tutorials, Challenge, Story } // Challenge = 세이브 데이터 도전 · 스테이지 고르기 (2026-12-01) · Story = 스토리 모드 · 장 고르기 (2026-12-02)

        PartyBook book;
        List<CharacterDef> roster;
        /// <summary>true = 전투 프로토타입 (모든 카드를 장수대로 들고 시작), false = 정식 여정 (기본 카드 + 고른 카드 1장)</summary>
        bool prototype;

        readonly List<Page> nav = new List<Page> { Page.Hub };
        public Page Current => nav[nav.Count - 1];

        RectTransform stage, contentLayer, modalLayer, toastLayer;
        GameObject content, sheet;
        AutoEditor autoEditor;
        int activeToasts;

        // 화면별 상태
        int entryMember;             // 전투 진입창에서 보고 있는 파티원 (members의 순서)
        string swapChar, swapPick;   // 시작 카드 화면: 전투원, 눌러 본 후보 카드

        PartyPreset Sel => book.Selected;

        /// <param name="start">처음 열 화면 (튜토리얼을 마치고 돌아오면 튜토리얼 목록). 뒤로 가면 첫 화면</param>
        public static MainMenuView Open(bool prototype, Page start = Page.Hub)
        {
            var view = new GameObject(prototype ? "PrototypeMainMenu" : "MainMenu").AddComponent<MainMenuView>();
            view.prototype = prototype;
            if (start != Page.Hub) view.nav.Add(start);
            return view;
        }

        // ───────────────────────────── 시작 / 이동 ─────────────────────────────
        void Start()
        {
            BattleView.EnsureEventSystem();
            book = PartyStore.Load();
            roster = CardLibrary.AllCharacters();
            codexChar = Sel.IsEmpty ? roster[0].Id : Sel.leader;
            stage = MenuKit.BuildCanvas(transform, "MainMenuCanvas");
            contentLayer = MenuKit.Layer("Content", stage);
            modalLayer = MenuKit.Layer("Modal", stage);
            toastLayer = MenuKit.Layer("Toast", stage);
            Rebuild();
        }

        void OnDestroy() => StopRename(false);

        void Save() => PartyStore.Save(book);

        /// <summary>다른 화면으로 넘어감 (화면 점검 스크립트에서도 씀)</summary>
        public void Go(Page page)
        {
            StopRename(true);
            CloseSheet();
            nav.Add(page);
            Rebuild();
        }

        public void Back()
        {
            if (nav.Count <= 1) return;
            StopRename(true);
            CloseSheet();
            nav.RemoveAt(nav.Count - 1);
            Rebuild();
        }

        void Rebuild()
        {
            if (content != null) { Destroy(content); ScreenWipe.Play(stage.parent, true); } // 쪽이 바뀔 때는 짧은 막만 (첫 화면은 BuildCanvas의 증기 전환)
            ReloadSouls(); // 영혼석 · 해금한 전투원 (MainMenuView.Unlock.cs, 2026-12-01)
            var root = UIKit.Rect("Root_" + Current, contentLayer);
            UIKit.Stretch(root);
            content = root.gameObject;
            switch (Current)
            {
                case Page.Entry: BuildEntry(root); break;
                case Page.CardSwap: BuildCardSwap(root); break;
                case Page.Party: BuildParty(root); break;
                case Page.Characters: BuildCharacters(root); break;
                case Page.Equipment: BuildEquipment(root); break;
                case Page.Saves: codexTab = 2; BuildCharacters(root); break; // 예전 세이브 화면 → 전투원 보기의 세이브 탭 (2026-11-30)
                case Page.Tutorials: BuildTutorials(root); break;
                case Page.Challenge: BuildChallenge(root); break; // MainMenuView.Challenge.cs
                case Page.Story: BuildStory(root); break;         // MainMenuView.Story.cs
                default: BuildHub(root); break;
            }
            MobileUI.Spread(root); // 휴대폰: 화면 양 끝까지 펼침 (2026-12-07)
        }

        void Update()
        {
            var kb = Keyboard.current;
            // 이름 바꾸기는 휴대폰 화면 키보드일 수 있어서 키보드 장치가 없어도 먼저 돌림 (2026-12-07 모바일)
            if (autoEditor != null)
            {
                if (!autoEditor.HandleKeys(kb) && kb != null && kb.escapeKey.wasPressedThisFrame) autoEditor.Close(); // 슬롯 이름을 바꾸는 중이면 키 입력은 설정 화면이 씀
                return;
            }
            if (renaming) { UpdateRename(kb); return; }
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (sheet != null) CloseSheet(); else Back();
                return;
            }
            if (sheet != null || Current != Page.Entry) return;
            if (kb.leftArrowKey.wasPressedThisFrame) StepMember(-1);
            if (kb.rightArrowKey.wasPressedThisFrame) StepMember(1);
        }

        // ───────────────────────────── 화면 점검용 (Editor/VisualCheck) ─────────────────────────────
        /// <summary>지금 보는 전투원의 시작 카드 화면을 엶. pressCandidate면 첫 후보 카드를 눌러 둔 상태로</summary>
        public void ShowCardSwap(bool pressCandidate)
        {
            if (Sel.IsEmpty) return;
            var id = Sel.members[Mathf.Clamp(entryMember, 0, Sel.members.Count - 1)];
            if (Current != Page.CardSwap) OpenCardSwap(id);
            var cur = Sel.PickOf(id);
            swapPick = pressCandidate ? PartyPreset.EligiblePicks(id, Sel.leader).FirstOrDefault(d => d.Id != cur)?.Id : null;
            Rebuild();
        }

        /// <summary>창을 엶 (auto = 오토 조작, 아니면 저장 파티). 닫을 때는 HideSheet</summary>
        public void ShowSheet(bool auto) { if (auto) OpenAutoSheet(); else OpenPartySheet(); }
        public void HideSheet() => CloseSheet();

        /// <summary>전투원 보기의 탭 (0 = 소개, 1 = 카드)</summary>
        public void ShowCharacterTab(string charId, int tab)
        {
            codexChar = charId;
            codexTab = tab;
            codexCard = null;
            Rebuild();
        }

        // ───────────────────────────── 첫 화면 ─────────────────────────────
        void BuildHub(RectTransform root)
        {
            MenuKit.Label(root, "SteamPunkCard", MenuKit.LargeTitle, MenuKit.Text, new Vector2(MenuKit.Margin, 1000), new Vector2(900, 64), TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Label(root, prototype ? "전투 프로토타입" : "여정 준비", MenuKit.Body, prototype ? MenuKit.Warn : MenuKit.Text2,
                new Vector2(MenuKit.Margin + 4, 948), new Vector2(900, 30));

            // 컴퓨터 ⇄ 모바일 화면 (2026-12-07 사용자 요청): 누르면 저장하고 이 화면부터 바로 바뀜. 설정의 [화면 모드]와 같은 값
            bool mobile = MobileUI.Active;
            MenuKit.Button(root, mobile ? "컴퓨터 화면으로" : "모바일 화면으로", MenuKit.Kind.Secondary, new Vector2(1860, 1000), new Vector2(300, MenuKit.ButtonH), () =>
            {
                MobileUI.SetActive(!mobile);
                Rebuild();
            }, new Vector2(1, 0.5f));
            MenuKit.Label(root, mobile ? "지금: 모바일 화면 (큰 버튼 · 터치)" : "지금: 컴퓨터 화면 (마우스 · 키보드)", MenuKit.Caption, MenuKit.Text2,
                new Vector2(1860, 940), new Vector2(420, 24), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));

            // 대표 기능: 전투 진입 (칸 전체가 버튼)
            var p = Sel;
            const float hw = 1140f, hh = 790f;
            var hero = MenuKit.Tile(root, new Vector2(MenuKit.Margin, 100), new Vector2(hw, hh), MenuKit.Surface, () => Go(Page.Entry));
            MenuKit.Label(hero, "선택한 파티", MenuKit.Caption, MenuKit.Text2, new Vector2(48, hh - 56), new Vector2(600, 24));
            MenuKit.Label(hero, MenuKit.Escape(p.name), MenuKit.Title, MenuKit.Text, new Vector2(48, hh - 100), new Vector2(900, 50), TextAnchor.MiddleLeft, FontStyle.Bold);

            for (int i = 0; i < PartyBook.PartySize; i++)
            {
                var center = new Vector2(48 + 126 + i * 264, 470);
                if (i < p.members.Count)
                {
                    var ch = CardLibrary.Character(p.members[i]);
                    UIKit.Place(CharacterArt.Portrait(hero, ch, 190), center, new Vector2(190, 190));
                    MenuKit.Label(hero, ch.Name, MenuKit.Headline, MenuKit.Text, center + new Vector2(0, -130), new Vector2(250, 34), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
                    if (ch.Id == p.leader)
                        MenuKit.Label(hero, "★ 리더", MenuKit.Caption, MenuKit.Accent, center + new Vector2(0, -164), new Vector2(250, 24), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
                }
                else
                {
                    var empty = UIKit.Img("Empty", hero, UIKit.Circle, MenuKit.Surface2);
                    UIKit.Place(empty.rectTransform, center, new Vector2(190, 190));
                    MenuKit.Label(hero, "빈 자리", MenuKit.Body, MenuKit.Text3, center + new Vector2(0, -130), new Vector2(250, 30), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                }
            }

            MenuKit.Button(hero, "전투 진입", MenuKit.Kind.Primary, new Vector2(48, 104), new Vector2(420, 88), () => Go(Page.Entry), null, 28);
            var hubLocked = LockedMemberNames(p); // 예전에 저장한 파티에 잠긴 전투원이 있으면 출발할 수 없음 (2026-12-01)
            MenuKit.Label(hero, hubLocked.Count > 0 ? $"<color={MenuKit.WarnHex}>잠긴 전투원: {string.Join(" · ", hubLocked)} · 해금하거나 파티에서 빼 주세요</color>"
                    : p.IsComplete ? $"{(prototype ? "덱" : "시작 덱")} {DeckSize(p)}장"
                    : $"<color={MenuKit.WarnHex}>파티원 {p.members.Count}/{PartyBook.PartySize}명 · 파티 편성에서 채워 주세요</color>",
                MenuKit.Body, MenuKit.Text2, new Vector2(500, 104), new Vector2(600, 30));

            // 나머지 기능: 각자의 화면으로
            // 2026-11-30: 세이브 데이터는 따로 칸을 두지 않고 [전투원 보기]의 탭으로 옮김 (사용자 요청) → 4칸
            // 2026-12-02: 스토리 칸을 더해 5칸 (칸 높이 185 → 146)
            const float tx = 1240f, tw = 620f, th = 146f, ty = 161f;
            var saveBook = SaveStore.Load();
            int storyDone = StoryStore.ClearedCount, storyAll = Story.Chapters.Length;
            NavTile(root, new Vector2(tx, 100 + ty * 4), new Vector2(tw, th), "스토리",
                storyDone >= storyAll ? $"카스틸 분대의 이야기 ({storyDone}/{storyAll}장 완료)"
                    : $"카스틸 분대의 이야기 · 다음 <color={MenuKit.AccentHex}>{Story.Chapters[StoryStore.NextChapter].Label} {Story.Chapters[StoryStore.NextChapter].Title}</color> ({storyDone}/{storyAll})",
                () => Go(Page.Story));
            // 튜토리얼 (2026-11-29): 기본 덱 파티로 직접 해 보며 배움. 기본 전투를 아직 끝내지 않았으면 강조색으로 권함
            int tutDone = Tutorials.DoneCount;
            NavTile(root, new Vector2(tx, 100 + ty * 3), new Vector2(tw, th), "튜토리얼",
                !Tutorials.IsDone(Tutorials.Basics) ? $"<color={MenuKit.AccentHex}>처음이라면 여기부터!</color> 직접 해 보며 배워요"
                    : $"전투 · 발현과 강화 · 오토 · 여정 ({tutDone}/{Tutorials.All.Length} 완료)",
                () => Go(Page.Tutorials));
            NavTile(root, new Vector2(tx, 100 + ty * 2), new Vector2(tw, th), "파티 편성", "파티원 4명과 리더를 정해요", () => Go(Page.Party));
            // 2026-12-01: 영혼석으로 해금할 수 있는 전투원이 있으면 강조색으로 알림
            bool canUnlock = !prototype && SoulUnlock.LockedIds(saveBook).Count > 0 && SoulUnlock.Shortage(saveBook) == 0;
            NavTile(root, new Vector2(tx, 100 + ty), new Vector2(tw, th), "전투원 보기",
                canUnlock ? $"<color={MenuKit.AccentHex}>전투원을 해금할 수 있어요!</color> 영혼석 {saveBook.soulStones}개 · 해금 {SoulUnlock.NextCost(saveBook)}개"
                    : $"패시브 · 카드 · 세이브 데이터 (저장 {saveBook.saves.Count}개 · 영혼석 {saveBook.soulStones}개)",
                () => Go(Page.Characters));
            NavTile(root, new Vector2(tx, 100), new Vector2(tw, th), "장비 도감", $"여정에서 얻는 장비 {Equipment.All.Count}종", () => Go(Page.Equipment));
        }

        // ───────────────────────────── 튜토리얼 목록 (2026-11-29) ─────────────────────────────
        void BuildTutorials(RectTransform root)
        {
            MenuKit.NavBar(root, "튜토리얼", Back);
            MenuKit.Label(root, "기본 덱 파티(카스틸★ · 콜스틴 · 마리엔 · 로제타)로 직접 조작하며 배워요. 튜토리얼은 세이브 데이터 · 저장 파티에 영향을 주지 않아요.",
                MenuKit.Body, MenuKit.Text2, new Vector2(MenuKit.Margin, 935), new Vector2(1800, 30));
            const float tw = 880f, th = 370f, gap = 40f;
            for (int i = 0; i < Tutorials.All.Length; i++)
            {
                string id = Tutorials.All[i];
                var pos = new Vector2(MenuKit.Margin + (i % 2) * (tw + gap), 470f - (i / 2) * (th + gap));
                bool done = Tutorials.IsDone(id);
                var tile = MenuKit.Tile(root, pos, new Vector2(tw, th), MenuKit.Surface, () => StartTutorial(id));
                MenuKit.Label(tile, $"{i + 1}", 60, MenuKit.Text3, new Vector2(44, th - 70), new Vector2(80, 70), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Label(tile, Tutorials.Title(id), MenuKit.Title, MenuKit.Text, new Vector2(120, th - 66), new Vector2(tw - 300, 50), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Label(tile, done ? "✔ 완료" : i == 0 ? "처음이라면 여기부터" : "", MenuKit.Caption, done ? UIKit.Hex(0x7CFF9B) : MenuKit.Accent,
                    new Vector2(tw - 44, th - 66), new Vector2(240, 30), TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(1, 0.5f));
                MenuKit.Label(tile, Tutorials.Desc(id), MenuKit.Headline, MenuKit.Text2, new Vector2(44, th - 150), new Vector2(tw - 88, 70), TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0, 1));
                MenuKit.Button(tile, done ? "다시 하기" : "시작", done ? MenuKit.Kind.Secondary : MenuKit.Kind.Primary, new Vector2(44, 70), new Vector2(240, 64), () => StartTutorial(id), null, 22);
            }
        }

        void StartTutorial(string id)
        {
            StopRename(true);
            Tutorials.Start(id);
            Destroy(gameObject);
        }

        static void NavTile(RectTransform root, Vector2 pos, Vector2 size, string title, string caption, System.Action onClick)
        {
            var tile = MenuKit.Tile(root, pos, size, MenuKit.Surface, onClick);
            MenuKit.Label(tile, title, 30, MenuKit.Text, new Vector2(44, size.y / 2 + 22), new Vector2(size.x - 140, 44), TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Label(tile, caption, MenuKit.Body, MenuKit.Text2, new Vector2(44, size.y / 2 - 26), new Vector2(size.x - 140, 30));
            MenuKit.Label(tile, "›", 56, MenuKit.Text3, new Vector2(size.x - 44, size.y / 2 + 4), new Vector2(60, 70), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
        }

        // ───────────────────────────── 전투 진입 ─────────────────────────────
        void StepMember(int dir)
        {
            int n = Sel.members.Count;
            if (n <= 1) return;
            entryMember = ((entryMember + dir) % n + n) % n;
            Rebuild();
        }

        void BuildEntry(RectTransform root)
        {
            MenuKit.NavBar(root, "전투 진입", Back);
            var p = Sel;

            // 구석: 저장 파티 선택 · 오토 조작 선택
            string autoName = p.auto.active < 0 ? "기본 오토" : p.auto.slots[p.auto.active].name;
            MenuKit.Button(root, CornerLabel("저장 파티", p.name), MenuKit.Kind.Secondary, new Vector2(1860, MenuKit.NavY), new Vector2(430, MenuKit.ButtonH), OpenPartySheet, new Vector2(1, 0.5f));
            MenuKit.Button(root, CornerLabel("오토 조작", autoName), MenuKit.Kind.Secondary, new Vector2(1418, MenuKit.NavY), new Vector2(380, MenuKit.ButtonH), OpenAutoSheet, new Vector2(1, 0.5f));

            if (p.IsEmpty)
            {
                MenuKit.Label(root, "이 파티에는 아직 파티원이 없어요", MenuKit.Headline, MenuKit.Text2, new Vector2(960, 580), new Vector2(1000, 40), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                MenuKit.Button(root, "파티 편성", MenuKit.Kind.Primary, new Vector2(960, 490), new Vector2(360, 80), () => Go(Page.Party), new Vector2(0.5f, 0.5f), 26);
                return;
            }

            entryMember = Mathf.Clamp(entryMember, 0, p.members.Count - 1);
            var ch = CardLibrary.Character(p.members[entryMember]);
            bool isLeader = ch.Id == p.leader;
            const float cx = 560f;

            // 전투원 1명
            var rgb = UIKit.Hex(ch.Rgb);
            var glow = UIKit.Img("Glow", root, UIKit.Glow, new Color(rgb.r, rgb.g, rgb.b, 0.22f));
            UIKit.Place(glow.rectTransform, new Vector2(cx, 590), new Vector2(760, 640));
            var profile = CharacterArt.Profile(ch.Id);
            if (profile != null)
            {
                const float artH = 540f;
                var pic = UIKit.Img("Profile", root, profile, Color.white);
                pic.preserveAspect = true;
                UIKit.Place(pic.rectTransform, new Vector2(cx, 590), new Vector2(artH * profile.rect.width / profile.rect.height, artH));
            }
            else UIKit.Place(CharacterArt.Portrait(root, ch, 340), new Vector2(cx, 600), new Vector2(340, 340));

            string hex = ColorUtility.ToHtmlStringRGB(rgb);
            MenuKit.Label(root, $"<color=#{hex}>{ch.Name}</color>" + (isLeader ? $"  <size={MenuKit.Body}><color={MenuKit.AccentHex}>★ 리더</color></size>" : ""),
                MenuKit.Title, MenuKit.Text, new Vector2(cx, 272), new Vector2(700, 46), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
            MenuKit.Label(root, $"{ch.Title} · 체력 {ch.MaxHp}", MenuKit.Caption, MenuKit.Text2, new Vector2(cx, 234), new Vector2(700, 24), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));

            // 파티원 넘기기: 좌우 화살표 + 아래 얼굴 줄 (지금 보는 전투원은 강조색 고리)
            if (p.members.Count > 1)
            {
                MenuKit.Button(root, "‹", MenuKit.Kind.Plain, new Vector2(190, 590), new Vector2(84, 150), () => StepMember(-1), new Vector2(0.5f, 0.5f), 56);
                MenuKit.Button(root, "›", MenuKit.Kind.Plain, new Vector2(930, 590), new Vector2(84, 150), () => StepMember(1), new Vector2(0.5f, 0.5f), 56);
            }
            for (int i = 0; i < p.members.Count; i++)
            {
                int idx = i;
                var m = CardLibrary.Character(p.members[i]);
                var pos = new Vector2(cx + (i - (p.members.Count - 1) / 2f) * 104, 140);
                var dot = UIKit.Img("Member" + i, root, UIKit.Circle, i == entryMember ? MenuKit.Accent : new Color(0, 0, 0, 0));
                UIKit.Place(dot.rectTransform, pos, new Vector2(88, 88));
                MenuKit.Clickable(dot, () => { entryMember = idx; Rebuild(); });
                dot.GetComponent<Button>().transition = Selectable.Transition.None;
                UIKit.Place(CharacterArt.Portrait(dot.transform, m, 76), new Vector2(44, 44), new Vector2(76, 76));
                if (m.Id == p.leader)
                    MenuKit.Label(root, "★", MenuKit.Caption, MenuKit.Accent, pos + new Vector2(0, -58), new Vector2(40, 22), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
            }

            // 시작 카드: 설명 없이 카드만. 누르면 시작 카드 화면으로
            const float kx = 1330f;
            if (prototype) BuildEntryDeck(root, ch, isLeader, kx);
            else
            {
                MenuKit.Label(root, "시작 카드", MenuKit.Headline, MenuKit.Text, new Vector2(kx, 838), new Vector2(500, 34), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
                var pick = ch.Card(p.PickOf(ch.Id) ?? "");
                if (pick != null)
                {
                    string id = ch.Id;
                    MenuKit.CardTile(root, pick, new Vector2(kx, 590), 1.75f, false, () => OpenCardSwap(id));
                    MenuKit.Label(root, "눌러서 교체", MenuKit.Caption, MenuKit.Text2, new Vector2(kx, 356), new Vector2(500, 24), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                }
                else // 고를 수 있는 시작 카드가 없는 전투원 (이소카가 리더일 때: 기본 카드와 리더 스킬뿐)
                    MenuKit.Label(root, "이 전투원은 기본 카드만 들고 가요", MenuKit.Body, MenuKit.Text3, new Vector2(kx, 590), new Vector2(500, 30), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
            }

            // 이 화면의 대표 동작
            var lockedNames = LockedMemberNames(p); // 잠긴 전투원이 든 파티로는 출발할 수 없음 (2026-12-01)
            bool ready = p.IsComplete && lockedNames.Count == 0;
            if (!prototype) BuildDifficultyPicker(root); // 여정 난이도 1~20 (2026-12-08, MainMenuView.Difficulty)
            var start = MenuKit.Button(root, prototype ? "전투 시작" : "여정 시작", MenuKit.Kind.Primary, new Vector2(1860, 110), new Vector2(420, 88), StartJourney, new Vector2(1, 0.5f), 28);
            MenuKit.SetEnabled(start, ready);
            MenuKit.Label(root, ready ? $"리더 {CardLibrary.Character(p.leader)?.Name} · {(prototype ? "덱" : "시작 덱")} {DeckSize(p)}장"
                    : lockedNames.Count > 0 ? $"<color={MenuKit.WarnHex}>잠긴 전투원: {string.Join(" · ", lockedNames)} · 해금하거나 파티에서 빼 주세요</color>"
                    : $"<color={MenuKit.WarnHex}>파티원 {PartyBook.PartySize}명을 채워야 출발할 수 있어요 (지금 {p.members.Count}명)</color>",
                MenuKit.Body, MenuKit.Text2, new Vector2(1410, 110), new Vector2(620, 30), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
        }

        /// <summary>프로토타입은 시작 카드를 고르지 않음: 그 전투원이 들고 가는 카드를 설명 없이 늘어놓고, 누르면 전투원 보기의 그 카드로</summary>
        void BuildEntryDeck(RectTransform root, CharacterDef ch, bool isLeader, float kx)
        {
            var cards = ch.Cards.Where(d => !(isLeader && d.IsLeaderCard)).ToList();
            const int cols = 3;
            const float scale = 0.95f, gap = 26f;
            Vector2 size = CardView.Size * scale;
            int rows = (cards.Count + cols - 1) / cols;
            float top = 570 + (rows * size.y + (rows - 1) * gap) / 2f;
            MenuKit.Label(root, "들고 가는 카드", MenuKit.Headline, MenuKit.Text, new Vector2(kx, top + 44), new Vector2(500, 34), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
            for (int i = 0; i < cards.Count; i++)
            {
                int row = i / cols, inRow = Mathf.Min(cols, cards.Count - row * cols);
                var d = cards[i];
                var pos = new Vector2(kx + (i % cols - (inRow - 1) / 2f) * (size.x + gap), top - size.y / 2f - row * (size.y + gap));
                MenuKit.CardTile(root, d, pos, scale, false, () => { codexChar = ch.Id; codexTab = 1; codexCard = d.Id; Go(Page.Characters); });
            }
        }

        static string CornerLabel(string what, string value) =>
            $"<size={MenuKit.Caption}><color={MenuKit.Text2Hex}>{what}</color></size>   <b>{MenuKit.Escape(value)}</b>   <size=14><color={MenuKit.Text2Hex}>▼</color></size>";

        // ───────────────────────────── 시작 카드 교체 ─────────────────────────────
        void OpenCardSwap(string charId)
        {
            swapChar = charId;
            swapPick = null;
            Go(Page.CardSwap);
        }

        void BuildCardSwap(RectTransform root)
        {
            var p = Sel;
            var ch = CardLibrary.Character(swapChar);
            if (ch == null || !p.members.Contains(ch.Id)) { MenuKit.NavBar(root, "시작 카드", Back); return; }
            MenuKit.NavBar(root, $"{ch.Name} · 시작 카드", Back);

            var cur = ch.Card(p.PickOf(ch.Id) ?? "");
            var options = PartyPreset.EligiblePicks(ch.Id, p.leader).Where(d => cur == null || d.Id != cur.Id).ToList(); // 카드 비교는 id로
            var picked = options.FirstOrDefault(d => d.Id == swapPick);

            // 왼쪽: 지금 시작 카드와 그 설명
            const float pw = 560f, ph = 860f;
            var left = MenuKit.Panel(root, new Vector2(60, 60), new Vector2(pw, ph));
            MenuKit.Label(left, "지금 시작 카드", MenuKit.Caption, MenuKit.Text2, new Vector2(36, ph - 44), new Vector2(400, 24));
            if (cur != null)
            {
                MenuKit.CardTile(left, cur, new Vector2(pw / 2, ph - 240), 1.3f, false, null);
                var scroll = MenuKit.Scroll("CurrentText", left, new Vector2(36, 96), new Vector2(pw - 60, ph - 510), out var body);
                MenuKit.FinishScroll(scroll, MenuKit.Block(body, MenuKit.CardText(cur), MenuKit.Body, MenuKit.Text, 0, 0, pw - 84) + 10);
            }
            var basic = ch.Card(ch.BasicCardId);
            if (basic != null)
                MenuKit.Label(left, $"기본 카드 {basic.Name} {basic.Copies}장은 언제나 들고 가요", MenuKit.Caption, MenuKit.Text3, new Vector2(36, 52), new Vector2(pw - 60, 24));

            // 가운데: 갈아 끼울 카드들 (설명 없이)
            MenuKit.Label(root, "갈아 끼울 카드", MenuKit.Headline, MenuKit.Text, new Vector2(660, 892), new Vector2(600, 34), TextAnchor.MiddleLeft, FontStyle.Bold);
            if (options.Count == 0)
                MenuKit.Label(root, "바꿀 수 있는 다른 카드가 없어요", MenuKit.Body, MenuKit.Text3, new Vector2(960, 500), new Vector2(600, 30), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
            else
            {
                const int cols = 3;
                const float gap = 30f, viewW = 600f, viewH = 790f;
                Vector2 size = CardView.Size;
                int rows = (options.Count + cols - 1) / cols;
                float contentH = 20 + rows * size.y + (rows - 1) * gap + 20;
                var grid = MenuKit.Scroll("Candidates", root, new Vector2(660, 60), new Vector2(viewW, viewH), out var gbody);
                MenuKit.FinishScroll(grid, contentH);
                for (int i = 0; i < options.Count; i++)
                {
                    var d = options[i];
                    var pos = new Vector2(20 + size.x / 2 + (i % cols) * (size.x + gap), contentH - 20 - size.y / 2 - (i / cols) * (size.y + gap));
                    MenuKit.CardTile(gbody, d, pos, 1f, d == picked, () => { swapPick = d.Id; Rebuild(); });
                }
            }

            // 오른쪽: 누른 카드의 설명 + 이 화면의 대표 동작
            var right = MenuKit.Panel(root, new Vector2(1300, 60), new Vector2(pw, ph));
            if (picked == null)
            {
                if (options.Count > 0)
                    MenuKit.Label(right, "카드를 누르면\n설명이 여기에 보여요", MenuKit.Body, MenuKit.Text3, new Vector2(pw / 2, ph / 2), new Vector2(pw - 80, 80), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                return;
            }
            var rscroll = MenuKit.Scroll("PickedText", right, new Vector2(36, 150), new Vector2(pw - 60, ph - 190), out var rbody);
            MenuKit.FinishScroll(rscroll, MenuKit.Block(rbody, MenuKit.CardText(picked), MenuKit.Body, MenuKit.Text, 0, 0, pw - 84) + 10);
            MenuKit.Button(right, "시작 카드로 선택하기", MenuKit.Kind.Primary, new Vector2(pw / 2, 84), new Vector2(pw - 72, 84), () =>
            {
                Sel.SetPick(ch.Id, picked.Id);
                Save();
                Toast($"{ch.Name}의 시작 카드: {picked.Name}", MenuKit.Accent);
                swapPick = null;
                Back();
            }, new Vector2(0.5f, 0.5f), 24);
        }

        // ───────────────────────────── 창: 저장 파티 · 오토 조작 ─────────────────────────────
        void CloseSheet()
        {
            if (sheet != null) Destroy(sheet);
            sheet = null;
        }

        void OpenPartySheet()
        {
            if (renaming) { StopRename(true); Rebuild(); }
            CloseSheet();
            const float w = 980f, h = 900f, rowH = 72f, rowGap = 6f;
            var panel = MenuKit.Sheet(modalLayer, "저장 파티", new Vector2(w, h), CloseSheet, out sheet);
            var scroll = MenuKit.Scroll("Parties", panel, new Vector2(30, 30), new Vector2(w - 60, h - 130), out var body);
            for (int i = 0; i < book.parties.Count; i++)
            {
                int slot = i;
                var party = book.parties[i];
                bool on = i == book.selected;
                var row = UIKit.Img("Party" + i, body, UIKit.RoundRectSmall, on ? MenuKit.Surface3 : MenuKit.Surface2, true);
                MenuKit.Top(row.rectTransform, 0, i * (rowH + rowGap), new Vector2(w - 80, rowH));
                MenuKit.Clickable(row, () =>
                {
                    book.selected = slot;
                    Save();
                    entryMember = 0;
                    if (!book.parties[slot].IsEmpty) codexChar = book.parties[slot].leader;
                    CloseSheet();
                    Rebuild();
                });
                if (on) MenuKit.SelectionBar(row.transform);
                MenuKit.Label(row.transform, $"<color={MenuKit.Text2Hex}>{i + 1}</color>   <b>{MenuKit.Escape(party.name)}</b>", MenuKit.Body, MenuKit.Text, new Vector2(28, rowH / 2), new Vector2(340, 30));
                string state = party.IsEmpty ? $"<color={MenuKit.Text3Hex}>비어 있음</color>"
                    : string.Join("  ", party.members.Select(id => CardView.OwnerName(id) + (id == party.leader ? "★" : ""))) +
                      (party.IsComplete ? "" : $"   <color={MenuKit.WarnHex}>{party.members.Count}/{PartyBook.PartySize}명</color>") +
                      (party.members.Any(CharLocked) ? $"   <color={MenuKit.WarnHex}>잠김</color>" : "");
                MenuKit.Label(row.transform, state, MenuKit.Caption, MenuKit.Text2, new Vector2(380, rowH / 2), new Vector2(w - 80 - 380 - 70, 24));
                if (on) MenuKit.Label(row.transform, "✓", MenuKit.Headline, MenuKit.Accent, new Vector2(w - 80 - 28, rowH / 2), new Vector2(40, 30), TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(1, 0.5f));
            }
            float contentH = book.parties.Count * (rowH + rowGap);
            MenuKit.FinishScroll(scroll, contentH, book.selected * (rowH + rowGap) - 300f);
        }

        void OpenAutoSheet()
        {
            if (renaming) { StopRename(true); Rebuild(); }
            CloseSheet();
            var p = Sel;
            const float w = 760f, rowH = 72f, rowGap = 8f;
            int rowsN = AutoPresetBook.SlotCount + 1;
            float h = 150 + 40 + rowsN * (rowH + rowGap) + 110;
            var panel = MenuKit.Sheet(modalLayer, "오토 조작", new Vector2(w, h), CloseSheet, out sheet);
            MenuKit.Label(panel, "전투에서 AUTO를 켰을 때 카드를 내는 방식이에요. 파티마다 따로 저장돼요.", MenuKit.Caption, MenuKit.Text2, new Vector2(40, h - 118), new Vector2(w - 80, 24));
            for (int i = -1; i < AutoPresetBook.SlotCount; i++)
            {
                int slot = i;
                bool on = p.auto.active == slot;
                string name = slot < 0 ? "기본 오토" : p.auto.slots[slot].name;
                string info = slot < 0 ? "미리 짜여 있는 규칙" : p.auto.slots[slot].rules.Count == 0 ? "규칙 없음" : $"직접 짠 규칙 {p.auto.slots[slot].rules.Count}개";
                var row = UIKit.Img("Auto" + i, panel, UIKit.RoundRectSmall, on ? MenuKit.Surface3 : MenuKit.Surface2, true);
                UIKit.Place(row.rectTransform, new Vector2(30, h - 150 - (i + 1) * (rowH + rowGap)), new Vector2(w - 60, rowH), new Vector2(0, 1));
                MenuKit.Clickable(row, () => { Sel.auto.active = slot; Save(); CloseSheet(); Rebuild(); });
                if (on) MenuKit.SelectionBar(row.transform);
                MenuKit.Label(row.transform, $"<b>{MenuKit.Escape(name)}</b>", MenuKit.Body, MenuKit.Text, new Vector2(28, rowH / 2), new Vector2(300, 30));
                MenuKit.Label(row.transform, info, MenuKit.Caption, MenuKit.Text2, new Vector2(340, rowH / 2), new Vector2(280, 24));
                if (on) MenuKit.Label(row.transform, "✓", MenuKit.Headline, MenuKit.Accent, new Vector2(w - 60 - 28, rowH / 2), new Vector2(40, 30), TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(1, 0.5f));
            }
            MenuKit.Button(panel, "오토 규칙 편집", MenuKit.Kind.Secondary, new Vector2(30, 64), new Vector2(280, MenuKit.ButtonH), () => { CloseSheet(); OpenAutoEditor(); });
        }

        void OpenAutoEditor()
        {
            if (autoEditor != null) return;
            StopRename(true);
            var p = Sel;
            if (p.IsEmpty) { Toast("파티원을 먼저 넣어 주세요", MenuKit.Warn); return; }
            var chars = p.members.Select(CardLibrary.Character).Where(c => c != null).ToList();
            var known = chars.SelectMany(ch => ch.Cards)
                .Where(d => !(d.IsLeaderCard && d.Owner == p.leader)) // 리더의 리더 카드는 리더 스킬이라 손에 들어오지 않음
                .ToList();
            known.AddRange(CardLibrary.DerivativesOf(chars));
            autoEditor = new AutoEditor(modalLayer, known, p.auto, p.name, Save, () => { autoEditor = null; Rebuild(); });
        }

        // ───────────────────────────── 여정 시작 ─────────────────────────────
        void StartJourney()
        {
            StopRename(true);
            var p = Sel;
            if (!p.IsComplete) { Toast($"파티원 {PartyBook.PartySize}명을 채워 주세요 (지금 {p.members.Count}명)", MenuKit.Warn); return; }
            ReloadSouls();
            var lockedNames = LockedMemberNames(p);
            if (lockedNames.Count > 0) { Toast($"잠긴 전투원이 있어요: {string.Join(" · ", lockedNames)} · 해금하거나 파티에서 빼 주세요", MenuKit.Warn); return; }
            Save();
            var run = p.CreateRun(book.selected, prototype);
            if (prototype) BattleView.StartRun(run);
            else
            {
                // 정식 여정: 갈림길 지도를 만들고 지도 화면에서 첫 칸을 고름
                run.Map = JourneyMap.Generate(Random.Range(1, int.MaxValue), 1, DifficultyStore.Selected); // 고른 여정 난이도 (2026-12-08)
                JourneyMapView.Open(run);
            }
            Destroy(gameObject);
        }

        // ───────────────────────────── 덱 계산 ─────────────────────────────
        /// <summary>이 파티로 시작할 때의 덱 (카드, 장수)</summary>
        IEnumerable<(CardDef def, int copies)> DeckCards(PartyPreset p)
        {
            foreach (var id in p.members)
            {
                var ch = CardLibrary.Character(id);
                if (ch == null) continue;
                if (prototype)
                {
                    foreach (var d in ch.Cards)
                        if (!(id == p.leader && d.IsLeaderCard)) yield return (d, d.Copies);
                    continue;
                }
                var basic = ch.Card(ch.BasicCardId);
                if (basic != null) yield return (basic, basic.Copies);
                var pick = ch.Card(p.PickOf(id) ?? "");
                if (pick != null) yield return (pick, 1);
            }
        }

        int DeckSize(PartyPreset p) => DeckCards(p).Sum(e => e.copies);

        // ───────────────────────────── 알림 ─────────────────────────────
        void Toast(string msg, Color color) => StartCoroutine(ToastRoutine(msg, color));

        IEnumerator ToastRoutine(string msg, Color color)
        {
            int slot = activeToasts++;
            var bg = UIKit.Img("Toast", toastLayer, UIKit.RoundRectSmall, new Color(0, 0, 0, 0.85f), true);
            UIKit.Place(bg.rectTransform, new Vector2(960, 40 + (slot % 3) * 58), new Vector2(900, 50));
            var t = UIKit.Label("Text", bg.transform, msg, MenuKit.Body, color, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(t.rectTransform, 6);
            for (float e = 0; e < 2.2f; e += Time.unscaledDeltaTime)
            {
                float a = 1f - Mathf.Clamp01((e - 1.6f) / 0.6f);
                t.color = new Color(color.r, color.g, color.b, a);
                bg.color = new Color(0, 0, 0, 0.85f * a);
                yield return null;
            }
            activeToasts--;
            Destroy(bg.gameObject);
        }
    }
}
