using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.City;
using Ashvale.Npc;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter V, Act 4 — the fall (<see cref="CityChase"/>, Cinematics.EzraAttackCutscene / CaptureCutscene): the
    /// chase guard's body (a city guard who can't be hurt and doesn't hurt you), the chase route as spots
    /// <c>vm_chase_1</c> … <c>vm_chase_end</c> (out of the arena's west gate, down the north road, along Lantern Way and
    /// into the market lane west of the square), and the hero's wanted posters, hidden under the festival dressing
    /// until the capture. Safe to run twice; run after <see cref="VellmarkAct3"/> (which rebuilds the dressing).
    /// The roof route (once its Blender pieces are in, Art/Props/Vellmark/Chase): five two-storey houses in the block
    /// west of the square become flat-roofed (CityKit.FlatHouse), a ladder up from the market lane, jumps from roof to
    /// roof, a plank over the widest gap, a ladder down into the alley behind, and the alley's west end shut by a
    /// locked gate: the dead end. Captain Hask's men come in at its east end. The decks and links live in
    /// <see cref="ChaseRoofs"/> (outside the Vellmark root, so the city's bake never sees them).
    /// </summary>
    public static class VellmarkAct4
    {
        const string Visuals = "Assets/_Game/Prefabs/Resources/Visuals/V5_";

        [MenuItem("Ashvale/Chapter 5/Add Act 4 (The Fall) to the open Vellmark")]
        static void ApplyToOpenScene()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            var root = GameObject.Find("Vellmark");
            var vm = Object.FindFirstObjectByType<VellmarkManager>();
            if (root == null || vm == null) { Debug.LogError("[Vellmark] Open the Vellmark scene first."); return; }
            Apply(root.transform, vm);
            EditorSceneManager.MarkSceneDirty(root.scene);
            EditorSceneManager.SaveScene(root.scene);
        }

        public static void Apply(Transform root, VellmarkManager vm)
        {
            WireGuard(vm);
            var roof = BuildRoofs(root);
            int n = BuildRoute(root.Find("Spots"), roof);
            int posters = BuildPosters(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[Vellmark] Act 4: chase guard, " + n + " chase spots" + (roof != null ? " (over the roofs)" : " (streets only: no roof pieces yet)") + ", " + posters + " wanted posters.");
        }

        // ---------------------------------------------------------------- the guards

        /// <summary>The guards who run the hero down: never hurt, never hurting (CityChase also sets this at spawn).</summary>
        static void WireGuard(VellmarkManager vm)
        {
            var d = VellmarkAct2.Clone("DuelMira", "ChaseGuard", CityChase.GuardId, "City Guard", new Color(0.55f, 0.56f, 0.6f), 9999f, 0f, 4.6f, 0f, 1f, 0, Combat.CreatureTag.None);
            d.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Visuals + "guard.prefab");
            d.relentless = true; d.aggroRange = 60f; d.leashRange = 200f; d.attackRange = 1.2f; d.lootTable = null;
            EditorUtility.SetDirty(d);
            var jobs = new List<EnemyDefinition>(vm.jobEnemies ?? new EnemyDefinition[0]);
            if (!jobs.Contains(d)) jobs.Add(d);
            vm.jobEnemies = jobs.ToArray();
            EditorUtility.SetDirty(vm);
        }

        // ---------------------------------------------------------------- the route

        /// <summary>The streets part of the chase, in order (about 305 m: with the roofs a clean run is near two
        /// minutes, the guards' catches make it more): out of the arena's west gate, west through the guild quarter's
        /// lanes, down the harbour lane to Lantern Way, east along it toward the square, up to the market lane and west
        /// along it to the ladder.</summary>
        static readonly Vector3[] Streets =
        {
            new Vector3(20.2f, 0f, 108.8f), new Vector3(-17.5f, 0f, 100f), new Vector3(-50f, 0f, 102.5f),
            new Vector3(-75f, 0f, 72.5f), new Vector3(-78f, 0f, 36f), new Vector3(-50f, 0f, 32.5f),
            new Vector3(-20f, 0f, 32.5f), new Vector3(-10f, 0f, 52.5f), new Vector3(-35f, 0f, 52.5f),
        };
        /// <summary>Until the roof route is built, the chase ends at the market lane's west end.</summary>
        static readonly Vector3 StreetEnd = new Vector3(-62f, 0f, 48f);

        static int BuildRoute(Transform spots, RoofRoute roof)
        {
            if (spots == null) { Debug.LogError("[Vellmark] no Spots"); return 0; }
            var old = new List<GameObject>();
            foreach (Transform t in spots) if (t.name.StartsWith("Spot vm_chase_")) old.Add(t.gameObject);
            foreach (var g in old) Object.DestroyImmediate(g);
            var pts = new List<Vector3>();
            foreach (var p in Streets) pts.Add(Nav(p));
            if (roof != null) pts.AddRange(roof.route);   // up the ladder, over the roofs, down into the alley, to the gate
            else pts.Add(Nav(StreetEnd));
            for (int i = 0; i < pts.Count; i++)
            {
                bool last = i == pts.Count - 1;
                Vector3 face = last ? pts[i] + (pts[i] - pts[i - 1]) : pts[i + 1];
                PlaceSpot(spots, last ? "vm_chase_end" : "vm_chase_" + (i + 1), pts[i], face);
            }
            if (roof != null) PlaceSpot(spots, "vm_chase_hask", roof.haskFrom, roof.route[roof.route.Count - 1]);
            return pts.Count;
        }

        /// <summary>A spot exactly where it's put (the roof spots have no NavMesh under them in the editor).</summary>
        static void PlaceSpot(Transform spots, string id, Vector3 at, Vector3 face)
        {
            var s = new GameObject("Spot " + id).AddComponent<NpcSpot>();
            s.transform.SetParent(spots, true); s.id = id;
            s.transform.position = at + Vector3.up * 0.05f;
            Vector3 d = face - at; d.y = 0f;
            s.transform.rotation = d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : Quaternion.identity;
        }

        static Vector3 Nav(Vector3 p)
        {
            var t = Terrain.activeTerrain;
            if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y;
            return VellmarkAct2.Nav(p, 6f);
        }

        // ---------------------------------------------------------------- the roof route

        const string ChaseDir = "Assets/_Game/Art/Props/Vellmark/Chase", PropMats = "Assets/_Game/Art/Props/Vellmark/Materials";
        const string MeshBank = "Assets/_Game/Scenes/Chapter5 Vellmark/Vellmark-Chase-Meshes.asset";

        /// <summary>The five houses that get flat roofs, in the order the chase crosses them: A by the market lane (the
        /// ladder up), E, F (the plank from here), G, H (the ladder down into the alley behind).</summary>
        static readonly Vector2[] RoofHouses = { new Vector2(-44.0f, 58.9f), new Vector2(-37.5f, 62.3f), new Vector2(-37.7f, 68.6f), new Vector2(-38.8f, 79.1f), new Vector2(-40.9f, 84.7f) };
        const int Floors = 2, PlankFrom = 2;   // the plank spans F → G

        class RoofRoute { public readonly List<Vector3> route = new List<Vector3>(); public Vector3 haskFrom; }
        class Flat { public Transform t; public float w, d, top; }

        static RoofRoute BuildRoofs(Transform root)
        {
            var ladderSrc = AssetDatabase.LoadAssetAtPath<GameObject>(ChaseDir + "/CH_Ladder.fbx");
            var plankSrc = AssetDatabase.LoadAssetAtPath<GameObject>(ChaseDir + "/CH_Plank.fbx");
            var gateSrc = AssetDatabase.LoadAssetAtPath<GameObject>(ChaseDir + "/CH_YardGate.fbx");
            if (ladderSrc == null || plankSrc == null || gateSrc == null) return null;
            RemapChasePieces();
            var oldRoute = root.Find("Chase Route"); if (oldRoute != null) Object.DestroyImmediate(oldRoute.gameObject);
            foreach (var cr0 in Object.FindObjectsByType<ChaseRoofs>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.DestroyImmediate(cr0.gameObject);
            var houses = root.Find("Houses");
            var citySurface = root.GetComponent<NavMeshSurface>();
            int ground = LayerMask.NameToLayer("Ground"), wall = LayerMask.NameToLayer("Wall");

            // the houses: same place, same size, same facing, a flat roof
            AssetDatabase.DeleteAsset(MeshBank);
            var bank = new Mesh { name = "Chase Meshes" }; AssetDatabase.CreateAsset(bank, MeshBank); int nm = 0;
            var kit = VellmarkBuilder.MakeKit();
            kit.keepMesh = m => { m.name = "c" + (nm++); AssetDatabase.AddObjectToAsset(m, bank); };
            var flats = new List<Flat>();
            for (int i = 0; i < RoofHouses.Length; i++)
            {
                Transform best = null; float bd = 2f;
                foreach (Transform h in houses) { float dd = Vector2.Distance(new Vector2(h.position.x, h.position.z), RoofHouses[i]); if (dd < bd) { bd = dd; best = h; } }
                if (best == null) { Debug.LogError("[Vellmark] Act 4: no house near " + RoofHouses[i]); return null; }
                BoxCollider body = null;
                foreach (var c in best.GetComponents<BoxCollider>()) if (c.center.y < 4f && (body == null || c.size.x * c.size.z > body.size.x * body.size.z)) body = c;
                float w = body.size.x - 0.3f, d = body.size.z - 0.3f;
                Vector3 pos = best.position; float yaw = best.eulerAngles.y; int sib = best.GetSiblingIndex();
                Object.DestroyImmediate(best.gameObject);
                kit.rng = new System.Random(40 + i);
                var g = kit.FlatHouse(houses, pos, yaw, w, d, Floors, "House");
                g.transform.SetSiblingIndex(sib);
                flats.Add(new Flat { t = g.transform, w = w, d = d, top = CityKit.FlatRoofTop(Floors) });
            }
            AssetDatabase.SaveAssets();

            // the decks and the links (outside the Vellmark root)
            var rg = new GameObject("Chase Roofs");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(rg, root.gameObject.scene);
            var roofs = rg.AddComponent<ChaseRoofs>();
            var surf = rg.AddComponent<NavMeshSurface>();
            surf.collectObjects = CollectObjects.Children; surf.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surf.layerMask = (1 << ground) | (1 << wall);
            if (citySurface != null) surf.agentTypeID = citySurface.agentTypeID;
            roofs.surface = surf;
            var decks = new GameObject("Decks").transform; decks.SetParent(rg.transform, false);
            foreach (var f in flats)
            {
                var deck = new GameObject("Deck").transform; deck.SetParent(decks, false);
                deck.SetPositionAndRotation(f.t.position, f.t.rotation); deck.gameObject.layer = ground;
                var bc = deck.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, f.top - 0.05f, 0f); bc.size = new Vector3(f.w - 0.6f, 0.1f, f.d - 0.6f);
                var ch = new GameObject("Chimney").transform; ch.SetParent(deck, false); ch.gameObject.layer = wall;   // CityKit.FlatHouse's stack
                var cc = ch.gameObject.AddComponent<BoxCollider>(); cc.center = new Vector3(-f.w / 2f + 0.55f, f.top + 0.8f, f.d / 2f - 0.55f); cc.size = new Vector3(0.75f, 1.6f, 0.75f);
            }
            var links = new GameObject("Links"); links.transform.SetParent(rg.transform, false);
            roofs.links = links;

            var route = new RoofRoute();
            var vis = new GameObject("Chase Route").transform; vis.SetParent(root, false);
            int agent = surf.agentTypeID;

            // up: a ladder from the market lane onto A, off to one side of its door
            var A = flats[0];
            Vector3 footUp = Nav(A.t.TransformPoint(new Vector3(A.w * 0.28f, 0f, -(A.d / 2f + 1.15f))));
            var up = Ladder(vis, ladderSrc, footUp, Quaternion.LookRotation(-A.t.forward), A);
            Vector3 onA = A.t.TransformPoint(new Vector3(A.w * 0.28f, A.top, -(A.d / 2f - 0.9f)));
            Vector3 laneEnd = Nav(footUp - A.t.forward * 0.8f);
            Link(links.transform, "Ladder", laneEnd, onA, agent, up);
            route.route.Add(laneEnd);
            route.route.Add(Deck(A));

            // across: jumps between the near edges, the plank over the wide gap
            for (int i = 0; i + 1 < flats.Count; i++)
            {
                var a = flats[i]; var b = flats[i + 1];
                Vector3 pa = Edge(a, Deck(b), 0.9f), pb = Edge(b, Deck(a), 0.9f);
                if (i == PlankFrom)
                {
                    Vector3 ea = Edge(a, Deck(b), 0.15f), eb = Edge(b, Deck(a), 0.15f);
                    float coping = a.top + 0.55f + 0.1f;
                    ea.y = eb.y = coping + 0.14f;
                    var plank = (GameObject)PrefabUtility.InstantiatePrefab(plankSrc, vis);
                    plank.name = "Plank"; plank.transform.SetPositionAndRotation((ea + eb) / 2f, Quaternion.LookRotation(Flat3(eb - ea)));
                    var l = Link(links.transform, "Plank", pa, pb, agent, null);
                    Mark(l, "A", ea); Mark(l, "B", eb);
                    float span = Vector3.Distance(ea, eb);
                    if (span > 6.3f) Debug.LogWarning("[Vellmark] Act 4: the plank's gap is " + span.ToString("F1") + " m (the plank is 6.6)");
                    route.route.Add(pa);   // the near end of the plank, then the far roof
                }
                else
                {
                    Link(links.transform, "Jump", pa, pb, agent, null);
                    float gap = Vector3.Distance(Flat3(pa), Flat3(pb));
                    if (gap > 3.2f) Debug.LogWarning("[Vellmark] Act 4: a long jump after roof " + i + ": " + gap.ToString("F1") + " m");
                }
                route.route.Add(Deck(b));
            }

            // down: a ladder off the back of H into the alley behind it
            var H = flats[flats.Count - 1];
            Vector3 footDown = Nav(H.t.TransformPoint(new Vector3(0f, 0f, H.d / 2f + 1.15f)));
            var down = Ladder(vis, ladderSrc, footDown, Quaternion.LookRotation(H.t.forward), H);
            Vector3 onH = H.t.TransformPoint(new Vector3(0f, H.top, H.d / 2f - 0.9f));
            Vector3 inAlley = Nav(footDown + H.t.forward * 0.8f);
            Link(links.transform, "Ladder", onH, inAlley, agent, down);
            route.route.Add(inAlley);

            // the alley: shut at its west end by a locked gate (the dead end); Hask's men come in at the east end
            Alley(inAlley, out float westEnd, out float eastEnd, out float width, out float midZ);
            var gate = (GameObject)PrefabUtility.InstantiatePrefab(gateSrc, vis);
            gate.name = "Yard Gate";
            gate.transform.SetPositionAndRotation(Nav(new Vector3(westEnd, 0f, midZ)), Quaternion.Euler(0f, 90f, 0f));   // front (+z) into the alley, east
            gate.transform.localScale = new Vector3(Mathf.Max(0.8f, (width + 0.3f) / 3.6f), 1f, 1f);
            gate.layer = wall;
            var gc = gate.AddComponent<BoxCollider>(); gc.center = new Vector3(0f, 1.5f, 0f); gc.size = new Vector3(3.6f, 3f, 0.6f);
            var ob = gate.AddComponent<UnityEngine.AI.NavMeshObstacle>(); ob.shape = UnityEngine.AI.NavMeshObstacleShape.Box; ob.center = gc.center; ob.size = gc.size; ob.carving = true;
            route.route.Add(Nav(new Vector3(westEnd + 1.4f, 0f, midZ)));
            route.haskFrom = Nav(new Vector3(eastEnd + 2.5f, 0f, midZ));
            Debug.Log("[Vellmark] Act 4 roofs: alley x " + westEnd.ToString("F1") + " … " + eastEnd.ToString("F1") + ", " + width.ToString("F1") + " m wide at z " + midZ.ToString("F1"));
            return route;
        }

        static Vector3 Flat3(Vector3 v) { v.y = 0f; return v; }
        static Vector3 Deck(Flat f) => f.t.TransformPoint(new Vector3(0f, f.top, 0f));

        /// <summary>The point of a roof nearest <paramref name="toward"/>, kept <paramref name="inset"/> inside its edge.</summary>
        static Vector3 Edge(Flat f, Vector3 toward, float inset)
        {
            var l = f.t.InverseTransformPoint(toward);
            l.x = Mathf.Clamp(l.x, -(f.w / 2f - inset), f.w / 2f - inset);
            l.z = Mathf.Clamp(l.z, -(f.d / 2f - inset), f.d / 2f - inset);
            l.y = f.top;
            return f.t.TransformPoint(l);
        }

        /// <summary>A ladder leaning on a flat roof's parapet: its foot at <paramref name="foot"/>, its back (the model's
        /// -z) to the wall, stretched to reach the coping.</summary>
        static Transform Ladder(Transform parent, GameObject src, Vector3 foot, Quaternion facing, Flat f)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            g.name = "Ladder";
            g.transform.SetPositionAndRotation(foot, facing);
            float reach = f.top + 0.55f + 0.1f - (foot.y - f.t.position.y);
            g.transform.localScale = new Vector3(1f, reach / 5.7f, 1f);
            return g.transform;
        }

        /// <summary>A link of one kind ("Ladder", "Jump", "Plank": CityChase crosses each its own way); a ladder's top
        /// is marked for the climb.</summary>
        static GameObject Link(Transform parent, string kind, Vector3 from, Vector3 to, int agent, Transform ladder)
        {
            var g = new GameObject(kind); g.transform.SetParent(parent, false);
            g.transform.SetPositionAndRotation((from + to) / 2f, Quaternion.identity);
            var l = g.AddComponent<NavMeshLink>();
            l.agentTypeID = agent; l.startPoint = from - g.transform.position; l.endPoint = to - g.transform.position;
            l.width = 0.8f; l.bidirectional = true; l.area = 0;
            if (ladder != null) Mark(g, "Top", ladder.TransformPoint(new Vector3(0f, 5.7f, -1.0f)));
            return g;
        }

        static void Mark(GameObject link, string name, Vector3 at)
        {
            var t = new GameObject(name).transform; t.SetParent(link.transform, false); t.position = at;
        }

        /// <summary>Walks the alley west and east from <paramref name="at"/> while there are walls close on both sides.</summary>
        static void Alley(Vector3 at, out float west, out float east, out float width, out float midZ)
        {
            west = east = at.x; width = 3f; midZ = at.z;
            float Side(Vector3 o, Vector3 dir) => Physics.Raycast(o, dir, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore) ? hit.distance : 6f;
            for (int dirX = -1; dirX <= 1; dirX += 2)
            {
                float x = at.x;
                for (int k = 0; k < 40; k++)
                {
                    var o = new Vector3(x + dirX * 0.5f, at.y + 1.2f, at.z);
                    float n = Side(o, Vector3.forward), s = Side(o, Vector3.back);
                    if (n > 4f || s > 4f) break;
                    x += dirX * 0.5f;
                    if (dirX < 0) { width = n + s; midZ = o.z + (n - s) / 2f; }
                }
                if (dirX < 0) west = x; else east = x;
            }
        }

        /// <summary>The pieces' Prop_* materials onto the city's shared ones (a rope one is made the first time).</summary>
        static void RemapChasePieces()
        {
            string rope = PropMats + "/Prop_Rope.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(rope) == null)
            {
                var m = new Material(AssetDatabase.LoadAssetAtPath<Material>(PropMats + "/Prop_Linen.mat")) { name = "Prop_Rope" };
                m.color = new Color(0.55f, 0.45f, 0.3f);
                AssetDatabase.CreateAsset(m, rope);
            }
            var mats = new Dictionary<string, Material>();
            foreach (var n in new[] { "Prop_Wood", "Prop_Rope", "Prop_Iron", "Prop_Plank", "Prop_DarkWood", "Prop_Stone" })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(PropMats + "/" + n + ".mat");
                if (m != null) mats[n] = m;
            }
            foreach (var piece in new[] { "CH_Ladder", "CH_Plank", "CH_YardGate" })
            {
                if (!(AssetImporter.GetAtPath(ChaseDir + "/" + piece + ".fbx") is ModelImporter imp)) continue;
                var have = imp.GetExternalObjectMap();
                bool changed = false;
                foreach (var kv in mats)
                {
                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key);
                    if (have.TryGetValue(id, out var cur) && cur == kv.Value) continue;
                    imp.AddRemap(id, kv.Value); changed = true;
                }
                if (changed) imp.SaveAndReimport();
            }
        }

        // ---------------------------------------------------------------- the posters

        /// <summary>The hero's wanted posters, pasted up the morning after: on the square, down Lantern Way and the
        /// north road, at the guild. Hidden until the capture (FestivalDressing.wanted).</summary>
        static int BuildPosters(Transform root)
        {
            var fest = root.Find("Ruler's Day");
            var dressing = fest != null ? fest.GetComponent<FestivalDressing>() : null;
            if (dressing == null) { Debug.LogError("[Vellmark] run Act 3 first: no Ruler's Day dressing"); return 0; }
            var old = fest.Find("Wanted - Act 4"); if (old != null) Object.DestroyImmediate(old.gameObject);
            var group = new GameObject("Wanted - Act 4").transform; group.SetParent(fest, false);
            Vector3 sq = Nav(new Vector3(VellmarkMap.Statue.x, 0f, VellmarkMap.Statue.y));
            int n = 0;
            var wants = new List<Vector3> { sq + new Vector3(4f, 0f, -16f), sq + new Vector3(-16f, 0f, 8f), sq + new Vector3(14f, 0f, 12f) };
            foreach (var line in new[] { VellmarkMap.MainStreets[0], VellmarkMap.MainStreets[1] })
                for (int i = 0; i < line.Length; i++) wants.Add(new Vector3(line[i].x, 0f, line[i].y) + new Vector3(3f, 0f, 3f));
            foreach (var w in wants)
                if (VellmarkAct3Festival.Prop(group, "FP_WantedPoster", Nav(w), 1.0f, 0.4f, 10f, sq) != null) n++;
            group.gameObject.SetActive(false);
            dressing.wanted = group.gameObject;
            EditorUtility.SetDirty(dressing);
            return n;
        }
    }
}
