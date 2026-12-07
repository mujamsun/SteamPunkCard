using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 끌기 시작 / 끄는 중 / 놓기를 알려 주는 컴포넌트 (오토 규칙 순서 바꾸기용).
    /// 끄는 동안에는 마우스가 멈춰 있어도 매 프레임 OnHeld가 불려서, 목록 가장자리 자동 스크롤에 쓸 수 있음.
    /// </summary>
    public class DragRelay : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action<PointerEventData> OnBegin;
        public Action<Vector2, Camera> OnHeld;     // 지금 포인터 화면 좌표
        public Action OnEnd;

        bool dragging;
        Vector2 pointer;
        Camera cam;

        public void OnBeginDrag(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            dragging = true;
            pointer = e.position;
            cam = e.pressEventCamera;
            OnBegin?.Invoke(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (dragging) pointer = e.position;
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!dragging) return;
            dragging = false;
            OnEnd?.Invoke();
        }

        void Update()
        {
            if (dragging) OnHeld?.Invoke(pointer, cam);
        }
    }
}
