using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 콜스틴 카드 이펙트 (2026-11-28, Docs/Art/콜스틴_아트.md). 캐릭터 동작 없이 이펙트만. "뽑을 패 → 콜스틴 안테나 → 대상"으로 전류가 흐름.
    /// 그림은 Resources/Characters/Colstin/fx_*.png (원본 Art/Characters/Colstin/export/vfx/, 만드는 스크립트 Art/_tools/make_colstin_vfx.jsx). 그림이 없으면 그 이펙트만 건너뜀.
    ///   신호 교신   콜스틴 머리 위 안테나에서 라임 전파 호 2겹(강화 3겹)이 뽑을 패 쪽으로 퍼지고, 모스 부호 점 · 선이 뽑을 패로 날아가 "핑"
    ///   전파 증폭   보라 전파 호 + 콜스틴 아래에 쌓인 증폭 수만큼 보라 다이얼 고리(5개까지, 넘으면 +N). 노랑 카드가 가져가면 고리가 뽑을 패로 빨려 들어감
    ///   대량 발주   콜스틴에서 뽑을 패까지 전신 띠지가 풀리고, 띠지를 따라 전류가 달려 뽑을 패에서 크게 방전 → 띠지가 뽑을 패로 감겨 들어감
    ///              2026-11-30: 코스트가 할인될수록(1~2 / 3 이상 / 0코스트) 손패에서 불꽃 · 번개가 늘고, 낼 때 방전 · 안테나 번개 · 금빛 대방전이 단계별로 붙음
    ///   우회 통신 (필살기 · 리더 스킬)  코스트 표시의 빛이 콜스틴 옆 축전기로 빨려 들어가고, 뽑을 패에서 콜스틴까지 회로 선이 그려짐 →
    ///              색 효과가 크게 터진 뒤 축전기가 코스트 표시로 되쏨 + 큰 전파 고리
    ///   패시브 ①   드로우마다 안테나에서 무작위 적에게 가는 라임 번개 (0.1초에 한 줄기까지, 밀린 만큼 굵게)
    ///   패시브 ②   색 효과: 콜스틴 머리 위에 그 색의 진공관만 나타나 켜지며 방전 (마지막 발동 1초 뒤 사라짐). 코스트를 냈으면 코스트 표시에서 불꽃이 진공관으로
    ///              빨강 = 적에게 굵은 번개 · 파랑 = 아군을 잇는 번개 + 몸 앞에 서는 전자기 장벽 · 초록 = 아군에게 번개 + 심전도 파형 · 노랑 = 코스트 표시로 금빛 불꽃 · 보라 = 적에게 번개 + 노이즈 고리
    /// 모든 이펙트는 2초 안에 끝남. 시간은 컷인 · 다른 연출처럼 unscaled.
    /// 방전 피해 · 색 효과(피해 · 보호막 · 회복)는 번개가 대상에게 닿는 순간, 파랑 보호막은 아군마다 장벽이 서는 순간에 보임 (ImpactGate, 2026-11-28)
    /// </summary>
    public class ColstinFx : MonoBehaviour
    {
        const string Who = CardLibrary.Cols;
        const float StartDelay = 0.08f;   // 컷인이 빠지기 시작할 때쯤 보이게
        const float ZapGap = 0.1f;        // 패시브 번개는 이 간격에 한 줄기까지
        const int AmpSlots = 5;           // 증폭 고리를 그리는 칸 수 (더 많으면 옆에 +N)
        const int MaxCircuitFx = 12;      // 한 프레임에 색 효과가 이보다 많으면 나머지는 진공관만 깜빡 (무한 순환 대비)
        static readonly Vector2 TubeSize = new Vector2(48f, 96f);

        static readonly Color Lime = UIKit.Hex(0xA6D93A);       // 테마색 (캐릭터 색)
        static readonly Color LimeLight = UIKit.Hex(0xD8FF7A);  // 밝은 테마색 (번개 · 전파)
        static readonly Color AmpCol = UIKit.Hex(0xB48CFF);     // 전파 증폭 (보라 카드)
        static readonly Color Paper = UIKit.Hex(0xEFE6D8);      // 전신 띠지

        Battle b;
        /// <summary>BattleView가 만든 직후에 넣어 줌</summary>
        public ImpactGate Gate;
        /// <summary>손패 카드 → 화면 카드 (대량 발주 할인 단계 효과, 2026-11-30). BattleView가 넣어 줌</summary>
        public System.Func<CardInstance, CardView> CardOf;
        System.Func<UnitView> colstin;
        System.Func<Unit, UnitView> viewOf;
        Vector2 deckPos, costPos;
        RectTransform root;

        // 방금 낸 콜스틴 카드: 같은 프레임의 드로우 · 색 효과는 카드 연출이 뽑을 패에 닿은 뒤에 보이게 늦춤
        int castFrame = -1;
        float castDelay;
        bool castBypass;
        int circuitFrame = -1, circuitIndex;

        struct Zap { public Vector2 At; public float Due; public ImpactGate.Hit Hit; }
        readonly List<Zap> zaps = new List<Zap>();
        float lastZap = -10f;

        // 머리 위 안테나 (쓸 때만 나타남)
        RectTransform antenna;
        Image antennaImg, tipGlow;
        float antennaUse = -10f, antennaAlpha, tipFlash;
        Vector2 lastAnchor = new Vector2(330f, 830f);

        class Tube
        {
            public CardColor Color;
            public RectTransform Rt;
            public Image Base, Glass;
            public float Born, LastUse, Pulse, Fade = 1f;
            public Vector2 Target;
            public bool Dying;
        }
        readonly List<Tube> tubes = new List<Tube>();

        // 전파 증폭 고리
        readonly List<Image> ampRings = new List<Image>();
        Text ampMore;
        int lastAmp;

        public static ColstinFx Create(RectTransform layer, Battle battle, System.Func<UnitView> colstin,
            System.Func<Unit, UnitView> viewOf, Vector2 deckPos, Vector2 costPos)
        {
            var root = UIKit.Rect("ColstinFx", layer);
            UIKit.Stretch(root);
            var fx = root.gameObject.AddComponent<ColstinFx>();
            fx.root = root;
            fx.b = battle;
            fx.colstin = colstin;
            fx.viewOf = viewOf;
            fx.deckPos = deckPos;
            fx.costPos = costPos;
            fx.lastAmp = battle.AmpDraw;
            battle.DischargeZapped += fx.OnZap;
            battle.CircuitTriggered += fx.OnCircuit;
            battle.TubeAdded += fx.OnTubeAdded;
            return fx;
        }

        /// <summary>콜스틴 이펙트 그림이 들어와 있는지 (없으면 BattleView가 예전 색 반짝이를 씀)</summary>
        public static bool HasArt => Spr("bolt_1") != null;

        static Sprite Spr(string name) => CharacterArt.Fx(Who, name);

        // ───────── 위치 (SD 발바닥 기준, MarienFx와 같음) ─────────
        static Vector2 Feet(UnitView v) => v.HomePos + new Vector2(0, -v.BodySize * 0.5f + 2f);
        static float Height(UnitView v) => v.HasArt ? v.BodySize * 1.75f : v.BodySize;
        static Vector2 Chest(UnitView v) => Feet(v) + new Vector2(0, Height(v) * 0.5f);
        static Vector2 Above(UnitView v) => v.HomePos + new Vector2(0, -v.BodySize * 0.5f + v.ArtTop + 125f);
        /// <summary>그려진 몸의 가운데 높이 (SD 그림이 있으면 발끝 ~ 머리 장식 끝의 가운데, 토큰이면 토큰 가운데)</summary>
        static Vector2 ArtMid(UnitView v) => v.HomePos + new Vector2(0, -v.BodySize * 0.5f + v.ArtTop * 0.5f);
        /// <summary>파랑 장벽이 서는 자리: 몸 앞 (오른쪽, 적 쪽), 그림 가운데 높이</summary>
        static Vector2 BarrierPos(UnitView v) => ArtMid(v) + new Vector2(v.BodySize * 0.55f, 0f);

        Vector2 Anchor()
        {
            var v = colstin?.Invoke();
            if (v != null) lastAnchor = Above(v);
            return lastAnchor;
        }
        Vector2 AntennaPos() => Anchor() + new Vector2(0, -25f);
        Vector2 Tip() => AntennaPos() + new Vector2(0, 36f);         // 안테나 그림(높이 120)의 구슬
        Vector2 TubeRow() => Anchor() + new Vector2(0, 92f);
        Vector2 DeckTop() => deckPos + new Vector2(0, 95f);           // 뽑을 패 더미 윗변 (더미 그림이 HUD라 그 아래는 가려짐)
        Vector2 ColstinChest()
        {
            var v = colstin?.Invoke();
            return v != null ? Chest(v) : Anchor() + new Vector2(0, -160f);
        }

        float Now => Time.unscaledTime;
        float BaseDelay() => castFrame == Time.frameCount ? castDelay : 0f;

        List<UnitView> AllyViews() => b.AliveAllies().Select(a => viewOf?.Invoke(a)).Where(v => v != null).ToList();

        // ───────── BattleView가 부름 ─────────
        /// <summary>카드를 냈거나 리더 스킬을 씀 (리더 스킬은 리더 카드로). 카드 효과(드로우)보다 먼저 불림</summary>
        public void OnCardPlayed(CardDef def)
        {
            if (def == null || def.Owner != Who || !HasArt || !GameSettings.FxCards) return; // 설정 [카드 이펙트: 끔]이면 카드 이펙트 없음 (2026-12-01)
            bool epi = b.IsEpiphany(def);
            bool amped = def.Color == CardColor.Yellow && b.AmpDraw > 0; // 이 카드가 전파 증폭을 가져감 (아직 걸리기 전)
            castFrame = Time.frameCount;
            castBypass = false;
            switch (def.Id)
            {
                case "k_signal": castDelay = 0.4f; StartCoroutine(Signal(epi, amped)); break;
                case "k_amp": castDelay = 0.3f; StartCoroutine(AmpCast(epi)); break;
                case "k_order": castDelay = 0.66f; StartCoroutine(Order(epi, amped, playedOrderTier)); playedOrderTier = 0; break;
                case "k_bypass": castDelay = 0.52f; castBypass = true; StartCoroutine(Bypass(amped)); break;
                default: castDelay = 0f; break;
            }
        }

        void Update()
        {
            if (b == null) return;
            UpdateZaps();
            UpdateAntenna();
            UpdateTubes();
            UpdateAmp();
            UpdateOrderCards();
        }

        // ───────── 대량 발주: 코스트가 떨어질수록 단계별 특수 효과 (2026-11-30 사용자 요청) ─────────
        // 할인 = 카드에 적힌 코스트 - 지금 코스트. 1단계(1~2 할인) · 2단계(3 이상) · 3단계(0코스트가 됨)
        //   손패: 1단계 = 원화 칸에 라임 불꽃이 튐 / 2단계 = + 원화를 가로지르는 작은 번개 / 3단계 = 번개 · 불꽃이 잦아지고 금빛 섞임 + 코스트 원이 깜빡
        //   낼 때: 단계마다 방전 줄기 · 고리가 늘고, 2단계부터 안테나에서 뽑을 패로 번개, 3단계는 뽑을 패에서 금빛 대방전 + 큰 이중 고리
        static readonly Color OrderGold = UIKit.Hex(0xFFE066);
        readonly Dictionary<CardInstance, int> orderTier = new Dictionary<CardInstance, int>();
        readonly Dictionary<CardView, float> orderNextSpark = new Dictionary<CardView, float>();
        readonly Dictionary<CardView, float> orderNextBolt = new Dictionary<CardView, float>();
        readonly Dictionary<CardView, int> orderShownTier = new Dictionary<CardView, int>();
        int playedOrderTier;

        static int OrderTierOf(int baseCost, int eff)
        {
            int drop = baseCost - eff;
            if (drop <= 0) return 0;
            if (baseCost > 0 && eff <= 0) return 3;
            return drop >= 3 ? 2 : 1;
        }

        /// <summary>BattleView가 카드를 낸 직후 부름 (OnCardPlayed보다 먼저). 낼 때의 코스트는 이미 원래대로 돌아가 있어서 직전 프레임에 본 할인 단계를 씀</summary>
        public void OnInstancePlayed(CardInstance c)
        {
            if (c == null || c.Def.Id != "k_order") return;
            playedOrderTier = orderTier.TryGetValue(c, out int t) ? t : 0;
            orderTier.Remove(c);
        }

        void UpdateOrderCards()
        {
            float now = Time.unscaledTime;
            foreach (var c in b.Hand)
            {
                if (c.Def.Id != "k_order") continue;
                int tier = OrderTierOf(b.BaseCost(c.Def), b.EffectiveCost(c));
                orderTier[c] = tier;
                var v = CardOf?.Invoke(c);
                if (v == null) continue;
                orderShownTier.TryGetValue(v, out int shown);
                if (tier > shown && v.State == CardView.Mode.Hand) v.PulseCost(tier >= 3 ? OrderGold : LimeLight); // 단계가 오르는 순간 코스트 원이 톡
                orderShownTier[v] = tier;
                if (tier == 0 || !GameSettings.FxAmbient || (v.State != CardView.Mode.Hand && v.State != CardView.Mode.Dragging)) continue; // 장식 입자: 설정 [카드 이펙트: 전체]일 때만
                bool big = v.State == CardView.Mode.Dragging || v.TargetScale > 1.05f;
                if (!orderNextSpark.TryGetValue(v, out float ns)) ns = now;
                if (now >= ns)
                {
                    ns = now + (tier >= 3 ? Random.Range(0.06f, 0.12f) : tier == 2 ? Random.Range(0.12f, 0.2f) : Random.Range(0.25f, 0.4f)) * (big ? 0.75f : 1f);
                    StartCoroutine(CardSpark(v, tier >= 3 && Random.value < 0.45f ? OrderGold : Color.Lerp(LimeLight, Color.white, Random.value * 0.3f)));
                }
                orderNextSpark[v] = ns;
                if (tier >= 2)
                {
                    if (!orderNextBolt.TryGetValue(v, out float nb)) nb = now + Random.Range(0.1f, 0.4f);
                    if (now >= nb)
                    {
                        nb = now + (tier >= 3 ? Random.Range(0.3f, 0.55f) : Random.Range(0.6f, 1.1f));
                        var layer = v.ArcLayer();
                        var sz = layer.rect.size;
                        var a = new Vector2(-6f, Random.Range(0.2f, 0.9f) * sz.y);
                        var e = new Vector2(sz.x + 6f, Mathf.Clamp(a.y + Random.Range(-0.3f, 0.3f) * sz.y, 6f, sz.y - 6f));
                        if (Random.value < 0.5f) { var tmp = a; a = e; e = tmp; }
                        StartCoroutine(Bolt(a, e, tier >= 3 && Random.value < 0.5f ? OrderGold : LimeLight, tier >= 3 ? 20f : 15f, 0.16f, 0f, layer));
                    }
                    orderNextBolt[v] = nb;
                }
            }
            if (orderTier.Count > 4) foreach (var k in orderTier.Keys.Where(k => k.Zone != Zone.Hand).ToList()) orderTier.Remove(k);
            if (orderShownTier.Count > 4)
                foreach (var k in orderShownTier.Keys.Where(k => k == null).ToList()) { orderShownTier.Remove(k); orderNextSpark.Remove(k); orderNextBolt.Remove(k); }
        }

        /// <summary>대량 발주 원화 칸 안에서 불꽃 하나가 번쩍 튐 (원화 칸 자식이라 카드 밖으로 안 나감)</summary>
        IEnumerator CardSpark(CardView v, Color col)
        {
            if (v == null) yield break;
            var layer = v.ArcLayer();
            var spr = Spr("spark");
            if (spr == null) yield break;
            var sz = layer.rect.size;
            var img = UIKit.Img("OrderSpark", layer, spr, Color.clear);
            img.raycastTarget = false;
            img.preserveAspect = true;
            float size = Random.Range(26f, 44f);
            UIKit.Place(img.rectTransform, new Vector2(Random.Range(12f, sz.x - 12f), Random.Range(10f, sz.y - 10f)), new Vector2(size, size));
            float rot = Random.Range(0f, 360f);
            const float dur = 0.22f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null || v == null) yield break;
                float k = t / dur;
                float s = k < 0.3f ? Mathf.Lerp(0.3f, 1.1f, k / 0.3f) : Mathf.Lerp(1.1f, 0.6f, (k - 0.3f) / 0.7f);
                img.rectTransform.localScale = new Vector3(s, s, 1f);
                img.rectTransform.localEulerAngles = new Vector3(0, 0, rot + (k < 0.5f ? 0f : 25f));
                img.color = new Color(col.r, col.g, col.b, k < 0.3f ? 1f : 1f - (k - 0.3f) / 0.7f);
                yield return null;
            }
            Kill(img);
        }

        // ───────── 패시브 ①: 드로우마다 관통 피해 (단계별 1 ~ 25) ─────────
        void OnZap(Unit e)
        {
            if (e == null || !HasArt || !GameSettings.FxCards) return; // 끔: 번개 없이 관통 피해가 바로 보임 (타격 묶음을 받지 않음)
            var v = viewOf?.Invoke(e);
            if (v == null) return;
            if (zaps.Count > 120) { zaps[0].Hit?.ReleaseAll(); zaps.RemoveAt(0); }
            zaps.Add(new Zap { At = Chest(v), Due = Now + BaseDelay(), Hit = Gate?.Claim() });
        }

        void UpdateZaps()
        {
            if (zaps.Count == 0 || Now - lastZap < ZapGap) return;
            int n = 0;
            var spots = new List<Vector2>(); // 맞은 적마다 한 줄기 (신호 교신 15단계 광역 송출은 모든 적), 한 번에 4줄기까지
            for (int i = zaps.Count - 1; i >= 0; i--)
            {
                if (zaps[i].Due > Now) continue;
                if (spots.Count < 4 && !spots.Contains(zaps[i].At)) spots.Add(zaps[i].At); // 나중에 맞은 적부터
                n++;
                zaps[i].Hit?.ReleaseAll(); // 번개가 나가는 순간 관통 피해가 보임 (한 줄기로 합쳐진 것도 함께)
                zaps.RemoveAt(i);
            }
            if (n == 0) return;
            lastZap = Now;
            int extra = Mathf.Min(n - 1, 4);
            ShowAntenna();
            foreach (var at in spots)
            {
                StartCoroutine(Bolt(Tip(), at, LimeLight, 34f + 9f * extra, 0.15f));
                StartCoroutine(SparkPop(at, 70f + 14f * extra, 0.25f, LimeLight));
            }
        }

        // ───────── 패시브 ②: 색 효과 ─────────
        void OnCircuit(CardInstance c, bool paid, Unit target)
        {
            if (c == null || !HasArt || !GameSettings.FxCards) return;
            if (circuitFrame != Time.frameCount) { circuitFrame = Time.frameCount; circuitIndex = 0; }
            else circuitIndex++;
            float delay = BaseDelay() + Mathf.Min(circuitIndex * 0.06f, 0.6f);
            bool lite = circuitIndex >= 2 || GameSettings.FxLite; // 설정 [간단히]: 늘 가벼운 버전
            bool big = castFrame == Time.frameCount && castBypass;
            bool skip = circuitIndex >= MaxCircuitFx;
            UnitView tv = target != null ? viewOf?.Invoke(target) : null;
            Vector2? tp = tv != null ? Chest(tv) : (Vector2?)null;
            StartCoroutine(CircuitFx(c.Def.Color, paid, tp, tv, delay, lite, big, skip, Gate?.Claim()));
        }

        static Color Tint(CardColor c) => Color.Lerp(UIKit.CardColorOf(c), Color.white, 0.3f);

        int addFrame = -1, addIndex;

        /// <summary>
        /// 방전 회로 (2026-12-05 개편): 콜스틴이 자기 카드로 뽑은 카드의 색 진공관이 덱에 들어감.
        /// 코스트를 썼으면 코스트 표시에서 불꽃이 그 색 진공관으로, 이어서 진공관에서 뽑을 패로 빛이 날아감. 색 효과(OnCircuit)는 그 진공관이 뽑힐 때
        /// </summary>
        void OnTubeAdded(CardInstance drawn, CardDef tubeDef, bool paid)
        {
            if (tubeDef == null || !HasArt || !GameSettings.FxCards) return;
            if (addFrame != Time.frameCount) { addFrame = Time.frameCount; addIndex = 0; }
            else addIndex++;
            if (addIndex >= MaxCircuitFx) return;
            StartCoroutine(TubeAddFx(tubeDef.Color, paid && !GameSettings.FxLite && addIndex < 2, BaseDelay() + Mathf.Min(addIndex * 0.06f, 0.6f)));
        }

        IEnumerator TubeAddFx(CardColor color, bool costOrb, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            ShowAntenna();
            var tube = TubeFor(color);
            if (tube != null) tube.LastUse = Now;
            Vector2 at = tube != null ? tube.Target : Tip();
            if (costOrb) yield return Orb(costPos, at, LimeLight, 0f, 0.16f, 20f, 80f);
            if (tube != null) { tube.Pulse = 1f; tube.LastUse = Now; }
            yield return Orb(at + new Vector2(0, 14f), DeckTop(), Tint(color), 0f, 0.24f, 24f, 110f);
        }

        IEnumerator CircuitFx(CardColor color, bool paid, Vector2? targetPos, UnitView tv, float delay, bool lite, bool big, bool skip, ImpactGate.Hit hit)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            ShowAntenna();
            var tube = TubeFor(color);
            if (tube != null) tube.LastUse = Now;
            if (skip) { if (tube != null) tube.Pulse = 1f; hit?.ReleaseAll(); yield break; }
            if (paid && !lite)
            {
                // 코스트 1을 냄: 코스트 표시에서 불꽃이 진공관으로
                Vector2 dest = tube != null ? tube.Target : Tip();
                yield return Orb(costPos, dest, LimeLight, 0f, 0.16f, 20f, 80f);
            }
            if (tube != null) { tube.Pulse = 1f; tube.LastUse = Now; }
            Vector2 from = (tube != null ? tube.Target : Tip()) + new Vector2(0, 14f);
            Color col = Tint(color);
            float thick = (big ? 1.3f : 1f) * (paid ? 1.15f : 1f);
            switch (color)
            {
                case CardColor.Red:
                    if (targetPos == null) break;
                    StartCoroutine(Bolt(from, targetPos.Value, col, 62f * thick, 0.22f));
                    StartCoroutine(SparkPop(targetPos.Value, 130f * thick, 0.3f, col));
                    if (!lite) StartCoroutine(RingFlash(targetPos.Value, col, 50f, 220f * thick, 0.35f));
                    break;
                case CardColor.Blue:
                {
                    var allies = AllyViews().OrderBy(v => v.HomePos.x).ToList();
                    Vector2 prev = from;
                    for (int i = 0; i < allies.Count; i++)
                    {
                        var p = BarrierPos(allies[i]);
                        StartCoroutine(Bolt(prev, p, col, 40f * thick, 0.18f, i * 0.05f));
                        StartCoroutine(Barrier(allies[i], col, 0.7f, i * 0.05f + 0.03f, lite));
                        StartCoroutine(ImpactGate.ReleaseAfter(hit, allies[i].Unit, i * 0.05f + 0.03f)); // 장벽이 서는 순간 보호막
                        prev = p;
                    }
                    StartCoroutine(ImpactGate.ReleaseAllAfter(hit, allies.Count * 0.05f + 0.03f));
                    hit = null;
                    break;
                }
                case CardColor.Green:
                    if (targetPos == null) break;
                    StartCoroutine(Bolt(from, targetPos.Value, col, 40f * thick, 0.18f));
                    if (tv != null) StartCoroutine(Ecg(tv, col, 0.05f, lite));
                    break;
                case CardColor.Yellow:
                {
                    int n = lite ? 2 : 4;
                    for (int i = 0; i < n; i++)
                        StartCoroutine(Orb(from, costPos, UIKit.Hex(0xFFD86B), i * 0.04f, 0.3f, 18f, 140f));
                    StartCoroutine(Arrive(costPos, UIKit.Hex(0xFFD86B), 0.3f + (n - 1) * 0.04f, lite));
                    break;
                }
                default: // 보라
                    if (targetPos == null) break;
                    StartCoroutine(Bolt(from, targetPos.Value, col, 44f * thick, 0.2f));
                    float size = tv != null ? Mathf.Max(120f, tv.BodySize * 1.6f) : 160f;
                    StartCoroutine(Noise(targetPos.Value, size, col, 0.65f, 0.04f));
                    break;
            }
            hit?.ReleaseAll(); // 빨강 · 초록 · 보라: 번개가 대상에게 닿는 순간
        }

        IEnumerator Arrive(Vector2 at, Color col, float delay, bool lite)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            StartCoroutine(SparkPop(at, lite ? 80f : 120f, 0.3f, col));
            if (!lite) StartCoroutine(RingFlash(at, col, 40f, 190f, 0.3f));
        }

        // ───────── 진공관 (색 효과마다 그 색만 나타남) ─────────
        Tube TubeFor(CardColor color)
        {
            var t = tubes.FirstOrDefault(x => x.Color == color && !x.Dying);
            if (t != null) return t;
            var bs = Spr("tube_base");
            var gs = Spr("tube_glow");
            if (bs == null || gs == null) return null;
            t = new Tube { Color = color, Born = Now, LastUse = Now };
            t.Rt = UIKit.Rect("Tube", root);
            UIKit.Place(t.Rt, TubeRow(), TubeSize);
            t.Base = UIKit.Img("Base", t.Rt, bs, Color.clear);
            UIKit.Stretch(t.Base.rectTransform);
            t.Base.preserveAspect = true;
            t.Glass = UIKit.Img("Glass", t.Rt, gs, Color.clear);
            UIKit.Stretch(t.Glass.rectTransform);
            t.Glass.preserveAspect = true;
            var halo = UIKit.Img("Halo", t.Rt, UIKit.Glow, Color.clear); // 켜질 때 유리 뒤로 번지는 빛
            UIKit.Place(halo.rectTransform, new Vector2(TubeSize.x * 0.5f, TubeSize.y * 0.6f), new Vector2(110f, 130f));
            halo.transform.SetAsFirstSibling();
            tubes.Add(t);
            LayoutTubes();
            t.Rt.anchoredPosition = t.Target;
            return t;
        }

        void LayoutTubes()
        {
            var live = tubes.Where(x => !x.Dying).ToList();
            var row = TubeRow();
            for (int i = 0; i < live.Count; i++)
                live[i].Target = row + new Vector2((i - (live.Count - 1) / 2f) * 54f, 0f);
        }

        void UpdateTubes()
        {
            if (tubes.Count == 0) return;
            float dt = Time.unscaledDeltaTime;
            bool relayout = false;
            foreach (var t in tubes)
                if (!t.Dying && Now - t.LastUse > 1.0f) { t.Dying = true; relayout = true; }
            if (relayout || tubes.Any(x => !x.Dying)) LayoutTubes();
            for (int i = tubes.Count - 1; i >= 0; i--)
            {
                var t = tubes[i];
                if (t.Rt == null) { tubes.RemoveAt(i); continue; }
                if (t.Dying)
                {
                    t.Fade -= dt / 0.2f;
                    if (t.Fade <= 0f) { Destroy(t.Rt.gameObject); tubes.RemoveAt(i); continue; }
                }
                else t.Rt.anchoredPosition = Vector2.Lerp(t.Rt.anchoredPosition, t.Target, 1f - Mathf.Exp(-dt * 16f));
                t.Pulse = Mathf.Max(0f, t.Pulse - dt * 3.5f);
                float appear = Mathf.Clamp01((Now - t.Born) / 0.18f);
                float s = Mathf.LerpUnclamped(0.3f, 1f, UIKit.EaseOutBack(appear)) * (1f + 0.15f * t.Pulse);
                if (t.Dying) s *= Mathf.Lerp(0.6f, 1f, t.Fade);
                t.Rt.localScale = new Vector3(s, s, 1f);
                float a = Mathf.Clamp01(appear * 3f) * Mathf.Clamp01(t.Fade);
                var col = Tint(t.Color);
                t.Base.color = new Color(1, 1, 1, a);
                t.Glass.color = new Color(col.r, col.g, col.b, a * (0.45f + 0.55f * t.Pulse));
                var halo = t.Rt.GetChild(0).GetComponent<Image>();
                halo.color = new Color(col.r, col.g, col.b, a * 0.75f * t.Pulse);
            }
        }

        // ───────── 안테나 ─────────
        void ShowAntenna()
        {
            antennaUse = Now;
            tipFlash = 1f;
            if (antenna != null) return;
            var spr = Spr("antenna");
            if (spr == null) return;
            antenna = UIKit.Rect("Antenna", root);
            UIKit.Place(antenna, AntennaPos(), new Vector2(80f, 120f));
            antennaImg = UIKit.Img("Img", antenna, spr, Color.clear);
            UIKit.Stretch(antennaImg.rectTransform);
            antennaImg.preserveAspect = true;
            tipGlow = UIKit.Img("Tip", antenna, UIKit.Glow, Color.clear);
            UIKit.Place(tipGlow.rectTransform, new Vector2(40f, 60f + 36f), new Vector2(70f, 70f));
            antennaAlpha = 0f;
        }

        void UpdateAntenna()
        {
            if (antenna == null) return;
            float dt = Time.unscaledDeltaTime;
            bool on = Now - antennaUse < 0.9f;
            antennaAlpha = Mathf.MoveTowards(antennaAlpha, on ? 1f : 0f, dt * (on ? 8f : 4f));
            tipFlash = Mathf.Max(0f, tipFlash - dt * 4f);
            antenna.anchoredPosition = AntennaPos() + new Vector2(0, 6f * (1f - antennaAlpha));
            antennaImg.color = new Color(1, 1, 1, antennaAlpha);
            float g = antennaAlpha * (0.3f + 0.7f * tipFlash);
            tipGlow.color = new Color(LimeLight.r, LimeLight.g, LimeLight.b, g);
            float s = 1f + 0.5f * tipFlash;
            tipGlow.rectTransform.localScale = new Vector3(s, s, 1f);
        }

        // ───────── 신호 교신 ─────────
        IEnumerator Signal(bool epi, bool amped)
        {
            yield return new WaitForSecondsRealtime(StartDelay);
            ShowAntenna();
            Vector2 tip = Tip(), to = DeckTop();
            float ang = Mathf.Atan2(to.y - tip.y, to.x - tip.x) * Mathf.Rad2Deg;
            Color col = amped ? AmpCol : LimeLight;
            int arcs = epi ? 3 : 2;
            for (int i = 0; i < arcs; i++)
                StartCoroutine(Arc(tip, ang, col, i * 0.07f, (amped ? 560f : 460f) + 60f * i, 0.4f));
            int rows = epi ? 2 : 1;
            Vector2 dir = (to - tip).normalized, side = new Vector2(-dir.y, dir.x);
            for (int r = 0; r < rows; r++)
            {
                Vector2 off = side * ((r - (rows - 1) / 2f) * 18f);
                for (int k = 0; k < 6; k++)
                    StartCoroutine(Morse(tip + off, to + off * 0.4f, k % 3 == 1, 0.1f + k * 0.035f + r * 0.02f, col));
            }
            yield return new WaitForSecondsRealtime(0.1f + 5 * 0.035f + 0.22f);
            StartCoroutine(RingFlash(to, col, 40f, amped ? 240f : 190f, 0.3f));
        }

        /// <summary>모스 부호 점(또는 선) 하나가 안테나에서 뽑을 패로</summary>
        IEnumerator Morse(Vector2 from, Vector2 to, bool dash, float delay, Color col)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var img = Glow(root, from, 26f, Color.clear);
            var d = to - from;
            img.rectTransform.sizeDelta = dash ? new Vector2(64f, 22f) : new Vector2(26f, 26f);
            img.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            const float dur = 0.22f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = t / dur;
                img.rectTransform.anchoredPosition = Vector2.Lerp(from, to, k * k * (3f - 2f * k));
                img.color = new Color(col.r, col.g, col.b, Mathf.Clamp01(t / 0.04f));
                yield return null;
            }
            Kill(img);
        }

        // ───────── 전파 증폭 ─────────
        IEnumerator AmpCast(bool epi)
        {
            yield return new WaitForSecondsRealtime(StartDelay);
            ShowAntenna();
            Vector2 tip = Tip();
            int arcs = epi ? 3 : 2;
            // 사방으로 퍼지는 보라 전파 (호 4방향)
            for (int i = 0; i < arcs; i++)
                for (int k = 0; k < 4; k++)
                    StartCoroutine(Arc(tip, k * 90f + 45f, AmpCol, i * 0.08f, 220f + 40f * i, 0.4f));
            StartCoroutine(RingFlash(tip, AmpCol, 30f, 200f, 0.35f));
        }

        void UpdateAmp()
        {
            int a = b.AmpDraw;
            var v = colstin?.Invoke();
            bool want = a > 0 && v != null && HasArt;
            if (a != lastAmp || (ampRings.Count > 0) != want)
            {
                if (a < lastAmp && ampRings.Count > 0)
                {
                    // 노랑 카드가 증폭을 가져감: 고리가 뽑을 패로 빨려 들어감
                    for (int i = 0; i < ampRings.Count; i++)
                        if (ampRings[i] != null) StartCoroutine(RingToDeck(ampRings[i].rectTransform.anchoredPosition, i * 0.05f));
                }
                BuildAmp(want ? a : 0, v, a > lastAmp);
                lastAmp = a;
            }
            foreach (var r in ampRings)
                if (r != null) r.rectTransform.localEulerAngles += new Vector3(0, 0, 50f * Time.unscaledDeltaTime);
        }

        /// <summary>콜스틴 상태 글자 아래에 쌓인 증폭 수만큼 보라 다이얼 고리. 바뀔 때마다 다시 만듦</summary>
        void BuildAmp(int count, UnitView v, bool grew)
        {
            int had = ampRings.Count;
            foreach (var r in ampRings) if (r != null) Destroy(r.gameObject);
            ampRings.Clear();
            if (ampMore != null) { Destroy(ampMore.gameObject); ampMore = null; }
            var spr = Spr("amp_ring");
            if (count <= 0 || v == null || spr == null) return;
            int n = Mathf.Min(count, AmpSlots);
            const float Step = 42f;
            Vector2 at = v.GaugeAnchor;
            for (int i = 0; i < n; i++)
            {
                var img = Spawn("amp_ring", at + new Vector2((i - (n - 1) / 2f) * Step, 0), new Vector2(40f, 40f));
                img.color = AmpCol;
                ampRings.Add(img);
                if (grew && i >= had) StartCoroutine(RingIn(img, (i - had) * 0.05f + 0.15f));
            }
            if (count > AmpSlots)
            {
                ampMore = UIKit.Label("AmpMore", root, $"+{count - AmpSlots}", UIKit.FontSize(16, UIKit.TypeStyle.Caption2), AmpCol, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Place(ampMore.rectTransform, at + new Vector2((n - 1) / 2f * Step + 26f, 0), new Vector2(60f, 22f), new Vector2(0f, 0.5f));
                UIKit.AddOutline(ampMore, new Color(0, 0, 0, 0.9f), 1f);
                ampMore.raycastTarget = false;
            }
        }

        IEnumerator RingIn(Image img, float delay)
        {
            if (img == null) yield break;
            img.color = Color.clear;
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            for (float t = 0; t < 0.25f; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = t / 0.25f;
                float s = Mathf.LerpUnclamped(1.8f, 1f, UIKit.EaseOutCubic(k));
                img.rectTransform.localScale = new Vector3(s, s, 1f);
                img.color = new Color(AmpCol.r, AmpCol.g, AmpCol.b, k);
                yield return null;
            }
            if (img != null) { img.rectTransform.localScale = Vector3.one; img.color = AmpCol; }
        }

        IEnumerator RingToDeck(Vector2 from, float delay)
        {
            var img = Spawn("amp_ring", from, new Vector2(40f, 40f));
            if (img == null) yield break;
            img.color = AmpCol;
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            Vector2 to = DeckTop(), mid = (from + to) / 2f + new Vector2(Random.Range(-40f, 40f), 120f);
            const float dur = 0.35f;
            float trail = 0f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = UIKit.EaseInCubic(t / dur) * 0.6f + UIKit.EaseOutCubic(t / dur) * 0.4f;
                var p = Vector2.Lerp(Vector2.Lerp(from, mid, k), Vector2.Lerp(mid, to, k), k);
                img.rectTransform.anchoredPosition = p;
                img.rectTransform.localEulerAngles = new Vector3(0, 0, 720f * k);
                float s = Mathf.Lerp(1.2f, 0.6f, k);
                img.rectTransform.localScale = new Vector3(s, s, 1f);
                trail -= Time.unscaledDeltaTime;
                if (trail <= 0f) { trail = 0.03f; StartCoroutine(Fade(Glow(root, p, 20f, new Color(AmpCol.r, AmpCol.g, AmpCol.b, 0.8f)), 0.22f)); }
                yield return null;
            }
            Kill(img);
            StartCoroutine(RingFlash(to, AmpCol, 40f, 170f, 0.3f));
        }

        // ───────── 대량 발주 ─────────
        IEnumerator Order(bool epi, bool amped, int tier)
        {
            // 할인 단계 (2026-11-30): 2단계부터 띠지가 풀리는 동안 안테나에서 뽑을 패로 번개가 내리꽂힘
            if (tier >= 2)
                for (int i = 0; i < (tier >= 3 ? 4 : 2); i++)
                    StartCoroutine(Bolt(Tip(), DeckTop() + new Vector2(Random.Range(-30f, 30f), Random.Range(-10f, 20f)), tier >= 3 && i % 2 == 0 ? OrderGold : LimeLight, tier >= 3 ? 30f : 22f, 0.18f, StartDelay + 0.12f + i * 0.1f));
            yield return new WaitForSecondsRealtime(StartDelay);
            ShowAntenna();
            var spr = Spr("tape");
            if (spr == null) yield break;
            Vector2 from = ColstinChest(), to = DeckTop(), d = to - from;
            float len = d.magnitude, ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            Color run = amped ? AmpCol : LimeLight;

            var holder = UIKit.Rect("Tape", root);
            UIKit.Place(holder, from, new Vector2(len, 46f), new Vector2(0f, 0.5f));
            holder.localEulerAngles = new Vector3(0, 0, ang);
            var paper = UIKit.Img("Paper", holder, spr, Color.white);
            UIKit.Stretch(paper.rectTransform);
            paper.type = Image.Type.Filled;
            paper.fillMethod = Image.FillMethod.Horizontal;
            paper.fillOrigin = (int)Image.OriginHorizontal.Left;
            paper.fillAmount = 0f;
            var lit = UIKit.Img("Lit", holder, spr, Color.clear); // 전류가 지나간 자리 (띠지를 테마색으로 한 번 더)
            UIKit.Stretch(lit.rectTransform);
            lit.type = Image.Type.Filled;
            lit.fillMethod = Image.FillMethod.Horizontal;
            lit.fillOrigin = (int)Image.OriginHorizontal.Left;
            lit.fillAmount = 0f;
            var head = Glow(root, from, 46f, new Color(Paper.r, Paper.g, Paper.b, 0.9f)); // 풀리는 두루마리 끝

            // 1. 띠지가 풀림 (0.3초)
            const float Unroll = 0.3f;
            for (float t = 0; t < Unroll; t += Time.unscaledDeltaTime)
            {
                float k = UIKit.EaseOutCubic(t / Unroll);
                paper.fillAmount = k;
                head.rectTransform.anchoredPosition = from + d * k;
                holder.localEulerAngles = new Vector3(0, 0, ang + Mathf.Sin(t * 40f) * 1.5f * (1f - k));
                yield return null;
            }
            paper.fillAmount = 1f;
            holder.localEulerAngles = new Vector3(0, 0, ang);
            Kill(head);

            // 2. 띠지를 따라 전류가 달림 (0.25초)
            var sparkImg = Spawn("spark", from, new Vector2(90f, 90f));
            const float Run = 0.25f;
            float trail = 0f;
            for (float t = 0; t < Run; t += Time.unscaledDeltaTime)
            {
                float k = UIKit.EaseInCubic(t / Run) * 0.5f + (t / Run) * 0.5f;
                var p = from + d * k;
                lit.fillAmount = k;
                lit.color = new Color(run.r, run.g, run.b, 0.6f);
                if (sparkImg != null)
                {
                    sparkImg.rectTransform.anchoredPosition = p;
                    sparkImg.rectTransform.localEulerAngles = new Vector3(0, 0, t * 900f);
                    sparkImg.color = run;
                }
                trail -= Time.unscaledDeltaTime;
                if (trail <= 0f) { trail = 0.025f; StartCoroutine(Fade(Glow(root, p, 30f, new Color(run.r, run.g, run.b, 0.85f)), 0.25f)); }
                yield return null;
            }
            Kill(sparkImg);

            // 3. 뽑을 패에서 크게 방전
            StartCoroutine(RingFlash(to, run, 60f, epi ? 380f : 320f, 0.4f));
            StartCoroutine(SparkPop(to, epi ? 190f : 160f, 0.35f, run));
            int rays = epi ? 8 : 6;
            for (int i = 0; i < rays; i++)
            {
                float a = (i * 360f / rays + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                var end = to + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(80f, 130f);
                StartCoroutine(Bolt(to, end, run, 26f, 0.16f, i * 0.01f));
            }
            // 할인 단계 (2026-11-30): 단계마다 방전 줄기 +4 · 더 큰 고리, 3단계(0코스트)는 금빛 대방전 + 이중 고리 + 사방으로 튀는 불꽃
            if (tier >= 1)
            {
                int extra = 4 * tier;
                for (int i = 0; i < extra; i++)
                {
                    float a = (i * 360f / extra + 360f / extra * 0.5f + Random.Range(-10f, 10f)) * Mathf.Deg2Rad;
                    var end = to + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(130f, 170f + 50f * tier);
                    StartCoroutine(Bolt(to, end, tier >= 3 && i % 2 == 0 ? OrderGold : run, 22f + 4f * tier, 0.2f, 0.04f + i * 0.012f));
                }
                StartCoroutine(RingFlash(to, run, 80f, 380f + 120f * tier, 0.5f, 0.8f));
            }
            if (tier >= 3)
            {
                StartCoroutine(RingFlash(to, OrderGold, 120f, 760f, 0.6f));
                StartCoroutine(SparkPop(to, 300f, 0.5f, OrderGold));
                var flash = Glow(root, to, 520f, new Color(OrderGold.r, OrderGold.g, OrderGold.b, 0.65f));
                StartCoroutine(Fade(flash, 0.4f));
                for (int i = 0; i < 10; i++)
                {
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    StartCoroutine(Orb(to, to + new Vector2(Mathf.Cos(a), Mathf.Abs(Mathf.Sin(a)) + 0.2f) * Random.Range(180f, 320f),
                        i % 2 == 0 ? OrderGold : LimeLight, i * 0.02f, 0.35f, 18f, Random.Range(40f, 120f)));
                }
            }

            // 4. 띠지가 뽑을 패 쪽으로 감겨 들어감 (0.35초)
            paper.fillOrigin = lit.fillOrigin = (int)Image.OriginHorizontal.Right;
            const float Pull = 0.35f;
            for (float t = 0; t < Pull; t += Time.unscaledDeltaTime)
            {
                float k = t / Pull;
                float f = 1f - UIKit.EaseInCubic(k);
                paper.fillAmount = lit.fillAmount = f;
                paper.color = new Color(1, 1, 1, 1f - k * 0.5f);
                lit.color = new Color(run.r, run.g, run.b, 0.6f * (1f - k));
                yield return null;
            }
            Destroy(holder.gameObject);
        }

        // ───────── 우회 통신 (필살기 · 리더 스킬) ─────────
        IEnumerator Bypass(bool amped)
        {
            yield return new WaitForSecondsRealtime(StartDelay);
            ShowAntenna();
            Vector2 capPos = Anchor() + new Vector2(-115f, -60f);
            var cap = Spawn("capacitor", capPos, new Vector2(92f, 138f));
            var capGlow = Spawn("capacitor_glow", capPos, new Vector2(92f, 138f));
            if (cap == null) { Kill(capGlow); yield break; }
            cap.color = Color.clear;
            if (capGlow != null) capGlow.color = Color.clear;
            var capHalo = Glow(root, capPos, 150f, Color.clear);
            capHalo.transform.SetSiblingIndex(cap.transform.GetSiblingIndex());

            // 1. 코스트 표시의 빛이 축전기로 빨려 들어감 (코스트가 0이 됨)
            for (int i = 0; i < 6; i++)
                StartCoroutine(Orb(costPos + new Vector2(Random.Range(-30f, 30f), Random.Range(-6f, 10f)), capPos, LimeLight, i * 0.04f, 0.28f, 22f, 160f));
            StartCoroutine(RingFlash(costPos, Lime, 160f, 40f, 0.3f));
            // 2. 뽑을 패에서 콜스틴까지 회로 선
            StartCoroutine(Trace(DeckTop(), ColstinChest(), amped ? AmpCol : Lime, 0.18f, 0.3f, 1.25f));

            const float Total = 1.55f, Fire = 1.12f;
            bool fired = false;
            for (float t = 0; t < Total; t += Time.unscaledDeltaTime)
            {
                antennaUse = Now; // 끝날 때까지 안테나를 띄워 둠
                float inA = Mathf.Clamp01(t / 0.12f), outA = t > Total - 0.25f ? (Total - t) / 0.25f : 1f;
                float charge = t < 0.34f ? t / 0.34f : t < Fire ? 0.8f + 0.2f * Mathf.Sin(t * 30f) : Mathf.Max(0f, 1f - (t - Fire) / 0.12f);
                float s = 1f + 0.08f * charge + (t < Fire ? 0f : 0.2f * Mathf.Max(0f, 1f - (t - Fire) / 0.15f));
                cap.color = new Color(1, 1, 1, inA * outA);
                cap.rectTransform.localScale = new Vector3(s, s, 1f);
                cap.rectTransform.anchoredPosition = capPos + (t < Fire ? new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * 2f * charge : Vector2.zero);
                if (capGlow != null)
                {
                    capGlow.color = new Color(LimeLight.r, LimeLight.g, LimeLight.b, inA * outA * charge);
                    capGlow.rectTransform.localScale = cap.rectTransform.localScale;
                    capGlow.rectTransform.anchoredPosition = cap.rectTransform.anchoredPosition;
                }
                capHalo.color = new Color(Lime.r, Lime.g, Lime.b, 0.55f * charge * outA);
                if (!fired && t >= Fire)
                {
                    // 3. 축전기가 코스트 표시로 되쏨 (코스트가 원래 값으로) + 큰 전파 고리
                    fired = true;
                    tipFlash = 1f;
                    StartCoroutine(Bolt(capPos + new Vector2(0, 40f), costPos, LimeLight, 80f, 0.32f));
                    StartCoroutine(RingFlash(costPos, LimeLight, 60f, 280f, 0.4f));
                    StartCoroutine(SparkPop(costPos, 170f, 0.35f, LimeLight));
                    StartCoroutine(RingFlash(ColstinChest(), Lime, 120f, 760f, 0.6f, 0.6f));
                }
                yield return null;
            }
            Kill(cap, capGlow, capHalo);
        }

        /// <summary>회로 선: from에서 위로 올라가 꺾여 to 쪽으로 (ㄱ자 두 번), 마디마다 점. 그려지는 데 draw초, hold초 뒤 사라짐</summary>
        IEnumerator Trace(Vector2 from, Vector2 to, Color col, float delay, float draw, float hold)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            float midY = Mathf.Min(to.y - 70f, from.y + (to.y - from.y) * 0.75f);
            var pts = new[] { from, new Vector2(from.x, midY), new Vector2(to.x, midY), new Vector2(to.x, to.y - 30f) };
            var segs = new List<(Image line, Image glow, float len)>();
            float total = 0f;
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                var d = pts[i + 1] - pts[i];
                float len = d.magnitude;
                float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                var g = UIKit.Img("TraceGlow", root, UIKit.Glow, Color.clear);
                UIKit.Place(g.rectTransform, pts[i], new Vector2(0f, 26f), new Vector2(0f, 0.5f));
                g.rectTransform.localEulerAngles = new Vector3(0, 0, ang);
                var l = UIKit.Img("Trace", root, null, Color.clear);
                UIKit.Place(l.rectTransform, pts[i], new Vector2(0f, 5f), new Vector2(0f, 0.5f));
                l.rectTransform.localEulerAngles = new Vector3(0, 0, ang);
                segs.Add((l, g, len));
                total += len;
            }
            var nodes = new List<Image>();
            for (int i = 0; i < pts.Length; i++)
            {
                var n = UIKit.Img("Node", root, UIKit.Circle, Color.clear);
                UIKit.Place(n.rectTransform, pts[i], new Vector2(14f, 14f));
                nodes.Add(n);
            }
            Image pulse = Glow(root, from, 34f, Color.clear);
            float life = draw + hold;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                float fade = t > life - 0.25f ? (life - t) / 0.25f : 1f;
                float drawn = total * UIKit.EaseOutCubic(t / draw), acc = 0f;
                for (int i = 0; i < segs.Count; i++)
                {
                    float w = Mathf.Clamp(drawn - acc, 0f, segs[i].len);
                    segs[i].line.rectTransform.sizeDelta = new Vector2(w, 5f);
                    segs[i].glow.rectTransform.sizeDelta = new Vector2(w, 26f);
                    segs[i].line.color = new Color(col.r, col.g, col.b, fade);
                    segs[i].glow.color = new Color(col.r, col.g, col.b, 0.35f * fade);
                    nodes[i].color = drawn >= acc ? new Color(LimeLight.r, LimeLight.g, LimeLight.b, fade) : Color.clear;
                    acc += segs[i].len;
                }
                nodes[nodes.Count - 1].color = drawn >= total - 0.5f ? new Color(LimeLight.r, LimeLight.g, LimeLight.b, fade) : Color.clear;
                // 다 그려진 뒤 빛 점이 선을 따라 콜스틴 쪽으로 계속 흐름
                if (t > draw)
                {
                    float u = ((t - draw) / 0.35f) % 1f * total, a2 = 0f;
                    for (int i = 0; i < segs.Count; i++)
                    {
                        if (u <= a2 + segs[i].len) { pulse.rectTransform.anchoredPosition = Vector2.Lerp(pts[i], pts[i + 1], (u - a2) / segs[i].len); break; }
                        a2 += segs[i].len;
                    }
                    pulse.color = new Color(LimeLight.r, LimeLight.g, LimeLight.b, 0.9f * fade);
                }
                yield return null;
            }
            foreach (var s in segs) Kill(s.line, s.glow);
            Kill(nodes.ToArray());
            Kill(pulse);
        }

        // ───────── 색 효과 연출 조각 ─────────
        /// <summary>
        /// 아군 몸 앞(적 쪽)에 세로로 서는 전자기 장벽 (파랑, 2026-11-28: 발밑 반구 돔 대신). 높이는 그려진 몸 높이에 맞추고,
        /// 그림이 있는 캐릭터는 그림 가운데 높이에 옴. 몸 쪽에서 앞으로 펼쳐지며 지지직 깜빡이다 사라짐
        /// </summary>
        IEnumerator Barrier(UnitView v, Color col, float dur, float delay, bool lite)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            if (v == null) yield break;
            var spr = Spr("barrier");
            if (spr == null) yield break;
            float h = Mathf.Max(130f, v.ArtTop * 1.1f), w = h * 0.5f;
            Vector2 at = BarrierPos(v);
            var img = UIKit.Img("Fx_barrier", root, spr, Color.clear);
            // 그림(256×512)에서 렌즈 가운데가 x 183 → 그 점을 기준점으로 펼침
            UIKit.Place(img.rectTransform, at, new Vector2(w, h), new Vector2(183f / 256f, 0.5f));
            img.raycastTarget = false;
            if (!lite) StartCoroutine(SparkPop(at, 70f, 0.25f, col));
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = t / dur;
                float sx = Mathf.LerpUnclamped(0.15f, 1f, UIKit.EaseOutBack(Mathf.Clamp01(t / 0.18f)));
                float sy = Mathf.Lerp(0.85f, 1f, UIKit.EaseOutCubic(Mathf.Clamp01(t / 0.18f)));
                img.rectTransform.localScale = new Vector3(sx, sy, 1f);
                img.rectTransform.anchoredPosition = at + new Vector2(-14f * (1f - Mathf.Clamp01(t / 0.18f)), 0f);
                float a = k < 0.1f ? k / 0.1f : k < 0.55f ? 1f : 1f - (k - 0.55f) / 0.45f;
                a *= 0.85f + 0.15f * Mathf.Sin(t * 45f);
                img.color = new Color(col.r, col.g, col.b, (lite ? 0.65f : 0.95f) * a);
                yield return null;
            }
            Kill(img);
        }

        /// <summary>아군 몸 위로 심전도 파형이 왼쪽부터 그려지고 솟는 곳에서 반짝 (초록)</summary>
        IEnumerator Ecg(UnitView v, Color col, float delay, bool lite)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var spr = Spr("ecg");
            if (spr == null || v == null) yield break;
            float w = Mathf.Max(170f, Height(v) * 1.5f), h = w / 4f;
            Vector2 at = Chest(v) + new Vector2(0, Height(v) * 0.1f);
            var img = UIKit.Img("Ecg", root, spr, Color.clear);
            UIKit.Place(img.rectTransform, at, new Vector2(w, h));
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 0f;
            const float Draw = 0.35f, Hold = 0.3f;
            bool beeped = false;
            for (float t = 0; t < Draw + Hold; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / Draw);
                img.fillAmount = k;
                img.color = new Color(col.r, col.g, col.b, t > Draw ? 1f - (t - Draw) / Hold : 1f);
                if (!beeped && k >= 0.47f)
                {
                    beeped = true; // 솟은 꼭대기 (그림의 482, 26 / 1024 × 256)
                    var peak = at + new Vector2(w * (482f / 1024f - 0.5f), h * (0.5f - 26f / 256f));
                    StartCoroutine(SparkPop(peak, lite ? 60f : 90f, 0.3f, Color.white));
                    if (!lite) StartCoroutine(RingFlash(peak, col, 20f, 120f, 0.3f));
                }
                yield return null;
            }
            Kill(img);
        }

        /// <summary>적 위에 지지직거리는 노이즈 고리 (보라)</summary>
        IEnumerator Noise(Vector2 at, float size, Color col, float dur, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var img = Spawn("noise_ring", at, new Vector2(size, size));
            if (img == null) yield break;
            float jump = 0f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = t / dur;
                jump -= Time.unscaledDeltaTime;
                if (jump <= 0f)
                {
                    jump = 0.05f;
                    img.rectTransform.anchoredPosition = at + new Vector2(Random.Range(-5f, 5f), Random.Range(-3f, 3f));
                    img.rectTransform.localEulerAngles = new Vector3(0, 0, Random.Range(0f, 360f));
                }
                float s = Mathf.Lerp(0.8f, 1.1f, UIKit.EaseOutCubic(k));
                img.rectTransform.localScale = new Vector3(s, s * Random.Range(0.92f, 1.0f), 1f);
                float a = (k < 0.1f ? k / 0.1f : 1f - (k - 0.1f) / 0.9f) * Random.Range(0.6f, 1f);
                img.color = new Color(col.r, col.g, col.b, a);
                yield return null;
            }
            Kill(img);
        }

        // ───────── 공통 ─────────
        /// <summary>a에서 c까지 번개 한 줄기 (색 입힌 번개 + 옅은 흰 번개를 겹쳐 흰 심 + 색 빛). 0.045초마다 모양이 바뀌며 깜빡임</summary>
        IEnumerator Bolt(Vector2 a, Vector2 c, Color col, float thick, float life, float delay = 0f, Transform parent = null)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var spr = Spr("bolt_" + Random.Range(1, 4));
            if (spr == null) yield break;
            var d = c - a;
            float len = d.magnitude;
            if (len < 4f) yield break;
            var holder = UIKit.Rect("Bolt", parent != null ? parent : root);
            UIKit.Place(holder, a, new Vector2(len, thick), new Vector2(0f, 0.5f));
            holder.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            var outer = UIKit.Img("Outer", holder, spr, col);
            UIKit.Stretch(outer.rectTransform);
            var core = UIKit.Img("Core", holder, spr, Color.white);
            UIKit.Stretch(core.rectTransform);
            float flick = 0.045f, flip = 1f;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                if (holder == null) yield break;
                float k = t / life;
                flick -= Time.unscaledDeltaTime;
                if (flick <= 0f)
                {
                    flick = 0.045f;
                    var s = Spr("bolt_" + Random.Range(1, 4));
                    outer.sprite = core.sprite = s;
                    flip = Random.value < 0.5f ? -1f : 1f;
                }
                holder.localScale = new Vector3(Mathf.Clamp01(t / 0.05f), flip, 1f); // 시작점에서 대상 쪽으로 뻗음
                float al = k < 0.5f ? 1f : 1f - (k - 0.5f) / 0.5f;
                outer.color = new Color(col.r, col.g, col.b, al);
                core.color = new Color(1, 1, 1, 0.5f * al);
                yield return null;
            }
            if (holder != null) Destroy(holder.gameObject);
        }

        /// <summary>안테나 쪽에서 방향 ang(도)으로 퍼지는 전파 호 하나</summary>
        IEnumerator Arc(Vector2 at, float ang, Color col, float delay, float maxSize, float dur)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var img = Spawn("wave_arc", at, new Vector2(60f, 60f));
            if (img == null) yield break;
            img.rectTransform.localEulerAngles = new Vector3(0, 0, ang);
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = t / dur;
                float s = Mathf.Lerp(60f, maxSize, UIKit.EaseOutCubic(k));
                img.rectTransform.sizeDelta = new Vector2(s, s);
                img.color = new Color(col.r, col.g, col.b, k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f);
                yield return null;
            }
            Kill(img);
        }

        /// <summary>빛 구슬이 휘어 날아감 (뒤에 꼬리). lift = 휘는 높이</summary>
        IEnumerator Orb(Vector2 from, Vector2 to, Color col, float delay, float dur, float size, float lift)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var img = Glow(root, from, size, col);
            Vector2 mid = (from + to) / 2f + new Vector2(Random.Range(-30f, 30f), lift);
            float trail = 0f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = UIKit.EaseInCubic(t / dur) * 0.5f + (t / dur) * 0.5f;
                var p = Vector2.Lerp(Vector2.Lerp(from, mid, k), Vector2.Lerp(mid, to, k), k);
                img.rectTransform.anchoredPosition = p;
                trail -= Time.unscaledDeltaTime;
                if (trail <= 0f) { trail = 0.02f; StartCoroutine(Fade(Glow(root, p, size * 0.8f, new Color(col.r, col.g, col.b, 0.7f)), 0.2f)); }
                yield return null;
            }
            Kill(img);
        }

        /// <summary>스파크 그림이 번쩍 커졌다 줄며 사라짐</summary>
        IEnumerator SparkPop(Vector2 at, float size, float dur, Color col)
        {
            var img = Spawn("spark", at, new Vector2(size, size));
            if (img == null) yield break;
            float rot = Random.Range(0f, 360f);
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = t / dur;
                float s = k < 0.25f ? Mathf.Lerp(0.3f, 1.1f, k / 0.25f) : Mathf.Lerp(1.1f, 0.5f, (k - 0.25f) / 0.75f);
                img.rectTransform.localScale = new Vector3(s, s, 1f);
                img.rectTransform.localEulerAngles = new Vector3(0, 0, rot + (k < 0.5f ? 0f : 30f)); // 반쯤에서 한 번 툭 돌아 지지직
                img.color = new Color(col.r, col.g, col.b, k < 0.25f ? 1f : 1f - (k - 0.25f) / 0.75f);
                yield return null;
            }
            Kill(img);
        }

        Image Spawn(string name, Vector2 pos, Vector2 size)
        {
            var s = Spr(name);
            if (s == null) return null;
            var img = UIKit.Img("Fx_" + name, root, s, Color.white);
            UIKit.Place(img.rectTransform, pos, size);
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        static Image Glow(Transform parent, Vector2 pos, float size, Color col)
        {
            var img = UIKit.Img("Glow", parent, UIKit.Glow, col);
            UIKit.Place(img.rectTransform, pos, new Vector2(size, size));
            img.raycastTarget = false;
            return img;
        }

        static void Kill(params Image[] imgs)
        {
            foreach (var i in imgs) if (i != null) Destroy(i.gameObject);
        }

        IEnumerator Fade(Image img, float dur)
        {
            if (img == null) yield break;
            var c = img.color;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                img.color = new Color(c.r, c.g, c.b, c.a * (1f - t / dur));
                yield return null;
            }
            Kill(img);
        }

        IEnumerator RingFlash(Vector2 at, Color col, float from, float to, float dur, float alpha = 1f)
        {
            var img = UIKit.Img("RingFlash", root, UIKit.Ring, col);
            img.raycastTarget = false;
            UIKit.Place(img.rectTransform, at, new Vector2(from, from));
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = t / dur;
                float s = Mathf.Lerp(from, to, UIKit.EaseOutCubic(k));
                img.rectTransform.sizeDelta = new Vector2(s, s);
                img.color = new Color(col.r, col.g, col.b, alpha * (1f - k));
                yield return null;
            }
            Kill(img);
        }
    }
}
