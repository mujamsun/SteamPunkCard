using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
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
    /// </summary>
    public sealed class PressureGauge : MonoBehaviour
    {
        public static PressureGauge Current { get; private set; }

        const float Sweep = 240f, StartPhi = 60f; // 6시에서 시계 방향으로 60° (8시)부터 240°
        const float ArcIn = 0.60f, ArcOut = 0.82f;

        RectTransform root, needleRt;
        Image fill, spendFill, glow, pulse;
        Text valueText, capText;
        public Text RateText { get; private set; }
        int cells;
        float size, shown = -1f, target, velocity, needleT, spend, pulseT = 1f;
        bool over;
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

        void OnDestroy() { if (Current == this) Current = null; }

        void Build()
        {
            float D = size, R = D * 0.5f;
            glow = UIKit.Img("Glow", root, UIKit.Glow, new Color(1f, 0.45f, 0.1f, 0f));
            UIKit.Place(glow.rectTransform, new Vector2(R, R), new Vector2(D * 1.5f, D * 1.5f));

            var face = UIKit.Img("Face", root, UIKit.Circle, new Color(SteamKit.Soot.r, SteamKit.Soot.g, SteamKit.Soot.b, 0.94f));
            UIKit.Stretch(face.rectTransform, D * 0.02f);

            // 호: 궤도(어두움) → 쓸 양(흐림) → 채움. 셋 다 같은 칸 나뉜 스프라이트라 칸 경계가 꼭 맞음
            var arc = SteamKit.ArcSprite(256, ArcIn, ArcOut, Sweep, cells, 3.2f);
            var track = UIKit.Img("Track", root, arc, SteamKit.Track);
            SetupArc(track, false);
            spendFill = UIKit.Img("Spend", root, arc, new Color(SteamKit.Signal.r, SteamKit.Signal.g, SteamKit.Signal.b, 0.85f));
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
                    var num = UIKit.Label("Num", root, i.ToString(), Mathf.Max(10, Mathf.RoundToInt(D * 0.075f)), SteamKit.Ink3, TextAnchor.MiddleCenter, FontStyle.Bold);
                    UIKit.Place(num.rectTransform, new Vector2(R, R) + dir * R * 0.47f, new Vector2(D * 0.2f, D * 0.1f));
                }
            }

            var bezel = UIKit.Img("Bezel", root, SteamKit.Bezel, SteamKit.Brass);
            UIKit.Stretch(bezel.rectTransform);

            pulse = UIKit.Img("Pulse", root, UIKit.RingThin, Color.clear);
            UIKit.Place(pulse.rectTransform, new Vector2(R, R), new Vector2(D, D));

            // 숫자: 아래 열린 곳 (가운데 아래). 바늘보다 먼저 만들어 바늘이 위로 지나감
            valueText = UIKit.Label("Value", root, "0", Mathf.RoundToInt(D * 0.21f), SteamKit.BrassHi, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Place(valueText.rectTransform, new Vector2(R, D * 0.27f), new Vector2(D * 0.6f, D * 0.24f));
            UIKit.AddOutline(valueText, new Color(0, 0, 0, 0.85f), 1.5f);
            capText = UIKit.Label("Cap", root, "", Mathf.Max(10, Mathf.RoundToInt(D * 0.08f)), SteamKit.Ink3, TextAnchor.MiddleCenter);
            UIKit.Place(capText.rectTransform, new Vector2(R, D * 0.115f), new Vector2(D * 0.6f, D * 0.1f));

            needleRt = UIKit.Img("Needle", root, SteamKit.Needle, SteamKit.Ink).rectTransform;
            needleRt.anchorMin = needleRt.anchorMax = Vector2.zero;
            needleRt.pivot = new Vector2(0.5f, 0.18f);
            needleRt.sizeDelta = new Vector2(D * 0.115f, D * 0.46f);
            needleRt.anchoredPosition = new Vector2(R, R);
            var hub = UIKit.Img("Hub", root, UIKit.Circle, SteamKit.Brass);
            UIKit.Place(hub.rectTransform, new Vector2(R, R), new Vector2(D * 0.13f, D * 0.13f));
            var hubPin = UIKit.Img("HubPin", root, UIKit.Circle, SteamKit.OnBrass);
            UIKit.Place(hubPin.rectTransform, new Vector2(R, R), new Vector2(D * 0.045f, D * 0.045f));

            RateText = UIKit.Label("Rate", root, "", Mathf.Max(11, Mathf.RoundToInt(D * 0.075f)), SteamKit.Ink3, TextAnchor.UpperCenter);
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
            return Center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * size * 0.5f * (ArcIn + ArcOut) * 0.5f;
        }

        /// <summary>코스트와 한도(이 값 이상이면 과압)를 알림. 매 프레임 불러도 됨</summary>
        public void Set(float cost, float cap)
        {
            target = Mathf.Max(0f, cost);
            over = cost >= cap;
            if (shown < 0f) { shown = target; needleT = Mathf.Clamp01(target / cells); }
            valueText.text = Mathf.FloorToInt(cost).ToString();
            valueText.color = over ? UIKit.Hex(0xFF9A50) : SteamKit.BrassHi;
            capText.text = $"/ {cap:0}";
        }

        /// <summary>집은 카드의 코스트만큼 호의 끝을 붉게 (쓰고 남을 양이 황동으로 남음). 0이면 끔</summary>
        public void Preview(float spendCost) { spend = Mathf.Max(0f, spendCost); }

        /// <summary>바늘을 툭 침 (+ 시계 방향 = 값이 느는 쪽)</summary>
        public void Kick(float strength) { velocity += strength; }

        /// <summary>테에서 고리가 번쩍 퍼짐</summary>
        public void Pulse(Color color) { pulseColor = color; pulseT = 0f; }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (shown < 0f) return;
            shown = Mathf.MoveTowards(shown, target, Mathf.Max(6f, Mathf.Abs(target - shown) * 10f) * dt); // 호는 빠르게 따라감
            float amount = Mathf.Clamp01(shown / cells);
            fill.fillAmount = Sweep / 360f * Mathf.Clamp01((shown - spend) / cells);
            spendFill.fillAmount = spend > 0f ? Sweep / 360f * amount : 0f;
            fill.color = over ? UIKit.Hex(0xFF8A3A) : SteamKit.Brass;

            // 바늘: 용수철 (툭 치면 넘어갔다 되돌아옴). 과압이면 끝에서 가늘게 떪
            float goal = amount;
            velocity += ((goal - needleT) * 120f - velocity * 14f) * dt;
            needleT = Mathf.Clamp(needleT + velocity * dt, -0.03f, 1.04f);
            SetNeedle(needleT + (over ? Mathf.Sin(Time.unscaledTime * 31f) * 0.006f : 0f));

            glow.color = new Color(1f, 0.45f, 0.1f, over ? 0.22f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f) : 0f);

            if (pulseT < 1f)
            {
                pulseT = Mathf.Min(1f, pulseT + dt / 0.45f);
                float k = UIKit.EaseOutCubic(pulseT);
                pulse.rectTransform.sizeDelta = Vector2.one * size * (1f + 0.35f * k);
                pulse.color = new Color(pulseColor.r, pulseColor.g, pulseColor.b, (1f - k) * 0.9f);
            }
        }

        void SetNeedle(float t)
        {
            needleRt.localEulerAngles = new Vector3(0, 0, MathAngle(t) - 90f);
        }
    }
}
