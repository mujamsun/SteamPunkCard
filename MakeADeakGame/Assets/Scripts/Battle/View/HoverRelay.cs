using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SteamPunkCard.Battle.View
{
    /// <summary>버튼 위에 마우스를 올렸는지 알려 주는 작은 컴포넌트</summary>
    public class HoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action<bool> OnHover;
        public void OnPointerEnter(PointerEventData eventData) => OnHover?.Invoke(true);
        public void OnPointerExit(PointerEventData eventData) => OnHover?.Invoke(false);
    }
}
