using UnityEngine;
using UnityEngine.EventSystems;

namespace Glassmarsh
{
    // Each pad owns one pointer so the two thumbs can act independently.
    public sealed class MarshTouchPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Vector2 Value { get; private set; }
        public RectTransform Handle;
        private int? pointer;

        public void OnPointerDown(PointerEventData e)
        {
            if (pointer.HasValue) return;
            pointer = e.pointerId;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (pointer != e.pointerId) return;
            var rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var point)) return;
            float radius = rect.rect.width * .36f;
            Value = Vector2.ClampMagnitude((point - rect.rect.center) / radius, 1f);
            Handle.anchoredPosition = Value * radius;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (pointer == e.pointerId) ResetPad();
        }

        void OnDisable() => ResetPad();
        void OnApplicationFocus(bool focused) { if (!focused) ResetPad(); }
        private void ResetPad()
        {
            pointer = null;
            Value = Vector2.zero;
            if (Handle) Handle.anchoredPosition = Vector2.zero;
        }
    }
}
