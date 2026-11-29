using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastStand
{
    public class HUD : MonoBehaviour
    {
        public GameObject root;
        public TextMeshProUGUI healthText;
        public TextMeshProUGUI ammoText;
        public TextMeshProUGUI waveText;
        public TextMeshProUGUI timerText;
        public TextMeshProUGUI killsText;
        public TextMeshProUGUI objectiveText;
        public TextMeshProUGUI hitmarkerText;
        public TextMeshProUGUI pickupText;
        public TextMeshProUGUI reloadText;
        public TextMeshProUGUI torchText;
        public Image damageVignette;

        float hitmarkerTimer;
        float damageTimer;
        float pickupTimer;

        static readonly Color IdleHitmarker = new Color(0.86f, 0.9f, 0.88f, 0f);
        static readonly Color BloodRed = new Color(0.48f, 0.05f, 0.04f, 1f);

        public void SetVisible(bool visible)
        {
            if (root != null) root.SetActive(visible);
        }

        public void SetHealth(int health, int maxHealth)
        {
            if (healthText == null) return;
            healthText.text = health.ToString("000") + " <size=55%>/ " + maxHealth.ToString("000") + "</size>";
            healthText.color = health <= 30 ? new Color(0.85f, 0.18f, 0.14f) : new Color(0.82f, 0.84f, 0.79f);
        }

        public void SetAmmo(string value)
        {
            if (ammoText != null) ammoText.text = value;
        }

        public void SetWave(int current, int total)
        {
            if (waveText != null) waveText.text = "WAVE " + current.ToString("00") + " / " + total.ToString("00");
        }

        public void SetTimer(float elapsed)
        {
            if (timerText == null) return;
            int minutes = Mathf.FloorToInt(elapsed / 60f);
            int seconds = Mathf.FloorToInt(elapsed % 60f);
            timerText.text = minutes.ToString("00") + ":" + seconds.ToString("00");
        }

        public void SetKills(int kills)
        {
            if (killsText != null) killsText.text = "KILLS " + kills.ToString("00");
        }

        public void SetObjective(string message)
        {
            if (objectiveText != null) objectiveText.text = message;
        }

        public void SetReloading(bool reloading)
        {
            if (reloadText == null) return;
            reloadText.text = reloading ? "RELOADING..." : string.Empty;
            reloadText.color = reloading ? new Color(0.76f, 0.7f, 0.58f, 0.9f) : Color.clear;
        }

        public void SetTorch(bool on)
        {
            if (torchText == null) return;
            torchText.text = on ? "F  TORCH  ON" : "F  TORCH  OFF";
            torchText.color = on ? new Color(0.79f, 0.76f, 0.57f, 0.85f) : new Color(0.48f, 0.49f, 0.46f, 0.55f);
        }

        public void ShowHitmarker(bool headshot)
        {
            hitmarkerTimer = 0.16f;
            if (hitmarkerText != null)
            {
                hitmarkerText.text = headshot ? "X" : "x";
                hitmarkerText.color = headshot ? new Color(0.9f, 0.32f, 0.24f, 0.95f) : new Color(0.85f, 0.88f, 0.84f, 0.8f);
            }
        }

        public void FlashDamage()
        {
            damageTimer = 0.55f;
        }

        public void ShowPickup(string message)
        {
            pickupTimer = 1.8f;
            if (pickupText != null)
            {
                pickupText.text = message;
                pickupText.color = new Color(0.78f, 0.82f, 0.72f, 0.9f);
            }
        }

        void Update()
        {
            if (hitmarkerTimer > 0f)
            {
                hitmarkerTimer -= Time.unscaledDeltaTime;
                if (hitmarkerText != null && hitmarkerTimer <= 0f)
                    hitmarkerText.color = IdleHitmarker;
            }

            if (damageTimer > 0f)
            {
                damageTimer -= Time.unscaledDeltaTime;
                if (damageVignette != null)
                {
                    float alpha = Mathf.Clamp01(damageTimer / 0.55f) * 0.72f;
                    damageVignette.color = new Color(BloodRed.r, BloodRed.g, BloodRed.b, alpha);
                }
            }
            else if (damageVignette != null)
            {
                damageVignette.color = new Color(BloodRed.r, BloodRed.g, BloodRed.b, 0f);
            }

            if (pickupTimer > 0f)
            {
                pickupTimer -= Time.unscaledDeltaTime;
                if (pickupText != null && pickupTimer <= 0f)
                    pickupText.color = Color.clear;
            }
        }
    }
}
