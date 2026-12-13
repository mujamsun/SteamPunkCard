using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 마리엔 카드 이펙트 (2026-11-28, Docs/Art/마리엔_아트.md). 캐릭터 동작 없이 이펙트만.
    /// 그림은 Resources/Characters/Marien/fx_*.png (원본 Art/Characters/Marien/export/vfx/, 만드는 스크립트 Art/_tools/make_marien_vfx.jsx). 그림이 없으면 그 이펙트만 건너뜀.
    ///   구급 캡슐   뽑을 패에서 캡슐이 튀어나와 회복받을 아군에게 포물선으로 날아가 "퐁" 두 조각으로 갈라짐 + 초록 증기 · 십자.
    ///              모두 체력이 가득이라 보호막이면 하늘색 캡슐 + 육각 막. 한꺼번에 여러 개면 0.07초 간격, 3번째부터는 가볍게
    ///   응급 준비   마리엔 머리 위에 캡슐 4개(강화 6개)가 부채꼴로 생겨 뽑을 패로 날아 들어감
    ///   방열 커튼   파티 앞에 증기 커튼이 위에서 내려오고 아군마다 육각 막 → 캡슐이 뽑을 패 맨 위로
    ///   방호 강화   파티 위에 큰 육각 막이 펼쳐지고, 마리엔 발밑에 남은 횟수만큼 캡슐 탄창. 파생 카드가 소멸할 때마다 한 칸씩 빠지며 아군마다 얇은 막
    ///   긴급 의료보급 (필살기 · 리더 스킬)  캡슐이 연발로 터진 뒤 파티 위에 큰 십자 빛기둥 + 바닥 문양. 캡슐이 없으면 보급 상자가 내려와 터지며 초록 반짝이 비
    ///              2026-11-30: 가져온 캡슐이 많을수록 녹십자가 늘어남 (Pillar)
    ///   강조 (2026-11-30)  손패의 강화 카드 · 필살기 카드 = 민트 테두리(CardView) + 원화 칸 안에서 민트 십자 · 빛가루가 피어오름
    ///   패시브      늘어난 회복 · 보호막마다 아군 옆에 작은 십자가 떠오름 (아군마다 0.25초에 한 번), 마리엔 발밑 문양은 1초에 한 번까지
    /// 모든 이펙트는 2초 안에 끝남. 시간은 컷인 · 다른 연출처럼 unscaled.
    /// 회복 · 보호막 숫자와 체력바는 캡슐이 대상에게 닿아 터지는 순간, 방열 커튼 · 보급 상자는 아군마다 막 · 십자가 생기는 순간에 보임 (ImpactGate, 2026-11-28)
    /// </summary>
    public class MarienFx : MonoBehaviour
    {
        const string Who = CardLibrary.Mari;
        const float StartDelay = 0.08f;   // 컷인이 빠지기 시작할 때쯤 보이게
        const int MagSlots = 10;          // 탄창에 그리는 칸 수 (더 많으면 옆에 +N)

        // 2026-11-30 사용자 요청: 마리엔 그림의 민트(리본 · 완장 · 머리끝)로 (예전 0x3FBF7F / 0x8FF0C0)
        static readonly Color Mint = CardView.MariMint;          // 테마색 (캐릭터 색, CharacterDef.Rgb와 같음)
        static readonly Color MintLight = UIKit.Hex(0xB4F4DA);  // 밝은 테마색 (빛 · 반짝이)
        static readonly Color Sky = UIKit.Hex(0xBFF3FF);        // 보호막 (보호막 숫자와 같은 색)
        static readonly Color SteamCol = UIKit.Hex(0xF4F1EA);   // 증기 흰색
        static readonly Color Violet = UIKit.Hex(0xB48CFF);     // 방호 강화 (보라 카드)

        Battle b;
        /// <summary>BattleView가 만든 직후에 넣어 줌</summary>
        public ImpactGate Gate;
        /// <summary>손패 카드 → 화면 카드 (강화 · 필살기 카드 강조 입자, 2026-11-30). BattleView가 넣어 줌</summary>
        public System.Func<CardInstance, CardView> CardOf;
        System.Func<UnitView> marien;
        System.Func<Unit, UnitView> viewOf;
        Vector2 deckPos;
        RectTransform root;

        int burstFrame = -1, burstIndex;  // 같은 프레임에 터진 캡슐 수 (긴급 의료보급 · 연쇄)
        float burstLastPop;               // 그 프레임의 마지막 캡슐이 터지는 시각 (unscaled)
        readonly Dictionary<Unit, float> lastPassive = new Dictionary<Unit, float>();
        float lastPassiveRing = -10f;

        // 방호 강화 탄창
        RectTransform mag;
        readonly List<Image> magSlots = new List<Image>();
        Text magMore;
        int lastGuard, lastExhausted;

        /// <summary>방호 강화의 남은 시간 (초, 올림). 꺼져 있으면 0</summary>
        static int GuardSeconds(Battle battle) => battle.GuardTimer > 0f ? Mathf.CeilToInt(battle.GuardTimer) : 0;

        public static MarienFx Create(RectTransform layer, Battle battle, System.Func<UnitView> marien,
            System.Func<Unit, UnitView> viewOf, Vector2 deckPos)
        {
            var root = UIKit.Rect("MarienFx", layer);
            UIKit.Stretch(root);
            var fx = root.gameObject.AddComponent<MarienFx>();
            fx.root = root;
            fx.b = battle;
            fx.marien = marien;
            fx.viewOf = viewOf;
            fx.deckPos = deckPos;
            fx.lastGuard = GuardSeconds(battle);
            fx.lastExhausted = battle.DerivativesExhausted;
            battle.CardBurst += fx.OnCapsuleBurst;
            // 패시브 십자도 회복 · 보호막이 보이는 순간에 (캡슐이 터질 때)
            battle.Healed += (u, heal, toShield) => fx.Defer(u, () => fx.OnAmplified(u, heal + toShield > 0, false));
            battle.Shielded += (u, amt) => fx.Defer(u, () => fx.OnAmplified(u, amt > 0, true));
            return fx;
        }

        static Sprite Spr(string name) => CharacterArt.Fx(Who, name);

        void Defer(Unit u, System.Action show)
        {
            if (Gate != null) Gate.Defer(u, show);
            else show();
        }

        // ───────── 위치 (SD 발바닥 기준, RosettaFx와 같음) ─────────
        static Vector2 Feet(UnitView v) => v.HomePos + new Vector2(0, -v.BodySize * 0.5f + 2f);
        static float Height(UnitView v) => v.HasArt ? v.BodySize * 1.75f : v.BodySize;
        static Vector2 Chest(UnitView v) => Feet(v) + new Vector2(0, Height(v) * 0.5f);
        static Vector2 Above(UnitView v) => v.HomePos + new Vector2(0, -v.BodySize * 0.5f + v.ArtTop + 125f);

        bool MarienAlive(out UnitView v)
        {
            v = marien?.Invoke();
            return v != null && v.Unit != null && v.Unit.Alive;
        }

        List<UnitView> AllyViews() => b.AliveAllies().Select(a => viewOf?.Invoke(a)).Where(v => v != null).ToList();

        Vector2 PartyCenter(List<UnitView> vs)
        {
            if (vs.Count == 0) return new Vector2(400, 640);
            var sum = Vector2.zero;
            foreach (var v in vs) sum += Chest(v);
            return sum / vs.Count;
        }

        // ───────── BattleView가 부름 ─────────
        /// <summary>카드를 냈거나 리더 스킬을 씀 (리더 스킬은 리더 카드로)</summary>
        public void OnCardPlayed(CardDef def)
        {
            if (def == null || def.Owner != Who || !GameSettings.FxCards) return; // 설정 [카드 이펙트: 끔]이면 카드 이펙트 없음 (타격 묶음도 받지 않음, 2026-12-01)
            var v = marien?.Invoke();
            switch (def.Id)
            {
                case "m_aid": if (v != null) StartCoroutine(Prepare(Above(v), b.IsEpiphany(def) ? 6 : 4)); break; // 2026-12-07: 카드 효과(캡슐 4 / 6장)에 맞춤 (예전 2 / 4개)
                case "m_curtain": StartCoroutine(Curtain(b.IsEpiphany(def) ? 2 : 1, Gate?.Claim())); break;
                case "m_guard": StartCoroutine(Guard()); break;
                case "m_kit": StartCoroutine(Supply(Time.frameCount, Gate?.Claim())); break;
            }
        }

        void Update()
        {
            if (b == null) return;
            UpdateMagazine();
            if (GameSettings.FxAmbient) UpdateCardAccents(); // 장식 입자: 설정 [카드 이펙트: 전체]일 때만 (2026-12-01)
        }

        // ───────── 강화 카드 · 필살기 카드 강조 (2026-11-30 사용자 요청) ─────────
        // 카스틸 강화 카드의 상시 효과처럼 손패에 있는 동안 계속: 테두리는 CardView (민트), 여기서는 카드 원화 칸 안에서
        // 민트 십자가 떠오르고 빛가루가 피어오름. 필살기(긴급 의료보급)는 더 자주 + 가끔 반짝이
        readonly Dictionary<CardView, float> accentNext = new Dictionary<CardView, float>();

        void UpdateCardAccents()
        {
            if (CardOf == null) return;
            float now = Time.unscaledTime;
            foreach (var c in b.Hand)
            {
                if (c.Def.Owner != Who) continue;
                var acc = CardView.AccentOf(c.Def, b.IsEpiphany(c.Def) && !b.IsPendingEpiphany(c.Def));
                if (acc == CardView.Accent.None) continue;
                var v = CardOf(c);
                if (v == null || (v.State != CardView.Mode.Hand && v.State != CardView.Mode.Dragging)) continue;
                bool ult = acc == CardView.Accent.MariUlt;
                bool big = v.State == CardView.Mode.Dragging || v.TargetScale > 1.05f;
                if (!accentNext.TryGetValue(v, out float next)) next = now + Random.Range(0f, 0.2f);
                if (now >= next)
                {
                    next = now + Random.Range(0.15f, 0.26f) * (ult ? 0.65f : 1f) * (big ? 0.75f : 1f);
                    StartCoroutine(CardMote(v, ult));
                }
                accentNext[v] = next;
            }
            if (accentNext.Count > 16) foreach (var k in accentNext.Keys.Where(k => k == null).ToList()) accentNext.Remove(k);
        }

        /// <summary>카드 원화 칸 아래쪽에서 민트 십자(40%) 또는 빛가루가 흔들리며 올라감. 필살기는 가끔 반짝이도</summary>
        IEnumerator CardMote(CardView v, bool ult)
        {
            if (v == null) yield break;
            var layer = v.ArcLayer();
            var sz = layer.rect.size;
            var at = new Vector2(Random.Range(12f, sz.x - 12f), Random.Range(0f, sz.y * 0.35f));
            bool cross = Random.value < (ult ? 0.5f : 0.4f);
            var img = cross ? Spawn(layer, "cross", at, Random.Range(20f, 28f) * (ult ? 1.15f : 1f)) : Glow(layer, at, Random.Range(11f, 18f), Color.clear);
            if (img == null) yield break;
            if (ult && Random.value < 0.2f)
            {
                var sp = Spawn(layer, "sparkle", new Vector2(Random.Range(16f, sz.x - 16f), Random.Range(sz.y * 0.3f, sz.y * 0.9f)), 34f);
                if (sp != null) { sp.color = new Color(MintLight.r, MintLight.g, MintLight.b, 1f); StartCoroutine(Fade(sp, 0.35f)); }
            }
            float life = Random.Range(0.7f, 1.05f), sway = Random.Range(0f, 6f);
            var col = cross ? Mint : Color.Lerp(Mint, Color.white, Random.value * 0.5f);
            Vector2 p = at;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                if (img == null || v == null) yield break;
                p += new Vector2(Mathf.Sin(sway + t * 7f) * 20f, 70f) * Time.unscaledDeltaTime;
                img.rectTransform.anchoredPosition = p;
                float s = cross ? Mathf.LerpUnclamped(0.5f, 1f, UIKit.EaseOutBack(Mathf.Clamp01(t / 0.25f))) : 1f;
                img.rectTransform.localScale = new Vector3(s, s, 1f);
                img.color = new Color(col.r, col.g, col.b, t < 0.1f ? t / 0.1f : 1f - (t - 0.1f) / (life - 0.1f));
                yield return null;
            }
            Kill(img);
        }

        // ───────── 구급 캡슐 ─────────
        void OnCapsuleBurst(CardInstance c)
        {
            if (c == null || c.Def.Owner != Who || Spr("capsule") == null || !GameSettings.FxCards) return;
            // 캡슐 효과보다 먼저 불리므로 캡슐과 같은 규칙으로 대상을 고름 (CardLibrary.CapsuleCard)
            var alive = b.AliveAllies().ToList();
            var hurt = alive.Where(a => a.Hp < a.MaxHp).OrderBy(a => a.HpRatio).FirstOrDefault();
            bool shield = hurt == null;
            var target = hurt ?? alive.OrderBy(a => a.Shield).FirstOrDefault();
            var tv = target != null ? viewOf?.Invoke(target) : null;

            if (burstFrame != Time.frameCount) { burstFrame = Time.frameCount; burstIndex = 0; }
            else burstIndex++;
            float delay = Mathf.Min(burstIndex * 0.07f, 0.6f);
            burstLastPop = Time.unscaledTime + delay + CapsuleFlight;
            StartCoroutine(CapsuleFly(tv, shield, delay, burstIndex >= 2 || GameSettings.FxLite, Gate?.Claim())); // 설정 [간단히]: 늘 가벼운 버전
        }

        const float CapsuleFlight = 0.35f;

        IEnumerator CapsuleFly(UnitView target, bool shield, float delay, bool lite, ImpactGate.Hit hit)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            Color col = shield ? Sky : MintLight;
            Vector2 from = deckPos + new Vector2(0, 95); // 뽑을 패 더미 윗변에서 튀어나옴 (더미 그림이 HUD라 그 아래는 가려짐)
            Vector2 to = target != null ? Chest(target) : from + new Vector2(80, 140);
            var cap = Spawn(root, shield ? "capsule_shield" : "capsule", from, 130f);
            if (cap == null) { hit?.ReleaseAll(); yield break; }
            StartCoroutine(RingFlash(from, col, 40f, 130f, 0.25f));

            Vector2 ctrl = (from + to) / 2f + new Vector2(Random.Range(-40f, 40f), 230f + Random.Range(0f, 60f));
            float spin0 = Random.Range(-600f, -420f), trail = 0f;
            for (float t = 0; t < CapsuleFlight; t += Time.unscaledDeltaTime)
            {
                if (cap == null) { hit?.ReleaseAll(); yield break; }
                float x = Mathf.Clamp01(t / CapsuleFlight);
                float k = x * (2f - x); // 살짝만 감속 (EaseOutCubic은 대상 위에서 머뭇거려 보였음)
                var p = Vector2.Lerp(Vector2.Lerp(from, ctrl, k), Vector2.Lerp(ctrl, to, k), k);
                cap.rectTransform.anchoredPosition = p;
                cap.rectTransform.localEulerAngles = new Vector3(0, 0, spin0 * (1f - k) + 25f);
                float s = Mathf.Lerp(0.45f, 1f, k);
                cap.rectTransform.localScale = new Vector3(s, s, 1f);
                cap.color = new Color(1, 1, 1, Mathf.Clamp01(t / 0.06f));
                trail -= Time.unscaledDeltaTime;
                if (trail <= 0f) { trail = 0.03f; StartCoroutine(Fade(Glow(root, p, 22f, new Color(col.r, col.g, col.b, 0.8f)), 0.25f)); }
                yield return null;
            }
            float ang = cap != null ? cap.rectTransform.localEulerAngles.z : 25f;
            Kill(cap);
            Pop(to, ang, shield, lite, target);
            hit?.ReleaseAll(); // "퐁" 터지는 순간 회복 · 보호막 (방호 강화 보호막도 함께)
        }

        /// <summary>캡슐이 터짐: 두 조각 + 증기 + 고리 + 회복이면 십자 · 빛가루, 보호막이면 육각 막</summary>
        void Pop(Vector2 at, float ang, bool shield, bool lite, UnitView target)
        {
            Color col = shield ? Sky : MintLight;
            string baseName = shield ? "capsule_shield" : "capsule";
            float rad = ang * Mathf.Deg2Rad;
            var up = new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad)); // 캡슐 그림의 위쪽 방향
            StartCoroutine(Half(baseName + "_top", at, up * 150f + new Vector2(-60f, 90f), ang, -220f));
            StartCoroutine(Half(baseName + "_bottom", at, -up * 70f + new Vector2(50f, 40f), ang, 160f));

            var flash = Glow(root, at, 150f, new Color(1, 1, 1, 0.9f));
            StartCoroutine(Fade(flash, 0.18f));
            int puffs = lite ? 3 : 6;
            for (int i = 0; i < puffs; i++)
            {
                float a = (i * 360f / puffs + Random.Range(-20f, 20f)) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                StartCoroutine(Puff(root, at + dir * 20f, dir * Random.Range(140f, 210f) + new Vector2(0, 40f), Random.Range(70f, 95f), 0.6f,
                    new Color(col.r, col.g, col.b, 0.85f), i * 0.012f));
            }
            StartCoroutine(Sparkle(at + new Vector2(Random.Range(-12f, 12f), 10f), lite ? 70f : 110f, 0.4f, Color.white));
            if (!lite) StartCoroutine(RingFlash(at, col, 50f, 210f, 0.35f));

            if (shield)
            {
                float size = target != null ? Height(target) * 1.25f : 160f;
                StartCoroutine(HexFlash(target != null ? Chest(target) : at, size, Sky, lite ? 0.35f : 0.5f));
            }
            else
            {
                StartCoroutine(Rise(Spawn(root, "cross", at + new Vector2(0, 20f), 54f), MintLight, 90f, 0.6f));
                if (!lite) for (int i = 0; i < 8; i++) StartCoroutine(Mote(at + new Vector2(Random.Range(-50f, 50f), Random.Range(-40f, 20f)), MintLight, i * 0.03f));
            }
        }

        IEnumerator Half(string spr, Vector2 at, Vector2 vel, float ang, float spin)
        {
            var img = Spawn(root, spr, at, 130f);
            if (img == null) yield break;
            img.rectTransform.localEulerAngles = new Vector3(0, 0, ang);
            const float life = 0.45f;
            Vector2 p = at;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                vel += new Vector2(0, -900f) * Time.unscaledDeltaTime;
                p += vel * Time.unscaledDeltaTime;
                img.rectTransform.anchoredPosition = p;
                img.rectTransform.localEulerAngles = new Vector3(0, 0, ang + spin * t);
                img.color = new Color(1, 1, 1, 1f - Mathf.Clamp01((t / life - 0.4f) / 0.6f));
                yield return null;
            }
            Kill(img);
        }

        // ───────── 응급 준비 ─────────
        IEnumerator Prepare(Vector2 at, int count)
        {
            yield return new WaitForSecondsRealtime(StartDelay);
            var glow = Glow(root, at, 300f, Color.clear);
            var caps = new Image[count];
            var home = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float off = (i - (count - 1) / 2f);
                home[i] = at + new Vector2(off * 52f, -Mathf.Abs(off) * 12f);
                caps[i] = Spawn(root, "capsule", home[i], 120f);
                if (caps[i] != null) { caps[i].color = Color.clear; caps[i].rectTransform.localEulerAngles = new Vector3(0, 0, -off * 14f); }
            }
            if (caps.All(c => c == null)) { Kill(glow); yield break; }

            const float Hold = 0.45f;
            for (float t = 0; t < Hold; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < count; i++)
                {
                    if (caps[i] == null) continue;
                    float ti = t - i * 0.06f;
                    float s = Mathf.LerpUnclamped(0.2f, 1f, UIKit.EaseOutBack(ti / 0.22f));
                    caps[i].rectTransform.localScale = new Vector3(s, s, 1f);
                    caps[i].rectTransform.anchoredPosition = home[i] + new Vector2(0, Mathf.Sin((t + i) * 9f) * 3f);
                    caps[i].color = new Color(1, 1, 1, Mathf.Clamp01(ti / 0.08f));
                }
                glow.color = new Color(Mint.r, Mint.g, Mint.b, 0.45f * Mathf.Clamp01(t / 0.15f));
                yield return null;
            }
            StartCoroutine(RingFlash(at, MintLight, 80f, 300f, 0.35f));
            StartCoroutine(Fade(glow, 0.3f));
            for (int i = 0; i < count; i++)
                if (caps[i] != null) StartCoroutine(ToDeck(caps[i], i * 0.08f, 1f));
        }

        /// <summary>떠 있는 캡슐 그림을 뽑을 패로 날려 보냄 (도착하면 초록 고리)</summary>
        IEnumerator ToDeck(Image img, float delay, float s0)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            if (img == null) yield break;
            Vector2 from = img.rectTransform.anchoredPosition;
            Vector2 mid = (from + deckPos) / 2f + new Vector2(Random.Range(-60f, 60f), 160f);
            float r0 = img.rectTransform.localEulerAngles.z, trail = 0f;
            const float dur = 0.45f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = UIKit.EaseInCubic(t / dur) * 0.6f + UIKit.EaseOutCubic(t / dur) * 0.4f;
                var p = Vector2.Lerp(Vector2.Lerp(from, mid, k), Vector2.Lerp(mid, deckPos, k), k);
                img.rectTransform.anchoredPosition = p;
                img.rectTransform.localEulerAngles = new Vector3(0, 0, r0 + 400f * k);
                float s = Mathf.Lerp(s0, 0.4f, k);
                img.rectTransform.localScale = new Vector3(s, s, 1f);
                trail -= Time.unscaledDeltaTime;
                if (trail <= 0f) { trail = 0.03f; StartCoroutine(Fade(Glow(root, p, 20f, new Color(MintLight.r, MintLight.g, MintLight.b, 0.8f)), 0.22f)); }
                yield return null;
            }
            Kill(img);
            StartCoroutine(RingFlash(deckPos, MintLight, 50f, 170f, 0.3f));
        }

        // ───────── 방열 커튼 ─────────
        IEnumerator Curtain(int capsules, ImpactGate.Hit hit)
        {
            yield return new WaitForSecondsRealtime(StartDelay);
            var allies = AllyViews();
            if (allies.Count == 0) { hit?.ReleaseAll(); yield break; }
            float maxX = allies.Max(v => v.HomePos.x + v.BodySize * 0.5f);
            float floorY = allies.Min(v => Feet(v).y), topY = allies.Max(v => Feet(v).y + Height(v));
            var spr = Spr("curtain");
            if (spr == null) { hit?.ReleaseAll(); yield break; }

            // 파티 오른쪽(적 쪽)에 세로 증기 커튼 2겹: 위에 매달린 봉에서 아래로 펼쳐짐
            float h = topY - floorY + 160f;
            Vector2 topPos = new Vector2(maxX + 70f, floorY + h - 40f);
            var holder = UIKit.Rect("Curtain", root);
            UIKit.Place(holder, topPos, new Vector2(220f, h), new Vector2(0.5f, 1f));
            var back = UIKit.Img("Back", holder, spr, Color.clear);
            UIKit.Stretch(back.rectTransform, -30f);
            var front = UIKit.Img("Front", holder, spr, Color.clear);
            UIKit.Stretch(front.rectTransform);
            var rod = Glow(root, topPos, 260f, Color.clear);
            rod.rectTransform.sizeDelta = new Vector2(300f, 40f);

            const float Total = 1.4f;
            bool shielded = false, sent = false;
            for (float t = 0; t < Total; t += Time.unscaledDeltaTime)
            {
                float open = UIKit.EaseOutCubic(t / 0.35f);
                float fade = t > 1.0f ? 1f - (t - 1.0f) / 0.4f : 1f;
                holder.localScale = new Vector3(1f + 0.04f * Mathf.Sin(t * 7f), open, 1f);
                front.color = new Color(Sky.r, Sky.g, Sky.b, 0.6f * fade);
                back.color = new Color(1, 1, 1, 0.22f * fade);
                back.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(t * 5f) * 8f, 0);
                rod.color = new Color(Sky.r, Sky.g, Sky.b, 0.7f * fade);
                if (!shielded && t >= 0.3f)
                {
                    shielded = true;
                    for (int i = 0; i < allies.Count; i++)
                    {
                        StartCoroutine(HexFlash(Chest(allies[i]), Height(allies[i]) * 1.35f, Sky, 0.6f, i * 0.05f));
                        StartCoroutine(ImpactGate.ReleaseAfter(hit, allies[i].Unit, i * 0.05f)); // 육각 막이 펼쳐지는 순간 보호막
                    }
                    StartCoroutine(ImpactGate.ReleaseAllAfter(hit, allies.Count * 0.05f));
                    for (int i = 0; i < 5; i++)
                        StartCoroutine(Puff(root, new Vector2(topPos.x + Random.Range(-60f, 60f), floorY + 10f),
                            new Vector2(Random.Range(-120f, 40f), Random.Range(20f, 60f)), Random.Range(90f, 120f), 0.8f, new Color(SteamCol.r, SteamCol.g, SteamCol.b, 0.7f), i * 0.04f));
                }
                if (!sent && t >= 0.7f)
                {
                    sent = true;
                    for (int i = 0; i < capsules; i++)
                    {
                        var cap = Spawn(root, "capsule", new Vector2(topPos.x, floorY + h * 0.5f + i * 30f), 110f);
                        if (cap != null) StartCoroutine(ToDeck(cap, i * 0.08f, 1f));
                    }
                }
                yield return null;
            }
            Destroy(holder.gameObject);
            Kill(rod);
            hit?.ReleaseAll();
        }

        // ───────── 방호 강화 ─────────
        IEnumerator Guard()
        {
            yield return new WaitForSecondsRealtime(StartDelay);
            var allies = AllyViews();
            Vector2 c = PartyCenter(allies);
            float spread = allies.Count > 0 ? allies.Max(v => Mathf.Abs(v.HomePos.x - c.x)) * 2f + 260f : 420f;
            StartCoroutine(RingFlash(c, Violet, 120f, spread * 0.95f, 0.5f));
            StartCoroutine(HexFlash(c, spread * 0.85f, Sky, 1.0f, 0f, 0.5f)); // 파티 전체를 덮는 큰 막은 옅게
            for (int i = 0; i < allies.Count; i++)
                StartCoroutine(HexFlash(Chest(allies[i]), Height(allies[i]) * 1.3f, Violet, 0.5f, 0.25f + i * 0.05f));
        }

        void UpdateMagazine()
        {
            // 2026-12-05: 방호 강화가 횟수제 → 시간제. 탄창 한 칸 = 남은 1초 (올림), 1초마다 한 칸씩 빠짐
            int g = GuardSeconds(b);
            var mv = marien?.Invoke(); // 마리엔이 쓰러져도 방호 강화는 남은 시간 동안 계속 발동하므로 탄창도 그대로 보임
            if (g < lastGuard && mag != null)
            {
                // 한 칸씩 빠짐: 빠진 칸 자리에서 반짝
                for (int i = g; i < Mathf.Min(lastGuard, MagSlots); i++)
                    if (i < magSlots.Count && magSlots[i] != null) StartCoroutine(SlotOut(magSlots[i]));
            }
            // 지속 중에 파생 카드가 소멸하면 (보호막 발동) 아군마다 얇은 막
            if (b.DerivativesExhausted != lastExhausted)
            {
                if (b.DerivativesExhausted > lastExhausted && b.GuardTimer > 0f && GameSettings.FxCards)
                    foreach (var v in AllyViews()) StartCoroutine(HexFlash(Chest(v), Height(v) * 1.2f, Sky, 0.35f));
                lastExhausted = b.DerivativesExhausted;
            }
            if (g != lastGuard || (mag != null) != (g > 0 && mv != null)) BuildMagazine(g, mv, g > lastGuard);
            lastGuard = g;
            if (mag != null && magMore != null) magMore.text = g > MagSlots ? $"+{g - MagSlots}" : "";
        }

        /// <summary>마리엔 상태 글자 아래에 남은 시간(초)만큼 세운 캡슐 탄창. 칸이 바뀔 때마다 다시 만듦</summary>
        void BuildMagazine(int count, UnitView mv, bool grew)
        {
            var spr = Spr("capsule");
            if (mag != null) { Destroy(mag.gameObject); mag = null; }
            magSlots.Clear();
            if (count <= 0 || mv == null || spr == null) return;
            int n = Mathf.Min(count, MagSlots);
            const float Step = 15f;
            Vector2 at = mv.GaugeAnchor;
            mag = UIKit.Rect("GuardMagazine", root);
            UIKit.Place(mag, at, new Vector2(Step * MagSlots + 40f, 40f));
            var bg = UIKit.Img("Bg", mag, UIKit.Glow, new Color(Violet.r, Violet.g, Violet.b, 0.35f));
            UIKit.Place(bg.rectTransform, new Vector2((Step * MagSlots + 40f) / 2f, 20f), new Vector2(Step * n + 50f, 46f));
            float x0 = (Step * MagSlots + 40f) / 2f - Step * (n - 1) / 2f;
            for (int i = 0; i < n; i++)
            {
                var img = UIKit.Img("Slot", mag, spr, Color.white);
                UIKit.Place(img.rectTransform, new Vector2(x0 + i * Step, 20f), new Vector2(44f, 44f));
                img.preserveAspect = true;
                img.raycastTarget = false;
                magSlots.Add(img);
                if (grew && i >= lastGuard) StartCoroutine(SlotIn(img, (i - lastGuard) * 0.04f));
            }
            magMore = UIKit.Label("More", mag, "", UIKit.FontSize(15, UIKit.TypeStyle.Caption2), Sky, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Place(magMore.rectTransform, new Vector2(x0 + n * Step + 22f + (MobileUI.Active ? 16f : 0f), 20f), new Vector2(MobileUI.Active ? 92f : 60f, MobileUI.Active ? 36f : 20f));
            magMore.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.AddOutline(magMore, new Color(0, 0, 0, 0.9f), 1f);
            bg.raycastTarget = magMore.raycastTarget = false;
        }

        IEnumerator SlotIn(Image img, float delay)
        {
            if (img == null) yield break;
            var home = img.rectTransform.anchoredPosition;
            img.color = Color.clear;
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            for (float t = 0; t < 0.25f; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = t / 0.25f;
                img.rectTransform.anchoredPosition = home + new Vector2(0, 30f * (1f - UIKit.EaseOutCubic(k)));
                img.color = new Color(1, 1, 1, k);
                yield return null;
            }
            if (img != null) { img.rectTransform.anchoredPosition = home; img.color = Color.white; }
        }

        IEnumerator SlotOut(Image slot)
        {
            // 탄창은 곧 다시 만들어지니 같은 자리에 따로 띄움
            Vector2 at = mag.anchoredPosition - mag.sizeDelta * 0.5f + slot.rectTransform.anchoredPosition; // 탄창은 가운데 기준, 칸은 탄창 왼쪽 아래 기준
            var ghost = Spawn(root, "capsule", at, 44f);
            StartCoroutine(Sparkle(at, 50f, 0.3f, Sky));
            if (ghost == null) yield break;
            for (float t = 0; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                if (ghost == null) yield break;
                float k = t / 0.35f;
                ghost.rectTransform.anchoredPosition = at + new Vector2(0, 40f * k);
                float s = 1f + 0.4f * k;
                ghost.rectTransform.localScale = new Vector3(s, s, 1f);
                ghost.color = new Color(1, 1, 1, 1f - k);
                yield return null;
            }
            Kill(ghost);
        }

        // ───────── 긴급 의료보급 (필살기 · 리더 스킬) ─────────
        IEnumerator Supply(int frame, ImpactGate.Hit hit)
        {
            yield return null; // 카드 효과(캡슐 가져오기)가 끝난 다음 프레임에 판단
            bool capsules = burstFrame == frame;
            int capsuleCount = capsules ? burstIndex + 1 : 0; // 이번에 가져와 터뜨린 구급 캡슐 수 (녹십자 수, 2026-11-30)
            var allies = AllyViews();
            Vector2 c = PartyCenter(allies);
            if (capsules)
            {
                float wait = burstLastPop - Time.unscaledTime;
                if (wait > 0f) yield return new WaitForSecondsRealtime(wait);
                StartCoroutine(Pillar(c, allies, capsuleCount));
                hit?.ReleaseAll(); // 캡슐마다 따로 보였고, 남은 것(있다면)은 빛기둥과 함께
            }
            else
            {
                yield return new WaitForSecondsRealtime(StartDelay);
                StartCoroutine(Crate(c + new Vector2(0, 120f), allies, hit));
            }
        }

        /// <summary>
        /// 파티 위에 큰 십자 빛기둥 + 바닥 문양 (캡슐을 다 터뜨린 마무리).
        /// 2026-11-30 사용자 요청: 뽑을 패에서 가져온 구급 캡슐이 많을수록 녹십자가 많이 — 캡슐 1개마다 민트 십자 1개가 파티 둘레에서 떠오름 (24개까지),
        /// 가운데 큰 십자도 커짐 (10개까지). 4개 이상이면 아군마다 큰 십자, 8개 이상이면 위에서 십자 비, 12개 이상이면 빛기둥 둘레를 도는 십자 고리
        /// </summary>
        IEnumerator Pillar(Vector2 c, List<UnitView> allies, int capsules)
        {
            int n = Mathf.Clamp(capsules, 1, 24);
            float big = 1f + 0.05f * Mathf.Min(capsules, 10);
            for (int i = 0; i < n; i++)
            {
                float a = (i * 137.5f + Random.Range(-10f, 10f)) * Mathf.Deg2Rad; // 고르게 흩어지게 (황금각)
                float r = Random.Range(90f, 260f + 6f * n);
                var at = c + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.45f - 40f);
                StartCoroutine(Rise(Spawn(root, "cross", at, Random.Range(40f, 60f)), i % 3 == 0 ? MintLight : Mint, Random.Range(90f, 150f), 0.75f, Mathf.Min(i * 0.035f, 0.5f)));
            }
            if (capsules >= 4)
                for (int i = 0; i < allies.Count; i++)
                    StartCoroutine(Rise(Spawn(root, "cross", Chest(allies[i]) + new Vector2(0, Height(allies[i]) * 0.35f), 84f), Mint, 120f, 0.8f, 0.15f + i * 0.06f));
            if (capsules >= 8)
                for (int i = 0; i < 10; i++)
                    StartCoroutine(CrossFall(c + new Vector2(Random.Range(-300f, 300f), Random.Range(260f, 380f)), 0.1f + i * 0.05f));
            if (capsules >= 12) StartCoroutine(CrossOrbit(c + new Vector2(0, 60f), 1.1f));
            float floorY = allies.Count > 0 ? allies.Min(v => Feet(v).y) : c.y - 100f;
            StartCoroutine(FloorRing(new Vector2(c.x, floorY), 520f, Mint, 1.0f));
            var beam = Glow(root, c, 10f, Color.clear);
            var cross = Spawn(root, "cross", c + new Vector2(0, 60f), 170f * big);
            StartCoroutine(RingFlash(c, MintLight, 150f, 560f, 0.5f));
            for (int i = 0; i < 14; i++) StartCoroutine(Mote(c + new Vector2(Random.Range(-220f, 220f), Random.Range(-80f, 200f)), MintLight, i * 0.03f));
            const float Total = 1.1f;
            for (float t = 0; t < Total; t += Time.unscaledDeltaTime)
            {
                float fade = t > 0.7f ? 1f - (t - 0.7f) / 0.4f : Mathf.Clamp01(t / 0.1f);
                beam.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(60f, 240f, UIKit.EaseOutCubic(t / 0.3f)), 900f);
                beam.color = new Color(MintLight.r, MintLight.g, MintLight.b, 0.55f * fade);
                if (cross != null)
                {
                    float s = Mathf.LerpUnclamped(0.3f, 1f, UIKit.EaseOutBack(t / 0.3f));
                    cross.rectTransform.localScale = new Vector3(s, s, 1f);
                    cross.rectTransform.anchoredPosition = c + new Vector2(0, 60f + 50f * t);
                    cross.color = new Color(MintLight.r, MintLight.g, MintLight.b, fade);
                }
                yield return null;
            }
            Kill(beam, cross);
        }

        /// <summary>캡슐이 없을 때: 보급 상자가 증기를 뿜으며 내려와 터지고 아군마다 초록 반짝이 · 십자</summary>
        IEnumerator Crate(Vector2 at, List<UnitView> allies, ImpactGate.Hit hit)
        {
            var box = Spawn(root, "supply_crate", at + new Vector2(0, 420f), 170f);
            if (box == null) { hit?.ReleaseAll(); yield break; }
            const float Drop = 0.4f;
            float puff = 0f;
            for (float t = 0; t < Drop; t += Time.unscaledDeltaTime)
            {
                float k = UIKit.EaseOutCubic(t / Drop);
                var p = at + new Vector2(0, 420f * (1f - k));
                box.rectTransform.anchoredPosition = p;
                box.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 18f) * 6f * (1f - k));
                box.color = new Color(1, 1, 1, Mathf.Clamp01(t / 0.1f));
                puff -= Time.unscaledDeltaTime;
                if (puff <= 0f)
                {
                    puff = 0.06f;
                    StartCoroutine(Puff(root, p + new Vector2(Random.Range(-60f, 60f), 70f), new Vector2(Random.Range(-40f, 40f), 120f), 80f, 0.5f, new Color(SteamCol.r, SteamCol.g, SteamCol.b, 0.7f)));
                }
                yield return null;
            }
            // 착지 후 살짝 눌렸다가 터짐
            for (float t = 0; t < 0.18f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.18f;
                box.rectTransform.localScale = new Vector3(1f + 0.12f * Mathf.Sin(k * Mathf.PI), 1f - 0.12f * Mathf.Sin(k * Mathf.PI), 1f);
                yield return null;
            }
            StartCoroutine(RingFlash(at, MintLight, 120f, 460f, 0.45f));
            StartCoroutine(Sparkle(at, 160f, 0.45f, Color.white));
            for (int i = 0; i < 8; i++)
            {
                float a = (i * 45f + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                StartCoroutine(Puff(root, at + dir * 40f, dir * Random.Range(180f, 260f), Random.Range(100f, 130f), 0.7f, new Color(MintLight.r, MintLight.g, MintLight.b, 0.8f), i * 0.01f));
            }
            for (int i = 0; i < allies.Count; i++)
            {
                var v = allies[i];
                StartCoroutine(Rise(Spawn(root, "cross", Chest(v) + new Vector2(0, 20f), 60f), MintLight, 100f, 0.7f, 0.15f + i * 0.05f));
                StartCoroutine(HexFlash(Chest(v), Height(v) * 1.25f, Sky, 0.5f, 0.2f + i * 0.05f));
                for (int j = 0; j < 6; j++) StartCoroutine(Rain(Chest(v) + new Vector2(Random.Range(-50f, 50f), Height(v) * 0.6f + Random.Range(0f, 80f)), 0.1f + j * 0.05f));
                StartCoroutine(ImpactGate.ReleaseAfter(hit, v.Unit, 0.15f + i * 0.05f)); // 십자가 떠오르는 순간 회복 · 보호막
            }
            StartCoroutine(ImpactGate.ReleaseAllAfter(hit, 0.2f + allies.Count * 0.05f));
            for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                if (box == null) yield break;
                float k = t / 0.3f;
                float s = 1f + 0.5f * k;
                box.rectTransform.localScale = new Vector3(s, s, 1f);
                box.color = new Color(1, 1, 1, 1f - k);
                yield return null;
            }
            Kill(box);
        }

        // ───────── 패시브: 증기식 치유증폭 ─────────
        void OnAmplified(Unit u, bool any, bool shield)
        {
            if (!any || u == null || u.IsEnemy || !GameSettings.FxCards || !MarienAlive(out var mv)) return;
            float now = Time.unscaledTime;
            if (lastPassive.TryGetValue(u, out var last) && now - last < 0.25f) return;
            lastPassive[u] = now;
            var v = viewOf?.Invoke(u);
            if (v == null) return;
            var at = Chest(v) + new Vector2(v.BodySize * 0.45f + Random.Range(0f, 10f), Height(v) * 0.2f);
            StartCoroutine(Rise(Spawn(root, "cross", at, 26f), shield ? Sky : MintLight, 55f, 0.55f));
            if (now - lastPassiveRing >= 1f)
            {
                lastPassiveRing = now;
                StartCoroutine(FloorRing(Feet(mv), 190f, Mint, 0.9f));
            }
        }

        /// <summary>위에서 떨어지며 도는 민트 십자 (긴급 의료보급 캡슐 8개 이상)</summary>
        IEnumerator CrossFall(Vector2 at, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var img = Spawn(root, "cross", at, Random.Range(30f, 46f));
            if (img == null) yield break;
            float life = Random.Range(0.6f, 0.85f), spin = Random.Range(-160f, 160f);
            Vector2 p = at;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                p += new Vector2(0, -260f) * Time.unscaledDeltaTime;
                img.rectTransform.anchoredPosition = p;
                img.rectTransform.localEulerAngles = new Vector3(0, 0, spin * t);
                img.color = new Color(Mint.r, Mint.g, Mint.b, t < 0.1f ? t / 0.1f : 1f - (t - 0.1f) / (life - 0.1f));
                yield return null;
            }
            Kill(img);
        }

        /// <summary>빛기둥 둘레를 납작하게 도는 십자 8개 (긴급 의료보급 캡슐 12개 이상)</summary>
        IEnumerator CrossOrbit(Vector2 c, float dur)
        {
            const int N = 8;
            var imgs = new Image[N];
            for (int i = 0; i < N; i++) imgs[i] = Spawn(root, "cross", c, 52f);
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = t / dur;
                float fade = k < 0.15f ? k / 0.15f : k > 0.7f ? 1f - (k - 0.7f) / 0.3f : 1f;
                float r = Mathf.Lerp(120f, 260f, UIKit.EaseOutCubic(k));
                for (int i = 0; i < N; i++)
                {
                    if (imgs[i] == null) continue;
                    float a = (i * 360f / N + 160f * t) * Mathf.Deg2Rad;
                    imgs[i].rectTransform.anchoredPosition = c + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.35f + 40f * k);
                    imgs[i].color = new Color(MintLight.r, MintLight.g, MintLight.b, fade * (0.7f + 0.3f * Mathf.Sin(a)));
                }
                yield return null;
            }
            Kill(imgs);
        }

        // ───────── 공통 ─────────
        Image Spawn(Transform parent, string name, Vector2 pos, float size)
        {
            var s = Spr(name);
            if (s == null) return null;
            var img = UIKit.Img("Fx_" + name, parent, s, Color.white);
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

        IEnumerator RingFlash(Vector2 at, Color col, float from, float to, float dur)
        {
            var img = UIKit.Img("RingFlash", root, UIKit.Ring, col);
            img.raycastTarget = false;
            UIKit.Place(img.rectTransform, at, new Vector2(from, from));
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = t / dur;
                float s = Mathf.Lerp(from, to, UIKit.EaseOutCubic(k));
                img.rectTransform.sizeDelta = new Vector2(s, s);
                img.color = new Color(col.r, col.g, col.b, 1f - k);
                yield return null;
            }
            Destroy(img.gameObject);
        }

        /// <summary>육각 막이 번쩍 펼쳐졌다 사라짐</summary>
        IEnumerator HexFlash(Vector2 at, float size, Color col, float dur, float delay = 0f, float alpha = 0.9f)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var img = Spawn(root, "hex_shield", at, size);
            if (img == null) yield break;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = t / dur;
                float s = Mathf.LerpUnclamped(0.75f, 1f, UIKit.EaseOutBack(Mathf.Clamp01(k / 0.35f)));
                img.rectTransform.localScale = new Vector3(s, s, 1f);
                float a = k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f;
                img.color = new Color(col.r, col.g, col.b, alpha * a);
                yield return null;
            }
            Kill(img);
        }

        IEnumerator Sparkle(Vector2 at, float size, float dur, Color col)
        {
            var img = Spawn(root, "sparkle", at, size);
            if (img == null) yield break;
            float rot = Random.Range(-15f, 15f);
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = t / dur;
                float s = k < 0.3f ? Mathf.Lerp(0.2f, 1.1f, k / 0.3f) : Mathf.Lerp(1.1f, 0.3f, (k - 0.3f) / 0.7f);
                img.rectTransform.localScale = new Vector3(s, s, 1f);
                img.rectTransform.localEulerAngles = new Vector3(0, 0, rot + 90f * t);
                img.color = new Color(col.r, col.g, col.b, k < 0.3f ? 1f : 1f - (k - 0.3f) / 0.7f);
                yield return null;
            }
            Kill(img);
        }

        /// <summary>그림 하나를 위로 띄우며 사라지게 (십자 등). img는 Spawn 결과 (null이면 건너뜀)</summary>
        IEnumerator Rise(Image img, Color col, float dist, float dur, float delay = 0f)
        {
            if (img == null) yield break;
            img.color = Color.clear;
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            if (img == null) yield break;
            Vector2 from = img.rectTransform.anchoredPosition;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                float k = t / dur;
                img.rectTransform.anchoredPosition = from + new Vector2(0, dist * UIKit.EaseOutCubic(k));
                float s = Mathf.LerpUnclamped(0.4f, 1f, UIKit.EaseOutBack(Mathf.Clamp01(k / 0.3f)));
                img.rectTransform.localScale = new Vector3(s, s, 1f);
                img.color = new Color(col.r, col.g, col.b, k < 0.5f ? 1f : 1f - (k - 0.5f) / 0.5f);
                yield return null;
            }
            Kill(img);
        }

        /// <summary>천천히 떠오르는 빛가루 (치유)</summary>
        IEnumerator Mote(Vector2 at, Color col, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var img = Glow(root, at, Random.Range(10f, 18f), col);
            float life = Random.Range(0.5f, 0.8f), sway = Random.Range(0f, 6f);
            Vector2 p = at;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                p += new Vector2(Mathf.Sin(sway + t * 8f) * 30f, 110f) * Time.unscaledDeltaTime;
                img.rectTransform.anchoredPosition = p;
                img.color = new Color(col.r, col.g, col.b, 1f - t / life);
                yield return null;
            }
            Kill(img);
        }

        /// <summary>위에서 내려오는 초록 반짝이 (보급 상자)</summary>
        IEnumerator Rain(Vector2 at, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var img = Spawn(root, "sparkle", at, Random.Range(26f, 40f));
            if (img == null) yield break;
            float life = Random.Range(0.6f, 0.9f);
            Vector2 p = at;
            for (float t = 0; t < life; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                p += new Vector2(0, -170f) * Time.unscaledDeltaTime;
                img.rectTransform.anchoredPosition = p;
                img.rectTransform.localEulerAngles = new Vector3(0, 0, 120f * t);
                img.color = new Color(MintLight.r, MintLight.g, MintLight.b, t < 0.1f ? t / 0.1f : 1f - (t - 0.1f) / (life - 0.1f));
                yield return null;
            }
            Kill(img);
        }

        /// <summary>발밑에 납작하게 퍼지는 치유 문양 (납작한 부모 안에서 돌려서 원근이 유지되게)</summary>
        IEnumerator FloorRing(Vector2 at, float size, Color col, float dur)
        {
            var spr = Spr("heal_ring");
            if (spr == null) yield break;
            var holder = UIKit.Rect("HealRing", root);
            UIKit.Place(holder, at, new Vector2(size, size));
            var ring = UIKit.Img("Ring", holder, spr, Color.clear);
            ring.raycastTarget = false;
            UIKit.Stretch(ring.rectTransform);
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = t / dur;
                float s = Mathf.Lerp(0.5f, 1.2f, UIKit.EaseOutCubic(k));
                holder.localScale = new Vector3(s, s * 0.32f, 1f);
                ring.rectTransform.localEulerAngles = new Vector3(0, 0, 60f * t);
                ring.color = new Color(col.r, col.g, col.b, 0.75f * (k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f));
                yield return null;
            }
            Destroy(holder.gameObject);
        }

        /// <summary>증기 한 뭉치: 커지면서 떠오르고 사라짐 (그림은 로제타 증기를 복사한 흰 증기, 색을 입혀 씀)</summary>
        IEnumerator Puff(Transform parent, Vector2 pos, Vector2 vel, float size, float life, Color col, float delay = 0f)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var spr = Spr("steam_" + Random.Range(1, 4));
            if (spr == null || parent == null) yield break;
            var img = UIKit.Img("Steam", parent, spr, Color.clear);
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
