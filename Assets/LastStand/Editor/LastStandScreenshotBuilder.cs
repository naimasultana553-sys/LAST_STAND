using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LastStand.Editor
{
    /// <summary>
    /// Renders portfolio screenshots from the built LAST STAND scene without entering Play Mode.
    /// The scene is deliberately not saved, so these camera/panel preview changes never affect gameplay.
    /// </summary>
    public static class LastStandScreenshotBuilder
    {
        const int Width = 1600;
        const int Height = 900;

        static readonly Dictionary<Light, float> OriginalLightIntensities = new Dictionary<Light, float>();
        static readonly Dictionary<VolumeProfile, float> OriginalExposure = new Dictionary<VolumeProfile, float>();

        [MenuItem("Last Stand/Capture Portfolio Screenshots")]
        public static void Capture()
        {
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs", "screenshots"));
            Directory.CreateDirectory(output);

            Scene scene = EditorSceneManager.OpenScene(LastStandBuilder.ScenePath, OpenSceneMode.Single);
            CacheLighting();

            Camera homeCamera = Find<Camera>("HomeCamera");
            Camera fpsCamera = Find<Camera>("FPSCamera");
            Canvas canvas = Find<Canvas>("UI_Canvas");
            HUD hud = Find<HUD>("HUD");
            UIManager ui = Find<UIManager>("UI_Canvas");
            GameObject warehouse = FindGameObject("WAREHOUSE");
            GameObject approach = FindGameObject("JUNGLE_APPROACH");
            GameObject chapterRoot = FindGameObject("MANSION_CHAPTER");
            Volume volume = Find<Volume>("GlobalVolume");
            VolumeProfile warehouseProfile = volume != null ? volume.sharedProfile : null;
            VolumeProfile approachProfile = Find<ApproachEnvironment>("ApproachEnvironment") != null
                ? Find<ApproachEnvironment>("ApproachEnvironment").approachProfile
                : null;

            bool warehouseActive = warehouse != null && warehouse.activeSelf;
            bool approachActive = approach != null && approach.activeSelf;
            bool chapterActive = chapterRoot != null && chapterRoot.activeSelf;
            RenderMode originalCanvasMode = canvas != null ? canvas.renderMode : RenderMode.ScreenSpaceOverlay;
            Camera originalCanvasCamera = canvas != null ? canvas.worldCamera : null;
            Vector3 homePos = homeCamera != null ? homeCamera.transform.position : Vector3.zero;
            Quaternion homeRot = homeCamera != null ? homeCamera.transform.rotation : Quaternion.identity;
            Vector3 fpsPos = fpsCamera != null ? fpsCamera.transform.position : Vector3.zero;
            Quaternion fpsRot = fpsCamera != null ? fpsCamera.transform.rotation : Quaternion.identity;
            float homeFov = homeCamera != null ? homeCamera.fieldOfView : 58f;
            float fpsFov = fpsCamera != null ? fpsCamera.fieldOfView : 74f;
            Color fogColor = RenderSettings.fogColor;
            float fogDensity = RenderSettings.fogDensity;
            Color ambient = RenderSettings.ambientLight;

            try
            {
                if (canvas != null)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = homeCamera;
                    canvas.planeDistance = 1f;
                }

                ConfigureWarehouse(warehouse, approach, volume, warehouseProfile);
                Render(homeCamera, Path.Combine(output, "01-home-screen.png"), () =>
                {
                    ShowOnly(ui, hud, ui != null ? ui.homePanel : null);
                    if (homeCamera != null)
                    {
                        homeCamera.transform.position = new Vector3(-0.4f, 1.76f, -12.2f);
                        LookAt(homeCamera, new Vector3(-1.4f, 1.4f, 8.5f));
                        homeCamera.fieldOfView = 56f;
                    }
                });

                Render(fpsCamera, Path.Combine(output, "02-warehouse-combat.png"), () =>
                {
                    ShowOnly(ui, hud, null);
                    if (hud != null) ConfigureHud(hud, "ELIMINATE THE INFECTED", 2, 74, 16);
                    if (fpsCamera != null)
                    {
                        fpsCamera.transform.position = new Vector3(0f, 1.78f, -11f);
                        LookAt(fpsCamera, new Vector3(0f, 1.45f, 5f));
                        fpsCamera.fieldOfView = 76f;
                    }
                    SpawnZombies(new[]
                    {
                        new Vector3(-4.2f, 0f, 1.5f),
                        new Vector3(3.6f, 0f, 3.5f),
                        new Vector3(-1.2f, 0f, 7.5f),
                        new Vector3(5.2f, 0f, 9f)
                    });
                });

                Render(fpsCamera, Path.Combine(output, "03-zombie-variants.png"), () =>
                {
                    ShowOnly(ui, hud, null);
                    if (hud != null) ConfigureHud(hud, "INFECTED VARIANTS", 3, 91, 10);
                    if (fpsCamera != null)
                    {
                        fpsCamera.transform.position = new Vector3(0f, 1.7f, -4.5f);
                        LookAt(fpsCamera, new Vector3(0f, 1.55f, 6f));
                        fpsCamera.fieldOfView = 66f;
                    }
                    SpawnZombies(new[]
                    {
                        new Vector3(-4.2f, 0f, 5f),
                        new Vector3(-1.4f, 0f, 5.6f),
                        new Vector3(1.6f, 0f, 5.4f),
                        new Vector3(4.5f, 0f, 5.1f)
                    });
                });

                ConfigureApproach(warehouse, approach, volume, approachProfile);
                Render(fpsCamera, Path.Combine(output, "04-mansion-approach.png"), () =>
                {
                    ShowOnly(ui, hud, null);
                    if (hud != null) ConfigureHud(hud, "REACH THE MANSION", 0, 24, 0);
                    if (fpsCamera != null)
                    {
                        fpsCamera.transform.position = new Vector3(0f, 1.78f, -16f);
                        LookAt(fpsCamera, new Vector3(0f, 5.5f, 26f));
                        fpsCamera.fieldOfView = 70f;
                    }
                });

                Render(fpsCamera, Path.Combine(output, "05-mansion-door.png"), () =>
                {
                    ShowOnly(ui, hud, null);
                    if (hud != null)
                    {
                        ConfigureHud(hud, "OPEN THE GRAND WOODEN DOOR", 0, 34, 0);
                        hud.SetInteractPrompt("Press E to Open Door", false);
                    }
                    if (fpsCamera != null)
                    {
                        fpsCamera.transform.position = new Vector3(0f, 1.75f, 20f);
                        LookAt(fpsCamera, new Vector3(0f, 3f, 26f));
                        fpsCamera.fieldOfView = 68f;
                    }
                });

                ConfigureChapter(warehouse, approach, chapterRoot, volume, warehouseProfile);
                Render(fpsCamera, Path.Combine(output, "09-mansion-chapter.png"), () =>
                {
                    ShowOnly(ui, hud, null);
                    if (hud != null)
                    {
                        ConfigureHud(hud, "CLEAR THE FOYER  10 / 10", 0, 74, 10);
                        hud.SetWaveLabel("MANSION SEARCH");
                        hud.SetObjective("CLEAR THE FOYER  10 / 10");
                    }
                    if (fpsCamera != null)
                    {
                        Vector3 origin = chapterRoot != null ? chapterRoot.transform.position : Vector3.zero;
                        fpsCamera.transform.position = origin + new Vector3(0f, 1.78f, -7f);
                        LookAt(fpsCamera, origin + new Vector3(0f, 1.55f, 5f));
                        fpsCamera.fieldOfView = 72f;
                    }
                });

                ConfigureWarehouse(warehouse, approach, volume, warehouseProfile);
                Render(homeCamera, Path.Combine(output, "06-pause-panel.png"), () =>
                {
                    ShowOnly(ui, hud, ui != null ? ui.pausePanel : null);
                    if (homeCamera != null)
                    {
                        homeCamera.transform.position = new Vector3(0f, 1.7f, -10.5f);
                        LookAt(homeCamera, new Vector3(0f, 2.2f, 6f));
                        homeCamera.fieldOfView = 62f;
                    }
                });

                Render(homeCamera, Path.Combine(output, "07-settings-panel.png"), () =>
                {
                    ShowOnly(ui, hud, ui != null ? ui.settingsPanel : null);
                    if (ui != null)
                    {
                        if (ui.sensitivityLabel != null) ui.sensitivityLabel.text = "MOUSE  0.11";
                        if (ui.volumeLabel != null) ui.volumeLabel.text = "VOLUME  85%";
                        if (ui.fullscreenLabel != null) ui.fullscreenLabel.text = "FULLSCREEN  ON";
                    }
                });

                Render(homeCamera, Path.Combine(output, "08-results-panel.png"), () =>
                {
                    ShowOnly(ui, hud, ui != null ? ui.victoryPanel : null);
                    if (ui != null && ui.victoryStatsText != null)
                        ui.victoryStatsText.text = "KILLS    18\nWAVES   3 / 3\nTIME    02:41";
                });

                Debug.Log("LAST STAND portfolio screenshots written to " + output);
            }
            finally
            {
                if (canvas != null)
                {
                    canvas.renderMode = originalCanvasMode;
                    canvas.worldCamera = originalCanvasCamera;
                }

                if (homeCamera != null)
                {
                    homeCamera.transform.position = homePos;
                    homeCamera.transform.rotation = homeRot;
                    homeCamera.fieldOfView = homeFov;
                }

                if (fpsCamera != null)
                {
                    fpsCamera.transform.position = fpsPos;
                    fpsCamera.transform.rotation = fpsRot;
                    fpsCamera.fieldOfView = fpsFov;
                }

                if (warehouse != null) warehouse.SetActive(warehouseActive);
                if (approach != null) approach.SetActive(approachActive);
                if (chapterRoot != null) chapterRoot.SetActive(chapterActive);
                if (volume != null) volume.sharedProfile = warehouseProfile;
                RenderSettings.fogColor = fogColor;
                RenderSettings.fogDensity = fogDensity;
                RenderSettings.ambientLight = ambient;
                RestoreLighting();
                RestoreExposure();
            }
        }

        static void ConfigureWarehouse(GameObject warehouse, GameObject approach, Volume volume, VolumeProfile profile)
        {
            if (warehouse != null) warehouse.SetActive(true);
            if (approach != null) approach.SetActive(false);
            if (volume != null) volume.sharedProfile = profile;
            RenderSettings.fogColor = new Color(0.12f, 0.13f, 0.13f);
            RenderSettings.fogDensity = 0.016f;
            RenderSettings.ambientLight = new Color(0.36f, 0.39f, 0.38f);
            SetLightMultiplier(2.4f);
            SetExposure(profile, 1.05f);
        }

        static void ConfigureApproach(GameObject warehouse, GameObject approach, Volume volume, VolumeProfile profile)
        {
            if (warehouse != null) warehouse.SetActive(false);
            if (approach != null) approach.SetActive(true);
            if (volume != null) volume.sharedProfile = profile;
            RenderSettings.fogColor = new Color(0.16f, 0.18f, 0.22f);
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.ambientLight = new Color(0.52f, 0.56f, 0.62f);
            SetLightMultiplier(2.8f);
            SetExposure(profile, 1.2f);
        }

        static void ConfigureChapter(GameObject warehouse, GameObject approach, GameObject chapter,
            Volume volume, VolumeProfile profile)
        {
            if (warehouse != null) warehouse.SetActive(false);
            if (approach != null) approach.SetActive(false);
            if (chapter != null) chapter.SetActive(true);
            if (volume != null) volume.sharedProfile = profile;
            RenderSettings.fogColor = new Color(0.1f, 0.09f, 0.085f);
            RenderSettings.fogDensity = 0.018f;
            RenderSettings.ambientLight = new Color(0.4f, 0.37f, 0.34f);
            SetLightMultiplier(2.6f);
            SetExposure(profile, 1.15f);
        }

        static void CacheLighting()
        {
            OriginalLightIntensities.Clear();
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
                OriginalLightIntensities[lights[i]] = lights[i].intensity;
        }

        static void SetLightMultiplier(float multiplier)
        {
            foreach (KeyValuePair<Light, float> entry in OriginalLightIntensities)
            {
                if (entry.Key != null) entry.Key.intensity = entry.Value * multiplier;
            }
        }

        static void RestoreLighting()
        {
            foreach (KeyValuePair<Light, float> entry in OriginalLightIntensities)
            {
                if (entry.Key != null) entry.Key.intensity = entry.Value;
            }
            OriginalLightIntensities.Clear();
        }

        static void SetExposure(VolumeProfile profile, float value)
        {
            if (profile == null || !profile.TryGet(out ColorAdjustments color)) return;
            if (!OriginalExposure.ContainsKey(profile)) OriginalExposure[profile] = color.postExposure.value;
            color.postExposure.Override(value);
        }

        static void RestoreExposure()
        {
            foreach (KeyValuePair<VolumeProfile, float> entry in OriginalExposure)
            {
                if (entry.Key != null && entry.Key.TryGet(out ColorAdjustments color))
                    color.postExposure.Override(entry.Value);
            }
            OriginalExposure.Clear();
        }

        static void ShowOnly(UIManager ui, HUD hud, GameObject activePanel)
        {
            if (ui != null)
            {
                SetActive(ui.homePanel, activePanel == ui.homePanel);
                SetActive(ui.pausePanel, activePanel == ui.pausePanel);
                SetActive(ui.settingsPanel, activePanel == ui.settingsPanel);
                SetActive(ui.victoryPanel, activePanel == ui.victoryPanel);
                SetActive(ui.defeatPanel, activePanel == ui.defeatPanel);
                if (ui.fadeOverlay != null) ui.fadeOverlay.alpha = 0f;
            }

            if (hud != null)
            {
                hud.SetVisible(activePanel == null);
                if (ui != null && ui.pausePanel != null && ui.settingsPanel != null)
                {
                    SetActive(hud.pauseButton, activePanel == null || activePanel == ui.pausePanel);
                    SetActive(hud.skipButton, false);
                }
            }
        }

        static void ConfigureHud(HUD hud, string objective, int wave, int ammo, int kills)
        {
            hud.SetHealth(74, 100);
            hud.SetAmmo(ammo + " / 120");
            hud.SetWave(wave, 3);
            hud.SetTimer(161f);
            hud.SetKills(kills);
            hud.SetObjective(objective);
            hud.SetGrenades(3);
            hud.SetTorch(true);
            hud.SetSprint(false);
            hud.SetInteractPrompt(string.Empty, false);
            hud.SetReloading(false);
        }

        static void SpawnZombies(Vector3[] positions)
        {
            GameObject existing = GameObject.Find("SCREENSHOT_ZOMBIE_PREVIEW");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject[] prefabs =
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(LastStandAssetFactory.ZombiePrefabs + "/Zombie_Regular.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>(LastStandAssetFactory.ZombiePrefabs + "/Zombie_Fast.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>(LastStandAssetFactory.ZombiePrefabs + "/Zombie_Heavy.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>(LastStandAssetFactory.ZombiePrefabs + "/Zombie_Female.prefab")
            };

            GameObject previewRoot = new GameObject("SCREENSHOT_ZOMBIE_PREVIEW");
            for (int i = 0; i < positions.Length; i++)
            {
                GameObject prefab = prefabs[i % prefabs.Length];
                if (prefab == null) continue;
                GameObject zombie = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                if (zombie == null) continue;
                zombie.name = "PreviewZombie_" + (i + 1).ToString("00");
                zombie.transform.SetParent(previewRoot.transform, true);
                zombie.transform.position = positions[i];
                Vector3 look = new Vector3(0f, positions[i].y + 1.4f, -11f);
                zombie.transform.rotation = Quaternion.LookRotation(look - positions[i]);
            }
        }

        static void Render(Camera camera, string path, System.Action setup)
        {
            if (camera == null) return;
            setup?.Invoke();
            Canvas.ForceUpdateCanvases();

            RenderTexture target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            target.name = "LastStandScreenshot";
            target.Create();

            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            bool previousEnabled = camera.enabled;

            camera.enabled = true;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;

            Texture2D image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0f, 0f, Width, Height), 0, 0, false);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());

            RenderTexture.active = previousActive;
            camera.targetTexture = previousTarget;
            camera.enabled = previousEnabled;
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(target);
        }

        static void LookAt(Camera camera, Vector3 target)
        {
            Vector3 direction = target - camera.transform.position;
            if (direction.sqrMagnitude < 0.0001f) return;
            camera.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }

        static void SetActive(GameObject go, bool active)
        {
            if (go != null) go.SetActive(active);
        }

        static T Find<T>(string name) where T : Component
        {
            GameObject go = FindGameObject(name);
            return go != null ? go.GetComponent<T>() : null;
        }

        static GameObject FindGameObject(string name)
        {
            GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject found = FindRecursive(roots[i], name);
                if (found != null) return found;
            }
            return GameObject.Find(name);
        }

        static GameObject FindRecursive(GameObject root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.transform.childCount; i++)
            {
                GameObject found = FindRecursive(root.transform.GetChild(i).gameObject, name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
