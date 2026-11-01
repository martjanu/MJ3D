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
    /// scene, <c>VellmarkInteriors</c>, a room per building laid out far apart, furnished from the Saltreach furniture
    /// set (Blender) by what the place is — an inn's counter, tables and hearth, the Cathedral's pews and altar, City
    /// Hall's desks and shelves, the warehouses' stacks... Each room's door (a <see cref="Doorway"/>) goes back out
    /// to the building's own door in the city; <see cref="AddDoors"/> puts the matching doors on the city side (run by
    /// the Vellmark builder, or from the menu on the open Vellmark). Safe to run again.
    /// </summary>
    public static class VellmarkInteriorsBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/Chapter5 Vellmark/VellmarkInteriors.unity";
        const string Furn = "Assets/_Game/Art/Saltreach/Furniture/", Salt = "Assets/_Game/Art/Saltreach/", Mats = "Assets/_Game/Materials/City/";
        const float WallH = 4.6f, WallT = 0.3f, DoorW = 2.4f, DoorH = 3.1f, Spacing = 80f;

        enum Kind { Inn, Hotel, Flophouse, Cathedral, Hall, Court, Warehouse, Smithy, Guild }

        struct Spec { public string id; public Kind kind; public float w, d; public string floor, wall; }

        /// <summary>The rooms: the landmark they belong to, what kind of place, the floor's size inside (x by z).</summary>
        static readonly Spec[] Specs =
        {
            new Spec { id = "harbour_inn", kind = Kind.Inn, w = 14f, d = 10f, floor = "VM Planks", wall = "VM Planks Dark" },
            new Spec { id = "market_inn", kind = Kind.Inn, w = 14f, d = 10f, floor = "VM Planks", wall = "VM Brick" },
            new Spec { id = "guild_inn", kind = Kind.Inn, w = 14f, d = 10f, floor = "VM Planks Dark", wall = "VM Brick Dark" },
            new Spec { id = "grand_hotel", kind = Kind.Hotel, w = 16f, d = 12f, floor = "VM Planks", wall = "VM Trim" },
            new Spec { id = "flophouse", kind = Kind.Flophouse, w = 10f, d = 8f, floor = "VM Planks Dark", wall = "VM Planks Dark" },
            new Spec { id = "cathedral", kind = Kind.Cathedral, w = 14f, d = 28f, floor = "VM Stone", wall = "VM Stone" },
            new Spec { id = "cityhall", kind = Kind.Hall, w = 18f, d = 10f, floor = "VM Stone", wall = "VM Trim" },
            new Spec { id = "magistracy", kind = Kind.Court, w = 20f, d = 12f, floor = "VM Stone", wall = "VM Stone" },
            new Spec { id = "warehouses", kind = Kind.Warehouse, w = 24f, d = 10f, floor = "VM Planks Dark", wall = "VM Stone Dark" },
            new Spec { id = "smithy", kind = Kind.Smithy, w = 10f, d = 8f, floor = "VM Stone Dark", wall = "VM Brick Dark" },
            new Spec { id = "guild", kind = Kind.Guild, w = 26f, d = 18f, floor = "VM Planks", wall = "VM Stone" },   // room to move (the user: a click kept catching the door)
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
            public Spec spec; public Transform t; public Vector3 c; public System.Random rng;
            public readonly List<Rect> taken = new List<Rect>();
            public float HalfW => spec.w / 2f; public float HalfD => spec.d / 2f;
        }

        static Material M(string name) => AssetDatabase.LoadAssetAtPath<Material>(Mats + name + ".mat");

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

        /// <summary>Floor, four walls (the door in the south one), lights, the way back out, the arrival spot.</summary>
        static void Shell(Room r)
        {
            var s = r.spec; var t = r.t; var floorM = M(s.floor); var wallM = M(s.wall); var trimM = M("VM Trim"); var doorM = M("VM Door");
            var floor = BuilderUtil.Shape(PrimitiveType.Cube, "Floor", t, r.c + new Vector3(0f, -0.1f, 0f), new Vector3(s.w + WallT * 2f, 0.2f, s.d + WallT * 2f), floorM, true);
            floor.layer = Layers.Ground;
            var walls = new List<Renderer>(); var normals = new List<Vector3>();
            void Wall(string name, Vector3 at, Vector3 size, Vector3 normal)
            {
                var g = BuilderUtil.Shape(PrimitiveType.Cube, name, t, r.c + at, size, wallM, true); g.layer = Layers.Wall;
                walls.Add(g.GetComponent<Renderer>()); normals.Add(normal);
            }
            float hw = s.w / 2f + WallT / 2f, hd = s.d / 2f + WallT / 2f;
            Wall("Wall N", new Vector3(0f, WallH / 2f, hd), new Vector3(s.w + WallT * 2f, WallH, WallT), Vector3.forward);
            Wall("Wall W", new Vector3(-hw, WallH / 2f, 0f), new Vector3(WallT, WallH, s.d), Vector3.left);
            Wall("Wall E", new Vector3(hw, WallH / 2f, 0f), new Vector3(WallT, WallH, s.d), Vector3.right);
            float side = (s.w + WallT * 2f - DoorW) / 2f;
            Wall("Wall S1", new Vector3(-(DoorW / 2f + side / 2f), WallH / 2f, -hd), new Vector3(side, WallH, WallT), Vector3.back);
            Wall("Wall S2", new Vector3(DoorW / 2f + side / 2f, WallH / 2f, -hd), new Vector3(side, WallH, WallT), Vector3.back);
            Wall("Lintel", new Vector3(0f, DoorH + (WallH - DoorH) / 2f, -hd), new Vector3(DoorW, WallH - DoorH, WallT), Vector3.back);
            // a skirting of trim round the room
            BuilderUtil.Shape(PrimitiveType.Cube, "Skirting", t, r.c + new Vector3(0f, 0.08f, hd - WallT / 2f - 0.03f), new Vector3(s.w, 0.16f, 0.06f), trimM, false);
            // the door: shut in its frame, a click takes you out
            var leaf = BuilderUtil.Shape(PrimitiveType.Cube, "Door Leaf", t, r.c + new Vector3(0f, DoorH / 2f, -hd), new Vector3(DoorW, DoorH, 0.12f), doorM, true); leaf.layer = Layers.Wall;
            var exit = new GameObject("Way Out"); exit.transform.SetParent(t, false); exit.layer = Layers.Interactable;
            // a flat mat on the threshold beyond the door, not a box in the room: a box there caught every click on the floor
            // near the door (the camera's ray passes through it on its way down); only a click right on the door leaves
            exit.transform.position = r.c + new Vector3(0f, 0f, -hd - 0.75f);
            var bc = exit.AddComponent<BoxCollider>(); bc.size = new Vector3(DoorW, 0.12f, 1.2f); bc.center = new Vector3(0f, 0.06f, 0f);
            var dw = exit.AddComponent<Doorway>(); dw.kind = Doorway.Kind.Travel; dw.range = 3.2f; dw.exactClickOnly = true;
            BuilderUtil.Shape(PrimitiveType.Cube, "Threshold", t, r.c + new Vector3(0f, 0.02f, -hd - 0.75f), new Vector3(DoorW, 0.04f, 1.2f), M("VM Stone Dark"), false);
            dw.targetScene = GameSession.VellmarkScene; dw.arrivalId = VellmarkInteriors.OutArrival(s.id);
            var sp = new GameObject("Spawn - " + VellmarkInteriors.InArrival(s.id)); sp.transform.SetParent(t, false);
            sp.transform.position = r.c + new Vector3(0f, 0f, -s.d / 2f + 1.6f); sp.AddComponent<SpawnPoint>().id = VellmarkInteriors.InArrival(s.id);
            r.taken.Add(new Rect(-DoorW / 2f - 0.6f, -s.d / 2f, DoorW + 1.2f, 2.6f));   // the way in stays clear
            // the walls between the camera and the room fade while you're inside
            var bi = t.gameObject.AddComponent<BuildingInterior>();
            bi.interiorSize = new Vector3(s.w, WallH, s.d); bi.walls = walls.ToArray(); bi.wallNormals = normals.ToArray(); bi.roof = new Renderer[0];
            // warm light: a lamp every ~6 m across the ceiling
            int nx = Mathf.Max(1, Mathf.RoundToInt(s.w / 7f)), nz = Mathf.Max(1, Mathf.RoundToInt(s.d / 7f));
            for (int ix = 0; ix < nx; ix++) for (int iz = 0; iz < nz; iz++)
            {
                var lg = new GameObject("Lamp Light"); lg.transform.SetParent(t, false);
                lg.transform.position = r.c + new Vector3(-s.w / 2f + s.w * (ix + 0.5f) / nx, WallH - 0.8f, -s.d / 2f + s.d * (iz + 0.5f) / nz);
                var li = lg.AddComponent<Light>(); li.type = LightType.Point; li.range = 12f; li.intensity = 4f; li.color = new Color(1f, 0.8f, 0.55f); li.shadows = LightShadows.None;
            }
        }

        // ---------------------------------------------------------------- placing pieces

        /// <summary>A piece from the furniture set at room-local (x, z), turned (its front faces +z at yaw 0).
        /// Solid pieces block walking (and nobody walks on their tops).</summary>
        static GameObject Put(Room r, string name, float x, float z, float yaw, bool solid = true, float y = 0f)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Furn + name + ".fbx") ?? AssetDatabase.LoadAssetAtPath<GameObject>(Salt + name + ".fbx")
                      ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Props/Vellmark/" + name + ".fbx");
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
            col.center = go.transform.InverseTransformPoint(b.center);
            var ls = go.transform.InverseTransformVector(b.size); col.size = new Vector3(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z));
            // nothing to stand on up there
            var top = new GameObject("No Top"); top.transform.SetParent(go.transform, true); top.layer = Layers.Ground;
            top.transform.position = new Vector3(b.center.x, (b.max.y + 0.4f) / 2f + 0.2f, b.center.z); top.transform.rotation = Quaternion.identity;
            var v = top.AddComponent<NavMeshModifierVolume>(); v.center = Vector3.zero; v.size = new Vector3(b.size.x + 0.2f, b.max.y + 1f, b.size.z + 0.2f);
            v.area = UnityEngine.AI.NavMesh.GetAreaFromName("Not Walkable");
            return go;
        }

        static void Spot(Room r, string id, float x, float z, float yaw)
        {
            var go = new GameObject("Spot " + id); go.transform.SetParent(r.t, false);
            go.transform.position = r.c + new Vector3(x, 0.05f, z); go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.AddComponent<Npc.NpcSpot>().id = id;
        }

        // ---------------------------------------------------------------- the people inside

        static readonly List<Npc.NpcDefinition> folk = new List<Npc.NpcDefinition>();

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

        static void People(Room r)
        {
            float W = r.HalfW, D = r.HalfD;
            switch (r.spec.id)
            {
                case "harbour_inn":   // Hettie herself is the keeper (IndoorHosts)
                    Person(r, "gull_potboy", "Wat Mossley", "Pot-boy", "commoner_m", 1.6f, -1.1f, 200f, "clearing the tables");
                    Person(r, "gull_sailor", "Old Harker", "Sailor", "sailor", -3.1f, -1.9f, 40f, "nursing a drink");
                    break;
                case "market_inn":
                    Person(r, "anchor_keeper", "Agatha Brewer", "Landlady of the Crown & Anchor", "commoner_f", -1.5f, D - 1.15f, 180f, "behind the counter");
                    Person(r, "anchor_traveller", "Tobias Wynn", "Traveller", "merchant", 1.6f, -1.1f, 200f, "waiting for his supper");
                    break;
                case "guild_inn":
                    Person(r, "blade_keeper", "Grizel Hart", "Landlady of the Broken Blade", "warrior_f", -1.5f, D - 1.15f, 180f, "behind the counter");
                    Person(r, "blade_veteran", "Dunmore", "Retired Adventurer", "warrior_m", -3.1f, -1.9f, 40f, "telling old stories");
                    break;
                case "grand_hotel":
                    Person(r, "hotel_concierge", "Ellery Vance", "Concierge", "official", -W + 3.2f, D - 1.15f, 180f, "at the porter's desk");
                    Person(r, "hotel_guest", "Lady Imelda Crowe", "Guest", "noble_f", W - 3.6f, 0.3f, 270f, "warming her hands");
                    break;
                case "flophouse":
                    Person(r, "rest_keeper", "Mags", "Keeper of Rook's Rest", "beggar", 0.2f, D - 2.0f, 180f, "counting coppers");
                    Person(r, "rest_lodger", "Nob", "Lodger", "commoner_m", -0.6f, -1.4f, 20f, "between cots");
                    break;
                case "cathedral":
                    Person(r, "cath_acolyte", "Brother Anselm", "Acolyte", "priest", 0f, D - 1.0f, 180f, "tending the altar");
                    Person(r, "cath_widow", "Widow Faye", "Worshipper", "commoner_f", 0f, D - 9.5f, 0f, "at prayer");
                    break;
                case "cityhall":
                    Person(r, "hall_clerk", "Petronella Quayle", "Records Clerk", "official", 0f, 2.4f, 180f, "at the records");
                    Person(r, "hall_petitioner", "Hobart Stone", "Petitioner", "commoner_m", -W + 1.4f, -2.2f, 90f, "waiting his turn");
                    break;
                case "magistracy":
                    Person(r, "court_scribe", "Ottoline Marsh", "Court Scribe", "official", -W + 1.3f, 0.6f, 90f, "writing up the day's cases");
                    Person(r, "court_bailiff", "Bailiff Rorke", "Bailiff", "guard", 2.2f, D - 3.4f, 180f, "keeping order");
                    break;
                case "warehouses":
                    Person(r, "store_foreman", "Foreman Bruck", "Foreman", "warrior_b", -2.4f, 1.7f, 180f, "checking the tallies");
                    Person(r, "store_porter", "Jeb Corder", "Porter", "commoner_m", -2.4f, -1.6f, 0f, "shifting crates");
                    break;
                case "smithy":
                    Person(r, "smithy_apprentice", "Kit Ember", "Apprentice Smith", "smith", 0f, 0.2f, 0f, "minding the forge");
                    break;
                case "guild":
                    Spot(r, VellmarkInteriors.GuildDeskSpot, 0f, D - 1.15f, 180f);   // Odile Sparrow, behind the clerk's desk
                    Person(r, "guild_steward", "Old Brannagh", "Hall Steward", "official", -W + 1.6f, D - 2.6f, 120f, "keeping the hall");
                    Person(r, "guild_sella", "Sella Quickfoot", "Adventurer", "rogue_f", 6.0f, -1.0f, 270f, "between jobs");
                    Person(r, "guild_borin", "Borin Ash", "Adventurer", "warrior_b", 0.4f, -2.7f, 90f, "between jobs");
                    break;
            }
        }

        /// <summary>Against a wall, facing into the room: side 0 north, 1 west, 2 east. <paramref name="t"/> 0..1 along it.</summary>
        static GameObject AtWall(Room r, string name, int side, float t, float depth, bool solid = true)
        {
            float x, z, yaw;
            if (side == 0) { x = Mathf.Lerp(-r.HalfW + 1f, r.HalfW - 1f, t); z = r.HalfD - depth / 2f - 0.05f; yaw = 180f; }
            else if (side == 1) { x = -r.HalfW + depth / 2f + 0.05f; z = Mathf.Lerp(-r.HalfD + 2.4f, r.HalfD - 1f, t); yaw = 90f; }
            else { x = r.HalfW - depth / 2f - 0.05f; z = Mathf.Lerp(-r.HalfD + 2.4f, r.HalfD - 1f, t); yaw = 270f; }
            return Put(r, name, x, z, yaw, solid);
        }

        static void Painting(Room r, int side, float t)
        {
            float x, z, yaw;
            if (side == 0) { x = Mathf.Lerp(-r.HalfW + 1f, r.HalfW - 1f, t); z = r.HalfD - 0.04f; yaw = 180f; }
            else if (side == 1) { x = -r.HalfW + 0.04f; z = Mathf.Lerp(-r.HalfD + 1f, r.HalfD - 1f, t); yaw = 90f; }
            else { x = r.HalfW - 0.04f; z = Mathf.Lerp(-r.HalfD + 1f, r.HalfD - 1f, t); yaw = 270f; }
            var g = Put(r, "SR_Painting", x, z, yaw, false, 1.7f);
            if (g != null) r.taken.RemoveAt(r.taken.Count - 1);   // on the wall, off the floor
        }

        static void TableSet(Room r, string table, float x, float z, float yaw, int chairs)
        {
            Put(r, table, x, z, yaw);
            bool round = table == "SR_TableRound";
            float ox = round ? 0.9f : 1.15f, oz = round ? 0.9f : 0.8f;
            var seats = new[] { (0f, -oz, 0f), (0f, oz, 180f), (-ox, 0f, 90f), (ox, 0f, 270f) };
            for (int i = 0; i < Mathf.Min(chairs, 4); i++)
            {
                var q = Quaternion.Euler(0f, yaw, 0f) * new Vector3(seats[i].Item1, 0f, seats[i].Item2);
                Put(r, "SR_Chair", x + q.x, z + q.z, yaw + seats[i].Item3 + r.rng.Next(-10, 10), false);
            }
        }

        static void Hearth(Room r, int side, float t)
        {
            var fp = AtWall(r, "SR_Fireplace", side, t, 0.7f);
            if (fp == null) return;
            FireSound.Add(fp, FireSound.Size.Hearth);
            var lg = new GameObject("Hearth Light"); lg.transform.SetParent(fp.transform, false); lg.transform.localPosition = new Vector3(0f, 0.6f, 0.6f);
            var li = lg.AddComponent<Light>(); li.type = LightType.Point; li.range = 7f; li.intensity = 4f; li.color = new Color(1f, 0.55f, 0.25f); li.shadows = LightShadows.None;
        }

        // ---------------------------------------------------------------- what each place holds

        static void Furnish(Room r)
        {
            float W = r.HalfW, D = r.HalfD;
            switch (r.spec.kind)
            {
                case Kind.Inn:
                    // the counter at the back, the drink behind it, tables in the room, the hearth on one side
                    Put(r, "SR_Counter", -1.5f, D - 2.0f, 180f);
                    if (r.spec.id == "harbour_inn") Spot(r, VellmarkInteriors.InnCounterSpot, -1.5f, D - 1.15f, 180f);   // Hettie, behind it
                    AtWall(r, "SR_WineRack", 0, 0.12f, 0.4f); AtWall(r, "SR_WineRack", 0, 0.42f, 0.4f);
                    Put(r, "SR_Barrel", 1.6f, D - 0.7f, 0f); Put(r, "SR_Barrel", 2.6f, D - 0.7f, 30f); Put(r, "SR_Barrel", 2.1f, D - 1.6f, 70f);
                    for (int i = 0; i < 3; i++) Put(r, "SR_Stool", -3f + i * 1.1f, D - 3.0f, 0f, false);
                    Hearth(r, 2, 0.55f);
                    TableSet(r, "SR_TableRound", -W + 2.6f, -0.6f, 0f, 4); TableSet(r, "SR_TableRound", 0.4f, -0.4f, 20f, 3);
                    TableSet(r, "SR_Table", 3.4f, -2.4f, 90f, 4); TableSet(r, "SR_TableRound", -W + 2.6f, -3.0f, 0f, 3);
                    AtWall(r, "SR_Bench", 1, 0.55f, 0.35f);
                    Painting(r, 1, 0.8f); Painting(r, 0, 0.85f);
                    Put(r, "SR_CoatRack", -W + 0.6f, -D + 0.6f, 0f, false);
                    break;
                case Kind.Hotel:
                    Put(r, "SR_Counter", -W + 3.2f, D - 2.0f, 180f);   // the porter's desk
                    AtWall(r, "SR_Bookcase", 0, 0.05f, 0.4f); AtWall(r, "SR_Shelf", 0, 0.3f, 0.35f);
                    Put(r, "SR_Rug", 0f, 0.4f, 0f, false); Put(r, "SR_Rug", 4.5f, -2.5f, 90f, false);
                    Hearth(r, 2, 0.6f);
                    Put(r, "SR_RockingChair", W - 2.4f, 1.4f, 240f); Put(r, "SR_RockingChair", W - 2.4f, -0.8f, 300f);
                    TableSet(r, "SR_TableRound", -1.6f, 0.2f, 0f, 3); TableSet(r, "SR_TableRound", 1.8f, -2.6f, 0f, 3);
                    TableSet(r, "SR_TableRound", -W + 2.4f, -2.8f, 0f, 2);
                    AtWall(r, "SR_Dresser", 1, 0.7f, 0.5f);
                    Put(r, "SR_CoatRack", W - 0.6f, -D + 0.7f, 0f, false);
                    Painting(r, 0, 0.6f); Painting(r, 0, 0.9f); Painting(r, 1, 0.35f); Painting(r, 2, 0.15f);
                    break;
                case Kind.Flophouse:
                    // cots along both walls, a washstand, the lodgers' sacks
                    for (int i = 0; i < 3; i++) { AtWall(r, "SR_SmallBed", 1, 0.15f + i * 0.35f, 2f); AtWall(r, "SR_SmallBed", 2, 0.15f + i * 0.35f, 2f); }
                    AtWall(r, "SR_Washstand", 0, 0.5f, 0.45f);
                    Put(r, "SR_Stool", -0.6f, 0.4f, 0f, false); Put(r, "SR_Stool", 0.8f, -0.6f, 40f, false);
                    Put(r, "SR_Sacks", 0.2f, D - 1.0f, 15f, false); Put(r, "SR_Barrel", -W + 3.4f, D - 0.7f, 0f);
                    break;
                case Kind.Cathedral:
                    // the altar at the far end on its rug, pews in two blocks down a middle aisle, shelves of books
                    Put(r, "SR_Rug", 0f, D - 4.0f, 0f, false);
                    Put(r, "SR_Table", 0f, D - 2.2f, 180f);
                    for (int row = 0; row < 7; row++)
                        for (int sideX = -1; sideX <= 1; sideX += 2)
                            Put(r, "SR_Pew", sideX * 3.4f, D - 6.5f - row * 2.2f, 0f);
                    AtWall(r, "SR_Bookcase", 1, 0.85f, 0.4f); AtWall(r, "SR_Bookcase", 2, 0.85f, 0.4f);
                    Painting(r, 0, 0.15f); Painting(r, 0, 0.85f);
                    break;
                case Kind.Hall:
                    // City Hall: clerks' desks, the records, a bench to wait on
                    for (int i = 0; i < 3; i++) { Put(r, "SR_Desk", -5f + i * 5f, 1.4f, 180f); Put(r, "SR_Chair", -5f + i * 5f, 2.3f, 180f, false); }
                    for (int i = 0; i < 5; i++) AtWall(r, i % 2 == 0 ? "SR_Bookcase" : "SR_Shelf", 0, 0.05f + i * 0.22f, 0.4f);
                    AtWall(r, "SR_Bench", 1, 0.3f, 0.35f); AtWall(r, "SR_Bench", 2, 0.3f, 0.35f);
                    Put(r, "SR_Rug", 0f, -1.6f, 0f, false);
                    Painting(r, 1, 0.8f); Painting(r, 2, 0.8f);
                    break;
                case Kind.Court:
                    // the Magistracy: the magistrate's long bench at the end, the clerks' desks, the public on pews
                    Put(r, "SR_Counter", -1.3f, D - 1.8f, 180f); Put(r, "SR_Counter", 1.3f, D - 1.8f, 180f);
                    Put(r, "SR_Chair", 0f, D - 0.9f, 180f, false);
                    Put(r, "SR_Desk", -W + 2.2f, 0.6f, 90f); Put(r, "SR_Desk", W - 2.2f, 0.6f, 270f);
                    for (int row = 0; row < 3; row++) for (int sideX = -1; sideX <= 1; sideX += 2) Put(r, "SR_Pew", sideX * 3.2f, -0.8f - row * 1.7f, 0f);
                    AtWall(r, "SR_Bookcase", 0, 0.05f, 0.4f); AtWall(r, "SR_Bookcase", 0, 0.95f, 0.4f);
                    Painting(r, 0, 0.5f);
                    break;
                case Kind.Warehouse:
                    // stacks in rows, an aisle down the middle to the door
                    for (int ix = 0; ix < 4; ix++)
                        for (int iz = 0; iz < 2; iz++)
                        {
                            float x = -W + 2f + ix * 2.6f + (ix >= 2 ? 6f : 0f), z = 0.5f + iz * 2.4f;
                            var kind = (ix + iz) % 3;
                            if (kind == 0) { Put(r, "SR_Crate", x, z, r.rng.Next(0, 4) * 90f); Put(r, "SR_Crate", x, z, r.rng.Next(-8, 8), false, 1.02f); }
                            else if (kind == 1) { Put(r, "SR_Barrel", x - 0.5f, z, 0f); Put(r, "SR_Barrel", x + 0.5f, z, 40f); }
                            else Put(r, "SR_Sacks", x, z, r.rng.Next(0, 360), false);
                        }
                    Put(r, "SR_PlankStack", -W + 2.2f, -D + 3.6f, 0f); Put(r, "SR_PlankStack", W - 2.2f, -D + 3.6f, 0f);
                    Put(r, "SR_Barrel_Fish", W - 1f, D - 0.8f, 0f); Put(r, "SR_CrateBroken", -W + 1.4f, D - 1.0f, 20f, false);
                    break;
                case Kind.Smithy:
                    // the forge (a stove, burning), the bench, quench water, stock
                    var forge = AtWall(r, "SR_Stove", 0, 0.3f, 0.7f);
                    if (forge != null) FireSound.Add(forge, FireSound.Size.Brazier);
                    AtWall(r, "SR_Workbench", 1, 0.55f, 0.8f); AtWall(r, "SR_Shelf", 2, 0.6f, 0.35f);
                    Put(r, "SR_Barrel", 1.6f, D - 0.8f, 0f); Put(r, "SR_Crate", W - 0.9f, -D + 3f, 15f); Put(r, "SR_Crate", W - 0.9f, -D + 3f, 30f, false, 1.02f);
                    break;
                case Kind.Guild:
                    // the clerk's long desk at the back, the job board, long tables for the parties, the guild's books
                    Put(r, "SR_Counter", -1.3f, D - 2.0f, 180f); Put(r, "SR_Counter", 1.3f, D - 2.0f, 180f);
                    // the job board, here in the hall where Odile sends you (the user, 2026-11-01: "I have to look at the
                    // board, but there's no board"): the same board as the one in the yard
                    var board = Put(r, "JobBoard", -W + 3.5f, D - 0.5f, 180f);
                    if (board != null)
                    {
                        var click = new GameObject("Job Board"); click.transform.SetParent(r.t, false); click.layer = Layers.Interactable;
                        click.transform.position = r.c + new Vector3(-W + 3.5f, 0f, D - 0.9f);
                        var cc = click.AddComponent<BoxCollider>(); cc.size = new Vector3(2.4f, 2.6f, 0.6f); cc.center = new Vector3(0f, 1.3f, 0f);
                        click.AddComponent<GuildBoard>();
                    }
                    for (int i = 0; i < 2; i++)
                    {
                        float z = -1.0f - i * 3.4f;
                        Put(r, "SR_Table", -3.6f, z, 0f); Put(r, "SR_Table", -1.9f, z, 0f);
                        Put(r, "SR_Bench", -2.75f, z - 0.75f, 0f, false); Put(r, "SR_Bench", -2.75f, z + 0.75f, 180f, false);
                        TableSet(r, "SR_TableRound", 3.8f, z, 0f, 3);
                    }
                    AtWall(r, "SR_Bookcase", 2, 0.75f, 0.4f); AtWall(r, "SR_Bookcase", 2, 0.95f, 0.4f);
                    Hearth(r, 1, 0.65f);
                    Painting(r, 0, 0.75f); Painting(r, 0, 0.95f);
                    break;
            }
        }
    }
}
