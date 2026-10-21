using Ashvale.World;
using UnityEngine;

namespace Ashvale.Coast
{
    /// <summary>
    /// The great lamp at the top of the lighthouse. Until it is mended (<see cref="LitFlag"/>) all Tobias has up
    /// there is his own small oil lamp — a dim glow in the lamp room at night. Mended and fuelled, it burns from dusk
    /// to sunrise: a warm glow over the gallery and the breakwater, a pale wash of light over the water in front of
    /// it, and a beam that sweeps the sea from side to side — never back over the town, which stays black.
    /// </summary>
    public class LighthouseLamp : MonoBehaviour
    {
        public const string LitFlag = "ch3_lamp_lit";

        public Light glow, beam;
        public Transform beamPivot;
        public Renderer flame;
        public float turnSpeed = 24f;
        [Tooltip("The sweep, in degrees from due north (+z): from west over the open sea round to the east.")]
        public float sweepFrom = -100f, sweepTo = 135f;

        Light seaWash;
        float sweep;
        GameObject cone, halo;

        /// <summary>Cutscenes light it up before the flag is set (the lighting scene).</summary>
        public static bool ForceLit;
        public static LighthouseLamp Current { get; private set; }

        public static bool Mended => ForceLit || (GameSession.Current != null && GameSession.Current.Flags.Has(LitFlag));

        void Awake() => Current = this;
        void OnDestroy() { if (Current == this) Current = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ForceLit = false; Current = null; }

        void Update()
        {
            var s = GameSession.Current;
            float hour = DayNightLighting.OverrideHour >= 0f ? DayNightLighting.OverrideHour : s != null && s.Clock != null ? s.Clock.Hour : 12f;
            bool dark = CoastTime.IsDark(hour);
            bool full = Mended;
            if (glow != null)
            {
                glow.enabled = dark;
                glow.range = full ? 42f : 9f;
                glow.intensity = (full ? 3.2f : 1.1f) + Mathf.Sin(Time.time * 7f) * 0.08f;
            }
            if (flame != null) flame.enabled = dark && full;
            if (beam != null) beam.enabled = dark && full;
            EnsureWash();
            seaWash.enabled = dark && full;
            EnsureVisibleBeam();
            cone.SetActive(dark && full);
            halo.SetActive(dark && full);
            if (dark && full)
            {
                var cam = Camera.main;
                if (cam != null) halo.transform.rotation = Quaternion.LookRotation(halo.transform.position - cam.transform.position);
                float pulse = 1f + Mathf.Sin(Time.time * 7f) * 0.03f;
                halo.transform.localScale = Vector3.one * 9f * pulse;
            }
            if (!(dark && full) || beamPivot == null) return;
            // back and forth over the water
            sweep += Time.deltaTime * turnSpeed;
            float span = sweepTo - sweepFrom;
            float k = Mathf.PingPong(sweep / span, 1f);
            float yaw = Mathf.Lerp(sweepFrom, sweepTo, Mathf.SmoothStep(0f, 1f, k));
            var e = beamPivot.eulerAngles;
            beamPivot.rotation = Quaternion.Euler(e.x, yaw, e.z);
        }

        /// <summary>The beam you can see from far out on the water: a long soft cone of light, and a bright halo round the lamp.</summary>
        void EnsureVisibleBeam()
        {
            if (cone != null) return;
            var add = AdditiveMaterial();
            Transform pivot = beamPivot != null ? beamPivot : transform;
            Vector3 at = glow != null ? glow.transform.position : transform.position;
            cone = new GameObject("Beam Cone");
            cone.transform.SetParent(pivot, false);
            cone.transform.position = at;
            // the beam light points along the pivot's forward (or the spot's own forward)
            Vector3 fwd = beam != null ? beam.transform.forward : pivot.forward;
            cone.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
            var mf = cone.AddComponent<MeshFilter>(); mf.sharedMesh = ConeMesh(130f, 0.9f, 13f, 24);
            var mr = cone.AddComponent<MeshRenderer>(); mr.sharedMaterial = add; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(halo.GetComponent<Collider>());
            halo.name = "Lamp Halo";
            halo.transform.SetParent(transform, false);
            halo.transform.position = at;
            var hm = AdditiveMaterial(true);
            halo.GetComponent<Renderer>().sharedMaterial = hm;
            halo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Mesh ConeMesh(float length, float r0, float r1, int seg)
        {
            var m = new Mesh();
            var v = new Vector3[seg * 2]; var c = new Color[seg * 2]; var t = new int[seg * 6];
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                v[i] = new Vector3(Mathf.Cos(a) * r0, Mathf.Sin(a) * r0, 0f);
                v[i + seg] = new Vector3(Mathf.Cos(a) * r1, Mathf.Sin(a) * r1, length);
                c[i] = new Color(1f, 0.93f, 0.75f, 0.32f); c[i + seg] = new Color(1f, 0.93f, 0.75f, 0f);
                int j = (i + 1) % seg;
                t[i * 6] = i; t[i * 6 + 1] = j; t[i * 6 + 2] = i + seg;
                t[i * 6 + 3] = j; t[i * 6 + 4] = j + seg; t[i * 6 + 5] = i + seg;
            }
            m.vertices = v; m.colors = c; m.triangles = t; m.RecalculateBounds();
            return m;
        }

        /// <summary>Additive, double-sided, unlit, tinted by vertex colour (the cone) or a soft round texture (the halo).</summary>
        static Material AdditiveMaterial(bool round = false)
        {
            var sh = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? sh);
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = round ? Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f)) / 31.5f : 0f;
                    float a = round ? Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f) : 1f;
                    tex.SetPixel(x, y, new Color(1f, 0.92f, 0.72f, a));
                }
            tex.Apply();
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex); else m.mainTexture = tex;
            if (m.HasProperty("_Surface"))
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);   // additive
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_BLENDMODE_ADD");
                m.SetOverrideTag("RenderType", "Transparent");
            }
            m.renderQueue = 3100;
            return m;
        }

        /// <summary>A soft wide light thrown down onto the sea in front of the tower (the water reads; the town doesn't).</summary>
        void EnsureWash()
        {
            if (seaWash != null) return;
            var go = new GameObject("Sea Wash");
            go.transform.SetParent(transform, false);
            go.transform.position = (glow != null ? glow.transform.position : transform.position) + Vector3.up * 2f;
            Vector3 aim = SaltreachMap.Lighthouse + new Vector3(-30f, SaltreachMap.SeaLevel, 55f);
            go.transform.rotation = Quaternion.LookRotation(aim - go.transform.position);
            seaWash = go.AddComponent<Light>();
            seaWash.type = LightType.Spot; seaWash.spotAngle = 120f; seaWash.innerSpotAngle = 60f;
            seaWash.range = 170f; seaWash.intensity = 4.5f; seaWash.color = new Color(1f, 0.93f, 0.78f);
            seaWash.shadows = LightShadows.None;
            seaWash.enabled = false;
        }
    }
}
