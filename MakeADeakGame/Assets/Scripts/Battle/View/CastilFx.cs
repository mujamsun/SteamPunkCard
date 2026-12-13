using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 카스틸 카드 이펙트 (2026-11-28, Docs/Art/카스틸_아트.md). 캐릭터 동작 없이 이펙트만.
    /// 2026-11-29: 카스틸을 증기 · 전기 장비 없는 일반 사수로 정하면서 전기 · 증기 연출을 총 연출로 바꿈.
    /// 그림은 Resources/Characters/Castil/fx_*.png (원본 Art/Characters/Castil/export/vfx/, 만드는 스크립트 Art/_tools/make_castil_vfx.py). 그림이 없으면 그 이펙트만 건너뜀.
    ///   장전 사격   총구 섬광 + 탄피 + 화약 연기 + 붉은 탄 궤적이 대상을 뚫고 지나감. 감전된 적이면 노란 불꽃(감전 약점), 포신 예열 중이면 주황 불꽃 꼬리
    ///   화약 증량   화약 가루가 카스틸 쪽으로 모여들고 보라 고리가 좁혀지며 달아오름 → 굵은 탄 한 발이 떨어져 "철컥" 장전
    ///   약점 저격   체력이 가장 적은 적에게 가는 조준선 + 조준경이 "찰칵" 잡힘 → 가늘고 빠른 탄이 꿰뚫음
    ///   전탄 발사 (필살기 · 리더 스킬)  탄약 응집 칸이 총구로 빨려 들어가며 장전 → 3~6발 연사, 쏠 때마다 모든 적에게 산탄 궤적 → 마지막 발에 적마다 착탄 폭발.
    ///              쏘기 직전 탄약 응집 0 / 1~9 / 10~19 / 20 이상으로 4단계 (연사 횟수 · 크기)
    ///   계속 보임   카스틸 아래 탄약 응집 게이지 (10칸, 넘으면 +N, 5칸째 문턱 눈금) + 화약 증량 탄두 (+75%)
    ///   패시브 포신 예열 ([탄약 응집] 5 이상)  켜질 때 발밑에 탄환 고리 문양, 켜져 있는 동안 토큰 테두리 · 피해 카드 · 리더 버튼이 같은 박자로 붉게 맥동 + 불씨,
    ///              꺼질 때 총구에서 화약 연기. 탄약 응집이 많을수록 맥동이 빨라짐
    ///   강화 카드   CardView가 하얀 테두리, 여기서 카드 원화 위로 붉은 불티가 피어오르고 가끔 탄 궤적이 가로지름
    ///   필살기 카드 (2026-11-30)  처음부터 강화 카드와 같은 하얀 테두리 (CardView), 쏠 때 강화 기운 (EpiAura)
    /// 모든 카드 이펙트는 2초 안에 끝남. 시간은 컷인 · 다른 연출처럼 unscaled.
    /// 피해 숫자 · 체력바 · 맞는 동작은 탄이 적에게 닿는 순간, 전탄 발사는 마지막 발이 적마다 닿는 순간에 보임 (ImpactGate, 2026-11-28)
    /// </summary>
    public class CastilFx : MonoBehaviour
    {
        const string Who = CardLibrary.Cast;
        const float StartDelay = 0.08f;   // 컷인이 빠지기 시작할 때쯤 보이게
        const int GaugeSlots = 10;        // 게이지에 그리는 칸 수 (더 많으면 옆에 +N)
        const int Threshold = 5;          // 포신 예열이 켜지는 탄약 응집 (CardLibrary 포신 예열과 같음)
        const float CellStep = 15f;
        static readonly Vector2 CellSize = new Vector2(18f, 27f);

        static readonly Color Red = UIKit.Hex(0xD8454A);        // 테마색 (캐릭터 색)
        static readonly Color RedLight = UIKit.Hex(0xFF6A5C);   // 밝은 테마색 (섬광 · 궤적)
        static readonly Color RedDark = UIKit.Hex(0x7A1E24);    // 탄약 응집 1~4칸
        static readonly Color Heat = UIKit.Hex(0xFF8A4A);       // 달아오름 (포신 예열 · 전탄 발사)
        static readonly Color WhiteHot = UIKit.Hex(0xFFE2B0);   // 백열 (탄약 응집 20 이상 · 전탄 발사 중심)
        static readonly Color Brass = UIKit.Hex(0xC8963E);      // 탄환 고리 문양
        static readonly Color GunSmoke = new Color(0.80f, 0.77f, 0.74f); // 화약 연기 (2026-11-29: 증기 흰색 → 연기 회색)
        static readonly Color ShockCol = UIKit.Hex(0xF5E14B);   // 감전 상태 (적이 감전 → 관통 약점일 때만, UIKit 감전 상태 색과 같음)
        static readonly Color Powder = UIKit.Hex(0xCDBBD9);     // 화약 가루 (2026-11-29 확인: 어두운 색은 전투 배경에 묻혀서 밝은 회보라로)
        static readonly Color Violet = UIKit.Hex(0xB48CFF);     // 화약 증량 (보라 카드)
        static readonly Color Smoke = new Color(0.16f, 0.13f, 0.13f);

        Battle b;
        /// <summary>BattleView가 만든 직후에 넣어 줌</summary>
        public ImpactGate Gate;
        /// <summary>리더 스킬 버튼 (원형). 포신 예열 중에 버튼 안에 불티 · 탄 궤적을 그림 (2026-11-29). BattleView가 넣어 줌</summary>
        public System.Func<RectTransform> LeaderButton;
        RectTransform leaderHeatLayer;
        float leaderEmberAt, leaderSweepAt;
        System.Func<UnitView> castil;
        System.Func<Unit, UnitView> viewOf;
        System.Func<CardInstance, CardView> cardOf;
        RectTransform root, stage;
        Vector2 deckPos, leaderPos, stageHome;

        // 탄약 응집 게이지 (카드 이펙트가 닿을 때쯤 칸이 켜지게 화면에 보이는 값은 조금 늦게 따라감)
        int shownOc;
        float shownBoost;
        float holdUntil;
        RectTransform gauge;
        readonly List<Image> cells = new List<Image>();
        Image gaugeBg, mark, warhead;
        Text more, boostText;

        // 포신 예열
        bool heated;
        float phase, emberTimer;
        Image halo, haloGlow, leaderRing, leaderEpiRing;
        Image bodyGlow; // SD 그림일 때 몸 윤곽을 따라 퍼지는 붉은 빛 (sd_*_glow를 SD 그림 바로 뒤에, 2026-11-29)
        readonly Dictionary<CardView, float> cardEmber = new Dictionary<CardView, float>();

        // 화면 흔들림
        float shakeAmp, shakeUntil, shakeDur;

        // 강화 카드 탄 궤적 (한 번에 2장까지)
        int activeCardArcs;

        public static CastilFx Create(RectTransform layer, Battle battle, System.Func<UnitView> castil,
            System.Func<Unit, UnitView> viewOf, System.Func<CardInstance, CardView> cardOf,
            RectTransform stage, Vector2 deckPos, Vector2 leaderPos)
        {
            var root = UIKit.Rect("CastilFx", layer);
            UIKit.Stretch(root);
            var fx = root.gameObject.AddComponent<CastilFx>();
            fx.root = root;
            fx.b = battle;
            fx.castil = castil;
            fx.viewOf = viewOf;
            fx.cardOf = cardOf;
            fx.stage = stage;
            fx.stageHome = stage != null ? stage.anchoredPosition : Vector2.zero;
            fx.deckPos = deckPos;
            fx.leaderPos = leaderPos;
            fx.shownOc = battle.Overcharge;
            fx.shownBoost = battle.CannonBoost;
            fx.heated = fx.shownOc >= Threshold;
            return fx;
        }

        static Sprite Spr(string name) => CharacterArt.Fx(Who, name);
        public static bool HasArt => Spr("tracer") != null;

        // ───────── 위치 (토큰 / SD 발바닥 기준, MarienFx와 같음) ─────────
        static Vector2 Feet(UnitView v) => v.HomePos + new Vector2(0, -v.BodySize * 0.5f + 2f);
        static float Height(UnitView v) => v.HasArt ? v.BodySize * 1.75f : v.BodySize;
        static Vector2 Chest(UnitView v) => Feet(v) + new Vector2(0, Height(v) * 0.5f);
        /// <summary>총구: 카스틸 몸 오른쪽(적 쪽)</summary>
        /// 2026-11-29: SD 그림이 생겨서 실제 총구 자리로 맞춤 — 서서 든 대기(00)와 무릎 꿇고 겨눈 공격(06)의 총구가 둘 다 발에서 오른쪽 약 0.74, 위로 약 1.12 (몸 크기 기준)
        static Vector2 Muzzle(UnitView v) => v.HasArt ? Feet(v) + new Vector2(v.BodySize * 0.74f, v.BodySize * 1.12f) : Chest(v) + new Vector2(v.BodySize * 0.5f + 16f, 0f);

        bool CastilAlive(out UnitView v)
        {
            v = castil?.Invoke();
            return v != null && v.Unit != null && v.Unit.Alive;
        }

        UnitView ViewOf(Unit u) => u != null ? viewOf?.Invoke(u) : null;

        // ───────── BattleView가 부름 ─────────
        /// <summary>
        /// 카드를 냈거나 리더 스킬을 씀 (리더 스킬은 리더 카드로). 카드 효과보다 먼저 불리므로
        /// 탄약 응집 · 화약 증량 · 대상은 쏘기 직전 값 그대로 읽힘
        /// </summary>
        public void OnCardPlayed(CardDef def)
        {
            if (def == null || def.Owner != Who) return;
            var v = castil?.Invoke();
            if (v == null) return;
            if (!GameSettings.FxCards)
            {
                // 설정 [카드 이펙트: 끔] (2026-12-01): 이펙트 없이 SD 동작만. 타격 묶음을 받지 않으니 피해는 카드가 가운데에서 터지는 순간 보임
                v.Pose(def.IsLeaderCard ? "cast_skill" : def.DamageType != DamageType.None ? "cast_attack" : "cast_skill", def.IsLeaderCard ? 1.0f : 0.6f, def.IsLeaderCard);
                return;
            }
            bool epi = b.IsEpiphany(def);
            bool hot = b.Overcharge >= Threshold; // 이번 공격에 포신 예열 +35%가 붙음
            // SD 동작 (2026-11-29): BattleView 대신 여기서 이펙트 박자에 맞춰 정함. 쏘는 카드는 공격(견착) 동작을
            // 탄이 닿고 반동이 가라앉을 때까지, 화약 증량은 탄이 "철컥" 들어갈 때까지 유지한 뒤 자세를 품
            switch (def.Id)
            {
                case "c_load":
                {
                    var t = b.CurrentTarget();
                    Hold(0.32f);
                    v.Pose("cast_attack", LoadPoseTime);
                    if (epi) StartCoroutine(EpiAura(v, LoadPoseTime + 0.2f));
                    StartCoroutine(LoadShot(v, ViewOf(t), Shocked(t), epi, hot, Gate?.Claim()));
                    break;
                }
                case "c_compress":
                    Hold(0.7f);
                    v.Pose("cast_skill", CompressPoseTime);
                    if (epi) StartCoroutine(EpiAura(v, CompressPoseTime + 0.2f));
                    StartCoroutine(Compress(v, epi));
                    break;
                case "c_shock":
                {
                    var t = b.LowestHpEnemy();
                    Hold(0.45f);
                    v.Pose("cast_attack", WeakSpotPoseTime);
                    if (epi) StartCoroutine(EpiAura(v, WeakSpotPoseTime + 0.2f));
                    StartCoroutine(WeakSpotShot(v, ViewOf(t), Shocked(t), epi, hot, Gate?.Claim()));
                    break;
                }
                case "c_cannon":
                {
                    int oc = b.Overcharge;
                    // 2026-11-30 사용자 요청: 필살기는 처음부터 강화된 카드처럼 — 손패에서는 흰 테두리(CardView), 쏠 때는 강화 기운이 장전 ~ 연사 내내 일렁임
                    StartCoroutine(EpiAura(v, BurstChargeTime + (3 + BurstTier(oc)) * BurstShotGap + BurstSettleTime + 0.2f));
                    var targets = b.AliveEnemies().Select(e => (view: ViewOf(e), shocked: Shocked(e))).Where(x => x.view != null).ToList();
                    StartCoroutine(Cannon(v, oc, b.CannonBoost, targets, Gate?.Claim()));
                    break;
                }
                default:
                    v.Pose(def.IsLeaderCard ? "cast_skill" : def.DamageType != DamageType.None ? "cast_attack" : "cast_skill", def.IsLeaderCard ? 1.0f : 0.6f, def.IsLeaderCard);
                    break;
            }
        }

        // SD 동작 시간 (카드를 낸 순간부터, 2026-11-29). 이펙트 시간표와 같이 고칠 것
        const float LoadPoseTime = 0.55f;      // 장전 사격: 0.08초에 발사 → 탄 0.17초 → 반동이 가라앉을 때
        const float WeakSpotPoseTime = 0.8f;   // 약점 저격: 조준 0.3초 + 찰칵 0.06초 + 탄 0.09초 → 조준경이 조였다 사라질 때까지
        const float CompressPoseTime = 0.8f;   // 화약 증량: 고리가 좁혀지고(0.5초) 탄이 떨어져 "철컥"(0.66초) → 불꽃이 튀고 나서
        const float BurstChargeTime = 0.5f;    // 전탄 발사 ① 장전 (스킬 동작)
        const float BurstShotGap = 0.09f;      // 전탄 발사 ② 연사 간격 (공격 동작)
        const float BurstSettleTime = 0.3f;    // 마지막 발 뒤 반동이 가라앉고 자세를 풀 때까지

        /// <summary>
        /// 강화된 카스틸 카드를 냄 (2026-11-29): 카드의 흰 테두리 · 붉은 불티가 카스틸에게 옮겨 붙음.
        /// 내는 순간 가슴에서 흰 고리가 퍼지고 흰 불꽃이 튐 → 동작이 끝날 때까지 몸 뒤에 흰 기운이 일렁이고 흰 → 붉은 불티가 피어오름 → 서서히 꺼짐.
        /// 토큰 자식으로 몸 뒤에 깔아서 토큰과 같이 움직임 (포신 예열 기운과 같은 방식, 그 위에 겹침)
        /// </summary>
        IEnumerator EpiAura(UnitView cv, float dur)
        {
            if (cv == null) yield break;
            Vector2 c = cv.HasArt ? Chest(cv) : cv.HomePos;
            StartCoroutine(RingFlash(c, Color.white, cv.BodySize * 0.6f, cv.BodySize * 2.2f, 0.35f));
            for (int i = 0; i < 8; i++)
                StartCoroutine(Spark(c, new Vector2(Random.Range(-260f, 260f), Random.Range(80f, 320f)), i % 2 == 0 ? Color.white : WhiteHot, 0.45f, i * 0.015f));
            float s0 = cv.BodySize;
            var local = cv.HasArt ? new Vector2(s0 / 2f, Height(cv) * 0.5f) : new Vector2(s0 / 2f, s0 / 2f);
            float size = cv.HasArt ? Height(cv) * 1.15f : s0 * 1.8f;
            var aura = UIKit.Img("EpiAura", cv.transform, UIKit.Glow, Color.clear);
            aura.raycastTarget = false;
            aura.transform.SetAsFirstSibling();
            UIKit.Place(aura.rectTransform, local, new Vector2(size, size));
            float ember = 0f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (aura == null || cv == null) yield break;
                float k = t / dur;
                float fade = k < 0.1f ? k / 0.1f : k > 0.7f ? 1f - (k - 0.7f) / 0.3f : 1f;
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 18f);
                aura.color = new Color(1f, 0.96f, 0.92f, (0.45f + 0.2f * pulse) * fade);
                aura.rectTransform.sizeDelta = Vector2.one * size * (1f + 0.06f * pulse);
                ember -= Time.unscaledDeltaTime;
                if (ember <= 0f && k < 0.8f)
                {
                    ember = 0.05f;
                    var at = c + new Vector2(Random.Range(-s0 * 0.4f, s0 * 0.4f), Random.Range(-s0 * 0.3f, s0 * 0.3f));
                    StartCoroutine(EpiEmber(at));
                }
                yield return null;
            }
            Kill(aura);
        }

        /// <summary>강화 기운의 불티: 희게 떠올라 붉게 식으며 사라짐</summary>
        IEnumerator EpiEmber(Vector2 at)
        {
            var img = Spawn("ember", at, Random.Range(16f, 26f));
            if (img == null) yield break;
            float life = Random.Range(0.45f, 0.7f), sway = Random.Range(0f, 6f);
            Vector2 p = at;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = t / life;
                p += new Vector2(Mathf.Sin(sway + t * 9f) * 30f, 110f) * Time.unscaledDeltaTime;
                img.rectTransform.anchoredPosition = p;
                var col = Color.Lerp(Color.white, RedLight, k);
                img.color = new Color(col.r, col.g, col.b, k < 0.1f ? k / 0.1f : 1f - (k - 0.1f) / 0.9f);
                yield return null;
            }
            Kill(img);
        }

        static int BurstTier(int oc) => oc >= 20 ? 3 : oc >= 10 ? 2 : oc >= 1 ? 1 : 0;

        static bool Shocked(Unit u) => u != null && u.Statuses.ContainsKey(Battle.WeakStatus(DamageType.Pierce));

        void Hold(float sec) => holdUntil = Mathf.Max(holdUntil, Time.unscaledTime + sec);

        void Update()
        {
            if (b == null) return;
            UpdateGauge();
            UpdateHeat();
            UpdateCardArcs();
        }

        void LateUpdate()
        {
            if (stage == null || shakeUntil <= 0f) return;
            float left = shakeUntil - Time.unscaledTime;
            if (left <= 0f) { shakeUntil = 0f; stage.anchoredPosition = stageHome; return; }
            float a = shakeAmp * (left / shakeDur);
            stage.anchoredPosition = stageHome + new Vector2(Random.Range(-a, a), Random.Range(-a, a));
        }

        void Shake(float amp, float dur)
        {
            amp *= GameSettings.ShakeScale; // 설정: 타격 흔들림 (2026-12-01)
            if (stage == null || amp <= 0f) return;
            float now = Time.unscaledTime;
            float curLeft = Mathf.Max(0f, shakeUntil - now);
            float cur = shakeUntil > 0f && shakeDur > 0f ? shakeAmp * curLeft / shakeDur : 0f;
            if (amp < cur) return; // 더 센 흔들림이 이미 진행 중
            shakeAmp = amp;
            shakeDur = dur;
            shakeUntil = now + dur;
        }

        void OnDestroy()
        {
            if (stage != null) stage.anchoredPosition = stageHome;
        }

        // ───────── 탄약 응집 게이지 · 압축 탄두 ─────────
        void UpdateGauge()
        {
            var cv = castil?.Invoke();
            if (cv == null) return;
            if (gauge == null) BuildGauge(cv);

            int real = b.Overcharge;
            float realBoost = b.CannonBoost;
            // 늘어나는 건 카드 이펙트가 닿을 때쯤 (Hold), 줄어드는 건 바로 (전탄 발사는 Cannon이 칸을 총구로 빨아들임)
            if (real < shownOc) SetShown(real);
            else if (real > shownOc && Time.unscaledTime >= holdUntil) SetShown(real);
            if (realBoost < shownBoost - 0.001f) SetBoost(realBoost);
            else if (realBoost > shownBoost + 0.001f && Time.unscaledTime >= holdUntil) SetBoost(realBoost);

            bool alive = cv.Unit != null && cv.Unit.Alive;
            gauge.gameObject.SetActive(shownOc > 0 || shownBoost > 0.001f);
            var cg = gauge.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = alive ? 1f : 0.45f; // 카스틸이 쓰러져도 탄약 응집은 남으니 어둡게 보임
        }

        void BuildGauge(UnitView cv)
        {
            float w = CellStep * GaugeSlots + 24f;
            gauge = UIKit.Rect("OverchargeGauge", root);
            UIKit.Place(gauge, cv.GaugeAnchor, new Vector2(w, 36f));
            gauge.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            gaugeBg = UIKit.Img("Bg", gauge, UIKit.RoundRectSmall, new Color(0.08f, 0.03f, 0.04f, 0.75f), true);
            UIKit.Place(gaugeBg.rectTransform, new Vector2(w / 2f, 18f), new Vector2(w, 34f));
            gaugeBg.raycastTarget = false;
            var cellSpr = Spr("gauge_cell");
            for (int i = 0; i < GaugeSlots; i++)
            {
                var slot = UIKit.Img("Slot", gauge, cellSpr ?? UIKit.RoundRectSmall, new Color(1, 1, 1, 0.12f), cellSpr == null);
                UIKit.Place(slot.rectTransform, new Vector2(12f + CellStep * (i + 0.5f), 18f), CellSize);
                slot.raycastTarget = false;
                var img = UIKit.Img("Cell", gauge, cellSpr ?? UIKit.RoundRectSmall, Color.clear, cellSpr == null);
                UIKit.Place(img.rectTransform, new Vector2(12f + CellStep * (i + 0.5f), 18f), CellSize);
                img.raycastTarget = false;
                cells.Add(img);
            }
            // 5칸째 뒤 문턱 눈금 (포신 예열이 켜지는 자리)
            mark = UIKit.Img("Threshold", gauge, null, new Color(WhiteHot.r, WhiteHot.g, WhiteHot.b, 0.6f));
            UIKit.Place(mark.rectTransform, new Vector2(12f + CellStep * Threshold, 18f), new Vector2(2f, 34f));
            mark.raycastTarget = false;
            more = UIKit.Label("More", gauge, "", UIKit.FontSize(15, UIKit.TypeStyle.Caption2), Heat, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Place(more.rectTransform, new Vector2(w + 24f + (MobileUI.Active ? 20f : 0f), 18f), new Vector2(MobileUI.Active ? 88f : 48f, MobileUI.Active ? 36f : 20f));
            more.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.AddOutline(more, new Color(0, 0, 0, 0.9f), 1f);
            more.raycastTarget = false;
            var wh = Spr("warhead");
            warhead = UIKit.Img("Warhead", gauge, wh ?? UIKit.Diamond, Violet);
            UIKit.Place(warhead.rectTransform, new Vector2(w / 2f - 30f, -10f), new Vector2(30f, 30f));
            warhead.preserveAspect = true;
            warhead.raycastTarget = false;
            boostText = UIKit.Label("Boost", gauge, "", UIKit.FontSize(15, UIKit.TypeStyle.Caption2), Violet, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Place(boostText.rectTransform, new Vector2(w / 2f + 16f + (MobileUI.Active ? 30f : 0f), MobileUI.Active ? -18f : -10f), new Vector2(MobileUI.Active ? 130f : 70f, MobileUI.Active ? 36f : 20f));
            boostText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.AddOutline(boostText, new Color(0, 0, 0, 0.9f), 1f);
            boostText.raycastTarget = false;
            RepaintCells(shownOc, -1);
            SetBoost(shownBoost);
        }

        static Color CellColor(int count) => count >= 20 ? WhiteHot : count >= Threshold ? Heat : RedDark;

        void SetShown(int value)
        {
            int before = shownOc;
            shownOc = value;
            if (gauge != null) RepaintCells(value, before);
            bool on = value >= Threshold;
            if (on != heated)
            {
                heated = on;
                var cv = castil?.Invoke();
                if (cv != null && GameSettings.FxCards) // 설정 [카드 이펙트: 끔]이면 켜지고 꺼지는 순간의 문양 · 연기 없이 몸 윤곽 빛만
                {
                    if (on) StartCoroutine(HeatOn(cv));
                    else StartCoroutine(HeatOff(cv));
                }
            }
        }

        /// <summary>칸 색칠. before보다 늘었으면 새로 켜진 칸이 하나씩 톡 (한꺼번에 많이 늘면 간격 없이)</summary>
        void RepaintCells(int count, int before)
        {
            int lit = Mathf.Min(count, GaugeSlots);
            var col = CellColor(count);
            for (int i = 0; i < cells.Count; i++)
            {
                bool on = i < lit;
                cells[i].color = on ? col : Color.clear;
                if (on && before >= 0 && i >= before) StartCoroutine(CellIn(cells[i], (i - before) * (lit - before >= 8 ? 0f : 0.04f), col));
            }
            more.text = count > GaugeSlots ? $"+{count - GaugeSlots}" : "";
            if (count > GaugeSlots && before >= 0 && count > before) StartCoroutine(Punch(more.rectTransform, 1.4f));
            mark.color = count >= Threshold ? new Color(WhiteHot.r, WhiteHot.g, WhiteHot.b, 0.9f) : new Color(1, 1, 1, 0.35f);
        }

        IEnumerator CellIn(Image img, float delay, Color col)
        {
            if (img == null) yield break;
            img.color = Color.clear;
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            if (img == null) yield break;
            Vector2 at = GaugeWorld(img.rectTransform);
            var spark = Glow(root, at, 34f, new Color(col.r, col.g, col.b, 0.9f));
            StartCoroutine(Fade(spark, 0.2f));
            for (float t = 0; t < 0.16f; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = t / 0.16f;
                float s = Mathf.LerpUnclamped(1.6f, 1f, UIKit.EaseOutCubic(k));
                img.rectTransform.localScale = new Vector3(s, s, 1f);
                img.color = Color.Lerp(Color.white, CellColor(shownOc), k);
                yield return null;
            }
            if (img != null) { img.rectTransform.localScale = Vector3.one; img.color = cells.IndexOf(img) < Mathf.Min(shownOc, GaugeSlots) ? CellColor(shownOc) : Color.clear; }
        }

        /// <summary>게이지 안 칸의 root 좌표 (게이지는 가운데 기준, 칸은 게이지 왼쪽 아래 기준)</summary>
        Vector2 GaugeWorld(RectTransform cell) => gauge.anchoredPosition - gauge.sizeDelta * 0.5f + cell.anchoredPosition;

        void SetBoost(float value)
        {
            bool grew = value > shownBoost + 0.001f;
            shownBoost = value;
            if (warhead == null) return;
            bool on = value > 0.001f;
            warhead.gameObject.SetActive(on);
            boostText.gameObject.SetActive(on);
            boostText.text = $"+{Mathf.RoundToInt(value * 100f)}%";
            if (on && grew)
            {
                StartCoroutine(Punch(warhead.rectTransform, 1.6f));
                StartCoroutine(Punch(boostText.rectTransform, 1.35f));
            }
        }

        IEnumerator Punch(RectTransform rt, float peak)
        {
            for (float t = 0; t < 0.25f; t += Time.unscaledDeltaTime)
            {
                if (rt == null) yield break;
                float s = Mathf.Lerp(peak, 1f, UIKit.EaseOutCubic(t / 0.25f));
                rt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            if (rt != null) rt.localScale = Vector3.one;
        }

        /// <summary>전탄 발사: 켜진 칸과 탄두가 총구로 빨려 들어가고 게이지는 바로 0</summary>
        void DrainGauge(Vector2 muzzle)
        {
            if (gauge != null && gauge.gameObject.activeInHierarchy)
            {
                int lit = Mathf.Min(shownOc, GaugeSlots);
                var col = CellColor(shownOc);
                for (int i = lit - 1; i >= 0; i--)
                    StartCoroutine(SuckIn(Spr("gauge_cell"), GaugeWorld(cells[i].rectTransform), muzzle, CellSize, col, (lit - 1 - i) * 0.03f));
                if (shownBoost > 0.001f && warhead != null)
                    StartCoroutine(SuckIn(warhead.sprite, GaugeWorld(warhead.rectTransform), muzzle, new Vector2(30f, 30f), Violet, 0.05f));
            }
            holdUntil = 0f;
            SetShown(0);
            SetBoost(0f);
        }

        IEnumerator SuckIn(Sprite spr, Vector2 from, Vector2 to, Vector2 size, Color col, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var img = UIKit.Img("Suck", root, spr ?? UIKit.RoundRectSmall, col);
            UIKit.Place(img.rectTransform, from, size);
            img.preserveAspect = true;
            img.raycastTarget = false;
            Vector2 mid = (from + to) / 2f + new Vector2(Random.Range(-30f, 30f), Random.Range(40f, 90f));
            const float dur = 0.3f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = UIKit.EaseInCubic(t / dur);
                img.rectTransform.anchoredPosition = Vector2.Lerp(Vector2.Lerp(from, mid, k), Vector2.Lerp(mid, to, k), k);
                float s = Mathf.Lerp(1.2f, 0.4f, k);
                img.rectTransform.localScale = new Vector3(s, s, 1f);
                img.color = Color.Lerp(col, WhiteHot, k);
                yield return null;
            }
            Kill(img);
            StartCoroutine(Fade(Glow(root, to, 46f, new Color(Heat.r, Heat.g, Heat.b, 0.9f)), 0.15f));
        }

        // ───────── 포신 예열 (패시브) ─────────
        /// <summary>탄약 응집이 많을수록 빠른 맥동: 5~9 → 1.4초, 10~19 → 1.0초, 20 이상 → 0.7초</summary>
        float Period => shownOc >= 20 ? 0.7f : shownOc >= 10 ? 1.0f : 1.4f;
        float HeatLevel => shownOc >= 20 ? 1f : shownOc >= 10 ? 0.75f : 0.5f;

        void UpdateHeat()
        {
            var cv = castil?.Invoke();
            bool alive = cv != null && cv.Unit != null && cv.Unit.Alive;
            phase += Time.unscaledDeltaTime * Mathf.PI * 2f / Period;
            if (phase > Mathf.PI * 2f) phase -= Mathf.PI * 2f;
            float p = 0.5f + 0.5f * Mathf.Sin(phase); // 0~1, 토큰 · 카드 · 리더 버튼이 모두 이 박자
            var pulseCol = Color.Lerp(Red, Heat, p);

            // 토큰 테두리 + 바깥 고리
            if (cv != null)
            {
                cv.SetRingColor(heated && alive ? new Color(pulseCol.r, pulseCol.g, pulseCol.b, 0.55f + 0.45f * p) : (Color?)null);
                if (heated && alive)
                {
                    // 토큰 자식으로 몸 뒤에 깔아서 토큰이 위아래로 흔들려도 같이 움직임 (2026-11-28: root에 HomePos로 두니 어긋나 보였음)
                    if (halo == null || halo.transform.parent != cv.transform)
                    {
                        if (halo != null) Kill(halo, haloGlow, bodyGlow);
                        bodyGlow = null;
                        haloGlow = UIKit.Img("HeatAura", cv.transform, UIKit.Glow, Color.clear);
                        haloGlow.raycastTarget = false;
                        haloGlow.transform.SetAsFirstSibling();
                        halo = UIKit.Img("HeatHalo", cv.transform, UIKit.Ring, Color.clear);
                        halo.raycastTarget = false;
                        halo.transform.SetSiblingIndex(1);
                    }
                    float s0 = cv.BodySize;
                    var local = cv.HasArt ? new Vector2(s0 / 2f, Height(cv) * 0.5f) : new Vector2(s0 / 2f, s0 / 2f);
                    if (cv.HasArt)
                    {
                        // 2026-11-29: SD 그림이 생기고 나서 몸 둘레 큰 원이 어색하다고 해서 → 발밑에 납작한 열기 고리 + 몸 뒤 은은한 붉은 기운
                        halo.color = Color.clear; // 2026-11-29 사용자 요청: 발밑 고리도 뺌 (몸 윤곽 빛만)
                        // 2026-11-29: 둥근 기운을 몸 가운데에 두니 바지에서 빛이 나는 것처럼 보였음 → 둥근 기운은 끄고,
                        // 지금 동작의 SD 그림과 같은 캔버스인 흐린 윤곽(sd_*_glow)을 SD 그림 바로 뒤에 같은 자리 · 크기로 깔아 몸 둘레 전체가 고르게 빛남
                        haloGlow.color = Color.clear;
                        var artImg = cv.ArtImage;
                        var gs = artImg != null ? CharacterArt.SdGlow(Who, artImg.sprite) : null;
                        if (gs != null)
                        {
                            if (bodyGlow == null || bodyGlow.transform.parent != artImg.transform.parent)
                            {
                                if (bodyGlow != null) Kill(bodyGlow);
                                bodyGlow = UIKit.Img("HeatSilhouette", artImg.transform.parent, gs, Color.clear);
                                bodyGlow.raycastTarget = false;
                            }
                            int ai = artImg.transform.GetSiblingIndex();
                            if (bodyGlow.transform.GetSiblingIndex() > ai) bodyGlow.transform.SetSiblingIndex(ai); // SD 그림 바로 뒤
                            bodyGlow.sprite = gs;
                            var a = artImg.rectTransform; var g = bodyGlow.rectTransform;
                            g.anchorMin = a.anchorMin; g.anchorMax = a.anchorMax; g.pivot = a.pivot;
                            g.anchoredPosition = a.anchoredPosition; g.sizeDelta = a.sizeDelta; g.localScale = a.localScale;
                            bodyGlow.color = new Color(pulseCol.r, pulseCol.g, pulseCol.b, Mathf.Clamp01((0.38f + 0.32f * p) * (0.7f + 0.3f * HeatLevel)));
                        }
                        else if (bodyGlow != null) bodyGlow.color = Color.clear;
                    }
                    else
                    {
                        float size = s0 * (1.16f + 0.08f * p);
                        UIKit.Place(halo.rectTransform, local, new Vector2(size, size));
                        halo.color = new Color(pulseCol.r, pulseCol.g, pulseCol.b, Mathf.Clamp01((0.45f + 0.55f * p) * (0.7f + 0.3f * HeatLevel)));
                        float gs = s0 * 2.0f * (1f + 0.12f * p);
                        UIKit.Place(haloGlow.rectTransform, local, new Vector2(gs, gs));
                        haloGlow.color = new Color(pulseCol.r, pulseCol.g, pulseCol.b, (0.35f + 0.4f * p) * (0.7f + 0.3f * HeatLevel));
                    }
                    // 불씨: 1초에 1~2개
                    emberTimer -= Time.unscaledDeltaTime;
                    if (emberTimer <= 0f && GameSettings.FxCards)
                    {
                        emberTimer = Random.Range(0.45f, 0.9f) * (shownOc >= 20 ? 0.6f : 1f);
                        StartCoroutine(EmberRise(Chest(cv) + new Vector2(Random.Range(-cv.BodySize * 0.35f, cv.BodySize * 0.35f), cv.BodySize * 0.2f)));
                    }
                }
                else if (halo != null) { Kill(halo, haloGlow, bodyGlow); halo = null; haloGlow = null; bodyGlow = null; }
            }

            // 손패의 피해 카드 (장전 사격 · 약점 저격 · 전탄 발사). 화약 증량은 피해가 없어 맥동 안 함
            // 2026-11-28: 기운이 약하다고 해서 빛을 크게 · 진하게 + 카드 윗변에서 불씨가 피어오름
            var heatCol = new Color(pulseCol.r, pulseCol.g, pulseCol.b, Mathf.Clamp01((0.5f + 0.45f * p) * (0.85f + 0.15f * HeatLevel)));
            float heatScale = 1.95f + 0.25f * p + 0.15f * HeatLevel;
            float now = Time.unscaledTime;
            foreach (var c in b.Hand)
            {
                var v = cardOf?.Invoke(c);
                if (v == null) continue;
                bool dmg = c.Def.Owner == Who && c.Def.DamageType != DamageType.None;
                bool on = heated && dmg;
                v.HeatGlow = on ? heatCol : Color.clear;
                v.HeatGlowScale = heatScale;
                if (on && v.State == CardView.Mode.Hand && GameSettings.FxAmbient) // 설정 [카드 이펙트: 전체]일 때만 카드 위 불씨 (빛 맥동은 늘 보임)
                {
                    if (!cardEmber.TryGetValue(v, out float next)) next = now + Random.Range(0f, 0.3f);
                    if (now >= next)
                    {
                        next = now + Random.Range(0.18f, 0.35f) * (shownOc >= 20 ? 0.7f : 1f);
                        StartCoroutine(CardEmber(v, Color.Lerp(Heat, WhiteHot, Random.value * 0.5f)));
                    }
                    cardEmber[v] = next;
                }
            }
            if (cardEmber.Count > 12) foreach (var k in cardEmber.Keys.Where(k => k == null).ToList()) cardEmber.Remove(k);

            // 리더 스킬 버튼 (카스틸이 리더일 때): 준비 완료 금빛은 그대로 두고 둘레에 붉은 고리
            if (b.Leader != null && b.Leader.Id == Who)
            {
                if (leaderRing == null)
                {
                    leaderRing = UIKit.Img("LeaderHeatRing", root, UIKit.Ring, Color.clear);
                    UIKit.Place(leaderRing.rectTransform, leaderPos, new Vector2(170f, 170f));
                    leaderRing.raycastTarget = false;
                }
                float s = 170f + 10f * p;
                leaderRing.rectTransform.sizeDelta = new Vector2(s, s);
                leaderRing.color = heated ? new Color(pulseCol.r, pulseCol.g, pulseCol.b, 0.45f + 0.5f * p) : Color.clear;
                // 2026-11-30: 필살기(전탄 발사)는 처음부터 강화 카드처럼 — 리더 스킬 버튼 둘레에 강화 카드와 같은 박자로 숨 쉬는 흰 고리 (붉은 예열 고리 안쪽)
                if (leaderEpiRing == null)
                {
                    leaderEpiRing = UIKit.Img("LeaderEpiRing", root, UIKit.Ring, Color.clear);
                    UIKit.Place(leaderEpiRing.rectTransform, leaderPos, new Vector2(156f, 156f));
                    leaderEpiRing.raycastTarget = false;
                }
                bool castAlive = alive;
                leaderEpiRing.color = castAlive ? new Color(1f, 1f, 1f, 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 2.5f)) : Color.clear;
                UpdateLeaderHeat(now);
            }
        }

        /// <summary>
        /// 포신 예열 중인 리더 스킬 버튼 (2026-11-29 사용자 요청): 손패의 피해 카드처럼 버튼 안에서 붉은 불티가 피어오르고
        /// 가끔 탄 궤적이 가로지름. 버튼의 채워지는 원 위 · 테두리와 글자 아래에 원 모양으로 잘라서 그림. 바깥 붉은 고리와 겹쳐 나옴
        /// </summary>
        void UpdateLeaderHeat(float now)
        {
            var btn = LeaderButton?.Invoke();
            if (btn == null || Spr("ember") == null) return;
            if (leaderHeatLayer == null)
            {
                var img = UIKit.Img("LeaderHeat", btn, UIKit.Circle, Color.white);
                img.raycastTarget = false;
                UIKit.Stretch(img.rectTransform, 6f);
                img.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                img.transform.SetSiblingIndex(Mathf.Min(1, btn.childCount - 1)); // 채워지는 원(Fill) 바로 위
                leaderHeatLayer = img.rectTransform;
            }
            if (!heated || !GameSettings.FxAmbient) return; // 장식 입자: 설정 [카드 이펙트: 전체]일 때만
            var col = Color.Lerp(RedLight, Heat, 0.4f);
            if (now >= leaderEmberAt)
            {
                leaderEmberAt = now + Random.Range(0.08f, 0.14f);
                StartCoroutine(LayerEmber(leaderHeatLayer, Color.Lerp(col, WhiteHot, Random.value * 0.4f)));
            }
            if (now >= leaderSweepAt)
            {
                leaderSweepAt = now + Random.Range(0.5f, 1.0f);
                var sz = leaderHeatLayer.rect.size;
                float y0 = Random.Range(0.25f, 0.8f) * sz.y;
                float y1 = Mathf.Clamp(y0 + Random.Range(-0.2f, 0.2f) * sz.y, 8f, sz.y - 8f);
                StartCoroutine(Streak(new Vector2(-20f, y0), new Vector2(sz.x + 20f, y1), 0f, 0.16f, Random.Range(9f, 12f), Color.Lerp(col, WhiteHot, 0.35f), false, null, leaderHeatLayer));
            }
        }

        /// <summary>layer 아래쪽에서 불티 하나가 흔들리며 올라감 (layer 자식, layer 밖은 잘림)</summary>
        IEnumerator LayerEmber(RectTransform layer, Color col)
        {
            if (layer == null) yield break;
            var sz = layer.rect.size;
            var at = new Vector2(Random.Range(10f, sz.x - 10f), Random.Range(0f, sz.y * 0.4f));
            var img = Spawn("ember", at, Random.Range(14f, 22f), layer);
            if (img == null) yield break;
            float life = Random.Range(0.6f, 1.0f), sway = Random.Range(0f, 6f);
            Vector2 p = at;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                p += new Vector2(Mathf.Sin(sway + t * 8f) * 25f, 90f) * Time.unscaledDeltaTime;
                img.rectTransform.anchoredPosition = p;
                img.color = new Color(col.r, col.g, col.b, t < 0.08f ? t / 0.08f : 1f - (t - 0.08f) / (life - 0.08f));
                yield return null;
            }
            Kill(img);
        }

        IEnumerator HeatOn(UnitView cv)
        {
            StartCoroutine(Sigil(Feet(cv), cv.BodySize * 2.3f, 0.9f, false));
            StartCoroutine(RingFlash(cv.HasArt ? Chest(cv) : cv.HomePos, Red, cv.BodySize * 0.8f, cv.BodySize * 2.4f, 0.45f));
            for (int i = 0; i < 6; i++)
                StartCoroutine(Spark(Feet(cv) + new Vector2(Random.Range(-40f, 40f), 6f), new Vector2(Random.Range(-160f, 160f), Random.Range(180f, 320f)), Heat, 0.5f, i * 0.02f));
            if (mark != null) StartCoroutine(Punch(mark.rectTransform, 2.2f));
            yield break;
        }

        IEnumerator HeatOff(UnitView cv)
        {
            Vector2 m = Muzzle(cv);
            for (int i = 0; i < 5; i++)
                StartCoroutine(Puff(m + new Vector2(Random.Range(-10f, 10f), 10f), new Vector2(Random.Range(-40f, 30f), Random.Range(140f, 220f)),
                    Random.Range(60f, 90f), 0.7f, new Color(GunSmoke.r, GunSmoke.g, GunSmoke.b, 0.8f), i * 0.05f));
            StartCoroutine(Sigil(Feet(cv), cv.BodySize * 2.3f, 0.7f, true));
            yield break;
        }

        /// <summary>발밑 탄환 고리 문양 (납작한 부모 안에서 돌려서 원근 유지). cool = 식으며 사라지는 쪽. 2026-11-29: 톱니 → 탄환 고리</summary>
        IEnumerator Sigil(Vector2 at, float size, float dur, bool cool)
        {
            var spr = Spr("shell_ring");
            if (spr == null) yield break;
            var holder = UIKit.Rect("ShellSigil", root);
            UIKit.Place(holder, at, new Vector2(size, size));
            var img = UIKit.Img("Sigil", holder, spr, Color.clear);
            img.raycastTarget = false;
            UIKit.Stretch(img.rectTransform);
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = t / dur;
                float s = cool ? Mathf.Lerp(1.1f, 0.9f, k) : Mathf.Lerp(0.5f, 1.15f, UIKit.EaseOutCubic(k));
                holder.localScale = new Vector3(s, s * 0.32f, 1f);
                img.rectTransform.localEulerAngles = new Vector3(0, 0, (cool ? 20f : 90f) * t);
                var col = cool ? Color.Lerp(Heat, GunSmoke, k) : Color.Lerp(Brass, Red, k);
                float a = cool ? 0.7f * (1f - k) : 0.85f * (k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f);
                img.color = new Color(col.r, col.g, col.b, a);
                yield return null;
            }
            Destroy(holder.gameObject);
        }

        IEnumerator EmberRise(Vector2 at)
        {
            var img = Spawn("ember", at, Random.Range(16f, 26f));
            if (img == null) yield break;
            float life = Random.Range(0.7f, 1.1f), sway = Random.Range(0f, 6f);
            Vector2 p = at;
            var col = shownOc >= 20 ? WhiteHot : Heat;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                p += new Vector2(Mathf.Sin(sway + t * 7f) * 25f, 70f) * Time.unscaledDeltaTime;
                img.rectTransform.anchoredPosition = p;
                img.color = new Color(col.r, col.g, col.b, t < 0.1f ? t / 0.1f : 1f - (t - 0.1f) / (life - 0.1f));
                yield return null;
            }
            Kill(img);
        }

        // ───────── 포신 예열 중인 피해 카드: 카드 원화 위로 붉은 불티가 계속 피어오르고, 가끔 탄 궤적이 가로지름 ─────────
        // 2026-11-28: 가끔 번쩍이던 번개가 안 보인다고 해서 늘 보이게 함 → 2026-11-29: 일반 사수로 바꾸면서 붉은 전기 대신
        // 불티가 0.1초쯤마다 피어오르고, 0.5 ~ 1초마다 밝은 탄 궤적이 원화를 가로지름 (궤적은 한 번에 2장까지)
        // 2026-11-29 사용자 요청: 강화된 카드가 아니라 **포신 예열(패시브)이 켜져 있는 동안의 피해 카드**에 나옴.
        // 바깥 빛 맥동 · 윗변 불씨(UpdateHeat)와 겹쳐서 나옴. 강화 카드는 흰 테두리(CardView)만
        class EpiFx { public float nextEmber, nextSweep; }

        readonly Dictionary<CardView, EpiFx> epiFx = new Dictionary<CardView, EpiFx>();

        void UpdateCardArcs()
        {
            if (Spr("ember") == null || !GameSettings.FxAmbient) return; // 장식 입자: 설정 [카드 이펙트: 전체]일 때만
            float now = Time.unscaledTime;
            var seen = new HashSet<CardView>();
            var col = heated ? Color.Lerp(RedLight, Heat, 0.4f) : RedLight;
            foreach (var c in b.Hand)
            {
                if (!heated || c.Def.Owner != Who || c.Def.DamageType == DamageType.None) continue;
                var v = cardOf?.Invoke(c);
                if (v == null || (v.State != CardView.Mode.Hand && v.State != CardView.Mode.Dragging)) continue;
                seen.Add(v);
                if (!epiFx.TryGetValue(v, out var fx)) epiFx[v] = fx = new EpiFx { nextEmber = now, nextSweep = now + Random.Range(0.1f, 0.5f) };
                bool big = v.State == CardView.Mode.Dragging || v.TargetScale > 1.05f;
                if (now >= fx.nextEmber)
                {
                    fx.nextEmber = now + Random.Range(0.08f, 0.15f) * (big ? 0.7f : 1f);
                    StartCoroutine(ArtEmber(v, Color.Lerp(col, WhiteHot, Random.value * 0.4f)));
                }
                if (now >= fx.nextSweep && activeCardArcs < 2)
                {
                    fx.nextSweep = now + (big ? Random.Range(0.35f, 0.7f) : Random.Range(0.5f, 1.0f));
                    StartCoroutine(CardSweep(v, Color.Lerp(col, WhiteHot, 0.35f), Random.value < 0.4f));
                }
            }
            foreach (var k in epiFx.Keys.Where(k => k == null || !seen.Contains(k)).ToList()) epiFx.Remove(k);
        }

        /// <summary>강화 카드 원화 아래쪽에서 불티 하나가 흔들리며 올라감 (원화 칸 자식이라 카드 밖으로는 안 보임)</summary>
        IEnumerator ArtEmber(CardView v, Color col)
        {
            if (v == null) yield break;
            var layer = v.ArcLayer();
            var sz = layer.rect.size;
            var at = new Vector2(Random.Range(8f, sz.x - 8f), Random.Range(0f, sz.y * 0.4f));
            var img = Spawn("ember", at, Random.Range(14f, 24f), layer);
            if (img == null) yield break;
            float life = Random.Range(0.6f, 1.0f), sway = Random.Range(0f, 6f);
            Vector2 p = at;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                if (img == null || v == null) yield break;
                p += new Vector2(Mathf.Sin(sway + t * 8f) * 25f, 90f) * Time.unscaledDeltaTime;
                img.rectTransform.anchoredPosition = p;
                img.color = new Color(col.r, col.g, col.b, t < 0.08f ? t / 0.08f : 1f - (t - 0.08f) / (life - 0.08f));
                yield return null;
            }
            Kill(img);
        }

        /// <summary>강화 카드 원화를 왼쪽에서 오른쪽으로 가로지르는 탄 궤적 (twice면 한 줄 더)</summary>
        IEnumerator CardSweep(CardView v, Color col, bool twice)
        {
            activeCardArcs++;
            try
            {
                for (int n = 0; n < (twice ? 2 : 1); n++)
                {
                    if (v == null) yield break;
                    var layer = v.ArcLayer();
                    var sz = layer.rect.size;
                    float y0 = Random.Range(0.25f, 0.9f) * sz.y;
                    float y1 = Mathf.Clamp(y0 + Random.Range(-0.2f, 0.2f) * sz.y, 8f, sz.y - 8f);
                    yield return Streak(new Vector2(-30f, y0), new Vector2(sz.x + 30f, y1), 0f, 0.16f, Random.Range(10f, 14f), col, false, null, layer);
                    if (twice) yield return new WaitForSecondsRealtime(0.05f);
                }
            }
            finally { activeCardArcs--; }
        }

        /// <summary>포신 예열 중인 피해 카드 윗변에서 불씨가 피어오름 (카드 자식이라 카드와 같이 움직임)</summary>
        IEnumerator CardEmber(CardView v, Color col)
        {
            if (v == null) yield break;
            var at = new Vector2(Random.Range(14f, CardView.Size.x - 14f), CardView.Size.y - Random.Range(0f, 10f));
            var img = Spawn("ember", at, Random.Range(16f, 26f), v.transform);
            if (img == null) yield break;
            float life = Random.Range(0.55f, 0.85f), sway = Random.Range(0f, 6f);
            Vector2 p = at;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                if (img == null || v == null) yield break;
                p += new Vector2(Mathf.Sin(sway + t * 8f) * 30f, 85f) * Time.unscaledDeltaTime;
                img.rectTransform.anchoredPosition = p;
                img.color = new Color(col.r, col.g, col.b, t < 0.08f ? t / 0.08f : 1f - (t - 0.08f) / (life - 0.08f));
                yield return null;
            }
            Kill(img);
        }

        // ───────── 장전 사격 ─────────
        IEnumerator LoadShot(UnitView cv, UnitView tv, bool weak, bool epi, bool hot, ImpactGate.Hit hit)
        {
            yield return new WaitForSecondsRealtime(StartDelay);
            if (cv == null) { hit?.ReleaseAll(); yield break; }
            Vector2 m = Muzzle(cv);
            var flashCol = hot ? Heat : RedLight;
            StartCoroutine(Flash("muzzle_flash", m + new Vector2(30f, 0), epi ? 170f : 140f, flashCol, 0.14f));
            for (int i = 0; i < (epi ? 2 : 1); i++) StartCoroutine(Casing(m + new Vector2(-14f, 6f), i * 0.06f));
            StartCoroutine(Puff(m + new Vector2(-6f, 4f), new Vector2(-70f, 50f), 50f, 0.45f, new Color(GunSmoke.r, GunSmoke.g, GunSmoke.b, 0.6f)));
            if (tv == null) { hit?.ReleaseAll(); yield break; }
            Vector2 to = Chest(tv);
            // 탄 머리가 적 가슴을 지나는 순간 피해가 보임
            yield return Streak(m, to, 90f, 0.17f, epi ? 22f : 14f, hot ? Heat : RedLight, hot,
                () => { Impact(tv, to, (to - m).normalized, weak, hot, epi ? 1.15f : 1f); hit?.ReleaseAll(); });
            hit?.ReleaseAll();
        }

        /// <summary>탄 궤적: 머리가 from → to를 지나 overshoot만큼 더 나감 (관통). 머리가 to를 지날 때 onHit</summary>
        IEnumerator Streak(Vector2 from, Vector2 to, float overshoot, float dur, float thick, Color col, bool embers, System.Action onHit, Transform parent = null)
        {
            var spr = Spr("tracer");
            var dir = (to - from);
            float len = dir.magnitude;
            if (len < 1f) { onHit?.Invoke(); yield break; }
            dir /= len;
            float total = len + overshoot;
            float hitK = len / total;
            bool hit = false;
            Image img = null;
            RectTransform holder = null;
            if (spr != null)
            {
                holder = UIKit.Rect("Tracer", parent ?? root);
                holder.pivot = new Vector2(1f, 0.5f);
                holder.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                img = UIKit.Img("Img", holder, spr, col);
                img.raycastTarget = false;
                UIKit.Stretch(img.rectTransform);
            }
            const float TrailLen = 280f;
            float emberT = 0f;
            for (float t = 0; t < dur + 0.12f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / dur);
                float head = total * k;
                float tail = Mathf.Max(0f, head - TrailLen) + (t > dur ? total * (t - dur) / 0.12f : 0f);
                tail = Mathf.Min(tail, head);
                if (holder != null)
                {
                    holder.anchorMin = holder.anchorMax = Vector2.zero;
                    holder.anchoredPosition = from + dir * head;
                    holder.sizeDelta = new Vector2(Mathf.Max(1f, head - tail), thick);
                    img.color = new Color(col.r, col.g, col.b, t > dur ? 1f - (t - dur) / 0.12f : 1f);
                }
                if (!hit && k >= hitK) { hit = true; onHit?.Invoke(); }
                if (embers && t < dur)
                {
                    emberT -= Time.unscaledDeltaTime;
                    if (emberT <= 0f)
                    {
                        emberT = 0.02f;
                        StartCoroutine(Spark(from + dir * head, -dir * 60f + new Vector2(Random.Range(-40f, 40f), Random.Range(-20f, 60f)), Heat, 0.3f, 0f));
                    }
                }
                yield return null;
            }
            if (!hit) onHit?.Invoke();
            if (holder != null) Destroy(holder.gameObject);
        }

        void Impact(UnitView tv, Vector2 at, Vector2 dir, bool weak, bool hot, float scale)
        {
            var col = hot ? Heat : RedLight;
            StartCoroutine(Fade(Glow(root, at, 110f * scale, new Color(1, 1, 1, 0.9f)), 0.12f));
            StartCoroutine(Flash("impact_ring", at, 120f * scale, col, 0.25f, 0.5f, 1.3f));
            // 관통: 적 뒤쪽으로 파편
            for (int i = 0; i < 6; i++)
                StartCoroutine(Spark(at + dir * 20f, dir * Random.Range(220f, 380f) + new Vector2(Random.Range(-90f, 90f), Random.Range(-40f, 120f)), col, 0.35f, 0f));
            // 감전된 적(관통 약점): 노란 불꽃이 더 튐 (2026-11-29: 번개 줄기는 뺌)
            if (weak)
                for (int i = 0; i < 8; i++)
                    StartCoroutine(Spark(at, new Vector2(Random.Range(-260f, 260f), Random.Range(-60f, 280f)), ShockCol, 0.4f, 0f));
            Shake(weak ? 3f : 2f, 0.12f);
        }

        IEnumerator Casing(Vector2 at, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var img = Spawn("shell_casing", at, 30f);
            if (img == null) yield break;
            Vector2 vel = new Vector2(Random.Range(-220f, -150f), Random.Range(240f, 320f)), p = at;
            float spin = Random.Range(500f, 800f), floor = at.y - 60f;
            const float life = 0.55f;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                vel += new Vector2(0, -1500f) * Time.unscaledDeltaTime;
                p += vel * Time.unscaledDeltaTime;
                if (p.y < floor && vel.y < 0f) { p.y = floor; vel = new Vector2(vel.x * 0.5f, -vel.y * 0.35f); spin *= 0.5f; }
                img.rectTransform.anchoredPosition = p;
                img.rectTransform.localEulerAngles = new Vector3(0, 0, spin * t);
                img.color = new Color(1, 1, 1, t < life - 0.15f ? 1f : (life - t) / 0.15f);
                yield return null;
            }
            Kill(img);
        }

        // ───────── 화약 증량 ─────────
        // 2026-11-29: 증기 빨아들이기 → 화약 가루가 모여들고, 굵은 탄 한 발이 위에서 떨어져 "철컥" 장전됨
        IEnumerator Compress(UnitView cv, bool epi)
        {
            yield return new WaitForSecondsRealtime(StartDelay);
            if (cv == null) yield break;
            Vector2 c = cv.HasArt ? Chest(cv) : cv.HomePos;
            // 화약 가루 (어두운 알갱이, 셋에 하나는 보라로 반짝임)가 바깥에서 안으로 모여듦
            for (int i = 0; i < 14; i++)
            {
                float a = (i * 360f / 14 + Random.Range(-12f, 12f)) * Mathf.Deg2Rad;
                var from = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(140f, 200f);
                StartCoroutine(GrainIn(from, c, i % 3 == 0 ? Violet : Powder, 0.38f, i * 0.015f));
            }
            // 보라 고리가 좁혀지며 붉게 달아오름
            var ring = Spawn("compress_ring", c, 280f);
            var glow = Glow(root, c, 120f, Color.clear);
            const float Squeeze = 0.42f;
            for (float t = 0; t < Squeeze; t += Time.unscaledDeltaTime)
            {
                float k = UIKit.EaseInCubic(t / Squeeze) * 0.7f + (t / Squeeze) * 0.3f;
                if (ring != null)
                {
                    float s = Mathf.Lerp(1f, 0.32f, k);
                    ring.rectTransform.localScale = new Vector3(s, s, 1f);
                    ring.rectTransform.localEulerAngles = new Vector3(0, 0, -260f * t);
                    var col = Color.Lerp(Violet, RedLight, k);
                    ring.color = new Color(col.r, col.g, col.b, Mathf.Clamp01(t / 0.08f));
                }
                glow.color = new Color(Heat.r, Heat.g, Heat.b, 0.6f * k);
                glow.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(60f, 150f, k);
                yield return null;
            }
            Kill(ring);
            // 철컥: 굵은 탄이 위에서 떨어져 들어감 → 번쩍 + 보라 · 주황 불꽃
            StartCoroutine(Fade(glow, 0.3f));
            const float Drop = 0.16f;
            StartCoroutine(DropShell(c + new Vector2(0, Mathf.Max(90f, cv.BodySize * 0.7f)), c, Drop));
            yield return new WaitForSecondsRealtime(Drop);
            StartCoroutine(RingFlash(c, RedLight, 60f, 200f, 0.3f));
            for (int i = 0; i < 6; i++)
                StartCoroutine(Spark(c, new Vector2(Random.Range(-200f, 200f), Random.Range(120f, 320f)), i % 2 == 0 ? Violet : Heat, 0.4f, 0f));
            Shake(2f, 0.1f);
            // 2026-12-02: 강화의 1장 드로우가 없어져서, 뽑을 패 쪽으로 튀던 빛도 뺌
        }

        /// <summary>화약 알갱이 하나가 휘며 to로 빨려 들어감</summary>
        IEnumerator GrainIn(Vector2 from, Vector2 to, Color col, float dur, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var img = Spawn("ember", from, Random.Range(18f, 28f));
            if (img == null) yield break;
            Vector2 mid = (from + to) / 2f + Random.insideUnitCircle * 40f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = UIKit.EaseInCubic(t / dur);
                img.rectTransform.anchoredPosition = Vector2.Lerp(Vector2.Lerp(from, mid, k), Vector2.Lerp(mid, to, k), k);
                float a = t / dur < 0.2f ? t / dur / 0.2f : 1f;
                img.color = new Color(col.r, col.g, col.b, a);
                yield return null;
            }
            Kill(img);
        }

        /// <summary>굵은 탄 한 발이 똑바로 선 채 떨어지며 작아짐 (장전되는 느낌)</summary>
        IEnumerator DropShell(Vector2 from, Vector2 to, float dur)
        {
            var img = Spawn("shell_casing", from, 66f);
            if (img == null) yield break;
            img.color = Color.Lerp(Color.white, Violet, 0.35f);
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = UIKit.EaseInCubic(t / dur);
                img.rectTransform.anchoredPosition = Vector2.Lerp(from, to, k);
                float s = Mathf.Lerp(1.15f, 0.7f, k);
                img.rectTransform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            Kill(img);
        }

        // ───────── 약점 저격 ─────────
        // 2026-11-29: 노란 조준 원 · 전기 구체 · 번개 → 붉은 조준선 + 조준경이 "찰칵" 잡히고 가늘고 빠른 탄이 꿰뚫음.
        // 카드 효과로 감전은 그대로 걸림 (상태 아이콘은 UI가 보여 줌)
        IEnumerator WeakSpotShot(UnitView cv, UnitView tv, bool weak, bool epi, bool hot, ImpactGate.Hit hit)
        {
            yield return new WaitForSecondsRealtime(StartDelay);
            if (cv == null || tv == null) { hit?.ReleaseAll(); yield break; }
            Vector2 to = Chest(tv);
            Vector2 m = Muzzle(cv);
            Vector2 d = to - m;
            Vector2 dir = d.sqrMagnitude > 1f ? d.normalized : Vector2.right;
            var aimCol = hot ? Heat : RedLight;

            // 조준: 총구에서 적까지 가는 조준선이 켜지고, 조준경이 크게 돌며 좁혀져 잡힘
            float lockSize = Mathf.Clamp(Height(tv) * 0.9f, 90f, 220f) * (epi ? 1.15f : 1f);
            var reticle = Spawn("reticle", to, lockSize);
            if (reticle == null)
            {
                reticle = UIKit.Img("Lock", root, UIKit.Ring, aimCol);
                reticle.raycastTarget = false;
                UIKit.Place(reticle.rectTransform, to, new Vector2(lockSize, lockSize));
            }
            var sight = UIKit.Img("Sight", root, null, Color.clear);
            sight.raycastTarget = false;
            UIKit.Place(sight.rectTransform, m, new Vector2(Mathf.Max(1f, d.magnitude), 3f), new Vector2(0f, 0.5f));
            sight.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            const float Lock = 0.22f;
            for (float t = 0; t < Lock; t += Time.unscaledDeltaTime)
            {
                float k = UIKit.EaseOutCubic(t / Lock);
                float s = Mathf.Lerp(2.2f, 1f, k);
                if (reticle != null)
                {
                    reticle.rectTransform.localScale = new Vector3(s, s, 1f);
                    reticle.rectTransform.localEulerAngles = new Vector3(0, 0, 45f * (1f - k));
                    reticle.color = new Color(aimCol.r, aimCol.g, aimCol.b, k);
                }
                if (sight != null) sight.color = new Color(aimCol.r, aimCol.g, aimCol.b, 0.55f * k);
                yield return null;
            }
            // 찰칵
            StartCoroutine(Fade(Glow(root, to, lockSize * 0.5f, new Color(aimCol.r, aimCol.g, aimCol.b, 0.7f)), 0.12f));
            if (reticle != null) StartCoroutine(Punch(reticle.rectTransform, 1.25f));
            yield return new WaitForSecondsRealtime(0.06f);

            // 발사: 총구 섬광 + 탄피 + 화약 연기, 가늘고 아주 빠른 탄이 꿰뚫고 지나감. 피해 · 감전이 탄이 닿을 때 보임
            Kill(sight);
            StartCoroutine(Flash("muzzle_flash", m + new Vector2(30f, 0), epi ? 175f : 150f, aimCol, 0.14f));
            StartCoroutine(Casing(m + new Vector2(-14f, 6f), 0f));
            StartCoroutine(Puff(m + new Vector2(-6f, 4f), new Vector2(-70f, 50f), 55f, 0.5f, new Color(GunSmoke.r, GunSmoke.g, GunSmoke.b, 0.6f)));
            yield return Streak(m, to, 160f, 0.09f, epi ? 14f : 10f, Color.Lerp(aimCol, WhiteHot, 0.35f), hot, () =>
            {
                hit?.ReleaseAll();
                StartCoroutine(Fade(Glow(root, to, 170f, new Color(1, 1, 1, 0.95f)), 0.14f));
                StartCoroutine(Flash("impact_ring", to, 150f, aimCol, 0.3f, 0.5f, 1.4f));
                for (int i = 0; i < 8; i++)
                    StartCoroutine(Spark(to + dir * 20f, dir * Random.Range(260f, 420f) + new Vector2(Random.Range(-90f, 90f), Random.Range(-40f, 140f)), i % 3 == 0 ? WhiteHot : aimCol, 0.4f, 0f));
                if (weak)
                    for (int i = 0; i < 6; i++)
                        StartCoroutine(Spark(to, new Vector2(Random.Range(-260f, 260f), Random.Range(-60f, 280f)), ShockCol, 0.4f, 0f));
                Shake(3f, 0.15f);
            });
            hit?.ReleaseAll();
            if (epi) StartCoroutine(RingFlash(to, aimCol, 40f, 220f, 0.35f));
            // 조준경이 꽉 조였다가 사라짐
            for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                if (reticle == null) yield break;
                float k = t / 0.3f;
                float s = Mathf.Lerp(1f, 0.6f, UIKit.EaseOutCubic(k));
                reticle.rectTransform.localScale = new Vector3(s, s, 1f);
                reticle.color = new Color(aimCol.r, aimCol.g, aimCol.b, 1f - k);
                yield return null;
            }
            Kill(reticle);
        }

        // ───────── 전탄 발사 (필살기 · 리더 스킬) ─────────
        // 2026-11-29: 증기포 한 방 + 충격파 → 모아 둔 탄을 연달아 쏟아붓는 산탄 연사. 단계가 오를수록 연사 횟수 · 크기가 늘어남
        IEnumerator Cannon(UnitView cv, int oc, float boost, List<(UnitView view, bool shocked)> targets, ImpactGate.Hit hit)
        {
            int tier = BurstTier(oc);
            float scale = 1f + 0.2f * tier; // 최대 1.6배 (2026-11-28 확인: 0.3씩이면 폭발이 화면을 다 덮었음)
            Vector2 m = Muzzle(cv);

            int shots = 3 + tier;
            // ① 장전 (0 ~ 0.5초): 탄약 응집 칸 · 탄두가 총구로 빨려 들어가고 붉은 고리가 반복해서 좁혀짐. SD는 스킬(장전) 동작
            cv.Pose("cast_skill", BurstChargeTime - 0.02f, hold: true);
            DrainGauge(m);
            var charge = Glow(root, m, 40f, Color.clear);
            float ringT = 0f;
            const float Charge = BurstChargeTime;
            for (float t = 0; t < Charge; t += Time.unscaledDeltaTime)
            {
                float k = t / Charge;
                charge.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(30f, 150f * scale, k) * (1f + 0.08f * Mathf.Sin(t * 60f));
                var col = Color.Lerp(Red, WhiteHot, k);
                charge.color = new Color(col.r, col.g, col.b, 0.3f + 0.6f * k);
                ringT -= Time.unscaledDeltaTime;
                if (ringT <= 0f)
                {
                    ringT = 0.12f;
                    StartCoroutine(RingFlash(m, Color.Lerp(Red, Heat, k), 240f * scale, 30f, 0.22f));
                }
                yield return null;
            }
            Kill(charge);

            // ② 연사: 3~6발. 쏠 때마다 총구 섬광 · 탄피 · 흔들림 · 뒤로 화약 연기, 모든 적에게 산탄 궤적 여러 줄.
            //    마지막 발은 더 크고, 적마다 착탄 폭발이 터지는 순간 피해가 보임
            var flash = UIKit.Img("BurstFlash", root, null, new Color(1, 1, 1, 0.35f));
            UIKit.Stretch(flash.rectTransform);
            flash.raycastTarget = false;
            StartCoroutine(Fade(flash, 0.08f));
            // SD는 공격(견착) 동작으로 바꿔 마지막 발 뒤 반동이 가라앉을 때까지 유지 (다른 동작 · 피격이 끊지 못함)
            cv.Pose("cast_attack", BurstShotGap * (shots - 1) + BurstSettleTime, hold: true);
            int pellets = 2 + tier / 2;
            for (int s = 0; s < shots; s++)
            {
                bool last = s == shots - 1;
                StartCoroutine(Flash("muzzle_flash", m + new Vector2(40f * scale, 0), (last ? 230f : 170f) * scale, last ? WhiteHot : Heat, 0.12f));
                StartCoroutine(Casing(m + new Vector2(-14f, 6f), 0f));
                Shake(last ? 8f : 4f, last ? 0.3f : 0.1f);
                StartCoroutine(Puff(m + new Vector2(-30f, Random.Range(-10f, 25f)), new Vector2(Random.Range(-380f, -200f), Random.Range(-20f, 100f)),
                    Random.Range(90f, 130f) * (0.8f + 0.2f * scale), 0.7f, new Color(GunSmoke.r, GunSmoke.g, GunSmoke.b, 0.65f)));
                foreach (var target in targets)
                {
                    var tv = target.view;
                    if (tv == null) continue;
                    var at = Chest(tv);
                    float spread = Height(tv) * 0.3f;
                    bool shocked = target.shocked;
                    for (int n = 0; n < pellets; n++)
                    {
                        var aim = at + Random.insideUnitCircle * spread;
                        System.Action onHit = null;
                        if (n == 0) onHit = () => Pellet(tv, at, shocked, scale, last, hit);
                        StartCoroutine(Streak(m, aim, 40f, 0.1f, (last ? 16f : 11f) * (0.85f + 0.15f * scale), Color.Lerp(Heat, WhiteHot, Random.value * 0.5f), false, onHit));
                    }
                }
                if (!last) yield return new WaitForSecondsRealtime(BurstShotGap);
            }

            // ③ 마지막 발이 닿을 시간 (못 닿은 적이 있어도 피해는 보이게)
            yield return new WaitForSecondsRealtime(0.15f);
            hit?.ReleaseAll();
            if (tier >= 3)
            {
                var hot = UIKit.Img("BurstHeat", root, null, new Color(Heat.r, Heat.g, Heat.b, 0.16f));
                UIKit.Stretch(hot.rectTransform);
                hot.raycastTarget = false;
                StartCoroutine(Fade(hot, 0.25f));
            }

            // ④ 여운: 총구에서 화약 연기
            yield return new WaitForSecondsRealtime(0.3f);
            for (int i = 0; i < 5; i++)
                StartCoroutine(Puff(m + new Vector2(Random.Range(-6f, 6f), 6f), new Vector2(Random.Range(-20f, 30f), Random.Range(90f, 150f)),
                    Random.Range(50f, 70f), 0.75f, new Color(GunSmoke.r, GunSmoke.g, GunSmoke.b, 0.6f), i * 0.1f));
        }

        /// <summary>전탄 발사 산탄이 적에게 닿음: 중간 발은 작은 착탄, 마지막 발은 착탄 폭발 + 그 적의 피해 공개</summary>
        void Pellet(UnitView tv, Vector2 at, bool shocked, float scale, bool last, ImpactGate.Hit hit)
        {
            if (last)
            {
                StartCoroutine(Blast(at, tv != null ? Height(tv) : 200f, scale, shocked));
                if (tv != null) hit?.Release(tv);
                return;
            }
            StartCoroutine(Flash("impact_ring", at + Random.insideUnitCircle * 20f, 90f * scale, Heat, 0.2f, 0.5f, 1.2f));
            for (int i = 0; i < 3; i++)
                StartCoroutine(Spark(at, new Vector2(Random.Range(-220f, 260f), Random.Range(-40f, 220f)), Heat, 0.3f, 0f));
        }

        IEnumerator Blast(Vector2 at, float h, float scale, bool shocked)
        {
            // 보스는 몸이 커서 키에 비례하면 폭발이 화면을 다 덮음 → 160 ~ 340에서 자름. 산탄이라 증기포 때보다 작게(0.8)
            float size = Mathf.Clamp(h * 1.5f, 160f, 340f) * scale * 0.8f;
            StartCoroutine(Fade(Glow(root, at, size * 0.8f, new Color(1, 1, 1, 0.9f)), 0.12f));
            StartCoroutine(RingFlash(at, Smoke, size * 0.3f, size * 1.1f, 0.5f, 0.6f));
            for (int i = 0; i < 3; i++)
                StartCoroutine(Flash("impact_ring", at + Random.insideUnitCircle * size * 0.25f, size * 0.55f, i == 0 ? WhiteHot : Heat, 0.28f, 0.5f, 1.3f));
            for (int i = 0; i < 10; i++)
                StartCoroutine(Spark(at, new Vector2(Random.Range(-380f, 380f), Random.Range(-80f, 420f)) * (0.8f + 0.2f * scale), i % 3 == 0 ? WhiteHot : Heat, 0.55f, 0f));
            // 감전된 적(관통 약점): 노란 불꽃 추가 (2026-11-29: 번개 줄기는 뺌)
            if (shocked)
                for (int i = 0; i < 8; i++)
                    StartCoroutine(Spark(at, new Vector2(Random.Range(-300f, 300f), Random.Range(-60f, 340f)), ShockCol, 0.45f, 0.03f));
            var img = Spawn("explosion", at, size);
            if (img == null) yield break;
            const float dur = 0.55f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = t / dur;
                float s = Mathf.Lerp(0.35f, 1.1f, UIKit.EaseOutCubic(k));
                img.rectTransform.localScale = new Vector3(s, s, 1f);
                var col = k < 0.25f ? Color.Lerp(WhiteHot, Heat, k / 0.25f) : Color.Lerp(Heat, Smoke, (k - 0.25f) / 0.75f);
                img.color = new Color(col.r, col.g, col.b, k < 0.35f ? 1f : 1f - (k - 0.35f) / 0.65f);
                img.rectTransform.anchoredPosition = at + new Vector2(0, 30f * k);
                yield return null;
            }
            Kill(img);
        }

        // ───────── 공통 ─────────
        Image Spawn(string name, Vector2 pos, float size, Transform parent = null)
        {
            var s = Spr(name);
            if (s == null) return null;
            var img = UIKit.Img("Fx_" + name, parent ?? root, s, Color.white);
            UIKit.Place(img.rectTransform, pos, new Vector2(size, size));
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

        /// <summary>그림 하나가 톡 커졌다가 사라짐 (총구 섬광 · 적중 고리)</summary>
        IEnumerator Flash(string name, Vector2 at, float size, Color col, float dur, float s0 = 0.6f, float s1 = 1.1f)
        {
            var img = Spawn(name, at, size);
            if (img == null) yield break;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = t / dur;
                float s = Mathf.Lerp(s0, s1, UIKit.EaseOutCubic(Mathf.Clamp01(k / 0.4f)));
                img.rectTransform.localScale = new Vector3(s, s, 1f);
                img.color = new Color(col.r, col.g, col.b, k < 0.4f ? 1f : 1f - (k - 0.4f) / 0.6f);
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
                float k = t / dur;
                float s = Mathf.Lerp(from, to, UIKit.EaseOutCubic(k));
                img.rectTransform.sizeDelta = new Vector2(s, s);
                img.color = new Color(col.r, col.g, col.b, alpha * (1f - k));
                yield return null;
            }
            Destroy(img.gameObject);
        }

        /// <summary>불꽃 하나가 튀어 떨어짐 (중력)</summary>
        IEnumerator Spark(Vector2 at, Vector2 vel, Color col, float life, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var img = Spawn("ember", at, Random.Range(14f, 24f));
            if (img == null) img = Glow(root, at, Random.Range(8f, 14f), col);
            Vector2 p = at;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                vel += new Vector2(0, -900f) * Time.unscaledDeltaTime;
                p += vel * Time.unscaledDeltaTime;
                img.rectTransform.anchoredPosition = p;
                img.color = new Color(col.r, col.g, col.b, 1f - t / life);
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
                if (trail <= 0f) { trail = 0.03f; StartCoroutine(Fade(Glow(root, p, size * 0.6f, new Color(col.r, col.g, col.b, 0.7f)), 0.2f)); }
                yield return null;
            }
            Kill(img);
            StartCoroutine(RingFlash(to, col, 40f, 140f, 0.25f));
        }

        /// <summary>연기 한 뭉치: 커지면서 떠오르고 사라짐 (마리엔 증기 그림을 화약 연기 색으로 물들여 씀)</summary>
        IEnumerator Puff(Vector2 pos, Vector2 vel, float size, float life, Color col, float delay = 0f)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var spr = Spr("steam_" + Random.Range(1, 4));
            if (spr == null) yield break;
            var img = UIKit.Img("Steam", root, spr, Color.clear);
            img.raycastTarget = false;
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
            Kill(img);
        }
    }
}
