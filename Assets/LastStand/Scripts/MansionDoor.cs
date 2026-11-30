using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastStand
{
    /// <summary>
    /// Main entrance interaction. Prompt, slow creak animation and walk-through trigger are
    /// handled here; it never teleports the player.
    /// </summary>
    public class MansionDoor : MonoBehaviour
    {
        public GameManager gameManager;
        public PlayerController player;
        public HUD hud;
        public AudioManager audioManager;
        public Transform doorPivot;

        public float interactRadius = 5f;
        public float openAngle = -105f;
        public float openDuration = 3.2f;

        public bool IsOpen { get; private set; }

        Quaternion closedRotation;
        bool opening;
        bool prompted;

        void Awake()
        {
            if (doorPivot != null) closedRotation = doorPivot.localRotation;
        }

        void Update()
        {
            bool virtualInteract = VirtualInput.Enabled && VirtualInput.ConsumeInteract();
            if (gameManager == null || gameManager.State != GameState.Approach || player == null)
            {
                if (prompted && hud != null)
                {
                    hud.SetInteractPrompt(string.Empty, false);
                    prompted = false;
                }
                return;
            }

            float distance = Vector3.Distance(player.transform.position, transform.position);
            bool near = distance <= interactRadius;

            if (near && !IsOpen && !opening)
            {
                if (hud != null) hud.SetInteractPrompt("Press E to Open Door", true);
                prompted = true;
            }
            else if (prompted)
            {
                if (hud != null) hud.SetInteractPrompt(string.Empty, false);
                prompted = false;
            }

            bool keyboard = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
            if (near && !IsOpen && !opening && (keyboard || virtualInteract))
                StartCoroutine(OpenDoor());
        }

        IEnumerator OpenDoor()
        {
            opening = true;
            if (hud != null) hud.SetInteractPrompt(string.Empty, false);
            prompted = false;
            if (audioManager != null) audioManager.PlayDoorCreak();

            if (doorPivot != null)
            {
                Quaternion target = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
                float elapsed = 0f;
                while (elapsed < openDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / openDuration));
                    doorPivot.localRotation = Quaternion.Slerp(closedRotation, target, t);
                    yield return null;
                }
                doorPivot.localRotation = target;
            }

            opening = false;
            IsOpen = true;
        }

        public void ResetDoor()
        {
            StopAllCoroutines();
            opening = false;
            IsOpen = false;
            prompted = false;
            if (doorPivot != null) doorPivot.localRotation = closedRotation;
            if (hud != null) hud.SetInteractPrompt(string.Empty, false);
        }

        public void DebugOpen()
        {
            if (!IsOpen && !opening) StartCoroutine(OpenDoor());
        }
    }
}
