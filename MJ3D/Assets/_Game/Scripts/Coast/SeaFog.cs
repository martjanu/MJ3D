using UnityEngine;

namespace Ashvale.Coast
{
    /// <summary>
    /// A bank of low fog lying on the sea (the full-moon night, and the ghost ship's cutscene): a few dozen big soft
    /// sheets just over the water, drifting slowly. <see cref="Amount"/> fades it in and out.
    /// </summary>
    public class SeaFog : MonoBehaviour
    {
        public static float Amount;
        /// <summary>Cutscenes: force it on.</summary>
        public static float Forced = -1f;

        Transform[] sheets;
        Vector3[] drift;
        Material mat;
        float shown = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Amount = 0f; Forced = -1f; }

        void Start()
        {
            mat = FogMaterial();
            var rng = new System.Random(41);
            int n = 46;
            sheets = new Transform[n]; drift = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.name = "Fog";
                q.transform.SetParent(transform, false);
                float x = -230f + (float)rng.NextDouble() * 420f, z = 64f + (float)rng.NextDouble() * 150f;
                float s = 40f + (float)rng.NextDouble() * 45f;
                q.transform.position = new Vector3(x, SaltreachMap.SeaLevel + 0.6f + (float)rng.NextDouble() * 2.2f, z);
                q.transform.rotation = Quaternion.Euler(90f, (float)rng.NextDouble() * 360f, 0f);
                q.transform.localScale = new Vector3(s, s * 0.7f, 1f);
                var r = q.GetComponent<Renderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                sheets[i] = q.transform;
                drift[i] = new Vector3(0.4f + (float)rng.NextDouble() * 0.6f, 0f, -0.15f + (float)rng.NextDouble() * 0.3f);
            }
            Apply(0f);
        }

        void Update()
        {
            float a = Forced >= 0f ? Forced : Amount;
            if (Mathf.Abs(a - shown) > 0.004f) Apply(a);
            if (a <= 0.001f) return;
            for (int i = 0; i < sheets.Length; i++)
            {
                var p = sheets[i].position + drift[i] * Time.deltaTime;
                if (p.x > 200f) p.x -= 430f;
                sheets[i].position = p;
            }
        }

        void Apply(float a)
        {
            shown = a;
            bool on = a > 0.001f;
            foreach (var t in sheets) t.gameObject.SetActive(on);
            var c = new Color(0.72f, 0.8f, 0.95f, 0.38f * a);
            mat.color = c;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        }

        /// <summary>A soft round puff, see-through (URP Unlit, transparent).</summary>
        public static Material FogMaterial()
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var m = new Material(sh);
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float dx = (x - 31.5f) / 31.5f, dy = (y - 31.5f) / 31.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); else m.mainTexture = tex;
            if (m.HasProperty("_Surface"))
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
            }
            m.renderQueue = 3000;
            return m;
        }
    }
}
