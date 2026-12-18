using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 아이콘 버튼의 아이콘을 글자 바로 왼쪽에 붙여 둘을 한 덩어리로 버튼 가운데에 놓음 (2026-12-18, MenuKit.AddIcon이 붙임).
    /// 글자 상자는 버튼 가운데에서 (아이콘 + 간격) / 2만큼 오른쪽에 가운데 정렬로 놓여 있고, 여기서는 글자가 실제로 차지하는 폭을 재서
    /// 아이콘을 그 왼쪽 끝에 맞춤. 터치에서 글자가 커지거나(TouchGrow) 글이 바뀌면 그 프레임에 다시 맞춤
    /// </summary>
    public class IconBeside : MonoBehaviour
    {
        public RectTransform Icon;
        public Text Label;
        public float Gap;
        string lastText;
        int lastFont;
        float lastW = -1f;

        void LateUpdate() => Place();

        public void Place()
        {
            if (Icon == null || Label == null) return;
            float w = Label.rectTransform.rect.width;
            if (ReferenceEquals(lastText, Label.text) && lastFont == Label.fontSize && Mathf.Approximately(lastW, w)) return;
            lastText = Label.text; lastFont = Label.fontSize; lastW = w;
            float tw = Label.preferredWidth;
            if (tw > w) tw = DrawnWidth(w); // 상자보다 긴 글은 상자에 맞춰 줄어들거나 두 줄로 접힘 → 실제로 그려질 폭을 잼
            // 글자 상자의 가운데(= 글자의 가운데)에서 글자 폭의 절반 + 간격만큼 왼쪽이 아이콘의 오른쪽 끝
            float textCenter = Label.rectTransform.localPosition.x + (0.5f - Label.rectTransform.pivot.x) * w;
            Icon.localPosition = new Vector3(textCenter - tw * 0.5f - Gap - Icon.rect.width * 0.5f, Icon.localPosition.y, Icon.localPosition.z);
        }

        /// <summary>글을 지금 상자에 그렸을 때 (줄바꿈 · 상자에 맞춰 줄이기 포함) 글자가 차지하는 가로 폭. 못 재면 상자 폭</summary>
        float DrawnWidth(float boxW)
        {
            var gen = Label.cachedTextGeneratorForLayout;
            if (!gen.Populate(Label.text, Label.GetGenerationSettings(Label.rectTransform.rect.size))) return boxW;
            float x0 = float.MaxValue, x1 = float.MinValue;
            var v = gen.verts;
            for (int i = 0; i + 3 < v.Count; i += 4)
            {
                float a = Mathf.Min(v[i].position.x, v[i + 2].position.x), b = Mathf.Max(v[i].position.x, v[i + 2].position.x);
                if (b - a < 0.01f) continue; // 빈칸
                x0 = Mathf.Min(x0, a); x1 = Mathf.Max(x1, b);
            }
            return x1 > x0 ? Mathf.Min(boxW, (x1 - x0) / Mathf.Max(0.0001f, Label.pixelsPerUnit)) : boxW;
        }
    }
}
