using System.Collections.Generic;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// A region's trees, bushes and rocks since the rebuild of 2026-11-10: about fifteen thousand a region, far too many
    /// to be GameObjects (the scene file would pass the repository's limit, and loading four regions of them would take
    /// minutes). They are a list of spots (<see cref="StandData"/>) drawn GPU-instanced, chunk by chunk, near the camera.
    /// What the game needs of them is made real only round the hero, from pools:
    /// <list type="bullet">
    /// <item>a trunk's or a rock's collider (Wall layer: it stops a hunter's eyes and an arrow);</item>
    /// <item>a bush's or tall grass's <see cref="WildwoodCover"/> (a thick one can be slept in).</item>
    /// </list>
    /// A crown between the camera and the hero is drawn faded, as the walls are. The NavMesh was baked with every trunk
    /// standing (the builder puts temporary colliders in), so nobody walks through one that has no collider just now.
    /// </summary>
    public class ForestStand : MonoBehaviour
    {
        [System.Serializable]
        public class Kind
        {
            public string name;
            public Mesh mesh;
            public Material[] materials;
            public bool shadows = true;
            /// <summary>A trunk in the way (its radius; 0 = none), 3 m tall.</summary>
            public float trunk;
            /// <summary>A rock or a log in the way: a box standing on its foot (zero = none).</summary>
            public Vector3 solid;
            /// <summary>The crown: its middle's height and its radius (0 = bare: nothing to see through).</summary>
            public float crownY, crownRadius;
            /// <summary>Cover for the hero (its radius at scale 1; 0 = none), and whether he can lie down in it.</summary>
            public float cover;
            public bool thick;
        }

        public Kind[] kinds = new Kind[0];
        public StandData data;
        /// <summary>How far from the camera a chunk is still drawn (the fog hides the rest).</summary>
        public float drawRange = 150f;

        const int S = StandData.Stride;
        const float ChunkSize = 32f, Real = 46f, CoverReal = 26f, FadeAlpha = 0.22f, FadeSpeed = 3.5f, FadeReach = 1.5f, BigCrownAlpha = 0.06f;

        class Chunk
        {
            public Bounds bounds;
            public List<int> members = new List<int>();
            public Matrix4x4[][] byKind;
            public int[] counts;
        }

        float[] items;
        Chunk[] chunks;
        int chunksX, chunksZ;
        Vector2 min;
        readonly Plane[] planes = new Plane[6];
        readonly HashSet<Chunk> dirty = new HashSet<Chunk>();

        // what is real just now: item → its pooled object
        readonly Dictionary<int, GameObject> solids = new Dictionary<int, GameObject>();
        readonly Dictionary<int, WildwoodCover> covers = new Dictionary<int, WildwoodCover>();
        readonly Stack<GameObject> trunkPool = new Stack<GameObject>(), boxPool = new Stack<GameObject>(), coverPool = new Stack<GameObject>();
        readonly List<int> scratch = new List<int>();
        Transform poolRoot;
        Vector3 realAt = new Vector3(float.MaxValue, 0f, 0f);
        int wallLayer, interactLayer;

        // faded crowns: item → how see-through it is now (1 = solid)
        readonly Dictionary<int, float> fade = new Dictionary<int, float>();
        readonly HashSet<int> wanted = new HashSet<int>();
        readonly List<int> fadeKeys = new List<int>();
        Material[][] ghosts;
        MaterialPropertyBlock block;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public int Count => items != null ? items.Length / S : 0;

        void Awake()
        {
            wallLayer = LayerMask.NameToLayer("Wall"); interactLayer = LayerMask.NameToLayer("Interactable");
            items = data != null ? data.items : new float[0];
            block = new MaterialPropertyBlock();
            poolRoot = new GameObject("Stand Pool").transform;
            poolRoot.SetParent(transform, false);
            Build();
        }

        void Build()
        {
            int n = Count;
            if (n == 0) { chunks = new Chunk[0]; return; }
            float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                float x = items[i * S], z = items[i * S + 2];
                if (x < x0) x0 = x; if (x > x1) x1 = x; if (z < z0) z0 = z; if (z > z1) z1 = z;
            }
            min = new Vector2(x0, z0);
            chunksX = Mathf.FloorToInt((x1 - x0) / ChunkSize) + 1;
            chunksZ = Mathf.FloorToInt((z1 - z0) / ChunkSize) + 1;
            chunks = new Chunk[chunksX * chunksZ];
            for (int i = 0; i < n; i++)
            {
                int c = Index(items[i * S], items[i * S + 2]);
                if (chunks[c] == null) chunks[c] = new Chunk();
                chunks[c].members.Add(i);
            }
            foreach (var c in chunks) if (c != null) Fill(c);
        }

        int Index(float x, float z) => Mathf.Clamp(Mathf.FloorToInt((z - min.y) / ChunkSize), 0, chunksZ - 1) * chunksX + Mathf.Clamp(Mathf.FloorToInt((x - min.x) / ChunkSize), 0, chunksX - 1);

        Vector3 Local(int i) => new Vector3(items[i * S], items[i * S + 1], items[i * S + 2]);
        Vector3 World(int i) => transform.TransformPoint(Local(i));
        int KindOf(int i) => (int)items[i * S + 5];
        float ScaleOf(int i) => items[i * S + 4];
        Matrix4x4 Matrix(int i) => Matrix4x4.TRS(World(i), transform.rotation * Quaternion.Euler(0f, items[i * S + 3], 0f), Vector3.one * ScaleOf(i));

        /// <summary>A chunk's matrices by kind (the faded ones are left out: they're drawn one by one), and its bounds.</summary>
        void Fill(Chunk c)
        {
            int k = kinds.Length;
            c.counts = new int[k];
            foreach (int i in c.members) { int kind = KindOf(i); if (kind < k && !fade.ContainsKey(i)) c.counts[kind]++; }
            c.byKind = new Matrix4x4[k][];
            for (int j = 0; j < k; j++) c.byKind[j] = new Matrix4x4[c.counts[j]];
            var at = new int[k];
            bool first = true; var b = new Bounds();
            foreach (int i in c.members)
            {
                int kind = KindOf(i);
                if (kind >= k) continue;
                Vector3 p = World(i);
                if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
                if (!fade.ContainsKey(i)) c.byKind[kind][at[kind]++] = Matrix(i);
            }
            b.Expand(new Vector3(14f, 0f, 14f)); b.Encapsulate(b.max + Vector3.up * 22f);   // the crowns' reach, and the tallest of them
            c.bounds = b;
        }

        void Update()
        {
            var hero = Hero.Current;
            var cam = Camera.main;
            if (hero != null && (hero.transform.position - realAt).sqrMagnitude > 16f) MakeReal(hero.transform.position);
            if (hero != null && (dropSolid.Count > 0 || dropCover.Count > 0 || want.Count > 0)) Settle(hero.transform.position);
            if (cam != null && hero != null) Fade(cam.transform.position, hero.transform.position + Vector3.up * 1.2f);
            if (dirty.Count > 0) { foreach (var c in dirty) Fill(c); dirty.Clear(); }
            if (cam == null || chunks == null) return;
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            Vector3 cp = cam.transform.position;
            float range = drawRange + cp.y - transform.position.y;
            for (int ci = 0; ci < chunks.Length; ci++)
            {
                var c = chunks[ci];
                if (c == null) continue;
                Vector3 d = c.bounds.center - cp; d.y = 0f;
                if (d.sqrMagnitude > range * range || !GeometryUtility.TestPlanesAABB(planes, c.bounds)) continue;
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
            DrawFaded();
        }

        // ----------------------------------------------------------------- real round the hero

        /// <summary>Every item within <paramref name="r"/> of a world spot, into <see cref="scratch"/>.</summary>
        void Near(Vector3 world, float r)
        {
            scratch.Clear();
            if (chunks == null || chunks.Length == 0) return;
            Vector3 l = transform.InverseTransformPoint(world);
            int cx0 = Mathf.FloorToInt((l.x - r - min.x) / ChunkSize), cx1 = Mathf.FloorToInt((l.x + r - min.x) / ChunkSize);
            int cz0 = Mathf.FloorToInt((l.z - r - min.y) / ChunkSize), cz1 = Mathf.FloorToInt((l.z + r - min.y) / ChunkSize);
            for (int cz = Mathf.Max(0, cz0); cz <= Mathf.Min(chunksZ - 1, cz1); cz++)
                for (int cx = Mathf.Max(0, cx0); cx <= Mathf.Min(chunksX - 1, cx1); cx++)
                {
                    var c = chunks[cz * chunksX + cx];
                    if (c == null) continue;
                    foreach (int i in c.members)
                    {
                        float dx = items[i * S] - l.x, dz = items[i * S + 2] - l.z;
                        if (dx * dx + dz * dz <= r * r) scratch.Add(i);
                    }
                }
        }

        // what MakeReal found to do, done a few a frame by Settle: switching dozens of colliders on and off in the one
        // frame he crossed a 4 m line was a short hitch every few steps (the user, 2026-11-12: "it lags as I walk")
        readonly Queue<int> dropSolid = new Queue<int>(), dropCover = new Queue<int>(), want = new Queue<int>();
        /// <summary>How many colliders are switched in a frame.</summary>
        public const int SettlePerFrame = 6;

        void MakeReal(Vector3 hero)
        {
            realAt = hero;
            // let go of what he has left behind
            dropSolid.Clear(); dropCover.Clear(); want.Clear();
            foreach (var kv in solids) if ((World(kv.Key) - hero).sqrMagnitude > (Real + 8f) * (Real + 8f)) dropSolid.Enqueue(kv.Key);
            foreach (var kv in covers) if ((World(kv.Key) - hero).sqrMagnitude > (CoverReal + 8f) * (CoverReal + 8f)) dropCover.Enqueue(kv.Key);
            Near(hero, Real);
            // nearest first: what he is about to walk into is solid before what stands at the edge of the ring
            scratch.Sort((a, b) => (World(a) - hero).sqrMagnitude.CompareTo((World(b) - hero).sqrMagnitude));
            foreach (int i in scratch) want.Enqueue(i);
        }

        void Settle(Vector3 hero)
        {
            int done = 0;
            // what is right beside him can't wait a frame
            while (want.Count > 0 && (done < SettlePerFrame || (World(want.Peek()) - hero).sqrMagnitude < 36f)) { if (Make(want.Dequeue(), hero)) done++; }
            while (done < SettlePerFrame && dropSolid.Count > 0)
            {
                int i = dropSolid.Dequeue();
                if (!solids.TryGetValue(i, out var g) || (World(i) - hero).sqrMagnitude <= (Real + 8f) * (Real + 8f)) continue;
                solids.Remove(i); g.SetActive(false); (kinds[KindOf(i)].trunk > 0f ? trunkPool : boxPool).Push(g); done++;
            }
            while (done < SettlePerFrame && dropCover.Count > 0)
            {
                int i = dropCover.Dequeue();
                if (!covers.TryGetValue(i, out var c) || (World(i) - hero).sqrMagnitude <= (CoverReal + 8f) * (CoverReal + 8f)) continue;
                covers.Remove(i); c.gameObject.SetActive(false); coverPool.Push(c.gameObject); done++;
            }
        }

        /// <summary>The item's collider and cover, if it has none yet and he is still near it. True when something was switched on.</summary>
        bool Make(int i, Vector3 hero)
        {
            bool made = false;
            if ((World(i) - hero).sqrMagnitude > (Real + 4f) * (Real + 4f)) return false;
            {
                var kind = kinds[KindOf(i)];
                float sc = ScaleOf(i);
                if ((kind.trunk > 0f || kind.solid != Vector3.zero) && !solids.ContainsKey(i))
                {
                    bool trunk = kind.trunk > 0f;
                    var pool = trunk ? trunkPool : boxPool;
                    GameObject g;
                    if (pool.Count > 0) g = pool.Pop();
                    else
                    {
                        g = new GameObject(trunk ? "Trunk" : "Rock") { layer = wallLayer };
                        g.transform.SetParent(poolRoot, false);
                        if (trunk) g.AddComponent<CapsuleCollider>(); else g.AddComponent<BoxCollider>();
                    }
                    g.transform.SetPositionAndRotation(World(i), transform.rotation * Quaternion.Euler(0f, items[i * S + 3], 0f));
                    if (trunk) { var cc = g.GetComponent<CapsuleCollider>(); cc.radius = (kind.trunk + 0.15f) * sc; cc.height = 3f * sc; cc.center = Vector3.up * 1.5f * sc; }
                    else { var bc = g.GetComponent<BoxCollider>(); bc.size = kind.solid * sc; bc.center = new Vector3(0f, kind.solid.y * sc * 0.5f, 0f); }
                    g.SetActive(true);
                    solids[i] = g;
                    made = true;
                }
                if (kind.cover > 0f && !covers.ContainsKey(i) && (World(i) - hero).sqrMagnitude <= CoverReal * CoverReal)
                {
                    GameObject g;
                    if (coverPool.Count > 0) g = coverPool.Pop();
                    else
                    {
                        g = new GameObject("Cover");
                        g.SetActive(false);
                        g.transform.SetParent(poolRoot, false);
                        g.AddComponent<WildwoodCover>();
                        g.AddComponent<SphereCollider>();
                    }
                    var c = g.GetComponent<WildwoodCover>();
                    c.radius = kind.cover * sc; c.thick = kind.thick; c.label = "Thick Bush";
                    var sp = g.GetComponent<SphereCollider>();
                    sp.enabled = kind.thick; sp.radius = c.radius * 0.8f; sp.center = Vector3.up * 0.6f;
                    g.layer = kind.thick ? interactLayer : 0;
                    g.transform.position = World(i);
                    g.SetActive(true);
                    covers[i] = c;
                    made = true;
                }
            }
            return made;
        }

        // ----------------------------------------------------------------- the crowns between the camera and the hero

        void Fade(Vector3 cam, Vector3 hero)
        {
            wanted.Clear();
            Near(hero, 30f);
            Vector3 line = hero - cam; float len = line.magnitude;
            if (len > 0.5f)
            {
                line /= len;
                foreach (int i in scratch)
                {
                    var kind = kinds[KindOf(i)];
                    if (kind.crownRadius <= 0f) continue;
                    float sc = ScaleOf(i);
                    Vector3 crown = World(i) + Vector3.up * kind.crownY * sc;
                    float t = Mathf.Clamp(Vector3.Dot(crown - cam, line), 0f, len - 1.5f);
                    // (half as wide again as the crown's own radius: a crown is no ball, and the old wood's great trees hid
                    // him whole under boughs that reach past it; seen 2026-11-14 at the old wood's start)
                    float reach = kind.crownRadius * sc * FadeReach;
                    if ((cam + line * t - crown).sqrMagnitude < reach * reach) wanted.Add(i);
                }
            }
            foreach (int i in wanted) if (!fade.ContainsKey(i)) { fade[i] = 1f; dirty.Add(chunks[Index(items[i * S], items[i * S + 2])]); }
            fadeKeys.Clear(); fadeKeys.AddRange(fade.Keys);
            float step = FadeSpeed * Time.unscaledDeltaTime;
            foreach (int i in fadeKeys)
            {
                float a = Mathf.MoveTowards(fade[i], wanted.Contains(i) ? FadeAlpha : 1f, step);
                if (a >= 0.999f && !wanted.Contains(i)) { fade.Remove(i); dirty.Add(chunks[Index(items[i * S], items[i * S + 2])]); }
                else fade[i] = a;
            }
        }

        void DrawFaded()
        {
            if (fade.Count == 0) return;
            if (ghosts == null) ghosts = new Material[kinds.Length][];
            foreach (var kv in fade)
            {
                int k = KindOf(kv.Key);
                var kind = kinds[k];
                if (kind.mesh == null) continue;
                if (ghosts[k] == null)
                {
                    ghosts[k] = new Material[kind.materials.Length];
                    for (int s = 0; s < kind.materials.Length; s++) ghosts[k][s] = Core.RuntimeAssetOwner.Own(gameObject, Ghost(kind.materials[s]));
                }
                var m = Matrix(kv.Key);
                for (int s = 0; s < ghosts[k].Length && s < kind.mesh.subMeshCount; s++)
                {
                    var g = ghosts[k][s];
                    if (g == null) continue;
                    var col = kind.materials[s].HasProperty(BaseColorId) ? kind.materials[s].GetColor(BaseColorId) : Color.white;
                    // a great crown is many boughs one over another: at the usual see-through share eight layers of it
                    // were as good as solid, and the old wood's trees hid him whole (seen 2026-11-14). The bigger the
                    // crown, the thinner it is drawn
                    float big = Mathf.InverseLerp(3.5f, 6f, kind.crownRadius * ScaleOf(kv.Key));
                    col.a = Mathf.Lerp(1f, Mathf.Lerp(FadeAlpha, BigCrownAlpha, big), Mathf.InverseLerp(1f, FadeAlpha, kv.Value));
                    block.SetColor(BaseColorId, col);
                    var rp = new RenderParams(g) { matProps = block, layer = gameObject.layer, receiveShadows = false, shadowCastingMode = ShadowCastingMode.Off, worldBounds = new Bounds(m.GetColumn(3), Vector3.one * 40f) };
                    Graphics.RenderMesh(rp, kind.mesh, s, m);
                }
            }
        }

        /// <summary>A see-through copy of a lit material (as <see cref="CameraSystem.OcclusionFader"/> makes for the walls).</summary>
        static Material Ghost(Material src)
        {
            if (src == null) return null;
            var g = new Material(src) { name = src.name + " (ghost)" };
            // the trees' own shader (Ashvale/Wind Lit) writes depth and never blends: a ghost made of it was as solid as
            // the tree, and no crown ever faded (found 2026-11-14 under the old wood's great trees). The ghost is drawn
            // with the plain lit shader instead: it stands still while it is see-through, which nobody will notice
            if (src.shader != null && src.shader.name == "Ashvale/Wind Lit" && Core.ShaderLibrary.Lit != null) g.shader = Core.ShaderLibrary.Lit;
            g.SetFloat("_Surface", 1f);
            g.SetFloat("_Blend", 0f);
            g.SetOverrideTag("RenderType", "Transparent");
            g.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            g.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            g.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            g.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            g.SetFloat("_ZWrite", 0f);
            g.SetFloat("_AlphaClip", 0f);
            g.DisableKeyword("_ALPHATEST_ON");
            g.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            g.SetShaderPassEnabled("ShadowCaster", false);
            g.renderQueue = (int)RenderQueue.Transparent;
            g.enableInstancing = false;
            return g;
        }
    }
}
