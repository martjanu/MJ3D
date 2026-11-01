using Ashvale.VFX;
using UnityEngine;

namespace Ashvale.AI
{
    /// <summary>
    /// Ground markings for boss attacks: a pulsing danger circle (drops, pools), a long danger strip
    /// (lunges) and short-lived ground effects (poison pools). Plain quads with additive glow so they read
    /// in the pitch-black cave; each one destroys itself.
    /// </summary>
    public static class BossTelegraphs
    {
        static Material circleMat, stripMat;

        static Material Tinted(ref Material cache, string tex, Color c)
        {
            if (cache == null) cache = new Material(VfxAssets.Mat(tex, VfxBlend.Additive, 1f));
            var m = new Material(cache);
            c.a = 1f;
            m.SetColor("_BaseColor", c);
            NoSoft(m);
            return m;
        }

        /// <summary>Flat decals lie on the floor: soft particles would fade them away completely.</summary>
        public static void NoSoft(Material m)
        {
            m.SetFloat("_SoftParticlesEnabled", 0f);
            m.DisableKeyword("_SOFTPARTICLES_ON");
        }

        static GameObject Quad(string name, Vector3 pos, float yaw, Vector3 scale, Material m)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = name;
            q.transform.position = pos + Vector3.up * 0.06f;
            q.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
            q.transform.localScale = scale;
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return q;
        }

        /// <summary>A danger circle that fills in over <paramref name="seconds"/> (real time scales with Time.timeScale).</summary>
        public static GameObject Circle(Vector3 center, float radius, float seconds, Color color)
        {
            var root = new GameObject("Telegraph Circle");
            root.transform.position = center;
            var rim = Quad("Rim", center, 0f, Vector3.one * radius * 2.15f, Tinted(ref circleMat, VfxAssets.Ring, color * 2.2f));
            rim.transform.SetParent(root.transform, true);
            var fill = Quad("Fill", center, 0f, Vector3.one * 0.1f, Tinted(ref circleMat, VfxAssets.Glow, color * 1.1f));
            fill.transform.SetParent(root.transform, true);
            root.AddComponent<TelegraphAnim>().Setup(fill.transform, radius * 2.3f, seconds, rim.GetComponent<Renderer>()).Zone(center, Vector3.zero, radius, 0f);
            Object.Destroy(root, seconds + 0.05f);
            return root;
        }

        /// <summary>A long strip from <paramref name="from"/> along <paramref name="dir"/> (lunge path).</summary>
        public static GameObject Strip(Vector3 from, Vector3 dir, float length, float width, float seconds, Color color)
        {
            dir.y = 0f; dir.Normalize();
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            var root = new GameObject("Telegraph Strip");
            root.transform.position = from;
            var q = Quad("Strip", from + dir * (length * 0.5f), yaw, new Vector3(width, length, 1f), Tinted(ref stripMat, VfxAssets.Beam, color * 1.8f));
            q.transform.SetParent(root.transform, true);
            root.AddComponent<TelegraphAnim>().Setup(null, 0f, seconds, q.GetComponent<Renderer>()).Zone(from, dir, width * 0.5f, length);
            Object.Destroy(root, seconds + 0.05f);
            return root;
        }

        /// <summary>A lingering glowing patch on the floor (poison pool).</summary>
        public static GameObject Patch(Vector3 center, float radius, Color color, float seconds)
        {
            var root = new GameObject("Ground Patch");
            root.transform.position = center;
            var q = Quad("Pool", center, Random.Range(0f, 360f), Vector3.one * radius * 2.2f, Tinted(ref circleMat, VfxAssets.Glow, color * 1.6f));
            q.transform.SetParent(root.transform, true);
            root.AddComponent<TelegraphAnim>().Setup(null, 0f, seconds, q.GetComponent<Renderer>(), pulse: true).Zone(center, Vector3.zero, radius, 0f);
            Object.Destroy(root, seconds);
            return root;
        }
    }

    /// <summary>Animates a telegraph: the fill grows to full size and the rim pulses faster as the hit nears.</summary>
    public class TelegraphAnim : MonoBehaviour
    {
        Transform fill; float fullSize, seconds, start; Renderer rim; bool pulse;
        Color baseColor;

        public TelegraphAnim Setup(Transform fillT, float size, float duration, Renderer rimR, bool pulse = false)
        {
            fill = fillT; fullSize = size; seconds = Mathf.Max(0.05f, duration); rim = rimR; this.pulse = pulse;
            start = Time.time;
            if (rim != null) baseColor = rim.sharedMaterial.GetColor("_BaseColor");
            return this;
        }

        // ---- the ground it marks (Chapter XII: Ezra and Nyx read the telegraphs and step out of them)
        /// <summary>Every telegraph on the ground now.</summary>
        public static readonly System.Collections.Generic.List<TelegraphAnim> Live = new System.Collections.Generic.List<TelegraphAnim>();
        Vector3 zoneFrom, zoneDir; float zoneRadius, zoneLength;
        void OnEnable() => Live.Add(this);
        void OnDisable() => Live.Remove(this);

        /// <summary>A circle (<paramref name="length"/> 0) or a strip from <paramref name="from"/> along <paramref name="dir"/>.</summary>
        public TelegraphAnim Zone(Vector3 from, Vector3 dir, float radius, float length)
        {
            zoneFrom = from; zoneDir = dir; zoneDir.y = 0f; zoneDir = zoneDir.normalized; zoneRadius = radius; zoneLength = length;
            return this;
        }

        /// <summary>Does the marked ground cover <paramref name="p"/> (with <paramref name="margin"/> to spare)?</summary>
        public bool Covers(Vector3 p, float margin)
        {
            Vector3 d = p - zoneFrom; d.y = 0f;
            if (zoneLength <= 0f) return d.magnitude <= zoneRadius + margin;
            float along = Vector3.Dot(d, zoneDir);
            if (along < -margin || along > zoneLength + margin) return false;
            return (d - zoneDir * along).magnitude <= zoneRadius + margin;
        }

        /// <summary>The nearest way out of it from <paramref name="p"/>: a point just past its edge.</summary>
        public Vector3 WayOut(Vector3 p, float margin)
        {
            Vector3 d = p - zoneFrom; d.y = 0f;
            if (zoneLength <= 0f)
            {
                if (d.sqrMagnitude < 0.01f) d = Vector3.right;
                return zoneFrom + d.normalized * (zoneRadius + margin) + Vector3.up * (p.y - zoneFrom.y);
            }
            float along = Vector3.Dot(d, zoneDir);
            Vector3 side = d - zoneDir * along;
            if (side.sqrMagnitude < 0.01f) side = Vector3.Cross(Vector3.up, zoneDir);
            return p + side.normalized * (zoneRadius + margin - side.magnitude);
        }

        void Update()
        {
            float t = Mathf.Clamp01((Time.time - start) / seconds);
            if (fill != null) fill.localScale = Vector3.one * Mathf.Lerp(0.1f, fullSize, t);
            if (rim != null)
            {
                float f = pulse ? 0.75f + 0.25f * Mathf.Sin(Time.time * 4f) : 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * Mathf.Lerp(6f, 22f, t)));
                if (pulse && t > 0.85f) f *= (1f - t) / 0.15f;
                rim.sharedMaterial.SetColor("_BaseColor", baseColor * f);
            }
        }

        void OnDestroy()
        {
            // the tinted materials are per-telegraph instances
            foreach (var r in GetComponentsInChildren<Renderer>()) if (r.sharedMaterial != null) Destroy(r.sharedMaterial);
        }
    }
}
