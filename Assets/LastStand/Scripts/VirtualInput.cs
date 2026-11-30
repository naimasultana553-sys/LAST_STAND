using UnityEngine;

namespace LastStand
{
    /// <summary>
    /// Small bridge that lets touch UI feed the existing keyboard/mouse controllers.
    /// No gameplay logic lives here; it only stores input state.
    /// </summary>
    public static class VirtualInput
    {
        public static bool Enabled;
        public static Vector2 Move;
        public static Vector2 LookDelta;

        public static bool FireHeld;
        public static bool AimHeld;
        public static bool SprintHeld;
        public static bool CrouchHeld;

        static bool reloadPressed;
        static bool interactPressed;
        static bool pausePressed;
        static bool skipPressed;
        static bool grenadePressed;

        public static void PressReload() { reloadPressed = true; }
        public static void PressInteract() { interactPressed = true; }
        public static void PressPause() { pausePressed = true; }
        public static void PressSkip() { skipPressed = true; }
        public static void PressGrenade() { grenadePressed = true; }

        public static bool ConsumeReload() { return Take(ref reloadPressed); }
        public static bool ConsumeInteract() { return Take(ref interactPressed); }
        public static bool ConsumePause() { return Take(ref pausePressed); }
        public static bool ConsumeSkip() { return Take(ref skipPressed); }
        public static bool ConsumeGrenade() { return Take(ref grenadePressed); }

        public static void Reset()
        {
            Enabled = false;
            Move = Vector2.zero;
            LookDelta = Vector2.zero;
            FireHeld = false;
            AimHeld = false;
            SprintHeld = false;
            CrouchHeld = false;
            reloadPressed = false;
            interactPressed = false;
            pausePressed = false;
            skipPressed = false;
            grenadePressed = false;
        }

        static bool Take(ref bool flag)
        {
            if (!flag) return false;
            flag = false;
            return true;
        }
    }
}
