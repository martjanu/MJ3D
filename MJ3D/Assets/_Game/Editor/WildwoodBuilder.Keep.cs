using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Assault;
using Ashvale.City;
using Ashvale.Combat;
using Ashvale.Items;
using Ashvale.Stats;
using Ashvale.Throne;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter XII's Keep (build plan §2–§8): Scenes/Chapter12 Keep/Keep.unity — the gardens at dawn inside the Golden Wall
    /// (the avenue, the hedge maze and the chapel at the sides, the Keep's front with its balconies, the Great Doors), and
    /// the Keep inside: the Great Hall, then the four levels from the approved sheets (`Maps/Keep/plan_1`–`plan_5`), each
    /// built side by side and joined by stairs; Level 4 at 1.6× the sheet (the user, 2026-10-31). Off to one side, the
    /// history sets for her past. Also all of XII's data: items, enemies, the shadow bosses, the quest, the paymaster.
    /// Walls are Vellmark's city kit; furniture the approved kits (Keep, interiors, canopy); the Keep's own pieces
    /// (Resources/Keep/KP_*) replace stand-ins when approved. Menu "Ashvale/Chapter 12/Build Keep (scene)".
    /// </summary>
    public static partial class WildwoodBuilder
    {
        public const string KeepDir = "Assets/_Game/Scenes/Chapter12 Keep", KeepPath = KeepDir + "/Keep.unity";
        const string KeepEnemyDir = "Assets/_Game/Data/Enemies/Keep", KeepItemDir = "Assets/_Game/Data/Items/Keep", KeepLootDir = "Assets/_Game/Data/Loot/Keep";
        const float LevelStep = 220f, WallH = 5f, WallT = 0.7f, Door = 3f;
        static Material mKFloor, mKCarpet, mKGrass, mKGravel, mKHedge, mKDark;
        static CityKit kKit, kGold;

        static Vector3 L(int level) => new Vector3(level * LevelStep, 0f, 0f);

        [MenuItem("Ashvale/Chapter 12/Build Keep (scene)")]
        public static void BuildKeep()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Keep] stop play mode first"); return; }
            groundLayer = LayerMask.NameToLayer("Ground"); wallLayer = LayerMask.NameToLayer("Wall");
            interactLayer = LayerMask.NameToLayer("Interactable"); triggerLayer = LayerMask.NameToLayer("Trigger");
            if (!AssetDatabase.IsValidFolder(KeepDir)) AssetDatabase.CreateFolder("Assets/_Game/Scenes", "Chapter12 Keep");
            foreach (var (root, name) in new[] { ("Assets/_Game/Data/Enemies", "Keep"), ("Assets/_Game/Data/Items", "Keep"), ("Assets/_Game/Data/Loot", "Keep") })
                if (!AssetDatabase.IsValidFolder(root + "/" + name)) AssetDatabase.CreateFolder(root, name);
            KeepItems();
            KeepQuests();
            KeepShop();
            var foes = KeepFoes();
            AssetDatabase.SaveAssets();

            var scene = BuilderUtil.NewEmptyScene();
            CapitalShape.Bank = new MeshBank(KeepDir + "/Keep-Meshes");
            Lighting();
            RenderSettings.fog = true; RenderSettings.fogStartDistance = 50f; RenderSettings.fogEndDistance = 260f; RenderSettings.fogColor = new Color(0.62f, 0.6f, 0.62f);
            var dn = Object.FindFirstObjectByType<DayNightLighting>();
            if (dn != null) { var so = new SerializedObject(dn); so.FindProperty("fogStart").floatValue = 50f; so.FindProperty("fogEnd").floatValue = 260f; so.FindProperty("skyDusk").colorValue = new Color(0.92f, 0.66f, 0.5f); so.ApplyModifiedPropertiesWithoutUndo(); }
            KeepMaterials();
            kKit = CapitalShape.Kit(out kGold);

            var rootGo = new GameObject("The Keep");
            var mgr = rootGo.AddComponent<KeepManager>();
            var walk = new GameObject("Walkable").transform; walk.SetParent(rootGo.transform, false);
            var marks = new GameObject("Marks").transform; marks.SetParent(rootGo.transform, false);
            var enemyPrefab = AssetDatabase.LoadAssetAtPath<EnemyAI>("Assets/_Game/Prefabs/Enemy.prefab");
            mgr.enemyPrefab = enemyPrefab;
            mgr.arrive = new Transform[6];
            var stairs = new List<KeepPoint>();

            Gardens(walk, marks, mgr, foes, enemyPrefab);
            GreatHall(walk, marks, mgr, foes, enemyPrefab, stairs);
            WarLevel(walk, marks, mgr, foes, stairs);
            LawLevel(walk, marks, mgr, foes, stairs);
            MagicLevel(walk, marks, mgr, foes, stairs);
            ThroneLevel(walk, marks, mgr, foes, enemyPrefab);
            HistorySets(rootGo.transform, mgr);
            mgr.stairs = stairs.ToArray();

            // the spawn points the game travels to (each level's arrival; the gallery uses them too)
            string[] ids = { ThroneStory.ArriveGardens, ThroneStory.ArriveGreatHall, ThroneStory.ArriveWar, ThroneStory.ArriveLaw, ThroneStory.ArriveMagic, ThroneStory.ArriveThrone };
            for (int i = 0; i < ids.Length; i++) if (mgr.arrive[i] != null) Spawn(rootGo.transform, ids[i], mgr.arrive[i].position, mgr.arrive[i].eulerAngles.y);
            Spawn(rootGo.transform, "gallery_keep", mgr.arrive[0].position, 0f);

            // NavMesh over everything walkable
            var surface = walk.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << groundLayer) | (1 << wallLayer);
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            string nav = KeepDir + "/NavMesh-Keep.asset";
            AssetDatabase.DeleteAsset(nav);
            AssetDatabase.CreateAsset(surface.navMeshData, nav);

            ScenePacker.Pack(scene, KeepDir + "/Keep-Scatter.asset");
            EditorSceneManager.SaveScene(scene, KeepPath);
            CapitalShape.Bank = null;
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(sc => sc.path == KeepPath)) scenes.Add(new EditorBuildSettingsScene(KeepPath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Keep] scene built: " + KeepPath);
        }

        static void KeepMaterials()
        {
            const string dir = "Assets/_Game/Materials/Keep";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/_Game/Materials", "Keep");
            mKFloor = BuilderUtil.LitMaterial(dir + "/KP Flagstone.mat", new Color(0.62f, 0.58f, 0.52f), 0.2f);
            BuilderUtil.ApplyTextures(mKFloor, "Assets/_Game/Art/Textures/Town/Flagstone");
            mKDark = BuilderUtil.LitMaterial(dir + "/KP Dark Stone.mat", new Color(0.3f, 0.28f, 0.27f), 0.25f);
            BuilderUtil.ApplyTextures(mKDark, "Assets/_Game/Art/Textures/Town/Flagstone");
            mKCarpet = BuilderUtil.LitMaterial(dir + "/KP Carpet.mat", new Color(0.5f, 0.08f, 0.07f), 0.05f);
            mKGrass = BuilderUtil.LitMaterial(dir + "/KP Lawn.mat", new Color(0.42f, 0.6f, 0.3f), 0.05f);
            BuilderUtil.ApplyTextures(mKGrass, "Assets/_Game/Art/Textures/Town/Grass");
            mKGravel = BuilderUtil.LitMaterial(dir + "/KP Gravel.mat", new Color(0.72f, 0.68f, 0.6f), 0.08f);
            BuilderUtil.ApplyTextures(mKGravel, "Assets/_Game/Art/Textures/Town/Dirt");
            mKHedge = BuilderUtil.LitMaterial(dir + "/KP Hedge.mat", new Color(0.16f, 0.3f, 0.14f), 0.05f);
        }

        // ================================================================= shared pieces

        /// <summary>A floor of <paramref name="w"/> × <paramref name="d"/> metres (a textured plane, walkable).</summary>
        static GameObject Floor(Transform walk, string name, Vector3 c, float w, float d, Material m)
        {
            var g = BuilderUtil.Shape(PrimitiveType.Plane, name, walk, c, new Vector3(w / 10f, 1f, d / 10f), m, true, null, true);
            g.layer = groundLayer; g.isStatic = true;
            if (g.GetComponent<WorldTiling>() == null) g.AddComponent<WorldTiling>();
            return g;
        }

        /// <summary>A wall from a to b (the city kit's stone), with an optional door gap centred at <paramref name="gapAt"/>
        /// (0..1 along it; negative: none).</summary>
        static void Wall(Transform walk, Vector3 a, Vector3 b, float gapAt = -1f, float h = WallH, float gap = Door)
        {
            float len = Vector3.Distance(a, b);
            if (gapAt < 0f || len < gap + 0.5f) { var w = kKit.Embankment(walk, a, b, h, WallT); Wallify(w); return; }
            Vector3 dir = (b - a).normalized;
            Vector3 g0 = a + dir * Mathf.Max(0f, len * gapAt - gap / 2f), g1 = a + dir * Mathf.Min(len, len * gapAt + gap / 2f);
            if ((g0 - a).magnitude > 0.3f) Wallify(kKit.Embankment(walk, a, g0, h, WallT));
            if ((b - g1).magnitude > 0.3f) Wallify(kKit.Embankment(walk, g1, b, h, WallT));
        }

        static void Wallify(GameObject w)
        {
            if (w == null) return;
            foreach (var t in w.GetComponentsInChildren<Transform>()) { t.gameObject.layer = wallLayer; t.gameObject.isStatic = true; }
            if (w.GetComponent<OcclusionGroup>() == null) w.AddComponent<OcclusionGroup>();
        }

        /// <summary>A rectangular room: its floor and four walls, with doors on the sides named in <paramref name="doors"/>
        /// ("N", "S", "E", "W"; +Z is north), each in the middle of its side unless given as "N0.3" and so on.</summary>
        static void Room(Transform walk, string name, Vector3 c, float w, float d, Material floor, params string[] doors)
        {
            Floor(walk, name + " Floor", c, w, d, floor);
            float Gap(string side) { foreach (var s in doors) if (s.StartsWith(side)) return s.Length > 1 ? float.Parse(s.Substring(1), System.Globalization.CultureInfo.InvariantCulture) : 0.5f; return -1f; }
            Vector3 sw = c + new Vector3(-w / 2f, 0f, -d / 2f), se = c + new Vector3(w / 2f, 0f, -d / 2f), ne = c + new Vector3(w / 2f, 0f, d / 2f), nw = c + new Vector3(-w / 2f, 0f, d / 2f);
            Wall(walk, sw, se, Gap("S")); Wall(walk, se, ne, Gap("E")); Wall(walk, ne, nw, Gap("N")); Wall(walk, nw, sw, Gap("W"));
        }

        /// <summary>A model by path, its foot at <paramref name="at"/> (world), facing <paramref name="yaw"/>, scaled.</summary>
        static GameObject Model(string path, Transform parent, Vector3 at, float yaw, float scale = 1f, bool solid = false, Vector3 solidSize = default)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (src == null) { Debug.LogWarning("[Keep] missing model " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.position = at; go.transform.rotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = Vector3.one * scale;
            go.isStatic = true;
            if (solid) Solid(go, solidSize == default ? new Vector3(1f, 2f, 1f) : solidSize);
            return go;
        }

        const string KW = "Assets/_Game/Art/Resources/Keep/", AV = "Assets/_Game/Art/Props/Ashvale/Interiors/", CK = "Assets/_Game/Art/Resources/Canopy/";

        /// <summary>The Keep's own piece when approved (Resources/Keep/KP_*), else the given stand-in path.</summary>
        static string KP(string piece, string fallback) => AssetDatabase.LoadAssetAtPath<GameObject>(KW + piece + ".fbx") != null ? KW + piece + ".fbx" : fallback;

        static void Column(Transform walk, Vector3 at, float scale = 1f) => Model(KW + "KW_Column.fbx", walk, at, 0f, scale, true, new Vector3(1f, 6f, 1f));
        static void Banner(Transform walk, Vector3 at, float yaw) => Model(KW + "KW_Banner.fbx", walk, at, yaw);

        static void Brazier(Transform walk, Vector3 at)
        {
            Model(CK + "CK_Brazier.fbx", walk, at, 0f, 1f, true, new Vector3(0.8f, 1.2f, 0.8f));
            Ashvale.Canopy.CanopyFire.Add(walk, at + Vector3.up * 1.05f, 0.12f, 0.35f, false, true);
            var l = new GameObject("Brazier Light").AddComponent<Light>(); l.transform.SetParent(walk, false); l.transform.position = at + Vector3.up * 1.6f;
            l.type = LightType.Point; l.range = 9f; l.intensity = 2f; l.color = new Color(1f, 0.66f, 0.36f); l.shadows = LightShadows.None;
        }

        static void Lamp(Transform parent, Vector3 at, float range, float intensity, Color c)
        {
            var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(parent, false); l.transform.position = at;
            l.type = LightType.Point; l.range = range; l.intensity = intensity; l.color = c; l.shadows = LightShadows.None;
        }

        static KeepPoint Point(Transform parent, KeepPoint.Kind kind, Vector3 at, int toLevel = 0, string label = null)
        {
            var g = new GameObject(label ?? ("Keep Point: " + kind)); g.transform.SetParent(parent, false); g.transform.position = at;
            g.layer = interactLayer;
            var c = g.AddComponent<SphereCollider>(); c.radius = 1.1f; c.center = Vector3.up * 0.9f;
            var p = g.AddComponent<KeepPoint>(); p.kind = kind; p.toLevel = toLevel;
            return p;
        }

        /// <summary>Stairs up to the next level: the stair model and its use point.</summary>
        static KeepPoint StairsUp(Transform walk, Transform marks, Vector3 at, float yaw, int toLevel)
        {
            Model("Assets/_Game/Art/Kenney/MiniDungeon/stairs.fbx", walk, at, yaw, 2.2f);
            return Point(marks, KeepPoint.Kind.Stairs, at, toLevel, "Stairs up → " + ThroneStory.LevelNames[toLevel]);
        }

        // ================================================================= the gardens at dawn

        static void Gardens(Transform walk, Transform marks, KeepManager mgr, Dictionary<string, EnemyDefinition> foes, EnemyAI prefab)
        {
            Vector3 o = L(ThroneStory.Gardens);
            var g = new GameObject("Gardens").transform; g.SetParent(walk, false);
            Floor(g, "Lawn", o + new Vector3(0f, 0f, 30f), 140f, 150f, mKGrass);
            var outer = BuilderUtil.Shape(PrimitiveType.Plane, "Ring II beyond the wall", g, o + new Vector3(0f, -0.06f, 30f), new Vector3(60f, 1f, 60f), mKGravel, false, null, true);
            outer.isStatic = true;
            Strip(g, "The Avenue", o + new Vector3(0f, 0.02f, -42f), o + new Vector3(0f, 0.02f, 92f), 12f, mKGravel, false);
            // the Golden Wall behind (the gate the three came through) and round the gardens
            var gw = new GameObject("Golden Wall").transform; gw.SetParent(g, false);
            Wallify(kGold.WallSegment(gw, o + new Vector3(-70f, 0f, -44f), o + new Vector3(-7f, 0f, -44f), 11f, 3f));
            Wallify(kGold.WallSegment(gw, o + new Vector3(7f, 0f, -44f), o + new Vector3(70f, 0f, -44f), 11f, 3f));
            var gate = kGold.Gate(gw, o + new Vector3(0f, 0f, -44f), 0f, 6f, 12f); gate.name = "The Golden Gate";
            Wallify(kGold.WallSegment(gw, o + new Vector3(-70f, 0f, -44f), o + new Vector3(-70f, 0f, 104f), 11f, 3f));
            Wallify(kGold.WallSegment(gw, o + new Vector3(70f, 0f, -44f), o + new Vector3(70f, 0f, 104f), 11f, 3f));
            // the trees, fountains and statues along the avenue
            for (int i = 0; i < 9; i++)
                for (int s = -1; s <= 1; s += 2) kGold.Tree(g, o + new Vector3(s * 11f, 0f, -30f + i * 13f), 1.2f);
            kGold.Fountain(g, o + new Vector3(0f, 0f, 22f), 4f);
            for (int s = -1; s <= 1; s += 2) kGold.Plinth(g, o + new Vector3(s * 8f, 0f, 46f), 0f, 1.6f, 2.4f, "Statue Plinth");
            // the hedge maze (west) and the chapel (east)
            var maze = new GameObject("Hedge Maze").transform; maze.SetParent(g, false);
            Vector3 mz = o + new Vector3(-40f, 0f, 10f);
            for (int r = 0; r < 5; r++)
            {
                float z0 = -18f + r * 9f;
                Strip(maze, "Hedge " + r, mz + new Vector3(-16f, 0f, z0), mz + new Vector3(r % 2 == 0 ? 10f : -4f, 0f, z0), 1.2f, mKHedge, true);
            }
            foreach (Transform h in maze) { h.localScale = new Vector3(h.localScale.x, 2.4f, h.localScale.z); h.position += Vector3.up * 1.2f; h.gameObject.layer = wallLayer; }
            var chapel = kGold.Cathedral(g, o + new Vector3(42f, 0f, 6f), 270f, 14f, 20f); chapel.name = "The Chapel";
            Wallify(chapel);
            // the Keep's front: the facade, its balconies, the Great Doors
            Vector3 doors = o + new Vector3(0f, 0f, 95.6f);
            var keep = kGold.StoneHall(g, o + new Vector3(0f, 0f, 112f), 0f, 56f, 30f, 24f, true, "The Keep (front)", false);
            Wallify(keep);
            for (int s = -1; s <= 1; s += 2) { var t = kGold.Tower(g, o + new Vector3(s * 30f, 0f, 104f), 6f, 40f, true); Wallify(t); }
            var balconyRoot = new GameObject("Balconies").transform; balconyRoot.SetParent(marks, false);
            var shooters = new List<BalconyShooter>();
            foreach (var x in new[] { -20f, -10f, 10f, 20f })
            {
                var b = new GameObject("Balcony " + x).transform; b.SetParent(balconyRoot, false); b.position = o + new Vector3(x, 8.5f, 96.2f);
                shooters.Add(b.gameObject.AddComponent<BalconyShooter>());
                kGold.Plinth(g, o + new Vector3(x, 8.0f, 96.5f), 0f, 3f, 0.5f, "Balcony Ledge");
            }
            mgr.balconies = shooters.ToArray();
            mgr.greatDoors = Mark(marks, "Great Doors", doors, 0f);
            var whole = new GameObject("Great Doors (shut)"); whole.transform.SetParent(g, false); whole.transform.position = doors;
            var wm = AssetDatabase.LoadAssetAtPath<GameObject>(KW + "KP_GreatDoors.fbx");
            if (wm != null) { var w0 = (GameObject)PrefabUtility.InstantiatePrefab(wm, whole.transform); w0.transform.localPosition = Vector3.zero; w0.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); }
            else for (int s = -1; s <= 1; s += 2) { var leaf = Model("Assets/_Game/Art/Kenney/FantasyTown/wall-door.fbx", whole.transform, doors + new Vector3(s * 1.6f, 0f, 0f), 180f, 2.2f); if (leaf != null) leaf.transform.SetParent(whole.transform, true); }
            var block = new GameObject("Shut"); block.transform.SetParent(whole.transform, false); block.transform.localPosition = Vector3.up * 2.5f;
            block.layer = wallLayer; block.AddComponent<BoxCollider>().size = new Vector3(6.5f, 5f, 1f);
            block.AddComponent<NavMeshObstacle>().carving = true;
            var broken = new GameObject("Great Doors (smashed)"); broken.transform.SetParent(g, false); broken.transform.position = doors;
            var bm = AssetDatabase.LoadAssetAtPath<GameObject>(KW + "KP_GreatDoorsBroken.fbx");
            if (bm != null) { var b0 = (GameObject)PrefabUtility.InstantiatePrefab(bm, broken.transform); b0.transform.localPosition = Vector3.zero; b0.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); }
            else { Model("Assets/_Game/Art/Resources/CutsceneProps/CP_Debris_A.fbx", broken.transform, doors + new Vector3(-1.5f, 0f, -2f), 20f, 1.4f); Model("Assets/_Game/Art/Resources/CutsceneProps/CP_Debris_B.fbx", broken.transform, doors + new Vector3(1.8f, 0f, -1.4f), 140f, 1.4f); }
            broken.SetActive(false);
            mgr.doorsWhole = whole; mgr.doorsBroken = broken;
            mgr.arrive[ThroneStory.Gardens] = Mark(marks, "Arrive: the gardens", o + new Vector3(0f, 0f, -27f), 0f);
            mgr.captainAt = Mark(marks, "The Captain", doors + new Vector3(0f, 0f, -7f), 180f);
            mgr.guardCaptain = foes["captain"];
            // the Royal Guard on the avenue: three waves forming up toward the doors
            var waves = Waves(g, "The Avenue", prefab, new[]
            {
                W(new[] { foes["halberd"], foes["halberd"], foes["halberd"], foes["halberd"] }, "The Royal Guard closes ranks on the avenue!", new Vector3(-3f, 0f, 0f), new Vector3(3f, 0f, 0f), new Vector3(-3f, 0f, 3f), new Vector3(3f, 0f, 3f)),
                W(new[] { foes["halberd"], foes["halberd"], foes["halberd"], foes["sergeant"] }, "More of them out of the chapel and the maze!", new Vector3(-30f, 0f, 6f), new Vector3(30f, 0f, 2f), new Vector3(-28f, 0f, 12f), new Vector3(0f, 0f, 14f)),
                W(new[] { foes["halberd"], foes["halberd"], foes["halberd"], foes["halberd"], foes["sergeant"] }, "A last square of halberds before the doors.", new Vector3(-4f, 0f, 46f), new Vector3(4f, 0f, 46f), new Vector3(-4f, 0f, 50f), new Vector3(4f, 0f, 50f), new Vector3(0f, 0f, 52f)),
            });
            waves.transform.position = o + new Vector3(0f, 0f, 4f);
            mgr.avenue = waves;
            for (int i = 0; i < 6; i++) Lamp(g, o + new Vector3(i % 2 == 0 ? -7f : 7f, 4f, -30f + i * 22f), 12f, 0.7f, new Color(1f, 0.82f, 0.6f));
        }

        // ================================================================= the Great Hall

        static void GreatHall(Transform walk, Transform marks, KeepManager mgr, Dictionary<string, EnemyDefinition> foes, EnemyAI prefab, List<KeepPoint> stairs)
        {
            Vector3 o = L(ThroneStory.GreatHall);
            var g = new GameObject("Great Hall").transform; g.SetParent(walk, false);
            Room(g, "Great Hall", o, 30f, 44f, mKFloor, "S", "E0.35", "W0.65", "N");
            Strip(g, "Runner", o + new Vector3(0f, 0.02f, -21f), o + new Vector3(0f, 0.02f, 21f), 4f, mKCarpet, false);
            Room(g, "Guard Hall", o + new Vector3(-22f, 0f, -7f), 14f, 14f, mKDark, "E");
            Room(g, "Quarters", o + new Vector3(22f, 0f, -7f), 14f, 14f, mKDark, "W");
            for (int i = 0; i < 5; i++) for (int s = -1; s <= 1; s += 2) { Column(g, o + new Vector3(s * 9f, 0f, -16f + i * 8f), 1.3f); Banner(g, o + new Vector3(s * 14.6f, 2.4f, -16f + i * 8f), s < 0 ? 90f : -90f); }
            for (int s = -1; s <= 1; s += 2) { Brazier(g, o + new Vector3(s * 5f, 0f, -18f)); Brazier(g, o + new Vector3(s * 5f, 0f, 16f)); }
            // the Grand Staircase at the north end
            Model("Assets/_Game/Art/Kenney/MiniDungeon/stairs.fbx", g, o + new Vector3(0f, 0f, 20f), 0f, 3.4f);
            stairs.Add(Point(marks, KeepPoint.Kind.Stairs, o + new Vector3(0f, 0f, 19f), ThroneStory.War, "The Grand Staircase"));
            mgr.arrive[ThroneStory.GreatHall] = Mark(marks, "Arrive: the Great Hall", o + new Vector3(0f, 0f, -18f), 0f);
            var waves = Waves(g, "The Great Hall", prefab, new[]
            {
                W(new[] { foes["halberd"], foes["halberd"], foes["crossbow"], foes["crossbow"] }, "Out of the guard hall!", new Vector3(-22f, 0f, -7f), new Vector3(-20f, 0f, -4f), new Vector3(-22f, 0f, -10f), new Vector3(-18f, 0f, -7f)),
                W(new[] { foes["halberd"], foes["halberd"], foes["halberd"], foes["crossbow"] }, "Out of the quarters!", new Vector3(22f, 0f, -7f), new Vector3(20f, 0f, -4f), new Vector3(22f, 0f, -10f), new Vector3(18f, 0f, -7f)),
                W(new[] { foes["sergeant"], foes["halberd"], foes["halberd"], foes["crossbow"], foes["crossbow"] }, "Down the Grand Staircase — the hall's last guard.", new Vector3(0f, 0f, 14f), new Vector3(-3f, 0f, 12f), new Vector3(3f, 0f, 12f), new Vector3(-5f, 0f, 16f), new Vector3(5f, 0f, 16f)),
            });
            waves.transform.position = o;
            mgr.hallWaves = waves;
        }

        // ================================================================= Level 1, War (plan_2_war)

        static void WarLevel(Transform walk, Transform marks, KeepManager mgr, Dictionary<string, EnemyDefinition> foes, List<KeepPoint> stairs)
        {
            Vector3 o = L(ThroneStory.War);
            var g = new GameObject("Level 1 - War").transform; g.SetParent(walk, false);
            Room(g, "Landing", o + new Vector3(0f, 0f, 18f), 14f, 8f, mKFloor, "S");
            Room(g, "War Council", o + new Vector3(0f, 0f, 3f), 18f, 18f, mKFloor, "N", "S", "W", "E");
            Room(g, "Hall of Banners", o + new Vector3(-17f, 0f, 3f), 14f, 18f, mKFloor, "E");
            Room(g, "Elite Barracks", o + new Vector3(17f, 0f, 3f), 14f, 18f, mKDark, "W");
            Room(g, "Weapons Hall", o + new Vector3(0f, 0f, -12f), 18f, 10f, mKDark, "N", "S");
            // the council: the round table and stools (Chapter IX's approved pieces), a ring lamp, the campaign map
            Vector3 table = o + new Vector3(0f, 0f, 3f);
            Model(KW + "KW_Table.fbx", g, table, 0f, 1f, true, new Vector3(4.4f, 1f, 4.4f));
            for (int i = 0; i < 9; i++) { float a = i / 9f * Mathf.PI * 2f + 0.35f; Model(KW + "KW_Stool.fbx", g, table + new Vector3(Mathf.Sin(a) * 3.1f, 0f, Mathf.Cos(a) * 3.1f), a * Mathf.Rad2Deg); }
            Model(KW + "KW_RingLamp.fbx", g, table + Vector3.up * 4.2f, 0f);
            Lamp(g, table + Vector3.up * 3.8f, 10f, 3.6f, new Color(1f, 0.72f, 0.42f));
            Model(KW + "KW_WallMap.fbx", g, table + new Vector3(0f, 2.3f, 8.6f), 180f);
            for (int i = 0; i < 3; i++) Banner(g, o + new Vector3(-23.6f, 2.4f, -3f + i * 6f), 90f);
            for (int s = -1; s <= 1; s += 2) Model(KW + "KW_WeaponRack.fbx", g, o + new Vector3(s * 8f, 0f, -12f), s < 0 ? 90f : -90f, 1f, true, new Vector3(0.6f, 2f, 2.2f));
            Model(AV + "AV_Blacksmith_ArmourStand.fbx", g, o + new Vector3(-6f, 0f, -15f), 0f);
            Brazier(g, o + new Vector3(-17f, 0f, 9f)); Brazier(g, o + new Vector3(-17f, 0f, -3f));
            Brazier(g, o + new Vector3(5f, 0f, -14f));
            mgr.arrive[ThroneStory.War] = Mark(marks, "Arrive: War", o + new Vector3(0f, 0f, 18f), 180f);
            mgr.stroudAt = Mark(marks, "Stroud", table + new Vector3(0f, 0f, 2.2f), 180f);
            mgr.stroud = foes["stroud"]; mgr.elite = foes["elite"];
            mgr.barracksDoors = new[] { Mark(marks, "Barracks Door N", o + new Vector3(12f, 0f, 7f), 270f), Mark(marks, "Barracks Door S", o + new Vector3(12f, 0f, -1f), 270f) };
            stairs.Add(StairsUp(g, marks, o + new Vector3(0f, 0f, -18f), 180f, ThroneStory.Law));
        }

        // ================================================================= Level 2, Treasury and Law (plan_3_law)

        static void LawLevel(Transform walk, Transform marks, KeepManager mgr, Dictionary<string, EnemyDefinition> foes, List<KeepPoint> stairs)
        {
            Vector3 o = L(ThroneStory.Law);
            var g = new GameObject("Level 2 - Law").transform; g.SetParent(walk, false);
            Room(g, "Hall of Petitions", o + new Vector3(0f, 0f, -14f), 18f, 10f, mKFloor, "S", "W", "E", "N");
            Room(g, "Interrogation", o + new Vector3(-17f, 0f, -14f), 14f, 10f, mKDark, "E", "N");
            Room(g, "Archives", o + new Vector3(-17f, 0f, 4f), 14f, 22f, mKFloor, "S", "E0.6");
            Room(g, "The Courtroom", o + new Vector3(0f, 0f, 4f), 18f, 22f, mKFloor, "S", "W0.4", "E0.6", "N");
            Room(g, "The Vault", o + new Vector3(17f, 0f, 6f), 14f, 14f, mKDark, "W0.486");
            Room(g, "Counting House", o + new Vector3(17f, 0f, -12f), 14f, 12f, mKFloor, "W0.667");
            // the archives: shelves to the ceiling, a lamp at one desk
            for (int r = 0; r < 4; r++)
                for (int k = 0; k < 2; k++)
                    Model(AV + (r % 2 == 0 ? "AV_Alchemist_BookshelfA.fbx" : "AV_Alchemist_BookshelfB.fbx"), g, o + new Vector3(-21f + k * 6f, 0f, -3f + r * 4.5f), 90f);
            Vector3 desk = o + new Vector3(-13f, 0f, 12f);
            Model(AV + "AV_AdventurersGuild_MapTable.fbx", g, desk + new Vector3(0f, 0f, 0.8f), 180f, 0.9f, true, new Vector3(2f, 1f, 1.2f));
            Model(AV + "AV_AdventurersGuild_Ledgers.fbx", g, desk + new Vector3(0.6f, 0.9f, 0.9f), 0f);
            Lamp(g, desk + new Vector3(0f, 1.6f, 0.6f), 6f, 1.8f, new Color(1f, 0.78f, 0.45f));
            mgr.crewmateDesk = Point(marks, KeepPoint.Kind.CrewmateDesk, desk, 0, "The crewmate's desk").transform;
            mgr.archivePatrol = new[] { Mark(marks, "Archive Guard 1", o + new Vector3(-17f, 0f, -2f), 0f), Mark(marks, "Archive Guard 2", o + new Vector3(-19f, 0f, 9f), 180f) };
            // the courtroom: the bench, the benches, the jurors' places
            Vector3 bench = o + new Vector3(0f, 0f, 12.5f);
            kKit.Plinth(g, bench + new Vector3(0f, 0f, 1.2f), 0f, 8f, 1.4f, "The Bench");
            for (int r = 0; r < 4; r++) for (int s = -1; s <= 1; s += 2) kKit.Bench(g, o + new Vector3(s * 4f, 0f, -2f + r * 3f), 0f);
            for (int s = -1; s <= 1; s += 2) Brazier(g, bench + new Vector3(s * 6f, 0f, -2f));
            mgr.graiveAt = Mark(marks, "Graive", bench, 180f);
            mgr.courtTrigger = Mark(marks, "Court", o + new Vector3(0f, 0f, 0f), 0f);
            mgr.jurorPosts = new[] { Mark(marks, "Juror 1", bench + new Vector3(-7f, 0f, -3f), 90f), Mark(marks, "Juror 2", bench + new Vector3(7f, 0f, -3f), 270f), Mark(marks, "Juror 3", bench + new Vector3(-7f, 0f, -8f), 90f), Mark(marks, "Juror 4", bench + new Vector3(7f, 0f, -8f), 270f) };
            mgr.graive = foes["graive"]; mgr.juror = foes["juror"]; mgr.archiveGuard = foes["halberd"];
            // the Vault: its secret door (a wall of ledgers) and the chest
            var vd = new GameObject("Vault Door (ledgers)"); vd.transform.SetParent(g, false); vd.transform.position = o + new Vector3(9.5f, 0f, 6.2f);
            Model(AV + "AV_Alchemist_BookshelfA.fbx", vd.transform, vd.transform.position, 90f, 1.2f);
            var vb = new GameObject("Shut"); vb.transform.SetParent(vd.transform, false); vb.transform.localPosition = Vector3.up * 2f; vb.layer = wallLayer;
            vb.AddComponent<BoxCollider>().size = new Vector3(1f, 4f, 3.4f); vb.AddComponent<NavMeshObstacle>().carving = true;
            mgr.vaultDoor = vd;
            Point(marks, KeepPoint.Kind.VaultDoor, o + new Vector3(8.2f, 0f, 6.2f), 0, "The wall of ledgers");
            var chest = KitChest(g, o + new Vector3(19f, 0f, 9f), 220f);
            mgr.vaultChest = chest;
            Model(AV + "AV_GeneralTrader_CoinStack_12x4x12.fbx", g, o + new Vector3(16f, 0f, 10f), 0f);
            // the Counting House: the paymaster's counter (the one trader in XII)
            Vector3 counter = o + new Vector3(19f, 0f, -12f);
            Model(AV + "AV_GeneralTrader_Scales.fbx", g, counter + new Vector3(0f, 0f, 0.6f), 270f, 1f, true, new Vector3(1.6f, 1f, 1f));
            var pay = new GameObject("Paymaster's Counter"); pay.transform.SetParent(marks, false); pay.transform.position = counter - new Vector3(1.4f, 0f, 0f); pay.layer = interactLayer;
            pay.AddComponent<SphereCollider>().radius = 1.2f;
            var sp = pay.AddComponent<ServicePoint>(); sp.serviceId = ThroneStory.PaymasterShop; sp.range = 3.2f; sp.needsKeeper = false;
            var clerk = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_official.prefab");   // a Crown clerk
            if (clerk != null) { var c = (GameObject)PrefabUtility.InstantiatePrefab(clerk, g); c.name = "The Paymaster"; c.transform.position = counter + new Vector3(1.2f, 0f, 0f); c.transform.rotation = Quaternion.Euler(0f, 270f, 0f); }
            mgr.arrive[ThroneStory.Law] = Mark(marks, "Arrive: Law", o + new Vector3(0f, 0f, -18f), 0f);
            stairs.Add(StairsUp(g, marks, o + new Vector3(0f, 0f, 17f), 0f, ThroneStory.Magic));
        }

        static Interaction.Corpse KitChest(Transform parent, Vector3 at, float yaw)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Props/Chest.prefab");
            var go = src != null ? (GameObject)PrefabUtility.InstantiatePrefab(src, parent) : new GameObject("Chest");
            go.name = "The Crown's Chest"; go.transform.position = at; go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.layer = LayerMask.NameToLayer("Corpse");
            if (go.GetComponent<Collider>() == null) go.AddComponent<BoxCollider>().size = new Vector3(1.2f, 0.9f, 0.8f);
            var c = go.GetComponent<Interaction.Corpse>() ?? go.AddComponent<Interaction.Corpse>();
            return c;
        }

        // ================================================================= Level 3, Magic (plan_4_magic)

        static void MagicLevel(Transform walk, Transform marks, KeepManager mgr, Dictionary<string, EnemyDefinition> foes, List<KeepPoint> stairs)
        {
            Vector3 o = L(ThroneStory.Magic);
            var g = new GameObject("Level 3 - Magic").transform; g.SetParent(walk, false);
            Room(g, "Antechamber of Wards", o + new Vector3(0f, 0f, 16f), 16f, 10f, mKFloor, "N", "S0.275");
            Room(g, "Crystal Chamber", o + new Vector3(16f, 0f, 2f), 16f, 20f, mKDark, "W0.375");
            Room(g, "The Observatory", o + new Vector3(0f, 0f, 0f), 18f, 18f, mKDark, "N0.7", "E0.75", "S");
            Room(g, "Summoning Hall", o + new Vector3(0f, 0f, -15f), 16f, 10f, mKFloor, "N", "S");
            Room(g, "Library", o + new Vector3(-16f, 0f, 2f), 14f, 18f, mKFloor, "E");
            for (int r = 0; r < 3; r++) Model(AV + "AV_Alchemist_BookshelfB.fbx", g, o + new Vector3(-20f, 0f, -4f + r * 5f), 90f);
            Model(AV + "AV_Alchemist_EnchantingTable.fbx", g, o + new Vector3(0f, 0f, -15f), 0f, 1.2f, true, new Vector3(2f, 1f, 2f));
            // the crystals of the chamber (her shield) and the dome's stars
            var crystals = new List<Transform>();
            Vector3 ch = o + new Vector3(16f, 0f, 2f);
            for (int i = 0; i < 4; i++) { float a = i / 4f * Mathf.PI * 2f + 0.4f; crystals.Add(Mark(marks, "Ward Crystal " + (i + 1), ch + new Vector3(Mathf.Sin(a) * 5f, 0f, Mathf.Cos(a) * 6f), 0f)); }
            for (int i = 0; i < 6; i++) { var c = Model("Assets/_Game/Art/Props/Mine/MK_CrystalCluster.fbx", g, ch + new Vector3(Random.Range(-6.5f, 6.5f), 0f, Random.Range(-8.5f, 8.5f)), Random.Range(0f, 360f), 0.9f); }
            Lamp(g, ch + Vector3.up * 3f, 14f, 2.2f, new Color(0.65f, 0.4f, 1f));
            mgr.chamberCrystals = crystals.ToArray();
            mgr.kestrelAt = Mark(marks, "Kestrel", ch, 270f);
            Vector3 obs = o;
            for (int i = 0; i < 24; i++) { var l = new GameObject("Star").AddComponent<Light>(); l.transform.SetParent(g, false); l.transform.position = obs + new Vector3(Random.Range(-8f, 8f), 6.5f, Random.Range(-8f, 8f)); l.type = LightType.Point; l.range = 2.4f; l.intensity = 1.2f; l.color = new Color(0.8f, 0.85f, 1f); l.shadows = LightShadows.None; }
            Lamp(g, obs + Vector3.up * 4f, 16f, 1.4f, new Color(0.55f, 0.55f, 0.85f));
            mgr.mireAt = Mark(marks, "Mire", obs + new Vector3(0f, 0f, -2f), 0f);
            mgr.observatoryTrigger = Mark(marks, "Observatory", obs, 0f);
            mgr.kestrel = foes["kestrel"]; mgr.mire = foes["mire"]; mgr.wardCrystal = foes["ward_crystal"]; mgr.mireCrystal = foes["mire_crystal"]; mgr.battleMage = foes["battle_mage"];
            mgr.arrive[ThroneStory.Magic] = Mark(marks, "Arrive: Magic", o + new Vector3(0f, 0f, 19f), 180f);
            stairs.Add(StairsUp(g, marks, o + new Vector3(0f, 0f, -20f), 180f, ThroneStory.Throne));
        }

        // ================================================================= Level 4, the Throne (plan_5_throne, at 1.6×)

        static void ThroneLevel(Transform walk, Transform marks, KeepManager mgr, Dictionary<string, EnemyDefinition> foes, EnemyAI prefab)
        {
            Vector3 o = L(ThroneStory.Throne);
            const float S = 1.6f;   // the user: the Throne level at 1.6× the sheet
            var g = new GameObject("Level 4 - The Throne").transform; g.SetParent(walk, false);
            float hallW = 13f * S, hallD = 32f * S;   // ~21 × 51 m
            Vector3 hall = o + new Vector3(0f, 0f, 4f);
            Room(g, "Antechamber", o + new Vector3(0f, 0f, -hallD / 2f - 4f), 16f, 8f, mKFloor, "N", "S");
            Room(g, "The Throne Hall", hall, hallW, hallD, mKFloor, "S", "N");
            Room(g, "The Sanctum", hall + new Vector3(0f, 0f, hallD / 2f + 5f), 14f, 10f, mKDark, "S");
            Strip(g, "Runner", hall + new Vector3(0f, 0.02f, -hallD / 2f), hall + new Vector3(0f, 0.02f, hallD / 2f - 6f), 3.4f, mKCarpet, false);
            // the dais and the throne, the rose window behind it
            Vector3 throne = hall + new Vector3(0f, 0f, hallD / 2f - 4f);
            kGold.Plinth(g, throne + new Vector3(0f, 0f, 0.6f), 0f, 8f, 0.6f, "The Dais");
            Model(KP("KP_Throne", KW + "KW_Table.fbx"), g, throne + Vector3.up * 0.6f, 180f, 1f);
            bool rose = AssetDatabase.LoadAssetAtPath<GameObject>(KW + "KP_RoseWindow.fbx") != null;
            Model(KP("KP_RoseWindow", AV + "AV_AdventurersGuild_Crest.fbx"), g, throne + new Vector3(0f, rose ? 3.2f : 7f, rose ? 5.6f : 3.4f), 180f, rose ? 1.2f : 3f);
            Lamp(g, throne + new Vector3(0f, 8f, 2f), 22f, 2.6f, new Color(0.95f, 0.75f, 0.85f));
            // two rows of seven columns; the ten pillars rise beside columns 2–6 of each row
            var pillars = new List<ShadowPillar>();
            var spawns = new List<Transform>();
            for (int i = 0; i < 7; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 c = hall + new Vector3(s * hallW * 0.32f, 0f, -hallD / 2f + 6f + i * (hallD - 14f) / 6f);
                    Column(g, c, 1.5f);
                    if (i >= 1 && i <= 5)
                    {
                        var p = new GameObject("Shadow Pillar " + (pillars.Count + 1)).transform; p.SetParent(marks, false); p.position = c + Vector3.right * s * 1.6f;
                        var sp = p.gameObject.AddComponent<ShadowPillar>(); sp.index = pillars.Count; pillars.Add(sp);
                        spawns.Add(Mark(marks, "Shadow " + (spawns.Count + 1), c - Vector3.right * s * 3.4f, s < 0 ? 90f : 270f));
                    }
                }
            // pillar order by the shadows (ShadowKind): the big ones nearer the door, where the hall is widest open
            var host = new GameObject("The Shadow Host").AddComponent<ShadowHost>(); host.transform.SetParent(marks, false); host.transform.position = hall;
            host.enemyPrefab = prefab;
            host.pillars = pillars.ToArray();
            host.spawnAt = spawns.ToArray();
            host.shadows = new[] { foes["s_queen"], foes["s_worm"], foes["s_snake"], foes["s_moonbound"], foes["s_chaplain"], foes["s_lich"], foes["s_golem"], foes["s_commander"], foes["s_apprentice_elin"], foes["s_knight"] };
            host.apprenticeLira = foes["s_apprentice_lira"];
            host.morwen = foes["morwen"];
            host.morwenAt = Mark(marks, "Morwen", throne - new Vector3(0f, 0f, 5f), 180f);
            host.heroStart = Mark(marks, "Fight: the hero", hall + new Vector3(0f, 0f, -hallD / 2f + 8f), 0f);
            host.ezraStart = Mark(marks, "Fight: Ezra", hall + new Vector3(-3f, 0f, -hallD / 2f + 7f), 0f);
            host.nyxStart = Mark(marks, "Fight: Nyx", hall + new Vector3(3f, 0f, -hallD / 2f + 7f), 0f);
            mgr.host = host;
            mgr.vaneAt = Mark(marks, "Vane", throne + Vector3.up * 0.6f, 180f);
            mgr.sanctumDoor = Point(marks, KeepPoint.Kind.SanctumDoor, throne + new Vector3(0f, 0f, 3.6f), 0, "The door behind the throne").transform;
            mgr.vane = foes["vane"]; mgr.royalGuard = foes["royal"];
            mgr.guardSpots = new Transform[6];
            for (int i = 0; i < 6; i++) mgr.guardSpots[i] = Mark(marks, "Royal Guard " + (i + 1), throne + new Vector3(-6f + (i % 3) * 6f, 0f, -6f - (i / 3) * 4f), 180f);
            for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) Brazier(g, hall + new Vector3(s * (hallW / 2f - 1.5f), 0f, -hallD / 2f + 8f + i * 12f));
            // the Sanctum: her desk, the window
            Vector3 sanctum = hall + new Vector3(0f, 0f, hallD / 2f + 5f);
            Model(AV + "AV_Alchemist_EnchantingTable.fbx", g, sanctum + new Vector3(0f, 0f, 2f), 180f, 1f, true, new Vector3(2f, 1f, 1.2f));
            Lamp(g, sanctum + Vector3.up * 3f, 9f, 1.6f, new Color(0.8f, 0.6f, 1f));
            mgr.arrive[ThroneStory.Throne] = Mark(marks, "Arrive: the Throne", o + new Vector3(0f, 0f, -hallD / 2f - 4f), 0f);
        }

        // ================================================================= her past: the history sets

        static void HistorySets(Transform root, KeepManager mgr)
        {
            var h = new GameObject("History Sets (her past)").transform; h.SetParent(root, false);
            Vector3 palace = new Vector3(2000f, 0f, 0f), village = palace + new Vector3(0f, 0f, 120f), crypt = palace + new Vector3(200f, 0f, 0f), mine = palace + new Vector3(400f, 0f, 0f);
            Color memory = new Color(0.85f, 0.72f, 0.95f);
            const string CP = "Assets/_Game/Art/Resources/CutsceneProps/";
            // the half-ruined palace of the House of Aldane: a long hall open to the sky, columns standing and fallen, torn banners
            Floor(h, "Palace Floor", palace, 44f, 44f, mKFloor);
            Strip(h, "Palace Runner (faded)", palace + new Vector3(0f, 0.02f, -14f), palace + new Vector3(0f, 0.02f, 16f), 3f, mKCarpet, false);
            for (int i = 0; i < 5; i++)
                for (int s2 = -1; s2 <= 1; s2 += 2)
                {
                    Vector3 c = palace + new Vector3(s2 * 6f, 0f, -12f + i * 6f);
                    if ((i + s2) % 3 == 0) { var fallen = Model(KW + "KW_Column.fbx", h, c + new Vector3(s2 * 1.5f, 0.5f, 0f), 0f, 1.3f); if (fallen != null) fallen.transform.rotation = Quaternion.Euler(0f, 30f * s2, 88f); }
                    else Model(KW + "KW_Column.fbx", h, c, 0f, 1.3f);
                }
            kKit.Embankment(h, palace + new Vector3(-12f, 0f, 18f), palace + new Vector3(2f, 0f, 18f), 7f, 1f);
            kKit.Embankment(h, palace + new Vector3(6f, 0f, 18f), palace + new Vector3(12f, 0f, 18f), 3.5f, 1f);
            kKit.Embankment(h, palace + new Vector3(-12f, 0f, -18f), palace + new Vector3(-12f, 0f, 18f), 5f, 1f);
            kKit.Embankment(h, palace + new Vector3(12f, 0f, -18f), palace + new Vector3(12f, 0f, 4f), 6f, 1f);
            for (int i = 0; i < 4; i++) Banner(h, palace + new Vector3(-11.4f, 2.4f, -12f + i * 8f), 90f);
            kGold.Plinth(h, palace + new Vector3(0f, 0f, 15f), 0f, 3f, 1.2f, "The Old Throne's Step");
            Model(CP + "CP_Debris_A.fbx", h, palace + new Vector3(4f, 0f, 4f), 40f, 1.6f); Model(CP + "CP_Debris_B.fbx", h, palace + new Vector3(-3f, 0f, -6f), 160f, 1.5f);
            for (int s2 = -1; s2 <= 1; s2 += 2) Brazier(h, palace + new Vector3(s2 * 3f, 0f, 12f));
            Lamp(h, palace + new Vector3(0f, 9f, 0f), 46f, 2.6f, memory);
            // the village losing its winter bread
            Floor(h, "Village Ground", village, 44f, 34f, mKGrass);
            Strip(h, "Village Lane", village + new Vector3(-18f, 0.02f, 0f), village + new Vector3(18f, 0.02f, 0f), 4f, mKGravel, false);
            foreach (var (x, z, yaw) in new[] { (-10f, 7f, 180f), (0f, 8f, 190f), (10f, 7f, 170f), (-8f, -8f, 0f), (8f, -8f, 10f) }) kKit.Shack(h, village + new Vector3(x, 0f, z), yaw, 6f, 5f);
            kKit.Crate(h, village + new Vector3(1f, 0f, 1.6f), 0f, true); kKit.Crate(h, village + new Vector3(2f, 0f, 1.2f), 30f, false); kKit.Crate(h, village + new Vector3(-1.4f, 0f, 1.8f), 60f, false);
            Model("Assets/_Game/Art/Kenney/FantasyTown/cart.fbx", h, village + new Vector3(4f, 0f, 2.2f), 90f, 1.6f);
            for (int i = 0; i < 6; i++) kKit.Tree(h, village + new Vector3(-20f + i * 8f, 0f, 15f), 1f);
            Lamp(h, village + Vector3.up * 10f, 40f, 2.2f, new Color(1f, 0.85f, 0.75f));
            // the crypt: graves in a vault of old stone, candles
            Floor(h, "Crypt Floor", crypt, 26f, 26f, mKDark);
            kKit.Embankment(h, crypt + new Vector3(-11f, 0f, 11f), crypt + new Vector3(11f, 0f, 11f), 5f, 1f);
            kKit.Embankment(h, crypt + new Vector3(-11f, 0f, -11f), crypt + new Vector3(-11f, 0f, 11f), 5f, 1f);
            kKit.Embankment(h, crypt + new Vector3(11f, 0f, -11f), crypt + new Vector3(11f, 0f, 11f), 5f, 1f);
            for (int i = 0; i < 4; i++) { kKit.Grave(h, crypt + new Vector3(-6f + i * 4f, 0f, 7f), 180f); kKit.Grave(h, crypt + new Vector3(-6f + i * 4f, 0f, 9.4f), 180f); }
            for (int s2 = -1; s2 <= 1; s2 += 2) { Model(KW + "KW_Column.fbx", h, crypt + new Vector3(s2 * 7f, 0f, 0f), 0f, 0.9f); Brazier(h, crypt + new Vector3(s2 * 4f, 0f, 4f)); }
            Lamp(h, crypt + Vector3.up * 4f, 22f, 1.8f, new Color(0.65f, 0.7f, 0.9f));
            // the mine: violet crystal in the dark rock (Chapter VIII's mine pieces)
            Floor(h, "Mine Floor", mine, 26f, 26f, mKDark);
            Model("Assets/_Game/Art/GreyspineKit/GK_MineSupport.fbx", h, mine + new Vector3(-4f, 0f, -2f), 0f, 1.4f);
            Model("Assets/_Game/Art/GreyspineKit/GK_MineSupport.fbx", h, mine + new Vector3(4f, 0f, -2f), 0f, 1.4f);
            Model("Assets/_Game/Art/GreyspineKit/GK_MineCart.fbx", h, mine + new Vector3(6f, 0f, -5f), 30f, 1.2f);
            foreach (var (x, z) in new[] { (-8f, 6f), (8f, 7f), (-10f, -4f), (11f, -2f) }) Model("Assets/_Game/Art/ForestKit/FK_RockHill.fbx", h, mine + new Vector3(x, 0f, z), x * 9f, 1.1f);
            for (int i = 0; i < 9; i++) Model("Assets/_Game/Art/Props/Mine/MK_CrystalCluster.fbx", h, mine + new Vector3(-6f + (i % 4) * 4f, 0f, 3f + (i / 4) * 2.6f), i * 47f, 1.2f + (i % 3) * 0.2f);
            Lamp(h, mine + new Vector3(0f, 2f, 4f), 16f, 3.2f, new Color(0.6f, 0.35f, 1f));
            Lamp(h, mine + new Vector3(0f, 7f, -4f), 26f, 1.2f, memory);
            mgr.historyPalace = Mark(h, "Past: the palace", palace, 0f);
            mgr.historyVillage = Mark(h, "Past: the village", village, 0f);
            mgr.historyCrypt = Mark(h, "Past: the crypt", crypt, 0f);
            mgr.historyMine = Mark(h, "Past: the mine", mine, 0f);
        }

        // ================================================================= data

        static ItemDefinition KeepItem(string id, string name, string desc, string icon, Color c, ItemCategory cat, EquipSlot slot, int value)
        {
            string path = KeepItemDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, path); }
            d.id = id; d.displayName = name; d.description = desc; d.category = cat; d.slot = slot;
            d.value = value; d.weight = slot == EquipSlot.None ? 0.2f : 2f; d.maxStack = 1; d.iconColor = c; d.shortLabel = name.Substring(0, 1);
            string iconPath = "Assets/_Game/Art/Resources/Icons/" + icon + ".png";
            if (AssetImporter.GetAtPath(iconPath) is TextureImporter ti && (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single))
            { ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.SaveAndReimport(); }
            d.icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
            EditorUtility.SetDirty(d);
            return d;
        }

        /// <summary>XII's items: Gravesong, the crown, the sceptre (hers, only ever in her hand), the governors' four drops, the
        /// shipment ledger from the Vault. All ids permanent.</summary>
        static void KeepItems()
        {
            var made = new List<ItemDefinition>();
            var sword = KeepItem(ThroneStory.Gravesong, "Gravesong", "A dark blade with a will of its own. She never tamed it. It hums in your hand, low, like a song for the dead — and it answers to whatever you are strongest in.",
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Resources/Icons/" + ThroneStory.Gravesong + ".png") != null ? ThroneStory.Gravesong : "item_c11_capital_longsword",
                new Color(0.55f, 0.65f, 0.95f), ItemCategory.Weapon, EquipSlot.Weapon, 9000);
            sword.role = GearRole.Any; sword.bestAttribute = true; sword.damage = 52f; sword.attackInterval = 0.9f; sword.range = 1.8f; sword.maxDurability = 0f;   // (no wear: it never dulls)
            sword.bonuses = new[] { new StatBonus(Stat.CritChance, 0.08f), new StatBonus(Stat.MaxHealth, 150f) };
            sword.requirements = new StatRequirement[0]; sword.weight = 3f; made.Add(sword);
            var crown = KeepItem(ThroneStory.CrownItem, "The Crown of Aldane", "The old kingdom's crown. Morwen Aldane carried it all her life and never once put it on. It is lighter than it looks.",
                "item_iron_helm", new Color(1f, 0.82f, 0.4f), ItemCategory.Armor, EquipSlot.Helmet, 5000);
            crown.armor = 3f; crown.requirements = new StatRequirement[0]; made.Add(crown);
            var sceptre = KeepItem(ThroneProps.Sceptre, "The Sceptre of Shades", "Black, set with violet crystal. It raised her shadows.", "item_c11_lightbinder_staff", new Color(0.45f, 0.25f, 0.7f), ItemCategory.Quest, EquipSlot.None, 0);
            made.Add(sceptre);
            var hammer = KeepItem(ThroneStory.StroudHammer, "Stroud's War-Hammer", "The Marshal's hammer: a head like an anvil on a steel haft. Slow, and it ends arguments.", "item_iron_warhammer", new Color(0.7f, 0.7f, 0.75f), ItemCategory.Weapon, EquipSlot.Weapon, 1600);
            hammer.role = GearRole.Warrior; hammer.twoHanded = true; hammer.damage = 50f; hammer.attackInterval = 1.35f; hammer.range = 1.8f; hammer.requirements = new[] { new StatRequirement(Stat.Strength, 40) }; hammer.bonuses = new[] { new StatBonus(Stat.Strength, 6f) }; made.Add(hammer);
            var robe = KeepItem(ThroneStory.GraiveRobe, "The Chancellor's Robe", "Black, with a gold chain of office sewn into the collar. It still smells of ink and verdicts.", "item_apprentice_robe", new Color(0.15f, 0.14f, 0.16f), ItemCategory.Armor, EquipSlot.Chest, 1500);
            robe.armor = 8f; robe.requirements = new[] { new StatRequirement(Stat.Intelligence, 34) }; robe.bonuses = new[] { new StatBonus(Stat.SpellPower, 0f, 0.25f), new StatBonus(Stat.MaxMana, 90f) }; made.Add(robe);
            var staff = KeepItem(ThroneStory.KestrelStaff, "Kestrel's Stormrod", "A short rod of black iron with a violet crystal at its tip that crackles when it's angry.", "item_c11_lightbinder_staff", new Color(0.6f, 0.4f, 1f), ItemCategory.Weapon, EquipSlot.Weapon, 1600);
            staff.role = GearRole.Mage; staff.twoHanded = true; staff.damage = 17f; staff.attackInterval = 1f; staff.range = 1.9f; staff.requirements = new[] { new StatRequirement(Stat.Intelligence, 38) }; staff.bonuses = new[] { new StatBonus(Stat.SpellPower, 0f, 0.75f), new StatBonus(Stat.MaxMana, 100f) }; made.Add(staff);
            var amulet = KeepItem(ThroneStory.MireAmulet, "The Archmagister's Eye", "A violet crystal in a silver cage, on a chain. It is very patient.", "item_sages_pendant", new Color(0.65f, 0.45f, 1f), ItemCategory.Armor, EquipSlot.Amulet, 1500);
            amulet.requirements = new StatRequirement[0]; amulet.bonuses = new[] { new StatBonus(Stat.SpellPower, 0f, 0.18f), new StatBonus(Stat.CritChance, 0.04f) }; made.Add(amulet);
            var ledger = KeepItem(ThroneStory.ShipmentLedger, "The Shipment Ledger", "Every crate of violet crystal brought out of the mountains for ten years, and where it went. Signed on every page: \"M. A.\"",
                "item_chart_leaf", new Color(0.6f, 0.55f, 0.45f), ItemCategory.Quest, EquipSlot.None, 0);
            made.Add(ledger);
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db == null) return;
            var so = new SerializedObject(db);
            var list = so.FindProperty("items");
            foreach (var it in made)
            {
                bool have = false;
                for (int i = 0; i < list.arraySize && !have; i++) have = list.GetArrayElementAtIndex(i).objectReferenceValue == it;
                if (have) continue;
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = it;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void KeepQuests()
        {
            Quest(ThroneStory.QuestKeep, "The Throne", "Through the gardens at dawn and up the Keep, floor by floor: the War floor, Treasury and Law, the Magic floor, and the Throne. Whoever really rules from it is up there.",
                  "", ThroneStory.Crown, "Take the Keep, floor by floor, to the throne", 5000);
        }

        /// <summary>The Counting House's frightened paymaster: he buys the creature parts XI kept and sells potions.</summary>
        static void KeepShop()
        {
            string path = "Assets/_Game/Data/Shops/" + ThroneStory.PaymasterShop + ".asset";
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Data/Shops")) AssetDatabase.CreateFolder("Assets/_Game/Data", "Shops");
            var sh = AssetDatabase.LoadAssetAtPath<Economy.ShopDefinition>(path);
            if (sh == null) { sh = ScriptableObject.CreateInstance<Economy.ShopDefinition>(); AssetDatabase.CreateAsset(sh, path); }
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            sh.id = ThroneStory.PaymasterShop; sh.shopName = "The Counting House"; sh.keeper = "The Paymaster";
            sh.greeting = "D-don't hurt me. I count, that's all I do. I'll buy whatever you've got. Potions? Take potions. Take anything.";
            sh.buys = new[] { ItemCategory.Material, ItemCategory.Weapon, ItemCategory.Armor }; sh.refreshDays = 1; sh.repairs = false;
            var stock = new List<Economy.StockEntry>();
            foreach (var (id, mn, mx) in new[] { ("item_minor_health_potion", 6, 10), ("item_minor_mana_potion", 6, 10), ("item_regen_draught", 2, 4), ("item_bread", 4, 6) })
            {
                var d = db != null ? db.FindItem(id) : null;
                if (d != null) stock.Add(new Economy.StockEntry { item = d, min = mn, max = mx, chance = 1f, always = true });
            }
            sh.stock = stock.ToArray();
            EditorUtility.SetDirty(sh);
            if (db != null)
            {
                var so = new SerializedObject(db); var list = so.FindProperty("shops");
                bool have = false; for (int i = 0; i < list.arraySize && !have; i++) have = list.GetArrayElementAtIndex(i).objectReferenceValue == sh;
                if (!have) { list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = sh; so.ApplyModifiedPropertiesWithoutUndo(); }
            }
        }

        /// <summary>XII's people to fight (level ~100, the build plan's numbers), the governors and the ten shadows (each
        /// the original's look, cloned from its own definition where it has one, in the build plan's stronger numbers).</summary>
        static Dictionary<string, EnemyDefinition> KeepFoes()
        {
            string was = enemyDir;
            enemyDir = KeepEnemyDir;
            var d = new Dictionary<string, EnemyDefinition>();
            try
            {
                EnemyDefinition F(string key, string id, string name, string look, float hp, float dmg, float speed, float armor, int xp)
                {
                    var e = Person(id, name, look, hp, dmg, speed, armor, xp);
                    if (e.visualPrefab == null && look != null) Debug.LogWarning("[Keep] no visual " + look + " for " + id + " (a stand-in until the models)");
                    d[key] = e;
                    return e;
                }
                string Look(string own, string stand) => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/" + own + ".prefab") != null ? own : stand;
                F("halberd", "c12_royal_halberd", "Royal Guard", Look("V5_c12_royal_guard", "V5_c11_knight"), 1500f, 85f, 3.8f, 50f, 180).attackRange = 2.2f;
                var cb = F("crossbow", "c12_royal_crossbow", "Royal Crossbowman", "V5_c11_guard_crossbow", 1000f, 75f, 3.4f, 18f, 150);
                cb.isRanged = true; cb.attackRange = 15f; cb.projectileSpeed = 26f;
                var sg = F("sergeant", "c12_royal_sergeant", "Royal Guard Sergeant", "V5_c11_guard_sergeant", 2800f, 100f, 3.6f, 60f, 320);
                sg.role = EnemyRole.Captain; sg.auraRadius = 10f;
                var cap = F("captain", "c12_guard_captain", "Captain Orrin Vell", Look("V5_c12_guard_captain", "V5_c11_guard_sergeant"), 24000f, 150f, 3.6f, 80f, 6000);
                cap.scale = 1.25f; cap.attackRange = 2.6f; cap.knockback = 2.5f; cap.relentless = true; cap.windup = 0.8f; cap.tags = CreatureTag.Boss;
                var royal = F("royal", "c12_throne_guard", "Royal Guard of the Throne", Look("V5_c12_royal_guard", "V5_c11_knight"), 1800f, 90f, 3.8f, 60f, 220);
                royal.attackRange = 2.2f;
                var elite = F("elite", "c12_elite", "Elite of the Barracks", "V5_c11_knight", 2000f, 95f, 3.8f, 70f, 240);
                elite.attackRange = 2f;
                var stroud = F("stroud", "c12_stroud", "Marshal Garran Stroud", "V5_c10_stroud", 30000f, 170f, 3.4f, 110f, 9000);
                stroud.scale = 1.15f; stroud.attackRange = 2.6f; stroud.knockback = 3f; stroud.relentless = true; stroud.windup = 0.9f; stroud.tags = CreatureTag.Boss;
                var graive = F("graive", "c12_graive", "Lord Chancellor Cassius Graive", "V5_c10_graive", 26000f, 140f, 3.2f, 40f, 9000);
                graive.isRanged = true; graive.attackRange = 12f; graive.attackType = DamageType.Holy; graive.projectileColor = new Color(0.85f, 0.9f, 1f); graive.relentless = true; graive.tags = CreatureTag.Boss;
                var juror = F("juror", "c12_juror", "Spectral Juror", Look("V5_c12_juror", "V5_c11_battle_mage"), 2600f, 70f, 2.8f, 10f, 200);
                juror.isRanged = true; juror.attackRange = 12f; juror.attackType = DamageType.Spirit; juror.projectileColor = new Color(0.75f, 0.8f, 1f); juror.visualTint = new Color(0.7f, 0.78f, 0.95f);
                var kestrel = F("kestrel", "c12_kestrel", "Kestrel Dunne", Look("V5_c12_kestrel", "V5_c11_battle_mage"), 22000f, 150f, 4.4f, 30f, 8000);
                kestrel.isRanged = true; kestrel.attackRange = 13f; kestrel.attackType = DamageType.Lightning; kestrel.projectileColor = ShadowForm.Rim; kestrel.relentless = true; kestrel.tags = CreatureTag.Boss;
                var mire = F("mire", "c12_mire", "Archmagister Lucan Mire", "V5_c10_mire", 28000f, 160f, 3.0f, 40f, 9000);
                mire.isRanged = true; mire.attackRange = 13f; mire.attackType = DamageType.Spirit; mire.projectileColor = ShadowForm.Rim; mire.relentless = true; mire.tags = CreatureTag.Boss;
                var crystalLook = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Props/Mine/MK_CrystalCluster.fbx");
                var ward = F("ward_crystal", "c12_ward_crystal", "Ward Crystal", null, 3200f, 0f, 0.5f, 20f, 100);
                ward.visualPrefab = crystalLook; ward.aggroRange = 2f; ward.attackRange = 0.4f; ward.attackCooldown = 10f; ward.leashRange = 5f;
                var mc = F("mire_crystal", "c12_mire_crystal", "Growing Crystal", null, 2200f, 60f, 0.5f, 20f, 80);
                mc.visualPrefab = crystalLook; mc.isRanged = true; mc.attackRange = 16f; mc.attackType = DamageType.Spirit; mc.projectileColor = ShadowForm.Rim; mc.leashRange = 5f; mc.aggroRange = 30f;
                var bm = F("battle_mage", "c12_battle_mage", "Battle-mage of the Keep", "V5_c11_battle_mage", 1400f, 90f, 3.4f, 22f, 200);
                bm.isRanged = true; bm.attackRange = 13f; bm.attackType = DamageType.Fire;
                var vane = F("vane", "c12_vane", "High Sovereign Aurelian Vane", Look("V5_c12_vane", "V5_c10_graive"), 6000f, 60f, 3.4f, 10f, 2000);
                vane.isRanged = true; vane.attackRange = 10f; vane.attackType = DamageType.Holy; vane.projectileColor = new Color(1f, 0.85f, 0.45f);
                var morwen = F("morwen", "c12_morwen", "Morwen Aldane", Look("V5_c12_morwen_ember", "V5_c11_ruler"), 40000f, 200f, 2.6f, 60f, 0);
                morwen.scale = Look("V5_c12_morwen_ember", "") == "" ? 1.38f : 1f; morwen.relentless = true; morwen.tags = CreatureTag.Boss; morwen.isRanged = true; morwen.attackRange = 10f; morwen.attackType = DamageType.Fire; morwen.projectileColor = ShadowForm.Rim;
                morwen.leashRange = 80f; morwen.aggroRange = 60f;

                // the ten shadows: the originals' looks in the build plan's numbers (12,000 each; 150–190 damage)
                EnemyDefinition Shadow(string key, string id, string name, string fromPath, float dmg, System.Action<EnemyDefinition> look)
                {
                    var e = Person(id, "Shadow of " + name, null, 12000f, dmg, 3.6f, 50f, 0);
                    var src = fromPath != null ? AssetDatabase.LoadAssetAtPath<EnemyDefinition>(fromPath) : null;
                    if (src != null) { e.visualPrefab = src.visualPrefab; e.visualTint = src.visualTint; e.creature = src.creature; e.creatureModel = src.creatureModel; e.color = src.color; e.scale = Mathf.Clamp(src.scale, 1f, 2.8f); e.attackRange = Mathf.Max(1.8f, src.attackRange); e.isRanged = src.isRanged; }
                    look?.Invoke(e);
                    e.relentless = true; e.leashRange = 80f; e.aggroRange = 60f; e.tags = CreatureTag.Boss; e.windup = 0.7f; e.attackCooldown = 1.6f;
                    EditorUtility.SetDirty(e);
                    d[key] = e;
                    return e;
                }
                Shadow("s_queen", "c12_shadow_queen", "the Spider Queen", "Assets/_Game/Data/Enemies/SpiderQueen.asset", 170f, null);
                Shadow("s_worm", "c12_shadow_worm", "the Great Sandworm", null, 190f, e => { e.scale = 1.6f; e.moveSpeed = 0.5f; e.attackRange = 3.5f; });
                Shadow("s_snake", "c12_shadow_snake", "the Giant Snake", "Assets/_Game/Data/Enemies/GiantSnake.asset", 165f, null);
                Shadow("s_moonbound", "c12_shadow_moonbound", "the Moonbound", null, 175f, e => { e.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/AnglerVisual.prefab"); e.scale = 1.7f; e.attackRange = 2.6f; });
                Shadow("s_chaplain", "c12_shadow_chaplain", "the Chaplain", null, 160f, e => { e.creature = CreatureKind.Ghost; e.creatureModel = "GreatGhost"; e.color = new Color(0.75f, 0.9f, 0.95f); e.isRanged = true; e.attackRange = 11f; e.attackType = DamageType.Holy; });
                Shadow("s_lich", "c12_shadow_lich", "the Captain", "Assets/_Game/Data/Enemies/CaptainLich.asset", 160f, e => { e.isRanged = true; e.attackRange = 11f; e.attackType = DamageType.Necrotic; e.projectileColor = ShadowForm.Rim; });
                Shadow("s_golem", "c12_shadow_golem", "the Crystal Golem", "Assets/_Game/Data/Enemies/Greyspine/c8_crystal_golem.asset", 190f, null);
                Shadow("s_commander", "c12_shadow_commander", "the Commander", "Assets/_Game/Data/Enemies/Hollow9/c9_commander.asset", 170f, null);
                Shadow("s_apprentice_elin", "c12_shadow_apprentice_elin", "the Apprentice", "Assets/_Game/Data/Enemies/Hollow9/c9_her_elin.asset", 155f, e => { e.isRanged = true; e.attackRange = 11f; e.attackType = DamageType.Lightning; e.projectileColor = ShadowForm.Rim; });
                Shadow("s_apprentice_lira", "c12_shadow_apprentice_lira", "the Apprentice", "Assets/_Game/Data/Enemies/Hollow9/c9_her_lira.asset", 155f, e => { e.isRanged = true; e.attackRange = 11f; e.attackType = DamageType.Lightning; e.projectileColor = ShadowForm.Rim; });
                Shadow("s_knight", "c12_shadow_knight", "the Golden Knight", "Assets/_Game/Data/Enemies/Capital/c11_warden_knight.asset", 180f, null);

                // loot: gold on everyone, a chance at XI's tier on the guard
                var tier = CapitalTier();
                var common = KeepLoot("Loot_c12_guard", 60, 120, tier, 0.05f, 0.05f);
                var officer = KeepLoot("Loot_c12_officer", 160, 280, tier, 0.14f, 0.12f);
                var boss = KeepLoot("Loot_c12_boss", 1200, 1800, tier, 0.4f, 0.3f);
                foreach (var key in new[] { "halberd", "crossbow", "royal", "elite", "battle_mage" }) d[key].lootTable = common;
                d["sergeant"].lootTable = officer; d["captain"].lootTable = boss; d["stroud"].lootTable = boss; d["graive"].lootTable = boss; d["kestrel"].lootTable = boss; d["mire"].lootTable = boss; d["vane"].lootTable = officer;
                foreach (var e in d.Values) EditorUtility.SetDirty(e);
            }
            finally { enemyDir = was; }
            return d;
        }

        static LootTable KeepLoot(string name, int goldMin, int goldMax, List<ItemDefinition> tier, float gearChance, float luck)
        {
            string path = KeepLootDir + "/" + name + ".asset";
            var t = AssetDatabase.LoadAssetAtPath<LootTable>(path);
            if (t == null) { t = ScriptableObject.CreateInstance<LootTable>(); AssetDatabase.CreateAsset(t, path); }
            t.goldMin = goldMin; t.goldMax = goldMax; t.entries = new LootEntry[0];
            t.gearPool = tier.ToArray(); t.gearChance = gearChance; t.luck = luck;
            EditorUtility.SetDirty(t);
            return t;
        }
    }
}
