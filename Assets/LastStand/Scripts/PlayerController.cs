using UnityEngine;
using UnityEngine.InputSystem;

namespace LastStand
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        public GameManager gameManager;
        public Camera fpsCamera;
        public WeaponController weapon;
        public HUD hud;
        public AudioManager audioManager;
        public Transform weaponAnchor;

        [Header("Handheld torch")]
        public Light flashlight;
        public Transform flashlightRoot;
        public bool flashlightOn = true;

        [Header("Movement")]
        public float walkSpeed = 3.4f;
        public float sprintSpeed = 5.6f;
        public float crouchSpeed = 1.8f;
        public float acceleration = 14f;
        public float gravity = -22f;
        public float standHeight = 1.9f;
        public float crouchHeight = 1.15f;
        public float standEyeHeight = 1.78f;
        public float crouchEyeHeight = 1.08f;

        [Header("Look")]
        public float mouseSensitivity = 0.11f;
        public float pitchLimit = 82f;

        [Header("Vitals")]
        public int maxHealth = 100;
        public int health = 100;

        CharacterController controller;
        Vector3 velocity;
        float pitch;
        float yaw;
        float bobTime;
        float shakeTime;
        float shakeStrength;
        Vector3 spawnPosition;
        Quaternion spawnRotation;
        bool crouched;
        float stepTimer;
        Vector3 flashlightBasePosition;
        Quaternion flashlightBaseRotation;
        Vector3 cameraBasePosition;

        public bool IsAlive => health > 0;
        public int Health => health;
        public bool IsMoving { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsCrouched => crouched;
        public bool CanControl => gameManager != null &&
            (gameManager.State == GameState.Playing || gameManager.State == GameState.Approach ||
             gameManager.State == GameState.Chapter);

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
            yaw = transform.eulerAngles.y;
        }

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (flashlightRoot != null)
            {
                flashlightBasePosition = flashlightRoot.localPosition;
                flashlightBaseRotation = flashlightRoot.localRotation;
            }
            if (fpsCamera != null)
                cameraBasePosition = fpsCamera.transform.localPosition;
            if (hud != null) hud.SetTorch(flashlightOn);
        }

        void Update()
        {
            UpdateFlashlight();

            if (!CanControl || !IsAlive)
            {
                IsMoving = false;
                IsSprinting = false;
                if (hud != null) hud.SetSprint(false);
                return;
            }

            ReadLook();
            Move();
            UpdateCameraEffects();
            if (hud != null) hud.SetSprint(IsSprinting);
        }

        void UpdateFlashlight()
        {
            bool activeGameplay = CanControl && IsAlive;
            bool keyToggle = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
            if (activeGameplay && keyToggle)
            {
                flashlightOn = !flashlightOn;
                if (hud != null) hud.SetTorch(flashlightOn);
            }

            bool active = activeGameplay && flashlightOn;
            if (flashlightRoot != null && flashlightRoot.gameObject.activeSelf != active)
                flashlightRoot.gameObject.SetActive(active);
            if (flashlight != null && flashlight.enabled != active)
                flashlight.enabled = active;
        }

        void ReadLook()
        {
            if (Mouse.current != null)
            {
                Vector2 delta = Mouse.current.delta.ReadValue() * mouseSensitivity;
                yaw += delta.x;
                pitch = Mathf.Clamp(pitch - delta.y, -pitchLimit, pitchLimit);
            }

            if (VirtualInput.Enabled && VirtualInput.LookDelta.sqrMagnitude > 0f)
            {
                Vector2 touch = VirtualInput.LookDelta;
                yaw += touch.x;
                pitch = Mathf.Clamp(pitch - touch.y, -pitchLimit, pitchLimit);
                VirtualInput.LookDelta = Vector2.zero;
            }

            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (fpsCamera != null)
                fpsCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void Move()
        {
            Vector2 input = Vector2.zero;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) input.y += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) input.y -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input.x += 1f;
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input.x -= 1f;
            }
            if (VirtualInput.Enabled) input += VirtualInput.Move;
            input = Vector2.ClampMagnitude(input, 1f);

            bool keyboardCrouch = Keyboard.current != null &&
                (Keyboard.current.cKey.isPressed || Keyboard.current.leftCtrlKey.isPressed);
            bool wantsCrouch = keyboardCrouch || (VirtualInput.Enabled && VirtualInput.CrouchHeld);
            SetCrouch(wantsCrouch);

            bool keyboardSprint = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
            IsSprinting = !crouched && input.y > 0.1f &&
                (keyboardSprint || (VirtualInput.Enabled && VirtualInput.SprintHeld));
            float targetSpeed = crouched ? crouchSpeed : (IsSprinting ? sprintSpeed : walkSpeed);
            Vector3 desired = (transform.forward * input.y + transform.right * input.x) * targetSpeed;

            float t = 1f - Mathf.Exp(-acceleration * Time.deltaTime);
            velocity.x = Mathf.Lerp(velocity.x, desired.x, t);
            velocity.z = Mathf.Lerp(velocity.z, desired.z, t);
            IsMoving = new Vector2(velocity.x, velocity.z).sqrMagnitude > 0.4f;

            if (controller.isGrounded && velocity.y < 0f)
                velocity.y = -2f;
            velocity.y += gravity * Time.deltaTime;

            controller.Move(velocity * Time.deltaTime);

            if (IsMoving && controller.isGrounded)
            {
                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    stepTimer = IsSprinting ? 0.31f : (crouched ? 0.72f : 0.48f);
                    if (audioManager != null) audioManager.PlayFootstep();
                }
            }
        }

        void SetCrouch(bool value)
        {
            if (value == crouched)
                return;

            crouched = value;
            float targetHeight = crouched ? crouchHeight : standHeight;
            controller.height = targetHeight;
            controller.center = new Vector3(0f, targetHeight * 0.5f, 0f);
        }

        void UpdateCameraEffects()
        {
            if (fpsCamera == null)
                return;

            float bobAmount = IsMoving ? (IsSprinting ? 0.055f : crouched ? 0.012f : 0.03f) : 0f;
            bobTime += Time.deltaTime * (IsSprinting ? 12f : 8f);
            float bobY = Mathf.Sin(bobTime * 2f) * bobAmount;
            float bobX = Mathf.Cos(bobTime) * bobAmount * 0.65f;

            float targetEyeY = crouched ? crouchEyeHeight : standEyeHeight;
            Vector3 target = new Vector3(cameraBasePosition.x + bobX, targetEyeY + bobY, cameraBasePosition.z);
            Vector3 local = Vector3.Lerp(fpsCamera.transform.localPosition, target, 12f * Time.deltaTime);

            if (shakeTime > 0f)
            {
                shakeTime -= Time.deltaTime;
                local += Random.insideUnitSphere * shakeStrength * Mathf.Clamp01(shakeTime * 5f);
            }

            fpsCamera.transform.localPosition = local;

            if (flashlightRoot != null)
            {
                float swayX = Mathf.Sin(bobTime) * (IsMoving ? 0.008f : 0.002f);
                float swayY = Mathf.Cos(bobTime * 1.3f) * (IsMoving ? 0.006f : 0.0015f);
                flashlightRoot.localPosition = flashlightBasePosition + new Vector3(swayX, swayY, 0f);
                flashlightRoot.localRotation = flashlightBaseRotation * Quaternion.Euler(-pitch * 0.04f, swayX * 9f, swayY * 7f);
            }
        }

        public void TakeDamage(int amount, Vector3 source)
        {
            if (!IsAlive || gameManager == null ||
                (gameManager.State != GameState.Playing && gameManager.State != GameState.Chapter))
                return;

            health = Mathf.Max(0, health - amount);
            shakeTime = 0.22f;
            shakeStrength = 0.08f;

            if (hud != null)
            {
                hud.FlashDamage();
                hud.SetHealth(health, maxHealth);
            }

            if (health <= 0)
                gameManager.OnPlayerDied();
        }

        public void AddHealth(int amount)
        {
            health = Mathf.Min(maxHealth, health + amount);
            if (hud != null) hud.SetHealth(health, maxHealth);
        }

        public void ResetRun()
        {
            health = maxHealth;
            velocity = Vector3.zero;
            pitch = 0f;
            yaw = spawnRotation.eulerAngles.y;
            transform.position = spawnPosition;
            transform.rotation = spawnRotation;
            crouched = false;
            controller.height = standHeight;
            controller.center = new Vector3(0f, standHeight * 0.5f, 0f);
            shakeTime = 0f;
            bobTime = 0f;
            flashlightOn = true;
            if (hud != null)
            {
                hud.SetTorch(flashlightOn);
                hud.SetSprint(false);
            }
            if (fpsCamera != null)
            {
                fpsCamera.transform.localPosition = cameraBasePosition;
                fpsCamera.transform.localRotation = Quaternion.identity;
            }
            if (hud != null) hud.SetHealth(health, maxHealth);
        }

        /// <summary>Re-syncs look angles after the player is moved between level zones.</summary>
        public void ResetLook()
        {
            yaw = transform.eulerAngles.y;
            pitch = 0f;
            if (fpsCamera != null)
                fpsCamera.transform.localRotation = Quaternion.identity;
        }

        /// <summary>
        /// Moves the player between zones without leaving a CharacterController capsule gap.
        /// Used only by the opt-in chapter transition; all in-chapter doors are walked through.
        /// </summary>
        public void TeleportTo(Vector3 position, Quaternion rotation)
        {
            bool controllerEnabled = controller != null && controller.enabled;
            if (controller != null) controller.enabled = false;

            transform.position = position;
            transform.rotation = rotation;
            velocity = Vector3.zero;
            yaw = rotation.eulerAngles.y;
            pitch = 0f;
            crouched = false;

            if (controller != null)
            {
                controller.height = standHeight;
                controller.center = new Vector3(0f, standHeight * 0.5f, 0f);
                controller.enabled = controllerEnabled;
            }
            if (fpsCamera != null)
            {
                fpsCamera.transform.localPosition = new Vector3(cameraBasePosition.x, standEyeHeight, cameraBasePosition.z);
                fpsCamera.transform.localRotation = Quaternion.identity;
            }
        }

        public void SetCursorLock(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void ApplySensitivity(float value)
        {
            mouseSensitivity = Mathf.Clamp(value, 0.02f, 0.35f);
        }
    }
}
