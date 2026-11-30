using UnityEngine;
using UnityEngine.Rendering;

namespace LastStand
{
    /// <summary>
    /// Owns the playable jungle/mansion zone and swaps render settings while it is active.
    /// Gameplay systems remain in the main scene and are never duplicated.
    /// </summary>
    public class ApproachEnvironment : MonoBehaviour
    {
        public GameObject root;
        public Transform playerStart;
        public Transform exitPoint;
        public MansionDoor door;
        public AudioManager audioManager;
        public Camera targetCamera;
        public Volume volume;
        public VolumeProfile approachProfile;

        public Color fogColor = new Color(0.105f, 0.145f, 0.19f);
        public float fogDensity = 0.024f;
        public Color ambientLight = new Color(0.065f, 0.085f, 0.12f);
        public float ambientIntensity = 0.8f;
        public Color skyColor = new Color(0.025f, 0.035f, 0.075f);
        public float exitRadius = 2.2f;

        public bool IsActive { get; private set; }

        GameManager gameManager;
        PlayerController player;
        bool exiting;

        Color previousFogColor;
        float previousFogDensity;
        FogMode previousFogMode;
        bool previousFog;
        Color previousAmbient;
        float previousAmbientIntensity;
        AmbientMode previousAmbientMode;
        VolumeProfile previousProfile;
        Color previousSkyColor;
        bool capturedSky;

        public void Activate(GameManager manager, PlayerController controller)
        {
            gameManager = manager;
            player = controller;
            exiting = false;
            IsActive = true;

            if (root != null) root.SetActive(true);
            if (door != null) door.ResetDoor();

            if (controller != null)
            {
                CharacterController character = controller.GetComponent<CharacterController>();
                if (character != null) character.enabled = false;

                if (playerStart != null)
                {
                    controller.transform.position = playerStart.position;
                    controller.transform.rotation = playerStart.rotation;
                }

                if (character != null) character.enabled = true;
                controller.ResetLook();
            }

            SaveRenderSettings();
            ApplyApproachRenderSettings();

            if (volume != null && approachProfile != null)
            {
                previousProfile = volume.sharedProfile;
                volume.sharedProfile = approachProfile;
            }

            if (audioManager != null) audioManager.SetApproachAudio(true);
        }

        public void Deactivate()
        {
            if (!IsActive) return;
            IsActive = false;
            exiting = false;

            if (audioManager != null) audioManager.SetApproachAudio(false);
            if (door != null) door.ResetDoor();

            if (volume != null && previousProfile != null)
                volume.sharedProfile = previousProfile;

            RestoreRenderSettings();
            if (root != null) root.SetActive(false);
        }

        void Update()
        {
            if (!IsActive || exiting || gameManager == null || player == null || door == null || exitPoint == null)
                return;

            if (!door.IsOpen) return;
            if (Vector3.Distance(player.transform.position, exitPoint.position) > exitRadius) return;

            exiting = true;
            gameManager.EnterMansionFromApproach();
        }

        void SaveRenderSettings()
        {
            previousFog = RenderSettings.fog;
            previousFogMode = RenderSettings.fogMode;
            previousFogColor = RenderSettings.fogColor;
            previousFogDensity = RenderSettings.fogDensity;
            previousAmbient = RenderSettings.ambientLight;
            previousAmbientIntensity = RenderSettings.ambientIntensity;
            previousAmbientMode = RenderSettings.ambientMode;
            capturedSky = targetCamera != null;
            if (capturedSky) previousSkyColor = targetCamera.backgroundColor;
        }

        void ApplyApproachRenderSettings()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambientLight;
            RenderSettings.ambientIntensity = ambientIntensity;
            if (targetCamera != null) targetCamera.backgroundColor = skyColor;
        }

        void RestoreRenderSettings()
        {
            RenderSettings.fog = previousFog;
            RenderSettings.fogMode = previousFogMode;
            RenderSettings.fogColor = previousFogColor;
            RenderSettings.fogDensity = previousFogDensity;
            RenderSettings.ambientMode = previousAmbientMode;
            RenderSettings.ambientLight = previousAmbient;
            RenderSettings.ambientIntensity = previousAmbientIntensity;
            if (capturedSky && targetCamera != null) targetCamera.backgroundColor = previousSkyColor;
        }
    }
}
