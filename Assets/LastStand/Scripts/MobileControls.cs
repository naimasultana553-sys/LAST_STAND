using UnityEngine;
using UnityEngine.InputSystem;

namespace LastStand
{
    public class MobileControls : MonoBehaviour
    {
        public GameObject controlsRoot;
        public bool forceVisible;

        bool WantsTouch => forceVisible || Application.isMobilePlatform || Touchscreen.current != null;

        void Start()
        {
            Apply();
        }

        void Update()
        {
            if (VirtualInput.Enabled != WantsTouch)
                Apply();
        }

        void OnDestroy()
        {
            VirtualInput.Reset();
        }

        void Apply()
        {
            bool touch = WantsTouch;
            VirtualInput.Enabled = touch;
            if (!touch)
            {
                VirtualInput.Move = Vector2.zero;
                VirtualInput.LookDelta = Vector2.zero;
                VirtualInput.FireHeld = false;
                VirtualInput.AimHeld = false;
                VirtualInput.SprintHeld = false;
                VirtualInput.CrouchHeld = false;
            }
            if (controlsRoot != null && controlsRoot.activeSelf != touch)
                controlsRoot.SetActive(touch);
        }
    }
}
