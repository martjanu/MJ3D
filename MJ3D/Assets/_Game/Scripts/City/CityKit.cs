using System.Collections.Generic;
using Ashvale.Core;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Vellmark's building kit, assembled from primitives and combined into one mesh per building (a few hundred
    /// buildings must stay cheap). Three tiers, as approved: red-brick gothic town houses with pale stone trim,
    /// larger High Ward manors (turrets), and wooden shacks for the Rookery; grey stone for the walls, gates, towers
    /// and public buildings. Sizes are scaled to the chunky KayKit people (floors 2.6 m, doors 2.2 m).
    /// </summary>
    public class CityKit
    {
        public Material leaves; public Material brick, brick2, brickDark, stone, stoneDark, trim, slate, slate2, glass, glassDark, door, iron, planks, planksDark, tar, canvas, lamp, water, grass, wood, copper, banner, bannerRed, flame;
        public System.Random rng = new System.Random(5);
        /// <summary>Where combined meshes go (an asset in the editor, nothing at runtime).</summary>
        public System.Action<Mesh> keepMesh;

        struct Part { public Mesh mesh; public Matrix4x4 m; public Material mat; }
        readonly List<Part> parts = new List<Part>();
        readonly List<(Vector3 c, Vector3 s)> colliders = new List<(Vector3, Vector3)>();
        public readonly List<(Vector3 at, float yaw)> doors = new List<(Vector3, float)>();   // last building's doors (local)
        public readonly List<Vector3> lampSpots = new List<Vector3>();

        static Mesh cube, cylinder, sphere, cone, prism, tri;
        static Mesh Cube => cube ??= Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        static Mesh Cylinder => cylinder ??= Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
        static Mesh Sphere => sphere ??= Resources.GetBuiltinResource<Mesh>("Sphere.fbx");

        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        bool Chance(float p) => rng.NextDouble() < p;

        // ---------------- primitive parts (building-local space: x right, z toward the street = -z is the front) ----------------

        /// <summary>Textures tile every this many metres on every part (UVs are planar by face normal, scaled by the part's size).</summary>
        public float tileMetres = 2f;
        readonly Dictionary<(Mesh, int, int, int), Mesh> scaled = new Dictionary<(Mesh, int, int, int), Mesh>();
        Mesh Scaled(Mesh src, Vector3 size)
        {
            var key = (src, Mathf.RoundToInt(size.x * 4f), Mathf.RoundToInt(size.y * 4f), Mathf.RoundToInt(size.z * 4f));
            if (scaled.TryGetValue(key, out var m)) return m;
            m = Object.Instantiate(src); m.name = src.name + "_uv";
            var v = m.vertices; var n = m.normals; var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                var p = Vector3.Scale(v[i], size) / tileMetres; var nn = n[i];
                float ax = Mathf.Abs(nn.x), ay = Mathf.Abs(nn.y), az = Mathf.Abs(nn.z);
                uv[i] = ax >= ay && ax >= az ? new Vector2(p.z, p.y) : ay >= az ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
            }
            m.uv = uv; scaled[key] = m;
            return m;
        }
        void Add(Mesh src, Vector3 at, Vector3 euler, Vector3 size, Material m) => parts.Add(new Part { mesh = Scaled(src, size), m = Matrix4x4.TRS(at, Quaternion.Euler(euler), size), mat = m });
        void Box(Vector3 at, Vector3 size, Material m, Vector3? euler = null) => Add(Cube, at, euler ?? Vector3.zero, size, m);
        void Cyl(Vector3 at, float r, float h, Material m, Vector3? euler = null) => Add(Cylinder, at, euler ?? Vector3.zero, new Vector3(r * 2f, h * 0.5f, r * 2f), m);
        void Ball(Vector3 at, Vector3 size, Material m) => Add(Sphere, at, Vector3.zero, size, m);
        void Cone(Vector3 at, float r, float h, Material m, Vector3? euler = null) => Add(ConeMesh(), at, euler ?? Vector3.zero, new Vector3(r, h, r), m);
        /// <summary>Gable roof: ridge along x, width w (x), depth d (z), height h; base at 'at'.</summary>
        void Prism(Vector3 at, float w, float d, float h, Material m, float yaw = 0f, float overhang = 0.25f) => Add(PrismMesh(), at, new Vector3(0f, yaw, 0f), new Vector3(w + overhang * 2f, h, d + overhang * 2f), m);
        /// <summary>Gable triangle in the xy plane (a wall under a roof), width w, height h, thickness t along z.</summary>
        void Gable(Vector3 at, float w, float h, float t, Material m, float yaw = 0f) => Add(TriMesh(), at, new Vector3(0f, yaw, 0f), new Vector3(w, h, t), m);

        static Mesh ConeMesh()
        {
            if (cone != null) return cone;
            const int n = 10; var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; v.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f)); }
            int apex = v.Count; v.Add(new Vector3(0f, 1f, 0f)); int centre = v.Count; v.Add(Vector3.zero);
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; t.Add(i); t.Add(apex); t.Add(j); t.Add(j); t.Add(centre); t.Add(i); }
            cone = new Mesh { name = "Cone" }; cone.SetVertices(v); cone.SetTriangles(t, 0); cone.RecalculateNormals(); cone.RecalculateBounds();
            return cone;
        }
        static Mesh PrismMesh()
        {
            if (prism != null) return prism;
            // unit: x ±0.5 (ridge), z ±0.5, y 0..1 ridge at z 0
            var v = new[] { new Vector3(-.5f,0,-.5f), new Vector3(.5f,0,-.5f), new Vector3(.5f,0,.5f), new Vector3(-.5f,0,.5f), new Vector3(-.5f,1,0), new Vector3(.5f,1,0) };
            var t = new List<int>();
            void Q(int a, int b, int c, int d) { t.AddRange(new[] { a, b, c, a, c, d }); }
            void T(int a, int b, int c) { t.AddRange(new[] { a, b, c }); }
            Q(0, 4, 5, 1); Q(2, 5, 4, 3); T(0, 3, 4); T(1, 5, 2); Q(0, 1, 2, 3);
            prism = new Mesh { name = "Prism" }; prism.SetVertices(v); prism.SetTriangles(t, 0); prism.RecalculateNormals(); prism.RecalculateBounds();
            return prism;
        }
        static Mesh TriMesh()
        {
            if (tri != null) return tri;
            var v = new[] { new Vector3(-.5f,0,-.5f), new Vector3(.5f,0,-.5f), new Vector3(0,1,-.5f), new Vector3(-.5f,0,.5f), new Vector3(.5f,0,.5f), new Vector3(0,1,.5f) };
            var t = new List<int> { 0, 2, 1, 3, 4, 5, 0, 1, 4, 0, 4, 3, 0, 3, 5, 0, 5, 2, 1, 2, 5, 1, 5, 4 };
            tri = new Mesh { name = "Tri" }; tri.SetVertices(v); tri.SetTriangles(t, 0); tri.RecalculateNormals(); tri.RecalculateBounds();
            return tri;
        }

        /// <summary>Combine the parts gathered so far into one object with one mesh (submesh per material) and box colliders.</summary>
        public GameObject Finish(string name, Transform parent, Vector3 pos, float yaw, int layer, bool walls = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            go.layer = layer;
            // group by material
            var byMat = new Dictionary<Material, List<CombineInstance>>(); var order = new List<Material>();
            foreach (var p in parts)
            {
                if (!byMat.TryGetValue(p.mat, out var l)) { l = new List<CombineInstance>(); byMat[p.mat] = l; order.Add(p.mat); }
                l.Add(new CombineInstance { mesh = p.mesh, transform = p.m });
            }
            var subs = new List<CombineInstance>(); var mats = new List<Material>();
            foreach (var m in order)
            {
                var sm = new Mesh(); sm.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; sm.CombineMeshes(byMat[m].ToArray(), true, true);
                subs.Add(new CombineInstance { mesh = sm, transform = Matrix4x4.identity }); mats.Add(m);
            }
            var mesh = new Mesh { name = name }; mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.CombineMeshes(subs.ToArray(), false, false); mesh.RecalculateBounds();
            foreach (var s in subs) if (Application.isPlaying) Object.Destroy(s.mesh); else Object.DestroyImmediate(s.mesh);
            keepMesh?.Invoke(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = mats.ToArray(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            foreach (var (c, s) in colliders) { var bc = go.AddComponent<BoxCollider>(); bc.center = c; bc.size = s; }
            if (walls) go.isStatic = true;
            parts.Clear(); colliders.Clear();
            return go;
        }

        // ---------------- windows, doors ----------------

        void GothicWindow(Vector3 at, float w, float h, Material gl, float yaw = 0f, bool tracery = true)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 fwd = rot * Vector3.back;   // the window faces -z (the street) in its own frame
            Box(at, new Vector3(w + 0.16f, h + 0.1f, 0.14f), trim, new Vector3(0, yaw, 0));
            Box(at + fwd * 0.02f, new Vector3(w, h, 0.14f), gl, new Vector3(0, yaw, 0));
            Box(at + Vector3.up * (h / 2f), new Vector3(w * 0.78f, w * 0.78f, 0.14f), trim, new Vector3(0, yaw, 45f));
            Box(at + Vector3.up * (h / 2f - 0.02f) + fwd * 0.03f, new Vector3(w * 0.64f, w * 0.64f, 0.14f), gl, new Vector3(0, yaw, 45f));
            if (tracery)
            {
                Box(at + fwd * 0.06f, new Vector3(0.06f, h, 0.1f), trim, new Vector3(0, yaw, 0));
                Box(at + fwd * 0.06f + Vector3.up * (h * 0.15f), new Vector3(w, 0.05f, 0.1f), trim, new Vector3(0, yaw, 0));
            }
        }

        void PointedDoor(Vector3 at, float w, float h, Material surround)
        {
            Box(at + Vector3.up * (h / 2f), new Vector3(w + 0.6f, h + 0.5f, 0.14f), surround);
            Box(at + Vector3.up * h, new Vector3(w * 0.8f, w * 0.8f, 0.14f), surround, new Vector3(0, 0, 45f));
            Box(at + Vector3.up * (h / 2f) + Vector3.back * 0.04f, new Vector3(w, h, 0.1f), door);
            Box(at + Vector3.up * h + Vector3.back * 0.04f, new Vector3(w * 0.66f, w * 0.66f, 0.1f), door, new Vector3(0, 0, 45f));
            Box(at + Vector3.back * 0.35f + Vector3.up * 0.1f, new Vector3(w + 0.7f, 0.2f, 0.7f), stoneDark);
            doors.Add((at + Vector3.back * 0.9f, 0f));
        }

        // ---------------- the tiers ----------------

        /// <summary>A red-brick gothic town house. Front faces -z. Floors 2.6 m, steep gable toward the street.</summary>
        public GameObject BrickHouse(Transform parent, Vector3 pos, float yaw, float w, float d, int floors, string name = "House")
        {
            doors.Clear();
            const float fh = 2.6f; float H = floors * fh;
            var body = Chance(0.5f) ? brick : (Chance(0.5f) ? brick2 : brickDark); var roof = Chance(0.5f) ? slate : slate2;
            Box(new Vector3(0, H / 2f, 0), new Vector3(w, H, d), body);
            Box(new Vector3(0, 0.3f, 0), new Vector3(w + 0.16f, 0.6f, d + 0.16f), stoneDark);
            for (int f = 1; f < floors; f++) Box(new Vector3(0, f * fh, 0), new Vector3(w + 0.12f, 0.14f, d + 0.12f), trim);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) Box(new Vector3(sx * (w / 2f - 0.1f), H / 2f, sz * (d / 2f - 0.1f)), new Vector3(0.3f, H, 0.3f), stone);
            PointedDoor(new Vector3(0, 0, -d / 2f - 0.06f), 1.0f, 2.2f, trim);
            int nw = Mathf.Max(1, Mathf.RoundToInt(w / 1.9f));
            for (int f = 0; f < floors; f++)
                for (int i = 0; i < nw; i++)
                {
                    float lx = (i - (nw - 1) / 2f) * (w / nw);
                    if (f == 0 && Mathf.Abs(lx) < 1.0f) continue;
                    GothicWindow(new Vector3(lx, f * fh + fh * 0.55f, -d / 2f - 0.08f), 0.7f, f > 0 ? 1.4f : 1.1f, Chance(0.7f) ? glass : glassDark);
                }
            for (int f = 0; f < floors; f++) { GothicWindow(new Vector3(w / 2f + 0.08f, f * fh + fh * 0.55f, 0.1f * d), 0.6f, 1.2f, glassDark, -90f, false); GothicWindow(new Vector3(-w / 2f - 0.08f, f * fh + fh * 0.55f, -0.1f * d), 0.6f, 1.2f, glassDark, 90f, false); }
            // stepped buttresses at the front corners
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Box(new Vector3(sx * (w / 2f - 0.2f), 1.4f, -d / 2f - 0.3f), new Vector3(0.5f, 2.8f, 0.6f), stone);
                Box(new Vector3(sx * (w / 2f - 0.2f), 3.5f, -d / 2f - 0.2f), new Vector3(0.5f, 1.4f, 0.4f), stone);
                Box(new Vector3(sx * (w / 2f - 0.2f), 4.35f, -d / 2f - 0.25f), new Vector3(0.56f, 0.3f, 0.5f), trim, new Vector3(0, 0, 45f));
            }
            // roof: ridge along z (gable to the street)
            float rh = w * 1.05f;
            Prism(new Vector3(0, H, 0), d, w, rh, roof, 90f);
            Gable(new Vector3(0, H, -d / 2f + 0.1f), w, rh, 0.2f, body);
            Gable(new Vector3(0, H, d / 2f - 0.1f), w, rh, 0.2f, body);
            GothicWindow(new Vector3(0, H + rh * 0.3f, -d / 2f - 0.02f), 0.55f, 0.9f, glassDark, 0f, false);
            Cone(new Vector3(0, H + rh + 0.05f, -d / 2f), 0.2f, 0.7f, iron);
            if (Chance(0.6f)) { Box(new Vector3(w * 0.18f, H + rh * 0.3f, 0), new Vector3(0.9f, 1.1f, 1.0f), body); Prism(new Vector3(w * 0.18f, H + rh * 0.3f + 0.55f, 0), 1.0f, 0.9f, 0.8f, roof, 0f, 0.08f); }
            Box(new Vector3(-w * 0.3f, H + rh * 0.55f, d * 0.25f), new Vector3(0.6f, rh * 1.0f, 0.6f), brickDark);
            Box(new Vector3(-w * 0.3f, H + rh * 1.05f, d * 0.25f), new Vector3(0.75f, 0.14f, 0.75f), trim);
            colliders.Add((new Vector3(0, H / 2f, 0), new Vector3(w + 0.3f, H, d + 0.3f)));
            colliders.Add((new Vector3(0, H + rh * 0.5f, 0), new Vector3(w * 0.6f, rh, d)));
            return Finish(name, parent, pos, yaw, Layers.Wall);
        }

        /// <summary>A red-brick town house with a flat tarred roof you can walk on (Chapter V's roof route): a stone
        /// parapet round it, a roof hatch and a chimney stack. Front faces -z. The roof's top is at <see cref="FlatRoofTop"/>
        /// above the ground (the parapet's colliders keep walkers on it).</summary>
        public GameObject FlatHouse(Transform parent, Vector3 pos, float yaw, float w, float d, int floors, string name = "House")
        {
            doors.Clear();
            const float fh = 2.6f; float H = floors * fh, top = H + 0.21f;
            var body = Chance(0.5f) ? brick : (Chance(0.5f) ? brick2 : brickDark);
            Box(new Vector3(0, H / 2f, 0), new Vector3(w, H, d), body);
            Box(new Vector3(0, 0.3f, 0), new Vector3(w + 0.16f, 0.6f, d + 0.16f), stoneDark);
            for (int f = 1; f < floors; f++) Box(new Vector3(0, f * fh, 0), new Vector3(w + 0.12f, 0.14f, d + 0.12f), trim);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) Box(new Vector3(sx * (w / 2f - 0.1f), H / 2f, sz * (d / 2f - 0.1f)), new Vector3(0.3f, H, 0.3f), stone);
            PointedDoor(new Vector3(0, 0, -d / 2f - 0.06f), 1.0f, 2.2f, trim);
            int nw = Mathf.Max(1, Mathf.RoundToInt(w / 1.9f));
            for (int f = 0; f < floors; f++)
                for (int i = 0; i < nw; i++)
                {
                    float lx = (i - (nw - 1) / 2f) * (w / nw);
                    if (f == 0 && Mathf.Abs(lx) < 1.0f) continue;
                    GothicWindow(new Vector3(lx, f * fh + fh * 0.55f, -d / 2f - 0.08f), 0.7f, f > 0 ? 1.4f : 1.1f, Chance(0.7f) ? glass : glassDark);
                }
            for (int f = 0; f < floors; f++) { GothicWindow(new Vector3(w / 2f + 0.08f, f * fh + fh * 0.55f, 0.1f * d), 0.6f, 1.2f, glassDark, -90f, false); GothicWindow(new Vector3(-w / 2f - 0.08f, f * fh + fh * 0.55f, -0.1f * d), 0.6f, 1.2f, glassDark, 90f, false); }
            // the roof: a tarred deck on a stone cornice, a parapet with coping, a hatch and a chimney
            Box(new Vector3(0, H + 0.105f, 0), new Vector3(w, 0.21f, d), tar);   // its top just above the cornice
            Box(new Vector3(0, H + 0.02f, 0), new Vector3(w + 0.3f, 0.32f, d + 0.3f), trim);   // the cornice, up over the deck's edge
            const float ph = 0.55f, pt = 0.3f;
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Box(new Vector3(0, top + ph / 2f, sz * (d / 2f - pt / 2f)), new Vector3(w, ph, pt), stone);
                Box(new Vector3(0, top + ph + 0.05f, sz * (d / 2f - pt / 2f)), new Vector3(w + 0.1f, 0.1f, pt + 0.1f), trim);
                colliders.Add((new Vector3(0, top + ph / 2f, sz * (d / 2f - pt / 2f)), new Vector3(w, ph, pt)));
            }
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Box(new Vector3(sx * (w / 2f - pt / 2f), top + ph / 2f, 0), new Vector3(pt, ph, d - 2f * pt), stone);
                Box(new Vector3(sx * (w / 2f - pt / 2f), top + ph + 0.05f, 0), new Vector3(pt + 0.1f, 0.1f, d), trim);
                colliders.Add((new Vector3(sx * (w / 2f - pt / 2f), top + ph / 2f, 0), new Vector3(pt, ph, d - 2f * pt)));
            }
            Box(new Vector3(w * 0.22f, top + 0.12f, d * 0.22f), new Vector3(0.9f, 0.24f, 0.9f), planksDark);   // the hatch down into the house
            Box(new Vector3(w * 0.22f, top + 0.26f, d * 0.22f), new Vector3(0.8f, 0.05f, 0.8f), planks);
            Box(new Vector3(-w / 2f + 0.55f, top + 0.8f, d / 2f - 0.55f), new Vector3(0.7f, 1.6f, 0.7f), brickDark);
            Box(new Vector3(-w / 2f + 0.55f, top + 1.65f, d / 2f - 0.55f), new Vector3(0.85f, 0.14f, 0.85f), trim);
            colliders.Add((new Vector3(-w / 2f + 0.55f, top + 0.8f, d / 2f - 0.55f), new Vector3(0.75f, 1.6f, 0.75f)));
            colliders.Add((new Vector3(0, top / 2f, 0), new Vector3(w + 0.3f, top, d + 0.3f)));
            return Finish(name, parent, pos, yaw, Layers.Wall);
        }

        /// <summary>The walking height of <see cref="FlatHouse"/>'s roof.</summary>
        public static float FlatRoofTop(int floors) => floors * 2.6f + 0.21f;

        /// <summary>A High Ward manor: bigger, finer, with a corner turret and a walled front garden rail.</summary>
        public GameObject Manor(Transform parent, Vector3 pos, float yaw, float w, float d, int floors, bool turret, string name = "Manor")
        {
            doors.Clear();
            const float fh = 3.0f; float H = floors * fh;
            var body = Chance(0.5f) ? brick : brick2; var roof = Chance(0.5f) ? slate : slate2;
            Box(new Vector3(0, H / 2f, 0), new Vector3(w, H, d), body);
            Box(new Vector3(0, 0.4f, 0), new Vector3(w + 0.2f, 0.8f, d + 0.2f), stoneDark);
            for (int f = 1; f < floors; f++) Box(new Vector3(0, f * fh, 0), new Vector3(w + 0.14f, 0.18f, d + 0.14f), trim);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) Box(new Vector3(sx * (w / 2f - 0.12f), H / 2f, sz * (d / 2f - 0.12f)), new Vector3(0.34f, H, 0.34f), stone);
            PointedDoor(new Vector3(0, 0, -d / 2f - 0.06f), 1.2f, 2.5f, trim);
            int nw = Mathf.Max(2, Mathf.RoundToInt(w / 2.2f));
            for (int f = 0; f < floors; f++)
                for (int i = 0; i < nw; i++)
                {
                    float lx = (i - (nw - 1) / 2f) * (w / nw);
                    if (f == 0 && Mathf.Abs(lx) < 1.2f) continue;
                    GothicWindow(new Vector3(lx, f * fh + fh * 0.55f, -d / 2f - 0.1f), 0.8f, f > 0 ? 1.7f : 1.3f, Chance(0.7f) ? glass : glassDark);
                }
            for (int f = 0; f < floors; f++) { GothicWindow(new Vector3(w / 2f + 0.1f, f * fh + fh * 0.55f, 0.15f * d), 0.7f, 1.5f, glassDark, -90f, false); GothicWindow(new Vector3(-w / 2f - 0.1f, f * fh + fh * 0.55f, 0.15f * d), 0.7f, 1.5f, glassDark, 90f, false); }
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Box(new Vector3(sx * (w / 2f - 0.25f), 1.6f, -d / 2f - 0.35f), new Vector3(0.55f, 3.2f, 0.7f), stone);
                Box(new Vector3(sx * (w / 2f - 0.25f), 4.0f, -d / 2f - 0.22f), new Vector3(0.55f, 1.6f, 0.45f), stone);
                Box(new Vector3(sx * (w / 2f - 0.25f), 4.95f, -d / 2f - 0.28f), new Vector3(0.6f, 0.35f, 0.55f), trim, new Vector3(0, 0, 45f));
            }
            float rh = w * 1.1f;
            Prism(new Vector3(0, H, 0), d, w, rh, roof, 90f);
            Gable(new Vector3(0, H, -d / 2f + 0.12f), w, rh, 0.24f, body); Gable(new Vector3(0, H, d / 2f - 0.12f), w, rh, 0.24f, body);
            float L = Mathf.Sqrt(w * w / 4f + rh * rh), ang = Mathf.Atan2(rh, w / 2f) * Mathf.Rad2Deg;
            for (int sx = -1; sx <= 1; sx += 2) Box(new Vector3(sx * w / 4f, H + rh / 2f, -d / 2f - 0.08f), new Vector3(L, 0.22f, 0.3f), trim, new Vector3(0, 0, sx * ang));
            GothicWindow(new Vector3(0, H + rh * 0.32f, -d / 2f - 0.02f), 0.6f, 1.1f, glassDark, 0f, false);
            Cone(new Vector3(0, H + rh + 0.05f, -d / 2f), 0.24f, 0.8f, iron);
            Box(new Vector3(-w * 0.3f, H + rh * 0.55f, d * 0.3f), new Vector3(0.7f, rh, 0.7f), brickDark); Box(new Vector3(-w * 0.3f, H + rh * 1.05f, d * 0.3f), new Vector3(0.85f, 0.16f, 0.85f), trim);
            if (turret)
            {
                float tx = w / 2f + 0.2f, tz = -d / 2f + 0.2f, th = H + 2.0f;
                Cyl(new Vector3(tx, th / 2f, tz), 1.1f, th, body); Cyl(new Vector3(tx, th - 0.1f, tz), 1.2f, 0.2f, trim);
                Cone(new Vector3(tx, th, tz), 2.5f, 3.8f, roof); Cone(new Vector3(tx, th + 3.8f, tz), 0.16f, 0.6f, iron);
                for (int f = 1; f < floors; f++) GothicWindow(new Vector3(tx, f * fh + fh * 0.5f, tz - 1.12f), 0.45f, 1.2f, glassDark, 0f, false);
                colliders.Add((new Vector3(tx, th / 2f, tz), new Vector3(2.2f, th, 2.2f)));
            }
            colliders.Add((new Vector3(0, H / 2f, 0), new Vector3(w + 0.3f, H, d + 0.3f)));
            colliders.Add((new Vector3(0, H + rh * 0.5f, 0), new Vector3(w * 0.6f, rh, d)));
            return Finish(name, parent, pos, yaw, Layers.Wall);
        }

        /// <summary>A Rookery shack: planks, a tilted tarred roof, patches, a prop beam, a barrel.</summary>
        public GameObject Shack(Transform parent, Vector3 pos, float yaw, float w, float d, string name = "Shack")
        {
            doors.Clear();
            float h = R(2.3f, 2.8f); var pm = Chance(0.5f) ? planks : planksDark;
            Box(new Vector3(0, h / 2f, 0), new Vector3(w, h, d), pm);
            for (int k = 0; k < (int)(h / 0.35f); k++) Box(new Vector3(0, 0.2f + k * 0.35f, -d / 2f - 0.02f), new Vector3(w + 0.02f, 0.04f, 0.04f), planksDark);
            Box(new Vector3(0, h + 0.25f, 0), new Vector3(w + 0.6f, 0.12f, d + 0.6f), tar, new Vector3(R(4f, 12f), 0, R(-3f, 3f)));
            Box(new Vector3(w * 0.25f, h * 0.5f, -d / 2f - 0.04f), new Vector3(0.6f, 0.5f, 0.05f), canvas);
            Cyl(new Vector3(-w / 2f - 0.5f, 1.1f, -d / 2f - 0.3f), 0.06f, 2.4f, planksDark, new Vector3(0, 0, 20f));
            Box(new Vector3(-w * 0.2f, 0.9f, -d / 2f - 0.04f), new Vector3(0.7f, 1.8f, 0.05f), planksDark);
            doors.Add((new Vector3(-w * 0.2f, 0, -d / 2f - 0.8f), 0f));
            Box(new Vector3(w * 0.25f, 1.5f, -d / 2f - 0.04f), new Vector3(0.45f, 0.4f, 0.05f), glass);
            Cyl(new Vector3(w / 2f + 0.5f, 0.4f, -d / 2f - 0.3f), 0.3f, 0.8f, planksDark);
            colliders.Add((new Vector3(0, h / 2f, 0), new Vector3(w + 0.2f, h + 0.4f, d + 0.2f)));
            return Finish(name, parent, pos, yaw, Layers.Wall);
        }

        /// <summary>A plain stone public building (hall, warehouse, barracks): tall pointed windows, buttresses, slate roof. Optional central tower.</summary>
        public GameObject StoneHall(Transform parent, Vector3 pos, float yaw, float w, float d, float h, bool tower, string name = "Hall", bool bigDoor = true)
        {
            doors.Clear();
            Box(new Vector3(0, h / 2f, 0), new Vector3(w, h, d), stone);
            Box(new Vector3(0, 0.4f, 0), new Vector3(w + 0.3f, 0.8f, d + 0.3f), stoneDark);
            Box(new Vector3(0, h - 0.1f, 0), new Vector3(w + 0.3f, 0.3f, d + 0.3f), trim);
            int nb = Mathf.Max(2, Mathf.RoundToInt(w / 5f));
            for (int i = 0; i <= nb; i++)
            {
                float lx = -w / 2f + i * (w / nb);
                Box(new Vector3(lx, h * 0.35f, -d / 2f - 0.4f), new Vector3(0.8f, h * 0.7f, 0.8f), stone); Box(new Vector3(lx, h * 0.8f, -d / 2f - 0.25f), new Vector3(0.8f, h * 0.2f, 0.5f), stone);
                Box(new Vector3(lx, h * 0.35f, d / 2f + 0.4f), new Vector3(0.8f, h * 0.7f, 0.8f), stone);
                if (i < nb) GothicWindow(new Vector3(lx + w / nb / 2f, h * 0.55f, -d / 2f - 0.1f), 1.1f, h * 0.5f, glassDark);
            }
            if (bigDoor) PointedDoor(new Vector3(0, 0, -d / 2f - 0.06f), 2.0f, 3.6f, trim);
            float rh = Mathf.Min(d * 0.6f, 6f);
            Prism(new Vector3(0, h, 0), w, d, rh, slate, 0f, 0.4f);
            Gable(new Vector3(-w / 2f + 0.15f, h, 0), d, rh, 0.3f, stone, 90f); Gable(new Vector3(w / 2f - 0.15f, h, 0), d, rh, 0.3f, stone, 90f);
            if (tower)
            {
                float tw = Mathf.Min(w, d) * 0.4f, th = h * 2.2f;
                Box(new Vector3(0, th / 2f, d * 0.1f), new Vector3(tw, th, tw), stone);
                for (int k = 0; k < 8; k++) { float a = k * 45f; Box(new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * tw * 0.5f, th + 0.4f, d * 0.1f + Mathf.Sin(a * Mathf.Deg2Rad) * tw * 0.5f), new Vector3(0.6f, 0.8f, 0.6f), stoneDark); }
                Cone(new Vector3(0, th + 0.8f, d * 0.1f), tw * 1.05f, tw * 1.6f, slate);
                GothicWindow(new Vector3(0, th * 0.8f, d * 0.1f - tw / 2f - 0.06f), 0.9f, 2.4f, glassDark);
                colliders.Add((new Vector3(0, th / 2f, d * 0.1f), new Vector3(tw, th, tw)));
            }
            colliders.Add((new Vector3(0, h / 2f, 0), new Vector3(w + 1.0f, h, d + 1.0f)));
            colliders.Add((new Vector3(0, h + rh * 0.5f, 0), new Vector3(w, rh, d * 0.6f)));
            return Finish(name, parent, pos, yaw, Layers.Wall);
        }

        /// <summary>The cathedral: a long nave with a tall bell tower at the street end, buttresses and tall windows, a rose window.</summary>
        public GameObject Cathedral(Transform parent, Vector3 pos, float yaw, float w, float d)
        {
            doors.Clear();
            float h = 12f;
            Box(new Vector3(0, h / 2f, 0), new Vector3(w, h, d), stone);
            Box(new Vector3(0, 0.5f, 0), new Vector3(w + 0.4f, 1f, d + 0.4f), stoneDark);
            int nb = Mathf.Max(3, Mathf.RoundToInt(w / 4.5f));
            for (int i = 0; i <= nb; i++)
            {
                float lx = -w / 2f + i * (w / nb);
                for (int sz = -1; sz <= 1; sz += 2) { Box(new Vector3(lx, h * 0.4f, sz * (d / 2f + 0.5f)), new Vector3(0.9f, h * 0.8f, 1.0f), stone); Box(new Vector3(lx, h * 0.9f, sz * (d / 2f + 0.3f)), new Vector3(0.9f, h * 0.2f, 0.6f), stone); }
                if (i < nb) { GothicWindow(new Vector3(lx + w / nb / 2f, h * 0.55f, -d / 2f - 0.1f), 1.4f, h * 0.6f, glassDark); GothicWindow(new Vector3(lx + w / nb / 2f, h * 0.55f, d / 2f + 0.1f), 1.4f, h * 0.6f, glassDark, 180f); }
            }
            float rh = d * 0.55f;
            Prism(new Vector3(0, h, 0), w, d, rh, slate, 0f, 0.4f);
            Gable(new Vector3(w / 2f - 0.15f, h, 0), d, rh, 0.3f, stone, 90f);
            // the bell tower on the west end (−x), with the main door at its foot facing the street (−z)
            float tw = 9f, th = 30f, tx = -w / 2f - tw / 2f + 1f;
            Box(new Vector3(tx, th / 2f, 0), new Vector3(tw, th, tw), stone);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) Box(new Vector3(tx + sx * (tw / 2f), th * 0.5f, sz * (tw / 2f)), new Vector3(1.2f, th, 1.2f), stoneDark);
            for (int k = 0; k < 4; k++) { float a = k * 90f; var dir = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), 0, -Mathf.Cos(a * Mathf.Deg2Rad)); GothicWindow(new Vector3(tx, th * 0.78f, 0) + dir * (tw / 2f + 0.1f), 1.6f, 5f, glassDark, a); GothicWindow(new Vector3(tx, th * 0.5f, 0) + dir * (tw / 2f + 0.1f), 1.0f, 3f, glassDark, a); }
            Box(new Vector3(tx, th + 0.3f, 0), new Vector3(tw + 0.6f, 0.6f, tw + 0.6f), trim);
            Cone(new Vector3(tx, th + 0.6f, 0), tw * 1.05f, 16f, slate);
            Cone(new Vector3(tx, th + 16.6f, 0), 0.3f, 1.4f, iron);
            PointedDoor(new Vector3(tx, 0, -tw / 2f - 0.06f), 2.2f, 4.2f, trim);
            // rose window over the door
            Cyl(new Vector3(tx, 8.5f, -tw / 2f - 0.1f), 1.8f, 0.2f, trim, new Vector3(90f, 0, 0)); Cyl(new Vector3(tx, 8.5f, -tw / 2f - 0.14f), 1.5f, 0.2f, glassDark, new Vector3(90f, 0, 0));
            for (int k = 0; k < 6; k++) Box(new Vector3(tx, 8.5f, -tw / 2f - 0.2f), new Vector3(3f, 0.12f, 0.1f), trim, new Vector3(0, 0, k * 30f));
            // memorial wall by the cathedral (east end)
            Box(new Vector3(w / 2f + 2.5f, 1.2f, -d / 2f - 1.5f), new Vector3(4f, 2.4f, 0.4f), stoneDark);
            colliders.Add((new Vector3(0, h / 2f, 0), new Vector3(w + 1.4f, h, d + 1.4f)));
            colliders.Add((new Vector3(tx, th / 2f, 0), new Vector3(tw + 1f, th, tw + 1f)));
            colliders.Add((new Vector3(w / 2f + 2.5f, 1.2f, -d / 2f - 1.5f), new Vector3(4f, 2.4f, 0.4f)));
            return Finish("Cathedral", parent, pos, yaw, Layers.Wall);
        }

        /// <summary>The Adventurers' Guild: a great hall with two corner towers, an arched gate into its courtyard, banners, a trophy skull over the gate.</summary>
        public GameObject Guild(Transform parent, Vector3 pos, float yaw, float w, float d)
        {
            doors.Clear();
            float h = 10f;
            Box(new Vector3(0, h / 2f, d * 0.2f), new Vector3(w, h, d * 0.6f), stone);              // the hall at the back
            Box(new Vector3(0, 0.5f, d * 0.2f), new Vector3(w + 0.4f, 1f, d * 0.6f + 0.4f), stoneDark);
            Prism(new Vector3(0, h, d * 0.2f), w, d * 0.6f, 5f, slate, 0f, 0.4f);
            Gable(new Vector3(-w / 2f + 0.15f, h, d * 0.2f), d * 0.6f, 5f, 0.3f, stone, 90f); Gable(new Vector3(w / 2f - 0.15f, h, d * 0.2f), d * 0.6f, 5f, 0.3f, stone, 90f);
            int nw = Mathf.Max(3, Mathf.RoundToInt(w / 4f));
            for (int i = 0; i < nw; i++) GothicWindow(new Vector3((i - (nw - 1) / 2f) * (w / nw), h * 0.6f, -d * 0.1f - 0.1f), 1.3f, 4.5f, glass);
            // courtyard walls at the front with the gate in the middle
            float cw = 4.5f;
            Box(new Vector3(-w / 4f - 2f, cw / 2f, -d / 2f + 0.5f), new Vector3(w / 2f - 4f, cw, 1f), stone); Box(new Vector3(w / 4f + 2f, cw / 2f, -d / 2f + 0.5f), new Vector3(w / 2f - 4f, cw, 1f), stone);
            Box(new Vector3(0, cw + 1.5f, -d / 2f + 0.5f), new Vector3(8f, 3f, 1.2f), stone);    // the gate arch block
            Box(new Vector3(0, cw + 3.2f, -d / 2f + 0.5f), new Vector3(2.4f, 2.4f, 1.3f), stoneDark, new Vector3(0, 0, 45f));
            Ball(new Vector3(0, cw + 1.6f, -d / 2f - 0.3f), new Vector3(1.6f, 1.2f, 1.4f), trim);          // the dragon skull trophy
            Cone(new Vector3(-0.5f, cw + 1.9f, -d / 2f - 0.9f), 0.35f, 0.9f, trim, new Vector3(90f, 0, 0)); Cone(new Vector3(0.5f, cw + 1.9f, -d / 2f - 0.9f), 0.35f, 0.9f, trim, new Vector3(90f, 0, 0));
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Box(new Vector3(sx * (w / 2f - 1.5f), cw / 2f, -d / 2f + 0.5f), new Vector3(3f, cw, 1f), stone);   // the ends
                Cyl(new Vector3(sx * (w / 2f - 1.5f), 7f, -d / 2f + 1f), 2.0f, 14f, stone); Cone(new Vector3(sx * (w / 2f - 1.5f), 14f, -d / 2f + 1f), 4.4f, 5f, slate);
                Cyl(new Vector3(sx * (w / 2f - 1.5f), 13.8f, -d / 2f + 1f), 2.2f, 0.4f, trim);
                Box(new Vector3(sx * (w / 2f - 1.5f), 10f, -d / 2f - 1.1f), new Vector3(1.6f, 5f, 0.1f), sx < 0 ? banner : bannerRed);
                colliders.Add((new Vector3(sx * (w / 2f - 1.5f), 7f, -d / 2f + 1f), new Vector3(4f, 14f, 4f)));
                colliders.Add((new Vector3(sx * (w / 4f + 1f), cw / 2f, -d / 2f + 0.5f), new Vector3(w / 2f - 6f, cw, 1f)));
            }
            doors.Add((new Vector3(0, 0, -d / 2f - 1f), 0f));
            PointedDoor(new Vector3(0, 0, -d * 0.1f - 0.06f), 2.0f, 3.6f, trim);
            colliders.Add((new Vector3(0, h / 2f, d * 0.2f), new Vector3(w + 1f, h, d * 0.6f + 1f)));
            colliders.Add((new Vector3(0, cw + 1.5f, -d / 2f + 0.5f), new Vector3(8f, 3f, 1.2f)));
            return Finish("Adventurers' Guild", parent, pos, yaw, Layers.Wall);
        }

        /// <summary>The arena: a ring of stone arches around a sand floor, with an opening to the street.</summary>
        /// <summary>The arena: a ring of walls with seating, its gate at local +z; <paramref name="yaw"/> turns the gate to face its street.</summary>
        public GameObject Arena(Transform parent, Vector3 pos, float radius, float yaw = 0f)
        {
            const int n = 18;
            var solid = new List<(Vector3 c, Vector3 s, float yaw)>();   // turned with each wall piece (an axis-aligned box per piece left gaps you walked through)
            for (int i = 0; i < n; i++)
            {
                if (i == 0 || i == n - 1) continue;   // the gap (+z, toward the Guild): the gate
                float a = (i + 0.5f) / n * 360f + 90f;
                var p = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * radius, 0, Mathf.Sin(a * Mathf.Deg2Rad) * radius);
                Box(p + Vector3.up * 2.5f, new Vector3(radius * 0.33f, 5f, 1.4f), stone, new Vector3(0, -a + 90f, 0));
                Box(p + Vector3.up * 5.4f, new Vector3(radius * 0.35f, 0.8f, 1.6f), trim, new Vector3(0, -a + 90f, 0));
                Box(p * 0.97f + Vector3.up * 1.6f, new Vector3(1.4f, 3.2f, 0.4f), stoneDark, new Vector3(0, -a + 90f, 0));
                solid.Add((p + Vector3.up * 2.5f, new Vector3(radius * 0.37f, 5f, 1.6f), -a + 90f));
                Box(p * 0.85f + Vector3.up * 0.6f, new Vector3(radius * 0.3f, 1.2f, 2.5f), stoneDark, new Vector3(0, -a + 90f, 0));   // seating tiers
            }
            // the gate in the gap (the user, 2026-11-01): two pillars, a lintel with the city's banner, the iron leaves
            // swung open inside — the one way in
            float gapHalf = Mathf.Sin(360f / n * Mathf.Deg2Rad) * radius;   // half the gap's width at the wall line
            float gz = radius * Mathf.Cos(360f / n * Mathf.Deg2Rad);   // the gap is at +z (the pieces skipped sit at 80–100°)
            for (int side = -1; side <= 1; side += 2)
            {
                var pc = new Vector3(side * (gapHalf + 0.2f), 0f, gz);
                Box(pc + Vector3.up * 3.2f, new Vector3(1.6f, 6.4f, 1.8f), stone);
                Box(pc + Vector3.up * 6.6f, new Vector3(1.9f, 0.5f, 2.1f), trim);
                solid.Add((pc + Vector3.up * 3.2f, new Vector3(1.6f, 6.4f, 1.8f), 0f));
                // a leaf of iron bars, hung open against the inside of the wall
                var hinge = pc + new Vector3(-side * 0.8f, 0f, -0.9f);   // on the inside face
                float leafW = gapHalf - 0.6f;
                var leafYaw = -side * 80f;   // swung in, toward the sand
                var rot = Quaternion.Euler(0f, leafYaw, 0f);
                for (int b = 0; b <= 5; b++)
                {
                    var bp = hinge + rot * new Vector3(-side * leafW * b / 5f, 0f, 0f);
                    Box(bp + Vector3.up * 1.8f, new Vector3(0.12f, 3.6f, 0.12f), iron);
                }
                Box(hinge + rot * new Vector3(-side * leafW * 0.5f, 0f, 0f) + Vector3.up * 3.5f, new Vector3(leafW, 0.14f, 0.14f), iron, new Vector3(0f, leafYaw, 0f));
                Box(hinge + rot * new Vector3(-side * leafW * 0.5f, 0f, 0f) + Vector3.up * 0.4f, new Vector3(leafW, 0.14f, 0.14f), iron, new Vector3(0f, leafYaw, 0f));
            }
            Box(new Vector3(0f, 6.9f, gz), new Vector3(gapHalf * 2f + 2f, 0.9f, 1.8f), stone);   // the lintel
            Box(new Vector3(0f, 5.6f, gz + 0.95f), new Vector3(1.6f, 2.2f, 0.06f), bannerRed);   // the city's banner over the way in
            Cyl(new Vector3(0, 0.05f, 0), radius * 0.82f, 0.1f, canvas);
            var go = Finish("Arena", parent, pos, yaw, Layers.Wall);
            foreach (var (c, sz, pieceYaw) in solid)
            {
                var w = new GameObject("Wall Piece"); w.layer = Layers.Wall;
                w.transform.SetParent(go.transform, false);
                w.transform.localPosition = c; w.transform.localRotation = Quaternion.Euler(0f, pieceYaw, 0f);
                w.AddComponent<BoxCollider>().size = sz;
            }
            return go;
        }

        // ---------------- fortifications ----------------

        public GameObject WallSegment(Transform parent, Vector3 a, Vector3 b, float h = 7f, float t = 2.2f)
        {
            float L = Vector3.Distance(a, b); float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
            Box(new Vector3(0, h / 2f, L / 2f), new Vector3(t, h, L), stone);
            Box(new Vector3(0, h + 0.1f, L / 2f), new Vector3(t * 1.15f, 0.2f, L), stoneDark);
            int n = Mathf.Max(1, (int)(L / 1.8f));
            for (int i = 0; i < n; i++) Box(new Vector3(-t * 0.5f + 0.15f, h + 0.55f, (i + 0.5f) * L / n), new Vector3(0.3f, 0.9f, 0.9f), stoneDark);
            colliders.Add((new Vector3(0, h / 2f, L / 2f), new Vector3(t, h + 0.4f, L)));
            return Finish("Wall", parent, a, yaw, Layers.Wall);
        }

        public GameObject Tower(Transform parent, Vector3 pos, float r, float h, bool spire = true)
        {
            Cyl(new Vector3(0, h / 2f, 0), r, h, stone); Cyl(new Vector3(0, h - 0.3f, 0), r * 1.12f, 0.6f, stoneDark);
            for (int i = 0; i < 12; i++) { float a = i * 30f; Box(new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * r * 1.08f, h + 0.35f, Mathf.Sin(a * Mathf.Deg2Rad) * r * 1.08f), new Vector3(0.6f, 0.7f, 0.6f), stoneDark, new Vector3(0, -a, 0)); }
            if (spire) { Cone(new Vector3(0, h + 0.6f, 0), r * 2.1f, r * 1.8f, slate); Cone(new Vector3(0, h + 0.6f + r * 1.8f, 0), 0.2f, 0.8f, iron); }
            GothicWindow(new Vector3(0, h * 0.6f, -r - 0.05f), 0.5f, 1.4f, glassDark, 0f, false);
            colliders.Add((new Vector3(0, h / 2f, 0), new Vector3(r * 2f, h, r * 2f)));
            return Finish("Tower", parent, pos, 0f, Layers.Wall);
        }

        /// <summary>A gatehouse: two towers, a vaulted passage through the wall (open), a portcullis raised in its slot.</summary>
        public GameObject Gate(Transform parent, Vector3 pos, float yaw, float w = 6f, float h = 9f)
        {
            float t = 4f;
            for (int sx = -1; sx <= 1; sx += 2) { Box(new Vector3(sx * (w / 2f + 1.2f), h / 2f, 0), new Vector3(2.4f, h, t), stone); colliders.Add((new Vector3(sx * (w / 2f + 1.2f), h / 2f, 0), new Vector3(2.4f, h, t))); }
            Box(new Vector3(0, h - 1.4f, 0), new Vector3(w + 4.8f, 2.8f, t), stone); colliders.Add((new Vector3(0, h - 1.4f, 0), new Vector3(w + 4.8f, 2.8f, t)));
            Box(new Vector3(0, h - 2.8f, 0), new Vector3(w * 0.7f, w * 0.7f, t + 0.1f), stoneDark, new Vector3(0, 0, 45f));
            Box(new Vector3(0, h + 0.2f, 0), new Vector3(w + 5.2f, 0.4f, t * 1.1f), stoneDark);
            for (int i = 0; i < 7; i++) Box(new Vector3(-w / 2f - 2.4f + i * (w + 4.8f) / 6f, h + 0.9f, -t / 2f + 0.3f), new Vector3(0.9f, 1.0f, 0.5f), stoneDark);
            for (int i = 0; i < 7; i++) Box(new Vector3(-w / 2f + 0.3f + i * (w - 0.6f) / 6f, h - 0.5f, -t / 2f + 0.6f), new Vector3(0.1f, 3f, 0.1f), iron);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                var tp = new Vector3(sx * (w / 2f + 3.6f), 0, 0);
                Cyl(tp + Vector3.up * (h + 3f) / 2f, 2.3f, h + 3f, stone); Cyl(tp + Vector3.up * (h + 2.7f), 2.5f, 0.6f, stoneDark); Cone(tp + Vector3.up * (h + 3.6f), 4.8f, 4.5f, slate);
                colliders.Add((tp + Vector3.up * (h + 3f) / 2f, new Vector3(4.6f, h + 3f, 4.6f)));
            }
            return Finish("Gate", parent, pos, yaw, Layers.Wall);
        }

        // ---------------- street furniture ----------------

        public GameObject Lamp(Transform parent, Vector3 pos, float yaw, out Light light, float h = 3.4f)
        {
            Cyl(new Vector3(0, h / 2f, 0), 0.06f, h, iron); Box(new Vector3(0, h - 0.1f, 0.25f), new Vector3(0.08f, 0.06f, 0.6f), iron);
            Box(new Vector3(0, h - 0.4f, 0.5f), new Vector3(0.26f, 0.4f, 0.26f), lamp); Cone(new Vector3(0, h - 0.2f, 0.5f), 0.46f, 0.24f, iron);
            Cyl(new Vector3(0, 0.15f, 0), 0.18f, 0.3f, stoneDark);
            var go = Finish("Lamp", parent, pos, yaw, Layers.Wall, false);
            var lg = new GameObject("Light"); lg.transform.SetParent(go.transform, false); lg.transform.localPosition = new Vector3(0, h - 0.5f, 0.5f);
            light = lg.AddComponent<Light>(); light.type = LightType.Point; light.color = new Color(1f, 0.78f, 0.45f); light.intensity = 4.6f; light.range = 15f;   // pools of light the dark streets between them make you walk to (the user, 2026-11-06) light.shadows = LightShadows.None;
            return go;
        }

        /// <summary>A stone channel wall (river, pond): from below the water up to street level, flush with the street.</summary>
        public GameObject Embankment(Transform parent, Vector3 a, Vector3 b, float height, float t = 0.8f)
        {
            float L = Vector3.Distance(new Vector3(a.x, 0, a.z), new Vector3(b.x, 0, b.z)); float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
            Box(new Vector3(0, height / 2f, L / 2f), new Vector3(t, height, L + 0.1f), stone);
            Box(new Vector3(0, height - 0.06f, L / 2f), new Vector3(t * 1.05f, 0.14f, L + 0.12f), trim);
            colliders.Add((new Vector3(0, height / 2f, L / 2f), new Vector3(t, height, L)));
            return Finish("Embankment", parent, a, yaw, Layers.Wall);
        }

        /// <summary>A stone bridge; <paramref name="pitch"/> tilts it when one bank is higher than the other.</summary>
        public GameObject Bridge(Transform parent, Vector3 pos, float yaw, float length, float width, float pitch)
        {
            var go = Bridge(parent, pos, yaw, length, width);
            go.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            return go;
        }

        public GameObject Bridge(Transform parent, Vector3 pos, float yaw, float length, float width)
        {
            Box(new Vector3(0, 0.2f, 0), new Vector3(width, 0.5f, length + 2f), stone);
            for (int sx = -1; sx <= 1; sx += 2) Box(new Vector3(sx * (width / 2f - 0.25f), 0.85f, 0), new Vector3(0.5f, 0.9f, length + 2f), stoneDark);
            Box(new Vector3(0, -0.6f, 0), new Vector3(width * 0.7f, 1.2f, length * 0.5f), stoneDark);   // the arch belly
            colliders.Add((new Vector3(0, 0.2f, 0), new Vector3(width, 0.5f, length + 2f)));
            var go = Finish("Bridge", parent, pos, yaw, Layers.Ground, false);
            for (int sx = -1; sx <= 1; sx += 2) { var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(sx * (width / 2f - 0.25f), 0.85f, 0); bc.size = new Vector3(0.5f, 0.9f, length + 2f); }
            return go;
        }

        public GameObject Pier(Transform parent, Vector3 pos, float yaw, float length, float width = 4f)
        {
            Box(new Vector3(0, 0.1f, length / 2f), new Vector3(width, 0.2f, length), planks);
            for (int i = 0; i <= (int)(length / 4f); i++) for (int sx = -1; sx <= 1; sx += 2) Cyl(new Vector3(sx * (width / 2f - 0.2f), -1.5f, Mathf.Min(length - 0.3f, i * 4f + 0.3f)), 0.18f, 4f, planksDark);
            for (int i = 0; i < (int)(length / 2.5f); i++) Box(new Vector3(width / 2f - 0.1f, 0.6f, i * 2.5f + 0.5f), new Vector3(0.12f, 0.8f, 0.12f), planksDark);
            colliders.Add((new Vector3(0, 0.1f, length / 2f), new Vector3(width, 0.2f, length)));
            return Finish("Pier", parent, pos, yaw, Layers.Ground, false);
        }

        public GameObject Lighthouse(Transform parent, Vector3 pos)
        {
            Cyl(new Vector3(0, 2f, 0), 4f, 4f, stoneDark);
            for (int i = 0; i < 6; i++) Cyl(new Vector3(0, 4f + i * 3f + 1.5f, 0), 2.6f - i * 0.18f, 3f, i % 2 == 0 ? trim : brick);
            Cyl(new Vector3(0, 22.3f, 0), 2.2f, 0.6f, stoneDark); Cyl(new Vector3(0, 23.8f, 0), 1.5f, 2.4f, lamp); Cone(new Vector3(0, 25f, 0), 4.2f, 2.2f, copper);
            colliders.Add((new Vector3(0, 11f, 0), new Vector3(5f, 22f, 5f)));
            return Finish("Lighthouse", parent, pos, 0f, Layers.Wall);
        }

        public GameObject Stall(Transform parent, Vector3 pos, float yaw, Material cloth)
        {
            Box(new Vector3(0, 0.45f, 0), new Vector3(2.6f, 0.1f, 1.2f), wood); Box(new Vector3(0, 0.2f, 0), new Vector3(2.4f, 0.4f, 1.0f), planksDark);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) Cyl(new Vector3(sx * 1.2f, 1.2f, sz * 0.55f), 0.05f, 2.4f, wood);
            Prism(new Vector3(0, 2.3f, 0), 2.8f, 1.6f, 0.6f, cloth, 0f, 0.1f);
            for (int i = 0; i < 4; i++) Box(new Vector3(-0.9f + i * 0.6f, 0.65f, R(-0.3f, 0.3f)), new Vector3(0.35f, 0.3f, 0.35f), i % 2 == 0 ? planks : canvas);
            colliders.Add((new Vector3(0, 0.5f, 0), new Vector3(2.6f, 1f, 1.2f)));
            return Finish("Stall", parent, pos, yaw, Layers.Wall, false);
        }

        public GameObject Tree(Transform parent, Vector3 pos, float size = 1f)
        {
            Cyl(new Vector3(0, 1.6f * size, 0), 0.25f * size, 3.2f * size, wood);
            Ball(new Vector3(0, 3.6f * size, 0), new Vector3(3.6f, 3f, 3.6f) * size); Ball(new Vector3(0.8f * size, 4.4f * size, 0.5f * size), new Vector3(2.6f, 2.2f, 2.6f) * size); Ball(new Vector3(-0.7f * size, 4.6f * size, -0.6f * size), new Vector3(2.4f, 2f, 2.4f) * size);
            colliders.Add((new Vector3(0, 1.6f * size, 0), new Vector3(0.6f, 3.2f, 0.6f) * size));
            var tree = Finish("Tree", parent, pos, R(0f, 360f), Layers.Wall, false);
            // the canopy gets a collider too, kept above head height so the NavMesh bake ignores it: the camera's
            // occlusion fader probes the Wall layer, and a canopy without one hid the hero in the gardens
            tree.AddComponent<OcclusionFadeAlways>();
            float r = 1.6f * size; var sc = tree.AddComponent<SphereCollider>(); sc.radius = r; sc.center = new Vector3(0, Mathf.Max(3.6f * size, 2.3f + r), 0);
            return tree;
        }
        void Ball(Vector3 at, Vector3 size) => Ball(at, size, leaves ?? grass);

        public GameObject Bench(Transform parent, Vector3 pos, float yaw)
        {
            Box(new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.08f, 0.5f), wood); Box(new Vector3(0, 0.75f, 0.22f), new Vector3(1.8f, 0.5f, 0.06f), wood);
            for (int sx = -1; sx <= 1; sx += 2) Box(new Vector3(sx * 0.8f, 0.22f, 0), new Vector3(0.08f, 0.44f, 0.46f), iron);
            colliders.Add((new Vector3(0, 0.4f, 0), new Vector3(1.8f, 0.8f, 0.5f)));
            return Finish("Bench", parent, pos, yaw, Layers.Wall, false);
        }

        public GameObject Fountain(Transform parent, Vector3 pos, float r)
        {
            Cyl(new Vector3(0, 0.4f, 0), r, 0.8f, stone); Cyl(new Vector3(0, 0.55f, 0), r - 0.5f, 0.6f, water);
            Cyl(new Vector3(0, 1.5f, 0), 0.5f, 2.2f, stoneDark); Cyl(new Vector3(0, 2.6f, 0), r * 0.4f, 0.3f, stone); Cyl(new Vector3(0, 2.75f, 0), r * 0.33f, 0.2f, water);
            colliders.Add((new Vector3(0, 0.4f, 0), new Vector3(r * 2f, 0.8f, r * 2f)));
            return Finish("Fountain", parent, pos, 0f, Layers.Wall, false);
        }

        /// <summary>A statue plinth (the figure is added by the caller: a Chapter V character made of stone).</summary>
        public GameObject Plinth(Transform parent, Vector3 pos, float yaw, float w, float h, string name = "Plinth")
        {
            Box(new Vector3(0, h * 0.5f, 0), new Vector3(w, h, w), stone); Box(new Vector3(0, 0.15f, 0), new Vector3(w + 0.6f, 0.3f, w + 0.6f), stoneDark); Box(new Vector3(0, h - 0.1f, 0), new Vector3(w + 0.2f, 0.2f, w + 0.2f), trim);
            colliders.Add((new Vector3(0, h * 0.5f, 0), new Vector3(w + 0.6f, h, w + 0.6f)));
            return Finish(name, parent, pos, yaw, Layers.Wall, false);
        }

        public GameObject Crate(Transform parent, Vector3 pos, float yaw, bool barrel)
        {
            if (barrel) Cyl(new Vector3(0, 0.45f, 0), 0.35f, 0.9f, planksDark); else Box(new Vector3(0, 0.4f, 0), new Vector3(0.8f, 0.8f, 0.8f), planks);
            colliders.Add((new Vector3(0, 0.45f, 0), new Vector3(0.8f, 0.9f, 0.8f)));
            return Finish(barrel ? "Barrel" : "Crate", parent, pos, yaw, Layers.Wall, false);
        }

        /// <summary>A hanging banner on a pole (Guild Quarter, festival streets).</summary>
        public GameObject Banner(Transform parent, Vector3 pos, float yaw, Material cloth)
        {
            Cyl(new Vector3(0, 2.5f, 0), 0.06f, 5f, iron); Box(new Vector3(0, 4.9f, 0.45f), new Vector3(0.06f, 0.06f, 0.9f), iron); Box(new Vector3(0, 3.9f, 0.5f), new Vector3(0.06f, 2.0f, 0.8f), cloth);
            colliders.Add((new Vector3(0, 2.5f, 0), new Vector3(0.3f, 5f, 0.3f)));
            return Finish("Banner", parent, pos, yaw, Layers.Wall, false);
        }

        /// <summary>A fishing net on a drying frame (harbour).</summary>
        public GameObject NetFrame(Transform parent, Vector3 pos, float yaw)
        {
            for (int sx = -1; sx <= 1; sx += 2) Cyl(new Vector3(sx * 1.5f, 1.1f, 0), 0.06f, 2.2f, wood);
            Box(new Vector3(0, 2.1f, 0), new Vector3(3.2f, 0.08f, 0.08f), wood); Box(new Vector3(0, 1.2f, 0), new Vector3(2.8f, 1.6f, 0.03f), canvas);
            colliders.Add((new Vector3(0, 1.1f, 0), new Vector3(3.2f, 2.2f, 0.2f)));
            return Finish("Nets", parent, pos, yaw, Layers.Wall, false);
        }

        /// <summary>A grave marker (Lowtown graveyard).</summary>
        public GameObject Grave(Transform parent, Vector3 pos, float yaw)
        {
            if (Chance(0.5f)) { Box(new Vector3(0, 0.5f, 0), new Vector3(0.7f, 1.0f, 0.15f), stoneDark); Cyl(new Vector3(0, 1.0f, 0), 0.35f, 0.15f, stoneDark, new Vector3(90f, 0, 0)); }
            else { Box(new Vector3(0, 0.6f, 0), new Vector3(0.15f, 1.2f, 0.15f), stoneDark); Box(new Vector3(0, 0.9f, 0), new Vector3(0.6f, 0.15f, 0.15f), stoneDark); }
            Box(new Vector3(0, 0.05f, 0.6f), new Vector3(0.8f, 0.1f, 1.4f), stoneDark);
            colliders.Add((new Vector3(0, 0.5f, 0), new Vector3(0.7f, 1f, 0.2f)));
            return Finish("Grave", parent, pos, yaw, Layers.Wall, false);
        }
    }
}
