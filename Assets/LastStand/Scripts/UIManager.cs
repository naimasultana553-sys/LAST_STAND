using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LastStand
{
    public class UIManager : MonoBehaviour
    {
        public GameManager gameManager;
        public GameObject homePanel;
        public GameObject pausePanel;
        public GameObject settingsPanel;
        public GameObject victoryPanel;
        public GameObject defeatPanel;

        public TextMeshProUGUI victoryStatsText;
        public TextMeshProUGUI defeatStatsText;
        public TextMeshProUGUI sensitivityLabel;
        public TextMeshProUGUI volumeLabel;

        public Slider sensitivitySlider;
        public Slider volumeSlider;

        public CanvasGroup fadeOverlay;
        public Image fadeImage;
        public Color fadeColor = new Color(0.06f, 0.02f, 0.015f, 1f);
        public float transitionDuration = 0.3f;

        bool settingsOpen;
        Coroutine fadeRoutine;

        void Start()
        {
            if (sensitivitySlider != null)
            {
                sensitivitySlider.minValue = 0.02f;
                sensitivitySlider.maxValue = 0.3f;
                sensitivitySlider.value = 0.11f;
                sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
            }
            if (volumeSlider != null)
            {
                volumeSlider.minValue = 0f;
                volumeSlider.maxValue = 1f;
                volumeSlider.value = 0.85f;
                volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            }
            UpdateLabels();
        }

        void Update()
        {
            if (gameManager == null)
                return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (settingsOpen)
                    CloseSettings();
                else if (gameManager.State == GameState.Playing)
                    gameManager.PauseGame();
                else if (gameManager.State == GameState.Paused)
                    gameManager.ResumeGame();
            }

            if (gameManager.State == GameState.Home && !settingsOpen && Keyboard.current != null)
            {
                if (Keyboard.current.anyKey.wasPressedThisFrame)
                    gameManager.StartGame();
            }
        }

        public void ShowHome()
        {
            settingsOpen = false;
            SetPanel(homePanel, true);
            SetPanel(pausePanel, false);
            SetPanel(settingsPanel, false);
            SetPanel(victoryPanel, false);
            SetPanel(defeatPanel, false);
        }

        public void ShowPlaying()
        {
            settingsOpen = false;
            SetPanel(homePanel, false);
            SetPanel(pausePanel, false);
            SetPanel(settingsPanel, false);
            SetPanel(victoryPanel, false);
            SetPanel(defeatPanel, false);
        }

        public void ShowPause(bool visible)
        {
            SetPanel(pausePanel, visible);
            if (!visible) settingsOpen = false;
            SetPanel(settingsPanel, settingsOpen);
        }

        public void ShowVictory(RunStats stats)
        {
            if (victoryStatsText != null)
            {
                victoryStatsText.text =
                    "KILLS  " + stats.kills.ToString("00") +
                    "\nWAVES  " + stats.wavesCleared.ToString("00") + " / 03" +
                    "\nTIME   " + stats.TimeText;
            }
            SetPanel(victoryPanel, true);
            SetPanel(pausePanel, false);
            SetPanel(settingsPanel, false);
        }

        public void ShowDefeat(RunStats stats)
        {
            if (defeatStatsText != null)
            {
                defeatStatsText.text =
                    "KILLS  " + stats.kills.ToString("00") +
                    "\nWAVE   " + Mathf.Max(1, stats.wavesCleared + 1).ToString("00") + " / 03" +
                    "\nTIME   " + stats.TimeText;
            }
            SetPanel(defeatPanel, true);
            SetPanel(pausePanel, false);
            SetPanel(settingsPanel, false);
        }

        public void OpenSettings()
        {
            settingsOpen = true;
            SetPanel(settingsPanel, true);
            UpdateLabels();
        }

        public void CloseSettings()
        {
            settingsOpen = false;
            SetPanel(settingsPanel, false);
        }

        public bool IsSettingsOpen => settingsOpen;

        public void Transition(Action onMidpoint)
        {
            if (fadeRoutine != null)
                StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(FadeRoutine(onMidpoint));
        }

        IEnumerator FadeRoutine(Action onMidpoint)
        {
            if (fadeOverlay == null)
            {
                onMidpoint?.Invoke();
                yield break;
            }

            float half = Mathf.Max(0.05f, transitionDuration);
            float t = 0f;
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.blocksRaycasts = true;
            while (t < half)
            {
                t += Time.unscaledDeltaTime;
                SetFade(Mathf.Clamp01(t / half));
                yield return null;
            }

            onMidpoint?.Invoke();

            t = 0f;
            while (t < half)
            {
                t += Time.unscaledDeltaTime;
                SetFade(1f - Mathf.Clamp01(t / half));
                yield return null;
            }
            SetFade(0f);
            fadeOverlay.blocksRaycasts = false;
            fadeOverlay.gameObject.SetActive(false);
            fadeRoutine = null;
        }

        void SetFade(float alpha)
        {
            if (fadeImage == null) return;
            Color color = fadeColor;
            color.a = alpha;
            fadeImage.color = color;
            if (fadeOverlay != null) fadeOverlay.alpha = 1f;
        }

        void OnSensitivityChanged(float value)
        {
            if (gameManager != null && gameManager.Player != null)
                gameManager.Player.ApplySensitivity(value);
            UpdateLabels();
        }

        void OnVolumeChanged(float value)
        {
            if (gameManager != null && gameManager.Audio != null)
                gameManager.Audio.SetVolume(value);
            UpdateLabels();
        }

        void UpdateLabels()
        {
            if (sensitivityLabel != null && sensitivitySlider != null)
                sensitivityLabel.text = "MOUSE  " + sensitivitySlider.value.ToString("0.00");
            if (volumeLabel != null && volumeSlider != null)
                volumeLabel.text = "VOLUME  " + Mathf.RoundToInt(volumeSlider.value * 100f).ToString("00") + "%";
        }

        static void SetPanel(GameObject panel, bool visible)
        {
            if (panel != null) panel.SetActive(visible);
        }
    }
}
