using UnityEngine;

namespace LastStand
{
    public enum PickupKind
    {
        Health,
        Ammo
    }

    public class Pickup : MonoBehaviour
    {
        public PickupKind kind;
        public int amount = 35;
        public float respawnDelay = 24f;
        public float bobHeight = 0.12f;
        public float spinSpeed = 42f;

        GameManager gameManager;
        Vector3 startPosition;
        float respawnTimer;
        bool available = true;
        Renderer[] renderers;
        Collider trigger;

        void Awake()
        {
            startPosition = transform.position;
            renderers = GetComponentsInChildren<Renderer>();
            trigger = GetComponent<Collider>();
        }

        public void Initialize(GameManager manager)
        {
            gameManager = manager;
        }

        void Update()
        {
            if (!available)
            {
                respawnTimer -= Time.deltaTime;
                if (respawnTimer <= 0f)
                    SetAvailable(true);
                return;
            }

            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
            Vector3 pos = startPosition;
            pos.y += Mathf.Sin(Time.time * 2.2f + transform.position.x) * bobHeight;
            transform.position = pos;
        }

        void OnTriggerEnter(Collider other)
        {
            if (!available || gameManager == null ||
                (gameManager.State != GameState.Playing && gameManager.State != GameState.Chapter))
                return;

            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null || !player.IsAlive)
                return;

            bool consumed = false;
            if (kind == PickupKind.Health && player.Health < player.maxHealth)
            {
                player.AddHealth(amount);
                consumed = true;
            }
            else if (kind == PickupKind.Ammo && gameManager.Weapon != null)
            {
                gameManager.Weapon.AddAmmo(amount);
                consumed = true;
            }

            if (!consumed)
                return;

            if (gameManager.Audio != null)
                gameManager.Audio.PlayPickup();
            if (gameManager.Hud != null)
                gameManager.Hud.ShowPickup(kind == PickupKind.Health ? "MEDKIT +" + amount : "AMMO +" + amount);

            SetAvailable(false);
            respawnTimer = respawnDelay;
        }

        void SetAvailable(bool value)
        {
            available = value;
            if (trigger != null) trigger.enabled = value;
            if (renderers != null)
            {
                foreach (Renderer renderer in renderers)
                    renderer.enabled = value;
            }
        }

        public void ForceRespawn()
        {
            respawnTimer = 0f;
            SetAvailable(true);
        }
    }
}
