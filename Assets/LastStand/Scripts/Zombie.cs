using UnityEngine;
using UnityEngine.AI;

namespace LastStand
{
    /// <summary>
    /// Infected AI. Procedural motion gives each placeholder variant a different gait;
    /// realistic imported models can switch to their own Animator by assigning one in AssetSlots.
    /// Death leaves a collapsed corpse in the world - nothing disappears.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Zombie : MonoBehaviour
    {
        public ZombieKind kind = ZombieKind.Shambler;
        public GameManager gameManager;
        public Animator animator;
        public GameObject bloodDecalPrefab;
        public GameObject bloodBurstPrefab;

        [Header("Visual rig (placeholder or imported model)")]
        public Transform visualRoot;
        public Transform torso;
        public Transform head;
        public Transform upperArmL;
        public Transform upperArmR;
        public Transform forearmL;
        public Transform forearmR;
        public Transform thighL;
        public Transform thighR;

        [Header("Combat")]
        public int maxHealth = 100;
        public int health = 100;
        public float moveSpeed = 1.6f;
        public int attackDamage = 12;
        public float attackRange = 1.75f;
        public float attackCooldown = 1.7f;
        public float staggerResistance = 0.55f;

        [Header("Reference pose")]
        public bool referencePose;

        [Header("Motion")]
        public bool proceduralMotion = true;
        public float animationSpeed = 1f;
        public float gaitPhase;

        NavMeshAgent agent;
        Collider bodyCollider;
        bool dead;
        float attackTimer;
        float windupTimer;
        bool attackPending;
        bool attackLanded;
        float staggerTimer;
        float deathProgress;
        float deathTiltSide;
        Vector3 deathVisualStart;
        Vector3 visualStartScale;
        Quaternion visualStartRotation;
        Quaternion torsoStartRotation;
        float headTiltOffset;
        float hunchOffset;
        float animClock;
        float fallbackAvoidTimer;

        public bool IsDead => dead;
        public float HealthRatio => maxHealth <= 0 ? 0f : (float)health / maxHealth;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            bodyCollider = GetComponent<Collider>();
            if (visualRoot != null)
            {
                visualStartRotation = visualRoot.localRotation;
                visualStartScale = visualRoot.localScale;
                deathVisualStart = visualRoot.localPosition;
            }
            if (torso != null)
                torsoStartRotation = torso.localRotation;
            gaitPhase = Random.Range(0f, Mathf.PI * 2f);
            headTiltOffset = Random.Range(-9f, 9f);
            hunchOffset = Random.Range(-5f, 6f);
            deathTiltSide = Random.value > 0.5f ? 1f : -1f;
        }

        public void Configure(ZombieKind zombieKind, float speedMultiplier, float healthMultiplier, GameManager manager)
        {
            kind = zombieKind;
            gameManager = manager;

            switch (kind)
            {
                case ZombieKind.Runner:
                    maxHealth = 70;
                    moveSpeed = 4.1f;
                    attackDamage = 10;
                    attackRange = 1.65f;
                    attackCooldown = 1.15f;
                    staggerResistance = 0.38f;
                    break;
                case ZombieKind.Brute:
                    maxHealth = 210;
                    moveSpeed = 1.05f;
                    attackDamage = 24;
                    attackRange = 2.05f;
                    attackCooldown = 2.2f;
                    staggerResistance = 0.8f;
                    break;
                case ZombieKind.Female:
                    maxHealth = 85;
                    moveSpeed = 2.35f;
                    attackDamage = 13;
                    attackRange = 1.7f;
                    attackCooldown = 1.45f;
                    staggerResistance = 0.48f;
                    break;
                default:
                    maxHealth = 105;
                    moveSpeed = 1.65f;
                    attackDamage = 14;
                    attackRange = 1.75f;
                    attackCooldown = 1.75f;
                    staggerResistance = 0.6f;
                    break;
            }

            health = Mathf.RoundToInt(maxHealth * Mathf.Max(0.25f, healthMultiplier));
            moveSpeed *= Mathf.Max(0.3f, speedMultiplier);

            if (agent != null)
            {
                agent.speed = moveSpeed;
                agent.acceleration = kind == ZombieKind.Brute ? 5f : 9f;
                agent.angularSpeed = kind == ZombieKind.Brute ? 180f : 360f;
                agent.stoppingDistance = attackRange * 0.72f;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            }

            if (animator != null && animator.runtimeAnimatorController != null)
                proceduralMotion = false;

            ApplyVisualVariation();
            attackTimer = Random.Range(0.3f, 1.2f);
        }

