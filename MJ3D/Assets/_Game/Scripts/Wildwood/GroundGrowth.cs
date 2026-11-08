using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The Wildwood's ground growth (2026-10-29, the user: "lots of green on the ground, not a plain forest"): thousands of
    /// grass tufts, clover, shrubs, berries, heather, bracken, sedge, moss and saplings (Art/ForestKit, the "ground" group),
    /// drawn GPU-instanced from a list of spots the builder wrote (WildwoodBuilder.Growth), so they cost no GameObjects and
    /// no merged meshes. Decoration only: no colliders, they hide nobody. They sway with the rest (the Wind Lit shader is
    /// in world space). Only the chunks near the camera and in its view are drawn. The fen fire burns them away
    /// (<see cref="Burn"/>, from <see cref="FenFireLook"/>).
    /// </summary>
    public class GroundGrowth : MonoBehaviour
    {
        [System.Serializable]
        public class Kind
        {
            public string name;
            public Mesh mesh;
            public Material[] materials;
            public bool shadows;
        }

        public const int Stride = 5;   // x, z (local), yaw (degrees), scale, kind
        public const float DrawRange = 45f;

        public Kind[] kinds = new Kind[0];
        /// <summary>The plants, <see cref="Stride"/> floats each, in the region's local space (the ground is y = 0).</summary>
        public float[] plants = new float[0];
        /// <summary>Or the plants in their own asset (read into <see cref="plants"/> on load).</summary>
        public GrowthPlants source;
        /// <summary>Drawn this much farther than <see cref="DrawRange"/> (Chapter VII's title looks far down the road).</summary>
        public float extraRange;
        const float chunk = 24f;   // metres a side of a drawn (and culled) piece

        class Chunk
        {
            public Bounds bounds;
            public List<int> members = new List<int>();
            public Matrix4x4[][] byKind;
            public int[] counts;
        }

        Chunk[] chunks;
        bool[] gone;
        readonly HashSet<Chunk> dirty = new HashSet<Chunk>();
        int chunksX;
        Vector2 min;
        Plane[] planes = new Plane[6];

        void Awake()
        {
            if (source != null) plants = source.plants;
            Build();
        }

        void Build()
        {
            int n = plants.Length / Stride;
            gone = new bool[n];
            if (n == 0) { chunks = new Chunk[0]; return; }
            float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                float x = plants[i * Stride], z = plants[i * Stride + 1];
                if (x < x0) x0 = x; if (x > x1) x1 = x; if (z < z0) z0 = z; if (z > z1) z1 = z;
            }
            min = new Vector2(x0, z0);
            chunksX = Mathf.FloorToInt((x1 - x0) / chunk) + 1;
            int chunksZ = Mathf.FloorToInt((z1 - z0) / chunk) + 1;
            chunks = new Chunk[chunksX * chunksZ];
            for (int i = 0; i < n; i++)
            {
                int c = Index(plants[i * Stride], plants[i * Stride + 1]);
                if (chunks[c] == null) chunks[c] = new Chunk();
                chunks[c].members.Add(i);
            }
            foreach (var c in chunks) if (c != null) Fill(c);
        }

        int Index(float x, float z) => Mathf.FloorToInt((z - min.y) / chunk) * chunksX + Mathf.FloorToInt((x - min.x) / chunk);

        /// <summary>A chunk's matrices by kind (again after a burn), and its bounds in the world.</summary>
        void Fill(Chunk c)
        {
            int k = kinds.Length;
            c.counts = new int[k];
            foreach (int i in c.members) if (!gone[i]) { int kind = (int)plants[i * Stride + 4]; if (kind < k) c.counts[kind]++; }
            c.byKind = new Matrix4x4[k][];
            for (int j = 0; j < k; j++) c.byKind[j] = new Matrix4x4[c.counts[j]];
            var at = new int[k];
            bool first = true; var b = new Bounds();
            foreach (int i in c.members)
            {
                if (gone[i]) continue;
                int kind = (int)plants[i * Stride + 4];
                if (kind >= k) continue;
                float s = plants[i * Stride + 3];
                Vector3 p = transform.TransformPoint(new Vector3(plants[i * Stride], 0f, plants[i * Stride + 1]));
                c.byKind[kind][at[kind]++] = Matrix4x4.TRS(p, transform.rotation * Quaternion.Euler(0f, plants[i * Stride + 2], 0f), Vector3.one * s);
                if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
            }
            b.Expand(new Vector3(3f, 0f, 3f)); b.Encapsulate(b.max + Vector3.up * 2f);   // the plants' own size, and the wind
            c.bounds = b;
        }

        /// <summary>Burn away what grows in a square (world centre, half its side): the fen fire, cell by cell.</summary>
        public void Burn(Vector3 world, float half)
        {
            if (chunks == null || chunks.Length == 0) return;
            Vector3 l = transform.InverseTransformPoint(world);
            for (float dz = -half; dz <= half + 0.01f; dz += half * 2f)
                for (float dx = -half; dx <= half + 0.01f; dx += half * 2f)
                {
                    int c = Index(l.x + dx, l.z + dz);
                    if (c < 0 || c >= chunks.Length || chunks[c] == null) continue;
                    var ch = chunks[c];
                    foreach (int i in ch.members)
                        if (!gone[i] && Mathf.Abs(plants[i * Stride] - l.x) <= half && Mathf.Abs(plants[i * Stride + 1] - l.z) <= half) { gone[i] = true; dirty.Add(ch); }
                }
        }

        void Update()
        {
            if (dirty.Count > 0) { foreach (var c in dirty) Fill(c); dirty.Clear(); }
            var cam = Camera.main;
            if (cam == null || chunks == null) return;
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            Vector3 cp = cam.transform.position;
            float range = DrawRange + extraRange + cp.y;
            for (int ci = 0; ci < chunks.Length; ci++)
            {
                var c = chunks[ci];
                if (c == null) continue;
                Vector3 d = c.bounds.center - cp; d.y = 0f;
                if (d.sqrMagnitude > range * range || !GeometryUtility.TestPlanesAABB(planes, c.bounds)) continue;
                for (int k = 0; k < kinds.Length; k++)
                {
                    int count = c.counts[k];
                    if (count == 0) continue;
                    var kind = kinds[k];
                    if (kind.mesh == null) continue;
                    for (int s = 0; s < kind.materials.Length && s < kind.mesh.subMeshCount; s++)
                    {
                        var rp = new RenderParams(kind.materials[s])
                        {
                            worldBounds = c.bounds, receiveShadows = true, layer = gameObject.layer,
                            shadowCastingMode = kind.shadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                        };
                        Graphics.RenderMeshInstanced(rp, kind.mesh, s, c.byKind[k], count);
                    }
                }
            }
        }
    }
}
