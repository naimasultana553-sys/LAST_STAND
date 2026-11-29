using UnityEngine;

namespace LastStand
{
    /// <summary>
    /// Procedural/slot-driven audio bed. Heartbeat and growls sell the home screen;
    /// combat one-shots stay dry and close to the camera.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Header("Sources")]
        public AudioSource ambientSource;
        public AudioSource homeSource;
        public AudioSource sfxSource;
        public AudioSource uiSource;

        [Header("Clips (filled from AssetSlots)")]
        public AudioClip heartbeat;
        public AudioClip growl;
        public AudioClip stinger;
        public AudioClip ambientDrone;
        public AudioClip gunshot;
        public AudioClip reload;
        public AudioClip fleshHit;
        public AudioClip footstep;
        public AudioClip zombieAttack;
        public AudioClip pickup;
        public AudioClip uiClick;

        [Range(0f, 1f)] public float masterVolume = 0.85f;
        [Range(0f, 1f)] public float ambienceVolume = 0.42f;

        bool homeAudioActive;
        float heartbeatTimer;
        float growlTimer;
        float nextGrowl = 5f;

        void Reset()
        {
            if (ambientSource == null) ambientSource = gameObject.AddComponent<AudioSource>();
            if (homeSource == null) homeSource = gameObject.AddComponent<AudioSource>();
            if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
            if (uiSource == null) uiSource = gameObject.AddComponent<AudioSource>();
        }

        void Start()
        {
            ConfigureSources();
            ApplyVolume();
            SetHomeAudio(true);
        }

        void ConfigureSources()
        {
            if (ambientSource != null)
            {
                ambientSource.loop = true;
                ambientSource.playOnAwake = false;
                ambientSource.spatialBlend = 0f;
                ambientSource.clip = ambientDrone;
            }

            if (homeSource != null)
            {
                homeSource.loop = false;
                homeSource.playOnAwake = false;
                homeSource.spatialBlend = 0f;
            }

            if (sfxSource != null)
            {
                sfxSource.loop = false;
                sfxSource.playOnAwake = false;
                sfxSource.spatialBlend = 0f;
            }

            if (uiSource != null)
            {
                uiSource.loop = false;
                uiSource.playOnAwake = false;
                uiSource.spatialBlend = 0f;
            }

            if (ambientSource != null && ambientDrone != null && !ambientSource.isPlaying)
                ambientSource.Play();
        }

        void Update()
        {
            if (!homeAudioActive)
                return;

            heartbeatTimer -= Time.unscaledDeltaTime;
            if (heartbeatTimer <= 0f)
            {
                heartbeatTimer = 1.15f;
                Play(homeSource, heartbeat, 0.55f);
            }

            growlTimer -= Time.unscaledDeltaTime;
            if (growlTimer <= 0f)
            {
                growlTimer = nextGrowl;
                nextGrowl = Random.Range(5.5f, 10.5f);
                Play(homeSource, growl, 0.38f);
            }
        }

        public void SetHomeAudio(bool active)
        {
            homeAudioActive = active;
            heartbeatTimer = active ? 0.25f : 0f;
            growlTimer = active ? 2.5f : 0f;
            if (ambientSource != null)
                ambientSource.volume = ambienceVolume * masterVolume * (active ? 1f : 0.55f);
        }

        public void SetVolume(float value)
        {
            masterVolume = Mathf.Clamp01(value);
            ApplyVolume();
        }

        void ApplyVolume()
        {
            if (ambientSource != null)
                ambientSource.volume = ambienceVolume * masterVolume * (homeAudioActive ? 1f : 0.55f);
            if (sfxSource != null) sfxSource.volume = masterVolume;
            if (uiSource != null) uiSource.volume = masterVolume * 0.8f;
        }

        public void PlayStinger()
        {
            Play(uiSource, stinger, 0.9f);
            SetHomeAudio(false);
        }

        public void PlayShot() { Play(sfxSource, gunshot, 0.8f); }
        public void PlayReload() { Play(sfxSource, reload, 0.6f); }
        public void PlayFleshHit() { Play(sfxSource, fleshHit, 0.5f); }
        public void PlayFootstep() { Play(sfxSource, footstep, 0.22f); }
        public void PlayZombieAttack() { Play(sfxSource, zombieAttack, 0.7f); }
        public void PlayPickup() { Play(sfxSource, pickup, 0.55f); }
        public void PlayUiClick() { Play(uiSource, uiClick, 0.5f); }

        static void Play(AudioSource source, AudioClip clip, float volume)
        {
            if (source == null || clip == null)
                return;
            source.PlayOneShot(clip, Mathf.Clamp01(volume));
        }
    }
}