        void ApplyVisualVariation()
        {
            if (visualRoot == null)
                return;

            // Each infected gets a slightly different build so a wave never looks cloned.
            Vector3 build = new Vector3(
                Random.Range(0.94f, 1.07f),
                Random.Range(0.95f, 1.07f),
                Random.Range(0.93f, 1.08f));
            visualRoot.localScale = Vector3.Scale(visualStartScale, build);

            float tone = Random.Range(0.79f, 1.16f);
            Color skinTint = new Color(
                tone * Random.Range(0.94f, 1.06f),
                tone * Random.Range(0.88f, 1.01f),
                tone * Random.Range(0.82f, 0.97f), 1f);
            Color bloodTint = new Color(1.12f, Random.Range(0.66f, 0.86f), Random.Range(0.64f, 0.82f), 1f);
            Color eyeTint = new Color(Random.Range(0.78f, 1f), 1.12f, Random.Range(1.02f, 1.25f), 1f);

            foreach (Renderer renderer in visualRoot.GetComponentsInChildren<Renderer>(true))
            {
                Material material = renderer.sharedMaterial;
                if (material == null)
                    continue;

                string part = renderer.gameObject.name.ToLowerInvariant();
                bool eyeOrMouth = part.Contains("eye") || part.Contains("mouth") || part.Contains("tooth");
                bool bloodPart = part.Contains("blood") || part.Contains("gore") || part.Contains("wound") ||
                                 part.Contains("scar") || part.Contains("stain") || part.Contains("drip");
                Color tint = eyeOrMouth ? eyeTint : (bloodPart ? bloodTint : skinTint);

                MaterialPropertyBlock block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                if (material.HasProperty("_BaseColor"))
                    block.SetColor("_BaseColor", material.GetColor("_BaseColor") * tint);
                if (material.HasProperty("_Color"))
                    block.SetColor("_Color", material.GetColor("_Color") * tint);
                if (eyeOrMouth && material.HasProperty("_EmissionColor"))
                    block.SetColor("_EmissionColor", material.GetColor("_EmissionColor") * Random.Range(1.1f, 1.8f));
                renderer.SetPropertyBlock(block);
            }
        }

        void Update()
        {
            if (dead)
            {
                UpdateCollapse();
                return;
            }

            if (gameManager == null || gameManager.State != GameState.Playing || gameManager.Player == null)
            {
                if (agent != null && agent.isOnNavMesh)
                    agent.ResetPath();
                Animate(0f);
                return;
            }

            Transform target = gameManager.Player.transform;
            Vector3 toPlayer = target.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;

            Face(target.position, 8f);

            if (staggerTimer > 0f)
            {
                staggerTimer -= Time.deltaTime;
                if (agent != null && agent.isOnNavMesh)
                    agent.ResetPath();
                Animate(0.12f);
                return;
            }

            if (distance <= attackRange)
            {
                UpdateAttack(target.position);
                Animate(0.05f);
                return;
            }

            attackPending = false;
            MoveToward(target.position, distance);
            Animate(1f);
        }

        void MoveToward(Vector3 destination, float distance)
        {
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.speed = moveSpeed;
                agent.SetDestination(destination);
                return;
            }

