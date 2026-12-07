using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 터치 조작에서 버튼을 넉넉하게 (2026-12-07 사용자 요청: 전투 화면을 뺀 버튼들이 너무 작음).
    /// UIKit.Btn이 붙이고, 자리를 잡은 뒤 첫 프레임(Start)에 키움: 낮은 버튼(높이 64 이하)은 높이 1.35배 (최대 +18),
    /// 글자는 1.25배 (상자에 안 들어가면 원래 크기까지 줄어듦).
    /// 기준점(pivot)을 중심으로 커지므로 왼쪽에 붙인 버튼은 오른쪽으로, 가운데 버튼은 양쪽으로 커짐
    /// </summary>
    public class TouchGrow : MonoBehaviour
    {
        public const float HeightK = 1.35f, MaxExtraH = 18f, FontK = 1.25f;

        void Start()
        {
            var rt = (RectTransform)transform;
            if (rt.anchorMin != rt.anchorMax) return; // 부모를 꽉 채우는 칸은 그대로
            var size = rt.sizeDelta;
            if (size.y <= 0f || size.x <= 0f) return;
            if (size.y <= 64f) size.y = Mathf.Min(size.y * HeightK, size.y + MaxExtraH);
            // 폭은 그대로 (버튼이 가로로 12 간격으로 붙어 있는 줄이 많아서 넓히면 겹침)
            rt.sizeDelta = size;
            foreach (var t in GetComponentsInChildren<Text>(true))
            {
                if (t.transform.parent != transform) continue; // 버튼 글자 (바로 아래 자식)만
                bool fit = t.resizeTextForBestFit; // 원래 상자에 맞춰 줄어들던 글자면 그 최소 크기를 그대로
                int f = fit ? t.resizeTextMaxSize : t.fontSize;
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = fit ? Mathf.Min(t.resizeTextMinSize, f) : f;
                t.resizeTextMaxSize = Mathf.RoundToInt(f * FontK);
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
