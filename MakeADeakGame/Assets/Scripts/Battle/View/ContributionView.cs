using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using TS = SteamPunkCard.Battle.View.UIKit.TypeStyle;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 기여도 화면: 전투원별 가한 피해 · 준 회복량 · 준 보호막 · 회복한 코스트 · 드로우 · 만든 카드 · 사용한 카드 · 받은 피해를 막대그래프로.
    /// [이번 전투] / [이번 여정 누적] 탭. 일시정지 화면과 전투 종료 화면에서 열림.
    /// </summary>
    public class ContributionView
    {
        readonly RectTransform layer;
        readonly Battle battle;
        readonly Action onClosed;
        bool runTab;
        GameObject root;

        struct Metric
        {
            public string Title, Note;
            public Func<CharStats, float> Get;
        }

        static readonly Metric[] Metrics =
        {
            new Metric { Title = "가한 피해", Note = "적 체력을 실제로 깎은 양 (초과 피해 제외)", Get = s => s.Damage },
            new Metric { Title = "준 회복량", Note = "실제로 오른 체력 (넘친 양 제외, 이소카 회복 전이 · 콜스틴 방전 회로(초록) 포함, 마리엔 치유증폭 몫은 마리엔)", Get = s => s.Heal },
            new Metric { Title = "준 보호막", Note = "카드 + 이소카 과잉 수복 + 마리엔 방호 강화 + 콜스틴 차폐로 막은 피해", Get = s => s.Shield },
            new Metric { Title = "회복한 코스트", Note = "카드 효과 + 로제타 패시브(자연 회복 +30%) 몫", Get = s => s.Cost },
            new Metric { Title = "드로우한 카드", Note = "능력 드로우만 (자연 드로우 제외, 조커·가져오기 포함)", Get = s => s.Drawn },
            new Metric { Title = "만든 카드", Note = "파생 카드 생성 + 발현으로 얻은 카드 (발현한 카드 주인)", Get = s => s.Generated },
            new Metric { Title = "사용한 카드", Note = "손에서 낸 카드 (파생 카드 포함, 리더 스킬 제외)", Get = s => s.Played },
            new Metric { Title = "받은 피해", Note = "적에게 맞은 양 (보호막으로 막은 양 포함)", Get = s => s.Taken },
        };

        public ContributionView(RectTransform layer, Battle battle, Action onClosed, bool startWithRun = false)
        {
            this.layer = layer;
            this.battle = battle;
            this.onClosed = onClosed;
            runTab = startWithRun;
            Build();
        }

        public void Close()
        {
            if (root != null) Object.Destroy(root);
            root = null;
            onClosed?.Invoke();
        }

        void Rebuild()
        {
            if (root != null) Object.Destroy(root);
            Build();
        }

        void Build()
        {
            var dim = UIKit.Img("Contribution", layer, null, new Color(0, 0, 0, 0.8f));
            UIKit.Stretch(dim.rectTransform); MobileUI.Bleed(dim); // 넓은 화면: 무대 밖 좌우까지 덮음
            dim.raycastTarget = true;
            root = dim.gameObject;

            var panel = SteamKit.Frame("Panel", dim.transform, SteamKit.PanelLook("기여도"), SteamKit.Panel, SteamKit.Brass).rectTransform; // 2026-12-09 증기 계기판 UI: 쓰임마다 다른 테두리
            // 2026-12-13 반응형: 터치는 화면 양 끝까지 (그래프 열 수도 폭에 따라 2 ~ 4열)
            float panelW = MobileUI.PanelW(1860f, 1f, 1840f, 4000f);
            UIKit.Place(panel, new Vector2(MobileUI.CenterX, 540), new Vector2(panelW, MobileUI.Pick(1010f, 1050f)));

            var run = battle.Run;
            var stats = runTab ? run.RunStats : battle.Stats;
            var party = run.Party;
            // 2026-12-13 HIG 글자 크기: 터치는 모든 글자가 30 이상이라 그래프 8개가 한 화면에 안 들어감 → 위 줄(제목 · 탭 · 닫기)만 고정하고 나머지는 세로 스크롤 (BuildTouch)
            bool touch = MobileUI.Active;

            // 제목 · 탭 · 닫기
            if (!touch)
            {
                Label(panel, "기여도", 32, new Vector2(30, 972), new Vector2(160, 44), TextAnchor.MiddleLeft, FontStyle.Bold);
                Tab(panel, "이번 전투", !runTab, new Vector2(190, 972), () => { runTab = false; Rebuild(); });
                Tab(panel, $"이번 여정 누적 ({run.RunStats.Battles}전)", runTab, new Vector2(430, 972), () => { runTab = true; Rebuild(); });
            }

            string sub;
            if (!runTab)
            {
                int sec = (int)battle.Time;
                string state = battle.Result == BattleResult.Victory ? "승리" : battle.Result == BattleResult.Defeat ? "패배" : "진행 중";
                sub = $"전투 시간 {sec / 60:00}:{sec % 60:00} · {state}";
            }
            else
            {
                int sec = (int)stats.Seconds;
                sub = stats.Battles == 0
                    ? "아직 끝난 전투가 없어요. 전투가 끝나면 여기에 더해져요"
                    : $"끝난 전투 {stats.Battles}번 · 합계 {sec / 60:00}:{sec % 60:00}" + (battle.Result == BattleResult.None ? " · 진행 중인 전투는 끝나야 더해져요" : "");
            }
            if (!touch)
            {
                Label(panel, sub, 16, new Vector2(680, 972), new Vector2(900, 24), TextAnchor.MiddleLeft, FontStyle.Normal, new Color(1, 1, 1, 0.65f));

                var close = UIKit.Btn("Close", panel, "닫기 (G / Esc)", UIKit.Neutral(0x30343F), Color.white, 20);
                UIKit.Place((RectTransform)close.transform, new Vector2(1830, 972), new Vector2(200, 50), new Vector2(1, 0.5f));
                close.onClick.AddListener(() => { Deselect(); Close(); });
            }

            // 범례: 전투원 색 · 리더 · 리더 스킬 사용 · 전투 불능
            int tagF = UIKit.FontSize(14, TS.Caption2), noteF = UIKit.FontSize(13, TS.Caption2); // 글 안의 작은 글자: 터치 30
            var legend = new List<string>();
            var rank = Mvp.Rank(stats, party.Select(p => p.Id).ToList(), party.Sum(p => run.MaxHpOf(p))); // 종합 점수 (최고의 아군)
            bool anyStat = party.Any(p => Metrics.Any(m => m.Get(stats.Of(p.Id)) > 0f));
            foreach (var ch in party)
            {
                var s = stats.Of(ch.Id);
                var unit = battle.Allies.FirstOrDefault(a => a.Char != null && a.Char.Id == ch.Id);
                string hex = ColorUtility.ToHtmlStringRGB(UIKit.Hex(ch.Rgb));
                var entry = rank.Find(r => r.Id == ch.Id);
                string score = !anyStat || entry == null ? "" : (rank[0] == entry ? " <color=#FFD36B><b>MVP</b></color>" : "") + $" 종합 {entry.Score:0}점";
                string tag = score + (ch.Id == run.LeaderId ? $" ★ 리더 스킬 {s.LeaderUses}회" : "") +
                             (!runTab && unit != null && !unit.Alive ? " <color=#FF6B6B>전투 불능</color>" : "");
                legend.Add($"<color=#{hex}>■</color> <b>{ch.Name}</b><size={tagF}><color=#B8AA9B>{tag}</color></size>");
            }
            string legendText = string.Join("      ", legend);
            // 기타 (누구의 것도 아닌 것)
            string footer =
                $"<color=#B8AA9B>누구의 것도 아닌 값</color>  자연 드로우 {stats.NaturalDraws}장 · 버리기 명령 드로우 {stats.CommandDraws}장 · 기본 자연 코스트 회복 {stats.NaturalCost:0}\n" +
                $"<size={noteF}><color=#7D8494>효과는 그 효과를 낸 카드의 주인에게 기록돼요: 파생 카드 = 나유시우스, 리더 스킬 = 리더, 버려질 때 · 덱으로 돌아갈 때 효과 = 그 카드 주인, 지속 회복 = 연쇄 수복 주인. 약점 배율 같은 다른 전투원 덕분에 늘어난 피해도 공격한 카드 주인에게 들어가요.</color></size>";
            if (touch) { BuildTouch(panel, stats, party, sub, legendText, footer); return; }

            Label(panel, legendText, 18, new Vector2(30, 925), new Vector2(1800, 28), TextAnchor.MiddleLeft, FontStyle.Normal);

            // 그래프 8개 (2열 × 4줄)
            for (int i = 0; i < Metrics.Length; i++)
            {
                int col = i % 2, row = i / 2;
                var topLeft = new Vector2(30 + col * 915, 900 - row * 198);
                MetricCard(panel, Metrics[i], stats, party, topLeft, new Vector2(885, 188));
            }

            Label(panel, footer, 16, new Vector2(30, 62), new Vector2(1800, 46), TextAnchor.MiddleLeft, FontStyle.Normal);
        }

        /// <summary>
        /// 터치 화면 배치 (2026-12-13 HIG 글자 크기): 위 줄 = 제목 55 · 탭 · 닫기 (높이 104), 그 아래는 스크롤 칸 하나에
        /// 전투 시간 → 범례 → 그래프 8개 (2열, 칸마다 설명 두 줄 + 전투원 네 줄) → 안내 글 차례로. 글자는 이름 · 수치 33~36, 설명 30
        /// </summary>
        void BuildTouch(RectTransform panel, Contribution stats, List<CharacterDef> party, string sub, string legendText, string footer)
        {
            const float PH = 1050f, barH = 104f;
            float PW = panel.sizeDelta.x;
            float barY = PH - 14f - barH / 2f;
            int tabF = UIKit.Pt(TS.Footnote);
            Label(panel, "기여도", UIKit.Pt(TS.Title3), new Vector2(30, barY), new Vector2(190, 66), TextAnchor.MiddleLeft, FontStyle.Bold);
            Tab(panel, "이번 전투", !runTab, new Vector2(230, barY), () => { runTab = false; Rebuild(); }, 230f, barH, tabF);
            Tab(panel, $"이번 여정 누적 ({battle.Run.RunStats.Battles}전)", runTab, new Vector2(472, barY), () => { runTab = true; Rebuild(); }, 420f, barH, tabF);
            var close = UIKit.Btn("Close", panel, "닫기 (G / Esc)", UIKit.Neutral(0x30343F), Color.white, UIKit.Pt(TS.Subhead));
            UIKit.Place((RectTransform)close.transform, new Vector2(PW - 30, barY), new Vector2(240, barH), new Vector2(1, 0.5f));
            close.onClick.AddListener(() => { Deselect(); Close(); });

            float viewW = PW - 60f, innerW = viewW - 20f;
            const float gap = 20f;
            int cols = innerW >= 2600f ? 4 : innerW >= 2100f ? 3 : 2;
            float cardH = cols > 2 ? 400f : 366f; // 칸이 좁으면 설명이 세 줄까지
            float viewTop = barY - barH / 2f - 12f;
            var scroll = MenuKit.Scroll("Body", panel, new Vector2(30, 24), new Vector2(viewW, viewTop - 24f), out var body);
            int capF = UIKit.Pt(TS.Caption2);
            float y = 0f;
            y += MenuKit.Block(body, sub, capF, new Color(1, 1, 1, 0.65f), 0, y, innerW) + 10f;
            y += MenuKit.Block(body, legendText, UIKit.Pt(TS.Caption1), Color.white, 0, y, innerW) + 16f;
            float cardW = (innerW - gap * (cols - 1)) / cols;
            for (int i = 0; i < Metrics.Length; i++)
                MetricCardTouch(body, Metrics[i], stats, party, i % cols * (cardW + gap), y + i / cols * (cardH + 14f), new Vector2(cardW, cardH));
            y += (Metrics.Length + cols - 1) / cols * (cardH + 14f) + 6f;
            y += MenuKit.Block(body, footer, capF, Color.white, 0, y, innerW) + 10f;
            MenuKit.FinishScroll(scroll, y);
        }

        void MetricCardTouch(RectTransform body, Metric m, Contribution stats, List<CharacterDef> party, float x, float top, Vector2 size)
        {
            var bg = SteamKit.Frame("Metric", body, SteamKit.PanelLook("기여도 칸"), SteamKit.Panel2, new Color(SteamKit.Brass.r, SteamKit.Brass.g, SteamKit.Brass.b, 0.55f));
            MenuKit.Top(bg.rectTransform, x, top, size);
            var card = bg.rectTransform;

            var values = party.Select(ch => m.Get(stats.Of(ch.Id))).ToList();
            float total = values.Sum();
            float max = values.Count > 0 ? values.Max() : 0f;
            int nameF = UIKit.Pt(TS.Footnote), valueF = UIKit.Pt(TS.Caption1), capF = UIKit.Pt(TS.Caption2);

            // 머리: 이름 (왼쪽) · 합계 (오른쪽), 그 아래 설명 두 줄까지
            Label(card, $"<b>{m.Title}</b>", nameF, new Vector2(16, size.y - 36), new Vector2(size.x - 280, 46), TextAnchor.MiddleLeft, FontStyle.Normal);
            Label(card, $"합계 <b>{Fmt(total)}</b>", valueF, new Vector2(size.x - 16, size.y - 36), new Vector2(250, 46), TextAnchor.MiddleRight, FontStyle.Normal,
                UIKit.Hex(0xFFD36B), new Vector2(1, 0.5f));
            Label(card, m.Note, capF, new Vector2(16, size.y - 62), new Vector2(size.x - 32, size.y - 366 + 76), TextAnchor.UpperLeft, FontStyle.Normal, UIKit.Hex(0x7D8494), new Vector2(0, 1));

            const float nameW = 152f, trackX = 176f, rowH = 48f, valueW = 224f;
            float trackW = size.x - trackX - valueW - 12f - 16f;
            for (int i = 0; i < party.Count; i++)
            {
                var ch = party[i];
                float v = values[i];
                float y = 366 - 172 - i * (rowH + 6);
                var col = UIKit.Hex(ch.Rgb);

                Label(card, ch.Name, capF, new Vector2(16, y), new Vector2(nameW, 44), TextAnchor.MiddleLeft, FontStyle.Bold, col);

                var track = UIKit.Img("Track", card, null, new Color(1, 1, 1, 0.06f));
                UIKit.Place(track.rectTransform, new Vector2(trackX, y), new Vector2(trackW, 30), new Vector2(0, 0.5f));
                float ratio = max > 0 ? v / max : 0f;
                if (ratio > 0f)
                {
                    var fill = UIKit.Img("Fill", card, null, new Color(col.r, col.g, col.b, 0.9f));
                    UIKit.Place(fill.rectTransform, new Vector2(trackX, y), new Vector2(Mathf.Max(3f, trackW * ratio), 30), new Vector2(0, 0.5f));
                }

                string pct = total > 0 ? $"  <size={capF}><color=#B8AA9B>{v / total * 100f:0}%</color></size>" : "";
                Label(card, Fmt(v) + pct, valueF, new Vector2(trackX + trackW + 12, y), new Vector2(valueW, 44), TextAnchor.MiddleLeft, FontStyle.Bold);
            }
        }

        void MetricCard(RectTransform panel, Metric m, Contribution stats, List<CharacterDef> party, Vector2 topLeft, Vector2 size)
        {
            var bg = SteamKit.Frame("Metric", panel, SteamKit.PanelLook("기여도 칸"), SteamKit.Panel2, new Color(SteamKit.Brass.r, SteamKit.Brass.g, SteamKit.Brass.b, 0.55f));
            UIKit.Place(bg.rectTransform, topLeft, size, new Vector2(0, 1));
            var card = bg.rectTransform;

            var values = party.Select(ch => m.Get(stats.Of(ch.Id))).ToList();
            float total = values.Sum();
            float max = values.Count > 0 ? values.Max() : 0f;

            Label(card, $"<b>{m.Title}</b>  <size=13><color=#7D8494>{m.Note}</color></size>", 20, new Vector2(16, size.y - 22), new Vector2(size.x - 200, 28), TextAnchor.MiddleLeft, FontStyle.Normal);
            Label(card, $"합계 <b>{Fmt(total)}</b>", 18, new Vector2(size.x - 16, size.y - 22), new Vector2(180, 28), TextAnchor.MiddleRight, FontStyle.Normal,
                UIKit.Hex(0xFFD36B), new Vector2(1, 0.5f));

            const float nameW = 110f, trackX = 130f, rowH = 30f;
            float trackW = size.x - trackX - 190f;
            for (int i = 0; i < party.Count; i++)
            {
                var ch = party[i];
                float v = values[i];
                float y = size.y - 62 - i * (rowH + 4);
                var col = UIKit.Hex(ch.Rgb);

                Label(card, ch.Name, 16, new Vector2(16, y), new Vector2(nameW, rowH), TextAnchor.MiddleLeft, FontStyle.Bold, col);

                var track = UIKit.Img("Track", card, null, new Color(1, 1, 1, 0.06f));
                UIKit.Place(track.rectTransform, new Vector2(trackX, y), new Vector2(trackW, rowH - 8), new Vector2(0, 0.5f));
                float ratio = max > 0 ? v / max : 0f;
                if (ratio > 0f)
                {
                    var fill = UIKit.Img("Fill", card, null, new Color(col.r, col.g, col.b, 0.9f));
                    UIKit.Place(fill.rectTransform, new Vector2(trackX, y), new Vector2(Mathf.Max(3f, trackW * ratio), rowH - 8), new Vector2(0, 0.5f));
                }

                string pct = total > 0 ? $"  <size=13><color=#B8AA9B>{v / total * 100f:0}%</color></size>" : "";
                Label(card, Fmt(v) + pct, 17, new Vector2(trackX + trackW + 12, y), new Vector2(170, rowH), TextAnchor.MiddleLeft, FontStyle.Bold);
            }
        }

        static string Fmt(float v) => Mathf.RoundToInt(v).ToString("N0");

        static void Tab(RectTransform panel, string text, bool on, Vector2 pos, Action onClick, float width = 230f, float height = 44f, int font = 18)
        {
            var b = UIKit.Btn("Tab", panel, text, on ? UIKit.Hex(0x4A3F7A) : UIKit.Neutral(0x2A2E3A), Color.white, font);
            UIKit.Place((RectTransform)b.transform, pos, new Vector2(width, height), new Vector2(0, 0.5f));
            b.onClick.AddListener(() => { Deselect(); onClick(); });
        }

        static Text Label(RectTransform parent, string text, int size, Vector2 pos, Vector2 box, TextAnchor anchor, FontStyle style,
            Color? color = null, Vector2? pivot = null)
        {
            var t = UIKit.Label("Label", parent, text, size, color ?? Color.white, anchor, style);
            UIKit.Place(t.rectTransform, pos, box, pivot ?? new Vector2(0, 0.5f));
            return t;
        }

        static void Deselect()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }
    }
}
