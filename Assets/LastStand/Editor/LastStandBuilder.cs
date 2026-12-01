using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LastStand.Editor
{
    /// <summary>
    /// Builds the complete playable LAST STAND scene from code. Re-running this command
    /// regenerates the scene and all generated assets; user assets in AssetSlots survive.
    /// </summary>
    public static class LastStandBuilder
    {
        public const string ScenePath = LastStandAssetFactory.Scenes + "/LastStand.unity";

        [MenuItem("Last Stand/Build Playable Scene")]
        public static void Build()
        {
            LastStandAssetFactory.CreateAll();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Volume globalVolume = ConfigureWorld();

            PlayerSettings.fullScreenMode = FullScreenMode.ExclusiveFullScreen;
            PlayerSettings.defaultIsNativeResolution = true;

            GameObject environment = CreateEnvironment();
            GameObject systems = new GameObject("SYSTEMS");
            GameObject homeSilhouette = CreateHomeSilhouette(environment.transform);

            Transform[] spawnPoints = CreateSpawnPoints(environment.transform);

            Camera homeCamera = CreateHomeCamera(systems.transform, homeSilhouette.transform);
            Transform audioListenerAnchor = new GameObject("PersistentAudioListener").transform;
            audioListenerAnchor.SetParent(systems.transform, false);
            audioListenerAnchor.gameObject.AddComponent<AudioListener>();

            AudioManager audioManager = CreateAudioManager(systems.transform);
            AssetSlots slots = CreateAssetSlots(systems.transform);
            ApproachEnvironment approach = CreateApproach(systems.transform, audioManager, globalVolume);

            GameObject player;
            Camera playerCamera;
            PlayerController playerController;
            WeaponController weaponController;
            CreatePlayer(systems.transform, out player, out playerCamera, out playerController, out weaponController);

            Pickup[] pickups = CreatePickups(systems.transform);
            MansionChapter chapter = CreateChapter(systems.transform, audioManager);

            GameManager gameManager = new GameObject("GameManager").AddComponent<GameManager>();
            gameManager.transform.SetParent(systems.transform, false);
            gameManager.homeCamera = homeCamera;
            gameManager.playerCamera = playerCamera;
            gameManager.Player = playerController;
            gameManager.Weapon = weaponController;
            gameManager.Audio = audioManager;
            gameManager.Slots = slots;
            gameManager.warehouseEnvironment = environment;
            gameManager.approach = approach;
            gameManager.chapter = chapter;
            gameManager.spawnPoints = spawnPoints;
            gameManager.pickups = pickups;
            gameManager.bloodDecalPrefab = LastStandAssetFactory.BloodDecal;
            gameManager.bloodBurstPrefab = LastStandAssetFactory.BloodBurst;
            gameManager.waves = CreateWaves();

            playerController.gameManager = gameManager;
            playerController.audioManager = audioManager;
            weaponController.gameManager = gameManager;
            weaponController.audioManager = audioManager;
            weaponController.player = playerController;
            approach.targetCamera = playerCamera;
            approach.door.gameManager = gameManager;
            approach.door.player = playerController;
            approach.door.audioManager = audioManager;

            UIManager uiManager;
            HUD hud;
            CreateUI(gameManager, playerController, weaponController, audioManager, out uiManager, out hud);

            gameManager.UI = uiManager;
            gameManager.Hud = hud;
            playerController.hud = hud;
            playerController.weapon = weaponController;
            weaponController.hud = hud;
            approach.door.hud = hud;
            chapter.gameManager = gameManager;
            chapter.player = playerController;
            chapter.hud = hud;
            chapter.audioManager = audioManager;

            BakeNavigation(environment);
            BakeNavigation(chapter.root);
            EnableChapterDoorCollision(chapter);
            WriteReadme();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            Debug.Log("LAST STAND scene built at " + ScenePath);
        }

        static Volume ConfigureWorld()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.095f, 0.105f, 0.102f);
            RenderSettings.fogDensity = 0.022f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.14f, 0.15f, 0.145f);
            RenderSettings.skybox = null;
            RenderSettings.reflectionIntensity = 0.32f;

            GameObject volumeGo = new GameObject("GlobalVolume");
            Volume volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = LastStandAssetFactory.VolumeProfile;
            return volume;
        }

        static GameObject CreateEnvironment()
        {
            GameObject root = new GameObject("WAREHOUSE");

            CreateBox(root.transform, "Floor", new Vector3(0f, -0.25f, 0f), new Vector3(34f, 0.5f, 34f), LastStandAssetFactory.Concrete, true);
            CreateBox(root.transform, "Ceiling", new Vector3(0f, 6.35f, 0f), new Vector3(34f, 0.3f, 34f), LastStandAssetFactory.ConcreteDark, true);

            // Perimeter walls, with a broken loading-bay opening at the far end.
            CreateBox(root.transform, "Wall_North_L", new Vector3(-10.5f, 3f, 16.75f), new Vector3(13f, 6f, 0.5f), LastStandAssetFactory.Concrete, true);
            CreateBox(root.transform, "Wall_North_R", new Vector3(10.5f, 3f, 16.75f), new Vector3(13f, 6f, 0.5f), LastStandAssetFactory.Concrete, true);
            CreateBox(root.transform, "Wall_North_Top", new Vector3(0f, 5.4f, 16.75f), new Vector3(8f, 1.2f, 0.5f), LastStandAssetFactory.Concrete, true);
            CreateBox(root.transform, "Wall_South", new Vector3(0f, 3f, -16.75f), new Vector3(34f, 6f, 0.5f), LastStandAssetFactory.Concrete, true);
            CreateBox(root.transform, "Wall_West", new Vector3(-16.75f, 3f, 0f), new Vector3(0.5f, 6f, 34f), LastStandAssetFactory.Concrete, true);
            CreateBox(root.transform, "Wall_East", new Vector3(16.75f, 3f, 0f), new Vector3(0.5f, 6f, 34f), LastStandAssetFactory.Concrete, true);

            for (int i = -2; i <= 2; i++)
            {
                CreateBox(root.transform, "Pillar_" + i, new Vector3(i * 6.2f, 3f, 5.5f), new Vector3(0.65f, 6f, 0.65f), LastStandAssetFactory.ConcreteDark, true);
                CreateBox(root.transform, "WindowPane_" + i, new Vector3(i * 6.2f, 3.5f, 16.45f), new Vector3(1.6f, 2.3f, 0.06f), LastStandAssetFactory.Glass, false);
            }

            CreateRack(root.transform, new Vector3(-10f, 0f, 4f), 0f);
            CreateRack(root.transform, new Vector3(-10f, 0f, -5f), 0f);
            CreateRack(root.transform, new Vector3(10f, 0f, 4f), 90f);
            CreateRack(root.transform, new Vector3(10f, 0f, -6f), 90f);

            CreateWreck(root.transform, new Vector3(-7.5f, 0f, 11f), 18f, false);
            CreateWreck(root.transform, new Vector3(8f, 0f, -10f), -34f, true);

            CreateDamagedFurniture(root.transform, new Vector3(-3f, 0f, 2f));
            CreateDamagedFurniture(root.transform, new Vector3(4.5f, 0f, 8f));

            ScatterRubbish(root.transform);
            AddBloodStains(root.transform);
            AddCeilingPipes(root.transform);
            AddLighting(root.transform);
            AddDust(root.transform);
            AddMoonlight(root.transform);

            return root;
        }

        // ------------------------------------------------------------- mansion approach

        static ApproachEnvironment CreateApproach(Transform parent, AudioManager audio, Volume volume)
        {
            GameObject controllerGo = new GameObject("ApproachEnvironment");
            controllerGo.transform.SetParent(parent, false);
            ApproachEnvironment approach = controllerGo.AddComponent<ApproachEnvironment>();
            approach.audioManager = audio;
            approach.volume = volume;
            approach.approachProfile = LastStandAssetFactory.ApproachVolumeProfile;
            approach.fogDensity = 0.017f;
            approach.ambientIntensity = 1.05f;

            GameObject root = new GameObject("JUNGLE_APPROACH");
            root.transform.SetParent(parent, false);
            approach.root = root;

            CreateBox(root.transform, "ForestFloor", new Vector3(0f, -0.22f, 0f), new Vector3(180f, 0.44f, 190f), LastStandAssetFactory.Ground, true);
            CreateBox(root.transform, "MudRoad", new Vector3(0f, -0.01f, -7f), new Vector3(8f, 0.08f, 112f), LastStandAssetFactory.Mud, true);
            CreatePuddlesAndStones(root.transform);
            CreateForest(root.transform);
            CreateApproachGate(root.transform);
            CreateBanner(root.transform);
            CreateSky(root.transform);

            Transform exitPoint;
            Transform playerStart;
            approach.door = CreateMansion(root.transform, out exitPoint, out playerStart);
            approach.exitPoint = exitPoint;
            approach.playerStart = playerStart;

            CreateFogBank(root.transform, "MistBetweenGateAndHouse", new Vector3(0f, 1.1f, 6f), new Vector3(34f, 2.6f, 54f), 20);
            CreateFogBank(root.transform, "LowFogAtHouseBase", new Vector3(0f, 0.9f, 25f), new Vector3(34f, 1.5f, 13f), 26);

            GameObject moonlight = new GameObject("ApproachMoonlight");
            moonlight.transform.SetParent(root.transform, false);
            moonlight.transform.rotation = Quaternion.Euler(42f, -28f, 0f);
            Light cold = moonlight.AddComponent<Light>();
            cold.type = LightType.Directional;
            cold.color = new Color(0.48f, 0.62f, 0.82f);
            cold.intensity = 0.85f;
            cold.shadows = LightShadows.Soft;
            cold.shadowStrength = 0.8f;
            cold.shadowBias = 0.035f;

            root.SetActive(false);
            return approach;
        }

        static void CreatePuddlesAndStones(Transform parent)
        {
            System.Random random = new System.Random(771);
            for (int i = 0; i < 18; i++)
            {
                float x = (float)(random.NextDouble() * 6.4 - 3.2);
                float z = -50f + (float)random.NextDouble() * 74f;
                GameObject puddle = CreatePrimitive(parent, "Puddle_" + i.ToString("00"), PrimitiveType.Sphere,
                    new Vector3(x, 0.045f, z), new Vector3(0.8f + (float)random.NextDouble() * 1.1f, 0.025f, 0.45f + (float)random.NextDouble() * 0.7f),
                    LastStandAssetFactory.Puddle, false);
                puddle.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
            }

            for (int i = 0; i < 42; i++)
            {
                float x = (float)(random.NextDouble() * 7.2 - 3.6);
                float z = -52f + (float)random.NextDouble() * 78f;
                GameObject stone = CreateMeshObject(parent, "PathStone_" + i.ToString("00"), LastStandAssetFactory.Rock,
                    new Vector3(x, 0.045f, z),
                    new Vector3(0.2f + (float)random.NextDouble() * 0.3f, 0.12f + (float)random.NextDouble() * 0.12f, 0.24f + (float)random.NextDouble() * 0.32f),
                    i % 3 == 0 ? LastStandAssetFactory.StoneTrim : LastStandAssetFactory.Stone, false);
                stone.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
            }

            // Two muddy wheel ruts make the road read as a repeated vehicle track.
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject rut = CreateBox(parent, "MudRut_" + side, new Vector3(side * 1.75f, 0.035f, -8f),
                    new Vector3(0.85f, 0.04f, 96f), LastStandAssetFactory.Mud, false);
                rut.transform.rotation = Quaternion.Euler(0f, side * 1.4f, 0f);
            }
        }

        static void CreateForest(Transform parent)
        {
            System.Random random = new System.Random(9021);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 42; i++)
                {
                    float x = side * (8.2f + (float)random.NextDouble() * 27f);
                    float z = -58f + (float)random.NextDouble() * 100f;
                    float height = 8f + (float)random.NextDouble() * 8f;
                    float lean = (float)(random.NextDouble() * 14.0 - 7.0);
                    float radius = 0.3f + (float)random.NextDouble() * 0.24f;
                    Material bark = random.NextDouble() < 0.42 ? LastStandAssetFactory.BarkDark : LastStandAssetFactory.Bark;
                    bool bare = random.NextDouble() < 0.16;

                    GameObject tree = new GameObject("TwistedTree_" + side + "_" + i.ToString("00"));
                    tree.transform.SetParent(parent, false);
                    tree.transform.position = new Vector3(x, 0f, z);
                    tree.transform.rotation = Quaternion.Euler(lean * 0.22f, (float)random.NextDouble() * 360f, lean * 0.5f);

                    GameObject trunk = CreateMeshObject(tree.transform, "Trunk", LastStandAssetFactory.TreeTrunk,
                        Vector3.zero, new Vector3(radius, height, radius), bark, false);
                    trunk.transform.localRotation = Quaternion.Euler(lean * 0.28f, 0f, lean * 0.42f);

                    // Gnarled surface roots break up the straight trunk silhouette.
                    for (int r = 0; r < 3; r++)
                    {
                        GameObject root = CreateMeshObject(tree.transform, "Root_" + r, LastStandAssetFactory.TreeBranch,
                            new Vector3(0f, 0.1f, 0f), new Vector3(radius * 0.22f, 1.2f + (float)random.NextDouble() * 1.1f, radius * 0.22f),
                            bark, false);
                        root.transform.localRotation = Quaternion.Euler(86f + (float)random.NextDouble() * 14f, (float)random.NextDouble() * 360f, 0f);
                    }

                    int branchCount = bare ? 4 : 3;
                    for (int b = 0; b < branchCount; b++)
                    {
                        float startY = height * (0.48f + b * 0.1f);
                        float length = height * (0.32f + (float)random.NextDouble() * 0.14f);
                        float branchRadius = radius * (0.34f - b * 0.04f);
                        Quaternion rotation = Quaternion.Euler(
                            48f + (float)random.NextDouble() * 34f,
                            (float)random.NextDouble() * 360f,
                            lean * 0.35f);

                        GameObject branch = CreateMeshObject(tree.transform, "Branch_" + b, LastStandAssetFactory.TreeBranch,
                            new Vector3(0f, startY, 0f), new Vector3(branchRadius, length, branchRadius), bark, false);
                        branch.transform.localRotation = rotation;

                        if (bare) continue;

                        Vector3 tip = new Vector3(0f, startY, 0f) + rotation * new Vector3(0f, length, 0f);
                        for (int c = 0; c < 2; c++)
                        {
                            GameObject foliage = CreateMeshObject(tree.transform, "Foliage_" + b + "_" + c,
                                LastStandAssetFactory.LeafCluster,
                                tip + new Vector3((float)(random.NextDouble() * 2.4 - 1.2), (float)(random.NextDouble() * 1.4 - 0.4), (float)(random.NextDouble() * 2.4 - 1.2)),
                                new Vector3(1.6f + (float)random.NextDouble() * 1.5f, 0.85f + (float)random.NextDouble() * 0.65f, 1.5f + (float)random.NextDouble() * 1.4f),
                                (b + c) % 3 == 0 ? LastStandAssetFactory.LeafLight : LastStandAssetFactory.LeafDark, false);
                            foliage.transform.localRotation = Quaternion.Euler((float)random.NextDouble() * 40f, (float)random.NextDouble() * 360f, (float)random.NextDouble() * 24f);
                        }
                    }

                    if (!bare)
                    {
                        GameObject crown = CreateMeshObject(tree.transform, "Crown", LastStandAssetFactory.LeafCluster,
                            new Vector3(0f, height * 0.96f, 0f),
                            new Vector3(2.3f + (float)random.NextDouble(), 1.25f + (float)random.NextDouble() * 0.5f, 2.2f + (float)random.NextDouble()),
                            LastStandAssetFactory.LeafDark, false);
                        crown.transform.localRotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, lean * 0.5f);
                    }

                    // Fallen branches at the base make the road edge feel overgrown.
                    if (random.NextDouble() < 0.55)
                    {
                        GameObject fallen = CreateMeshObject(parent, "FallenBranch_" + side + "_" + i, LastStandAssetFactory.TreeBranch,
                            new Vector3(x - side * 1.8f, 0.08f, z), new Vector3(0.11f, 2.8f, 0.11f), bark, false);
                        fallen.transform.rotation = Quaternion.Euler(86f, (float)random.NextDouble() * 360f, 0f);
                    }
                }

                for (int i = 0; i < 8; i++)
                {
                    float z = -54f + i * 14f;
                    GameObject overhang = CreateMeshObject(parent, "OverhangingBranch_" + side + "_" + i,
                        LastStandAssetFactory.TreeBranch,
                        new Vector3(side * 9.2f, 10f + (i % 3), z), new Vector3(0.14f, 6.4f, 0.14f),
                        LastStandAssetFactory.BarkDark, false);
                    overhang.transform.rotation = Quaternion.Euler(74f, 0f, side * 34f);
                }

                for (int i = 0; i < 16; i++)
                {
                    float z = -56f + (float)random.NextDouble() * 94f;
                    float x = side * (5.2f + (float)random.NextDouble() * 6f);
                    GameObject fern = CreateMeshObject(parent, "Fern_" + side + "_" + i, LastStandAssetFactory.LeafCluster,
                        new Vector3(x, 0.25f, z),
                        new Vector3(0.9f + (float)random.NextDouble() * 0.8f, 0.35f + (float)random.NextDouble() * 0.25f, 0.85f + (float)random.NextDouble() * 0.7f),
                        i % 3 == 0 ? LastStandAssetFactory.LeafLight : LastStandAssetFactory.ForestMoss, false);
                    fern.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
                }

                for (int i = 0; i < 18; i++)
                {
                    float x = side * (5.6f + (float)random.NextDouble() * 24f);
                    float z = -58f + (float)random.NextDouble() * 98f;
                    CreateMeshObject(parent, "ForestRock_" + side + "_" + i, LastStandAssetFactory.Rock,
                        new Vector3(x, 0.12f, z),
                        new Vector3(0.35f + (float)random.NextDouble() * 0.75f, 0.3f + (float)random.NextDouble() * 0.45f, 0.35f + (float)random.NextDouble() * 0.7f),
                        i % 2 == 0 ? LastStandAssetFactory.Stone : LastStandAssetFactory.StoneTrim, false);
                }
            }
        }

        static void CreateApproachGate(Transform parent)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                CreateBox(parent, "GatePillar_" + side, new Vector3(side * 5.4f, 2.4f, -8f), new Vector3(1.7f, 4.8f, 1.7f), LastStandAssetFactory.Stone, true);
                for (int row = 0; row < 5; row++)
                {
                    CreateBox(parent, "GateStoneCourse_" + side + "_" + row,
                        new Vector3(side * 5.4f, 0.55f + row * 0.95f, -7.12f),
                        new Vector3(1.74f, 0.12f, 0.08f),
                        row % 2 == 0 ? LastStandAssetFactory.StoneTrim : LastStandAssetFactory.Stone, false);
                }
                CreateBox(parent, "GatePillarCap_" + side, new Vector3(side * 5.4f, 5f, -8f), new Vector3(2.1f, 0.45f, 2.1f), LastStandAssetFactory.StoneTrim, false);
                CreateBox(parent, "GatePillarFoot_" + side, new Vector3(side * 5.4f, 0.22f, -8f), new Vector3(2.05f, 0.45f, 2.05f), LastStandAssetFactory.Stone, false);
                CreateBox(parent, "GateMoss_" + side, new Vector3(side * 5.4f, 1.4f, -7.1f), new Vector3(1.75f, 1.8f, 0.06f), LastStandAssetFactory.ForestMoss, false);

                for (int i = 0; i < 12; i++)
                {
                    float x = side * (6.5f + i * 1.45f);
                    float broken = i % 5 == 3 ? 0.45f : 1f;
                    GameObject bar = CreateCylinder(parent, "IronBar_" + side + "_" + i,
                        new Vector3(x, 1.6f * broken, -8f), new Vector3(0.055f, 1.6f * broken, 0.055f), LastStandAssetFactory.Rust, false);
                    bar.transform.localRotation = Quaternion.Euler(0f, 0f, i % 5 == 3 ? 24f : (i % 7 == 0 ? -9f : 0f));
                    GameObject finial = CreatePrimitive(parent, "IronFinial_" + side + "_" + i, PrimitiveType.Sphere,
                        new Vector3(x, 3.25f * broken, -8f), new Vector3(0.13f, 0.22f, 0.13f), LastStandAssetFactory.Rust, false);
                    finial.transform.localRotation = bar.transform.localRotation;
                }

                for (int r = 0; r < 2; r++)
                {
                    GameObject rail = CreateBox(parent, "BrokenRail_" + side + "_" + r,
                        new Vector3(side * 13.5f, 1.1f + r * 1.5f, -8f), new Vector3(15f, 0.09f, 0.09f), LastStandAssetFactory.Rust, false);
                    rail.transform.localRotation = Quaternion.Euler(0f, 0f, r == 0 ? -2f : 4f);
                }

                for (int i = 0; i < 7; i++)
                {
                    float x = side * (6.4f + i * 1.8f);
                    CreateMeshObject(parent, "GateRubble_" + side + "_" + i, LastStandAssetFactory.Rock,
                        new Vector3(x, 0.08f, -7.1f),
                        new Vector3(0.28f + (i % 3) * 0.12f, 0.18f, 0.3f + (i % 2) * 0.15f),
                        i % 2 == 0 ? LastStandAssetFactory.Stone : LastStandAssetFactory.StoneTrim, false);
                }
            }
        }

        static void CreateBanner(Transform parent)
        {
            GameObject branch = CreateCylinder(parent, "BannerBranch", new Vector3(9.5f, 7.4f, -10f),
                new Vector3(0.12f, 3.2f, 0.12f), LastStandAssetFactory.Wood, false);
            branch.transform.localRotation = Quaternion.Euler(18f, 0f, 72f);

            for (int i = 0; i < 5; i++)
            {
                GameObject strip = CreateBox(parent, "TornBannerStrip_" + i,
                    new Vector3(7.6f + i * 0.38f, 5.7f - (i % 2) * 0.25f, -10f),
                    new Vector3(0.36f, 2.6f + (i % 3) * 0.6f, 0.05f), LastStandAssetFactory.TornCloth, false);
                strip.transform.localRotation = Quaternion.Euler(0f, 0f, -4f + i * 3f);
            }
        }

        static void CreateSky(Transform parent)
        {
            GameObject moon = CreatePrimitive(parent, "FullMoon", PrimitiveType.Sphere, new Vector3(-38f, 52f, 108f),
                new Vector3(13f, 13f, 13f), LastStandAssetFactory.MoonGlow, false);
            moon.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            CreatePrimitive(parent, "MoonHalo", PrimitiveType.Sphere, new Vector3(-38f, 52f, 107.5f),
                new Vector3(30f, 30f, 30f), LastStandAssetFactory.MoonHalo, false);

            System.Random random = new System.Random(441);
            for (int i = 0; i < 16; i++)
            {
                float x = -90f + (float)random.NextDouble() * 180f;
                float y = 32f + (float)random.NextDouble() * 36f;
                float z = 88f + (float)random.NextDouble() * 18f;
                GameObject cloud = CreatePrimitive(parent, "StormCloud_" + i.ToString("00"), PrimitiveType.Sphere,
                    new Vector3(x, y, z), new Vector3(15f + (float)random.NextDouble() * 16f, 2.4f + (float)random.NextDouble() * 2f, 4f),
                    LastStandAssetFactory.Cloud, false);
                cloud.transform.localRotation = Quaternion.Euler(0f, 0f, (float)(random.NextDouble() * 14.0 - 7.0));
                CreateBox(parent, "SilverCloudEdge_" + i.ToString("00"), new Vector3(x, y + 1.5f, z - 0.4f),
                    new Vector3(13f + (float)random.NextDouble() * 12f, 0.16f, 0.2f), LastStandAssetFactory.CloudEdge, false);
            }

            Transform[] bats = new Transform[12];
            for (int i = 0; i < bats.Length; i++)
            {
                GameObject bat = new GameObject("Bat_" + i.ToString("00"));
                bat.transform.SetParent(parent, false);
                bool aboveRoof = i >= 8;
                bat.transform.position = aboveRoof
                    ? new Vector3(-6f + i * 2.2f, 26f + (i % 3) * 3f, 44f)
                    : new Vector3(12f + i * 3.1f, 38f + (i % 4) * 4f, 100f);

                CreatePrimitive(bat.transform, "Body", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.5f, 0.2f, 0.22f), LastStandAssetFactory.Silhouette, false);
                CreateBox(bat.transform, "Wing_L", new Vector3(-0.55f, 0f, 0f), new Vector3(1.1f, 0.035f, 0.42f), LastStandAssetFactory.Silhouette, false);
                CreateBox(bat.transform, "Wing_R", new Vector3(0.55f, 0f, 0f), new Vector3(1.1f, 0.035f, 0.42f), LastStandAssetFactory.Silhouette, false);
                bats[i] = bat.transform;
            }

            BatFlock flock = parent.gameObject.AddComponent<BatFlock>();
            flock.bats = bats;
            flock.speed = 0.9f;
            flock.wingSpeed = 14f;
        }

        static void CreateFogBank(Transform parent, string name, Vector3 center, Vector3 size, int rate)
        {
            GameObject fog = new GameObject(name);
            fog.transform.SetParent(parent, false);
            fog.transform.position = center;

            ParticleSystem particles = fog.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 13f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.22f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 4.2f);
            main.startColor = new Color(0.45f, 0.57f, 0.68f, 0.09f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 220;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(rate);
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;
            ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);
            velocity.y = new ParticleSystem.MinMaxCurve(-0.01f, 0.03f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);

            ParticleSystemRenderer renderer = fog.GetComponent<ParticleSystemRenderer>();
            renderer.material = LastStandAssetFactory.FogGlow;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
        }

        static MansionDoor CreateMansion(Transform parent, out Transform exitPoint, out Transform playerStart)
        {
            GameObject start = new GameObject("ApproachPlayerStart");
            start.transform.SetParent(parent, false);
            start.transform.position = new Vector3(0f, 0.05f, -40f);
            start.transform.rotation = Quaternion.identity;
            playerStart = start.transform;

            GameObject mansion = new GameObject("VictorianMansion");
            mansion.transform.SetParent(parent, false);

            CreateBox(mansion.transform, "GroundFloor", new Vector3(0f, -0.02f, 39f), new Vector3(27f, 0.1f, 27f), LastStandAssetFactory.ConcreteDark, true);
            CreateBox(mansion.transform, "InteriorCeiling", new Vector3(0f, 9.9f, 39f), new Vector3(27f, 0.3f, 27f), LastStandAssetFactory.ConcreteDark, false);
            CreateBox(mansion.transform, "FrontWall_L", new Vector3(-9.3f, 5f, 26f), new Vector3(9.4f, 10f, 0.6f), LastStandAssetFactory.Stone, true);
            CreateBox(mansion.transform, "FrontWall_R", new Vector3(9.3f, 5f, 26f), new Vector3(9.4f, 10f, 0.6f), LastStandAssetFactory.Stone, true);
            CreateBox(mansion.transform, "FrontLintel", new Vector3(0f, 7.75f, 26f), new Vector3(9.2f, 4.5f, 0.6f), LastStandAssetFactory.Stone, true);
            CreateBox(mansion.transform, "BackWall", new Vector3(0f, 5f, 52f), new Vector3(28f, 10f, 0.6f), LastStandAssetFactory.Stone, true);
            CreateBox(mansion.transform, "SideWall_L", new Vector3(-13.7f, 5f, 39f), new Vector3(0.6f, 10f, 26f), LastStandAssetFactory.Stone, true);
            CreateBox(mansion.transform, "SideWall_R", new Vector3(13.7f, 5f, 39f), new Vector3(0.6f, 10f, 26f), LastStandAssetFactory.Stone, true);

            // Stone courses, corner quoins and a projecting cornice add masonry depth.
            for (int y = 1; y <= 9; y += 2)
                CreateBox(mansion.transform, "FrontCourse_" + y, new Vector3(0f, y, 25.64f), new Vector3(27.6f, 0.13f, 0.14f), LastStandAssetFactory.StoneTrim, false);
            CreateBox(mansion.transform, "FrontCornice", new Vector3(0f, 10.1f, 25.5f), new Vector3(28.4f, 0.42f, 1.4f), LastStandAssetFactory.StoneTrim, false);
            CreateBox(mansion.transform, "SideCornice_L", new Vector3(-13.7f, 10.1f, 39f), new Vector3(1.4f, 0.42f, 27f), LastStandAssetFactory.StoneTrim, false);
            CreateBox(mansion.transform, "SideCornice_R", new Vector3(13.7f, 10.1f, 39f), new Vector3(1.4f, 0.42f, 27f), LastStandAssetFactory.StoneTrim, false);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int q = 0; q < 9; q++)
                {
                    CreateBox(mansion.transform, "Quoin_" + side + "_" + q,
                        new Vector3(side * 13.35f, 0.6f + q * 1.1f, 25.62f),
                        new Vector3(0.75f, 0.52f, 0.2f),
                        q % 2 == 0 ? LastStandAssetFactory.StoneTrim : LastStandAssetFactory.Stone, false);
                }
                CreateBox(mansion.transform, "Buttress_" + side, new Vector3(side * 11.4f, 4.5f, 25.2f),
                    new Vector3(1.2f, 9f, 1.1f), LastStandAssetFactory.Stone, false);
                CreateBox(mansion.transform, "ButtressCap_" + side, new Vector3(side * 11.4f, 9.1f, 25.1f),
                    new Vector3(1.5f, 0.35f, 1.35f), LastStandAssetFactory.StoneTrim, false);

                // Porch columns frame the entrance without narrowing the walk-through.
                CreateBox(mansion.transform, "PorchColumn_" + side, new Vector3(side * 3.55f, 3.1f, 24.35f),
                    new Vector3(0.42f, 6.2f, 0.42f), LastStandAssetFactory.StoneTrim, false);
                CreateBox(mansion.transform, "PorchColumnBase_" + side, new Vector3(side * 3.55f, 0.25f, 24.35f),
                    new Vector3(0.75f, 0.5f, 0.75f), LastStandAssetFactory.Stone, false);
                CreateBox(mansion.transform, "PorchColumnCap_" + side, new Vector3(side * 3.55f, 6.25f, 24.35f),
                    new Vector3(0.72f, 0.45f, 0.72f), LastStandAssetFactory.StoneTrim, false);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                GameObject roof = CreateBox(mansion.transform, "SteepRoof_" + side, new Vector3(side * 7.6f, 14f, 39f),
                    new Vector3(17f, 0.6f, 28f), LastStandAssetFactory.Roof, false);
                roof.transform.localRotation = Quaternion.Euler(0f, 0f, side * -25f);

                GameObject gable = CreateBox(mansion.transform, "OrnateGable_" + side, new Vector3(side * 8.5f, 11.6f, 25.4f),
                    new Vector3(6.4f, 0.45f, 1.2f), LastStandAssetFactory.Stone, false);
                gable.transform.localRotation = Quaternion.Euler(0f, 0f, side * 27f);

                for (int t = 0; t < 2; t++)
                {
                    float tx = side * (11.8f + t * 0.8f);
                    float tz = t == 0 ? 30f : 47f;
                    CreateCylinder(mansion.transform, "Turret_" + side + "_" + t, new Vector3(tx, 11f, tz),
                        new Vector3(1.25f, 1.6f, 1.25f), LastStandAssetFactory.Stone, false);
                    GameObject cap = CreateBox(mansion.transform, "TurretSpire_" + side + "_" + t, new Vector3(tx, 13.9f, tz),
                        new Vector3(2.4f, 2.2f, 2.4f), LastStandAssetFactory.Roof, false);
                    cap.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                    CreateMansionWindow(mansion.transform, "TurretWindow_" + side + "_" + t, new Vector3(tx, 11.2f, tz - 1.28f), new Vector3(0.75f, 1.3f));
                }

                CreateBox(mansion.transform, "Chimney_" + side, new Vector3(side * 6.5f, 15f, 45f),
                    new Vector3(1.6f, 7f, 1.6f), LastStandAssetFactory.Rust, false);
                CreateBox(mansion.transform, "ChimneyCap_" + side, new Vector3(side * 6.5f, 18.6f, 45f),
                    new Vector3(2f, 0.35f, 2f), LastStandAssetFactory.Stone, false);
            }

            // Central tower and pointed spire.
            CreateBox(mansion.transform, "CentralTower", new Vector3(0f, 13f, 39f), new Vector3(4.4f, 8f, 4.4f), LastStandAssetFactory.Stone, false);
            CreateBox(mansion.transform, "SpireBase", new Vector3(0f, 18.6f, 39f), new Vector3(3.1f, 2.4f, 3.1f), LastStandAssetFactory.Roof, false);
            CreateBox(mansion.transform, "SpireMid", new Vector3(0f, 21f, 39f), new Vector3(2.1f, 2.6f, 2.1f), LastStandAssetFactory.Roof, false);
            GameObject spireTop = CreateBox(mansion.transform, "SpirePoint", new Vector3(0f, 23.8f, 39f), new Vector3(1.2f, 3.2f, 1.2f), LastStandAssetFactory.Roof, false);
            spireTop.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            CreateBox(mansion.transform, "Finial", new Vector3(0f, 26f, 39f), new Vector3(0.18f, 1.1f, 0.18f), LastStandAssetFactory.Metal, false);

            CreateMansionWindow(mansion.transform, "GrandArchedWindow", new Vector3(0f, 7.9f, 25.62f), new Vector3(3.5f, 3.4f), true);
            CreateMansionWindow(mansion.transform, "LowerWindow_L", new Vector3(-8f, 4.4f, 25.62f), new Vector3(1.9f, 2.7f));
            CreateMansionWindow(mansion.transform, "LowerWindow_R", new Vector3(8f, 4.4f, 25.62f), new Vector3(1.9f, 2.7f));
            CreateMansionWindow(mansion.transform, "UpperWindow_L", new Vector3(-5.3f, 8.2f, 25.62f), new Vector3(1.5f, 2.2f));
            CreateMansionWindow(mansion.transform, "UpperWindow_R", new Vector3(5.3f, 8.2f, 25.62f), new Vector3(1.5f, 2.2f));

            for (int i = 0; i < 4; i++)
            {
                GameObject lightGo = new GameObject("WarmWindowLight_" + i);
                lightGo.transform.SetParent(mansion.transform, false);
                lightGo.transform.position = new Vector3(i < 2 ? -7f : 7f, 5.5f, 24.6f);
                Light warm = lightGo.AddComponent<Light>();
                warm.type = LightType.Point;
                warm.color = new Color(1f, 0.66f, 0.28f);
                warm.intensity = 3.6f;
                warm.range = 13f;
                warm.shadows = LightShadows.None;
            }

            // Weathering: woody vines and clumped leaves creep down the facade.
            System.Random random = new System.Random(612);
            for (int i = 0; i < 34; i++)
            {
                float x = (float)(random.NextDouble() * 25.0 - 12.5);
                float y = (float)(random.NextDouble() * 8.5);
                CreateBox(mansion.transform, "VineStem_" + i.ToString("00"), new Vector3(x, y, 25.66f),
                    new Vector3(0.05f + (float)random.NextDouble() * 0.08f, 0.9f + (float)random.NextDouble() * 2.2f, 0.05f),
                    LastStandAssetFactory.BarkDark, false);
                CreateMeshObject(mansion.transform, "VineLeaves_" + i.ToString("00"), LastStandAssetFactory.LeafCluster,
                    new Vector3(x + (float)(random.NextDouble() * 0.8 - 0.4), Mathf.Max(0.2f, y - 0.8f), 25.59f),
                    new Vector3(0.45f + (float)random.NextDouble() * 0.45f, 0.32f, 0.22f),
                    i % 3 == 0 ? LastStandAssetFactory.LeafLight : LastStandAssetFactory.ForestMoss, false);
            }

            // Wooden balcony above the porch.
            CreateBox(mansion.transform, "BalconyDeck", new Vector3(0f, 6.2f, 24.7f), new Vector3(9.4f, 0.25f, 2.4f), LastStandAssetFactory.Wood, false);
            for (int i = -4; i <= 4; i++)
                CreateBox(mansion.transform, "BalconyPost_" + i, new Vector3(i * 1.05f, 7f, 23.6f), new Vector3(0.13f, 1.5f, 0.13f), LastStandAssetFactory.Wood, false);
            CreateBox(mansion.transform, "BalconyRail", new Vector3(0f, 7.75f, 23.6f), new Vector3(9.4f, 0.15f, 0.15f), LastStandAssetFactory.Wood, false);

            // Grand arched wooden entrance with a hinged pivot; no teleport is used.
            CreateBox(mansion.transform, "DoorFrame_L", new Vector3(-2.45f, 2.8f, 25.75f), new Vector3(0.45f, 5.8f, 0.6f), LastStandAssetFactory.Wood, false);
            CreateBox(mansion.transform, "DoorFrame_R", new Vector3(2.45f, 2.8f, 25.75f), new Vector3(0.45f, 5.8f, 0.6f), LastStandAssetFactory.Wood, false);
            CreateBox(mansion.transform, "DoorFrameTop", new Vector3(0f, 5.75f, 25.75f), new Vector3(5.35f, 0.55f, 0.6f), LastStandAssetFactory.Wood, false);

            GameObject doorRoot = new GameObject("MansionDoor");
            doorRoot.transform.SetParent(parent, false);
            doorRoot.transform.position = new Vector3(0f, 0.05f, 26.1f);
            MansionDoor door = doorRoot.AddComponent<MansionDoor>();
            door.interactRadius = 5f;
            door.openAngle = -105f;
            door.openDuration = 3.2f;

            GameObject pivot = new GameObject("DoorPivot");
            pivot.transform.SetParent(doorRoot.transform, false);
            pivot.transform.localPosition = new Vector3(-2.15f, 0f, 0f);
            door.doorPivot = pivot.transform;

            CreateBox(pivot.transform, "DoorLeaf", new Vector3(2.15f, 2.7f, 0f), new Vector3(4.3f, 5.4f, 0.3f), LastStandAssetFactory.Wood, true);
            for (int p = 0; p < 2; p++)
            {
                float py = 1.5f + p * 2.4f;
                CreateBox(pivot.transform, "CarvedPanel_" + p, new Vector3(2.15f, py, -0.17f), new Vector3(3.3f, 1.8f, 0.06f), LastStandAssetFactory.Roof, false);
            }
            CreatePrimitive(pivot.transform, "DoorKnocker", PrimitiveType.Sphere, new Vector3(3.7f, 2.8f, -0.23f),
                new Vector3(0.18f, 0.18f, 0.12f), LastStandAssetFactory.Metal, false);

            CreateLantern(mansion.transform, new Vector3(2.9f, 4.2f, 24.9f));

            for (int s = 0; s < 3; s++)
                CreateBox(mansion.transform, "StoneStep_" + s, new Vector3(0f, 0.04f - s * 0.035f, 24.6f - s * 0.85f),
                    new Vector3(6.6f + s * 0.5f, 0.14f, 1.3f), LastStandAssetFactory.Stone, true);

            for (int i = 0; i < 18; i++)
            {
                float x = (float)(random.NextDouble() * 26.0 - 13.0);
                CreateMeshObject(mansion.transform, "FacadeRubble_" + i.ToString("00"), LastStandAssetFactory.Rock,
                    new Vector3(x, 0.09f, 24.2f - (float)random.NextDouble() * 1.8f),
                    new Vector3(0.25f + (float)random.NextDouble() * 0.55f, 0.16f + (float)random.NextDouble() * 0.2f, 0.28f + (float)random.NextDouble() * 0.5f),
                    i % 2 == 0 ? LastStandAssetFactory.Stone : LastStandAssetFactory.StoneTrim, false);
            }

            GameObject exit = new GameObject("MansionExitPoint");
            exit.transform.SetParent(parent, false);
            exit.transform.position = new Vector3(0f, 0.05f, 30f);
            exitPoint = exit.transform;

            // Interior hall is dark and readable without another gameplay system.
            CreateBox(mansion.transform, "InteriorRunner", new Vector3(0f, 0.05f, 39f), new Vector3(4.2f, 0.04f, 24f), LastStandAssetFactory.ConcreteDark, false);
            for (int i = 0; i < 4; i++)
            {
                CreateBox(mansion.transform, "HallPillar_L_" + i, new Vector3(-6f, 4.8f, 32f + i * 5f), new Vector3(0.7f, 9.6f, 0.7f), LastStandAssetFactory.Stone, false);
                CreateBox(mansion.transform, "HallPillar_R_" + i, new Vector3(6f, 4.8f, 32f + i * 5f), new Vector3(0.7f, 9.6f, 0.7f), LastStandAssetFactory.Stone, false);
            }
            CreateLantern(mansion.transform, new Vector3(0f, 5.5f, 43f));

            return door;
        }

        static void CreateMansionWindow(Transform parent, string name, Vector3 position, Vector2 size, bool arched = false)
        {
            CreateBox(parent, name + "_Pane", position, new Vector3(size.x, size.y, 0.12f), LastStandAssetFactory.LampGlow, false);
            CreateBox(parent, name + "_MullionV", position + new Vector3(0f, 0f, -0.09f), new Vector3(0.08f, size.y * 0.96f, 0.08f), LastStandAssetFactory.BarkDark, false);
            CreateBox(parent, name + "_MullionH", position + new Vector3(0f, 0f, -0.09f), new Vector3(size.x * 0.96f, 0.07f, 0.08f), LastStandAssetFactory.BarkDark, false);
            GameObject crack = CreateBox(parent, name + "_CrackedPane", position + new Vector3(size.x * 0.18f, 0f, -0.12f),
                new Vector3(0.035f, size.y * 0.72f, 0.03f), LastStandAssetFactory.Silhouette, false);
            crack.transform.localRotation = Quaternion.Euler(0f, 0f, 17f);
            CreateBox(parent, name + "_FrameTop", position + new Vector3(0f, size.y * 0.5f, -0.03f), new Vector3(size.x + 0.3f, 0.18f, 0.18f), LastStandAssetFactory.Wood, false);
            CreateBox(parent, name + "_FrameBottom", position + new Vector3(0f, -size.y * 0.5f, -0.03f), new Vector3(size.x + 0.3f, 0.18f, 0.18f), LastStandAssetFactory.Wood, false);
            CreateBox(parent, name + "_FrameL", position + new Vector3(-size.x * 0.5f, 0f, -0.03f), new Vector3(0.18f, size.y, 0.18f), LastStandAssetFactory.Wood, false);
            CreateBox(parent, name + "_FrameR", position + new Vector3(size.x * 0.5f, 0f, -0.03f), new Vector3(0.18f, size.y, 0.18f), LastStandAssetFactory.Wood, false);

            if (arched)
            {
                GameObject arch = CreateCylinder(parent, name + "_Arch", position + new Vector3(0f, size.y * 0.5f, 0f),
                    new Vector3(size.x * 0.5f, 0.06f, size.x * 0.5f), LastStandAssetFactory.LampGlow, false);
                arch.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }

        static void CreateLantern(Transform parent, Vector3 position)
        {
            GameObject lantern = new GameObject("AmberLantern");
            lantern.transform.SetParent(parent, false);
            lantern.transform.position = position;
            CreateBox(lantern.transform, "Bracket", new Vector3(0f, 0.25f, 0.1f), new Vector3(0.12f, 0.6f, 0.12f), LastStandAssetFactory.Metal, false);
            CreateBox(lantern.transform, "Housing", Vector3.zero, new Vector3(0.42f, 0.62f, 0.42f), LastStandAssetFactory.Metal, false);
            CreatePrimitive(lantern.transform, "Glow", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.3f, 0.42f, 0.3f), LastStandAssetFactory.LampGlow, false);

            Light light = lantern.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.67f, 0.29f);
            light.intensity = 5.4f;
            light.range = 14f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.72f;
        }

        static void CreateRack(Transform parent, Vector3 position, float yaw)
        {
            GameObject rack = new GameObject("StorageRack");
            rack.transform.SetParent(parent, false);
            rack.transform.position = position;
            rack.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                    CreateBox(rack.transform, "Post", new Vector3(x * 1.4f, 1.7f, z * 0.45f), new Vector3(0.11f, 3.4f, 0.11f), LastStandAssetFactory.Rust, true);
            }
            for (int y = 0; y < 4; y++)
            {
                CreateBox(rack.transform, "Shelf", new Vector3(0f, 0.45f + y * 0.9f, 0f), new Vector3(2.9f, 0.08f, 1f), LastStandAssetFactory.Metal, true);
            }

            for (int y = 0; y < 3; y++)
            {
                Material mat = y % 2 == 0 ? LastStandAssetFactory.Wood : LastStandAssetFactory.Rust;
                CreateBox(rack.transform, "Crate", new Vector3(-0.75f, 0.85f + y * 0.9f, 0f), new Vector3(0.85f, 0.62f, 0.72f), mat, true);
                if (y != 1)
                    CreateBox(rack.transform, "Crate", new Vector3(0.8f, 0.85f + y * 0.9f, 0.05f), new Vector3(0.72f, 0.55f, 0.68f), mat, true);
            }
        }

        static void CreateWreck(Transform parent, Vector3 position, float yaw, bool overturned)
        {
            GameObject wreck = new GameObject("BrokenVehicle");
            wreck.transform.SetParent(parent, false);
            wreck.transform.position = position;
            wreck.transform.rotation = Quaternion.Euler(overturned ? 12f : 0f, yaw, overturned ? -8f : 0f);

            Material bodyMat = overturned ? LastStandAssetFactory.Rust : LastStandAssetFactory.Metal;
            CreateBox(wreck.transform, "Body", new Vector3(0f, 0.72f, 0f), new Vector3(2.1f, 0.75f, 4.5f), bodyMat, true);
            CreateBox(wreck.transform, "Cabin", new Vector3(0f, 1.35f, -0.35f), new Vector3(1.85f, 0.72f, 2.1f), LastStandAssetFactory.Glass, true);
            CreateBox(wreck.transform, "BrokenBumper", new Vector3(0f, 0.52f, 2.45f), new Vector3(2.2f, 0.18f, 0.22f), LastStandAssetFactory.Rust, true);

            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    GameObject wheel = CreateCylinder(wreck.transform, "Wheel", new Vector3(x * 1.05f, 0.42f, z * 1.45f), new Vector3(0.42f, 0.16f, 0.42f), LastStandAssetFactory.Silhouette, true);
                    wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    if (overturned && x == 1 && z == 1)
                        wheel.SetActive(false);
                }
            }
        }

        static void CreateDamagedFurniture(Transform parent, Vector3 position)
        {
            GameObject furniture = new GameObject("DamagedFurniture");
            furniture.transform.SetParent(parent, false);
            furniture.transform.position = position;
            furniture.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 180f), 0f);

            CreateBox(furniture.transform, "TableTop", new Vector3(0f, 0.82f, 0f), new Vector3(1.8f, 0.12f, 1.1f), LastStandAssetFactory.Wood, true);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    CreateBox(furniture.transform, "TableLeg", new Vector3(x * 0.72f, 0.4f, z * 0.42f), new Vector3(0.09f, 0.8f, 0.09f), LastStandAssetFactory.Metal, true);

            GameObject chair = new GameObject("OverturnedChair");
            chair.transform.SetParent(furniture.transform, false);
            chair.transform.localPosition = new Vector3(1.3f, 0.28f, 0.5f);
            chair.transform.localRotation = Quaternion.Euler(72f, 22f, 0f);
            CreateBox(chair.transform, "Seat", Vector3.zero, new Vector3(0.6f, 0.08f, 0.6f), LastStandAssetFactory.Wood, true);
            CreateBox(chair.transform, "Back", new Vector3(0f, 0.42f, -0.28f), new Vector3(0.6f, 0.8f, 0.08f), LastStandAssetFactory.Wood, true);
        }

        static void ScatterRubbish(Transform parent)
        {
            System.Random random = new System.Random(144);
            for (int i = 0; i < 42; i++)
            {
                float x = (float)(random.NextDouble() * 28.0 - 14.0);
                float z = (float)(random.NextDouble() * 28.0 - 14.0);
                if (Mathf.Abs(x) < 3f && z < -6f) continue;
                GameObject trash = CreateBox(parent, "Rubbish", new Vector3(x, 0.025f, z),
                    new Vector3(0.12f + (float)random.NextDouble() * 0.35f, 0.04f, 0.12f + (float)random.NextDouble() * 0.3f),
                    i % 3 == 0 ? LastStandAssetFactory.Rust : LastStandAssetFactory.ConcreteDark, false);
                trash.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
            }
        }

        static void AddBloodStains(Transform parent)
        {
            Vector3[] positions =
            {
                new Vector3(-5.5f, 0.015f, 1.5f),
                new Vector3(6.7f, 0.015f, -3.2f),
                new Vector3(-8.5f, 0.015f, 9f),
                new Vector3(2.4f, 0.015f, 12f),
                new Vector3(11.5f, 0.015f, 6f),
                new Vector3(-2.1f, 0.015f, -8.4f),
                new Vector3(3.4f, 0.015f, 3.1f),
                new Vector3(-12f, 0.015f, -2f),
                new Vector3(7.8f, 0.015f, 13f),
                new Vector3(0.4f, 0.015f, -13f)
            };
            for (int i = 0; i < positions.Length; i++)
            {
                GameObject stain = GameObject.CreatePrimitive(PrimitiveType.Quad);
                stain.name = "BloodStain_" + i.ToString("00");
                stain.transform.SetParent(parent, false);
                stain.transform.position = positions[i];
                stain.transform.rotation = Quaternion.Euler(90f, 0f, (i * 47f) % 360f);
                stain.transform.localScale = new Vector3(1.2f + (i % 3) * 0.42f, 0.85f + (i % 4) * 0.23f, 1f);
                stain.GetComponent<Renderer>().sharedMaterial = i % 3 == 0 ? LastStandAssetFactory.BloodFresh : LastStandAssetFactory.Blood;
                Collider collider = stain.GetComponent<Collider>();
                if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
            }

            // Wall splatters catch the torch and tell the story of what happened here.
            CreateBloodQuad(parent, "WallSplatter_N1", new Vector3(-4.2f, 1.8f, 16.42f), new Vector3(0f, 180f, 0f), new Vector3(1.6f, 2.3f, 1f), false);
            CreateBloodQuad(parent, "WallSplatter_N2", new Vector3(7.6f, 2.4f, 16.42f), new Vector3(0f, 180f, 12f), new Vector3(1.1f, 1.5f, 1f), true);
            CreateBloodQuad(parent, "WallSplatter_W", new Vector3(-16.42f, 1.1f, 4.6f), new Vector3(0f, 90f, -9f), new Vector3(1.5f, 1.2f, 1f), false);
            CreateBloodQuad(parent, "WallSplatter_E", new Vector3(16.42f, 2.1f, -5.5f), new Vector3(0f, -90f, 14f), new Vector3(1.9f, 1.4f, 1f), true);
            CreateBloodQuad(parent, "WallSplatter_S", new Vector3(-1.4f, 1.5f, -16.42f), new Vector3(0f, 0f, -12f), new Vector3(1.3f, 1.9f, 1f), false);

            // Drag marks lead from the centre of the room toward the loading bay.
            for (int i = 0; i < 7; i++)
            {
                GameObject drag = GameObject.CreatePrimitive(PrimitiveType.Quad);
                drag.name = "DragMark_" + i.ToString("00");
                drag.transform.SetParent(parent, false);
                drag.transform.position = new Vector3(-2.8f + i * 0.65f, 0.018f, 1.4f + i * 0.52f);
                drag.transform.rotation = Quaternion.Euler(90f, 0f, 38f + (i % 2) * 7f);
                drag.transform.localScale = new Vector3(0.28f, 0.85f, 1f);
                drag.GetComponent<Renderer>().sharedMaterial = LastStandAssetFactory.Blood;
                Collider collider = drag.GetComponent<Collider>();
                if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
            }
        }

        static void CreateBloodQuad(Transform parent, string name, Vector3 position, Vector3 euler, Vector3 scale, bool fresh)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.position = position;
            quad.transform.rotation = Quaternion.Euler(euler);
            quad.transform.localScale = scale;
            quad.GetComponent<Renderer>().sharedMaterial = fresh ? LastStandAssetFactory.BloodFresh : LastStandAssetFactory.Blood;
            Collider collider = quad.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
        }

        static void AddCeilingPipes(Transform parent)
        {
            for (int i = -1; i <= 1; i++)
            {
                GameObject pipe = CreateCylinder(parent, "CeilingPipe", new Vector3(i * 4.5f, 5.85f, 0f), new Vector3(0.11f, 16f, 0.11f), LastStandAssetFactory.Rust, false);
                pipe.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }

        static void AddLighting(Transform parent)
        {
            Vector3[] lampPositions =
            {
                new Vector3(-9f, 5.2f, -8f),
                new Vector3(8f, 5.2f, -6f),
                new Vector3(-7f, 5.2f, 8f),
                new Vector3(8f, 5.2f, 9f),
                new Vector3(0f, 5.2f, 0f)
            };

            for (int i = 0; i < lampPositions.Length; i++)
            {
                GameObject lamp = new GameObject("FlickeringLamp_" + i);
                lamp.transform.SetParent(parent, false);
                lamp.transform.position = lampPositions[i];

                CreateCylinder(lamp.transform, "Housing", Vector3.zero, new Vector3(0.24f, 0.12f, 0.24f), LastStandAssetFactory.Metal, false);
                CreatePrimitive(lamp.transform, "Glow", PrimitiveType.Sphere, new Vector3(0f, -0.14f, 0f), new Vector3(0.22f, 0.12f, 0.22f), LastStandAssetFactory.LampGlow, PrimitiveType.Sphere, false);

                Light light = lamp.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = i % 2 == 0 ? new Color(1f, 0.78f, 0.48f) : new Color(0.68f, 0.83f, 0.9f);
                light.intensity = 5.2f;
                light.range = 14f;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.76f;
                light.shadowBias = 0.045f;

                FlickerLight flicker = lamp.AddComponent<FlickerLight>();
                flicker.target = light;
                flicker.baseIntensity = 5.2f;
                flicker.noiseAmount = 0.38f;
                flicker.blackoutChance = i == 4 ? 0.022f : 0.008f;
            }

            GameObject emergency = new GameObject("EmergencyLight");
            emergency.transform.SetParent(parent, false);
            emergency.transform.position = new Vector3(0f, 4.4f, 15.2f);
            Light red = emergency.AddComponent<Light>();
            red.type = LightType.Point;
            red.color = new Color(0.9f, 0.07f, 0.035f);
            red.intensity = 2.4f;
            red.range = 10f;
            red.shadows = LightShadows.Soft;
            red.shadowStrength = 0.55f;
            FlickerLight emergencyFlicker = emergency.AddComponent<FlickerLight>();
            emergencyFlicker.target = red;
            emergencyFlicker.baseIntensity = 2.4f;
            emergencyFlicker.noiseAmount = 0.28f;
            emergencyFlicker.blackoutChance = 0.02f;
        }

        static void AddMoonlight(Transform parent)
        {
            GameObject moon = new GameObject("Moonlight");
            moon.transform.SetParent(parent, false);
            moon.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            Light light = moon.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.47f, 0.6f, 0.72f);
            light.intensity = 0.35f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.65f;
        }

        static void AddDust(Transform parent)
        {
            GameObject dustGo = new GameObject("DustMotes");
            dustGo.transform.SetParent(parent, false);
            dustGo.transform.position = new Vector3(0f, 2.6f, 0f);
            ParticleSystem particles = dustGo.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 16f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.045f);
            main.startColor = new Color(0.6f, 0.61f, 0.56f, 0.18f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 700;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(42f);
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(31f, 5.5f, 31f);
            ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.015f, 0.015f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.03f, 0.14f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.015f, 0.015f);
            particles.GetComponent<ParticleSystemRenderer>().material = LastStandAssetFactory.Dust;
        }

        static GameObject CreateHomeSilhouette(Transform parent)
        {
            GameObject prefab = LastStandAssetFactory.ZombieRegular;
            GameObject silhouette = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            silhouette.name = "HOME_SILHOUETTE";
            silhouette.transform.SetParent(parent, false);
            silhouette.transform.position = new Vector3(-2.6f, 0f, 8.5f);
            silhouette.transform.rotation = Quaternion.Euler(0f, 168f, 0f);
            silhouette.transform.localScale = Vector3.one * 1.08f;

            foreach (Zombie zombie in silhouette.GetComponents<Zombie>())
                UnityEngine.Object.DestroyImmediate(zombie);
            foreach (NavMeshAgent agent in silhouette.GetComponents<NavMeshAgent>())
                UnityEngine.Object.DestroyImmediate(agent);
            foreach (Collider collider in silhouette.GetComponents<Collider>())
                UnityEngine.Object.DestroyImmediate(collider);
            foreach (Renderer renderer in silhouette.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = LastStandAssetFactory.Silhouette;

            return silhouette;
        }

        static Transform[] CreateSpawnPoints(Transform parent)
        {
            GameObject root = new GameObject("SpawnPoints");
            root.transform.SetParent(parent, false);
            Vector3[] positions =
            {
                new Vector3(-13f, 0.02f, -12f),
                new Vector3(13f, 0.02f, -12f),
                new Vector3(-13f, 0.02f, 12f),
                new Vector3(13f, 0.02f, 12f),
                new Vector3(0f, 0.02f, 14f),
                new Vector3(-14f, 0.02f, 0f),
                new Vector3(14f, 0.02f, 0f),
                new Vector3(0f, 0.02f, -14f)
            };
            Transform[] points = new Transform[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                GameObject point = new GameObject("Spawn_" + (i + 1).ToString("00"));
                point.transform.SetParent(root.transform, false);
                point.transform.position = positions[i];
                points[i] = point.transform;
            }
            return points;
        }

        static Camera CreateHomeCamera(Transform parent, Transform lookTarget)
        {
            GameObject go = new GameObject("HomeCamera");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, 1.65f, -12.5f);
            go.transform.rotation = Quaternion.Euler(2f, 0f, 0f);

            Camera camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.045f, 0.05f, 0.05f);
            camera.fieldOfView = 58f;
            camera.nearClipPlane = 0.08f;
            camera.farClipPlane = 120f;
            camera.depth = -10f;

            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            HomeCamera home = go.AddComponent<HomeCamera>();
            home.lookTarget = lookTarget;
            home.startPosition = new Vector3(-1.2f, 1.62f, -12.5f);
            home.endPosition = new Vector3(0.4f, 1.88f, -10.4f);
            return camera;
        }

        static void CreatePlayer(Transform parent, out GameObject player, out Camera camera, out PlayerController controller, out WeaponController weapon)
        {
            player = new GameObject("Player");
            player.transform.SetParent(parent, false);
            player.transform.position = new Vector3(0f, 0.02f, -11f);
            player.transform.rotation = Quaternion.identity;
            player.layer = 2;

            CharacterController character = player.AddComponent<CharacterController>();
            character.height = 1.9f;
            character.radius = 0.32f;
            character.center = new Vector3(0f, 0.95f, 0f);
            character.stepOffset = 0.32f;
            character.slopeLimit = 48f;

            GameObject cameraGo = new GameObject("FPSCamera");
            cameraGo.transform.SetParent(player.transform, false);
            cameraGo.transform.localPosition = new Vector3(0f, 1.78f, 0f);
            cameraGo.tag = "MainCamera";
            camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.045f, 0.05f, 0.05f);
            camera.fieldOfView = 74f;
            camera.nearClipPlane = 0.045f;
            camera.farClipPlane = 140f;
            UniversalAdditionalCameraData cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            controller = player.AddComponent<PlayerController>();
            controller.fpsCamera = camera;
            controller.maxHealth = 100;
            controller.health = 100;

            GameObject rifle = PrefabUtility.InstantiatePrefab(LastStandAssetFactory.Rifle) as GameObject;
            rifle.name = "RifleViewmodel";
            rifle.transform.SetParent(cameraGo.transform, false);
            rifle.transform.localPosition = new Vector3(0.25f, -0.21f, 0.48f);
            rifle.transform.localRotation = Quaternion.Euler(0f, -3f, 0f);

            GameObject torch = PrefabUtility.InstantiatePrefab(LastStandAssetFactory.Flashlight) as GameObject;
            torch.name = "HandTorchViewmodel";
            torch.transform.SetParent(cameraGo.transform, false);
            torch.transform.localPosition = new Vector3(-0.31f, -0.29f, 0.42f);
            torch.transform.localRotation = Quaternion.Euler(2f, 2f, 0f);
            controller.flashlightRoot = torch.transform;
            controller.flashlight = torch.transform.Find("HandFlashlight")?.GetComponent<Light>();

            GameObject bloodBurst = PrefabUtility.InstantiatePrefab(LastStandAssetFactory.BloodBurst) as GameObject;
            bloodBurst.name = "BloodBurstFX";
            bloodBurst.transform.SetParent(parent, false);

            weapon = player.AddComponent<WeaponController>();
            weapon.fpsCamera = camera;
            weapon.player = controller;
            weapon.weaponRoot = rifle.transform;
            weapon.muzzle = rifle.transform.Find("Muzzle");
            weapon.muzzleLight = rifle.transform.Find("Muzzle/MuzzleLight")?.GetComponent<Light>();
            weapon.muzzleFlash = rifle.transform.Find("Muzzle/MuzzleFlash")?.GetComponent<ParticleSystem>();
            weapon.impactPrefab = LastStandAssetFactory.Impact;
            weapon.bloodBurst = bloodBurst.GetComponent<ParticleSystem>();
            weapon.hitMask = ~(1 << 2);
            controller.weapon = weapon;
            controller.weaponAnchor = rifle.transform;
        }

        static AudioManager CreateAudioManager(Transform parent)
        {
            GameObject go = new GameObject("AudioDirector");
            go.transform.SetParent(parent, false);

            AudioSource ambient = go.AddComponent<AudioSource>();
            AudioSource home = go.AddComponent<AudioSource>();
            AudioSource sfx = go.AddComponent<AudioSource>();
            AudioSource ui = go.AddComponent<AudioSource>();

            AudioManager manager = go.AddComponent<AudioManager>();
            manager.ambientSource = ambient;
            manager.homeSource = home;
            manager.sfxSource = sfx;
            manager.uiSource = ui;
            manager.heartbeat = LastStandAssetFactory.Heartbeat;
            manager.growl = LastStandAssetFactory.Growl;
            manager.stinger = LastStandAssetFactory.Stinger;
            manager.ambientDrone = LastStandAssetFactory.AmbientDrone;
            manager.gunshot = LastStandAssetFactory.Gunshot;
            manager.reload = LastStandAssetFactory.Reload;
            manager.fleshHit = LastStandAssetFactory.FleshHit;
            manager.footstep = LastStandAssetFactory.Footstep;
            manager.zombieAttack = LastStandAssetFactory.ZombieAttack;
            manager.pickup = LastStandAssetFactory.Pickup;
            manager.uiClick = LastStandAssetFactory.UiClick;
            manager.wind = LastStandAssetFactory.Wind;
            manager.doorCreak = LastStandAssetFactory.DoorCreak;
            manager.thunder = LastStandAssetFactory.Thunder;
            return manager;
        }

        static AssetSlots CreateAssetSlots(Transform parent)
        {
            GameObject go = new GameObject("AssetSwapSlots");
            go.transform.SetParent(parent, false);
            AssetSlots slots = go.AddComponent<AssetSlots>();
            slots.regularZombiePrefab = LastStandAssetFactory.ZombieRegular;
            slots.runnerZombiePrefab = LastStandAssetFactory.ZombieRunner;
            slots.bruteZombiePrefab = LastStandAssetFactory.ZombieBrute;
            slots.femaleZombiePrefab = LastStandAssetFactory.ZombieFemale;
            slots.rifleViewModelPrefab = LastStandAssetFactory.Rifle;
            slots.flashlightPrefab = LastStandAssetFactory.Flashlight;
            slots.concreteMaterial = LastStandAssetFactory.Concrete;
            slots.rustMaterial = LastStandAssetFactory.Rust;
            slots.metalMaterial = LastStandAssetFactory.Metal;
            slots.woodMaterial = LastStandAssetFactory.Wood;
            slots.clothMaterial = LastStandAssetFactory.Cloth;
            slots.skinMaterial = LastStandAssetFactory.Skin;
            slots.bloodMaterial = LastStandAssetFactory.Blood;
            slots.stoneMaterial = LastStandAssetFactory.Stone;
            slots.mudMaterial = LastStandAssetFactory.Mud;
            slots.mossMaterial = LastStandAssetFactory.Moss;
            slots.heartbeat = LastStandAssetFactory.Heartbeat;
            slots.growl = LastStandAssetFactory.Growl;
            slots.stinger = LastStandAssetFactory.Stinger;
            slots.ambientDrone = LastStandAssetFactory.AmbientDrone;
            slots.gunshot = LastStandAssetFactory.Gunshot;
            slots.reload = LastStandAssetFactory.Reload;
            slots.fleshHit = LastStandAssetFactory.FleshHit;
            slots.footstep = LastStandAssetFactory.Footstep;
            slots.zombieAttack = LastStandAssetFactory.ZombieAttack;
            slots.pickup = LastStandAssetFactory.Pickup;
            slots.uiClick = LastStandAssetFactory.UiClick;
            slots.wind = LastStandAssetFactory.Wind;
            slots.doorCreak = LastStandAssetFactory.DoorCreak;
            slots.thunder = LastStandAssetFactory.Thunder;
            return slots;
        }

        static Pickup[] CreatePickups(Transform parent)
        {
            GameObject root = new GameObject("Pickups");
            root.transform.SetParent(parent, false);

            Pickup[] pickups = new Pickup[3];
            Vector3[] positions = { new Vector3(-9.5f, 0.45f, 1f), new Vector3(9.5f, 0.45f, 6f), new Vector3(0f, 0.45f, 12f) };
            GameObject[] prefabs = { LastStandAssetFactory.HealthPickup, LastStandAssetFactory.AmmoPickup, LastStandAssetFactory.HealthPickup };

            for (int i = 0; i < pickups.Length; i++)
            {
                GameObject instance = PrefabUtility.InstantiatePrefab(prefabs[i]) as GameObject;
                instance.name = (i == 1 ? "AmmoPickup_" : "MedkitPickup_") + (i + 1);
                instance.transform.SetParent(root.transform, false);
                instance.transform.position = positions[i];
                pickups[i] = instance.GetComponent<Pickup>();
            }
            return pickups;
        }

        // ------------------------------------------------------- optional mansion chapter

        /// <summary>
        /// Builds the post-SURVIVOR chapter far beyond the player camera far plane so it can
        /// stay active (and keep its NavMeshData) without appearing in the warehouse game.
        /// </summary>
        static MansionChapter CreateChapter(Transform parent, AudioManager audio)
        {
            GameObject controllerGo = new GameObject("MansionChapter");
            controllerGo.transform.SetParent(parent, false);
            MansionChapter chapter = controllerGo.AddComponent<MansionChapter>();
            chapter.audioManager = audio;
            chapter.foyerKillsRequired = 10;
            chapter.spawnDelay = 2.4f;

            GameObject root = new GameObject("MANSION_CHAPTER");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(300f, 0f, 0f);
            chapter.root = root;

            List<ChapterInteractable> interactions = new List<ChapterInteractable>();
            List<Pickup> chapterPickups = new List<Pickup>();
            List<Light> powered = new List<Light>();

            chapter.foyerStart = ChapterPoint(root.transform, "ChapterPlayerStart", new Vector3(0f, 0.05f, -7f));
            chapter.cellarArrival = ChapterPoint(root.transform, "CellarArrival", new Vector3(0f, 0.05f, 13f));
            chapter.upperArrival = ChapterPoint(root.transform, "UpperArrival", new Vector3(0f, 4.05f, 42f));
            chapter.garageArrival = ChapterPoint(root.transform, "GarageArrival", new Vector3(-19.5f, 0.05f, -5f));

            // ---- foyer -------------------------------------------------------------
            CreateBox(root.transform, "FoyerFloor", new Vector3(0f, -0.1f, 0f), new Vector3(22f, 0.2f, 20f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "FoyerCeiling", new Vector3(0f, 5.4f, 0f), new Vector3(22f, 0.3f, 20f), LastStandAssetFactory.ConcreteDark, false);
            CreateBox(root.transform, "FoyerWall_S", new Vector3(0f, 2.5f, -10f), new Vector3(22f, 5f, 0.4f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "FoyerWall_N_L", new Vector3(-7f, 2.5f, 10f), new Vector3(8f, 5f, 0.4f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "FoyerWall_N_R", new Vector3(7f, 2.5f, 10f), new Vector3(8f, 5f, 0.4f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "FoyerLintel_N", new Vector3(0f, 4.2f, 10f), new Vector3(4f, 1.6f, 0.4f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "FoyerWall_W_N", new Vector3(-11f, 2.5f, 3.5f), new Vector3(0.4f, 5f, 13f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "FoyerWall_W_S", new Vector3(-11f, 2.5f, -8.5f), new Vector3(0.4f, 5f, 3f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "FoyerWall_E", new Vector3(11f, 2.5f, 0f), new Vector3(0.4f, 5f, 20f), LastStandAssetFactory.Stone, true);

            for (int i = -2; i <= 2; i++)
            {
                CreateBox(root.transform, "FoyerColumn_" + i, new Vector3(i * 4f, 2.4f, 2f), new Vector3(0.5f, 4.8f, 0.5f), LastStandAssetFactory.StoneTrim, true);
                CreateBox(root.transform, "FoyerWallCourse_" + i, new Vector3(0f, 0.9f + i * 0.8f, 9.76f), new Vector3(21f, 0.08f, 0.08f), LastStandAssetFactory.StoneTrim, false);
            }
            CreateDamagedFurniture(root.transform, new Vector3(4f, 0f, -3f));
            CreateDamagedFurniture(root.transform, new Vector3(-4f, 0f, 6f));
            ChapterBlood(root.transform, new Vector3(2f, 0.015f, 3f), new Vector3(2.4f, 0.02f, 1.5f), 18f, false);
            ChapterBlood(root.transform, new Vector3(-5f, 0.016f, -2f), new Vector3(1.6f, 0.02f, 1.1f), -32f, true);
            CreateChapterLamp(root.transform, "FoyerLamp_L", new Vector3(-6f, 4.3f, -4f), new Color(1f, 0.68f, 0.34f), 3.8f, 12f, null);
            CreateChapterLamp(root.transform, "FoyerLamp_R", new Vector3(6f, 4.3f, 4f), new Color(0.72f, 0.78f, 0.82f), 3.2f, 12f, null);

            // Cabinet and rusty cellar key.
            CreateBox(root.transform, "KeyCabinet", new Vector3(-8f, 0.7f, -3f), new Vector3(2.2f, 1.4f, 0.9f), LastStandAssetFactory.Wood, true);
            CreateBox(root.transform, "KeyCabinetDoor", new Vector3(-8f, 0.75f, -2.53f), new Vector3(1.9f, 1.2f, 0.08f), LastStandAssetFactory.Rust, false);
            GameObject keyVisual = new GameObject("CellarKeyVisual");
            keyVisual.transform.SetParent(root.transform, false);
            keyVisual.transform.localPosition = new Vector3(-8f, 1.52f, -3f);
            CreateBox(keyVisual.transform, "Shaft", Vector3.zero, new Vector3(0.5f, 0.07f, 0.07f), LastStandAssetFactory.Metal, false);
            GameObject bow = CreateCylinder(keyVisual.transform, "Bow", new Vector3(-0.28f, 0f, 0f), new Vector3(0.16f, 0.04f, 0.16f), LastStandAssetFactory.Metal, false);
            bow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ChapterInteractable cellarKey = CreateChapterItem(root.transform, "CellarKeyInteract", ChapterInteraction.CellarKey, keyVisual.transform.localPosition, 3.6f);
            cellarKey.visualRoot = keyVisual;
            interactions.Add(cellarKey);

            ChapterInteractable cellarDoor = CreateChapterDoor(root.transform, "CellarDoor", ChapterInteraction.CellarDoor, new Vector3(0f, 0.05f, 10f), 0f);
            interactions.Add(cellarDoor);

            // ---- cellar corridor and cellar ----------------------------------------
            CreateBox(root.transform, "CellarCorridorFloor", new Vector3(0f, -0.1f, 18f), new Vector3(8f, 0.2f, 18f), LastStandAssetFactory.Concrete, true);
            CreateBox(root.transform, "CellarCorridorCeiling", new Vector3(0f, 4.5f, 18f), new Vector3(8f, 0.3f, 18f), LastStandAssetFactory.ConcreteDark, false);
            CreateBox(root.transform, "CellarCorridor_W", new Vector3(-4.2f, 2.2f, 18f), new Vector3(0.4f, 4.4f, 18f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "CellarCorridor_E", new Vector3(4.2f, 2.2f, 18f), new Vector3(0.4f, 4.4f, 18f), LastStandAssetFactory.Stone, true);
            for (int i = 0; i < 4; i++)
                CreateBox(root.transform, "CellarArch_" + i, new Vector3(0f, 3.9f, 12f + i * 4f), new Vector3(8f, 0.22f, 0.35f), LastStandAssetFactory.StoneTrim, false);
            CreateChapterLamp(root.transform, "CellarCorridorLamp", new Vector3(0f, 3.8f, 16f), new Color(1f, 0.6f, 0.28f), 2.6f, 9f, null);

            CreateBox(root.transform, "CellarFloor", new Vector3(0f, -0.1f, 30f), new Vector3(18f, 0.2f, 16f), LastStandAssetFactory.Concrete, true);
            CreateBox(root.transform, "CellarCeiling", new Vector3(0f, 4.6f, 30f), new Vector3(18f, 0.3f, 16f), LastStandAssetFactory.ConcreteDark, false);
            CreateBox(root.transform, "CellarWall_S_L", new Vector3(-6.5f, 2.2f, 22f), new Vector3(5f, 4.4f, 0.4f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "CellarWall_S_R", new Vector3(6.5f, 2.2f, 22f), new Vector3(5f, 4.4f, 0.4f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "CellarWall_N_L", new Vector3(-6f, 2.2f, 38f), new Vector3(6f, 4.4f, 0.4f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "CellarWall_N_R", new Vector3(6f, 2.2f, 38f), new Vector3(6f, 4.4f, 0.4f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "CellarWall_W", new Vector3(-9f, 2.2f, 30f), new Vector3(0.4f, 4.4f, 16f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "CellarWall_E", new Vector3(9f, 2.2f, 30f), new Vector3(0.4f, 4.4f, 16f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "FuseBench", new Vector3(0f, 0.6f, 34f), new Vector3(3.2f, 1.2f, 1.2f), LastStandAssetFactory.Wood, true);
            CreateBox(root.transform, "FuseBenchVice", new Vector3(-0.9f, 1.35f, 34f), new Vector3(0.5f, 0.35f, 0.5f), LastStandAssetFactory.Rust, false);
            ChapterBlood(root.transform, new Vector3(-3f, 0.016f, 28f), new Vector3(2f, 0.02f, 1.4f), 42f, false);
            ChapterBlood(root.transform, new Vector3(4f, 0.016f, 33f), new Vector3(1.4f, 0.02f, 2.2f), -12f, true);
            CreateChapterLamp(root.transform, "CellarStairLamp", new Vector3(0f, 4f, 36f), new Color(1f, 0.7f, 0.38f), 3f, 10f, powered);

            GameObject fuseVisual = new GameObject("FuseVisual");
            fuseVisual.transform.SetParent(root.transform, false);
            fuseVisual.transform.localPosition = new Vector3(0f, 1.38f, 34f);
            CreateCylinder(fuseVisual.transform, "GlassBody", Vector3.zero, new Vector3(0.13f, 0.34f, 0.13f), LastStandAssetFactory.Glass, false);
            CreateBox(fuseVisual.transform, "MetalCap", new Vector3(0f, 0.38f, 0f), new Vector3(0.24f, 0.12f, 0.24f), LastStandAssetFactory.Metal, false);
            ChapterInteractable fuse = CreateChapterItem(root.transform, "FuseInteract", ChapterInteraction.Fuse, fuseVisual.transform.localPosition, 3.6f);
            fuse.visualRoot = fuseVisual;
            interactions.Add(fuse);

            // Ramp into the upper floor: 4 m rise over 8 m, inside NavMeshAgent slope limits.
            GameObject ramp = CreateBox(root.transform, "StairRamp", new Vector3(0f, 2f, 37f), new Vector3(5f, 0.3f, 8f), LastStandAssetFactory.ConcreteDark, true);
            ramp.transform.localRotation = Quaternion.Euler(-26.565f, 0f, 0f);
            CreateBox(root.transform, "RampRail_L", new Vector3(-2.6f, 2.2f, 37f), new Vector3(0.16f, 0.16f, 8f), LastStandAssetFactory.Rust, false);
            CreateBox(root.transform, "RampRail_R", new Vector3(2.6f, 2.2f, 37f), new Vector3(0.16f, 0.16f, 8f), LastStandAssetFactory.Rust, false);

            // ---- upper floor -------------------------------------------------------
            CreateBox(root.transform, "UpperFloor", new Vector3(0f, 3.9f, 48f), new Vector3(18f, 0.2f, 16f), LastStandAssetFactory.Wood, true);
            CreateBox(root.transform, "UpperCeiling", new Vector3(0f, 9.2f, 48f), new Vector3(18f, 0.3f, 16f), LastStandAssetFactory.ConcreteDark, false);
            CreateBox(root.transform, "UpperWall_S_L", new Vector3(-6f, 6.5f, 40f), new Vector3(6f, 5.2f, 0.4f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "UpperWall_S_R", new Vector3(6f, 6.5f, 40f), new Vector3(6f, 5.2f, 0.4f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "UpperWall_N", new Vector3(0f, 6.5f, 56f), new Vector3(18f, 5.2f, 0.4f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "UpperWall_W", new Vector3(-9f, 6.5f, 48f), new Vector3(0.4f, 5.2f, 16f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "UpperWall_E", new Vector3(9f, 6.5f, 48f), new Vector3(0.4f, 5.2f, 16f), LastStandAssetFactory.Stone, true);
            for (int i = 0; i < 3; i++)
            {
                CreateBox(root.transform, "UpperBeam_" + i, new Vector3(0f, 8.8f, 44f + i * 5f), new Vector3(18f, 0.28f, 0.35f), LastStandAssetFactory.BarkDark, false);
                CreateBox(root.transform, "UpperPanel_" + i, new Vector3(-7.5f, 6f, 44f + i * 5f), new Vector3(1.6f, 2.2f, 0.12f), LastStandAssetFactory.LampGlow, false);
            }
            CreateDamagedFurniture(root.transform, new Vector3(-5f, 4f, 50f));
            ChapterBlood(root.transform, new Vector3(0f, 4.015f, 46f), new Vector3(2.2f, 0.02f, 1.6f), 24f, true);
            CreateChapterLamp(root.transform, "UpperLamp_L", new Vector3(-5f, 7.8f, 45f), new Color(1f, 0.7f, 0.36f), 3.4f, 11f, powered);
            CreateChapterLamp(root.transform, "UpperLamp_R", new Vector3(5f, 7.8f, 51f), new Color(0.74f, 0.8f, 0.84f), 3f, 11f, powered);

            CreateBox(root.transform, "CarKeyDesk", new Vector3(5f, 4.55f, 52f), new Vector3(2.6f, 1.1f, 1.1f), LastStandAssetFactory.Wood, true);
            GameObject carKeyVisual = new GameObject("CarKeyVisual");
            carKeyVisual.transform.SetParent(root.transform, false);
            carKeyVisual.transform.localPosition = new Vector3(5f, 5.22f, 52f);
            CreateBox(carKeyVisual.transform, "Fob", Vector3.zero, new Vector3(0.38f, 0.08f, 0.16f), LastStandAssetFactory.Metal, false);
            CreateBox(carKeyVisual.transform, "Blade", new Vector3(0.25f, 0f, 0f), new Vector3(0.22f, 0.04f, 0.07f), LastStandAssetFactory.RifleMetal, false);
            ChapterInteractable carKey = CreateChapterItem(root.transform, "CarKeyInteract", ChapterInteraction.CarKey, carKeyVisual.transform.localPosition, 3.6f);
            carKey.visualRoot = carKeyVisual;
            interactions.Add(carKey);

            // ---- garage ------------------------------------------------------------
            ChapterInteractable garageDoor = CreateChapterDoor(root.transform, "GarageDoor", ChapterInteraction.GarageDoor, new Vector3(-11f, 0.05f, -5f), 90f);
            interactions.Add(garageDoor);

            CreateBox(root.transform, "GarageFloor", new Vector3(-19f, -0.1f, -5f), new Vector3(16f, 0.2f, 14f), LastStandAssetFactory.Concrete, true);
            CreateBox(root.transform, "GarageCeiling", new Vector3(-19f, 4.6f, -5f), new Vector3(16f, 0.3f, 14f), LastStandAssetFactory.ConcreteDark, false);
            CreateBox(root.transform, "GarageWall_E_N", new Vector3(-11f, 2.2f, 2.5f), new Vector3(0.4f, 4.4f, 5f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "GarageWall_E_S", new Vector3(-11f, 2.2f, -9.5f), new Vector3(0.4f, 4.4f, 5f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "GarageWall_W", new Vector3(-27f, 2.2f, -5f), new Vector3(0.4f, 4.4f, 14f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "GarageWall_N", new Vector3(-19f, 2.2f, 2f), new Vector3(16f, 4.4f, 0.4f), LastStandAssetFactory.Stone, true);
            CreateBox(root.transform, "GarageWall_S", new Vector3(-19f, 2.2f, -12f), new Vector3(16f, 4.4f, 0.4f), LastStandAssetFactory.Stone, true);
            for (int i = 0; i < 3; i++)
                CreateBox(root.transform, "GarageBeam_" + i, new Vector3(-24f + i * 5f, 4.1f, -5f), new Vector3(0.25f, 0.25f, 14f), LastStandAssetFactory.Rust, false);
            ChapterBlood(root.transform, new Vector3(-16f, 0.016f, -8f), new Vector3(1.8f, 0.02f, 1.2f), -18f, false);
            CreateChapterLamp(root.transform, "GarageLamp", new Vector3(-19f, 3.8f, -5f), new Color(1f, 0.72f, 0.35f), 3.4f, 12f, powered);

            GameObject car = new GameObject("AbandonedCar");
            car.transform.SetParent(root.transform, false);
            car.transform.localPosition = new Vector3(-22f, 0.12f, -5f);
            car.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            CreateBox(car.transform, "CarBody", Vector3.zero, new Vector3(4.4f, 1.1f, 2f), LastStandAssetFactory.Rust, true);
            CreateBox(car.transform, "CarCabin", new Vector3(-0.2f, 0.95f, 0f), new Vector3(2.4f, 0.8f, 1.75f), LastStandAssetFactory.Glass, false);
            CreateBox(car.transform, "CarBumper", new Vector3(2.25f, -0.2f, 0f), new Vector3(0.25f, 0.25f, 2.1f), LastStandAssetFactory.Metal, false);
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    GameObject wheel = CreateCylinder(car.transform, "Wheel", new Vector3(x * 1.5f, -0.45f, z * 1.02f), new Vector3(0.36f, 0.16f, 0.36f), LastStandAssetFactory.RifleRubber, false);
                    wheel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
            }
            ChapterInteractable carInteract = CreateChapterItem(root.transform, "CarInteract", ChapterInteraction.Car, new Vector3(-19.8f, 1f, -5f), 4f);
            interactions.Add(carInteract);

            // ---- spawn points ------------------------------------------------------
            Vector3[] foyer =
            {
                new Vector3(-7f, 0.05f, -5f), new Vector3(7f, 0.05f, -5f),
                new Vector3(-8f, 0.05f, 2f), new Vector3(8f, 0.05f, 2f),
                new Vector3(-5f, 0.05f, 7f), new Vector3(5f, 0.05f, 7f),
                new Vector3(-2f, 0.05f, 4f), new Vector3(2f, 0.05f, 4f),
                new Vector3(-6f, 0.05f, -1f), new Vector3(6f, 0.05f, -1f)
            };
            chapter.foyerSpawns = ChapterPoints(root.transform, "FoyerSpawn", foyer);
            chapter.followerSpawns = ChapterPoints(root.transform, "FollowerSpawn", new[]
            {
                new Vector3(0f, 0.05f, 12f), new Vector3(2f, 0.05f, 15f)
            });
            chapter.cellarSpawns = ChapterPoints(root.transform, "CellarSpawn", new[]
            {
                new Vector3(-6f, 0.05f, 28f), new Vector3(6f, 0.05f, 32f), new Vector3(0f, 0.05f, 36f)
            });
            chapter.upperSpawns = ChapterPoints(root.transform, "UpperSpawn", new[]
            {
                new Vector3(-5f, 4.05f, 46f), new Vector3(5f, 4.05f, 48f), new Vector3(0f, 4.05f, 53f)
            });
            chapter.garageSpawns = ChapterPoints(root.transform, "GarageSpawn", new[]
            {
                new Vector3(-16f, 0.05f, -8f), new Vector3(-17f, 0.05f, -2f)
            });

            // ---- supplies ----------------------------------------------------------
            GameObject suppliesRoot = new GameObject("ChapterPickups");
            suppliesRoot.transform.SetParent(root.transform, false);
            Vector3[] supplyPositions =
            {
                new Vector3(-6f, 0.45f, 28f), new Vector3(6f, 0.45f, 32f),
                new Vector3(-4f, 4.45f, 48f), new Vector3(-16f, 0.45f, -5f)
            };
            GameObject[] supplyPrefabs =
            {
                LastStandAssetFactory.HealthPickup, LastStandAssetFactory.AmmoPickup,
                LastStandAssetFactory.AmmoPickup, LastStandAssetFactory.HealthPickup
            };
            for (int i = 0; i < supplyPositions.Length; i++)
            {
                GameObject instance = PrefabUtility.InstantiatePrefab(supplyPrefabs[i]) as GameObject;
                instance.name = "ChapterSupply_" + (i + 1);
                instance.transform.SetParent(suppliesRoot.transform, false);
                instance.transform.localPosition = supplyPositions[i];
                chapterPickups.Add(instance.GetComponent<Pickup>());
            }

            chapter.interactables = interactions.ToArray();
            chapter.chapterPickups = chapterPickups.ToArray();
            chapter.poweredLights = powered.ToArray();
            return chapter;
        }

        static Transform ChapterPoint(Transform parent, string name, Vector3 localPosition)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            return go.transform;
        }

        static Transform[] ChapterPoints(Transform parent, string prefix, Vector3[] positions)
        {
            Transform[] points = new Transform[positions.Length];
            for (int i = 0; i < positions.Length; i++)
                points[i] = ChapterPoint(parent, prefix + "_" + i.ToString("00"), positions[i]);
            return points;
        }

        static ChapterInteractable CreateChapterItem(Transform parent, string name, ChapterInteraction kind, Vector3 localPosition, float radius)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            ChapterInteractable item = go.AddComponent<ChapterInteractable>();
            item.kind = kind;
            item.interactRadius = radius;
            return item;
        }

        static ChapterInteractable CreateChapterDoor(Transform parent, string name, ChapterInteraction kind, Vector3 localPosition, float yaw)
        {
            GameObject doorGo = new GameObject(name);
            doorGo.transform.SetParent(parent, false);
            doorGo.transform.localPosition = localPosition;
            doorGo.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            ChapterInteractable door = doorGo.AddComponent<ChapterInteractable>();
            door.kind = kind;
            door.interactRadius = 4.8f;
            door.openAngle = -105f;
            door.openDuration = 3.2f;

            GameObject pivot = new GameObject("DoorPivot");
            pivot.transform.SetParent(doorGo.transform, false);
            pivot.transform.localPosition = new Vector3(-1.8f, 0f, 0f);
            door.doorPivot = pivot.transform;

            GameObject leaf = CreateBox(pivot.transform, "DoorLeaf", new Vector3(1.8f, 2.2f, 0f),
                new Vector3(3.6f, 4.4f, 0.24f), LastStandAssetFactory.Wood, false);
            BoxCollider blocker = leaf.AddComponent<BoxCollider>();
            door.blockers = new[] { blocker };
            door.SetCollision(false);

            for (int p = 0; p < 2; p++)
                CreateBox(pivot.transform, "CarvedPanel_" + p, new Vector3(1.8f, 1.3f + p * 1.8f, -0.14f),
                    new Vector3(2.7f, 1.2f, 0.05f), LastStandAssetFactory.Roof, false);
            CreatePrimitive(pivot.transform, "IronHandle", PrimitiveType.Sphere, new Vector3(3.2f, 2.2f, -0.19f),
                new Vector3(0.16f, 0.16f, 0.12f), LastStandAssetFactory.Metal, false);
            return door;
        }

        static Light CreateChapterLamp(Transform parent, string name, Vector3 localPosition, Color color,
            float intensity, float range, List<Light> powered)
        {
            GameObject lamp = new GameObject(name);
            lamp.transform.SetParent(parent, false);
            lamp.transform.localPosition = localPosition;
            CreatePrimitive(lamp.transform, "Glow", PrimitiveType.Sphere, Vector3.zero,
                new Vector3(0.22f, 0.22f, 0.22f), LastStandAssetFactory.LampGlow, false);

            Light light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.72f;
            light.shadowBias = 0.04f;

            FlickerLight flicker = lamp.AddComponent<FlickerLight>();
            flicker.target = light;
            flicker.baseIntensity = intensity;
            flicker.noiseAmount = 0.22f;
            flicker.blackoutChance = 0.01f;

            if (powered != null) powered.Add(light);
            return light;
        }

        static void ChapterBlood(Transform parent, Vector3 localPosition, Vector3 scale, float yaw, bool fresh)
        {
            GameObject stain = CreateBox(parent, "ChapterBloodStain", localPosition, scale,
                fresh ? LastStandAssetFactory.BloodFresh : LastStandAssetFactory.Blood, false);
            stain.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        static void EnableChapterDoorCollision(MansionChapter chapter)
        {
            if (chapter.interactables == null)
                return;
            foreach (ChapterInteractable item in chapter.interactables)
            {
                if (item == null) continue;
                if (item.kind == ChapterInteraction.CellarDoor || item.kind == ChapterInteraction.GarageDoor)
                    item.SetCollision(true);
            }
        }

        static WaveDefinition[] CreateWaves()
        {
            return new[]
            {
                new WaveDefinition
                {
                    label = "FIRST CONTACT", shamblers = 3, runners = 0, brutes = 0, females = 0,
                    spawnInterval = 2.0f, speedMultiplier = 1.0f, healthMultiplier = 1.0f
                },
                new WaveDefinition
                {
                    label = "THEY HEARD YOU", shamblers = 3, runners = 2, brutes = 0, females = 0,
                    spawnInterval = 1.35f, speedMultiplier = 1.14f, healthMultiplier = 1.05f
                },
                new WaveDefinition
                {
                    label = "LAST STAND", shamblers = 4, runners = 3, brutes = 2, females = 1,
                    spawnInterval = 0.95f, speedMultiplier = 1.28f, healthMultiplier = 1.18f
                }
            };
        }

        static void BakeNavigation(GameObject environment)
        {
            NavMeshSurface surface = environment.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.defaultArea = 0;
            surface.BuildNavMesh();
        }

        // ------------------------------------------------------------------- UI

        static void CreateUI(GameManager gameManager, PlayerController player, WeaponController weapon, AudioManager audio,
            out UIManager uiManager, out HUD hud)
        {
            GameObject canvasGo = new GameObject("UI_Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<InputSystemUIInputModule>();

            TMP_FontAsset font = LastStandAssetFactory.Font;
            Color bone = new Color(0.83f, 0.82f, 0.76f);
            Color dimBone = new Color(0.55f, 0.56f, 0.52f);
            Color blood = new Color(0.55f, 0.1f, 0.075f);

            // Fade overlay (0.3 s palette transition on every state change).
            GameObject fadeGo = CreateImage(canvasGo.transform, "FadeOverlay", new Color(0.05f, 0.02f, 0.015f, 1f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            CanvasGroup fadeGroup = fadeGo.AddComponent<CanvasGroup>();
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = false;
            fadeGo.SetActive(false);

            // HUD.
            GameObject hudRoot = new GameObject("HUD");
            hudRoot.transform.SetParent(canvasGo.transform, false);
            RectTransform hudRect = hudRoot.AddComponent<RectTransform>();
            Stretch(hudRect);
            hud = hudRoot.AddComponent<HUD>();
            hud.root = hudRoot;

            GameObject vignetteGo = CreateImage(hudRoot.transform, "DamageVignette", new Color(0.5f, 0.04f, 0.03f, 0f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image vignette = vignetteGo.GetComponent<Image>();
            vignette.sprite = LastStandAssetFactory.VignetteSprite;
            vignette.raycastTarget = false;
            hud.damageVignette = vignette;

            // Health cluster: red medical cross and segmented-looking bar, upper left.
            CreateImage(hudRoot.transform, "HealthCrossH", new Color(0.66f, 0.045f, 0.035f, 0.96f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, -52f), new Vector2(36f, 12f));
            CreateImage(hudRoot.transform, "HealthCrossV", new Color(0.66f, 0.045f, 0.035f, 0.96f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, -52f), new Vector2(12f, 36f));
            GameObject healthBarBg = CreateImage(hudRoot.transform, "HealthBar", new Color(0.06f, 0.07f, 0.065f, 0.82f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -52f), new Vector2(300f, 18f));
            GameObject healthFill = CreateImage(healthBarBg.transform, "Fill", new Color(0.62f, 0.052f, 0.04f, 1f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image healthFillImage = healthFill.GetComponent<Image>();
            healthFillImage.type = Image.Type.Filled;
            healthFillImage.fillMethod = Image.FillMethod.Horizontal;
            healthFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            hud.healthBarFill = healthFillImage;

            hud.healthText = CreateText(hudRoot.transform, "Health", "100 / 100",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -78f), new Vector2(300f, 44f), 30f,
                bone, TextAlignmentOptions.Left, font, FontStyles.Bold);
            hud.sprintText = CreateText(hudRoot.transform, "Sprint", "WALK",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -118f), new Vector2(300f, 30f), 20f,
                new Color(0.62f, 0.64f, 0.6f, 0.7f), TextAlignmentOptions.Left, font, FontStyles.Bold);
            hud.torchText = CreateText(hudRoot.transform, "Torch", "F  TORCH  ON",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -150f), new Vector2(300f, 30f), 18f,
                new Color(0.79f, 0.76f, 0.57f, 0.85f), TextAlignmentOptions.Left, font, FontStyles.Bold);

            CreateImage(hudRoot.transform, "AmmoPlate", new Color(0.02f, 0.025f, 0.025f, 0.68f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-54f, 54f), new Vector2(360f, 92f));
            hud.ammoText = CreateText(hudRoot.transform, "Ammo", "30 / 120",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-76f, 54f), new Vector2(316f, 56f), 36f,
                bone, TextAlignmentOptions.Right, font, FontStyles.Bold);
            hud.grenadeText = CreateText(hudRoot.transform, "Grenade", "G  03",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-76f, 112f), new Vector2(240f, 28f), 19f,
                dimBone, TextAlignmentOptions.Right, font, FontStyles.Bold);

            hud.waveText = CreateText(hudRoot.transform, "Wave", "WAVE 00 / 03",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(520f, 54f), 30f, dimBone, TextAlignmentOptions.Center, font, FontStyles.Bold);
            hud.timerText = CreateText(hudRoot.transform, "Timer", "00:00:00",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-130f, -54f), new Vector2(220f, 46f), 28f,
                bone, TextAlignmentOptions.Right, font, FontStyles.Bold);
            hud.killsText = CreateText(hudRoot.transform, "Kills", "KILLS 00",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-130f, -98f), new Vector2(220f, 40f), 21f, dimBone, TextAlignmentOptions.Right, font);
            hud.objectiveText = CreateText(hudRoot.transform, "Objective", "REACH THE MANSION",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 238f), new Vector2(820f, 44f),
                24f, new Color(0.6f, 0.58f, 0.52f), TextAlignmentOptions.Center, font);
            hud.pickupText = CreateText(hudRoot.transform, "Pickup", string.Empty,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -92f), new Vector2(520f, 42f), 26f, Color.clear, TextAlignmentOptions.Center, font, FontStyles.Bold);
            hud.reloadText = CreateText(hudRoot.transform, "Reload", string.Empty,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -138f), new Vector2(520f, 42f), 24f, Color.clear, TextAlignmentOptions.Center, font);
            CreateText(hudRoot.transform, "Crosshair", "+", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(50f, 50f), 30f, new Color(0.72f, 0.76f, 0.72f, 0.75f), TextAlignmentOptions.Center, font);
            hud.hitmarkerText = CreateText(hudRoot.transform, "Hitmarker", "x", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(50f, 50f), 38f, new Color(0.86f, 0.9f, 0.88f, 0f), TextAlignmentOptions.Center, font, FontStyles.Bold);

            // Bottom-centre door prompt.
            GameObject promptBox = CreateImage(hudRoot.transform, "InteractPrompt", new Color(0.025f, 0.03f, 0.028f, 0.86f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 158f), new Vector2(560f, 68f));
            hud.interactPromptBox = promptBox;
            hud.interactText = CreateText(promptBox.transform, "PromptText", "Press E to Open Door",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 25f, bone, TextAlignmentOptions.Center, font, FontStyles.Bold);
            promptBox.SetActive(false);

            hudRoot.SetActive(false);

            uiManager = canvasGo.AddComponent<UIManager>();
            UIManager ui = uiManager;
            ui.gameManager = gameManager;
            ui.fadeOverlay = fadeGroup;
            ui.fadeImage = fadeGo.GetComponent<Image>();

            // HUD pause / skip buttons. Persistent listeners keep them alive in players.
            GameObject pauseGo = CreateImage(hudRoot.transform, "Button_PAUSE", new Color(0.04f, 0.045f, 0.045f, 0.88f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-42f, -42f), new Vector2(64f, 64f));
            pauseGo.GetComponent<Image>().raycastTarget = true;
            Button pauseButton = pauseGo.AddComponent<Button>();
            UnityEventTools.AddPersistentListener(pauseButton.onClick, ui.PauseGame);
            CreateText(pauseGo.transform, "Label", "II", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                27f, bone, TextAlignmentOptions.Center, font, FontStyles.Bold);
            hud.pauseButton = pauseGo;

            GameObject skipGo = CreateImage(hudRoot.transform, "Button_SKIP", new Color(0.05f, 0.055f, 0.05f, 0.88f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-126f, -144f), new Vector2(140f, 52f));
            skipGo.GetComponent<Image>().raycastTarget = true;
            Button skipButton = skipGo.AddComponent<Button>();
            UnityEventTools.AddPersistentListener(skipButton.onClick, ui.SkipApproach);
            CreateText(skipGo.transform, "Label", "SKIP", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                21f, dimBone, TextAlignmentOptions.Center, font, FontStyles.Bold);
            hud.skipButton = skipGo;
            skipGo.SetActive(false);

            // HUD stays clean: keyboard/mouse only. No floating FIRE/RUN/joystick buttons.

            // Home.
            GameObject home = CreatePanel(canvasGo.transform, "HomePanel", new Color(0f, 0f, 0f, 0.38f));
            uiManager.homePanel = home;
            TextMeshProUGUI title = CreateText(home.transform, "Title", "LAST STAND", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 250f), new Vector2(1200f, 190f), 118f, bone, TextAlignmentOptions.Center, font, FontStyles.Bold);
            title.characterSpacing = 15f;
            FlickerText flicker = home.AddComponent<FlickerText>();
            flicker.target = title;
            flicker.baseColor = bone;
            flicker.dimColor = new Color(0.25f, 0.23f, 0.21f, 0.7f);

            CreateText(home.transform, "Subtitle", "THE WAREHOUSE IS NOT EMPTY", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 158f), new Vector2(900f, 44f), 24f, dimBone, TextAlignmentOptions.Center, font);

            TextMeshProUGUI pressKey = CreateText(home.transform, "PressKey", "CLICK START TO SURVIVE", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 86f), new Vector2(900f, 46f), 28f, new Color(0.78f, 0.74f, 0.66f, 0.8f), TextAlignmentOptions.Center, font, FontStyles.Bold);
            pressKey.characterSpacing = 5f;
            PulseText pulse = pressKey.gameObject.AddComponent<PulseText>();
            pulse.target = pressKey;

            CreateButton(home.transform, "START", new Vector2(0f, -18f), bone, font, ui.StartGame);
            CreateButton(home.transform, "SETTINGS", new Vector2(0f, -108f), dimBone, font, ui.OpenSettings);
            CreateButton(home.transform, "QUIT", new Vector2(0f, -198f), dimBone, font, ui.QuitGame);

            // Settings.
            GameObject settings = CreatePanel(canvasGo.transform, "SettingsPanel", new Color(0.01f, 0.012f, 0.012f, 0.9f));
            settings.SetActive(false);
            uiManager.settingsPanel = settings;
            CreateText(settings.transform, "SettingsTitle", "SETTINGS", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 250f), new Vector2(700f, 90f), 58f, bone, TextAlignmentOptions.Center, font, FontStyles.Bold);
            uiManager.sensitivityLabel = CreateText(settings.transform, "SensitivityLabel", "MOUSE  0.11", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-290f, 100f), new Vector2(360f, 44f), 26f, dimBone, TextAlignmentOptions.Left, font);
            uiManager.volumeLabel = CreateText(settings.transform, "VolumeLabel", "VOLUME  85%", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-290f, -20f), new Vector2(360f, 44f), 26f, dimBone, TextAlignmentOptions.Left, font);
            uiManager.sensitivitySlider = CreateSlider(settings.transform, "SensitivitySlider", new Vector2(150f, 112f), 0.11f);
            uiManager.volumeSlider = CreateSlider(settings.transform, "VolumeSlider", new Vector2(150f, -8f), 0.85f);
            Button fullscreenButton = CreateButton(settings.transform, "FULLSCREEN  ON", new Vector2(0f, -180f), bone, font, ui.ToggleFullscreen);
            uiManager.fullscreenLabel = fullscreenButton.GetComponentInChildren<TextMeshProUGUI>();
            CreateButton(settings.transform, "BACK", new Vector2(0f, -260f), dimBone, font, ui.CloseSettings);

            // Pause.
            GameObject pause = CreatePanel(canvasGo.transform, "PausePanel", new Color(0.01f, 0.012f, 0.012f, 0.82f));
            pause.SetActive(false);
            uiManager.pausePanel = pause;
            CreateText(pause.transform, "PauseTitle", "PAUSED", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 240f), new Vector2(700f, 100f), 64f, bone, TextAlignmentOptions.Center, font, FontStyles.Bold);
            CreateButton(pause.transform, "RESUME", new Vector2(0f, 40f), bone, font, ui.ResumeGame);
            CreateButton(pause.transform, "SETTINGS", new Vector2(0f, -50f), dimBone, font, ui.OpenSettings);
            CreateButton(pause.transform, "QUIT TO TITLE", new Vector2(0f, -140f), dimBone, font, ui.ReturnHome);

            // Victory.
            GameObject victory = CreatePanel(canvasGo.transform, "VictoryPanel", new Color(0.012f, 0.018f, 0.014f, 0.9f));
            victory.SetActive(false);
            uiManager.victoryPanel = victory;
            uiManager.victoryTitle = CreateText(victory.transform, "VictoryTitle", "SURVIVOR", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 250f), new Vector2(900f, 120f), 76f, bone, TextAlignmentOptions.Center, font, FontStyles.Bold);
            uiManager.victorySubtitle = CreateText(victory.transform, "VictorySub", "DAWN FOUND YOU STILL BREATHING", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 170f), new Vector2(900f, 44f), 24f, dimBone, TextAlignmentOptions.Center, font);
            uiManager.victoryStatsText = CreateText(victory.transform, "VictoryStats", string.Empty, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 55f), new Vector2(600f, 150f), 30f, bone, TextAlignmentOptions.Center, font);
            uiManager.continueButton = CreateButton(victory.transform, "CONTINUE", new Vector2(0f, -45f), bone, font, ui.ContinueChapter).gameObject;
            CreateButton(victory.transform, "RETRY", new Vector2(0f, -145f), dimBone, font, ui.RestartRun);
            CreateButton(victory.transform, "TITLE", new Vector2(0f, -235f), dimBone, font, ui.ReturnHome);

            // Defeat.
            GameObject defeat = CreatePanel(canvasGo.transform, "DefeatPanel", new Color(0.028f, 0.006f, 0.005f, 0.9f));
            defeat.SetActive(false);
            uiManager.defeatPanel = defeat;
            TextMeshProUGUI defeatTitle = CreateText(defeat.transform, "DefeatTitle", "GAME OVER", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 235f), new Vector2(900f, 120f), 76f, blood, TextAlignmentOptions.Center, font, FontStyles.Bold);
            defeatTitle.characterSpacing = 8f;
            CreateText(defeat.transform, "DefeatSub", "THE WAREHOUSE KEEPS WHAT IT TAKES", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 150f), new Vector2(900f, 44f), 24f, dimBone, TextAlignmentOptions.Center, font);
            uiManager.defeatStatsText = CreateText(defeat.transform, "DefeatStats", string.Empty, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 15f), new Vector2(600f, 180f), 32f, bone, TextAlignmentOptions.Center, font);
            CreateButton(defeat.transform, "RETRY", new Vector2(0f, -165f), bone, font, ui.RestartRun);
            CreateButton(defeat.transform, "TITLE", new Vector2(0f, -255f), dimBone, font, ui.ReturnHome);
        }

        static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            GameObject panel = CreateImage(parent, name, color, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return panel;
        }

        static GameObject CreateImage(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return go;
        }

        static TextMeshProUGUI CreateText(Transform parent, string name, string content, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 position, Vector2 size, float fontSize, Color color, TextAlignmentOptions alignment, TMP_FontAsset font, FontStyles style = FontStyles.Normal)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        static Button CreateButton(Transform parent, string label, Vector2 position, Color color, TMP_FontAsset font, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = CreateImage(parent, "Button_" + label.Replace(" ", "_"), new Color(0.045f, 0.05f, 0.047f, 0.88f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(350f, 66f));
            Image image = go.GetComponent<Image>();
            image.raycastTarget = true;
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.16f, 0.17f, 0.16f, 1f);
            colors.highlightedColor = new Color(0.28f, 0.27f, 0.24f, 1f);
            colors.pressedColor = new Color(0.4f, 0.14f, 0.1f, 1f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            UnityEventTools.AddPersistentListener(button.onClick, onClick);

            CreateText(go.transform, "Label", label, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                27f, color, TextAlignmentOptions.Center, font, FontStyles.Bold);
            return button;
        }

        static Slider CreateSlider(Transform parent, string name, Vector2 position, float value)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(340f, 26f);

            GameObject background = CreateImage(go.transform, "Background", new Color(0.1f, 0.11f, 0.105f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            background.GetComponent<Image>().raycastTarget = true;

            GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.25f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.75f);
            fillAreaRect.offsetMin = Vector2.zero;
            fillAreaRect.offsetMax = Vector2.zero;
            GameObject fill = CreateImage(fillArea.transform, "Fill", new Color(0.42f, 0.3f, 0.22f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            GameObject handleArea = new GameObject("HandleArea", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            RectTransform handleAreaRect = handleArea.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(-8f, 0f);
            handleAreaRect.offsetMax = new Vector2(8f, 0f);
            GameObject handle = CreateImage(handleArea.transform, "Handle", new Color(0.76f, 0.72f, 0.64f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20f, 34f));
            handle.GetComponent<Image>().raycastTarget = true;

            Slider slider = go.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = value;
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        // ---------------------------------------------------------------- primitives

        static GameObject CreateBox(Transform parent, string name, Vector3 position, Vector3 scale, Material material, bool collider)
        {
            return CreatePrimitive(parent, name, PrimitiveType.Cube, position, scale, material, collider);
        }

        static GameObject CreateCylinder(Transform parent, string name, Vector3 position, Vector3 scale, Material material, bool collider)
        {
            return CreatePrimitive(parent, name, PrimitiveType.Cylinder, position, scale, material, collider);
        }

        static GameObject CreateMeshObject(Transform parent, string name, Mesh mesh, Vector3 position, Vector3 scale, Material material, bool collider)
        {
            GameObject go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (collider && mesh != null)
            {
                MeshCollider meshCollider = go.AddComponent<MeshCollider>();
                meshCollider.sharedMesh = mesh;
            }
            return go;
        }

        static GameObject CreatePrimitive(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, bool collider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
            Collider col = go.GetComponent<Collider>();
            if (!collider && col != null) UnityEngine.Object.DestroyImmediate(col);
            return go;
        }

        static void CreatePrimitive(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, PrimitiveType unused, bool collider)
        {
            CreatePrimitive(parent, name, type, position, scale, material, collider);
        }

        static void WriteReadme()
        {
            string path = Path.Combine(Application.dataPath, "LastStand", "README.md");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string content =
                "# LAST STAND\n\n" +
                "Playable survival-horror FPS. Build the scene with **Last Stand > Build Playable Scene**.\n\n" +
                "## Flow\n" +
                "START drops you into a playable moonlit jungle road. Walk to the mansion, press E at the\n" +
                "grand wooden door, wait for the slow creak, then walk through the entrance. The approach\n" +
                "clock resets when the warehouse fight begins. SKIP jumps straight to the fight.\n\n" +
                "## Controls\n" +
                "- WASD move, Shift sprint, C / Ctrl crouch\n" +
                "- Mouse look, left click fire, right click aim, R reload, G grenade\n" +
                "- F toggle the handheld torch\n" +
                "- E open the mansion door\n" +
                "- Esc or P pause; the square HUD button also pauses\n" +
                "- Keyboard/mouse only: no FIRE, RUN, joystick or other floating touch buttons\n" +
                "- Settings: FULLSCREEN toggle (saved between runs)\n\n" +
                "## Swapping in realistic assets\n" +
                "Select `SYSTEMS/AssetSwapSlots` and drop in your FBX/GLB prefabs, textures and audio.\n" +
                "Four infected slots are supported: regular, fast/thin, heavy/bulky and female.\n" +
                "Approach slots cover stone, mud, moss, wind, door creak and thunder.\n" +
                "Each slot expects a humanoid root with a capsule collider. If you supply a humanoid Animator Controller,\n" +
                "the procedural placeholder motion is disabled automatically.\n\n" +
                "All existing models, textures and sounds are deliberately placeholder slots. Replace them with\n" +
                "photoreal scanned or hand-authored assets for the final look; no cartoon shading is used.\n\n" +
                "## Waves\n" +
                "1. 3 slow infected\n" +
                "2. 5 faster infected\n" +
                "3. 10 aggressive mixed infected\n\n" +
                "Survive all three waves for SURVIVOR. Death shows GAME OVER with stats and restart.\n";
            File.WriteAllText(path, content);
            AssetDatabase.ImportAsset("Assets/LastStand/README.md", ImportAssetOptions.ForceSynchronousImport);
        }
    }
}
