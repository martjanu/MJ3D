using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.City;
using Ashvale.Core;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The insides of Vellmark's big buildings (the user, 2026-11-01: "all eleven", a door that loads the inside): one
    /// scene, <c>VellmarkInteriors</c>, a room per building laid out far apart. Since 2026-11-04 every room is Vellmark's
    /// own (the user: every chapter, and every building, its own look): its shell and furniture are Blender models made
    /// for it (Blender/tools/vellmark_interiors.py + vellmark_furniture.py → Art/Chapter5/Interiors/VI_*): the Drowned
    /// Gull's nets and barrel tables, the Sovereign's gilded desk, the Cathedral's sea-glass window and tide-bell... with
    /// staff at their places and visitors who come and go at their hours. Each room's door (a <see cref="Doorway"/>) goes back out
    /// to the building's own door in the city; <see cref="AddDoors"/> puts the matching doors on the city side (run by
    /// the Vellmark builder, or from the menu on the open Vellmark). Safe to run again.
    /// </summary>
    public static class VellmarkInteriorsBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/Chapter5 Vellmark/VellmarkInteriors.unity";
        const string Art = "Assets/_Game/Art/Chapter5/Interiors/", Mats = "Assets/_Game/Materials/City/";
        const float WallH = 4.6f, WallT = 0.3f, DoorW = 2.4f, DoorH = 3.1f, Spacing = 80f;

        enum Kind { Inn, Hotel, Flophouse, Cathedral, Hall, Court, Warehouse, Smithy, Guild, Den }

        struct Spec { public string id; public Kind kind; public float w, d, lamp; }

        /// <summary>The rooms: the landmark they belong to, what kind of place, the floor's size inside (x by z).</summary>
        static readonly Spec[] Specs =
        {
            new Spec { id = "harbour_inn", kind = Kind.Inn, w = 14f, d = 10f, lamp = 3.2f },
            new Spec { id = "market_inn", kind = Kind.Inn, w = 14f, d = 10f, lamp = 3.6f },
            new Spec { id = "guild_inn", kind = Kind.Inn, w = 14f, d = 10f, lamp = 3.0f },
            new Spec { id = "grand_hotel", kind = Kind.Hotel, w = 16f, d = 12f, lamp = 3.8f },
            new Spec { id = "flophouse", kind = Kind.Flophouse, w = 10f, d = 8f, lamp = 2.2f },
            new Spec { id = "cathedral", kind = Kind.Cathedral, w = 14f, d = 28f, lamp = 3.4f },
            new Spec { id = "cityhall", kind = Kind.Hall, w = 18f, d = 10f, lamp = 3.8f },
            new Spec { id = "magistracy", kind = Kind.Court, w = 20f, d = 12f, lamp = 4.2f },
            new Spec { id = "warehouses", kind = Kind.Warehouse, w = 24f, d = 10f, lamp = 3.0f },
            new Spec { id = "smithy", kind = Kind.Smithy, w = 10f, d = 8f, lamp = 2.6f },
            new Spec { id = "guild", kind = Kind.Guild, w = 26f, d = 18f, lamp = 3.6f },   // room to move (the user: a click kept catching the door)
            new Spec { id = "bones", kind = Kind.Den, w = 12f, d = 9f, lamp = 1.8f },   // the Rookery's dice den, a cellar (backlog 54); its door: VellmarkBonesBuilder
        };

        [MenuItem("Ashvale/Chapter 5/Build the Vellmark interiors")]
        public static void BuildMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            var back = EditorSceneManager.GetActiveScene().path;
            if (EditorSceneManager.GetActiveScene().isDirty) EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Build();
            if (!string.IsNullOrEmpty(back)) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
        }

        [MenuItem("Ashvale/Chapter 5/Add the interior doors to the open Vellmark")]
        static void DoorsMenu()
        {
            var root = GameObject.Find("Vellmark");
            if (root == null) { Debug.LogError("[Interiors] Open the Vellmark scene first."); return; }
            AddDoors(root.transform);
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        // ================================================================== the city side

        /// <summary>A door into each building (where its avenue starts) and the spot you come back out to.</summary>
        public static void AddDoors(Transform root)
        {
            var old = root.Find("Interior Doors"); if (old != null) Object.DestroyImmediate(old.gameObject);
            var parent = new GameObject("Interior Doors").transform; parent.SetParent(root, false);
            int n = 0;
            foreach (var s in Specs)
            {
                VellmarkMap.Landmark lm = default; bool found = false;
                foreach (var l in VellmarkMap.Landmarks) if (l.id == s.id) { lm = l; found = true; }
                if (!found) continue;
                var outside = VellmarkMap.Entrance(lm, out var front);
                // the guild's hall stands inside its yard: the door is the hall's own, past the yard gate
                Vector2 doorAt = s.id == "guild" ? lm.at + new Vector2(0f, -lm.size.y * 0.1f - 0.4f) : outside - front * 1.4f;
                Vector2 outAt = s.id == "guild" ? doorAt + Vector2.down * 2.2f : outside + front * 0.6f;
                var d = new GameObject("Door " + s.id); d.transform.SetParent(parent, false); d.layer = Layers.Interactable;
                d.transform.position = Ground(doorAt);
                d.transform.rotation = Quaternion.LookRotation(new Vector3(front.x, 0f, front.y));
                var bc = d.AddComponent<BoxCollider>(); bc.size = new Vector3(2.6f, 3f, 1.2f); bc.center = new Vector3(0f, 1.5f, 0f);
                var door = d.AddComponent<Doorway>(); door.kind = Doorway.Kind.Travel; door.range = 3.2f; door.exactClickOnly = true;   // a near miss walks, not enters
                door.targetScene = VellmarkInteriors.Scene; door.arrivalId = VellmarkInteriors.InArrival(s.id);
                var sp = new GameObject("Spawn - " + VellmarkInteriors.OutArrival(s.id)); sp.transform.SetParent(parent, false);
                sp.transform.position = Ground(outAt); sp.transform.rotation = Quaternion.LookRotation(new Vector3(front.x, 0f, front.y));
                sp.AddComponent<SpawnPoint>().id = VellmarkInteriors.OutArrival(s.id);
                n++;
            }
            Debug.Log("[Interiors] " + n + " doors into the buildings.");
            VellmarkBonesBuilder.AddCityDoor(root);   // and the cellar door down to Bones (no landmark of its own)
        }

        static Vector3 Ground(Vector2 p)
        {
            var t = Terrain.activeTerrain;
            float y = t != null ? t.SampleHeight(new Vector3(p.x, 0f, p.y)) + t.transform.position.y : 0f;
            if (UnityEngine.AI.NavMesh.SamplePosition(new Vector3(p.x, y + 1f, p.y), out var hit, 2.5f, UnityEngine.AI.NavMesh.AllAreas)) y = hit.position.y;
            return new Vector3(p.x, y, p.y);
        }

        // ================================================================== the rooms

        class Room
        {
            public Spec spec; public Transform t; public Vector3 c; public System.Random rng; public int visits;
            public readonly List<Rect> taken = new List<Rect>();
            public float HalfW => spec.w / 2f; public float HalfD => spec.d / 2f;
        }


        public static void Build()
        {
            // what the folk indoors need to know about the city: its people and where their spots stand
            var cityPeople = new List<Npc.NpcDefinition>(); var spotIds = new List<string>(); var spotPos = new List<Vector3>();
            {
                var city = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Chapter5 Vellmark/Vellmark.unity", OpenSceneMode.Single);
                foreach (var sp in Object.FindObjectsByType<Npc.NpcSpawner>(FindObjectsSortMode.None))
                {
                    var so = new SerializedObject(sp); var arr = so.FindProperty("residents");
                    for (int i = 0; i < arr.arraySize; i++) { var d = arr.GetArrayElementAtIndex(i).objectReferenceValue as Npc.NpcDefinition; if (d != null && !cityPeople.Contains(d)) cityPeople.Add(d); }
                }
                foreach (var spot in Object.FindObjectsByType<Npc.NpcSpot>(FindObjectsSortMode.None)) { spotIds.Add(spot.id); spotPos.Add(spot.transform.position); }
            }
            folk.Clear();
            Materials();
            var scene = BuilderUtil.NewEmptyScene();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.58f, 0.52f, 0.46f);
            RenderSettings.fog = false; RenderSettings.skybox = null;
            var root = new GameObject("Vellmark Interiors"); var surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children; surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << Layers.Ground) | (1 << Layers.Wall);
            // the dark beyond the rooms (seen past the faded walls)
            var voidMat = BuilderUtil.LitMaterial(Mats + "VM Interior Void.mat", new Color(0.04f, 0.035f, 0.03f), 0f);
            BuilderUtil.Shape(PrimitiveType.Cube, "Beyond", root.transform, new Vector3((Specs.Length - 1) * Spacing / 2f, -0.6f, 0f), new Vector3(Specs.Length * Spacing + 40f, 1f, 120f), voidMat, false);

            var mgr = new GameObject("Vellmark Interiors Manager").AddComponent<VellmarkInteriors>();
            var rooms = new List<VellmarkInteriors.Room>();
            for (int i = 0; i < Specs.Length; i++)
            {
                var s = Specs[i];
                var r = new Room { spec = s, c = new Vector3(i * Spacing, 0f, 0f), rng = new System.Random(300 + i) };
                r.t = new GameObject("Room " + s.id).transform; r.t.SetParent(root.transform, false); r.t.position = r.c;
                Shell(r);
                Furnish(r);
                People(r);
                string title = s.id; VellmarkMap.District dist = VellmarkMap.District.OldTown;
                foreach (var l in VellmarkMap.Landmarks) if (l.id == s.id) { title = l.name; dist = l.district; }
                if (s.id == BonesGame.Room) { title = "Bones"; dist = VellmarkMap.District.Rookery; }
                rooms.Add(new VellmarkInteriors.Room { id = s.id, title = title, centre = r.c, size = new Vector2(s.w, s.d), district = dist });
            }
            mgr.rooms = rooms.ToArray();
            // the people who keep a room (the spots are in the rooms; they live here, not in the street)
            var spawner = mgr.gameObject.AddComponent<Npc.NpcSpawner>();
            var sso = new SerializedObject(spawner); sso.FindProperty("includeDatabaseResidents").boolValue = false;
            var ra = sso.FindProperty("residents"); ra.arraySize = 0;
            foreach (var d in folk) { ra.arraySize++; ra.GetArrayElementAtIndex(ra.arraySize - 1).objectReferenceValue = d; }
            foreach (var id in VellmarkInteriors.IndoorHosts.Keys)
            {
                var def = AssetDatabase.LoadAssetAtPath<Npc.NpcDefinition>("Assets/_Game/Data/Npcs/" + id + ".asset");
                if (def == null) { Debug.LogWarning("[Interiors] no " + id); continue; }
                ra.arraySize++; ra.GetArrayElementAtIndex(ra.arraySize - 1).objectReferenceValue = def;
            }
            sso.ApplyModifiedPropertiesWithoutUndo();
            mgr.cityPeople = cityPeople.ToArray(); mgr.spotIds = spotIds.ToArray(); mgr.spotPositions = spotPos.ToArray();
            Visitors(); mgr.visitorPeople = visitors.ToArray();
            VellmarkBonesBuilder.BuildQuest();
            AssetDatabase.SaveAssets();
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            string navPath = "Assets/_Game/Scenes/Chapter5 Vellmark/NavMesh-VellmarkInteriors.asset";
            AssetDatabase.DeleteAsset(navPath); AssetDatabase.CreateAsset(surface.navMeshData, navPath);
            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(x => x.path == ScenePath)) list.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Interiors] " + Specs.Length + " rooms built: " + ScenePath);
        }

        /// <summary>The room's own shell (Blender: floor, four walls, the door; VI_Shell_&lt;id&gt;), invisible boxes to
        /// walk on and bump into, lights, the way back out, the arrival spot.</summary>
        static void Shell(Room r)
        {
            var s = r.spec; var t = r.t;
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Shells/VI_Shell_" + s.id + ".fbx");
            var walls = new List<Renderer>(); var normals = new List<Vector3>();
            if (src == null) Debug.LogError("[Interiors] no shell for " + s.id);
            else
            {
                var shell = (GameObject)PrefabUtility.InstantiatePrefab(src, t);
                shell.name = "Shell"; shell.transform.position = r.c; shell.transform.rotation = Quaternion.identity;
                foreach (var rr in shell.GetComponentsInChildren<Renderer>())
                {
                    string n = rr.gameObject.name;
                    Vector3 normal = n.EndsWith("_WallN") ? Vector3.forward : n.EndsWith("_WallW") ? Vector3.left : n.EndsWith("_WallE") ? Vector3.right
                                   : n.EndsWith("_WallS") || n.EndsWith("_Door") ? Vector3.back : Vector3.zero;
                    if (normal != Vector3.zero) { walls.Add(rr); normals.Add(normal); }
                }
            }
            // what you stand on and bump into: plain boxes, nothing drawn
            Solid(t, "Floor", r.c + new Vector3(0f, -0.1f, 0f), new Vector3(s.w + WallT * 2f, 0.2f, s.d + WallT * 2f), Layers.Ground);
            float hw = s.w / 2f + WallT / 2f, hd = s.d / 2f + WallT / 2f, side = (s.w + WallT * 2f - DoorW) / 2f;
            Solid(t, "Wall N", r.c + new Vector3(0f, WallH / 2f, hd), new Vector3(s.w + WallT * 2f, WallH, WallT), Layers.Wall);
            Solid(t, "Wall W", r.c + new Vector3(-hw, WallH / 2f, 0f), new Vector3(WallT, WallH, s.d), Layers.Wall);
            Solid(t, "Wall E", r.c + new Vector3(hw, WallH / 2f, 0f), new Vector3(WallT, WallH, s.d), Layers.Wall);
            Solid(t, "Wall S1", r.c + new Vector3(-(DoorW / 2f + side / 2f), WallH / 2f, -hd), new Vector3(side, WallH, WallT), Layers.Wall);
            Solid(t, "Wall S2", r.c + new Vector3(DoorW / 2f + side / 2f, WallH / 2f, -hd), new Vector3(side, WallH, WallT), Layers.Wall);
            Solid(t, "Door Leaf", r.c + new Vector3(0f, DoorH / 2f, -hd), new Vector3(DoorW, DoorH, 0.12f), Layers.Wall);
            var exit = new GameObject("Way Out"); exit.transform.SetParent(t, false); exit.layer = Layers.Interactable;
            // a flat mat on the threshold beyond the door, not a box in the room: a box there caught every click on the floor
            // near the door (the camera's ray passes through it on its way down); only a click right on the door leaves
            exit.transform.position = r.c + new Vector3(0f, 0f, -hd - 0.75f);
            var bc = exit.AddComponent<BoxCollider>(); bc.size = new Vector3(DoorW, 0.12f, 1.2f); bc.center = new Vector3(0f, 0.06f, 0f);
            var dw = exit.AddComponent<Doorway>(); dw.kind = Doorway.Kind.Travel; dw.range = 3.2f; dw.exactClickOnly = true;
            dw.targetScene = GameSession.VellmarkScene; dw.arrivalId = VellmarkInteriors.OutArrival(s.id);
            var sp = new GameObject("Spawn - " + VellmarkInteriors.InArrival(s.id)); sp.transform.SetParent(t, false);
            sp.transform.position = r.c + new Vector3(0f, 0f, -s.d / 2f + 1.6f); sp.AddComponent<SpawnPoint>().id = VellmarkInteriors.InArrival(s.id);
            Spot(r, VellmarkInteriors.VisitSpotPrefix + s.id, 0f, -s.d / 2f + 1.6f, 0f);   // where visitors come in (their schedules name it)
            r.taken.Add(new Rect(-DoorW / 2f - 0.6f, -s.d / 2f, DoorW + 1.2f, 2.6f));   // the way in stays clear
            // the walls between the camera and the room fade while you're inside (the door goes with its wall)
            var bi = t.gameObject.AddComponent<BuildingInterior>();
            bi.interiorSize = new Vector3(s.w, WallH, s.d); bi.walls = walls.ToArray(); bi.wallNormals = normals.ToArray(); bi.roof = new Renderer[0];
            // warm light: a lamp every ~7 m across the ceiling (the candles, hearths and windows add their own)
            int nx = Mathf.Max(1, Mathf.RoundToInt(s.w / 7f)), nz = Mathf.Max(1, Mathf.RoundToInt(s.d / 7f));
            for (int ix = 0; ix < nx; ix++) for (int iz = 0; iz < nz; iz++)
            {
                var lg = new GameObject("Lamp Light"); lg.transform.SetParent(t, false);
                lg.transform.position = r.c + new Vector3(-s.w / 2f + s.w * (ix + 0.5f) / nx, WallH - 0.8f, -s.d / 2f + s.d * (iz + 0.5f) / nz);
                var li = lg.AddComponent<Light>(); li.type = LightType.Point; li.range = 12f; li.intensity = s.lamp; li.color = new Color(1f, 0.8f, 0.55f); li.shadows = LightShadows.None;
            }
        }

        static void Solid(Transform parent, string name, Vector3 at, Vector3 size, int layer)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.position = at; g.layer = layer;
            g.AddComponent<BoxCollider>().size = size;
        }

        // ---------------------------------------------------------------- the pieces' materials

        /// <summary>The URP materials the VI_ models (Blender: vellmark_interiors.py) are remapped onto: Vellmark's
        /// palette, the same names as in Blender. Flames, embers, lamp glass and the stained glass glow.</summary>
        static readonly (string name, float r, float g, float b, float smooth, float metal, float glow)[] Palette =
        {
            ("VI_Oak", 0.42f, 0.29f, 0.17f, 0.15f, 0f, 0f), ("VI_OakDark", 0.25f, 0.16f, 0.09f, 0.15f, 0f, 0f), ("VI_OakBlack", 0.14f, 0.09f, 0.06f, 0.15f, 0f, 0f),
            ("VI_Pine", 0.60f, 0.46f, 0.30f, 0.15f, 0f, 0f), ("VI_Driftwood", 0.50f, 0.45f, 0.38f, 0.15f, 0f, 0f), ("VI_PlankWorn", 0.36f, 0.30f, 0.24f, 0.15f, 0f, 0f),
            ("VI_Iron", 0.13f, 0.13f, 0.14f, 0.45f, 0.6f, 0f), ("VI_IronRust", 0.32f, 0.18f, 0.10f, 0.20f, 0.3f, 0f), ("VI_Brass", 0.72f, 0.55f, 0.25f, 0.60f, 0.7f, 0f),
            ("VI_Gold", 0.86f, 0.66f, 0.24f, 0.65f, 0.8f, 0f), ("VI_Steel", 0.62f, 0.64f, 0.66f, 0.65f, 0.8f, 0f), ("VI_Copper", 0.66f, 0.36f, 0.20f, 0.60f, 0.7f, 0f),
            ("VI_Stone", 0.52f, 0.50f, 0.47f, 0.15f, 0f, 0f), ("VI_StonePale", 0.70f, 0.68f, 0.63f, 0.15f, 0f, 0f), ("VI_StoneDark", 0.30f, 0.29f, 0.28f, 0.15f, 0f, 0f),
            ("VI_StoneBlack", 0.17f, 0.16f, 0.16f, 0.15f, 0f, 0f), ("VI_Grout", 0.12f, 0.11f, 0.10f, 0.15f, 0f, 0f), ("VI_Brick", 0.50f, 0.24f, 0.17f, 0.15f, 0f, 0f),
            ("VI_BrickDark", 0.30f, 0.16f, 0.13f, 0.15f, 0f, 0f), ("VI_BrickSoot", 0.20f, 0.15f, 0.13f, 0.15f, 0f, 0f), ("VI_Plaster", 0.82f, 0.77f, 0.66f, 0.15f, 0f, 0f),
            ("VI_PlasterDamp", 0.55f, 0.55f, 0.50f, 0.15f, 0f, 0f), ("VI_Damp", 0.30f, 0.33f, 0.28f, 0.15f, 0f, 0f), ("VI_Mould", 0.24f, 0.30f, 0.20f, 0.15f, 0f, 0f),
            ("VI_Marble", 0.90f, 0.88f, 0.84f, 0.70f, 0f, 0f), ("VI_MarbleDark", 0.25f, 0.22f, 0.24f, 0.70f, 0f, 0f), ("VI_Soot", 0.08f, 0.07f, 0.07f, 0.15f, 0f, 0f),
            ("VI_Slate", 0.16f, 0.18f, 0.18f, 0.15f, 0f, 0f), ("VI_Dirt", 0.30f, 0.24f, 0.18f, 0.15f, 0f, 0f), ("VI_Velvet", 0.50f, 0.08f, 0.12f, 0.15f, 0f, 0f),
            ("VI_Red", 0.62f, 0.14f, 0.12f, 0.15f, 0f, 0f), ("VI_Blue", 0.16f, 0.24f, 0.50f, 0.15f, 0f, 0f), ("VI_Green", 0.18f, 0.34f, 0.20f, 0.15f, 0f, 0f),
            ("VI_Teal", 0.12f, 0.38f, 0.40f, 0.15f, 0f, 0f), ("VI_Purple", 0.33f, 0.16f, 0.40f, 0.15f, 0f, 0f), ("VI_Cream", 0.88f, 0.83f, 0.70f, 0.15f, 0f, 0f),
            ("VI_Burlap", 0.62f, 0.50f, 0.33f, 0.15f, 0f, 0f), ("VI_Straw", 0.80f, 0.68f, 0.36f, 0.15f, 0f, 0f), ("VI_Rope", 0.60f, 0.50f, 0.33f, 0.15f, 0f, 0f),
            ("VI_Leather", 0.36f, 0.20f, 0.11f, 0.15f, 0f, 0f), ("VI_Fur", 0.42f, 0.33f, 0.24f, 0.15f, 0f, 0f), ("VI_Linen", 0.82f, 0.80f, 0.72f, 0.15f, 0f, 0f),
            ("VI_Rag", 0.45f, 0.42f, 0.36f, 0.15f, 0f, 0f), ("VI_Net", 0.55f, 0.52f, 0.42f, 0.15f, 0f, 0f), ("VI_Paper", 0.88f, 0.83f, 0.68f, 0.15f, 0f, 0f),
            ("VI_Ink", 0.10f, 0.09f, 0.08f, 0.15f, 0f, 0f), ("VI_Wax", 0.93f, 0.89f, 0.76f, 0.15f, 0f, 0f), ("VI_Bone", 0.85f, 0.80f, 0.68f, 0.15f, 0f, 0f),
            ("VI_Horn", 0.70f, 0.62f, 0.48f, 0.15f, 0f, 0f), ("VI_GlassGreen", 0.25f, 0.45f, 0.30f, 0.80f, 0f, 0f), ("VI_GlassBrown", 0.35f, 0.20f, 0.10f, 0.80f, 0f, 0f),
            ("VI_Water", 0.18f, 0.30f, 0.34f, 0.90f, 0f, 0f), ("VI_Coal", 0.06f, 0.06f, 0.06f, 0.15f, 0f, 0f), ("VI_Fish", 0.62f, 0.60f, 0.55f, 0.50f, 0f, 0f),
            ("VI_FishSmoked", 0.58f, 0.38f, 0.18f, 0.40f, 0f, 0f), ("VI_Meat", 0.55f, 0.25f, 0.15f, 0.15f, 0f, 0f), ("VI_Bread", 0.75f, 0.52f, 0.28f, 0.15f, 0f, 0f),
            ("VI_Apple", 0.70f, 0.18f, 0.12f, 0.15f, 0f, 0f), ("VI_Chalk", 0.88f, 0.88f, 0.85f, 0.15f, 0f, 0f), ("VI_Shell", 0.90f, 0.82f, 0.76f, 0.60f, 0f, 0f),
            ("VI_Pearl", 0.86f, 0.90f, 0.92f, 0.70f, 0f, 0f), ("VI_Flame", 1.00f, 0.62f, 0.22f, 0.50f, 0f, 3.0f), ("VI_Ember", 1.00f, 0.32f, 0.08f, 0.50f, 0f, 2.5f),
            ("VI_GlassAmber", 0.95f, 0.68f, 0.30f, 0.80f, 0f, 0.9f), ("VI_GlassClear", 0.72f, 0.78f, 0.80f, 0.80f, 0f, 0.7f), ("VI_GlassSea", 0.20f, 0.62f, 0.66f, 0.80f, 0f, 1.0f),
            ("VI_GlassBlue", 0.20f, 0.32f, 0.80f, 0.80f, 0f, 1.0f), ("VI_GlassRed", 0.80f, 0.16f, 0.14f, 0.80f, 0f, 1.0f), ("VI_GlassGold", 0.95f, 0.78f, 0.30f, 0.80f, 0f, 1.0f),
            ("VI_GlassGrey", 0.45f, 0.48f, 0.48f, 0.70f, 0f, 0.3f), ("VI_Lantern", 1.00f, 0.78f, 0.40f, 0.70f, 0f, 2.5f),
        };

        [MenuItem("Ashvale/Chapter 5/Interiors: remap the VI_ models' materials")]
        public static void Materials()
        {
            string folder = Art + "Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Art.TrimEnd('/'), "Materials");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var p in Palette)
            {
                var c = new Color(p.r, p.g, p.b);
                BlenderPropMaterials.Make(folder, p.name, shader, c, p.smooth, p.metal, p.glow > 0f ? c * p.glow * 0.8f : (Color?)null);
            }
            AssetDatabase.SaveAssets();
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Art.TrimEnd('/') }))
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g));
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.RecursiveUp);
                imp.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- placing pieces

        /// <summary>A piece (Art/Chapter5/Interiors) at room-local (x, z), turned (its front faces +z at yaw 0).
        /// Solid pieces block walking (and nobody walks on their tops).</summary>
        static GameObject Put(Room r, string name, float x, float z, float yaw, bool solid = true, float y = 0f)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx");
            if (src == null) { Debug.LogWarning("[Interiors] missing " + name); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, r.t);
            go.name = name;
            go.transform.position = r.c + new Vector3(x, y, z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return go;
            var b = rends[0].bounds; foreach (var rr in rends) b.Encapsulate(rr.bounds);
            r.taken.Add(new Rect(b.min.x - r.c.x, b.min.z - r.c.z, b.size.x, b.size.z));
            if (!solid) return go;
            go.layer = Layers.Wall;
            var col = go.AddComponent<BoxCollider>();
            col.center = go.transform.InverseTransformPoint(new Vector3(b.center.x, Mathf.Min(b.center.y, 1.2f), b.center.z));
            var ls = go.transform.InverseTransformVector(new Vector3(b.size.x, Mathf.Min(b.size.y, 2.4f), b.size.z)); col.size = new Vector3(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z));
            // nothing to stand on up there
            var top = new GameObject("No Top"); top.transform.SetParent(go.transform, true); top.layer = Layers.Ground;
            top.transform.position = new Vector3(b.center.x, (b.max.y + 0.4f) / 2f + 0.2f, b.center.z); top.transform.rotation = Quaternion.identity;
            var v = top.AddComponent<NavMeshModifierVolume>(); v.center = Vector3.zero; v.size = new Vector3(b.size.x + 0.2f, b.max.y + 1f, b.size.z + 0.2f);
            v.area = UnityEngine.AI.NavMesh.GetAreaFromName("Not Walkable");
            return go;
        }

        /// <summary>A piece hung on (or set against) a wall: side 0 north, 1 west, 2 east; <paramref name="u"/> along it
        /// (x on the north wall, z on the side walls); its back <paramref name="off"/> out from the wall's face.</summary>
        static GameObject Hang(Room r, string name, int side, float u, bool solid = false, float off = 0.1f)
        {
            float x, z, yaw;
            if (side == 0) { x = u; z = r.HalfD - off; yaw = 180f; }
            else if (side == 1) { x = -r.HalfW + off; z = u; yaw = 90f; }
            else { x = r.HalfW - off; z = u; yaw = 270f; }
            var g = Put(r, name, x, z, yaw, solid);
            if (g != null && !solid) r.taken.RemoveAt(r.taken.Count - 1);   // on the wall, off the floor
            return g;
        }

        /// <summary>Somewhere a visitor stands a while (vm_vis_&lt;room&gt;_&lt;n&gt;): beside a seat, in a pew, in the queue.</summary>
        static void Vis(Room r, float x, float z, float yaw)
        {
            Spot(r, VellmarkInteriors.VisitSpotPrefix + r.spec.id + "_" + (r.visits++), x, z, yaw);
        }

        static void Spot(Room r, string id, float x, float z, float yaw)
        {
            var go = new GameObject("Spot " + id); go.transform.SetParent(r.t, false);
            go.transform.position = r.c + new Vector3(x, 0.05f, z); go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.AddComponent<Npc.NpcSpot>().id = id;
        }

        /// <summary>A fire's light and crackle on a hearth or forge (local point in the piece).</summary>
        static void Fire(GameObject piece, Vector3 local, FireSound.Size size, float range = 7f)
        {
            if (piece == null) return;
            FireSound.Add(piece, size);
            var lg = new GameObject("Fire Light"); lg.transform.SetParent(piece.transform, false); lg.transform.localPosition = local;
            var li = lg.AddComponent<Light>(); li.type = LightType.Point; li.range = range; li.intensity = 4.5f; li.color = new Color(1f, 0.55f, 0.25f); li.shadows = LightShadows.None;
        }

        /// <summary>A small warm light at a candle stand or lamp.</summary>
        static void Glow(Room r, float x, float y, float z, float range = 4f, float intensity = 1.6f)
        {
            var lg = new GameObject("Candle Light"); lg.transform.SetParent(r.t, false); lg.transform.position = r.c + new Vector3(x, y, z);
            var li = lg.AddComponent<Light>(); li.type = LightType.Point; li.range = range; li.intensity = intensity; li.color = new Color(1f, 0.75f, 0.45f); li.shadows = LightShadows.None;
        }

        /// <summary>A Bones table: the felt, four stools, and the clickable table with its seats and camera (BonesTable).</summary>
        static void DiceTable(Room r, float x, float z, bool own, string dealerLook, string dealerName)
        {
            Put(r, "VI_BonesTable", x, z, 0f);
            var go = new GameObject(own ? "Bones Table (yours)" : "Bones Table"); go.transform.SetParent(r.t, false); go.layer = Layers.Interactable;
            go.transform.position = r.c + new Vector3(x, 0f, z);
            var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(2.1f, 0.9f, 2.1f); bc.center = new Vector3(0f, 0.45f, 0f);
            var t = go.AddComponent<BonesTable>();
            t.ownTable = own; if (dealerLook != null) { t.dealerLook = dealerLook; t.dealerName = dealerName; }
            t.diePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "VI_BonesDie.fbx");
            t.coinsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "VI_BonesCoins.fbx");
            var dirs = new[] { Vector3.back, Vector3.left, Vector3.forward, Vector3.right };   // 0 yours (south), 2 across the felt
            t.seats = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var seat = new GameObject("Seat " + i).transform; seat.SetParent(go.transform, false);
                seat.position = go.transform.position + dirs[i] * 1.25f;
                seat.rotation = Quaternion.LookRotation(-dirs[i]);
                t.seats[i] = seat;
                Put(r, "VI_Stool", x + dirs[i].x * 1.25f, z + dirs[i].z * 1.25f, 0f, false);
            }
            var cam = new GameObject("Camera Point").transform; cam.SetParent(go.transform, false);
            cam.position = go.transform.position + Vector3.back * 2.5f + Vector3.up * 1.95f + Vector3.right * 0.35f;
            cam.rotation = Quaternion.LookRotation(go.transform.position + Vector3.up * 0.6f - cam.position);
            t.camPoint = cam;
        }

        /// <summary>A table with seats on some sides and, on the others, a place for a visitor to stand and drink.
        /// sides: 0 south, 1 north, 2 west, 3 east (of the table, before its yaw).</summary>
        static void Table(Room r, string table, string seat, float x, float z, float yaw, float reach, float reachX, int[] seats, int[] stand)
        {
            Put(r, table, x, z, yaw);
            var dirs = new[] { new Vector3(0f, 0f, -reach), new Vector3(0f, 0f, reach), new Vector3(-reachX, 0f, 0f), new Vector3(reachX, 0f, 0f) };
            var faces = new[] { 0f, 180f, 90f, 270f };
            var q = Quaternion.Euler(0f, yaw, 0f);
            foreach (int i in seats) { var p = q * dirs[i]; Put(r, seat, x + p.x, z + p.z, yaw + faces[i] + r.rng.Next(-8, 8), false); }
            foreach (int i in stand) { var p = q * (dirs[i] * 1.15f); Vis(r, x + p.x, z + p.z, yaw + faces[i]); }
        }

        // ---------------------------------------------------------------- the people inside

        static readonly List<Npc.NpcDefinition> folk = new List<Npc.NpcDefinition>();
        static readonly List<Npc.NpcDefinition> visitors = new List<Npc.NpcDefinition>();

        /// <summary>Someone who's always in this room (the user, 2026-11-01: a building with nobody in it looks like a
        /// scam). No script of their own: they speak through TownTalk, which indoors always helps and asks first where
        /// you should go next. New ids only (npc_c5_in_*).</summary>
        static void Person(Room r, string key, string name, string title, string visual, float x, float z, float yaw, string doing)
        {
            string id = "npc_c5_in_" + key, path = "Assets/_Game/Data/Npcs/" + id + ".asset";
            var def = AssetDatabase.LoadAssetAtPath<Npc.NpcDefinition>(path);
            if (def == null) { def = ScriptableObject.CreateInstance<Npc.NpcDefinition>(); AssetDatabase.CreateAsset(def, path); }
            def.id = id; def.displayName = name; def.title = title; def.height = 1f; def.dialogue = null;
            def.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_" + visual + ".prefab");
            string spotId = "vm_in_" + key;
            def.schedule = new[] { new Npc.ScheduleEntry { startHour = 0f, spot = spotId, activity = doing } };
            EditorUtility.SetDirty(def);
            Spot(r, spotId, x, z, yaw);
            folk.Add(def);
        }

        /// <summary>
        /// Someone who comes in for a while at their own hours and goes again (the user, 2026-11-04: visitors walk in at
        /// the door, do something and leave; busier at the place's own hours). New ids only (npc_c5_vis_*). Their
        /// schedule's "vm_vis_&lt;room&gt;" hours are the visits; VellmarkInteriors walks them in to a free place.
        /// </summary>
        static void Visitor(string room, string key, string name, string title, string visual, string doing, params float[] hours)
        {
            string id = "npc_c5_vis_" + key, path = "Assets/_Game/Data/Npcs/" + id + ".asset";
            var def = AssetDatabase.LoadAssetAtPath<Npc.NpcDefinition>(path);
            if (def == null) { def = ScriptableObject.CreateInstance<Npc.NpcDefinition>(); AssetDatabase.CreateAsset(def, path); }
            def.id = id; def.displayName = name; def.title = title; def.height = 1f; def.dialogue = null;
            def.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_" + visual + ".prefab");
            if (def.visualPrefab == null) Debug.LogWarning("[Interiors] no visual V5_" + visual);
            string inside = VellmarkInteriors.VisitSpotPrefix + room, away = VellmarkInteriors.AwaySpot;
            var sched = new List<Npc.ScheduleEntry> { new Npc.ScheduleEntry { startHour = 0f, spot = away, activity = "about the city" } };
            for (int i = 0; i + 1 < hours.Length; i += 2)
            {
                if (hours[i] <= 0f) sched[0] = new Npc.ScheduleEntry { startHour = 0f, spot = inside, activity = doing };
                else sched.Add(new Npc.ScheduleEntry { startHour = hours[i], spot = inside, activity = doing });
                if (hours[i + 1] < 24f) sched.Add(new Npc.ScheduleEntry { startHour = hours[i + 1], spot = away, activity = "about the city" });
            }
            def.schedule = sched.ToArray();
            EditorUtility.SetDirty(def);
            visitors.Add(def);
        }

        /// <summary>Who comes to each place, and when (hours as pairs: in, out).</summary>
        static void Visitors()
        {
            visitors.Clear();
            // the Drowned Gull: dockhands and fishermen after the tide, a fishwife at noon
            Visitor("harbour_inn", "gull_dockhand", "Salt Morrow", "Dockhand", "commoner_m", "having a drink", 18.5f, 23.5f);
            Visitor("harbour_inn", "gull_fishwife", "Bet Kettle", "Fishwife", "commoner_f", "resting her feet", 12f, 14f, 19f, 22f);
            Visitor("harbour_inn", "gull_sailor", "Corny Haig", "Sailor", "sailor", "drinking his pay", 0f, 1.5f, 20f, 24f);
            Visitor("harbour_inn", "gull_fisher", "Walt Brine", "Fisherman", "fisherman", "warming up", 6.5f, 8f, 17f, 21f);
            // the Crown & Anchor: market folk at noon and in the evening
            Visitor("market_inn", "anchor_merchant", "Mercer Hale", "Cloth Merchant", "merchant", "at his dinner", 12f, 14f, 18f, 21f);
            Visitor("market_inn", "anchor_carter", "Ruel Tanner", "Carter", "commoner_m", "at his ale", 11.5f, 13.5f, 19f, 23f);
            Visitor("market_inn", "anchor_wife", "Wendeline Moss", "Market Wife", "commoner_f", "having her supper", 17f, 22f);
            // the Broken Blade: the guild's people, late
            Visitor("guild_inn", "blade_brakka", "Brakka", "Adventurer", "warrior_f", "telling a story", 17f, 24f);
            Visitor("guild_inn", "blade_fenwick", "Fenwick Lark", "Adventurer", "rogue_m", "playing at dice", 0f, 1f, 19f, 24f);
            Visitor("guild_inn", "blade_ilsa", "Ilsa Thorn", "Adventurer", "mage_f", "drinking alone", 18f, 23f);
            // the Sovereign Hotel: guests in the morning and evening
            Visitor("grand_hotel", "hotel_edric", "Sir Edric Vael", "Guest", "noble_m", "taking his coffee", 9f, 11f, 17f, 21f);
            Visitor("grand_hotel", "hotel_orsolya", "Madame Orsolya", "Guest", "noble_f", "waiting for a carriage", 10f, 12f, 16f, 20f);
            Visitor("grand_hotel", "hotel_banker", "Gideon Crane", "Banker", "merchant", "meeting a client", 14f, 18.5f);
            // Rook's Rest: the night's lodgers
            Visitor("flophouse", "rest_tam", "Tam the Lame", "Lodger", "beggar", "sleeping it off", 0f, 7f, 20f, 24f);
            Visitor("flophouse", "rest_ruth", "Ruth Ashby", "Lodger", "commoner_f", "trying to sleep", 0f, 6f, 21f, 24f);
            Visitor("flophouse", "rest_ned", "Ned Cobble", "Lodger", "commoner_m", "counting his coppers", 0f, 5f, 19f, 24f);
            // the Cathedral: morning, noon and evening prayers
            Visitor("cathedral", "cath_agnes", "Mother Agnes", "Worshipper", "commoner_f", "at prayer", 6f, 8f, 17f, 19f);
            Visitor("cathedral", "cath_walter", "Walter Penn", "Fisherman", "fisherman", "praying for a calm sea", 12f, 13.5f, 18f, 20f);
            Visitor("cathedral", "cath_rosalind", "Lady Rosalind Ashe", "Worshipper", "noble_f", "lighting a candle", 7f, 9f, 17f, 18.5f);
            // City Hall: the queue, by day
            Visitor("cityhall", "hall_maudie", "Maudie Hollis", "Petitioner", "commoner_f", "waiting in the queue", 8.5f, 11.5f, 14f, 16f);
            Visitor("cityhall", "hall_silas", "Silas Crowe", "Merchant", "merchant", "paying his dues", 9f, 12f);
            Visitor("cityhall", "hall_ambrose", "Ambrose Fitch", "Petitioner", "commoner_m", "waiting in the queue", 13f, 17f);
            // the Magistracy: the public benches while the court sits
            Visitor("magistracy", "court_gerta", "Gerta Moll", "Onlooker", "commoner_f", "watching the cases", 9f, 12f, 14f, 17f);
            Visitor("magistracy", "court_lucan", "Lucan Reeve", "Advocate", "official", "waiting for his case", 9f, 12f, 14f, 16.5f);
            Visitor("magistracy", "court_corwin", "Corwin Dace", "Onlooker", "commoner_m", "watching the cases", 14f, 17f);
            // the warehouses: porters and clerks at work
            Visitor("warehouses", "store_ewan", "Ewan Bracken", "Porter", "commoner_m", "waiting for a load", 6f, 11f, 13f, 19f);
            Visitor("warehouses", "store_lysa", "Lysa Quill", "Merchant's Clerk", "official", "checking a delivery", 8f, 12f, 14f, 17f);
            Visitor("warehouses", "store_garth", "Garth Rowe", "Carter", "commoner_m", "loading his cart", 10f, 14f, 16f, 19f);
            // the smithy: customers waiting on their work
            Visitor("smithy", "smithy_jessamy", "Old Jessamy", "Customer", "commoner_f", "waiting for her pot", 9f, 11f);
            Visitor("smithy", "smithy_torvald", "Torvald Brunn", "Adventurer", "warrior_m", "waiting on his blade", 14f, 18f);
            Visitor("smithy", "smithy_wynn", "Wynn Harrow", "Farmer", "commoner_m", "waiting for horseshoes", 8f, 10f, 16f, 19f);
            // the Guild's hall: adventurers in the morning and the evening
            Visitor("guild", "guild_rook", "Rook Danner", "Adventurer", "rogue_m", "reading the board", 8f, 12f, 17f, 21f);
            Visitor("guild", "guild_selene", "Selene Ashgrove", "Adventurer", "mage_f", "studying the map", 9f, 13f, 16f, 22f);
            Visitor("guild", "guild_hollis", "Hollis Brand", "Adventurer", "warrior_m", "waiting for a party", 8f, 11f, 18f, 22f);
            // Bones: the night's gamblers
            Visitor("bones", "bones_mags", "Lucky Mags", "Gambler", "commoner_f", "watching the dice", 0f, 3f, 21f, 24f);
            Visitor("bones", "bones_fenn", "Fenn Doyle", "Gambler", "sailor", "losing his pay", 0f, 5f, 20.5f, 24f);
            Visitor("bones", "bones_sorrel", "Master Sorrel", "Gambler", "noble_m", "betting big", 22f, 24f, 0f, 2f);
        }

        static void People(Room r)
        {
            float W = r.HalfW, D = r.HalfD;
            switch (r.spec.id)
            {
                case "harbour_inn":   // Hettie herself is the keeper (IndoorHosts)
                    Person(r, "gull_potboy", "Wat Mossley", "Pot-boy", "commoner_m", 0.6f, -1.2f, 200f, "clearing the tables");
                    Person(r, "gull_sailor", "Old Harker", "Sailor", "sailor", -3.1f, -1.9f, 40f, "nursing a drink");
                    break;
                case "market_inn":
                    Person(r, "anchor_keeper", "Agatha Brewer", "Landlady of the Crown & Anchor", "commoner_f", -1.5f, D - 1.15f, 180f, "behind the counter");
                    Person(r, "anchor_traveller", "Tobias Wynn", "Traveller", "merchant", 1.0f, -1.1f, 200f, "waiting for his supper");
                    break;
                case "guild_inn":
                    Person(r, "blade_keeper", "Grizel Hart", "Landlady of the Broken Blade", "warrior_f", -1.5f, D - 1.15f, 180f, "behind the counter");
                    Person(r, "blade_veteran", "Dunmore", "Retired Adventurer", "warrior_m", -2.2f, -1.9f, 40f, "telling old stories");
                    break;
                case "grand_hotel":
                    Person(r, "hotel_concierge", "Ellery Vance", "Concierge", "official", -W + 3.2f, D - 1.15f, 180f, "at the porter's desk");
                    Person(r, "hotel_guest", "Lady Imelda Crowe", "Guest", "noble_f", 3.4f, 0.4f, 90f, "taking her tea");
                    break;
                case "flophouse":
                    Person(r, "rest_keeper", "Mags", "Keeper of Rook's Rest", "beggar", 0f, D - 0.6f, 180f, "counting coppers");
                    Person(r, "rest_lodger", "Nob", "Lodger", "commoner_m", -0.6f, -1.4f, 20f, "between cots");
                    break;
                case "cathedral":
                    Person(r, "cath_acolyte", "Brother Anselm", "Acolyte", "priest", 0f, D - 0.7f, 180f, "tending the altar");
                    Person(r, "cath_widow", "Widow Faye", "Worshipper", "commoner_f", 0f, D - 9.5f, 0f, "at prayer");
                    break;
                case "cityhall":
                    Person(r, "hall_clerk", "Petronella Quayle", "Records Clerk", "official", 0f, 2.3f, 180f, "at the records");
                    Person(r, "hall_petitioner", "Hobart Stone", "Petitioner", "commoner_m", -W + 1.4f, -2.2f, 90f, "waiting his turn");
                    break;
                case "magistracy":
                    Person(r, "court_scribe", "Ottoline Marsh", "Court Scribe", "official", -W + 1.3f, 0.6f, 90f, "writing up the day's cases");
                    Person(r, "court_bailiff", "Bailiff Rorke", "Bailiff", "guard", 2.6f, 2.4f, 180f, "keeping order");
                    break;
                case "warehouses":
                    Person(r, "store_foreman", "Foreman Bruck", "Foreman", "warrior_b", 4.0f, 3.7f, 180f, "checking the tallies");
                    Person(r, "store_porter", "Jeb Corder", "Porter", "commoner_m", -7.6f, 1.4f, 270f, "shifting crates");
                    break;
                case "smithy":
                    Person(r, "smithy_apprentice", "Kit Ember", "Apprentice Smith", "smith", -0.4f, 2.0f, 0f, "minding the forge");
                    break;
                case "bones":
                    Person(r, "bones_boss", "Vesper Kine", "Keeper of Bones", "noble_f", W - 1.6f, D - 0.6f, 180f, "counting the house's take");
                    {
                        var boss = AssetDatabase.LoadAssetAtPath<Npc.NpcDefinition>("Assets/_Game/Data/Npcs/" + VellmarkBonesBuilder.Boss + ".asset");
                        if (boss != null) { boss.dialogue = VellmarkBonesBuilder.BossTalk(); EditorUtility.SetDirty(boss); }
                    }
                    Person(r, "bones_coll", "Old Coll", "Dealer", "beggar", -3.0f, 3.0f, 180f, "shaking the cup");
                    Person(r, "bones_tilly", "Two-Thumbs Tilly", "Dealer", "rogue_f", 1.8f, 1.85f, 180f, "shaking the cup");
                    break;
                case "guild":
                    Spot(r, VellmarkInteriors.GuildDeskSpot, 0f, D - 1.15f, 180f);   // Odile Sparrow, behind the clerk's desk
                    Person(r, "guild_steward", "Old Brannagh", "Hall Steward", "official", -W + 1.6f, D - 2.6f, 120f, "keeping the hall");
                    Person(r, "guild_sella", "Sella Quickfoot", "Adventurer", "rogue_f", 4.6f, -1.0f, 270f, "between jobs");
                    Person(r, "guild_borin", "Borin Ash", "Adventurer", "warrior_b", 0.4f, -2.9f, 90f, "between jobs");
                    break;
            }
        }

        // ---------------------------------------------------------------- what each place holds

        static void Furnish(Room r)
        {
            float W = r.HalfW, D = r.HalfD;
            switch (r.spec.id)
            {
                case "harbour_inn":
                    // the Drowned Gull: a plank bar on barrels, barrel tables, the fish-smoke hearth, nets and lanterns
                    Put(r, "VI_GullBar", -1.5f, D - 2.0f, 180f);
                    Spot(r, VellmarkInteriors.InnCounterSpot, -1.5f, D - 1.15f, 180f);   // Hettie, behind it
                    Put(r, "VI_Barrel", 1.6f, D - 0.6f, 0f); Put(r, "VI_Barrel", 2.4f, D - 0.6f, 40f); Put(r, "VI_Crate", 3.4f, D - 0.6f, 8f);
                    Fire(Hang(r, "VI_GullHearth", 2, 1.6f, true, 0.5f), new Vector3(0f, 0.6f, 0.6f), FireSound.Size.Hearth);
                    Hang(r, "VI_GullNets", 1, 2.4f);
                    Hang(r, "VI_GullLantern", 0, 2.4f); Hang(r, "VI_GullLantern", 0, -3.2f); Hang(r, "VI_GullLantern", 1, -2.6f);
                    Glow(r, 2.4f, 2.1f, D - 0.4f); Glow(r, -3.2f, 2.1f, D - 0.4f); Glow(r, -W + 0.4f, 2.1f, -2.6f);
                    Table(r, "VI_GullBarrelTable", "VI_Stool", -4.4f, -0.4f, 0f, 0.75f, 0.75f, new[] { 0, 2 }, new[] { 1, 3 });
                    Table(r, "VI_GullBarrelTable", "VI_Stool", -1.2f, 0.4f, 20f, 0.75f, 0.75f, new[] { 2, 3 }, new[] { 0 });
                    Table(r, "VI_GullBarrelTable", "VI_Stool", 2.6f, -1.6f, 0f, 0.75f, 0.75f, new[] { 0, 1 }, new[] { 2 });
                    Table(r, "VI_GullBarrelTable", "VI_Stool", -4.0f, -3.3f, 0f, 0.75f, 0.75f, new[] { 3 }, new[] { 1 });
                    Vis(r, 0.4f, D - 2.9f, 0f); Vis(r, -2.6f, D - 2.9f, 0f);   // at the bar
                    Put(r, "VI_Crate", -W + 0.6f, -D + 0.7f, 0f); Put(r, "VI_Barrel", -W + 0.6f, -D + 1.6f, 0f);
                    break;
                case "market_inn":
                    // the Crown & Anchor: a carved bar and the keg rack behind it, long oak tables, the spit hearth
                    Put(r, "VI_AnchorBar", -1.5f, D - 2.0f, 180f);
                    Hang(r, "VI_AnchorKegRack", 0, -1.2f, true, 0.35f);
                    Fire(Hang(r, "VI_AnchorSpitHearth", 2, 1.6f, true, 0.55f), new Vector3(0f, 0.6f, 0.6f), FireSound.Size.Hearth, 8f);
                    Put(r, "VI_Rug", 4.4f, 1.6f, 90f, false);
                    Put(r, "VI_AnchorLongTable", -3.6f, -0.4f, 0f);
                    Put(r, "VI_Bench", -4.45f, -1.15f, 0f, false); Put(r, "VI_Bench", -2.75f, -1.15f, 0f, false);
                    Vis(r, -4.4f, 0.55f, 180f); Vis(r, -2.8f, 0.55f, 180f);
                    Put(r, "VI_AnchorLongTable", -3.8f, -3.1f, 0f);
                    Put(r, "VI_Bench", -4.65f, -2.35f, 180f, false); Put(r, "VI_Bench", -2.95f, -2.35f, 180f, false);
                    Vis(r, -4.6f, -4.05f, 0f);
                    Table(r, "VI_TableRound", "VI_Chair", 3.6f, -1.2f, 0f, 0.85f, 0.85f, new[] { 0, 2 }, new[] { 3 });
                    Table(r, "VI_TableRound", "VI_Chair", 2.6f, -3.4f, 15f, 0.85f, 0.85f, new[] { 1, 3 }, new[] { 2 });
                    Vis(r, 0.4f, D - 2.9f, 0f); Vis(r, -3.2f, D - 2.9f, 0f);
                    Put(r, "VI_Candelabrum", -W + 0.5f, 1.8f, 90f, false); Glow(r, -W + 0.5f, 1.6f, 1.8f);
                    Put(r, "VI_Barrel", 1.6f, D - 0.6f, 0f); Put(r, "VI_Barrel", 2.4f, D - 0.6f, 25f);
                    break;
                case "guild_inn":
                    // the Broken Blade: an iron-bound bar, trophies and weapons on the walls, the arm-wrestling table
                    Put(r, "VI_BladeBar", -1.5f, D - 2.0f, 180f);
                    Hang(r, "VI_Shelf", 0, -1.5f, true, 0.2f);
                    Hang(r, "VI_BladeTrophy", 0, 2.6f); Hang(r, "VI_BladeTrophy", 2, -0.9f);
                    Hang(r, "VI_BladeWeaponRack", 1, 0f); Hang(r, "VI_BladeNoticeBoard", 2, 1.6f);
                    Put(r, "VI_BladeArmTable", 1.6f, -0.6f, 0f);
                    Put(r, "VI_Stool", 1.6f, -1.25f, 0f, false); Put(r, "VI_Stool", 1.6f, 0.05f, 180f, false);
                    Vis(r, 2.6f, -0.6f, 270f); Vis(r, 0.6f, -0.2f, 90f);   // the onlookers
                    Table(r, "VI_TableRound", "VI_Chair", -4.2f, -0.4f, 0f, 0.85f, 0.85f, new[] { 0, 3 }, new[] { 1 });
                    Table(r, "VI_TableRound", "VI_Chair", 4.6f, -2.6f, 0f, 0.85f, 0.85f, new[] { 0, 2 }, new[] { 1 });
                    Table(r, "VI_TableRound", "VI_Chair", -4.4f, -3.3f, 10f, 0.85f, 0.85f, new[] { 1 }, new[] { 3 });
                    Vis(r, 0.4f, D - 2.9f, 0f);
                    Hang(r, "VI_WallLamp", 2, -2.4f); Hang(r, "VI_WallLamp", 0, 3.9f);
                    Glow(r, W - 0.4f, 2.1f, -2.4f); Glow(r, 3.9f, 2.1f, D - 0.4f);
                    Put(r, "VI_Barrel", 1.6f, D - 0.6f, 0f); Put(r, "VI_Crate", 2.6f, D - 0.6f, 12f);
                    break;
                case "grand_hotel":
                    // the Sovereign: the gilded desk and the keys, Aurelian Vane on the wall, velvet by the windows, the chandelier
                    Put(r, "VI_HotelDesk", -W + 3.2f, D - 2.0f, 180f);
                    Hang(r, "VI_HotelKeyBoard", 0, -W + 3.2f);
                    Hang(r, "VI_HotelPortrait", 0, 2.0f);
                    Put(r, "VI_HotelChandelier", 0f, 0.2f, 0f, false, 2.9f); Glow(r, 0f, 2.7f, 0.2f, 9f, 3f);
                    Put(r, "VI_Rug", 0f, 0.2f, 0f, false); Put(r, "VI_Rug", 5.2f, 0.4f, 90f, false);
                    Put(r, "VI_HotelSofa", W - 0.8f, 0.4f, 270f);
                    Put(r, "VI_HotelArmchair", 4.4f, 1.8f, 135f); Put(r, "VI_HotelArmchair", 4.4f, -1.0f, 45f);
                    Put(r, "VI_HotelSideTable", 5.4f, 0.4f, 0f);
                    Vis(r, 4.2f, 0.4f, 90f);
                    Table(r, "VI_TableRound", "VI_HotelArmchair", -2.0f, 0.2f, 0f, 0.95f, 0.95f, new[] { 2, 3 }, new int[0]);
                    Table(r, "VI_TableRound", "VI_Chair", -2.8f, -3.4f, 0f, 0.85f, 0.85f, new[] { 0, 1 }, new[] { 3 });
                    Table(r, "VI_TableRound", "VI_Chair", 2.6f, -3.4f, 0f, 0.85f, 0.85f, new[] { 0, 1 }, new[] { 2 });
                    Vis(r, -W + 3.2f, D - 3.0f, 0f); Vis(r, -W + 4.6f, D - 3.2f, 330f);   // at the desk
                    foreach (var (px, pz) in new[] { (-W + 0.6f, -D + 0.6f), (W - 0.6f, -D + 0.6f), (W - 0.6f, D - 0.6f) }) Put(r, "VI_HotelPlant", px, pz, 0f);
                    Put(r, "VI_Candelabrum", -2.2f, D - 0.6f, 180f, false); Put(r, "VI_Candelabrum", 5.0f, D - 0.6f, 180f, false);
                    Glow(r, -2.2f, 1.6f, D - 0.6f); Glow(r, 5.0f, 1.6f, D - 0.6f);
                    break;
                case "flophouse":
                    // Rook's Rest: pallets in rows on the bare boards, the keeper's cage, the broken stove, a bucket under the leak
                    for (int i = 0; i < 4; i++)
                    {
                        float z = -1.3f + i * 1.1f;
                        Put(r, "VI_RestPallet", -W + 1.05f, z, 90f, false); Put(r, "VI_RestPallet", W - 1.05f, z, 270f, false);
                        Vis(r, -W + 2.3f, z, 270f); Vis(r, W - 2.3f, z, 90f);
                    }
                    Put(r, "VI_RestCage", 0f, D - 1.5f, 180f);
                    Put(r, "VI_RestStove", -W + 0.7f, D - 0.7f, 135f);
                    Put(r, "VI_RestBucket", 1.0f, 0.9f, 0f, false); Put(r, "VI_RestBucket", -1.2f, -0.2f, 50f, false);
                    Put(r, "VI_RestCrateTable", 0.4f, -0.4f, 10f);
                    Put(r, "VI_Stool", 0.4f, -1.15f, 0f, false);
                    Vis(r, 1.2f, D - 2.6f, 0f);   // paying for a pallet
                    Glow(r, 0.5f, 1.3f, D - 1.6f, 4f, 1.2f);
                    break;
                case "cathedral":
                    // the Cathedral of the Tides: the altar under the sea-glass window, the tide-bell, the shell font, pews
                    Put(r, "VI_CathAltar", 0f, D - 2.6f, 180f);
                    Put(r, "VI_CathTideBell", -4.6f, D - 2.2f, 180f);
                    Put(r, "VI_CathVotive", 4.6f, D - 2.4f, 180f); Glow(r, 4.6f, 1.2f, D - 2.4f, 4f, 2f);
                    Put(r, "VI_CathLectern", 2.6f, D - 5.2f, 200f);
                    Put(r, "VI_CathFont", 3.6f, -D + 4.0f, 0f);
                    for (int row = 0; row < 9; row++)
                    {
                        float z = D - 7.0f - row * 2.0f;
                        Put(r, "VI_CathPew", -3.1f, z, 0f); Put(r, "VI_CathPew", 3.1f, z, 0f);
                        if (row % 2 == 0) { Vis(r, -1.0f, z + 0.65f, 0f); Vis(r, 5.2f, z + 0.65f, 0f); }
                    }
                    Vis(r, 4.6f, D - 3.6f, 0f); Vis(r, 0.9f, D - 4.6f, 0f);   // at the candles, before the altar
                    Put(r, "VI_Candelabrum", -1.6f, D - 5.4f, 0f, false); Put(r, "VI_Candelabrum", 1.6f, D - 5.4f, 0f, false);
                    Glow(r, -1.6f, 1.7f, D - 5.4f); Glow(r, 1.6f, 1.7f, D - 5.4f); Glow(r, 0f, 1.8f, D - 3.0f, 5f, 2f);
                    break;
                case "cityhall":
                    // City Hall: the long counter with its grille, clerks' desks and ledgers behind, the queue, the notices
                    Put(r, "VI_HallCounter", -1.55f, 1.2f, 180f); Put(r, "VI_HallCounter", 1.55f, 1.2f, 180f);
                    Put(r, "VI_HallDesk", -5.6f, 2.9f, 180f); Put(r, "VI_HallDesk", 5.6f, 2.9f, 180f);
                    Put(r, "VI_Chair", -5.6f, 3.7f, 180f, false); Put(r, "VI_Chair", 5.6f, 3.7f, 180f, false);
                    Hang(r, "VI_HallLedgers", 0, -2.3f, true, 0.25f); Hang(r, "VI_HallLedgers", 0, 2.3f, true, 0.25f);
                    Hang(r, "VI_HallNotices", 1, 0.8f);
                    Put(r, "VI_HallQueue", -0.2f, -0.9f, 90f, false);
                    for (int i = 0; i < 4; i++) Vis(r, -0.9f, 0.3f - i * 0.8f, 0f);
                    Vis(r, -W + 1.0f, 0.8f, 270f);   // reading the notices
                    Put(r, "VI_Bench", W - 0.45f, -1.6f, 270f, false); Put(r, "VI_Bench", W - 0.45f, 0.6f, 270f, false); Put(r, "VI_Bench", -W + 0.45f, -2.8f, 90f, false);
                    Put(r, "VI_Rug", 0f, -2.6f, 0f, false);
                    Put(r, "VI_Candelabrum", -3.6f, 2.6f, 180f, false); Put(r, "VI_Candelabrum", 3.6f, 2.6f, 180f, false);
                    Glow(r, -3.6f, 1.6f, 2.6f); Glow(r, 3.6f, 1.6f, 2.6f);
                    break;
                case "magistracy":
                    // the Magistracy: the raised bench under the scales, the dock, the witness stand, the scribe, the public
                    Put(r, "VI_CourtBench", 0f, D - 1.6f, 180f);
                    Put(r, "VI_CourtDock", 5.6f, 0.6f, 0f);
                    Put(r, "VI_CourtWitness", -4.8f, 1.8f, 90f);
                    Put(r, "VI_CourtScribeDesk", -W + 2.3f, 0.6f, 270f);
                    for (int row = 0; row < 3; row++)
                        for (int sx = -1; sx <= 1; sx += 2)
                        {
                            float z = -1.2f - row * 1.6f;
                            Put(r, "VI_CourtPublicBench", sx * 4.2f, z, 0f);
                            Vis(r, sx * 4.2f + sx * 1.9f, z + 0.1f, 0f);
                        }
                    Vis(r, -2.2f, 0.4f, 0f);   // an advocate before the bench
                    Put(r, "VI_Candelabrum", -2.9f, D - 2.2f, 180f, false); Put(r, "VI_Candelabrum", 2.9f, D - 2.2f, 180f, false);
                    Glow(r, -2.9f, 1.6f, D - 2.2f); Glow(r, 2.9f, 1.6f, D - 2.2f);
                    break;
                case "warehouses":
                    // the harbour warehouses: stacks, sacks, the hoist, the tally desk, rope, a cart
                    Put(r, "VI_StoreHoist", -6.0f, 1.2f, 0f);
                    Put(r, "VI_StoreTally", 4.0f, 2.9f, 180f);
                    Put(r, "VI_StoreCrates", -10.0f, 3.2f, 0f); Put(r, "VI_StoreCrates", 9.4f, 3.0f, 180f); Put(r, "VI_StoreCrates", 5.6f, -3.0f, 10f);
                    Put(r, "VI_StoreSacks", -3.0f, 3.6f, 0f); Put(r, "VI_StoreSacks", 9.6f, -2.6f, 90f); Put(r, "VI_StoreSacks", -9.4f, -3.4f, 0f);
                    Put(r, "VI_StoreRope", 7.0f, 0.2f, 0f, false);
                    Put(r, "VI_StoreCart", -3.6f, -1.6f, 30f);
                    Put(r, "VI_Barrel", 10.8f, -0.2f, 0f); Put(r, "VI_Barrel", 11.3f, 0.6f, 30f); Put(r, "VI_Crate", 1.0f, 4.2f, 5f);
                    Vis(r, -5.0f, 0.2f, 270f); Vis(r, 4.0f, 2.0f, 0f); Vis(r, -2.2f, -0.4f, 210f); Vis(r, 8.6f, 1.0f, 60f); Vis(r, -8.2f, 1.8f, 300f);
                    Hang(r, "VI_WallLamp", 1, 0f); Hang(r, "VI_WallLamp", 2, 0f);
                    Glow(r, -W + 0.4f, 2.1f, 0f); Glow(r, W - 0.4f, 2.1f, 0f);
                    break;
                case "smithy":
                    // the smithy: the forge and its bellows, the anvil, the quench trough, blades and horseshoes, the wheel
                    Fire(Hang(r, "VI_SmithForge", 0, 0f, true, 0.65f), new Vector3(0f, 1.2f, 0.4f), FireSound.Size.Brazier, 7f);
                    Put(r, "VI_SmithAnvil", 1.2f, 0.9f, 0f);
                    Put(r, "VI_SmithQuench", 3.0f, D - 0.8f, 180f);
                    Put(r, "VI_SmithGrindstone", -3.6f, -0.2f, 90f);
                    Hang(r, "VI_SmithBladeRack", 2, 0.2f); Hang(r, "VI_SmithShoeRack", 1, -1.5f);
                    Put(r, "VI_Crate", W - 0.6f, -D + 2.8f, 15f); Put(r, "VI_Barrel", -W + 0.6f, D - 0.6f, 0f);
                    Put(r, "VI_Table", -2.4f, 2.2f, 0f); Put(r, "VI_Crate", -W + 0.6f, 1.6f, 30f); Put(r, "VI_Stool", -2.4f, 1.3f, 0f, false);   // the bench for the small work
                    Vis(r, 2.4f, -1.2f, 330f); Vis(r, -1.4f, -1.6f, 20f);
                    break;
                case "bones":
                    // Bones: a low cellar, the boss's counter in the corner, two tables of the house and the corner table you can rent
                    Put(r, "VI_BonesCounter", W - 1.6f, D - 1.3f, 180f);
                    DiceTable(r, -3.0f, 1.6f, false, "beggar", "Old Coll");
                    DiceTable(r, 1.8f, 0.4f, false, "rogue_f", "Two-Thumbs Tilly");
                    DiceTable(r, -3.4f, -2.6f, true, null, null);
                    Put(r, "VI_Barrel", W - 0.6f, -D + 2.6f, 0f); Put(r, "VI_Barrel", W - 0.6f, -D + 1.8f, 30f); Put(r, "VI_Crate", W - 1.5f, -D + 2.2f, 10f);
                    Put(r, "VI_Bench", -W + 0.45f, 3.0f - 3.4f, 90f, false);
                    Hang(r, "VI_WallLamp", 0, -1.0f); Hang(r, "VI_WallLamp", 1, 0.5f); Hang(r, "VI_WallLamp", 2, 2.0f);
                    Glow(r, -1.0f, 2.1f, D - 0.4f, 6f, 2f); Glow(r, -W + 0.4f, 2.1f, 0.5f, 6f, 2f); Glow(r, W - 0.4f, 2.1f, 2.0f, 6f, 2f);
                    Put(r, "VI_Candelabrum", 0f, D - 0.6f, 180f, false); Glow(r, 0f, 1.6f, D - 0.6f, 4f, 1.6f);
                    Vis(r, -4.4f, 1.6f, 90f); Vis(r, -1.6f, 1.6f, 270f); Vis(r, 0.4f, 0.4f, 90f); Vis(r, 3.2f, 0.4f, 270f); Vis(r, W - 2.6f, D - 2.4f, 0f);
                    break;
                case "guild":
                    // the Adventurers' Guild: the registration desk, the great quest board, rank banners (the shell), the map
                    // table, the trophy wall, long tables for parties, a lounge corner
                    Put(r, "VI_GuildDesk", 0f, D - 2.0f, 180f);
                    var board = Hang(r, "VI_GuildBoard", 0, -9.0f, true, 0.2f);
                    if (board != null)
                    {
                        // the job board, here in the hall where Odile sends you (the user, 2026-11-01)
                        var click = new GameObject("Job Board"); click.transform.SetParent(r.t, false); click.layer = Layers.Interactable;
                        click.transform.position = r.c + new Vector3(-9.0f, 0f, D - 0.7f);
                        var cc = click.AddComponent<BoxCollider>(); cc.size = new Vector3(3.6f, 2.8f, 0.6f); cc.center = new Vector3(0f, 1.4f, 0f);
                        click.AddComponent<GuildBoard>();
                    }
                    Vis(r, -9.6f, D - 1.8f, 0f); Vis(r, -8.2f, D - 1.9f, 0f);
                    Hang(r, "VI_GuildTrophyWall", 0, 9.0f);
                    Put(r, "VI_GuildMapTable", 0f, 1.6f, 0f);
                    Vis(r, 0f, 0.4f, 0f); Vis(r, 1.6f, 1.6f, 270f);
                    for (int i = 0; i < 2; i++)
                    {
                        float z = 0.8f - i * 3.6f;
                        Put(r, "VI_Table", -7.0f, z, 0f); Put(r, "VI_Bench", -7.0f, z - 0.75f, 0f, false); Put(r, "VI_Bench", -7.0f, z + 0.75f, 180f, false);
                        Vis(r, -8.6f, z, 90f);
                        Table(r, "VI_TableRound", "VI_Chair", 7.4f, z, 0f, 0.85f, 0.85f, new[] { 0, 1, 3 }, new[] { 2 });
                    }
                    // more room for parties nearer the door, benches and the hall's stores along the east wall
                    Put(r, "VI_Table", -7.0f, -6.2f, 0f); Put(r, "VI_Bench", -7.0f, -6.95f, 0f, false); Put(r, "VI_Bench", -7.0f, -5.45f, 180f, false);
                    Table(r, "VI_TableRound", "VI_Chair", 7.4f, -6.2f, 0f, 0.85f, 0.85f, new[] { 0, 2 }, new[] { 1 });
                    Table(r, "VI_TableRound", "VI_Chair", -3.2f, -2.6f, 0f, 0.85f, 0.85f, new[] { 0, 2 }, new[] { 3 });
                    Put(r, "VI_Bench", W - 0.45f, -2.0f, 270f, false); Put(r, "VI_Bench", W - 0.45f, 1.4f, 270f, false);
                    Put(r, "VI_Barrel", W - 0.6f, D - 0.6f, 0f); Put(r, "VI_Barrel", W - 1.4f, D - 0.6f, 30f); Put(r, "VI_Crate", W - 0.6f, D - 1.6f, 10f);
                    Put(r, "VI_Rug", 0f, -4.6f, 0f, false);
                    // the lounge: armchairs round a small table on a rug, the shelves along the west wall
                    Put(r, "VI_Rug", -W + 2.6f, 3.6f, 90f, false);
                    Put(r, "VI_TableRound", -W + 2.6f, 3.6f, 0f);
                    Put(r, "VI_GuildArmchair", -W + 1.4f, 4.4f, 120f); Put(r, "VI_GuildArmchair", -W + 3.6f, 4.8f, 215f); Put(r, "VI_GuildArmchair", -W + 1.6f, 2.4f, 60f);
                    Hang(r, "VI_Shelf", 1, 0.4f, true, 0.2f); Hang(r, "VI_Shelf", 1, -1.2f, true, 0.2f);
                    Put(r, "VI_Candelabrum", -3.0f, D - 1.4f, 180f, false); Put(r, "VI_Candelabrum", 3.0f, D - 1.4f, 180f, false);
                    Glow(r, -3.0f, 1.6f, D - 1.4f); Glow(r, 3.0f, 1.6f, D - 1.4f); Glow(r, -W + 2.6f, 1.4f, 3.6f, 4f, 1.4f);
                    break;
            }
        }
    }
}
