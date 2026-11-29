using TMPro;
using UnityEngine;

namespace LastStand
{
    /// <summary>
    /// Distressed, unstable title lettering. Uses unscaled time so it keeps breathing in menus.
    /// </summary>
    public class FlickerText : MonoBehaviour
    {
        public TMP_Text target;
        public Color baseColor = new Color(0.82f, 0.78f, 0.7f, 1f);
        public Color dimColor = new Color(0.3f, 0.27f, 0.24f, 0.72f);
        public float flickerInterval = 1.7f;
        public float flickerDuration = 0.09f;
        public float glitchChance = 0.18f;

        TMP_Text text;
        string originalText;
        float timer;
        float glitchTimer;

        void Awake()
        {
            if (target == null) target = GetComponent<TMP_Text>();
            text = target;
            if (text != null) originalText = text.text;
            timer = Random.Range(0.4f, flickerInterval);
        }

        void Update()
        {
            if (text == null)
                return;

            timer -= Time.unscaledDeltaTime;
            if (timer <= 0f)
            {
                glitchTimer = flickerDuration * Random.Range(0.6f, 1.6f);
                timer = flickerInterval * Random.Range(0.45f, 1.55f);
                if (!string.IsNullOrEmpty(originalText) && Random.value < glitchChance)
                    text.text = SwapGlitch(originalText);
            }

            if (glitchTimer > 0f)
            {
                glitchTimer -= Time.unscaledDeltaTime;
                float flicker = Mathf.Sin(Time.unscaledTime * 90f) > 0f ? 1f : 0.35f;
                text.color = Color.Lerp(dimColor, baseColor, flicker);
            }
            else
            {
                if (!string.IsNullOrEmpty(originalText) && text.text != originalText)
                    text.text = originalText;
                float breath = 0.87f + Mathf.Sin(Time.unscaledTime * 0.9f) * 0.13f;
                Color color = baseColor;
                color.a = breath;
                text.color = color;
            }
        }

        static string SwapGlitch(string source)
        {
            if (string.IsNullOrEmpty(source) || source.Length < 2)
                return source;
            char[] chars = source.ToCharArray();
            int index = Random.Range(0, chars.Length);
            chars[index] = Random.value > 0.5f ? '█' : '▒';
            return new string(chars);
        }
    }
}
