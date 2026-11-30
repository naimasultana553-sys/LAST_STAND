using UnityEngine;

namespace LastStand
{
    public class BatFlock : MonoBehaviour
    {
        public Transform[] bats;
        public float speed = 1f;
        public float wingSpeed = 12f;

        Vector3[] origins;
        float[] phases;
        float[] radii;
        Transform[] wingsLeft;
        Transform[] wingsRight;
        Vector3[] wingLeftScales;
        Vector3[] wingRightScales;

        void Awake()
        {
            int count = bats != null ? bats.Length : 0;
            origins = new Vector3[count];
            phases = new float[count];
            radii = new float[count];
            wingsLeft = new Transform[count];
            wingsRight = new Transform[count];
            wingLeftScales = new Vector3[count];
            wingRightScales = new Vector3[count];

            for (int i = 0; i < count; i++)
            {
                if (bats[i] == null) continue;
                origins[i] = bats[i].position;
                phases[i] = i * 1.37f;
                radii[i] = 1.2f + (i % 5) * 0.55f;
                wingsLeft[i] = bats[i].Find("Wing_L");
                wingsRight[i] = bats[i].Find("Wing_R");
                if (wingsLeft[i] != null) wingLeftScales[i] = wingsLeft[i].localScale;
                if (wingsRight[i] != null) wingRightScales[i] = wingsRight[i].localScale;
            }
        }

        void Update()
        {
            float time = Time.time * speed;
            for (int i = 0; i < bats.Length; i++)
            {
                Transform bat = bats[i];
                if (bat == null) continue;

                float phase = phases[i];
                float radius = radii[i];
                bat.position = origins[i] + new Vector3(
                    Mathf.Sin(time * 0.47f + phase) * radius,
                    Mathf.Sin(time * 1.13f + phase * 1.7f) * 0.8f,
                    Mathf.Cos(time * 0.39f + phase) * radius * 0.5f);

                bat.rotation = Quaternion.Euler(0f, Mathf.Sin(time * 0.8f + phase) * 22f, Mathf.Sin(time * 1.4f + phase) * 14f);

                float flap = 0.35f + Mathf.Abs(Mathf.Sin(time * wingSpeed + phase)) * 0.65f;
                if (wingsLeft[i] != null)
                    wingsLeft[i].localScale = new Vector3(wingLeftScales[i].x * flap, wingLeftScales[i].y, wingLeftScales[i].z);
                if (wingsRight[i] != null)
                    wingsRight[i].localScale = new Vector3(wingRightScales[i].x * flap, wingRightScales[i].y, wingRightScales[i].z);
            }
        }
    }
}
