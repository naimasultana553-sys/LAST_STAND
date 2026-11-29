using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace LastStand
{
    public class GameManager : MonoBehaviour
    {
        [Header("Core references")]
        public PlayerController Player;
        public WeaponController Weapon;
        public HUD Hud;
        public UIManager UI;
        public AudioManager Audio;
        public AssetSlots Slots;

        [Header("Cameras")]
        public Camera homeCamera;
        public Camera playerCamera;

        [Header("Level")]
        public Transform[] spawnPoints;
        public Pickup[] pickups;
        public GameObject bloodDecalPrefab;
        public GameObject bloodBurstPrefab;

        [Header("Waves")]
        public WaveDefinition[] waves;

        public GameState State { get; private set; } = GameState.Home;
        public int Kills => kills;
        public int WavesCleared => wavesCleared;
        public float Elapsed => elapsed;
        public RunStats Stats => new RunStats { kills = kills, wavesCleared = wavesCleared, elapsed = elapsed };

        int kills;
        int wavesCleared;
        float elapsed;
        int currentWaveIndex;
        int spawnedThisWave;
        float spawnTimer;
        float betweenWaveTimer;
        bool waveActive;
        bool transitioning;

        readonly List<Zombie> activeZombies = new List<Zombie>();
        readonly List<ZombieKind> spawnQueue = new List<ZombieKind>();

        static bool autoStartNextRun;

        void Start()
        {
            if (Player == null) Player = FindFirstObjectByType<PlayerController>();
            if (Weapon == null) Weapon = FindFirstObjectByType<WeaponController>();
            if (Hud == null) Hud = FindFirstObjectByType<HUD>();
            if (UI == null) UI = FindFirstObjectByType<UIManager>();
            if (Audio == null) Audio = FindFirstObjectByType<AudioManager>();
            if (Slots == null) Slots = FindFirstObjectByType<AssetSlots>();

            if (pickups != null)
                foreach (Pickup pickup in pickups)
                    if (pickup != null) pickup.Initialize(this);

            if (autoStartNextRun)
            {
                autoStartNextRun = false;
                BeginRun();
            }
            else
            {
                EnterHome();
            }
        }

        void Update()
        {
            if (State != GameState.Playing)
                return;

            elapsed += Time.deltaTime;
            if (Hud != null) Hud.SetTimer(elapsed);

            UpdateWaves();
        }

        void EnterHome()
        {
            State = GameState.Home;
            transitioning = false;
            Time.timeScale = 1f;
            if (Hud != null) Hud.SetVisible(false);
            if (UI != null) UI.ShowHome();
            SetGameplayCamera(false);
            if (Audio != null) Audio.SetHomeAudio(true);
            if (Player != null) Player.SetCursorLock(false);
        }

        public void StartGame()
        {
            if (transitioning || State != GameState.Home)
                return;

            transitioning = true;
            if (Audio != null) Audio.PlayStinger();
            if (UI != null)
                UI.Transition(BeginRun);
            else
                BeginRun();
        }

        void BeginRun()
        {
            transitioning = false;
            ClearZombies();
            ResetPickups();

            kills = 0;
            wavesCleared = 0;
            elapsed = 0f;
            currentWaveIndex = 0;
            spawnedThisWave = 0;
            betweenWaveTimer = 1.8f;
            waveActive = false;
            spawnQueue.Clear();

            if (Player != null)
            {
                Player.ResetRun();
                Player.gameObject.layer = 2; // Ignore Raycast: camera ray must never hit the player body.
            }
            if (Weapon != null) Weapon.ResetWeapon();
            if (Hud != null)
            {
                Hud.SetVisible(true);
                Hud.SetHealth(Player != null ? Player.Health : 100, Player != null ? Player.maxHealth : 100);
                Hud.SetKills(0);
                Hud.SetTimer(0f);
                Hud.SetWave(0, waves != null ? waves.Length : 3);
                Hud.SetObjective("HOLD THE WAREHOUSE");
            }
            if (UI != null) UI.ShowPlaying();
            SetGameplayCamera(true);
            if (Player != null) Player.SetCursorLock(true);
            if (Audio != null) Audio.SetHomeAudio(false);
            State = GameState.Playing;
        }

        void SetGameplayCamera(bool gameplay)
        {
            if (playerCamera != null)
            {
                playerCamera.gameObject.SetActive(gameplay);
                playerCamera.enabled = gameplay;
            }
            if (homeCamera != null)
            {
                homeCamera.gameObject.SetActive(!gameplay);
                homeCamera.enabled = !gameplay;
            }
        }

        void UpdateWaves()
        {
            if (waves == null || waves.Length == 0)
                return;

            if (!waveActive)
            {
                betweenWaveTimer -= Time.deltaTime;
                if (betweenWaveTimer > 0f || currentWaveIndex >= waves.Length)
                    return;
                BeginWave(currentWaveIndex);
                return;
            }

            WaveDefinition wave = waves[currentWaveIndex];
            if (spawnedThisWave < wave.TotalCount)
            {
                spawnTimer -= Time.deltaTime;
                if (spawnTimer <= 0f)
                {
                    SpawnNextZombie(wave);
                    spawnTimer = Mathf.Max(0.35f, wave.spawnInterval * Random.Range(0.78f, 1.22f));
                }
            }

            if (spawnedThisWave < wave.TotalCount || activeZombies.Count > 0)
                return;

            waveActive = false;
            wavesCleared = currentWaveIndex + 1;
            currentWaveIndex++;
            if (Hud != null)
            {
                Hud.SetKills(kills);
                Hud.SetObjective("WAVE CLEAR - HOLD YOUR POSITION");
            }

            if (currentWaveIndex >= waves.Length)
            {
                OnAllWavesCleared();
            }
            else
            {
                betweenWaveTimer = 4.5f;
            }
        }

        void BeginWave(int index)
        {
            WaveDefinition wave = waves[index];
            waveActive = true;
            spawnedThisWave = 0;
            spawnTimer = 0.65f;
            spawnQueue.Clear();

            for (int i = 0; i < wave.shamblers; i++) spawnQueue.Add(ZombieKind.Shambler);
            for (int i = 0; i < wave.runners; i++) spawnQueue.Add(ZombieKind.Runner);
            for (int i = 0; i < wave.brutes; i++) spawnQueue.Add(ZombieKind.Brute);
            for (int i = 0; i < wave.females; i++) spawnQueue.Add(ZombieKind.Female);

            for (int i = spawnQueue.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                ZombieKind temp = spawnQueue[i];
                spawnQueue[i] = spawnQueue[j];
                spawnQueue[j] = temp;
            }

            if (Hud != null)
            {
                Hud.SetWave(index + 1, waves.Length);
                Hud.SetObjective(index == waves.Length - 1 ? "FINAL WAVE - DO NOT FALL" : "SURVIVE THE WAVE");
            }
        }

        void SpawnNextZombie(WaveDefinition wave)
        {
            if (spawnQueue.Count == 0 || Slots == null)
                return;

            ZombieKind kind = spawnQueue[0];
            spawnQueue.RemoveAt(0);
            GameObject prefab = Slots.GetZombiePrefab(kind);
            if (prefab == null)
            {
                Debug.LogError("Last Stand: missing zombie prefab slot for " + kind);
                spawnedThisWave++;
                return;
            }

            Transform spawn = ChooseSpawnPoint();
            Vector3 position = spawn != null ? spawn.position : Vector3.zero + Vector3.up * 0.2f;
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 4f, NavMesh.AllAreas))
                position = hit.position;

            GameObject instance = Instantiate(prefab, position, Quaternion.identity);
            instance.name = "Infected_" + kind + "_" + (spawnedThisWave + 1).ToString("00");
            Zombie zombie = instance.GetComponent<Zombie>();
            if (zombie == null)
                zombie = instance.AddComponent<Zombie>();
            zombie.bloodDecalPrefab = bloodDecalPrefab;
            zombie.bloodBurstPrefab = bloodBurstPrefab;
            zombie.Configure(kind, wave.speedMultiplier, wave.healthMultiplier, this);

            if (Player != null)
            {
                Vector3 direction = Player.transform.position - instance.transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.01f)
                    instance.transform.rotation = Quaternion.LookRotation(direction.normalized);
            }

            activeZombies.Add(zombie);
            spawnedThisWave++;
        }

        Transform ChooseSpawnPoint()
        {
            if (spawnPoints == null || spawnPoints.Length == 0)
                return null;

            List<Transform> valid = new List<Transform>();
            foreach (Transform point in spawnPoints)
            {
                if (point == null || Player == null)
                    continue;
                float distance = Vector3.Distance(point.position, Player.transform.position);
                if (distance > 8f)
                    valid.Add(point);
            }
            if (valid.Count == 0)
                return spawnPoints[Random.Range(0, spawnPoints.Length)];
            return valid[Random.Range(0, valid.Count)];
        }

        public void OnZombieKilled(Zombie zombie)
        {
            if (zombie == null)
                return;
            activeZombies.Remove(zombie);
            kills++;
            if (Hud != null) Hud.SetKills(kills);
        }

        public void OnPlayerDied()
        {
            if (State != GameState.Playing)
                return;
            State = GameState.Defeat;
            if (Weapon != null) Weapon.CancelReload();
            if (Hud != null) Hud.SetVisible(false);
            if (Player != null) Player.SetCursorLock(false);
            SetGameplayCamera(false);
            if (UI != null) UI.ShowDefeat(Stats);
            if (Audio != null) Audio.SetHomeAudio(true);
        }

        void OnAllWavesCleared()
        {
            if (State != GameState.Playing)
                return;
            State = GameState.Victory;
            if (Weapon != null) Weapon.CancelReload();
            if (Hud != null) Hud.SetVisible(false);
            if (Player != null) Player.SetCursorLock(false);
            SetGameplayCamera(false);
            if (UI != null) UI.ShowVictory(Stats);
            if (Audio != null) Audio.SetHomeAudio(true);
        }

        public void PauseGame()
        {
            if (State != GameState.Playing)
                return;
            State = GameState.Paused;
            Time.timeScale = 0f;
            if (Player != null) Player.SetCursorLock(false);
            if (UI != null) UI.ShowPause(true);
        }

        public void ResumeGame()
        {
            if (State != GameState.Paused)
                return;
            Time.timeScale = 1f;
            State = GameState.Playing;
            if (Player != null) Player.SetCursorLock(true);
            if (UI != null) UI.ShowPause(false);
        }

        public void ReturnHome()
        {
            Time.timeScale = 1f;
            ClearZombies();
            ResetPickups();
            EnterHome();
        }

        public void RestartRun()
        {
            Time.timeScale = 1f;
            autoStartNextRun = true;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0)
                SceneManager.LoadScene(scene.buildIndex);
            else
                SceneManager.LoadScene(scene.name);
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void ClearZombies()
        {
            foreach (Zombie zombie in activeZombies)
                if (zombie != null) Destroy(zombie.gameObject);
            activeZombies.Clear();
        }

        void ResetPickups()
        {
            if (pickups == null)
                return;
            foreach (Pickup pickup in pickups)
                if (pickup != null) pickup.ForceRespawn();
        }

        // --- Automation hooks used for verification ---------------------------------
        public void DebugDamagePlayer(int amount)
        {
            if (Player != null) Player.TakeDamage(amount, Player.transform.position - Player.transform.forward);
        }

        public void DebugKillAllZombies()
        {
            Zombie[] copy = activeZombies.ToArray();
            foreach (Zombie zombie in copy)
                if (zombie != null) zombie.TakeDamage(99999, zombie.transform.position, false);
        }

        public void DebugForceWin()
        {
            if (State != GameState.Playing) return;
            wavesCleared = waves != null ? waves.Length : 3;
            OnAllWavesCleared();
        }

        public void DebugForceLose()
        {
            if (State != GameState.Playing) return;
            OnPlayerDied();
        }

        public string DebugSnapshot()
        {
            return "state=" + State + " kills=" + kills + " waves=" + wavesCleared +
                   " alive=" + activeZombies.Count + " hp=" + (Player != null ? Player.Health : -1) +
                   " ammo=" + (Weapon != null ? Weapon.AmmoText : "n/a") + " time=" + elapsed.ToString("0.0");
        }
    }
}
