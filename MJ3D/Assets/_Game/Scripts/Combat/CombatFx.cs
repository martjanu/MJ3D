using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Ashvale.Combat
{
    /// <summary>
    /// Scene service for pooled combat visuals: projectiles, impact bursts and lightning lines.
    /// Placeholder (graybox) visuals built from primitives; real VFX replace them later without
    /// changing callers. Place one in each gameplay scene.
    /// </summary>
    public class CombatFx : MonoBehaviour
    {
        [Tooltip("Lit material with emission enabled; tinted per use via property blocks.")]
        [SerializeField] Material glowMaterial;
        [Tooltip("Unlit material for lightning lines.")]
        [SerializeField] Material lineMaterial;

        static CombatFx instance;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        ObjectPool<Projectile> projectiles;
        ObjectPool<Transform> bursts;
        ObjectPool<LineRenderer> lines;
        readonly List<TimedFx> active = new List<TimedFx>(32);
        MaterialPropertyBlock block;

        struct TimedFx
        {
            public Transform burst; public LineRenderer line;
            public float start, duration, radius;
        }

        void Awake()
        {
            instance = this;
            block = new MaterialPropertyBlock();
            projectiles = new ObjectPool<Projectile>(CreateProjectile, p => p.gameObject.SetActive(true),
                p => p.gameObject.SetActive(false), p => Destroy(p.gameObject), true, 16, 128);
            bursts = new ObjectPool<Transform>(CreateBurst, b => b.gameObject.SetActive(true),
                b => b.gameObject.SetActive(false), b => Destroy(b.gameObject), true, 16, 128);
            lines = new ObjectPool<LineRenderer>(CreateLine, l => l.gameObject.SetActive(true),
                l => l.gameObject.SetActive(false), l => Destroy(l.gameObject), true, 8, 64);
        }

        void OnDestroy() { if (instance == this) instance = null; }

        // ---------- public API ----------

        public static void LaunchProjectile(ProjectileSpec spec)
        {
            if (instance == null) return;
            instance.projectiles.Get().Launch(spec);
        }

        public static void ReleaseProjectile(Projectile p)
        {
            if (instance != null) instance.projectiles.Release(p);
            else Destroy(p.gameObject);
        }

        public static void Burst(Vector3 position, float radius, Color color, float duration)
        {
            // layered particle burst (ring, motes, sparkles or dust) instead of the old graybox sphere
            VFX.SpellVfx.Burst(position, radius, color);
        }

        /// <summary>Old graybox expanding sphere (kept for debugging).</summary>
        public static void SphereBurst(Vector3 position, float radius, Color color, float duration)
        {
            if (instance == null) return;
            var b = instance.bursts.Get();
            b.position = position;
            b.localScale = Vector3.one * 0.1f;
            instance.Tint(b.GetComponent<Renderer>(), color);
            instance.active.Add(new TimedFx { burst = b, start = Time.time, duration = duration, radius = radius });
        }

        public static void Line(Vector3 a, Vector3 b, Color color, float duration)
        {
            // jagged lightning arc with glow, forks and a strike
            VFX.SpellVfx.Bolt(a, b, color);
        }

        /// <summary>Old straight graybox line (kept for debugging).</summary>
        public static void StraightLine(Vector3 a, Vector3 b, Color color, float duration)
        {
            if (instance == null) return;
            var l = instance.lines.Get();
            l.positionCount = 2;
            l.SetPosition(0, a); l.SetPosition(1, b);
            l.startColor = l.endColor = color;
            instance.active.Add(new TimedFx { line = l, start = Time.time, duration = duration });
        }

        // ---------- internals ----------

        void Update()
        {
            float now = Time.time;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var fx = active[i];
                float t = fx.duration > 0f ? (now - fx.start) / fx.duration : 1f;
                if (t >= 1f)
                {
                    if (fx.burst != null) bursts.Release(fx.burst);
                    if (fx.line != null) lines.Release(fx.line);
                    active.RemoveAt(i);
                    continue;
                }
                if (fx.burst != null)
                {
                    // grow fast, then shrink away (ease-out)
                    float grow = 1f - (1f - t) * (1f - t);
                    float size = fx.radius * 2f * (t < 0.6f ? grow : Mathf.Lerp(grow, 0f, (t - 0.6f) / 0.4f));
                    fx.burst.localScale = Vector3.one * Mathf.Max(0.01f, size);
                }
                if (fx.line != null) fx.line.widthMultiplier = Mathf.Lerp(0.25f, 0f, t);
            }
        }

        void Tint(Renderer r, Color c)
        {
            if (r == null) return;
            r.GetPropertyBlock(block);
            block.SetColor(BaseColorId, c);
            block.SetColor(EmissionId, c * 2f);
            r.SetPropertyBlock(block);
        }

        GameObject Primitive(PrimitiveType type, string name)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = glowMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.SetParent(transform, false);
            return go;
        }

        Projectile CreateProjectile()
        {
            var go = Primitive(PrimitiveType.Sphere, "Projectile");
            return go.AddComponent<Projectile>();
        }

        Transform CreateBurst() => Primitive(PrimitiveType.Sphere, "Burst").transform;

        LineRenderer CreateLine()
        {
            var go = new GameObject("Line");
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<LineRenderer>();
            l.sharedMaterial = lineMaterial;
            l.useWorldSpace = true;
            l.widthMultiplier = 0.25f;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return l;
        }
    }
}
