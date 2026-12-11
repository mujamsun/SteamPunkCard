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
                var color = on ? MenuKit.Accent : MenuKit.Text2;
                // 아이콘은 위, 글자는 아래 (겹치지 않게 칸을 나눔)
                MenuKit.Icon(img.transform, tab.icon, 42, color, new Vector2(tw / 2, 64));
                MenuKit.Label(img.transform, tab.label, 18, color, new Vector2(tw / 2, 24), new Vector2(tw - 16, 26), TextAnchor.MiddleCenter, on ? FontStyle.Bold : FontStyle.Normal, new Vector2(0.5f, 0.5f));
                if (tab.badge != 0) // 알림 점: 적색 = 해금할 수 있음, 황동 = 여기부터
                {
                    var dot = UIKit.Img("Badge", img.transform, UIKit.Circle, tab.badge == 2 ? SteamKit.Signal : SteamKit.BrassHi);
                    UIKit.Place(dot.rectTransform, new Vector2(tw / 2 + 34, 84), new Vector2(14, 14));
                }
            }
        }

        // ───────────────────────────── 로비 (설계안 01) ─────────────────────────────
        void BuildHub(RectTransform root)
        {
            var w = Wide(root, "Hub");
            float L = EdgeL, R = EdgeR, bot = Bot;
            var p = Sel;
            var leader = p.IsEmpty ? null : CardLibrary.Character(p.leader);
            var hubLocked = LockedMemberNames(p); // 예전에 저장한 파티에 잠긴 전투원이 있으면 출발할 수 없음 (2026-12-01)
            bool ready = p.IsComplete && hubLocked.Count == 0;
            bool canUnlock = !prototype && SoulUnlock.LockedIds(soulBook).Count > 0 && SoulUnlock.Shortage(soulBook) == 0;

            // ── 위: 얇은 정보 띠 (제목 · 전신 · 영혼석 · 화면 모드 · 설정) ──
            float barH = MenuKit.BarH;
            MenuKit.Label(w, "SteamPunkCard", MenuKit.Title, MenuKit.Text, new Vector2(L, MenuKit.NavY), new Vector2(330, 50), TextAnchor.MiddleLeft, FontStyle.Bold);
            float x = R;
            MenuKit.IconButton(w, Glyph.Cog, null, MenuKit.Kind.Secondary, new Vector2(x, MenuKit.NavY), new Vector2(barH + 12, barH), OpenSettings, new Vector2(1, 0.5f)).name = "SettingsButton";
            x -= barH + 12 + 12;
            // 컴퓨터 ⇄ 모바일 화면 (2026-12-07 사용자 요청): 누르면 저장하고 이 화면부터 바로 바뀜. 설정의 [화면 모드]와 같은 값
            bool mobile = MobileUI.Active;
            MenuKit.IconButton(w, mobile ? MenuKit.IconMonitor : MenuKit.IconPhone, mobile ? "컴퓨터 화면으로" : "모바일 화면으로", MenuKit.Kind.Secondary,
                new Vector2(x, MenuKit.NavY), new Vector2(300, barH), () =>
                {
                    MobileUI.SetActive(!mobile);
                    Rebuild();
                }, new Vector2(1, 0.5f));
            MenuKit.Label(w, mobile ? "지금: 모바일 화면 (큰 버튼 · 터치)" : "지금: 컴퓨터 화면 (마우스 · 키보드)", MenuKit.Caption, MenuKit.Text2,
                new Vector2(R, MenuKit.NavY - barH / 2 - 16), new Vector2(420, 22), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            x -= 300 + 18;
            // 영혼석
            MenuKit.Label(w, $"<b>{soulBook.soulStones}</b>", MenuKit.Headline, MenuKit.Text, new Vector2(x, MenuKit.NavY), new Vector2(64, 34), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            MenuKit.Icon(w, MenuKit.IconGem, 30, UIKit.Hex(0xB48CE0), new Vector2(x - 64 - 20, MenuKit.NavY));
            x -= 64 + 40 + 18;
            // 전신 띠: 지금 알릴 것 한 줄. 누르면 그 화면으로
            float sx = L + 340, sw = x - sx;
            string wire; System.Action wireGo;
            if (hubLocked.Count > 0) { wire = $"<color={MenuKit.WarnHex}>잠긴 전투원: {string.Join(" · ", hubLocked)} · 해금하거나 파티에서 빼 주세요</color>"; wireGo = () => GoTab(Page.Party); }
            else if (!p.IsComplete) { wire = $"<color={MenuKit.WarnHex}>파티원 {p.members.Count}/{PartyBook.PartySize}명 · 파티 편성에서 채워 주세요</color>"; wireGo = () => GoTab(Page.Party); }
            else if (!Tutorials.IsDone(Tutorials.Basics)) { wire = $"<color={MenuKit.AccentHex}>처음이라면 튜토리얼부터!</color> 직접 해 보며 배워요"; wireGo = () => GoTab(Page.Tutorials); }
            else if (canUnlock) { wire = $"<color={MenuKit.AccentHex}>전투원을 해금할 수 있어요!</color> 영혼석 {soulBook.soulStones}개 · 해금 {SoulUnlock.NextCost(soulBook)}개"; wireGo = () => GoTab(Page.Characters); }
            else { wire = prototype ? $"<color={MenuKit.WarnHex}>전투 프로토타입</color>" : "여정 준비"; wireGo = null; }
            if (sw > 240f)
            {
                var strip = MenuKit.Plate(w, "Wire", new Vector2(sx, MenuKit.NavY), new Vector2(sw, 52), "전신 띠", new Color(MenuKit.Bg.r, MenuKit.Bg.g, MenuKit.Bg.b, 0.78f), MenuKit.LineDim, new Vector2(0, 0.5f));
                MenuKit.Clickable(strip, wireGo);
                MenuKit.Label(strip.transform, "전신", MenuKit.Caption, SteamKit.Brass, new Vector2(20, 26), new Vector2(50, 24), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Fit(MenuKit.Label(strip.transform, wire, 18, MenuKit.Text2, new Vector2(76, 26), new Vector2(sw - 96, 30)));
            }

            // ── 오른쪽: 선택한 파티 · 진행 칸 · 대표 버튼 (엄지 자리) ──
            const float cw = 700f;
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
                float bh = MenuKit.H(64), ny = bot + bh + 24;
                var fade = UIKit.Img("NameFade", w, UIKit.FadeUp, new Color(MenuKit.Bg.r, MenuKit.Bg.g, MenuKit.Bg.b, 0.88f));
                UIKit.Place(fade.rectTransform, new Vector2(L - 60, bot - 16), new Vector2(Mathf.Min(hw, 760) + 60, bh + 250), Vector2.zero);
                MenuKit.Icon(w, Glyph.Star, 20, MenuKit.Accent, new Vector2(L + 12, ny + 128));
                MenuKit.Label(w, "리더", MenuKit.Caption, MenuKit.Accent, new Vector2(L + 30, ny + 128), new Vector2(200, 24), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Fit(MenuKit.Label(w, leader.Name, 56, MenuKit.Text, new Vector2(L, ny + 80), new Vector2(Mathf.Min(hw, 620), 70), TextAnchor.MiddleLeft, FontStyle.Bold), 34);
                string role = leader.Title.Split('·')[0].Trim() + (leader.LeaderCard != null ? $" · 리더 스킬 {leader.LeaderCard.Name}" : "");
                MenuKit.Fit(MenuKit.Label(w, role, MenuKit.Body, MenuKit.Text2, new Vector2(L + 2, ny + 24), new Vector2(Mathf.Min(hw, 620), 30)));
                // 전투 진입: 파티원을 한 명씩 넘겨 보며 시작 카드 · 저장 파티 · 오토 조작을 고르는 화면
                MenuKit.IconButton(w, Glyph.Swords, "전투 진입", MenuKit.Kind.Secondary, new Vector2(L, bot), new Vector2(280, bh), () => Go(Page.Entry), Vector2.zero);
            }
            else
            {
                MenuKit.Label(w, "이 파티에는 아직 파티원이 없어요", MenuKit.Headline, MenuKit.Text2, new Vector2(L + hw / 2, 580), new Vector2(Mathf.Min(hw, 800), 40), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                MenuKit.IconButton(w, Glyph.Group, "파티 편성", MenuKit.Kind.Secondary, new Vector2(L + hw / 2, 490), new Vector2(320, MenuKit.H(72)), () => GoTab(Page.Party), new Vector2(0.5f, 0.5f), 24);
            }

            // 선택한 파티 (누르면 파티 편성)
            const float ph = 250f;
            float py = 920f - ph;
            var party = MenuKit.Tile(w, new Vector2(cx, py), new Vector2(cw, ph), new Color(MenuKit.Surface.r, MenuKit.Surface.g, MenuKit.Surface.b, 0.94f), () => GoTab(Page.Party), false, "로비 파티");
            MenuKit.Label(party, "선택한 파티", MenuKit.Caption, MenuKit.Text3, new Vector2(28, ph - 36), new Vector2(300, 24));
            MenuKit.Label(party, "바꾸기", MenuKit.Caption, MenuKit.Accent, new Vector2(cw - 52, ph - 36), new Vector2(120, 24), TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(1, 0.5f));
            MenuKit.Icon(party, Glyph.Back, 18, MenuKit.Accent, new Vector2(cw - 34, ph - 36)).rectTransform.localScale = new Vector3(-1, 1, 1);
            MenuKit.Fit(MenuKit.Label(party, MenuKit.Escape(p.name), MenuKit.Title, MenuKit.Text, new Vector2(28, ph - 84), new Vector2(cw - 56, 50), TextAnchor.MiddleLeft, FontStyle.Bold), 22);
            for (int i = 0; i < PartyBook.PartySize; i++)
            {
                var center = new Vector2(28 + 54 + i * 122, 78);
                if (i < p.members.Count)
                {
                    var ch = CardLibrary.Character(p.members[i]);
                    bool isLeader = ch.Id == p.leader;
                    var face = MenuKit.Face(party, ch, 84, center, isLeader ? MenuKit.Accent : SteamKit.Brass);
                    if (CharLocked(ch.Id)) { DimPortrait(face); MenuKit.Icon(party, Glyph.Lock, 30, MenuKit.Text, center); }
                    if (isLeader) LeaderStar(party, center + new Vector2(38, 38), 30);
                }
                else
                {
                    var empty = UIKit.Img("Empty", party, UIKit.Ring, new Color(SteamKit.Ink3.r, SteamKit.Ink3.g, SteamKit.Ink3.b, 0.35f));
                    UIKit.Place(empty.rectTransform, center, new Vector2(96, 96));
                }
            }
            string autoName = p.auto.active < 0 ? "기본 오토" : p.auto.slots[p.auto.active].name;
            MenuKit.Label(party, p.IsEmpty ? "덱이 비어 있어요" : $"<b>{(prototype ? "덱" : "시작 덱")} {DeckSize(p)}장</b>", MenuKit.Body, MenuKit.Text, new Vector2(cw - 28, 96), new Vector2(170, 28), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            MenuKit.Fit(MenuKit.Label(party, MenuKit.Escape(autoName), MenuKit.Caption, MenuKit.Text3, new Vector2(cw - 28, 64), new Vector2(170, 24), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f)));

            // 진행 칸 2 × 2: 스토리 · 세이브 도전 / 튜토리얼 · 세이브 데이터 (같은 종류의 칸이라 같은 테두리)
            const float tg = 16f, th2 = 130f;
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
            const float goH = 136f;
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
            MenuKit.Label(b.transform, title, 40, MenuKit.OnAccent, new Vector2(pad, size.y / 2 + (two ? 16 : 0)), new Vector2(size.x - pad * 2 - 60, 52), TextAnchor.MiddleLeft, FontStyle.Bold);
            if (two) MenuKit.Fit(MenuKit.Label(b.transform, sub, 18, MenuKit.OnAccent, new Vector2(pad + 2, size.y / 2 - 30), new Vector2(size.x - pad * 2 - 60, 26)));
            MenuKit.Icon(b.transform, Glyph.Play, 44, MenuKit.OnAccent, new Vector2(size.x - pad - 16, size.y / 2));
            return b;
        }

        // ───────────────────────────── 튜토리얼 목록 (2026-11-29) ─────────────────────────────
        void BuildTutorials(RectTransform root)
        {
            MenuKit.NavBar(root, "튜토리얼", Back);
            // 2026-12-08: 전투원별 체험은 전투원 보기의 [상호작용] 탭에서 (그림을 보고 바로 체험)
            MenuKit.IconButton(root, MenuKit.IconBust, "전투원별 체험", MenuKit.Kind.Secondary, new Vector2(1860, MenuKit.NavY), new Vector2(300, MenuKit.BarH),
                () => { codexTab = GuideTab; codexGuideCard = null; GoTab(Page.Characters); }, new Vector2(1, 0.5f));
            float bot = Bot;
            MenuKit.Label(root, "기본 덱 파티(카스틸★ · 콜스틴 · 마리엔 · 로제타)로 직접 조작하며 배워요. 튜토리얼은 세이브 데이터 · 저장 파티에 영향을 주지 않아요.",
                MenuKit.Body, MenuKit.Text2, new Vector2(MenuKit.Margin, 928), new Vector2(1800, 30));
            const float tw = 880f, gap = 40f;
            float th = (900f - bot - gap) / 2f;
            float bh = MenuKit.H(64);
            for (int i = 0; i < Tutorials.All.Length; i++)
            {
                string id = Tutorials.All[i];
                var pos = new Vector2(MenuKit.Margin + (i % 2) * (tw + gap), bot + (1 - i / 2) * (th + gap));
                bool done = Tutorials.IsDone(id);
                var tile = MenuKit.Tile(root, pos, new Vector2(tw, th), MenuKit.Surface, () => StartTutorial(id), false, "튜토리얼 칸");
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

            // 구석: 저장 파티 선택 · 오토 조작 선택
            string autoName = p.auto.active < 0 ? "기본 오토" : p.auto.slots[p.auto.active].name;
            CornerButton(root, "저장 파티", p.name, new Vector2(1860, MenuKit.NavY), 430, OpenPartySheet);
            CornerButton(root, "오토 조작", autoName, new Vector2(1418, MenuKit.NavY), 380, OpenAutoSheet);

            if (p.IsEmpty)
            {
                MenuKit.Label(root, "이 파티에는 아직 파티원이 없어요", MenuKit.Headline, MenuKit.Text2, new Vector2(960, 580), new Vector2(1000, 40), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                MenuKit.IconButton(root, Glyph.Group, "파티 편성", MenuKit.Kind.Primary, new Vector2(960, 480), new Vector2(360, MenuKit.H(80)), () => GoTab(Page.Party), new Vector2(0.5f, 0.5f), 26);
                return;
            }

            entryMember = Mathf.Clamp(entryMember, 0, p.members.Count - 1);
            var ch = CardLibrary.Character(p.members[entryMember]);
            bool isLeader = ch.Id == p.leader;
            const float cx = 560f;

            // 전투원 1명
            var rgb = UIKit.Hex(ch.Rgb);
            var glow = UIKit.Img("Glow", root, UIKit.Glow, new Color(rgb.r, rgb.g, rgb.b, 0.22f));
            UIKit.Place(glow.rectTransform, new Vector2(cx, 600), new Vector2(760, 640));
            var profile = CharacterArt.Profile(ch.Id);
            if (profile != null)
            {
                const float artH = 520f;
                var pic = UIKit.Img("Profile", root, profile, Color.white);
                pic.preserveAspect = true;
                UIKit.Place(pic.rectTransform, new Vector2(cx, 610), new Vector2(artH * profile.rect.width / profile.rect.height, artH));
            }
            else MenuKit.Face(root, ch, 300, new Vector2(cx, 620), isLeader ? MenuKit.Accent : SteamKit.Brass);

            string hex = ColorUtility.ToHtmlStringRGB(Color.Lerp(rgb, Color.white, 0.25f));
            MenuKit.Label(root, $"<color=#{hex}>{ch.Name}</color>" + (isLeader ? $"  <size={MenuKit.Body}><color={MenuKit.AccentHex}>★ 리더</color></size>" : ""),
                MenuKit.Title, MenuKit.Text, new Vector2(cx, 304), new Vector2(700, 46), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
            MenuKit.Label(root, $"{ch.Title} · 체력 {ch.MaxHp}", MenuKit.Caption, MenuKit.Text2, new Vector2(cx, 266), new Vector2(700, 24), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));

            // 파티원 넘기기: 좌우 화살표 + 아래 얼굴 줄 (지금 보는 전투원은 밝은 황동 고리)
            if (p.members.Count > 1)
            {
                MenuKit.IconButton(root, Glyph.Back, null, MenuKit.Kind.Plain, new Vector2(180, 610), new Vector2(MenuKit.H(84), 160), () => StepMember(-1), new Vector2(0.5f, 0.5f));
                MenuKit.IconButton(root, Glyph.Back, null, MenuKit.Kind.Plain, new Vector2(940, 610), new Vector2(MenuKit.H(84), 160), () => StepMember(1), new Vector2(0.5f, 0.5f), MenuKit.Body, null, true);
            }
            for (int i = 0; i < p.members.Count; i++)
            {
                int idx = i;
                var m = CardLibrary.Character(p.members[i]);
                bool on = i == entryMember;
                var pos = new Vector2(cx + (i - (p.members.Count - 1) / 2f) * 124, 162);
                var dot = UIKit.Img("Member" + i, root, UIKit.Circle, on ? new Color(MenuKit.Accent.r, MenuKit.Accent.g, MenuKit.Accent.b, 0.16f) : new Color(0, 0, 0, 0));
                UIKit.Place(dot.rectTransform, pos, new Vector2(112, 112));
                MenuKit.Clickable(dot, () => { entryMember = idx; Rebuild(); });
                dot.GetComponent<Button>().transition = Selectable.Transition.None;
                MenuKit.Face(dot.transform, m, 76, new Vector2(56, 56), on ? MenuKit.Accent : SteamKit.BrassDark);
                if (m.Id == p.leader) LeaderStar(dot.transform, new Vector2(56 + 36, 56 + 36), 28);
            }

            // 시작 카드: 설명 없이 카드만. 누르면 시작 카드 화면으로
            const float kx = 1330f;
            if (prototype) BuildEntryDeck(root, ch, isLeader, kx);
            else
            {
                MenuKit.Label(root, "시작 카드", MenuKit.Headline, MenuKit.Text, new Vector2(kx, 858), new Vector2(500, 34), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));
                var pick = ch.Card(p.PickOf(ch.Id) ?? "");
                if (pick != null)
                {
                    string id = ch.Id;
                    MenuKit.CardTile(root, pick, new Vector2(kx, 620), 1.75f, false, () => OpenCardSwap(id));
                    MenuKit.Label(root, "눌러서 교체", MenuKit.Caption, MenuKit.Text2, new Vector2(kx, 386), new Vector2(500, 24), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
                }
                else // 고를 수 있는 시작 카드가 없는 전투원 (이소카가 리더일 때: 기본 카드와 리더 스킬뿐)
                    MenuKit.Label(root, "이 전투원은 기본 카드만 들고 가요", MenuKit.Body, MenuKit.Text3, new Vector2(kx, 620), new Vector2(500, 30), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
            }

            // 이 화면의 대표 동작 (오른쪽 아래)
            var lockedNames = LockedMemberNames(p); // 잠긴 전투원이 든 파티로는 출발할 수 없음 (2026-12-01)
            bool ready = p.IsComplete && lockedNames.Count == 0;
            float sh = MenuKit.H(88);
            var start = MenuKit.IconButton(root, Glyph.Play, prototype ? "전투 시작" : "여정 시작", MenuKit.Kind.Primary, new Vector2(1860, 60 + sh / 2), new Vector2(420, sh), StartJourney, new Vector2(1, 0.5f), 28);
            MenuKit.SetEnabled(start, ready);
            MenuKit.Fit(MenuKit.Label(root, ready ? $"리더 {CardLibrary.Character(p.leader)?.Name} · {(prototype ? "덱" : "시작 덱")} {DeckSize(p)}장"
                    : lockedNames.Count > 0 ? $"<color={MenuKit.WarnHex}>잠긴 전투원: {string.Join(" · ", lockedNames)} · 해금하거나 파티에서 빼 주세요</color>"
                    : $"<color={MenuKit.WarnHex}>파티원 {PartyBook.PartySize}명을 채워야 출발할 수 있어요 (지금 {p.members.Count}명)</color>",
                MenuKit.Body, MenuKit.Text2, new Vector2(1410, 60 + sh / 2), new Vector2(560, 30), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f)));
        }

        /// <summary>프로토타입은 시작 카드를 고르지 않음: 그 전투원이 들고 가는 카드를 설명 없이 늘어놓고, 누르면 전투원 보기의 그 카드로</summary>
        void BuildEntryDeck(RectTransform root, CharacterDef ch, bool isLeader, float kx)
        {
            var cards = ch.Cards.Where(d => !(isLeader && d.IsLeaderCard)).ToList();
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
            MenuKit.Label(b.transform, what, MenuKit.Caption, MenuKit.Text2, new Vector2(pad, h / 2), new Vector2(86, 24));
            MenuKit.Fit(MenuKit.Label(b.transform, $"<b>{MenuKit.Escape(value)}</b>", MobileUI.Pick(MenuKit.Body, 24), MenuKit.Text, new Vector2(pad + 92, h / 2), new Vector2(width - pad * 2 - 92 - 34, 34)));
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
            const float w = 980f, h = 900f, rowGap = 6f;
            float rowH = MenuKit.H(72);
            var panel = MenuKit.Sheet(modalLayer, "저장 파티", new Vector2(w, h), CloseSheet, out sheet);
            var scroll = MenuKit.Scroll("Parties", panel, new Vector2(30, 30), new Vector2(w - 60, h - 136), out var body);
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
                MenuKit.Label(row, $"<color={MenuKit.Text2Hex}>{i + 1}</color>   <b>{MenuKit.Escape(party.name)}</b>", MenuKit.Body, MenuKit.Text, new Vector2(28, rowH / 2), new Vector2(340, 30));
                string state = party.IsEmpty ? $"<color={MenuKit.Text3Hex}>비어 있음</color>"
                    : string.Join("  ", party.members.Select(id => CardView.OwnerName(id) + (id == party.leader ? "★" : ""))) +
                      (party.IsComplete ? "" : $"   <color={MenuKit.WarnHex}>{party.members.Count}/{PartyBook.PartySize}명</color>") +
                      (party.members.Any(CharLocked) ? $"   <color={MenuKit.WarnHex}>잠김</color>" : "");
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
            const float w = 760f, rowGap = 8f;
            float rowH = MenuKit.H(72), bh = MenuKit.H(MenuKit.ButtonH);
            int rowsN = AutoPresetBook.SlotCount + 1;
            float h = 150 + rowsN * (rowH + rowGap) + 50 + bh + 30;
            var panel = MenuKit.Sheet(modalLayer, "오토 조작", new Vector2(w, h), CloseSheet, out sheet);
            MenuKit.Label(panel, "전투에서 AUTO를 켰을 때 카드를 내는 방식이에요. 파티마다 따로 저장돼요.", MenuKit.Caption, MenuKit.Text2, new Vector2(40, h - 122), new Vector2(w - 80, 24));
            for (int i = -1; i < AutoPresetBook.SlotCount; i++)
            {
                int slot = i;
                bool on = p.auto.active == slot;
                string name = slot < 0 ? "기본 오토" : p.auto.slots[slot].name;
                string info = slot < 0 ? "미리 짜여 있는 규칙" : p.auto.slots[slot].rules.Count == 0 ? "규칙 없음" : $"직접 짠 규칙 {p.auto.slots[slot].rules.Count}개";
                var row = MenuKit.Row(panel, "Auto" + i, 30, 150 + (i + 1) * (rowH + rowGap), new Vector2(w - 60, rowH), on,
                    () => { Sel.auto.active = slot; Save(); CloseSheet(); Rebuild(); }, "오토 줄", MenuKit.Surface2);
                MenuKit.Fit(MenuKit.Label(row, $"<b>{MenuKit.Escape(name)}</b>", MenuKit.Body, MenuKit.Text, new Vector2(28, rowH / 2), new Vector2(300, 30)));
                MenuKit.Label(row, info, MenuKit.Caption, MenuKit.Text2, new Vector2(340, rowH / 2), new Vector2(280, 24));
                if (on) MenuKit.Icon(row, Glyph.Check, 24, MenuKit.Accent, new Vector2(w - 60 - 40, rowH / 2));
            }
            MenuKit.IconButton(panel, Glyph.WindKey, "오토 규칙 편집", MenuKit.Kind.Secondary, new Vector2(30, 30 + bh / 2), new Vector2(300, bh), () => { CloseSheet(); OpenAutoEditor(); });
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
            float baseY = (HasTabs(Current) ? TabBarH + 14f : 12f) + 30f;
            var bg = MenuKit.ToastPlate(toastLayer, new Vector2(960, baseY + (slot % 3) * 66), new Vector2(980, 58), out var line);
            var t = UIKit.Label("Text", bg.transform, msg, MenuKit.Body, color, TextAnchor.MiddleCenter, FontStyle.Bold);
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
