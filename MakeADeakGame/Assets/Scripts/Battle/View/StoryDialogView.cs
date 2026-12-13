using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TS = SteamPunkCard.Battle.View.UIKit.TypeStyle;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 스토리 모드의 대화 장면 (2026-12-02). 대사를 한 줄씩 보여 주고 끝나면 onDone.
    ///   화면 아무 곳 클릭 · Space · Enter  글자가 나오는 중이면 한 번에 다 보여 주고, 다 나왔으면 다음 줄
    ///   [건너뛰기] · Esc                   남은 대사를 넘기고 바로 끝
    /// 말하는 사람: 전투원이면 소개 원화(profile)가 있으면 크게, 없으면 동그란 얼굴. 분대 4명은 왼쪽, 그 밖의 인물은 오른쪽.
    /// 전투원이 아닌 이름("???" 등)은 이름만, Who가 null이면 해설 (가운데 정렬 · 기울임)
    /// </summary>
    public class StoryDialogView : MonoBehaviour
    {
        const float CharsPerSecond = 48f;

        string header;
        StoryLine[] lines;
        Action onDone;
        int index = -1;
        float shown;          // 지금 줄에서 보여 준 글자 수
        bool finished;

        RectTransform stage, artLayer;
        GameObject art;
        Text nameText, bodyText, hintText, countText;
        Image nameBar;

        public static StoryDialogView Open(string header, StoryLine[] lines, Action onDone)
        {
            var view = new GameObject("StoryDialog").AddComponent<StoryDialogView>();
            view.header = header;
            view.lines = lines ?? new StoryLine[0];
            view.onDone = onDone;
            return view;
        }

        void Start()
        {
            BattleView.EnsureEventSystem();
            stage = MenuKit.BuildCanvas(transform, "StoryDialogCanvas", null); // 대화 화면은 바탕 그림 없이 (장마다 장소가 달라서, 2026-12-04)

            // 화면 어디를 눌러도 다음 줄 (맨 아래에 깔아서 [건너뛰기] 버튼이 먼저 받게)
            var click = UIKit.Img("ClickArea", stage, null, new Color(0, 0, 0, 0));
            UIKit.Stretch(click.rectTransform); MobileUI.Bleed(click); // 넓은 화면: 양옆을 눌러도 다음 줄
            click.raycastTarget = true;
            var cb = click.gameObject.AddComponent<Button>();
            cb.transition = Selectable.Transition.None;
            cb.navigation = new Navigation { mode = Navigation.Mode.None };
            cb.onClick.AddListener(Advance);

            artLayer = MenuKit.Layer("Art", stage);

            // 2026-12-13 HIG 글자 크기: 터치는 대사 44 (16pt) · 이름 42 · 머리글 42 · 안내 30 (컴퓨터 28 · 30 · 24 · 16). 대사 칸을 100 높여 네 줄까지 들어가게 함.
            // 대사 · 이름은 터치에서 34를 넘어도 고딕 그대로 (TouchType.Sans)
            bool touch = MobileUI.Active;
            int capF = UIKit.FontSize(MenuKit.Caption, TS.Caption2);
            TouchType.Sans(MenuKit.Label(stage, header ?? "", UIKit.FontSize(MenuKit.Headline, TS.Subhead), MenuKit.Text2, new Vector2(MobileUI.EdgeL, MenuKit.NavY), new Vector2(1200, touch ? 56 : 40), TextAnchor.MiddleLeft, FontStyle.Bold));
            MenuKit.IconButton(stage, Glyph.Flag, "건너뛰기 (Esc)", MenuKit.Kind.Secondary, new Vector2(MobileUI.EdgeR, MenuKit.NavY), new Vector2(touch ? 300 : 260, MenuKit.BarH), Finish, new Vector2(1, 0.5f), UIKit.FontSize(MenuKit.Body, TS.Footnote), "건너뛰기");

            // 대사 칸
            // 2026-12-13 반응형: 터치는 화면 양 끝까지
            float bx = touch ? MobileUI.EdgeL : 160f, by = touch ? 36f : 60f, bw = touch ? MobileUI.EdgeR - bx : 1600f;
            float bh = touch ? 400f : 280f, nameY = bh - (touch ? 58f : 52f), bodyTop = touch ? 98f : 92f, footY = touch ? 38f : 34f;
            // 바탕색 칸을 한 겹 깔아서 뒤의 인물 그림이 비치지 않게 (둥근 칸 그림 자체가 조금 비침)
            var under = MenuKit.Panel(stage, new Vector2(bx, by), new Vector2(bw, bh), MenuKit.Bg, "대사 칸");
            SteamKit.LineColor(under, new Color(0, 0, 0, 0)); // 밑판은 바탕만 (선은 위 칸 하나)
            var box = MenuKit.Panel(stage, new Vector2(bx, by), new Vector2(bw, bh), MenuKit.Surface, "대사 칸");
            nameBar = UIKit.Img("NameBar", box, null, MenuKit.Accent);
            UIKit.Place(nameBar.rectTransform, new Vector2(40, nameY), new Vector2(8, touch ? 50 : 40), new Vector2(0, 0.5f));
            nameText = TouchType.Sans(MenuKit.Label(box, "", UIKit.FontSize(30, TS.Subhead), MenuKit.Text, new Vector2(64, nameY), new Vector2(900, touch ? 56 : 44), TextAnchor.MiddleLeft, FontStyle.Bold));
            bodyText = TouchType.Sans(MenuKit.Label(box, "", UIKit.FontSize(28, bw >= 2200f ? TS.Title3 : TS.Body), MenuKit.Text, new Vector2(64, bh - bodyTop), new Vector2(bw - 128, bh - bodyTop - (touch ? 62 : 48)), TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0, 1)));
            bodyText.lineSpacing = touch ? 1.15f : 1.25f; // 터치: 글자가 커서 줄 간격을 조금 좁혀 네 줄 (240)
            hintText = MenuKit.Label(box, "", capF, MenuKit.Text3, new Vector2(bw - 40, footY), new Vector2(500, touch ? 38 : 24), TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            countText = MenuKit.Label(box, "", capF, MenuKit.Text3, new Vector2(40, footY), new Vector2(300, touch ? 38 : 24));

            Next();
        }

        void Update()
        {
            if (finished) return;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame) { Finish(); return; }
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) { Advance(); return; }
            }
            if (index < 0 || index >= lines.Length) return;
            string full = lines[index].Text ?? "";
            if (shown >= full.Length) return;
            shown = Mathf.Min(full.Length, shown + CharsPerSecond * Time.unscaledDeltaTime);
            bodyText.text = full.Substring(0, Mathf.FloorToInt(shown));
            if (shown >= full.Length) ShowHint(true);
        }

        void ShowHint(bool done) => hintText.text = done ? (index >= lines.Length - 1 ? MobileUI.Pick("클릭 · Space  ▶ 끝", "화면을 눌러서  ▶ 끝") : MobileUI.Pick("클릭 · Space  ▼", "화면을 눌러서  ▼")) : "";

        /// <summary>글자가 나오는 중이면 다 보여 주고, 다 나왔으면 다음 줄</summary>
        public void Advance()
        {
            if (finished) return;
            if (index >= 0 && index < lines.Length)
            {
                string full = lines[index].Text ?? "";
                if (shown < full.Length)
                {
                    shown = full.Length;
                    bodyText.text = full;
                    ShowHint(true);
                    return;
                }
            }
            Next();
        }

        void Next()
        {
            index++;
            if (index >= lines.Length) { Finish(); return; }
            var line = lines[index];
            var ch = line.Who != null ? CardLibrary.Character(line.Who) : null;
            bool narration = string.IsNullOrEmpty(line.Who);
            shown = 0f;
            bodyText.text = "";
            bodyText.alignment = narration ? TextAnchor.UpperCenter : TextAnchor.UpperLeft;
            bodyText.fontStyle = narration ? FontStyle.Italic : FontStyle.Normal;
            bodyText.color = narration ? MenuKit.Text2 : MenuKit.Text;
            nameText.text = narration ? "" : ch != null ? ch.Name : MenuKit.Escape(line.Who);
            var tint = ch != null ? UIKit.Hex(ch.Rgb) : MenuKit.Text2;
            nameText.color = ch != null ? Color.Lerp(tint, Color.white, 0.35f) : MenuKit.Text;
            nameBar.color = tint;
            nameBar.enabled = !narration;
            countText.text = $"{index + 1} / {lines.Length}";
            ShowHint(false);
            ShowArt(ch, narration);
        }

        /// <summary>말하는 사람이 서는 자리. 터치는 화면 폭의 1/4쯤 안쪽</summary>
        static float SpeakerX(bool left)
        {
            if (!MobileUI.Active) return left ? 420f : 1500f;
            float w = MobileUI.EdgeR - MobileUI.EdgeL;
            return left ? MobileUI.EdgeL + w * 0.24f : MobileUI.EdgeR - w * 0.24f;
        }

        /// <summary>말하는 사람 그림. 분대 4명(기본덱)은 왼쪽, 그 밖의 전투원은 오른쪽. 해설 · 전투원이 아닌 이름은 그림 없음</summary>
        void ShowArt(CharacterDef ch, bool narration)
        {
            if (art != null) { art.SetActive(false); Destroy(art); } // Destroy는 프레임 끝에 일어나니 먼저 꺼 둠 (앞 사람 그림이 겹쳐 보이지 않게)
            art = null;
            if (ch == null || narration) return;
            bool left = Array.IndexOf(CardLibrary.DefaultPartyIds, ch.Id) >= 0;
            var holder = UIKit.Rect("Speaker", artLayer);
            art = holder.gameObject;
            var profile = CharacterArt.Profile(ch.Id);
            if (profile != null)
            {
                // 소개 원화: 대사 칸 뒤에서 위로 올라오게 (아래쪽은 대사 칸에 가려짐)
                UIKit.Place(holder, new Vector2(SpeakerX(left), 160), new Vector2(680, 820), new Vector2(0.5f, 0f));
                var img = UIKit.Img("Profile", holder, profile, Color.white);
                img.preserveAspect = true;
                UIKit.Stretch(img.rectTransform);
            }
            else
            {
                UIKit.Place(holder, new Vector2(SpeakerX(left), MobileUI.Pick(560f, 680f)), new Vector2(320, 320)); // 터치: 대사 칸이 높아진 만큼 위로
                var face = CharacterArt.Portrait(holder, ch, 270);
                face.anchorMin = face.anchorMax = face.pivot = new Vector2(0.5f, 0.5f);
                face.anchoredPosition = Vector2.zero;
                SteamKit.PortraitRing(face, ch.Id); // 그 캐릭터의 고리
            }
        }

        /// <summary>남은 대사를 넘기고 끝냄</summary>
        public void Finish()
        {
            if (finished) return;
            finished = true;
            var done = onDone;
            onDone = null;
            Destroy(gameObject);
            done?.Invoke();
        }
    }

    /// <summary>
    /// 스토리 모드의 흐름 (2026-12-02): [장 시작] 전투 앞 대화 → 전투 → (승리) 전투 뒤 대화 → 스토리 화면.
    /// 전투는 BattleView가 그대로 맡고, 결과 화면의 버튼이 여기로 돌아옴
    /// </summary>
    public static class StoryFlow
    {
        static string Header(int chapter)
        {
            var c = Story.Chapters[chapter];
            return $"스토리 · {c.Label}  {c.Title}";
        }

        /// <summary>장을 처음부터: 전투 앞 대화 → 전투. ownSaves가 null이거나 비어 있으면 렌탈덱</summary>
        public static void Begin(int chapter, IList<CharSave> ownSaves)
        {
            StoryDialogView.Open(Header(chapter), Story.Chapters[chapter].Intro, () => BattleView.StartRun(Story.CreateRun(chapter, ownSaves)));
        }

        /// <summary>졌을 때 다시 도전: 대화 없이 같은 덱으로 바로 전투</summary>
        public static void Retry(StoryRun story)
        {
            BattleView.StartRun(Story.CreateRun(story.Chapter, story.Rental ? null : story.Saves));
        }

        /// <summary>이긴 뒤: 전투 뒤 대화 → 스토리 화면</summary>
        public static void Finish(StoryRun story)
        {
            StoryDialogView.Open(Header(story.Chapter), Story.Chapters[story.Chapter].Outro, ToMenu);
        }

        public static void ToMenu() => MainMenuView.Open(BattleBootstrap.IsPrototypeScene, MainMenuView.Page.Story);
    }
}
