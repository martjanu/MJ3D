using System.Collections.Generic;
using Ashvale.Level;
using Ashvale.Npc;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Builds the graybox Ashvale village scene (Assets/_Game/Scenes/Town.unity) from code:
    /// square with well, guild, church, market row, inn, houses, farm, closed south gate, the path to
    /// Mossfang Hollow, palisade and trees. Re-run after layout tweaks; the scene is overwritten.
    /// Real models replace these boxes in the visual pass.
    /// </summary>
    public static class TownGrayboxBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity";
        const string MaterialDir = "Assets/_Game/Materials/Town";

        enum Side { North, East, South, West }

        static int groundLayer, wallLayer, interactLayer;
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static readonly List<Rect> blocked = new List<Rect>();
        static Font font;
        static readonly List<Light> lamps = new List<Light>();

        [MenuItem("Ashvale/Build Town Graybox")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static void Build()
        {
            groundLayer = LayerMask.NameToLayer("Ground");
            wallLayer = LayerMask.NameToLayer("Wall");
            interactLayer = LayerMask.NameToLayer("Interactable");
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            blocked.Clear();
            lamps.Clear();
            mats.Clear();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Light
            var sunGo = new GameObject("Sun");
            sunGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.48f);
            RenderSettings.sun = sun;

            // Root with NavMesh (built at runtime by NavMeshBuilder on Awake)
            var town = new GameObject("Town");
            var surface = town.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << groundLayer) | (1 << wallLayer);
            town.AddComponent<NavMeshBuilder>();
            var t = town.transform;

            new GameObject("Town Manager").AddComponent<TownManager>();

            BuildGround(t);
            BuildBuildings(t);
            BuildCave(t);
            BuildGate(t);
            BuildPalisade(t);
            BuildTrees(t);

            var square = new GameObject("Square Lamps").transform; square.SetParent(t, false);
            Lamp(square, new Vector3(-9f, 0f, 7f));
            Lamp(square, new Vector3(9f, 0f, 7f));
            Lamp(square, new Vector3(-9f, 0f, -7f));
            Lamp(square, new Vector3(9f, 0f, -7f));

            var dn = sunGo.AddComponent<DayNightLighting>();
            var dso = new SerializedObject(dn);
            dso.FindProperty("sun").objectReferenceValue = sun;
            var lp = dso.FindProperty("lamps");
            lp.arraySize = lamps.Count;
            for (int i = 0; i < lamps.Count; i++) lp.GetArrayElementAtIndex(i).objectReferenceValue = lamps[i];
            dso.ApplyModifiedPropertiesWithoutUndo();

            var start = new GameObject("Spawn - start").AddComponent<SpawnPoint>();
            start.id = GameSession.ArriveNewGame;
            start.transform.SetParent(t, false);
            start.transform.position = new Vector3(0f, 0f, 13.5f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();
            Debug.Log("[Town] Graybox village built: " + ScenePath);
        }

        // ---------------- layout ----------------

        static void BuildGround(Transform t)
        {
            var g = new GameObject("Ground").transform; g.SetParent(t, false);
            Box("Grass", g, new Vector3(0f, -0.1f, 1.5f), new Vector3(96f, 0.2f, 95f), Mat("Grass", 0.36f, 0.52f, 0.27f), groundLayer);
            Box("Square", g, new Vector3(0f, 0.02f, 0f), new Vector3(20f, 0.05f, 16f), Mat("Cobble", 0.62f, 0.6f, 0.56f), groundLayer);
            Block(0f, 0f, 20f, 16f, 0f);

            var dirt = Mat("Dirt", 0.55f, 0.43f, 0.3f);
            Path(g, "Guild Path", 0f, 12.5f, 4f, 9f, dirt);
            Path(g, "Market Road", -18.5f, -3f, 4f, 26f, dirt);
            Path(g, "Market Link", -14.25f, 0f, 8.5f, 4f, dirt);
            Path(g, "Inn Path", 13f, 1f, 6f, 4f, dirt);
            Path(g, "South Road", 0f, -14f, 4f, 12f, dirt);
            Path(g, "Cross Road", 1f, -19f, 54f, 4f, dirt);
            Path(g, "Gate Road", 24f, -31f, 4f, 22f, dirt);
            Path(g, "Church Path", -28f, 15f, 3f, 6f, dirt);
            Path(g, "Church Link", -23.25f, 11f, 10.5f, 3f, dirt);
            Path(g, "Barn Path", -23f, -24f, 3f, 6f, dirt);

            // Diagonal path from the square to the cave (blocked for trees by distance check below)
            var d = Box("Dungeon Path", g, new Vector3(19f, 0.015f, 19.5f), new Vector3(3.5f, 0.03f, 32f), dirt, groundLayer);
            d.transform.localRotation = Quaternion.Euler(0f, 38.66f, 0f);

            var well = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            well.name = "Well";
            well.layer = wallLayer;
            well.transform.SetParent(g, false);
            well.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            well.transform.localScale = new Vector3(2.2f, 0.5f, 2.2f);
            well.GetComponent<Renderer>().sharedMaterial = Mat("Stone", 0.5f, 0.5f, 0.52f);
            well.isStatic = true;
            Box("Well Water", g, new Vector3(0f, 1.01f, 0f), new Vector3(1.4f, 0.02f, 1.4f), Mat("Water", 0.2f, 0.35f, 0.55f), 0, 0f, false);
        }

        static void BuildBuildings(Transform t)
        {
            var b = new GameObject("Buildings").transform; b.SetParent(t, false);
            var plaster = Mat("Plaster", 0.86f, 0.8f, 0.68f);
            var stone = Mat("Stone Wall", 0.7f, 0.68f, 0.64f);
            var timber = Mat("Timber", 0.55f, 0.4f, 0.27f);
            var thatch = Mat("Thatch", 0.7f, 0.6f, 0.35f);
            var planks = Mat("Floor Planks", 0.48f, 0.36f, 0.24f);
            var flagstone = Mat("Flagstone", 0.5f, 0.49f, 0.47f);
            var wood = Mat("Furniture", 0.42f, 0.29f, 0.18f);
            var dark = Mat("Hearth Stone", 0.25f, 0.24f, 0.23f);

            // ---- walk-in buildings (door faces local -z inside each shell) ----
            var guild = Shell(b, "Adventurers' Guild", new Vector2(0f, 22f), new Vector3(14f, 6f, 10f), Side.South, stone, Mat("Roof Blue", 0.25f, 0.35f, 0.55f), flagstone);
            Box("Desk", guild, new Vector3(0f, 0.55f, 2.2f), new Vector3(5f, 1.1f, 0.9f), wood, wallLayer);
            Counter(guild, "Guild Desk", new Vector3(0f, 0f, 1.1f), 5f, null, "Talk to Lira at the desk to register with the guild.");
            Spot(guild, "guild_desk", new Vector3(0f, 0f, 3.3f), 180f, true);
            Spot(guild, "guild_board", new Vector3(3.5f, 0f, 2.6f), 0f, true);
            Spot(guild, "guild_bench", new Vector3(-3.6f, 0f, -2f), 90f, true);
            Box("Notice Board", guild, new Vector3(4.5f, 1.8f, 4.55f), new Vector3(3f, 1.8f, 0.1f), Mat("Board", 0.6f, 0.5f, 0.35f), 0, 0f, false);
            Box("Bench", guild, new Vector3(-4.5f, 0.25f, -2f), new Vector3(0.6f, 0.5f, 3f), wood, wallLayer);

            var inn = Shell(b, "Inn", new Vector2(23f, 1f), new Vector3(14f, 6f, 12f), Side.West, timber, Mat("Roof Red", 0.55f, 0.25f, 0.2f), planks);
            Box("Counter", inn, new Vector3(-2.5f, 0.55f, 4.4f), new Vector3(4f, 1.1f, 0.8f), wood, wallLayer);
            Counter(inn, "Inn Counter", new Vector3(-2.5f, 0f, 3.3f), 4f, ServicePointIds.Inn, null);
            Spot(inn, "inn_counter", new Vector3(-2.5f, 0f, 5.2f), 180f, true);
            Spot(inn, "inn_kitchen", new Vector3(3.2f, 0f, 3.4f), 90f, true);
            Spot(inn, "tavern_1", new Vector3(-3.9f, 0f, -1.5f), 90f, true);
            Spot(inn, "tavern_2", new Vector3(-1.1f, 0f, -1.5f), -90f, true);
            Spot(inn, "tavern_3", new Vector3(1f, 0f, -4.4f), 0f, true);
            Spot(inn, "tavern_4", new Vector3(2.4f, 0f, -3f), -90f, true);
            Spot(inn, "tavern_5", new Vector3(-0.4f, 0f, -3f), 90f, true);
            Box("Hearth", inn, new Vector3(5.2f, 1.1f, 1.5f), new Vector3(1f, 2.2f, 3f), dark, wallLayer);
            Box("Fire", inn, new Vector3(4.6f, 0.45f, 1.5f), new Vector3(0.3f, 0.5f, 1.4f), Mat("Lantern Glass", 1f, 0.8f, 0.45f), 0, 0f, false);
            PointLight(inn, new Vector3(4.2f, 1f, 1.5f), new Color(1f, 0.55f, 0.25f), 2.5f, 7f);
            Counter(inn, "Hearth Use", new Vector3(3.9f, 0f, 1.5f), 2.5f, ServicePointIds.Hearth, null);
            Box("Table 1", inn, new Vector3(-2.5f, 0.4f, -1.5f), new Vector3(1.6f, 0.8f, 1.6f), wood, wallLayer);
            Box("Table 2", inn, new Vector3(1f, 0.4f, -3f), new Vector3(1.6f, 0.8f, 1.6f), wood, wallLayer);
            Box("Stairs Up", inn, new Vector3(4.5f, 0.9f, 5.2f), new Vector3(2f, 1.8f, 1.2f), wood, wallLayer);

            var smith = Shell(b, "Blacksmith", new Vector2(-25f, 7f), new Vector3(9f, 4.5f, 8f), Side.East, timber, Mat("Roof Dark", 0.3f, 0.25f, 0.22f), flagstone);
            Box("Counter", smith, new Vector3(0f, 0.5f, 1.6f), new Vector3(3f, 1f, 0.8f), wood, wallLayer);
            Counter(smith, "Smith Counter", new Vector3(0f, 0f, 0.6f), 3f, "shop_blacksmith", null);
            Spot(smith, "smith_counter", new Vector3(0f, 0f, 2.5f), 180f, true);
            Spot(smith, "smith_anvil", new Vector3(1.2f, 0f, 3.2f), 90f, true);
            Box("Forge", smith, new Vector3(-2.5f, 0.7f, 3.4f), new Vector3(2f, 1.4f, 1.3f), dark, wallLayer);
            PointLight(smith, new Vector3(-2.5f, 1.6f, 2.8f), new Color(1f, 0.45f, 0.15f), 2f, 5f);
            Box("Anvil", smith, new Vector3(2.2f, 0.4f, 3.2f), new Vector3(1f, 0.8f, 0.5f), Mat("Iron", 0.15f, 0.15f, 0.16f), wallLayer);

            var alch = Shell(b, "Alchemist", new Vector2(-25f, -3.5f), new Vector3(9f, 4.5f, 8f), Side.East, plaster, Mat("Roof Purple", 0.38f, 0.28f, 0.45f), planks);
            Box("Counter", alch, new Vector3(0f, 0.5f, 1.6f), new Vector3(3f, 1f, 0.8f), wood, wallLayer);
            Counter(alch, "Alchemist Counter", new Vector3(0f, 0f, 0.6f), 3f, "shop_alchemist", null);
            Spot(alch, "alchemist_counter", new Vector3(0f, 0f, 2.5f), 180f, true);
            Box("Shelves", alch, new Vector3(0f, 1.3f, 3.6f), new Vector3(5f, 2.6f, 0.5f), Mat("Shelf Bottles", 0.4f, 0.3f, 0.5f), wallLayer);

            var trader = Shell(b, "General Trader", new Vector2(-25f, -14f), new Vector3(9f, 4.5f, 8f), Side.East, plaster, Mat("Roof Green", 0.3f, 0.42f, 0.3f), planks);
            Box("Counter", trader, new Vector3(0f, 0.5f, 1.6f), new Vector3(3f, 1f, 0.8f), wood, wallLayer);
            Counter(trader, "Trader Counter", new Vector3(0f, 0f, 0.6f), 3f, "shop_trader", null);
            Spot(trader, "trader_counter", new Vector3(0f, 0f, 2.5f), 180f, true);
            Box("Crates", trader, new Vector3(-2.6f, 0.5f, 3f), new Vector3(1.5f, 1f, 1.5f), wood, wallLayer);
            Box("Barrels", trader, new Vector3(2.6f, 0.6f, 3f), new Vector3(1.2f, 1.2f, 1.2f), wood, wallLayer);

            // ---- outside-only buildings ----
            Building(b, "Church", new Vector2(-28f, 25f), new Vector3(10f, 7f, 14f), Side.South, Mat("Church White", 0.9f, 0.9f, 0.87f), Mat("Roof Slate", 0.4f, 0.42f, 0.46f),
                "The church is quiet. Sister Elowen arrives in step 5e.");
            Box("Bell Tower", b, new Vector3(-28f, 6f, 33.5f), new Vector3(4f, 12f, 4f), Mat("Church White", 0.9f, 0.9f, 0.87f), wallLayer);
            Block(-28f, 33.5f, 4f, 4f, 2f);

            Building(b, "House 1", new Vector2(-6f, -25.5f), new Vector3(7f, 4f, 6f), Side.North, plaster, thatch, "A villager's home.", false);
            Building(b, "House 2", new Vector2(6f, -25.5f), new Vector3(7f, 4f, 6f), Side.North, plaster, thatch, "A villager's home.", false);
            Building(b, "House 3", new Vector2(-6f, -35f), new Vector3(7f, 4f, 6f), Side.North, timber, thatch, "A villager's home.", false);
            Building(b, "House 4", new Vector2(8f, -35f), new Vector3(7f, 4f, 6f), Side.North, timber, thatch, "A villager's home.", false);

            Building(b, "Hobb's Barn", new Vector2(-30f, -27f), new Vector3(10f, 5f, 8f), Side.East, Mat("Barn Red", 0.55f, 0.3f, 0.25f), Mat("Roof Dark", 0.3f, 0.25f, 0.22f),
                "Something scratches inside the barn...");
            var field = Mat("Field", 0.45f, 0.33f, 0.2f);
            var crop = Mat("Crops", 0.45f, 0.6f, 0.25f);
            Box("Field", b, new Vector3(-31f, 0.04f, -37f), new Vector3(16f, 0.08f, 6f), field, groundLayer);
            for (int i = 0; i < 5; i++)
                Box("Crops " + i, b, new Vector3(-31f, 0.3f, -39.2f + i * 1.1f), new Vector3(15f, 0.45f, 0.4f), crop, 0, 0f, false);
            Block(-31f, -37f, 16f, 6f, 1f);

            // Outdoor spots (world space): homes, church, well, field, barn
            var spots = new GameObject("NPC Spots").transform; spots.SetParent(t, false);
            Spot(spots, "home_1", new Vector3(-6f, 0f, -21.3f), 180f, false);
            Spot(spots, "home_2", new Vector3(6f, 0f, -21.3f), 180f, false);
            Spot(spots, "home_3", new Vector3(-6f, 0f, -30.8f), 180f, false);
            Spot(spots, "home_4", new Vector3(8f, 0f, -30.8f), 180f, false);
            Spot(spots, "church_door", new Vector3(-28f, 0f, 16.5f), 0f, false);
            Spot(spots, "church_yard", new Vector3(-22f, 0f, 20f), -90f, false);
            Spot(spots, "well", new Vector3(2.2f, 0f, 0f), -90f, false);
            Spot(spots, "square_notice", new Vector3(-6f, 0f, 6f), 0f, false);
            Spot(spots, "field", new Vector3(-31f, 0f, -33f), 180f, false);
            Spot(spots, "barn_door", new Vector3(-23.8f, 0f, -27f), -90f, false);
            Spot(spots, "guild_steps", new Vector3(3f, 0f, 15.5f), 180f, false);

            var spawner = new GameObject("Residents").AddComponent<NpcSpawner>();
            spawner.transform.SetParent(t, false);
            var db = AssetDatabase.LoadAssetAtPath<Ashvale.Items.GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db != null && db.residents != null)
            {
                var sso = new SerializedObject(spawner);
                var arr = sso.FindProperty("residents");
                arr.arraySize = db.residents.Length;
                for (int i = 0; i < db.residents.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = db.residents[i];
                sso.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void Spot(Transform parent, string id, Vector3 localPos, float yaw, bool indoors)
        {
            var go = new GameObject("Spot " + id);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var sp = go.AddComponent<NpcSpot>();
            sp.id = id;
            sp.indoors = indoors;
        }

        static class ServicePointIds
        {
            public const string Inn = ServicePoint.Inn;
            public const string Hearth = ServicePoint.Hearth;
        }

        /// <summary>
        /// Hollow walk-in building. The returned root is turned so the door is on its local -z side;
        /// furniture is placed in that local space. Roof and camera-side walls hide while the hero is inside.
        /// </summary>
        static Transform Shell(Transform parent, string name, Vector2 c, Vector3 size, Side door, Material wall, Material roof, Material floor)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(c.x, 0f, c.y);
            float yaw = door == Side.South ? 0f : door == Side.West ? 90f : door == Side.North ? 180f : -90f;
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            bool alongX = door == Side.South || door == Side.North;
            float w = alongX ? size.x : size.z, d = alongX ? size.z : size.x, h = size.y;
            const float th = 0.4f, gap = 2.4f, doorH = 2.8f;
            Block(c.x, c.y, size.x, size.z, 2.5f);

            var walls = new List<Renderer>();
            var normals = new List<Vector3>();
            System.Action<string, Vector3, Vector3, Vector3> wallPart = (n, pos, sz, normal) =>
            {
                walls.Add(Box(n, root, pos, sz, wall, wallLayer).GetComponent<Renderer>());
                normals.Add(normal);
            };
            wallPart("Wall Back", new Vector3(0f, h / 2f, d / 2f - th / 2f), new Vector3(w, h, th), Vector3.forward);
            wallPart("Wall Left", new Vector3(-w / 2f + th / 2f, h / 2f, 0f), new Vector3(th, h, d - 2f * th), Vector3.left);
            wallPart("Wall Right", new Vector3(w / 2f - th / 2f, h / 2f, 0f), new Vector3(th, h, d - 2f * th), Vector3.right);
            float seg = (w - gap) / 2f;
            wallPart("Wall Front L", new Vector3(-w / 2f + seg / 2f, h / 2f, -d / 2f + th / 2f), new Vector3(seg, h, th), Vector3.back);
            wallPart("Wall Front R", new Vector3(w / 2f - seg / 2f, h / 2f, -d / 2f + th / 2f), new Vector3(seg, h, th), Vector3.back);
            wallPart("Lintel", new Vector3(0f, doorH + (h - doorH) / 2f, -d / 2f + th / 2f), new Vector3(gap, h - doorH, th), Vector3.back);
            Box("Floor", root, new Vector3(0f, 0.05f, 0f), new Vector3(w - 0.1f, 0.1f, d - 0.1f), floor, groundLayer);

            bool ridgeX = w >= d;
            float span = (ridgeX ? d : w) + 0.8f;
            float len = (ridgeX ? w : d) + 0.6f;
            var roofRoot = new GameObject("Roof").transform;
            roofRoot.SetParent(root, false);
            roofRoot.localPosition = new Vector3(0f, h, 0f);
            roofRoot.localRotation = Quaternion.Euler(0f, ridgeX ? 90f : 0f, 0f);
            roofRoot.localScale = new Vector3(1f, 0.5f, 1f);
            float s = span / Mathf.Sqrt(2f);
            var r = Box("Roof", roofRoot, Vector3.zero, new Vector3(s, s, len), roof, 0, 0f, false);
            r.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            // A flat ceiling so the room isn't open to the sky from below the roof.
            var ceiling = Box("Ceiling", root, new Vector3(0f, h - 0.05f, 0f), new Vector3(w, 0.1f, d), wall, 0, 0f, false);

            var plate = Plate(root, name, new Vector3(0f, h + span * 0.25f + 1.3f, 0f));
            PointLight(root, new Vector3(0f, h - 1f, 0f), new Color(1f, 0.82f, 0.6f), 1.4f, Mathf.Max(w, d) + 2f);
            Lamp(root, new Vector3(gap / 2f + 0.9f, 0f, -d / 2f - 1f));

            var bi = root.gameObject.AddComponent<BuildingInterior>();
            bi.interiorSize = new Vector3(w - 2f * th, h, d - 2f * th);
            bi.roof = new[] { r.GetComponent<Renderer>(), ceiling.GetComponent<Renderer>() };
            bi.walls = walls.ToArray();
            bi.wallNormals = normals.ToArray();
            bi.hideWhenInside = new[] { plate };
            return root;
        }

        /// <summary>Click target in front of a counter: a service (window) or a placeholder message.</summary>
        static void Counter(Transform parent, string name, Vector3 localPos, float width, string serviceId, string message)
        {
            var go = Interactable(parent, name, localPos, new Vector3(width, 1.6f, 1.6f));
            var sp = go.AddComponent<ServicePoint>();
            sp.serviceId = serviceId;
            sp.message = message;
            sp.range = 1.8f;
            sp.needsKeeper = serviceId != null && serviceId.StartsWith("shop_");
        }

        static void PointLight(Transform parent, Vector3 localPos, Color color, float intensity, float range)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
        }

        static void BuildCave(Transform t)
        {
            var cave = new GameObject("Mossfang Hollow Entrance").transform;
            cave.SetParent(t, false);
            cave.position = new Vector3(31f, 0f, 35f);
            cave.rotation = Quaternion.Euler(0f, 218.66f, 0f);   // mouth faces the village square
            var rock = Mat("Rock", 0.38f, 0.37f, 0.36f);
            var moss = Mat("Moss Rock", 0.3f, 0.38f, 0.28f);
            Box("Cliff", cave, new Vector3(0f, 3f, -2.5f), new Vector3(12f, 6f, 4f), rock, wallLayer).transform.localRotation = Quaternion.identity;
            Box("Rock L", cave, new Vector3(-4.8f, 2.2f, 0.3f), new Vector3(3f, 4.4f, 4f), moss, wallLayer);
            Box("Rock R", cave, new Vector3(4.8f, 2.4f, 0.3f), new Vector3(3f, 4.8f, 4f), moss, wallLayer);
            Box("Lintel", cave, new Vector3(0f, 4.2f, -0.2f), new Vector3(7f, 1.6f, 2.5f), rock, wallLayer);
            Box("Mouth", cave, new Vector3(0f, 1.7f, -0.45f), new Vector3(3.6f, 3.4f, 0.1f), Mat("Void", 0.02f, 0.02f, 0.02f), 0, 0f, false);
            Block(31f, 35f, 14f, 10f, 1f);

            var light = new GameObject("Cave Glow");
            light.transform.SetParent(cave, false);
            light.transform.localPosition = new Vector3(0f, 2f, 1.2f);
            var l = light.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(0.55f, 0.75f, 0.5f); l.intensity = 2f; l.range = 6f; l.shadows = LightShadows.None;

            var door = Interactable(cave, "Enter Mossfang Hollow", new Vector3(0f, 0f, 1.6f), new Vector3(3.6f, 3f, 1.6f));
            var dw = door.AddComponent<Doorway>();
            dw.kind = Doorway.Kind.Travel;
            dw.targetScene = GameSession.DungeonScene;
            dw.arrivalId = GameSession.ArriveDungeonTop;
            dw.range = 2.6f;
            dw.requiresRegistration = true;
            Plate(cave, "Mossfang Hollow", new Vector3(0f, 6.3f, -0.5f));

            var spawn = new GameObject("Spawn - dungeon_path").AddComponent<SpawnPoint>();
            spawn.id = GameSession.ArriveFromDungeon;
            spawn.transform.SetParent(cave, false);
            spawn.transform.localPosition = new Vector3(0f, 0f, 4.5f);
            spawn.transform.localRotation = Quaternion.identity;   // facing the square
        }

        static void BuildGate(Transform t)
        {
            var g = new GameObject("South Gate").transform; g.SetParent(t, false);
            var wood = Mat("Palisade", 0.45f, 0.33f, 0.22f);
            Box("Post L", g, new Vector3(20.6f, 2.5f, -42f), new Vector3(0.9f, 5f, 0.9f), wood, wallLayer);
            Box("Post R", g, new Vector3(27.4f, 2.5f, -42f), new Vector3(0.9f, 5f, 0.9f), wood, wallLayer);
            Box("Gate", g, new Vector3(24f, 1.8f, -42f), new Vector3(6f, 3.6f, 0.4f), Mat("Gate", 0.35f, 0.25f, 0.17f), wallLayer);
            Box("Beam", g, new Vector3(24f, 4.6f, -42f), new Vector3(7.6f, 0.6f, 0.6f), wood, 0, 0f, false);
            var door = Interactable(g, "Gate Use", new Vector3(24f, 0f, -40.8f), new Vector3(6f, 3f, 1.4f));
            var dw = door.AddComponent<Doorway>();
            dw.message = "The road south leads to other towns. The gate stays shut until the chapter is done.";
            dw.openFlag = Ashvale.Dialogue.StoryFlags.ChapterDone;
            dw.openMessage = "The gate stands open. The road south leads on to other towns \u2014 to be continued in Chapter II.";
            Plate(g, "South Gate", new Vector3(24f, 6f, -42f));
        }

        static void BuildPalisade(Transform t)
        {
            var p = new GameObject("Palisade").transform; p.SetParent(t, false);
            var wood = Mat("Palisade", 0.45f, 0.33f, 0.22f);
            const float h = 3f, th = 0.6f;
            Box("North", p, new Vector3(0f, h / 2f, 45f), new Vector3(88.6f, h, th), wood, wallLayer);
            Box("West", p, new Vector3(-44f, h / 2f, 1.5f), new Vector3(th, h, 87f), wood, wallLayer);
            Box("East", p, new Vector3(44f, h / 2f, 1.5f), new Vector3(th, h, 87f), wood, wallLayer);
            Box("South W", p, new Vector3(-11.75f, h / 2f, -42f), new Vector3(64.5f, h, th), wood, wallLayer);
            Box("South E", p, new Vector3(35.75f, h / 2f, -42f), new Vector3(16.5f, h, th), wood, wallLayer);
        }

        static void BuildTrees(Transform t)
        {
            var root = new GameObject("Trees").transform; root.SetParent(t, false);
            var bark = Mat("Bark", 0.4f, 0.28f, 0.18f);
            var leaves = Mat("Leaves", 0.22f, 0.42f, 0.2f);
            var leaves2 = Mat("Leaves Light", 0.32f, 0.5f, 0.22f);
            var rng = new System.Random(7);
            int placed = 0;
            for (int attempt = 0; attempt < 600 && placed < 70; attempt++)
            {
                var p = new Vector2((float)rng.NextDouble() * 84f - 42f, (float)rng.NextDouble() * 83f - 40f);
                if (IsBlocked(p)) continue;
                blocked.Add(new Rect(p.x - 2.5f, p.y - 2.5f, 5f, 5f));   // keep trees apart
                float s = 0.8f + (float)rng.NextDouble() * 0.5f;
                var tree = new GameObject("Tree").transform;
                tree.SetParent(root, false);
                tree.localPosition = new Vector3(p.x, 0f, p.y);
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.name = "Trunk"; trunk.layer = wallLayer; trunk.isStatic = true;
                trunk.transform.SetParent(tree, false);
                trunk.transform.localPosition = new Vector3(0f, 1.5f * s, 0f);
                trunk.transform.localScale = new Vector3(0.5f * s, 1.5f * s, 0.5f * s);
                trunk.GetComponent<Renderer>().sharedMaterial = bark;
                var top = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                top.name = "Canopy"; top.isStatic = true;
                Object.DestroyImmediate(top.GetComponent<Collider>());
                top.transform.SetParent(tree, false);
                top.transform.localPosition = new Vector3(0f, 4f * s, 0f);
                top.transform.localScale = new Vector3(3.4f, 3f, 3.4f) * s;
                top.GetComponent<Renderer>().sharedMaterial = rng.NextDouble() < 0.5 ? leaves : leaves2;
                placed++;
            }
        }

        // ---------------- helpers ----------------

        static void Building(Transform parent, string name, Vector2 c, Vector3 size, Side door, Material wall, Material roof, string message, bool lamp = true)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(c.x, 0f, c.y);
            Box("Walls", root, new Vector3(0f, size.y / 2f, 0f), size, wall, wallLayer);
            Block(c.x, c.y, size.x, size.z, 2.5f);

            // Gable roof: a cube turned 45 degrees and squashed, ridge along the long side.
            bool ridgeX = size.x >= size.z;
            float span = (ridgeX ? size.z : size.x) + 0.8f;
            float len = (ridgeX ? size.x : size.z) + 0.6f;
            var roofRoot = new GameObject("Roof").transform;
            roofRoot.SetParent(root, false);
            roofRoot.localPosition = new Vector3(0f, size.y, 0f);
            roofRoot.localRotation = Quaternion.Euler(0f, ridgeX ? 90f : 0f, 0f);
            roofRoot.localScale = new Vector3(1f, 0.5f, 1f);
            float s = span / Mathf.Sqrt(2f);
            var r = Box("Roof", roofRoot, Vector3.zero, new Vector3(s, s, len), roof, 0, 0f, false);
            r.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            float peak = span * 0.25f;

            var outward = Out(door);
            float half = door == Side.North || door == Side.South ? size.z / 2f : size.x / 2f;
            var facade = outward * half;
            bool alongX = door == Side.North || door == Side.South;
            Box("Door", root, facade + outward * 0.05f + Vector3.up * 1.2f, alongX ? new Vector3(1.6f, 2.4f, 0.2f) : new Vector3(0.2f, 2.4f, 1.6f),
                Mat("Door", 0.3f, 0.2f, 0.12f), 0, 0f, false);
            var it = Interactable(root, "Door Use", facade + outward * 1.3f, new Vector3(2.2f, 2.6f, 2.2f));
            it.AddComponent<Doorway>().message = message;
            Plate(root, name, new Vector3(0f, size.y + peak + 1.3f, 0f));
            if (lamp) Lamp(root, facade + outward * 1.0f + Vector3.Cross(Vector3.up, outward) * 1.7f);
        }

        static void Lamp(Transform parent, Vector3 localPos)
        {
            var root = new GameObject("Lamp").transform;
            root.SetParent(parent, false);
            root.localPosition = localPos;
            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "Post"; post.isStatic = true;
            Object.DestroyImmediate(post.GetComponent<Collider>());
            post.transform.SetParent(root, false);
            post.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            post.transform.localScale = new Vector3(0.15f, 1.25f, 0.15f);
            post.GetComponent<Renderer>().sharedMaterial = Mat("Iron", 0.15f, 0.15f, 0.16f);
            Box("Lantern", root, new Vector3(0f, 2.6f, 0f), new Vector3(0.35f, 0.4f, 0.35f), Mat("Lantern Glass", 1f, 0.8f, 0.45f), 0, 0f, false);
            var go = new GameObject("Light");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, 2.6f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.72f, 0.4f); l.intensity = 2.5f; l.range = 10f; l.shadows = LightShadows.None;
            lamps.Add(l);
        }

        static Vector3 Out(Side s)
        {
            switch (s)
            {
                case Side.North: return Vector3.forward;
                case Side.East: return Vector3.right;
                case Side.South: return Vector3.back;
                default: return Vector3.left;
            }
        }

        static GameObject Interactable(Transform parent, string name, Vector3 localPos, Vector3 colliderSize)
        {
            var go = new GameObject(name);
            go.layer = interactLayer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var col = go.AddComponent<BoxCollider>();
            col.size = colliderSize;
            col.center = new Vector3(0f, colliderSize.y * 0.5f, 0f);
            return go;
        }

        static GameObject Plate(Transform parent, string text, Vector3 localPos)
        {
            var go = new GameObject("Name Plate");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = 0.11f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(1f, 0.95f, 0.8f);
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            go.AddComponent<Billboard>();
            return go;
        }

        static void Path(Transform parent, string name, float x, float z, float w, float d, Material m)
        {
            Box(name, parent, new Vector3(x, 0.015f, z), new Vector3(w, 0.03f, d), m, groundLayer);
            Block(x, z, w, d, 1.5f);
        }

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material m, int layer, float yaw = 0f, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = layer;
            go.isStatic = true;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static void Block(float x, float z, float w, float d, float margin)
            => blocked.Add(new Rect(x - w / 2f - margin, z - d / 2f - margin, w + margin * 2f, d + margin * 2f));

        static bool IsBlocked(Vector2 p)
        {
            foreach (var r in blocked) if (r.Contains(p)) return true;
            // diagonal dungeon path: square corner (9,7) to cave (31,35)
            var a = new Vector2(9f, 7f); var b = new Vector2(31f, 35f);
            var ab = b - a;
            float tt = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * tt) < 4f;
        }

        static Material Mat(string name, float r, float g, float b)
        {
            if (mats.TryGetValue(name, out var cached)) return cached;
            if (!AssetDatabase.IsValidFolder(MaterialDir)) AssetDatabase.CreateFolder("Assets/_Game/Materials", "Town");
            string path = MaterialDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", new Color(r, g, b));
            m.SetFloat("_Smoothness", 0.1f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            mats[name] = m;
            return m;
        }

        static void AddToBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == ScenePath);
            int at = list.FindIndex(s => s.path.EndsWith("/Title.unity")) + 1;   // after the title screen, if any
            list.Insert(at, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
