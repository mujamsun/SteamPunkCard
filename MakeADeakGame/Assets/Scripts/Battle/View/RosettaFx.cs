using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 로제타 카드 이펙트 (2026-11-23, Docs/Art/로제타_아트.md "카드별 원화 · 이펙트").
    /// 그림은 Resources/Characters/Rosetta/fx_*.png (원본은 Art/Characters/Rosetta/export/vfx/). 그림이 없으면 그 이펙트만 건너뜀.
    ///   압력 조절   로제타 머리 위 압력계: 바늘이 빨강에서 떨다가 초록으로 내려감 + 김 → 뽑힌 카드에 김이 서리고 코스트 원이 초록으로 톡
    ///   밸브 개방   밸브 휠이 빠르게 돌고 증기가 터짐 → 금빛 코스트 구슬 3개(강화 4개)가 코스트 칸으로 날아감
    ///   기관 최신화 톱니들이 모여 톱니 고리로 조립 → 카드 3장이 뽑을 패로 날아감
    ///   오버클럭    로제타 뒤에 빨강 · 보라 톱니 고리 (2026-11-30: 주황 → 빨강) + 발밑 증기 기둥, 오버클럭이 걸려 있는 동안 화면 가장자리 열기, 걸리는 순간 손패 코스트가 일제히 깜빡임
    ///   최신 기관   작은 톱니 코어가 한 바퀴 돌고 금빛 가루로 흩어짐
    ///   강조 (2026-11-30)  손패의 강화 카드 = 노란 테두리 + 노란 톱니 · 금빛 가루, 필살기 카드 = 보라 ↔ 빨강 테두리 + 보라 · 빨강 증기 · 불꽃
    ///   패시브      자연 드로우 때 발밑에 톱니 고리가 퍼짐, 자연 코스트 회복 1칸마다 등 뒤 탱크에서 짧은 김
    /// 모든 이펙트는 2초 안에 끝남 (실시간 전투라 다음 카드와 겹치지 않게). 시간은 컷인 · 다른 연출처럼 unscaled.
    ///
    /// 코스트 압력계 (2026-12-09 사용자 요청 "로제타의 코스트를 건드는 모션을 수정"): 코스트가 손패 아래 가로 막대 → 화면 왼쪽 아래의 둥근 압력계(PressureGauge)로 바뀜.
    /// 코스트에 닿는 모션은 전부 그 압력계로 감 (PressureGauge.Current가 없으면 예전처럼 costPos로):
    ///   밸브 개방   구슬이 "이제 찰 칸"마다 하나씩, 계기 바깥에서 휘어 들어와 칸에 꽂힘 → 칸이 금빛으로 달아오르고 바늘이 툭, 마지막 구슬에 테가 금빛으로 번쩍
    ///   압력 조절   머리 위 압력계 바늘이 떠는 동안 HUD 바늘도 같이 떨다가, 김이 빠지는 순간 HUD도 양옆으로 김 + 초록 고리 → 바늘이 제자리로
    ///   오버클럭    걸리는 순간 HUD 압력계 테가 빨강 · 보라로 번쩍, 바늘이 툭
    ///   패시브      자연 회복으로 칸이 찰 때 탱크의 김과 함께 방금 찬 칸에서 작은 김 + 금빛 반짝
    /// 압력계 위에 그릴 것은 압력계 바로 위 층(GaugeLayer)에 둠: 이 이펙트의 root는 Fx 층이라 HUD 아래에 깔리기 때문
    /// </summary>
    public class RosettaFx : MonoBehaviour
    {
        const string Who = CardLibrary.Rose;
        const float StartDelay = 0.08f;   // 컷인이 빠지기 시작할 때쯤 보이게

        static readonly Color Light = UIKit.Hex(0xFFCF6E);      // 테마색 빛
        static readonly Color SteamCol = UIKit.Hex(0xF4F1EA);   // 증기 흰색
        static readonly Color Safe = UIKit.Hex(0x8FD46A);       // 압력계 안전 구간 (눈 색을 밝게)
        static readonly Color Heat = UIKit.Hex(0xFF7A2E);       // 과열 주황 (필살기)
        // 2026-11-30 사용자 요청: 로제타 필살기(오버클럭 증기관)는 보라 · 빨강. 카드 강조 테두리와 같은 색
        static Color UltViolet => CardView.RoseViolet;
        static Color UltRed => CardView.RoseRed;

        Battle b;
        System.Func<UnitView> rose;
        System.Func<CardInstance, CardView> viewOf;
        Vector2 deckPos, costPos;
        RectTransform root;
        Image vignette;
        float vigAlpha, lastOverclock, lastCost;
        int tuneFrame = -1;

        public static RosettaFx Create(RectTransform layer, Battle battle, System.Func<UnitView> rosetta,
            System.Func<CardInstance, CardView> viewOf, Vector2 deckPos, Vector2 costPos)
        {
            var root = UIKit.Rect("RosettaFx", layer);
            UIKit.Stretch(root);
            var fx = root.gameObject.AddComponent<RosettaFx>();
            fx.root = root;
            fx.b = battle;
            fx.rose = rosetta;
            fx.viewOf = viewOf;
            fx.deckPos = deckPos;
            fx.costPos = costPos;
            fx.lastCost = battle.Cost;
            battle.CardBurst += fx.OnEngineBurst;
            var vs = Spr("overclock_vignette");
            if (vs != null)
            {
                fx.vignette = UIKit.Img("OverclockVignette", root, vs, new Color(1, 1, 1, 0));
                UIKit.Stretch(fx.vignette.rectTransform);
                if (Touch) // 모바일 (2026-12-15 사용자 요청): 1920 무대가 아니라 휴대폰 화면 양 끝까지 덮음 (넓은 휴대폰은 무대 밖 좌우가 비어 보였음)
                {
                    float half = Screen.width * 0.5f * MobileUI.UnitsPerPx;
                    fx.vignette.rectTransform.offsetMin = new Vector2(Mathf.Min(0f, 960f - half), 0f);
                    fx.vignette.rectTransform.offsetMax = new Vector2(Mathf.Max(0f, 960f + half - 1920f), 0f);
                }
                fx.vignette.enabled = false;
            }
            return fx;
        }

        static Sprite Spr(string name) => CharacterArt.Fx(Who, name);

        /// <summary>
        /// 모바일 화면 (2026-12-15 사용자 요청: 오버클럭 연출을 컴퓨터 · 모바일에 따라 다르게).
        /// 모바일: 캐릭터가 1.35배라 톱니 고리 · 빛도 1.35배, 가장자리 열기는 화면 끝까지 덮되 걸리는 순간 한 번 세게 번쩍인 뒤 옅게 (작은 화면에서 손패를 덜 가림)
        /// 컴퓨터: 예전 그대로
        /// </summary>
        static bool Touch => MobileUI.Active;
        float vigKick; // 모바일: 오버클럭이 걸린 순간의 번쩍임 (1 → 0)

        // ───────── 코스트 압력계 (HUD) 위에 그리는 층 (2026-12-09) ─────────
        RectTransform gaugeFx;
        PressureGauge gaugeFxOf;

        /// <summary>압력계의 칸 수 (BattleView가 PressureGauge.Create에 넘기는 값과 같음. 코스트가 이 값을 넘으면 마지막 칸으로)</summary>
        static int GaugeCells => Mathf.Max(1, (int)BattleConfig.CostSoftCap);

        /// <summary>압력계가 붙은 층에서 압력계 바로 위. 좌표는 PressureGauge.CellPos · Center와 같은 좌표 (압력계의 부모 기준)</summary>
        RectTransform GaugeLayer(PressureGauge g)
        {
            if (gaugeFx != null && gaugeFxOf == g) return gaugeFx;
            if (gaugeFx != null) Destroy(gaugeFx.gameObject);
            gaugeFx = UIKit.Rect("RosettaGaugeFx", g.transform.parent);
            UIKit.Stretch(gaugeFx);
            gaugeFx.SetSiblingIndex(g.transform.GetSiblingIndex() + 1);
            gaugeFxOf = g;
            return gaugeFx;
        }

        /// <summary>root(Fx 층) 좌표를 다른 층의 좌표로</summary>
        Vector2 ToLayer(RectTransform layer, Vector2 rootPos)
        {
            Vector3 world = root.TransformPoint(rootPos + root.rect.min);
            return (Vector2)layer.InverseTransformPoint(world) - layer.rect.min;
        }

        void OnDestroy()
        {
            if (gaugeFx != null) Destroy(gaugeFx.gameObject);
        }

        int engineFrame = -1, engineIndex;

        /// <summary>최신 기관이 뽑혀서 바로 발동 (2026-12-05): 로제타 머리 위에서 톱니가 한 바퀴 돌고 흩어짐. 한 프레임에 여럿이면 3번까지만</summary>
        void OnEngineBurst(CardInstance c)
        {
            if (c == null || c.Def.Id != CardLibrary.EngineId || !GameSettings.FxCards) return;
            var v = rose?.Invoke();
            if (v == null) return;
            if (engineFrame != Time.frameCount) { engineFrame = Time.frameCount; engineIndex = 0; }
            if (engineIndex++ < 3) StartCoroutine(EngineCore(Above(v) - new Vector2(0, 20) + new Vector2((engineIndex - 1) * 46f, 0f)));
        }

        // ───────── 로제타 위치 (SD 발바닥 기준) ─────────
        static Vector2 Feet(UnitView v) => v.HomePos + new Vector2(0, -v.BodySize * 0.5f + 2f);
        static float Height(UnitView v) => v.HasArt ? v.BodySize * 1.75f : v.BodySize;
        static Vector2 Above(UnitView v) => v.HomePos + new Vector2(0, -v.BodySize * 0.5f + v.ArtTop + 125f);   // 이름 · 효과 글자 위
        static Vector2 Tank(UnitView v) => Feet(v) + new Vector2(-Height(v) * 0.14f, Height(v) * 0.6f); // 등 뒤 (아군은 오른쪽을 봄)

        // ───────── BattleView가 부름 ─────────
        /// <summary>카드를 냈거나 리더 스킬을 씀 (리더 스킬은 리더 카드로)</summary>
        public void OnCardPlayed(CardDef def)
        {
            tuneFrame = -1;
            if (def == null || def.Owner != Who || !GameSettings.FxCards) return; // 설정 [카드 이펙트: 끔]이면 카드 이펙트 없음 (2026-12-01)
            var v = rose?.Invoke();
            if (v == null) return;
            switch (def.Id)
            {
                case "r_tune": tuneFrame = Time.frameCount; StartCoroutine(Tune(Above(v))); break;
                // b.Cost = 카드 값을 내고 난 뒤 · 회복하기 전 (Battle.Play: CardPlayed가 OnPlay보다 먼저) → 구슬이 꽂힐 "이제 찰 칸"의 시작
                case "r_valve": StartCoroutine(Valve(Above(v), b.IsEpiphany(def) ? 3 : 2, b.Cost)); break;
                case "r_update": StartCoroutine(EngineUpdate(Above(v) + new Vector2(0, 10))); break;
                case "r_overclock": StartCoroutine(Overclock(v)); break;
            }
            // 패시브 (2026-12-05): 로제타의 카드를 쓸 때마다 최신 기관 1장이 덱으로 (강화된 카드는 1장 더)
            int engines = 1 + (b.IsEpiphany(def) ? 1 : 0);
            for (int i = 0; i < engines; i++) StartCoroutine(CardToDeck(Above(v), 0.3f + i * 0.1f));
        }

        /// <summary>카드가 손에 들어옴. 압력 조절이 방금 뽑은 카드면 김을 씌우고, 자연 드로우면 패시브 문양</summary>
        public void OnCardEnteredHand(CardInstance c, DrawSource src, CardView v)
        {
            if (!GameSettings.FxCards) return;
            if (src == DrawSource.Natural) { PassiveRing(); return; }
            // 압력 조절은 CardPlayed 바로 뒤 같은 프레임에 뽑음 (다른 카드를 내면 tuneFrame이 풀림)
            if (tuneFrame == Time.frameCount && v != null) StartCoroutine(SteamOnCard(c, v));
        }

        void Update()
        {
            if (b == null) return;

            // 오버클럭: 걸리는 순간 손패 코스트 깜빡임, 걸려 있는 동안 화면 가장자리 열기 (끝나기 1초 전부터 옅어짐)
            float oc = b.OverclockTimer;
            if (oc > lastOverclock + 0.5f && GameSettings.FxCards) { PulseHand(); GaugeSurge(); if (Touch) vigKick = 1f; }
            lastOverclock = oc;
            if (vignette != null)
            {
                float hold = Touch ? 0.5f : 0.8f; // 모바일은 걸려 있는 동안 옅게 (손패를 덜 가림)
                float target = oc > 0f ? hold * Mathf.Clamp01(oc / 1.2f) * (0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * (Touch ? 2f : 3f))) : 0f;
                vigAlpha = Mathf.MoveTowards(vigAlpha, target, Time.unscaledDeltaTime * 2.5f);
                if (vigKick > 0f) // 모바일: 걸리는 순간 0.95까지 번쩍 → 0.6초에 걸쳐 걸려 있는 세기로
                {
                    vigAlpha = Mathf.Max(vigAlpha, 0.95f * vigKick);
                    vigKick = Mathf.Max(0f, vigKick - Time.unscaledDeltaTime / 0.6f);
                }
                vignette.enabled = vigAlpha > 0.001f;
                vignette.color = new Color(1f, 0.5f, 0.8f, vigAlpha); // 2026-11-30: 주황 · 보라 → 빨강 · 보라 (필살기 색)
            }

            // 자연 코스트 회복으로 1칸이 찰 때 (카드 효과로 한꺼번에 오른 건 제외)
            float cost = b.Cost;
            if (Mathf.Floor(cost) > Mathf.Floor(lastCost) && cost - lastCost < 0.5f && GameSettings.FxCards)
            {
                TankPuff();
                CellWisp(Mathf.FloorToInt(cost) - 1); // 방금 찬 칸
            }
            lastCost = cost;

            UpdateTuned();
            if (GameSettings.FxAmbient) UpdateCardAccents(); // 장식 입자: 설정 [카드 이펙트: 전체]일 때만 (2026-12-01)
        }

        // ───────── 강화 카드 · 필살기 카드 강조 (2026-11-30 사용자 요청) ─────────
        // 카스틸 강화 카드의 상시 효과처럼 손패에 있는 동안 계속: 테두리는 CardView (강화 = 노랑, 필살기 = 보라 ↔ 빨강),
        // 여기서는 카드 원화 칸 안에 입자. 강화 카드 = 노란 톱니가 돌며 떠오르고 금빛 가루, 필살기 = 보라 · 빨강 증기와 불꽃이 번갈아 피어오름
        readonly Dictionary<CardView, float> accentNext = new Dictionary<CardView, float>();
        int accentFlip;

        void UpdateCardAccents()
        {
            float now = Time.unscaledTime;
            foreach (var c in b.Hand)
            {
                if (c.Def.Owner != Who) continue;
                var acc = CardView.AccentOf(c.Def, b.IsEpiphany(c.Def) && !b.IsPendingEpiphany(c.Def));
                if (acc == CardView.Accent.None) continue;
                var v = viewOf?.Invoke(c);
                if (v == null || (v.State != CardView.Mode.Hand && v.State != CardView.Mode.Dragging)) continue;
                bool ult = acc == CardView.Accent.RoseUlt;
                bool big = v.State == CardView.Mode.Dragging || v.TargetScale > 1.05f;
                if (!accentNext.TryGetValue(v, out float next)) next = now + Random.Range(0f, 0.2f);
                if (now >= next)
                {
                    next = now + Random.Range(0.14f, 0.24f) * (ult ? 0.65f : 1f) * (big ? 0.75f : 1f);
                    if (ult) StartCoroutine(UltMote(v, (accentFlip++ & 1) == 0 ? CardView.RoseViolet : CardView.RoseRed));
                    else StartCoroutine(EpiMote(v));
                }
                accentNext[v] = next;
            }
            if (accentNext.Count > 16) foreach (var k in accentNext.Keys.Where(k => k == null).ToList()) accentNext.Remove(k);
        }

        /// <summary>노란 강조: 작은 톱니가 돌며 떠오르거나(1/3) 금빛 가루가 흔들리며 올라감 (원화 칸 자식이라 카드 밖으로 안 나감)</summary>
        IEnumerator EpiMote(CardView v)
        {
            if (v == null) yield break;
            var layer = v.ArcLayer();
            var sz = layer.rect.size;
            var at = new Vector2(Random.Range(10f, sz.x - 10f), Random.Range(0f, sz.y * 0.35f));
            bool cog = Random.value < 0.35f;
            var img = cog ? Spawn(layer, "cog", at, Random.Range(18f, 26f)) : Glow(layer, at, Random.Range(12f, 20f), Color.clear);
            if (img == null) yield break;
            img.raycastTarget = false;
            float life = Random.Range(0.7f, 1.1f), sway = Random.Range(0f, 6f), spin = Random.Range(-200f, 200f);
            var col = cog ? Color.Lerp(CardView.RoseYellow, Color.white, 0.25f) : Color.Lerp(CardView.RoseYellow, Color.white, Random.value * 0.5f);
            Vector2 p = at;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                if (img == null || v == null) yield break;
                p += new Vector2(Mathf.Sin(sway + t * 7f) * 22f, 75f) * Time.unscaledDeltaTime;
                img.rectTransform.anchoredPosition = p;
                if (cog) img.rectTransform.localEulerAngles = new Vector3(0, 0, spin * t);
                img.color = new Color(col.r, col.g, col.b, (t < 0.1f ? t / 0.1f : 1f - (t - 0.1f) / (life - 0.1f)) * (cog ? 0.9f : 1f));
                yield return null;
            }
            Kill(img);
        }

        /// <summary>필살기 강조: 보라 또는 빨강 증기 한 뭉치 + 같은 색 불꽃 가루가 빠르게 피어오름</summary>
        IEnumerator UltMote(CardView v, Color col)
        {
            if (v == null) yield break;
            var layer = v.ArcLayer();
            var sz = layer.rect.size;
            var at = new Vector2(Random.Range(12f, sz.x - 12f), Random.Range(0f, sz.y * 0.3f));
            if (Random.value < 0.45f)
                StartCoroutine(Puff(layer, at, new Vector2(Random.Range(-15f, 15f), Random.Range(60f, 90f)), Random.Range(46f, 64f), 0.9f, new Color(col.r, col.g, col.b, 0.55f)));
            var img = Glow(layer, at, Random.Range(12f, 22f), Color.clear);
            img.raycastTarget = false;
            float life = Random.Range(0.55f, 0.9f), sway = Random.Range(0f, 6f);
            var c = Color.Lerp(col, Color.white, Random.value * 0.35f);
            Vector2 p = at;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                if (img == null || v == null) yield break;
                p += new Vector2(Mathf.Sin(sway + t * 9f) * 28f, 105f) * Time.unscaledDeltaTime;
                img.rectTransform.anchoredPosition = p;
                img.color = new Color(c.r, c.g, c.b, t < 0.08f ? t / 0.08f : 1f - (t - 0.08f) / (life - 0.08f));
                yield return null;
            }
            Kill(img);
        }

        // ───────── 압력 조절 ─────────
        IEnumerator Tune(Vector2 at)
        {
            yield return new WaitForSecondsRealtime(StartDelay);
            var glow = Glow(root, at, 260f, Color.clear);
            var dial = Spawn(root, "gauge_dial", at, 150f);
            var needle = dial != null ? Spawn(dial.transform, "gauge_needle", Vector2.zero, 150f) : null;
            if (needle == null) { Kill(glow, dial); yield break; }
            UIKit.Stretch(needle.rectTransform);

            const float Total = 1.4f;
            bool vented = false;
            // HUD 압력계와 한 물건처럼: 머리 위 바늘이 빨강에서 떠는 동안 HUD 바늘도 좌우로 떨고, 김이 빠질 때 같이 내려갔다 제자리로 (2026-12-09)
            var hud = PressureGauge.Current;
            float nextShake = 0f;
            int shakes = 0;
            for (float t = 0; t < Total; t += Time.unscaledDeltaTime)
            {
                if (hud != null && t < 0.4f && t >= nextShake)
                {
                    nextShake = t + 0.055f;
                    hud.Kick((shakes++ & 1) == 0 ? 0.9f : -0.9f);
                }
                float fade = t > 1.1f ? 1f - (t - 1.1f) / 0.3f : Mathf.Clamp01(t / 0.1f);
                float s = Mathf.LerpUnclamped(0.6f, 1f, UIKit.EaseOutBack(t / 0.15f)) * (t > 1.1f ? 1f + (t - 1.1f) * 0.4f : 1f);
                dial.rectTransform.localScale = new Vector3(s, s, 1f);
                dial.color = needle.color = new Color(1, 1, 1, fade);
                // 바늘 그림은 위(12시)를 가리킴. -110° = 빨강 구간(오른쪽 아래)에서 떨다가 반시계로 +60° = 초록 구간(왼쪽 위)
                const float RedAngle = -110f, SafeAngle = 60f;
                float k = Mathf.Clamp01((t - 0.4f) / 0.45f);
                float ang = t < 0.4f ? RedAngle + Mathf.Sin(t * 60f) * 5f : Mathf.LerpUnclamped(RedAngle, SafeAngle, UIKit.EaseOutBack(k));
                needle.rectTransform.localEulerAngles = new Vector3(0, 0, ang);
                if (!vented && t >= 0.4f)
                {
                    vented = true;
                    for (int i = 0; i < 6; i++)
                    {
                        float side = i % 2 == 0 ? -1f : 1f;
                        StartCoroutine(Puff(root, at + new Vector2(side * 70f, Random.Range(-30f, 20f)),
                            new Vector2(side * Random.Range(120f, 200f), Random.Range(30f, 110f)), Random.Range(80f, 120f), 0.8f, SteamCol, i * 0.04f));
                    }
                    if (hud != null) GaugeVent(hud);
                }
                var gc = Color.Lerp(Heat, Safe, k);
                glow.color = new Color(gc.r, gc.g, gc.b, 0.55f * fade);
                yield return null;
            }
            Kill(glow, dial);
        }

        /// <summary>압력 조절로 김이 빠지는 순간의 HUD 압력계: 바늘이 왼쪽으로 툭 내려갔다 제자리로, 양옆으로 짧은 김, 테에 초록 고리</summary>
        void GaugeVent(PressureGauge g)
        {
            var layer = GaugeLayer(g);
            float d = g.Size;
            g.Kick(-2.2f);
            g.Pulse(Safe);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                StartCoroutine(Puff(layer, g.Center + new Vector2(side * d * 0.46f, d * 0.12f),
                    new Vector2(side * Random.Range(70f, 110f), Random.Range(40f, 70f)), d * 0.34f, 0.6f, new Color(SteamCol.r, SteamCol.g, SteamCol.b, 0.8f), i * 0.04f));
            }
        }

        IEnumerator SteamOnCard(CardInstance c, CardView v)
        {
            while (v != null && v.State == CardView.Mode.Hidden) yield return null;
            yield return new WaitForSecondsRealtime(0.22f);
            if (v == null || (v.State != CardView.Mode.Hand && v.State != CardView.Mode.Dragging)) yield break;
            if (b.EffectiveCost(c) != 0) yield break; // 손패 상한으로 버려지는 등 0이 안 된 카드
            v.PulseCost(Safe);
            for (int i = 0; i < 4; i++)
                StartCoroutine(Puff(v.transform, CardView.CostLocalPos + new Vector2(Random.Range(-40f, 5f), Random.Range(-70f, 0f)),
                    new Vector2(Random.Range(-30f, 30f), Random.Range(50f, 90f)), Random.Range(70f, 100f), 0.75f, new Color(1, 1, 1, 0.9f), i * 0.06f));
            if (c.HandCostMod < 0) Mount(c, v); // 코스트를 0으로 만든 카드만 (이미 0이라 코스트 1 회복으로 바뀐 카드는 제외)
        }

        // ───────── 압력 조절로 0이 된 카드: 코스트 원 둘레에 황동 밸브 (2026-11-28) ─────────
        // 손에 있는 동안: 코스트 원 뒤에 밸브 휠이 끼워져 있고, NO COST 띠가 로제타 금빛, 2 ~ 3초마다 카드 아래에서 가는 김.
        // 낼 때: 밸브가 확 돌며 "푸슉" 증기가 빠지고 금빛 톱니가 로제타에게 날아감 (원래 코스트 5 이상이면 더 크게).
        // 버려지거나 코스트가 다시 생기면: 밸브가 풀려 떨어지며 김이 흩어짐
        static readonly Color BandGold = UIKit.Hex(0xB8862B, 0.95f);

        class Tuned
        {
            public CardView v;
            public Image wheel;
            public float nextWisp;
        }

        readonly Dictionary<CardInstance, Tuned> tuned = new Dictionary<CardInstance, Tuned>();

        void Mount(CardInstance c, CardView v)
        {
            if (tuned.ContainsKey(c)) return;
            var wheel = Spawn(v.CostBackLayer(), "valve_wheel", new Vector2(21f, 21f), 84f);
            if (wheel == null) return;
            wheel.raycastTarget = false;
            wheel.color = Color.white; // 그림이 이미 황동색
            v.SetNoCostColor(BandGold);
            tuned[c] = new Tuned { v = v, wheel = wheel, nextWisp = Time.unscaledTime + Random.Range(1.5f, 2.5f) };
            StartCoroutine(Clamp(wheel));
        }

        /// <summary>"찰칵": 크게 나타나 반 바퀴 돌며 코스트 원에 끼워짐</summary>
        IEnumerator Clamp(Image wheel)
        {
            for (float t = 0; t < 0.22f; t += Time.unscaledDeltaTime)
            {
                if (wheel == null) yield break;
                float k = UIKit.EaseOutCubic(t / 0.22f);
                float s = Mathf.Lerp(1.7f, 1f, k);
                wheel.rectTransform.localScale = new Vector3(s, s, 1f);
                wheel.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(-120f, 0f, k));
                wheel.color = new Color(1f, 1f, 1f, k);
                yield return null;
            }
            if (wheel == null) yield break;
            wheel.rectTransform.localScale = Vector3.one;
            // 끼워지는 순간 살짝 튕김
            for (float t = 0; t < 0.12f; t += Time.unscaledDeltaTime)
            {
                if (wheel == null) yield break;
                float s = 1f + 0.12f * Mathf.Sin(Mathf.PI * t / 0.12f);
                wheel.rectTransform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            if (wheel != null) wheel.rectTransform.localScale = Vector3.one;
        }

        void UpdateTuned()
        {
            if (tuned.Count == 0) return;
            float now = Time.unscaledTime;
            foreach (var kv in tuned.ToList())
            {
                var c = kv.Key;
                var t = kv.Value;
                if (t.v == null || t.wheel == null) { tuned.Remove(c); continue; }
                if (c.Zone != Zone.Hand || c.HandCostMod >= 0 || b.EffectiveCost(c) != 0)
                {
                    Release(c, t, false);
                    continue;
                }
                // 손에 있는 동안: 밸브가 아주 천천히 흔들리고, 가끔 카드 아래에서 가는 김
                t.wheel.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(now * 1.6f + c.Uid) * 8f);
                if (now >= t.nextWisp && t.v.State == CardView.Mode.Hand)
                {
                    t.nextWisp = now + Random.Range(2f, 3f);
                    StartCoroutine(Puff(t.v.transform, new Vector2(Random.Range(30f, 130f), 4f), new Vector2(Random.Range(-10f, 10f), Random.Range(40f, 60f)),
                        Random.Range(40f, 60f), 0.9f, new Color(1, 1, 1, 0.55f)));
                }
            }
        }

        /// <summary>BattleView가 부름: 카드를 냄 (카드 효과보다 먼저, 카드는 아직 손패 자리)</summary>
        public void OnInstancePlayed(CardInstance c)
        {
            if (c == null || !tuned.TryGetValue(c, out var t)) return;
            Release(c, t, true);
        }

        void Release(CardInstance c, Tuned t, bool played)
        {
            tuned.Remove(c);
            if (t.v != null) t.v.SetNoCostColor(null);
            if (t.wheel == null) return;
            // 밸브를 카드에서 떼어 이펙트 자리로 옮김 (카드는 곧 날아가거나 사라짐)
            Vector2 at = ToRoot(t.wheel.rectTransform.position);
            t.wheel.transform.SetParent(root, false);
            UIKit.Place(t.wheel.rectTransform, at, new Vector2(84f, 84f));
            bool big = played && c.Def.Cost >= 5;
            if (played) StartCoroutine(Vent(t.wheel, at, big));
            else StartCoroutine(Loosen(t.wheel, at));
        }

        Vector2 ToRoot(Vector3 world)
        {
            Vector2 l = root.InverseTransformPoint(world);
            return l - root.rect.min;
        }

        /// <summary>낼 때: 밸브가 확 돌며 커지고 "푸슉" 증기 → 금빛 톱니가 로제타에게 날아감</summary>
        IEnumerator Vent(Image wheel, Vector2 at, bool big)
        {
            float sc = big ? 1.5f : 1f;
            int puffs = big ? 7 : 4;
            for (int i = 0; i < puffs; i++)
            {
                float a = (i * 360f / puffs + Random.Range(-20f, 20f)) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                StartCoroutine(Puff(root, at + dir * 14f, dir * Random.Range(110f, 170f) * sc + new Vector2(0, 50f), Random.Range(60f, 85f) * sc, 0.55f, SteamCol, i * 0.01f));
            }
            StartCoroutine(RingFlash(at, Light, 40f, 150f * sc, 0.3f));
            StartCoroutine(Fade(Glow(root, at, 90f * sc, new Color(Light.r, Light.g, Light.b, 0.8f)), 0.2f));
            const float dur = 0.3f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (wheel == null) yield break;
                float k = t / dur;
                float s = Mathf.Lerp(1f, 1.8f * sc, UIKit.EaseOutCubic(k));
                wheel.rectTransform.localScale = new Vector3(s, s, 1f);
                wheel.rectTransform.localEulerAngles = new Vector3(0, 0, -720f * k);
                wheel.color = new Color(1f, 1.05f, 1.1f, 1f - k);
                yield return null;
            }
            Kill(wheel);
            var rv = rose?.Invoke();
            if (rv != null && rv.Unit != null && rv.Unit.Alive) StartCoroutine(CogHome(at, Tank(rv), big));
        }

        /// <summary>금빛 톱니가 휘어 로제타 등 뒤 탱크로 날아감</summary>
        IEnumerator CogHome(Vector2 from, Vector2 to, bool big)
        {
            var cog = Spawn(root, "cog", from, big ? 64f : 44f);
            if (cog == null) yield break;
            Vector2 mid = (from + to) / 2f + new Vector2(0, 160f);
            const float dur = 0.4f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (cog == null) yield break;
                float k = UIKit.EaseInCubic(t / dur) * 0.5f + (t / dur) * 0.5f;
                cog.rectTransform.anchoredPosition = Vector2.Lerp(Vector2.Lerp(from, mid, k), Vector2.Lerp(mid, to, k), k);
                cog.rectTransform.localEulerAngles = new Vector3(0, 0, -540f * k);
                if (Random.value < 0.4f) StartCoroutine(Fade(Glow(root, cog.rectTransform.anchoredPosition, 18f, new Color(Light.r, Light.g, Light.b, 0.8f)), 0.2f));
                yield return null;
            }
            Kill(cog);
            StartCoroutine(RingFlash(to, Light, 30f, big ? 170f : 110f, 0.3f));
        }

        /// <summary>버려지거나 코스트가 다시 생김: 밸브가 풀려 떨어지며 김이 흩어짐</summary>
        IEnumerator Loosen(Image wheel, Vector2 at)
        {
            StartCoroutine(Puff(root, at, new Vector2(Random.Range(-30f, 30f), 60f), 60f, 0.6f, new Color(1, 1, 1, 0.6f)));
            Vector2 p = at, vel = new Vector2(Random.Range(-60f, 60f), 120f);
            const float dur = 0.45f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (wheel == null) yield break;
                vel += new Vector2(0, -900f) * Time.unscaledDeltaTime;
                p += vel * Time.unscaledDeltaTime;
                wheel.rectTransform.anchoredPosition = p;
                wheel.rectTransform.localEulerAngles = new Vector3(0, 0, 300f * t);
                wheel.color = new Color(1f, 1f, 1f, 1f - t / dur);
                yield return null;
            }
            Kill(wheel);
        }

        // ───────── 밸브 개방 ─────────
        IEnumerator Valve(Vector2 at, int orbs, float costAt)
        {
            yield return new WaitForSecondsRealtime(StartDelay);
            var glow = Glow(root, at, 280f, Color.clear);
            var wheel = Spawn(root, "valve_wheel", at, 170f);
            if (wheel == null) { Kill(glow); yield break; }

            const float Total = 1.2f;
            float ang = 0f;
            bool burst = false, launched = false;
            for (float t = 0; t < Total; t += Time.unscaledDeltaTime)
            {
                float fade = t > 0.9f ? 1f - (t - 0.9f) / 0.3f : Mathf.Clamp01(t / 0.1f);
                float s = Mathf.LerpUnclamped(0.5f, 1f, UIKit.EaseOutBack(t / 0.15f));
                wheel.rectTransform.localScale = new Vector3(s, s, 1f);
                float speed = t < 0.12f ? 0f : 1100f * Mathf.Exp(-(t - 0.12f) * 3f);
                ang -= speed * Time.unscaledDeltaTime; // 시계 방향으로 확 돌림
                wheel.rectTransform.localEulerAngles = new Vector3(0, 0, ang);
                wheel.color = new Color(1, 1, 1, fade);
                glow.color = new Color(Light.r, Light.g, Light.b, fade * (0.45f + 0.2f * Mathf.Sin(t * 25f)));
                if (!burst && t >= 0.2f)
                {
                    burst = true;
                    for (int i = 0; i < 8; i++)
                    {
                        float a = (i * 45f + Random.Range(-12f, 12f)) * Mathf.Deg2Rad;
                        var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        StartCoroutine(Puff(root, at + dir * 50f, dir * Random.Range(220f, 300f), Random.Range(100f, 130f), 0.8f, SteamCol, i * 0.01f));
                    }
                    StartCoroutine(RingFlash(at, Light, 120f, 340f, 0.4f));
                }
                if (!launched && t >= 0.4f)
                {
                    launched = true;
                    var hud = PressureGauge.Current;
                    for (int i = 0; i < orbs; i++)
                    {
                        // 압력계가 있으면 "이제 찰 칸"마다 하나씩 (칸 수를 넘으면 마지막 칸), 없으면 예전처럼 코스트 숫자 자리로
                        if (hud != null) StartCoroutine(GaugeOrb(at, hud, Mathf.Clamp(Mathf.FloorToInt(costAt) + i, 0, GaugeCells - 1), i * 0.09f, i == orbs - 1));
                        else StartCoroutine(Orb(at, costPos, i * 0.09f));
                    }
                }
                yield return null;
            }
            Kill(glow, wheel);
        }

        /// <summary>
        /// 금빛 코스트 구슬 (압력계): 위로 떠올랐다가 계기 바깥에서 휘어 들어와, 점점 빨라지며 칸에 꽂힘.
        /// 압력계 위 층에서 날아감 (Fx 층에 두면 HUD · 압력계 판 뒤로 숨음)
        /// </summary>
        IEnumerator GaugeOrb(Vector2 from, PressureGauge g, int cell, float delay, bool last)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (g == null) yield break;
            var layer = GaugeLayer(g);
            from = ToLayer(layer, from);
            Vector2 to = g.CellPos(cell);
            Vector2 outDir = (to - g.Center).normalized; // 계기 가운데에서 칸 쪽
            var halo = Glow(layer, from, 58f, Light);
            var core = UIKit.Img("Core", halo.transform, UIKit.Glow, Color.white);
            UIKit.Stretch(core.rectTransform, 19f);
            Vector2 ctrl = (from + to) / 2f + new Vector2(Random.Range(-90f, 90f), 240f) + outDir * 130f;
            const float dur = 0.5f;
            float trail = 0f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (halo == null) yield break; // 압력계가 다시 만들어지면 층째 사라짐
                float k = t / dur;
                k = Mathf.Lerp(k * k * (3f - 2f * k), k * k, 0.6f); // 느리게 떠올랐다가 끝에서 빨라짐
                var p = Vector2.Lerp(Vector2.Lerp(from, ctrl, k), Vector2.Lerp(ctrl, to, k), k);
                halo.rectTransform.anchoredPosition = p;
                float s = (1f + 0.18f * Mathf.Sin(t * 30f)) * Mathf.Lerp(1f, 0.62f, Mathf.Clamp01((k - 0.6f) / 0.4f)); // 칸 크기에 맞게 줄어들며 들어감
                halo.rectTransform.localScale = new Vector3(s, s, 1f);
                trail -= Time.unscaledDeltaTime;
                if (trail <= 0f) { trail = 0.025f; StartCoroutine(Fade(Glow(layer, p, 26f * s, Light), 0.25f)); }
                yield return null;
            }
            if (halo != null) Destroy(halo.gameObject);
            if (g == null || layer == null) yield break;
            Seat(layer, g, to, outDir, last);
        }

        /// <summary>구슬이 칸에 꽂힘: 칸이 금빛으로 달아오르고 불티가 바깥으로 튐, 바늘이 툭. 마지막 구슬이면 테가 금빛으로 번쩍</summary>
        void Seat(RectTransform layer, PressureGauge g, Vector2 at, Vector2 outDir, bool last)
        {
            float d = g.Size;
            StartCoroutine(Fade(Glow(layer, at, d * 0.36f, Light), 0.4f));
            StartCoroutine(Fade(Glow(layer, at, d * 0.17f, Color.white), 0.2f));
            StartCoroutine(RingFlash(layer, at, Light, d * 0.08f, d * 0.26f, 0.25f, true)); // 칸 하나 크기 남짓 (크면 비눗방울처럼 보임)
            for (int i = 0; i < 4; i++) StartCoroutine(Spark(layer, at, outDir));
            g.Kick(last ? 1.8f : 1.2f);
            if (last) g.Pulse(Light);
        }

        /// <summary>금빛 불티: 칸에서 계기 바깥쪽으로 튀어 나갔다가 떨어지며 사라짐</summary>
        IEnumerator Spark(Transform parent, Vector2 at, Vector2 outDir)
        {
            var img = Glow(parent, at, Random.Range(9f, 14f), Light);
            float a = Random.Range(-55f, 55f) * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
            Vector2 vel = new Vector2(outDir.x * cs - outDir.y * sn, outDir.x * sn + outDir.y * cs) * Random.Range(130f, 240f);
            float life = Random.Range(0.3f, 0.45f);
            Vector2 p = at;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                vel += new Vector2(0, -300f) * Time.unscaledDeltaTime;
                p += vel * Time.unscaledDeltaTime;
                img.rectTransform.anchoredPosition = p;
                img.color = new Color(Light.r, Light.g, Light.b, 1f - t / life);
                yield return null;
            }
            if (img != null) Destroy(img.gameObject);
        }

        /// <summary>금빛 코스트 구슬: 휘어지며 코스트 칸으로 날아가 도착하면 고리가 번쩍</summary>
        IEnumerator Orb(Vector2 from, Vector2 to, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            var halo = Glow(root, from, 58f, Light);
            var core = UIKit.Img("Core", halo.transform, UIKit.Glow, Color.white);
            UIKit.Stretch(core.rectTransform, 19f);
            Vector2 ctrl = (from + to) / 2f + new Vector2(Random.Range(-140f, 140f), 280f);
            const float dur = 0.5f;
            float trail = 0f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = t / dur;
                k = k * k * (3f - 2f * k);
                var p = Vector2.Lerp(Vector2.Lerp(from, ctrl, k), Vector2.Lerp(ctrl, to, k), k);
                halo.rectTransform.anchoredPosition = p;
                float s = 1f + 0.18f * Mathf.Sin(t * 30f);
                halo.rectTransform.localScale = new Vector3(s, s, 1f);
                trail -= Time.unscaledDeltaTime;
                if (trail <= 0f) { trail = 0.025f; StartCoroutine(Fade(Glow(root, p, 26f, Light), 0.25f)); }
                yield return null;
            }
            Destroy(halo.gameObject);
            StartCoroutine(RingFlash(to, Light, 40f, 130f, 0.35f));
        }

        // ───────── 기관 최신화 ─────────
        IEnumerator EngineUpdate(Vector2 at)
        {
            yield return new WaitForSecondsRealtime(StartDelay);
            var glow = Glow(root, at, 320f, Color.clear);
            var ring = Spawn(root, "gear_ring", at, 200f);
            if (ring == null) { Kill(glow); yield break; }
            ring.color = Color.clear;

            const int N = 5;
            var cogs = new Image[N];
            var from = new Vector2[N];
            var to = new Vector2[N];
            var spin = new float[N];
            for (int i = 0; i < N; i++)
            {
                float a = (i * 360f / N + Random.Range(-10f, 10f)) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                from[i] = at + dir * 260f;
                to[i] = at + dir * 92f;
                spin[i] = Random.Range(200f, 360f) * (i % 2 == 0 ? 1f : -1f);
                cogs[i] = Spawn(root, "cog", from[i], 64f);
                if (cogs[i] != null) cogs[i].color = Color.clear;
            }

            const float Total = 1.4f, Snap = 0.45f;
            bool snapped = false, sent = false;
            for (float t = 0; t < Total; t += Time.unscaledDeltaTime)
            {
                float fade = t > 1.05f ? 1f - (t - 1.05f) / 0.35f : 1f;
                float k = UIKit.EaseInCubic(t / Snap);   // 점점 빨라지다 딱 맞물림
                for (int i = 0; i < N; i++)
                {
                    if (cogs[i] == null) continue;
                    cogs[i].rectTransform.anchoredPosition = Vector2.Lerp(from[i], to[i], k);
                    cogs[i].rectTransform.localEulerAngles = new Vector3(0, 0, spin[i] * t);
                    float ca = Mathf.Clamp01(t / 0.1f) * (t > Snap ? Mathf.Clamp01(1f - (t - Snap) / 0.2f) : 1f);
                    cogs[i].color = new Color(1, 1, 1, ca);
                }
                float ra = Mathf.Clamp01((t - 0.3f) / 0.15f) * fade;
                float rs = Mathf.LerpUnclamped(0.7f, 1f, UIKit.EaseOutBack((t - 0.3f) / 0.3f));
                ring.rectTransform.localScale = new Vector3(rs, rs, 1f);
                ring.rectTransform.localEulerAngles = new Vector3(0, 0, -90f * t);
                ring.color = new Color(1, 1, 1, 0.9f * ra);
                glow.color = new Color(Light.r, Light.g, Light.b, (t > Snap ? 0.6f : 0.25f) * fade * (0.8f + 0.2f * Mathf.Sin(t * 20f)));
                if (!snapped && t >= Snap)
                {
                    snapped = true;
                    StartCoroutine(RingFlash(at, Light, 140f, 330f, 0.4f));
                }
                if (!sent && t >= 0.6f)
                {
                    sent = true; // 2026-12-05: 최신 기관 3장을 넣던 카드 → 지속 효과. 덱으로 가는 최신 기관은 OnCardPlayed의 패시브 연출이 보여 줌
                }
                yield return null;
            }
            Kill(glow, ring);
            foreach (var c in cogs) if (c != null) Destroy(c.gameObject);
        }

        IEnumerator CardToDeck(Vector2 from, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            var img = UIKit.Img("EngineCard", root, UIKit.CardBack, Color.white);
            UIKit.Place(img.rectTransform, from, new Vector2(56, 80));
            var halo = Glow(img.transform, Vector2.zero, 120f, new Color(Light.r, Light.g, Light.b, 0.6f));
            UIKit.Stretch(halo.rectTransform, -30f);
            halo.transform.SetAsFirstSibling();
            Vector2 mid = (from + deckPos) / 2f + new Vector2(0, 140f);
            const float dur = 0.5f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = UIKit.EaseOutCubic(t / dur);
                img.rectTransform.anchoredPosition = Vector2.Lerp(Vector2.Lerp(from, mid, k), Vector2.Lerp(mid, deckPos, k), k);
                img.rectTransform.localEulerAngles = new Vector3(0, 0, 360f * k);
                float s = Mathf.Lerp(0.6f, 1.2f, k);
                img.rectTransform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            Destroy(img.gameObject);
            StartCoroutine(RingFlash(deckPos, Light, 60f, 180f, 0.3f));
        }

        // ───────── 오버클럭 증기관 (필살기 · 리더 스킬) ─────────
        IEnumerator Overclock(UnitView v)
        {
            yield return new WaitForSecondsRealtime(StartDelay);
            Vector2 feet = Feet(v), mid = feet + new Vector2(0, Height(v) * 0.5f);
            float k = Touch ? 1.35f : 1f; // 모바일: 캐릭터가 1.35배 (BattleView.TouchUnitK)
            var glow = Glow(root, mid, 440f * k, Color.clear);
            var outer = Spawn(root, "gear_ring", mid, 330f * k);
            var inner = Spawn(root, "gear_ring", mid, 210f * k);
            for (int i = 0; i < 10; i++)
                StartCoroutine(Puff(root, feet + new Vector2(Random.Range(-50f, 50f) * k, 10f),
                    new Vector2(Random.Range(-30f, 30f), Random.Range(300f, 420f) * k), Random.Range(110f, 150f) * k, 0.9f, i % 3 == 0 ? SteamCol : Color.Lerp(i % 3 == 1 ? UltViolet : UltRed, Color.white, 0.35f), i * 0.05f));
            StartCoroutine(RingFlash(mid, UltRed, 160f * k, 520f * k, 0.5f));
            StartCoroutine(RingFlash(mid, UltViolet, 100f * k, 380f * k, 0.45f));

            const float Total = 1.3f;
            for (float t = 0; t < Total; t += Time.unscaledDeltaTime)
            {
                float fade = t > 0.8f ? 1f - (t - 0.8f) / 0.5f : Mathf.Clamp01(t / 0.12f);
                float s = Mathf.Lerp(0.6f, 1.15f, UIKit.EaseOutCubic(t / 0.6f));
                if (outer != null)
                {
                    outer.rectTransform.localScale = new Vector3(s, s, 1f);
                    outer.rectTransform.localEulerAngles = new Vector3(0, 0, 200f * t);
                    outer.color = new Color(UltRed.r, UltRed.g, UltRed.b, 0.85f * fade);
                }
                if (inner != null)
                {
                    inner.rectTransform.localScale = new Vector3(s, s, 1f);
                    inner.rectTransform.localEulerAngles = new Vector3(0, 0, -320f * t);
                    inner.color = new Color(UltViolet.r, UltViolet.g, UltViolet.b, 0.85f * fade);
                }
                var gc = Color.Lerp(UltViolet, UltRed, 0.5f + 0.5f * Mathf.Sin(t * 12f));
                glow.color = new Color(gc.r, gc.g, gc.b, 0.5f * fade);
                yield return null;
            }
            Kill(glow, outer, inner);
        }

        void PulseHand()
        {
            int i = 0;
            foreach (var c in b.Hand)
            {
                var cv = viewOf?.Invoke(c);
                if (cv != null) cv.PulseCost(UltViolet, i++ * 0.035f);
            }
        }

        /// <summary>오버클럭이 걸리는 순간의 HUD 압력계: 테가 빨강으로 번쩍 + 그 안에서 보라 고리가 한 번 더 퍼짐, 바늘이 툭 (필살기 색, 2026-12-09)</summary>
        void GaugeSurge()
        {
            var g = PressureGauge.Current;
            if (g == null) return;
            g.Pulse(UltRed);
            g.Kick(1.6f);
            StartCoroutine(RingFlash(GaugeLayer(g), g.Center, UltViolet, g.Size * 0.62f, g.Size * 1.18f, 0.5f, true));
        }

        // ───────── 최신 기관 (파생 · 소멸) ─────────
        IEnumerator EngineCore(Vector2 at)
        {
            yield return new WaitForSecondsRealtime(StartDelay);
            var glow = Glow(root, at, 200f, Color.clear);
            var cog = Spawn(root, "cog", at, 100f);
            if (cog == null) { Kill(glow); yield break; }

            const float Spin = 0.55f, Total = 0.8f;
            bool scattered = false;
            for (float t = 0; t < Total; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / Spin);
                float s = t < Spin ? Mathf.LerpUnclamped(0.4f, 1f, UIKit.EaseOutBack(t / 0.15f)) : Mathf.Lerp(1f, 1.45f, (t - Spin) / (Total - Spin));
                float a = t < Spin ? Mathf.Clamp01(t / 0.08f) : 1f - (t - Spin) / (Total - Spin);
                cog.rectTransform.localScale = new Vector3(s, s, 1f);
                cog.rectTransform.localEulerAngles = new Vector3(0, 0, -360f * k * k * (3f - 2f * k));
                cog.color = new Color(1, 1, 1, a);
                glow.color = new Color(Light.r, Light.g, Light.b, 0.55f * a);
                if (!scattered && t >= Spin)
                {
                    scattered = true;
                    for (int i = 0; i < 16; i++) StartCoroutine(Dust(at));
                }
                yield return null;
            }
            Kill(glow, cog);
        }

        IEnumerator Dust(Vector2 at)
        {
            var img = Glow(root, at, Random.Range(8f, 16f), Light);
            Vector2 vel = Random.insideUnitCircle.normalized * Random.Range(120f, 280f) + new Vector2(0, 60f);
            float life = Random.Range(0.5f, 0.85f);
            Vector2 p = at;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                vel += new Vector2(0, -260f) * Time.unscaledDeltaTime; // 가루가 천천히 떨어짐
                vel *= 0.97f;
                p += vel * Time.unscaledDeltaTime;
                img.rectTransform.anchoredPosition = p;
                img.color = new Color(Light.r, Light.g, Light.b, 1f - t / life);
                yield return null;
            }
            Destroy(img.gameObject);
        }

        // ───────── 패시브: 증기 저장 탱크 ─────────
        bool RosettaAlive(out UnitView v)
        {
            v = rose?.Invoke();
            return v != null && v.Unit != null && v.Unit.Alive;
        }

        void PassiveRing()
        {
            if (!RosettaAlive(out var v)) return;
            StartCoroutine(FloorRing(Feet(v)));
            TankPuff();
        }

        void TankPuff()
        {
            if (!RosettaAlive(out var v)) return;
            StartCoroutine(Puff(root, Tank(v), new Vector2(Random.Range(-60f, -30f), Random.Range(70f, 110f)), 64f, 0.7f, new Color(SteamCol.r, SteamCol.g, SteamCol.b, 0.6f)));
        }

        /// <summary>자연 회복으로 방금 찬 칸(HUD 압력계)에서 작은 김 + 금빛 반짝. 칸마다 나오므로 작고 조용하게 (로제타가 살아 있을 때만, 탱크의 김과 한 쌍)</summary>
        void CellWisp(int cell)
        {
            var g = PressureGauge.Current;
            if (g == null || !RosettaAlive(out _)) return;
            var layer = GaugeLayer(g);
            Vector2 at = g.CellPos(Mathf.Clamp(cell, 0, GaugeCells - 1));
            Vector2 outDir = (at - g.Center).normalized;
            float d = g.Size;
            // 찬 칸이 황동색이라 금빛만으로는 안 보임 → 흰 심을 얹음
            StartCoroutine(Fade(Glow(layer, at, d * 0.3f, Light), 0.45f));
            StartCoroutine(Fade(Glow(layer, at, d * 0.15f, Color.white), 0.25f));
            StartCoroutine(Puff(layer, at + outDir * d * 0.06f, outDir * 38f + new Vector2(0, 36f), d * 0.22f, 0.6f, new Color(SteamCol.r, SteamCol.g, SteamCol.b, 0.8f)));
        }

        /// <summary>발밑에 납작하게 퍼지는 톱니 고리 (납작한 부모 안에서 돌려서 원근이 유지되게)</summary>
        IEnumerator FloorRing(Vector2 at)
        {
            var spr = Spr("gear_ring");
            if (spr == null) yield break;
            var holder = UIKit.Rect("PassiveRing", root);
            UIKit.Place(holder, at, new Vector2(200, 200));
            var ring = UIKit.Img("Ring", holder, spr, Color.clear);
            UIKit.Stretch(ring.rectTransform);
            const float dur = 0.9f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = t / dur;
                float s = Mathf.Lerp(0.5f, 1.25f, UIKit.EaseOutCubic(k));
                holder.localScale = new Vector3(s, s * 0.32f, 1f);
                ring.rectTransform.localEulerAngles = new Vector3(0, 0, 70f * t);
                ring.color = new Color(1, 1, 1, 0.6f * (k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f));
                yield return null;
            }
            Destroy(holder.gameObject);
        }

        // ───────── 공통 ─────────
        Image Spawn(Transform parent, string name, Vector2 pos, float size)
        {
            var s = Spr(name);
            if (s == null) return null;
            var img = UIKit.Img("Fx_" + name, parent, s, Color.white);
            UIKit.Place(img.rectTransform, pos, new Vector2(size, size));
            img.preserveAspect = true;
            return img;
        }

        static Image Glow(Transform parent, Vector2 pos, float size, Color col)
        {
            var img = UIKit.Img("Glow", parent, UIKit.Glow, col);
            UIKit.Place(img.rectTransform, pos, new Vector2(size, size));
            return img;
        }

        static void Kill(params Image[] imgs)
        {
            foreach (var i in imgs) if (i != null) Destroy(i.gameObject);
        }

        IEnumerator Fade(Image img, float dur)
        {
            var c = img.color;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                img.color = new Color(c.r, c.g, c.b, c.a * (1f - t / dur));
                yield return null;
            }
            if (img != null) Destroy(img.gameObject);
        }

        IEnumerator RingFlash(Vector2 at, Color col, float from, float to, float dur) => RingFlash(root, at, col, from, to, dur, false);

        /// <summary>thin = 가는 고리 (HUD 압력계 위에서는 압력계의 Pulse 고리와 같은 굵기로)</summary>
        IEnumerator RingFlash(Transform parent, Vector2 at, Color col, float from, float to, float dur, bool thin)
        {
            var img = UIKit.Img("RingFlash", parent, thin ? UIKit.RingThin : UIKit.Ring, col);
            UIKit.Place(img.rectTransform, at, new Vector2(from, from));
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = t / dur;
                float s = Mathf.Lerp(from, to, UIKit.EaseOutCubic(k));
                img.rectTransform.sizeDelta = new Vector2(s, s);
                img.color = new Color(col.r, col.g, col.b, 1f - k);
                yield return null;
            }
            Destroy(img.gameObject);
        }

        /// <summary>증기 한 뭉치: 커지면서 떠오르고 사라짐. parent가 카드면 카드를 따라다님 (카드가 사라지면 같이 사라짐)</summary>
        IEnumerator Puff(Transform parent, Vector2 pos, Vector2 vel, float size, float life, Color col, float delay = 0f)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var spr = Spr("steam_" + Random.Range(1, 4));
            if (spr == null || parent == null) yield break;
            var img = UIKit.Img("Steam", parent, spr, Color.clear);
            UIKit.Place(img.rectTransform, pos, new Vector2(size, size));
            float rot0 = Random.Range(0f, 360f), spin = Random.Range(-60f, 60f);
            Vector2 p = pos;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = t / life;
                p += vel * Time.unscaledDeltaTime * (1f - k * 0.7f);
                img.rectTransform.anchoredPosition = p;
                float s = Mathf.Lerp(0.45f, 1.35f, UIKit.EaseOutCubic(k));
                img.rectTransform.localScale = new Vector3(s, s, 1f);
                img.rectTransform.localEulerAngles = new Vector3(0, 0, rot0 + spin * t);
                float a = k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f;
                img.color = new Color(col.r, col.g, col.b, col.a * a);
                yield return null;
            }
            if (img != null) Destroy(img.gameObject);
        }
    }
}
