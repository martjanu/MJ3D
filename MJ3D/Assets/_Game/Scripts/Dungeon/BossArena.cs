using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.VFX;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>Spider silk that the Blue Flame Rune burns away (arena dressing and the Queen's web patches).</summary>
    public class BurnableWeb : MonoBehaviour
    {
        public static readonly List<BurnableWeb> All = new List<BurnableWeb>();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        /// <summary>Burst into blue sparks and vanish after <paramref name="delay"/> seconds.</summary>
        public void Burn(float delay) => StartCoroutine(BurnRoutine(delay));

        System.Collections.IEnumerator BurnRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            SpellVfx.WebBurn(transform.position, Mathf.Clamp(transform.lossyScale.x / 2.5f, 0.6f, 2.2f));
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Dresses the Queen's floor: thick webbing on the arena walls, silk sheets in the throat, hanging threads,
    /// cocoons (some with something inside), webbed bones of the unlucky and a few weak green glows — and
    /// the egg sacs of phase 2. Everything silk is <see cref="BurnableWeb"/>.
    /// </summary>
    public static class BossArena
    {
        static Material silk, bone;

        static Material Silk()
        {
            if (silk == null) { silk = new Material(Core.ShaderLibrary.Lit); silk.SetColor("_BaseColor", new Color(0.82f, 0.82f, 0.76f)); silk.SetFloat("_Smoothness", 0.35f); }
            return silk;
        }

        static Material Bone()
        {
            if (bone == null) { bone = new Material(Core.ShaderLibrary.Lit); bone.SetColor("_BaseColor", new Color(0.78f, 0.74f, 0.62f)); }
            return bone;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material m, bool burnable = false)
        {
            var g = GameObject.CreatePrimitive(type);
            Object.Destroy(g.GetComponent<Collider>());
            g.name = name; g.transform.SetParent(parent, false);
            g.transform.position = pos; g.transform.localScale = scale;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = type == PrimitiveType.Quad ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            if (burnable) g.AddComponent<BurnableWeb>();
            return g;
        }

        public static void Dress(Transform parent, FloorLayout L)
        {
            var root = new GameObject("Arena Dressing").transform;
            root.SetParent(parent, false);
            var rng = new System.Random(55);
            float R() => (float)rng.NextDouble();
            var web = new Material(VfxAssets.Mat("vfx_web", VfxBlend.Alpha, 0.7f));
            var strand = new Material(VfxAssets.Mat("vfx_strand", VfxBlend.Alpha, 0.75f));
            Ashvale.AI.BossTelegraphs.NoSoft(web); Ashvale.AI.BossTelegraphs.NoSoft(strand);
            float cs = L.cellSize;
            Vector3 center = L.CellToWorld(BossFloor.ArenaCenter);
            float rad = BossFloor.ArenaRadius * cs;

            // wall webbing: sheets standing at the arena rim, facing the middle
            for (int i = 0; i < 22; i++)
            {
                float a = i / 22f * Mathf.PI * 2f + R() * 0.12f;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                var pos = center + dir * (rad + 0.3f) + Vector3.up * (1.6f + R() * 1.2f);
                float size = 3.6f + R() * 2.6f;
                var q = Prim(PrimitiveType.Quad, "Wall Web", root, pos, new Vector3(size, size, 1f), web, true);
                q.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, R() * 90f);
            }
            // sheets slung low across the edges and in the throat
            foreach (var c in new[] { new Vector2Int(22, 16), new Vector2Int(22, 19), new Vector2Int(21, 24), new Vector2Int(23, 37) })
            {
                var q = Prim(PrimitiveType.Quad, "Throat Web", root, L.CellToWorld(c) + Vector3.up * 2.4f, new Vector3(5f, 3.5f, 1f), web, true);
                q.transform.rotation = Quaternion.Euler(10f + R() * 20f, R() * 30f - 15f, R() * 40f - 20f);
            }
            // floor silk carpets (flat)
            for (int i = 0; i < 12; i++)
            {
                float a = R() * Mathf.PI * 2f, d = R() * rad * 0.85f;
                var pos = center + new Vector3(Mathf.Sin(a) * d, 0.05f, Mathf.Cos(a) * d);
                var q = Prim(PrimitiveType.Quad, "Floor Silk", root, pos, Vector3.one * (2.5f + R() * 2.5f), web, true);
                q.transform.rotation = Quaternion.Euler(90f, R() * 360f, 0f);
            }
            // hanging threads from the dark above
            for (int i = 0; i < 40; i++)
            {
                float a = R() * Mathf.PI * 2f, d = R() * rad;
                float len = 3f + R() * 5f;
                var top = center + new Vector3(Mathf.Sin(a) * d, 8f, Mathf.Cos(a) * d);
                var q = Prim(PrimitiveType.Quad, "Thread", root, top + Vector3.down * len * 0.5f, new Vector3(0.12f, len, 1f), strand, true);
                q.transform.rotation = Quaternion.Euler(0f, R() * 180f, 0f);
            }
            // cocoons against the walls, some hanging
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f + 0.3f;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                bool hang = i % 3 == 0;
                var pos = center + dir * (rad - 0.9f) + Vector3.up * (hang ? 2.6f : 0.8f);
                var c = Prim(PrimitiveType.Sphere, "Cocoon", root, pos, new Vector3(0.85f, 1.7f, 0.85f), Silk(), true);
                c.transform.rotation = Quaternion.Euler(R() * 30f - 15f, R() * 360f, R() * 40f - 20f);
                if (hang) Prim(PrimitiveType.Quad, "Cocoon Thread", root, pos + Vector3.up * 2.6f, new Vector3(0.1f, 4f, 1f), strand, true);
            }
            // webbed bones of those who came before
            for (int i = 0; i < 7; i++)
            {
                float a = R() * Mathf.PI * 2f, d = rad * (0.45f + R() * 0.45f);
                var pos = center + new Vector3(Mathf.Sin(a) * d, 0.12f, Mathf.Cos(a) * d);
                var pile = new GameObject("Webbed Bones").transform; pile.SetParent(root, false); pile.position = pos;
                for (int b = 0; b < 4; b++)
                {
                    var bn = Prim(PrimitiveType.Capsule, "Bone", pile, pos + new Vector3(R() - 0.5f, 0.05f, R() - 0.5f) * 0.8f, new Vector3(0.1f, 0.35f, 0.1f), Bone());
                    bn.transform.rotation = Quaternion.Euler(90f, R() * 360f, 0f);
                }
                Prim(PrimitiveType.Sphere, "Skull", pile, pos + new Vector3(0.2f, 0.12f, 0.1f), Vector3.one * 0.26f, Bone());
                var cover = Prim(PrimitiveType.Quad, "Silk Cover", pile, pos + Vector3.up * 0.25f, Vector3.one * 1.5f, web, true);
                cover.transform.rotation = Quaternion.Euler(80f, R() * 360f, 0f);
            }
            // a faint sick green glow from the egg chambers, and silk-white motes
            foreach (var n in BossFloor.SpawnNooks)
            {
                var l = new GameObject("Nook Glow").AddComponent<Light>();
                l.transform.SetParent(root, false); l.transform.position = L.CellToWorld(n) + Vector3.up * 0.8f;
                l.type = LightType.Point; l.color = new Color(0.45f, 1f, 0.35f); l.range = 5f; l.intensity = 1.2f; l.shadows = LightShadows.None;
            }
        }

        /// <summary>Phase 2 egg sacs: targetable, glowing, the Queen falls when both are destroyed.</summary>
        public static Damageable EggSac(Transform parent, Vector3 position, float hp)
        {
            var go = new GameObject("Egg Sac");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.layer = Layers.Enemy;
            var col = go.AddComponent<CapsuleCollider>(); col.center = new Vector3(0f, 0.9f, 0f); col.height = 1.9f; col.radius = 0.75f;
            var eggMat = new Material(Core.ShaderLibrary.Lit);
            eggMat.SetColor("_BaseColor", new Color(0.78f, 0.86f, 0.62f));
            eggMat.EnableKeyword("_EMISSION"); eggMat.SetColor("_EmissionColor", new Color(0.25f, 0.6f, 0.15f) * 1.4f);
            var body = Prim(PrimitiveType.Sphere, "Sac", go.transform, position + Vector3.up * 0.9f, new Vector3(1.3f, 1.8f, 1.3f), eggMat);
            for (int i = 0; i < 5; i++)
            {
                var egg = Prim(PrimitiveType.Sphere, "Egg", go.transform, position + new Vector3(Mathf.Sin(i * 1.3f) * 0.5f, 0.35f + (i % 2) * 0.3f, Mathf.Cos(i * 1.3f) * 0.5f), Vector3.one * 0.45f, eggMat);
                egg.transform.SetParent(body.transform, true);
            }
            var web = new Material(VfxAssets.Mat("vfx_web", VfxBlend.Alpha, 0.7f));
            Ashvale.AI.BossTelegraphs.NoSoft(web);
            var wrap = Prim(PrimitiveType.Quad, "Wrap", go.transform, position + Vector3.up * 1f, new Vector3(2.4f, 2.4f, 1f), web);
            wrap.AddComponent<FaceCamera>();
            var l = new GameObject("Glow").AddComponent<Light>();
            l.transform.SetParent(go.transform, false); l.transform.localPosition = Vector3.up * 1f;
            l.type = LightType.Point; l.color = new Color(0.5f, 1f, 0.35f); l.range = 6f; l.intensity = 2.2f; l.shadows = LightShadows.None;
            go.AddComponent<StatusEffects>();
            var d = go.AddComponent<Damageable>();
            d.Configure(hp, 0f, 0f, null, CreatureTag.None);
            go.AddComponent<EggSacPulse>();
            UI.EnemyHealthBars.Track(d, "Egg Sac", () => go.transform.position + Vector3.up * 2.3f);   // the bar over every foe (2026-11-25)
            return d;
        }
    }

    /// <summary>Egg sacs throb (and stop once destroyed).</summary>
    public class EggSacPulse : MonoBehaviour
    {
        Damageable d; Transform body; float phase;
        void Awake() { d = GetComponent<Damageable>(); body = transform.Find("Sac"); phase = Random.value * 6f; }
        void Update()
        {
            if (body == null || d == null || !d.IsAlive) return;
            float k = 1f + 0.06f * Mathf.Sin(Time.time * 3.2f + phase);
            body.localScale = new Vector3(1.3f * k, 1.8f / k, 1.3f * k);
        }
    }

    /// <summary>Keeps a quad facing the camera (yaw only).</summary>
    public class FaceCamera : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var f = cam.transform.forward; f.y = 0f;
            if (f.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(f);
        }
    }
}
