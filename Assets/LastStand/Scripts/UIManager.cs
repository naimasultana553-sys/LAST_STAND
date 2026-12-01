using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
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
        public GameObject continueButton;

        public TextMeshProUGUI victoryTitle;
        public TextMeshProUGUI victorySubtitle;
        public TextMeshProUGUI victoryStatsText;
        public TextMeshProUGUI defeatStatsText;
        public TextMeshProUGUI sensitivityLabel;
        public TextMeshProUGUI volumeLabel;
        public TextMeshProUGUI fullscreenLabel;

        public Slider sensitivitySlider;
        public Slider volumeSlider;

        public CanvasGroup fadeOverlay;
        public Image fadeImage;
        public Color fadeColor = new Color(0.06f, 0.02f, 0.015f, 1f);
        public float transitionDuration = 0.3f;

        bool settingsOpen;
        bool fullscreen = true;
        Coroutine fadeRoutine;

        const string FullscreenPref = "LastStand.Fullscreen";

        void Start()
        {
            EnsureUiInput();

            fullscreen = PlayerPrefs.GetInt(FullscreenPref, 1) == 1;
            ApplyFullscreen(fullscreen);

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

        void EnsureUiInput()
        {
            EventSystem eventSystem = FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject eventSystemGo = new GameObject("EventSystem");
                eventSystem = eventSystemGo.AddComponent<EventSystem>();
            }

            InputSystemUIInputModule module = eventSystem.GetComponent<InputSystemUIInputModule>();
            if (module == null)
                module = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();

            // Always rebuild the default UI actions at runtime. Actions serialized in the
            // scene can point at editor-only assets and silently stop receiving clicks
            // in a Windows player. Disable first so the module re-hooks the fresh actions.
            module.enabled = false;
            module.UnassignActions();
            module.AssignDefaultActions();
            module.enabled = true;
        }

        void Update()
        {
            if (gameManager == null)
                return;

            if (VirtualInput.Enabled && VirtualInput.ConsumePause())
                TogglePause();

            if (Keyboard.current == null)
                return;

            bool escape = Keyboard.current.escapeKey.wasPressedThisFrame;
            bool pauseKey = Keyboard.current.pKey.wasPressedThisFrame;

            if (settingsOpen)
            {
                if (escape)
                    CloseSettings();
                return;
            }

            if (escape || pauseKey)
                TogglePause();
        }

        void TogglePause()
        {
            if (gameManager == null)
                return;
            if (gameManager.CanPause)
                gameManager.PauseGame();
            else if (gameManager.State == GameState.Paused)
                gameManager.ResumeGame();
        }

        public void StartGame()
        {
            if (gameManager != null) gameManager.StartGame();
        }

        public void PauseGame()
        {
            if (gameManager != null) gameManager.PauseGame();
        }

        public void SkipApproach()
        {
            if (gameManager != null) gameManager.SkipApproach();
        }

        public void ContinueChapter()
        {
            if (gameManager != null) gameManager.ContinueToChapter();
        }

        public void QuitGame()
        {
            if (gameManager != null) gameManager.QuitGame();
        }

        public void ResumeGame()
        {
            if (gameManager != null) gameManager.ResumeGame();
        }

        public void ReturnHome()
        {
            if (gameManager != null) gameManager.ReturnHome();
        }

        public void RestartRun()
        {
            if (gameManager != null) gameManager.RestartRun();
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
            if (victoryTitle != null) victoryTitle.text = "SURVIVOR";
            if (victorySubtitle != null) victorySubtitle.text = "DAWN FOUND YOU STILL BREATHING";
            if (victoryStatsText != null)
            {
                victoryStatsText.text =
                    "KILLS  " + stats.kills.ToString("00") +
                    "\nWAVES  " + stats.wavesCleared.ToString("00") + " / 03" +
                    "\nTIME   " + stats.TimeText;
            }
            SetPanel(continueButton, true);
            SetPanel(victoryPanel, true);
            SetPanel(pausePanel, false);
            SetPanel(settingsPanel, false);
        }

        /// <summary>Chapter ending reuses the victory panel with different copy.</summary>
        public void ShowEscaped(RunStats stats)
        {
            if (victoryTitle != null) victoryTitle.text = "ESCAPED";
            if (victorySubtitle != null) victorySubtitle.text = "THE CAR VANISHES INTO THE NIGHT";
            if (victoryStatsText != null)
            {
                victoryStatsText.text =
                    "KILLS  " + stats.kills.ToString("00") +
                    "\nCHAPTER  MANSION SEARCH" +
                    "\nTIME   " + stats.TimeText;
            }
            SetPanel(continueButton, false);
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

        public void ToggleFullscreen()
        {
            ApplyFullscreen(!fullscreen);
        }

        public void ApplyFullscreen(bool value)
        {
            fullscreen = value;
            Screen.fullScreenMode = FullScreenMode.ExclusiveFullScreen;
            Screen.fullScreen = value;
            PlayerPrefs.SetInt(FullscreenPref, value ? 1 : 0);
            PlayerPrefs.Save();
            UpdateLabels();
        }

        void UpdateLabels()
        {
            if (sensitivityLabel != null && sensitivitySlider != null)
                sensitivityLabel.text = "MOUSE  " + sensitivitySlider.value.ToString("0.00");
            if (volumeLabel != null && volumeSlider != null)
                volumeLabel.text = "VOLUME  " + Mathf.RoundToInt(volumeSlider.value * 100f).ToString("00") + "%";
            if (fullscreenLabel != null)
                fullscreenLabel.text = fullscreen ? "FULLSCREEN  ON" : "FULLSCREEN  OFF";
        }

        static void SetPanel(GameObject panel, bool visible)
        {
            if (panel != null) panel.SetActive(visible);
        }
    }
}
