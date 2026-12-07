using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 어두운 막의 양옆 바깥에 붙는 같은 색 띠 (2026-12-07 모바일, MobileUI.Bleed). 막의 색 · 켜짐 · 클릭 막기를 매 프레임 따라감
    /// (컷인 막처럼 색이 서서히 바뀌는 막도 같이 어두워지게)
    /// </summary>
    public class BleedSides : MonoBehaviour
    {
        Image src, left, right;

        public void Init(Image dim, float margin)
        {
            src = dim;
            right = Side("BleedR", 1f, margin);
            left = Side("BleedL", 0f, margin);
            Sync();
        }

        Image Side(string name, float edge, float margin)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            go.transform.SetAsFirstSibling(); // 막 안에 놓이는 창보다 아래
            var img = go.AddComponent<Image>();
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(edge, 0f);
            rt.anchorMax = new Vector2(edge, 1f);
            rt.pivot = new Vector2(1f - edge, 0.5f); // 왼쪽 띠는 막의 왼쪽 끝에서 바깥으로, 오른쪽 띠는 오른쪽 끝에서 바깥으로
            rt.sizeDelta = new Vector2(margin, 0f);
            rt.anchoredPosition = Vector2.zero;
            return img;
        }

        void LateUpdate() => Sync();

        void Sync()
        {
            if (src == null) return;
            Copy(left);
            Copy(right);
        }

        void Copy(Image dst)
        {
            if (dst == null) return;
            if (dst.sprite != src.sprite) dst.sprite = src.sprite;
            if (dst.color != src.color) dst.color = src.color;
            dst.raycastTarget = src.raycastTarget;
            dst.enabled = src.enabled;
        }
    }
}
