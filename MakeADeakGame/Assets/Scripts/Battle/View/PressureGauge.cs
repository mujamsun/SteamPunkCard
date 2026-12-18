using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>압력계의 바늘 색 · 김: 그 카드의 코스트가 원래보다 올랐음(Up, 빨강) · 싸졌음(Down, 초록)</summary>
    public enum GaugeTint { None, Up, Down }

    /// <summary>
    /// 코스트 압력계 (2026-12-09 사용자 요청: 코스트를 칸으로 구분한 압력계로, 덱의 왼쪽에).
    /// 아래가 열린 240° 호를 코스트 칸 수만큼 나눠서 왼쪽 아래(8시)부터 시계 방향으로 한 칸씩 차오르고, 바늘이 지금 값을 가리킴.
    /// 가운데 아래에 큰 숫자 "7 / 15", 계기 아래 한 줄(회복 속도 · 과압 안내)은 RateText.
    /// - Set(cost, cap): 매 프레임 불러도 됨. cap 이상이면 과압 (호 · 숫자가 주황, 뒤에서 불빛이 맥동, 바늘이 끝에서 떪)
    /// - Preview(spend): 집은 카드의 코스트만큼 호의 끝을 흐리게 (쓰고 남을 양이 보임). 0이면 끔
    /// - Kick(strength): 바늘을 툭 침 (+ 오른쪽으로, 코스트를 얻었을 때 / - 왼쪽으로, 썼을 때). 용수철처럼 되돌아옴
    /// - Pulse(color): 테에서 고리가 번쩍 퍼짐
    /// - CellPos(i) · ValuePos(cost) · Center: 부모(붙인 층) 좌표. 이펙트(코스트 구슬 등)가 날아갈 곳
    /// 전투 화면에 하나만 있고 Current로 찾음 (캐릭터 이펙트가 BattleView를 거치지 않고 건드릴 수 있게)
    ///
    /// 2026-12-11 사용자 요청: 카드의 코스트 원도 같은 압력계 (CreateMini, 작은 모드). 큰 압력계와 카드의 작은 압력계가 같은 네 가지로 반응함
    /// - Preview(spend): 그 카드가 쓸 양만큼 호의 끝이 붉게 (평소 모습)
    /// - SetBlocked(true): 코스트가 모자람 → 모든 칸이 붉음 (찬 칸은 밝은 빨강, 빈 칸은 어두운 빨강)
    /// - SetTint(Up): 코스트가 오른 카드 → 바늘이 빨강 + 붉은 김이 조금씩 끝없이 나옴
    /// - SetTint(Down): 코스트가 싸진 카드 → 바늘이 초록 + 초록 김
    /// 작은 모드는 Current가 되지 않음.
    /// 2026-12-13 사용자 요청: 작은 모드에는 숫자가 없음 (압력계만). 큰 압력계를 그대로 줄인 모양 = 호 · 칸 · 가운데 축에서 뻗는 바늘
    /// </summary>
    public sealed class PressureGauge : MonoBehaviour
    {
        public static PressureGauge Current { get; private set; }

        const float Sweep = 240f, StartPhi = 60f; // 6시에서 시계 방향으로 60° (8시)부터 240°
        const float ArcIn = 0.60f, ArcOut = 0.82f;
        const float MiniArcIn = 0.50f, MiniArcOut = 0.90f; // 작은 모드: 눈금 · 숫자가 없어서 호를 테 쪽으로 붙이고 굵게 (칸이 곧 코스트 표시)

        static readonly Color SpendColor = new Color(SteamKit.Signal.r, SteamKit.Signal.g, SteamKit.Signal.b, 0.85f);
        static readonly Color BlockedFill = UIKit.Hex(0xF04A3A), BlockedTrack = UIKit.Hex(0x5E1D17);
        /// <summary>코스트가 오른 카드 = 빨강, 싸진 카드 = 초록 (바늘 · 카드의 증감 표시가 같이 씀)</summary>
        public static readonly Color NeedleUp = UIKit.Hex(0xFF5546), NeedleDown = UIKit.Hex(0x5CF08A);
        static readonly Color SteamUp = UIKit.Hex(0xE2463A), SteamDown = UIKit.Hex(0x46D474);

        RectTransform root, needleRt;
        Image fill, spendFill, track, bezel, needleImg, glow, pulse;
        Text valueText, capText;
        public Text RateText { get; private set; }
        public RectTransform Root => root;
        int cells;
        float size, shown = -1f, target, velocity, needleT, spend, pulseT = 1f, arcIn = ArcIn, arcOut = ArcOut;
        bool over, mini, blocked;
        GaugeTint tint;
        Color pulseColor;

        /// <summary>계기 지름</summary>
        public float Size => size;
        /// <summary>계기 가운데 (부모 좌표)</summary>
        public Vector2 Center => root.anchoredPosition;
        /// <summary>지금 보여 주는 값의 호 위 자리 (부모 좌표)</summary>
        public Vector2 NeedleTip => ValuePos(needleT * cells);

        /// <summary>
        /// center = 부모의 좌하단 기준 계기 가운데, diameter = 지름, cells = 코스트 칸 수 (BattleConfig.CostSoftCap).
        /// 계기 아래 diameter × 0.16 높이에 안내 한 줄(RateText)이 붙으므로 그 아래로는 다른 것을 놓지 않거나 간격을 둘 것
        /// </summary>
        public static PressureGauge Create(Transform parent, Vector2 center, float diameter, int cells)
        {
            var rt = UIKit.Rect("PressureGauge", parent);
            UIKit.Place(rt, center, new Vector2(diameter, diameter));
            var g = rt.gameObject.AddComponent<PressureGauge>();
            g.root = rt;
            g.size = diameter;
            g.cells = Mathf.Max(1, cells);
            g.Build();
            Current = g;
            return g;
        }

        /// <summary>
        /// 카드의 코스트 원 자리에 박는 작은 압력계 (2026-12-11). 큰 압력계와 같은 호 · 칸 · 바늘, 눈금 숫자 · 안내 줄은 없음.
        /// 숫자는 없음 (2026-12-13 사용자 요청: 압력계만): 붉은 칸 수가 이 카드의 코스트. 바늘은 가운데 축에서 뻗어 지금 코스트를 가리킴. Current는 바뀌지 않음
        /// </summary>
        public static PressureGauge CreateMini(Transform parent, Vector2 center, float diameter, int cells)
        {
            var rt = UIKit.Rect("CostGauge", parent);
            UIKit.Place(rt, center, new Vector2(diameter, diameter));
            var g = rt.gameObject.AddComponent<PressureGauge>();
            g.root = rt;
            g.size = diameter;
            g.cells = Mathf.Max(1, cells);
            g.mini = true;
            g.arcIn = MiniArcIn; g.arcOut = MiniArcOut;
            g.BuildMini();
            return g;
        }

        void OnDestroy() { if (Current == this) Current = null; }

        static Sprite miniNeedle;

        /// <summary>작은 압력계의 바늘: 위를 가리키는 뾰족한 세모 (밑변이 가운데 쪽). 작은 크기에서도 색(빨강 · 초록)이 보이게 큰 바늘보다 굵음</summary>
        static Sprite MiniNeedle
        {
            get
            {
                if (miniNeedle != null) return miniNeedle;
                const int w = 32, h = 64;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float u = Mathf.Abs(x + 0.5f - w * 0.5f), v = (y + 0.5f) / h;
                        float half = Mathf.Lerp(w * 0.5f - 1f, 1.2f, v); // 아래는 넓고 위는 뾰족
                        float a = Mathf.Clamp01(half - u + 0.5f) * Mathf.Clamp01(y + 0.5f) * Mathf.Clamp01(h - 0.5f - y);
                        px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                tex.SetPixels32(px); tex.Apply();
                return miniNeedle = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f));
            }
        }

        void BuildMini()
        {
            float D = size, R = D * 0.5f;
            var face = UIKit.Img("Face", root, UIKit.Circle, SteamKit.Soot);
            UIKit.Stretch(face.rectTransform);

            var arc = SteamKit.ArcSprite(128, MiniArcIn, MiniArcOut, Sweep, cells, 3.4f);
            track = UIKit.Img("Track", root, arc, SteamKit.Track);
            SetupArc(track, false);
            spendFill = UIKit.Img("Spend", root, arc, SpendColor);
            SetupArc(spendFill, true);
            fill = UIKit.Img("Fill", root, arc, SteamKit.Brass);
            SetupArc(fill, true);

            bezel = UIKit.Img("Bezel", root, SteamKit.Bezel, SteamKit.BrassHi);
            UIKit.Stretch(bezel.rectTransform, -1f);

            pulse = UIKit.Img("Pulse", root, UIKit.RingThin, Color.clear);
            UIKit.Place(pulse.rectTransform, new Vector2(R, R), new Vector2(D, D));

            // 바늘: 가운데 축에서 호까지 뻗는 뾰족한 침 (큰 압력계와 같은 모양, 2026-12-13: 가운데 숫자가 없어져서 온전한 바늘).
            // 어두운 밑침 위에 색 침 (붉은 칸 위의 붉은 바늘도 보이게)
            const float len = 0.44f, tail = 0.12f, edge = 0.025f; // 지름 비율: 길이 len, 그중 tail만큼은 축 뒤로, 밑침이 edge만큼 더 큼
            var under = UIKit.Img("Needle", root, MiniNeedle, new Color(0.03f, 0.02f, 0.02f, 0.95f));
            needleRt = under.rectTransform;
            needleRt.anchorMin = needleRt.anchorMax = Vector2.zero;
            needleRt.pivot = new Vector2(0.5f, tail);
            needleRt.sizeDelta = new Vector2(D * (0.13f + edge * 2f), D * len);
            needleRt.anchoredPosition = new Vector2(R, R);
            needleImg = UIKit.Img("Blade", needleRt, MiniNeedle, SteamKit.Ink);
            UIKit.Stretch(needleImg.rectTransform, D * edge);
            var hub = UIKit.Img("Hub", root, UIKit.Circle, SteamKit.Brass);
            UIKit.Place(hub.rectTransform, new Vector2(R, R), new Vector2(D * 0.2f, D * 0.2f));
            var hubPin = UIKit.Img("HubPin", root, UIKit.Circle, SteamKit.OnBrass);
            UIKit.Place(hubPin.rectTransform, new Vector2(R, R), new Vector2(D * 0.07f, D * 0.07f));
            SetNeedle(0f);
        }

        void Build()
        {
            float D = size, R = D * 0.5f;
            glow = UIKit.Img("Glow", root, UIKit.Glow, new Color(1f, 0.45f, 0.1f, 0f));
            UIKit.Place(glow.rectTransform, new Vector2(R, R), new Vector2(D * 1.5f, D * 1.5f));

            var face = UIKit.Img("Face", root, UIKit.Circle, new Color(SteamKit.Soot.r, SteamKit.Soot.g, SteamKit.Soot.b, 0.94f));
            UIKit.Stretch(face.rectTransform, D * 0.02f);

            // 호: 궤도(어두움) → 쓸 양(흐림) → 채움. 셋 다 같은 칸 나뉜 스프라이트라 칸 경계가 꼭 맞음
            var arc = SteamKit.ArcSprite(256, ArcIn, ArcOut, Sweep, cells, 3.2f);
            track = UIKit.Img("Track", root, arc, SteamKit.Track);
            SetupArc(track, false);
            spendFill = UIKit.Img("Spend", root, arc, SpendColor);
            SetupArc(spendFill, true);
            fill = UIKit.Img("Fill", root, arc, SteamKit.Brass);
            SetupArc(fill, true);

            // 눈금: 칸 경계마다 (5칸마다 굵게) 호 바깥에, 5칸마다 숫자를 호 안쪽에
            for (int i = 0; i <= cells; i++)
            {
                bool major = i % 5 == 0 || i == cells;
                float ang = MathAngle(i / (float)cells) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                var tick = UIKit.Img("Tick", root, null, major ? SteamKit.BrassHi : new Color(SteamKit.Brass.r, SteamKit.Brass.g, SteamKit.Brass.b, 0.6f));
                UIKit.Place(tick.rectTransform, new Vector2(R, R) + dir * R * 0.87f, new Vector2(D * (major ? 0.014f : 0.008f), D * (major ? 0.045f : 0.028f)));
                tick.rectTransform.localEulerAngles = new Vector3(0, 0, MathAngle(i / (float)cells) - 90f);
                if (major)
                {
                    var num = UIKit.Label("Num", root, i.ToString(), Mathf.Max(UIKit.MinFont, Mathf.RoundToInt(D * 0.075f)), SteamKit.Ink3, TextAnchor.MiddleCenter, FontStyle.Bold);
                    UIKit.Place(num.rectTransform, new Vector2(R, R) + dir * R * 0.47f, new Vector2(D * 0.2f, Mathf.Max(D * 0.1f, UIKit.MinFont * 1.25f)));
                }
            }

            bezel = UIKit.Img("Bezel", root, SteamKit.Bezel, SteamKit.Brass);
            UIKit.Stretch(bezel.rectTransform);

            pulse = UIKit.Img("Pulse", root, UIKit.RingThin, Color.clear);
            UIKit.Place(pulse.rectTransform, new Vector2(R, R), new Vector2(D, D));

            // 숫자: 아래 열린 곳 (가운데 아래). 바늘보다 먼저 만들어 바늘이 위로 지나감
            valueText = UIKit.Label("Value", root, "0", Mathf.RoundToInt(D * 0.21f), SteamKit.BrassHi, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Place(valueText.rectTransform, new Vector2(R, D * 0.27f), new Vector2(D * 0.6f, D * 0.24f));
            UIKit.AddOutline(valueText, new Color(0, 0, 0, 0.85f), 1.5f);
            capText = UIKit.Label("Cap", root, "", Mathf.Max(UIKit.MinFont, Mathf.RoundToInt(D * 0.08f)), SteamKit.Ink3, TextAnchor.MiddleCenter);
            UIKit.Place(capText.rectTransform, new Vector2(R, D * 0.115f), new Vector2(D * 0.6f, Mathf.Max(D * 0.1f, UIKit.MinFont * 1.25f)));

            needleImg = UIKit.Img("Needle", root, SteamKit.Needle, SteamKit.Ink);
            needleRt = needleImg.rectTransform;
            needleRt.anchorMin = needleRt.anchorMax = Vector2.zero;
            needleRt.pivot = new Vector2(0.5f, 0.18f);
            needleRt.sizeDelta = new Vector2(D * 0.115f, D * 0.46f);
            needleRt.anchoredPosition = new Vector2(R, R);
            var hub = UIKit.Img("Hub", root, UIKit.Circle, SteamKit.Brass);
            UIKit.Place(hub.rectTransform, new Vector2(R, R), new Vector2(D * 0.13f, D * 0.13f));
            var hubPin = UIKit.Img("HubPin", root, UIKit.Circle, SteamKit.OnBrass);
            UIKit.Place(hubPin.rectTransform, new Vector2(R, R), new Vector2(D * 0.045f, D * 0.045f));

            RateText = UIKit.Label("Rate", root, "", Mathf.Max(UIKit.MinFont, Mathf.RoundToInt(D * 0.075f)), SteamKit.Ink3, TextAnchor.UpperCenter);
            UIKit.Place(RateText.rectTransform, new Vector2(R, -D * 0.02f), new Vector2(D * 1.5f, D * 0.14f), new Vector2(0.5f, 1f));
            RateText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.AddOutline(RateText, new Color(0, 0, 0, 0.85f), 1f);
            SetNeedle(0f);
        }

        void SetupArc(Image img, bool filled)
        {
            UIKit.Stretch(img.rectTransform);
            img.rectTransform.localEulerAngles = new Vector3(0, 0, -StartPhi);
            if (!filled) return;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Bottom;
            img.fillClockwise = true;
            img.fillAmount = 0f;
        }

        /// <summary>비율 t(0~1)의 수학 각 (도, +x에서 반시계). 0 = 8시, 1 = 4시, 위쪽을 지나감</summary>
        static float MathAngle(float t) => -90f - (StartPhi + Sweep * t);

        /// <summary>i번째 칸(0부터)의 가운데 (부모 좌표)</summary>
        public Vector2 CellPos(int i) => ValuePos(i + 0.5f);

        /// <summary>코스트 값 cost가 놓이는 호 위의 자리 (부모 좌표)</summary>
        public Vector2 ValuePos(float cost)
        {
            float ang = MathAngle(Mathf.Clamp01(cost / cells)) * Mathf.Deg2Rad;
            return Center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * size * 0.5f * (arcIn + arcOut) * 0.5f;
        }

        /// <summary>코스트와 한도(이 값 이상이면 과압)를 알림. 매 프레임 불러도 됨</summary>
        public void Set(float cost, float cap)
        {
            target = Mathf.Max(0f, cost);
            over = !mini && cost >= cap;
            if (shown < 0f) { shown = target; needleT = Mathf.Clamp01(target / cells); }
            if (mini) return;
            valueText.text = Mathf.FloorToInt(cost).ToString();
            valueText.color = over ? UIKit.Hex(0xFF9A50) : SteamKit.BrassHi;
            capText.text = $"/ {cap:0}";
        }

        /// <summary>코스트가 모자람: 모든 칸이 붉음 (찬 칸은 밝은 빨강, 빈 칸은 어두운 빨강)</summary>
        public void SetBlocked(bool on) { blocked = on; }

        /// <summary>코스트가 오른 카드(Up: 바늘 빨강 + 붉은 김) · 싸진 카드(Down: 바늘 초록 + 초록 김) · 그대로(None)</summary>
        public void SetTint(GaugeTint t) { tint = t; }

        /// <summary>테 색 (카드의 작은 압력계: 카드 색이 섞인 황동, 코스트를 기다리는 동안은 회색)</summary>
        public void SetRing(Color c) { bezel.color = c; }

        /// <summary>집은 카드의 코스트만큼 호의 끝을 붉게 (쓰고 남을 양이 황동으로 남음). 0이면 끔</summary>
        public void Preview(float spendCost) { spend = Mathf.Max(0f, spendCost); }

        /// <summary>바늘을 툭 침 (+ 시계 방향 = 값이 느는 쪽)</summary>
        public void Kick(float strength) { velocity += strength; }

        /// <summary>테에서 고리가 번쩍 퍼짐</summary>
        public void Pulse(Color color) { pulseColor = color; pulseT = 0f; }

        /// <summary>호 · 칸 색 · 바늘 색을 지금 값(shown · spend · blocked · over · tint)으로 그림. amount = shown ÷ 칸 수 (0~1)</summary>
        void DrawArc(float amount)
        {
            if (blocked)
            {
                fill.fillAmount = 0f;
                spendFill.fillAmount = Sweep / 360f * amount;
                spendFill.color = BlockedFill;
                track.color = BlockedTrack;
            }
            else
            {
                fill.fillAmount = Sweep / 360f * Mathf.Clamp01((shown - spend) / cells);
                spendFill.fillAmount = spend > 0f ? Sweep / 360f * amount : 0f;
                spendFill.color = SpendColor;
                track.color = SteamKit.Track;
            }
            fill.color = over ? UIKit.Hex(0xFF8A3A) : SteamKit.Brass;
            needleImg.color = tint == GaugeTint.Up ? NeedleUp : tint == GaugeTint.Down ? NeedleDown : SteamKit.Ink;
        }

        /// <summary>
        /// 멈춘 압력계 (2026-12-18 사용자 요청: 전투 밖 화면의 카드 압력계는 절대로 멈춰 있을 것, 처음부터 꽉 찬 상태로).
        /// cost만큼 찬 호 · 그 끝의 spendCost만큼 붉은 칸 · 바늘을 지금 바로 그리고 Update를 끔 → 첫 프레임부터 그 모습 그대로, 차오름 · 바늘 떨림 · 김 · 번쩍임 없음.
        /// 모자람(빨강) · 코스트 증감(바늘 색 · 김) · 과압은 끔. 다시 움직이게 하는 길은 없음 (전투 손패는 이것을 부르지 않음)
        /// </summary>
        public void Freeze(float cost, float spendCost)
        {
            target = shown = Mathf.Max(0f, cost);
            spend = Mathf.Max(0f, spendCost);
            over = false; blocked = false; tint = GaugeTint.None;
            velocity = 0f;
            float amount = Mathf.Clamp01(shown / cells);
            needleT = amount;
            DrawArc(amount);
            SetNeedle(amount);
            if (glow != null) glow.color = new Color(1f, 0.45f, 0.1f, 0f);
            pulseT = 1f;
            pulse.color = Color.clear;
            pulse.rectTransform.sizeDelta = Vector2.one * size;
            puffLive = 0;
            if (puffImg != null) for (int i = 0; i < PuffCount; i++) { puffK[i] = 1f; puffImg[i].enabled = false; }
            enabled = false;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (shown < 0f) return;
            shown = Mathf.MoveTowards(shown, target, Mathf.Max(6f, Mathf.Abs(target - shown) * 10f) * dt); // 호는 빠르게 따라감
            float amount = Mathf.Clamp01(shown / cells);
            DrawArc(amount);

            // 바늘: 용수철 (툭 치면 넘어갔다 되돌아옴). 과압이면 끝에서 가늘게 떪
            float goal = amount;
            velocity += ((goal - needleT) * 120f - velocity * 14f) * dt;
            needleT = Mathf.Clamp(needleT + velocity * dt, -0.03f, 1.04f);
            SetNeedle(needleT + (over ? Mathf.Sin(Time.unscaledTime * 31f) * 0.006f : 0f));

            if (glow != null) glow.color = new Color(1f, 0.45f, 0.1f, over ? 0.22f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f) : 0f);

            if (pulseT < 1f)
            {
                pulseT = Mathf.Min(1f, pulseT + dt / 0.45f);
                float k = UIKit.EaseOutCubic(pulseT);
                pulse.rectTransform.sizeDelta = Vector2.one * size * (1f + 0.35f * k);
                pulse.color = new Color(pulseColor.r, pulseColor.g, pulseColor.b, (1f - k) * 0.9f);
            }
            UpdateSteam(dt);
        }

        // ───────── 김 (2026-12-11): 코스트가 오른 · 싸진 카드. 위쪽 테에서 작은 김 뭉치가 조금씩 끝없이 피어오름 ─────────
        const int PuffCount = 7;
        Image[] puffImg;
        readonly float[] puffK = new float[PuffCount], puffLife = new float[PuffCount], puffSize = new float[PuffCount];
        readonly Vector2[] puffPos = new Vector2[PuffCount], puffVel = new Vector2[PuffCount];
        readonly Color[] puffCol = new Color[PuffCount];
        float puffTimer;
        int puffLive;
        static Sprite puffSprite;

        /// <summary>김 뭉치: 속이 꽉 찬 원, 가장자리만 부드러움 (불투명한 김)</summary>
        static Sprite PuffSprite
        {
            get
            {
                if (puffSprite != null) return puffSprite;
                const int n = 48;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
                        float a = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.62f, 1f, d));
                        byte l = (byte)Mathf.Lerp(255f, 205f, Mathf.Clamp01(d)); // 가운데가 조금 밝음
                        px[y * n + x] = new Color32(l, l, l, (byte)(a * 255f));
                    }
                tex.SetPixels32(px); tex.Apply();
                return puffSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            }
        }

        void UpdateSteam(float dt)
        {
            if (tint == GaugeTint.None && puffLive == 0) return;
            if (puffImg == null)
            {
                puffImg = new Image[PuffCount];
                for (int i = 0; i < PuffCount; i++)
                {
                    puffImg[i] = UIKit.Img("Steam", root, PuffSprite, Color.clear);
                    puffImg[i].rectTransform.anchorMin = puffImg[i].rectTransform.anchorMax = Vector2.zero;
                    puffImg[i].enabled = false;
                    puffK[i] = 1f;
                }
            }
            if (tint != GaugeTint.None)
            {
                puffTimer -= dt;
                if (puffTimer <= 0f)
                {
                    puffTimer = Random.Range(0.13f, 0.21f);
                    for (int i = 0; i < PuffCount; i++)
                    {
                        if (puffK[i] < 1f) continue;
                        float ang = Random.Range(60f, 120f) * Mathf.Deg2Rad;
                        var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                        puffPos[i] = new Vector2(size * 0.5f, size * 0.5f) + dir * size * 0.46f;
                        float big = mini ? 1f : 0.55f; // 큰 압력계는 지름에 비해 김을 작게 (조그만 김)
                        puffVel[i] = new Vector2(dir.x * 0.22f + Random.Range(-0.06f, 0.06f), Random.Range(0.34f, 0.52f)) * size * (mini ? 1f : 0.7f);
                        puffSize[i] = size * Random.Range(0.20f, 0.29f) * big;
                        puffLife[i] = Random.Range(0.75f, 1.05f);
                        puffCol[i] = tint == GaugeTint.Up ? SteamUp : SteamDown;
                        puffK[i] = 0f;
                        puffImg[i].enabled = true;
                        break;
                    }
                }
            }
            puffLive = 0;
            for (int i = 0; i < PuffCount; i++)
            {
                if (puffK[i] >= 1f) continue;
                puffK[i] += dt / puffLife[i];
                if (puffK[i] >= 1f) { puffImg[i].enabled = false; continue; }
                puffLive++;
                float k = puffK[i];
                puffPos[i] += puffVel[i] * dt * (1f - 0.5f * k);
                var prt = puffImg[i].rectTransform;
                prt.anchoredPosition = puffPos[i];
                float s = puffSize[i] * Mathf.Lerp(0.55f, 1.3f, UIKit.EaseOutCubic(k));
                prt.sizeDelta = new Vector2(s, s);
                float a = k < 0.12f ? k / 0.12f : k < 0.5f ? 1f : 1f - (k - 0.5f) / 0.5f;
                var c = puffCol[i];
                puffImg[i].color = new Color(c.r, c.g, c.b, 0.95f * a);
            }
        }

        void SetNeedle(float t)
        {
            needleRt.localEulerAngles = new Vector3(0, 0, MathAngle(t) - 90f);
        }
    }
}