            // Fallback steering keeps the infected playable if a navmesh is not baked yet.
            Vector3 direction = (destination - transform.position).normalized;
            fallbackAvoidTimer -= Time.deltaTime;
            if (fallbackAvoidTimer <= 0f)
            {
                fallbackAvoidTimer = 0.4f;
                if (Physics.Raycast(transform.position + Vector3.up * 0.8f, direction, out RaycastHit hit, 1.8f, ~0, QueryTriggerInteraction.Ignore))
                {
                    Vector3 sideways = Vector3.Cross(Vector3.up, hit.normal).normalized;
                    if (Vector3.Dot(sideways, direction) < 0f) sideways = -sideways;
                    direction = Vector3.Lerp(direction, sideways, 0.7f).normalized;
                }
            }
            transform.position += direction * moveSpeed * Time.deltaTime;
        }

        void UpdateAttack(Vector3 targetPosition)
        {
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }

            attackTimer -= Time.deltaTime;
            if (attackTimer <= 0f && !attackPending)
            {
                attackPending = true;
                attackLanded = false;
                windupTimer = kind == ZombieKind.Brute ? 0.62f : 0.42f;
                attackTimer = attackCooldown;
                if (gameManager != null && gameManager.Audio != null)
                    gameManager.Audio.PlayZombieAttack();
            }

            if (!attackPending)
                return;

            windupTimer -= Time.deltaTime;
            float strikeAt = kind == ZombieKind.Brute ? 0.3f : 0.2f;
            if (!attackLanded && windupTimer <= strikeAt)
            {
                attackLanded = true;
                if (gameManager != null && gameManager.Player != null)
                    gameManager.Player.TakeDamage(attackDamage, targetPosition);
            }
            if (windupTimer <= 0f)
                attackPending = false;
        }

        void Face(Vector3 worldPosition, float speed)
        {
            Vector3 direction = worldPosition - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                return;
            Quaternion target = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, speed * Time.deltaTime);
        }

        void Animate(float locomotion)
        {
            if (!proceduralMotion || animator != null && animator.runtimeAnimatorController != null)
                return;

            animClock += Time.deltaTime * (3.2f + moveSpeed * 0.75f);
            float phase = animClock + gaitPhase;
            float swing = Mathf.Sin(phase) * locomotion;
            float uneven = kind == ZombieKind.Shambler ? Mathf.Sin(phase * 0.53f) * 0.22f : 0f;
            float stagger = staggerTimer > 0f ? Mathf.Sin(Time.time * 22f) * 0.35f : 0f;

            if (torso != null)
            {
                float forwardHunch = referencePose ? 25f : (kind == ZombieKind.Brute ? 24f : (kind == ZombieKind.Runner ? 32f : 19f));
                torso.localRotation = torsoStartRotation * Quaternion.Euler(
                    forwardHunch + hunchOffset + uneven * 12f + stagger * 18f,
                    Mathf.Sin(phase * 0.5f) * 4f,
                    Mathf.Sin(phase) * (kind == ZombieKind.Female ? 6f : 3f));
            }

            if (upperArmL != null)
            {
                float raised = referencePose ? -4f : (kind == ZombieKind.Runner ? -58f : -18f);
                upperArmL.localRotation = Quaternion.Euler(raised + swing * 22f + stagger * 25f, 0f, -8f);
            }
            if (upperArmR != null)
            {
                float raised = referencePose ? -2f : (kind == ZombieKind.Runner ? -62f : -14f);
                upperArmR.localRotation = Quaternion.Euler(raised - swing * 22f - stagger * 25f, 0f, 8f);
            }
            if (forearmL != null)
                forearmL.localRotation = Quaternion.Euler(kind == ZombieKind.Runner ? -16f : -34f + Mathf.Sin(phase * 1.7f) * 8f, 0f, 0f);
            if (forearmR != null)
                forearmR.localRotation = Quaternion.Euler(kind == ZombieKind.Runner ? -12f : -28f - Mathf.Sin(phase * 1.7f) * 8f, 0f, 0f);

            if (thighL != null)
                thighL.localRotation = Quaternion.Euler(swing * 32f + uneven * 15f, 0f, 0f);
            if (thighR != null)
                thighR.localRotation = Quaternion.Euler(-swing * 32f - uneven * 15f, 0f, 0f);

            if (head != null)
            {
                float headPitch = referencePose ? 10f : -8f;
                float headTilt = (referencePose ? -24f : 0f) + headTiltOffset;
                head.localRotation = Quaternion.Euler(
                    headPitch + Mathf.Sin(phase * 0.7f) * (referencePose ? 3f : 5f),
                    Mathf.Sin(phase * 0.31f) * (referencePose ? 5f : 9f),
                    headTilt + Mathf.Sin(phase * 0.43f) * (referencePose ? 2f : 0f));
            }

            if (attackPending)
            {
                float lunge = 1f - Mathf.Clamp01(windupTimer / 0.42f);
                if (upperArmL != null)
                    upperArmL.localRotation *= Quaternion.Euler(-lunge * 65f, 0f, 0f);
                if (upperArmR != null)
                    upperArmR.localRotation *= Quaternion.Euler(-lunge * 65f, 0f, 0f);
                if (torso != null)
                    torso.localRotation *= Quaternion.Euler(lunge * 18f, 0f, 0f);
            }
        }

        public void TakeDamage(int amount, Vector3 hitPoint, bool headshot)
        {
            if (dead || amount <= 0)
                return;

            health -= amount;
            staggerTimer = Mathf.Max(staggerTimer, headshot ? 0.5f : staggerResistance);
            if (health <= 0)
                Die();
        }

        void Die()
        {
            if (dead)
                return;

            dead = true;
            health = 0;
            attackPending = false;
            if (agent != null)
            {
                if (agent.isOnNavMesh) agent.ResetPath();
                agent.enabled = false;
            }
            if (bodyCollider != null)
                bodyCollider.enabled = false;

            if (bloodDecalPrefab != null)
            {
                Vector3 decalPos = transform.position + Vector3.up * 0.018f;
                GameObject decal = Instantiate(bloodDecalPrefab, decalPos, Quaternion.Euler(90f, 0f, Random.Range(0f, 360f)));
                decal.transform.localScale = new Vector3(Random.Range(0.8f, 1.5f), Random.Range(0.8f, 1.5f), 1f);
                Destroy(decal, 60f);
            }

            if (bloodBurstPrefab != null)
            {
                GameObject burst = Instantiate(bloodBurstPrefab, transform.position + Vector3.up * 1.05f, Quaternion.identity);
                ParticleSystem particles = burst.GetComponent<ParticleSystem>();
                if (particles != null) particles.Emit(46);
                Destroy(burst, 1.2f);
            }

            if (gameManager != null)
                gameManager.OnZombieKilled(this);
        }

        void UpdateCollapse()
        {
            if (visualRoot == null || deathProgress >= 1f)
                return;

            deathProgress = Mathf.Min(1f, deathProgress + Time.deltaTime * 1.55f);
            float eased = deathProgress * deathProgress * (3f - 2f * deathProgress);
            Quaternion fall = Quaternion.Euler(82f * eased, 0f, 74f * deathTiltSide * eased);
            visualRoot.localRotation = Quaternion.Slerp(visualStartRotation, fall, eased);
            visualRoot.localPosition = deathVisualStart + Vector3.down * 0.32f * eased;

            if (torso != null)
                torso.localRotation = Quaternion.Slerp(torsoStartRotation, Quaternion.Euler(18f, 0f, 12f * deathTiltSide), eased);
            if (proceduralMotion && upperArmL != null)
                upperArmL.localRotation = Quaternion.Slerp(upperArmL.localRotation, Quaternion.Euler(-70f, 0f, -30f), eased * 0.12f);
        }

        public void RemoveFromWorld()
        {
            Destroy(gameObject);
        }
    }
}
