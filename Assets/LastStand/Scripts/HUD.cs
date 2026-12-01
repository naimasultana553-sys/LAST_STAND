using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastStand
{
    public class HUD : MonoBehaviour
    {
        public GameObject root;
        public TextMeshProUGUI healthText;
        public Image healthBarFill;
        public TextMeshProUGUI ammoText;
        public TextMeshProUGUI waveText;
        public TextMeshProUGUI timerText;
        public TextMeshProUGUI killsText;
        public TextMeshProUGUI objectiveText;
        public TextMeshProUGUI hitmarkerText;
        public TextMeshProUGUI pickupText;
        public TextMeshProUGUI reloadText;
        public TextMeshProUGUI torchText;
        public TextMeshProUGUI sprintText;
        public TextMeshProUGUI grenadeText;
        public Image damageVignette;

        public GameObject interactPromptBox;
        public TextMeshProUGUI interactText;
        public GameObject skipButton;
        public GameObject pauseButton;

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
            if (healthText != null)
            {
                healthText.text = health.ToString("00") + " / " + maxHealth.ToString("00");
                healthText.color = health <= 30 ? new Color(0.9f, 0.2f, 0.16f) : new Color(0.91f, 0.9f, 0.85f);
            }
            if (healthBarFill != null)
                healthBarFill.fillAmount = maxHealth <= 0 ? 0f : Mathf.Clamp01((float)health / maxHealth);
        }

        public void SetAmmo(string value)
        {
            if (ammoText != null) ammoText.text = value;
        }

        public void SetWave(int current, int total)
        {
            if (waveText == null) return;
            waveText.text = "WAVE " + current.ToString("00") + " / " + total.ToString("00");
            waveText.gameObject.SetActive(true);
        }

        /// <summary>Chapter mode reuses the wave label slot for the location name.</summary>
        public void SetWaveLabel(string label)
        {
            if (waveText == null) return;
            waveText.text = label;
            waveText.gameObject.SetActive(true);
        }

        public void SetTimer(float elapsed)
        {
            if (timerText == null) return;
            int hours = Mathf.FloorToInt(elapsed / 3600f);
            int minutes = Mathf.FloorToInt(elapsed % 3600f / 60f);
            int seconds = Mathf.FloorToInt(elapsed % 60f);
            timerText.text = hours.ToString("00") + ":" + minutes.ToString("00") + ":" + seconds.ToString("00");
        }

        public void SetKills(int kills)
        {
            if (killsText == null) return;
            killsText.text = "KILLS " + kills.ToString("00");
            killsText.gameObject.SetActive(true);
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

        public void SetSprint(bool sprinting)
        {
            if (sprintText == null) return;
            sprintText.text = sprinting ? "SPRINT" : "WALK";
            sprintText.color = sprinting ? new Color(0.86f, 0.82f, 0.66f, 0.95f) : new Color(0.62f, 0.64f, 0.6f, 0.7f);
        }

        public void SetGrenades(int count)
        {
            if (grenadeText != null) grenadeText.text = "G  " + count.ToString("00");
        }

        public void SetInteractPrompt(string message, bool showMobileInteract)
        {
            bool visible = !string.IsNullOrEmpty(message);
            if (interactText != null) interactText.text = visible ? message : string.Empty;
            if (interactPromptBox != null) interactPromptBox.SetActive(visible);
        }

        public void SetApproachMode(bool approach)
        {
            if (skipButton != null) skipButton.SetActive(approach);
            if (waveText != null) waveText.gameObject.SetActive(!approach);
            if (killsText != null) killsText.gameObject.SetActive(!approach);
            if (objectiveText != null && !approach) objectiveText.text = string.Empty;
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
