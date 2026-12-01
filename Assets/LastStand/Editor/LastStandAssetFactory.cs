using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;

namespace LastStand.Editor
{
    /// <summary>
    /// Generates every dependency of the playable scene from code: grimy PBR-ish textures,
    /// synthesized audio, TMP font, URP volume profile and placeholder prefabs.
    /// Replace any of these through AssetSlots without touching gameplay code.
    /// </summary>
    public static class LastStandAssetFactory
    {
        public const string Root = "Assets/LastStand";
        public const string Textures = Root + "/Textures";
        public const string Materials = Root + "/Materials";
        public const string Meshes = Root + "/Meshes";
        public const string Audio = Root + "/Audio/Generated";
        public const string Prefabs = Root + "/Prefabs";
        public const string ZombiePrefabs = Prefabs + "/Zombies";
        public const string UI = Root + "/UI";
        public const string Settings = Root + "/Settings";
        public const string Scenes = Root + "/Scenes";

        public static Material Concrete;
        public static Material ConcreteDark;
        public static Material Rust;
        public static Material Metal;
        public static Material Wood;
        public static Material Cloth;
        public static Material ClothOlive;
        public static Material ClothFemale;
        public static Material Skin;
        public static Material SkinBrute;
        public static Material SkinBruised;
        public static Material EyeSocket;
        public static Material EyeCloud;
        public static Material ScarTissue;
        public static Material TornCloth;
        public static Material Blood;
        public static Material BloodFresh;
        public static Material Bone;
        public static Material BloodParticle;
        public static Material Hair;
        public static Material FlashlightLens;
        public static Material Weapon;
        public static Material Stock;
        public static Material Glove;
        public static Material RifleMetal;
        public static Material RifleWear;
        public static Material RiflePolymer;
        public static Material RifleRubber;
        public static Material RifleLens;
        public static Material RifleDot;
        public static Material Muzzle;
        public static Material Dust;
        public static Material Silhouette;
        public static Material LampGlow;
        public static Material Glass;

        // Mansion approach palette: cold moonlight, wet earth, old stone and warm windows.
        public static Material Stone;
        public static Material Moss;
        public static Material Mud;
        public static Material Ground;
        public static Material Roof;
        public static Material Puddle;
        public static Material Cloud;
        public static Material CloudEdge;
        public static Material MoonGlow;
        public static Material MoonHalo;
        public static Material FogGlow;
        public static Material Bark;
        public static Material BarkDark;
        public static Material LeafDark;
        public static Material LeafLight;
        public static Material StoneTrim;
        public static Material ForestMoss;

        // Procedural meshes give the trees and rocks real silhouettes instead of bare primitives.
        public static Mesh TreeTrunk;
        public static Mesh TreeBranch;
        public static Mesh LeafCluster;
        public static Mesh Rock;

        // Reference-spec palette: gritty male infected, khaki tee, olive jeans, cyan eye glow.
        public static Material SpecSkin;
        public static Material SpecSkinShadow;
        public static Material SpecSkinHighlight;
        public static Material SpecDecayA;
        public static Material SpecDecayB;
        public static Material SpecEyeGlow;
        public static Material SpecMouth;
        public static Material SpecShirt;
        public static Material SpecShirtShadow;
        public static Material SpecStainA;
        public static Material SpecStainB;
        public static Material SpecJeans;
        public static Material SpecJeansShadow;
        public static Material SpecJeansRust;
        public static Material SpecJeansDirt;
        public static Material SpecFeet;
        public static Material SpecFeetDirt;

        public static TMP_FontAsset Font;
        public static VolumeProfile VolumeProfile;
        public static VolumeProfile ApproachVolumeProfile;

        public static AudioClip Heartbeat;
        public static AudioClip Growl;
        public static AudioClip Stinger;
        public static AudioClip AmbientDrone;
        public static AudioClip Gunshot;
        public static AudioClip Reload;
        public static AudioClip FleshHit;
        public static AudioClip Footstep;
        public static AudioClip ZombieAttack;
        public static AudioClip Pickup;
        public static AudioClip UiClick;
        public static AudioClip Wind;
        public static AudioClip DoorCreak;
        public static AudioClip Thunder;

        public static GameObject ZombieRegular;
        public static GameObject ZombieRunner;
        public static GameObject ZombieBrute;
        public static GameObject ZombieFemale;
        public static GameObject Rifle;
        public static GameObject Flashlight;
        public static GameObject BloodBurst;
        public static GameObject HealthPickup;
        public static GameObject AmmoPickup;
        public static GameObject BloodDecal;
        public static GameObject Impact;
        public static Sprite VignetteSprite;

