using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 화면 전환 연출 (2026-12-04, 황동 계기판 테마): 새 화면이 뜰 때 바탕색 막이 걷히면서 증기 몇 덩이가 위로 흩어지고,
    /// 오른쪽 아래에서 톱니 하나가 반 바퀴 돌다 사라짐. 0.35초쯤이고 누르는 것을 막지 않음 (그림이 클릭을 받지 않음).
    /// quick = 같은 화면 안에서 쪽만 바뀔 때: 막만 짧게 (증기 · 톱니 없음).
    /// 시간은 unscaled라 전투가 멈춰 있어도 (timeScale 0) 끝남. 끝나면 스스로 지워짐
    /// </summary>
    public class ScreenWipe : MonoBehaviour
    {
        const float FullSeconds = 0.36f, QuickSeconds = 0.14f;

        float life, age;
        Image veil, gear;
        RectTransform[] puffs;
        Vector2[] puffFrom;
        float[] puffSize;

        /// <summary>canvasRoot = 화면의 Canvas (그 맨 위에 덮임). 이미 돌고 있는 것이 있으면 그것을 지우고 새로</summary>
        public static void Play(Transform canvasRoot, bool quick = false)
        {
            if (canvasRoot == null) return;
            var old = canvasRoot.Find("ScreenWipe");
            if (old != null) Destroy(old.gameObject);

            var rt = UIKit.Rect("ScreenWipe", canvasRoot);
            UIKit.Stretch(rt);
            var w = rt.gameObject.AddComponent<ScreenWipe>();
            w.life = quick ? QuickSeconds : FullSeconds;
            w.veil = UIKit.Img("Veil", rt, null, MenuKit.Bg);
            UIKit.Stretch(w.veil.rectTransform);
            if (quick) { w.veil.color = new Color(MenuKit.Bg.r, MenuKit.Bg.g, MenuKit.Bg.b, 0.55f); return; }

            // 증기: 화면 아래쪽 여기저기에서 올라오며 커지고 옅어짐
            const int n = 7;
            w.puffs = new RectTransform[n];
            w.puffFrom = new Vector2[n];
            w.puffSize = new float[n];
            for (int i = 0; i < n; i++)
            {
                var p = UIKit.Img("Steam", rt, UIKit.Glow, new Color(1f, 0.96f, 0.9f, 0.16f));
                p.rectTransform.anchorMin = p.rectTransform.anchorMax = new Vector2((i + 0.5f) / n + Random.Range(-0.05f, 0.05f), 0f);
                p.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                w.puffs[i] = p.rectTransform;
                w.puffFrom[i] = new Vector2(0, Random.Range(-40f, 120f));
                w.puffSize[i] = Random.Range(380f, 620f);
            }
            w.gear = UIKit.Img("Gear", rt, UIKit.IconGear, UIKit.Line);
            w.gear.rectTransform.anchorMin = w.gear.rectTransform.anchorMax = new Vector2(1f, 0f);
            w.gear.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            w.gear.rectTransform.sizeDelta = new Vector2(150, 150);
            w.gear.rectTransform.anchoredPosition = new Vector2(-110, 110);
            w.Apply(0f);
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            if (age >= life) { Destroy(gameObject); return; }
            Apply(age / life);
        }

        void Apply(float t)
        {
            float fade = 1f - UIKit.EaseOutCubic(t);
            var c = veil.color;
            veil.color = new Color(c.r, c.g, c.b, (puffs == null ? 0.55f : 1f) * fade);
            if (puffs == null) return;
            for (int i = 0; i < puffs.Length; i++)
            {
                puffs[i].anchoredPosition = puffFrom[i] + new Vector2(0, 260f * UIKit.EaseOutCubic(t));
                float s = puffSize[i] * (0.7f + 0.6f * t);
                puffs[i].sizeDelta = new Vector2(s, s);
                puffs[i].GetComponent<Image>().color = new Color(1f, 0.96f, 0.9f, 0.16f * (1f - t));
            }
            gear.rectTransform.localEulerAngles = new Vector3(0, 0, -180f * UIKit.EaseOutCubic(t));
            gear.color = new Color(UIKit.Line.r, UIKit.Line.g, UIKit.Line.b, 0.9f * (1f - t));
        }
    }
}
