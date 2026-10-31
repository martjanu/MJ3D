using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Player;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Coast
{
    /// <summary>
    /// Sets up an instance of the three-masted ship model (Assets/Models/RescueShip, built in Blender) by its part names:
    /// <c>Walk_*</c> are decks you walk on (Ground), <c>Wall_*</c> and the hull block (Wall), <c>*Hidden_*</c> are
    /// colliders only, <c>Deco_*</c>, bands and sails are just looks. Parts ending in <c>_QD</c> (the quarterdeck) and
    /// <c>_FC</c> (the forecastle) are the roofs of the cabins: they — and the rig above — are hidden while the hero is
    /// in the cabins under them, so you can see inside. Three sets of sails: furled (moored), set, and torn (the ghost).
    /// A walkable ship builds its own NavMesh and links its gangway to the quay.
    /// </summary>
    public class ShipRig : MonoBehaviour
    {
        public enum SailSet { Furled, Set, Torn }

        readonly List<Renderer> roofAft = new List<Renderer>(), roofFore = new List<Renderer>(), rig = new List<Renderer>();
        readonly List<Collider> roofAftCols = new List<Collider>(), roofForeCols = new List<Collider>();
        readonly List<GameObject> sailsSet = new List<GameObject>(), sailsFurled = new List<GameObject>(), sailsTorn = new List<GameObject>();
        GameObject gangway, gangwayOther;
        // a mast with its own sails and rigging under one pivot at its foot (the model splits them as *_Fore, *_Main, *_Mizzen)
        readonly Dictionary<string, Transform> mastGroups = new Dictionary<string, Transform>();
        NavMeshSurface surface;
        NavMeshLink link;
        bool aftHidden, foreHidden, walkable;
        readonly List<Light> lamps = new List<Light>();

        /// <summary>Blender (x, y, z) of a point on the model → this ship's local space (the FBX import mirrors x and flips y into -z).</summary>
        public static Vector3 B(float x, float y, float z) => new Vector3(-x, z, -y);

        public static ShipRig Spawn(GameObject model, Transform parent, Vector3 pos, float yaw, bool walkable, bool ghost, string name = "Ship")
        {
            if (model == null) return null;
            var go = Instantiate(model, pos, Quaternion.Euler(0f, yaw, 0f), parent);
            go.name = name;
            var r = go.AddComponent<ShipRig>();
            r.Setup(walkable, ghost);
            return r;
        }

        void Setup(bool walk, bool ghost)
        {
            walkable = walk;
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
            {
                var go = mf.gameObject; string n = go.name;
                var rend = go.GetComponent<Renderer>();
                bool hidden = n.Contains("Hidden_");
                bool isWalk = n.StartsWith("Walk") , isWall = n.StartsWith("Wall") || n == "Hull";
                if (n.StartsWith("Sails_Set")) sailsSet.Add(go); else if (n.StartsWith("Sails_Furled")) sailsFurled.Add(go); else if (n.StartsWith("Sails_Torn")) sailsTorn.Add(go);
                if (n.StartsWith("Walk_Gangway_R")) gangway = go; else if (n.StartsWith("Walk_Gangway_L")) gangwayOther = go;
                if (hidden && rend != null) rend.enabled = false;
                if (rend != null) rend.shadowCastingMode = n.StartsWith("Deco_Rigging") ? UnityEngine.Rendering.ShadowCastingMode.Off : rend.shadowCastingMode;
                Collider col = null;
                Renderer upR = null;
                if (walk && (isWalk || isWall))
                {
                    var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = isWalk ? UpFacing(mf.sharedMesh, Quaternion.Inverse(transform.rotation) * go.transform.rotation) : mf.sharedMesh; col = mc;
                    go.layer = isWalk ? Layers.Ground : Layers.Wall;
                    // a deck modelled facing down is see-through from above (the sea showed through the galleon's main deck):
                    // draw its up-facing copy too
                    if (isWalk && mc.sharedMesh != mf.sharedMesh && rend != null && rend.enabled && !hidden) upR = UpFace(go, mf.sharedMesh, mc.sharedMesh, rend);
                }
                else if (!walk && n == "Hull")
                {
                    var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; go.layer = Layers.Wall;
                }
                if (n.EndsWith("_QD")) { if (rend != null) roofAft.Add(rend); if (col != null) roofAftCols.Add(col); }
                if (n.EndsWith("_FC")) { if (rend != null) roofFore.Add(rend); if (col != null) roofForeCols.Add(col); }
                if (upR != null && n.EndsWith("_QD")) roofAft.Add(upR);
                if (upR != null && n.EndsWith("_FC")) roofFore.Add(upR);
                if (n.StartsWith("Deco_Masts") || n.StartsWith("Deco_Rigging") || n.StartsWith("Sails_")) if (rend != null) rig.Add(rend);
            }
            if (gangwayOther != null) gangwayOther.SetActive(false);   // the sea side
            GroupMasts();
            Galleon = false;
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Deco_HullRot")) { Galleon = true; break; }
            if (ghost && !Galleon) MakeGhost();
            Sails(ghost ? SailSet.Torn : SailSet.Furled);
            if (Galleon) { AddGalleonLamps(); AddDeckSeams(); } else AddLamps(ghost);
        }

        public void Sails(SailSet s)
        {
            var want = s == SailSet.Set ? sailsSet : s == SailSet.Furled ? sailsFurled : sailsTorn;
            if (want.Count == 0) return;   // a model with only one set (the ghost galleon's rags) keeps it
            foreach (var g in sailsSet) if (g != null) g.SetActive(s == SailSet.Set);
            foreach (var g in sailsFurled) if (g != null) g.SetActive(s == SailSet.Furled);
            foreach (var g in sailsTorn) if (g != null) g.SetActive(s == SailSet.Torn);
        }

        /// <summary>Gather each mast's pieces (mast, its sails, its rigging) under one pivot at the mast's foot.</summary>
        void GroupMasts()
        {
            foreach (var which in new[] { "Fore", "Main", "Mizzen" })
            {
                Transform mast = null;
                var pieces = new List<Transform>();
                foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
                {
                    string n = mf.gameObject.name;
                    if (!n.EndsWith("_" + which)) continue;
                    if (n.StartsWith("Deco_Masts")) mast = mf.transform;
                    if (n.StartsWith("Deco_Masts") || n.StartsWith("Sails_") || n.StartsWith("Deco_Rigging")) pieces.Add(mf.transform);
                }
                if (mast == null) continue;
                var g = new GameObject("Mast_" + which).transform;
                g.SetParent(mast.parent, false);
                g.SetPositionAndRotation(mast.position, mast.rotation);
                foreach (var p in pieces) p.SetParent(g, true);
                mastGroups[which] = g;
            }
        }

        /// <summary>A whole mast (with its sails and rigging), pivoting at its foot: "Fore", "Main" or "Mizzen". Null if the model isn't split.</summary>
        public Transform Mast(string which) => mastGroups.TryGetValue(which, out var t) ? t : null;

        /// <summary>The gangway down to the quay (out by day, pulled in at night).</summary>
        public void Gangway(bool down)
        {
            if (gangway != null) gangway.SetActive(down);
            if (link != null) link.enabled = down;
        }

        /// <summary>Build the ship's own NavMesh where it lies now, and link the foot of the gangway to the quay below it.</summary>
        static readonly Dictionary<Mesh, Mesh> upFacing = new Dictionary<Mesh, Mesh>();

        /// <summary>
        /// A walking surface whose every face points up. The NavMesh only builds on faces that look at the sky, and some
        /// of the model's walk meshes have faces wound the wrong way (the Kittiwake's forecastle stairs face down, so the
        /// NavMesh stopped half way up them: a click on the forecastle sent you into the cabin underneath). Faces that point
        /// down are turned over in a copy; a mesh that's already right is used as it is.
        /// </summary>
        static Renderer UpFace(GameObject go, Mesh src, Mesh up, Renderer rend)
        {
            var m = Instantiate(up);
            m.name = src.name + " (up face)";
            if (src.uv != null && src.uv.Length == m.vertexCount) m.uv = src.uv;
            m.RecalculateNormals();
            var face = new GameObject("Up Face");
            face.transform.SetParent(go.transform, false);
            face.AddComponent<MeshFilter>().sharedMesh = m;
            var r = face.AddComponent<MeshRenderer>();
            r.sharedMaterial = rend.sharedMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        static Mesh UpFacing(Mesh m, Quaternion toShip)
        {
            if (m == null || !m.isReadable) return m;
            if (upFacing.TryGetValue(m, out var done) && done != null) return done;
            var v = m.vertices; var t = m.triangles;
            bool changed = false;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 n = toShip * Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                if (n.y < -1e-4f * n.magnitude - 1e-6f && Mathf.Abs(n.y) > 0.3f * n.magnitude) { int k = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = k; changed = true; }
            }
            Mesh r = m;
            if (changed) { r = new Mesh { name = m.name + " (up)", indexFormat = m.indexFormat }; r.vertices = v; r.triangles = t; r.RecalculateBounds(); }
            upFacing[m] = r;
            return r;
        }

        public void BuildNavMesh()
        {
            if (!walkable) return;
            surface = GetComponent<NavMeshSurface>();
            if (surface == null) surface = gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << Layers.Ground) | (1 << Layers.Wall);
            surface.BuildNavMesh();
            if (gangway == null) return;
            // the link starts on the gangway where it still hangs over the water (further down, the quay's own NavMesh lies under
            // it and the link would snap to that), and ends on the quay a step past the gangway's foot
            Vector3 foot = transform.TransformPoint(B(9.9f, 4.2f, -0.22f));
            Vector3 ground = transform.TransformPoint(B(15.0f, 4.2f, -1.0f));
            if (NavMesh.SamplePosition(ground, out var hit, 3f, NavMesh.AllAreas)) ground = hit.position;
            link = gameObject.GetComponent<NavMeshLink>() ?? gameObject.AddComponent<NavMeshLink>();
            link.startPoint = transform.InverseTransformPoint(foot);
            link.endPoint = transform.InverseTransformPoint(ground);
            link.width = 1.3f; link.bidirectional = true;
            link.UpdateLink();
        }

        /// <summary>Is this point aboard (on a deck or in a cabin)?</summary>
        public bool Aboard(Vector3 world)
        {
            var p = transform.InverseTransformPoint(world);
            return Mathf.Abs(p.x) < 8.6f && p.z > -41.8f && p.z < 41.5f && p.y > -0.8f && p.y < 6f;
        }

        void LateUpdate()
        {
            if (!walkable) return;
            var hero = Hero.Current;
            bool aft = false, fore = false;
            if (hero != null)
            {
                var p = transform.InverseTransformPoint(hero.transform.position);
                bool below = p.y < 2.4f && p.y > -0.8f && Mathf.Abs(p.x) < 8.4f;
                aft = below && p.z < -18.1f && p.z > -41.6f;
                fore = below && p.z > 24.1f && p.z < 40.8f;
            }
            if (aft != aftHidden) { aftHidden = aft; Show(roofAft, roofAftCols, !aft); }
            CabinPlates(aft, fore);
            HideUpstairs(aft, fore);
            if (fore != foreHidden) { foreHidden = fore; Show(roofFore, roofForeCols, !fore); }
            bool rigOn = !(aft || fore);
            foreach (var r in rig) if (r != null) r.enabled = rigOn;
            // the cabin lamps glow brighter after dark
            float k = CoastTime.IsDark(World.GameSession.Current != null && World.GameSession.Current.Clock != null ? World.GameSession.Current.Clock.Hour : 12f) ? 1f : 0.45f;
            foreach (var l in lamps) if (l != null) l.intensity = l.range > 9f ? 2.4f * k : 1.6f * k;
        }

        float nextPlates;
        readonly List<World.Billboard> plateBuffer = new List<World.Billboard>();

        /// <summary>
        /// Name plates of people in a cabin show only while the hero is in that cabin too: from a deck above (or out on
        /// the main deck) you don't see the names of whoever is below through the planks.
        /// </summary>
        void CabinPlates(bool heroAft, bool heroFore)
        {
            if (Time.time < nextPlates) return;
            nextPlates = Time.time + 0.25f;
            foreach (var n in Npc.NpcBrain.All)
            {
                if (n == null) continue;
                var p = transform.InverseTransformPoint(n.transform.position);
                if (Mathf.Abs(p.x) > 9f || p.z < -43f || p.z > 42f) continue;
                bool below = p.y < 2.4f && p.y > -0.8f;
                bool inAft = below && p.z < -18.1f && p.z > -41.6f, inFore = below && p.z > 24.1f && p.z < 40.8f;
                bool hide = (inAft && !heroAft) || (inFore && !heroFore);
                n.GetComponentsInChildren(true, plateBuffer);
                foreach (var b in plateBuffer) b.HiddenByShip = hide;
            }
        }

        readonly List<GameObject> hiddenPeople = new List<GameObject>();

        /// <summary>People standing on the hidden deck above (the crew on the quarterdeck) vanish with it.</summary>
        void HideUpstairs(bool aft, bool fore)
        {
            foreach (var g in hiddenPeople) if (g != null) g.SetActive(true);
            hiddenPeople.Clear();
            if (!aft && !fore) return;
            foreach (var n in Npc.NpcBrain.All)
            {
                if (n == null) continue;
                var p = transform.InverseTransformPoint(n.transform.position);
                bool up = p.y > 2.4f && Mathf.Abs(p.x) < 9f && ((aft && p.z < -17.5f && p.z > -42f) || (fore && p.z > 23.5f && p.z < 41f));
                if (!up) continue;
                foreach (Transform c in n.transform) if (c.gameObject.activeSelf) { c.gameObject.SetActive(false); hiddenPeople.Add(c.gameObject); }
            }
        }

        static void Show(List<Renderer> rs, List<Collider> cs, bool on)
        {
            foreach (var r in rs) if (r != null) r.enabled = on;
            foreach (var c in cs) if (c != null) c.enabled = on;   // or a click inside the cabin would land on the roof
        }

        void AddLamps(bool ghost)
        {
            var warm = ghost ? new Color(0.4f, 1f, 0.75f) : new Color(1f, 0.72f, 0.38f);
            Vector3[] cabin =
            {
                B(0f, 35.5f, 2.2f), B(-3.6f, 31f, 2.2f), B(-4.2f, 22.5f, 2.2f), B(4.3f, 24.5f, 2.2f), B(0f, 22.5f, 2.2f),
                B(0f, -28.5f, 2.0f), B(0f, -25.3f, 2.0f), B(0f, -34f, 2.0f),
            };
            if (!ghost)
                foreach (var p in cabin) lamps.Add(Lamp(p, warm, 6.5f));
            foreach (var p in new[] { B(-4.4f, 41.8f, 6.9f), B(0f, 41.8f, 7.5f), B(4.4f, 41.8f, 6.9f) }) lamps.Add(Lamp(p, warm, 12f));
        }

        /// <summary>The ghost galleon (its own model, already rotten and glowing): no ship's lamps, a cold green glow.</summary>
        public bool Galleon { get; private set; }

        /// <summary>
        /// The galleon's deck seams over every deck she has (2026-10-31, the user: planks only showed in the middle). The
        /// model's own seams (in Deco_Fronts) are flat strips at one height, and the main deck curves up toward bow and
        /// stern, so they sank under the boards everywhere but amidships, and the castles had none. These follow each
        /// deck's real surface, in the same lanes (every 0.75 m across) and the same black.
        /// </summary>
        void AddDeckSeams()
        {
            Material black = null;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("Deco_Fronts") && r.sharedMaterials.Length > 0) { black = r.sharedMaterials[0]; break; }
            if (black == null) return;
            const float Lane = 0.75f, Step = 0.35f, Half = 0.02f, Lift = 0.025f;
            var verts = new List<Vector3>(); var tris = new List<int>();
            var temps = new List<Collider>();
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
            {
                string n = mf.name;
                if (!(n.StartsWith("Walk_MainDeck") || n.StartsWith("Walk_Forecastle") || n.StartsWith("Walk_Poop") || n.StartsWith("Walk_SternCastle"))) continue;
                var col = mf.GetComponent<MeshCollider>();
                if (col == null)   // a ship that isn't walked on (the full-moon cutscene): a collider just to find the boards
                {
                    col = mf.gameObject.AddComponent<MeshCollider>();
                    col.sharedMesh = UpFacing(mf.sharedMesh, Quaternion.Inverse(transform.rotation) * mf.transform.rotation);
                    temps.Add(col);
                }
                Physics.SyncTransforms();
                var b = col.bounds;
                Vector3 lo = transform.InverseTransformPoint(b.min), hi = transform.InverseTransformPoint(b.max);
                float x0 = Mathf.Min(lo.x, hi.x), x1 = Mathf.Max(lo.x, hi.x), z0 = Mathf.Min(lo.z, hi.z), z1 = Mathf.Max(lo.z, hi.z), top = Mathf.Max(lo.y, hi.y) + 5f;
                for (float x = Mathf.Ceil(x0 / Lane) * Lane; x <= x1; x += Lane)
                {
                    Vector3? prev = null;
                    for (float z = z0; z <= z1 + Step * 0.5f; z += Step)
                    {
                        var ray = new Ray(transform.TransformPoint(new Vector3(x, top, Mathf.Min(z, z1))), -transform.up);
                        Vector3? here = null;
                        if (col.Raycast(ray, out var hit, 20f)) here = transform.InverseTransformPoint(hit.point) + Vector3.up * Lift;
                        if (here.HasValue && prev.HasValue && Mathf.Abs(here.Value.y - prev.Value.y) < 0.25f)
                        {
                            // both faces, each on its own four vertices: faces sharing vertices would average their
                            // normals to zero, and the lighting's NaN whites the whole screen out through the bloom
                            for (int side = 0; side < 2; side++)
                            {
                                int i = verts.Count;
                                verts.Add(prev.Value + Vector3.left * Half); verts.Add(prev.Value + Vector3.right * Half);
                                verts.Add(here.Value + Vector3.right * Half); verts.Add(here.Value + Vector3.left * Half);
                                if (side == 0) tris.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
                                else tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                            }
                        }
                        prev = here;
                    }
                }
            }
            foreach (var c in temps) { if (Application.isPlaying) Destroy(c); else DestroyImmediate(c); }
            if (verts.Count == 0) return;
            var mesh = new Mesh { name = "Deck Seams" };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            var normals = new List<Vector3>(verts.Count);
            for (int i = 0; i < verts.Count; i++) normals.Add(Vector3.up);   // lit like the deck under them, from either side
            mesh.SetVertices(verts); mesh.SetNormals(normals); mesh.SetTriangles(tris, 0); mesh.RecalculateBounds();
            var go = new GameObject("Deck Seams");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = black; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void AddGalleonLamps()
        {
            var green = new Color(0.35f, 1f, 0.6f);
            foreach (var p in new[] { B(-3f, 40.7f, 10.6f), B(0f, 40.7f, 10.6f), B(3f, 40.7f, 10.6f) }) lamps.Add(Lamp(p, green, 12f));
            foreach (var p in new[] { B(0f, 14.2f, 4.5f), B(-3f, -3f, 6.3f), B(0f, -25.8f, 6.6f), B(0f, 33f, 6.5f) }) lamps.Add(Lamp(p, green, 8f));
        }

        Light Lamp(Vector3 local, Color c, float range)
        {
            var go = new GameObject("Lamp"); go.transform.SetParent(transform, false); go.transform.localPosition = local;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = range; l.intensity = 1.6f; l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>The ghost ship: everything a dead sea-green, faintly glowing, the sails in rags.</summary>
        void MakeGhost()
        {
            var sh = Core.ShaderLibrary.Lit;
            var cache = new Dictionary<Material, Material>();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null) continue;
                    if (!cache.TryGetValue(src, out var g))
                    {
                        g = new Material(sh);
                        Color b = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.color;
                        float lum = b.grayscale;
                        var c = Color.Lerp(new Color(0.05f, 0.09f, 0.08f), new Color(0.35f, 0.5f, 0.45f), lum);
                        g.SetColor("_BaseColor", c);
                        g.EnableKeyword("_EMISSION");
                        g.SetColor("_EmissionColor", new Color(0.05f, 0.22f, 0.16f) * (0.6f + lum));
                        g.SetFloat("_Smoothness", 0.15f);
                        cache[src] = g;
                    }
                    mats[i] = g;
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}
