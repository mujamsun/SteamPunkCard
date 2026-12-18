using UnityEngine;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 눌린 칸이 순간적으로 작아졌다가 커지며 자리를 잡는 효과 (2026-12-15 사용자 요청: 탭 줄 MenuKit.Segmented의 고른 칸).
    /// 붙이는 순간부터 0.26초: 1 → 0.86 (0.07초) → 1.07 (0.15초) → 1. 끝나면 스스로 빠짐. 실제 시간 기준이라 일시정지 중에도 움직임
    /// </summary>
    public class PopIn : MonoBehaviour
    {
        float t;
        Vector3 baseScale;

        void Awake() => baseScale = transform.localScale;

        void Update()
        {
            t += Time.unscaledDeltaTime;
            float k;
            if (t < 0.07f) k = Mathf.Lerp(1f, 0.86f, t / 0.07f);
            else if (t < 0.15f) k = Mathf.Lerp(0.86f, 1.07f, UIKit.EaseOutCubic((t - 0.07f) / 0.08f));
            else if (t < 0.26f) k = Mathf.Lerp(1.07f, 1f, (t - 0.15f) / 0.11f);
            else { transform.localScale = baseScale; Destroy(this); return; }
            transform.localScale = baseScale * k;
        }
    }
}
