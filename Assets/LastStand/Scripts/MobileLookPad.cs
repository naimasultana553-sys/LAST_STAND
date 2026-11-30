using UnityEngine;
using UnityEngine.EventSystems;

namespace LastStand
{
    public class MobileLookPad : MonoBehaviour, IDragHandler
    {
        public float sensitivity = 0.12f;

        public void OnDrag(PointerEventData eventData)
        {
            if (!VirtualInput.Enabled) return;
            VirtualInput.LookDelta += eventData.delta * sensitivity;
        }
    }
}
