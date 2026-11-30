using UnityEngine;
using UnityEngine.EventSystems;

namespace LastStand
{
    public class MobileJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public float radius = 88f;

        public void OnPointerDown(PointerEventData eventData)
        {
            Apply(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            Apply(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            VirtualInput.Move = Vector2.zero;
        }

        void OnDisable()
        {
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            VirtualInput.Move = Vector2.zero;
        }

        void Apply(PointerEventData eventData)
        {
            if (!VirtualInput.Enabled || radius <= 0f) return;

            RectTransform rect = transform as RectTransform;
            if (rect == null) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out Vector2 local))
                return;

            Vector2 clamped = Vector2.ClampMagnitude(local, radius);
            if (knob != null) knob.anchoredPosition = clamped;
            VirtualInput.Move = clamped / radius;
        }
    }
}
