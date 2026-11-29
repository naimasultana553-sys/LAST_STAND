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

        [Header("Movement")]
        public float walkSpeed = 3.4f;
        public float sprintSpeed = 5.6f;
        public float crouchSpeed = 1.8f;
        public float acceleration = 14f;
        public float gravity = -22f;
        public float standHeight = 1.75f;
        public float crouchHeight = 1.05f;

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

        public bool IsAlive => health > 0;
        public int Health => health;
        public bool IsMoving { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsCrouched => crouched;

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
        }

        void Update()
        {
            if (gameManager == null || gameManager.State != GameState.Playing || !IsAlive)
            {
                IsMoving = false;
                IsSprinting = false;
                return;
            }

            ReadLook();
            Move();
            UpdateCameraEffects();
        }

        void ReadLook()
        {
            if (Mouse.current == null)
                return;

            Vector2 delta = Mouse.current.delta.ReadValue() * mouseSensitivity;
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -pitchLimit, pitchLimit);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (fpsCamera != null)
                fpsCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void Move()
        {
            if (Keyboard.current == null)
                return;

            Vector2 input = Vector2.zero;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) input.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) input.y -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input.x += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input.x -= 1f;
            input = Vector2.ClampMagnitude(input, 1f);

            bool wantsCrouch = Keyboard.current.cKey.isPressed || Keyboard.current.leftCtrlKey.isPressed;
            SetCrouch(wantsCrouch);

            IsSprinting = !crouched && input.y > 0.1f && Keyboard.current.leftShiftKey.isPressed;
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
            float delta = targetHeight - controller.height;
            controller.height = targetHeight;
            controller.center = new Vector3(0f, targetHeight * 0.5f, 0f);
            if (delta < 0f)
                transform.position += Vector3.up * delta;
        }

        void UpdateCameraEffects()
        {
            if (fpsCamera == null)
                return;

            float bobAmount = IsMoving ? (IsSprinting ? 0.055f : crouched ? 0.012f : 0.03f) : 0f;
            bobTime += Time.deltaTime * (IsSprinting ? 12f : 8f);
            float bobY = Mathf.Sin(bobTime * 2f) * bobAmount;
            float bobX = Mathf.Cos(bobTime) * bobAmount * 0.65f;

            Vector3 local = fpsCamera.transform.localPosition;
            local.x = Mathf.Lerp(local.x, bobX, 12f * Time.deltaTime);
            local.y = Mathf.Lerp(local.y, bobY, 12f * Time.deltaTime);

            if (shakeTime > 0f)
            {
                shakeTime -= Time.deltaTime;
                local += Random.insideUnitSphere * shakeStrength * Mathf.Clamp01(shakeTime * 5f);
            }

            fpsCamera.transform.localPosition = local;
        }

        public void TakeDamage(int amount, Vector3 source)
        {
            if (!IsAlive || gameManager == null || gameManager.State != GameState.Playing)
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
            if (fpsCamera != null)
            {
                fpsCamera.transform.localPosition = Vector3.zero;
                fpsCamera.transform.localRotation = Quaternion.identity;
            }
            if (hud != null) hud.SetHealth(health, maxHealth);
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
