using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The ground's growth on the Wildwood's hills (the rebuild of 2026-11-10): the same grass, clover, shrubs, heather,
    /// bracken, sedge and moss as <see cref="GroundGrowth"/>, but grown at run time, a 24 m chunk at a time as the camera
    /// comes near, from the region's seed. A 700 m region (with the forest round it) would be half a million plants to
    /// store; grown from the seed it stores none, and the same plant always stands in the same place. Nothing grows on a
    /// path, in water, on rock too steep, or where the fen has burned (<see cref="Burn"/>). Decoration only.
    /// </summary>
    public class WildGrowth : MonoBehaviour
    {
        [System.Serializable]
        public class Kind
        {
            public string name;
            public Mesh mesh;
            public Material[] materials;
            public bool shadows;
            /// <summary>How much of it this region grows (0 = none).</summary>
            public int weight;
        }

        public Kind[] kinds = new Kind[0];
        public int region = 1;
        public Terrain terrain;
        public int seed = 9100;
        /// <summary>Patches of plants per chunk, and how far from the camera a chunk is drawn.</summary>
        public int patchesPerChunk = 46;
        public float drawRange = 60f;

        const float ChunkSize = 24f;
        const int Keep = 260;   // chunks remembered before the far ones are forgotten

        class Chunk
        {
            public Bounds bounds;
            public Matrix4x4[][] byKind;
            public int[] counts;
            public int lastSeen;
        }

        readonly Dictionary<long, Chunk> chunks = new Dictionary<long, Chunk>();
        readonly HashSet<long> burnt = new HashSet<long>();   // 2 m cells the fire took
        readonly List<long> old = new List<long>();
        readonly Plane[] planes = new Plane[6];
        readonly List<Matrix4x4>[] building = new List<Matrix4x4>[32];
        WildwoodMap.Shape shape;
        int weightSum;

        static long Key(int x, int z) => ((long)(x + 100000) << 32) | (uint)(z + 100000);

        void Awake()
        {
            shape = WildwoodMap.Of(region);
            foreach (var k in kinds) weightSum += Mathf.Max(0, k.weight);
            for (int i = 0; i < building.Length; i++) building[i] = new List<Matrix4x4>();
        }

        /// <summary>Burn away what grows in a square (world centre, half its side): the fen fire, cell by cell.</summary>
        public void Burn(Vector3 world, float half)
        {
            Vector3 l = transform.InverseTransformPoint(world);
            for (float z = l.z - half; z <= l.z + half; z += 2f)
                for (float x = l.x - half; x <= l.x + half; x += 2f)
                    burnt.Add(Key(Mathf.FloorToInt(x / 2f), Mathf.FloorToInt(z / 2f)));
            int cx0 = Mathf.FloorToInt((l.x - half) / ChunkSize), cx1 = Mathf.FloorToInt((l.x + half) / ChunkSize);
            int cz0 = Mathf.FloorToInt((l.z - half) / ChunkSize), cz1 = Mathf.FloorToInt((l.z + half) / ChunkSize);
            for (int cz = cz0; cz <= cz1; cz++) for (int cx = cx0; cx <= cx1; cx++) chunks.Remove(Key(cx, cz));   // grown again without the burnt cells
        }

        /// <summary>How far round the eel-catcher's house the ground is bare (m: the house is 10 x 8 m).</summary>
        public const float BareHouse = 7.5f;

        bool Grows(float x, float z)
        {
            if (Mathf.Abs(x) > WildwoodMap.TerrainHalf - 2f || Mathf.Abs(z) > WildwoodMap.TerrainHalf - 2f) return false;
            if (burnt.Count > 0 && burnt.Contains(Key(Mathf.FloorToInt(x / 2f), Mathf.FloorToInt(z / 2f)))) return false;
            if (shape == null) return true;
            // nothing grows through the eel-catcher's floor (her house in the fen)
            if (region == WildwoodStory.Marsh && (new Vector2(x, z) - WildwoodMap.EelHut).sqrMagnitude < BareHouse * BareHouse) return false;
            if (shape.PathDistance(x, z) < 0.6f) return false;
            if (shape.WaterAt(x, z) != null || shape.PondAt(x, z) != null) return false;
            foreach (var c in shape.channels) if (!c.Wet && c.Distance(x, z, out _) < c.width * 0.5f + c.bank) return false;
            return true;
        }

        Chunk Grow(int cx, int cz)
        {
            var rng = new System.Random(unchecked(seed + region * 7919 + cx * 73856093 + cz * 19349663));
            for (int k = 0; k < kinds.Length && k < building.Length; k++) building[k].Clear();
            float x0 = cx * ChunkSize, z0 = cz * ChunkSize;
            float ox = region * 31.3f, oz = region * 17.9f;
            var c = new Chunk();
            bool first = true; var b = new Bounds();
            Vector3 tp = terrain != null ? terrain.transform.position : transform.position;
            for (int p = 0; p < patchesPerChunk && weightSum > 0; p++)
            {
                float px = x0 + (float)rng.NextDouble() * ChunkSize, pz = z0 + (float)rng.NextDouble() * ChunkSize;
                int r = rng.Next(weightSum), kind = 0;
                for (; kind < kinds.Length - 1; kind++) { int w = Mathf.Max(0, kinds[kind].weight); if (r < w) break; r -= w; }
                bool big = kinds[kind].shadows;
                int count = big ? rng.Next(1, 4) : rng.Next(3, 9);
                float spread = big ? 2.5f : 1.8f;
                bool thin = rng.NextDouble() > 0.25 + 0.75 * Mathf.PerlinNoise(ox + px * 0.03f, oz + pz * 0.03f);   // thick here, thin there
                for (int j = 0; j < count; j++)
                {
                    float x = px + (float)(rng.NextDouble() * 2 - 1) * spread, z = pz + (float)(rng.NextDouble() * 2 - 1) * spread;
                    float yaw = (float)rng.NextDouble() * 360f, sc = 0.75f + (float)rng.NextDouble() * 0.5f;
                    if (thin || kind >= building.Length || !Grows(x, z)) continue;
                    Vector3 w = transform.TransformPoint(new Vector3(x, 0f, z));
                    if (terrain != null)
                    {
                        w.y = terrain.SampleHeight(w) + tp.y;
                        var td = terrain.terrainData;
                        if (td.GetSteepness((w.x - tp.x) / td.size.x, (w.z - tp.z) / td.size.z) > 38f) continue;   // bare rock
                    }
                    building[kind].Add(Matrix4x4.TRS(w, Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc));
                    if (first) { b = new Bounds(w, Vector3.zero); first = false; } else b.Encapsulate(w);
                }
            }
            c.byKind = new Matrix4x4[kinds.Length][]; c.counts = new int[kinds.Length];
            for (int k = 0; k < kinds.Length && k < building.Length; k++) { c.byKind[k] = building[k].ToArray(); c.counts[k] = c.byKind[k].Length; }
            b.Expand(new Vector3(3f, 0f, 3f)); b.Encapsulate(b.max + Vector3.up * 2f);
            c.bounds = b;
            return c;
        }

        void Update()
        {
            var cam = Camera.main;
            if (cam == null || kinds.Length == 0) return;
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            Vector3 cp = cam.transform.position;
            // where the camera looks at the ground, roughly: the growth is drawn round that, not round the camera itself
            Vector3 l = transform.InverseTransformPoint(cp);
            float range = drawRange + Mathf.Max(0f, cp.y - WildwoodGround.Y(cp));
            int cx0 = Mathf.FloorToInt((l.x - range) / ChunkSize), cx1 = Mathf.FloorToInt((l.x + range) / ChunkSize);
            int cz0 = Mathf.FloorToInt((l.z - range) / ChunkSize), cz1 = Mathf.FloorToInt((l.z + range) / ChunkSize);
            int frame = Time.frameCount, grown = 0;
            for (int cz = cz0; cz <= cz1; cz++)
                for (int cx = cx0; cx <= cx1; cx++)
                {
                    float mx = (cx + 0.5f) * ChunkSize - l.x, mz = (cz + 0.5f) * ChunkSize - l.z;
                    if (mx * mx + mz * mz > (range + ChunkSize) * (range + ChunkSize)) continue;
                    long key = Key(cx, cz);
                    if (!chunks.TryGetValue(key, out var c))
                    {
                        if (grown >= 1) continue;   // one a frame: six at once was a hitch each time a new row came into range as he walked (the user, 2026-11-12)
                        c = Grow(cx, cz); chunks[key] = c; grown++;
                    }
                    c.lastSeen = frame;
                    if (!GeometryUtility.TestPlanesAABB(planes, c.bounds)) continue;
                    for (int k = 0; k < kinds.Length; k++)
                    {
                        int count = c.counts[k];
                        var kind = kinds[k];
                        if (count == 0 || kind.mesh == null) continue;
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
            if (chunks.Count > Keep)
            {
                old.Clear();
                foreach (var kv in chunks) if (frame - kv.Value.lastSeen > 600) old.Add(kv.Key);
                foreach (long k in old) chunks.Remove(k);
            }
        }
    }
}
