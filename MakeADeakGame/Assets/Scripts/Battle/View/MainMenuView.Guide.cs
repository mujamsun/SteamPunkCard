using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using TS = SteamPunkCard.Battle.View.UIKit.TypeStyle;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 전투원 보기의 [상호작용] 탭 (2026-12-08 사용자 요청): 카드 · 파생 카드 · 특성 · 리더 스킬이 무엇을 만들고 무엇을 키우는지
    /// 절마다 카드 그림과 연결선으로 한눈에. 카드를 누르면 오른쪽에 설명, 아래 [체험하기]로 그 전투원 체험 튜토리얼 (BattleView.Trial).
    /// 데이터는 CharacterGuides (체험 튜토리얼과 같은 것)
    /// </summary>
    public partial class MainMenuView
    {
        const int GuideTab = 3;           // codexTab 값 (0 소개 · 1 카드 · 2 세이브 데이터는 예전 번호 그대로)
        string codexGuideCard;            // 상호작용 탭에서 누른 카드
        float codexGuideScroll;
        string pendingGuideChar;          // 체험에서 돌아올 때 열 전투원

        /// <summary>메인 메뉴를 열고 그 전투원의 [상호작용] 탭으로 (전투원 체험을 마치거나 나왔을 때)</summary>
        public static MainMenuView OpenGuide(bool prototype, string charId)
        {
            var v = Open(prototype, Page.Characters);
            v.pendingGuideChar = charId;
            return v;
        }

        // 2026-12-13 HIG 글자 크기: 카드 앞면의 글자는 카드 좌표로 19~20이라 터치에서는 카드를 1.6배로 놓아야 30이 됨 (컴퓨터 0.62배).
        // 한 줄에 카드 2장 + 화살표가 들어가고, 넘치는 칸은 다음 줄로 이어짐 (BuildGuideRow). 그림이 길어지는 만큼 세로 스크롤
        static float GuideCardScale => MobileUI.Pick(0.62f, 1.6f);
        static float GuideRowH => MobileUI.Pick(164f, 440f);

        void BuildCharacterGuide(RectTransform root, CharacterDef ch, float rx)
        {
            var guide = CharacterGuides.Of(ch.Id);
            if (guide == null) return;
            var tint = UIKit.Hex(ch.Rgb);
            bool touch = MobileUI.Active;

            // ── 왼쪽: 상호작용 그림 (절마다 제목 · 설명 · 연결선) ──
            // 2026-12-13 반응형: 터치는 설명 칸(폭의 36%)을 뺀 나머지를 그림이 다 씀 (넓으면 한 줄에 카드가 더 들어감)
            float guideW = Mathf.Clamp((EdgeR - rx) * 0.36f, 470f, 820f), viewW = touch ? EdgeR - rx - guideW - 20f : 840f, innerW = viewW - 30f;
            float bot = Bot, viewH = CodexTop - bot;
            var scroll = MenuKit.Scroll("Guide", root, new Vector2(rx, bot), new Vector2(viewW, viewH), out var body);
            float y = 6f;
            for (int si = 0; si < guide.Sections.Count; si++)
            {
                var sec = guide.Sections[si];
                var bar = UIKit.Img("SecBar", body, null, tint);
                MenuKit.Top(bar.rectTransform, 2, y + 4, new Vector2(6, touch ? 46 : 30));
                y += MenuKit.Block(body, Brackets(sec.Title), UIKit.FontSize(MenuKit.Headline, TS.Subhead), MenuKit.Text, 20, y, innerW - 20, FontStyle.Bold) + 6;
                y += MenuKit.Block(body, Brackets(sec.Text), UIKit.FontSize(17, TS.Caption1), MenuKit.Text2, 20, y, innerW - 20) + 12;
                foreach (var row in sec.Rows) y = BuildGuideRow(body, row, y, innerW, tint);
                if (si < guide.Sections.Count - 1)
                {
                    var line = UIKit.Img("SecLine", body, null, new Color(1, 1, 1, 0.07f));
                    MenuKit.Top(line.rectTransform, 0, y + 10, new Vector2(innerW, 2));
                    y += 34;
                }
            }
            MenuKit.FinishScroll(scroll, y + 16, codexGuideScroll);
            scroll.onValueChanged.AddListener(_ => codexGuideScroll = body.anchoredPosition.y);

            // ── 오른쪽: 원화 · 누른 카드 설명 (안 눌렀으면 요약) · 체험하기 ──
            // 터치: 글자가 36이라 원화(장식)를 빼고 그 자리까지 글에 씀 (원화는 [소개] 탭에 크게 있음). [체험하기]는 높이 122
            float px = touch ? rx + viewW + 20f : 1300f, pw = EdgeR - px;
            float ph = viewH, tbH = touch ? 122f : 68f;
            var panel = MenuKit.Panel(root, new Vector2(px, bot), new Vector2(pw, ph), null, "상호작용 설명");
            const float artTop = 20f;
            float artH = touch ? 0f : 280f;
            if (!touch)
            {
                var profile = CharacterArt.Profile(ch.Id);
                if (profile != null)
                {
                    var glow = UIKit.Img("ProfileGlow", panel, UIKit.Glow, new Color(tint.r, tint.g, tint.b, 0.22f));
                    UIKit.Place(glow.rectTransform, new Vector2(pw / 2, ph - artTop - artH / 2), new Vector2(pw, artH * 1.1f));
                    var pic = UIKit.Img("Profile", panel, profile, Color.white);
                    pic.preserveAspect = true;
                    UIKit.Place(pic.rectTransform, new Vector2(pw / 2, ph - artTop - artH / 2), new Vector2(pw - 40, artH));
                }
                else
                    MenuKit.Face(panel, ch, 170, new Vector2(pw / 2, ph - artTop - artH / 2));
            }

            var sel = codexGuideCard != null && GuideCardIds(guide).Contains(codexGuideCard) ? CharacterGuides.Card(codexGuideCard) : null;
            string info;
            if (sel != null) info = MenuKit.CardText(sel);
            else
            {
                int headF = UIKit.FontSize(MenuKit.Headline, TS.Subhead), capF = UIKit.FontSize(MenuKit.Caption, TS.Caption2);
                info = $"<size={headF}><b>한눈에 보기</b></size>\n{Brackets(guide.Summary)}\n\n" +
                       $"<size={capF}><color={MenuKit.AccentHex}><b>특성</b></color></size>  <b>{ch.PassiveName}</b>\n<color={MenuKit.Text2Hex}>{ch.PassiveDesc}</color>";
                if (ch.LeaderCard != null)
                    info += $"\n\n<size={capF}><color={MenuKit.AccentHex}><b>리더 스킬</b></color></size>  <b>{ch.LeaderCard.Name}</b>\n<color={MenuKit.Text2Hex}>{ch.LeaderConditionDesc}</color>";
                info += $"\n\n<size={capF}><color={MenuKit.Text3Hex}>왼쪽 그림의 카드를 누르면 여기에 설명이 나와요</color></size>";
            }
            var textTop = touch ? 28f : artTop + artH + 16f;
            var text = MenuKit.Scroll("GuideText", panel, new Vector2(28, 40 + tbH), new Vector2(pw - 48, ph - textTop - 40 - tbH), out var tbody);
            MenuKit.FinishScroll(text, MenuKit.Block(tbody, info, UIKit.FontSize(MenuKit.Body, pw >= 700f ? TS.Subhead : TS.Footnote), MenuKit.Text, 0, 0, pw - 76) + 10);

            string trialId = Tutorials.TrialId(ch.Id);
            bool done = Tutorials.IsDone(trialId);
            // 버튼 글자: 터치는 33부터 (TouchGrow가 칸이 허락하면 44까지 키움)
            MenuKit.IconButton(panel, Glyph.Play, done ? $"{ch.Name} 체험 다시 하기" : $"{ch.Name} 체험하기", done ? MenuKit.Kind.Secondary : MenuKit.Kind.Primary,
                new Vector2(pw / 2, 22 + tbH / 2), new Vector2(pw - 56, tbH), () => StartTutorial(trialId), new Vector2(0.5f, 0.5f), UIKit.FontSize(22, TS.Caption1), "체험하기").name = "TrialStart";
        }

        /// <summary>안내 그림에 나오는 카드 id 전부 (누른 카드가 이 전투원 그림의 것인지 확인)</summary>
        static System.Collections.Generic.HashSet<string> GuideCardIds(CharacterGuide g)
        {
            var set = new System.Collections.Generic.HashSet<string>();
            foreach (var sec in g.Sections)
                foreach (var row in sec.Rows)
                    for (int i = 0; i < row.Length; i += 2)
                        if (row[i] != "|" && !row[i].StartsWith("#")) set.Add(row[i]);
            return set;
        }

        /// <summary>"[이름]"을 강조색으로</summary>
        static string Brackets(string text) => string.IsNullOrEmpty(text) ? "" : Regex.Replace(text, @"\[([^\]]+)\]", $"<color={MenuKit.AccentHex}>[$1]</color>");

        /// <summary>한 줄: 칸(카드 · 개념) ─글→ 칸 ─글→ 칸. 줄이 넘치면 다음 줄로 이어짐. 다음 y를 돌려줌</summary>
        float BuildGuideRow(RectTransform body, string[] row, float y, float availW, Color tint)
        {
            float x = 14f;
            Vector2 cardBox = CardView.Size * GuideCardScale + new Vector2(14, 14);
            // 카드가 없는 줄(개념 칸만)은 낮게: 칸 높이 + 화살표 글 자리
            bool anyCard = false;
            for (int k = 0; k < row.Length; k += 1) if (row[k] != "|" && !row[k].StartsWith("#") && CharacterGuides.Card(row[k]) != null) anyCard = true;
            float lowH = MobileUI.Pick(104f, 190f); // 터치: 칸 글자 30 (두 줄까지) + 그 위 화살표 글 두 줄
            float rowH = anyCard ? GuideRowH : lowH;
            bool lineCard = anyCard; // 지금 놓는 줄에 카드가 있음 (터치: 넘쳐서 이어진 줄에 남은 카드가 없으면 낮은 줄로)
            int i = 0;
            // 화살표 글이 다음 칸과 떨어지지 않게: 칸 하나를 놓을 때 바로 앞의 화살표와 같이 너비를 셈
            string pendingEdge = null;
            while (i < row.Length)
            {
                string item = row[i];
                if (item == "|") { x += 44f; pendingEdge = null; i++; continue; }
                bool isNode = pendingEdge != null || i == 0 || row[i - 1] == "|";
                if (!isNode) { pendingEdge = item; i++; continue; }

                bool card = !item.StartsWith("#");
                var def = card ? CharacterGuides.Card(item) : null;
                if (card && def == null) { card = false; item = "#" + item; }
                float nodeW = card ? cardBox.x : TokenWidth(item.Substring(1));
                float edgeW = pendingEdge != null ? EdgeWidth(pendingEdge) : 0f;
                if (x + edgeW + nodeW > availW && x > 60f) // 넘치면 다음 줄 (들여쓰기)
                {
                    y += rowH; x = 46f;
                    if (MobileUI.Active) // 터치는 카드가 커서 (줄 높이 440) 거의 모든 줄이 이어짐: 남은 칸에 카드가 없으면 낮은 줄로
                    {
                        lineCard = false;
                        for (int k = i; k < row.Length; k++) if (row[k] != "|" && !row[k].StartsWith("#") && CharacterGuides.Card(row[k]) != null) lineCard = true;
                        rowH = lineCard ? GuideRowH : lowH;
                    }
                }
                // 카드 없는 줄은 위에 화살표 글 자리를 조금 더. 터치의 카드 줄은 카드 위로 솟은 얼굴 핀(1.6배라 40)이 윗줄 글을 덮지 않게 조금 아래로
                float cy = y + rowH / 2f + (lineCard ? MobileUI.Pick(0f, 20f) : 12f);
                if (pendingEdge != null) { BuildGuideEdge(body, pendingEdge, x, cy, edgeW, tint); x += edgeW; }
                if (card)
                {
                    var holder = UIKit.Rect("Node_" + item, body);
                    MenuKit.Top(holder, x, cy - cardBox.y / 2f, cardBox);
                    string id = item;
                    MenuKit.CardTile(holder, def, cardBox / 2f, GuideCardScale, codexGuideCard == id,
                        () => { codexGuideCard = codexGuideCard == id ? null : id; Rebuild(); });
                }
                else BuildGuideToken(body, item.Substring(1), x, cy, nodeW, tint);
                x += nodeW;
                pendingEdge = null;
                i++;
            }
            return y + rowH + 4f;
        }

        // 2026-12-13 HIG 글자 크기: 터치는 칸 · 화살표 글자 30 (컴퓨터 17 · 15), 칸 폭도 그만큼 넓힘. 화살표 글이 길면 선 위로 두 줄
        static int TokenFont => UIKit.FontSize(17, TS.Caption2);
        static int EdgeFont => UIKit.FontSize(15, TS.Caption2);
        static float TokenMaxW => MobileUI.Pick(230f, 330f);
        static float EdgeMaxW => MobileUI.Pick(180f, 210f);
        static float TokenLineH => MobileUI.Pick(22f, 38f);

        static float Measure(string text, int size)
        {
            var gen = new TextGenerator();
            var settings = new TextGenerationSettings
            {
                font = UIKit.Font, fontSize = size, fontStyle = FontStyle.Normal, richText = true, scaleFactor = 1f,
                horizontalOverflow = HorizontalWrapMode.Overflow, verticalOverflow = VerticalWrapMode.Overflow,
                generationExtents = new Vector2(2000, 200), pivot = Vector2.zero, textAnchor = TextAnchor.UpperLeft, lineSpacing = 1f,
            };
            return gen.GetPreferredWidth(text, settings);
        }

        static float TokenWidth(string text) => Mathf.Clamp(Measure(text, TokenFont) + 32f, 96f, TokenMaxW);
        static float EdgeWidth(string text) => Mathf.Clamp(Measure(text, EdgeFont) + 26f, 70f, EdgeMaxW);

        /// <summary>개념 칸 (자원 · 특성 · 효과): 전투원 색 테두리의 둥근 칸</summary>
        void BuildGuideToken(RectTransform body, string text, float x, float cy, float w, Color tint)
        {
            int lines = Mathf.Max(1, Mathf.CeilToInt((Measure(text, TokenFont) + 32f) / TokenMaxW));
            float h = lines * TokenLineH + 26f;
            // 개념 칸: 전투원 색이 살짝 밴 바탕 + 전투원 색 실선 (키트 테두리)
            var box = UIKit.Img("Token", body, null, Color.Lerp(MenuKit.Surface2, tint, 0.16f), true);
            MenuKit.Top(box.rectTransform, x, cy - h / 2f, new Vector2(w, h));
            SteamKit.Skin(box, MenuKit.RowLook("개념 칸"), Color.Lerp(tint, SteamKit.Brass, 0.4f));
            var t = UIKit.Label("Text", box.transform, Brackets(text), TokenFont, MenuKit.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(t.rectTransform, 8);
        }

        /// <summary>연결선: 가운데 선 + 끝 화살촉, 선 위에 짧은 글</summary>
        void BuildGuideEdge(RectTransform body, string label, float x, float cy, float w, Color tint)
        {
            var c = new Color(tint.r, tint.g, tint.b, 0.85f);
            var line = UIKit.Img("Edge", body, null, c);
            MenuKit.Top(line.rectTransform, x + 6f, cy - 1.5f, new Vector2(w - 22f, 3f));
            var head = UIKit.Img("Head", body, SteamIcons.Get(Glyph.Play), c);
            MenuKit.Top(head.rectTransform, x + w - 20f, cy - 8f, new Vector2(16, 16));
            if (string.IsNullOrEmpty(label)) return;
            var t = UIKit.Label("EdgeText", body, label, EdgeFont, MenuKit.Text2, TextAnchor.LowerCenter);
            float th = MobileUI.Pick(50f, 76f); // 터치: 30 글자 두 줄
            MenuKit.Top(t.rectTransform, x, cy - 6f - th, new Vector2(w, th));
        }
    }
}
