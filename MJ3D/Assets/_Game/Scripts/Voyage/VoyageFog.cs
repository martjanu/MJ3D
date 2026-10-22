using Ashvale.Coast;
using UnityEngine;

namespace Ashvale.Voyage
{
    /// <summary>
    /// The full-moon fog at sea: soft sheets lying on the water all round the ship (none on her deck), thicker further
    /// out, so the two ships stand in a pale room of their own. <see cref="Amount"/> fades it in and out.
    /// </summary>
    public class VoyageFog : MonoBehaviour
    {
        public float Amount;
        Transform[] sheets;
        float[] baseAlpha;
        Material mat;
        float shown = -1f;

        void Start()
        {
            mat = SeaFog.FogMaterial();
            var rng = new System.Random(77);
            int n = 60;
            sheets = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.name = "Fog";
                q.transform.SetParent(transform, false);
                // a ring round the two ships (never over their decks), lying low on the water
                Vector3 p;
                float s = 24f + (float)rng.NextDouble() * 40f;
                do
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                    float r = 50f + (float)rng.NextDouble() * 130f;
                    p = new Vector3(Mathf.Cos(a) * r + 8f, VoyageMap.SeaLevel + 0.25f + (float)rng.NextDouble() * 0.6f, Mathf.Sin(a) * r * 1.2f);
                } while (Mathf.Abs(p.x - 8f) < 30f + s * 0.4f && Mathf.Abs(p.z) < 60f + s * 0.4f);
                q.transform.position = p;
                q.transform.rotation = Quaternion.Euler(90f, (float)rng.NextDouble() * 360f, 0f);
                q.transform.localScale = new Vector3(s, s * 0.7f, 1f);
                var rend = q.GetComponent<Renderer>(); rend.sharedMaterial = mat; rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                sheets[i] = q.transform;
            }
            Apply(0f);
        }

        void Update()
        {
            float a = Mathf.MoveTowards(shown < 0f ? 0f : shown, Amount, Time.deltaTime * 0.35f);
            if (Mathf.Abs(a - shown) > 0.004f) Apply(a);
            if (a <= 0.001f) return;
            float drift = VoyageManager.Current != null && VoyageManager.Current.Sailing ? -VoyageMap.Speed : -0.3f;
            for (int i = 0; i < sheets.Length; i++)
            {
                var p = sheets[i].position;
                p.z += drift * Time.deltaTime;
                if (p.z < -200f) p.z += 400f;
                sheets[i].position = p;
                sheets[i].Rotate(0f, 0f, Time.deltaTime * (i % 2 == 0 ? 0.6f : -0.6f), Space.Self);
            }
        }

        void Apply(float a)
        {
            shown = a;
            bool on = a > 0.001f;
            if (sheets != null) foreach (var t in sheets) t.gameObject.SetActive(on);
            var c = new Color(0.66f, 0.74f, 0.9f, 0.3f * a);
            mat.color = c;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        }
    }
}
