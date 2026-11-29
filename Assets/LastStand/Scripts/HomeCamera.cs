using UnityEngine;

namespace LastStand
{
    /// <summary>
    /// The home screen is a live fog-filled warehouse shot, not a flat background image.
    /// Camera drifts slowly toward an infected silhouette while the UI breathes over it.
    /// </summary>
    public class HomeCamera : MonoBehaviour
    {
        public Transform lookTarget;
        public Vector3 startPosition;
        public Vector3 endPosition;
        public float driftDuration = 26f;
        public float swayAmount = 0.12f;

        void Start()
        {
            if (startPosition == Vector3.zero)
                startPosition = transform.position;
            if (endPosition == Vector3.zero)
                endPosition = startPosition + new Vector3(0f, 0.25f, -1.6f);
        }

        void Update()
        {
            float t = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime / Mathf.Max(1f, driftDuration) * Mathf.PI * 2f);
            Vector3 pos = Vector3.Lerp(startPosition, endPosition, t);
            pos.x += Mathf.Sin(Time.unscaledTime * 0.23f) * swayAmount;
            pos.y += Mathf.Sin(Time.unscaledTime * 0.17f) * swayAmount * 0.5f;
            transform.position = pos;

            if (lookTarget != null)
            {
                Vector3 dir = lookTarget.position - transform.position;
                Quaternion target = Quaternion.LookRotation(dir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, 2.5f * Time.unscaledDeltaTime);
            }
        }
    }
}
