using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastStand
{
    /// <summary>
    /// Service rifle viewmodel and hitscan combat. The same controller is used in the
    /// mansion approach and in the warehouse wave fight — no second weapon system.
    /// </summary>
    public class WeaponController : MonoBehaviour
    {
        [Header("References")]
        public GameManager gameManager;
        public Camera fpsCamera;
        public PlayerController player;
        public HUD hud;
        public AudioManager audioManager;
        public Transform weaponRoot;
        public Transform muzzle;
        public Light muzzleLight;
        public ParticleSystem muzzleFlash;
        public GameObject impactPrefab;
        public ParticleSystem bloodBurst;
        public Material grenadeMaterial;

        [Header("Weapon tuning")]
        public int magazineSize = 30;
        public int startingReserve = 120;
        public int startingGrenades = 3;
        public int damage = 34;
        public int headshotDamage = 100;
        public float fireInterval = 0.11f;
        public float reloadDuration = 2.05f;
        public float baseSpread = 0.005f;
        public float movingSpread = 0.018f;
        public float adsSpread = 0.001f;
        public float range = 120f;
        public float adsFov = 52f;
        public float hipFov = 74f;

        public LayerMask hitMask = ~0;

        int ammoInMagazine;
        int reserveAmmo;
        int grenadesRemaining;
        float nextFireTime;
        float muzzleTimer;
        bool reloading;
        bool aiming;
        Coroutine reloadRoutine;

        Vector3 weaponBasePosition;
        Quaternion weaponBaseRotation;
        Vector3 recoilOffset;
        Vector3 recoilRotation;

        public int AmmoInMagazine => ammoInMagazine;
        public int ReserveAmmo => reserveAmmo;
        public int GrenadesRemaining => grenadesRemaining;
        public bool IsReloading => reloading;
        public string AmmoText => ammoInMagazine.ToString("00") + " / " + reserveAmmo.ToString("000");

        bool CanFight => gameManager != null &&
            (gameManager.State == GameState.Playing || gameManager.State == GameState.Approach ||
             gameManager.State == GameState.Chapter) &&
            player != null && player.IsAlive;

        void Awake()
        {
            ammoInMagazine = magazineSize;
            reserveAmmo = startingReserve;
            grenadesRemaining = startingGrenades;
        }

        void Start()
        {
            if (weaponRoot != null)
            {
                weaponBasePosition = weaponRoot.localPosition;
                weaponBaseRotation = weaponRoot.localRotation;
            }
            if (muzzleLight != null)
                muzzleLight.enabled = false;
            if (fpsCamera != null)
                fpsCamera.fieldOfView = hipFov;
        }

        void Update()
        {
            UpdateMuzzleFlash();
            UpdateViewmodel();

            if (!CanFight)
                return;

            bool mouseAim = Mouse.current != null && Mouse.current.rightButton.isPressed;
            bool virtualAim = VirtualInput.Enabled && VirtualInput.AimHeld;
            aiming = (mouseAim || virtualAim) && !reloading;
            if (fpsCamera != null)
                fpsCamera.fieldOfView = Mathf.Lerp(fpsCamera.fieldOfView, aiming ? adsFov : hipFov, 12f * Time.deltaTime);

            bool keyboardReload = Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
            bool virtualReload = VirtualInput.Enabled && VirtualInput.ConsumeReload();
            if (keyboardReload || virtualReload)
                Reload();

            bool trigger = (Mouse.current != null && Mouse.current.leftButton.isPressed) ||
                           (VirtualInput.Enabled && VirtualInput.FireHeld);
            if (trigger && Time.time >= nextFireTime)
                TryShoot();

            bool virtualGrenade = VirtualInput.Enabled && VirtualInput.ConsumeGrenade();
            bool keyboardGrenade = Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame;
            if (virtualGrenade || keyboardGrenade)
                ThrowGrenade();
        }

        void UpdateViewmodel()
        {
            if (weaponRoot == null)
                return;

            float adsBlend = aiming ? 1f : 0f;
            Vector3 adsPos = new Vector3(0f, -0.155f, 0.32f);
            Vector3 targetPos = weaponBasePosition + recoilOffset;
            targetPos = Vector3.Lerp(targetPos, adsPos + recoilOffset * 0.35f, adsBlend);

            if (reloading)
            {
                float phase = Mathf.PingPong(Time.time * 2.2f, 1f);
                targetPos += new Vector3(0.08f, -0.22f * phase, -0.05f);
            }

            weaponRoot.localPosition = Vector3.Lerp(weaponRoot.localPosition, targetPos, 18f * Time.deltaTime);

            Quaternion targetRot = weaponBaseRotation * Quaternion.Euler(recoilRotation);
            if (reloading)
                targetRot *= Quaternion.Euler(28f, 18f, 0f);
            weaponRoot.localRotation = Quaternion.Slerp(weaponRoot.localRotation, targetRot, 16f * Time.deltaTime);

            recoilOffset = Vector3.Lerp(recoilOffset, Vector3.zero, 11f * Time.deltaTime);
            recoilRotation = Vector3.Lerp(recoilRotation, Vector3.zero, 13f * Time.deltaTime);
        }

        void UpdateMuzzleFlash()
        {
            if (muzzleTimer <= 0f)
                return;
            muzzleTimer -= Time.deltaTime;
            if (muzzleTimer <= 0f && muzzleLight != null)
                muzzleLight.enabled = false;
        }

        public bool TryShoot()
        {
            if (reloading || ammoInMagazine <= 0)
            {
                if (ammoInMagazine <= 0 && !reloading)
                    Reload();
                return false;
            }
            if (!CanFight)
                return false;

            nextFireTime = Time.time + fireInterval;
            ammoInMagazine--;
            Recoil();
            FlashMuzzle();
            if (audioManager != null) audioManager.PlayShot();
            if (hud != null) hud.SetAmmo(AmmoText);

            FireRaycast();
            return true;
        }

        void FireRaycast()
        {
            if (fpsCamera == null)
                return;

            float spread = aiming ? adsSpread : baseSpread;
            if (player != null && player.IsMoving)
                spread += movingSpread;
            if (player != null && player.IsCrouched)
                spread *= 0.6f;

            Vector3 direction = fpsCamera.transform.forward;
            direction += fpsCamera.transform.right * Random.Range(-spread, spread);
            direction += fpsCamera.transform.up * Random.Range(-spread, spread);
            direction.Normalize();

            Ray ray = new Ray(fpsCamera.transform.position, direction);
            if (!Physics.Raycast(ray, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Ignore))
                return;

            Zombie zombie = hit.collider.GetComponentInParent<Zombie>();
            bool headshot = hit.collider.gameObject.name.Contains("Head");

            if (zombie != null && !zombie.IsDead)
            {
                zombie.TakeDamage(headshot ? headshotDamage : damage, hit.point, headshot);
                PlayBloodBurst(hit.point, hit.normal, headshot);
                if (audioManager != null) audioManager.PlayFleshHit();
                if (hud != null) hud.ShowHitmarker(headshot);
            }
            else if (impactPrefab != null)
            {
                GameObject impact = Instantiate(impactPrefab, hit.point + hit.normal * 0.02f, Quaternion.LookRotation(hit.normal));
                Destroy(impact, 1.4f);
            }
        }

        void PlayBloodBurst(Vector3 point, Vector3 normal, bool headshot)
        {
            if (bloodBurst == null)
                return;
            bloodBurst.transform.position = point + normal * 0.03f;
            bloodBurst.transform.rotation = Quaternion.LookRotation(normal);
            bloodBurst.Emit(headshot ? 22 : 12);
        }

        void Recoil()
        {
            recoilOffset += new Vector3(Random.Range(-0.012f, 0.012f), 0.028f, -0.055f);
            recoilRotation += new Vector3(-2.4f, Random.Range(-0.8f, 0.8f), 0f);
        }

        void FlashMuzzle()
        {
            if (muzzleLight != null)
            {
                muzzleLight.enabled = true;
                muzzleLight.intensity = 5.5f;
                muzzleTimer = 0.055f;
            }
            if (muzzleFlash != null)
                muzzleFlash.Play();
        }

        public void Reload()
        {
            if (!CanFight || reloading || ammoInMagazine >= magazineSize || reserveAmmo <= 0)
                return;
            reloadRoutine = StartCoroutine(ReloadRoutine());
        }

        IEnumerator ReloadRoutine()
        {
            reloading = true;
            aiming = false;
            if (audioManager != null) audioManager.PlayReload();
            if (hud != null) hud.SetReloading(true);

            yield return new WaitForSeconds(reloadDuration);

            int needed = magazineSize - ammoInMagazine;
            int loaded = Mathf.Min(needed, reserveAmmo);
            ammoInMagazine += loaded;
            reserveAmmo -= loaded;
            reloading = false;
            reloadRoutine = null;
            if (hud != null)
            {
                hud.SetReloading(false);
                hud.SetAmmo(AmmoText);
            }
        }

        public void AddAmmo(int amount)
        {
            reserveAmmo += Mathf.Max(0, amount);
            if (hud != null) hud.SetAmmo(AmmoText);
        }

        public void CancelReload()
        {
            if (reloadRoutine != null)
                StopCoroutine(reloadRoutine);
            reloadRoutine = null;
            reloading = false;
            if (hud != null) hud.SetReloading(false);
        }

        public void ThrowGrenade()
        {
            if (!CanFight || grenadesRemaining <= 0 || fpsCamera == null)
                return;

            grenadesRemaining--;
            GameObject grenade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            grenade.name = "Grenade";
            grenade.transform.position = fpsCamera.transform.position + fpsCamera.transform.forward * 0.6f;
            grenade.transform.localScale = Vector3.one * 0.14f;
            if (grenadeMaterial != null)
            {
                Renderer renderer = grenade.GetComponent<Renderer>();
                if (renderer != null) renderer.sharedMaterial = grenadeMaterial;
            }

            Rigidbody body = grenade.AddComponent<Rigidbody>();
            body.mass = 0.45f;
            body.velocity = fpsCamera.transform.forward * 15f + Vector3.up * 4.5f;
            body.angularVelocity = Random.insideUnitSphere * 8f;
            StartCoroutine(Detonate(grenade, 1.85f));
            if (hud != null) hud.SetGrenades(grenadesRemaining);
        }

        IEnumerator Detonate(GameObject grenade, float delay)
        {
            yield return new WaitForSeconds(delay);

            Vector3 point = grenade != null ? grenade.transform.position : transform.position;
            if (grenade != null) Destroy(grenade);

            if (audioManager != null) audioManager.PlayGrenade();
            if (impactPrefab != null)
            {
                for (int i = 0; i < 5; i++)
                {
                    Vector3 offset = Random.insideUnitSphere * 1.4f;
                    GameObject burst = Instantiate(impactPrefab, point + offset, Random.rotation);
                    Destroy(burst, 1.1f);
                }
            }

            Zombie[] zombies = FindObjectsByType<Zombie>(FindObjectsSortMode.None);
            foreach (Zombie zombie in zombies)
            {
                if (zombie == null || zombie.IsDead) continue;
                float distance = Vector3.Distance(zombie.transform.position, point);
                if (distance <= 6.5f)
                    zombie.TakeDamage(Mathf.RoundToInt(Mathf.Lerp(160f, 40f, distance / 6.5f)), point, false);
            }
        }

        public void ResetWeapon()
        {
            CancelReload();
            ammoInMagazine = magazineSize;
            reserveAmmo = startingReserve;
            grenadesRemaining = startingGrenades;
            nextFireTime = 0f;
            aiming = false;
            recoilOffset = Vector3.zero;
            recoilRotation = Vector3.zero;
            if (fpsCamera != null) fpsCamera.fieldOfView = hipFov;
            if (hud != null)
            {
                hud.SetAmmo(AmmoText);
                hud.SetGrenades(grenadesRemaining);
                hud.SetReloading(false);
            }
        }
    }
}
