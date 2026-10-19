using UnityEngine;

namespace Ashvale.Desert
{
    /// <summary>
    /// Guidance to Sunwell: lines of stacked-stone cairns run in from the far desert (one from where the hero
    /// wakes) toward the village. Far out they are lonely and small; closer in they come thicker and taller,
    /// with marker stones carrying red cloth, and a pair of standing stones at the village edge.
    /// A thin plume of cooking smoke over the village is visible from far away. Built at runtime, no colliders.
    /// </summary>
    public static class VillageTrail
    {
        static readonly Color Sandstone = new Color(0.62f, 0.5f, 0.36f), Dark = new Color(0.42f, 0.33f, 0.24f), Cloth = new Color(0.72f, 0.16f, 0.12f);

        public static void Build(Vector3 village, float villageRadius)
        {
            if (GameObject.Find("Village Trail") != null) return;
            var root = new GameObject("Village Trail").transform;
            var rng = new System.Random(5150);
            var stone = MakeMat(Sandstone);
            var dark = MakeMat(Dark);
            var cloth = MakeMat(Cloth);

            // from where the hero wakes, and from the other quarters of the desert
            Vector3 wake = SandwormFight.WakeSpot;
            Vector3[] starts =
            {
                wake + (wake - village).normalized * 10f,
                village + new Vector3(0f, 0f, 240f),
                village + new Vector3(230f, 0f, -40f),
                village + new Vector3(-230f, 0f, 30f),
                village + new Vector3(-150f, 0f, -170f),
                village + new Vector3(160f, 0f, 170f),
            };
            foreach (var s in starts) Trail(root, s, village, villageRadius, rng, stone, dark, cloth);
            Smoke(root, village);
        }

        static void Trail(Transform root, Vector3 from, Vector3 village, float villageRadius, System.Random rng, Material stone, Material dark, Material cloth)
        {
            Vector3 dir = village - from; dir.y = 0f;
            float length = dir.magnitude - villageRadius + 4f;
            if (length <= 0f) return;
            dir /= dir.magnitude;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            float d = 0f, sinceFlag = 0f;
            int n = 0;
            while (d < length && n < 120)
            {
                float k = d / length;                                  // 0 far out .. 1 at the village edge
                Vector3 p = from + dir * d + side * (Mathf.Sin(d * 0.045f) * 6f + R(rng, -1.5f, 1.5f));
                float size = Mathf.Lerp(0.8f, 1.35f, k);
                bool flag = sinceFlag >= Mathf.Lerp(45f, 25f, k);
                Cairn(root, Sandworm.Ground(p), size * (flag ? 1.5f : 1f), rng, stone, dark, flag ? cloth : null);
                if (k > 0.55f && rng.NextDouble() < k) Cairn(root, Sandworm.Ground(p + side * R(rng, 3f, 5f) * (rng.NextDouble() < 0.5 ? -1f : 1f)), size * 0.6f, rng, stone, dark, null);
                if (flag) sinceFlag = 0f;
                float step = Mathf.Lerp(16f, 6f, k);
                d += step; sinceFlag += step; n++;
            }
            // two standing stones mark the way in
            Vector3 gate = from + dir * length;
            Standing(root, Sandworm.Ground(gate + side * 3.2f), rng, stone);
            Standing(root, Sandworm.Ground(gate - side * 3.2f), rng, stone);
        }

        static void Cairn(Transform root, Vector3 at, float size, System.Random rng, Material stone, Material dark, Material cloth)
        {
            var c = new GameObject("Cairn").transform;
            c.SetParent(root, false);
            c.position = at;
            c.rotation = Quaternion.Euler(0f, R(rng, 0f, 360f), 0f);
            int stones = 3 + rng.Next(3);
            float y = 0f;
            for (int i = 0; i < stones; i++)
            {
                float w = size * Mathf.Lerp(0.9f, 0.35f, i / (float)stones) * R(rng, 0.85f, 1.15f);
                float h = w * R(rng, 0.45f, 0.65f);
                var s = Piece(PrimitiveType.Sphere, c, i % 2 == 0 ? stone : dark);
                s.localScale = new Vector3(w, h, w * R(rng, 0.8f, 1.1f));
                s.localPosition = new Vector3(R(rng, -0.06f, 0.06f) * size, y + h * 0.4f, R(rng, -0.06f, 0.06f) * size);
                s.localRotation = Quaternion.Euler(R(rng, -8f, 8f), R(rng, 0f, 360f), R(rng, -8f, 8f));
                y += h * 0.78f;
            }
            if (cloth == null) return;
            var pole = Piece(PrimitiveType.Cylinder, c, dark);
            pole.localScale = new Vector3(0.07f, 1.1f, 0.07f);
            pole.localPosition = new Vector3(0f, y + 1.0f, 0f);
            var rag = Piece(PrimitiveType.Cube, c, cloth);
            rag.localScale = new Vector3(0.7f, 0.42f, 0.04f);
            rag.localPosition = new Vector3(0.37f, y + 1.85f, 0f);
            rag.gameObject.AddComponent<FlagFlutter>();
        }

        static void Standing(Transform root, Vector3 at, System.Random rng, Material stone)
        {
            var s = Piece(PrimitiveType.Cube, root, stone);
            s.position = at + Vector3.up * 1.5f;
            s.localScale = new Vector3(0.9f, 3.4f, 0.7f);
            s.rotation = Quaternion.Euler(R(rng, -4f, 4f), R(rng, 0f, 360f), R(rng, -4f, 4f));
            s.name = "Standing Stone";
        }

        static Transform Piece(PrimitiveType type, Transform parent, Material m)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go.transform;
        }

        /// <summary>A thin plume of cooking smoke over the village: seen from far off, day or night.</summary>
        static void Smoke(Transform root, Vector3 village)
        {
            var go = new GameObject("Village Smoke");
            go.transform.SetParent(root, false);
            go.transform.position = Sandworm.Ground(village + new Vector3(4f, 0f, -6f));
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 5f; main.loop = true;
            main.startLifetime = 14f;
            main.startSpeed = 2.4f;
            main.startSize = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            main.startColor = new Color(0.55f, 0.52f, 0.5f, 0.45f);
            main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 8f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 4f; sh.radius = 0.6f;
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.6f, 1.2f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 3f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(0.6f, 0.57f, 0.55f), 0f), new GradientColorKey(new Color(0.75f, 0.72f, 0.7f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.5f, 0.1f), new GradientAlphaKey(0.3f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var sh2 = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh2 != null)
            {
                var m = new Material(sh2);
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = 3000;
                var tex = SoftDot();
                m.SetTexture("_BaseMap", tex);
                m.color = Color.white;
                r.sharedMaterial = m;
            }
            ps.Play();
        }

        static Texture2D SoftDot()
        {
            const int N = 64;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            t.Apply();
            return t;
        }

        static Material MakeMat(Color c)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh) { color = c };
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
            return m;
        }

        static float R(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);
    }

    /// <summary>Red cloth on a marker cairn, stirring in the wind (catches the eye from afar).</summary>
    public class FlagFlutter : MonoBehaviour
    {
        Quaternion baseRot;
        float seed;
        void Start() { baseRot = transform.localRotation; seed = transform.position.x * 0.37f + transform.position.z * 0.11f; }
        void Update() => transform.localRotation = baseRot * Quaternion.Euler(0f, Mathf.Sin(Time.time * 3.1f + seed) * 18f, Mathf.Sin(Time.time * 5.3f + seed) * 4f);
    }
}
