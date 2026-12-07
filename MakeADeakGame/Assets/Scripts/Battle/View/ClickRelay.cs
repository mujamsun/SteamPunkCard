using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SteamPunkCard.Battle.View
{
    /// <summary>좌클릭 / 우클릭을 구분해서 알려 주는 컴포넌트 (값 순환 버튼용)</summary>
    public class ClickRelay : MonoBehaviour, IPointerClickHandler
    {
        public Action<PointerEventData.InputButton> OnClick;
        public void OnPointerClick(PointerEventData eventData) => OnClick?.Invoke(eventData.button);
    }
}