        public static void CreateAll()
        {
            PrepareFolders();
            CreateTextures();
            CreateMaterials();
            CreateMeshes();
            Font = CreateFont();
            VolumeProfile = CreateVolumeProfile();
            ApproachVolumeProfile = CreateApproachVolumeProfile();
            CreateAudio();
            BloodDecal = CreateBloodDecalPrefab();
            Impact = CreateImpactPrefab();
            ZombieRegular = CreateZombiePrefab(ZombieKind.Shambler, 1.0f, 1.0f, 1.0f, "Zombie_Regular");
            ZombieRunner = CreateZombiePrefab(ZombieKind.Runner, 0.88f, 1.08f, 0.9f, "Zombie_Fast");
            ZombieBrute = CreateZombiePrefab(ZombieKind.Brute, 1.22f, 1.16f, 1.22f, "Zombie_Heavy");
            ZombieFemale = CreateZombiePrefab(ZombieKind.Female, 0.92f, 1.02f, 0.86f, "Zombie_Female");
            Rifle = CreateRiflePrefab();
            Flashlight = CreateFlashlightPrefab();
            BloodBurst = CreateBloodBurstPrefab();
            HealthPickup = CreatePickupPrefab(PickupKind.Health);
            AmmoPickup = CreatePickupPrefab(PickupKind.Ammo);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        public static void PrepareFolders()
        {
            EnsureFolder(Root);
            EnsureFolder(Textures);
            EnsureFolder(Materials);
            EnsureFolder(Meshes);
            EnsureFolder(Audio);
            EnsureFolder(Prefabs);
            EnsureFolder(ZombiePrefabs);
            EnsureFolder(UI);
            EnsureFolder(Settings);
            EnsureFolder(Scenes);
        }

        static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            string name = Path.GetFileName(assetPath);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        static string FullPath(string assetPath)
        {
            string relative = assetPath.StartsWith("Assets/") ? assetPath.Substring("Assets/".Length) : assetPath;
            return Path.Combine(Application.dataPath, relative.Replace('/', Path.DirectorySeparatorChar));
        }

        static void Delete(string assetPath)
        {
            if (AssetDatabase.LoadMainAssetAtPath(assetPath) != null)
                AssetDatabase.DeleteAsset(assetPath);
        }

        // ---------------------------------------------------------------- textures

        static void CreateTextures()
        {
            CreateNoiseTexture(Textures + "/Concrete.png", 256, new Color(0.24f, 0.25f, 0.245f), new Color(0.12f, 0.13f, 0.125f), 0.055f, 0.7f, false);
            CreateNoiseTexture(Textures + "/Concrete_N.png", 256, Color.white, Color.white, 0.09f, 0.55f, true);
            CreateNoiseTexture(Textures + "/Rust.png", 256, new Color(0.24f, 0.13f, 0.075f), new Color(0.52f, 0.24f, 0.09f), 0.035f, 0.9f, false);
            CreateNoiseTexture(Textures + "/Metal.png", 256, new Color(0.14f, 0.15f, 0.155f), new Color(0.28f, 0.29f, 0.3f), 0.07f, 0.5f, false);
            CreateNoiseTexture(Textures + "/RifleWear.png", 256, new Color(0.32f, 0.34f, 0.35f), new Color(0.58f, 0.6f, 0.61f), 0.075f, 0.72f, false);
            CreateNoiseTexture(Textures + "/RifleWear_N.png", 256, Color.white, Color.white, 0.09f, 0.45f, true);
            CreateNoiseTexture(Textures + "/RiflePolymer.png", 256, new Color(0.16f, 0.17f, 0.17f), new Color(0.25f, 0.26f, 0.255f), 0.16f, 0.38f, false);
            CreateNoiseTexture(Textures + "/RiflePolymer_N.png", 256, Color.white, Color.white, 0.17f, 0.35f, true);
            CreateNoiseTexture(Textures + "/Wood.png", 256, new Color(0.19f, 0.14f, 0.09f), new Color(0.34f, 0.24f, 0.14f), 0.045f, 0.75f, false);
            CreateNoiseTexture(Textures + "/Cloth.png", 256, new Color(0.13f, 0.14f, 0.135f), new Color(0.22f, 0.23f, 0.21f), 0.1f, 0.6f, false);
            CreateSkinTexture();
            CreateNoiseTexture(Textures + "/Skin_N.png", 256, Color.white, Color.white, 0.16f, 0.7f, true);
            CreateVignetteTexture();

            // Approach textures: physically mottled surfaces rather than flat colours.
            CreateBarkTextures();
            CreateStoneTextures();
            CreateMudTextures();
            CreateForestFloorTextures();
            CreateSlateTextures();
            CreateNoiseTexture(Textures + "/LeafCluster.png", 256,
                new Color(0.035f, 0.07f, 0.038f), new Color(0.15f, 0.19f, 0.09f), 0.14f, 0.85f, false);
        }

        static Texture2D CreateNoiseTexture(string assetPath, int size, Color low, Color high, float frequency, float strength, bool normalMap)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            float[,] heights = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * frequency, y * frequency);
                    n = n * 0.62f + Mathf.PerlinNoise(x * frequency * 3.1f, y * frequency * 3.1f) * 0.25f;
                    n += Mathf.PerlinNoise(x * frequency * 7.7f, y * frequency * 7.7f) * 0.13f;
                    heights[x, y] = n;
                    if (!normalMap)
                        texture.SetPixel(x, y, Color.Lerp(low, high, Mathf.Clamp01(n * strength)));
                }
            }

            if (normalMap)
            {
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float left = heights[(x - 1 + size) % size, y];
                        float right = heights[(x + 1) % size, y];
                        float down = heights[x, (y - 1 + size) % size];
                        float up = heights[x, (y + 1) % size];
                        Vector3 normal = new Vector3((left - right) * 2.4f, (down - up) * 2.4f, 1f).normalized;
                        texture.SetPixel(x, y, new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f, 1f));
                    }
                }
            }

            texture.Apply();
            WritePng(assetPath, texture);
            UnityEngine.Object.DestroyImmediate(texture);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !normalMap;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = size;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        static void CreateSkinTexture()
        {
            const int size = 256;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float coarse = Mathf.PerlinNoise(x * 0.018f + 3f, y * 0.018f + 9f);
                    float pores = Mathf.PerlinNoise(x * 0.09f + 21f, y * 0.09f + 33f);
                    float n = coarse * 0.72f + pores * 0.28f;
                    Color color = Color.Lerp(new Color(0.18f, 0.21f, 0.185f), new Color(0.36f, 0.4f, 0.35f), n);

                    float bruise = Mathf.PerlinNoise(x * 0.028f + 17f, y * 0.028f + 29f);
                    if (bruise > 0.62f)
                        color = Color.Lerp(color, new Color(0.14f, 0.115f, 0.13f), Mathf.InverseLerp(0.62f, 1f, bruise) * 0.55f);

                    float veinWave = Mathf.Sin(x * 0.11f + Mathf.PerlinNoise(x * 0.015f + 5f, y * 0.015f + 11f) * 10f + y * 0.018f);
                    float vein = 1f - Mathf.SmoothStep(0f, 0.085f, Mathf.Abs(veinWave));
                    color = Color.Lerp(color, new Color(0.11f, 0.045f, 0.05f), vein * 0.4f);

                    float pallor = Mathf.PerlinNoise(x * 0.008f + 41f, y * 0.008f + 13f);
                    color = Color.Lerp(color, new Color(0.42f, 0.45f, 0.4f), Mathf.InverseLerp(0.65f, 0.9f, pallor) * 0.18f);

                    texture.SetPixel(x, y, color);
                }
            }

            texture.Apply();
            string assetPath = Textures + "/Skin.png";
            WritePng(assetPath, texture);
            UnityEngine.Object.DestroyImmediate(texture);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = size;
                importer.SaveAndReimport();
            }
        }

        static void CreateVignetteTexture()
        {
            const int size = 256;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = ((float)x / size - 0.5f) * 2f;
                    float dy = ((float)y / size - 0.5f) * 2f;
                    float radius = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1.05f, radius));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            string assetPath = Textures + "/DamageVignette.png";
            WritePng(assetPath, texture);
            UnityEngine.Object.DestroyImmediate(texture);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            VignetteSprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        static void CreateBarkTextures()
        {
            const int size = 256;
            Texture2D albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Texture2D normal = new Texture2D(size, size, TextureFormat.RGBA32, true);
            float[,] heights = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float warp = Mathf.PerlinNoise(x * 0.018f, y * 0.004f) * 11f;
                    float ridge = Mathf.Sin((x + warp) * 0.34f + Mathf.PerlinNoise(x * 0.02f, y * 0.02f) * 2.2f);
                    float crack = 1f - Mathf.SmoothStep(0.03f, 0.22f, Mathf.Abs(ridge));
                    float fine = Mathf.PerlinNoise(x * 0.16f + 17f, y * 0.035f + 3f);
                    float n = Mathf.Clamp01(0.4f + ridge * 0.17f + fine * 0.3f - crack * 0.3f);

                    Color color = Color.Lerp(new Color(0.045f, 0.034f, 0.025f), new Color(0.27f, 0.2f, 0.13f), n);
                    color = Color.Lerp(color, new Color(0.02f, 0.018f, 0.014f), crack * 0.72f);
                    albedo.SetPixel(x, y, color);
                    heights[x, y] = Mathf.Clamp01(n * 0.55f + (1f - crack) * 0.45f);
                }
            }

            FillNormalTexture(normal, heights, size, 3.4f);
            SaveGeneratedTexture(albedo, Textures + "/Bark.png", false);
            SaveGeneratedTexture(normal, Textures + "/Bark_N.png", true);
        }

        static void CreateStoneTextures()
        {
            const int size = 256;
            Texture2D albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Texture2D normal = new Texture2D(size, size, TextureFormat.RGBA32, true);
            float[,] heights = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                int row = y / 42;
                int offset = row % 2 == 0 ? 0 : 32;

                for (int x = 0; x < size; x++)
                {
                    float bx = (x + offset) % 64;
                    float by = y % 42;
                    float edge = Mathf.Min(Mathf.Min(bx, 64f - bx), Mathf.Min(by, 42f - by));
                    float mortar = 1f - Mathf.SmoothStep(1.5f, 4.5f, edge);
                    float grit = Mathf.PerlinNoise(x * 0.055f + 4f, y * 0.055f + 11f);
                    float stain = Mathf.PerlinNoise(x * 0.014f + 23f, y * 0.014f + 7f);
                    float moss = Mathf.InverseLerp(0.62f, 0.88f, stain) * 0.55f;
                    Color color = Color.Lerp(new Color(0.12f, 0.135f, 0.14f), new Color(0.37f, 0.39f, 0.38f), grit);
                    color = Color.Lerp(color, new Color(0.055f, 0.095f, 0.055f), moss);
                    color = Color.Lerp(color, new Color(0.045f, 0.05f, 0.052f), mortar * 0.85f);
                    albedo.SetPixel(x, y, color);
                    heights[x, y] = Mathf.Clamp01(grit * 0.62f + (1f - mortar) * 0.38f);
                }
            }

            FillNormalTexture(normal, heights, size, 2.9f);
            SaveGeneratedTexture(albedo, Textures + "/ApproachStone.png", false);
            SaveGeneratedTexture(normal, Textures + "/ApproachStone_N.png", true);
        }

        static void CreateMudTextures()
        {
            const int size = 256;
            Texture2D albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Texture2D normal = new Texture2D(size, size, TextureFormat.RGBA32, true);
            float[,] heights = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float coarse = Mathf.PerlinNoise(x * 0.028f + 5f, y * 0.028f + 2f);
                    float fine = Mathf.PerlinNoise(x * 0.15f + 19f, y * 0.15f + 31f);
                    float grit = coarse * 0.65f + fine * 0.35f;
                    float pebble = Mathf.InverseLerp(0.79f, 0.93f, fine) * 0.42f;
                    Color color = Color.Lerp(new Color(0.055f, 0.043f, 0.031f), new Color(0.22f, 0.17f, 0.115f), grit);
                    color = Color.Lerp(color, new Color(0.3f, 0.28f, 0.23f), pebble);
                    albedo.SetPixel(x, y, color);
                    heights[x, y] = Mathf.Clamp01(grit * 0.7f + pebble * 0.3f);
                }
            }

            FillNormalTexture(normal, heights, size, 2.5f);
            SaveGeneratedTexture(albedo, Textures + "/Mud.png", false);
            SaveGeneratedTexture(normal, Textures + "/Mud_N.png", true);
        }

        static void CreateForestFloorTextures()
        {
            const int size = 256;
            Texture2D albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Texture2D normal = new Texture2D(size, size, TextureFormat.RGBA32, true);
            float[,] heights = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float moss = Mathf.PerlinNoise(x * 0.024f + 8f, y * 0.024f + 14f);
                    float litter = Mathf.PerlinNoise(x * 0.12f + 41f, y * 0.12f + 6f);
                    float n = moss * 0.7f + litter * 0.3f;
                    Color color = Color.Lerp(new Color(0.025f, 0.042f, 0.023f), new Color(0.105f, 0.15f, 0.07f), n);
                    color = Color.Lerp(color, new Color(0.19f, 0.12f, 0.06f), Mathf.InverseLerp(0.7f, 0.95f, litter) * 0.55f);
                    albedo.SetPixel(x, y, color);
                    heights[x, y] = Mathf.Clamp01(n * 0.62f + litter * 0.38f);
                }
            }

            FillNormalTexture(normal, heights, size, 2.2f);
            SaveGeneratedTexture(albedo, Textures + "/ForestFloor.png", false);
            SaveGeneratedTexture(normal, Textures + "/ForestFloor_N.png", true);
        }

        static void CreateSlateTextures()
        {
            const int size = 256;
            Texture2D albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Texture2D normal = new Texture2D(size, size, TextureFormat.RGBA32, true);
            float[,] heights = new float[size, size];

            for (int y = 0; y < size; y++)
            {
                int row = y / 28;
                int offset = row % 2 == 0 ? 0 : 32;

                for (int x = 0; x < size; x++)
                {
                    float bx = (x + offset) % 64;
                    float by = y % 28;
                    float edge = Mathf.Min(Mathf.Min(bx, 64f - bx), Mathf.Min(by, 28f - by));
                    float seam = 1f - Mathf.SmoothStep(1f, 3f, edge);
                    float grain = Mathf.PerlinNoise(x * 0.08f + 12f, y * 0.08f + 27f);
                    Color color = Color.Lerp(new Color(0.018f, 0.024f, 0.036f), new Color(0.09f, 0.11f, 0.135f), grain);
                    color = Color.Lerp(color, new Color(0.008f, 0.012f, 0.02f), seam * 0.75f);
                    albedo.SetPixel(x, y, color);
                    heights[x, y] = Mathf.Clamp01(grain * 0.52f + (1f - seam) * 0.48f);
                }
            }

            FillNormalTexture(normal, heights, size, 3.1f);
            SaveGeneratedTexture(albedo, Textures + "/Slate.png", false);
            SaveGeneratedTexture(normal, Textures + "/Slate_N.png", true);
        }

        static void FillNormalTexture(Texture2D texture, float[,] heights, int size, float strength)
        {
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float left = heights[(x - 1 + size) % size, y];
                    float right = heights[(x + 1) % size, y];
                    float down = heights[x, (y - 1 + size) % size];
                    float up = heights[x, (y + 1) % size];
                    Vector3 normal = new Vector3((left - right) * strength, (down - up) * strength, 1f).normalized;
                    texture.SetPixel(x, y, new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f, 1f));
                }
            }
        }

        static void SaveGeneratedTexture(Texture2D texture, string assetPath, bool normalMap)
        {
            texture.Apply();
            WritePng(assetPath, texture);
            UnityEngine.Object.DestroyImmediate(texture);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normalMap;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 256;
            importer.SaveAndReimport();
        }

        static void WritePng(string assetPath, Texture2D texture)
        {
            string full = FullPath(assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllBytes(full, texture.EncodeToPNG());
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        }

        // ---------------------------------------------------------------- materials

        static void CreateMaterials()
        {
            Texture2D concreteTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/Concrete.png");
            Texture2D concreteNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/Concrete_N.png");
            Texture2D rustTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/Rust.png");
            Texture2D metalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/Metal.png");
            Texture2D rifleWearTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/RifleWear.png");
            Texture2D rifleWearNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/RifleWear_N.png");
            Texture2D riflePolymerTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/RiflePolymer.png");
            Texture2D riflePolymerNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/RiflePolymer_N.png");
            Texture2D woodTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/Wood.png");
            Texture2D clothTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/Cloth.png");
            Texture2D skinTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/Skin.png");
            Texture2D skinNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/Skin_N.png");
            Texture2D barkTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/Bark.png");
            Texture2D barkNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/Bark_N.png");
            Texture2D stoneTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/ApproachStone.png");
            Texture2D stoneNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/ApproachStone_N.png");
            Texture2D mudTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/Mud.png");
            Texture2D mudNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/Mud_N.png");
            Texture2D groundTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/ForestFloor.png");
            Texture2D groundNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/ForestFloor_N.png");
            Texture2D slateTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/Slate.png");
            Texture2D slateNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/Slate_N.png");
            Texture2D leafTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/LeafCluster.png");

            Concrete = CreateLit(Materials + "/M_Concrete.mat", new Color(0.42f, 0.43f, 0.42f), 0f, 0.18f, concreteTex, concreteNormal, new Vector2(6f, 6f));
            ConcreteDark = CreateLit(Materials + "/M_ConcreteDark.mat", new Color(0.16f, 0.17f, 0.175f), 0f, 0.12f, concreteTex, concreteNormal, new Vector2(4f, 4f));
            Rust = CreateLit(Materials + "/M_Rust.mat", new Color(0.62f, 0.38f, 0.22f), 0.35f, 0.24f, rustTex, null, new Vector2(3f, 3f));
            Metal = CreateLit(Materials + "/M_Metal.mat", new Color(0.32f, 0.34f, 0.35f), 0.72f, 0.28f, metalTex, null, new Vector2(2f, 2f));
            Wood = CreateLit(Materials + "/M_Wood.mat", new Color(0.45f, 0.32f, 0.19f), 0f, 0.2f, woodTex, null, new Vector2(2f, 2f));
            Cloth = CreateLit(Materials + "/M_Cloth.mat", new Color(0.22f, 0.23f, 0.21f), 0f, 0.07f, clothTex, null, new Vector2(2f, 2f));
            ClothOlive = CreateLit(Materials + "/M_ClothOlive.mat", new Color(0.2f, 0.23f, 0.16f), 0f, 0.08f, clothTex, null, new Vector2(2f, 2f));
            ClothFemale = CreateLit(Materials + "/M_ClothFemale.mat", new Color(0.2f, 0.17f, 0.19f), 0f, 0.09f, clothTex, null, new Vector2(2f, 2f));
            TornCloth = CreateLit(Materials + "/M_TornCloth.mat", new Color(0.16f, 0.155f, 0.14f), 0f, 0.05f, clothTex, null, new Vector2(3f, 3f));

            Skin = CreateLit(Materials + "/M_SkinSick.mat", new Color(0.82f, 0.86f, 0.8f), 0f, 0.12f, skinTex, skinNormal, new Vector2(1.4f, 1.4f));
            SkinBrute = CreateLit(Materials + "/M_SkinBrute.mat", new Color(0.66f, 0.7f, 0.62f), 0f, 0.09f, skinTex, skinNormal, new Vector2(1.6f, 1.6f));
            SkinBruised = CreateLit(Materials + "/M_SkinBruised.mat", new Color(0.55f, 0.5f, 0.52f), 0f, 0.1f, skinTex, skinNormal, new Vector2(1.4f, 1.4f));
            EyeSocket = CreateLit(Materials + "/M_EyeSocket.mat", new Color(0.035f, 0.045f, 0.04f), 0f, 0.05f, null, null, Vector2.one);
            EyeCloud = CreateLit(Materials + "/M_CloudedEye.mat", new Color(0.33f, 0.37f, 0.35f), 0f, 0.55f, null, null, Vector2.one);
            ScarTissue = CreateLit(Materials + "/M_ScarTissue.mat", new Color(0.22f, 0.04f, 0.04f), 0f, 0.28f, null, null, Vector2.one);
            Skin.SetFloat("_BumpScale", 0.35f);
            SkinBrute.SetFloat("_BumpScale", 0.42f);
            SkinBruised.SetFloat("_BumpScale", 0.45f);

            Blood = CreateLit(Materials + "/M_Blood.mat", new Color(0.22f, 0.012f, 0.009f), 0f, 0.18f, null, null, Vector2.one);
            BloodFresh = CreateLit(Materials + "/M_BloodFresh.mat", new Color(0.42f, 0.016f, 0.011f), 0f, 0.36f, null, null, Vector2.one);
            Bone = CreateLit(Materials + "/M_Bone.mat", new Color(0.5f, 0.46f, 0.36f), 0f, 0.24f, null, null, Vector2.one);
            Hair = CreateLit(Materials + "/M_Hair.mat", new Color(0.09f, 0.075f, 0.065f), 0f, 0.1f, null, null, Vector2.one);
            FlashlightLens = CreateEmissive(Materials + "/M_FlashlightLens.mat", new Color(0.88f, 0.92f, 1f), 3.2f);
            Weapon = CreateLit(Materials + "/M_Weapon.mat", new Color(0.075f, 0.08f, 0.085f), 0.82f, 0.22f, metalTex, null, new Vector2(2f, 2f));
            Stock = CreateLit(Materials + "/M_Stock.mat", new Color(0.13f, 0.115f, 0.09f), 0.05f, 0.18f, woodTex, null, new Vector2(1f, 1f));
            Glove = CreateLit(Materials + "/M_Glove.mat", new Color(0.1f, 0.105f, 0.095f), 0f, 0.16f, clothTex, null, new Vector2(1f, 1f));

            RifleMetal = CreateLit(Materials + "/M_RifleMetal.mat", new Color(0.31f, 0.33f, 0.35f), 0.82f, 0.36f, rifleWearTex, rifleWearNormal, new Vector2(1.4f, 1.4f));
            RifleWear = CreateLit(Materials + "/M_RifleWear.mat", new Color(0.2f, 0.21f, 0.22f), 0.7f, 0.19f, rifleWearTex, rifleWearNormal, new Vector2(2f, 2f));
            RiflePolymer = CreateLit(Materials + "/M_RiflePolymer.mat", new Color(0.4f, 0.42f, 0.42f), 0.04f, 0.24f, riflePolymerTex, riflePolymerNormal, new Vector2(1.6f, 1.6f));
            RifleRubber = CreateLit(Materials + "/M_RifleRubber.mat", new Color(0.055f, 0.058f, 0.058f), 0f, 0.13f, riflePolymerTex, null, new Vector2(2f, 2f));
            RifleLens = CreateLit(Materials + "/M_RifleLens.mat", new Color(0.03f, 0.075f, 0.09f), 0.15f, 0.92f, null, null, Vector2.one);
            RifleDot = CreateEmissive(Materials + "/M_RifleDot.mat", new Color(1f, 0.11f, 0.04f), 2.1f);
            RifleMetal.SetFloat("_BumpScale", 0.22f);
            RifleWear.SetFloat("_BumpScale", 0.3f);
            RiflePolymer.SetFloat("_BumpScale", 0.28f);

            Glass = CreateLit(Materials + "/M_Glass.mat", new Color(0.035f, 0.055f, 0.06f), 0.2f, 0.7f, null, null, Vector2.one);
            Silhouette = CreateLit(Materials + "/M_Silhouette.mat", new Color(0.018f, 0.022f, 0.02f), 0f, 0.05f, null, null, Vector2.one);

            // Exact colours from the supplied zombie character spec.
            SpecSkin = CreateLit(Materials + "/M_SpecSkin.mat", Hex("#8A6A52"), 0f, 0.16f, skinTex, skinNormal, new Vector2(1.4f, 1.4f));
            SpecSkinShadow = CreateLit(Materials + "/M_SpecSkinShadow.mat", Hex("#6B4E3D"), 0f, 0.1f, skinTex, skinNormal, new Vector2(1.5f, 1.5f));
            SpecSkinHighlight = CreateLit(Materials + "/M_SpecSkinHighlight.mat", Hex("#A98B72"), 0f, 0.22f, skinTex, skinNormal, new Vector2(1.3f, 1.3f));
            SpecDecayA = CreateLit(Materials + "/M_SpecDecayA.mat", Hex("#7A5B4A"), 0f, 0.12f, skinTex, skinNormal, new Vector2(1.6f, 1.6f));
            SpecDecayB = CreateLit(Materials + "/M_SpecDecayB.mat", Hex("#9B7E6A"), 0f, 0.14f, skinTex, skinNormal, new Vector2(1.6f, 1.6f));
            SpecEyeGlow = CreateEmissive(Materials + "/M_SpecEyeGlow.mat", Hex("#5FE0C8"), 2.6f);
            SpecMouth = CreateLit(Materials + "/M_SpecMouth.mat", Hex("#2A1A16"), 0f, 0.04f, null, null, Vector2.one);
            SpecShirt = CreateLit(Materials + "/M_SpecShirt.mat", Hex("#8B8556"), 0f, 0.1f, clothTex, null, new Vector2(2f, 2f));
            SpecShirtShadow = CreateLit(Materials + "/M_SpecShirtShadow.mat", Hex("#6E6A45"), 0f, 0.07f, clothTex, null, new Vector2(2f, 2f));
            SpecStainA = CreateLit(Materials + "/M_SpecStainA.mat", Hex("#3B2F22"), 0f, 0.06f, null, null, Vector2.one);
            SpecStainB = CreateLit(Materials + "/M_SpecStainB.mat", Hex("#2A211A"), 0f, 0.05f, null, null, Vector2.one);
            SpecJeans = CreateLit(Materials + "/M_SpecJeans.mat", Hex("#6F7452"), 0f, 0.12f, clothTex, null, new Vector2(2.2f, 2.2f));
            SpecJeansShadow = CreateLit(Materials + "/M_SpecJeansShadow.mat", Hex("#565B3F"), 0f, 0.08f, clothTex, null, new Vector2(2.2f, 2.2f));
            SpecJeansRust = CreateLit(Materials + "/M_SpecJeansRust.mat", Hex("#8A6B45"), 0f, 0.13f, clothTex, null, new Vector2(2f, 2f));
            SpecJeansDirt = CreateLit(Materials + "/M_SpecJeansDirt.mat", Hex("#A07A45"), 0f, 0.15f, clothTex, null, new Vector2(2f, 2f));
            SpecFeet = CreateLit(Materials + "/M_SpecFeet.mat", Hex("#7A5A47"), 0f, 0.16f, skinTex, skinNormal, new Vector2(1.8f, 1.8f));
            SpecFeetDirt = CreateLit(Materials + "/M_SpecFeetDirt.mat", Hex("#5A4333"), 0f, 0.09f, skinTex, skinNormal, new Vector2(1.8f, 1.8f));
            SpecSkin.SetFloat("_BumpScale", 0.4f);
            SpecSkinShadow.SetFloat("_BumpScale", 0.48f);
            SpecFeet.SetFloat("_BumpScale", 0.45f);

            LampGlow = CreateEmissive(Materials + "/M_LampGlow.mat", new Color(0.85f, 0.68f, 0.4f), 2.4f);
            Muzzle = CreateParticlesMaterial(Materials + "/M_MuzzleFlash.mat", new Color(1f, 0.58f, 0.18f, 0.95f));
            Dust = CreateParticlesMaterial(Materials + "/M_Dust.mat", new Color(0.55f, 0.56f, 0.5f, 0.12f));
            BloodParticle = CreateParticlesMaterial(Materials + "/M_BloodParticles.mat", new Color(0.52f, 0.018f, 0.012f, 0.92f));

            Stone = CreateLit(Materials + "/M_ApproachStone.mat", new Color(0.78f, 0.82f, 0.84f), 0f, 0.19f, stoneTex, stoneNormal, new Vector2(3f, 3f));
            StoneTrim = CreateLit(Materials + "/M_ApproachStoneTrim.mat", new Color(0.94f, 0.95f, 0.92f), 0f, 0.23f, stoneTex, stoneNormal, new Vector2(5f, 2f));
            Moss = CreateLit(Materials + "/M_ApproachMoss.mat", new Color(0.7f, 0.88f, 0.62f), 0f, 0.11f, leafTex, null, new Vector2(3f, 3f));
            ForestMoss = CreateLit(Materials + "/M_ApproachForestMoss.mat", new Color(0.52f, 0.72f, 0.46f), 0f, 0.09f, leafTex, null, new Vector2(2f, 2f));
            Mud = CreateLit(Materials + "/M_ApproachMud.mat", new Color(0.92f, 0.86f, 0.75f), 0f, 0.36f, mudTex, mudNormal, new Vector2(5f, 5f));
            Ground = CreateLit(Materials + "/M_ApproachGround.mat", new Color(0.85f, 0.94f, 0.78f), 0f, 0.15f, groundTex, groundNormal, new Vector2(11f, 11f));
            Roof = CreateLit(Materials + "/M_ApproachRoof.mat", new Color(0.86f, 0.9f, 1f), 0.05f, 0.26f, slateTex, slateNormal, new Vector2(4f, 4f));
            Bark = CreateLit(Materials + "/M_ApproachBark.mat", new Color(0.86f, 0.78f, 0.66f), 0f, 0.14f, barkTex, barkNormal, new Vector2(1.5f, 3.5f));
            BarkDark = CreateLit(Materials + "/M_ApproachBarkDark.mat", new Color(0.58f, 0.53f, 0.46f), 0f, 0.1f, barkTex, barkNormal, new Vector2(1.2f, 2.5f));
            LeafDark = CreateLit(Materials + "/M_ApproachLeafDark.mat", new Color(0.58f, 0.78f, 0.52f), 0f, 0.09f, leafTex, null, new Vector2(2f, 2f));
            LeafLight = CreateLit(Materials + "/M_ApproachLeafLight.mat", new Color(0.82f, 0.86f, 0.55f), 0f, 0.12f, leafTex, null, new Vector2(2.4f, 2.4f));
            Stone.SetFloat("_BumpScale", 0.82f);
            StoneTrim.SetFloat("_BumpScale", 0.68f);
            Mud.SetFloat("_BumpScale", 0.75f);
            Ground.SetFloat("_BumpScale", 0.6f);
            Roof.SetFloat("_BumpScale", 0.85f);
            Bark.SetFloat("_BumpScale", 1.05f);
            BarkDark.SetFloat("_BumpScale", 0.9f);
            Puddle = CreateLit(Materials + "/M_ApproachPuddle.mat", new Color(0.06f, 0.09f, 0.11f), 0.42f, 0.94f, null, null, Vector2.one);
            Cloud = CreateLit(Materials + "/M_ApproachCloud.mat", new Color(0.018f, 0.024f, 0.045f), 0f, 0.08f, null, null, Vector2.one);
            CloudEdge = CreateEmissive(Materials + "/M_ApproachCloudEdge.mat", new Color(0.42f, 0.52f, 0.68f), 0.28f);
            MoonGlow = CreateEmissive(Materials + "/M_ApproachMoon.mat", new Color(0.86f, 0.9f, 1f), 4.8f);
            MoonHalo = CreateParticlesMaterial(Materials + "/M_ApproachMoonHalo.mat", new Color(0.62f, 0.72f, 0.95f, 0.075f));
            FogGlow = CreateParticlesMaterial(Materials + "/M_ApproachFog.mat", new Color(0.46f, 0.58f, 0.7f, 0.085f));
        }

        static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString(value, out Color color);
            return color;
        }

        static Material CreateLit(string path, Color color, float metallic, float smoothness, Texture2D albedo, Texture2D normal, Vector2 tiling)
        {
            Delete(path);
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = Path.GetFileNameWithoutExtension(path);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            if (albedo != null)
            {
                material.SetTexture("_BaseMap", albedo);
                material.SetTextureScale("_BaseMap", tiling);
            }
            if (normal != null)
            {
                material.SetTexture("_BumpMap", normal);
                material.SetTextureScale("_BumpMap", tiling);
                material.SetFloat("_BumpScale", 0.75f);
                material.EnableKeyword("_NORMALMAP");
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Material CreateEmissive(string path, Color color, float intensity)
        {
            Delete(path);
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = Path.GetFileNameWithoutExtension(path);
            material.SetColor("_BaseColor", color * 0.2f);
            material.SetColor("_EmissionColor", color * intensity);
            material.EnableKeyword("_EMISSION");
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Material CreateParticlesMaterial(string path, Color color)
        {
            Delete(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            Material material = new Material(shader);
            material.name = Path.GetFileNameWithoutExtension(path);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
            if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = 3000;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        // ---------------------------------------------------------------- meshes

        static void CreateMeshes()
        {
            TreeTrunk = CreateTaperedMesh("TreeTrunk", 9, 12, 0.16f, 0.9f, 0.14f);
            TreeBranch = CreateTaperedMesh("TreeBranch", 6, 8, 0.12f, 0.5f, 0.08f);
            LeafCluster = CreateBlobMesh("LeafCluster", 7, 11, 0.22f, 0.72f);
            Rock = CreateBlobMesh("Rock", 5, 9, 0.28f, 0.52f);
        }

        static Mesh CreateTaperedMesh(string name, int rings, int sides, float topScale, float twist, float wobble)
        {
            string path = Meshes + "/" + name + ".asset";
            Delete(path);

            List<Vector3> vertices = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();

            for (int ring = 0; ring <= rings; ring++)
            {
                float t = ring / (float)rings;
                float radius = Mathf.Lerp(1f, topScale, t);
                float centerX = Mathf.Sin(t * 4.4f) * wobble;
                float centerZ = Mathf.Cos(t * 3.1f) * wobble * 0.72f;

                for (int side = 0; side <= sides; side++)
                {
                    float angle = side / (float)sides * Mathf.PI * 2f + t * twist;
                    float irregular = 0.84f + Mathf.PerlinNoise(side * 0.43f, ring * 0.71f) * 0.32f;
                    vertices.Add(new Vector3(
                        centerX + Mathf.Cos(angle) * radius * irregular,
                        t,
                        centerZ + Mathf.Sin(angle) * radius * irregular));
                    uvs.Add(new Vector2(side / (float)sides, t));
                }
            }

            int stride = sides + 1;
            for (int ring = 0; ring < rings; ring++)
            {
                for (int side = 0; side < sides; side++)
                {
                    int a = ring * stride + side;
                    int b = a + stride;
                    triangles.Add(a);
                    triangles.Add(b);
                    triangles.Add(a + 1);
                    triangles.Add(a + 1);
                    triangles.Add(b);
                    triangles.Add(b + 1);
                }
            }

            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static Mesh CreateBlobMesh(string name, int rings, int sides, float variation, float flatten)
        {
            string path = Meshes + "/" + name + ".asset";
            Delete(path);

            List<Vector3> vertices = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();

            for (int ring = 0; ring <= rings; ring++)
            {
                float v = ring / (float)rings;
                float polar = v * Mathf.PI;
                float radial = Mathf.Sin(polar);

                for (int side = 0; side <= sides; side++)
                {
                    float u = side / (float)sides;
                    float angle = u * Mathf.PI * 2f;
                    float noise = 1f - variation * 0.5f + Mathf.PerlinNoise(side * 0.37f + 3f, ring * 0.49f + 7f) * variation;
                    vertices.Add(new Vector3(
                        Mathf.Cos(angle) * radial * noise,
                        Mathf.Cos(polar) * noise * flatten,
                        Mathf.Sin(angle) * radial * noise));
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = sides + 1;
            for (int ring = 0; ring < rings; ring++)
            {
                for (int side = 0; side < sides; side++)
                {
                    int a = ring * stride + side;
                    int b = a + stride;
                    triangles.Add(a);
                    triangles.Add(b);
                    triangles.Add(a + 1);
                    triangles.Add(a + 1);
                    triangles.Add(b);
                    triangles.Add(b + 1);
                }
            }

            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // ---------------------------------------------------------------- font + volume

        static TMP_FontAsset CreateFont()
        {
            // The imported TMP essentials contain a properly persisted atlas. Generating one
            // from an OS font here leaves the atlas texture transient, so use the shipped SDF font.
            Delete(UI + "/LastStandFont.asset");

            TMP_FontAsset fontAsset = TMP_Settings.defaultFontAsset;
            if (fontAsset == null)
                fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                    "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

            if (fontAsset == null)
                Debug.LogWarning("Last Stand: TMP font asset missing; install TMP Essential Resources.");

            return fontAsset;
        }

        static VolumeProfile CreateVolumeProfile()
        {
            string path = Settings + "/LastStandVolume.asset";
            Delete(path);
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "LastStandVolume";

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.42f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.55f);

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.012f, 0.015f, 0.013f));
            vignette.intensity.Override(0.34f);
            vignette.smoothness.Override(0.62f);

            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.22f);
            color.contrast.Override(10f);
            color.saturation.Override(-16f);
            color.colorFilter.Override(new Color(0.9f, 0.93f, 0.9f));

            FilmGrain grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.32f);
            grain.response.Override(0.72f);

            Tonemapping tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            AssetDatabase.CreateAsset(profile, path);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        }

        static VolumeProfile CreateApproachVolumeProfile()
        {
            string path = Settings + "/LastStandApproachVolume.asset";
            Delete(path);
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "LastStandApproachVolume";

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.68f);
            bloom.threshold.Override(0.82f);
            bloom.scatter.Override(0.72f);

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.008f, 0.014f, 0.03f));
            vignette.intensity.Override(0.44f);
            vignette.smoothness.Override(0.6f);

            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.08f);
            color.contrast.Override(18f);
            color.saturation.Override(-30f);
            color.colorFilter.Override(new Color(0.74f, 0.84f, 1f));

            FilmGrain grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.38f);
            grain.response.Override(0.75f);

            Tonemapping tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            AssetDatabase.CreateAsset(profile, path);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        }

        // ---------------------------------------------------------------- audio

        static void CreateAudio()
        {
            Heartbeat = WriteClip("Heartbeat.wav", SynthHeartbeat(22050), 22050);
            Growl = WriteClip("Growl.wav", SynthGrowl(22050), 22050);
            Stinger = WriteClip("Stinger.wav", SynthStinger(22050), 22050);
            AmbientDrone = WriteClip("AmbientDrone.wav", SynthDrone(22050), 22050);
            Gunshot = WriteClip("Gunshot.wav", SynthGunshot(22050), 22050);
            Reload = WriteClip("Reload.wav", SynthReload(22050), 22050);
            FleshHit = WriteClip("FleshHit.wav", SynthFleshHit(22050), 22050);
            Footstep = WriteClip("Footstep.wav", SynthFootstep(22050), 22050);
            ZombieAttack = WriteClip("ZombieAttack.wav", SynthZombieAttack(22050), 22050);
            Pickup = WriteClip("Pickup.wav", SynthPickup(22050), 22050);
            UiClick = WriteClip("UiClick.wav", SynthClick(22050), 22050);
            Wind = WriteClip("Wind.wav", SynthWind(22050), 22050);
            DoorCreak = WriteClip("DoorCreak.wav", SynthDoorCreak(22050), 22050);
            Thunder = WriteClip("Thunder.wav", SynthThunder(22050), 22050);
        }

        static AudioClip WriteClip(string fileName, float[] samples, int sampleRate)
        {
            string assetPath = Audio + "/" + fileName;
            string full = FullPath(assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(full));

            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                int dataSize = samples.Length * 2;
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataSize);
                writer.Write(Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(sampleRate);
                writer.Write(sampleRate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(dataSize);
                for (int i = 0; i < samples.Length; i++)
                    writer.Write((short)(Mathf.Clamp(samples[i], -1f, 1f) * 32767f));
                writer.Flush();
                File.WriteAllBytes(full, stream.ToArray());
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            AudioImporter importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (importer != null)
            {
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
        }

        static float[] SynthHeartbeat(int rate)
        {
            float[] data = new float[rate];
            System.Random noise = new System.Random(11);
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate;
                float a = Thump(t, 0.02f, 44f, 11f) * 0.85f;
                float b = Thump(t, 0.25f, 36f, 13f) * 0.62f;
                float grit = ((float)noise.NextDouble() * 2f - 1f) * 0.035f * Mathf.Exp(-t * 5f);
                data[i] = a + b + grit;
            }
            return data;
        }

        static float[] SynthGrowl(int rate)
        {
            float[] data = new float[rate * 2];
            System.Random noise = new System.Random(23);
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate;
                float modulation = 0.65f + 0.35f * Mathf.Sin(t * 5.3f) * Mathf.Sin(t * 1.7f);
                float low = Mathf.Sin(t * 58f * Mathf.PI * 2f) * 0.45f;
                float sub = Mathf.Sin(t * 31f * Mathf.PI * 2f) * 0.35f;
                float grit = ((float)noise.NextDouble() * 2f - 1f) * 0.22f;
                data[i] = (low + sub + grit) * modulation * FadeEdges(t, 2f, 0.25f);
            }
            return data;
        }

        static float[] SynthStinger(int rate)
        {
            float[] data = new float[rate];
            System.Random noise = new System.Random(7);
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate;
                float decay = Mathf.Exp(-t * 3.8f);
                float hit = Mathf.Sin(t * 92f * Mathf.PI * 2f) * 0.5f;
                float dissonance = Mathf.Sin(t * 131f * Mathf.PI * 2f) * 0.3f + Mathf.Sin(t * 187f * Mathf.PI * 2f) * 0.2f;
                float grit = ((float)noise.NextDouble() * 2f - 1f) * 0.45f * Mathf.Exp(-t * 14f);
                data[i] = (hit + dissonance + grit) * decay;
            }
            return data;
        }

        static float[] SynthDrone(int rate)
        {
            int length = rate * 6;
            float[] data = new float[length];
            System.Random noise = new System.Random(41);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / rate;
                float hum = Mathf.Sin(t * 47f * Mathf.PI * 2f) * 0.28f + Mathf.Sin(t * 53f * Mathf.PI * 2f) * 0.22f;
                float air = ((float)noise.NextDouble() * 2f - 1f) * 0.05f;
                data[i] = (hum + air) * FadeEdges(t, 6f, 0.6f);
            }
            return data;
        }

        static float[] SynthGunshot(int rate)
        {
            float[] data = new float[rate / 2];
            System.Random noise = new System.Random(3);
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate;
                float burst = ((float)noise.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 38f);
                float body = Mathf.Sin(t * 78f * Mathf.PI * 2f) * Mathf.Exp(-t * 22f) * 0.6f;
                data[i] = burst * 0.82f + body;
            }
            return data;
        }

        static float[] SynthReload(int rate)
        {
            float[] data = new float[rate];
            System.Random noise = new System.Random(17);
            float[] clicks = { 0.08f, 0.34f, 0.61f, 0.82f };
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate;
                float sample = 0f;
                foreach (float at in clicks)
                    sample += Click(t, at, noise) * 0.6f;
                data[i] = sample;
            }
            return data;
        }

        static float[] SynthFleshHit(int rate)
        {
            float[] data = new float[rate / 5];
            System.Random noise = new System.Random(29);
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate;
                data[i] = Mathf.Sin(t * 62f * Mathf.PI * 2f) * Mathf.Exp(-t * 30f) * 0.7f +
                          ((float)noise.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 42f) * 0.35f;
            }
            return data;
        }

        static float[] SynthFootstep(int rate)
        {
            float[] data = new float[rate / 6];
            System.Random noise = new System.Random(53);
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate;
                data[i] = ((float)noise.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 34f) * 0.42f +
                          Mathf.Sin(t * 48f * Mathf.PI * 2f) * Mathf.Exp(-t * 28f) * 0.3f;
            }
            return data;
        }

        static float[] SynthZombieAttack(int rate)
        {
            float[] data = new float[rate / 2];
            System.Random noise = new System.Random(67);
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate;
                float growl = Mathf.Sin(t * 43f * Mathf.PI * 2f) * 0.4f;
                float swipe = ((float)noise.NextDouble() * 2f - 1f) * Mathf.Exp(-Mathf.Pow((t - 0.24f) * 12f, 2f)) * 0.5f;
                data[i] = (growl + swipe) * Mathf.Exp(-t * 3.5f);
            }
            return data;
        }

        static float[] SynthPickup(int rate)
        {
            float[] data = new float[rate / 2];
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate;
                data[i] = (Mathf.Sin(t * 440f * Mathf.PI * 2f) + Mathf.Sin(t * 660f * Mathf.PI * 2f) * 0.5f) * Mathf.Exp(-t * 12f) * 0.35f;
            }
            return data;
        }

        static float[] SynthClick(int rate)
        {
            float[] data = new float[rate / 12];
            System.Random noise = new System.Random(89);
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate;
                data[i] = ((float)noise.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 90f) * 0.5f;
            }
            return data;
        }

        static float[] SynthWind(int rate)
        {
            int length = rate * 5;
            float[] data = new float[length];
            System.Random noise = new System.Random(157);
            float smooth = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / rate;
                float target = (float)noise.NextDouble() * 2f - 1f;
                smooth = Mathf.Lerp(smooth, target, 0.012f);
                float gust = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * 0.72f) * Mathf.Sin(t * 0.31f));
                data[i] = (smooth * 0.36f + Mathf.Sin(t * 84f * Mathf.PI * 2f) * 0.05f) * gust * FadeEdges(t, 5f, 0.6f);
            }
            return data;
        }

        static float[] SynthDoorCreak(int rate)
        {
            int length = rate * 4;
            float[] data = new float[length];
            System.Random noise = new System.Random(211);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / rate;
                float progress = Mathf.Clamp01(t / 3.6f);
                float baseFreq = Mathf.Lerp(148f, 62f, progress);
                float wobble = baseFreq * (1f + Mathf.Sin(t * 7.3f) * 0.12f + Mathf.Sin(t * 19f) * 0.04f);
                float groan = Mathf.Sin(t * wobble * Mathf.PI * 2f) * 0.34f;
                float rasp = ((float)noise.NextDouble() * 2f - 1f) * 0.12f * (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(t * 11f)));
                data[i] = (groan + rasp) * FadeEdges(t, 4f, 0.35f);
            }
            return data;
        }

        static float[] SynthThunder(int rate)
        {
            int length = rate * 6;
            float[] data = new float[length];
            System.Random noise = new System.Random(307);
            float smooth = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / rate;
                float target = (float)noise.NextDouble() * 2f - 1f;
                smooth = Mathf.Lerp(smooth, target, 0.045f);
                float crack = ((float)noise.NextDouble() * 2f - 1f) * Mathf.Exp(-Mathf.Max(0f, t - 0.18f) * 34f) * 0.45f;
                float rumble = smooth * 0.45f * Mathf.Exp(-t * 0.65f);
                data[i] = (crack + rumble) * FadeEdges(t, 6f, 0.25f);
            }
            return data;
        }

        static float Thump(float time, float start, float frequency, float decay)
        {
            float t = time - start;
            if (t < 0f) return 0f;
            return Mathf.Sin(t * frequency * Mathf.PI * 2f) * Mathf.Exp(-t * decay);
        }

        static float Click(float time, float at, System.Random noise)
        {
            float t = time - at;
            if (t < 0f || t > 0.035f) return 0f;
            return ((float)noise.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 120f);
        }

        static float FadeEdges(float time, float total, float fade)
        {
            return Mathf.Clamp01(Mathf.Min(time / fade, (total - time) / fade));
        }

        // ---------------------------------------------------------------- prefabs

        static Mesh CreateOrganicMesh(string name, float seed, float roughness)
        {
            const int rings = 12;
            const int segments = 16;
            string path = Meshes + "/" + name + ".asset";
            Delete(path);

            int rows = rings + 1;
            int cols = segments + 1;
            Vector3[] vertices = new Vector3[rows * cols];
            Vector2[] uvs = new Vector2[rows * cols];
            int[] triangles = new int[rings * segments * 6];

            for (int y = 0; y < rows; y++)
            {
                float v = (float)y / rings;
                float theta = v * Mathf.PI;
                for (int x = 0; x < cols; x++)
                {
                    float u = (float)x / segments;
                    float phi = u * Mathf.PI * 2f;
                    Vector3 unit = new Vector3(
                        Mathf.Sin(theta) * Mathf.Cos(phi),
                        Mathf.Cos(theta),
                        Mathf.Sin(theta) * Mathf.Sin(phi));

                    float coarse = Mathf.PerlinNoise(seed + unit.x * 1.7f + 11f, seed + unit.y * 2.3f + 7f);
                    float fine = Mathf.PerlinNoise(seed + unit.z * 4.1f + 31f, seed + unit.y * 5.3f + 19f);
                    float wrinkle = Mathf.Sin((unit.y * 6f + unit.x * 2f + seed) * 3.1f) * 0.5f + 0.5f;
                    float radius = 1f
                        + (coarse - 0.5f) * roughness
                        + (fine - 0.5f) * roughness * 0.55f
                        + (wrinkle - 0.5f) * roughness * 0.18f;

                    int index = y * cols + x;
                    vertices[index] = unit * radius;
                    uvs[index] = new Vector2(u, 1f - v);
                }
            }

            int triangle = 0;
            for (int y = 0; y < rings; y++)
            {
                for (int x = 0; x < segments; x++)
                {
                    int a = y * cols + x;
                    int b = a + cols;
                    triangles[triangle++] = a;
                    triangles[triangle++] = a + 1;
                    triangles[triangle++] = b;
                    triangles[triangle++] = a + 1;
                    triangles[triangle++] = b + 1;
                    triangles[triangle++] = b;
                }
            }

            Mesh mesh = new Mesh { name = name };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static GameObject CreateOrganic(Transform parent, string name, Mesh mesh, Vector3 localPosition, Vector3 localScale, Material material, bool headCollider)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;

            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;

            if (headCollider)
            {
                SphereCollider sphere = go.AddComponent<SphereCollider>();
                sphere.radius = 0.94f;
            }

            return go;
        }

        static void CreateFinger(Transform parent, string name, Vector3 localPosition, Vector3 euler, float length, float radius, Material material)
        {
            GameObject finger = CreatePrimitive(parent, name, PrimitiveType.Capsule, localPosition,
                new Vector3(radius * 2f, length * 0.5f, radius * 2f), material, false);
            finger.transform.localRotation = Quaternion.Euler(euler);
        }

        static void CreateTornStrip(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Vector3 euler, Material material)
        {
            GameObject strip = CreatePrimitive(parent, name, PrimitiveType.Cube, localPosition, localScale, material, false);
            strip.transform.localRotation = Quaternion.Euler(euler);
        }

        static GameObject CreateZombiePrefab(ZombieKind kind, float width, float height, float depth, string prefabName)
        {
            string path = ZombiePrefabs + "/" + prefabName + ".prefab";
            Delete(path);

            float seed = prefabName.Length * 3.7f + (int)kind * 5.3f;
            bool female = kind == ZombieKind.Female;
            bool brute = kind == ZombieKind.Brute;
            bool runner = kind == ZombieKind.Runner;
            bool spec = kind == ZombieKind.Shambler;

            GameObject root = new GameObject(prefabName);
            NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.32f * width;
            agent.height = 1.82f * height;
            agent.speed = 1.6f;
            agent.acceleration = 8f;
            agent.angularSpeed = 320f;
            agent.stoppingDistance = 1.2f;
            agent.autoBraking = true;

            CapsuleCollider body = root.AddComponent<CapsuleCollider>();
            body.radius = 0.36f * width;
            body.height = 1.82f * height;
            body.center = new Vector3(0f, 0.91f * height, 0f);

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform, false);
            visualRoot.transform.localScale = new Vector3(width, height, depth);
            visualRoot.transform.localRotation = Quaternion.Euler(spec ? 18f : 8f, 0f, female ? -2f : (brute ? 1f : 2f));

            Material skinMat = spec ? SpecSkin : (brute ? SkinBrute : (runner ? SkinBruised : Skin));
            Material clothMat = spec ? SpecShirt : (brute ? ClothOlive : (female ? ClothFemale : Cloth));
            Material pantsMat = spec ? SpecJeans : clothMat;
            Material eyeMat = spec ? SpecEyeGlow : EyeCloud;

            Mesh torsoMesh = CreateOrganicMesh(prefabName + "_Torso", seed + 1f, 0.2f);
            Mesh pelvisMesh = CreateOrganicMesh(prefabName + "_Pelvis", seed + 1.4f, 0.16f);
            Mesh headMesh = CreateOrganicMesh(prefabName + "_Head", seed + 2f, 0.14f);
            Mesh neckMesh = CreateOrganicMesh(prefabName + "_Neck", seed + 2.6f, 0.1f);
            Mesh upperArmMeshL = CreateOrganicMesh(prefabName + "_UpperArmL", seed + 3f, 0.16f);
            Mesh upperArmMeshR = CreateOrganicMesh(prefabName + "_UpperArmR", seed + 3.3f, 0.16f);
            Mesh forearmMeshL = CreateOrganicMesh(prefabName + "_ForearmL", seed + 3.6f, 0.18f);
            Mesh forearmMeshR = CreateOrganicMesh(prefabName + "_ForearmR", seed + 3.9f, 0.18f);
            Mesh handMeshL = CreateOrganicMesh(prefabName + "_HandL", seed + 4.2f, 0.12f);
            Mesh handMeshR = CreateOrganicMesh(prefabName + "_HandR", seed + 4.5f, 0.12f);
            Mesh thighMeshL = CreateOrganicMesh(prefabName + "_ThighL", seed + 5f, 0.18f);
            Mesh thighMeshR = CreateOrganicMesh(prefabName + "_ThighR", seed + 5.3f, 0.18f);
            Mesh shinMeshL = CreateOrganicMesh(prefabName + "_ShinL", seed + 5.6f, 0.2f);
            Mesh shinMeshR = CreateOrganicMesh(prefabName + "_ShinR", seed + 5.9f, 0.2f);

            // Keep the animated torso pivot at unit scale. The mesh carries the body size;
            // children such as the head and arms then use real-world dimensions instead of
            // being multiplied by the old (0.24, 0.37, 0.17) torso scale.
            Vector3 torsoScale = new Vector3(0.24f, 0.37f, 0.17f);
            GameObject torsoObject = new GameObject("Torso");
            torsoObject.transform.SetParent(visualRoot.transform, false);
            torsoObject.transform.localPosition = new Vector3(0f, 1.16f, 0.02f);
            Transform torso = torsoObject.transform;
            CreateOrganic(torso, "TorsoMesh", torsoMesh, Vector3.zero, torsoScale, clothMat, false);

            CreateOrganic(visualRoot.transform, "Pelvis", pelvisMesh,
                new Vector3(0f, 0.84f, 0f), new Vector3(0.2f, 0.16f, 0.15f), pantsMat, false);
            CreateOrganic(torso, "Neck", neckMesh,
                new Vector3(0f, 0.5f, 0.02f), new Vector3(0.072f, 0.11f, 0.072f), skinMat, false);

            CreatePrimitive(torso, "RibGore", PrimitiveType.Sphere, new Vector3(0.02f, 0.03f, 0.155f),
                new Vector3(0.16f, 0.13f, 0.04f), BloodFresh, false);
            for (int rib = 0; rib < 3; rib++)
                CreateTornStrip(torso, "ExposedRib_" + rib, new Vector3(-0.055f + rib * 0.055f, 0.03f - rib * 0.012f, 0.179f),
                    new Vector3(0.012f, 0.09f, 0.008f), new Vector3(0f, 0f, -12f + rib * 12f), Bone);
            CreateTornStrip(torso, "ChestTear", new Vector3(-0.09f, 0.12f, 0.155f), new Vector3(0.045f, 0.22f, 0.012f), new Vector3(0f, 0f, -14f), ScarTissue);
            CreateTornStrip(torso, "BellyTear", new Vector3(0.08f, -0.16f, 0.15f), new Vector3(0.06f, 0.15f, 0.012f), new Vector3(0f, 0f, 22f), ScarTissue);
            CreateTornStrip(torso, "BloodDrip_Chest", new Vector3(0.03f, -0.06f, 0.171f), new Vector3(0.032f, 0.24f, 0.006f), new Vector3(0f, 0f, -6f), BloodFresh);
            CreateTornStrip(torso, "BloodDrip_Side", new Vector3(-0.13f, -0.08f, 0.155f), new Vector3(0.02f, 0.18f, 0.006f), new Vector3(0f, 0f, 11f), Blood);
            CreateTornStrip(torso, "ShirtHem", new Vector3(0f, -0.34f, 0.14f), new Vector3(0.36f, 0.07f, 0.02f), new Vector3(0f, 0f, -3f), spec ? SpecShirtShadow : TornCloth);
            if (spec)
            {
                CreateOrganic(torso, "ChestStain", torsoMesh, new Vector3(-0.07f, 0.1f, 0.152f), new Vector3(0.095f, 0.12f, 0.008f), SpecStainA, false);
                CreateOrganic(torso, "ShoulderStain", torsoMesh, new Vector3(0.16f, 0.25f, 0.1f), new Vector3(0.07f, 0.06f, 0.008f), SpecStainB, false);
                CreateTornStrip(torso, "CollarTear", new Vector3(-0.05f, 0.35f, 0.13f), new Vector3(0.07f, 0.03f, 0.012f), new Vector3(0f, 0f, 18f), SpecStainA);
                CreateTornStrip(torso, "SleeveTear", new Vector3(-0.22f, 0.24f, 0.06f), new Vector3(0.04f, 0.1f, 0.012f), new Vector3(0f, 0f, -12f), SpecShirtShadow);
            }
            if (brute)
            {
                CreateOrganic(torso, "ShoulderMass_L", upperArmMeshL, new Vector3(-0.25f, 0.27f, 0f), new Vector3(0.13f, 0.11f, 0.13f), skinMat, false);
                CreateOrganic(torso, "ShoulderMass_R", upperArmMeshR, new Vector3(0.25f, 0.27f, 0f), new Vector3(0.13f, 0.11f, 0.13f), skinMat, false);
            }

            GameObject head = CreateOrganic(torso, "Head", headMesh,
                new Vector3(0f, 0.75f, 0.035f),
                female ? new Vector3(0.15f, 0.19f, 0.15f) : new Vector3(0.165f, 0.205f, 0.16f),
                skinMat, true);
            if (spec) head.transform.localRotation = Quaternion.Euler(10f, -5f, -24f);

            CreatePrimitive(head.transform, "EyeSocket_L", PrimitiveType.Sphere, new Vector3(-0.065f, 0.035f, 0.132f), new Vector3(0.052f, 0.033f, 0.016f), EyeSocket, false);
            CreatePrimitive(head.transform, "EyeSocket_R", PrimitiveType.Sphere, new Vector3(0.065f, 0.035f, 0.132f), new Vector3(0.052f, 0.033f, 0.016f), EyeSocket, false);
            CreatePrimitive(head.transform, "CloudedEye_L", PrimitiveType.Sphere, new Vector3(-0.065f, 0.032f, 0.145f), spec ? new Vector3(0.03f, 0.026f, 0.012f) : new Vector3(0.024f, 0.024f, 0.01f), eyeMat, false);
            CreatePrimitive(head.transform, "CloudedEye_R", PrimitiveType.Sphere, new Vector3(0.065f, 0.032f, 0.145f), spec ? new Vector3(0.03f, 0.026f, 0.012f) : new Vector3(0.024f, 0.024f, 0.01f), eyeMat, false);
            CreateTornStrip(head.transform, "Brow_L", new Vector3(-0.065f, 0.072f, 0.138f), new Vector3(0.07f, 0.012f, 0.012f), new Vector3(0f, 0f, -8f), SkinBruised);
            CreateTornStrip(head.transform, "Brow_R", new Vector3(0.065f, 0.07f, 0.138f), new Vector3(0.07f, 0.012f, 0.012f), new Vector3(0f, 0f, 7f), SkinBruised);
            CreateOrganic(head.transform, "Nose", headMesh, new Vector3(0f, -0.012f, 0.15f), new Vector3(0.032f, 0.055f, 0.042f), skinMat, false);
            CreateTornStrip(head.transform, "Mouth", new Vector3(0f, -0.105f, 0.142f), spec ? new Vector3(0.095f, 0.05f, 0.012f) : new Vector3(0.085f, 0.012f, 0.01f), Vector3.zero, spec ? SpecMouth : EyeSocket);
            CreateOrganic(head.transform, "MouthGore", headMesh, new Vector3(0f, -0.125f, 0.153f), new Vector3(0.072f, 0.026f, 0.012f), BloodFresh, false);
            for (int tooth = -2; tooth <= 2; tooth++)
                CreatePrimitive(head.transform, "Tooth_" + tooth, PrimitiveType.Cube, new Vector3(tooth * 0.016f, -0.105f, 0.151f),
                    new Vector3(0.011f, 0.013f, 0.008f), Bone, false);
            CreateTornStrip(head.transform, "EyeBleed_L", new Vector3(-0.066f, -0.014f, 0.153f), new Vector3(0.016f, 0.075f, 0.006f), new Vector3(0f, 0f, -12f), BloodFresh);
            CreateTornStrip(head.transform, "EyeBleed_R", new Vector3(0.066f, -0.008f, 0.153f), new Vector3(0.013f, 0.06f, 0.006f), new Vector3(0f, 0f, 9f), Blood);
            CreateOrganic(head.transform, "CheekWound", headMesh, new Vector3(0.095f, -0.04f, 0.128f), new Vector3(0.042f, 0.028f, 0.012f), ScarTissue, false);
            CreateOrganic(head.transform, "CheekBlood", headMesh, new Vector3(0.099f, -0.072f, 0.14f), new Vector3(0.032f, 0.04f, 0.008f), BloodFresh, false);
            CreateTornStrip(head.transform, "Scar", new Vector3(-0.01f, -0.055f, 0.151f), new Vector3(0.012f, 0.11f, 0.008f), new Vector3(0f, 0f, 24f), ScarTissue);
            CreateTornStrip(head.transform, "Vein", new Vector3(-0.115f, -0.015f, 0.112f), new Vector3(0.008f, 0.1f, 0.008f), new Vector3(0f, 0f, -18f), ScarTissue);
            if (spec)
            {
                CreateOrganic(head.transform, "ScalpPeel_L", headMesh, new Vector3(-0.08f, 0.13f, 0.07f), new Vector3(0.052f, 0.038f, 0.01f), SpecDecayA, false);
                CreateOrganic(head.transform, "ScalpPeel_R", headMesh, new Vector3(0.075f, 0.145f, 0.055f), new Vector3(0.045f, 0.03f, 0.01f), SpecDecayB, false);
                CreateOrganic(head.transform, "HollowCheek_L", headMesh, new Vector3(-0.1f, -0.055f, 0.115f), new Vector3(0.045f, 0.05f, 0.01f), SpecSkinShadow, false);
                CreateOrganic(head.transform, "TornEar", headMesh, new Vector3(-0.16f, -0.01f, 0.02f), new Vector3(0.028f, 0.052f, 0.018f), SpecDecayA, false);
                CreateTornStrip(head.transform, "ScalpSplit", new Vector3(0.02f, 0.16f, 0.09f), new Vector3(0.012f, 0.1f, 0.008f), new Vector3(0f, 0f, -28f), ScarTissue);
            }
            if (runner)
            {
                for (int claw = 0; claw < 3; claw++)
                    CreateTornStrip(head.transform, "ClawMark_" + claw, new Vector3(-0.06f + claw * 0.055f, 0.09f - claw * 0.012f, 0.148f),
                        new Vector3(0.012f, 0.095f, 0.006f), new Vector3(0f, 0f, 18f - claw * 16f), BloodFresh);
            }
            if (brute)
            {
                CreateTornStrip(head.transform, "ScalpScar", new Vector3(0.02f, 0.13f, 0.11f), new Vector3(0.012f, 0.12f, 0.008f), new Vector3(0f, 0f, 38f), ScarTissue);
                CreateOrganic(head.transform, "ScalpGore", headMesh, new Vector3(-0.03f, 0.145f, 0.1f), new Vector3(0.07f, 0.025f, 0.012f), Blood, false);
            }

            if (female)
            {
                GameObject hairCap = CreateOrganic(head.transform, "HairCap", headMesh, new Vector3(0f, 0.08f, -0.02f), new Vector3(0.16f, 0.14f, 0.16f), Hair, false);
                hairCap.transform.localRotation = Quaternion.Euler(0f, 0f, 4f);
                GameObject strandL = CreateOrganic(head.transform, "HairStrand_L", headMesh, new Vector3(-0.14f, -0.1f, -0.045f), new Vector3(0.04f, 0.19f, 0.045f), Hair, false);
                strandL.transform.localRotation = Quaternion.Euler(0f, 0f, -9f);
                GameObject strandR = CreateOrganic(head.transform, "HairStrand_R", headMesh, new Vector3(0.14f, -0.1f, -0.045f), new Vector3(0.04f, 0.21f, 0.045f), Hair, false);
                strandR.transform.localRotation = Quaternion.Euler(0f, 0f, 11f);
                CreateOrganic(head.transform, "HairBack", headMesh, new Vector3(0f, -0.09f, -0.12f), new Vector3(0.12f, 0.2f, 0.05f), Hair, false);
            }
            else if (!brute && !spec)
            {
                GameObject hairCap = CreateOrganic(head.transform, "MattedHair", headMesh, new Vector3(0f, 0.1f, -0.025f), new Vector3(runner ? 0.155f : 0.17f, 0.11f, 0.16f), Hair, false);
                hairCap.transform.localRotation = Quaternion.Euler(0f, 0f, female ? -4f : 3f);
                CreateOrganic(head.transform, "HairTuft", headMesh, new Vector3(-0.1f, 0.09f, 0.08f), new Vector3(0.045f, 0.05f, 0.045f), Hair, false);
                if (runner)
                    CreateOrganic(head.transform, "HairTuft_R", headMesh, new Vector3(0.11f, 0.07f, 0.06f), new Vector3(0.04f, 0.06f, 0.04f), Hair, false);
            }

            float armRadius = brute ? 0.085f : (runner ? 0.055f : 0.068f);
            float forearmRadius = brute ? 0.072f : (runner ? 0.045f : 0.055f);
            Transform upperArmL = CreateLimb(torso, "UpperArm_L", upperArmMeshL, new Vector3(-0.25f, 0.28f, 0f), 0.44f, armRadius, clothMat);
            Transform upperArmR = CreateLimb(torso, "UpperArm_R", upperArmMeshR, new Vector3(0.25f, 0.28f, 0f), 0.44f, armRadius, clothMat);
            Transform forearmL = CreateLimb(upperArmL, "Forearm_L", forearmMeshL, new Vector3(0f, -0.44f, 0f), 0.4f, forearmRadius, skinMat);
            Transform forearmR = CreateLimb(upperArmR, "Forearm_R", forearmMeshR, new Vector3(0f, -0.44f, 0f), 0.4f, forearmRadius, skinMat);

            CreateOrganic(upperArmL, "ArmWound_L", upperArmMeshL, new Vector3(0f, -0.2f, 0.08f), new Vector3(0.05f, 0.075f, 0.016f), BloodFresh, false);
            CreateOrganic(upperArmR, "ArmWound_R", upperArmMeshR, new Vector3(0f, -0.2f, 0.08f), new Vector3(0.045f, 0.065f, 0.015f), Blood, false);
            CreateTornStrip(forearmL, "ForearmBlood_L", new Vector3(0f, -0.18f, 0.07f), new Vector3(0.04f, 0.16f, 0.01f), new Vector3(0f, 0f, -8f), BloodFresh);
            CreateTornStrip(forearmR, "ForearmBlood_R", new Vector3(0f, -0.18f, 0.07f), new Vector3(0.035f, 0.14f, 0.01f), new Vector3(0f, 0f, 7f), Blood);
            if (spec)
            {
                CreateTornStrip(forearmL, "Tendon_L", new Vector3(-0.03f, -0.2f, 0.072f), new Vector3(0.01f, 0.22f, 0.008f), new Vector3(0f, 0f, -6f), SpecSkinHighlight);
                CreateTornStrip(forearmR, "Tendon_R", new Vector3(0.03f, -0.2f, 0.072f), new Vector3(0.009f, 0.2f, 0.008f), new Vector3(0f, 0f, 8f), SpecDecayB);
                CreateTornStrip(upperArmL, "Veins_L", new Vector3(-0.04f, -0.16f, 0.075f), new Vector3(0.008f, 0.18f, 0.008f), new Vector3(0f, 0f, 14f), SpecSkinShadow);
            }

            GameObject handLeft = CreateOrganic(forearmL, "DamagedHand_L", handMeshL, new Vector3(0f, -0.4f, 0.015f), new Vector3(0.065f, 0.085f, 0.045f), skinMat, false);
            GameObject handRight = CreateOrganic(forearmR, "DamagedHand_R", handMeshR, new Vector3(0f, -0.4f, 0.015f), new Vector3(0.065f, 0.085f, 0.045f), skinMat, false);
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * 0.027f;
                CreateFinger(handLeft.transform, "Finger_L_" + i, new Vector3(x, -0.09f, 0.012f), new Vector3(8f, 0f, 0f), 0.075f, 0.011f, skinMat);
                CreateFinger(handRight.transform, "Finger_R_" + i, new Vector3(x, -0.09f, 0.012f), new Vector3(8f, 0f, 0f), 0.075f, 0.011f, skinMat);
            }
            CreateFinger(handLeft.transform, "Thumb_L", new Vector3(-0.06f, -0.02f, 0.025f), new Vector3(16f, 0f, 54f), 0.06f, 0.014f, skinMat);
            CreateFinger(handRight.transform, "Thumb_R", new Vector3(0.06f, -0.02f, 0.025f), new Vector3(16f, 0f, -54f), 0.06f, 0.014f, skinMat);
            CreateOrganic(handLeft.transform, "FingertipGore_L", handMeshL, new Vector3(0f, -0.105f, 0.02f), new Vector3(0.045f, 0.018f, 0.02f), BloodFresh, false);
            CreateOrganic(handRight.transform, "FingertipGore_R", handMeshR, new Vector3(0f, -0.105f, 0.02f), new Vector3(0.045f, 0.018f, 0.02f), BloodFresh, false);

            float legRadius = brute ? 0.105f : (runner ? 0.075f : 0.088f);
            Transform thighL = CreateLimb(visualRoot.transform, "Thigh_L", thighMeshL, new Vector3(-0.115f, 0.82f, 0f), 0.46f, legRadius, pantsMat);
            Transform thighR = CreateLimb(visualRoot.transform, "Thigh_R", thighMeshR, new Vector3(0.115f, 0.82f, 0f), 0.46f, legRadius, pantsMat);
            Transform shinL = CreateLimb(thighL, "Shin_L", shinMeshL, new Vector3(0f, -0.46f, 0f), 0.42f, legRadius * 0.78f, pantsMat);
            Transform shinR = CreateLimb(thighR, "Shin_R", shinMeshR, new Vector3(0f, -0.46f, 0f), 0.42f, legRadius * 0.78f, pantsMat);

            if (spec)
            {
                GameObject footL = CreateOrganic(shinL, "BareFoot_L", handMeshL, new Vector3(0f, -0.45f, 0.075f), new Vector3(0.085f, 0.045f, 0.16f), SpecFeet, false);
                GameObject footR = CreateOrganic(shinR, "BareFoot_R", handMeshR, new Vector3(0f, -0.45f, 0.075f), new Vector3(0.085f, 0.045f, 0.16f), SpecFeet, false);
                footL.transform.localRotation = Quaternion.Euler(-8f, 0f, -4f);
                footR.transform.localRotation = Quaternion.Euler(-8f, 0f, 6f);
                CreateOrganic(footL.transform, "FootDirt_L", handMeshL, new Vector3(0f, -0.02f, 0.05f), new Vector3(0.06f, 0.02f, 0.09f), SpecFeetDirt, false);
                CreateOrganic(footR.transform, "FootDirt_R", handMeshR, new Vector3(0f, -0.02f, 0.05f), new Vector3(0.055f, 0.02f, 0.085f), SpecFeetDirt, false);
                for (int toe = 0; toe < 4; toe++)
                {
                    float tx = (toe - 1.5f) * 0.027f;
                    CreateFinger(footL.transform, "Toe_L_" + toe, new Vector3(tx, -0.01f, 0.14f), new Vector3(90f, 0f, 0f), 0.045f, 0.012f, SpecFeet);
                    CreateFinger(footR.transform, "Toe_R_" + toe, new Vector3(tx, -0.01f, 0.14f), new Vector3(90f, 0f, 0f), 0.045f, 0.012f, SpecFeet);
                }
            }
            else
            {
                GameObject shoeL = CreatePrimitive(shinL, "Shoe_L", PrimitiveType.Cube, new Vector3(0f, -0.42f, 0.035f), new Vector3(0.13f, 0.065f, 0.2f), Glove, false);
                shoeL.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                GameObject shoeR = CreatePrimitive(shinR, "Shoe_R", PrimitiveType.Cube, new Vector3(0f, -0.42f, 0.035f), new Vector3(0.13f, 0.065f, 0.2f), Glove, false);
                shoeR.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            }
            CreateTornStrip(visualRoot.transform, "TornTrouser_L", new Vector3(-0.115f, 0.46f, 0.115f), new Vector3(0.13f, 0.1f, 0.015f), new Vector3(0f, 0f, 8f), spec ? SpecJeansShadow : TornCloth);
            CreateTornStrip(visualRoot.transform, "TornTrouser_R", new Vector3(0.115f, 0.5f, 0.115f), new Vector3(0.12f, 0.08f, 0.015f), new Vector3(0f, 0f, -11f), spec ? SpecJeansShadow : TornCloth);
            if (spec)
            {
                CreateOrganic(thighL, "ThighRust_L", thighMeshL, new Vector3(0f, -0.12f, 0.085f), new Vector3(0.07f, 0.09f, 0.01f), SpecJeansRust, false);
                CreateOrganic(thighR, "ThighDirt_R", thighMeshR, new Vector3(0f, -0.18f, 0.085f), new Vector3(0.065f, 0.085f, 0.01f), SpecJeansDirt, false);
                CreateTornStrip(shinL, "HemStain_L", new Vector3(0f, -0.34f, 0.075f), new Vector3(0.12f, 0.06f, 0.01f), new Vector3(0f, 0f, -5f), SpecJeansDirt);
                CreateTornStrip(shinR, "HemStain_R", new Vector3(0f, -0.34f, 0.075f), new Vector3(0.11f, 0.06f, 0.01f), new Vector3(0f, 0f, 7f), SpecJeansRust);
            }
            CreateOrganic(shinL, "KneeGore_L", shinMeshL, new Vector3(0f, -0.12f, 0.08f), new Vector3(0.055f, 0.045f, 0.016f), Blood, false);
            CreateOrganic(shinR, "KneeGore_R", shinMeshR, new Vector3(0f, -0.1f, 0.08f), new Vector3(0.045f, 0.04f, 0.014f), BloodFresh, false);

            // Child positions were authored against the old scaled torso. Convert them to
            // the unit-scale pivot so the head, neck, arms and gore keep their real size.
            foreach (Transform child in torso)
            {
                if (child.name == "TorsoMesh")
                    continue;
                child.localPosition = Vector3.Scale(child.localPosition, torsoScale);
            }

            Zombie zombie = root.AddComponent<Zombie>();
            zombie.kind = kind;
            zombie.visualRoot = visualRoot.transform;
            zombie.torso = torso;
            zombie.head = head.transform;
            zombie.upperArmL = upperArmL;
            zombie.upperArmR = upperArmR;
            zombie.forearmL = forearmL;
            zombie.forearmR = forearmR;
            zombie.thighL = thighL;
            zombie.thighR = thighR;
            zombie.proceduralMotion = true;
            zombie.referencePose = spec;

            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        static Transform CreateLimb(Transform parent, string name, Mesh organicMesh, Vector3 localPosition, float length, float radius, Material material)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = localPosition;
            CreateOrganic(pivot.transform, name + "_Mesh", organicMesh, new Vector3(0f, -length * 0.5f, 0f), new Vector3(radius, length * 0.5f, radius), material, false);
            return pivot.transform;
        }

        static GameObject CreatePrimitive(Transform parent, string name, PrimitiveType type, Vector3 localPosition, Vector3 localScale, Material material, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
            Collider collider = go.GetComponent<Collider>();
            if (!keepCollider && collider != null)
                UnityEngine.Object.DestroyImmediate(collider);
            return go;
        }

        static GameObject CreateRiflePrefab()
        {
            string path = Prefabs + "/Rifle_Viewmodel.prefab";
            Delete(path);

            GameObject root = new GameObject("Rifle_Viewmodel");
            Quaternion id = Quaternion.identity;

            // Lower and upper receiver: layered planes break up the toy-like single box silhouette.
            RiflePart(root.transform, "LowerReceiver", PrimitiveType.Cube, new Vector3(0f, -0.045f, -0.02f), new Vector3(0.1f, 0.07f, 0.32f), RifleMetal, id);
            RiflePart(root.transform, "UpperReceiver", PrimitiveType.Cube, new Vector3(0f, 0.045f, 0.015f), new Vector3(0.105f, 0.075f, 0.38f), RifleMetal, id);
            RiflePart(root.transform, "ReceiverSide_L", PrimitiveType.Cube, new Vector3(-0.056f, 0.015f, -0.01f), new Vector3(0.008f, 0.075f, 0.27f), RifleWear, id);
            RiflePart(root.transform, "ReceiverSide_R", PrimitiveType.Cube, new Vector3(0.056f, 0.015f, -0.01f), new Vector3(0.008f, 0.075f, 0.27f), RifleWear, id);
            RiflePart(root.transform, "EjectionPort", PrimitiveType.Cube, new Vector3(0.061f, 0.035f, 0.005f), new Vector3(0.008f, 0.042f, 0.11f), RifleRubber, id);
            RiflePart(root.transform, "EjectionLip", PrimitiveType.Cube, new Vector3(0.065f, 0.061f, 0.005f), new Vector3(0.01f, 0.008f, 0.12f), RifleMetal, id);
            RiflePart(root.transform, "BoltCatch", PrimitiveType.Cube, new Vector3(0.065f, -0.01f, -0.055f), new Vector3(0.012f, 0.026f, 0.035f), RifleMetal, id);
            RiflePart(root.transform, "ChargingHandle", PrimitiveType.Cylinder, new Vector3(0.07f, 0.08f, -0.045f), new Vector3(0.012f, 0.05f, 0.012f), RifleWear, Quaternion.Euler(0f, 0f, 90f));
            RiflePart(root.transform, "ChargingKnob", PrimitiveType.Sphere, new Vector3(0.1f, 0.08f, -0.045f), new Vector3(0.022f, 0.022f, 0.022f), RifleMetal, id);

            // Trigger group and angled polymer grip.
            RiflePart(root.transform, "TriggerGuardBottom", PrimitiveType.Cube, new Vector3(0f, -0.105f, -0.065f), new Vector3(0.045f, 0.008f, 0.1f), RifleMetal, id);
            RiflePart(root.transform, "TriggerGuardFront", PrimitiveType.Cube, new Vector3(0f, -0.075f, -0.015f), new Vector3(0.008f, 0.055f, 0.008f), RifleMetal, id);
            RiflePart(root.transform, "TriggerGuardRear", PrimitiveType.Cube, new Vector3(0f, -0.075f, -0.115f), new Vector3(0.008f, 0.055f, 0.008f), RifleMetal, id);
            RiflePart(root.transform, "Trigger", PrimitiveType.Cube, new Vector3(0f, -0.083f, -0.065f), new Vector3(0.01f, 0.055f, 0.018f), RifleWear, Quaternion.Euler(-12f, 0f, 0f));
            RiflePart(root.transform, "PistolGrip", PrimitiveType.Capsule, new Vector3(0f, -0.17f, -0.17f), new Vector3(0.075f, 0.17f, 0.085f), RiflePolymer, Quaternion.Euler(-14f, 0f, 0f));
            for (int i = 0; i < 4; i++)
                RiflePart(root.transform, "GripRidge_" + i, PrimitiveType.Cube, new Vector3(0f, -0.14f - i * 0.025f, -0.205f), new Vector3(0.066f, 0.008f, 0.05f), RifleRubber, Quaternion.Euler(-14f, 0f, 0f));

            // Curved magazine built from stepped segments instead of one straight block.
            RiflePart(root.transform, "MagWell", PrimitiveType.Cube, new Vector3(0f, -0.105f, 0.04f), new Vector3(0.095f, 0.065f, 0.13f), RiflePolymer, id);
            RiflePart(root.transform, "Magazine_Upper", PrimitiveType.Cube, new Vector3(0f, -0.17f, 0.05f), new Vector3(0.08f, 0.12f, 0.115f), RiflePolymer, Quaternion.Euler(10f, 0f, 0f));
            RiflePart(root.transform, "Magazine_Middle", PrimitiveType.Cube, new Vector3(0f, -0.25f, 0.08f), new Vector3(0.078f, 0.12f, 0.105f), RiflePolymer, Quaternion.Euler(25f, 0f, 0f));
            RiflePart(root.transform, "Magazine_Lower", PrimitiveType.Cube, new Vector3(0f, -0.32f, 0.12f), new Vector3(0.072f, 0.1f, 0.095f), RiflePolymer, Quaternion.Euler(40f, 0f, 0f));
            RiflePart(root.transform, "Magazine_FloorPlate", PrimitiveType.Cube, new Vector3(0f, -0.37f, 0.14f), new Vector3(0.085f, 0.016f, 0.11f), RifleRubber, Quaternion.Euler(40f, 0f, 0f));
            for (int i = 0; i < 4; i++)
                RiflePart(root.transform, "MagRib_" + i, PrimitiveType.Cube, new Vector3(0.045f, -0.18f - i * 0.055f, 0.055f + i * 0.024f), new Vector3(0.008f, 0.018f, 0.07f), RifleWear, Quaternion.Euler(10f + i * 10f, 0f, 0f));

            // Adjustable stock with buffer tube, cheek rest and rubber buttpad.
            RiflePart(root.transform, "BufferTube", PrimitiveType.Cylinder, new Vector3(0f, -0.03f, -0.29f), new Vector3(0.028f, 0.2f, 0.028f), RifleMetal, Quaternion.Euler(90f, 0f, 0f));
            RiflePart(root.transform, "BufferCap", PrimitiveType.Cube, new Vector3(0f, -0.03f, -0.4f), new Vector3(0.055f, 0.055f, 0.02f), RifleMetal, id);
            RiflePart(root.transform, "StockBody", PrimitiveType.Cube, new Vector3(0f, -0.055f, -0.45f), new Vector3(0.095f, 0.13f, 0.13f), RiflePolymer, id);
            RiflePart(root.transform, "StockCheekRest", PrimitiveType.Cube, new Vector3(0f, 0.035f, -0.43f), new Vector3(0.085f, 0.035f, 0.12f), RiflePolymer, id);
            RiflePart(root.transform, "StockButtpad", PrimitiveType.Cube, new Vector3(0f, -0.055f, -0.52f), new Vector3(0.105f, 0.15f, 0.025f), RifleRubber, id);
            RiflePart(root.transform, "StockCutout_L", PrimitiveType.Cube, new Vector3(-0.05f, -0.07f, -0.45f), new Vector3(0.008f, 0.06f, 0.075f), RifleRubber, id);
            RiflePart(root.transform, "StockCutout_R", PrimitiveType.Cube, new Vector3(0.05f, -0.07f, -0.45f), new Vector3(0.008f, 0.06f, 0.075f), RifleRubber, id);

            // Free-floating handguard with top and side rails, ventilation and grip ridges.
            RiflePart(root.transform, "Handguard", PrimitiveType.Cube, new Vector3(0f, 0.005f, 0.28f), new Vector3(0.095f, 0.09f, 0.31f), RiflePolymer, id);
            RiflePart(root.transform, "HandguardTopRail", PrimitiveType.Cube, new Vector3(0f, 0.058f, 0.28f), new Vector3(0.075f, 0.015f, 0.3f), RifleMetal, id);
            RiflePart(root.transform, "HandguardRail_L", PrimitiveType.Cube, new Vector3(-0.054f, 0.005f, 0.28f), new Vector3(0.012f, 0.045f, 0.28f), RifleMetal, id);
            RiflePart(root.transform, "HandguardRail_R", PrimitiveType.Cube, new Vector3(0.054f, 0.005f, 0.28f), new Vector3(0.012f, 0.045f, 0.28f), RifleMetal, id);
            for (int i = 0; i < 12; i++)
                RiflePart(root.transform, "TopRailTooth_" + i, PrimitiveType.Cube, new Vector3(0f, 0.071f, 0.145f + i * 0.024f), new Vector3(0.07f, 0.012f, 0.012f), RifleWear, id);
            for (int i = 0; i < 8; i++)
            {
                RiflePart(root.transform, "SideRailTooth_L_" + i, PrimitiveType.Cube, new Vector3(-0.063f, 0.005f, 0.17f + i * 0.03f), new Vector3(0.008f, 0.025f, 0.012f), RifleWear, id);
                RiflePart(root.transform, "SideRailTooth_R_" + i, PrimitiveType.Cube, new Vector3(0.063f, 0.005f, 0.17f + i * 0.03f), new Vector3(0.008f, 0.025f, 0.012f), RifleWear, id);
            }
            for (int i = 0; i < 4; i++)
            {
                RiflePart(root.transform, "HandguardVent_L_" + i, PrimitiveType.Cube, new Vector3(-0.052f, 0.008f, 0.21f + i * 0.055f), new Vector3(0.006f, 0.035f, 0.035f), RifleRubber, id);
                RiflePart(root.transform, "HandguardVent_R_" + i, PrimitiveType.Cube, new Vector3(0.052f, 0.008f, 0.21f + i * 0.055f), new Vector3(0.006f, 0.035f, 0.035f), RifleRubber, id);
                RiflePart(root.transform, "HandguardRidge_" + i, PrimitiveType.Cube, new Vector3(0f, -0.045f, 0.2f + i * 0.045f), new Vector3(0.08f, 0.012f, 0.025f), RifleWear, id);
            }

            // Barrel, gas block, front sight and a slotted muzzle brake.
            RiflePart(root.transform, "Barrel", PrimitiveType.Cylinder, new Vector3(0f, 0.005f, 0.56f), new Vector3(0.018f, 0.36f, 0.018f), RifleMetal, Quaternion.Euler(90f, 0f, 0f));
            RiflePart(root.transform, "GasBlock", PrimitiveType.Cube, new Vector3(0f, 0.024f, 0.65f), new Vector3(0.055f, 0.05f, 0.05f), RifleWear, id);
            RiflePart(root.transform, "FrontSightBase", PrimitiveType.Cube, new Vector3(0f, 0.065f, 0.65f), new Vector3(0.045f, 0.075f, 0.03f), RifleMetal, id);
            RiflePart(root.transform, "FrontSightPost", PrimitiveType.Cube, new Vector3(0f, 0.11f, 0.65f), new Vector3(0.008f, 0.035f, 0.008f), RifleRubber, id);
            RiflePart(root.transform, "MuzzleBrake", PrimitiveType.Cylinder, new Vector3(0f, 0.005f, 0.76f), new Vector3(0.026f, 0.08f, 0.026f), RifleWear, Quaternion.Euler(90f, 0f, 0f));
            RiflePart(root.transform, "BrakeSlot_L", PrimitiveType.Cube, new Vector3(-0.027f, 0.005f, 0.76f), new Vector3(0.006f, 0.025f, 0.02f), RifleRubber, id);
            RiflePart(root.transform, "BrakeSlot_R", PrimitiveType.Cube, new Vector3(0.027f, 0.005f, 0.76f), new Vector3(0.006f, 0.025f, 0.02f), RifleRubber, id);

            // Low-profile reflex sight with dark glass and a small illuminated dot.
            RiflePart(root.transform, "OpticBase", PrimitiveType.Cube, new Vector3(0f, 0.09f, -0.02f), new Vector3(0.07f, 0.02f, 0.12f), RifleMetal, id);
            RiflePart(root.transform, "OpticHousing", PrimitiveType.Cube, new Vector3(0f, 0.13f, -0.02f), new Vector3(0.075f, 0.06f, 0.085f), RifleMetal, id);
            RiflePart(root.transform, "OpticLens", PrimitiveType.Cube, new Vector3(0f, 0.13f, 0.028f), new Vector3(0.055f, 0.045f, 0.008f), RifleLens, id);
            RiflePart(root.transform, "OpticRearLens", PrimitiveType.Cube, new Vector3(0f, 0.13f, -0.068f), new Vector3(0.055f, 0.045f, 0.008f), RifleLens, id);
            RiflePart(root.transform, "OpticTurret", PrimitiveType.Cylinder, new Vector3(0f, 0.17f, -0.02f), new Vector3(0.014f, 0.018f, 0.014f), RifleWear, id);
            RiflePart(root.transform, "ReticleDot", PrimitiveType.Sphere, new Vector3(0f, 0.13f, 0.034f), new Vector3(0.006f, 0.006f, 0.006f), RifleDot, id);

            // Hands: palms, individual fingers and sleeves read better than single capsules.
            RiflePart(root.transform, "TriggerPalm", PrimitiveType.Capsule, new Vector3(0.065f, -0.19f, -0.15f), new Vector3(0.095f, 0.16f, 0.09f), Glove, Quaternion.Euler(35f, 0f, -18f));
            for (int i = 0; i < 3; i++)
                RiflePart(root.transform, "TriggerFinger_" + i, PrimitiveType.Capsule, new Vector3(0.04f + i * 0.015f, -0.235f - i * 0.005f, -0.11f), new Vector3(0.032f, 0.09f, 0.032f), Glove, Quaternion.Euler(15f, 0f, 0f));
            RiflePart(root.transform, "TriggerThumb", PrimitiveType.Capsule, new Vector3(0.075f, -0.16f, -0.09f), new Vector3(0.035f, 0.08f, 0.035f), Glove, Quaternion.Euler(50f, 0f, 20f));
            RiflePart(root.transform, "SupportPalm", PrimitiveType.Capsule, new Vector3(-0.085f, -0.085f, 0.31f), new Vector3(0.1f, 0.14f, 0.09f), Glove, Quaternion.Euler(70f, 0f, 20f));
            for (int i = 0; i < 3; i++)
                RiflePart(root.transform, "SupportFinger_" + i, PrimitiveType.Capsule, new Vector3(-0.055f - i * 0.012f, -0.12f, 0.3f + i * 0.018f), new Vector3(0.035f, 0.1f, 0.035f), Glove, Quaternion.Euler(70f, 0f, -10f));
            RiflePart(root.transform, "SupportThumb", PrimitiveType.Capsule, new Vector3(-0.06f, -0.06f, 0.36f), new Vector3(0.035f, 0.08f, 0.035f), Glove, Quaternion.Euler(85f, 0f, 25f));
            RiflePart(root.transform, "SupportSleeve", PrimitiveType.Capsule, new Vector3(-0.15f, -0.23f, 0.43f), new Vector3(0.12f, 0.25f, 0.12f), Cloth, Quaternion.Euler(52f, 0f, 20f));
            RiflePart(root.transform, "TriggerSleeve", PrimitiveType.Capsule, new Vector3(0.12f, -0.3f, -0.25f), new Vector3(0.11f, 0.22f, 0.11f), Cloth, Quaternion.Euler(28f, 0f, -15f));

            // Short-range fill keeps the viewmodel readable without lighting the whole level.
            GameObject fillGo = new GameObject("WeaponFillLight");
            fillGo.transform.SetParent(root.transform, false);
            fillGo.transform.localPosition = new Vector3(0.18f, 0.22f, 0.35f);
            Light fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(0.72f, 0.77f, 0.84f);
            fill.intensity = 1.35f;
            fill.range = 1.6f;
            fill.shadows = LightShadows.None;
            fill.renderMode = LightRenderMode.ForcePixel;

            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(root.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0.005f, 0.8f);

            GameObject lightGo = new GameObject("MuzzleLight");
            lightGo.transform.SetParent(muzzle.transform, false);
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.58f, 0.24f);
            light.intensity = 0f;
            light.range = 6f;
            light.enabled = false;

            GameObject flashGo = new GameObject("MuzzleFlash");
            flashGo.transform.SetParent(muzzle.transform, false);
            ParticleSystem flash = flashGo.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = flash.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.startColor = new Color(1f, 0.62f, 0.2f, 0.95f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            ParticleSystem.EmissionModule emission = flash.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });
            ParticleSystem.ShapeModule shape = flash.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f;
            shape.radius = 0.02f;
            ParticleSystemRenderer flashRenderer = flash.GetComponent<ParticleSystemRenderer>();
            flashRenderer.material = Muzzle;
            flashRenderer.renderMode = ParticleSystemRenderMode.Billboard;

            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        static GameObject RiflePart(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Quaternion rotation)
        {
            GameObject part = CreatePrimitive(parent, name, type, position, scale, material, false);
            part.transform.localRotation = rotation;
            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = true;
            }
            return part;
        }

        static GameObject CreateFlashlightPrefab()
        {
            string path = Prefabs + "/Flashlight_Viewmodel.prefab";
            Delete(path);

            GameObject root = new GameObject("Flashlight_Viewmodel");
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localRotation = Quaternion.Euler(6f, -7f, -5f);

            CreatePrimitive(visual.transform, "Body", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f),
                new Vector3(0.042f, 0.19f, 0.042f), Weapon, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreatePrimitive(visual.transform, "Head", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.19f),
                new Vector3(0.072f, 0.075f, 0.072f), Weapon, false).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreatePrimitive(visual.transform, "Reflector", PrimitiveType.Sphere, new Vector3(0f, 0f, 0.222f),
                new Vector3(0.052f, 0.012f, 0.052f), Metal, false);
            CreatePrimitive(visual.transform, "Lens", PrimitiveType.Sphere, new Vector3(0f, 0f, 0.232f),
                new Vector3(0.046f, 0.01f, 0.046f), FlashlightLens, false);
            CreatePrimitive(visual.transform, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.1f, -0.025f),
                new Vector3(0.07f, 0.16f, 0.085f), Stock, false).transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
            CreatePrimitive(visual.transform, "HoldingHand", PrimitiveType.Capsule, new Vector3(0.012f, -0.145f, -0.025f),
                new Vector3(0.1f, 0.16f, 0.1f), Glove, false).transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            CreatePrimitive(visual.transform, "Sleeve", PrimitiveType.Capsule, new Vector3(0.06f, -0.32f, -0.1f),
                new Vector3(0.12f, 0.24f, 0.12f), ClothOlive, false).transform.localRotation = Quaternion.Euler(-22f, 0f, -26f);

            GameObject beamGo = new GameObject("HandFlashlight");
            beamGo.transform.SetParent(root.transform, false);
            beamGo.transform.localPosition = new Vector3(0f, 0f, 0.22f);
            Light beam = beamGo.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.color = new Color(0.96f, 0.93f, 0.8f);
            beam.intensity = 15f;
            beam.range = 30f;
            beam.spotAngle = 54f;
            beam.innerSpotAngle = 26f;
            beam.shadows = LightShadows.Soft;
            beam.shadowStrength = 0.72f;
            beam.shadowBias = 0.035f;
            beam.shadowNearPlane = 0.12f;
            beam.renderMode = LightRenderMode.ForcePixel;
            beam.enabled = true;

            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        static GameObject CreateBloodBurstPrefab()
        {
            string path = Prefabs + "/BloodBurst.prefab";
            Delete(path);

            GameObject root = new GameObject("BloodBurst");
            ParticleSystem particles = root.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.52f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.065f);
            main.startColor = new Color(0.55f, 0.02f, 0.012f, 0.92f);
            main.gravityModifier = 1.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 180;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(Array.Empty<ParticleSystem.Burst>());

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = 0.015f;
            shape.length = 0.04f;

            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = BloodParticle;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        static GameObject CreatePickupPrefab(PickupKind kind)
        {
            string name = kind == PickupKind.Health ? "Pickup_Medkit" : "Pickup_Ammo";
            string path = Prefabs + "/" + name + ".prefab";
            Delete(path);

            GameObject root = new GameObject(name);
            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(0.7f, 0.7f, 0.7f);

            Material accent = kind == PickupKind.Health ? Blood : LampGlow;
            CreatePrimitive(root.transform, "Case", PrimitiveType.Cube, Vector3.zero, new Vector3(0.36f, 0.22f, 0.26f), Metal, false);
            if (kind == PickupKind.Health)
            {
                CreatePrimitive(root.transform, "Cross_H", PrimitiveType.Cube, new Vector3(0f, 0.12f, 0f), new Vector3(0.2f, 0.045f, 0.04f), accent, false);
                CreatePrimitive(root.transform, "Cross_V", PrimitiveType.Cube, new Vector3(0f, 0.12f, 0f), new Vector3(0.045f, 0.2f, 0.04f), accent, false);
            }
            else
            {
                for (int i = -1; i <= 1; i++)
                    CreatePrimitive(root.transform, "Round_" + i, PrimitiveType.Cylinder, new Vector3(i * 0.09f, 0.13f, 0f), new Vector3(0.03f, 0.08f, 0.03f), accent, false);
            }

            GameObject glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(root.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            Light glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = kind == PickupKind.Health ? new Color(0.8f, 0.12f, 0.08f) : new Color(0.8f, 0.62f, 0.25f);
            glow.intensity = 1.1f;
            glow.range = 2.2f;
            glow.shadows = LightShadows.None;

            Pickup pickup = root.AddComponent<Pickup>();
            pickup.kind = kind;
            pickup.amount = kind == PickupKind.Health ? 35 : 60;
            pickup.respawnDelay = kind == PickupKind.Health ? 28f : 22f;

            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        static GameObject CreateBloodDecalPrefab()
        {
            string path = Prefabs + "/BloodDecal.prefab";
            Delete(path);

            GameObject root = new GameObject("BloodDecal");
            for (int i = 0; i < 3; i++)
            {
                GameObject layer = GameObject.CreatePrimitive(PrimitiveType.Quad);
                layer.name = "PoolLayer_" + i;
                layer.transform.SetParent(root.transform, false);
                layer.transform.localPosition = new Vector3((i - 1) * 0.07f, 0f, 0.003f * i);
                layer.transform.localRotation = Quaternion.Euler(0f, 0f, -31f + i * 34f);
                layer.transform.localScale = new Vector3(1f - i * 0.17f, 0.68f + i * 0.11f, 1f);
                layer.GetComponent<Renderer>().sharedMaterial = i == 1 ? BloodFresh : Blood;
                Collider collider = layer.GetComponent<Collider>();
                if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        static GameObject CreateImpactPrefab()
        {
            string path = Prefabs + "/Impact.prefab";
            Delete(path);
            GameObject root = new GameObject("Impact");
            ParticleSystem particles = root.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.05f);
            main.startColor = new Color(0.42f, 0.41f, 0.36f, 0.7f);
            main.gravityModifier = 0.4f;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 9) });
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.05f;
            particles.GetComponent<ParticleSystemRenderer>().material = Dust;
            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
    }
}
