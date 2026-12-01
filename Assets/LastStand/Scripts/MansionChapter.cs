using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastStand
{
    public enum ChapterStage
    {
        FoyerClear,
        CellarKey,
        CellarDoor,
        Fuse,
        UpperFloor,
        CarKey,
        GarageDoor,
        Garage,
        Escaped
    }

    /// <summary>
    /// Optional post-SURVIVOR chapter. The warehouse loop stays untouched: this controller
    /// only runs after the player chooses CONTINUE. Ten infected in the foyer drop a rusty
    /// cellar key, the fuse restores the stairwell, and a car key opens the garage. Every
    /// threshold is walked through; no door teleports the player.
    /// </summary>
    public class MansionChapter : MonoBehaviour
    {
        public GameManager gameManager;
        public PlayerController player;
        public HUD hud;
        public AudioManager audioManager;

        [Header("Chapter world")]
        public GameObject root;
        public Transform foyerStart;
        public Transform cellarArrival;
        public Transform upperArrival;
        public Transform garageArrival;

        [Header("Infected")]
        public Transform[] foyerSpawns;
        public Transform[] followerSpawns;
        public Transform[] cellarSpawns;
        public Transform[] upperSpawns;
        public Transform[] garageSpawns;

        [Header("Interactions")]
        public ChapterInteractable[] interactables;
        public Pickup[] chapterPickups;
        public Light[] poweredLights;

        [Header("Pacing")]
        public int foyerKillsRequired = 10;
        public float spawnDelay = 2.4f;

        ChapterStage stage;
        int foyerKills;
        bool hasCellarKey;
        bool hasFuse;
        bool hasCarKey;
        bool cellarAmbushSpawned;
        bool upperGuardsSpawned;
        bool active;
        ChapterInteractable prompted;

        public bool IsActive => active && root != null && root.activeSelf;
        public ChapterStage Stage => stage;

        void Awake()
        {
            if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (hud == null) hud = FindFirstObjectByType<HUD>();
            if (audioManager == null) audioManager = FindFirstObjectByType<AudioManager>();
        }

        public void Begin(GameManager manager)
        {
            gameManager = manager;
            if (player == null) player = manager.Player;
            if (hud == null) hud = manager.Hud;
            if (audioManager == null) audioManager = manager.Audio;

            StopAllCoroutines();
            stage = ChapterStage.FoyerClear;
            foyerKills = 0;
            hasCellarKey = false;
            hasFuse = false;
            hasCarKey = false;
            cellarAmbushSpawned = false;
            upperGuardsSpawned = false;
            prompted = null;

            // The chapter shell stays active so its baked NavMesh remains available.
            if (root != null) root.SetActive(true);

            if (interactables != null)
            {
                foreach (ChapterInteractable item in interactables)
                {
                    if (item == null) continue;
                    item.Reset();
                    item.SetVisible(false);
                }
            }

            if (poweredLights != null)
                foreach (Light light in poweredLights)
                    if (light != null) light.enabled = false;

            if (chapterPickups != null)
                foreach (Pickup pickup in chapterPickups)
                    if (pickup != null)
                    {
                        pickup.Initialize(gameManager);
                        pickup.ForceRespawn();
                    }

            if (foyerStart != null && player != null)
                player.TeleportTo(foyerStart.position, foyerStart.rotation);

            if (hud != null)
            {
                hud.SetVisible(true);
                hud.SetApproachMode(false);
                hud.SetWaveLabel("MANSION SEARCH");
                hud.SetKills(0);
                hud.SetTimer(0f);
                hud.SetObjective("CLEAR THE FOYER  0 / " + foyerKillsRequired);
                hud.SetInteractPrompt(string.Empty, false);
            }
            if (audioManager != null)
            {
                audioManager.SetHomeAudio(false);
                audioManager.SetApproachAudio(false);
            }

            active = true;
            SpawnFoyerInfected();
        }

        public void End()
        {
            StopAllCoroutines();
            active = false;
            prompted = null;
            if (hud != null) hud.SetInteractPrompt(string.Empty, false);
        }

        void Update()
        {
            if (!IsActive || gameManager == null || gameManager.State != GameState.Chapter || player == null)
                return;

            UpdateInteractions();
            UpdateThresholds();
        }

        void UpdateInteractions()
        {
            ChapterInteractable nearest = null;
            float best = float.MaxValue;
            if (interactables != null)
            {
                foreach (ChapterInteractable item in interactables)
                {
                    if (item == null || !CanInteract(item))
                        continue;
                    float distance = Vector3.Distance(player.transform.position, item.transform.position);
                    if (distance <= item.interactRadius && distance < best)
                    {
                        best = distance;
                        nearest = item;
                    }
                }
            }

            if (nearest != prompted)
            {
                prompted = nearest;
                if (hud != null)
                    hud.SetInteractPrompt(prompted != null ? Prompt(prompted) : string.Empty, false);
            }

            if (prompted == null)
                return;

            bool interact = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
            if (!interact && VirtualInput.Enabled) interact = VirtualInput.ConsumeInteract();
            if (interact) Interact(prompted);
        }

        void UpdateThresholds()
        {
            if (stage == ChapterStage.Fuse && !cellarAmbushSpawned && cellarArrival != null &&
                Vector3.Distance(player.transform.position, cellarArrival.position) < 3.2f)
            {
                cellarAmbushSpawned = true;
                SpawnAt(cellarSpawns, ZombieKind.Shambler, 2);
                if (hud != null) hud.SetObjective("FIND THE HOUSE FUSE");
            }

            if (stage == ChapterStage.UpperFloor && !upperGuardsSpawned && upperArrival != null &&
                Vector3.Distance(player.transform.position, upperArrival.position) < 3.4f)
            {
                upperGuardsSpawned = true;
                SpawnAt(upperSpawns, ZombieKind.Runner, 2);
                if (hud != null) hud.SetObjective("FIND THE CAR KEY UPSTAIRS");
            }

            if (stage == ChapterStage.Garage && garageArrival != null &&
                Vector3.Distance(player.transform.position, garageArrival.position) < 3.2f &&
                gameManager.State == GameState.Chapter)
            {
                gameManager.OnEscaped();
            }
        }

        bool CanInteract(ChapterInteractable item)
        {
            switch (item.kind)
            {
                case ChapterInteraction.CellarKey:
                    return stage == ChapterStage.CellarKey && !hasCellarKey;
                case ChapterInteraction.CellarDoor:
                    return stage == ChapterStage.CellarDoor && hasCellarKey && !item.IsOpen;
                case ChapterInteraction.Fuse:
                    return stage == ChapterStage.Fuse && !hasFuse;
                case ChapterInteraction.CarKey:
                    return stage == ChapterStage.CarKey && !hasCarKey;
                case ChapterInteraction.GarageDoor:
                    return stage == ChapterStage.GarageDoor && hasCarKey && !item.IsOpen;
                case ChapterInteraction.Car:
                    return stage == ChapterStage.Garage;
                default:
                    return false;
            }
        }

        string Prompt(ChapterInteractable item)
        {
            switch (item.kind)
            {
                case ChapterInteraction.CellarKey: return "E  TAKE RUSTY CELLAR KEY";
                case ChapterInteraction.CellarDoor: return "E  UNLOCK CELLAR DOOR";
                case ChapterInteraction.Fuse: return "E  TAKE HOUSE FUSE";
                case ChapterInteraction.CarKey: return "E  TAKE CAR KEY";
                case ChapterInteraction.GarageDoor: return "E  UNLOCK GARAGE DOOR";
                case ChapterInteraction.Car: return "E  START THE CAR";
                default: return "E  INTERACT";
            }
        }

        void Interact(ChapterInteractable item)
        {
            if (item == null)
                return;

            switch (item.kind)
            {
                case ChapterInteraction.CellarKey:
                    hasCellarKey = true;
                    item.SetVisible(false);
                    stage = ChapterStage.CellarDoor;
                    NotifyPickup("RUSTY CELLAR KEY");
                    if (hud != null) hud.SetObjective("UNLOCK THE CELLAR DOOR");
                    break;

                case ChapterInteraction.CellarDoor:
                    if (audioManager != null) audioManager.PlayDoorCreak();
                    item.BeginOpen(this);
                    StartCoroutine(AfterDoorOpen(item, ChapterStage.Fuse, "DESCEND INTO THE CELLAR"));
                    ClearPrompt(item);
                    break;

                case ChapterInteraction.Fuse:
                    hasFuse = true;
                    item.SetVisible(false);
                    stage = ChapterStage.UpperFloor;
                    NotifyPickup("HOUSE FUSE");
                    if (poweredLights != null)
                        foreach (Light light in poweredLights)
                            if (light != null) light.enabled = true;
                    if (hud != null) hud.SetObjective("CLIMB THE STAIRS TO THE UPPER FLOOR");
                    SpawnAt(cellarSpawns, ZombieKind.Brute, 1);
                    break;

                case ChapterInteraction.CarKey:
                    hasCarKey = true;
                    item.SetVisible(false);
                    stage = ChapterStage.GarageDoor;
                    NotifyPickup("CAR KEY");
                    if (hud != null) hud.SetObjective("UNLOCK THE GARAGE DOOR");
                    SpawnAt(upperSpawns, ZombieKind.Female, 2);
                    break;

                case ChapterInteraction.GarageDoor:
                    if (audioManager != null) audioManager.PlayDoorCreak();
                    item.BeginOpen(this);
                    StartCoroutine(AfterDoorOpen(item, ChapterStage.Garage, "REACH THE CAR AND ESCAPE"));
                    ClearPrompt(item);
                    break;

                case ChapterInteraction.Car:
                    stage = ChapterStage.Escaped;
                    if (gameManager != null) gameManager.OnEscaped();
                    break;
            }
        }

        void ClearPrompt(ChapterInteractable item)
        {
            if (prompted == item) prompted = null;
            if (hud != null) hud.SetInteractPrompt(string.Empty, false);
        }

        IEnumerator AfterDoorOpen(ChapterInteractable door, ChapterStage nextStage, string objective)
        {
            while (!door.IsOpen)
                yield return null;

            yield return new WaitForSeconds(spawnDelay);

            if (door.kind == ChapterInteraction.CellarDoor)
            {
                stage = nextStage;
                if (hud != null) hud.SetObjective(objective);
                ShowItem(ChapterInteraction.Fuse, true);
                SpawnFollowers();
            }
            else if (door.kind == ChapterInteraction.GarageDoor)
            {
                stage = nextStage;
                if (hud != null) hud.SetObjective(objective);
                SpawnAt(garageSpawns, ZombieKind.Runner, 2);
            }
        }

        void SpawnFoyerInfected()
        {
            ZombieKind[] kinds =
            {
                ZombieKind.Shambler, ZombieKind.Shambler, ZombieKind.Runner,
                ZombieKind.Shambler, ZombieKind.Female, ZombieKind.Shambler,
                ZombieKind.Runner, ZombieKind.Shambler, ZombieKind.Female,
                ZombieKind.Brute
            };
            for (int i = 0; i < foyerKillsRequired; i++)
                SpawnOne(foyerSpawns, kinds[i % kinds.Length], 1.05f, 1f);
        }

        void SpawnFollowers()
        {
            SpawnOne(followerSpawns, ZombieKind.Runner, 1.12f, 0.95f);
            SpawnOne(followerSpawns, ZombieKind.Shambler, 1.05f, 1f);
            if (hud != null) hud.ShowPickup("TWO INFECTED FOLLOWED YOU");
        }

        void SpawnAt(Transform[] points, ZombieKind kind, int count)
        {
            for (int i = 0; i < count; i++)
                SpawnOne(points, kind, 1.08f, 1.05f);
        }

        void SpawnOne(Transform[] points, ZombieKind kind, float speed, float health)
        {
            if (gameManager == null || points == null || points.Length == 0)
                return;
            Transform point = points[Random.Range(0, points.Length)];
            if (point == null) return;
            gameManager.SpawnZombieAt(kind, point.position, speed, health);
        }

        void NotifyPickup(string label)
        {
            if (audioManager != null) audioManager.PlayPickup();
            if (hud != null) hud.ShowPickup(label + " ACQUIRED");
        }

        void ShowItem(ChapterInteraction kind, bool visible)
        {
            if (interactables == null) return;
            foreach (ChapterInteractable item in interactables)
                if (item != null && item.kind == kind) item.SetVisible(visible);
        }

        public void OnZombieKilled(Zombie zombie)
        {
            if (!IsActive || stage != ChapterStage.FoyerClear)
                return;

            foyerKills++;
            if (hud != null)
            {
                hud.SetKills(foyerKills);
                hud.SetObjective(foyerKills >= foyerKillsRequired
                    ? "TAKE THE RUSTY CELLAR KEY"
                    : "CLEAR THE FOYER  " + foyerKills + " / " + foyerKillsRequired);
            }

            if (foyerKills < foyerKillsRequired)
                return;

            stage = ChapterStage.CellarKey;
            ShowItem(ChapterInteraction.CellarKey, true);
            if (audioManager != null) audioManager.PlayStinger();
            if (hud != null) hud.ShowPickup("A RUSTY KEY GLINTS BY THE CABINET");
        }

        // --- Automation hooks -------------------------------------------------------

        public string DebugStage() => stage.ToString();

        public void DebugAdvance()
        {
            switch (stage)
            {
                case ChapterStage.FoyerClear:
                    foyerKills = foyerKillsRequired - 1;
                    if (hud != null) hud.SetKills(foyerKills);
                    OnZombieKilled(null);
                    break;
                case ChapterStage.CellarKey:
                    Interact(Find(ChapterInteraction.CellarKey));
                    break;
                case ChapterStage.CellarDoor:
                {
                    ChapterInteractable door = Find(ChapterInteraction.CellarDoor);
                    if (door != null) door.ForceOpen();
                    stage = ChapterStage.Fuse;
                    ShowItem(ChapterInteraction.Fuse, true);
                    SpawnFollowers();
                    if (hud != null) hud.SetObjective("DESCEND INTO THE CELLAR");
                    break;
                }
                case ChapterStage.Fuse:
                    Interact(Find(ChapterInteraction.Fuse));
                    break;
                case ChapterStage.UpperFloor:
                    stage = ChapterStage.CarKey;
                    ShowItem(ChapterInteraction.CarKey, true);
                    if (hud != null) hud.SetObjective("FIND THE CAR KEY UPSTAIRS");
                    break;
                case ChapterStage.CarKey:
                    Interact(Find(ChapterInteraction.CarKey));
                    break;
                case ChapterStage.GarageDoor:
                {
                    ChapterInteractable door = Find(ChapterInteraction.GarageDoor);
                    if (door != null) door.ForceOpen();
                    stage = ChapterStage.Garage;
                    SpawnAt(garageSpawns, ZombieKind.Runner, 2);
                    if (hud != null) hud.SetObjective("REACH THE CAR AND ESCAPE");
                    break;
                }
                case ChapterStage.Garage:
                    if (gameManager != null) gameManager.OnEscaped();
                    break;
            }
        }

        ChapterInteractable Find(ChapterInteraction kind)
        {
            if (interactables == null) return null;
            foreach (ChapterInteractable item in interactables)
                if (item != null && item.kind == kind) return item;
            return null;
        }
    }
}
