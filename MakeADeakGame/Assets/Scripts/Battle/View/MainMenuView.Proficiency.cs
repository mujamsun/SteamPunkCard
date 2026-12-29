using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using TS = SteamPunkCard.Battle.View.UIKit.TypeStyle;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 전투원 보기의 [숙련도] 탭과 숙련도 트리 화면 (2026-12-15 사용자 요청): 0~30단계를 한 줄(단계 줄)로 보여 주고,
    /// 지금 단계와 고른 단계 사이에 무엇이 얼마나 강해지는지를 적음.
    /// 2026-12-29 사용자 요청: 단계 줄이 자리를 많이 써서 탭에서 빼고 [숙련도 트리] 버튼으로 들어가는 화면에만 둠. 탭 = 왼쪽 · 오른쪽 칸만 (고른 단계는 두 화면이 같이 씀).
    ///   트리 화면 위 줄 오른쪽  전투원 얼굴: 누르면 이 화면에서 바로 그 전투원으로 (고른 전투원은 뒤로 가도 그대로)
    ///   위    단계 줄 (트리 화면만): 0 ~ 30 마디 (이정표 5 · 10 · … · 30은 큰 마디), 지금 단계까지 채움. 마디를 누르면 그 단계를 고름
    ///   왼쪽  숙련도 (가진 양 · 고른 단계까지 필요한 누적 · 남은 양) · 체력 배율 · 이정표 목록
    ///   오른쪽 바뀌는 효과: 패시브 · 카드(강화 전 / 강화 후) · 필살기 · 파생 카드의 문구를 두 단계에서 만들어 비교 (ProfSheet)
    /// 수치는 직접 적지 않고 CardLibrary가 그 단계로 만든 문구에서 뽑음 → 단계표(XxxProf)가 들어온 전투원은 저절로 보임.
    /// 문구가 0단계와 30단계에서 같으면 '단계표 준비 중' (체력만 바뀜). 나유시우스는 숙련도 대상이 아니라 탭 · 버튼이 없음
    /// </summary>
    public partial class MainMenuView
    {
        public const int ProficiencyTab = 4;   // codexTab 값 (0 소개 · 1 카드 · 2 세이브 데이터 · 3 상호작용)
        int profSel = -1;                      // 고른 단계 (-1 = 지금 단계 다음)
        string profSelChar;
        float profInfoScroll, profDiffScroll;

        static readonly Color ProfUp = UIKit.Hex(0x7CFF9B);
        const string ProfUpHex = "#7CFF9B";

        /// <summary>그 전투원의 숙련도 트리 화면을 열고 단계를 고름 (-1 = 지금 단계 다음). 화면 점검(ScreenTour)용</summary>
        public void ShowProficiency(string charId, int level = -1)
        {
            profSelChar = charId;
            profSel = level;
            profInfoScroll = profDiffScroll = 0f;
            codexChar = charId;
            if (Current == Page.Proficiency) Rebuild(); else Go(Page.Proficiency);
        }

        /// <summary>숙련도 트리가 있는 전투원 (나유시우스 제외)</summary>
        public static bool HasProficiency(string charId) => charId != CardLibrary.Nayu;

        /// <summary>전투원 보기의 숙련도 줄 오른쪽 끝: [숙련도 트리] → 숙련도 트리 화면. rightCenter = 버튼의 오른쪽 끝 가운데</summary>
        void BuildProfTreeButton(RectTransform root, string charId, Vector2 rightCenter, Vector2 size)
        {
            var b = MenuKit.IconButton(root, SteamIcons.Mastery, "숙련도 트리", MenuKit.Kind.Secondary, rightCenter, size,
                () => { codexChar = charId; Go(Page.Proficiency); }, new Vector2(1, 0.5f), UIKit.FontSize(MenuKit.Body, TS.Footnote));
            b.name = "ProfTreeButton";
            MinHit(b.GetComponent<Image>(), size);
        }

        /// <summary>위 줄 오른쪽: 숙련도 대상 전투원의 얼굴. 누르면 그 전투원의 트리로 바뀜. 좁은 화면은 칸을 줄여 제목과 겹치지 않게</summary>
        void BuildProfFaces(RectTransform root, CharacterDef ch)
        {
            bool touch = MobileUI.Active;
            var list = roster.Where(c => HasProficiency(c.Id)).ToList();
            float cell = Mathf.Min(touch ? 120f : 84f, (EdgeW - (touch ? 850f : 700f)) / list.Count), face = Mathf.Min(touch ? 80f : 56f, cell - 20f);
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                bool on = c == ch;
                var center = new Vector2(EdgeR - (list.Count - i - 0.5f) * cell, MenuKit.NavY);
                var hit = UIKit.Img("ProfFace_" + c.Id, root, null, new Color(0, 0, 0, 0));
                UIKit.Place(hit.rectTransform, center, new Vector2(cell, MenuKit.BarH));
                MenuKit.Clickable(hit, () => { if (!on) { codexChar = c.Id; Rebuild(); } });
                hit.raycastPadding = Vector4.zero; // 칸이 붙어 있어서 넓히지 않음
                var mid = new Vector2(cell / 2f, MenuKit.BarH / 2f);
                var pic = MenuKit.Face(hit.transform, c, face, mid, on ? MenuKit.Accent : SteamKit.Brass);
                if (CharLocked(c.Id)) { DimPortrait(pic); MenuKit.Icon(hit.transform, Glyph.Lock, touch ? 34f : 24f, MenuKit.Text, mid); }
                foreach (var g in hit.GetComponentsInChildren<Graphic>()) if (g != hit) g.raycastTarget = false;
                if (!on) // 고른 전투원만 또렷하게 + 아래 줄. 반투명으로 하면 얼굴에 고리가 비쳐서 색만 어둡게
                {
                    if (!CharLocked(c.Id)) foreach (var g in pic.GetComponentsInChildren<Graphic>()) g.color *= new Color(0.6f, 0.6f, 0.6f, 1f);
                }
                else
                {
                    var bar = UIKit.Img("Selected", hit.transform, null, MenuKit.Accent);
                    UIKit.Place(bar.rectTransform, new Vector2(cell / 2f, touch ? -7f : -5f), new Vector2(face, touch ? 6f : 4f));
                }
            }
        }

        void BuildProficiency(RectTransform root)
        {
            var ch = roster.FirstOrDefault(r => r.Id == codexChar && HasProficiency(r.Id)) ?? roster.First(r => HasProficiency(r.Id));
            MenuKit.NavBar(root, $"{ch.Name} · 숙련도 트리", Back, EdgeL);
            BuildProfFaces(root, ch);
            BuildProfPanels(root, ch, EdgeL, MenuKit.ContentTop, true);
        }

        /// <summary>왼쪽 (숙련도 · 체력 · 이정표) · 오른쪽 (바뀌는 효과) 칸. track = 그 위에 단계 줄도 놓음 (트리 화면)</summary>
        void BuildProfPanels(RectTransform root, CharacterDef ch, float left, float top, bool track)
        {
            bool touch = MobileUI.Active;
            if (profSelChar != ch.Id) { profSelChar = ch.Id; profSel = -1; profInfoScroll = profDiffScroll = 0f; }
            long exp = ProficiencyStore.ExpOf(ch.Id);
            int cur = Proficiency.LevelForExp(exp);
            int sel = profSel >= 0 ? Proficiency.Clamp(profSel) : Mathf.Min(cur + 1, Proficiency.MaxLevel);
            bool hasTable = ProfSheet.HasTable(ch.Id);

            float L = left, R = EdgeR, W = R - L, bot = Bot;
            int headF = UIKit.FontSize(MenuKit.Headline, TS.Subhead), bodyF = UIKit.FontSize(MenuKit.Body, TS.Footnote), capF = UIKit.FontSize(MenuKit.Caption, TS.Caption2);

            // ── 위: 단계 줄 (트리 화면만) ──
            float trackH = track ? MobileUI.Pick(128f, 206f) : 0f;
            if (track) BuildProfTrack(root, new Vector2(L, top - trackH), new Vector2(W, trackH), cur, sel, ch);

            // ── 왼쪽: 숙련도 · 체력 · 이정표 ──
            float gap = touch ? 20f : 24f, panelTop = track ? top - trackH - gap : top, ph = panelTop - bot;
            float iw = touch ? Mathf.Clamp(W * 0.4f, 640f, 860f) : 520f;
            var info = MenuKit.Panel(root, new Vector2(L, bot), new Vector2(iw, ph), null, "숙련도 정보");
            float pad = touch ? 30f : 26f, tw = iw - pad * 2 - 16f;
            var iscroll = MenuKit.Scroll("ProfInfo", info, new Vector2(pad, 20f), new Vector2(iw - pad * 2, ph - 40f), out var ibody);
            float y = 0f;
            int from = sel > cur ? cur : Mathf.Max(0, sel - 1); // 비교하는 두 단계 (위로 고르면 지금 → 고른 단계, 이미 지난 단계면 그 단계에서 얻은 것)
            string headline = sel > cur ? $"지금 {cur}단계 → <color={MenuKit.AccentHex}>{sel}단계</color>"
                : sel == 0 ? "0단계 · 시작 단계" : $"{sel}단계 <color={ProfUpHex}>달성</color>";
            y += MenuKit.Block(ibody, headline, headF, MenuKit.Text, 0, y, tw, FontStyle.Bold) + (touch ? 14 : 10);

            var sb = new StringBuilder();
            string Row(string k, string v) => $"<color={MenuKit.Text2Hex}>{k}</color>  {v}\n";
            sb.Append(Row("가진 숙련도", $"<b>{Proficiency.Format(exp)}</b>"));
            if (cur < Proficiency.MaxLevel)
            {
                long next = Proficiency.LevelExp[cur + 1];
                sb.Append(Row($"다음 {cur + 1}단계", $"{Proficiency.Format(next)}  <color={MenuKit.Text3Hex}>({Proficiency.Format(next - exp)} 남음)</color>"));
            }
            else sb.Append(Row("단계", $"<color={ProfUpHex}>최대 단계</color>"));
            if (sel > cur + 1)
            {
                long need = Proficiency.LevelExp[sel];
                sb.Append(Row($"{sel}단계", $"{Proficiency.Format(need)}  <color={MenuKit.Text3Hex}>({Proficiency.Format(need - exp)} 남음)</color>"));
            }
            float hpA = Proficiency.HpMul(from), hpB = Proficiency.HpMul(sel);
            int hpNumA = HpAt(ch, from), hpNumB = HpAt(ch, sel);
            sb.Append(Row("최대 체력", hpA == hpB ? $"{HpPct(hpB)} ({hpNumB})" : $"<color={MenuKit.Text3Hex}>{HpPct(hpA)}</color> → <color={ProfUpHex}><b>{HpPct(hpB)}</b></color>"));
            if (hpA != hpB) sb.Append(Row("체력 수치", $"<color={MenuKit.Text3Hex}>{hpNumA}</color> → <color={ProfUpHex}><b>{hpNumB}</b></color>"));
            sb.Append($"<color={MenuKit.Text3Hex}>필요 숙련도는 누적이에요. 5단계 = 기본 수치 (체력 100%)" + (hpA == hpB && Proficiency.IsMilestone(sel) ? ", 이정표 단계는 체력이 오르지 않아요" : "") + "</color>");
            y += MenuKit.Block(ibody, sb.ToString(), bodyF, MenuKit.Text, 0, y, tw) + (touch ? 26 : 20);

            var rule = UIKit.Img("Rule", ibody, null, MenuKit.LineDim);
            MenuKit.Top(rule.rectTransform, 0, y, new Vector2(tw, 2));
            y += touch ? 20 : 16;
            y += MenuKit.Block(ibody, "이정표", capF, MenuKit.Accent, 0, y, tw, FontStyle.Bold) + 8;
            float rowH = touch ? 156f : 70f; // 터치: 요약이 글자 30으로 두 줄까지
            for (int m = 5; m <= Proficiency.MaxLevel; m += 5)
            {
                int lv = m;
                bool got = cur >= m, on = sel == m;
                var row = MenuKit.Row(ibody, "Milestone_" + m, 0, y, new Vector2(tw, rowH), on, () => { profSel = lv; Rebuild(); }, "이정표 줄");
                var titles = hasTable ? ProfSheet.Diff(ch.Id, m - 1, m).Select(d => d.Title).Distinct().ToList() : new List<string>();
                string names = titles.Count <= 2 ? string.Join(" · ", titles) : $"{titles[0]} · {titles[1]} 외 {titles.Count - 2}개"; // 자세한 것은 눌러서 오른쪽에
                if (names == "") names = m == 5 ? "기본 수치 (지금 게임 수치)" : hasTable ? "체력 성장 없음" : "단계표 준비 중";
                var head = MenuKit.Label(row, $"<b>{m}단계</b>  " + (got ? $"<color={ProfUpHex}>달성</color>" : $"<color={MenuKit.Text3Hex}>{Proficiency.Format(Proficiency.LevelExp[m])}</color>"),
                    capF, MenuKit.Text, new Vector2(22, rowH - (touch ? 30 : 20)), new Vector2(tw - 34, touch ? 40 : 24));
                TouchType.Sans(head);
                var desc = MenuKit.Label(row, names, capF, got ? MenuKit.Text : MenuKit.Text2, new Vector2(22, touch ? rowH - 62 : 22), new Vector2(tw - 34, touch ? 84 : 24),
                    touch ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft, FontStyle.Normal, touch ? (Vector2?)new Vector2(0, 1) : null);
                desc.verticalOverflow = VerticalWrapMode.Truncate;
                y += rowH + 6f;
            }
            MenuKit.FinishScroll(iscroll, y + 6, profInfoScroll);
            iscroll.onValueChanged.AddListener(_ => profInfoScroll = ibody.anchoredPosition.y);

            // ── 오른쪽: 바뀌는 효과 ──
            float dx = L + iw + gap, dw = R - dx;
            var panel = MenuKit.Panel(root, new Vector2(dx, bot), new Vector2(dw, ph), null, "숙련도 변화");
            float dtw = dw - pad * 2 - 16f;
            var dscroll = MenuKit.Scroll("ProfDiff", panel, new Vector2(pad, 20f), new Vector2(dw - pad * 2, ph - 40f), out var dbody);
            float dy = 0f;
            string title = sel > cur ? (sel == cur + 1 ? $"다음 단계({sel}단계)에서 강해지는 것" : $"{sel}단계까지 강해지는 것 ({cur} → {sel}단계)")
                : sel == 0 ? "0단계는 시작 단계예요" : $"{sel}단계에서 얻은 것 ({sel - 1} → {sel}단계)";
            dy += MenuKit.Block(dbody, title, headF, MenuKit.Text, 0, dy, dtw, FontStyle.Bold) + (touch ? 16 : 12);

            if (!hasTable)
            {
                dy += MenuKit.Block(dbody, $"<color={MenuKit.WarnHex}><b>단계표 준비 중</b></color>\n{ch.Name}{Topic(ch.Name)} 아직 카드 단계표가 없어서 최대 체력만 단계에 따라 바뀌어요. " +
                    "단계표가 생기면 여기에 패시브 · 카드 · 필살기가 단계마다 어떻게 강해지는지 나와요.", bodyF, MenuKit.Text, 0, dy, dtw) + 10;
            }
            else if (from == sel)
            {
                dy += MenuKit.Block(dbody, "숙련도는 0단계에서 시작해요. 단계를 고르면 그 단계에서 무엇이 바뀌는지 볼 수 있어요.", bodyF, MenuKit.Text2, 0, dy, dtw) + 10;
            }
            else
            {
                var diffs = ProfSheet.Diff(ch.Id, from, sel);
                if (diffs.Count == 0)
                    dy += MenuKit.Block(dbody, "카드 · 패시브 문구는 그대로예요 (최대 체력만 바뀜).", bodyF, MenuKit.Text2, 0, dy, dtw) + 10;
                string lastKey = null;
                foreach (var d in diffs)
                {
                    if (d.Key != lastKey)
                    {
                        lastKey = d.Key;
                        dy += touch ? 14 : 10;
                        dy += MenuKit.Block(dbody, $"<size={capF}><color={MenuKit.AccentHex}>{d.Kind}</color></size>  <b>{d.Title}</b>", bodyF, MenuKit.Text, 0, dy, dtw) + 4;
                    }
                    dy += MenuKit.Block(dbody, d.Rich, bodyF, MenuKit.Text, touch ? 24 : 18, dy, dtw - (touch ? 24 : 18)) + (touch ? 8 : 6);
                }
            }
            // ── 파생 카드: 고른 단계의 카드 그림과 전체 문구 (2026-12-16 사용자 요청). 바뀐 곳만 보이는 위 비교와 달리 늘 보임 ──
            var ders = hasTable ? ProfSheet.Derivatives(ch.Id, sel) : new List<ProfSheet.Der>();
            if (ders.Count > 0)
            {
                dy += touch ? 26 : 18;
                var rule2 = UIKit.Img("Rule", dbody, null, MenuKit.LineDim);
                MenuKit.Top(rule2.rectTransform, 0, dy, new Vector2(dtw, 2));
                dy += touch ? 20 : 14;
                dy += MenuKit.Block(dbody, $"파생 카드 · {sel}단계", capF, MenuKit.Accent, 0, dy, dtw, FontStyle.Bold) + (touch ? 12 : 8);
                float ts = touch ? 0.9f : 0.62f;
                Vector2 tsz = CardView.Size * ts + new Vector2(14, 14); // CardTile 틀 크기
                float textX = tsz.x + (touch ? 26 : 18), textW = dtw - textX;
                foreach (var dv in ders)
                {
                    string body = $"<b>{dv.Title}</b>\n" + (dv.Open ? MenuKit.Escape(dv.Text)
                        : $"<color={MenuKit.Text3Hex}>{dv.OpenLevel}단계에서 생겨요. 그 전에는 이 카드를 넣는 문구가 꺼져 있어요.</color>");
                    float th = MenuKit.Block(dbody, body, bodyF, dv.Open ? MenuKit.Text : MenuKit.Text2, textX, dy, textW);
                    var tile = MenuKit.CardTile(dbody, dv.Def, Vector2.zero, ts, false, null); // 카드 그림에는 설명 글이 없어서 단계와 상관없음
                    tile.anchorMin = tile.anchorMax = new Vector2(0, 1); // 이 스크롤은 위에서부터 쌓음
                    tile.anchoredPosition = new Vector2(tsz.x / 2f, -(dy + tsz.y / 2f));
                    if (!dv.Open) tile.gameObject.AddComponent<CanvasGroup>().alpha = 0.35f;
                    dy += Mathf.Max(th, tsz.y) + (touch ? 18 : 12);
                }
            }

            dy += touch ? 22 : 16;
            dy += MenuKit.Block(dbody, $"<color={MenuKit.Text3Hex}>문구는 게임이 그 단계로 만든 카드 설명에서 바뀐 곳만 골랐어요. " +
                $"<color={ProfUpHex}>초록</color>은 새로 생기거나 커진 값, 흐린 글자는 지금 값이에요.</color>", capF, MenuKit.Text3, 0, dy, dtw) + 10;
            MenuKit.FinishScroll(dscroll, dy, profDiffScroll);
            dscroll.onValueChanged.AddListener(_ => profDiffScroll = dbody.anchoredPosition.y);
        }

        /// <summary>이름 뒤 조사 은 / 는 (받침 있으면 은)</summary>
        static string Topic(string name)
        {
            char c = string.IsNullOrEmpty(name) ? 'a' : name[name.Length - 1];
            return c >= 0xAC00 && c <= 0xD7A3 && (c - 0xAC00) % 28 != 0 ? "은" : "는";
        }

        static int HpAt(CharacterDef ch, int lv) => (int)System.Math.Round(ch.MaxHp * Proficiency.HpMul(lv));
        static string HpPct(float mul) => (mul * 100f).ToString("0.###") + "%";

        /// <summary>단계 줄: 0 ~ 30 마디. 지금 단계까지 채운 선, 이정표는 큰 마디, 지금 · 고른 단계 표시. 마디(세로 칸 전체)를 누르면 그 단계를 고름</summary>
        void BuildProfTrack(RectTransform root, Vector2 bottomLeft, Vector2 size, int cur, int sel, CharacterDef ch)
        {
            bool touch = MobileUI.Active;
            var panel = MenuKit.Panel(root, bottomLeft, size, null, "숙련도 단계 줄");
            int n = Proficiency.MaxLevel;
            float pad = touch ? 56f : 40f, span = (size.x - pad * 2) / n, cy = size.y * (touch ? 0.52f : 0.5f);
            float small = touch ? 24f : 14f, big = touch ? 46f : 28f, lineH = touch ? 8f : 5f;
            int capF = UIKit.FontSize(MenuKit.Caption, TS.Caption2);
            var tint = UIKit.Hex(ch.Rgb);
            float X(int i) => pad + i * span;

            // 선: 지금 단계까지는 강조색, 그 뒤는 흐리게
            var track = UIKit.Img("Track", panel, null, SteamKit.Track);
            UIKit.Place(track.rectTransform, new Vector2(X(0), cy), new Vector2(X(n) - X(0), lineH), new Vector2(0, 0.5f));
            if (cur > 0)
            {
                var fill = UIKit.Img("TrackFill", panel, null, MenuKit.Accent);
                UIKit.Place(fill.rectTransform, new Vector2(X(0), cy), new Vector2(X(cur) - X(0), lineH), new Vector2(0, 0.5f));
            }
            // 고른 구간 (지금 → 고른 단계): 초록 띠
            if (sel > cur)
            {
                var range = UIKit.Img("TrackRange", panel, null, new Color(ProfUp.r, ProfUp.g, ProfUp.b, 0.45f));
                UIKit.Place(range.rectTransform, new Vector2(X(cur), cy), new Vector2(X(sel) - X(cur), lineH), new Vector2(0, 0.5f));
            }

            for (int i = 0; i <= n; i++)
            {
                int lv = i;
                bool mile = Proficiency.IsMilestone(i), got = i <= cur, isSel = i == sel;
                // 누르는 칸: 마디 사이 폭 전체 · 단계 줄 높이 전체
                var hit = UIKit.Img("Step_" + i, panel, null, new Color(0, 0, 0, 0));
                UIKit.Place(hit.rectTransform, new Vector2(X(i), size.y / 2), new Vector2(span, size.y - 8f));
                MenuKit.Clickable(hit, () => { profSel = lv; Rebuild(); });

                float d = mile ? big : small;
                if (isSel)
                {
                    var ring = UIKit.Img("Sel", panel, UIKit.Ring, ProfUp);
                    UIKit.Place(ring.rectTransform, new Vector2(X(i), cy), Vector2.one * (d + (touch ? 22f : 14f)));
                }
                var dot = UIKit.Img(mile ? "Milestone" : "Dot", panel, UIKit.Circle, got ? (mile ? MenuKit.Accent : SteamKit.Brass) : SteamKit.Track);
                UIKit.Place(dot.rectTransform, new Vector2(X(i), cy), Vector2.one * d);
                dot.raycastTarget = false;
                if (mile)
                {
                    var rim = UIKit.Img("Rim", panel, UIKit.RingThin, got ? tint : MenuKit.LineSoft);
                    UIKit.Place(rim.rectTransform, new Vector2(X(i), cy), Vector2.one * (d + 4f));
                }

                // 단계 숫자: 0 · 이정표 · 지금 · 고른 단계만 (다 적으면 터치 글자 30이 마디 폭에 안 들어감)
                if (i == 0 || mile || i == cur || isSel)
                {
                    var num = MenuKit.Label(panel, i.ToString(), capF, isSel ? ProfUp : i == cur ? MenuKit.Accent : got ? MenuKit.Text : MenuKit.Text3,
                        new Vector2(X(i), cy - (touch ? 62f : 36f)), new Vector2(touch ? 80f : 50f, touch ? 40f : 22f), TextAnchor.MiddleCenter, mile || isSel || i == cur ? FontStyle.Bold : FontStyle.Normal, new Vector2(0.5f, 0.5f));
                    num.raycastTarget = false;
                }
                if (i == cur || (isSel && sel != cur))
                {
                    // 지금 · 선택이 가까우면 (글자 폭보다 좁으면) 지금은 마디 왼쪽으로, 선택은 오른쪽으로 비켜 적음
                    float tagW = touch ? 100f : 60f;
                    bool close = sel != cur && Mathf.Abs(X(sel) - X(cur)) < tagW;
                    bool isCur = i == cur;
                    var pivot = !close ? new Vector2(0.5f, 0.5f) : (isCur == cur < sel) ? new Vector2(1f, 0.5f) : new Vector2(0f, 0.5f);
                    float tx = !close ? Mathf.Clamp(X(i), tagW / 2, size.x - tagW / 2) : X(i) + (pivot.x > 0.5f ? 8f : -8f);
                    var t = MenuKit.Label(panel, isCur ? "지금" : "선택", capF, isCur ? MenuKit.Accent : ProfUp,
                        new Vector2(tx, cy + (touch ? 62f : 38f)), new Vector2(tagW, touch ? 40f : 22f),
                        !close ? TextAnchor.MiddleCenter : pivot.x > 0.5f ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, FontStyle.Bold, pivot);
                    t.raycastTarget = false;
                    TouchType.Sans(t);
                }
            }
        }
    }

    /// <summary>
    /// 전투원의 문구를 숙련도 단계마다 만들어 두 단계를 비교함 (숙련도 탭 · 트리 화면).
    /// CardLibrary.Character는 RunState.LevelSource로 단계를 읽어 문구를 만들므로(DescLevel), 잠깐 그 단계를 돌려주게 바꿔서 만든 뒤 되돌림.
    /// 파생 카드처럼 정적으로 하나뿐인 카드의 문구도 덮어쓰므로, 만든 직후 글만 떼어 두고 마지막에 내 단계로 다시 만들어 원래대로 돌림
    /// </summary>
    public static class ProfSheet
    {
        public class Entry { public string Key, Kind, Title, Text; }

        /// <summary>바뀐 한 줄. Rich = 화면에 쓰는 문구 (바뀐 수치는 "옛 → 새")</summary>
        public class Line { public string Key, Kind, Title, Rich; }

        static readonly Dictionary<string, List<Entry>> cache = new Dictionary<string, List<Entry>>();
        static readonly Dictionary<string, bool> tableCache = new Dictionary<string, bool>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init() { cache.Clear(); tableCache.Clear(); }

        /// <summary>그 단계에서 만든 전투원의 문구 (패시브 · 카드 강화 전 / 후 · 필살기 · 파생 카드)</summary>
        public static List<Entry> At(string charId, int lv)
        {
            lv = Proficiency.Clamp(lv);
            string key = charId + "@" + lv;
            if (cache.TryGetValue(key, out var list)) return list;
            var keep = RunState.LevelSource;
            list = new List<Entry>();
            try
            {
                RunState.LevelSource = id => id == charId ? lv : keep?.Invoke(id) ?? Proficiency.BaseLevel;
                var ch = CardLibrary.Character(charId);
                if (ch != null)
                {
                    list.Add(new Entry { Key = "passive", Kind = "패시브", Title = ch.PassiveName, Text = ch.PassiveDesc });
                    foreach (var c in ch.Cards.OrderBy(c => c.Id == ch.BasicCardId ? 0 : c.IsLeaderCard ? 2 : 1))
                    {
                        if (c.IsLeaderCard) { list.Add(new Entry { Key = "leader:" + c.Id, Kind = "필살기", Title = c.Name, Text = c.Desc }); continue; }
                        list.Add(new Entry { Key = "card:" + c.Id, Kind = "카드", Title = c.Name, Text = c.Desc });
                        if (!string.IsNullOrEmpty(c.DescEpiphany))
                            list.Add(new Entry { Key = "epi:" + c.Id, Kind = "강화 후", Title = c.Name, Text = c.DescEpiphany });
                    }
                    if (ch.LeaderCard != null && ch.Cards.All(c => c.Id != ch.LeaderCard.Id))
                        list.Add(new Entry { Key = "leader:" + ch.LeaderCard.Id, Kind = "필살기", Title = ch.LeaderCard.Name, Text = ch.LeaderCard.Desc });
                    foreach (var d in ch.Derivatives)
                        if (lv >= OpenLevel(d)) // 아직 생기지 않는 파생 카드는 빼서, 생기는 단계(4 → 5)의 비교에 '새로'로 나오게
                            list.Add(new Entry { Key = "der:" + d.Id, Kind = "파생 카드", Title = d.Name, Text = d.Desc });
                }
            }
            finally
            {
                RunState.LevelSource = keep;
                CardLibrary.Character(charId); // 정적 파생 카드 문구를 내 단계로 되돌림
            }
            list = list.GroupBy(e => e.Key).Select(g => g.First()).ToList(); // 같은 카드가 두 번 들어간 경우 (예: 파생 카드 목록과 카드 목록에 모두)
            cache[key] = list;
            return list;
        }

        /// <summary>
        /// 파생 카드가 생기기 시작하는 단계. 시그니처 파생 카드는 5단계 전에는 아예 생기지 않음 (숙련도_강화수칙 3):
        /// 로제타 [최신 기관]은 넣는 장수가 0~4단계에 0 (RosettaProf). 마리엔 구급 캡슐 · 카스틸 밀도 증가는 0단계부터 생김
        /// </summary>
        public static int OpenLevel(CardDef d) => d.Id == CardLibrary.EngineId ? Proficiency.BaseLevel : Proficiency.MinLevel;

        /// <summary>숙련도 탭 · 트리 화면의 파생 카드 칸 한 장</summary>
        public class Der { public CardDef Def; public string Title, Text; public bool Open; public int OpenLevel; }

        /// <summary>그 단계의 파생 카드 (아직 안 생긴 것도 Open = false로 넣음)</summary>
        public static List<Der> Derivatives(string charId, int lv)
        {
            var ch = CardLibrary.Character(charId);
            var list = new List<Der>();
            if (ch == null) return list;
            var at = At(charId, lv).ToDictionary(e => e.Key);
            foreach (var d in ch.Derivatives.GroupBy(x => x.Id).Select(g => g.First()))
            {
                at.TryGetValue("der:" + d.Id, out var e);
                list.Add(new Der { Def = d, Title = d.Name, Text = e?.Text, Open = e != null, OpenLevel = OpenLevel(d) });
            }
            return list;
        }

        /// <summary>단계표가 있는지: 0단계와 30단계의 문구가 하나라도 다르면 있음</summary>
        public static bool HasTable(string charId)
        {
            if (tableCache.TryGetValue(charId, out var has)) return has;
            var a = At(charId, Proficiency.MinLevel);
            var b = At(charId, Proficiency.MaxLevel);
            has = a.Count != b.Count || a.Where((e, i) => e.Text != b[i].Text).Any();
            tableCache[charId] = has;
            return has;
        }

        /// <summary>단계 from → to 사이에 바뀐 문구 (항목 순서대로)</summary>
        public static List<Line> Diff(string charId, int from, int to)
        {
            var a = At(charId, from).ToDictionary(e => e.Key);
            var lines = new List<Line>();
            foreach (var e in At(charId, to))
            {
                a.TryGetValue(e.Key, out var old);
                foreach (var rich in DiffText(old?.Text, e.Text))
                    lines.Add(new Line { Key = e.Key, Kind = e.Kind, Title = e.Title, Rich = rich });
            }
            return lines;
        }

        static readonly Regex Num = new Regex(@"\d+(?:,\d{3})*(?:\.\d+)?");
        /// <summary>낱말 비교용 조각: 공백 · 숫자 · 문장부호 · 나머지 글자 덩어리</summary>
        static readonly Regex Token = new Regex(@"\s+|\d+(?:,\d{3})*(?:\.\d+)?|[,.()·:]|[^\s\d,.()·:]+");
        static readonly Regex SentenceBreak = new Regex(@"(?<=\.)\s+|\n");

        static List<string> Sentences(string text) =>
            string.IsNullOrEmpty(text) ? new List<string>() : SentenceBreak.Split(text).Select(s => s.Trim()).Where(s => s.Length > 0).ToList();

        static string Skeleton(string s) => Num.Replace(s, "#");

        static string Up(string s) => $"<color=#7CFF9B>{s}</color>";
        static string Dim(string s) => $"<color={MenuKit.Text3Hex}>{s}</color>";

        /// <summary>
        /// 문장 단위로 비교: 숫자만 다른 문장은 "옛 → 새"로 숫자만 바꿔 적고, 새로 생긴 문장은 초록, 바뀐 문장은 새 문장 + 흐린 옛 문장, 없어진 문장은 흐리게
        /// </summary>
        public static List<string> DiffText(string before, string after)
        {
            var A = Sentences(before);
            var B = Sentences(after);
            var ka = A.Select(Skeleton).ToList();
            var kb = B.Select(Skeleton).ToList();
            // LCS (문장 뼈대가 같으면 같은 문장)
            int n = A.Count, m = B.Count;
            var dp = new int[n + 1, m + 1];
            for (int i = n - 1; i >= 0; i--)
                for (int j = m - 1; j >= 0; j--)
                    dp[i, j] = ka[i] == kb[j] ? dp[i + 1, j + 1] + 1 : Mathf.Max(dp[i + 1, j], dp[i, j + 1]);

            var outLines = new List<string>();
            var gapA = new List<string>();
            var gapB = new List<string>();
            void Flush()
            {
                int k = 0;
                for (; k < Mathf.Min(gapA.Count, gapB.Count); k++)
                    outLines.Add(WordDiff(gapA[k], gapB[k]));
                for (int r = k; r < gapB.Count; r++) outLines.Add(Up("<b>새로</b>  " + MenuKit.Escape(gapB[r])));
                for (int r = k; r < gapA.Count; r++) outLines.Add(Dim("없어짐  " + MenuKit.Escape(gapA[r])));
                gapA.Clear(); gapB.Clear();
            }
            int x = 0, y = 0;
            while (x < n || y < m)
            {
                if (x < n && y < m && ka[x] == kb[y])
                {
                    Flush();
                    if (A[x] != B[y]) outLines.Add(NumberDiff(A[x], B[y]));
                    x++; y++;
                }
                else if (y < m && (x >= n || dp[x, y + 1] >= dp[x + 1, y])) gapB.Add(B[y++]);
                else gapA.Add(A[x++]);
            }
            Flush();
            return outLines;
        }

        /// <summary>
        /// 뼈대가 다른 두 문장 (이정표로 문장 안에 말이 붙거나 바뀜): 낱말 단위로 비교해 새로 붙은 낱말은 초록, 숫자만 다른 낱말은 "옛 → 새".
        /// 없어진 낱말이 있으면 아래에 흐리게 이전 문장도 적음
        /// </summary>
        static string WordDiff(string a, string b)
        {
            var A = Token.Matches(a).Cast<Match>().Select(t => t.Value).ToArray();
            var B = Token.Matches(b).Cast<Match>().Select(t => t.Value).ToArray();
            var ka = A.Select(w => Skeleton(w.Trim())).ToArray();
            var kb = B.Select(w => Skeleton(w.Trim())).ToArray();
            int n = A.Length, m = B.Length;
            var dp = new int[n + 1, m + 1];
            for (int i = n - 1; i >= 0; i--)
                for (int j = m - 1; j >= 0; j--)
                    dp[i, j] = ka[i] == kb[j] ? dp[i + 1, j + 1] + 1 : Mathf.Max(dp[i + 1, j], dp[i, j + 1]);
            var sb = new StringBuilder();
            var ins = new StringBuilder(); // 이어서 새로 붙은 조각은 한 색 묶음으로
            void FlushIns() { if (ins.Length > 0) { sb.Append(Up(MenuKit.Escape(ins.ToString()))); ins.Clear(); } }
            bool removed = false;
            int x = 0, y = 0;
            while (x < n || y < m)
            {
                if (x < n && y < m && ka[x] == kb[y])
                {
                    FlushIns();
                    sb.Append(A[x] == B[y] ? MenuKit.Escape(B[y]) : NumberDiff(A[x], B[y]));
                    x++; y++;
                }
                else if (y < m && (x >= n || dp[x, y + 1] >= dp[x + 1, y])) ins.Append(B[y++]);
                else { if (A[x].Trim().Length > 0) removed = true; x++; }
            }
            FlushIns();
            return removed ? sb + "\n" + Dim("이전: " + MenuKit.Escape(a)) : sb.ToString();
        }

        /// <summary>뼈대가 같은 두 문장: 새 문장을 적되 바뀐 숫자만 "옛 → 새"</summary>
        static string NumberDiff(string a, string b)
        {
            var na = Num.Matches(a);
            var nb = Num.Matches(b);
            var sb = new StringBuilder();
            int last = 0;
            for (int i = 0; i < nb.Count; i++)
            {
                var mb = nb[i];
                sb.Append(MenuKit.Escape(b.Substring(last, mb.Index - last)));
                string oldV = i < na.Count ? na[i].Value : null;
                sb.Append(oldV == null || oldV == mb.Value ? mb.Value : Dim(oldV) + " → " + $"<b>{Up(mb.Value)}</b>");
                last = mb.Index + mb.Length;
            }
            sb.Append(MenuKit.Escape(b.Substring(last)));
            return sb.ToString();
        }
    }
}
