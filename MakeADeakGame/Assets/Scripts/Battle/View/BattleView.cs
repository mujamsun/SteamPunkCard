using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 전투 프로토타입 화면. 씬에 아무것도 배치하지 않아도 BattleBootstrap이 생성함.
    /// 배치 기준은 1920x1080, 좌하단 원점.
    /// </summary>
    public partial class BattleView : MonoBehaviour
    {
        public Battle Battle { get; private set; }

        // ───────── 배치 ─────────
        // PC 배치. 터치 조작이면 Start에서 화면 양 끝(안전 영역 안)으로 옮기고 키움 (LayoutForTouch, 2026-12-07 모바일)
        // 2026-12-09 증기 계기판 UI (사용자 요청): 화면 왼쪽 아래에 코스트 압력계와 덱 다이얼.
        // 2026-12-13 사용자 요청: 모든 화면에서 덱은 버리기 버튼 위, 압력계는 덱이 있던 왼쪽 아래 구석까지 채움 (지름 230 → 300). 파티 상태 글은 안 보임 (ShowPartyStatus)
        Vector2 GaugePos = new Vector2(166, 204);
        float gaugeD = 300f;
        /// <summary>덱 다이얼 가운데 (카드가 날아드는 자리) · 지름</summary>
        Vector2 DeckPos = new Vector2(1640, 302); // 버리기 위: 드로우 막대 · "드로우 3.3초" (211 ~ 242) 바로 위
        float deckD = 110f;
        /// <summary>파티 상태 글 (오버클럭 · 탄약 응집 · 연료 …)을 보여 줄지. 2026-12-13 사용자 요청: 잡다한 상태는 표시하지 않고 그 자리를 압력계가 씀</summary>
        static readonly bool ShowPartyStatus = false;
        Vector2 DiscardPos = new Vector2(1640, 150);
        Vector2 LeaderPos = new Vector2(1810, 164);
        float HandCenterX = 951f;   // 2026-12-13: 손패는 압력계 오른쪽 330 ~ 1572
        float handWidth = 1242f;
        /// <summary>무대(1920) 밖으로 쓸 수 있는 왼쪽 · 오른쪽 폭 (가로로 긴 휴대폰 화면, 노치 등 안전 영역은 뺌). PC는 0</summary>
        float marginL, marginR;
        /// <summary>리더 스킬 버튼 배율 · 버리기 버튼 반지름</summary>
        float leaderK = 1f, discardR = 52f;
        /// <summary>리더 스킬 다이얼(둘레 고리)의 반지름 (leaderK를 곱하기 전)</summary>
        const float LeaderDialR = 98f;
        static readonly Vector2 PlayCenter = new Vector2(960, 640);
        static readonly float[] PlaySlotOffsets = { 0f, 200f, -200f, 400f, -400f };
        // 터치 조작 (2026-12-07 모바일, MobileUI): 손패 카드를 1.22배로 키우고 그만큼 손패 · 내는 선을 올림. 전투를 열 때 정해짐
        bool touch;
        // 터치 (2026-12-07 사용자 참고 이미지): 손패가 화면 아래 1/3쯤을 차지하게 크게 (카드 높이 228 × 1.6 ≈ 365), 바닥에 붙여서
        float HandY => touch ? 206f : 174f;
        float HandWidth => handWidth;
        float PlayLineY => touch ? 440f : 360f;
        float HandScale => touch ? MobileUI.HandScale : 1f;
        /// <summary>터치 조작 화면 (UnitView가 체력 막대를 머리 위로 올림)</summary>
        public bool Touch => touch;
        // 터치 (2026-12-07 사용자 요청): 캐릭터를 크게 · 가까이(아래로). 하반신은 손패에 가려져도 됨
        const float TouchUnitK = 1.35f, TouchUnitDrop = 170f;
        /// <summary>PC 자리(몸 가운데) · 크기 → 터치 자리: 발 높이를 TouchUnitDrop만큼 내리고 크기는 TouchUnitK배</summary>
        Vector2 UnitSpot(Vector2 pos, float size) => touch ? new Vector2(pos.x, pos.y - size / 2f - TouchUnitDrop + size * TouchUnitK / 2f) : pos;
        float UnitSize(float size) => touch ? size * TouchUnitK : size;
        /// <summary>손패 카드 사이 간격 (카드가 많으면 좁아짐)</summary>
        float HandSpacing(int n, float single) => n <= 1 ? single : Mathf.Min(touch ? CardView.Size.x * HandScale + 8f : 150f * HandScale, (HandWidth - CardView.Size.x * HandScale) / (n - 1)); // 터치 (2026-12-13): 폭이 되면 카드가 겹치지 않게 펼치고, 모자라면 겹침

        static RunState nextRun;   // "다음 전투 (여정 유지)"로 넘겨줄 여정 상태

        IAutoBrain auto;           // 기본 오토 또는 플레이어가 짠 규칙 오토 (PlayerPrefs에서 불러옴)
        AutoEditor autoEditor;
        ContributionView contribution;   // 기여도 화면 (일시정지 · 전투 종료 화면에서 열림)
        SettingsView settings;           // 설정 화면 (일시정지 화면에서 열림, 2026-12-01). 값은 GameSettings에
        bool userPaused;
        /// <summary>오토 켜짐. 전투가 바뀌어도 이어짐 (2026-11-29: 켜 두면 다음 전투도 오토로 시작). 게임을 껐다 켜면 꺼진 상태로 시작</summary>
        static bool autoKept;
        bool autoOn { get => autoKept; set => autoKept = value; }

        Canvas canvas;
        /// <summary>터치: 적 이름표 묶음이 있는 층 (모든 몸의 위, 이펙트의 아래). PC는 null (이름표가 몸에 붙어 있음)</summary>
        public RectTransform EnemyHudLayer { get; private set; }
        RectTransform stage, railLayer, unitLayer, fxLayer, handLayer, flyLayer, uiLayer, pauseLayer, modalLayer;
        readonly Dictionary<int, CardView> views = new Dictionary<int, CardView>();
        readonly Dictionary<Unit, UnitView> unitViews = new Dictionary<Unit, UnitView>();
        CardView hovered, dragging;
        CardView pinned;           // 일시정지 중 클릭해서 정보를 고정해 둔 카드
        CutinView cutin;           // 카드를 집으면 왼쪽을 가리는 캐릭터 그림 (그림이 있는 캐릭터만)
        RosettaFx rosettaFx;       // 로제타 카드 이펙트 (압력계 · 밸브 · 톱니 · 오버클럭 열기 · 패시브 문양)
        MarienFx marienFx;         // 마리엔 카드 이펙트 (구급 캡슐 · 증기 커튼 · 방호 탄창 · 의료보급 · 패시브 십자)
        ColstinFx colstinFx;       // 콜스틴 카드 이펙트 (안테나 · 전파 · 전신 띠지 · 축전기 · 패시브 번개 · 색 진공관)
        CastilFx castilFx;         // 카스틸 카드 이펙트 (총구 섬광 · 탄 궤적 · 약점 저격 · 전탄 발사 · 탄약 응집 게이지 · 포신 예열 맥동)
        ImpactGate impacts;        // 피해 · 회복 · 보호막을 이펙트가 닿는 순간에 보여 줌 (2026-11-28)
        public ImpactGate Impacts => impacts;
        float nextSpawnTime;
        int playSlot, activePlays, activeBanners, activeToasts;

        // HUD (2026-12-09 증기 계기판 UI: SteamKit · SteamIcons · PressureGauge로 그림)
        Text topInfoText, bossHpText, drawTimerText, recycleText, handInfoText;
        Text discardCountText, discardCdText, discardLabel, exhaustText, leaderText, leaderName;
        Text buffText, hintText, burstText, burstLabel, tooltipTitle, tooltipBody, autoLabel, autoSub;
        Image bossHpFill, leaderFill, leaderRingFill, leaderGlow, discardCdFill, deckFill, playZone;
        Image autoPlate, autoTrack, autoKnob, autoIcon;
        Image[] wavePips;
        RectTransform bossBar;
        SteamKit.MedalView discardMedal;
        PressureGauge gauge;
        /// <summary>지난 프레임의 코스트 (갑자기 줄거나 늘면 압력계 바늘을 툭 침) · 오토 스위치 손잡이 자리 (0 = 꺼짐, 1 = 켜짐)</summary>
        float lastCost = -1f, autoKnobT;
        /// <summary>위쪽 줄 버튼 자리 (튜토리얼이 가리킴)</summary>
        Vector2 pausePos, autoPos, autoSize;
        float pauseD;
        string topInfoShown;
        Image leaderAccent; // 로제타 · 마리엔 리더의 필살기 강조 고리 (2026-11-30)
        bool leaderHasFace; // 리더 스킬 버튼에 필살기 카드 원화의 머리(icon_leader)가 들어가 있는지 (2026-12-03)
        RectTransform leaderNeedle; // 리더 스킬 계기의 바늘 (2026-12-04)
        const float LeaderNeedleRadius = 86f; // 둘레 고리(반지름의 80~95%)의 한가운데
        RectTransform leaderButtonRt; // 리더 스킬 버튼 (CastilFx가 포신 예열 중에 안에 불티 · 탄 궤적을 그림, 2026-11-29)
        RectTransform tooltip, leaderTip;
        Text[] comboRows;
        readonly Dictionary<string, (int count, float time, Color color)> combos = new Dictionary<string, (int, float, Color)>();
        float burstAmount, lastBurstTime = -10f;
        RectTransform[] railTies;
        GameObject modal, pauseOverlay, codexOverlay;
        object modalFor;
        bool ended;
        /// <summary>이번 전투가 최종 보스(아멜칸토) 전투였음 · 이겨서 나유시우스가 처음 합류했음</summary>
        bool finalBattle, nayuJoinedNow;

        // ───────────────────────────── 시작 ─────────────────────────────
        void Start()
        {
            EnsureEventSystem();
            touch = MobileUI.Active;
            if (touch) LayoutForTouch();
            var run = nextRun;
            nextRun = null;
            if (run == null) // 파티 선택 화면을 거치지 않고 바로 열린 경우: 마지막으로 고른 저장 파티
            {
                var book = PartyStore.Load();
                run = book.Selected.IsComplete ? book.Selected.CreateRun(book.selected, BattleBootstrap.IsPrototypeScene) : RunState.NewPrototypeRun();
            }
            Battle = Battle.CreatePrototype(Random.Range(1, 1000000), run);
            auto = PartyStore.BrainFor(run.PartySlot);
            if (run.IsTutorial) TutorialPrepare(); // 덱 순서 · 리더 대기시간 · 오토 끄기 (시작 손패를 뽑기 전에)
            BuildUI();
            Subscribe();
            Battle.Start();
            if (run.IsTutorial) TutorialBegin();
            else if (!Battle.Run.IsPrototype)
                Banner(Battle.Encounter.Name, $"{(run.Challenge != null || run.Story != null ? "" : "여정 ")}{StageLabel(Battle.Run, true)} · {Battle.Encounter.Kind} 전투", UIKit.Hex(0x8C7A5A));
        }

        /// <summary>
        /// 여정의 어디쯤인지. 지도 여정이면 "3/7층" (연장전이면 "연장전 1"), 지도가 없으면 "3/5전".
        /// fighting = 지금 싸우는 중이거나 진 전투 (이긴 횟수에 아직 안 들어간 전투)
        /// </summary>
        /// <summary>
        /// 터치 조작 배치 (2026-12-07 모바일, 사용자 요청: 손패 · 리더 스킬 · 버리기를 더 크게, 모든 것이 화면 양 끝까지).
        /// 가로로 긴 휴대폰은 1920 무대 밖 좌우에 빈 폭이 생겨서, 압력계 · 일시정지 · 명부는 왼쪽 끝으로, 리더 스킬 · 버리기 · 덱 · 오토 · 콤보는 오른쪽 끝으로 붙이고
        /// 그 사이 전부를 손패가 씀. 노치 · 둥근 모서리(Screen.safeArea)는 피함
        /// </summary>
        void LayoutForTouch()
        {
            marginL = Mathf.Max(-60f, -MobileUI.SafeL);
            marginR = Mathf.Max(-60f, MobileUI.SafeR - 1920f);

            leaderK = 1.3f;   // 지름 140 → 182 (둘레 고리까지 255)
            discardR = 80f;   // 지름 104 → 160
            LeaderPos = new Vector2(1920f + marginR - 140f, 184f);
            DiscardPos = new Vector2(LeaderPos.x - LeaderDialR * leaderK - 22f - discardR, 160f);
            // 2026-12-13 사용자 요청: 덱을 버리기 버튼 위로 옮기고, 왼쪽에는 압력계만 남김.
            // 버리기 위에 아래에서부터: 드로우 막대 · "드로우 3.3초" (240 ~ 306) → 덱 더미 (310 ~ 434) → 소멸 장수 (있을 때만)
            deckD = 124f;
            DeckPos = new Vector2(DiscardPos.x, 374f);
            gaugeD = 290f;
            GaugePos = new Vector2(16f - marginL + gaugeD / 2f, 52f + gaugeD / 2f); // 아래 52 = 회복 속도 한 줄 자리
            // 손패: 압력계와 버리기 사이 전부를 씀. 카드가 적을 때는 화면 한가운데(무대 x 960, 2026-12-07 사용자 요청)에 모이고, 많아지면 넓은 쪽(왼쪽)으로 더 펼쳐짐 (HandCenter)
            handL = GaugePos.x + gaugeD / 2f + 14f;
            handR = DiscardPos.x - discardR - 24f;
            HandCenterX = 960f;
            handWidth = Mathf.Max(600f, handR - handL);
        }
        float handL, handR;

        /// <summary>손패 n장이 놓이는 가운데 x. 터치: 화면 한가운데에서 시작해, 한쪽 끝에 닿으면 남는 쪽으로 밀림. 컴퓨터는 늘 HandCenterX</summary>
        float HandCenter(int n, float spacing)
        {
            if (!touch) return HandCenterX;
            float half = (Mathf.Max(0, n - 1) * spacing + CardView.Size.x * HandScale) / 2f;
            float lo = handL + half, hi = handR - half;
            return lo > hi ? (lo + hi) / 2f : Mathf.Clamp(HandCenterX, lo, hi);
        }

        // ───────── 왼쪽 명부 (2026-12-07 사용자 요청: 이름 · HP 바도 왼쪽 칸에 / 2026-12-09: 키트 모양, PC에도) ─────────
        class RosterRow
        {
            public Unit Unit;
            public Image Plate, HpFill, ShieldFill, Face, Ring;
            public Text Name, Hp;
            public StatusIcons Icons;
            public Color RingColor;
            public readonly List<AllyMark> List = new List<AllyMark>();
        }

        /// <summary>
        /// 아군 하나에 붙은 특수상태 하나 (2026-12-15 사용자 요청: 명부에는 아이콘만, 자세한 내용은 일시정지 화면에서).
        /// Name · Detail은 일시정지 화면의 아군 상태 칸이 씀. Time = 남은 초 (시간제가 아니면 0)
        /// </summary>
        struct AllyMark
        {
            public Glyph Icon;
            public Color Col;
            public string Name, Detail;
            public float Time;
            public AllyMark(Glyph icon, Color col, string name, string detail, float time = 0f) { Icon = icon; Col = col; Name = name; Detail = detail; Time = time; }
        }

        /// <summary>아군 u에 지금 붙은 특수상태를 목록에 채움 (명부 아이콘 · 일시정지 상세가 같이 씀)</summary>
        void FillAllyMarks(Unit u, int shield, List<AllyMark> list)
        {
            var b = Battle;
            list.Clear();
            if (b.IsCpuMarked(u)) list.Add(new AllyMark(Glyph.Strike, UIKit.Hex(0x9FE0FF), "CPU 표적", $"카드 코스트 +{Battle.CpuMarkCostUp} · CPU의 다음 공격이 약점 공격(+50%)")); // CPU 표적 (2026-11-30)
            foreach (var kv in u.Statuses) // 적이 건 상태이상
                list.Add(new AllyMark(StatusGlyph(kv.Key), UIKit.StatusColor(kv.Key), UIKit.StatusName(kv.Key), AllyStatusEffect(kv.Key), kv.Value));
            if (shield > 0) list.Add(new AllyMark(Glyph.Shield, UIKit.Hex(0x6FA6E6), "보호막", $"{shield} · 체력보다 먼저 피해를 막음"));
            if (u.Barrier > 0) list.Add(new AllyMark(Glyph.Shield, UIKit.Hex(0x9FD0FF), "차폐", $"×{u.Barrier} · 다음에 받는 피해가 1 (콜스틴 방전 회로)"));
            if (u.Char.Id == CardLibrary.Cols) // 콜스틴 진공관의 부가 효과 · 전파 증폭 (2026-12-27): 다음에 쓰일 때까지 콜스틴에게 표시
            {
                if (b.AmpDraw > 0) list.Add(new AllyMark(Glyph.Bolt, UIKit.Hex(0xC6F26B), "전파 증폭", $"다음 노랑 카드의 드로우 +{b.AmpDraw}{(b.AmpCharge > 0 ? $" · 축전 +{b.AmpCharge}" : "")}", b.AmpTimer));
                if (b.RedBoost > 0f) list.Add(new AllyMark(Glyph.Strike, UIKit.CardColorOf(CardColor.Red), "빨강 진공관", $"다음에 쓰는 빨강 카드의 피해 +{ColstinProf.Pct(b.RedBoost)}"));
                if (b.BlueMul < 1f) list.Add(new AllyMark(Glyph.Shield, UIKit.CardColorOf(CardColor.Blue), "파랑 진공관", $"다음에 아군이 받는 피해 -{ColstinProf.Pct(1f - b.BlueMul)}"));
                if (b.GreenBoost > 0f) list.Add(new AllyMark(Glyph.Cross, UIKit.CardColorOf(CardColor.Green), "초록 진공관", $"다음에 아군이 받는 회복량 +{ColstinProf.Pct(b.GreenBoost)}"));
                if (b.YellowMul < 1f) list.Add(new AllyMark(Glyph.Cards, UIKit.CardColorOf(CardColor.Yellow), "노랑 진공관", $"다음에 쓰는 카드의 코스트 -{ColstinProf.Pct(1f - b.YellowMul)}"));
            }
            if (u.Hots.Count > 0)
                list.Add(new AllyMark(Glyph.Cross, UIKit.Hex(0x7FE3F0), "수복", $"×{u.Hots.Count} 지속 회복{(u.Hots.Any(h => h.ReduceDamage && h.PartyWide) && b.IsAmplified(PartyBuff.FullRepair) ? " · 받는 피해 없음" : u.Hots.Any(h => h.ReduceDamage) ? " · 받는 피해 -50%" : "")}{(u.Hots.Any(h => h.StatusImmune) ? " · 상태이상 면역" : "")}"));
            if (u.Char.Id == CardLibrary.Cast && b.Overcharge > 0) list.Add(new AllyMark(Glyph.Strike, UIKit.Hex(0xFF9A8A), "탄약 응집", $"{b.Overcharge}{(b.Overcharge >= 5 ? " · 포신 예열: 카스틸 카드 피해 +35%" : " (5 이상이면 카스틸 카드 피해 +35%)")}"));
            if (u.Char.Id == CardLibrary.Beast) list.Add(new AllyMark(Glyph.Drop, UIKit.Hex(0xE0A070), "연료 · 접목", $"연료 {b.Fuel} · 접목 {b.Graft} (접목 1당 모든 아군 피해 +1)"));
            if (u.Char.Id == CardLibrary.Luci && b.Inversion > 0) list.Add(new AllyMark(Glyph.Scales, UIKit.Hex(0xF09AD8), "반전", $"×{b.Inversion}"));
        }

        static Glyph StatusGlyph(Status s) => s == Status.Shock ? Glyph.Bolt : s == Status.Freeze ? Glyph.Snow : s == Status.Corrode ? Glyph.Drop : Glyph.Crack;

        static string AllyStatusEffect(Status s)
        {
            switch (s)
            {
                case Status.Shock: return "카드 코스트 +1";
                case Status.Freeze: return "카드를 낼 수 없음";
                case Status.Corrode: return "받는 피해 +20%";
                default: return "받는 피해 +10%";
            }
        }

        /// <summary>
        /// 명부의 특수상태 아이콘 줄 (2026-12-15): 초상 아래 왼쪽부터 차례로. 어두운 원판 + 상태 색 테두리 + 상태 색 그림.
        /// 시간제 상태는 1초 남으면 깜빡임. 칸 폭을 넘는 아이콘은 숨김 (자세한 목록은 일시정지 화면)
        /// </summary>
        sealed class StatusIcons
        {
            readonly RectTransform root;
            readonly float size, gap, width;
            readonly List<Image> discs = new List<Image>(), rings = new List<Image>(), glyphs = new List<Image>();

            public StatusIcons(Transform parent, Vector2 topLeft, float width, float size)
            {
                root = UIKit.Rect("StatusIcons", parent);
                UIKit.Place(root, topLeft, new Vector2(width, size), new Vector2(0f, 1f));
                this.size = size; this.width = width; gap = Mathf.Round(size * 0.14f);
            }

            public void Set(List<AllyMark> list)
            {
                int fit = Mathf.Max(1, Mathf.FloorToInt((width + gap) / (size + gap)));
                int n = Mathf.Min(list.Count, fit);
                while (discs.Count < n)
                {
                    var d = UIKit.Img("Mark", root, UIKit.Circle, new Color(0.05f, 0.04f, 0.035f, 0.92f));
                    d.raycastTarget = false;
                    var r = UIKit.Img("Ring", d.transform, UIKit.Ring, Color.white);
                    UIKit.Stretch(r.rectTransform); r.raycastTarget = false;
                    var g = UIKit.Img("Glyph", d.transform, null, Color.white);
                    UIKit.Stretch(g.rectTransform, size * 0.2f); g.raycastTarget = false;
                    discs.Add(d); rings.Add(r); glyphs.Add(g);
                }
                for (int i = 0; i < discs.Count; i++)
                {
                    bool on = i < n;
                    discs[i].gameObject.SetActive(on);
                    if (!on) continue;
                    var m = list[i];
                    UIKit.Place(discs[i].rectTransform, new Vector2(i * (size + gap), 0f), new Vector2(size, size), new Vector2(0f, 1f));
                    discs[i].rectTransform.anchorMin = discs[i].rectTransform.anchorMax = new Vector2(0f, 1f);
                    discs[i].rectTransform.anchoredPosition = new Vector2(i * (size + gap), 0f);
                    float a = m.Time > 0f && m.Time < 1f ? 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 9f)) : 1f;
                    var sprite = SteamIcons.Get(m.Icon);
                    if (glyphs[i].sprite != sprite) glyphs[i].sprite = sprite;
                    glyphs[i].color = new Color(m.Col.r, m.Col.g, m.Col.b, a);
                    rings[i].color = new Color(m.Col.r, m.Col.g, m.Col.b, 0.85f * a);
                }
            }
        }
        readonly List<RosterRow> roster = new List<RosterRow>();

        /// <summary>
        /// 아군마다 한 칸: 초상 + 캐릭터 고리 · (★ 리더) 이름 · 체력 숫자 / 체력 막대(보호막 포함) / 상태이상 딱지.
        /// 칸의 테두리는 그 캐릭터의 카드 테두리와 같은 모양 (SteamKit.CardLook). 막대 아래는 딱지 줄 + 빈 줄:
        /// 터치는 세 줄(딱지가 두 줄까지 차도 한 줄이 남음), PC는 두 줄 — 나중에 정보를 더 넣을 자리 (2026-12-09 사용자 요청).
        /// columns = 가로로 몇 칸씩 (터치 1 = 세로 목록, PC 2 = 2×2). 목록이 끝나는 높이를 돌려줌
        /// </summary>
        float BuildRoster(Vector2 topLeft, float w, int columns)
        {
            roster.Clear();
            // 2026-12-13 (HIG 최소 11pt = 30): 터치는 이름 · 체력 숫자 · 딱지를 전부 30으로. 그만큼 칸이 넓어지고 (BuildHud에서 폭 350),
            // 초상은 조금 줄이고, 딱지는 두 줄 (첫 줄은 초상 오른쪽부터). 리더 별은 이름 앞이 아니라 초상 위에 얹음 (이름 자리를 아낌)
            // 2026-12-15 사용자 요청: 상태는 체력 막대 밑이 아니라 초상 밑부터 차례로, 글자 없이 아이콘만 (자세한 내용은 일시정지 화면)
            bool big = touch;
            float face = big ? 48f : 44f, ringD = face * 1.28f, pad = 6f;
            int nameFont = big ? UIKit.MinFont : 17, hpFont = big ? UIKit.MinFont : 14;
            float barH = big ? 10f : 8f, barY = big ? 50f : 33f;          // 막대 가운데 (칸 위에서부터)
            float iconS = big ? 46f : 30f, iconsTop = pad + ringD + (big ? 6f : 4f);
            float rowH = iconsTop + iconS + pad, gap = 4f;
            int i = 0;
            float bottom = topLeft.y;
            foreach (var u in Battle.Allies)
            {
                if (u.Char == null) continue;
                var row = new RosterRow { Unit = u };
                float x0 = topLeft.x + (i % columns) * (w + gap), yTop = topLeft.y - (i / columns) * (rowH + gap);
                i++;
                bool leader = u.Char.Id == Battle.Leader.Id;
                var charCol = UIKit.Hex(u.Rgb);
                row.RingColor = leader ? SteamKit.BrassHi : Color.Lerp(charCol, SteamKit.Brass, 0.4f);
                var look = SteamKit.CardLook(u.Char.Id);
                look.Rivets = false; // 귀퉁이 리벳이 체력 숫자 끝과 겹쳐서 명부에서는 뺌
                row.Plate = SteamKit.Frame("Roster_" + u.Char.Id, uiLayer, look,
                    new Color(SteamKit.Soot.r, SteamKit.Soot.g, SteamKit.Soot.b, 0.8f), new Color(row.RingColor.r, row.RingColor.g, row.RingColor.b, leader ? 0.95f : 0.6f));
                var prt = row.Plate.rectTransform;
                UIKit.Place(prt, new Vector2(x0, yTop), new Vector2(w, rowH), new Vector2(0, 1));

                var faceRt = CharacterArt.Portrait(prt, u.Char, face);
                UIKit.Place(faceRt, new Vector2(pad + ringD / 2f, rowH - pad - ringD / 2f), new Vector2(face, face));
                row.Face = faceRt.GetComponent<Image>();
                row.Ring = SteamKit.PortraitRing(faceRt, u.Char.Id, row.RingColor);

                if (big && leader)
                {
                    var star = UIKit.Img("LeaderStar", prt, SteamIcons.Get(Glyph.Star), SteamKit.BrassHi);
                    UIKit.Place(star.rectTransform, new Vector2(pad + 9f, rowH - pad - 9f), new Vector2(26f, 26f));
                    UIKit.AddOutline(star, new Color(0, 0, 0, 0.9f), 1.5f);
                }

                float tx = pad + ringD + 7f, tw = w - tx - pad - 9f, nameY = rowH - (big ? 25f : 15f);
                row.Hp = UIKit.Label("Hp", prt, "", hpFont, SteamKit.Ink, TextAnchor.MiddleRight, FontStyle.Bold);
                UIKit.Place(row.Hp.rectTransform, new Vector2(tx + tw, nameY), new Vector2(tw, nameFont + 6f), new Vector2(1, 0.5f));
                row.Hp.horizontalOverflow = HorizontalWrapMode.Overflow;
                float hpW = hpFont * (big ? 4.0f : 3.7f); // "230/230"
                row.Name = UIKit.Label("Name", prt, (leader && !big ? $"<color={SteamKit.BrassHex}>★</color> " : "") + u.Name, nameFont, SteamKit.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Place(row.Name.rectTransform, new Vector2(tx, nameY), new Vector2(Mathf.Max(40f, tw - hpW), nameFont + 6f), new Vector2(0, 0.5f));
                row.Name.resizeTextForBestFit = true; row.Name.resizeTextMinSize = big ? nameFont : 12; row.Name.resizeTextMaxSize = nameFont; // 컴퓨터: 긴 이름(나유시우스)은 줄어듦
                row.Name.verticalOverflow = VerticalWrapMode.Truncate;

                var bg = UIKit.Img("HpBg", prt, null, SteamKit.Track);
                UIKit.Place(bg.rectTransform, new Vector2(tx, rowH - barY), new Vector2(tw, barH), new Vector2(0, 0.5f));
                row.HpFill = UIKit.Img("Hp", bg.transform, null, UIKit.Hex(0x5BAA6A));
                UIKit.Stretch(row.HpFill.rectTransform, 1);
                row.HpFill.rectTransform.pivot = new Vector2(0, 0.5f);
                row.ShieldFill = UIKit.Img("Shield", bg.transform, null, new Color(0.75f, 0.95f, 1f, 0.85f));
                UIKit.Stretch(row.ShieldFill.rectTransform, 1);
                row.ShieldFill.rectTransform.pivot = new Vector2(0, 0.5f);
                UIKit.GaugeTicks(bg.rectTransform, 4, 0.4f, 1f);

                // 특수상태 아이콘: 초상 아래 왼쪽 끝부터 차례로
                row.Icons = new StatusIcons(prt, new Vector2(pad + 2f, rowH - iconsTop), w - pad * 2f - 6f, iconS);
                roster.Add(row);
                bottom = yTop - rowH;
            }
            return bottom;
        }

        void RefreshRoster()
        {
            var b = Battle;
            foreach (var r in roster)
            {
                var u = r.Unit;
                int hp = impacts != null ? impacts.ShownHp(u) : u.Hp;
                int shield = impacts != null ? impacts.ShownShield(u) : u.Shield;
                bool alive = impacts != null ? impacts.ShownAlive(u) : u.Alive;
                r.HpFill.rectTransform.localScale = new Vector3(u.MaxHp > 0 ? Mathf.Clamp01((float)hp / u.MaxHp) : 0f, 1, 1);
                r.ShieldFill.rectTransform.localScale = new Vector3(u.MaxHp > 0 ? Mathf.Clamp01((float)shield / u.MaxHp) : 0f, 1, 1);
                r.Hp.text = !alive ? $"<color={SteamKit.SignalHex}>전투 불능</color>" : $"{hp}<color={SteamKit.Ink3Hex}>/{u.MaxHp}</color>";

                // 특수상태 아이콘 (상태이상 · 보호막 · 차폐 · 지속 회복 · 캐릭터 고유 수치). 이름 · 효과 · 남은 초는 일시정지 화면에
                if (alive) FillAllyMarks(u, shield, r.List); else r.List.Clear();
                r.Icons.Set(r.List);

                float dim = alive ? 1f : 0.4f;
                if (r.Face != null) r.Face.color = new Color(r.Face.color.r, r.Face.color.g, r.Face.color.b, dim);
                r.Ring.color = new Color(r.RingColor.r, r.RingColor.g, r.RingColor.b, dim);
                r.Name.color = new Color(SteamKit.Ink.r, SteamKit.Ink.g, SteamKit.Ink.b, alive ? 1f : 0.5f);
            }
        }

        /// <summary>메달(SteamKit.Medallion)을 누르는 버튼으로: 바탕이 클릭을 받고, 올리면 밝게 · 누르면 어둡게</summary>
        static Button MedalButton(SteamKit.MedalView m, UnityEngine.Events.UnityAction onClick, float hitPad = 8f)
        {
            m.Plate.raycastTarget = true;
            MobileUI.ExpandHit(m.Plate, hitPad);
            var btn = m.Root.gameObject.AddComponent<Button>();
            btn.targetGraphic = m.Plate;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(onClick);
            return btn;
        }

        static string StageLabel(RunState run, bool fighting)
        {
            if (run.Story != null) // 스토리 모드 (2026-12-02): 장 하나가 전투 하나
                return $"스토리 {Story.Chapters[run.Story.Chapter].Label}";
            if (run.Challenge != null) // 세이브 데이터 도전 (2026-12-01: 스테이지 13개, 스테이지 하나가 전투 하나)
                return $"도전 {run.Challenge.Stage + 1}/{ChallengeRun.StageCount}";
            if (run.Map != null)
                return (run.Map.Difficulty > JourneyDifficulty.Min ? $"난이도 {run.Map.Difficulty} · " : "") + // 여정 난이도 (2026-12-08)
                       (run.Map.FinalBossFight ? "최종 보스" : run.Map.Overtime > 0 ? $"연장전 {run.Map.Overtime}" : $"{run.Map.Act}막 · {run.Map.Floor}/{JourneyMap.Layers}층");
            return $"{run.BattlesWon + (fighting ? 1 : 0)}/{Encounters.JourneyLength}전";
        }

        /// <summary>파티 선택 화면에서 여정 시작</summary>
        public static void StartRun(RunState run)
        {
            nextRun = run;
            new GameObject("BattlePrototype").AddComponent<BattleView>();
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) { MobileUI.TuneEventSystem(EventSystem.current); return; } // 터치 설정이 바뀌었을 수 있어 끌기 거리는 화면마다 다시 맞춤
            var go = new GameObject("EventSystem", typeof(EventSystem));
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
            MobileUI.TuneEventSystem(go.GetComponent<EventSystem>());
        }

        int burstFxFrame = -1, burstFxCount; // 뽑히면 발동하는 카드의 반짝임: 이번 프레임에 몇 번 띄웠는지

        void Subscribe()
        {
            var b = Battle;
            b.CardEnteredHand += OnCardEnteredHand;
            b.CardOverflowed += OnCardOverflowed;
            b.CardPlayed += OnCardPlayed;
            b.CardDiscarded += c => FlyAway(c, DiscardPos, true);
            b.CardReturnedToDeck += c => FlyAway(c, DeckPos, true);
            // 뽑히면 바로 발동하는 파생 카드: 뽑을 패에서 바로 터짐. 구급 캡슐은 마리엔 이펙트 그림이 있으면 MarienFx가 캡슐을 날려서 터뜨림 (2026-11-28).
            // 최신 기관 · 밀도 증가 · 색 진공관 (2026-12-05)은 뽑을 패 위에서 그 색으로 반짝 (한 프레임에 여럿이면 6번까지만)
            b.CardBurst += c =>
            {
                if (c.Def.Owner == CardLibrary.Mari && CharacterArt.Fx(CardLibrary.Mari, "capsule") != null) return;
                if (burstFxFrame != Time.frameCount) { burstFxFrame = Time.frameCount; burstFxCount = 0; }
                if (burstFxCount++ < 6) Burst(DeckPos + new Vector2(0, 20f + burstFxCount * 6f), UIKit.CardColorOf(c.Def.Color), 10, 220f);
            };
            // 콜스틴 방전 회로: 뽑은 카드 색으로 방전. 콜스틴 이펙트 그림이 있으면 ColstinFx가 진공관 · 번개로 보여 줌 (2026-11-28)
            b.CircuitTriggered += (c, paid, target) => { if (!ColstinFx.HasArt) Burst(DeckPos + new Vector2(0, 40), UIKit.CardColorOf(c.Def.Color), paid ? 10 : 6, 260f); };
            b.CardsFused += (parts, fused) => // 이소카 연쇄 수복 5장 → 완전 수복: 5장이 새 카드가 생기는 자리로 모여듦
            {
                foreach (var p in parts) FlyAway(p, PlayCenter + new Vector2(0, 60), false);
                Burst(PlayCenter + new Vector2(0, 60), UIKit.CardColorOf(fused.Def.Color), 18, 260f);
            };
            b.UnitNote += (u, text) => impacts.Defer(u, () => Popup(u, text, u.IsEnemy ? UIKit.Hex(0xC9A8FF) : UIKit.Hex(0x9FD0FF), 20));
            b.Recycled += OnRecycled;
            b.LeaderSkillUsed += ch =>
            {
                if (GameSettings.Current.skillBanner) Banner(ch.LeaderCard.Name, $"{ch.Name} · 리더 스킬", UIKit.Hex(ch.Rgb), ch.Id); // 설정: 스킬 이름 띠 (2026-12-01)
                AddCombo(ch.LeaderCard.Name, UIKit.CardColorOf(ch.LeaderCard.Color));
                Burst(LeaderPos, UIKit.Hex(0xF2C230), 18, 260f);
                if (ch.Id != CardLibrary.Cast) AllyView(ch.Id)?.Pose("cast_skill", 1.0f, hold: true); // 리더 스킬 = 스킬 시전 동작 (필살기 SD 그림 없음, 2026-11-27). 카스틸은 CastilFx가 정함 (11-29)
                rosettaFx.OnCardPlayed(ch.LeaderCard);
                marienFx.OnCardPlayed(ch.LeaderCard);
                colstinFx.OnCardPlayed(ch.LeaderCard);
                castilFx.OnCardPlayed(ch.LeaderCard);
            };
            b.UltimateUsed += def => { if (GameSettings.Current.skillBanner) Banner(def.Name, $"{CardView.OwnerName(def.Owner)} · 필살기", UIKit.CardColorOf(def.Color), def.Owner); };
            b.EpiphanyTriggered += OnEpiphany;
            b.FlashTriggered += (trigger, reward) =>
            {
                var col = UIKit.Hex(0x7FE3F0);
                CenterBanner($"발현!  {reward.Name} 획득", col);
                Burst(new Vector2(960, 740), col, 30, 380f);
            };
            b.DivineChosen += (def, kind) => Toast($"{def.Name}: 초강화 [{DivineName(kind)}]", UIKit.Hex(0xFF8CF0));
            // 피해 · 회복 · 보호막 · 상태 · 쓰러짐은 이펙트가 닿는 순간에 보임 (ImpactGate, 2026-11-28). 적의 공격처럼 카드 밖에서 생긴 건 바로
            b.Damaged += (u, dmg, weak) => impacts.Defer(u, () => OnDamaged(u, dmg, weak));
            b.Healed += (u, heal, toShield) => impacts.Defer(u, () =>
            {
                if (!GameSettings.Current.damageNumbers) return; // 설정: 피해 · 회복 숫자 (2026-12-01)
                if (heal > 0) Popup(u, $"+{heal}", UIKit.Hex(0x6BFF9E), 28);
                if (toShield > 0) Popup(u, $"과잉 회복 → 보호막 +{toShield}", UIKit.Hex(0xBFF3FF), 20);
            });
            b.Shielded += (u, amt) => impacts.Defer(u, () => { if (GameSettings.Current.damageNumbers) Popup(u, $"+{amt}", UIKit.Hex(0xBFF3FF), 22, 0f, Glyph.Shield); }); // 보호막 = 방패 아이콘 + 양 (2026-12-18)
            b.StatusApplied += (u, s) => impacts.Defer(u, () => Popup(u, UIKit.StatusName(s), UIKit.StatusColor(s), 20));
            b.UnitDied += u => impacts.Defer(u, () => Popup(u, u.IsEnemy ? "격파!" : "전투 불능", u.IsEnemy ? UIKit.Hex(0xFFD36B) : UIKit.Hex(0xFF6B6B), 34), died: true);
            b.EnemyActed += OnEnemyActed;
            b.Toast += msg => Toast(msg, Color.white);
            b.Ended += OnEnded;
            b.WaveIncoming += OnWaveIncoming;
            b.WaveStarted += w => BuildEnemies(true);
            // 최종 보스 (아멜칸토): 손패 소멸 예고 → 경고 글자(UpdatePurgeWarn)가 사라지고 1초 뒤 손패가 보스 쪽으로 빨려 들어가며 사라짐
            b.HandPurgeWarned += (e, sec) => Burst(UnitPos(e), UIKit.Hex(0xFF5A6E), 24, 360f);
            b.HandPurged += (e, cards) =>
            {
                var to = UnitPos(e);
                foreach (var c in cards) FlyAway(c, to, false);
                Burst(to, UIKit.Hex(0xC060FF), 30, 420f);
            };
        }

        // ───────────────────────────── UI 구성 ─────────────────────────────
        void BuildUI()
        {
            var cgo = new GameObject("BattleCanvas", typeof(RectTransform));
            canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            cgo.AddComponent<GraphicRaycaster>();
            cgo.transform.SetParent(transform, false);

            var bg = UIKit.Img("Background", cgo.transform, null, UIKit.Neutral(0x0C0E14));
            UIKit.Stretch(bg.rectTransform);

            stage = UIKit.Rect("Stage", cgo.transform);
            stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
            stage.pivot = Vector2.zero;
            stage.sizeDelta = new Vector2(1920, 1080);
            stage.anchoredPosition = new Vector2(-960, -540);
            ScreenWipe.Play(cgo.transform); // 전투가 뜰 때 증기 전환 (2026-12-04). 층은 stage 아래에 생기므로 이 막이 언제나 맨 위

            BuildField();
            impacts = ImpactGate.Create(transform, Battle); // 캐릭터 이펙트보다 먼저 (같은 이벤트에서 타격 묶음을 먼저 열어야 이펙트가 받아 감)
            unitLayer = Layer("Units");
            if (touch) EnemyHudLayer = Layer("EnemyHud");
            fxLayer = Layer("Fx");
            // 로제타 이펙트는 Fx 맨 아래 (오버클럭 열기 테두리 위로 공통 입자 · 숫자가 보이게). 코스트 구슬은 압력계 가운데로 (2026-12-09, 압력계는 BuildHud에서 GaugePos에 생김)
            rosettaFx = RosettaFx.Create(fxLayer, Battle, () => AllyView(CardLibrary.Rose),
                c => views.TryGetValue(c.Uid, out var cv) ? cv : null, DeckPos, GaugePos);
            BuildUnits();
            // 마리엔 이펙트는 유닛 위 · HUD 아래 (캡슐이 아군 가슴에서 터지므로 토큰 · SD에 가리지 않게)
            marienFx = MarienFx.Create(Layer("MarienFx"), Battle, () => AllyView(CardLibrary.Mari),
                u => unitViews.TryGetValue(u, out var uv) ? uv : null, DeckPos);
            marienFx.Gate = impacts;
            marienFx.CardOf = c => views.TryGetValue(c.Uid, out var cv) ? cv : null; // 강화 · 필살기 카드 강조 입자 (2026-11-30)
            // 콜스틴 이펙트도 유닛 위 · HUD 아래 (번개가 적 · 아군 몸에 닿으므로). 코스트 불꽃은 로제타와 같은 코스트 숫자 자리로
            colstinFx = ColstinFx.Create(Layer("ColstinFx"), Battle, () => AllyView(CardLibrary.Cols),
                u => unitViews.TryGetValue(u, out var uv) ? uv : null, DeckPos, GaugePos);
            colstinFx.Gate = impacts;
            colstinFx.CardOf = c => views.TryGetValue(c.Uid, out var cv) ? cv : null; // 대량 발주 할인 단계 효과 (2026-11-30)
            // 카스틸 이펙트도 유닛 위 · HUD 아래 (탄 궤적 · 폭발이 적 몸에 닿고, 탄약 응집 게이지는 카스틸 아래). 전탄 발사는 stage를 흔듦
            castilFx = CastilFx.Create(Layer("CastilFx"), Battle, () => AllyView(CardLibrary.Cast),
                u => unitViews.TryGetValue(u, out var uv) ? uv : null, c => views.TryGetValue(c.Uid, out var cv) ? cv : null,
                stage, DeckPos, LeaderPos);
            castilFx.LeaderButton = () => leaderButtonRt;
            castilFx.Gate = impacts;
            uiLayer = Layer("UI");
            BuildHud();
            pauseLayer = Layer("Pause");   // 일시정지 화면은 손패 아래에 깔려서 손패는 계속 만질 수 있음
            cutin = CutinView.Create(Layer("Cutin"));   // 컷인은 전장 · HUD 위, 손패 아래 (집은 카드가 컷인 위에 보임)
            handLayer = Layer("Hand");
            flyLayer = Layer("Fly");
            BuildOverlayUi();
            modalLayer = Layer("Modal");
        }

        RectTransform Layer(string name)
        {
            var rt = UIKit.Rect(name, stage);
            UIKit.Stretch(rt);
            return rt;
        }

        /// <summary>
        /// 전투 배경 그림 (2026-12-04, EnemyArt.Background). 전장(화면 높이 330~1080)에 가로를 꽉 채워 깔고, 3:2 그림에서 가운데 띠만 보여 줌.
        /// 글자 · 계기 · 적이 묻히지 않게 위에 어두운 막을 덮고, 아래쪽(선로 ~ 손패)은 예전 바닥 색으로 스며들게 함. 선로는 예전 그대로 그 위에서 움직임.
        /// 그림이 없으면 아무것도 하지 않음 → 예전 단색 하늘 · 바닥 그대로
        /// </summary>
        void BuildBackdrop(Image sky, Image horizon, Image ground)
        {
            string key = EnemyArt.BackgroundKey(Battle.Encounter, Battle.Run);
            var tex = EnemyArt.Background(key);
            if (tex == null) return;
            // 터치 (2026-12-07 사용자 참고 이미지): 배경 그림을 화면 맨 아래까지 (손패 뒤에도 전장이 보이게)
            float bottom = touch ? 0f : 330f; const float top = 1080f; float fieldH = top - bottom;
            var go = new GameObject("Backdrop", typeof(RectTransform));
            go.transform.SetParent(stage, false);
            go.transform.SetSiblingIndex(sky.transform.GetSiblingIndex());
            var raw = go.AddComponent<RawImage>();
            raw.texture = tex;
            raw.raycastTarget = false;
            UIKit.Place((RectTransform)go.transform, new Vector2(960, bottom + fieldH / 2f), new Vector2(FieldW, fieldH));
            // 그림을 폭 1920에 맞추면 (터치 · 가로로 긴 화면이면 FieldW에 맞춤) 높이는 1920 × (h/w). 그중 전장 높이만큼의 띠를 보여 줌. 그림의 땅이 시작되는 높이(EnemyArt.BackgroundHorizon, 그림마다 재어 둔 값)가 화면의 BackdropHorizonY에 오게 (전투원 발이 그 아래 땅을 딛게)
            float shownH = FieldW * tex.height / tex.width;
            float vSize = Mathf.Min(1f, fieldH / shownH);
            float vTop = Mathf.Clamp(EnemyArt.BackgroundHorizon(key) - (top - BackdropHorizonY) / shownH, 0f, 1f - vSize); // 띠의 위쪽 끝 (그림 위에서부터 0~1)
            raw.uvRect = new Rect(0f, 1f - vTop - vSize, 1f, vSize);

            sky.enabled = false;
            horizon.color = new Color(horizon.color.r, horizon.color.g, horizon.color.b, 0.08f);
            // 전체를 조금 어둡게 + 선로 아래는 예전 바닥 색으로 스며듦 (FadeUp: 아래 45%는 꽉 차 있고 위로 사라짐)
            var dim = UIKit.Img("BackdropDim", stage, null, UIKit.Neutral(0x0C0E14, BackdropDim));
            UIKit.Place(dim.rectTransform, new Vector2(960, bottom + fieldH / 2f), new Vector2(FieldW, fieldH));
            dim.transform.SetSiblingIndex(go.transform.GetSiblingIndex() + 1);
            ground.sprite = UIKit.FadeUp;
            ground.color = UIKit.Neutral(0x10131B, 0.92f);
            UIKit.Place(ground.rectTransform, new Vector2(960, bottom + 150f), new Vector2(FieldW, 300f));
        }

        /// <summary>
        /// 전장(배경 그림 · 바닥 · 선로) 폭. PC는 1920. 터치 조작이고 화면이 16:9보다 가로로 길면 (요즘 휴대폰 19.5:9 ~ 20:9)
        /// 무대 밖 좌우의 검은 띠까지 전장을 넓혀 채움 (2026-12-07 모바일). 전투원 · 손패 · HUD 배치는 1920 무대 그대로
        /// </summary>
        float FieldW => touch ? MobileUI.CanvasHalfW * 2f : 1920f;
        float fieldLeft; // 선로 침목이 다시 오른쪽으로 돌아가는 왼쪽 끝 (무대 좌표)

        /// <summary>
        /// 배경 그림의 땅이 시작되는 선이 올 화면 높이 · 그림 위에 덮는 어두운 막의 진하기.
        /// 2026-12-04: 1막 선로 · 검문소 그림을 실제 배치로 합성해 보고 맞춤 (적의 발 475~565, 아군의 발 535~595가 모두 땅 위)
        /// </summary>
        const float BackdropHorizonY = 620f, BackdropDim = 0.38f;

        void BuildField()
        {
            float fw = FieldW;
            fieldLeft = 960f - fw / 2f;
            var sky = UIKit.Img("Sky", stage, null, UIKit.Neutral(0x131826));
            UIKit.Place(sky.rectTransform, new Vector2(960, 860), new Vector2(fw, 440));
            var horizon = UIKit.Img("Horizon", stage, UIKit.Glow, new Color(0.45f, 0.35f, 0.75f, 0.18f));
            UIKit.Place(horizon.rectTransform, new Vector2(960, 700), new Vector2(Mathf.Max(2400f, fw + 480f), 260));
            var ground = UIKit.Img("Ground", stage, null, UIKit.Neutral(0x171B25));
            UIKit.Place(ground.rectTransform, new Vector2(960, 520), new Vector2(fw, 380));
            BuildBackdrop(sky, horizon, ground);

            railLayer = Layer("Rails");
            for (int i = 0; i < 2; i++)
            {
                var rail = UIKit.Img("Rail", railLayer, null, UIKit.Neutral(0x3B4152));
                UIKit.Place(rail.rectTransform, new Vector2(960, 452 + i * 26), new Vector2(fw, 4));
            }
            railTies = new RectTransform[Mathf.CeilToInt(fw / 80f) + 2]; // PC 1920 → 26개 (예전과 같음)
            for (int i = 0; i < railTies.Length; i++)
            {
                var tie = UIKit.Img("Tie", railLayer, null, UIKit.Neutral(0x262A35));
                UIKit.Place(tie.rectTransform, new Vector2(fieldLeft + i * 80f, 465), new Vector2(14, 44));
                tie.transform.SetAsFirstSibling();
                railTies[i] = tie.rectTransform;
            }

            playZone = UIKit.Img("PlayZone", stage, null, new Color(1f, 0.85f, 0.3f, 0f));
            UIKit.Place(playZone.rectTransform, new Vector2(960, (1080 + PlayLineY) / 2f - 120), new Vector2(fw, 1080 - PlayLineY - 240));
        }

        /// <summary>터치: 왼쪽 명부의 폭 (이름 · 체력 글자 30이 들어가는 350쯤부터, 긴 화면은 460까지) · 명부의 오른쪽 끝</summary>
        float RosterW
        {
            get
            {
                if (rosterW > 0f) return rosterW;
                // 가장 긴 이름(나유시우스)과 체력 숫자가 한 줄에 나란히 들어가는 폭: 초상 74 · 사이 8 · 오른쪽 여백 15 (BuildRoster와 같은 값)
                float name = Battle.Allies.Where(a => a.Char != null).Select(a => UIKit.TextWidth(a.Name, UIKit.MinFont, FontStyle.Bold)).DefaultIfEmpty(90f).Max();
                return rosterW = Mathf.Clamp(marginL + 30f, Mathf.Max(350f, 74f + name + 10f + UIKit.MinFont * 4.0f + 15f), 460f);
            }
        }
        float rosterW;
        float RosterRight => 16f - marginL + RosterW;

        void BuildUnits()
        {
            var allyPos = new[] { new Vector2(470, 590), new Vector2(330, 650), new Vector2(180, 590), new Vector2(620, 640) };
            // 터치 (2026-12-13): 맨 왼쪽 아군의 몸이 명부 오른쪽에서 시작하게 (어느 비율에서나 명부에 가리지 않음). 화면이 길면 서로 간격도 조금 넓어짐
            if (touch)
            {
                float first = allyPos.Take(Mathf.Max(1, Battle.Allies.Count)).Min(p => p.x), k = 1f + Mathf.Max(0f, marginL) / 1600f;
                // 16:9처럼 좁은 화면에서 적이 4기 이상 나오는 전투: 이름표 세 묶음이 나란히 들어가게 아군이 조금 모여 섬
                if (marginR < 150f && Enumerable.Range(0, Battle.WaveCount).Any(w => Battle.Encounter.WaveUnits(w).Count >= 4)) k = 0.86f;
                for (int i = 0; i < allyPos.Length; i++) allyPos[i].x = RosterRight + 106f + (allyPos[i].x - first) * k;
            }
            for (int i = 0; i < Battle.Allies.Count; i++)
                unitViews[Battle.Allies[i]] = UnitView.Create(this, unitLayer, Battle.Allies[i], UnitSpot(allyPos[i % allyPos.Length], 110), UnitSize(110));

            BuildEnemies(false);
        }

        /// <summary>지금 웨이브의 적을 세움. 앞 웨이브의 적은 치움. enter = 오른쪽 밖에서 미끄러져 들어옴</summary>
        void BuildEnemies(bool enter)
        {
            foreach (var old in unitViews.Where(kv => kv.Key.IsEnemy).ToList())
            {
                if (old.Value != null) Destroy(old.Value.gameObject);
                unitViews.Remove(old.Key);
            }
            var enemyPos = EnemyPositions(Battle.Enemies);
            int n = Battle.Enemies.Count;
            var spots = new Vector2[n];
            var sizes = new float[n];
            var upper = new bool[n]; // 터치: 이름표가 위 칸에 있는 적 (뒷줄)
            if (touch) TouchEnemySpots(enemyPos, spots, sizes, upper);
            else for (int i = 0; i < n; i++) { spots[i] = enemyPos[i]; sizes[i] = EnemySize(Battle.Enemies[i]); }
            foreach (int i in Enumerable.Range(0, n).OrderBy(i => upper[i] ? 0 : 1)) // 뒷줄부터 그려서 앞줄이 앞에 보이게
            {
                var e = Battle.Enemies[i];
                var view = UnitView.Create(this, unitLayer, e, spots[i], sizes[i]);
                unitViews[e] = view;
                if (enter) view.EnterFrom(new Vector2(760f + i * 140f, 0f), 0.5f + i * 0.1f);
            }
            if (touch) LayoutEnemyHuds(upper);
        }

        // ───────── 터치: 적이 설 자리와 이름표 자리 (2026-12-13) ─────────
        // 이름표 묶음(딱지 · 게이지 · 체력 · 이름 · 공격 예고)은 폭 260 ~ 300 · 높이 155 ~ 237이라 몸보다 훨씬 큼.
        // 3기까지는 옆으로 나란히, 4 ~ 6기는 위 칸(뒷줄)과 아래 칸(앞줄) 두 층으로 나눠서 어느 묶음도 서로 · 위쪽 막대와 겹치지 않게 함
        const float HudSplitY = 714f;               // 아래 칸과 위 칸의 경계
        const float BackFeet = 520f, MidFeet = 414f, FrontFeet = 300f, BossFeet = 290f;
        /// <summary>콤보 · 즉시 피해 숫자 자리의 오른쪽 끝 (터치: 아군 머리 위. 오른쪽은 적 이름표가 씀)</summary>
        float ComboRight => RosterRight + 460f;

        /// <summary>이름표가 넘지 않을 위 끝: 적 체력 막대와 웨이브 칸 아래, 오른쪽 끝에서는 오토 스위치 아래</summary>
        float HudCeiling(float x0, float x1)
        {
            float y = x1 > 1920f + marginR - 16f - 276f - 6f ? 954f : 1066f;
            return x1 > 500f && x0 < 1420f ? Mathf.Min(y, 978f) : y;
        }

        void TouchEnemySpots(Vector2[] pc, Vector2[] spots, float[] sizes, bool[] upper)
        {
            var es = Battle.Enemies;
            int n = es.Count;
            void Put(int i, float x, float feet, float headMax)
            {
                float full = UnitSize(EnemySize(es[i])), s = Mathf.Clamp((headMax - feet) / UnitView.HeadPerSize(es[i]), full * 0.75f, full);
                sizes[i] = s;
                spots[i] = new Vector2(x, feet + s / 2f);
            }
            if (n < UnitView.FoldTraitAt)
            {
                // 오른쪽 여백만큼 펼침 (맨 왼쪽 적은 조금, 오른쪽 적일수록 많이 → 서로 간격도 넓어짐). 그다음 버리기 위의 덱 자리를 비켜 세움
                for (int i = 0; i < n; i++)
                    pc[i].x += marginR * Mathf.Lerp(0.35f, 0.9f, Mathf.InverseLerp(1105f, 1800f, pc[i].x));
                if (Battle.Rules != null && n == 1) pc[0].x = RuleIconRight + 175f; // 규칙 아이콘 줄의 오른쪽
                for (int i = 0; i < n; i++) pc[i].x = ClearOfDeck(pc, i, EnemySize(es[i]));
                for (int i = 0; i < n; i++)
                {
                    float feet = pc[i].y - EnemySize(es[i]) / 2f - TouchUnitDrop;
                    if (es[i].IsBoss) feet = Mathf.Min(feet, 300f);
                    Put(i, pc[i].x, feet, 978f - UnitView.HudHeightGuess(es[i])); // 큰 적은 이름표가 들어갈 만큼만 작게
                }
                return;
            }
            // 4 ~ 6기: 뒷줄 = 보스 · 정예부터 절반(올림), 앞줄 = 나머지. 보스는 오른쪽 끝
            int back = (n + 1) / 2, boss = es.FindIndex(e => e.IsBoss);
            var byBig = Enumerable.Range(0, n).OrderByDescending(i => EnemySize(es[i])).ThenBy(i => i).ToList();
            var top = byBig.Take(back).OrderBy(i => i == boss ? 1 : 0).ToList();
            var low = byBig.Skip(back).OrderBy(i => i).ToList();
            float xl = 1090f + 0.35f * marginR, xr = 1710f + 0.9f * marginR, step = (xr - xl) / Mathf.Max(1, top.Count - 1);
            for (int k = 0; k < top.Count; k++)
            {
                int i = top[k];
                upper[i] = true;
                float feet = es[i].IsBoss ? BossFeet : es[i].IsElite ? MidFeet : BackFeet;
                Put(i, xl + step * k, feet, HudSplitY + 28f);
            }
            for (int k = 0; k < low.Count; k++)
            {
                float x = boss >= 0 ? Mathf.Lerp(xl + 80f, xr - 70f, low.Count == 1 ? 0.5f : k / (float)(low.Count - 1)) // 보스 앞은 비켜서
                    : xl + step * k + (low.Count < top.Count ? step / 2f : Mathf.Min(step / 2f, 1920f + marginR - 118f - xr));
                // 버리기 위의 덱과 겹치면 가까운 쪽으로 비킴
                float need = deckD / 2f + 12f + UnitSize(EnemySize(es[low[k]])) / 2f;
                if (Mathf.Abs(x - DeckPos.x) < need) x = DeckPos.x + (x < DeckPos.x ? -need : need);
                Put(low[k], x, FrontFeet, HudSplitY);
            }
        }

        /// <summary>적 이름표 묶음의 자리를 정함: 같은 칸에서는 머리 위를 지키면서 서로 닿지 않을 만큼만 옆으로 벌림</summary>
        void LayoutEnemyHuds(bool[] upper)
        {
            bool two = Battle.Enemies.Count >= UnitView.FoldTraitAt;
            float right = MobileUI.SafeR - 8f;
            float allyRight = Battle.Allies.Where(a => unitViews.ContainsKey(a)).Select(a => unitViews[a].HomePos.x + 62f).DefaultIfEmpty(900f).Max();
            for (int band = 0; band < 2; band++)
            {
                bool up = band == 1;
                var row = Battle.Enemies.Where((e, i) => upper[i] == up).Select(e => unitViews[e]).OrderBy(v => v.HomePos.x).ToList();
                if (row.Count == 0) continue;
                const float gap = 8f;
                float left = Battle.Rules != null ? RuleIconRight + 10f : up ? ComboRight + 8f : allyRight, room = right - left - gap * (row.Count - 1);
                bool wide = row.Sum(v => v.HudWide) <= room;
                var w = row.Select(v => wide ? v.HudWide : v.HudNarrow).ToArray();
                if (w.Length == 1) w[0] = Mathf.Clamp(2f * Mathf.Min(row[0].HomePos.x - left, right - row[0].HomePos.x), row[0].HudNarrow, w[0]); // 혼자면 폭보다 머리 바로 위를 지킴
                if (w.Sum() > room) left = right - w.Sum() - gap * (row.Count - 1);
                else if (!wide) for (int i = 0; i < w.Length; i++) w[i] += Mathf.Min((room - row.Sum(v => v.HudNarrow)) / w.Length, Mathf.Max(0f, row[i].HudWide - w[i])); // 남는 폭은 공격 예고에
                var x = SpreadRow(row.Select(v => v.HomePos.x).ToArray(), w, gap, left, right);
                for (int i = 0; i < row.Count; i++)
                {
                    float ceiling = HudCeiling(x[i] - w[i] / 2f, x[i] + w[i] / 2f);
                    row[i].SetHudSpot(x[i], up ? Mathf.Max(HudSplitY + 2f, row[i].HeadY) : row[i].HeadY, two && !up ? HudSplitY : ceiling, w[i]);
                }
            }
        }

        /// <summary>폭 w인 칸들을 원하는 가운데(want, 왼쪽부터)에서 되도록 조금만 옮겨 서로 gap 이상 떨어지게 함. left ~ right 안에서</summary>
        static float[] SpreadRow(float[] want, float[] w, float gap, float left, float right)
        {
            int n = want.Length;
            var start = new List<int>(); var sum = new List<float>(); var count = new List<int>();
            var off = new float[n]; // 첫 칸의 가운데에서 이 칸의 가운데까지 (모두 붙였을 때)
            for (int i = 1; i < n; i++) off[i] = off[i - 1] + (w[i - 1] + w[i]) / 2f + gap;
            for (int i = 0; i < n; i++)
            {
                start.Add(i); sum.Add(want[i] - off[i]); count.Add(1);
                while (start.Count > 1 && sum[start.Count - 2] / count[start.Count - 2] >= sum[start.Count - 1] / count[start.Count - 1]) // 붙은 칸끼리는 한 덩어리로, 평균 자리에
                {
                    int a = start.Count - 2;
                    sum[a] += sum[a + 1]; count[a] += count[a + 1];
                    start.RemoveAt(a + 1); sum.RemoveAt(a + 1); count.RemoveAt(a + 1);
                }
            }
            float lo = left + w[0] / 2f, hi = right - w[n - 1] / 2f - off[n - 1];
            var x = new float[n];
            for (int c = 0; c < start.Count; c++)
                for (int i = start[c]; i < start[c] + count[c]; i++) x[i] = Mathf.Clamp(sum[c] / count[c], lo, Mathf.Max(lo, hi)) + off[i];
            return x;
        }

        // ───────── 터치: 접은 특성의 전체 설명 (적을 누르면, 2026-12-13) ─────────
        RectTransform enemyInfo;
        Unit enemyInfoUnit;
        float enemyInfoUntil;

        /// <summary>적을 누르면 그 적의 특성 설명을 아군 머리 위 빈자리에 보여 줌. 같은 적을 다시 누르거나 칸을 누르면 닫히고, 8초 뒤 저절로 닫힘</summary>
        public void ShowEnemyInfo(Unit u)
        {
            bool same = enemyInfo != null && enemyInfoUnit == u;
            if (enemyInfo != null) Destroy(enemyInfo.gameObject);
            enemyInfo = null;
            if (u == null || same) return;
            enemyInfoUnit = u;
            enemyInfoUntil = Time.unscaledTime + 8f;
            float w = ComboRight - RosterRight - 12f;
            var plate = SteamKit.Frame("EnemyInfo", uiLayer, SteamKit.PanelLook("툴팁"), new Color(SteamKit.Soot.r, SteamKit.Soot.g, SteamKit.Soot.b, 0.96f), SteamKit.Brass);
            enemyInfo = plate.rectTransform;
            var title = UIKit.Label("Title", enemyInfo, $"{u.Name} <color=#D8B0FF>특성</color>", UIKit.MinFont, SteamKit.Ink, TextAnchor.UpperLeft, FontStyle.Bold);
            var body = UIKit.Label("Body", enemyInfo, Encounters.GimmickDesc(u.Gimmick), UIKit.MinFont, SteamKit.Ink, TextAnchor.UpperLeft);
            body.rectTransform.sizeDelta = new Vector2(w - 44f, 0f);
            float bh = body.preferredHeight + 4f, h = bh + 84f;
            UIKit.Place(enemyInfo, new Vector2(RosterRight + 12f, 968f), new Vector2(w, h), new Vector2(0f, 1f));
            UIKit.Place(title.rectTransform, new Vector2(22f, h - 18f), new Vector2(w - 44f, 42f), new Vector2(0f, 1f));
            UIKit.Place(body.rectTransform, new Vector2(22f, h - 64f), new Vector2(w - 44f, bh), new Vector2(0f, 1f));
            plate.raycastTarget = true;
            var close = plate.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(() => ShowEnemyInfo(null));
        }

        void UpdateEnemyInfo()
        {
            if (enemyInfo == null) return;
            if (userPaused) { enemyInfoUntil += Time.unscaledDeltaTime; return; }
            if (Time.unscaledTime > enemyInfoUntil || ended || !enemyInfoUnit.Alive || !Battle.Enemies.Contains(enemyInfoUnit)) ShowEnemyInfo(null);
        }

        /// <summary>
        /// 터치 (2026-12-13): 덱 더미가 버리기 위로 올라와서, 거기에 겹치는 적은 덱의 왼쪽이나 오른쪽 (리더 스킬 다이얼 위) 중 가까운 쪽으로 비켜 세움.
        /// 몸과 머리 위 이름 · 체력 묶음(폭 220 · 높이 150)을 따로 봄. 그 자리에 다른 적이 이미 서 있으면 반대쪽으로. all = 컴퓨터 배치의 몸 가운데
        /// </summary>
        float ClearOfDeck(Vector2[] all, int me, float size)
        {
            float x = all[me].x, y = all[me].y;
            float body = size * TouchUnitK, feet = UnitSpot(new Vector2(x, y), size).y - body / 2f, head = feet + body;
            float deckHalf = deckD / 2f + 12f, deckBot = DiscardPos.y + discardR, deckTop = DeckPos.y + deckD / 2f;
            float need = 0f;
            if (feet < deckTop && head > deckBot) need = body / 2f;
            if (head < deckTop && head + 150f > deckBot) need = Mathf.Max(need, 110f);
            if (need <= 0f || Mathf.Abs(x - DeckPos.x) >= deckHalf + need) return x;
            float left = DeckPos.x - deckHalf - need, right = DeckPos.x + deckHalf + need;
            bool fits = right + need <= 1920f + marginR + 20f;
            float Crowd(float at) // 같은 줄의 다른 적과 200보다 가까우면 그만큼 벌점
            {
                float worst = 0f;
                for (int k = 0; k < all.Length; k++)
                    if (k != me && Mathf.Abs(all[k].y - y) < 130f) worst = Mathf.Max(worst, 200f - Mathf.Abs(all[k].x - at));
                return worst * 3f;
            }
            return fits && right - x + Crowd(right) <= x - left + Crowd(left) + 60f ? right : left;
        }

        static float EnemySize(Unit e) => e.IsBoss ? 220 : e.IsElite ? 150 : 90;

        /// <summary>
        /// 적이 설 자리 (몸의 가운데). 3기까지는 예전 그대로 (여정의 웨이브).
        /// 4기부터 (세이브 데이터 도전, 2026-12-01: 한 웨이브에 4~6기)는 두 줄로: 보스는 오른쪽 끝에 혼자 서고, 나머지는 뒷줄(위) · 앞줄(아래)에 엇갈려 섬.
        /// 이름 · 체력 막대가 겹치지 않게 큰 적(정예)부터 뒷줄에 세우고, 앞줄은 뒷줄 사이사이에 옴
        /// </summary>
        static Vector2[] EnemyPositions(List<Unit> enemies)
        {
            int n = enemies.Count;
            var pos = new Vector2[n];
            if (n <= 3)
            {
                var three = new[] { new Vector2(1170, 560), new Vector2(1420, 610), new Vector2(1680, 520) };
                for (int i = 0; i < n; i++) pos[i] = three[i];
                return pos;
            }
            const float backFeet = 665f, frontFeet = 470f; // 줄마다 발이 닿는 높이
            int boss = enemies.FindIndex(e => e.IsBoss);
            float left = 1105f, right = boss >= 0 ? 1500f : 1800f;
            if (boss >= 0) pos[boss] = new Vector2(1705f, 480f + EnemySize(enemies[boss]) / 2f);
            var rest = Enumerable.Range(0, n).Where(i => i != boss).OrderByDescending(i => EnemySize(enemies[i])).ThenBy(i => i).ToList();
            int back = (rest.Count + 1) / 2, front = rest.Count - back;
            float step = (right - left) / Mathf.Max(1, back + front - 1);
            // 뒷줄은 짝수 칸, 앞줄은 홀수 칸: 옆줄의 적과 가로로 한 칸씩 어긋남. 뒷줄은 큰 적부터 왼쪽에 (오른쪽 끝의 보스와 떨어지게)
            var backIdx = rest.Take(back).ToList();
            var frontIdx = rest.Skip(back).OrderBy(i => i).ToList();
            for (int k = 0; k < backIdx.Count; k++)
                pos[backIdx[k]] = new Vector2(left + step * (k * 2), backFeet + EnemySize(enemies[backIdx[k]]) / 2f);
            for (int k = 0; k < frontIdx.Count; k++)
                pos[frontIdx[k]] = new Vector2(left + step * (k * 2 + 1), frontFeet + EnemySize(enemies[frontIdx[k]]) / 2f);
            return pos;
        }

        void BuildHud()
        {
            // ── 위쪽 줄 (설계안 04 전투 HUD): 왼쪽 끝 일시정지 · 가운데 웨이브 / 층 / 시간 + 적 체력 · 오른쪽 끝 오토 스위치 ──
            // 전투 화면에는 일시정지 · 오토 두 개만 (2026-11-27). 오토 설정 · 조작법 · 전체 카드 · 기여도는 일시정지 화면에서
            float topY = touch ? 1010f : 1032f;
            pauseD = touch ? 112f : 76f; // 터치: 누르는 곳 최소 97 (44pt)
            pausePos = new Vector2(16f - marginL + pauseD / 2f, topY);
            var pause = SteamKit.Medallion(uiLayer, Medal.Ticket, SteamIcons.Get(Glyph.Pause), SteamKit.Track, pauseD, "Pause");
            UIKit.Place(pause.Root, pausePos, new Vector2(pauseD, pauseD));
            MedalButton(pause, () => { Deselect(); userPaused = !userPaused; });

            // 오토: 손잡이가 좌우로 움직이는 스위치 (2026-12-09 사용자 요청). 태엽 열쇠 + "오토" + 스위치, 켜지면 청록
            autoSize = touch ? new Vector2(276f, 100f) : new Vector2(236f, 64f);
            autoPos = new Vector2(1920f + marginR - 16f - autoSize.x / 2f, topY);
            autoPlate = SteamKit.Frame("Auto", uiLayer, FrameLook.Mix(Corner.Chamfer, 12f, Corner.Round, -1f, Corner.Chamfer, 12f, Corner.Round, -1f, 2f, 1.5f, 3f),
                new Color(SteamKit.Panel.r, SteamKit.Panel.g, SteamKit.Panel.b, 0.92f), SteamKit.Brass);
            UIKit.Place(autoPlate.rectTransform, autoPos, autoSize);
            autoPlate.raycastTarget = true;
            MobileUI.ExpandHit(autoPlate, 8f);
            var autoBtn = autoPlate.gameObject.AddComponent<Button>();
            var ac = autoBtn.colors;
            ac.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            ac.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            autoBtn.colors = ac;
            autoBtn.onClick.AddListener(() => { Deselect(); if (!TutorialBlocks("오토")) autoOn = !autoOn; });
            float ah = autoSize.y, iconD = ah * 0.66f; // 2026-12-15 아이콘 크게: 0.56 → 0.66
            autoIcon = UIKit.Img("Key", autoPlate.transform, SteamIcons.Get(Glyph.WindKey), SteamKit.Ink2);
            UIKit.Place(autoIcon.rectTransform, new Vector2(18f + iconD / 2f, ah / 2f), new Vector2(iconD, iconD));
            float trackW = touch ? 84f : 62f, trackH = touch ? 42f : 30f;
            float labelX = 18f + iconD + 8f, labelW = autoSize.x - labelX - trackW - 22f - 6f;
            autoLabel = UIKit.Label("Label", autoPlate.transform, "오토", UIKit.FontSize(21, UIKit.TypeStyle.Caption1), SteamKit.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            autoLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Place(autoLabel.rectTransform, new Vector2(labelX, touch ? ah / 2f : ah / 2f + 9f), new Vector2(labelW, touch ? 40f : 28f), new Vector2(0, 0.5f));
            // PC: 지금 쓰는 오토의 이름을 아래 작은 글씨로 (터치는 일시정지 화면의 오토 설정에서)
            autoSub = UIKit.Label("Name", autoPlate.transform, "", 12, SteamKit.Ink3, TextAnchor.MiddleLeft);
            UIKit.Place(autoSub.rectTransform, new Vector2(labelX, ah / 2f - 13f), new Vector2(labelW, 18f), new Vector2(0, 0.5f));
            autoSub.horizontalOverflow = HorizontalWrapMode.Overflow; // 12보다 줄이지 않음 (HIG 최소). 긴 이름은 칸 밖으로 조금 나감
            autoSub.verticalOverflow = VerticalWrapMode.Truncate;
            autoSub.gameObject.SetActive(!touch);
            autoTrack = SteamKit.Frame("Track", autoPlate.transform, FrameLook.All(Corner.Round, -1f, 1.5f), SteamKit.Track, SteamKit.BrassDark);
            UIKit.Place(autoTrack.rectTransform, new Vector2(autoSize.x - 22f - trackW / 2f, ah / 2f), new Vector2(trackW, trackH));
            autoKnob = UIKit.Img("Knob", autoTrack.transform, UIKit.Circle, SteamKit.Ink3);
            UIKit.Place(autoKnob.rectTransform, new Vector2(trackH / 2f, trackH / 2f), new Vector2(trackH - 10f, trackH - 10f));
            autoKnobT = autoOn ? 1f : 0f;

            // 위 가운데: "웨이브 1 / 3 · 1막 3/7층 · 상대 이름 · 00:03" 한 줄, 그 아래 적 체력 막대(보스 또는 적 전체), 그 아래 웨이브 칸
            // 2026-12-13 (HIG): 터치는 한 줄 글자 30, 적 체력 숫자 30 → 막대도 그만큼 두꺼워짐 (22 → 36)
            int topFont = UIKit.FontSize(19, UIKit.TypeStyle.Caption2);
            topInfoText = UIKit.Label("TopInfo", uiLayer, "", topFont, SteamKit.Ink, TextAnchor.MiddleCenter);
            // PC는 명부가 위쪽 줄 왼쪽(일시정지 오른쪽)에 있어서 가운데 묶음의 폭을 줄임
            float bossW = touch ? 900f : 760f;
            UIKit.Place(topInfoText.rectTransform, new Vector2(960, touch ? 1058 : 1058), new Vector2(touch ? 1240f : bossW, touch ? 40 : 30));
            if (touch) topInfoText.horizontalOverflow = HorizontalWrapMode.Overflow;
            else { topInfoText.resizeTextForBestFit = true; topInfoText.resizeTextMinSize = 13; topInfoText.resizeTextMaxSize = topFont; }
            topInfoText.verticalOverflow = VerticalWrapMode.Truncate;
            UIKit.AddOutline(topInfoText, new Color(0, 0, 0, 0.9f), 1.5f);

            float bossH = touch ? 36f : 18f;
            var bossBg = UIKit.Img("BossHpBg", uiLayer, null, new Color(SteamKit.Track.r * 0.55f, SteamKit.Track.g * 0.55f, SteamKit.Track.b * 0.55f, 0.92f));
            bossBar = bossBg.rectTransform;
            UIKit.Place(bossBar, new Vector2(960, touch ? 1016 : 1028), new Vector2(bossW, bossH));
            bossHpFill = UIKit.Img("Fill", bossBg.transform, null, SteamKit.Signal); // 적 = 신호 적색 (설계안). 10칸 눈금
            bossHpFill.rectTransform.pivot = new Vector2(0, 0.5f);
            UIKit.Stretch(bossHpFill.rectTransform, 2);
            UIKit.Hairline(bossBg);
            UIKit.GaugeTicks(bossBg.rectTransform, 10);
            bossHpText = UIKit.Label("BossHp", bossBg.transform, "", UIKit.FontSize(14, UIKit.TypeStyle.Caption2), SteamKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(bossHpText.rectTransform);
            bossHpText.horizontalOverflow = HorizontalWrapMode.Overflow;
            bossHpText.verticalOverflow = VerticalWrapMode.Overflow;
            UIKit.AddOutline(bossHpText, new Color(0, 0, 0, 0.9f), 1.2f);

            // 콤보 목록 (우측)
            comboRows = new Text[touch ? 4 : 6]; // touch: rows are taller, keep 4 so the list stays above the enemy HUD
            for (int i = 0; i < comboRows.Length; i++)
            {
                var t = UIKit.Label("Combo" + i, uiLayer, "", UIKit.FontSize(22, UIKit.TypeStyle.Caption1), Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
                UIKit.Place(t.rectTransform, new Vector2(1890 + marginR, (touch ? 930 : 920) - i * (touch ? 46 : 40)), new Vector2(touch ? 640 : 380, touch ? 46 : 38), new Vector2(1, 0.5f));
                if (touch) // 터치 (2026-12-13): 오른쪽은 적 이름표가 쓰므로 아군 머리 위로
                {
                    t.alignment = TextAnchor.MiddleLeft;
                    UIKit.Place(t.rectTransform, new Vector2(RosterRight + 20f, 930f - i * 46f), new Vector2(ComboRight - RosterRight - 20f, 46f), new Vector2(0f, 0.5f));
                }
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                UIKit.AddOutline(t, new Color(0, 0, 0, 0.9f), 1.5f);
                comboRows[i] = t;
            }

            burstText = UIKit.Label("Burst", uiLayer, "", 64, Color.white, TextAnchor.MiddleRight, FontStyle.BoldAndItalic);
            UIKit.Place(burstText.rectTransform, new Vector2(touch ? ComboRight : 1890, touch ? 912 : 344), new Vector2(touch ? 300 : 600, 80), new Vector2(1, 0.5f));
            UIKit.AddOutline(burstText, new Color(0.6f, 0.1f, 0.1f, 0.9f), 3f);
            burstLabel = UIKit.Label("BurstLabel", uiLayer, "즉시 피해", UIKit.FontSize(18, UIKit.TypeStyle.Caption2), Color.white, TextAnchor.MiddleRight);
            UIKit.Place(burstLabel.rectTransform, new Vector2(touch ? ComboRight : 1890, touch ? 858 : 290), new Vector2(260, touch ? 38 : 24), new Vector2(1, 0.5f));

            // ── 코스트 압력계 (왼쪽 아래 구석) · 덱 더미 (버리기 버튼 위) ──
            gauge = PressureGauge.Create(uiLayer, GaugePos, gaugeD, (int)BattleConfig.CostSoftCap);
            gauge.RateText.supportRichText = true;

            // 덱 (2026-12-13 사용자 요청: 한눈에 덱으로 보이는 그림, 남은 장수는 적지 않음): 카드 뒷면 세 장을 비스듬히 쌓은 더미.
            // 카드가 여기서 날아 나오고 여기로 돌아감. 덱이 비면 흐려짐. 드로우 표시(남은 시간 · 차오르는 막대)는 버리기 위로 옮김
            deckStack = UIKit.Rect("Deck", uiLayer).gameObject.AddComponent<CanvasGroup>();
            deckStack.blocksRaycasts = false;
            var deckRt = (RectTransform)deckStack.transform;
            UIKit.Place(deckRt, DeckPos, new Vector2(deckD, deckD));
            float cardW = deckD * 0.60f, cardH = cardW * 136f / 96f;
            for (int i = 0; i < 3; i++)
            {
                // 아래 장부터: 뒤로 갈수록 왼쪽 위로 밀리고 조금 더 기울어짐
                float k = 2 - i;
                var rim = UIKit.Img("Card" + i, deckRt, UIKit.RoundRectSmall, i == 2 ? SteamKit.Brass : SteamKit.BrassDark, true);
                UIKit.Place(rim.rectTransform, new Vector2(deckD / 2f - k * deckD * 0.07f + deckD * 0.05f, deckD / 2f + k * deckD * 0.045f - deckD * 0.03f), new Vector2(cardW + 6f, cardH + 6f));
                rim.rectTransform.localEulerAngles = new Vector3(0, 0, 6f + k * 5f);
                var back = UIKit.Img("Back", rim.transform, UIKit.CardBack, i == 2 ? Color.white : new Color(0.62f, 0.60f, 0.58f, 1f));
                UIKit.Stretch(back.rectTransform, 3f);
            }
            // 리사이클: 나유시우스가 있을 때만 (진행도가 자원이라서). "버리기" 글 아래 한 줄
            recycleText = UIKit.Label("Recycle", uiLayer, "", UIKit.FontSize(12, UIKit.TypeStyle.Caption2), SteamKit.Ink2);
            UIKit.Place(recycleText.rectTransform, touch ? new Vector2(DiscardPos.x - 16f, 21f) : DiscardPos + new Vector2(0f, -discardR - 40f), new Vector2(touch ? 360f : 170f, touch ? 38 : 20));
            recycleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.AddOutline(recycleText, new Color(0, 0, 0, 0.85f), 1f);

            float handLeft = HandCenterX - handWidth / 2f;
            handInfoText = UIKit.Label("HandInfo", uiLayer, "", 16, SteamKit.Ink2, TextAnchor.MiddleLeft);
            UIKit.Place(handInfoText.rectTransform, new Vector2(handLeft + 6f, touch ? 418 : 318), new Vector2(700, 24), new Vector2(0, 0.5f)); // 터치: 화면을 비움 (명부 아래에 있음)
            UIKit.AddOutline(handInfoText, new Color(0, 0, 0, 0.85f), 1f);

            // ── 왼쪽 명부 + 파티 상태 ──
            buffText = UIKit.Label("Buffs", uiLayer, "", 18, Color.white, touch ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft, FontStyle.Bold);
            if (touch)
            {
                // 터치 (2026-12-07 사용자 요청: 왼쪽 빈 화면에 특수 상태 포함 전부): 일시정지 아래 ~ 압력계 위의 왼쪽 세로 칸.
                // 위에서부터 명부(BuildRoster) → 손패 정보 · 파티 상태(오버클럭 · 탄약 응집 · 연료 · 반전 …) 한 줄에 하나씩. 길어지면 칸에 맞게 글자가 줄어듦
                float w = RosterW;
                float listBottom = BuildRoster(new Vector2(16 - marginL, topY - pauseD / 2f - 10f), w, 1);
                float buffBottom = GaugePos.y + gaugeD / 2f + 12f;
                UIKit.Place(buffText.rectTransform, new Vector2(16 - marginL, listBottom - 8f), new Vector2(w, Mathf.Max(60f, listBottom - 8f - buffBottom)), new Vector2(0, 1));
                buffText.fontSize = 17;
                buffText.lineSpacing = 1.05f;
                buffText.resizeTextForBestFit = true; buffText.resizeTextMinSize = 11; buffText.resizeTextMaxSize = 17;
                buffText.verticalOverflow = VerticalWrapMode.Truncate;
            }
            else
            {
                // PC: 명부는 위쪽 줄 왼쪽에 2×2 (일시정지 오른쪽 ~ 적 체력 막대 왼쪽, 아군 머리보다 위), 파티 상태는 손패 아래 한 줄 (예전 코스트 막대 자리)
                BuildRoster(new Vector2(pausePos.x + pauseD / 2f + 10f, 1072f), 232f, 2);
                UIKit.Place(buffText.rectTransform, new Vector2(handLeft + 6f, 30), new Vector2(handWidth - 12f, 44), new Vector2(0, 0.5f));
                buffText.fontSize = 17;
                buffText.resizeTextForBestFit = true; buffText.resizeTextMinSize = 11; buffText.resizeTextMaxSize = 17;
                buffText.verticalOverflow = VerticalWrapMode.Truncate;
            }
            UIKit.AddOutline(buffText, Color.black, 1f);
            buffText.gameObject.SetActive(ShowPartyStatus);

            // ── 오른쪽 아래: 버리기 (육각 볼트 메달 + 쓰레기통) · 리더 스킬 다이얼 ──
            float dD = discardR * 2f;
            discardMedal = SteamKit.Medallion(uiLayer, Medal.HexNut, SteamIcons.Get(Glyph.Bin), SteamKit.Copper, dD, "Discard");
            UIKit.Place(discardMedal.Root, DiscardPos, new Vector2(dD, dD));
            MedalButton(discardMedal, OnDiscardButton, 10f).transition = Selectable.Transition.None; // 색은 쿨다운에 따라 매 프레임 정함
            // 쿨다운: 어두운 막이 시계 방향으로 걷히고 가운데에 남은 초
            discardCdFill = UIKit.Img("Cd", discardMedal.Root, UIKit.Circle, new Color(0.05f, 0.04f, 0.03f, 0.74f));
            UIKit.Stretch(discardCdFill.rectTransform, dD * 0.1f);
            discardCdFill.type = Image.Type.Filled;
            discardCdFill.fillMethod = Image.FillMethod.Radial360;
            discardCdFill.fillOrigin = (int)Image.Origin360.Top;
            discardCdText = UIKit.Label("CdText", discardMedal.Root, "", touch ? 47 : 30, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(discardCdText.rectTransform);
            UIKit.AddOutline(discardCdText, new Color(0, 0, 0, 0.9f), 2f);
            // 버린 패 장수: 오른쪽 위 작은 딱지
            float badgeD = Mathf.Max(34f, dD * (touch ? 0.39f : 0.34f)); // 터치 62: 숫자가 31
            var badge = UIKit.Img("CountBadge", discardMedal.Root, UIKit.Circle, SteamKit.Soot);
            UIKit.Place(badge.rectTransform, new Vector2(dD * 0.88f, dD * 0.86f), new Vector2(badgeD, badgeD));
            var badgeRim = UIKit.Img("Rim", badge.transform, SteamKit.Bezel, SteamKit.Brass);
            UIKit.Stretch(badgeRim.rectTransform, -1f);
            discardCountText = UIKit.Label("Count", badge.transform, "0", Mathf.RoundToInt(badgeD * 0.5f), SteamKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(discardCountText.rectTransform);
            discardLabel = UIKit.Label("Label", uiLayer, "버리기", UIKit.FontSize(16, UIKit.TypeStyle.Caption2), SteamKit.Ink2);
            UIKit.Place(discardLabel.rectTransform, DiscardPos + new Vector2(0, -discardR - (touch ? 22f : 16f)), new Vector2(220, touch ? 38 : 26));
            UIKit.AddOutline(discardLabel, new Color(0, 0, 0, 0.85f), 1f);

            // 드로우 표시 (2026-12-13 사용자 요청: 덱 아래에 있던 것을 버리기 위로): 다음 자연 드로우까지 차오르는 막대 + "드로우 3.3초".
            // 손패 한도에 걸려 멈추면 주황으로 깜빡임. 그 위에 소멸된 장수 (1장 이상일 때만). 드로우 표시 바로 위가 덱이라 덱 위에
            int drawFont = UIKit.FontSize(14, UIKit.TypeStyle.Caption2);
            float drawBarW = touch ? 190f : 96f, drawBarH = touch ? 10f : 6f;
            drawBarPos = DiscardPos + new Vector2(0, discardR + (touch ? 18f : 12f));
            var drawBg = UIKit.Img("DrawBar", uiLayer, null, new Color(SteamKit.Track.r * 0.6f, SteamKit.Track.g * 0.6f, SteamKit.Track.b * 0.6f, 0.92f));
            UIKit.Place(drawBg.rectTransform, drawBarPos, new Vector2(drawBarW, drawBarH));
            UIKit.Hairline(drawBg, 0.7f);
            deckFill = UIKit.Img("Fill", drawBg.transform, null, SteamKit.Copper);
            UIKit.Stretch(deckFill.rectTransform, 1f);
            deckFill.type = Image.Type.Filled;
            deckFill.fillMethod = Image.FillMethod.Horizontal;
            deckFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            deckFill.sprite = UIKit.RoundRectSmall; // Filled는 스프라이트가 있어야 채움 양이 먹음
            drawTimerText = UIKit.Label("DrawTimer", uiLayer, "", drawFont, SteamKit.CopperHi, TextAnchor.MiddleCenter, FontStyle.Bold);
            drawTextH = drawFont + 8f;
            UIKit.Place(drawTimerText.rectTransform, drawBarPos + new Vector2(0, drawBarH / 2f + 3f + drawTextH / 2f), new Vector2(260, drawTextH));
            drawTimerText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.AddOutline(drawTimerText, new Color(0, 0, 0, 0.9f), 1.2f);
            exhaustText = UIKit.Label("Exhaust", uiLayer, "", UIKit.FontSize(13, UIKit.TypeStyle.Caption2), SteamKit.Ink3);
            UIKit.Place(exhaustText.rectTransform, DeckPos + new Vector2(0f, deckD / 2f + (touch ? 22f : 13f)), new Vector2(220, drawTextH));
            UIKit.AddOutline(exhaustText, new Color(0, 0, 0, 0.85f), 1f);

            // 리더 스킬 다이얼
            leaderGlow = UIKit.Img("LeaderGlow", uiLayer, UIKit.Glow, new Color(1f, 0.8f, 0.3f, 0f));
            UIKit.Place(leaderGlow.rectTransform, LeaderPos, new Vector2(270, 270) * leaderK);
            // 둘레 고리 (2026-12-09): 12칸으로 나뉜 궤도가 대기시간이 찬 만큼 위에서부터 시계 방향으로 황동색으로 차고, 그 위를 바늘이 돎.
            // 버튼보다 먼저 만들어서 버튼 · 강조 고리 아래에 깔림. 채워지는 머리 그림(leaderFill)과 같은 값을 가리킴
            float dialD = LeaderDialR * 2f * leaderK;
            var dialBack = UIKit.Img("LeaderDialBack", uiLayer, UIKit.Circle, new Color(SteamKit.Soot.r, SteamKit.Soot.g, SteamKit.Soot.b, 0.85f));
            UIKit.Place(dialBack.rectTransform, LeaderPos, new Vector2(dialD, dialD));
            var arc = SteamKit.ArcSprite(256, 0.80f, 0.95f, 360f, 12, 4f);
            var dialTrack = UIKit.Img("LeaderDialTrack", uiLayer, arc, SteamKit.Track);
            UIKit.Place(dialTrack.rectTransform, LeaderPos, new Vector2(dialD, dialD));
            leaderRingFill = UIKit.Img("LeaderDialFill", uiLayer, arc, SteamKit.Brass);
            UIKit.Place(leaderRingFill.rectTransform, LeaderPos, new Vector2(dialD, dialD));
            leaderRingFill.type = Image.Type.Filled;
            leaderRingFill.fillMethod = Image.FillMethod.Radial360;
            leaderRingFill.fillOrigin = (int)Image.Origin360.Top;
            leaderRingFill.fillClockwise = true;
            leaderNeedle = UIKit.Img("LeaderNeedle", uiLayer, UIKit.Diamond, SteamKit.Ink).rectTransform;
            UIKit.Place(leaderNeedle, LeaderPos + new Vector2(0, LeaderNeedleRadius * leaderK), new Vector2(9f, 30f) * leaderK);
            var leaderBg = UIKit.Img("Leader", uiLayer, UIKit.Circle, SteamKit.Panel);
            UIKit.Place(leaderBg.rectTransform, LeaderPos, new Vector2(140, 140) * leaderK);
            leaderBg.raycastTarget = true;
            leaderButtonRt = leaderBg.rectTransform;
            // 2026-12-03 사용자 요청: 필살기가 리더 스킬이 되면 버튼 안에 필살기 카드 원화의 머리(icon_leader)를 넣음.
            // 어두운 머리 위에 밝은 머리가 대기시간만큼 시계 방향으로 채워짐 (예전의 캐릭터 색 원 대신). 그림이 없는 캐릭터는 예전 그대로.
            // 밝은 머리는 어두운 머리의 자식이라 버튼의 첫째 자식은 여전히 하나 (CastilFx가 그 바로 위에 불티 층을 끼움)
            var leaderFace = CharacterArt.IconLeader(Battle.Leader.Id);
            leaderHasFace = leaderFace != null;
            if (leaderHasFace)
            {
                var faceDim = UIKit.Img("FaceDim", leaderBg.transform, leaderFace, new Color(0.32f, 0.32f, 0.38f, 1f));
                UIKit.Stretch(faceDim.rectTransform, 6);
                leaderFill = UIKit.Img("Fill", faceDim.transform, leaderFace, Color.white);
                UIKit.Stretch(leaderFill.rectTransform);
            }
            else
            {
                leaderFill = UIKit.Img("Fill", leaderBg.transform, UIKit.Circle, UIKit.Hex(Battle.Leader.Rgb, 0.85f));
                UIKit.Stretch(leaderFill.rectTransform, 6);
            }
            leaderFill.type = Image.Type.Filled;
            leaderFill.fillMethod = Image.FillMethod.Radial360;
            leaderFill.fillOrigin = (int)Image.Origin360.Top;
            leaderFill.fillClockwise = true;
            var lRing = UIKit.Img("Ring", leaderBg.transform, SteamKit.Bezel, SteamKit.BrassHi);
            UIKit.Stretch(lRing.rectTransform, -2f);
            if (CardView.LeaderAccentColor(Battle.Leader.Id).HasValue)
            {
                leaderAccent = UIKit.Img("AccentRing", uiLayer, UIKit.Ring, Color.clear);
                UIKit.Place(leaderAccent.rectTransform, LeaderPos, new Vector2(156, 156) * leaderK);
                leaderAccent.raycastTarget = false;
            }
            leaderText = UIKit.Label("State", leaderBg.transform, "", touch ? 30 : 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(leaderText.rectTransform);
            UIKit.AddOutline(leaderText, Color.black, leaderHasFace ? 2f : 1.5f);
            if (leaderHasFace)
            {
                // 머리 그림이 있으면 글자(READY · 남은 시간)가 눈을 가리지 않게 원의 아래쪽에
                leaderText.alignment = TextAnchor.LowerCenter;
                leaderText.rectTransform.offsetMin = new Vector2(0, 12);
            }
            leaderName = UIKit.Label("Name", uiLayer, Battle.Leader.LeaderCard.Name, UIKit.FontSize(17, UIKit.TypeStyle.Caption2), SteamKit.BrassHi, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Place(leaderName.rectTransform, LeaderPos + new Vector2(0, -LeaderDialR * leaderK - (touch ? 22f : 16f)), new Vector2(300, touch ? 38 : 28));
            leaderName.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.AddOutline(leaderName, new Color(0, 0, 0, 0.9f), 1.5f);
            var lBtn = leaderBg.gameObject.AddComponent<Button>();
            lBtn.transition = Selectable.Transition.None;
            // 터치: 마우스 올리기가 없어서 길게 누르면 설명이 뜨고, 길게 눌렀다 떼면 스킬을 쓰지 않음 (MobileUI)
            leaderPress = PressTimer.On(leaderBg);
            MobileUI.ExpandHit(leaderBg, 10f);
            lBtn.onClick.AddListener(() => { if (!PressTimer.EatClick(leaderPress)) OnLeaderButton(); });
            leaderBg.gameObject.AddComponent<HoverRelay>().OnHover = on => { if (!touch) leaderTip.gameObject.SetActive(on); leaderHovered = on; };
            // 2026-12-07 사용자 요청: 리더 스킬도 손패 카드처럼 끌어올려서 사용 (사용 선 위에서 놓으면 사용). 누르기는 예전처럼 그대로
            // 끌기가 시작되면 EventSystem이 클릭을 취소해서 놓을 때 onClick이 한 번 더 불리지 않음
            var lDrag = leaderBg.gameObject.AddComponent<DragRelay>();
            lDrag.OnBegin = e => OnLeaderDragBegin(e.position);
            lDrag.OnHeld = (p, cam) => OnLeaderDrag(p);
            lDrag.OnEnd = OnLeaderDragEnd;
            leaderFaceSprite = leaderFace;

            var tipImg = SteamKit.Frame("LeaderTip", uiLayer, SteamKit.PanelLook("툴팁"), new Color(SteamKit.Soot.r, SteamKit.Soot.g, SteamKit.Soot.b, 0.96f), SteamKit.Brass);
            leaderTip = tipImg.rectTransform;
            // 터치 (2026-12-13, HIG): 글자 16 → 30. 칸을 그만큼 넓히고 높이는 글 길이에 맞춤
            int tipFont = UIKit.FontSize(16, UIKit.TypeStyle.Caption2), tipSmall = UIKit.FontSize(13, UIKit.TypeStyle.Caption2);
            float tipW = touch ? 860f : 460f;
            UIKit.Place(leaderTip, new Vector2(Mathf.Min(LeaderPos.x + 60f, 1920f + marginR - 12f), LeaderPos.y + LeaderDialR * leaderK + 10f), new Vector2(tipW, 150), new Vector2(1, 0));
            var lt = UIKit.Label("Text", leaderTip, $"<b>{Battle.Leader.LeaderCard.Name}</b> (리더 스킬, 코스트 없음)\n{Battle.Leader.LeaderCard.Desc}\n<color={SteamKit.BrassHex}>{Battle.Leader.LeaderConditionDesc}</color>" + (Battle.Leader.Id == CardLibrary.Nayu ? $"\n<size={tipSmall}>손패 왼쪽 카드가 덱 맨 위로 가서 먼저 다시 뽑힘</size>" : $"\n<size={tipSmall}>리더: {Battle.Leader.Name}</size>"), tipFont, SteamKit.Ink, TextAnchor.UpperLeft);
            UIKit.Stretch(lt.rectTransform, 14);
            if (touch)
            {
                lt.rectTransform.sizeDelta = new Vector2(-28f, lt.rectTransform.sizeDelta.y);
                leaderTip.sizeDelta = new Vector2(tipW, Mathf.Max(150f, TextHeight(lt, tipW - 28f) + 32f));
            }
            leaderTip.gameObject.SetActive(false);

            hintText = UIKit.Label("Hint", uiLayer, "", UIKit.FontSize(20, UIKit.TypeStyle.Caption1), UIKit.Hex(0xFF8A80), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Place(hintText.rectTransform, new Vector2(HandCenterX, touch ? 470 : 345), new Vector2(1400, touch ? 42 : 28));
            UIKit.AddOutline(hintText, Color.black, 1.5f);
        }

        /// <summary>그 폭에서 글이 차지하는 높이 (자리를 잡기 전에도 잴 수 있게 폭을 넘겨받음)</summary>
        static float TextHeight(Text t, float width)
        {
            var settings = t.GetGenerationSettings(new Vector2(width, 0f));
            return t.cachedTextGeneratorForLayout.GetPreferredHeight(t.text, settings) / t.pixelsPerUnit;
        }

        /// <summary>드로우 표시 (버리기 위의 막대 + 글자) 자리. 튜토리얼이 가리킴</summary>
        Vector2 drawBarPos;
        float drawTextH;
        CanvasGroup deckStack;

        void BuildOverlayUi()
        {
            tooltip = SteamKit.Frame("Tooltip", flyLayer, SteamKit.PanelLook("툴팁"), new Color(SteamKit.Soot.r, SteamKit.Soot.g, SteamKit.Soot.b, 0.96f), SteamKit.Brass).rectTransform;
            UIKit.Place(tooltip, new Vector2(900, 340), new Vector2(440, 200), new Vector2(0.5f, 0));
            // 글자 크기는 컴퓨터 기준 (제목 22 · 본문 16 · 작은 글 13~14). 터치는 칸째로 1.9배 (ShowTooltip) → 본문 30. 작은 글도 터치에서는 16으로 올려 30을 맞춤
            tooltipTitle = UIKit.Label("Title", tooltip, "", 22, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Place(tooltipTitle.rectTransform, new Vector2(14, 186), new Vector2(412, 30), new Vector2(0, 1));
            tooltipBody = UIKit.Label("Body", tooltip, "", 16, new Color(0.88f, 0.9f, 0.95f), TextAnchor.UpperLeft);
            UIKit.Place(tooltipBody.rectTransform, new Vector2(14, 150), new Vector2(412, 140), new Vector2(0, 1));
            tooltip.gameObject.SetActive(false);
        }

        // ───────────────────────────── 매 프레임 ─────────────────────────────
        void Update()
        {
            if (Battle == null) return;
            HandleKeys();

            float dt = Time.deltaTime;
            bool running = !userPaused && autoEditor == null && Battle.Result == BattleResult.None && TutorialTimeRuns;
            if (running)
            {
                // 초강화는 오토여도 멈추고 플레이어가 직접 고름 (오토가 대신 고르지 않게 Update를 건너뜀)
                bool divineWait = Battle.CurrentChoice is DivineChoice;
                if (autoOn && !divineWait && TutorialAllowsAuto) auto.Update(Battle, dt);
                Battle.Tick(dt);
            }

            LayoutHand();
            if (touch && leaderTip != null) leaderTip.gameObject.SetActive(!leaderDragging && leaderPress != null && leaderPress.Holding);
            SyncHoverCutin();
            RefreshHud();
            UpdateWaveBanner();
            UpdateRails(running && !Battle.IsWaitingChoice && !Battle.InWaveBreak ? dt : 0f);
            UpdateModal();
            if (tutorial != null) TutorialUpdate();
        }

        void HandleKeys()
        {
            var kb = Keyboard.current;
            if (autoEditor != null)
            {
                // 슬롯 이름을 바꾸는 중이면 키 입력은 설정 화면이 씀 (휴대폰 화면 키보드는 키보드 장치가 없어도 돌아야 해서 kb 확인보다 먼저)
                if (!autoEditor.HandleKeys(kb) && kb != null && kb.escapeKey.wasPressedThisFrame) autoEditor.Close();
                return; // 설정 화면이 열려 있는 동안 다른 단축키는 막음
            }
            if (kb == null) return;
            if (contribution != null)
            {
                if (kb.escapeKey.wasPressedThisFrame || kb.gKey.wasPressedThisFrame) contribution.Close();
                else if (kb.spaceKey.wasPressedThisFrame && !ended) userPaused = false; // 계속하면 함께 닫힘
                return;
            }
            if (settings != null) // 설정 화면 (2026-12-01): 닫으면 일시정지 화면으로, Space는 계속 (함께 닫힘)
            {
                if (kb.escapeKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) settings.Close();
                else if (kb.spaceKey.wasPressedThisFrame && !ended) userPaused = false;
                return;
            }
            // 터치: 안드로이드 뒤로 가기(Esc로 들어옴)로 일시정지 (2026-12-07 모바일). 일시정지 중의 Esc는 아래에서 예전대로
            if (touch && !userPaused && !ended && kb.escapeKey.wasPressedThisFrame) { userPaused = true; return; }
            if (kb.oKey.wasPressedThisFrame) { OpenAutoEditor(); return; }
            if (kb.spaceKey.wasPressedThisFrame && !ended) userPaused = !userPaused;
            if (kb.aKey.wasPressedThisFrame && !TutorialBlocks("오토")) autoOn = !autoOn;
            if (ended && kb.gKey.wasPressedThisFrame) { OpenContribution(); return; }
            if (userPaused && !ended)
            {
                // 일시정지 중: 카드 사용·리더 스킬·버리기는 막고, 손패 정리와 정보 열람만
                if (kb.cKey.wasPressedThisFrame) { if (codexOverlay != null) CloseCodex(); else OpenCodex(); }
                if (kb.gKey.wasPressedThisFrame) OpenContribution();
                if (kb.sKey.wasPressedThisFrame) OpenSettings();
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    if (codexOverlay != null) CloseCodex();
                    else if (touch && pinned == null && abandonConfirm == null) userPaused = false; // 터치: 뒤로 가기를 한 번 더 누르면 계속
                    else pinned = null;
                }
                if (pinned != null && codexOverlay == null)
                {
                    int idx = Battle.Hand.IndexOf(pinned.Card);
                    if (kb.leftArrowKey.wasPressedThisFrame && idx > 0) Battle.MoveInHand(pinned.Card, idx - 1);
                    if (kb.rightArrowKey.wasPressedThisFrame && idx >= 0 && idx < Battle.Hand.Count - 1) Battle.MoveInHand(pinned.Card, idx + 1);
                }
            }
            else
            {
                if (kb.vKey.wasPressedThisFrame) OnLeaderButton();
                if (kb.dKey.wasPressedThisFrame) OnDiscardButton();
            }
            if (kb.rKey.wasPressedThisFrame && hovered != null)
            {
                // 테스트용: 전투 시작 추첨에 당첨된 것처럼 반짝이게 만듦
                var def = hovered.Card.Def;
                if (!def.CanEpiphany) Toast("이 카드는 강화가 없어요 (파생 카드 / 필살기)", Color.white);
                else if (!Battle.IsEpiphany(def)) Battle.PendingEpiphany.Add(def.Id);
                else if (Battle.DivineOf(def) == DivineKind.None) Battle.PendingDivine.Add(def.Id);
            }
            if (kb.eKey.wasPressedThisFrame && hovered != null)
            {
                bool divine = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                if (!hovered.Card.Def.CanEpiphany) Toast("이 카드는 강화가 없어요 (파생 카드 / 필살기)", Color.white);
                else Battle.ForceEpiphany(hovered.Card.Def, divine);
            }
        }

        void LayoutHand()
        {
            var hand = Battle.Hand;
            int n = hand.Count;
            float spacing = HandSpacing(n, 0f), center = HandCenter(n, spacing);
            for (int i = 0; i < n; i++)
            {
                if (!views.TryGetValue(hand[i].Uid, out var v)) continue;
                float off = i - (n - 1) / 2f;
                float x = center + off * spacing;
                float y = HandY - Mathf.Abs(off) * Mathf.Abs(off) * 0.9f;
                float rot = -off * 1.3f;
                float scale = HandScale;
                if ((v == hovered || v == pinned) && dragging == null) { y += 50f * HandScale; scale = 1.14f * HandScale; rot = 0f; }
                if (v.State != CardView.Mode.Dragging)
                {
                    v.TargetPos = new Vector2(x, y);
                    v.TargetScale = scale;
                    v.TargetRot = rot;
                }
                v.transform.SetSiblingIndex(i);
                v.Refresh(Battle);
            }
            if (pinned != null && dragging == null) pinned.transform.SetAsLastSibling();
            if (hovered != null && dragging == null) hovered.transform.SetAsLastSibling();
            if (dragging != null) dragging.transform.SetAsLastSibling();

            // 툴팁 (일시정지 중 클릭한 카드는 마우스를 떼도 계속 표시. 전체 카드 보기가 열려 있으면 숨김)
            // 터치: 누르자마자 뜨면 톡 눌러 낼 때마다 깜빡여서, 길게 누르고 있을 때만 (2026-12-07 모바일)
            var held = hovered != null && (!touch || hovered.LongHeld) ? hovered : null;
            var tipCard = dragging == null && codexOverlay == null && contribution == null ? held ?? pinned : null;
            tooltip.gameObject.SetActive(tipCard != null && tipCard.State == CardView.Mode.Hand);
            if (tooltip.gameObject.activeSelf) FillTooltip(tipCard);

            bool overLine = dragging != null ? dragging.Rt.anchoredPosition.y > PlayLineY : leaderDragging && leaderDragPos.y > PlayLineY;
            float targetZone = overLine && !userPaused ? 0.08f : 0f;
            var zc = playZone.color;
            zc.a = Mathf.MoveTowards(zc.a, targetZone, Time.unscaledDeltaTime * 0.5f);
            playZone.color = zc;
        }

        void FillTooltip(CardView v)
        {
            var c = v.Card;
            var def = c.Def;
            bool epi = Battle.IsEpiphany(def);
            var divine = Battle.DivineOf(def);
            float eff = Battle.PayCost(c); // 노랑 진공관의 할인이 있으면 소수
            string colorHex = ColorUtility.ToHtmlStringRGB(UIKit.CardColorOf(def.Color));
            tooltipTitle.text = $"<color=#{colorHex}>◆</color> {def.Name}   <size={(touch ? 18 : 16)}>코스트 {eff:0.##}{(eff != def.Cost ? $" (원래 {def.Cost})" : "")}</size>";

            var sb = new System.Text.StringBuilder();
            string who = def.OnDrawn != null ? "파생 카드 · 뽑히면 바로 발동하고 소멸" : def.IsCopy ? "복사본 · 콜스틴의 파생 카드 · 사용하면 소멸" : def.IsDerivative ? "파생 카드 · 손에서 사용하면 소멸" : CardView.OwnerName(def.Owner) + (def.IsLeaderCard ? " · 필살기 (강화 없음)" : "");
            int tipS = touch ? 16 : 13, tipM = touch ? 16 : 14; // 터치: 칸째로 1.9배 하므로 16이 30
            sb.AppendLine($"<size={tipS}><color=#A79988>{who}</color></size>");
            sb.AppendLine(epi && def.DescEpiphany != null ? def.DescEpiphany : def.Desc);
            if (def.CanEpiphany && !epi && def.DescEpiphany != null)
                sb.AppendLine($"<size={tipM}><color=#FFE08A>강화 후: {def.DescEpiphany}</color></size>");
            if (divine != DivineKind.None)
                sb.AppendLine($"<size={tipM}><color=#FF8CF0>초강화: {DivineName(divine)} — {DivineDesc(divine)}</color></size>");
            if (Battle.IsPendingEpiphany(def)) sb.AppendLine("<color=#FFE08A>★ 이번 전투: 사용하거나 능력으로 버리면 강화 (여정 동안 유지)</color>");
            if (Battle.IsPendingDivine(def)) sb.AppendLine("<color=#FF8CF0>★ 이번 전투: 사용하거나 능력으로 버리면 초강화</color>");
            var flashReward = Battle.FlashRewardOf(def);
            if (flashReward != null)
                sb.AppendLine($"<color=#7FE3F0>★ 발현: 이번 전투에 이 카드를 사용하면 [{flashReward.Name}] 1장을 얻음 " +
                              $"(지금 {Battle.Run.OwnedCount(flashReward)}/{flashReward.Copies}장 · 바로 손으로 · 여정 덱에 남음)</color>");
            if (!Battle.Run.IsPrototype && def.CanEpiphany && !Battle.Run.IsComplete(def))
                sb.AppendLine($"<size={tipS}><color=#A79988>여정 덱 {Battle.Run.OwnedCount(def)}/{def.Copies}장</color></size>");
            if (!Battle.OwnerAlive(c)) sb.AppendLine("<color=#FF6B6B>주인이 전투 불능이라 사용할 수 없음</color>");
            if (userPaused)
            {
                int pos = Battle.Hand.IndexOf(c) + 1;
                sb.AppendLine($"<size={tipS}><color=#A79988>일시정지 중 · 손패 {pos}/{Battle.Hand.Count}번째</color></size>");
            }
            tooltipBody.text = sb.ToString();

            // 글 길이에 맞춰 패널 높이 조절
            float bodyH = tooltipBody.preferredHeight;
            float h = 56f + bodyH + 12f;
            tooltip.sizeDelta = new Vector2(440, h);
            tooltipTitle.rectTransform.anchoredPosition = new Vector2(14, h - 14);
            tooltipBody.rectTransform.sizeDelta = new Vector2(412, bodyH);
            tooltipBody.rectTransform.anchoredPosition = new Vector2(14, h - 50);

            // 터치: 글자를 1.3배로, 손가락에 들린 카드 위로
            float ts = touch ? 1.9f : 1f; // 2026-12-13 (HIG): 1.3 → 1.9 (본문 16 × 1.9 = 30)
            tooltip.localScale = new Vector3(ts, ts, 1f);
            float x = Mathf.Clamp(v.Rt.anchoredPosition.x, 220 * ts + 20, 1700 - 220 * ts);
            tooltip.anchoredPosition = new Vector2(x, touch ? Mathf.Min(540f, 1070f - h * ts) : 350);
        }

        void RefreshHud()
        {
            var b = Battle;
            UpdateEnemyInfo();
            // 위 가운데 한 줄: 웨이브 · 어디쯤(막 / 층) · 상대 이름 · 시간
            int sec = (int)b.Time;
            var boss = b.Enemies.FirstOrDefault(e => e.IsBoss);
            bool waveIcon = b.WaveCount > 1 && SteamIcons.Wave != null; // "웨이브" = 셰브런 아이콘 (2026-12-18)
            string wave = b.WaveCount > 1 ? $"<b>{(waveIcon ? "" : "웨이브 ")}{b.Wave + 1} / {b.WaveCount}</b> · " : "";
            string stage = b.Run.IsPrototype ? "" : b.Run.IsTutorial ? "튜토리얼 · " : $"{StageLabel(b.Run, b.Result != BattleResult.Victory)} · ";
            string foe = boss != null ? boss.Name : b.Encounter?.Name ?? "적";
            string info = $"{wave}<color={SteamKit.Ink2Hex}>{stage}{foe} · </color>{sec / 60:00}:{sec % 60:00}";
            if (info != topInfoShown)
            {
                topInfoShown = info; topInfoText.text = info;
                if (waveIcon && topInfoText.transform.Find("LeadIcon") == null) MenuKit.LeadIcon(topInfoText, SteamIcons.Wave, SteamKit.BrassHi, 1.5f);
                else MenuKit.RefreshLeadIcon(topInfoText); // 글 폭이 바뀌면 (시간 · 웨이브) 아이콘을 따라 옮김
            }
            if (boss != null)
            {
                int bossHp = impacts.ShownHp(boss); // 탄이 닿을 때 줄어듦 (ImpactGate)
                bossHpFill.rectTransform.localScale = new Vector3(boss.MaxHp > 0 ? (float)bossHp / boss.MaxHp : 0f, 1, 1);
                bossHpText.text = $"{bossHp} / {boss.MaxHp}";
            }
            else // 보스가 없는 전투: 적 전체 체력 합
            {
                int hp = b.Enemies.Sum(e => impacts.ShownHp(e)), max = b.Enemies.Sum(e => e.MaxHp);
                bossHpFill.rectTransform.localScale = new Vector3(max > 0 ? (float)hp / max : 0f, 1, 1);
                bossHpText.text = $"적 전체 {hp} / {max}";
            }
            // 웨이브 칸 (설계안): 지난 웨이브 = 어두운 황동, 지금 = 적색, 남은 웨이브 = 빈 칸
            if (wavePips == null && b.WaveCount > 1)
            {
                wavePips = new Image[b.WaveCount];
                float total = Mathf.Min(360f, 110f * b.WaveCount), segW = total / b.WaveCount;
                float py = bossBar.anchoredPosition.y - bossBar.sizeDelta.y / 2f - 8f;
                for (int i = 0; i < wavePips.Length; i++)
                {
                    wavePips[i] = UIKit.Img("WavePip" + i, uiLayer, null, SteamKit.Track);
                    UIKit.Place(wavePips[i].rectTransform, new Vector2(960f - total / 2f + segW * (i + 0.5f), py), new Vector2(segW - 5f, 5f));
                }
            }
            if (wavePips != null)
                for (int i = 0; i < wavePips.Length; i++)
                    wavePips[i].color = i < b.Wave ? SteamKit.BrassDark : i == b.Wave ? SteamKit.Signal : new Color(SteamKit.Track.r, SteamKit.Track.g, SteamKit.Track.b, 0.9f);

            // 덱 다이얼: 둘레 고리 = 다음 자연 드로우까지 (손패 한도에 걸려 멈추면 주황으로 깜빡임)
            deckStack.alpha = b.Deck.Count > 0 ? 1f : 0.35f; // 덱이 비면 더미가 흐려짐 (장수는 적지 않음)
            bool drawStopped = b.NaturalDrawPaused;
            deckFill.fillAmount = drawStopped ? 1f : 1f - Mathf.Clamp01(b.DrawTimer / BattleConfig.DrawInterval);
            deckFill.color = drawStopped ? UIKit.Hex(0xFFA040, 0.55f + 0.3f * Mathf.Sin(Time.unscaledTime * 4f)) : SteamKit.Copper;
            drawTimerText.text = drawStopped ? "<color=#FFA040>드로우 정지</color>" : $"드로우 {b.SecondsToNextDraw:0.0}초";
            recycleText.text = b.HasCharacter(CardLibrary.Nayu)
                ? $"리사이클 {b.RecycleProgress}/{b.RecycleNeed} · +{b.RecycleBonus}"
                : ""; // 나유시우스가 없으면 리사이클 횟수는 쓸 데가 없어서 적지 않음 (2026-12-13)
            handInfoText.text = touch ? "" // 터치: 화면을 비움 (명부 아래에 있음)
                : drawStopped ? $"<color=#FFA040>손패 {b.Hand.Count} / {b.HandLimit} · 한도에 닿아 자연 드로우 정지</color>"
                : $"손패 {b.Hand.Count} / {b.HandLimit}"; // 괄호 안내 제거 (2026-12-08 브랜치, 12-26 병합)

            // 버리기: 쓸 수 있으면 청록, 쿨다운이면 어둡게 + 남은 초
            discardCountText.text = b.Discard.Count.ToString();
            discardCdFill.fillAmount = b.DiscardCooldown / Mathf.Max(0.01f, b.DiscardCooldownTotal); // 아멜칸토 전투는 쿨다운이 10초라 전체 길이를 전투에서 받음
            UpdatePurgeWarn(b);
            UpdateRuleIcons(b);
            bool cooling = b.DiscardCooldown > 0f;
            discardCdText.text = cooling ? Mathf.CeilToInt(b.DiscardCooldown).ToString() : "";
            discardMedal.Plate.color = Color.Lerp(SteamKit.Soot, cooling ? SteamKit.Track : SteamKit.Copper, 0.62f);
            discardMedal.Rim.color = cooling ? SteamKit.Brass : SteamKit.CopperHi;
            discardMedal.Glyph.color = new Color(SteamKit.Ink.r, SteamKit.Ink.g, SteamKit.Ink.b, cooling ? 0.3f : 1f);
            discardLabel.text = touch ? "버리기" : "버리기 (D)";
            string exhaust = b.Exhausted.Count <= 0 ? "" : SteamIcons.Exhaust != null ? b.Exhausted.Count.ToString() : $"소멸 {b.Exhausted.Count}"; // "소멸" = 증기 카드 아이콘 (2026-12-18)
            if (exhaustText.text != exhaust)
            {
                exhaustText.text = exhaust;
                if (SteamIcons.Exhaust != null && exhaustText.transform.Find("LeadIcon") == null) MenuKit.LeadIcon(exhaustText, SteamIcons.Exhaust, SteamKit.Ink2, 1.8f);
                else MenuKit.RefreshLeadIcon(exhaustText);
            }

            // 대기시간이 없는 리더 스킬(비스티 난망질)은 사용 조건의 진행도를 대신 보여 줌
            var leaderCard = b.Leader.LeaderCard;
            float ratio = b.Leader.LeaderCooldown > 0 ? 1f - b.LeaderCooldown / b.Leader.LeaderCooldown
                : b.Leader.Id == CardLibrary.Beast ? Mathf.Clamp01(b.Fuel / (float)BattleConfig.HammerFuelNeed) : 1f;
            leaderFill.fillAmount = ratio;
            bool ready = b.LeaderReady;
            leaderRingFill.fillAmount = Mathf.Clamp01(ratio);
            leaderRingFill.color = !b.LeaderAlive ? SteamKit.BrassDark : ready ? SteamKit.BrassHi : SteamKit.Brass;
            if (leaderNeedle != null)
            {
                // 바늘: 0 = 맨 위, 시계 방향으로 한 바퀴. 다 차면 맨 위에서 가늘게 떪
                float needleDeg = Mathf.Clamp01(ratio) * 360f + (ready ? Mathf.Sin(Time.unscaledTime * 11f) * 3f : 0f);
                float nr = needleDeg * Mathf.Deg2Rad;
                leaderNeedle.anchoredPosition = LeaderPos + new Vector2(Mathf.Sin(nr), Mathf.Cos(nr)) * LeaderNeedleRadius * leaderK;
                leaderNeedle.localEulerAngles = new Vector3(0, 0, -needleDeg);
            }
            if (leaderHasFace) leaderFill.color = b.LeaderAlive ? Color.white : Color.clear; // 리더가 쓰러지면 어두운 머리만 남김
            leaderText.text = !b.LeaderAlive ? "불능" : ready ? "READY"
                : b.LeaderCooldown > 0f ? $"{b.LeaderCooldown:0.0}"
                : !b.UseConditionMet(leaderCard) && leaderCard.UseHint != null ? $"<size={UIKit.FontSize(18, UIKit.TypeStyle.Caption2)}>{leaderCard.UseHint(b)}</size>" : "";
            leaderGlow.color = new Color(1f, 0.8f, 0.3f, ready ? 0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f) : 0f);
            // 필살기 강조 고리 (2026-11-30): 손패의 필살기 카드 테두리와 같은 색 (로제타 보라 ↔ 빨강 · 마리엔 민트). 카스틸 흰 고리는 CastilFx
            if (leaderAccent != null)
            {
                var ac = CardView.LeaderAccentColor(b.Leader.Id);
                leaderAccent.color = ac.HasValue && b.LeaderAlive ? ac.Value : Color.clear;
            }

            // 코스트 압력계 (2026-12-09): 칸으로 나뉜 호가 차오르고 바늘이 지금 값을 가리킴.
            // 코스트가 한 번에 줄면(카드 · 방전 회로 · 빼앗김) 바늘을 왼쪽으로, 카드 효과로 한 번에 늘면 오른쪽으로 툭 침. 자연 회복은 한 프레임에 조금씩이라 치지 않음
            float cost = b.Cost;
            bool over = cost >= BattleConfig.CostSoftCap;
            gauge.Set(cost, BattleConfig.CostSoftCap);
            if (lastCost >= 0f)
            {
                float jump = cost - lastCost;
                if (jump <= -0.45f) gauge.Kick(-Mathf.Min(1.8f, 0.6f + 0.25f * -jump));
                else if (jump >= 0.45f) gauge.Kick(Mathf.Min(1.5f, 0.5f + 0.25f * jump));
            }
            lastCost = cost;
            // 카드를 집거나(마우스를 올리거나) 끄는 동안: 그 카드의 실제 코스트만큼 호의 끝이 붉게 (쓰고 남을 양이 보임)
            var held = dragging != null ? dragging : hovered;
            bool preview = held != null && !userPaused && held.Card.Zone == Zone.Hand && (held.State == CardView.Mode.Hand || held.State == CardView.Mode.Dragging);
            // 2026-12-11: 카드의 작은 압력계와 같은 규칙. 모자란 카드면 모든 칸이 붉게, 코스트가 오른 · 싸진 카드면 바늘 색 + 김
            float heldCost = preview ? b.PayCost(held.Card) : 0f;
            gauge.Preview(heldCost);
            gauge.SetBlocked(preview && heldCost > cost + 0.0001f);
            gauge.SetTint(preview ? CardView.CostTint(b, held.Card) : GaugeTint.None);
            gauge.RateText.text = cost >= b.CostLimit ? "<color=#FF9A50>한계 · 회복 멈춤</color>" // 나유시우스가 없으면 15에서 멈춤 (2026-11-26)
                : over && b.CriticalTimer <= 0f ? $"<color=#FF9A50>과압 · 감속</color> 초당 +{b.CostRegenRate:0.00}"
                : over ? $"<color=#8FB4FF>과압 · 감속 없음</color> 초당 +{b.CostRegenRate:0.00}" : $"초당 +{b.CostRegenRate:0.00}";

            // 효과 확장(스필디)으로 2배가 된 지속 효과는 ×2 표시
            string X2(PartyBuff k) => b.IsAmplified(k) ? " <color=#FFE08A>×2</color>" : "";
            var buffs = new List<string>();
            if (ShowPartyStatus)
            {
            if (b.OverclockTimer > 0) buffs.Add($"<color=#F2C230>오버클럭{X2(PartyBuff.Overclock)} {b.OverclockTimer:0.0}s (모든 카드 -{(b.IsAmplified(PartyBuff.Overclock) ? 2 : 1)})</color>");
            if (b.InnerTimer > 0) buffs.Add($"<color=#8FB4FF>내실 강화{X2(PartyBuff.Inner)} {b.InnerTimer:0.0}s (드로우 대기 -{b.InnerDrawCut * 100f:0}% · 코스트 회복 ×{b.InnerRegenMul:0.##})</color>");
            if (b.EchoTimer > 0) buffs.Add($"<color=#8FB4FF>잔향 산란{X2(PartyBuff.Echo)} {b.EchoTimer:0.0}s (카드 효과 {b.EchoPct * 100f:0}%로 {b.EchoTimes}번 더)</color>");
            if (b.CriticalTimer > 0) buffs.Add($"<color=#8FB4FF>임계 가압{X2(PartyBuff.Critical)} {b.CriticalTimer:0.0}s (아군 피해 +{b.CriticalDamagePct * 100f:0}%)</color>");
            if (b.IsAmplified(PartyBuff.FullRepair)) buffs.Add($"<color=#7FE3F0>완전 수복 ×2 {b.BuffRemaining(PartyBuff.FullRepair):0.0}s (지속 회복 2배)</color>");
            string castil = b.CastilStatusText(); // 탄약 응집 · 포신 예열 단 수 · 각인 · 관통탄 (카스틸 숙련도, 2026-12-11)
            if (castil.Length > 0) buffs.Add($"<color=#FF7A7A>{castil}</color>");
            if (b.RecycleBonus > 0) buffs.Add($"<color=#B9A8FF>리사이클 보너스 +{b.RecycleBonus}</color>");
            if (b.Run.Party.Any(ch => ch.Id == CardLibrary.Beast))
            {
                bool full = b.Fuel >= BattleConfig.HammerFuelNeed;
                buffs.Add($"<color=#{(full ? "FFB060" : "C9A27A")}>연료 {b.Fuel}/{BattleConfig.HammerFuelNeed}{(full ? " (난망질 가능)" : "")}</color>");
                if (b.Graft > 0)
                    buffs.Add($"<color=#E08A5A>접목 {b.Graft}{(b.GraftBonus > 0 ? $" (아군 피해 +{b.GraftBonus})" : "")} · 최고 {Mathf.Max(GraftRecord.Best, b.Graft)}</color>");
            }
            if (b.AmpDraw > 0) buffs.Add($"<color=#C6F26B>전파 증폭 +{b.AmpDraw} (다음 노랑 카드 드로우 +{b.AmpDraw})</color>");
            if (b.GuardTimer > 0) buffs.Add($"<color=#8FE3B0>방호 강화{X2(PartyBuff.Guard)} {b.GuardTimer:0.0}s (파생 카드 소멸마다 보호막 {b.GuardShield})</color>");
            if (b.HeatTimer > 0) buffs.Add($"<color=#8FE3B0>열 차단{X2(PartyBuff.Heat)} {b.HeatTimer:0.0}s (받는 피해 -{b.HeatCutNow * 100f:0.#}%)</color>");
            if (b.PrepTimer > 0) buffs.Add($"<color=#8FE3B0>처치 준비{X2(PartyBuff.Prep)} {b.PrepTimer:0.0}s (치유증폭 +{b.PrepAmpNow * 100f:0.#}%p)</color>");
            if (b.AidPending > 0) buffs.Add($"<color=#8FE3B0>응급 처치 (다음 회복 +{b.AidPending})</color>");
            if (b.UpdateTimer > 0) buffs.Add($"<color=#F2C230>기관 최신화{X2(PartyBuff.EngineUpdate)} {b.UpdateTimer:0.0}s (파생 카드 소멸마다 코스트 +{b.UpdateGain:0.##})</color>");
            if (b.DerivativesExhausted > 0 && b.Run.Party.Any(ch => ch.Id == CardLibrary.Cast)) // 카스틸 약점 저격의 피해가 여기에 비례 (2026-12-05)
                buffs.Add($"<color=#FF9A8A>소멸한 파생 카드 {b.DerivativesExhausted}</color>");
            if (b.Inversion > 0) buffs.Add($"<color=#F09AD8>반전 ×{b.Inversion} (다음 적 공격 {b.Inversion}회: 피해 0 → 그만큼 회복)</color>");
            if (b.LinkTimer > 0) buffs.Add($"<color=#7FE3F0>불사 연결{X2(PartyBuff.Link)} {b.LinkTimer:0.0}s (받는 회복 +{(b.IsAmplified(PartyBuff.Link) ? 100 : 50)}% · 전투 불능 방지)</color>");
            }
            // 명부: 아군마다 체력 · 상태이상 딱지 (터치 · PC 모두). 머리 위에는 아무것도 띄우지 않음
            RefreshRoster();
            if (!ShowPartyStatus) { } // 2026-12-13: 파티 상태 글은 안 보임
            else if (touch)
            {
                var lines = new List<string> { $"<size=15><color={SteamKit.Ink2Hex}>손패 {b.Hand.Count} / {b.HandLimit}{(drawStopped ? " <color=#FFA040>· 드로우 정지</color>" : "")}</color></size>" };
                if (buffs.Count > 0) { lines.Add($"<size=14><color={SteamKit.Ink3Hex}>파티 상태</color></size>"); lines.AddRange(buffs); }
                buffText.text = string.Join("\n", lines);
            }
            else buffText.text = string.Join("    ", buffs);

            // 오토 스위치: 손잡이가 좌우로 미끄러지고, 켜지면 청록
            autoKnobT = Mathf.MoveTowards(autoKnobT, autoOn ? 1f : 0f, Time.unscaledDeltaTime * 7f);
            float kt = UIKit.EaseOutCubic(autoKnobT);
            var trackSize = autoTrack.rectTransform.sizeDelta;
            autoKnob.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(trackSize.y / 2f, trackSize.x - trackSize.y / 2f, kt), trackSize.y / 2f);
            autoKnob.color = Color.Lerp(SteamKit.Ink3, SteamKit.Ink, kt);
            autoTrack.color = Color.Lerp(SteamKit.Track, Color.Lerp(SteamKit.Soot, SteamKit.Copper, 0.8f), kt);
            SteamKit.LineColor(autoTrack, Color.Lerp(SteamKit.BrassDark, SteamKit.CopperHi, kt));
            SteamKit.LineColor(autoPlate, Color.Lerp(SteamKit.Brass, SteamKit.Copper, kt));
            autoIcon.color = Color.Lerp(SteamKit.Ink2, SteamKit.CopperHi, kt);
            autoLabel.color = Color.Lerp(SteamKit.Ink, SteamKit.CopperHi, kt);
            if (!touch) autoSub.text = auto.Name;
            hintText.text = "";

            // 콤보
            var rows = combos.Where(kv => Time.unscaledTime - kv.Value.time < 8f)
                .OrderByDescending(kv => kv.Value.time).Take(comboRows.Length).ToList();
            for (int i = 0; i < comboRows.Length; i++)
            {
                if (i < rows.Count)
                {
                    var r = rows[i];
                    float age = Time.unscaledTime - r.Value.time;
                    string hex = ColorUtility.ToHtmlStringRGB(r.Value.color);
                    comboRows[i].text = touch // 터치: 작은 "COMBO" 글자 대신 색 마름모 (30보다 작은 글자를 두지 않음)
                        ? $"<color=#{hex}>◆</color> {r.Key} <size=44>x{r.Value.count}</size>"
                        : $"<size=13><color=#{hex}>COMBO</color></size> {r.Key} <size=30>x{r.Value.count}</size>";
                    comboRows[i].color = new Color(1, 1, 1, Mathf.Clamp01((8f - age) / 2f));
                }
                else comboRows[i].text = "";
            }

            // 즉시 피해
            float since = Time.unscaledTime - lastBurstTime;
            float ba = since < 1.6f ? 1f : Mathf.Clamp01(1f - (since - 1.6f) / 0.6f);
            if (since > 2.2f) burstAmount = 0;
            burstText.text = burstAmount > 0 ? Mathf.RoundToInt(burstAmount).ToString() : "";
            burstText.color = new Color(1, 1, 1, ba);
            burstLabel.color = new Color(1, 1, 1, burstAmount > 0 ? ba * 0.8f : 0f);

            if (pauseOverlay == null && userPaused && !ended)
            {
                pauseOverlay = BuildPauseOverlay();
            }
            else if (pauseOverlay != null && (!userPaused || ended)) ClosePauseUi();
        }

        void UpdateRails(float dt)
        {
            float speed = 520f;
            foreach (var tie in railTies)
            {
                var p = tie.anchoredPosition;
                p.x -= speed * dt;
                if (p.x < fieldLeft - 40f) p.x += railTies.Length * 80f;
                tie.anchoredPosition = p;
            }
        }

        // ───────────────────────────── 카드 입력 ─────────────────────────────
        public void SetHovered(CardView v)
        {
            if (dragging == null) hovered = v;
        }

        public void ClearHovered(CardView v)
        {
            if (hovered == v) hovered = null;
        }

        /// <summary>
        /// 손패 카드에 마우스만 올려도 그 캐릭터의 컷인 대기 그림이 들어옴 (2026-11-23). 끌어서 집는 동안은 OnCardDragBegin/End가 맡음.
        /// 매 프레임 확인해서, 카드가 오토로 나가거나 버려져 마우스 밑에서 사라진 경우에도 컷인이 남지 않게 함
        /// </summary>
        void SyncHoverCutin()
        {
            if (dragging != null || leaderDragging) return;
            bool free = !userPaused && !ended && modal == null && autoEditor == null && contribution == null;
            free &= GameSettings.Current.cutinHover; // 설정 [대기 컷인 미리 보기]를 끄면 마우스를 올려도 안 뜸 (집거나 낼 때만, 2026-12-01)
            bool card = free && hovered != null && hovered.State == CardView.Mode.Hand && hovered.Card.Zone == Zone.Hand && ShowsCutin(hovered.Card.Def);
            // 리더 스킬 버튼에 마우스를 올려도 리더의 대기 그림 (리더 컷인 설정이 [끔]이 아니면)
            bool leader = free && !card && hovered == null && leaderHovered && Battle.LeaderAlive && ShowsCutin(Battle.Leader.LeaderCard);
            if (card) cutin.Hover(hovered.Card.Def.Owner);
            else if (leader) cutin.Hover(Battle.Leader.Id);
            else cutin.Unhover();
        }

        bool leaderHovered;
        PressTimer leaderPress; // 리더 스킬 버튼을 누르고 있는 시간 (터치: 길게 누르면 설명)

        /// <summary>
        /// 왼쪽 화면을 가리는 컷인(손을 올리는 대기 그림 → 시전 포즈)이 나오는 카드. 기본값: 필살기 카드, 그리고 리더 전투원의 카드 전부.
        /// 2026-12-01: 설정에서 리더 / 일반 전투원별로 [모든 카드 · 필살기만 · 끔]을 고름 (GameSettings.CutinFor, 기본값은 예전 동작과 같음).
        /// 리더 스킬도 필살기 카드를 쓰는 것이라 리더 설정을 따름 (OnLeaderButton). SD 시전 동작은 리더가 아니어도 모든 카드에서 나옴 (OnCardPlayed, 2026-11-28)
        /// </summary>
        bool ShowsCutin(CardDef d)
        {
            if (d == null) return false;
            bool leader = Battle.Leader != null && d.Owner == Battle.Leader.Id;
            return GameSettings.CutinFor(leader, d.IsLeaderCard);
        }

        /// <param name="longPress">길게 눌렀다 뗌 (터치에서는 정보만 본 것이라 내지 않음)</param>
        public void OnCardClicked(CardView v, bool longPress = false)
        {
            if (userPaused)
            {
                // 일시정지 중 클릭 = 카드 정보 고정 / 해제 (사용하지 않음)
                pinned = pinned == v ? null : v;
                return;
            }
            if (longPress && touch) { cutin.Unhover(); return; }
            string owner = v.Card.Def.Owner;
            bool fx = ShowsCutin(v.Card.Def);
            bool hoverCutin = cutin.IsHolding(owner); // 마우스를 올려 둬서 이미 대기 컷인이 떠 있음
            if (TryPlay(v) && fx)
            {
                if (hoverCutin) cutin.Release(true);
                else cutin.Flash(owner);
            }
        }

        public void OnCardDragBegin(CardView v)
        {
            dragging = v;
            hovered = null;
            if (!userPaused && ShowsCutin(v.Card.Def)) cutin.Show(v.Card.Def.Owner);
            else cutin.Unhover(); // 필살기 · 리더의 카드가 아니면 컷인 없음
        }

        public void OnCardDrag(CardView v, Vector2 screenPos)
        {
            var p = ScreenToStage(screenPos);
            v.TargetPos = p;
            v.TargetScale = 1.08f * HandScale;
            v.TargetRot = 0f;

            if (p.y < PlayLineY || userPaused) // 일시정지 중에는 높이와 상관없이 좌우 위치로만 순서 변경
            {
                int n = Battle.Hand.Count;
                float spacing = HandSpacing(n, 1f);
                float firstX = HandCenter(n, spacing) - (n - 1) / 2f * spacing;
                int idx = Mathf.Clamp(Mathf.RoundToInt((p.x - firstX) / spacing), 0, n - 1);
                if (Battle.Hand.IndexOf(v.Card) != idx) Battle.MoveInHand(v.Card, idx);
            }
        }

        public void OnCardDragEnd(CardView v, Vector2 screenPos)
        {
            dragging = null;
            var p = ScreenToStage(screenPos);
            bool played = p.y > PlayLineY && !userPaused && TryPlay(v);
            cutin.Release(played);
        }

        Vector2 ScreenToStage(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(stage, screen, null, out var local);
            return local;
        }

        /// <summary>카드를 냄. 냈으면 true (못 내면 이유를 알림)</summary>
        bool TryPlay(CardView v)
        {
            if (userPaused) { if (Battle.Result == BattleResult.None) Toast("일시정지 중에는 카드를 낼 수 없어요", Color.white); return false; }
            if (Battle.Result == BattleResult.None && !TutorialAllowsCard(v.Card)) return false; // 튜토리얼: 지금 단계에서 쓰라고 한 카드만
            if (Battle.CanPlay(v.Card))
            {
                Battle.Play(v.Card);
                return true;
            }
            // 못 내는 이유를 그대로 알림 (2026-11-30: 전투 종료 · 웨이브 전환 · 동결 · 색 봉인도 구분)
            string why = Battle.PlayBlockReason(v.Card) ?? "지금은 낼 수 없어요";
            bool soft = Battle.ActionBlockReason() != null; // 전투 상태 때문이면 흰색, 카드 자체 문제면 빨강
            Toast(why, soft ? Color.white : UIKit.Hex(0xFF8A80));
            return false;
        }

        /// <summary>버리기 명령 (2026-11-27): 고르는 단계 없이 손패를 전부 버리고 버린 장수의 절반(올림)만큼 드로우</summary>
        void OnDiscardButton()
        {
            if (Battle.Result != BattleResult.None || userPaused) return;
            if (TutorialBlocks("버리기")) return;
            string blocked = Battle.ActionBlockReason(); // 웨이브 전환 · 선택 대기 중이면 대기시간 대신 그 이유를 알림
            if (blocked != null) { Toast(blocked, Color.white); return; }
            if (!Battle.DiscardReady) { Toast($"버리기 재사용 대기 {Battle.DiscardCooldown:0}초", Color.white); return; }
            if (Battle.Hand.Count == 0) { Toast("버릴 손패가 없어요", Color.white); return; }
            Battle.DiscardCommand();
        }

        /// <param name="backToSettings">설정 화면의 '오토 전투' 줄에서 열었으면 닫을 때 설정 화면으로 돌아감 (2026-12-15)</param>
        void OpenAutoEditor() => OpenAutoEditor(false);
        void OpenAutoEditor(bool backToSettings)
        {
            if (autoEditor != null || ended) return;
            if (Battle.Run.IsTutorial) { if (!TutorialBlocks("오토 설정")) TutorialOpenAutoEditor(); return; } // 튜토리얼: 저장하지 않는 오토로
            var known = Battle.Run.Party.SelectMany(ch => ch.Cards)
                .Where(d => !(d.IsLeaderCard && d.Owner == Battle.Leader.Id)) // 리더 카드는 리더 스킬이라 손에 들어오지 않음
                .Concat(CardLibrary.DerivativesOf(Battle.Run.Party)).ToList();
            int slot = Battle.Run.PartySlot;
            if (slot < 0) { Toast("저장 파티로 시작한 여정이 아니라 오토 설정을 저장할 수 없어요", Color.white); return; }
            var book = PartyStore.Load();
            var party = book.parties[slot];
            autoEditor = new AutoEditor(modalLayer, known, party.auto, party.name, () => PartyStore.Save(book), () =>
            {
                autoEditor = null;
                auto = PartyStore.BrainFor(slot);
                Toast($"오토: {auto.Name}", UIKit.Hex(0x7CFF9B));
                if (backToSettings && userPaused) OpenSettings();
            });
        }

        void OnLeaderButton()
        {
            if (Battle.Result != BattleResult.None || userPaused) return;
            if (TutorialBlocks("리더 스킬")) return;
            if (Battle.LeaderReady)
            {
                // 리더 스킬도 손을 올리는 대기 그림 → 시전 포즈 (버튼에 마우스를 올려 둔 채 눌렀으면 바로 시전 포즈로)
                string id = Battle.Leader.Id;
                bool fx = ShowsCutin(Battle.Leader.LeaderCard); // 설정: 리더 컷인이 [끔]이면 리더 스킬도 컷인 없음 (2026-12-01)
                bool held = cutin.IsHolding(id);
                if (Battle.UseLeader())
                {
                    if (held) cutin.Release(true);
                    else if (fx) cutin.Flash(id);
                }
            }
            else if (Battle.ActionBlockReason() != null) Toast(Battle.ActionBlockReason(), Color.white);
            else if (!Battle.LeaderAlive) Toast("리더가 전투 불능이에요", UIKit.Hex(0xFF8A80));
            else if (Battle.LeaderCooldown <= 0f && !Battle.UseConditionMet(Battle.Leader.LeaderCard))
                Toast($"리더 스킬 조건 부족{(Battle.Leader.LeaderCard.UseHint != null ? $" ({Battle.Leader.LeaderCard.UseHint(Battle)})" : "")} · {Battle.Leader.LeaderConditionDesc}", Color.white);
            else Toast($"리더 스킬 대기 중 ({Battle.LeaderCooldown:0.0}초) · {Battle.Leader.LeaderConditionDesc}", Color.white);
        }

        // ───────── 리더 스킬 끌어올리기 (2026-12-07 사용자 요청) ─────────
        // 손패 카드와 같은 규칙: 버튼을 잡고 끌면 반투명한 리더 원이 손가락을 따라오고, 사용 선(PlayLineY) 위에서 놓으면 사용.
        // 선 아래에서 놓으면 취소. 잡는 동안 컷인 대기 그림 (카드를 집을 때와 같음)
        bool leaderDragging;
        Vector2 leaderDragPos;
        RectTransform leaderGhost;
        Sprite leaderFaceSprite;

        void OnLeaderDragBegin(Vector2 screenPos)
        {
            if (Battle == null || Battle.Result != BattleResult.None || userPaused) return;
            leaderDragging = true;
            leaderDragPos = ScreenToStage(screenPos);
            if (leaderGhost == null)
            {
                var g = UIKit.Img("LeaderGhost", flyLayer, leaderFaceSprite != null ? leaderFaceSprite : UIKit.Circle,
                    leaderFaceSprite != null ? new Color(1f, 1f, 1f, 0.8f) : UIKit.Hex(Battle.Leader.Rgb, 0.75f));
                leaderGhost = g.rectTransform;
                UIKit.Place(leaderGhost, leaderDragPos, new Vector2(130, 130) * leaderK);
                var ring = UIKit.Img("Ring", leaderGhost, UIKit.Ring, new Color(1f, 0.85f, 0.4f, 0.9f));
                UIKit.Stretch(ring.rectTransform);
            }
            leaderGhost.gameObject.SetActive(true);
            leaderGhost.SetAsLastSibling();
            leaderGhost.anchoredPosition = leaderDragPos;
            if (Battle.LeaderReady && ShowsCutin(Battle.Leader.LeaderCard)) cutin.Show(Battle.Leader.Id);
            else cutin.Unhover();
        }

        void OnLeaderDrag(Vector2 screenPos)
        {
            if (!leaderDragging) return;
            leaderDragPos = ScreenToStage(screenPos);
            if (leaderGhost == null) return;
            leaderGhost.anchoredPosition = leaderDragPos;
            float k = leaderDragPos.y > PlayLineY && !userPaused ? 1.12f : 0.92f; // 선을 넘으면 살짝 커져서 "놓으면 쓴다"를 알림
            leaderGhost.localScale = Vector3.one * Mathf.MoveTowards(leaderGhost.localScale.x, k, Time.unscaledDeltaTime * 3f);
        }

        void OnLeaderDragEnd()
        {
            if (!leaderDragging) return;
            leaderDragging = false;
            if (leaderGhost != null) leaderGhost.gameObject.SetActive(false);
            string id = Battle.Leader.Id;
            if (leaderDragPos.y > PlayLineY && !userPaused) OnLeaderButton(); // 쓰면 OnLeaderButton이 잡고 있던 컷인을 시전 포즈로 넘김
            if (cutin.IsHolding(id)) cutin.Release(false); // 못 썼거나 선 아래에서 놓음
        }

        // ───────────────────────────── 카드 연출 ─────────────────────────────
        CardView CreateView(CardInstance c)
        {
            var v = CardView.Create(this, handLayer, c);
            views[c.Uid] = v;
            return v;
        }

        float NextSpawnDelay()
        {
            float now = Time.unscaledTime;
            float delay = Mathf.Max(0f, nextSpawnTime - now);
            nextSpawnTime = now + delay + 0.07f;
            return delay;
        }

        void OnCardEnteredHand(CardInstance c, DrawSource src)
        {
            var v = CreateView(c);
            Vector2 start = src == DrawSource.DiscardPick ? DiscardPos : src == DrawSource.Generated ? PlayCenter + new Vector2(0, 60) : DeckPos;
            v.Rt.anchoredPosition = start;
            bool generated = src == DrawSource.Generated;
            v.Rt.localScale = Vector3.one * (generated ? 0.3f : 0.6f);
            v.ShowFace(generated, false);
            v.State = CardView.Mode.Hidden;
            v.Delay = NextSpawnDelay();
            if (generated) StartCoroutine(GeneratedGlow(v));
            rosettaFx.OnCardEnteredHand(c, src, v);
        }

        IEnumerator GeneratedGlow(CardView v)
        {
            for (float t = 0; t < 0.6f && v != null; t += Time.unscaledDeltaTime)
            {
                v.SetGlow(0.9f * (1f - t / 0.6f));
                yield return null;
            }
            if (v != null) v.SetGlow(0f);
        }

        void OnCardOverflowed(CardInstance c, DrawSource src)
        {
            var v = CardView.Create(this, flyLayer, c);
            v.Rt.anchoredPosition = DeckPos;
            v.ShowFace(false, false);
            StartCoroutine(FlyRoutine(v, DiscardPos, false, NextSpawnDelay()));
            Toast("손패가 가득 차서 버린 패로", UIKit.Hex(0xFFA040));
        }

        CardView Detach(CardInstance c)
        {
            if (!views.TryGetValue(c.Uid, out var v)) return null;
            views.Remove(c.Uid);
            if (hovered == v) hovered = null;
            if (dragging == v) dragging = null;
            if (pinned == v) pinned = null;
            v.transform.SetParent(flyLayer, true);
            v.SetRaycast(false);
            return v;
        }

        void FlyAway(CardInstance c, Vector2 dest, bool flipBack)
        {
            var v = Detach(c);
            if (v == null) return;
            StartCoroutine(FlyRoutine(v, dest, flipBack, 0f));
        }

        IEnumerator FlyRoutine(CardView v, Vector2 dest, bool flipBack, float delay)
        {
            v.State = CardView.Mode.Flying;
            float s0 = v.Rt.localScale.y;
            v.FlyScale = s0;
            if (delay > 0) { v.SetAlpha(0f); yield return new WaitForSecondsRealtime(delay); }
            v.SetAlpha(1f);
            if (flipBack) v.ShowFace(false, true);
            Vector2 from = v.Rt.anchoredPosition;
            float r0 = v.Rt.localEulerAngles.z;
            const float dur = 0.38f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = UIKit.EaseInCubic(t / dur);
                v.Rt.anchoredPosition = Vector2.Lerp(from, dest, UIKit.EaseOutCubic(t / dur));
                v.FlyScale = Mathf.Lerp(s0, 0.45f, k);
                v.Rt.localEulerAngles = new Vector3(0, 0, r0 + 300f * k);
                v.SetAlpha(1f - Mathf.Clamp01((t / dur - 0.75f) * 4f));
                yield return null;
            }
            Destroy(v.gameObject);
        }

        void OnCardPlayed(CardInstance c, bool exhaust)
        {
            var v = Detach(c);
            if (v == null)
            {
                v = CardView.Create(this, flyLayer, c);
                v.Rt.anchoredPosition = new Vector2(HandCenterX, HandY);
            }
            AddCombo(c.Def.Name, UIKit.CardColorOf(c.Def.Color));
            StartCoroutine(PlayRoutine(v, exhaust, c.AfterPlay));
            // 카드 주인의 SD가 시전 동작 (그림이 있는 캐릭터만): 필살기 = 스킬 시전 동작 1초, 보통 카드 = 피해를 주면 공격 · 나머지는 스킬 0.6초.
            // 2026-11-28: 모든 전투원의 모든 카드에서 나옴 (그 전에는 필살기와 리더의 카드만). 컷인은 필살기 · 리더의 카드만 (ShowsCutin)
            // 2026-11-29: 카스틸은 CastilFx가 이펙트 박자(조준 · 연사가 끝나는 때)에 맞춰 동작을 정함
            if (c.Def.Owner == CardLibrary.Cast) { }
            else if (c.Def.IsLeaderCard) AllyView(c.Def.Owner)?.Pose("cast_skill", 1.0f, hold: true);
            else AllyView(c.Def.Owner)?.Pose(c.Def.DamageType != DamageType.None ? "cast_attack" : "cast_skill", 0.6f);
            rosettaFx.OnInstancePlayed(c); // 압력 조절로 0이 된 카드면 밸브가 "푸슉" 열리고 톱니가 로제타에게 (2026-11-28)
            rosettaFx.OnCardPlayed(c.Def); // 카드별 이펙트 (로제타 카드만, 다른 카드는 압력 조절 드로우 표시만 풀림)
            marienFx.OnCardPlayed(c.Def);
            colstinFx.OnInstancePlayed(c); // 대량 발주: 낼 때 할인된 만큼 단계 효과 (2026-11-30)
            colstinFx.OnCardPlayed(c.Def);
            castilFx.OnCardPlayed(c.Def);
        }

        UnitView AllyView(string charId)
        {
            foreach (var kv in unitViews)
                if (!kv.Key.IsEnemy && kv.Key.Id == charId) return kv.Value;
            return null;
        }

        /// <param name="dest0">쓴 카드가 갈 곳: 버린 패 · 뽑을 패 (신호 교신 무한 교신) · 손패 (대량 발주 상시 발주, 손에는 새 카드 그림이 바로 들어옴)</param>
        IEnumerator PlayRoutine(CardView v, bool exhaust, Zone dest0)
        {
            v.State = CardView.Mode.Flying;
            v.SetAlpha(1f);
            v.ShowFace(true, false);
            int slot = playSlot++ % PlaySlotOffsets.Length;
            activePlays++;
            Vector2 dest = PlayCenter + new Vector2(PlaySlotOffsets[slot], 0);
            Vector2 from = v.Rt.anchoredPosition;
            float s0 = Mathf.Max(0.3f, v.Rt.localScale.y);
            float r0 = v.Rt.localEulerAngles.z;
            var col = UIKit.CardColorOf(v.Card.Def.Color);

            for (float t = 0; t < 0.16f; t += Time.unscaledDeltaTime)
            {
                float k = UIKit.EaseOutCubic(t / 0.16f);
                v.Rt.anchoredPosition = Vector2.Lerp(from, dest, k);
                v.FlyScale = Mathf.Lerp(s0, 1.3f, k);
                v.Rt.localEulerAngles = new Vector3(0, 0, Mathf.LerpAngle(r0, 0f, k));
                v.SetGlow(k);
                yield return null;
            }
            Burst(dest, col, 10, 180f);
            for (float t = 0; t < 0.32f; t += Time.unscaledDeltaTime)
            {
                v.SetGlow(0.6f + 0.4f * Mathf.Sin(t * 20f));
                yield return null;
            }

            if (exhaust)
            {
                // 소멸: 입자로 흩어짐
                Burst(dest, col, 22, 260f);
                Burst(dest, Color.white, 10, 140f);
                for (float t = 0; t < 0.35f; t += Time.unscaledDeltaTime)
                {
                    float k = t / 0.35f;
                    v.FlyScale = Mathf.Lerp(1.3f, 1.5f, k);
                    v.SetAlpha(1f - k);
                    v.SetGlow(1f - k);
                    yield return null;
                }
                activePlays--;
                Destroy(v.gameObject);
            }
            else if (dest0 == Zone.Hand)
            {
                // 손패로 돌아가는 카드는 이미 손에 다시 그려졌으므로, 가운데의 그림은 작아지며 사라짐
                for (float t = 0; t < 0.2f; t += Time.unscaledDeltaTime)
                {
                    float k = t / 0.2f;
                    v.FlyScale = Mathf.Lerp(1.3f, 0.7f, k);
                    v.SetAlpha(1f - k);
                    v.SetGlow(1f - k);
                    yield return null;
                }
                activePlays--;
                Destroy(v.gameObject);
            }
            else
            {
                // 버린 패(또는 뽑을 패)로: 뒤집혀서 회전하며 날아감
                v.SetGlow(0f);
                activePlays--;
                yield return FlyRoutine(v, dest0 == Zone.Deck ? DeckPos : DiscardPos, true, 0f);
            }
        }

        void OnRecycled(int count)
        {
            Toast($"리사이클: 버린 패 {count}장을 섞어 덱으로", UIKit.Hex(0xB9A8FF));
            int n = Mathf.Min(count, 8);
            for (int i = 0; i < n; i++) StartCoroutine(RecycleCard(i * 0.05f));
        }

        IEnumerator RecycleCard(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            var img = UIKit.Img("RecycleCard", flyLayer, UIKit.CardBack, Color.white);
            UIKit.Place(img.rectTransform, DiscardPos, new Vector2(70, 100));
            Vector2 mid = (DiscardPos + DeckPos) / 2f + new Vector2(0, 260);
            for (float t = 0; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                float k = UIKit.EaseOutCubic(t / 0.5f);
                var a = Vector2.Lerp(DiscardPos, mid, k);
                var b = Vector2.Lerp(mid, DeckPos, k);
                img.rectTransform.anchoredPosition = Vector2.Lerp(a, b, k);
                img.rectTransform.localEulerAngles = new Vector3(0, 0, -360f * k);
                yield return null;
            }
            Destroy(img.gameObject);
        }

        // ───────────────────────────── 전투 연출 ─────────────────────────────
        void OnDamaged(Unit u, int dmg, bool weak)
        {
            if (unitViews.TryGetValue(u, out var uv)) uv.Hit(u.IsEnemy ? 8f : 12f);
            bool numbers = GameSettings.Current.damageNumbers; // 설정: 피해 · 회복 숫자 (2026-12-01). 꺼도 오른쪽의 즉시 피해 합계는 그대로
            if (u.IsEnemy)
            {
                burstAmount += dmg;
                lastBurstTime = Time.unscaledTime;
                if (numbers) Popup(u, weak ? $"{dmg} 약점!" : dmg.ToString(), weak ? UIKit.Hex(0xFFB347) : Color.white, weak ? 36 : 30);
            }
            else if (numbers) Popup(u, $"-{dmg}", UIKit.Hex(0xFF6B6B), 28);
        }

        Text purgeWarnText;

        // ───────── 보스 규칙 아이콘 (2026-11-28) ─────────
        // 보스 체력바 아래: 왼쪽 = 보스가 가진 버프, 오른쪽 = 아군이 받는 디버프. 아이콘을 누르면 아래에 설명이 열림 (한 번 더 누르면 닫힘)
        RectTransform ruleIconRoot, ruleDetail;
        Text ruleDetailTitle, ruleDetailBody;
        string ruleDetailOpen;

        struct RuleIcon
        {
            public string Key, Glyph, Value, Name, Desc;
            public bool BossSide;
        }

        /// <summary>규칙 하나하나를 아이콘으로. 수치는 BossRules에서 그대로 읽어서 설명과 실제 값이 어긋나지 않게 함</summary>
        static List<RuleIcon> RuleIcons(BossRules r, Unit boss)
        {
            var list = new List<RuleIcon>();
            string name = boss != null ? boss.Name : "보스";
            int Pct(float v) => Mathf.RoundToInt(v * 100f);
            if (r.DamageTakenCut > 0f)
                list.Add(new RuleIcon { Key = "cut", BossSide = true, Glyph = "방어", Value = $"-{Pct(r.DamageTakenCut)}%", Name = $"받는 피해 {Pct(r.DamageTakenCut)}% 감소",
                    Desc = $"{name}에게 들어가는 모든 피해가 {Pct(r.DamageTakenCut)}% 줄어요 (깎는 양은 올림). 피해 10에 {Pct(r.DamageTakenCut)}%면 {10 - BossRules.Cut(10, r.DamageTakenCut)}을 깎아 {BossRules.Cut(10, r.DamageTakenCut)}만 들어가요. [고정 피해](루시프 등가 역전)는 줄지 않아요" });
            if (r.StatusImmune)
                list.Add(new RuleIcon { Key = "immune", BossSide = true, Glyph = "면역", Value = "상태", Name = "모든 상태이상 면역",
                    Desc = "감전 · 동결 · 부식 · 균열이 걸리지 않아요. 상태이상에 따른 약점 배율(×1.5)도 받지 않아요" });
            var heal = r.Pattern.FirstOrDefault(m => m.Kind == BossMoveKind.Aoe && m.HealPct > 0f);
            if (heal != null || r.PurgeHealPct > 0f)
            {
                var parts = new List<string>();
                if (heal != null) parts.Add($"[{heal.Name}]으로 광역 {heal.Damage}을 준 뒤 최대 체력의 {Pct(heal.HealPct)}% 회복");
                if (r.PurgeHealPct > 0f) parts.Add($"손패 흡수로 빨아들인 카드 1장당 최대 체력의 {Pct(r.PurgeHealPct)}% 회복");
                list.Add(new RuleIcon { Key = "regen", BossSide = true, Glyph = "재생", Value = heal != null ? $"{Pct(heal.HealPct)}%" : "", Name = "자힐",
                    Desc = string.Join(" · ", parts) });
            }
            if (r.Pattern.Count > 0)
            {
                var names = r.Pattern.Select(m => m.Kind == BossMoveKind.PurgeHand ? $"{m.Name}(손패 흡수)" : $"{m.Name}(광역 {m.Damage})");
                list.Add(new RuleIcon { Key = "pattern", BossSide = true, Glyph = "순서", Value = $"{r.Pattern.Count}개", Name = "행동 순서",
                    Desc = $"행동 게이지가 찰 때마다 차례대로 반복해요 (공격은 전부 광역): {string.Join(" → ", names)}" });
            }

            if (r.HandCostUp != 0)
                list.Add(new RuleIcon { Key = "cost", Glyph = "코스트", Value = $"+{r.HandCostUp}", Name = $"손패 코스트 +{r.HandCostUp}",
                    Desc = $"{name}이 살아 있는 동안 손패의 모든 카드 코스트가 {r.HandCostUp} 올라요 (0코스트 카드도)" });
            if (r.BlockBuffs)
                list.Add(new RuleIcon { Key = "block", Glyph = "차단", Value = "버프", Name = "모든 버프 차단",
                    Desc = "오버클럭 · 불사 연결 · 내실 강화 · 잔향 산란 · 임계 가압 · 지속 회복(연쇄 수복 · 완전 수복) · 방호 강화가 걸리지 않아요. 카드는 쓰이고 그 효과만 사라져요" });
            if (r.RestoreCut > 0f)
                list.Add(new RuleIcon { Key = "restore", Glyph = "회복", Value = $"-{Pct(r.RestoreCut)}%", Name = $"회복 · 보호막 {Pct(r.RestoreCut)}% 감소",
                    Desc = $"아군이 받는 회복과 보호막이 {Pct(r.RestoreCut)}% 줄어요 (깎는 양은 올림)" });
            if (r.NaturalSpeedMul < 1f)
                list.Add(new RuleIcon { Key = "slow", Glyph = "속도", Value = $"-{Pct(1f - r.NaturalSpeedMul)}%", Name = $"자연 드로우 · 자연 코스트 회복 {Pct(1f - r.NaturalSpeedMul)}% 감소",
                    Desc = $"시간이 지나 저절로 뽑히는 속도와 저절로 차는 코스트가 원래의 {Pct(r.NaturalSpeedMul)}%로 느려져요. 카드 효과로 뽑거나 얻는 코스트는 그대로예요" });
            if (r.Pattern.Any(m => m.Kind == BossMoveKind.PurgeHand))
                list.Add(new RuleIcon { Key = "purge", Glyph = "흡수", Value = "손패", Name = "손패 흡수",
                    Desc = $"경고 글자가 {r.PurgeWarn:0.#}초 뜨고, 사라진 뒤 {r.PurgeDelay:0.#}초가 지나면 손패를 전부 흡수해요 (덱 · 버린 패로 돌아오지 않음). 그 전에 쓰거나 버리기(D)로 버리면 지킬 수 있어요" +
                           (r.DiscardCooldown > 0f ? $". 이 전투의 버리기 쿨다운은 {r.DiscardCooldown:0}초예요" : "") });
            return list;
        }

        /// <summary>터치: 규칙 아이콘 줄의 오른쪽 끝. 그 오른쪽, 덱 왼쪽에 보스와 이름표가 섬 (좁은 화면일수록 줄을 줄임)</summary>
        float RuleIconRight => marginR >= 400f ? 1580f : marginR >= 150f ? 1290f : 1190f;

        void UpdateRuleIcons(Battle b)
        {
            var r = b.Rules;
            if (r == null || ended)
            {
                if (ruleIconRoot != null) { Destroy(ruleIconRoot.gameObject); ruleIconRoot = null; ruleDetailOpen = null; }
                return;
            }
            if (ruleIconRoot != null) return;

            var boss = b.Enemies.FirstOrDefault(e => e.Rules == r);
            var icons = RuleIcons(r, boss);
            ruleIconRoot = UIKit.Rect("RuleIcons", uiLayer);
            UIKit.Stretch(ruleIconRoot);
            // 터치 (2026-12-13, HIG): 아이콘 안의 글자가 30이라 아이콘도 58 → 104까지. 줄이 길면 폭에 맞게 줄임
            float gap = 8f, y = touch ? 876f : 926f; // 적 체력 막대 · 웨이브 칸과 겹치지 않게 그 아래로
            float left = touch ? 340f : 960f - bossBar.sizeDelta.x / 2f, right = touch ? RuleIconRight : 960f + bossBar.sizeDelta.x / 2f; // 컴퓨터: 적 체력 막대의 양 끝에 맞춤
            var bossIcons = icons.Where(i => i.BossSide).ToList();
            var debuffs = icons.Where(i => !i.BossSide).ToList();
            float size = touch ? Mathf.Clamp((right - left - 60f) / Mathf.Max(1, icons.Count) - gap - 10f, 78f, 104f) : 58f;
            int ruleLabelFont = UIKit.FontSize(14, UIKit.TypeStyle.Caption2);
            float ruleLabelH = touch ? 38f : 18f, ruleLabelUp = touch ? 30f : 15f;
            var bossCol = UIKit.Hex(0x9A3A5C);
            var debuffCol = UIKit.Hex(0x7A2630);
            var lb = UIKit.Label("BossBuffLabel", ruleIconRoot, $"{boss?.Name ?? "보스"} 버프", ruleLabelFont, new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Place(lb.rectTransform, new Vector2(left, y + size / 2 + ruleLabelUp), new Vector2(500, ruleLabelH), new Vector2(0, 0.5f));
            lb.raycastTarget = false;
            var ld = UIKit.Label("DebuffLabel", ruleIconRoot, "받는 디버프", ruleLabelFont, new Color(1, 0.75f, 0.75f, 0.85f), TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.Place(ld.rectTransform, new Vector2(right, y + size / 2 + ruleLabelUp), new Vector2(500, ruleLabelH), new Vector2(1, 0.5f));
            ld.raycastTarget = false;
            for (int i = 0; i < bossIcons.Count; i++)
                MakeRuleIcon(bossIcons[i], new Vector2(left + size / 2 + i * (size + gap), y), size, bossCol);
            for (int i = 0; i < debuffs.Count; i++)
                MakeRuleIcon(debuffs[i], new Vector2(right - size / 2 - (debuffs.Count - 1 - i) * (size + gap), y), size, debuffCol);

            ruleDetail = SteamKit.Frame("RuleDetail", ruleIconRoot, SteamKit.PanelLook("규칙 설명"), new Color(SteamKit.Soot.r, SteamKit.Soot.g, SteamKit.Soot.b, 0.96f), SteamKit.Brass).rectTransform;
            ruleDetail.GetComponent<Image>().raycastTarget = true; // 눌러서 닫기
            Vector2 rd = touch ? new Vector2(1240f, 236f) : new Vector2(900f, 112f); // 터치: 글자 30 · 넉 줄까지
            UIKit.Place(ruleDetail, new Vector2(960, y - size / 2 - 10), rd, new Vector2(0.5f, 1f));
            ruleDetailTitle = UIKit.Label("Title", ruleDetail, "", UIKit.FontSize(19, UIKit.TypeStyle.Caption1), Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Place(ruleDetailTitle.rectTransform, new Vector2(16, rd.y - (touch ? 14f : 12f)), new Vector2(rd.x - 32f, touch ? 42 : 26), new Vector2(0, 1f));
            ruleDetailBody = UIKit.Label("Body", ruleDetail, "", UIKit.FontSize(16, UIKit.TypeStyle.Caption2), new Color(1, 1, 1, 0.85f), TextAnchor.UpperLeft);
            UIKit.Place(ruleDetailBody.rectTransform, new Vector2(16, rd.y - (touch ? 62f : 28f)), new Vector2(rd.x - 32f, rd.y - (touch ? 74f : 36f)), new Vector2(0, 1f));
            ruleDetailBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            ruleDetailTitle.raycastTarget = ruleDetailBody.raycastTarget = false;
            // 설명 칸을 눌러도 닫힘
            var closeBtn = ruleDetail.gameObject.AddComponent<Button>();
            closeBtn.transition = Selectable.Transition.None;
            closeBtn.onClick.AddListener(() => ShowRuleDetail(default));
            ruleDetail.gameObject.SetActive(false);
        }

        void MakeRuleIcon(RuleIcon ic, Vector2 pos, float size, Color color)
        {
            // 2026-12-09 증기 계기판 UI: 보스 버프 = 방패 메달, 받는 디버프 = 팔각 메달 (모양만으로도 어느 쪽인지 구분)
            var m = SteamKit.Medallion(ruleIconRoot, ic.BossSide ? Medal.Shield : Medal.Octagon, null, color, size + 10f, "Rule_" + ic.Key);
            UIKit.Place(m.Root, pos, new Vector2(size + 10f, size + 10f));
            m.Rim.color = ic.BossSide ? UIKit.Hex(0xE8A0BC) : SteamKit.SignalHi;
            float s = size + 10f;
            var g = UIKit.Label("Glyph", m.Root, ic.Glyph, touch ? UIKit.MinFont : ic.Glyph.Length > 2 ? 13 : 16, SteamKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Place(g.rectTransform, new Vector2(s / 2, s * (touch ? 0.64f : 0.62f)), new Vector2(s + 40f, touch ? 36 : 22));
            g.horizontalOverflow = HorizontalWrapMode.Overflow;
            var v = UIKit.Label("Value", m.Root, ic.Value, UIKit.FontSize(12, UIKit.TypeStyle.Caption2), SteamKit.BrassHi, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Place(v.rectTransform, new Vector2(s / 2, s * (touch ? 0.32f : 0.36f)), new Vector2(s + 40f, touch ? 36 : 18));
            v.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (touch) { UIKit.AddOutline(g, new Color(0, 0, 0, 0.6f), 1f); UIKit.AddOutline(v, new Color(0, 0, 0, 0.8f), 1f); }
            MedalButton(m, () => ShowRuleDetail(ic), 2f); // 눌러서 설명 열기
        }

        /// <summary>규칙 아이콘을 눌렀을 때: 그 규칙의 설명을 열고, 같은 아이콘을 다시 누르면 닫음 (Key가 없으면 닫기)</summary>
        void ShowRuleDetail(RuleIcon ic)
        {
            if (ruleDetail == null) return;
            if (ic.Key == null || ruleDetailOpen == ic.Key)
            {
                ruleDetailOpen = null;
                ruleDetail.gameObject.SetActive(false);
                return;
            }
            ruleDetailOpen = ic.Key;
            ruleDetailTitle.text = $"<color=#{(ic.BossSide ? "E07AA0" : "FF8A80")}>{(ic.BossSide ? "보스 버프" : "디버프")}</color>  {ic.Name}";
            ruleDetailBody.text = ic.Desc;
            ruleDetail.gameObject.SetActive(true);
            ruleDetail.SetAsLastSibling();
            ruleIconRoot.SetAsLastSibling(); // 전투 시작 알림 같은 다른 글자가 설명 칸 위로 비치지 않게
        }

        /// <summary>
        /// 최종 보스 (아멜칸토) 손패 소멸 경고. 전투 쪽 남은 경고 시간(Battle.PurgeWarnLeft) 동안만 화면 가운데에 깜빡이고,
        /// 글자가 사라지고 1초 뒤에 손패가 흡수됨. 전투 시간 기준이라 일시정지하면 경고도 같이 멈춤
        /// </summary>
        void UpdatePurgeWarn(Battle b)
        {
            float left = b.PurgeWarnLeft;
            if (left <= 0f || ended)
            {
                if (purgeWarnText != null) purgeWarnText.gameObject.SetActive(false);
                return;
            }
            if (purgeWarnText == null)
            {
                purgeWarnText = UIKit.Label("PurgeWarn", uiLayer, "", 40, UIKit.Hex(0xFF5A6E), TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Place(purgeWarnText.rectTransform, new Vector2(960, 700), new Vector2(1600, 110));
                UIKit.AddOutline(purgeWarnText, new Color(0, 0, 0, 0.9f), 3f);
                purgeWarnText.raycastTarget = false; // 뒤에 있는 적 · 카드를 누를 수 있게
            }
            purgeWarnText.gameObject.SetActive(true);
            float grace = b.Rules != null ? b.Rules.PurgeDelay : 1f;
            purgeWarnText.text = $"손패 흡수 경고!\n<size={UIKit.FontSize(24, UIKit.TypeStyle.Caption1)}>이 글자가 사라지고 {grace:0.#}초 뒤 손패를 전부 흡수해요 · 지금 쓰거나 버리세요{(touch ? "" : " (D)")}</size>";
            float blink = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f));
            var col = UIKit.Hex(0xFF5A6E);
            purgeWarnText.color = new Color(col.r, col.g, col.b, blink);
        }

        void OnEnemyActed(Unit e, string skill)
        {
            if (!unitViews.TryGetValue(e, out var ev)) return;
            ev.Lunge(Vector2.left);
            Popup(e, skill, UIKit.Hex(0xFFA43A), 22, 60f);
            if (e.AoeEvery > 0 && skill == e.AoeName || e.Rules != null && e.Rules.IsAoeName(skill)) Burst(ev.HomePos, UIKit.Hex(0xFF7A3A), 26, 420f); // 광역 공격
        }

        void OnEpiphany(CardDef def, bool divine)
        {
            var col = divine ? UIKit.Hex(0xFF8CF0) : UIKit.Hex(0xFFE08A);
            CenterBanner(divine ? $"초강화!  {def.Name}" : $"강화!  {def.Name}", col);
            Burst(new Vector2(960, 740), col, 30, 380f);
        }

        void OnEnded(BattleResult result)
        {
            ended = true;
            if (tutorial != null) { StartCoroutine(TutorialEnd(result)); return; } // 튜토리얼: 결과 화면 대신 완료 화면
            finalBattle = Battle.Encounter != null && Battle.Encounter.Enemies.Any(u => u.Rules != null);
            if (finalBattle && result == BattleResult.Victory && !Battle.Run.IsPrototype) nayuJoinedNow = NayuUnlock.Grant();
            GraftRecord.Report(Battle.Graft); // 비스티 [접목] 최고 기록은 여정이 끝나도 남음
            // 도전 스테이지 클리어 보상은 없음 (2026-11-30: 영혼석은 여정 30층을 모두 돌파했을 때만 생기게 바꿈). 깬 기록만 남김 → 다음 스테이지가 열림 (2026-12-01)
            var challengeRun = Battle.Run.Challenge;
            if (challengeRun != null && result == BattleResult.Victory) challengeFirstClear = ChallengeStore.MarkCleared(challengeRun.Stage, Battle.Time);
            // 스토리 (2026-12-02): 이기면 그 장을 깬 것으로 기록 → 다음 장이 열림 (전투 뒤 대화를 건너뛰어도 남음)
            if (Battle.Run.Story != null && result == BattleResult.Victory) storyFirstClear = StoryStore.MarkCleared(Battle.Run.Story.Chapter);
            // 숙련도 (2026-12-09): 여정은 끝나거나(패배) 30층을 모두 돌파한 순간 한 번, 도전 스테이지는 깰 때마다
            var endRun = Battle.Run;
            if (challengeRun != null && result == BattleResult.Victory) ProficiencyStore.SettleChallenge(endRun);
            else if (Proficiency.EarnsJourneyExp(endRun) && (result == BattleResult.Defeat || endRun.Map.JourneyCleared)) ProficiencyStore.SettleJourney(endRun);
            // 여정 난이도 (2026-12-08): 이 난이도로 30층을 처음 돌파하면 다음 난이도가 열림
            if (result == BattleResult.Victory && !endRun.IsPrototype && !endRun.IsTutorial && endRun.Map != null && endRun.Map.JourneyCleared)
                difficultyUnlockedNow = DifficultyStore.MarkCleared(endRun.Difficulty);
            StartCoroutine(ShowEndOverlay(result));
        }

        void AddCombo(string name, Color color)
        {
            Battle.ComboCounts.TryGetValue(name, out int n);
            combos[name] = (n, Time.unscaledTime, color);
        }

        Vector2 UnitPos(Unit u) => unitViews.TryGetValue(u, out var v) ? v.HomePos : new Vector2(960, 600);

        /// <summary>떠오르는 글자. lead가 있으면 그 아이콘을 글자 앞에 (낱말 대신, 2026-12-18)</summary>
        void Popup(Unit u, string text, Color color, int size, float yOffset = 0f, Glyph? lead = null)
        {
            float h = unitViews.TryGetValue(u, out var v) ? v.BodySize : 100f;
            var pos = UnitPos(u) + new Vector2(Random.Range(-40f, 40f), h * 0.5f + 20f + yOffset + Random.Range(0f, 30f));
            StartCoroutine(PopupRoutine(text, color, size, pos, lead));
        }

        IEnumerator PopupRoutine(string text, Color color, int size, Vector2 pos, Glyph? lead = null)
        {
            var t = UIKit.Label("Popup", fxLayer, text, Mathf.Max(size, UIKit.MinFont), color, TextAnchor.MiddleCenter, FontStyle.Bold); // 터치: 30보다 작은 알림 글자는 30으로
            UIKit.Place(t.rectTransform, pos, new Vector2(touch ? 620 : 420, 50));
            UIKit.AddOutline(t, new Color(0, 0, 0, 0.9f), 2f);
            Image icon = null;
            if (lead != null) { MenuKit.LeadIcon(t, lead.Value, color); icon = t.transform.Find("LeadIcon").GetComponent<Image>(); UIKit.AddOutline(icon, new Color(0, 0, 0, 0.9f), 2f); }
            for (float e = 0; e < 0.9f; e += Time.unscaledDeltaTime)
            {
                float k = e / 0.9f;
                t.rectTransform.anchoredPosition = pos + new Vector2(0, 70f * UIKit.EaseOutCubic(k));
                float pop = e < 0.1f ? Mathf.Lerp(1.5f, 1f, e / 0.1f) : 1f;
                t.rectTransform.localScale = Vector3.one * pop;
                t.color = new Color(color.r, color.g, color.b, 1f - Mathf.Clamp01((k - 0.6f) / 0.4f));
                if (icon != null) icon.color = t.color;
                yield return null;
            }
            Destroy(t.gameObject);
        }

        void Burst(Vector2 center, Color color, int count, float speed)
        {
            count = Mathf.CeilToInt(count * GameSettings.ParticleScale); // 설정 [카드 이펙트]: 간단히 = 절반, 끔 = 없음 (2026-12-01)
            for (int i = 0; i < count; i++) StartCoroutine(Particle(center, color, speed));
        }

        IEnumerator Particle(Vector2 center, Color color, float speed)
        {
            var img = UIKit.Img("Particle", fxLayer, UIKit.Glow, color);
            float size = Random.Range(10f, 26f);
            UIKit.Place(img.rectTransform, center, new Vector2(size, size));
            Vector2 vel = Random.insideUnitCircle.normalized * speed * Random.Range(0.4f, 1.1f);
            float life = Random.Range(0.35f, 0.7f);
            Vector2 p = center;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                p += vel * Time.unscaledDeltaTime;
                vel *= 0.94f;
                img.rectTransform.anchoredPosition = p;
                img.color = new Color(color.r, color.g, color.b, 1f - t / life);
                yield return null;
            }
            Destroy(img.gameObject);
        }

        void Toast(string msg, Color color)
        {
            StartCoroutine(ToastRoutine(msg, color));
        }

        IEnumerator ToastRoutine(string msg, Color color)
        {
            float tw = touch ? 1920f + marginL + marginR - 160f : 1000f;
            // 터치: 가장 작은 글자로도 한 줄에 안 들어가면 (16:9의 "이번 전투에 반짝이는 카드 …") 두 줄로 적고 알림 자리도 두 칸을 씀 (2026-12-13: 뒷부분이 사라졌음)
            int lines = touch && UIKit.TextWidth(msg, UIKit.MinFont, FontStyle.Bold) > tw ? 2 : 1;
            int slot = activeToasts;
            activeToasts += lines;
            int toastFont = UIKit.FontSize(22, UIKit.TypeStyle.Caption1);
            var t = UIKit.Label("Toast", uiLayer, msg, toastFont, color, TextAnchor.MiddleCenter, FontStyle.Bold);
            // 긴 알림이 두 줄로 넘쳐 아래 알림과 겹치던 것 (2026-12-07): 터치면 화면 폭을 넓게 쓰고, 그래도 길면 한 줄에 들어갈 때까지 글자를 줄임
            float toastY = 860f;
            if (touch && (Battle.Enemies.Count >= UnitView.FoldTraitAt || Battle.Rules != null)) { toastY = 452f; t.transform.SetParent(flyLayer, false); } // 적이 많거나 규칙 아이콘이 있으면 위쪽이 꽉 차서, 이름표 아래 · 손패 위의 띠에
            UIKit.Place(t.rectTransform, new Vector2(960 + (marginR - marginL) / 2f, toastY - (slot % 4) * (touch ? 44 : 34) - (lines - 1) * 22f), new Vector2(tw, touch ? 42 * lines : 32));
            t.resizeTextForBestFit = true; t.resizeTextMinSize = touch ? UIKit.MinFont : 14; t.resizeTextMaxSize = toastFont;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            UIKit.AddOutline(t, new Color(0, 0, 0, 0.9f), 2f);
            for (float e = 0; e < 2f; e += Time.unscaledDeltaTime)
            {
                t.color = new Color(color.r, color.g, color.b, 1f - Mathf.Clamp01((e - 1.4f) / 0.6f));
                yield return null;
            }
            activeToasts -= lines;
            Destroy(t.gameObject);
        }

        /// <summary>왼쪽 띠 알림. charId에 얼굴 그림이 있으면 머리글자 대신 사각 얼굴</summary>
        void Banner(string title, string sub, Color color, string charId = null)
        {
            StartCoroutine(BannerRoutine(title, sub, color, charId));
        }

        IEnumerator BannerRoutine(string title, string sub, Color color, string charId)
        {
            int slot = activeBanners++;
            var panel = UIKit.Img("Banner", uiLayer, null, new Color(0.04f, 0.04f, 0.07f, 0.85f));
            float y = 880 - (slot % 3) * 120;
            float bx = -marginL; // 터치: 화면 왼쪽 끝에서 들어옴
            UIKit.Place(panel.rectTransform, new Vector2(bx - 720, y), new Vector2(720, 104), new Vector2(0, 0.5f));
            var stripe = UIKit.Img("Stripe", panel.transform, null, color);
            UIKit.Place(stripe.rectTransform, new Vector2(0, 52), new Vector2(150, 104), new Vector2(0, 0.5f));
            var face = CharacterArt.IconSquare(charId);
            if (face != null)
            {
                var pic = UIKit.Img("Face", stripe.transform, face, Color.white);
                UIKit.Place(pic.rectTransform, new Vector2(75, 52), new Vector2(98, 98));
            }
            else
            {
                var portrait = UIKit.Label("Portrait", stripe.transform, sub.Substring(0, 1), 64, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Stretch(portrait.rectTransform);
            }
            var tt = UIKit.Label("Title", panel.transform, title, 46, Color.white, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
            UIKit.Place(tt.rectTransform, new Vector2(176, 62), new Vector2(540, 56), new Vector2(0, 0.5f));
            UIKit.AddOutline(tt, color, 2f);
            var st = UIKit.Label("Sub", panel.transform, sub, UIKit.FontSize(18, UIKit.TypeStyle.Caption2), new Color(1, 1, 1, 0.75f), TextAnchor.MiddleLeft);
            UIKit.Place(st.rectTransform, new Vector2(178, 22), new Vector2(540, touch ? 38 : 24), new Vector2(0, 0.5f));
            st.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (touch) tt.rectTransform.anchoredPosition = new Vector2(176, 68); // 아래 줄 글자가 커진 만큼 제목을 조금 위로

            for (float t = 0; t < 0.22f; t += Time.unscaledDeltaTime)
            {
                panel.rectTransform.anchoredPosition = new Vector2(bx + Mathf.Lerp(-720, 0, UIKit.EaseOutCubic(t / 0.22f)), y);
                yield return null;
            }
            panel.rectTransform.anchoredPosition = new Vector2(bx, y);
            yield return new WaitForSecondsRealtime(1.1f);
            for (float t = 0; t < 0.25f; t += Time.unscaledDeltaTime)
            {
                panel.rectTransform.anchoredPosition = new Vector2(bx + Mathf.Lerp(0, -760, UIKit.EaseInCubic(t / 0.25f)), y);
                yield return null;
            }
            activeBanners--;
            Destroy(panel.gameObject);
        }

        void CenterBanner(string text, Color color)
        {
            StartCoroutine(CenterBannerRoutine(text, color));
        }

        // ───────────────────────────── 웨이브 알림 (2026-11-22) ─────────────────────────────
        // 화면이 어두워지고, 글자가 깨져 보이다가 자리를 잡음: FIRST / SECOND / FINAL WAVE + 전투 종류에 따른 한마디.
        // 전투 쪽(Battle.WaveBreak)이 남은 시간을 쥐고 있어서, 일시정지하면 알림도 같이 멈춤
        GameObject waveBanner;
        CanvasGroup waveGroup;
        Text waveMain, waveGhostA, waveGhostB;
        RectTransform waveTitleBox;
        string waveTitleText;
        float waveScrambleAt;
        const string WaveGlitchChars = "#%&$@?!/=+*0123456789";

        static Color WaveColor(string kind) =>
            kind == "보스" ? UIKit.Hex(0xFF5A6E) : kind == "정예" ? UIKit.Hex(0xFF9A3A) : UIKit.Hex(0xFFD36B);

        void OnWaveIncoming(int wave, int total)
        {
            if (waveBanner != null) Destroy(waveBanner);
            string kind = Battle.Encounter != null ? Battle.Encounter.Kind : "일반";
            var col = WaveColor(kind);
            if (!GameSettings.Current.waveBanner)
            {
                // 설정 [웨이브 알림: 한 줄] (2026-12-01): 화면을 가리지 않고 위쪽 한 줄 알림만. 기다리는 시간(Battle.WaveBreak)은 그대로
                waveBanner = null;
                Toast($"{Encounters.WaveTitle(wave, total)}  {wave + 1}/{total} · {Encounters.WaveCheer(kind, wave, total)}", col);
                return;
            }

            var root = UIKit.Rect("WaveBanner", uiLayer);
            UIKit.Stretch(root);
            waveBanner = root.gameObject;
            waveGroup = waveBanner.AddComponent<CanvasGroup>();
            waveGroup.blocksRaycasts = false;
            waveGroup.interactable = false;
            waveGroup.alpha = 0f;

            var dim = UIKit.Img("Dim", root, null, new Color(0.02f, 0.02f, 0.04f, 0.66f));
            UIKit.Stretch(dim.rectTransform); MobileUI.Bleed(dim); // 넓은 화면: 무대 밖 좌우까지 덮음
            dim.raycastTarget = false;
            var band = UIKit.Img("Band", root, null, new Color(0f, 0f, 0f, 0.5f)); // 글자 뒤의 띠: 전투원 · 적과 겹쳐도 글자가 읽히게
            float fw = FieldW, fl = 960f - fw / 2f; // 터치 · 넓은 화면이면 띠 · 눈금도 화면 양 끝까지
            UIKit.Place(band.rectTransform, new Vector2(960f, 668f), new Vector2(fw, 400f));
            band.raycastTarget = false;

            // 압력계 눈금 선: 왼쪽부터 초록 → 노랑 → 빨강, 웨이브마다 마름모 하나
            const float lineY = 652f;
            var parts = new[] { UIKit.Hex(0x5BD98A, 0.85f), UIKit.Hex(0xFFD36B, 0.85f), UIKit.Hex(0xFF5A6E, 0.85f) };
            for (int i = 0; i < parts.Length; i++)
            {
                var seg = UIKit.Img("Line", root, null, parts[i]);
                UIKit.Place(seg.rectTransform, new Vector2(fl + fw / 6f + i * fw / 3f, lineY), new Vector2(fw / 3f, 3f));
                seg.raycastTarget = false;
            }
            int tickN = Mathf.RoundToInt(fw / 40f);
            for (int i = 0; i <= tickN; i++)
            {
                var tick = UIKit.Img("Tick", root, null, new Color(1, 1, 1, i % 4 == 0 ? 0.35f : 0.16f));
                UIKit.Place(tick.rectTransform, new Vector2(fl + i * 40f, lineY - (i % 4 == 0 ? 9f : 6f)), new Vector2(2f, i % 4 == 0 ? 14f : 8f));
                tick.raycastTarget = false;
            }
            for (int i = 0; i < total; i++)
            {
                float x = 960f + (i - (total - 1) / 2f) * 240f;
                bool now = i == wave;
                var pip = UIKit.Img("Pip", root, UIKit.Diamond, now ? col : i < wave ? UIKit.Hex(0x8C7A5A) : UIKit.Neutral(0x3B4152));
                UIKit.Place(pip.rectTransform, new Vector2(x, lineY), now ? new Vector2(40f, 40f) : new Vector2(22f, 22f));
                pip.raycastTarget = false;
                var num = UIKit.Label("PipNum", root, (i + 1).ToString(), touch ? (now ? 36 : UIKit.MinFont) : now ? 20 : 15, now ? Color.white : new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Place(num.rectTransform, new Vector2(x, lineY - (touch ? 44f : 36f)), new Vector2(60f, touch ? 40f : 24f));
                num.raycastTarget = false;
            }

            // 큰 글자: 빨강 · 청록 잔상 2장 + 본 글자
            waveTitleText = Encounters.WaveTitle(wave, total);
            waveTitleBox = UIKit.Rect("Title", root);
            UIKit.Place(waveTitleBox, new Vector2(960f, 762f), new Vector2(1700f, 140f));
            Text Layer(string name, Color c)
            {
                var t = UIKit.Label(name, waveTitleBox, waveTitleText, 112, c, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
                UIKit.Stretch(t.rectTransform);
                t.supportRichText = false;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                t.raycastTarget = false;
                return t;
            }
            waveGhostA = Layer("GhostA", new Color(1f, 0.25f, 0.3f, 0.85f));
            waveGhostB = Layer("GhostB", new Color(0.3f, 0.95f, 1f, 0.85f));
            waveMain = Layer("Main", Color.white);
            UIKit.AddOutline(waveMain, new Color(col.r * 0.45f, col.g * 0.45f, col.b * 0.45f, 0.95f), 4f);
            float half = Mathf.Min(760f, waveMain.preferredWidth * 0.5f + 70f);
            for (int side = -1; side <= 1; side += 2)
            {
                var mark = UIKit.Img("Mark", waveTitleBox, UIKit.Diamond, col);
                UIKit.Place(mark.rectTransform, new Vector2(850f + side * half, 70f), new Vector2(44f, 44f));
                mark.raycastTarget = false;
            }

            // 작은 글자: [2/3] + 한마디, 그 아래 무슨 전투인지
            var cheer = UIKit.Label("Cheer", root, Encounters.WaveCheer(kind, wave, total), 40, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            cheer.horizontalOverflow = HorizontalWrapMode.Overflow;
            cheer.raycastTarget = false;
            float cw = cheer.preferredWidth;
            float tagW = touch ? 104f : 86f;
            float left = 960f - (tagW + 18f + cw) / 2f;
            var tag = UIKit.Img("Tag", root, UIKit.RoundRectSmall, col, true);
            UIKit.Place(tag.rectTransform, new Vector2(left, 574f), new Vector2(tagW, 44f), new Vector2(0, 0.5f));
            tag.raycastTarget = false;
            var tagText = UIKit.Label("TagText", tag.transform, $"{wave + 1}/{total}", UIKit.FontSize(26, UIKit.TypeStyle.Caption1), UIKit.Neutral(0x151821), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(tagText.rectTransform);
            UIKit.Place(cheer.rectTransform, new Vector2(left + tagW + 18f, 574f), new Vector2(cw + 20f, 50f), new Vector2(0, 0.5f));
            UIKit.AddOutline(cheer, new Color(0, 0, 0, 0.9f), 2f);
            var info = UIKit.Label("Info", root, $"{kind} 전투 · {(Battle.Encounter != null ? Battle.Encounter.Name : "")}", UIKit.FontSize(20, UIKit.TypeStyle.Caption1), new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter);
            UIKit.Place(info.rectTransform, new Vector2(960f, touch ? 514f : 522f), new Vector2(1400f, touch ? 42f : 28f));
            info.raycastTarget = false;

            waveScrambleAt = 0f;
            UpdateWaveBanner();
        }

        void UpdateWaveBanner()
        {
            if (waveBanner == null) return;
            var b = Battle;
            if (!b.InWaveBreak || b.Result != BattleResult.None)
            {
                Destroy(waveBanner);
                waveBanner = null;
                return;
            }
            float p = 1f - b.WaveBreak / BattleConfig.WaveIntroSeconds; // 0 → 1
            waveGroup.alpha = Mathf.Clamp01(p / 0.1f) * (1f - Mathf.Clamp01((p - 0.86f) / 0.14f));

            float glitch = 1f - Mathf.Clamp01(p / 0.3f); // 1 → 0: 처음 0.3 동안 깨져 보임
            if (glitch > 0f)
            {
                if (Time.unscaledTime >= waveScrambleAt)
                {
                    waveScrambleAt = Time.unscaledTime + 0.045f;
                    var chars = waveTitleText.ToCharArray();
                    for (int i = 0; i < chars.Length; i++)
                        if (chars[i] != ' ' && Random.value < glitch * 0.85f) chars[i] = WaveGlitchChars[Random.Range(0, WaveGlitchChars.Length)];
                    string scrambled = new string(chars);
                    waveMain.text = waveGhostA.text = waveGhostB.text = scrambled;
                    waveGhostA.rectTransform.anchoredPosition = new Vector2(Random.Range(-34f, 34f), Random.Range(-8f, 8f)) * glitch;
                    waveGhostB.rectTransform.anchoredPosition = new Vector2(Random.Range(-34f, 34f), Random.Range(-8f, 8f)) * glitch;
                }
                waveGhostA.color = new Color(1f, 0.25f, 0.3f, 0.85f * glitch);
                waveGhostB.color = new Color(0.3f, 0.95f, 1f, 0.85f * glitch);
                waveMain.color = new Color(1, 1, 1, 0.55f + 0.45f * (1f - glitch));
            }
            else if (waveMain.text != waveTitleText || waveGhostA.color.a > 0f)
            {
                waveMain.text = waveGhostA.text = waveGhostB.text = waveTitleText;
                waveMain.color = Color.white;
                waveGhostA.color = waveGhostB.color = new Color(1, 1, 1, 0f);
                waveGhostA.rectTransform.anchoredPosition = waveGhostB.rectTransform.anchoredPosition = Vector2.zero;
            }
            waveTitleBox.localScale = Vector3.one * (1f + 0.14f * glitch);
        }

        IEnumerator CenterBannerRoutine(string text, Color color)
        {
            var t = UIKit.Label("Epiphany", uiLayer, text, 54, color, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            UIKit.Place(t.rectTransform, new Vector2(960, 740), new Vector2(1200, 80));
            UIKit.AddOutline(t, new Color(0.3f, 0.15f, 0f, 0.95f), 3f);
            for (float e = 0; e < 1.6f; e += Time.unscaledDeltaTime)
            {
                float pop = e < 0.18f ? UIKit.EaseOutBack(e / 0.18f) : 1f;
                t.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, pop);
                t.color = new Color(color.r, color.g, color.b, 1f - Mathf.Clamp01((e - 1.1f) / 0.5f));
                yield return null;
            }
            Destroy(t.gameObject);
        }

        // ───────────────────────────── 모달 (조커 / 초강화 / 종료) ─────────────────────────────
        void UpdateModal()
        {
            if (ended) return;
            var choice = Battle.CurrentChoice;
            if (ReferenceEquals(choice, modalFor)) return;
            if (modal != null) Destroy(modal);
            modal = null;
            modalFor = choice;
            // 오토가 대신 처리하는 건 조커뿐. 초강화는 오토여도 선택 화면을 띄움
            bool autoHandles = autoOn && (choice is JokerChoice || choice is DiscardPickChoice);
            if (choice == null || autoHandles) { modalFor = autoHandles ? null : choice; return; }

            if (choice is JokerChoice jc) modal = BuildJokerModal(jc);
            else if (choice is DivineChoice dc) modal = BuildDivineModal(dc);
            else if (choice is DiscardPickChoice dp) modal = BuildDiscardPickModal(dp);
        }

        /// <summary>화면 가운데 창. use = 창의 쓰임 (쓰임마다 테두리가 다름: SteamKit.PanelLook)</summary>
        RectTransform ModalPanel(string title, Vector2 size, out GameObject root, string use = "전투 선택")
        {
            var dimImg = UIKit.Img("ModalDim", modalLayer, null, new Color(0, 0, 0, 0.72f));
            UIKit.Stretch(dimImg.rectTransform); MobileUI.Bleed(dimImg); // 넓은 화면: 무대 밖 좌우까지 덮음
            dimImg.raycastTarget = true;
            root = dimImg.gameObject;
            var panel = SteamKit.Frame("Panel", dimImg.transform, SteamKit.PanelLook(use), SteamKit.Panel, SteamKit.Brass);
            UIKit.Place(panel.rectTransform, new Vector2(960, 560), size);
            var tt = UIKit.Label("Title", panel.transform, title, 30, SteamKit.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            tt.font = UIKit.TitleFont;
            UIKit.Place(tt.rectTransform, new Vector2(size.x / 2, size.y - 40), new Vector2(size.x - 40, 44));
            modalK = 1f;
            return panel.rectTransform;
        }

        /// <summary>
        /// 터치 (2026-12-13, HIG 최소 글자 30): 전투 중 선택 창(조커 · 버릴 카드 · 초강화 · 이벤트 고르기 · 새 리더)을 화면에 들어가는 만큼 통째로 키움 (최대 1.875배 = 16 → 30).
        /// 큰 창은 그만큼 못 키우므로, 창 안의 글자는 Mf(컴퓨터 크기)로 적어서 모자란 만큼 글자 크기를 올림. ModalPanel 바로 뒤에 부름
        /// </summary>
        void ZoomModal(RectTransform panel, bool keepPos = false)
        {
            modalK = 1f;
            if (!touch) return;
            var size = panel.sizeDelta;
            modalK = Mathf.Min(1.875f, Mathf.Min(ModalMaxW / size.x, 1050f / size.y));
            panel.localScale = new Vector3(modalK, modalK, 1f);
            if (!keepPos) panel.anchoredPosition = new Vector2(960f, 540f);
        }
        float modalK = 1f;
        /// <summary>터치: 키운 창이 쓸 수 있는 폭 (16:9에서 1880, 긴 화면은 양 끝까지)</summary>
        static float ModalMaxW => Mathf.Max(1880f, MobileUI.EdgeR - MobileUI.EdgeL);
        /// <summary>키운 창 안의 글자 크기: 컴퓨터는 pc 그대로, 터치는 창 배율을 곱했을 때 30 이상이 되는 크기</summary>
        int Mf(int pc) => touch ? Mathf.Max(pc, Mathf.CeilToInt(UIKit.MinFont / modalK)) : pc;
        /// <summary>키운 창 안의 버튼: 창째로 커졌으니 TouchGrow가 또 키우지 않게</summary>
        static Button NoGrow(Button b) { TouchGrow.Skip(b); return b; }

        GameObject BuildJokerModal(JokerChoice jc)
        {
            if (touch) return BuildJokerModalTouch(jc);
            var panel = ModalPanel(jc.Epiphany ? "조커 (강화, 2장): 가져올 카드를 고르세요" : "조커: 가져올 카드를 고르세요",
                new Vector2(1320, 760), out var root);
            var sub = UIKit.Label("Sub", panel, "게임이 잠깐 멈춰 있어요. 가져온 카드는 0코스트가 되고 원래 코스트만큼 코스트를 돌려받아요 (원래 0이면 1). 같은 색 파생 카드도 생겨요.", Mf(16), new Color(1, 1, 1, 0.7f));
            UIKit.Place(sub.rectTransform, new Vector2(660, 680), new Vector2(1260, 24));

            BuildPickSection(panel, $"뽑을 패 ({Battle.Deck.Count}) · 왼쪽이 맨 위", Battle.Deck, new Vector2(660, 640));
            BuildPickSection(panel, $"버린 패 ({Battle.Discard.Count})", Battle.Discard, new Vector2(660, 340));

            var skip = NoGrow(UIKit.Btn("Skip", panel, "가져오지 않기", UIKit.Neutral(0x30343F), Color.white, Mf(18)));
            UIKit.Place((RectTransform)skip.transform, new Vector2(660, 34), new Vector2(200, 44));
            skip.onClick.AddListener(() => Battle.ResolveJoker(null));
            return root;
        }

        /// <summary>과적 압쇄: 손패에서 버릴 카드를 고름 (2026-11-29). 하나 고를 때마다 창을 다시 그림</summary>
        GameObject BuildDiscardPickModal(DiscardPickChoice dp)
        {
            if (touch) return BuildDiscardPickModalTouch(dp);
            var panel = ModalPanel($"버릴 카드를 고르세요 (남은 {dp.Left}장)", new Vector2(1320, 480), out var root);
            var sub = UIKit.Label("Sub", panel, "게임이 잠깐 멈춰 있어요. 카드 효과로 버리는 것이라 [버려질 때] 효과와 강화 발동이 일어나요.", Mf(16), new Color(1, 1, 1, 0.7f));
            UIKit.Place(sub.rectTransform, new Vector2(660, 400), new Vector2(1260, 24));
            BuildPickSection(panel, $"손패 ({Battle.Hand.Count})", Battle.Hand, new Vector2(660, 360), c => { Battle.ResolveDiscardPick(c); modalFor = null; });
            return root;
        }

        void BuildPickSection(RectTransform panel, string label, List<CardInstance> cards, Vector2 topCenter, System.Action<CardInstance> onPick = null)
        {
            var l = UIKit.Label("Label", panel, label, Mf(20), UIKit.Hex(0xFFD36B), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Place(l.rectTransform, topCenter + new Vector2(-600, -28), new Vector2(1200, 28), new Vector2(0, 0.5f));
            var area = UIKit.Rect("Grid", panel);
            UIKit.Place(area, topCenter + new Vector2(0, -50), new Vector2(1240, 250), new Vector2(0.5f, 1f));
            var grid = area.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(196, 52);
            grid.spacing = new Vector2(8, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 6;
            grid.childAlignment = TextAnchor.UpperLeft;
            if (cards.Count == 0)
            {
                var empty = UIKit.Label("Empty", area, "(비어 있음)", Mf(18), new Color(1, 1, 1, 0.4f));
                empty.rectTransform.sizeDelta = new Vector2(196, 52);
            }
            foreach (var c in cards.ToList())
            {
                var pick = c;
                PickCell(area, c, () => { if (onPick != null) onPick(pick); else Battle.ResolveJoker(pick); });
            }
        }

        /// <summary>카드 고르기 칸 하나: 왼쪽 색 띠 + 이름 (강 · 초) + 코스트</summary>
        Button PickCell(Transform parent, CardInstance c, System.Action onClick)
        {
            var btn = NoGrow(UIKit.Btn("Pick", parent, "", UIKit.Neutral(0x2A2E3A), Color.white, Mf(17)));
            var txt = btn.GetComponentInChildren<Text>();
            txt.alignment = TextAnchor.MiddleLeft;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.rectTransform.offsetMin = new Vector2(22, 2);
            string epi = Battle.DivineOf(c.Def) != DivineKind.None ? " <color=#FF8CF0>초</color>" : Battle.IsEpiphany(c.Def) ? " <color=#FFE08A>강</color>" : "";
            txt.text = $"<b>{c.Def.Name}</b>{epi}  <color=#B8AA9B>{Battle.PayCost(c):0.##}코</color>";
            var stripe = UIKit.Img("Stripe", btn.transform, null, UIKit.CardColorOf(c.Def.Color));
            stripe.rectTransform.anchorMin = new Vector2(0, 0);
            stripe.rectTransform.anchorMax = new Vector2(0, 1);
            stripe.rectTransform.pivot = new Vector2(0, 0.5f);
            stripe.rectTransform.sizeDelta = new Vector2(10, -8);
            stripe.rectTransform.anchoredPosition = new Vector2(4, 0);
            btn.onClick.AddListener(() => onClick());
            return btn;
        }

        // ── 터치의 카드 고르기 창 (2026-12-13 반응형): 창이 화면 폭을 쓰고, 한 줄 칸 수는 폭에 맞춰 정함. 카드가 많으면 세로로 밀어 봄 ──
        const float PickH = 64f, PickGap = 10f, PickMinW = 268f;

        /// <summary>머리글 + 카드 칸들을 목록의 y부터 쌓음. 다음 y를 돌려줌</summary>
        float PickRows(RectTransform body, string label, List<CardInstance> cards, float y, float width, int cols, System.Action<CardInstance> onPick)
        {
            var l = UIKit.Label("Label", body, label, Mf(20), UIKit.Hex(0xFFD36B), TextAnchor.MiddleLeft, FontStyle.Bold);
            MenuKit.Top(l.rectTransform, 4f, y, new Vector2(width - 8f, 34f));
            y += 40f;
            if (cards.Count == 0)
            {
                var none = UIKit.Label("Empty", body, "(비어 있음)", Mf(18), new Color(1, 1, 1, 0.4f), TextAnchor.MiddleLeft);
                MenuKit.Top(none.rectTransform, 4f, y, new Vector2(width - 8f, PickH));
                return y + PickH + PickGap;
            }
            float cw = (width - (cols - 1) * PickGap) / cols;
            var list = cards.ToList();
            for (int i = 0; i < list.Count; i++)
            {
                var pick = list[i];
                MenuKit.Top((RectTransform)PickCell(body, pick, () => onPick(pick)).transform, i % cols * (cw + PickGap), y + i / cols * (PickH + PickGap), new Vector2(cw, PickH));
            }
            return y + (list.Count + cols - 1) / cols * (PickH + PickGap);
        }

        GameObject BuildJokerModalTouch(JokerChoice jc)
        {
            // 카드가 적으면 창을 낮게 만들어 크게 키우고, 많으면 낮은 배율 + 세로 스크롤. W는 키웠을 때 (ZoomModal) 화면 폭을 다 쓰는 폭
            float W = 0f, H = 760f;
            int Cols(float w) => Mathf.Max(3, Mathf.FloorToInt((w - 80f - 16f + PickGap) / (PickMinW + PickGap)));
            float Pile(int n, int c) => 40f + Mathf.Max(1, (n + c - 1) / c) * (PickH + PickGap);
            for (float k = 1.875f; ; k -= 0.06f)
            {
                k = Mathf.Max(k, 1050f / 760f);
                W = ModalMaxW / k;
                H = 136f + Pile(Battle.Deck.Count, Cols(W)) + 14f + Pile(Battle.Discard.Count, Cols(W)) + 96f;
                if (H * k <= 1050f) break;
                if (k <= 1050f / 760f + 0.001f) { H = 760f; break; }
            }
            var panel = ModalPanel(jc.Epiphany ? "조커 (강화, 2장): 가져올 카드를 고르세요" : "조커: 가져올 카드를 고르세요", new Vector2(W, H), out var root);
            ZoomModal(panel);
            var sub = UIKit.Label("Sub", panel, "게임이 잠깐 멈춰 있어요. 가져온 카드는 0코스트가 되고 원래 코스트만큼 코스트를 돌려받아요 (원래 0이면 1). 같은 색 파생 카드도 생겨요.", Mf(16), new Color(1, 1, 1, 0.7f), TextAnchor.UpperCenter);
            UIKit.Place(sub.rectTransform, new Vector2(W / 2f, H - 70f), new Vector2(W - 80f, 60f), new Vector2(0.5f, 1f));
            float inner = W - 80f - 16f, top = H - 136f, bottom = 92f;
            int cols = Cols(W);
            var scroll = MenuKit.Scroll("Piles", panel, new Vector2(40f, bottom), new Vector2(W - 80f, top - bottom), out var body);
            float y = PickRows(body, $"뽑을 패 ({Battle.Deck.Count}) · 왼쪽이 맨 위", Battle.Deck, 0f, inner, cols, c => Battle.ResolveJoker(c)) + 14f;
            y = PickRows(body, $"버린 패 ({Battle.Discard.Count})", Battle.Discard, y, inner, cols, c => Battle.ResolveJoker(c));
            MenuKit.FinishScroll(scroll, y);
            var skip = NoGrow(UIKit.Btn("Skip", panel, "가져오지 않기", UIKit.Neutral(0x30343F), Color.white, Mf(20)));
            UIKit.Place((RectTransform)skip.transform, new Vector2(W / 2f, 48f), new Vector2(320f, 68f));
            skip.onClick.AddListener(() => Battle.ResolveJoker(null));
            return root;
        }

        GameObject BuildDiscardPickModalTouch(DiscardPickChoice dp)
        {
            // 손패는 10장 남짓이라 창을 글에 맞는 높이로 만들어 크게 키움
            const float W = 1180f, inner = W - 80f;
            int cols = Mathf.FloorToInt((inner + PickGap) / (PickMinW + PickGap)), rows = Mathf.Max(1, (Battle.Hand.Count + cols - 1) / cols);
            float H = 136f + 40f + rows * (PickH + PickGap) + 30f;
            var panel = ModalPanel($"버릴 카드를 고르세요 (남은 {dp.Left}장)", new Vector2(W, H), out var root);
            ZoomModal(panel);
            var sub = UIKit.Label("Sub", panel, "게임이 잠깐 멈춰 있어요. 카드 효과로 버리는 것이라 [버려질 때] 효과와 강화 발동이 일어나요.", Mf(16), new Color(1, 1, 1, 0.7f), TextAnchor.UpperCenter);
            UIKit.Place(sub.rectTransform, new Vector2(W / 2f, H - 72f), new Vector2(W - 80f, 60f), new Vector2(0.5f, 1f));
            var body = UIKit.Rect("Hand", panel);
            UIKit.Place(body, new Vector2(40f, 0f), new Vector2(inner, H - 130f), Vector2.zero);
            PickRows(body, $"손패 ({Battle.Hand.Count})", Battle.Hand, 0f, inner, cols, c => { Battle.ResolveDiscardPick(c); modalFor = null; });
            return root;
        }

        GameObject BuildDivineModal(DivineChoice dc)
        {
            var def = dc.Card;
            var panel = ModalPanel($"초강화 — {def.Name}", new Vector2(1180, 520), out var root);
            ZoomModal(panel);
            if (touch && tutorial != null) // 튜토리얼: 창을 줄여 아래에 두고 위쪽은 말풍선 자리 (선택지를 덮지 않게, 2026-12-13)
            {
                modalK = 1.2f;
                panel.localScale = new Vector3(modalK, modalK, 1f);
                panel.anchoredPosition = new Vector2(960f, 520f * modalK / 2f + 10f);
            }
            float tileW = touch ? 350f : 270f, step = touch ? 370f : 290f; // 터치: 글자가 커서 칸을 넓힘
            string subText = def.ForcedDivine != DivineKind.None
                ? "이 카드는 초강화 선택지가 하나뿐이에요. 같은 카드는 전부 같은 효과를 공유해요."
                : "하나를 고르세요. 같은 카드는 전부 같은 효과를 공유해요.";
            var sub = UIKit.Label("Sub", panel, subText, Mf(18), new Color(1, 1, 1, 0.7f));
            UIKit.Place(sub.rectTransform, new Vector2(590, 424), new Vector2(1140, 52));

            var suggested = auto.PickDivine(def);
            // 선택지가 하나뿐인 카드 (밸브 개방 = 코스트 절감만)는 그 하나만 가운데에 보여 줌
            var kinds = def.ForcedDivine != DivineKind.None ? new[] { def.ForcedDivine }
                : new[] { DivineKind.DiscardCost, DivineKind.CostCut, DivineKind.Power };
            float firstX = 590f - (kinds.Length - 1) * step / 2f;
            for (int i = 0; i < kinds.Length; i++)
            {
                var k = kinds[i];
                var btn = NoGrow(UIKit.Btn("Divine" + i, panel, "", UIKit.Hex(0x2B2236), Color.white, Mf(18)));
                UIKit.Place((RectTransform)btn.transform, new Vector2(firstX + i * step, touch ? 198f : 220f), new Vector2(tileW, touch ? 366f : 300f));
                // 터치: 칸이 높고 글이 길어서, 글자에 따라 정해지는 둥근 테두리가 걸리면 곡선이 글에 닿음 → 네모에 가까운 모양으로 고정 (2026-12-13)
                if (touch) SteamKit.Skin(btn.GetComponent<Image>(), FrameLook.All(Corner.Chamfer, 12f, 2f, 1.5f, 3f, true), SteamKit.Brass);
                var txt = btn.GetComponentInChildren<Text>();
                txt.alignment = TextAnchor.UpperCenter;
                txt.rectTransform.offsetMin = new Vector2(14, 14);
                txt.rectTransform.offsetMax = new Vector2(-14, -24);
                string note = "";
                if (k == DivineKind.Power && def.DamageType == DamageType.None && !DealsDamage(def)) note = "\n\n<color=#FF8A80>이 카드는 피해를 주지 않아 효과 없음</color>";
                if (k == DivineKind.CostCut && Battle.BaseCost(def) == 0) note = "\n\n<color=#7CFF9B>코스트 0 카드라 사용 시 코스트 1 회복</color>";
                if (k == suggested) note += $"\n\n<color=#7CFF9B>오토 추천 ({auto.Name})</color>";
                txt.text = $"<size=26><b>{DivineName(k)}</b></size>\n\n{DivineDesc(k)}{note}";
                var kk = k;
                btn.onClick.AddListener(() => { Deselect(); Battle.ResolveDivine(kk); });
            }
            return root;
        }

        static bool DealsDamage(CardDef def) => def.Id == "c_load" || def.Id == "c_cannon";

        public static string DivineName(DivineKind k)
        {
            switch (k)
            {
                case DivineKind.DiscardCost: return "버려짐 / 돌아감 회수";
                case DivineKind.CostCut: return "코스트 절감";
                case DivineKind.Power: return "계수 강화";
                default: return "";
            }
        }

        public static string DivineDesc(DivineKind k)
        {
            switch (k)
            {
                case DivineKind.DiscardCost: return "버려지거나 손패에서 덱으로 돌아갈 때\n코스트 1 회복";
                case DivineKind.CostCut: return "코스트 -1\n다른 효과로 이미 0이면 대신 사용 시 코스트 1 회복";
                case DivineKind.Power: return "피해 계수 +40%\n(소수점 올림)";
                default: return "";
            }
        }

        /// <summary>버튼을 누른 뒤 선택 상태가 남아 있으면 Space가 그 버튼을 다시 눌러 버리므로 선택을 해제</summary>
        static void Deselect()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>
        /// 일시정지 화면. 손패 레이어 아래에 깔려서 필드와 버튼은 막고 손패만 만질 수 있음.
        /// 손패: 좌우로 끌어서 순서 변경, 마우스를 올리거나 클릭해서 정보 보기 (사용은 불가).
        /// 전투원 패시브와 전체 카드 도감은 [전체 카드 보기]에서 열람.
        /// </summary>
        /// <remarks>
        /// 2026-12-15 사용자 요청 (두 번째): 일시정지 화면을 처음부터 모바일 게임 느낌으로. 오토 설정 · 조작법 · 화면 전환은 [설정] 안으로.
        /// 손패 위 전장을 덮는 가운데 창 하나 (PC · 터치 같은 모양, 크기만 다름):
        /// - 왼쪽: 아군 상태 상세 — 명부에는 아이콘만 보이는 특수상태의 이름 · 남은 초 · 효과 (사용자 요청: 일시정지하면 확인 가능)
        /// - 오른쪽: 큰 아이콘 타일 [전체 카드] · [기여도] · [설정], 맨 아래 가장 큰 [계속], 맨 위 구석에 작은 [여정 포기]
        /// 손패는 창 아래에 그대로 보이고 끌어서 순서를 바꾸거나 눌러 정보를 볼 수 있음. 배경을 눌러 계속하는 동작은 넣지 않음 (실시간 전투)
        /// </remarks>
        GameObject BuildPauseOverlay()
        {
            var dim = UIKit.Img("PauseDim", pauseLayer, null, new Color(0, 0, 0, 0.62f));
            UIKit.Stretch(dim.rectTransform); MobileUI.Bleed(dim); // 넓은 화면: 무대 밖 좌우까지 덮음
            dim.raycastTarget = true; // 필드 클릭(적 대상 지정, 리더 스킬, 버리기 등)을 막음
            modalK = 1f;

            // ── 창 자리: 손패 바로 위 ~ 화면 위 끝 ──
            float handTop = HandY + CardView.Size.y * HandScale / 2f;
            float l = touch ? MobileUI.EdgeL : 160f, r = touch ? MobileUI.EdgeR : 1760f;
            float pw = Mathf.Min(r - l, touch ? 1880f : 1360f), cx = (l + r) / 2f;
            // PC: 손패 위 ~ 위쪽 줄 사이 가운데에 640 높이 (예전 1040까지 꽉 채우면 글자에 비해 빈칸이 너무 큼)
            float bottom = handTop + (touch ? 14f : 50f), top = touch ? 1062f : bottom + 640f, ph = top - bottom;
            var look = SteamKit.PanelFrame; // 2026-12-15 테두리 통일: 패널 · 창은 모두 같은 테두리
            var panel = SteamKit.Frame("PausePanel", dim.transform, look, new Color(SteamKit.Panel.r, SteamKit.Panel.g, SteamKit.Panel.b, 0.97f), SteamKit.Brass).rectTransform;
            UIKit.Place(panel, new Vector2(cx, bottom), new Vector2(pw, ph), new Vector2(0.5f, 0f));

            float pad = touch ? 26f : 22f, gap = touch ? 14f : 12f, headH = touch ? 76f : 52f;
            // 머리: 제목 + 오른쪽에 손패 안내
            var title = MenuKit.Label(panel, "일시정지", UIKit.FontSize(MenuKit.Title, UIKit.TypeStyle.Title2), MenuKit.Text, new Vector2(pad + 4f, ph - pad - headH / 2f), new Vector2(pw * 0.3f, headH),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            title.font = UIKit.TitleFont;
            // 2026-12-18: 제목 오른쪽의 손패 조작 안내 줄은 지움 (조작법은 설정의 [조작법])
            var rule = UIKit.Img("Rule", panel, null, new Color(SteamKit.Brass.r, SteamKit.Brass.g, SteamKit.Brass.b, 0.45f));
            UIKit.Place(rule.rectTransform, new Vector2(pad, ph - pad - headH - 4f), new Vector2(pw - pad * 2f, 2f), new Vector2(0f, 0.5f));

            float bodyTop = ph - pad - headH - 14f, bodyH = bodyTop - pad;
            float rightW = touch ? Mathf.Clamp(pw * 0.36f, 560f, 700f) : 470f;
            float leftW = pw - pad * 2f - gap * 2f - rightW;
            BuildPauseAllies(panel, new Vector2(pad, pad), new Vector2(leftW, bodyH));
            BuildPauseButtons(panel, new Vector2(pw - pad - rightW, pad), new Vector2(rightW, bodyH));
            return dim.gameObject;
        }

        /// <summary>
        /// 일시정지 창 왼쪽: 아군 한 칸씩. 위 줄 = 초상 · 이름 · 체력, 그 아래 특수상태 한 줄에 하나씩 (아이콘 · 이름 · 남은 초 · 효과).
        /// 칸 높이는 상태 줄 수만큼 (상태가 없으면 이름 줄만, 남는 높이는 칸마다 고르게 나눔). 다 안 들어가면 줄 높이를 줄임
        /// </summary>
        void BuildPauseAllies(RectTransform panel, Vector2 at, Vector2 size)
        {
            var box = UIKit.Rect("Allies", panel);
            UIKit.Place(box, at, size, Vector2.zero);
            var allies = Battle.Allies.Where(u => u.Char != null).ToList();
            int n = Mathf.Max(1, allies.Count);
            float rowGap = touch ? 10f : 8f, face = touch ? 64f : 54f, ip = touch ? 12f : 10f;
            int nameFont = UIKit.FontSize(24, UIKit.TypeStyle.Callout), lineFont = UIKit.FontSize(18, UIKit.TypeStyle.Footnote);
            float nameH = nameFont + 10f, lineH = lineFont * 1.32f, minLine = UIKit.MinFont * 1.18f;

            // 아군마다 상태 목록과 필요한 높이
            var lists = new List<List<AllyMark>>();
            var alive = new List<bool>();
            int totalLines = 0;
            foreach (var u in allies)
            {
                bool al = impacts != null ? impacts.ShownAlive(u) : u.Alive;
                var marks = new List<AllyMark>();
                if (al) FillAllyMarks(u, impacts != null ? impacts.ShownShield(u) : u.Shield, marks);
                lists.Add(marks); alive.Add(al);
                totalLines += marks.Count;
            }
            float baseH = ip * 2f + Mathf.Max(nameH, face * 1.1f);
            float free = size.y - rowGap * (n - 1) - baseH * n;
            if (totalLines > 0 && totalLines * lineH > free) lineH = Mathf.Max(minLine, free / totalLines);
            float extra = Mathf.Max(0f, free - totalLines * lineH) / n; // 남는 높이는 칸마다 고르게

            float y = size.y;
            for (int i = 0; i < allies.Count; i++)
            {
                var u = allies[i];
                var marks = lists[i];
                float rowH = baseH + marks.Count * lineH + extra;
                y -= rowH;
                var row = UIKit.Img("Ally", box, null, MenuKit.Surface2, true);
                SteamKit.Skin(row, MenuKit.RowFrame, MenuKit.LineDim); // 목록 줄 테두리
                UIKit.Place(row.rectTransform, new Vector2(0f, y), new Vector2(size.x, rowH), Vector2.zero);
                y -= rowGap;

                // 위 줄: 초상 · (★) 이름 · 체력 (상태가 없으면 이름 옆에 '특수상태 없음')
                // 2026-12-18: 남는 높이(extra)를 위아래로 반씩 → 이름 줄 + 상태 줄 덩어리가 칸의 세로 가운데 (예전엔 이름 줄이 위에 붙고 남는 높이가 전부 아래로 가서, 상태가 없는 칸은 글이 위쪽에 몰렸음)
                float topMid = rowH - ip - Mathf.Max(nameH, face * 1.1f) / 2f - extra * 0.5f;
                var faceRt = CharacterArt.Portrait(row.transform, u.Char, face);
                UIKit.Place(faceRt, new Vector2(ip + face * 0.64f, topMid), new Vector2(face, face));
                SteamKit.PortraitRing(faceRt, u.Char.Id, u.Char.Id == Battle.Leader.Id ? SteamKit.BrassHi : Color.Lerp(UIKit.Hex(u.Rgb), SteamKit.Brass, 0.4f));
                float tx = ip + face * 1.28f + (touch ? 16f : 12f), tw = size.x - tx - ip;
                int hp = impacts != null ? impacts.ShownHp(u) : u.Hp;
                string lead = u.Char.Id == Battle.Leader.Id ? $"<color={SteamKit.BrassHex}>★</color> " : "";
                string hpText = !alive[i] ? $"<color={SteamKit.SignalHex}>전투 불능</color>" : $"{hp}<color={SteamKit.Ink3Hex}>/{u.MaxHp}</color>";
                string none = marks.Count == 0 && !alive[i] ? $"   <size={lineFont}><color={MenuKit.Text3Hex}>다음 전투에 나갈 수 없어요</color></size>" : ""; // 2026-12-18: '특수상태 없음' 삭제
                MenuKit.Label(row.transform, lead + u.Name + none, nameFont, MenuKit.Text, new Vector2(tx, topMid), new Vector2(tw * 0.72f, nameH), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Label(row.transform, hpText, nameFont, MenuKit.Text, new Vector2(tx + tw, topMid), new Vector2(tw * 0.3f, nameH), TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(1f, 0.5f));

                // 상태 한 줄씩: 아이콘 + "감전 2.2초  카드 코스트 +1"
                float ly = rowH - ip - Mathf.Max(nameH, face * 1.1f) - extra * 0.5f;
                float iconS = Mathf.Min(lineH * 0.92f, touch ? 40f : 24f);
                foreach (var m in marks)
                {
                    float mid = ly - lineH / 2f;
                    var one = new List<AllyMark> { m };
                    new StatusIcons(row.transform, new Vector2(tx, mid + iconS / 2f), iconS, iconS).Set(one);
                    string time = m.Time > 0f ? $" {m.Time:0.0}초" : "";
                    var t = MenuKit.Label(row.transform, $"<color=#{ColorUtility.ToHtmlStringRGB(m.Col)}><b>{m.Name}</b></color>{time}   <color={MenuKit.Text2Hex}>{m.Detail}</color>",
                        lineFont, MenuKit.Text, new Vector2(tx + iconS + (touch ? 12f : 8f), mid), new Vector2(tw - iconS - 12f, lineH), TextAnchor.MiddleLeft);
                    t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
                    t.resizeTextForBestFit = true; t.resizeTextMinSize = UIKit.MinFont; t.resizeTextMaxSize = lineFont;
                    ly -= lineH;
                }
            }
        }

        /// <summary>일시정지 창 오른쪽: [여정 포기](작게, 맨 위) · 큰 아이콘 타일 3개 · [계속](가장 크게, 맨 아래)</summary>
        void BuildPauseButtons(RectTransform panel, Vector2 at, Vector2 size)
        {
            var box = UIKit.Rect("Buttons", panel);
            UIKit.Place(box, at, size, Vector2.zero);
            float gap = touch ? 14f : 12f;
            float goH = touch ? 156f : 100f, quitH = touch ? 104f : 60f;
            float tileH = size.y - goH - quitH - gap * 2f - (touch ? 18f : 12f);
            float tileW = (size.x - gap * 2f) / 3f;
            tileH = Mathf.Min(tileH, tileW * 1.15f); // 남는 높이는 [여정 포기]와 타일 사이에 (타일이 세로로 길쭉해지지 않게)
            FrameLook Chamfer(float c) => SteamKit.ButtonFrame; // 2026-12-15 테두리 통일: 버튼은 모두 같은 테두리 (c는 예전 귀퉁이 크기)

            // 맨 아래: [계속]
            string goLabel = touch ? "계속" : $"계속  <size={UIKit.MinFont + 3}><color=#5A4426>Space</color></size>";
            var go = MenuKit.Button(box, goLabel, MenuKit.Kind.Primary, Vector2.zero, new Vector2(size.x, goH), () => userPaused = false, Vector2.zero, UIKit.FontSize(28, UIKit.TypeStyle.Title2), "일시정지 계속");
            SteamKit.Skin(go.GetComponent<Image>(), Chamfer(touch ? 18f : 12f), SteamKit.OnBrass);
            MenuKit.AddIcon(go, SteamIcons.Get(Glyph.Play)).color = SteamKit.OnBrass;
            NoGrow(go);

            // 가운데: 큰 아이콘 타일 (아이콘 위 · 이름 아래). 아이콘은 산화 구리 청록 = 다른 화면으로 가는 버튼
            var tiles = new (Glyph g, string name, string key, System.Action act)[]
            {
                (Glyph.Cards, "전체 카드", "C", OpenCodex),
                (Glyph.Scales, "기여도", "G", OpenContribution),
                (Glyph.Cog, "설정", "S", OpenSettings),
            };
            float tw = (size.x - gap * (tiles.Length - 1)) / tiles.Length, ty = goH + gap + (touch ? 18f : 12f);
            for (int i = 0; i < tiles.Length; i++)
            {
                var tdef = tiles[i];
                var b = MenuKit.Button(box, "", MenuKit.Kind.Secondary, new Vector2(i * (tw + gap), ty), new Vector2(tw, tileH), tdef.act, Vector2.zero, rowFontPause, "일시정지 " + tdef.name);
                SteamKit.Skin(b.GetComponent<Image>(), Chamfer(touch ? 14f : 10f), SteamKit.Brass);
                float iconD = Mathf.Min(tileH * 0.46f, tw * 0.5f);
                var disc = UIKit.Img("IconDisc", b.transform, UIKit.Circle, new Color(0.05f, 0.04f, 0.035f, 0.8f));
                disc.raycastTarget = false;
                UIKit.Place(disc.rectTransform, new Vector2(tw / 2f, tileH * 0.6f), new Vector2(iconD, iconD));
                var ring = UIKit.Img("Ring", disc.transform, UIKit.RingThin, new Color(SteamKit.CopperHi.r, SteamKit.CopperHi.g, SteamKit.CopperHi.b, 0.7f));
                UIKit.Stretch(ring.rectTransform); ring.raycastTarget = false;
                var icon = UIKit.Img("Icon", disc.transform, SteamIcons.Get(tdef.g), SteamKit.CopperHi);
                UIKit.Stretch(icon.rectTransform, iconD * 0.2f); icon.raycastTarget = false;
                var label = b.GetComponentInChildren<Text>();
                label.text = touch ? tdef.name : $"{tdef.name} <size={UIKit.MinFont + 2}><color={MenuKit.Text3Hex}>{tdef.key}</color></size>";
                label.fontSize = UIKit.FontSize(22, UIKit.TypeStyle.Subhead);
                label.alignment = TextAnchor.MiddleCenter;
                var lr = label.rectTransform;
                lr.anchorMin = new Vector2(0f, 0f); lr.anchorMax = new Vector2(1f, 0f); lr.pivot = new Vector2(0.5f, 0f);
                lr.offsetMin = new Vector2(6f, tileH * 0.07f); lr.offsetMax = new Vector2(-6f, tileH * 0.07f + label.fontSize + 12f);
                NoGrow(b);
            }

            // 맨 위 (엄지에서 가장 멂): 작은 [여정 포기]. 한 번 더 묻고 나감 (2026-11-27)
            string quit = Battle.Run.IsTutorial ? "튜토리얼 나가기" : Battle.Run.Story != null ? "스토리 나가기" : Battle.Run.IsPrototype ? "전투 그만두기" : "여정 포기";
            var q = MenuKit.Button(box, quit, MenuKit.Kind.Destructive, new Vector2(size.x, size.y), new Vector2(touch ? 360f : 230f, quitH), BuildAbandonConfirm, new Vector2(1f, 1f),
                UIKit.FontSize(16, UIKit.TypeStyle.Subhead), "일시정지 " + quit);
            SteamKit.Skin(q.GetComponent<Image>(), Chamfer(touch ? 12f : 8f), SteamKit.SignalHi);
            MenuKit.AddIcon(q, SteamIcons.Get(Glyph.Flag)).color = SteamKit.SignalHi;
            MenuKit.Fit(q.GetComponentInChildren<Text>());
            NoGrow(q);
        }
        int rowFontPause => UIKit.FontSize(20, UIKit.TypeStyle.Body);

        /// <summary>조작법 (2026-12-15: 일시정지에서 [설정] 안으로 옮김. SettingsView의 '조작법' 칸에 그대로 들어감)</summary>
        string ControlsHelp()
        {
            string k(string key) => $"<color={MenuKit.AccentHex}><b>{key}</b></color>";
            return touch
                ? $"• {k("카드")}  톡 눌러서 또는 위로 끌어서 사용 · 좌우로 끌어서 순서 변경 · {k("길게 누르면")} 정보만 보고 쓰지 않음\n" +
                  $"• {k("리더 스킬")}  오른쪽 아래 다이얼을 누르거나 위로 끌어서 사용 · 길게 누르면 설명\n" +
                  $"• {k("버리기")}  리더 스킬 왼쪽 육각 버튼   • {k("적")}  누르면 공격 대상 지정\n" +
                  $"• {k("일시정지")}  왼쪽 위 버튼 · 안드로이드 뒤로 가기   • {k("오토")}  오른쪽 위 스위치\n" +
                  $"• {k("멈춘 동안")}  누른 손패 카드는 정보가 고정돼요. 카드 사용 · 리더 스킬 · 버리기는 계속한 뒤에 돼요"
                : $"• {k("Space")} 일시정지   {k("A")} 오토 켜기 · 끄기   {k("V")} 리더 스킬   {k("D")} 버리기\n" +
                  $"• {k("O")} 오토 설정   {k("C")} 전체 카드   {k("G")} 기여도   {k("S")} 설정 (일시정지 중)\n" +
                  $"• {k("카드")}  누르거나 위로 끌어서 사용 · 좌우로 끌어서 순서 변경 · 적을 누르면 공격 대상 지정\n" +
                  $"• {k("멈춘 동안")}  누른 손패 카드는 정보가 고정되고 ← / → 로 옮길 수 있어요. 카드 사용 · 리더 스킬 · 버리기는 계속한 뒤에 돼요\n" +
                  $"<color={MenuKit.Text3Hex}>테스트용 (마우스를 올린 카드)  R 반짝임 · E 강화 바로 부여 · Shift+E 초강화</color>";
        }

        GameObject abandonConfirm;

        /// <summary>일시정지 화면의 [여정 포기]: 정말 포기할지 묻고, 포기하면 이번 여정을 끝내고 메인 화면으로 (전투 결과 · 보상 없음)</summary>
        void BuildAbandonConfirm()
        {
            if (abandonConfirm != null || ended) return;
            if (Battle.Run.IsTutorial) { TutorialQuit(); return; } // 튜토리얼은 잃을 것이 없어서 묻지 않고 나감
            bool proto = Battle.Run.IsPrototype;
            bool storyRun = Battle.Run.Story != null; // 스토리 (2026-12-02): 잃는 것은 이 전투뿐. 스토리 화면으로 돌아감
            var panel = ModalPanel(storyRun ? "이 장을 그만둘까요?" : proto ? "전투를 그만둘까요?" : "여정을 포기할까요?", new Vector2(760, 300), out var root, "확인");
            ZoomModal(panel);
            abandonConfirm = root;
            MenuKit.Label(panel, storyRun ? "지금 전투를 끝내고 스토리 화면으로 돌아가요 · 이 장은 처음부터 다시 할 수 있어요"
                    : proto ? "지금 전투를 끝내고 메인 화면으로 돌아가요" : "지금까지의 여정(체력 · 카드 · 강화 · 장비 · 톱니)이 사라지고 메인 화면으로 돌아가요",
                MenuKit.Body, MenuKit.Text2, new Vector2(380, 170), new Vector2(700, 60), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
            MenuKit.Button(panel, "취소", MenuKit.Kind.Secondary, new Vector2(40, 56), new Vector2(200, 64), () => { Destroy(root); abandonConfirm = null; });
            MenuKit.Button(panel, storyRun ? "스토리 나가기" : proto ? "그만두기" : "여정 포기", MenuKit.Kind.Destructive, new Vector2(720, 56), new Vector2(240, 64), () =>
            {
                GraftRecord.Report(Battle.Graft); // 비스티 [접목] 최고 기록은 여정을 포기해도 남김 (전투가 끝날 때와 같게)
                Restart(null);
            }, new Vector2(1, 0.5f), 22);
        }

        /// <summary>전체 카드 보기: 전투원 패시브, 전체 카드, 파생 카드, 강화 상태</summary>
        void OpenCodex()
        {
            if (codexOverlay != null || !userPaused || ended) return;
            hovered = null;
            codexOverlay = PauseCodex.Build(modalLayer, Battle, onClose: CloseCodex, onResume: () => userPaused = false);
        }

        void CloseCodex()
        {
            Deselect();
            if (codexOverlay != null) Destroy(codexOverlay);
            codexOverlay = null;
        }

        /// <summary>기여도 화면. 일시정지 중이거나 전투가 끝난 뒤에 열 수 있음</summary>
        void OpenContribution()
        {
            if (contribution != null || (!userPaused && !ended)) return;
            CloseCodex();
            hovered = null;
            contribution = new ContributionView(modalLayer, Battle, () => { contribution = null; Deselect(); });
        }

        void CloseContribution()
        {
            if (contribution != null) contribution.Close();
        }

        /// <summary>
        /// 설정 화면 (2026-12-01): 컷인을 리더 · 일반 전투원별로 고르고 그 밖의 연출을 조절. 일시정지 중에만 열리고, 닫으면 일시정지 화면으로 돌아옴.
        /// 값은 GameSettings(PlayerPrefs)에 바로 저장되고, 연출 코드가 쓸 때마다 읽어서 바로 적용됨
        /// </summary>
        void OpenSettings()
        {
            if (settings != null || !userPaused || ended) return;
            CloseCodex();
            CloseContribution();
            hovered = null;
            settings = new SettingsView(modalLayer, Battle.Leader != null ? Battle.Leader.Name : null, () => { settings = null; Deselect(); },
                auto != null ? auto.Name : null, () =>
                {
                    if (Battle.Run.IsTutorial && TutorialBlocks("오토 설정")) return; // 튜토리얼이 아직 오토 설정 차례가 아니면 설정 창을 그대로 둠
                    CloseSettings();
                    OpenAutoEditor(true);
                }, // 2026-12-15: 오토 설정을 설정 안으로 합침
                !Battle.Run.IsTutorial && Battle.Run.PartySlot < 0 ? "저장 파티로 시작한 여정이 아니라 오토 설정을 저장할 수 없어요" : null,
                ControlsHelp()); // 2026-12-15: 조작법도 설정 안으로
        }

        void CloseSettings()
        {
            if (settings != null) settings.Close();
        }

        void ClosePauseUi()
        {
            CloseCodex();
            CloseSettings();
            if (!ended) CloseContribution();
            if (pauseOverlay != null) Destroy(pauseOverlay);
            pauseOverlay = null;
            if (abandonConfirm != null) Destroy(abandonConfirm); // 묻는 창을 띄운 채 계속하면 창도 닫음
            abandonConfirm = null;
            pinned = null;
        }

        IEnumerator ShowEndOverlay(BattleResult result)
        {
            yield return new WaitForSecondsRealtime(1.2f);
            if (modal != null) Destroy(modal);
            modal = null;
            userPaused = false;
            ClosePauseUi();
            CloseContribution();
            BuildEndOverlay(result);
        }

        GameObject endOverlay;

        int endTab;   // 전투 끝 화면: 0 = 요약, 1 = 전투 기록, 2 = 이벤트 보상 테스트 (지도가 없는 여정 · 프로토타입에서만)

        /// <summary>
        /// 전투 끝 화면 (2026-11-27 정리). 처음에는 요약만: MVP 한 명 · 전투 보상 · 다음에 할 일, 그리고 대표 버튼 하나(다음으로).
        /// 자세한 숫자 · 다음 전투 시작 체력 · 여정 강화 목록은 [전투 기록]으로, 기여도는 [기여도]로 넘어가서 봄
        /// </summary>
        void BuildEndOverlay(BattleResult result)
        {
            if (endOverlay != null) Destroy(endOverlay);
            bool win = result == BattleResult.Victory;
            var b = Battle;
            var run = b.Run;
            bool journey = !run.IsPrototype;
            var map = run.Map;         // 지도 여정 (없으면 고정 5전)
            var challenge = run.Challenge; // 세이브 데이터 도전 스테이지 (2026-11-30)
            var story = run.Story;         // 스토리 모드 (2026-12-02)
            var chapter = story != null ? Story.Chapters[story.Chapter] : null;
            bool cleared = journey && win && (challenge != null ? challenge.Cleared : map != null ? map.BossCleared : run.BattlesWon >= Encounters.JourneyLength);
            int overtime = map != null ? map.Overtime : run.BattlesWon - Encounters.JourneyLength;
            bool finalWin = journey && win && finalBattle;
            bool canFinal = journey && win && map != null && map.CanChallengeFinal;
            bool actDone = journey && win && map != null && map.ActCleared; // 1막 보스를 잡음 → 2막으로
            string title = !journey ? (win ? "승리" : "패배")
                : story != null ? (win ? $"{chapter.Label} · 전투 승리!" : $"패배 · {StageLabel(run, false)}")
                : challenge != null ? (!win ? $"패배 · {StageLabel(run, false)}" : challenge.IsLastStage ? $"{StageLabel(run, false)} 클리어! · 모든 스테이지 돌파" : $"{StageLabel(run, false)} 클리어!")
                : finalWin ? "아멜칸토 격파! · 여정 완주"
                : actDone ? $"{map.Act}막 클리어!"
                : cleared ? (overtime <= 0 ? "여정 클리어!" : $"연장전 {overtime} 승리")
                : win ? $"승리 · {StageLabel(run, false)}"
                : "패배 · 여정 종료";
            const float W = 1200f, H = 640f;
            var panel = ModalPanel(title, new Vector2(W, H), out var root, "전투 결과");
            ZoomModal(panel);
            endOverlay = root;
            if (map != null && endTab == 2) endTab = 0;
            if (endTab == 1) { BuildEndRecord(panel, W, H, result, cleared); return; }
            if (endTab == 2) { BuildEndEvents(panel, W, H, result, win); return; }

            int sec = (int)b.Time;
            MenuKit.Label(panel, $"전투 시간 {sec / 60:00}:{sec % 60:00} · 총 피해 {b.TotalDamage}", MenuKit.Body, MenuKit.Text2,
                new Vector2(W / 2, H - 92), new Vector2(W - 80, 30), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));

            // 최고의 아군 한 명 (2026-11-22: 공격 · 수호 · 운영 · 버팀을 모두 셈, Mvp.Rank). 나머지 점수는 [전투 기록]에
            var rank = Mvp.Rank(b.Stats, run.Party.Select(c => c.Id).ToList(), run.Party.Sum(c => run.MaxHpOf(c)));
            if (rank.Count > 0)
            {
                var top = rank[0];
                var mc = run.Party.Find(x => x.Id == top.Id);
                var box = MenuKit.Panel(panel, new Vector2(40, H - 250), new Vector2(W - 80, 124), MenuKit.Surface2);
                if (mc != null) UIKit.Place(CharacterArt.Portrait(box, mc, 84), new Vector2(74, 62), new Vector2(84, 84));
                MenuKit.Label(box, "MVP", Mf(MenuKit.Caption), MenuKit.Accent, new Vector2(136, 96), new Vector2(500, 22), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Label(box, mc == null ? top.Id : $"<color=#{ColorUtility.ToHtmlStringRGB(UIKit.Hex(mc.Rgb))}>{mc.Name}</color>", 30, MenuKit.Text,
                    new Vector2(136, 60), new Vector2(500, 40), TextAnchor.MiddleLeft, FontStyle.Bold);
                MenuKit.Label(box, $"공격 {top.Attack * 100f:0}% · 수호 {top.Guard * 100f:0}% · 운영 {top.Engine * 100f:0}% · 버팀 {top.Front * 100f:0}%", Mf(MenuKit.Caption), MenuKit.Text2,
                    new Vector2(136, 26), new Vector2(700, 22));
                MenuKit.Label(box, $"<b>{top.Score:0}</b><size={MenuKit.Body}> 점</size>", 44, MenuKit.Text, new Vector2(W - 80 - 36, 62), new Vector2(260, 56),
                    TextAnchor.MiddleRight, FontStyle.Normal, new Vector2(1, 0.5f));
            }

            // 전투 보상
            var reward = MenuKit.Panel(panel, new Vector2(40, H - 416), new Vector2(W - 80, 150), MenuKit.Surface2);
            MenuKit.Label(reward, win ? "전투 보상" : "결과", Mf(MenuKit.Caption), MenuKit.Text2, new Vector2(28, 122), new Vector2(400, 22));
            string gain;
            if (!win) gain = $"<color={MenuKit.Text2Hex}>보상 없음" + (journey && challenge == null && story == null ? " · 여정이 여기서 끝났어요" : "") + "</color>";
            else if (story != null) // 2026-12-02: 보상은 없고 다음 장이 열림. 종장(아멜칸토)을 이기면 여정과 똑같이 나유시우스 합류
            {
                var nextChapter = story.Chapter + 1 < Story.Chapters.Length ? Story.Chapters[story.Chapter + 1] : null;
                gain = $"<size=28><b><color={MenuKit.AccentHex}>{chapter.Label} {chapter.Title}{(storyFirstClear ? " · 첫 클리어" : "")}</color></b></size>";
                if (finalBattle && nayuJoinedNow) gain += $"     <size=28><b><color=#{ColorUtility.ToHtmlStringRGB(UIKit.Hex(0x6C5BD9))}>나유시우스 합류!</color></b></size>";
                gain += "\n" + (nextChapter != null ? $"다음 장 · <b>{nextChapter.Label} {nextChapter.Title}</b>{(storyFirstClear ? " 열림" : "")}" : "스토리의 모든 장을 마쳤어요");
            }
            else if (map != null)
            {
                gain = $"<size=28><b><color={MenuKit.AccentHex}>톱니 +{run.LastCogsGained}</color></b></size>";
                if (finalWin) gain += nayuJoinedNow
                    ? $"     <size=28><b><color=#{ColorUtility.ToHtmlStringRGB(UIKit.Hex(0x6C5BD9))}>나유시우스 합류!</color></b></size>"
                    : $"\n<color={MenuKit.Text2Hex}>나유시우스는 이미 합류해 있어요</color>";
                if (difficultyUnlockedNow)
                    gain += $"     <size=28><b><color={MenuKit.AccentHex}>난이도 {run.Difficulty + 1} 열림!</color></b></size>";
                if (run.PendingLoot != null)
                    gain += $"     <size=28><b>{run.PendingLoot.Name}</b></size>  <size={Mf(MenuKit.Caption)}><color={MenuKit.Text2Hex}>장비</color></size>\n<color={MenuKit.Text2Hex}>{run.PendingLoot.Desc}</color>";
            }
            else if (!journey) gain = "";
            else if (challenge != null) // 2026-12-01: 스테이지 13개. 보상은 없고 깬 기록만 남음
            {
                float best = ChallengeStore.BestSeconds(challenge.Stage);
                string record = challengeFirstClear ? "첫 클리어" : best > 0f ? $"가장 빠른 기록 {(int)best / 60:00}:{(int)best % 60:00}" : "클리어";
                gain = $"<size=28><b><color={MenuKit.AccentHex}>{Battle.Encounter.Name} · {record}</color></b></size>\n" +
                       (challenge.IsLastStage ? $"스테이지 {ChallengeRun.StageCount}개를 모두 깼어요"
                           : $"다음 스테이지 · <b>{challenge.Stage + 2}/{ChallengeRun.StageCount} {Encounters.Challenge(challenge.Stage + 1).Name}</b>{(challengeFirstClear ? " 열림" : "")}");
            }
            else gain = cleared ? "여정을 끝까지 마쳤어요" : $"다음 상대 · <b>{Encounters.ForJourney(run.BattlesWon + 1).Name}</b>";
            MenuKit.Label(reward, gain, MenuKit.Body, MenuKit.Text, new Vector2(28, 100), new Vector2(W - 80 - 56, 90), TextAnchor.UpperLeft, FontStyle.Normal, new Vector2(0, 1)).lineSpacing = 1.2f;

            // 다음에 할 일 한 줄
            string hint = "";
            if (challenge != null || story != null) hint = ""; // 재도전 안내 문구 제거 (2026-12-08)
            else if (win && run.NeedsNewLeader) hint = $"<color={MenuKit.WarnHex}>리더 {run.Leader.Name}이(가) 쓰러졌어요 · 다음으로 가기 전에 새 리더를 골라요</color>";
            else if (actDone) hint = $"<color={MenuKit.AccentHex}>{map.Act + 1}막으로 가면 참전 중인 전투원 체력 {RunState.ActHealPct * 100:0}% 회복 · 2막 보스는 {Encounters.CpuName}</color>";
            else if (canFinal) hint = $"<color={MenuKit.AccentHex}>최종 보스 · {Encounters.FinalBossName}에게 도전할 수 있어요 · 이기면 나유시우스 합류</color>";
            else if (cleared && challenge == null) hint = $"<color={MenuKit.AccentHex}>보스를 쓰러뜨렸어요 · 연장전은 보스가 15% 강해져요</color>";
            // 2026-12-18: '지도로 돌아가면 장비를 …' · '지도에서 다음 칸을 골라요'는 버튼 이름([장비 확인 · 지도로] · [지도로 돌아가기])과 같은 말이라 지움
            if (win && !run.NeedsNewLeader)
            {
                var fallen = run.ExcludedParty();
                if (fallen.Count > 0) hint = $"<color={MenuKit.WarnHex}>전투 불능 · {string.Join(" · ", fallen.Select(c => c.Name))}</color>" + (hint.Length > 0 ? "     " + hint : "");
            }
            MenuKit.Label(panel, hint, Mf(MenuKit.Caption), MenuKit.Text2, new Vector2(W / 2, 168), new Vector2(W - 80, 24), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
            // 숙련도 (2026-12-09): 이 전투로 받은 숙련도 (여정이 끝났거나 30층을 돌파함 · 도전 스테이지를 깸)
            string prof = ProficiencyStore.GainLine(run.ProficiencyGains);
            if (prof.Length > 0)
                MenuKit.Label(panel, $"<color={MenuKit.AccentHex}>{prof}</color>", Mf(MenuKit.Caption), MenuKit.Text, new Vector2(W / 2, 140), new Vector2(W - 80, 24), TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.5f));

            // 버튼: 왼쪽은 다른 화면으로 가는 버튼(회색), 오른쪽 끝이 대표 동작(강조색) 하나
            const float by = 72f, bh = 64f;
            MenuKit.Button(panel, "기여도 (G)", MenuKit.Kind.Secondary, new Vector2(40, by), new Vector2(180, bh), OpenContribution);
            MenuKit.Button(panel, "전투 기록", MenuKit.Kind.Secondary, new Vector2(232, by), new Vector2(170, bh), () => { endTab = 1; BuildEndOverlay(result); });
            if (map == null && challenge == null && story == null) // 이벤트 보상 테스트 (지도 여정에서는 지도의 이벤트 칸과 정비소가 대신함)
                MenuKit.Button(panel, "이벤트 보상", MenuKit.Kind.Secondary, new Vector2(414, by), new Vector2(180, bh), () => { endTab = 2; BuildEndOverlay(result); });

            if (story != null) // 스토리 (2026-12-02): 이기면 전투 뒤 대화로, 지면 같은 덱으로 다시. 어느 쪽이든 장 고르기로 나갈 수 있음
            {
                MenuKit.Button(panel, win ? "이야기 이어 보기" : "다시 도전", MenuKit.Kind.Primary, new Vector2(W - 40, by), new Vector2(320, bh),
                    () => StoryGo(win ? 1 : 0), new Vector2(1, 0.5f), 22);
                MenuKit.Button(panel, "장 고르기", MenuKit.Kind.Secondary, new Vector2(W - 40 - 320 - 12, by), new Vector2(190, bh), () => StoryGo(-1), new Vector2(1, 0.5f));
                return;
            }

            if (challenge != null) // 도전 (2026-12-01): 이기면 다음 스테이지, 지면 다시 도전. 어느 쪽이든 파티는 세이브에서 새로 만듦
            {
                if (win && challenge.IsLastStage)
                    MenuKit.Button(panel, "스테이지 고르기", MenuKit.Kind.Primary, new Vector2(W - 40, by), new Vector2(320, bh), () => ChallengeGo(-1), new Vector2(1, 0.5f), 22);
                else
                {
                    int to = win ? challenge.Stage + 1 : challenge.Stage;
                    MenuKit.Button(panel, win ? $"다음 스테이지 ({to + 1}/{ChallengeRun.StageCount})" : "다시 도전", MenuKit.Kind.Primary, new Vector2(W - 40, by), new Vector2(320, bh),
                        () => ChallengeGo(to), new Vector2(1, 0.5f), 22);
                    MenuKit.Button(panel, "스테이지 고르기", MenuKit.Kind.Secondary, new Vector2(W - 40 - 320 - 12, by), new Vector2(190, bh), () => ChallengeGo(-1), new Vector2(1, 0.5f));
                }
                return;
            }
            if (!win) // 지면 여정 끝 (프로토타입도 체력이 이어지므로 다음 전투 없음): 갈 곳은 메인 화면뿐
            {
                MenuKit.Button(panel, "메인 화면으로", MenuKit.Kind.Primary, new Vector2(W - 40, by), new Vector2(320, bh), () => Restart(null), new Vector2(1, 0.5f), 22);
                return;
            }
            // 정식 여정: 이기면 다음 적, 보스를 이기면 클리어 (원하면 보스가 강해지는 연장전)
            if (actDone) // 2026-11-29: 막 사이 이동
            {
                MenuKit.Button(panel, $"{map.Act + 1}막으로", MenuKit.Kind.Primary, new Vector2(W - 40, by), new Vector2(320, bh),
                    () => { if (run.NeedsNewLeader) BuildLeaderPicker(); else NextAct(run); }, new Vector2(1, 0.5f), 22);
                MenuKit.Button(panel, "메인 화면으로", MenuKit.Kind.Secondary, new Vector2(W - 40 - 320 - 12, by), new Vector2(190, bh), () => Restart(null), new Vector2(1, 0.5f));
                return;
            }
            if (canFinal) // 마지막 막 보스를 잡은 뒤: 대표 버튼은 최종 보스, 연장전은 왼쪽 회색 버튼으로
            {
                MenuKit.Button(panel, "연장전 (보스 +15%)", MenuKit.Kind.Secondary, new Vector2(414, by), new Vector2(240, bh),
                    () => { if (run.NeedsNewLeader) BuildLeaderPicker(); else Restart(run); });
                MenuKit.Button(panel, "최종 보스 도전", MenuKit.Kind.Primary, new Vector2(W - 40, by), new Vector2(320, bh),
                    () => { if (run.NeedsNewLeader) BuildLeaderPicker(true); else Restart(run, true); }, new Vector2(1, 0.5f), 22);
                MenuKit.Button(panel, "메인 화면으로", MenuKit.Kind.Secondary, new Vector2(W - 40 - 320 - 12, by), new Vector2(190, bh), () => Restart(null), new Vector2(1, 0.5f));
                return;
            }
            string nextLabel = !journey ? "다음 전투"
                : cleared ? "연장전 (보스 +15%)"
                : map != null ? (run.PendingLoot != null ? "장비 확인 · 지도로" : "지도로 돌아가기")
                : "다음 전투";
            // 리더가 파티에서 제외됐으면 남은 전투원 중 새 리더를 고른 뒤 출발
            MenuKit.Button(panel, nextLabel, MenuKit.Kind.Primary, new Vector2(W - 40, by), new Vector2(320, bh),
                () => { if (run.NeedsNewLeader) BuildLeaderPicker(); else Restart(run); }, new Vector2(1, 0.5f), 22);
            MenuKit.Button(panel, cleared || !journey ? "메인 화면으로" : "여정 그만두기", cleared || !journey ? MenuKit.Kind.Secondary : MenuKit.Kind.Destructive,
                new Vector2(W - 40 - 320 - 12, by), new Vector2(190, bh), () => Restart(null), new Vector2(1, 0.5f));
        }

        /// <summary>전투 끝 화면 · 전투 기록: 자세한 숫자, 다음 전투 시작 체력, 전원의 MVP 점수, 여정 강화 목록</summary>
        void BuildEndRecord(RectTransform panel, float W, float H, BattleResult result, bool cleared)
        {
            var b = Battle;
            var run = b.Run;
            var map = run.Map;
            int sec = (int)b.Time;
            float tw = W - 120;
            var scroll = MenuKit.Scroll("Record", panel, new Vector2(40, 120), new Vector2(W - 80, H - 120 - 84), out var body);
            float y = 4f;
            void Section(string name) { y += MenuKit.Block(body, name, Mf(MenuKit.Caption), MenuKit.Accent, 8, y, tw, FontStyle.Bold) + 6; }
            void Line(string text, float after = 6f) { y += MenuKit.Block(body, text, MenuKit.Body, MenuKit.Text, 8, y, tw) + after; }
            string NameOf(string id)
            {
                var c = run.Party.Find(x => x.Id == id);
                return c == null ? id : $"<color=#{ColorUtility.ToHtmlStringRGB(UIKit.Hex(c.Rgb))}>{c.Name}</color>";
            }

            Section("이번 전투");
            Line($"전투 시간 {sec / 60:00}:{sec % 60:00} · 총 피해 {b.TotalDamage} · 리더 스킬 {b.LeaderUses}회 · 리사이클 {b.RecycleCount}회 · 최대 손패 {b.MaxHandSeen}장", 26);

            Section("여정");
            Line($"{run.BattlesWon}승 · 리사이클 보너스 +{run.RecycleBonus} ({run.RecycleProgress}/{run.RecycleNeed})" + (map != null ? $" · 톱니 {run.Cogs}" : "") +
                 (run.NeedsNewLeader ? $" · <color={MenuKit.WarnHex}>리더 {run.Leader.Name} 제외</color>" : $" · 리더 {run.Leader.Name}"), 26);

            Section(run.Challenge != null ? "전투가 끝났을 때 체력 (도전은 다음 스테이지로 이어지지 않아요)"
                : run.Story != null ? "전투가 끝났을 때 체력 (스토리는 다음 장으로 이어지지 않아요)" : "다음 전투 시작 체력");
            Line(string.Join("     ", run.Party.Select(ch =>
                run.IsExcluded(ch) ? $"<color=#FF7B72>{ch.Name} 전투 불능</color>" : $"{NameOf(ch.Id)} {run.StartHp(ch)}/{run.MaxHpOf(ch)}")), 26);

            var partyIds = run.Party.Select(c => c.Id).ToList();
            int partyHp = run.Party.Sum(c => run.MaxHpOf(c));
            var rank = Mvp.Rank(b.Stats, partyIds, partyHp);
            if (rank.Count > 0)
            {
                Section("MVP 점수 (모두 더하면 100)");
                foreach (var r in rank)
                    Line($"{NameOf(r.Id)}  <b>{r.Score:0}점</b>   <size={Mf(MenuKit.Caption)}><color={MenuKit.Text2Hex}>공격 {r.Attack * 100f:0}% · 수호 {r.Guard * 100f:0}% · 운영 {r.Engine * 100f:0}% · 버팀 {r.Front * 100f:0}%</color></size>", 2);
                string extra = $"비중: 공격 {Mvp.AttackWeight:0} · 수호 {Mvp.GuardWeight:0} · 운영 {Mvp.EngineWeight:0} · 버팀 {Mvp.FrontWeight:0}";
                if (cleared && run.RunStats.Battles > 1)
                {
                    var jr = Mvp.Rank(run.RunStats, partyIds, partyHp);
                    if (jr.Count > 0) extra += $"     <color={MenuKit.AccentHex}>여정 MVP</color> {NameOf(jr[0].Id)} {jr[0].Score:0}점";
                }
                y += MenuKit.Block(body, extra, Mf(MenuKit.Caption), MenuKit.Text3, 8, y + 4, tw) + 30;
            }

            // 여정 동안 유지되는 강화 목록
            Section("여정 강화 (여정 동안 유지)");
            int count = 0;
            foreach (var ch in run.Party)
                foreach (var def in ch.Cards)
                {
                    if (!def.CanEpiphany) continue;
                    var st = run.EpiState(def);
                    if (!st.Epiphany) continue;
                    count++;
                    Line($"{def.Name}  <size={Mf(MenuKit.Caption)}><color={MenuKit.Text2Hex}>{ch.Name}</color></size>" +
                         (st.Divine != DivineKind.None ? $"   <color=#FF8CF0>초강화 · {DivineName(st.Divine)}</color>" : ""), 2);
                }
            if (count == 0) Line($"<color={MenuKit.Text3Hex}>아직 없어요</color>");
            MenuKit.FinishScroll(scroll, y + 12);

            MenuKit.Button(panel, "‹  돌아가기", MenuKit.Kind.Secondary, new Vector2(40, 60), new Vector2(200, 60), () => { endTab = 0; BuildEndOverlay(result); });
        }

        /// <summary>전투 끝 화면 · 이벤트 보상 테스트 (지도가 없는 여정 · 전투 프로토타입에서 강화를 받아 보는 곳)</summary>
        void BuildEndEvents(RectTransform panel, float W, float H, BattleResult result, bool win)
        {
            var run = Battle.Run;
            var rng = new System.Random();
            MenuKit.Label(panel, "정식 이벤트 칸 대신 여기서 강화를 받아 볼 수 있어요 (테스트용)", Mf(MenuKit.Caption), MenuKit.Text2,
                new Vector2(W / 2, H - 92), new Vector2(W - 80, 24), TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.5f));
            float y = H - 160;
            void EventBtn(string label, System.Action act)
            {
                MenuKit.Button(panel, label, MenuKit.Kind.Secondary, new Vector2(W / 2, y), new Vector2(640, 64), act, new Vector2(0.5f, 0.5f));
                y -= 76;
            }
            EventBtn("무작위 카드 강화", () =>
            {
                var def = run.GrantRandomCardEpiphany(rng);
                Toast(def != null ? $"이벤트 보상: {def.Name} 강화" : "강화될 카드가 남아 있지 않아요", UIKit.Hex(0xFFE08A));
                BuildEndOverlay(result);
            });
            EventBtn("카드 골라 강화", () => BuildEventCardPicker(result));
            EventBtn("무작위 전투원 강화", () =>
            {
                var def = run.GrantCombatantEpiphany(null, rng);
                Toast(def != null ? $"이벤트 보상: {CardView.OwnerName(def.Owner)}의 {def.Name} 강화" : "강화될 카드가 남아 있지 않아요", UIKit.Hex(0xFFE08A));
                BuildEndOverlay(result);
            });
            EventBtn("전투원 골라 강화", () => BuildEventCombatantPicker(result));
            if (win)
            {
                int out_ = run.ExcludedParty().Count;
                EventBtn(out_ > 0 ? "제외된 전투원 부활 (체력 10%)" : $"<color={MenuKit.Text3Hex}>부활 · 제외된 전투원 없음</color>",
                    () => { if (out_ > 0) BuildEventRevivePicker(result); });
            }
            MenuKit.Button(panel, "‹  돌아가기", MenuKit.Kind.Secondary, new Vector2(40, 60), new Vector2(200, 60), () => { endTab = 0; BuildEndOverlay(result); });
        }

        void BuildEventCardPicker(BattleResult result)
        {
            var run = Battle.Run;
            var panel = ModalPanel("이벤트: 강화될 카드를 고르세요", new Vector2(1240, 560), out var root);
            ZoomModal(panel);
            var area = UIKit.Rect("Grid", panel);
            UIKit.Place(area, new Vector2(620, 470), new Vector2(1160, 380), new Vector2(0.5f, 1f));
            var grid = area.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(280, 60);
            grid.spacing = new Vector2(8, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            var candidates = run.EpiphanyCandidates();
            if (candidates.Count == 0) UIKit.Label("Empty", area, "(강화될 카드가 남아 있지 않음)", Mf(18), new Color(1, 1, 1, 0.5f));
            foreach (var def in candidates)
            {
                var btn = NoGrow(UIKit.Btn("Pick", area, $"<b>{def.Name}</b>  <size={Mf(14)}><color=#B8AA9B>{CardView.OwnerName(def.Owner)}</color></size>", UIKit.Neutral(0x2A2E3A), Color.white, Mf(18)));
                var stripe = UIKit.Img("Stripe", btn.transform, null, UIKit.CardColorOf(def.Color));
                stripe.rectTransform.anchorMin = new Vector2(0, 0);
                stripe.rectTransform.anchorMax = new Vector2(0, 1);
                stripe.rectTransform.pivot = new Vector2(0, 0.5f);
                stripe.rectTransform.sizeDelta = new Vector2(10, -8);
                stripe.rectTransform.anchoredPosition = new Vector2(4, 0);
                var d = def;
                btn.onClick.AddListener(() =>
                {
                    run.GrantCardEpiphany(d);
                    Toast($"이벤트 보상: {d.Name} 강화", UIKit.Hex(0xFFE08A));
                    Destroy(root);
                    BuildEndOverlay(result);
                });
            }
            var cancel = NoGrow(UIKit.Btn("Cancel", panel, "취소", UIKit.Neutral(0x30343F), Color.white, Mf(18)));
            UIKit.Place((RectTransform)cancel.transform, new Vector2(620, 40), new Vector2(touch ? 220 : 160, touch ? 56 : 44));
            cancel.onClick.AddListener(() => Destroy(root));
        }

        void BuildEventCombatantPicker(BattleResult result)
        {
            var run = Battle.Run;
            var panel = ModalPanel("이벤트: 강화될 전투원을 고르세요", new Vector2(1000, 360), out var root);
            ZoomModal(panel);
            var sub = UIKit.Label("Sub", panel, "고른 전투원의 아직 강화되지 않은 카드 중 하나가 무작위로 강화돼요", Mf(16), new Color(1, 1, 1, 0.7f));
            UIKit.Place(sub.rectTransform, new Vector2(500, 270), new Vector2(940, 24));
            var rng = new System.Random();
            for (int i = 0; i < run.Party.Count; i++)
            {
                var ch = run.Party[i];
                int left = run.EpiphanyCandidates(ch.Id).Count;
                var btn = NoGrow(UIKit.Btn("Char", panel, $"<b>{ch.Name}</b>\n<size={Mf(14)}>남은 카드 {left}종</size>", UIKit.Hex(ch.Rgb, 0.85f), Color.white, 22));
                UIKit.Place((RectTransform)btn.transform, new Vector2(140 + i * 240, 160), new Vector2(220, 120));
                btn.interactable = left > 0;
                var id = ch.Id;
                btn.onClick.AddListener(() =>
                {
                    var def = run.GrantCombatantEpiphany(id, rng);
                    if (def != null) Toast($"이벤트 보상: {CardView.OwnerName(def.Owner)}의 {def.Name} 강화", UIKit.Hex(0xFFE08A));
                    Destroy(root);
                    BuildEndOverlay(result);
                });
            }
            var cancel = UIKit.Btn("Cancel", panel, "취소", UIKit.Neutral(0x30343F), Color.white, 18);
            UIKit.Place((RectTransform)cancel.transform, new Vector2(500, 40), new Vector2(160, 44));
            cancel.onClick.AddListener(() => Destroy(root));
        }

        void BuildEventRevivePicker(BattleResult result)
        {
            var run = Battle.Run;
            var panel = ModalPanel("회복 이벤트: 부활시킬 전투원을 고르세요", new Vector2(1000, 360), out var root);
            ZoomModal(panel);
            var sub = UIKit.Label("Sub", panel, "전투 불능으로 파티에서 제외된 전투원이 최대 체력의 10%로 다음 전투부터 복귀해요", Mf(16), new Color(1, 1, 1, 0.7f));
            UIKit.Place(sub.rectTransform, new Vector2(500, 270), new Vector2(940, 24));
            for (int i = 0; i < run.Party.Count; i++)
            {
                var ch = run.Party[i];
                bool excluded = run.IsExcluded(ch);
                int reviveHp = Mathf.Max(1, Mathf.CeilToInt(run.MaxHpOf(ch) * RunState.ReviveHpRatio));
                string state = excluded ? $"부활 시 {reviveHp}/{run.MaxHpOf(ch)}" : $"참전 중 {run.StartHp(ch)}/{run.MaxHpOf(ch)}";
                var btn = NoGrow(UIKit.Btn("Char", panel, $"<b>{ch.Name}</b>\n<size={Mf(14)}>{state}</size>", UIKit.Hex(ch.Rgb, excluded ? 0.85f : 0.3f), Color.white, 22));
                UIKit.Place((RectTransform)btn.transform, new Vector2(140 + i * 240, 160), new Vector2(220, 120));
                btn.interactable = excluded;
                var c = ch;
                btn.onClick.AddListener(() =>
                {
                    if (run.Revive(c)) Toast($"회복 이벤트: {c.Name} 부활 (체력 {run.StartHp(c)})", UIKit.Hex(0x7CFF9B));
                    Destroy(root);
                    BuildEndOverlay(result);
                });
            }
            var cancel = UIKit.Btn("Cancel", panel, "취소", UIKit.Neutral(0x30343F), Color.white, 18);
            UIKit.Place((RectTransform)cancel.transform, new Vector2(500, 40), new Vector2(160, 44));
            cancel.onClick.AddListener(() => Destroy(root));
        }

        /// <summary>리더가 파티에서 제외됐을 때: 남은 전투원 중 새 리더를 골라 다음 전투로 (final이면 최종 보스로)</summary>
        void BuildLeaderPicker(bool final = false)
        {
            var run = Battle.Run;
            var panel = ModalPanel($"리더 {run.Leader.Name}이(가) 파티에서 제외됐어요. 새 리더를 고르세요", new Vector2(1000, 400), out var root);
            ZoomModal(panel);
            var sub = UIKit.Label("Sub", panel, "고른 전투원의 필살기가 덱에서 빠지고 코스트 없는 리더 스킬이 돼요 · 이후 여정 동안 리더 유지", Mf(16), new Color(1, 1, 1, 0.7f));
            UIKit.Place(sub.rectTransform, new Vector2(500, 310), new Vector2(940, 24));
            for (int i = 0; i < run.Party.Count; i++)
            {
                var ch = run.Party[i];
                bool can = !run.IsExcluded(ch);
                string info = can && ch.LeaderCard != null
                    ? $"<size={Mf(15)}><color=#FFD36B>{ch.LeaderCard.Name}</color></size>\n<size={Mf(13)}>{ch.LeaderConditionDesc}</size>"
                    : $"<size={Mf(14)}><color=#FF8A80>파티에서 제외</color></size>";
                var btn = NoGrow(UIKit.Btn("Char", panel, $"<b>{ch.Name}</b>\n{info}", UIKit.Hex(ch.Rgb, can ? 0.85f : 0.3f), Color.white, 22));
                UIKit.Place((RectTransform)btn.transform, new Vector2(140 + i * 240, 175), new Vector2(225, 170));
                btn.interactable = can;
                var c = ch;
                btn.onClick.AddListener(() =>
                {
                    if (!run.SetLeader(c)) return;
                    Destroy(root);
                    Restart(run, final);
                });
            }
            var cancel = UIKit.Btn("Cancel", panel, "취소", UIKit.Neutral(0x30343F), Color.white, 18);
            UIKit.Place((RectTransform)cancel.transform, new Vector2(500, 40), new Vector2(160, 44));
            cancel.onClick.AddListener(() => Destroy(root));
        }

        /// <summary>
        /// run을 넘기면 같은 여정을 이어 감, null이면 파티 선택 화면으로 (새 여정).
        /// 지도 여정은 지도 화면으로 돌아가서 다음 칸을 고르고, 보스를 잡은 뒤면 연장전 (보스가 강해져서 바로 다시 전투).
        /// 지도가 없는 여정 · 프로토타입은 바로 다음 전투
        /// </summary>
        /// <param name="final">최종 보스(아멜칸토)에 도전 (강철 증기룡을 잡은 뒤에만)</param>
        /// <summary>다음 막으로: 체력 15% 회복, 새 지도 (2026-11-29)</summary>
        void NextAct(RunState run)
        {
            StopAllCoroutines();
            run.AdvanceAct(UnityEngine.Random.Range(1, int.MaxValue));
            JourneyMapView.Open(run);
            Destroy(gameObject);
        }

        bool savePrompted; // 여정 끝 세이브 데이터 선택을 이미 띄움


        bool challengeFirstClear; // 이번 승리로 이 도전 스테이지를 처음 깸
        bool difficultyUnlockedNow; // 이번 승리로 다음 여정 난이도가 열림 (2026-12-08)

        /// <summary>
        /// 세이브 데이터 도전 (2026-12-01): 결과 화면에서 다음 스테이지 · 다시 도전 (stage, 0부터) 또는 스테이지 고르기 화면으로 (stage가 음수).
        /// 전투는 같은 세이브로 파티를 새로 만들어서 시작 (체력 · 누적 수치가 이어지지 않음)
        /// </summary>
        void ChallengeGo(int stage)
        {
            var saves = Battle.Run.Challenge?.Saves;
            StopAllCoroutines();
            if (stage < 0 || saves == null || saves.Count == 0 || !ChallengeStore.IsUnlocked(stage))
                MainMenuView.Open(BattleBootstrap.IsPrototypeScene, MainMenuView.Page.Challenge);
            else StartRun(RunState.FromSaves(saves, stage));
            Destroy(gameObject);
        }

        bool storyFirstClear; // 이번 승리로 이 스토리 장을 처음 깸

        /// <summary>스토리 (2026-12-02) 결과 화면: 1 = 전투 뒤 대화로 (끝나면 스토리 화면), 0 = 같은 덱으로 다시 도전, 음수 = 스토리 화면으로</summary>
        void StoryGo(int mode)
        {
            var story = Battle.Run.Story;
            StopAllCoroutines();
            if (story != null && mode > 0) StoryFlow.Finish(story);
            else if (story != null && mode == 0) StoryFlow.Retry(story);
            else StoryFlow.ToMenu();
            Destroy(gameObject);
        }

        void Restart(RunState run, bool final = false)
        {
            if (run == null && !Battle.Run.IsPrototype && !savePrompted) // 여정이 끝남: 세이브 데이터로 남길 전투원부터 고름 (2026-11-29)
            {
                savePrompted = true;
                SaveSelect.Open(modalLayer, Battle.Run, () => Restart(null));
                return;
            }
            StopAllCoroutines();
            if (run == null && Battle.Run.Story != null) StoryFlow.ToMenu(); // 스토리를 그만두면 스토리 화면으로 (2026-12-02)
            else if (run == null && Battle.Run.Challenge != null) MainMenuView.Open(BattleBootstrap.IsPrototypeScene, MainMenuView.Page.Challenge); // 도전을 그만두면 스테이지 고르기로 (2026-12-01)
            else if (run == null) MainMenuView.Open(Battle.Run.IsPrototype);
            else if (run.Map != null && run.Map.ActCleared) { run.AdvanceAct(UnityEngine.Random.Range(1, int.MaxValue)); JourneyMapView.Open(run); } // 리더를 고른 뒤 다음 막
            else if (final && run.Map != null && run.Map.StartFinalBoss()) StartRun(run);
            else if (run.Map != null && !run.Map.BossCleared) JourneyMapView.Open(run);
            else
            {
                if (run.Map != null) { run.Map.Overtime++; run.Map.CurrentCleared = false; }
                StartRun(run);
            }
            Destroy(gameObject);
        }
    }
}
