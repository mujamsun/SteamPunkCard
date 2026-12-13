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
    ///   로비         리더 전투원(크게) · 선택한 파티 · 진행 칸 · [여정 출발](대표) · 아래 탭 줄
    ///   전투 진입    전투원 1명 + 시작 카드(설명 없이) · 구석에 저장 파티 / 오토 조작 선택 · [여정 시작]
    ///   시작 카드    지금 카드의 설명 + 갈아 끼울 카드들(설명 없이) → 누르면 옆에 설명과 [시작 카드로 선택하기]
    ///   파티 편성    파티원 4칸 + 전투원 목록 (MainMenuView.Party.cs)
    ///   전투원 보기 · 장비 도감 (MainMenuView.Codex.cs)
    /// 화면 규칙(색 · 글자 크기 · 버튼)은 MenuKit. 바꿀 때마다 PartyStore(PlayerPrefs)에 바로 저장.
    /// 2026-12-09 증기 계기판 설계안 (01 로비 · 02 파티 편성): 조작은 아래 · 정보는 위. 황동 버튼은 화면마다 하나 (오른쪽 아래 엄지 자리),
    /// 큰 화면들(로비 · 파티 편성 · 스토리 · 전투원 · 장비 도감 · 튜토리얼)은 아래 탭 줄로 한 번에 오감 (HasTabs · BuildTabBar).
    /// 로비 · 파티 편성 · 탭 줄은 휴대폰 화면의 양 끝(EdgeL ~ EdgeR)에 맞춰 직접 자리를 잡고, 나머지 화면은 MobileUI.Spread로 펼침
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
        SettingsView settings; // 로비의 톱니 버튼으로 여는 설정 창 (2026-12-09)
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
            if (pendingGuideChar != null) { codexChar = pendingGuideChar; codexTab = GuideTab; pendingGuideChar = null; } // 전투원 체험에서 돌아옴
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

        /// <summary>아래 탭 줄로 옮겨 감: 화면이 쌓이지 않게 [로비, 그 화면]으로 다시 시작 (뒤로 = 로비)</summary>
        void GoTab(Page page)
        {
            if (TabOf(Current) == page) return;
            StopRename(true);
            CloseSheet();
            nav.Clear();
            nav.Add(Page.Hub);
            if (page != Page.Hub) nav.Add(page);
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
            if (HasTabs(Current)) BuildTabBar(root);
            MobileUI.Spread(root); // 휴대폰: 화면 양 끝까지 펼침 (2026-12-07). Wide() 아래에 직접 자리 잡은 것은 그대로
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
            if (settings != null)
            {
                if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)) settings.Close();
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

        /// <summary>설정 창 (로비의 톱니 버튼 · 화면 점검 스크립트). 닫으면 화면 모드가 바뀌었을 수 있어서 지금 화면을 다시 그림</summary>
        public void OpenSettings()
        {
            if (settings != null) return;
            StopRename(true);
            CloseSheet();
            settings = new SettingsView(modalLayer, Sel.IsEmpty ? null : CardLibrary.Character(Sel.leader)?.Name, () =>
            {
                settings = null;
                if (EventSystemReady) MobileUI.TuneEventSystem(UnityEngine.EventSystems.EventSystem.current);
                Rebuild();
            });
        }

        static bool EventSystemReady => UnityEngine.EventSystems.EventSystem.current != null;

        // ───────────────────────────── 화면 틀: 좌우 끝 · 아래 탭 줄 (2026-12-09) ─────────────────────────────
        /// <summary>화면에서 쓸 수 있는 왼쪽 · 오른쪽 끝 (1920 무대 좌표). PC는 60 · 1860, 가로로 긴 휴대폰은 무대 밖까지</summary>
        static float EdgeL => 960f - 900f * MobileUI.SpreadK;
        static float EdgeR => 960f + 900f * MobileUI.SpreadK;

        /// <summary>
        /// EdgeL ~ EdgeR로 직접 자리를 잡는 내용의 그릇. 부모를 꽉 채우는 칸이라 MobileUI.Spread가 건드리지 않음.
        /// 좌표는 무대와 같음 (좌하단 원점)
        /// </summary>
        static RectTransform Wide(RectTransform root, string name)
        {
            var rt = UIKit.Rect(name, root);
            UIKit.Stretch(rt);
            return rt;
        }

        const float TabBarH = 124f;

        /// <summary>아래 탭 줄이 있는 화면 (메뉴 깊이 1단계: 어디서든 한 번에 이동). 전투 진입 · 시작 카드 · 도전처럼 한 단계 들어간 화면에는 없음</summary>
        static bool HasTabs(Page p) => p != Page.Entry && p != Page.CardSwap && p != Page.Challenge;

        /// <summary>탭 줄에서 이 화면이 속한 탭 (세이브 탭은 전투원)</summary>
        static Page TabOf(Page p) => p == Page.Saves ? Page.Characters : p;

        /// <summary>내용이 놓이는 아래 끝: 탭 줄이 있으면 그 위, 없으면 화면 아래 여백</summary>
        float Bot => HasTabs(Current) ? TabBarH + 16f : 60f;

        // 탭마다 다른 모양 (위쪽 귀퉁이만 다르게, 아래는 화면 끝에 붙는 직각)
        static readonly FrameLook[] TabLooks =
        {
            FrameLook.Mix(Corner.Chamfer, 16f, Corner.Chamfer, 16f, Corner.Square, 0f, Corner.Square, 0f, 2f),
            FrameLook.Mix(Corner.Round, 14f, Corner.Round, 14f, Corner.Square, 0f, Corner.Square, 0f, 2f, 1f, 3f),
            FrameLook.Mix(Corner.Notch, 13f, Corner.Notch, 13f, Corner.Square, 0f, Corner.Square, 0f, 2f),
            FrameLook.Mix(Corner.Step, 10f, Corner.Step, 10f, Corner.Square, 0f, Corner.Square, 0f, 2f, 1f, 3f),
            FrameLook.Mix(Corner.Chamfer, 24f, Corner.Round, 8f, Corner.Square, 0f, Corner.Square, 0f, 2f),
            FrameLook.Mix(Corner.Round, 8f, Corner.Chamfer, 24f, Corner.Square, 0f, Corner.Square, 0f, 2f, 1f, 3f),
        };

        void BuildTabBar(RectTransform root)
        {
            var wide = Wide(root, "TabBar");
            // 띠: 화면 가로 끝까지 (무대 밖 좌우는 Bleed)
            var band = UIKit.Img("TabBand", wide, null, UIKit.Hex(0x0F0D0B, 0.96f));
            band.rectTransform.anchorMin = new Vector2(0, 0);
            band.rectTransform.anchorMax = new Vector2(1, 0);
            band.rectTransform.pivot = new Vector2(0.5f, 0);
            band.rectTransform.sizeDelta = new Vector2(0, TabBarH);
            band.rectTransform.anchoredPosition = Vector2.zero;
            band.raycastTarget = true; // 탭 사이를 눌러도 뒤의 것이 눌리지 않게
            MobileUI.Bleed(band);
            var rule = UIKit.Img("TabRule", wide, null, new Color(SteamKit.Brass.r, SteamKit.Brass.g, SteamKit.Brass.b, 0.45f));
            rule.rectTransform.anchorMin = new Vector2(0, 0);
            rule.rectTransform.anchorMax = new Vector2(1, 0);
            rule.rectTransform.pivot = new Vector2(0.5f, 0);
            rule.rectTransform.sizeDelta = new Vector2(1600, 2);
            rule.rectTransform.anchoredPosition = new Vector2(0, TabBarH - 2);

            bool canUnlock = !prototype && SoulUnlock.LockedIds(soulBook).Count > 0 && SoulUnlock.Shortage(soulBook) == 0;
            var tabs = new (Page page, string label, Sprite icon, int badge)[]
            {
                (Page.Hub, "로비", SteamIcons.Get(Glyph.Compass), 0),
                (Page.Party, "파티 편성", SteamIcons.Get(Glyph.Group), 0),
                (Page.Story, "스토리", MenuKit.IconScroll, 0),
                (Page.Characters, "전투원", MenuKit.IconBust, canUnlock ? 2 : 0),
                (Page.Equipment, "장비 도감", SteamIcons.Get(Glyph.Book), 0),
                (Page.Tutorials, "튜토리얼", SteamIcons.Get(Glyph.Flag), Tutorials.IsDone(Tutorials.Basics) ? 0 : 1),
            };
            const float gap = 10f, th = 104f, ty = 8f;
            float L = EdgeL, tw = (EdgeR - L - gap * (tabs.Length - 1)) / tabs.Length;
            var here = TabOf(Current);
            for (int i = 0; i < tabs.Length; i++)
            {
                var tab = tabs[i];
                bool on = tab.page == here;
                var img = UIKit.Img("Tab_" + tab.page, wide, null, on ? MenuKit.Surface3 : new Color(MenuKit.Surface.r, MenuKit.Surface.g, MenuKit.Surface.b, 0.55f), true);
                UIKit.Place(img.rectTransform, new Vector2(L + i * (tw + gap), ty), new Vector2(tw, th), Vector2.zero);
                SteamKit.Skin(img, TabLooks[i % TabLooks.Length], on ? MenuKit.Accent : MenuKit.LineDim);
                MenuKit.Clickable(img, () => GoTab(tab.page));
                MinHit(img, new Vector2(tw, th));
                var color = on ? MenuKit.Accent : MenuKit.Text2;
                // 아이콘은 위, 글자는 아래 (겹치지 않게 칸을 나눔). 터치: 글자 Caption2 (30, 아래 9~43) · 아이콘 44 (위 50~94)
                bool touch = MobileUI.Active;
                MenuKit.Icon(img.transform, tab.icon, touch ? 44 : 42, color, new Vector2(tw / 2, touch ? 72 : 64));
                MenuKit.Label(img.transform, tab.label, UIKit.FontSize(18, UIKit.TypeStyle.Caption2), color, new Vector2(tw / 2, touch ? 26 : 24), new Vector2(tw - 16, touch ? 34 : 26),
                    TextAnchor.MiddleCenter, on ? FontStyle.Bold : FontStyle.Normal, new Vector2(0.5f, 0.5f));
                if (tab.badge != 0) // 알림 점: 적색 = 해금할 수 있음, 황동 = 여기부터
                {
                    var dot = UIKit.Img("Badge", img.transform, UIKit.Circle, tab.badge == 2 ? SteamKit.Signal : SteamKit.BrassHi);
                    UIKit.Place(dot.rectTransform, new Vector2(tw / 2 + 34, touch ? 90 : 84), touch ? new Vector2(16, 16) : new Vector2(14, 14));
                }
            }
        }

        // ───────────────────────────── 로비 (설계안 01) ─────────────────────────────
        void BuildHub(RectTransform root)
        {
            var w = Wide(root, "Hub");
            float L = EdgeL, R = EdgeR, bot = Bot;
            // 터치 (2026-12-13, HIG 글자 크기): 글자는 모두 30 이상 (설명 30 · 본문 36~42 · 이름 61~78), 오른쪽 열을 740으로 넓히고 칸 높이를 키움.
            // 대표 버튼 144 · [전투 진입] 122. 컴퓨터 화면의 숫자는 예전 그대로
            bool touch = MobileUI.Active;
            var p = Sel;
            var leader = p.IsEmpty ? null : CardLibrary.Character(p.leader);
            var hubLocked = LockedMemberNames(p); // 예전에 저장한 파티에 잠긴 전투원이 있으면 출발할 수 없음 (2026-12-01)
            bool ready = p.IsComplete && hubLocked.Count == 0;
            bool canUnlock = !prototype && SoulUnlock.LockedIds(soulBook).Count > 0 && SoulUnlock.Shortage(soulBook) == 0;

            // ── 위: 얇은 정보 띠 (제목 · 전신 · 영혼석 · 화면 모드 · 설정) ──
            float barH = MenuKit.BarH;
            var logo = MenuKit.Label(w, "SteamPunkCard", touch ? MenuKit.LargeTitle : MenuKit.Title, MenuKit.Text, new Vector2(L, MenuKit.NavY), new Vector2(touch ? 400 : 330, touch ? 70 : 50), TextAnchor.MiddleLeft, FontStyle.Bold);
            logo.horizontalOverflow = HorizontalWrapMode.Overflow; // one line, never wrapped
            logo.font = UIKit.TitleFont; // 터치의 55는 명조 기준(61)보다 작아서 직접 정함
            float x = R;
            MenuKit.IconButton(w, Glyph.Cog, null, MenuKit.Kind.Secondary, new Vector2(x, MenuKit.NavY), new Vector2(barH + 12, barH), OpenSettings, new Vector2(1, 0.5f)).name = "SettingsButton";
            x -= barH + 12 + 12;
            // 컴퓨터 ⇄ 모바일 화면 (2026-12-07 사용자 요청): 누르면 저장하고 이 화면부터 바로 바뀜. 설정의 [화면 모드]와 같은 값
            bool mobile = MobileUI.Active;
            float modeW = touch ? 370f : 300f; // 터치: 글자 36이 들어가는 폭
            MenuKit.IconButton(w, mobile ? MenuKit.IconMonitor : MenuKit.IconPhone, mobile ? "컴퓨터 화면으로" : "모바일 화면으로", MenuKit.Kind.Secondary,
                new Vector2(x, MenuKit.NavY), new Vector2(modeW, barH), () =>
                {
                    MobileUI.SetActive(!mobile);
                    Rebuild();
                }, new Vector2(1, 0.5f), UIKit.FontSize(MenuKit.Body, UIKit.TypeStyle.Footnote));
            MenuKit.Label(w, mobile ? "지금: 모바일 화면 (큰 버튼 · 터치)" : "지금: 컴퓨터 화면 (마우스 · 키보드)", UIKit.FontSize(MenuKit.Caption, UIKit.TypeStyle.Caption2), MenuKit.Text2,
                new Vector2(R, MenuKit.NavY - barH / 2 - (touch ? 20 : 16)), new Vector2(touch ? 700 : 420, touch ? 36 : 22), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            x -= modeW + 18;
            // 영혼석
            float soulW = touch ? 70f : 64f;
            MenuKit.Label(w, $"<b>{soulBook.soulStones}</b>", UIKit.FontSize(MenuKit.Headline, UIKit.TypeStyle.Subhead), MenuKit.Text, new Vector2(x, MenuKit.NavY), new Vector2(soulW, touch ? 52 : 34), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            MenuKit.Icon(w, MenuKit.IconGem, touch ? 36 : 30, UIKit.Hex(0xB48CE0), new Vector2(x - soulW - 20, MenuKit.NavY));
            x -= soulW + 40 + 18;
            // 전신 띠: 지금 알릴 것 한 줄. 누르면 그 화면으로 (터치: 글자 30, 띠 높이 84 = 긴 알림은 두 줄까지)
            float sx = L + (touch ? 420 : 340), sw = x - sx;
            string wire; System.Action wireGo;
            if (hubLocked.Count > 0) { wire = $"<color={MenuKit.WarnHex}>잠긴 전투원: {string.Join(" · ", hubLocked)} · 해금하거나 파티에서 빼 주세요</color>"; wireGo = () => GoTab(Page.Party); }
            else if (!p.IsComplete) { wire = $"<color={MenuKit.WarnHex}>파티원 {p.members.Count}/{PartyBook.PartySize}명 · 파티 편성에서 채워 주세요</color>"; wireGo = () => GoTab(Page.Party); }
            else if (!Tutorials.IsDone(Tutorials.Basics)) { wire = $"<color={MenuKit.AccentHex}>처음이라면 튜토리얼부터!</color> 직접 해 보며 배워요"; wireGo = () => GoTab(Page.Tutorials); }
            else if (canUnlock) { wire = $"<color={MenuKit.AccentHex}>전투원을 해금할 수 있어요!</color> 영혼석 {soulBook.soulStones}개 · 해금 {SoulUnlock.NextCost(soulBook)}개"; wireGo = () => GoTab(Page.Characters); }
            else { wire = prototype ? $"<color={MenuKit.WarnHex}>전투 프로토타입</color>" : "여정 준비"; wireGo = null; }
            if (sw > 240f)
            {
                float stripH = touch ? 84f : 52f;
                var strip = MenuKit.Plate(w, "Wire", new Vector2(sx, MenuKit.NavY), new Vector2(sw, stripH), "전신 띠", new Color(MenuKit.Bg.r, MenuKit.Bg.g, MenuKit.Bg.b, 0.78f), MenuKit.LineDim, new Vector2(0, 0.5f));
                MenuKit.Clickable(strip, wireGo);
                if (wireGo != null) MinHit(strip, new Vector2(sw, stripH));
                MenuKit.Label(strip.transform, "전신", UIKit.FontSize(MenuKit.Caption, UIKit.TypeStyle.Caption2), SteamKit.Brass, new Vector2(20, stripH / 2), new Vector2(touch ? 62 : 50, touch ? 36 : 24), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Fit(MenuKit.Label(strip.transform, wire, UIKit.FontSize(18, UIKit.TypeStyle.Caption2), MenuKit.Text2, new Vector2(touch ? 92 : 76, stripH / 2), new Vector2(sw - (touch ? 112 : 96), touch ? 76 : 30)));
            }

            // ── 오른쪽: 선택한 파티 · 진행 칸 · 대표 버튼 (엄지 자리) ──
            float cw = touch ? 740f : 700f;
            float cx = R - cw;

            // ── 왼쪽: 리더 전투원을 크게 ──
            float hw = cx - 40 - L, hx = L + hw * 0.56f, top = 936f;
            if (leader != null)
            {
                var rgb = UIKit.Hex(leader.Rgb);
                var glow = UIKit.Img("Glow", w, UIKit.Glow, new Color(rgb.r, rgb.g, rgb.b, 0.2f));
                UIKit.Place(glow.rectTransform, new Vector2(hx, (top + bot) / 2), new Vector2(Mathf.Min(hw, 900), top - bot));
                var profile = CharacterArt.Profile(leader.Id);
                if (profile != null)
                {
                    float artH = top - bot;
                    var pic = UIKit.Img("Leader", w, profile, Color.white);
                    pic.preserveAspect = true;
                    UIKit.Place(pic.rectTransform, new Vector2(hx, bot), new Vector2(artH * profile.rect.width / profile.rect.height, artH), new Vector2(0.5f, 0));
                }
                else MenuKit.Face(w, leader, 330, new Vector2(hx, (top + bot) / 2 + 40), MenuKit.Accent);

                // 이름 칸: 그림 아래쪽을 바탕색으로 덮어 글자가 그림 위에서도 읽히게 (글자 밑은 평면)
                // 터치: [전투 진입] 122 (44pt), 역할 36 · 이름 78 (명조) · "리더" 30을 아래에서부터 겹치지 않게 쌓음
                float bh = touch ? 122f : MenuKit.H(64), ny = bot + bh + 24;
                float leadY = ny + (touch ? 176 : 128);
                var fade = UIKit.Img("NameFade", w, UIKit.FadeUp, new Color(MenuKit.Bg.r, MenuKit.Bg.g, MenuKit.Bg.b, 0.88f));
                UIKit.Place(fade.rectTransform, new Vector2(L - 60, bot - 16), new Vector2(Mathf.Min(hw, 760) + 60, bh + (touch ? 320 : 250)), Vector2.zero);
                MenuKit.Icon(w, Glyph.Star, touch ? 26 : 20, MenuKit.Accent, new Vector2(L + (touch ? 14 : 12), leadY));
                MenuKit.Label(w, "리더", UIKit.FontSize(MenuKit.Caption, UIKit.TypeStyle.Caption2), MenuKit.Accent, new Vector2(L + (touch ? 36 : 30), leadY), new Vector2(200, touch ? 36 : 24), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Fit(MenuKit.Label(w, leader.Name, UIKit.FontSize(56, UIKit.TypeStyle.Title1), MenuKit.Text, new Vector2(L, ny + (touch ? 106 : 80)), new Vector2(Mathf.Min(hw, 620), touch ? 96 : 70), TextAnchor.MiddleLeft, FontStyle.Bold),
                    touch ? UIKit.Pt(UIKit.TypeStyle.Title3) : 34);
                string role = leader.Title.Split('·')[0].Trim() + (leader.LeaderCard != null ? $" · 리더 스킬 {leader.LeaderCard.Name}" : "");
                MenuKit.Fit(MenuKit.Label(w, role, UIKit.FontSize(MenuKit.Body, UIKit.TypeStyle.Footnote), MenuKit.Text2, new Vector2(L + 2, ny + 24), new Vector2(Mathf.Min(hw, touch ? 760 : 620), touch ? 44 : 30)));
                // 전투 진입: 파티원을 한 명씩 넘겨 보며 시작 카드 · 저장 파티 · 오토 조작을 고르는 화면
                MenuKit.IconButton(w, Glyph.Swords, "전투 진입", MenuKit.Kind.Secondary, new Vector2(L, bot), new Vector2(touch ? 320 : 280, bh), () => Go(Page.Entry), Vector2.zero,
                    UIKit.FontSize(MenuKit.Body, UIKit.TypeStyle.Subhead));
            }
            else
            {
                MenuKit.Label(w, "이 파티에는 아직 파티원이 없어요", UIKit.FontSize(MenuKit.Headline, UIKit.TypeStyle.Body), MenuKit.Text2, new Vector2(L + hw / 2, 580), new Vector2(Mathf.Min(hw, 800), touch ? 60 : 40), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                MenuKit.IconButton(w, Glyph.Group, "파티 편성", MenuKit.Kind.Secondary, new Vector2(L + hw / 2, touch ? 460 : 490), new Vector2(touch ? 360 : 320, touch ? 122 : MenuKit.H(72)), () => GoTab(Page.Party), new Vector2(0.5f, 0.5f),
                    UIKit.FontSize(24, UIKit.TypeStyle.Subhead));
            }

            // 아래에서부터 쌓는 높이들. 터치: 대표 버튼 144 (52pt) · 진행 칸 140 · 파티 칸 296 (위 끝 908: 화면 모드 안내 글(926~956) 아래)
            float goH = touch ? 144f : 136f, tg = 16f, th2 = touch ? 140f : 130f;

            // 선택한 파티 (누르면 파티 편성)
            float ph = touch ? 296f : 250f;
            float py = touch ? bot + goH + tg + (th2 + tg) * 2f : 920f - ph;
            int capFont = UIKit.FontSize(MenuKit.Caption, UIKit.TypeStyle.Caption2);
            float capY = ph - (touch ? 38 : 36), capH = touch ? 36 : 24;
            var party = MenuKit.Tile(w, new Vector2(cx, py), new Vector2(cw, ph), new Color(MenuKit.Surface.r, MenuKit.Surface.g, MenuKit.Surface.b, 0.94f), () => GoTab(Page.Party), false, "로비 파티");
            MenuKit.Label(party, "선택한 파티", capFont, MenuKit.Text3, new Vector2(28, capY), new Vector2(300, capH));
            MenuKit.Label(party, "바꾸기", capFont, MenuKit.Accent, new Vector2(cw - 52, capY), new Vector2(touch ? 140 : 120, capH), TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(1, 0.5f));
            MenuKit.Icon(party, Glyph.Back, touch ? 22 : 18, MenuKit.Accent, new Vector2(cw - 34, capY)).rectTransform.localScale = new Vector3(-1, 1, 1);
            // 터치: 이름(61, 명조)과 덱 장수(36)를 한 줄에, 그 아래에 얼굴 줄과 오토 이름(30)
            float nameY = ph - (touch ? 98 : 84);
            var partyName = MenuKit.Fit(MenuKit.Label(party, MenuKit.Escape(p.name), UIKit.FontSize(MenuKit.Title, UIKit.TypeStyle.Title2), MenuKit.Text, new Vector2(28, nameY),
                new Vector2(touch ? cw - 56 - 250 : cw - 56, touch ? 70 : 50), TextAnchor.MiddleLeft, FontStyle.Bold), touch ? UIKit.Pt(UIKit.TypeStyle.Footnote) : 22);
            if (touch) partyName.verticalOverflow = VerticalWrapMode.Truncate; // 아주 긴 이름은 한 줄에서 끊음 (아래 얼굴 줄을 덮지 않게)
            float faceD = touch ? 90f : 84f, faceX0 = 28 + (touch ? 58 : 54), faceY = touch ? 80 : 78, starOff = touch ? 41 : 38;
            for (int i = 0; i < PartyBook.PartySize; i++)
            {
                var center = new Vector2(faceX0 + i * 122, faceY);
                if (i < p.members.Count)
                {
                    var ch = CardLibrary.Character(p.members[i]);
                    bool isLeader = ch.Id == p.leader;
                    var face = MenuKit.Face(party, ch, faceD, center, isLeader ? MenuKit.Accent : SteamKit.Brass);
                    if (CharLocked(ch.Id)) { DimPortrait(face); MenuKit.Icon(party, Glyph.Lock, 30, MenuKit.Text, center); }
                    if (isLeader) LeaderStar(party, center + new Vector2(starOff, starOff), touch ? 34 : 30);
                }
                else
                {
                    var empty = UIKit.Img("Empty", party, UIKit.Ring, new Color(SteamKit.Ink3.r, SteamKit.Ink3.g, SteamKit.Ink3.b, 0.35f));
                    UIKit.Place(empty.rectTransform, center, touch ? new Vector2(104, 104) : new Vector2(96, 96));
                }
            }
            string autoName = p.auto.active < 0 ? "기본 오토" : p.auto.slots[p.auto.active].name;
            MenuKit.Label(party, p.IsEmpty ? "덱이 비어 있어요" : $"<b>{(prototype ? "덱" : "시작 덱")} {DeckSize(p)}장</b>", UIKit.FontSize(MenuKit.Body, UIKit.TypeStyle.Footnote), MenuKit.Text,
                new Vector2(cw - 28, touch ? nameY : 96), new Vector2(touch ? 240 : 170, touch ? 44 : 28), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            var autoLabel = MenuKit.Fit(MenuKit.Label(party, MenuKit.Escape(autoName), capFont, MenuKit.Text3, new Vector2(cw - 28, touch ? faceY : 64),
                new Vector2(touch ? cw - 28 - (faceX0 + 3 * 122 + 58 + 14) : 170, touch ? 38 : 24), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f)));
            if (touch) autoLabel.verticalOverflow = VerticalWrapMode.Truncate;

            // 진행 칸 2 × 2: 스토리 · 세이브 도전 / 튜토리얼 · 세이브 데이터 (같은 종류의 칸이라 같은 테두리)
            float tw2 = (cw - tg) / 2f, rowA = py - tg - th2, rowB = rowA - tg - th2;
            int storyDone = StoryStore.ClearedCount, storyAll = Story.Chapters.Length;
            InfoTile(w, new Vector2(cx, rowA), new Vector2(tw2, th2), MenuKit.IconScroll, $"스토리 · {storyDone}/{storyAll}",
                storyDone >= storyAll ? "모든 장 완료" : $"{Story.Chapters[StoryStore.NextChapter].Label} {Story.Chapters[StoryStore.NextChapter].Title}", () => GoTab(Page.Story));
            InfoTile(w, new Vector2(cx + tw2 + tg, rowA), new Vector2(tw2, th2), SteamIcons.Get(Glyph.Swords), "세이브 도전",
                $"{ChallengeStore.ClearedCount} / {ChallengeRun.StageCount} 스테이지", () => Go(Page.Challenge));
            // 튜토리얼 (2026-11-29): 기본 덱 파티로 직접 해 보며 배움
            InfoTile(w, new Vector2(cx, rowB), new Vector2(tw2, th2), SteamIcons.Get(Glyph.Flag), "튜토리얼",
                $"{Tutorials.DoneCount} / {Tutorials.All.Length} 완료", () => GoTab(Page.Tutorials));
            // 2026-11-30: 세이브 데이터는 [전투원 보기]의 탭
            InfoTile(w, new Vector2(cx + tw2 + tg, rowB), new Vector2(tw2, th2), SteamIcons.Get(Glyph.Book), "세이브 데이터",
                $"저장 {soulBook.saves.Count}개", () => { codexTab = 2; GoTab(Page.Characters); });

            // 이 화면의 대표 동작: 오른쪽 아래 엄지 자리의 황동 버튼 하나
            var go = BigPrimary(w, prototype ? "전투 시작" : "여정 출발",
                ready ? $"리더 {leader?.Name} · {(prototype ? "덱" : "시작 덱")} {DeckSize(p)}장" : "파티를 먼저 채워 주세요",
                new Vector2(cx, bot), new Vector2(cw, goH), StartJourney);
            go.name = "StartButton";
            MenuKit.SetEnabled(go, ready);
        }

        /// <summary>리더 표시: 황동 원판 위의 별 (얼굴 고리의 오른쪽 위에 얹음)</summary>
        static void LeaderStar(Transform parent, Vector2 center, float size)
        {
            var disc = UIKit.Img("LeaderStar", parent, UIKit.Circle, SteamKit.Brass);
            UIKit.Place(disc.rectTransform, center, new Vector2(size, size));
            UIKit.AddOutline(disc, new Color(0, 0, 0, 0.5f), 1f);
            var star = UIKit.Img("Star", disc.transform, SteamIcons.Get(Glyph.Star), SteamKit.OnBrass);
            UIKit.Stretch(star.rectTransform, size * 0.2f);
        }

        /// <summary>로비의 진행 칸: 작은 제목 + 굵은 한 줄 + 오른쪽 아이콘</summary>
        static void InfoTile(Transform parent, Vector2 pos, Vector2 size, Sprite icon, string caption, string title, System.Action onClick)
        {
            var tile = MenuKit.Tile(parent, pos, size, new Color(MenuKit.Surface.r, MenuKit.Surface.g, MenuKit.Surface.b, 0.94f), onClick, false, "로비 진행 칸");
            if (MobileUI.Active)
            {
                // 터치: 작은 제목 30 (위 줄, 아이콘은 그 오른쪽) + 굵은 한 줄 42 (아래 줄, 칸 폭 전체. 길면 30까지 줄어듦)
                MenuKit.Label(tile, caption, UIKit.Pt(UIKit.TypeStyle.Caption2), MenuKit.Text3, new Vector2(24, size.y - 38), new Vector2(size.x - 100, 36));
                MenuKit.Fit(MenuKit.Label(tile, title, UIKit.Pt(UIKit.TypeStyle.Subhead), MenuKit.Text, new Vector2(24, 46), new Vector2(size.x - 48, 54), TextAnchor.MiddleLeft, FontStyle.Bold));
                MenuKit.Icon(tile, icon, 40, new Color(SteamKit.Brass.r, SteamKit.Brass.g, SteamKit.Brass.b, 0.85f), new Vector2(size.x - 46, size.y - 40));
                return;
            }
            MenuKit.Label(tile, caption, MenuKit.Caption, MenuKit.Text3, new Vector2(24, size.y - 38), new Vector2(size.x - 100, 24));
            MenuKit.Fit(MenuKit.Label(tile, title, MenuKit.Headline, MenuKit.Text, new Vector2(24, size.y / 2 - 20), new Vector2(size.x - 100, 36), TextAnchor.MiddleLeft, FontStyle.Bold));
            MenuKit.Icon(tile, icon, 44, new Color(SteamKit.Brass.r, SteamKit.Brass.g, SteamKit.Brass.b, 0.85f), new Vector2(size.x - 48, size.y / 2));
        }

        /// <summary>두 줄짜리 대표 버튼 (황동판): 큰 제목 + 작은 설명 + 오른쪽 ▶</summary>
        static Button BigPrimary(Transform parent, string title, string sub, Vector2 bottomLeft, Vector2 size, System.Action onClick)
        {
            var b = MenuKit.Button(parent, "", MenuKit.Kind.Primary, bottomLeft, size, onClick, Vector2.zero, MenuKit.Body, title);
            TouchGrow.Skip(b); // 글자를 직접 놓았으니 키우지 않음 (높이는 이미 넉넉함)
            float pad = Mathf.Min(64f, size.y * 0.42f); // 뾰족한 끝(꼬리표) 모양에서도 글자가 틀 안에 있게
            bool two = !string.IsNullOrEmpty(sub);
            bool touch = MobileUI.Active; // 터치: 제목 Title2 (61) · 설명 Caption2 (30). 높이 144에 제목 58~130 · 설명 18~54
            MenuKit.Label(b.transform, title, UIKit.FontSize(40, UIKit.TypeStyle.Title2), MenuKit.OnAccent, new Vector2(pad, size.y / 2 + (two ? (touch ? 22 : 16) : 0)), new Vector2(size.x - pad * 2 - 60, touch ? 72 : 52), TextAnchor.MiddleLeft, FontStyle.Bold);
            if (two) MenuKit.Fit(MenuKit.Label(b.transform, sub, UIKit.FontSize(18, UIKit.TypeStyle.Caption2), MenuKit.OnAccent, new Vector2(pad + 2, size.y / 2 - (touch ? 36 : 30)), new Vector2(size.x - pad * 2 - 60, touch ? 36 : 26)));
            MenuKit.Icon(b.transform, Glyph.Play, touch ? 52 : 44, MenuKit.OnAccent, new Vector2(size.x - pad - 16, size.y / 2));
            return b;
        }

        /// <summary>
        /// 터치: 그림이 122(44pt)보다 작은 누름 칸의 누르는 범위만 122까지 넓힘 (TouchGrow를 뗀 버튼 · 직접 만든 누름 칸).
        /// 목록의 줄처럼 위아래로 붙어 있는 칸에는 쓰지 않음 (이웃 줄과 범위가 겹침)
        /// </summary>
        static void MinHit(Graphic g, Vector2 size)
        {
            if (g == null || !MobileUI.Active) return;
            float px = Mathf.Max(6f, (UIKit.MinTouch - size.x) * 0.5f), py = Mathf.Max(6f, (UIKit.MinTouch - size.y) * 0.5f);
            g.raycastPadding = new Vector4(-px, -py, -px, -py);
        }

        // ───────────────────────────── 튜토리얼 목록 (2026-11-29) ─────────────────────────────
        void BuildTutorials(RectTransform root)
        {
            MenuKit.NavBar(root, "튜토리얼", Back);
            bool touch = MobileUI.Active;
            // 2026-12-08: 전투원별 체험은 전투원 보기의 [상호작용] 탭에서 (그림을 보고 바로 체험)
            MenuKit.IconButton(root, MenuKit.IconBust, "전투원별 체험", MenuKit.Kind.Secondary, new Vector2(1860, MenuKit.NavY), new Vector2(touch ? 350 : 300, MenuKit.BarH),
                () => { codexTab = GuideTab; codexGuideCard = null; GoTab(Page.Characters); }, new Vector2(1, 0.5f), UIKit.FontSize(MenuKit.Body, UIKit.TypeStyle.Footnote));
            float bot = Bot;
            MenuKit.Label(root, "기본 덱 파티(카스틸★ · 콜스틴 · 마리엔 · 로제타)로 직접 조작하며 배워요. 튜토리얼은 세이브 데이터 · 저장 파티에 영향을 주지 않아요.",
                UIKit.FontSize(MenuKit.Body, UIKit.TypeStyle.Caption2), MenuKit.Text2, new Vector2(MenuKit.Margin, 928), new Vector2(1800, touch ? 38 : 30));
            const float tw = 880f, gap = 40f;
            float th = (900f - bot - gap) / 2f;
            float bh = touch ? 122f : MenuKit.H(64);
            for (int i = 0; i < Tutorials.All.Length; i++)
            {
                string id = Tutorials.All[i];
                var pos = new Vector2(MenuKit.Margin + (i % 2) * (tw + gap), bot + (1 - i / 2) * (th + gap));
                bool done = Tutorials.IsDone(id);
                var tile = MenuKit.Tile(root, pos, new Vector2(tw, th), MenuKit.Surface, () => StartTutorial(id), false, "튜토리얼 칸");
                if (touch)
                {
                    // 터치 (2026-12-13): 번호 78 · 제목 55 · 설명 36 (두 줄까지) · 아래 줄 왼쪽에 상태 글(36), 오른쪽에 시작 버튼 300×122
                    int foot = UIKit.Pt(UIKit.TypeStyle.Footnote);
                    MenuKit.Label(tile, $"{i + 1}", UIKit.Pt(UIKit.TypeStyle.Title1), MenuKit.Text3, new Vector2(44, th - 68), new Vector2(84, 90), TextAnchor.MiddleLeft, FontStyle.Bold);
                    MenuKit.Fit(MenuKit.Label(tile, Tutorials.Title(id), UIKit.Pt(UIKit.TypeStyle.Title3), MenuKit.Text, new Vector2(136, th - 66), new Vector2(tw - 136 - 44, 66), TextAnchor.MiddleLeft, FontStyle.Bold),
                        UIKit.Pt(UIKit.TypeStyle.Callout));
                    MenuKit.Label(tile, Tutorials.Desc(id), foot, MenuKit.Text2, new Vector2(44, th - 118), new Vector2(tw - 88, 90), TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0, 1));
                    float by = 30 + bh / 2;
                    if (done)
                    {
                        MenuKit.Icon(tile, Glyph.Check, 32, UIKit.Hex(0x7CFF9B), new Vector2(44 + 16, by));
                        MenuKit.Label(tile, "완료", foot, UIKit.Hex(0x7CFF9B), new Vector2(44 + 42, by), new Vector2(160, 44), TextAnchor.MiddleLeft, FontStyle.Bold);
                        MenuKit.Button(tile, "다시 하기", MenuKit.Kind.Secondary, new Vector2(tw - 40, by), new Vector2(300, bh), () => StartTutorial(id), new Vector2(1, 0.5f), UIKit.Pt(UIKit.TypeStyle.Subhead));
                    }
                    else
                    {
                        if (i == 0) MenuKit.Label(tile, "처음이라면 여기부터", foot, MenuKit.Accent, new Vector2(44, by), new Vector2(420, 44), TextAnchor.MiddleLeft, FontStyle.Bold);
                        MenuKit.IconButton(tile, Glyph.Play, "시작", MenuKit.Kind.Primary, new Vector2(tw - 40, by), new Vector2(300, bh), () => StartTutorial(id), new Vector2(1, 0.5f), UIKit.Pt(UIKit.TypeStyle.Subhead));
                    }
                    continue;
                }
                MenuKit.Label(tile, $"{i + 1}", 60, MenuKit.Text3, new Vector2(44, th - 66), new Vector2(80, 70), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Label(tile, Tutorials.Title(id), MenuKit.Title, MenuKit.Text, new Vector2(120, th - 62), new Vector2(tw - 380, 50), TextAnchor.MiddleLeft, FontStyle.Bold);
                if (done)
                {
                    MenuKit.Icon(tile, Glyph.Check, 22, UIKit.Hex(0x7CFF9B), new Vector2(tw - 44 - 64, th - 62));
                    MenuKit.Label(tile, "완료", MenuKit.Caption, UIKit.Hex(0x7CFF9B), new Vector2(tw - 44, th - 62), new Vector2(50, 30), TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(1, 0.5f));
                }
                else if (i == 0)
                    MenuKit.Label(tile, "처음이라면 여기부터", MenuKit.Caption, MenuKit.Accent, new Vector2(tw - 44, th - 62), new Vector2(240, 30), TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(1, 0.5f));
                MenuKit.Label(tile, Tutorials.Desc(id), MenuKit.Headline, MenuKit.Text2, new Vector2(44, th - 122), new Vector2(tw - 88, 70), TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0, 1));
                // 조작은 아래: 칸의 오른쪽 아래에 시작 버튼
                if (done) MenuKit.Button(tile, "다시 하기", MenuKit.Kind.Secondary, new Vector2(tw - 40, 36 + bh / 2), new Vector2(260, bh), () => StartTutorial(id), new Vector2(1, 0.5f), 22);
                else MenuKit.IconButton(tile, Glyph.Play, "시작", MenuKit.Kind.Primary, new Vector2(tw - 40, 36 + bh / 2), new Vector2(260, bh), () => StartTutorial(id), new Vector2(1, 0.5f), 22);
            }
        }

        void StartTutorial(string id)
        {
            StopRename(true);
            Tutorials.Start(id);
            Destroy(gameObject);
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
            // 터치 (2026-12-13, HIG 글자 크기): 글자 30 이상 (이름 61 · 구역 제목 55 · 설명 30~36), 구석 버튼은 두 줄, 얼굴 줄 칸 124,
            // 화살표 122×180, 대표 버튼 460×144 (그 위에 출발 조건 글). 컴퓨터 화면의 숫자는 예전 그대로
            bool touch = MobileUI.Active;
            int capFont = UIKit.FontSize(MenuKit.Caption, UIKit.TypeStyle.Caption2);

            // 구석: 저장 파티 선택 · 오토 조작 선택
            string autoName = p.auto.active < 0 ? "기본 오토" : p.auto.slots[p.auto.active].name;
            float partyW = touch ? 470f : 430f, autoW = touch ? 400f : 380f;
            CornerButton(root, "저장 파티", p.name, new Vector2(1860, MenuKit.NavY), partyW, OpenPartySheet);
            CornerButton(root, "오토 조작", autoName, new Vector2(1860 - partyW - 12, MenuKit.NavY), autoW, OpenAutoSheet);

            if (p.IsEmpty)
            {
                MenuKit.Label(root, "이 파티에는 아직 파티원이 없어요", UIKit.FontSize(MenuKit.Headline, UIKit.TypeStyle.Body), MenuKit.Text2, new Vector2(960, 580), new Vector2(1000, touch ? 60 : 40), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                MenuKit.IconButton(root, Glyph.Group, "파티 편성", MenuKit.Kind.Primary, new Vector2(960, touch ? 450 : 480), new Vector2(touch ? 420 : 360, touch ? 144 : MenuKit.H(80)), () => GoTab(Page.Party), new Vector2(0.5f, 0.5f),
                    UIKit.FontSize(26, UIKit.TypeStyle.Body));
                return;
            }

            entryMember = Mathf.Clamp(entryMember, 0, p.members.Count - 1);
            var ch = CardLibrary.Character(p.members[entryMember]);
            bool isLeader = ch.Id == p.leader;
            float cx = touch ? 540f : 560f;
            // 세로 자리 (터치): 얼굴 줄 60~184 · 역할 줄 198~234 · 이름 240~312 · 그림 337~927
            float artY = touch ? 632f : 610f;

            // 전투원 1명
            var rgb = UIKit.Hex(ch.Rgb);
            var glow = UIKit.Img("Glow", root, UIKit.Glow, new Color(rgb.r, rgb.g, rgb.b, 0.22f));
            UIKit.Place(glow.rectTransform, new Vector2(cx, touch ? 620 : 600), new Vector2(760, touch ? 680 : 640));
            var profile = CharacterArt.Profile(ch.Id);
            if (profile != null)
            {
                float artH = touch ? 590f : 520f;
                var pic = UIKit.Img("Profile", root, profile, Color.white);
                pic.preserveAspect = true;
                UIKit.Place(pic.rectTransform, new Vector2(cx, artY), new Vector2(artH * profile.rect.width / profile.rect.height, artH));
            }
            else MenuKit.Face(root, ch, touch ? 340 : 300, new Vector2(cx, touch ? 640 : 620), isLeader ? MenuKit.Accent : SteamKit.Brass);

            string hex = ColorUtility.ToHtmlStringRGB(Color.Lerp(rgb, Color.white, 0.25f));
            MenuKit.Label(root, $"<color=#{hex}>{ch.Name}</color>" + (isLeader ? $"  <size={UIKit.FontSize(MenuKit.Body, UIKit.TypeStyle.Footnote)}><color={MenuKit.AccentHex}>★ 리더</color></size>" : ""),
                UIKit.FontSize(MenuKit.Title, UIKit.TypeStyle.Title2), MenuKit.Text, new Vector2(cx, touch ? 276 : 304), new Vector2(700, touch ? 72 : 46), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
            MenuKit.Label(root, $"{ch.Title} · 체력 {ch.MaxHp}", capFont, MenuKit.Text2, new Vector2(cx, touch ? 216 : 266), new Vector2(touch ? 760 : 700, touch ? 36 : 24), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));

            // 파티원 넘기기: 좌우 화살표 + 아래 얼굴 줄 (지금 보는 전투원은 밝은 황동 고리)
            if (p.members.Count > 1)
            {
                float ax = touch ? 350f : 380f;
                var arrow = new Vector2(touch ? 122f : MenuKit.H(84), touch ? 180f : 160f);
                MenuKit.IconButton(root, Glyph.Back, null, MenuKit.Kind.Plain, new Vector2(cx - ax, artY), arrow, () => StepMember(-1), new Vector2(0.5f, 0.5f));
                MenuKit.IconButton(root, Glyph.Back, null, MenuKit.Kind.Plain, new Vector2(cx + ax, artY), arrow, () => StepMember(1), new Vector2(0.5f, 0.5f), MenuKit.Body, null, true);
            }
            float dotD = touch ? 124f : 112f, dotStep = touch ? 136f : 124f, dotY = touch ? 122f : 162f, dotStar = dotD / 2 + (touch ? 40 : 36);
            for (int i = 0; i < p.members.Count; i++)
            {
                int idx = i;
                var m = CardLibrary.Character(p.members[i]);
                bool on = i == entryMember;
                var pos = new Vector2(cx + (i - (p.members.Count - 1) / 2f) * dotStep, dotY);
                var dot = UIKit.Img("Member" + i, root, UIKit.Circle, on ? new Color(MenuKit.Accent.r, MenuKit.Accent.g, MenuKit.Accent.b, 0.16f) : new Color(0, 0, 0, 0));
                UIKit.Place(dot.rectTransform, pos, new Vector2(dotD, dotD));
                MenuKit.Clickable(dot, () => { entryMember = idx; Rebuild(); });
                dot.GetComponent<Button>().transition = Selectable.Transition.None;
                MenuKit.Face(dot.transform, m, touch ? 84 : 76, new Vector2(dotD / 2, dotD / 2), on ? MenuKit.Accent : SteamKit.BrassDark);
                if (m.Id == p.leader) LeaderStar(dot.transform, new Vector2(dotStar, dotStar), touch ? 32 : 28);
            }

            // 대표 버튼의 크기 (오른쪽 아래). 터치에서는 그 위에 출발 조건 글이 놓이므로 카드 자리보다 먼저 정함
            float sh = touch ? 144f : MenuKit.H(88), startW = touch ? 460f : 420f;

            // 시작 카드: 설명 없이 카드만. 누르면 시작 카드 화면으로
            float kx = touch ? 1400f : 1330f;
            if (prototype) BuildEntryDeck(root, ch, isLeader, kx);
            else
            {
                // 터치: 카드 1.75배 (카드 글자 19 → 33), 얼굴 핀이 카드 위로 55쯤 올라오므로 제목은 그 위 (867~923)
                MenuKit.Label(root, "시작 카드", UIKit.FontSize(MenuKit.Headline, UIKit.TypeStyle.Title3), MenuKit.Text, new Vector2(kx, touch ? 895 : 858), new Vector2(500, touch ? 64 : 34), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
                var pick = ch.Card(p.PickOf(ch.Id) ?? "");
                if (pick != null)
                {
                    string id = ch.Id;
                    MenuKit.CardTile(root, pick, new Vector2(kx, touch ? 600 : 620), 1.75f, false, () => OpenCardSwap(id));
                    MenuKit.Label(root, "눌러서 교체", capFont, MenuKit.Text2, new Vector2(kx, touch ? 362 : 386), new Vector2(500, touch ? 36 : 24), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                }
                else // 고를 수 있는 시작 카드가 없는 전투원 (이소카가 리더일 때: 기본 카드와 리더 스킬뿐)
                    MenuKit.Label(root, "이 전투원은 기본 카드만 들고 가요", UIKit.FontSize(MenuKit.Body, UIKit.TypeStyle.Footnote), MenuKit.Text3, new Vector2(kx, 620), new Vector2(touch ? 640 : 500, touch ? 44 : 30), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
            }

            // 이 화면의 대표 동작 (오른쪽 아래)
            var lockedNames = LockedMemberNames(p); // 잠긴 전투원이 든 파티로는 출발할 수 없음 (2026-12-01)
            bool ready = p.IsComplete && lockedNames.Count == 0;
            var start = MenuKit.IconButton(root, Glyph.Play, prototype ? "전투 시작" : "여정 시작", MenuKit.Kind.Primary, new Vector2(1860, 60 + sh / 2), new Vector2(startW, sh), StartJourney, new Vector2(1, 0.5f),
                UIKit.FontSize(28, UIKit.TypeStyle.Body));
            MenuKit.SetEnabled(start, ready);
            string readyText = ready ? $"리더 {CardLibrary.Character(p.leader)?.Name} · {(prototype ? "덱" : "시작 덱")} {DeckSize(p)}장"
                : lockedNames.Count > 0 ? $"<color={MenuKit.WarnHex}>잠긴 전투원: {string.Join(" · ", lockedNames)} · 해금하거나 파티에서 빼 주세요</color>"
                : $"<color={MenuKit.WarnHex}>파티원 {PartyBook.PartySize}명을 채워야 출발할 수 있어요 (지금 {p.members.Count}명)</color>";
            if (touch) // 버튼 바로 위, 버튼과 같은 폭 (36, 길면 30까지 줄고 세 줄까지 꺾임: 214~324)
                MenuKit.Fit(MenuKit.Label(root, readyText, UIKit.Pt(UIKit.TypeStyle.Footnote), MenuKit.Text2, new Vector2(1860, 60 + sh + 10), new Vector2(startW, 110), TextAnchor.LowerRight, FontStyle.Normal, new Vector2(1, 0)));
            else
                MenuKit.Fit(MenuKit.Label(root, readyText, MenuKit.Body, MenuKit.Text2, new Vector2(1410, 60 + sh / 2), new Vector2(560, 30), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f)));
        }

        /// <summary>프로토타입은 시작 카드를 고르지 않음: 그 전투원이 들고 가는 카드를 설명 없이 늘어놓고, 누르면 전투원 보기의 그 카드로</summary>
        void BuildEntryDeck(RectTransform root, CharacterDef ch, bool isLeader, float kx)
        {
            var cards = ch.Cards.Where(d => !(isLeader && d.IsLeaderCard)).ToList();
            if (MobileUI.Active)
            {
                // 터치 (2026-12-13): 카드 글자가 30이 되게 1.6배, 한 줄 3장, 넘치면 세로 스크롤 (아래 끝 340 = 대표 버튼과 출발 조건 글 위).
                // 얼굴 핀이 카드 위로 올라오므로 위 여백 · 줄 간격을 56씩 둠
                const int tcols = 3;
                const float ts = 1.6f, tgap = 20f, rowGap = 56f, topPad = 56f, viewBot = 340f, viewTop = 856f;
                Vector2 tsize = CardView.Size * ts;
                float viewW = tcols * tsize.x + (tcols - 1) * tgap + 40f;
                int trows = (cards.Count + tcols - 1) / tcols;
                float contentH = topPad + trows * tsize.y + (trows - 1) * rowGap + 16f;
                MenuKit.Label(root, "들고 가는 카드", UIKit.Pt(UIKit.TypeStyle.Title3), MenuKit.Text, new Vector2(kx, 895), new Vector2(600, 64), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
                var grid = MenuKit.Scroll("EntryDeck", root, new Vector2(kx - viewW / 2f, viewBot), new Vector2(viewW, viewTop - viewBot), out var gbody);
                MenuKit.FinishScroll(grid, contentH);
                for (int i = 0; i < cards.Count; i++)
                {
                    int row = i / tcols, inRow = Mathf.Min(tcols, cards.Count - row * tcols);
                    var d = cards[i];
                    var pos = new Vector2(viewW / 2f + (i % tcols - (inRow - 1) / 2f) * (tsize.x + tgap), contentH - topPad - tsize.y / 2f - row * (tsize.y + rowGap));
                    MenuKit.CardTile(gbody, d, pos, ts, false, () => { codexChar = ch.Id; codexTab = 1; codexCard = d.Id; Go(Page.Characters); });
                }
                return;
            }
            const int cols = 3;
            const float scale = 0.95f, gap = 26f;
            Vector2 size = CardView.Size * scale;
            int rows = (cards.Count + cols - 1) / cols;
            float top = 590 + (rows * size.y + (rows - 1) * gap) / 2f;
            MenuKit.Label(root, "들고 가는 카드", MenuKit.Headline, MenuKit.Text, new Vector2(kx, top + 44), new Vector2(500, 34), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
            for (int i = 0; i < cards.Count; i++)
            {
                int row = i / cols, inRow = Mathf.Min(cols, cards.Count - row * cols);
                var d = cards[i];
                var pos = new Vector2(kx + (i % cols - (inRow - 1) / 2f) * (size.x + gap), top - size.y / 2f - row * (size.y + gap));
                MenuKit.CardTile(root, d, pos, scale, false, () => { codexChar = ch.Id; codexTab = 1; codexCard = d.Id; Go(Page.Characters); });
            }
        }

        /// <summary>
        /// 구석의 고르는 버튼 (저장 파티 · 오토 조작): 작은 이름 + 지금 값 + 펼침 표시. 오른쪽 가운데 기준.
        /// 글자는 값에 따라 바뀌므로 테두리 씨앗은 이름(what)으로 고정
        /// </summary>
        Button CornerButton(Transform parent, string what, string value, Vector2 rightCenter, float width, System.Action onClick)
        {
            float h = MenuKit.BarH;
            var b = MenuKit.Button(parent, "", MenuKit.Kind.Secondary, rightCenter, new Vector2(width, h), onClick, new Vector2(1, 0.5f), MenuKit.Body, what);
            TouchGrow.Skip(b);
            float pad = Mathf.Min(h * 0.4f, 34f);
            if (MobileUI.Active)
            {
                // 터치 (2026-12-13): 두 줄 (작은 이름 30은 위, 지금 값 36은 아래). 한 줄에 나란히 두면 30 이상의 글자로는 값이 들어갈 폭이 모자람
                MinHit(b.GetComponent<Image>(), new Vector2(width, h));
                float tw = width - pad * 2 - 40;
                MenuKit.Label(b.transform, what, UIKit.Pt(UIKit.TypeStyle.Caption2), MenuKit.Text2, new Vector2(pad, h / 2 + 22), new Vector2(tw, 34));
                var v = MenuKit.Fit(MenuKit.Label(b.transform, $"<b>{MenuKit.Escape(value)}</b>", UIKit.Pt(UIKit.TypeStyle.Footnote), MenuKit.Text, new Vector2(pad, h / 2 - 18), new Vector2(tw, 44)));
                v.verticalOverflow = VerticalWrapMode.Truncate; // 아주 긴 이름은 한 줄에서 끊음
                MenuKit.Icon(b.transform, MenuKit.IconChevronDown, 24, MenuKit.Accent, new Vector2(width - pad - 12, h / 2));
                return b;
            }
            MenuKit.Label(b.transform, what, MenuKit.Caption, MenuKit.Text2, new Vector2(pad, h / 2), new Vector2(86, 24));
            MenuKit.Fit(MenuKit.Label(b.transform, $"<b>{MenuKit.Escape(value)}</b>", MenuKit.Body, MenuKit.Text, new Vector2(pad + 92, h / 2), new Vector2(width - pad * 2 - 92 - 34, 34)));
            MenuKit.Icon(b.transform, MenuKit.IconChevronDown, 18, MenuKit.Accent, new Vector2(width - pad - 10, h / 2));
            return b;
        }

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
            if (MobileUI.Active) { BuildCardSwapTouch(root, ch, cur, options, picked); return; }

            // 왼쪽: 지금 시작 카드와 그 설명
            const float pw = 560f, ph = 860f;
            var left = MenuKit.Panel(root, new Vector2(60, 60), new Vector2(pw, ph), null, "지금 카드");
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

            // 오른쪽: 누른 카드의 설명 + 이 화면의 대표 동작 (아래)
            var right = MenuKit.Panel(root, new Vector2(1300, 60), new Vector2(pw, ph), null, "고른 카드");
            if (picked == null)
            {
                if (options.Count > 0)
                    MenuKit.Label(right, "카드를 누르면\n설명이 여기에 보여요", MenuKit.Body, MenuKit.Text3, new Vector2(pw / 2, ph / 2), new Vector2(pw - 80, 80), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                return;
            }
            float bh = MenuKit.H(84);
            var rscroll = MenuKit.Scroll("PickedText", right, new Vector2(36, 66 + bh), new Vector2(pw - 60, ph - 106 - bh), out var rbody);
            MenuKit.FinishScroll(rscroll, MenuKit.Block(rbody, MenuKit.CardText(picked), MenuKit.Body, MenuKit.Text, 0, 0, pw - 84) + 10);
            MenuKit.IconButton(right, Glyph.Check, "시작 카드로 선택하기", MenuKit.Kind.Primary, new Vector2(pw / 2, 42 + bh / 2), new Vector2(pw - 72, bh), () =>
            {
                Sel.SetPick(ch.Id, picked.Id);
                Save();
                Toast($"{ch.Name}의 시작 카드: {picked.Name}", MenuKit.Accent);
                swapPick = null;
                Back();
            }, new Vector2(0.5f, 0.5f), 24);
        }

        /// <summary>
        /// 터치 화면의 시작 카드 교체 (2026-12-13, HIG 글자 크기). 카드 글자가 30이 되려면 카드를 1.6배로 놓아야 해서 배치를 다시 짬:
        ///   왼쪽      지금 시작 카드 1장 (1.6배) + 그 아래 기본 카드 안내
        ///   가운데    갈아 끼울 카드들 (1.6배, 한 줄 3장, 넘치면 세로 스크롤)
        ///   오른쪽    설명 칸 하나: 누른 카드의 설명 + [시작 카드로 선택하기]. 아무것도 안 눌렀으면 지금 카드의 설명 (지금 카드를 누르면 다시 그 설명)
        /// 컴퓨터 화면은 설명 칸이 둘(지금 · 누른 카드)인데, 30 이상의 글자로는 둘을 나란히 둘 폭이 없어서 하나로 번갈아 보여 줌. 테두리가 밝은 카드가 지금 설명을 보는 카드
        /// </summary>
        void BuildCardSwapTouch(RectTransform root, CharacterDef ch, CardDef cur, List<CardDef> options, CardDef picked)
        {
            const float scale = 1.6f, headY = 900f, cardTop = 806f; // 카드 위 끝 806, 얼굴 핀은 856쯤까지, 제목 글자는 879~921
            Vector2 size = CardView.Size * scale; // 256 × 365
            int cap = UIKit.Pt(UIKit.TypeStyle.Caption2), foot = UIKit.Pt(UIKit.TypeStyle.Footnote), sub = UIKit.Pt(UIKit.TypeStyle.Subhead);

            // 왼쪽: 지금 시작 카드 (폭 270 = 카드 256 + 고름 틀 14)
            const float curX = 60f + 135f;
            MenuKit.Label(root, "지금 시작 카드", sub, MenuKit.Text2, new Vector2(curX, headY), new Vector2(280, 52), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
            float noteTop = cardTop - 20f;
            if (cur != null)
            {
                MenuKit.CardTile(root, cur, new Vector2(curX, cardTop - size.y / 2f), scale, picked == null, picked == null ? (System.Action)null : () => { swapPick = null; Rebuild(); });
                noteTop = cardTop - size.y - 22f;
            }
            var basic = ch.Card(ch.BasicCardId);
            if (basic != null)
                MenuKit.Label(root, $"기본 카드 {basic.Name} {basic.Copies}장은 언제나 들고 가요", cap, MenuKit.Text3, new Vector2(curX, noteTop), new Vector2(280, 150), TextAnchor.UpperCenter, FontStyle.Normal, new Vector2(0.5f, 1f));

            // 가운데: 갈아 끼울 카드들 (설명 없이)
            const int cols = 3;
            const float gap = 20f, rowGap = 56f, viewX = 350f, viewW = 830f, viewBot = 60f, viewTop = 862f;
            MenuKit.Label(root, "갈아 끼울 카드", sub, MenuKit.Text, new Vector2(viewX + 10, headY), new Vector2(600, 52), TextAnchor.MiddleLeft, FontStyle.Bold);
            if (options.Count == 0)
                MenuKit.Label(root, "바꿀 수 있는 다른 카드가 없어요", foot, MenuKit.Text3, new Vector2(viewX + viewW / 2f, 480), new Vector2(760, 44), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
            else
            {
                int rows = (options.Count + cols - 1) / cols;
                float topPad = viewTop - cardTop; // 첫 줄의 카드 위 끝이 왼쪽 카드와 같은 높이
                float contentH = topPad + rows * size.y + (rows - 1) * rowGap + 16f;
                var grid = MenuKit.Scroll("Candidates", root, new Vector2(viewX, viewBot), new Vector2(viewW, viewTop - viewBot), out var gbody);
                MenuKit.FinishScroll(grid, contentH);
                for (int i = 0; i < options.Count; i++)
                {
                    var d = options[i];
                    var pos = new Vector2(10 + size.x / 2f + (i % cols) * (size.x + gap), contentH - topPad - size.y / 2f - (i / cols) * (size.y + rowGap));
                    MenuKit.CardTile(gbody, d, pos, scale, d == picked, () => { swapPick = d.Id; Rebuild(); });
                }
            }

            // 오른쪽: 설명 칸 + 이 화면의 대표 동작 (아래)
            const float pw = 640f, ph = 860f, bh = 144f;
            var right = MenuKit.Panel(root, new Vector2(1220, 60), new Vector2(pw, ph), null, "고른 카드");
            var shown = picked ?? cur;
            bool hint = picked == null && options.Count > 0;
            float textBot = picked != null ? 36 + bh + 20 : hint ? 92 : 36;
            if (shown != null)
            {
                string tag = picked != null ? $"<color={MenuKit.AccentHex}>갈아 끼울 카드</color>" : $"<color={MenuKit.Text2Hex}>지금 시작 카드</color>";
                var scroll = MenuKit.Scroll(picked != null ? "PickedText" : "CurrentText", right, new Vector2(36, textBot), new Vector2(pw - 60, ph - 30 - textBot), out var body);
                MenuKit.FinishScroll(scroll, MenuKit.Block(body, MenuKit.CardText(shown, tag), foot, MenuKit.Text, 0, 0, pw - 84) + 10);
            }
            if (hint)
                MenuKit.Label(right, "카드를 누르면 설명이 여기에 보여요", cap, MenuKit.Text3, new Vector2(pw / 2, 58), new Vector2(pw - 60, 40), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
            if (picked == null) return;
            MenuKit.IconButton(right, Glyph.Check, "시작 카드로 선택하기", MenuKit.Kind.Primary, new Vector2(pw / 2, 36 + bh / 2), new Vector2(pw - 72, bh), () =>
            {
                Sel.SetPick(ch.Id, picked.Id);
                Save();
                Toast($"{ch.Name}의 시작 카드: {picked.Name}", MenuKit.Accent);
                swapPick = null;
                Back();
            }, new Vector2(0.5f, 0.5f), UIKit.Pt(UIKit.TypeStyle.Body));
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
            // 터치 (2026-12-13): 줄 122 (44pt), 이름 42는 윗줄 · 파티원 30은 아랫줄 (한 줄에 나란히 두면 30 이상의 글자로는 폭이 모자람). 창 1100 × 980
            bool touch = MobileUI.Active;
            float w = touch ? 1100f : 980f, h = touch ? 980f : 900f, rowGap = touch ? 8f : 6f;
            float rowH = touch ? 122f : MenuKit.H(72);
            var panel = MenuKit.Sheet(modalLayer, "저장 파티", new Vector2(w, h), CloseSheet, out sheet);
            var scroll = MenuKit.Scroll("Parties", panel, new Vector2(30, 30), new Vector2(w - 60, h - (touch ? 148 : 136)), out var body);
            for (int i = 0; i < book.parties.Count; i++)
            {
                int slot = i;
                var party = book.parties[i];
                bool on = i == book.selected;
                var row = MenuKit.Row(body, "Party" + i, 0, i * (rowH + rowGap), new Vector2(w - 80, rowH), on, () =>
                {
                    book.selected = slot;
                    Save();
                    entryMember = 0;
                    if (!book.parties[slot].IsEmpty) codexChar = book.parties[slot].leader;
                    CloseSheet();
                    Rebuild();
                }, "저장 파티 줄");
                string title = $"<color={MenuKit.Text2Hex}>{i + 1}</color>   <b>{MenuKit.Escape(party.name)}</b>";
                string state = party.IsEmpty ? $"<color={MenuKit.Text3Hex}>비어 있음</color>"
                    : string.Join("  ", party.members.Select(id => CardView.OwnerName(id) + (id == party.leader ? "★" : ""))) +
                      (party.IsComplete ? "" : $"   <color={MenuKit.WarnHex}>{party.members.Count}/{PartyBook.PartySize}명</color>") +
                      (party.members.Any(CharLocked) ? $"   <color={MenuKit.WarnHex}>잠김</color>" : "");
                if (touch)
                {
                    float tw = w - 80 - 28 - 90;
                    MenuKit.Label(row, title, UIKit.Pt(UIKit.TypeStyle.Subhead), MenuKit.Text, new Vector2(28, rowH - 40), new Vector2(tw, 52)).verticalOverflow = VerticalWrapMode.Truncate;
                    MenuKit.Label(row, state, UIKit.Pt(UIKit.TypeStyle.Caption2), MenuKit.Text2, new Vector2(28, 34), new Vector2(tw, 36)).verticalOverflow = VerticalWrapMode.Truncate;
                    if (on) MenuKit.Icon(row, Glyph.Check, 34, MenuKit.Accent, new Vector2(w - 80 - 48, rowH / 2));
                    continue;
                }
                MenuKit.Label(row, title, MenuKit.Body, MenuKit.Text, new Vector2(28, rowH / 2), new Vector2(340, 30));
                MenuKit.Label(row, state, MenuKit.Caption, MenuKit.Text2, new Vector2(380, rowH / 2), new Vector2(w - 80 - 380 - 70, 24));
                if (on) MenuKit.Icon(row, Glyph.Check, 24, MenuKit.Accent, new Vector2(w - 80 - 40, rowH / 2));
            }
            float contentH = book.parties.Count * (rowH + rowGap);
            MenuKit.FinishScroll(scroll, contentH, book.selected * (rowH + rowGap) - 300f);
        }

        void OpenAutoSheet()
        {
            if (renaming) { StopRename(true); Rebuild(); }
            CloseSheet();
            var p = Sel;
            // 터치 (2026-12-13): 창 940, 안내 글 30 (두 줄), 줄 122 (이름 42 · 설명 30), [오토 규칙 편집] 400 × 122
            bool touch = MobileUI.Active;
            float w = touch ? 940f : 760f, rowGap = 8f;
            float rowH = touch ? 122f : MenuKit.H(72), bh = touch ? 122f : MenuKit.H(MenuKit.ButtonH);
            float head = touch ? 206f : 150f; // 창 위 끝에서 첫 줄까지
            int rowsN = AutoPresetBook.SlotCount + 1;
            float h = head + rowsN * (rowH + rowGap) + 50 + bh + 30;
            var panel = MenuKit.Sheet(modalLayer, "오토 조작", new Vector2(w, h), CloseSheet, out sheet);
            const string note = "전투에서 AUTO를 켰을 때 카드를 내는 방식이에요. 파티마다 따로 저장돼요.";
            if (touch) MenuKit.Label(panel, note, UIKit.Pt(UIKit.TypeStyle.Caption2), MenuKit.Text2, new Vector2(40, h - 112), new Vector2(w - 80, 84), TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0, 1));
            else MenuKit.Label(panel, note, MenuKit.Caption, MenuKit.Text2, new Vector2(40, h - 122), new Vector2(w - 80, 24));
            for (int i = -1; i < AutoPresetBook.SlotCount; i++)
            {
                int slot = i;
                bool on = p.auto.active == slot;
                string name = slot < 0 ? "기본 오토" : p.auto.slots[slot].name;
                string info = slot < 0 ? "미리 짜여 있는 규칙" : p.auto.slots[slot].rules.Count == 0 ? "규칙 없음" : $"직접 짠 규칙 {p.auto.slots[slot].rules.Count}개";
                var row = MenuKit.Row(panel, "Auto" + i, 30, head + (i + 1) * (rowH + rowGap), new Vector2(w - 60, rowH), on,
                    () => { Sel.auto.active = slot; Save(); CloseSheet(); Rebuild(); }, "오토 줄", MenuKit.Surface2);
                if (touch)
                {
                    var nm = MenuKit.Fit(MenuKit.Label(row, $"<b>{MenuKit.Escape(name)}</b>", UIKit.Pt(UIKit.TypeStyle.Subhead), MenuKit.Text, new Vector2(28, rowH / 2), new Vector2(450, 54)));
                    nm.verticalOverflow = VerticalWrapMode.Truncate;
                    MenuKit.Label(row, info, UIKit.Pt(UIKit.TypeStyle.Caption2), MenuKit.Text2, new Vector2(500, rowH / 2), new Vector2(290, 36));
                    if (on) MenuKit.Icon(row, Glyph.Check, 34, MenuKit.Accent, new Vector2(w - 60 - 46, rowH / 2));
                    continue;
                }
                MenuKit.Fit(MenuKit.Label(row, $"<b>{MenuKit.Escape(name)}</b>", MenuKit.Body, MenuKit.Text, new Vector2(28, rowH / 2), new Vector2(300, 30)));
                MenuKit.Label(row, info, MenuKit.Caption, MenuKit.Text2, new Vector2(340, rowH / 2), new Vector2(280, 24));
                if (on) MenuKit.Icon(row, Glyph.Check, 24, MenuKit.Accent, new Vector2(w - 60 - 40, rowH / 2));
            }
            MenuKit.IconButton(panel, Glyph.WindKey, "오토 규칙 편집", MenuKit.Kind.Secondary, new Vector2(30, 30 + bh / 2), new Vector2(touch ? 400 : 300, bh), () => { CloseSheet(); OpenAutoEditor(); }, null,
                UIKit.FontSize(MenuKit.Body, UIKit.TypeStyle.Subhead));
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
                run.Map = JourneyMap.Generate(Random.Range(1, int.MaxValue));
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
            // 탭 줄이 있는 화면에서는 탭 줄 위에 뜸
            // 터치 (2026-12-13): 글자 36 (긴 알림은 30까지 줄고 두 줄까지), 띠 1320 × 92
            bool touch = MobileUI.Active;
            float baseY = (HasTabs(Current) ? TabBarH + 14f : 12f) + (touch ? 46f : 30f);
            var bg = MenuKit.ToastPlate(toastLayer, new Vector2(960, baseY + (slot % 3) * (touch ? 100 : 66)), touch ? new Vector2(1320, 92) : new Vector2(980, 58), out var line);
            var t = UIKit.Label("Text", bg.transform, msg, UIKit.FontSize(MenuKit.Body, UIKit.TypeStyle.Footnote), color, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(t.rectTransform, 10);
            MenuKit.Fit(t);
            var fill = bg.color; var lc = line.color;
            for (float e = 0; e < 2.2f; e += Time.unscaledDeltaTime)
            {
                float a = 1f - Mathf.Clamp01((e - 1.6f) / 0.6f);
                t.color = new Color(color.r, color.g, color.b, a);
                bg.color = new Color(fill.r, fill.g, fill.b, fill.a * a);
                line.color = new Color(lc.r, lc.g, lc.b, lc.a * a);
                yield return null;
            }
            activeToasts--;
            Destroy(bg.gameObject);
        }
    }
}
