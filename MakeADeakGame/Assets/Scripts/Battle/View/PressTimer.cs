using UnityEngine;
using UnityEngine.EventSystems;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 누르고 있는 시간을 잼 (2026-12-07 모바일). 터치에는 "마우스 올리기"가 없어서 길게 누르기로 정보를 보여 주고,
    /// 길게 눌렀다 뗀 클릭은 실행하지 않게 함 (MobileUI). 같은 오브젝트의 Button.onClick보다 먼저 손을 뗀 시점이 기록됨
    /// </summary>
    public class PressTimer : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        float downAt;
        bool down;
        float lastHeld;

        public void OnPointerDown(PointerEventData e)
        {
            down = true;
            downAt = Time.unscaledTime;
            lastHeld = 0f;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!down) return;
            down = false;
            lastHeld = Time.unscaledTime - downAt;
        }

        void OnDisable() => down = false;

        /// <summary>지금 누르고 있고, 길게 누르기 시간을 넘김</summary>
        public bool Holding => down && Time.unscaledTime - downAt >= MobileUI.LongPress;

        /// <summary>방금 뗀 누르기가 길게 누르기였음 (클릭 처리에서 읽음)</summary>
        public bool WasLong => !down && lastHeld >= MobileUI.LongPress;

        /// <summary>터치 조작이고 길게 눌렀다 뗀 클릭이면 true → 실행하지 말 것 (정보만 본 것)</summary>
        public static bool EatClick(Component c)
        {
            if (!MobileUI.Active || c == null) return false;
            var p = c.GetComponent<PressTimer>();
            return p != null && p.WasLong;
        }

        public static PressTimer On(Component c)
        {
            var p = c.GetComponent<PressTimer>(); // 에디터의 GetComponent는 가짜 null을 돌려줄 수 있어서 ?? 대신 == 비교
            return p != null ? p : c.gameObject.AddComponent<PressTimer>();
        }
    }
}
