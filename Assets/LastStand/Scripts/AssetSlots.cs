using UnityEngine;

namespace LastStand
{
    /// <summary>
    /// Central swap board. Drop realistic FBX/GLB models, textures, animators and audio here.
    /// Every placeholder in the scene reads from these slots, so no gameplay code needs editing.
    /// </summary>
    public class AssetSlots : MonoBehaviour
    {
        [Header("Infected model slots (FBX / GLB preferred)")]
        [Tooltip("Realistic adult infected. Tall, torn clothes, pale grey-green skin.")]
        public GameObject regularZombiePrefab;
        [Tooltip("Thin, fast infected with long arms and an aggressive posture.")]
        public GameObject runnerZombiePrefab;
        [Tooltip("Bulky, slow infected. Heavier silhouette and damaged clothing.")]
        public GameObject bruteZombiePrefab;
        [Tooltip("Distinct female infected: separate face, hair, outfit and proportions.")]
        public GameObject femaleZombiePrefab;

        [Header("Animation")]
        [Tooltip("Optional humanoid Animator Controller. Leave empty to use the included procedural motion.")]
        public RuntimeAnimatorController zombieAnimator;

        [Header("First-person weapon")]
        [Tooltip("Realistic rifle model with hands. Align its muzzle at +Z and pivot at the grip.")]
        public GameObject rifleViewModelPrefab;
        [Tooltip("Handheld torch viewmodel. Its Spotlight child should point along +Z.")]
        public GameObject flashlightPrefab;

        [Header("Environment material slots")]
        public Material concreteMaterial;
        public Material rustMaterial;
        public Material metalMaterial;
        public Material woodMaterial;
        public Material clothMaterial;
        public Material skinMaterial;
        public Material bloodMaterial;
        public Material stoneMaterial;
        public Material mudMaterial;
        public Material mossMaterial;

        [Header("Audio slots")]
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
        public AudioClip wind;
        public AudioClip doorCreak;
        public AudioClip thunder;

        [Header("Optional texture details")]
        public Texture2D[] detailTextures;

        public GameObject GetZombiePrefab(ZombieKind kind)
        {
            switch (kind)
            {
                case ZombieKind.Runner: return runnerZombiePrefab;
                case ZombieKind.Brute: return bruteZombiePrefab;
                case ZombieKind.Female: return femaleZombiePrefab;
                default: return regularZombiePrefab;
            }
        }
    }
}
