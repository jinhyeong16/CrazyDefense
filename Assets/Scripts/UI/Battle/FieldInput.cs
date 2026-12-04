using System;
using UnityEngine.EventSystems;
using Game.UIFramework;

namespace Game.UI
{
    public class FieldInput : BaseComponent, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public event Action<PointerEventData> Pressed;
        public event Action<PointerEventData> Dragged;
        public event Action<PointerEventData> Released;

        void IPointerDownHandler.OnPointerDown(PointerEventData eventData)
        {
            Pressed?.Invoke(eventData);
        }

        void IDragHandler.OnDrag(PointerEventData eventData)
        {
            Dragged?.Invoke(eventData);
        }

        void IPointerUpHandler.OnPointerUp(PointerEventData eventData)
        {
            Released?.Invoke(eventData);
        }
    }
}
