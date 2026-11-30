using UnityEngine;
using UnityEngine.EventSystems;

namespace LastStand
{
    public enum MobileHoldAction
    {
        Fire,
        Aim,
        Sprint,
        Crouch
    }

    public class MobileHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public MobileHoldAction action;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!VirtualInput.Enabled) return;
            Set(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Set(false);
        }

        void OnDisable()
        {
            Set(false);
        }

        void Set(bool value)
        {
            switch (action)
            {
                case MobileHoldAction.Fire: VirtualInput.FireHeld = value; break;
                case MobileHoldAction.Aim: VirtualInput.AimHeld = value; break;
                case MobileHoldAction.Sprint: VirtualInput.SprintHeld = value; break;
                case MobileHoldAction.Crouch: VirtualInput.CrouchHeld = value; break;
            }
        }
    }
}
