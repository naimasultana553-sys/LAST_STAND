using TMPro;
using UnityEngine;

namespace LastStand
{
    public class PulseText : MonoBehaviour
    {
        public TMP_Text target;
        public float speed = 2.1f;
        public float minAlpha = 0.18f;
        public float maxAlpha = 0.95f;
        public float pulseScale = 0.025f;

        TMP_Text text;
        Color baseColor;

        void Awake()
        {
            if (target == null) target = GetComponent<TMP_Text>();
            text = target;
            if (text != null) baseColor = text.color;
        }

        void Update()
        {
            if (text == null)
                return;

            float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed);
            Color color = baseColor;
            color.a = Mathf.Lerp(minAlpha, maxAlpha, wave);
            text.color = color;

            float scale = 1f + wave * pulseScale;
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
