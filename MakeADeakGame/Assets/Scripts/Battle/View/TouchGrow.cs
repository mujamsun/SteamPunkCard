using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 터치 조작에서 버튼을 넉넉하게 (2026-12-07 사용자 요청: 전투 화면을 뺀 버튼들이 너무 작음).
    /// UIKit.Btn이 붙이고, 자리를 잡은 뒤 첫 프레임(Start)에 키움: 낮은 버튼(높이 64 이하)은 높이 1.35배 (최대 +18),
    /// 글자는 1.25배 (상자에 안 들어가면 원래 크기까지 줄어듦).
    /// 기준점(pivot)을 중심으로 커지므로 왼쪽에 붙인 버튼은 오른쪽으로, 가운데 버튼은 양쪽으로 커짐.
    /// 2026-12-09: 키운 뒤에도 97보다 작은 버튼은 누르는 범위(raycastPadding)를 97까지 넓힘
    /// </summary>
    public class TouchGrow : MonoBehaviour
    {
        public const float HeightK = 1.35f, MaxExtraH = 18f, FontK = 1.25f;
        /// <summary>터치 버튼 글자의 기준 크기 (HIG Callout 16pt = 44 단위). 버튼 상자가 좁으면 원래 크기까지 줄어듦</summary>
        public const int ButtonFont = 44;
        /// <summary>누르는 범위의 최소 크기 (2026-12-09 설계안: 터치 영역 44pt ≈ 1920 기준 97px). 그림이 이보다 작으면 누르는 범위만 넓힘</summary>
        public const float MinHit = 122f; // 2026-12-13: 97 → 122 (화면 높이 1080 = 390pt라 44pt = 122. 예전 97은 폭 1920 = 868pt로 잘못 셈한 값)

        void Start()
        {
            var rt = (RectTransform)transform;
            if (rt.anchorMin != rt.anchorMax) return; // 부모를 꽉 채우는 칸은 그대로
            var size = rt.sizeDelta;
            if (size.y <= 0f || size.x <= 0f) return;
            // 2026-12-13: 통째로 키운 창(BattleView.ZoomModal) 안의 버튼은 그 배율만큼 이미 커져 있으므로, 목표 크기를 배율로 나눔
            float zoom = 1f;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null) zoom = Mathf.Max(1f, rt.lossyScale.y / Mathf.Max(0.0001f, canvas.rootCanvas.transform.lossyScale.y));
            float minHit = MinHit / zoom;
            int buttonFont = Mathf.RoundToInt(ButtonFont / zoom);
            if (size.y <= 64f) size.y = Mathf.Min(size.y * HeightK, size.y + MaxExtraH);
            // 폭은 그대로 (버튼이 가로로 12 간격으로 붙어 있는 줄이 많아서 넓히면 겹침)
            rt.sizeDelta = size;
            // 그림은 그대로 두고 누르는 범위만 97까지 (위아래 · 좌우 따로). 이웃 버튼과 범위가 겹치면 위에 그려진 쪽이 받음
            var hit = GetComponent<Graphic>();
            if (hit != null)
            {
                var pad = hit.raycastPadding; // (왼쪽, 아래, 오른쪽, 위), 음수 = 바깥으로
                float px = Mathf.Max(0f, (minHit - size.x) * 0.5f), py = Mathf.Max(0f, (minHit - size.y) * 0.5f);
                hit.raycastPadding = new Vector4(Mathf.Min(pad.x, -px), Mathf.Min(pad.y, -py), Mathf.Min(pad.z, -px), Mathf.Min(pad.w, -py));
            }
            foreach (var t in GetComponentsInChildren<Text>(true))
            {
                if (t.transform.parent != transform) continue; // 버튼 글자 (바로 아래 자식)만
                bool fit = t.resizeTextForBestFit; // 원래 상자에 맞춰 줄어들던 글자면 그 최소 크기를 그대로
                int f = fit ? t.resizeTextMaxSize : t.fontSize;
                int grown = Mathf.RoundToInt(f * FontK);
                // 2026-12-13 (HIG): 한 줄짜리 버튼 글자는 상자에 한 줄로 들어가는 한 ButtonFont(16pt)까지 키움.
                // (상자에 맞추기(BestFit)는 세로로 넘쳐도 되는 글자면 줄이지 않고 두 줄로 접어 버려서, 들어가는 크기를 직접 잼)
                if (!string.IsNullOrEmpty(t.text) && t.text.IndexOf('\n') < 0)
                {
                    t.resizeTextForBestFit = false;
                    t.fontSize = f;
                    float pw = t.preferredWidth;
                    var box = t.rectTransform.rect;
                    if (pw > 1f && box.width > 8f)
                    {
                        // 한 줄로 들어가는 가장 큰 크기(cap)를 넘지 않게. 원래 크기(f)로도 안 들어가는 버튼은 원래 크기 그대로 (예전과 같음)
                        int cap = Mathf.Min(Mathf.FloorToInt(f * (box.width * 0.88f - 12f) / pw), Mathf.FloorToInt(box.height / 1.25f));
                        grown = Mathf.Max(f, Mathf.Min(Mathf.Max(grown, buttonFont), cap));
                    }
                }
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = fit ? Mathf.Min(t.resizeTextMinSize, f) : f;
                t.resizeTextMaxSize = grown;
                t.fontSize = t.resizeTextMaxSize;
            }
        }

        /// <summary>이 버튼은 키우지 않음 (전투 화면의 HUD처럼 따로 크기를 정한 것)</summary>
        public static void Skip(Component c)
        {
            var g = c != null ? c.GetComponent<TouchGrow>() : null;
            if (g != null) Object.DestroyImmediate(g);
        }
    }
}
