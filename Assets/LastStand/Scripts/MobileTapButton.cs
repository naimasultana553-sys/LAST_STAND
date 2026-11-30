using UnityEngine;
using UnityEngine.EventSystems;

namespace LastStand
{
    public enum MobileTapAction
    {
        Reload,
        Interact,
        Pause,
        Skip,
        Grenade
    }

    public class MobileTapButton : MonoBehaviour, IPointerClickHandler
    {
        public MobileTapAction action;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!VirtualInput.Enabled) return;
            switch (action)
            {
                case MobileTapAction.Reload: VirtualInput.PressReload(); break;
                case MobileTapAction.Interact: VirtualInput.PressInteract(); break;
                case MobileTapAction.Pause: VirtualInput.PressPause(); break;
                case MobileTapAction.Skip: VirtualInput.PressSkip(); break;
                case MobileTapAction.Grenade: VirtualInput.PressGrenade(); break;
            }
        }
    }
}
