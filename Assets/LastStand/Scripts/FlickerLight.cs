using UnityEngine;

namespace LastStand
{
    public class FlickerLight : MonoBehaviour
    {
        public Light target;
        public float baseIntensity = 3f;
        public float noiseAmount = 0.45f;
        public float blackoutChance = 0.018f;
        public float blackoutDuration = 0.22f;
        public float frequency = 7f;

        float blackoutTimer;
        float seed;

        void Awake()
        {
            if (target == null) target = GetComponent<Light>();
            seed = Random.Range(0f, 100f);
        }

        void Update()
        {
            if (target == null)
                return;

            if (blackoutTimer > 0f)
            {
                blackoutTimer -= Time.deltaTime;
                target.intensity = baseIntensity * Random.Range(0.01f, 0.06f);
                return;
            }

            if (Random.value < blackoutChance)
                blackoutTimer = blackoutDuration * Random.Range(0.5f, 1.8f);

            float noise = Mathf.PerlinNoise(seed + Time.time * frequency, seed * 0.37f);
            float intensity = baseIntensity * Mathf.Lerp(1f - noiseAmount, 1f + noiseAmount * 0.4f, noise);
            target.intensity = intensity;
        }
    }
}
