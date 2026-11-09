using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Assault;
using Ashvale.Items;
using Ashvale.Quests;
using Ashvale.Wildwood;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter XI's jungle (build plan step 4; design §2, §3, §13): Scenes/Chapter11 Jungle/Jungle.unity — the
    /// <see cref="JungleManager"/> and two <see cref="JungleRegion"/>s 2 km apart, each a walled square about 660 m across
    /// with a winding route of about 2.5 km (a 15–20 minute walk with the Three): day 1 the river lowlands (the river
    /// along the west edge, swamp pools, crocodiles, leeches, mosquitoes at dusk), day 2 the high forest (dry and steep,
    /// an older kingdom's ruins, jaguars, constrictors, beetles; the ridge over the lake). Each region's camp is at its
    /// start; the exit is the next camp. Stand-in looks from the forest and canopy kits until the jungle kit (step 10).
    /// Menu "Ashvale/Chapter 11/Build Jungle (scene)".
    /// </summary>
    public static partial class WildwoodBuilder
    {
        public const string JungleDir = "Assets/_Game/Scenes/Chapter11 Jungle", JunglePath = JungleDir + "/Jungle.unity";
        const string JungleMatDir = "Assets/_Game/Materials/Jungle", JungleEnemyDir = "Assets/_Game/Data/Enemies/Jungle", JungleItemDir = "Assets/_Game/Data/Items/Jungle";
        const float JHalf = JungleMap.Half;
        static Material mJGround, mJWater, mJRuin;

        static Vector3 JungleOrigin(int region) => JungleMap.Origin(region);
        static Vector3[] JungleRoute(int region) => JungleMap.Route(region);

        [MenuItem("Ashvale/Chapter 11/Build Jungle (scene)")]
        public static void BuildJungle()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Jungle] stop play mode first"); return; }
            groundLayer = LayerMask.NameToLayer("Ground"); wallLayer = LayerMask.NameToLayer("Wall");
            interactLayer = LayerMask.NameToLayer("Interactable"); triggerLayer = LayerMask.NameToLayer("Trigger");
            foreach (var (root, name) in new[] { ("Assets/_Game/Materials", "Jungle"), ("Assets/_Game/Data/Enemies", "Jungle"), ("Assets/_Game/Data/Items", "Jungle"), ("Assets/_Game/Scenes", "Chapter11 Jungle") })
                if (!AssetDatabase.IsValidFolder(root + "/" + name)) AssetDatabase.CreateFolder(root, name);
            JungleItems();
            JungleQuests();
            var defs = JungleCreatures();
            AssetDatabase.SaveAssets();

            var scene = BuilderUtil.NewEmptyScene();
            CapitalShape.Bank = new MeshBank(JungleDir + "/Jungle-Meshes");   // the city's meshes beside the scene, not in it
            Materials();
            JungleMaterials();
            Lighting();
            RenderSettings.fogStartDistance = 30f; RenderSettings.fogEndDistance = 105f; RenderSettings.fogColor = new Color(0.36f, 0.46f, 0.38f);
            var dn = Object.FindFirstObjectByType<DayNightLighting>();
            if (dn != null) { var so = new SerializedObject(dn); so.FindProperty("fogStart").floatValue = 30f; so.FindProperty("fogEnd").floatValue = 105f; so.ApplyModifiedPropertiesWithoutUndo(); }

            var mgrGo = new GameObject("Jungle");
            var mgr = mgrGo.AddComponent<JungleManager>();
            mgrGo.AddComponent<JungleDay>();
            var surfaces = new List<NavMeshSurface>();
            var regions = new List<JungleRegion>();
            for (int r = AssaultStory.Lowlands; r <= AssaultStory.HighForest; r++)
            {
                var reg = JungleRegionBuild(mgrGo.transform, r, defs);
                regions.Add(reg);
                surfaces.Add(reg.GetComponent<NavMeshSurface>());
            }
            // the Capital far over the lake, north of the high forest, low on its island (the ridge looks down at it)
            Vector3 capAt = JungleOrigin(AssaultStory.HighForest) + new Vector3(-60f, -28f, JHalf + 900f);
            var lake = BuilderUtil.Shape(PrimitiveType.Plane, "Crown Mere", mgrGo.transform, capAt + new Vector3(0f, -0.2f, -200f), new Vector3(200f, 1f, 160f), mJWater, false, null, true);
            lake.isStatic = true;
            AssaultKitSetup.Piece("AK_Island", mgrGo.transform, capAt + Vector3.up * 0.4f, Quaternion.identity, new Vector3(320f, 1f, 320f));
            var capital = CapitalShape.Build(mgrGo.transform, capAt, false);

            Physics.SyncTransforms();
            for (int i = 0; i < surfaces.Count; i++)
            {
                surfaces[i].BuildNavMesh();
                string nav = JungleDir + "/NavMesh-Jungle-" + (i + 1) + ".asset";
                AssetDatabase.DeleteAsset(nav);
                AssetDatabase.CreateAsset(surfaces[i].navMeshData, nav);
            }
            var walkers = JungleWalkers(mgrGo.transform, regions[0]);
            var mso = new SerializedObject(mgr);
            mso.FindProperty("enemyPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyAI>("Assets/_Game/Prefabs/Enemy.prefab");
            mso.FindProperty("capital").objectReferenceValue = capital;
            mso.FindProperty("vaelor").objectReferenceValue = walkers[0];
            mso.FindProperty("ezra").objectReferenceValue = walkers[1];
            mso.FindProperty("nyx").objectReferenceValue = walkers[2];
            mso.ApplyModifiedPropertiesWithoutUndo();
            for (int i = 1; i < regions.Count; i++) regions[i].gameObject.SetActive(false);

            ScenePacker.Pack(scene, JungleDir + "/Jungle-Scatter.asset");   // the plain kit pieces out of the scene file too
            EditorSceneManager.SaveScene(scene, JunglePath);
            CapitalShape.Bank = null;
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(sc => sc.path == JunglePath)) scenes.Add(new EditorBuildSettingsScene(JunglePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Jungle] scene built: " + JunglePath);
        }

        static void JungleMaterials()
        {
            AssaultKitSetup.Run();   // Chapter XI's own kit (Blender/tools/assault_kit.py)
            mJGround = BuilderUtil.LitMaterial(JungleMatDir + "/JG Ground.mat", new Color(0.2f, 0.27f, 0.13f), 0.05f);
            mJWater = BuilderUtil.LitMaterial(JungleMatDir + "/JG Water.mat", new Color(0.16f, 0.22f, 0.15f), 0.92f);
            mJRuin = BuilderUtil.LitMaterial(JungleMatDir + "/JG Ruin Stone.mat", new Color(0.42f, 0.44f, 0.36f), 0.1f);
        }

        // ================================================================= data: items, quests, creatures

        static void JungleItems()
        {
            ItemDefinition Make(string id, string name, string desc, string icon, Color c, ItemCategory cat, int value, int stack)
            {
                string path = JungleItemDir + "/" + id + ".asset";
                var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, path); }
                d.id = id; d.displayName = name; d.description = desc; d.category = cat; d.slot = EquipSlot.None;
                d.value = value; d.weight = 0.1f; d.maxStack = stack; d.iconColor = c; d.shortLabel = name.Substring(0, 1);
                d.icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Resources/Icons/" + icon + ".png");
                EditorUtility.SetDirty(d);
                return d;
            }
            var made = new List<ItemDefinition>();
            var herb = Make(AssaultStory.JungleHerb, "Fever Leaf", "A broad, furred leaf that smells of pepper. Nyx's fever cure: chew it raw, or brew it at a camp into a draught that keeps.",
                "item_cave_herb", new Color(0.45f, 0.7f, 0.35f), ItemCategory.Consumable, 12, 10);
            herb.curesFever = true; herb.restoreHealth = 60f; made.Add(herb);
            var draught = Make(AssaultStory.FeverDraught, "Fever Draught", "Green, bitter, and it works. Brewed from the fever leaf by a camp fire.",
                "item_minor_health_potion", new Color(0.4f, 0.75f, 0.45f), ItemCategory.Consumable, 30, 10);
            draught.curesFever = true; draught.restoreHealth = 180f; made.Add(draught);
            made.Add(Make(AssaultStory.CrocHide, "Crocodile Hide", "A thick, ridged hide. Worth good money to a tanner, somewhere with tanners.", "item_jackal_pelt", new Color(0.35f, 0.42f, 0.28f), ItemCategory.Material, 60, 10));
            made.Add(Make(AssaultStory.JaguarPelt, "Jaguar Pelt", "Gold, with black rosettes. Someone in the Capital would pay for it, if you weren't there to kill them.", "item_jackal_pelt", new Color(0.8f, 0.62f, 0.3f), ItemCategory.Material, 90, 10));
            made.Add(Make(AssaultStory.BeetleShell, "Beetle Shell", "A plate of black shell as big as a shield, light and hard.", "item_scarab_shell", new Color(0.2f, 0.22f, 0.28f), ItemCategory.Material, 45, 10));
            var n1 = Make(AssaultStory.RuinNote1, "Rubbing of a Carving", "Charcoal on cloth, from a stone in the ruins: a crowned woman holding a ring of keys over a kneeling city. Under it, a line in an old script nobody uses now. Vaelor reads it slowly: “She keeps the doors, and the doors keep us.”",
                "item_chart_leaf", new Color(0.6f, 0.58f, 0.5f), ItemCategory.Quest, 0, 1);
            var n2 = Make(AssaultStory.RuinNote2, "Rubbing of a Lintel", "From a fallen doorway: a line of crowned women, each with the same silver ring, the last one's face worn away. Nyx: “A family that kept a kingdom. Then a city. Then nothing, apparently.”",
                "item_chart_leaf", new Color(0.6f, 0.58f, 0.5f), ItemCategory.Quest, 0, 1);
            made.Add(n1); made.Add(n2);
            made.Add(Make(AssaultStory.MapsBook, "The Capital's Plans", "Vaelor's copies of the plans: the island and its three walls, the gates, the drains, and the Keep's floors. Tab to look (in the Capital, it shows where you are).",
                "item_hollow_map", new Color(0.8f, 0.72f, 0.5f), ItemCategory.Quest, 0, 1));
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db == null) return;
            var so = new SerializedObject(db);
            var list = so.FindProperty("items");
            foreach (var it in made)
            {
                bool have = false;
                for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == it) have = true;
                if (have) continue;
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = it;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void JungleQuests()
        {
            Quest(AssaultStory.QuestRiver, "Out of the River", "The river carried the four of you out from under the burning camp. Nothing left but each other. Get away from the water, find dry ground, and make camp for the night.",
                "", JungleManager.CampMadeFlag, "Find dry ground and make camp", 300);
            Quest(AssaultStory.QuestMarch, "To the Capital", "Two days east through the jungle, on foot: Vaelor won't spend his strength folding you there. Keep up with the Three, reach a camp before each dusk, and come out on the shore of the Crown Mere.",
                "", JungleManager.Day2Done, "Reach the lake shore by the second dusk", 1500);
        }

        /// <summary>The jungle's creatures (level 95–100: Chapter X's numbers a step up). Stand-in looks by kind until the
        /// Blender models (Resources/Creatures/&lt;model&gt;) are made and approved.</summary>
        static Dictionary<JungleCreature.Kind, EnemyDefinition> JungleCreatures()
        {
            string was = enemyDir;
            enemyDir = JungleEnemyDir;
            var d = new Dictionary<JungleCreature.Kind, EnemyDefinition>();
            try
            {
                var croc = Animal("c11_crocodile", "Crocodile", CreatureKind.Snake, "Crocodile", new Color(0.24f, 0.32f, 0.2f), 640f, 52f, 4.2f, 9f, 190);
                croc.scale = 2.2f; croc.windup = 0.75f; croc.attackRange = 2.2f; croc.knockback = 2f; croc.leashRange = 14f;
                croc.lootTable = JungleLoot("Loot_c11_croc", (AssaultStory.CrocHide, 0.8f, 1, 1), ("item_raw_meat", 0.7f, 1, 2));
                var mosq = Animal("c11_mosquito", "Giant Mosquito", CreatureKind.Bat, "GiantMosquito", new Color(0.35f, 0.3f, 0.25f), 160f, 18f, 6.5f, 16f, 60);
                mosq.scale = 0.9f; mosq.windup = 0.35f; mosq.attackCooldown = 1.6f; mosq.packAlertRadius = 14f;
                var leech = Animal("c11_leech", "Giant Leech", CreatureKind.Centipede, "Leech", new Color(0.18f, 0.14f, 0.12f), 220f, 22f, 2.2f, 7f, 70);
                leech.scale = 0.8f;
                var snake = Animal("c11_constrictor", "Constrictor", CreatureKind.Snake, "Constrictor", new Color(0.4f, 0.36f, 0.18f), 560f, 44f, 3.6f, 8f, 170);
                snake.scale = 1.9f; snake.windup = 0.7f; snake.attackRange = 1.8f;
                snake.lootTable = JungleLoot("Loot_c11_snake", ("item_snake_skin", 0.8f, 1, 1));
                var cat = Animal("c11_jaguar", "Jaguar", CreatureKind.Jackal, "Jaguar", new Color(0.78f, 0.6f, 0.28f), 600f, 58f, 7.2f, 16f, 210);
                cat.scale = 1.5f; cat.windup = 1.1f; cat.attackRange = 2.4f; cat.knockback = 2.5f; cat.leashRange = 50f;
                cat.lootTable = JungleLoot("Loot_c11_jaguar", (AssaultStory.JaguarPelt, 0.8f, 1, 1), ("item_raw_meat", 0.8f, 1, 2));
                var beetle = Animal("c11_beetle", "Giant Beetle", CreatureKind.Scarab, "GiantBeetle", new Color(0.12f, 0.14f, 0.2f), 520f, 40f, 3.4f, 10f, 150);
                beetle.scale = 1.7f; beetle.armor = 60f; beetle.packAlertRadius = 16f;
                beetle.resistances = new[] { new Combat.Resistance { type = Combat.DamageType.Physical, multiplier = 0.7f }, new Combat.Resistance { type = Combat.DamageType.Fire, multiplier = 1.6f } };
                beetle.lootTable = JungleLoot("Loot_c11_beetle", (AssaultStory.BeetleShell, 0.7f, 1, 1));
                foreach (var e in new[] { croc, mosq, leech, snake, cat, beetle }) EditorUtility.SetDirty(e);
                d[JungleCreature.Kind.Crocodile] = croc; d[JungleCreature.Kind.Mosquito] = mosq; d[JungleCreature.Kind.Leech] = leech;
                d[JungleCreature.Kind.Constrictor] = snake; d[JungleCreature.Kind.Jaguar] = cat; d[JungleCreature.Kind.Beetle] = beetle;
            }
            finally { enemyDir = was; }
            return d;
        }

        static LootTable JungleLoot(string id, params (string item, float chance, int min, int max)[] entries)
        {
            const string dir = "Assets/_Game/Data/Loot/Jungle";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Loot", "Jungle");
            string path = dir + "/" + id + ".asset";
            var t = AssetDatabase.LoadAssetAtPath<LootTable>(path);
            if (t == null) { t = ScriptableObject.CreateInstance<LootTable>(); AssetDatabase.CreateAsset(t, path); }
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var list = new List<LootEntry>();
            foreach (var e in entries) { var it = db != null ? db.FindItem(e.item) : null; if (it != null) list.Add(new LootEntry { item = it, chance = e.chance, min = e.min, max = e.max }); }
            t.entries = list.ToArray(); t.goldMin = 0; t.goldMax = 0; t.gearChance = 0f;
            EditorUtility.SetDirty(t);
            return t;
        }

        // ================================================================= a region

        static JungleRegion JungleRegionBuild(Transform parent, int index, Dictionary<JungleCreature.Kind, EnemyDefinition> defs)
        {
            bool low = index == AssaultStory.Lowlands;
            var go = new GameObject("Region " + index + " - " + JungleManager.RegionName(index));
            go.transform.SetParent(parent, false);
            go.transform.position = JungleOrigin(index);
            var region = go.AddComponent<JungleRegion>();
            region.index = index;
            var surface = go.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << groundLayer) | (1 << wallLayer);
            var t = go.transform;

            var ground = BuilderUtil.Shape(PrimitiveType.Plane, "Ground", t, Vector3.zero, new Vector3(JHalf / 5f, 1f, JHalf / 5f), mJGround, true, null, true);
            ground.layer = groundLayer; ground.isStatic = true;
            for (int side = 0; side < 4; side++)
            {
                Vector3 c = side == 0 ? new Vector3(0f, 2f, JHalf) : side == 1 ? new Vector3(0f, 2f, -JHalf) : side == 2 ? new Vector3(JHalf, 2f, 0f) : new Vector3(-JHalf, 2f, 0f);
                Vector3 size = side < 2 ? new Vector3(JHalf * 2f + 4f, 4f, 2f) : new Vector3(2f, 4f, JHalf * 2f + 4f);
                Box("Edge", t, c, size, null, wallLayer);
            }

            var route = JungleRoute(index);
            var paths = new List<Vector3[]> { route };
            var keepClear = new List<Vector4>();
            foreach (var p in route) keepClear.Add(new Vector4(p.x, p.z, 9f, 0f));
            var trail = new GameObject("Trail").transform; trail.SetParent(t, false);
            for (int i = 0; i + 1 < route.Length; i++) MudWay(trail, route[i], route[i + 1], 3f, 14000 + index * 100 + i);
            var routeRoot = new GameObject("Route").transform; routeRoot.SetParent(t, false);
            var routeT = new Transform[route.Length];
            for (int i = 0; i < route.Length; i++) { routeT[i] = new GameObject("Stop " + i).transform; routeT[i].SetParent(routeRoot, false); routeT[i].localPosition = route[i]; }
            region.route = routeT;

            // the camp at the start; the exit (the next camp) at the route's end
            Vector3 campAt = route[0] + new Vector3(0f, 0f, -18f);
            keepClear.Add(new Vector4(campAt.x, campAt.z, 14f, 0f));
            region.camp = JungleCampAt(t, campAt, index == AssaultStory.Lowlands ? 0 : 1, low);
            region.campYaw = 0f;
            region.campSpots = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                region.campSpots[i] = new GameObject("Camp Spot " + i).transform;
                region.campSpots[i].SetParent(t, false);
                region.campSpots[i].localPosition = campAt + Quaternion.Euler(0f, 60f + i * 95f, 0f) * Vector3.forward * 3.2f;
            }
            region.exit = new GameObject("Exit (next camp)").transform;
            region.exit.SetParent(t, false); region.exit.localPosition = route[route.Length - 1];
            AKit("AK_CampRing", region.exit, Vector3.zero, 30f, 1f);

            var dens = go.AddComponent<JungleDens>();
            var denList = new List<JungleDens.Den>();
            void Den(string id, JungleCreature.Kind k, Vector3 at, int count, bool dusk = false)
            {
                if (!defs.TryGetValue(k, out var def)) return;
                denList.Add(new JungleDens.Den { id = id, kind = def, behaviour = k, at = at, count = count, duskOnly = dusk });
            }

            if (low)
            {
                // the river down the west edge; they come ashore on its sandbank at the south-west corner
                var river = new GameObject("River").transform; river.SetParent(t, false);
                for (float z = -JHalf + 20f; z < JHalf; z += 40f) AKit("AK_RiverReach", river, new Vector3(-JHalf + 24f, 0.03f, z), 0f, 1f);   // 36 m wide, 40 m a piece
                Box("River Bank", t, new Vector3(-JHalf + 4f, 2f, 0f), new Vector3(4f, 4f, JHalf * 2f), null, wallLayer);   // too deep to swim the far side
                Water(t, new Vector3(-JHalf + 24f, 0f, 0f), new Vector2(17f, JHalf), true);
                growthClear.Add(new Vector4(-JHalf + 24f, 0f, 19f, JHalf));
                region.sandbank = new GameObject("Sandbank").transform;
                region.sandbank.SetParent(t, false);
                region.sandbank.localPosition = new Vector3(-JHalf + 46f, 0f, -290f);
                region.sandbank.localRotation = Quaternion.Euler(0f, 90f, 0f);   // facing out of the river, east
                AKit("AK_Sandbank", t, new Vector3(-JHalf + 44f, 0.02f, -290f), 0f, 1f);   // 16 x 22 m
                keepClear.Add(new Vector4(-JHalf + 44f, -290f, 14f, 0f));
                // swamp pools along the way: wading water, reeds; crocodiles in the river and the big pools, leeches in the small
                var pools = new[] { new Vector3(-60f, 0f, -200f), new Vector3(90f, 0f, -110f), new Vector3(-110f, 0f, 10f), new Vector3(60f, 0f, 120f), new Vector3(-30f, 0f, 220f), new Vector3(160f, 0f, -300f) };
                for (int i = 0; i < pools.Length; i++)
                {
                    var p = pools[i];
                    float rx = 14f + (i % 3) * 5f, rz = 10f + (i % 2) * 6f;
                    var pool = AssaultKitSetup.Piece("AK_SwampPool", t, p + Vector3.up * 0.03f, Quaternion.identity, new Vector3(rx, 1f, rz));   // radius 1, scaled
                    if (pool != null) pool.name = "Swamp Pool " + i;
                    Water(t, p, new Vector2(rx, rz), false);
                    growthClear.Add(new Vector4(p.x, p.z, rx + 1f, rz + 1f));
                    for (int k = 0; k < 10; k++) { float a = k * Mathf.PI * 2f / 10f; AKit(k % 2 == 0 ? "AK_Papyrus" : "AK_Rushes", t, p + new Vector3(Mathf.Sin(a) * (rx + 0.6f), 0f, Mathf.Cos(a) * (rz + 0.6f)), k * 37f, 1.2f); }
                    AKit("AK_LotusPads", t, p + new Vector3(2f, 0.04f, 1f), i * 50f, 1.4f);
                    if (i % 2 == 0) Den("croc_pool_" + i, JungleCreature.Kind.Crocodile, p, 1);
                    else Den("leech_pool_" + i, JungleCreature.Kind.Leech, p, 3);
                    Den("mosq_pool_" + i, JungleCreature.Kind.Mosquito, p + new Vector3(rx + 6f, 0f, 0f), 4, true);
                }
                for (int i = 0; i < 4; i++) Den("croc_river_" + i, JungleCreature.Kind.Crocodile, new Vector3(-JHalf + 24f, 0f, -200f + i * 140f), 1);
                Den("snake_low_1", JungleCreature.Kind.Constrictor, new Vector3(120f, 0f, 40f), 1);
                Den("beetle_low_1", JungleCreature.Kind.Beetle, new Vector3(-150f, 0f, 160f), 2);
                // finds: fever leaves near the pools, food, a waterskin's worth of fruit, a dead traveller's pack
                JungleFindAt(t, "herb_low_1", new Vector3(-40f, 0f, -185f), new[] { AssaultStory.JungleHerb }, new[] { 2 }, "Fever leaf, the furred kind Nyx showed you. You pick a handful.", false);
                JungleFindAt(t, "herb_low_2", new Vector3(110f, 0f, 135f), new[] { AssaultStory.JungleHerb }, new[] { 2 }, "More fever leaf, growing in the wet.", false);
                JungleFindAt(t, "fruit_low_1", new Vector3(170f, 0f, -240f), new[] { "item_raw_meat" }, new[] { 0 }, "", false);
                JungleFindAt(t, "pack_low_1", new Vector3(-180f, 0f, 80f), new[] { "item_minor_health_potion", AssaultStory.JungleHerb }, new[] { 2, 1 }, "A rotten pack on a dead man's back. Somebody else tried to cross this swamp.", true);
            }
            else
            {
                // the older kingdom's ruins: fallen columns, stones, a broken stair
                var ruins = new[] { new Vector3(-130f, 0f, -40f), new Vector3(60f, 0f, 60f), new Vector3(-60f, 0f, 200f), new Vector3(180f, 0f, -170f) };
                for (int i = 0; i < ruins.Length; i++)
                {
                    var c = ruins[i];
                    keepClear.Add(new Vector4(c.x, c.z, 16f, 0f));
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k * Mathf.PI * 2f / 6f;
                        var col = AKit("AK_RuinPillar", t, c + new Vector3(Mathf.Sin(a) * 9f, 0f, Mathf.Cos(a) * 9f), k * 23f, k % 3 == 0 ? 0.6f : 1f);
                        if (col != null && k % 3 == 1) col.transform.localRotation = Quaternion.Euler(84f, k * 40f, 0f);   // fallen
                        if (col != null && k % 3 != 1) Solid(col, new Vector3(1.4f, 4f, 1.4f));
                    }
                    AKit("AK_RuinStones", t, c + new Vector3(3f, 0f, -2f), i * 40f, 1.6f);
                    AKit("AK_RuinBlock", t, c + new Vector3(-4f, 0f, 4f), i * 70f, 1.2f);
                    AKit("AK_MossMound", t, c, 0f, 2f);
                    Den("beetle_ruin_" + i, JungleCreature.Kind.Beetle, c + new Vector3(0f, 0f, 14f), 2 + i % 2);
                }
                JungleFindAt(t, "note_ruin_1", ruins[0] + new Vector3(0f, 0f, 2f), new[] { AssaultStory.RuinNote1 }, new[] { 1 }, "A carving under the moss. You take a rubbing of it.", false);
                JungleFindAt(t, "note_ruin_2", ruins[2] + new Vector3(2f, 0f, 0f), new[] { AssaultStory.RuinNote2 }, new[] { 1 }, "A fallen lintel with faces cut into it. You take a rubbing.", false);
                JungleFindAt(t, "chest_ruin_1", ruins[1] + new Vector3(-3f, 0f, 3f), new[] { "item_minor_health_potion", "item_minor_mana_potion" }, new[] { 3, 2 }, "An old chest, its lid rotted through. Someone hid potions in it, not so long ago.", true);
                JungleFindAt(t, "chest_ruin_2", ruins[3] + new Vector3(3f, 0f, -3f), new[] { AssaultStory.JungleHerb, "item_minor_health_potion" }, new[] { 3, 2 }, "A cache under the stones. Fever leaf, dried, and potions.", true);
                JungleFindAt(t, "herb_high_1", new Vector3(-200f, 0f, -120f), new[] { AssaultStory.JungleHerb }, new[] { 2 }, "Fever leaf.", false);
                for (int i = 0; i < 3; i++) Den("jaguar_" + i, JungleCreature.Kind.Jaguar, new Vector3(-180f + i * 170f, 0f, -60f + i * 110f), 1);
                for (int i = 0; i < 3; i++) Den("snake_high_" + i, JungleCreature.Kind.Constrictor, new Vector3(150f - i * 140f, 0f, -230f + i * 170f), 1);
                Den("mosq_high_1", JungleCreature.Kind.Mosquito, new Vector3(-170f, 0f, 160f), 3, true);
                // the ridge over the lake: the north edge, half way along the route
                region.ridge = new GameObject("Ridge").transform;
                region.ridge.SetParent(t, false);
                region.ridge.localPosition = route[JungleMap.RidgeStop];
                region.ridge.localRotation = Quaternion.identity;   // facing north, over the lake
                AKit("AK_RidgeRock", t, route[5] + new Vector3(-30f, 0f, -14f), 90f, 1.2f);   // beside the lookout, never in front of it
                keepClear.Add(new Vector4(route[5].x, route[5].z, 16f, 0f));
            }
            dens.SetDens(denList.ToArray());

            JungleTrees(t, index, paths, keepClear);
            JungleUndergrowth(t, index, paths, keepClear);
            JungleGrowth(t, index, paths, keepClear);
            return region;
        }

        /// <summary>A piece of Chapter XI's own kit (Blender/tools/assault_kit.py, Art/Resources/Assault).</summary>
        static GameObject AKit(string name, Transform parent, Vector3 local, float yaw, float scale, bool isStatic = true)
            => AssaultKitSetup.Piece(name, parent, local, yaw, scale, isStatic);

        /// <summary>A trodden mud way from <paramref name="a"/> to <paramref name="b"/> (local), <paramref name="w"/> wide:
        /// mud patches laid along it, overlapping, each a little turned.</summary>
        static void MudWay(Transform parent, Vector3 a, Vector3 b, float w, int seed)
        {
            Vector3 d = b - a; d.y = 0f; float len = d.magnitude; if (len < 0.1f) return;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - 90f, s = w / 3.6f;   // the patch: 5.2 m along its X, 3.6 m across
            int n = Mathf.Max(1, Mathf.CeilToInt(len / (4f * s)));
            var rng = new System.Random(seed);
            for (int i = 0; i <= n; i++)
                AKit("AK_MudPatch", parent, new Vector3(a.x, 0f, a.z) + d * (i / (float)n) + Vector3.up * (0.015f + i % 3 * 0.004f),
                     yaw + (float)(rng.NextDouble() * 16 - 8), s * (0.9f + (float)rng.NextDouble() * 0.25f));
        }

        /// <summary>A camp: a ring of stones with a fire (out until the first night's camp is made), log seats, the
        /// <see cref="JungleCamp"/> to open its menu.</summary>
        static Transform JungleCampAt(Transform parent, Vector3 local, int talk, bool firstNight)
        {
            var g = AKit("AK_CampRing", parent, local, 20f, 1f, false);
            if (g == null) g = new GameObject("Camp");
            g.name = "Camp";
            g.layer = interactLayer;
            var c = g.AddComponent<SphereCollider>(); c.radius = 1.2f; c.center = Vector3.up * 0.3f;
            var camp = g.AddComponent<JungleCamp>(); camp.talk = talk;
            var fire = Ashvale.Canopy.CanopyFire.Add(g.transform, g.transform.position + Vector3.up * 0.15f, 0.5f, 0.7f, true, true);
            fire.gameObject.SetActive(!firstNight);
            AKit("AK_SeatLog", parent, local + new Vector3(2.6f, 0f, 0.6f), 80f, 1f);
            AKit("AK_SeatLog", parent, local + new Vector3(-2.4f, 0f, 1.2f), 110f, 1f);
            AKit("AK_Firewood", parent, local + new Vector3(0.8f, 0f, -2.6f), 20f, 1f);
            return g.transform;
        }

        static void JungleFindAt(Transform parent, string id, Vector3 local, string[] items, int[] counts, string message, bool chest)
        {
            var g = chest ? AKit("AK_Cache", parent, local, local.x * 7f % 360f, 1f, false) : AKit("AK_FeverLeaf", parent, local, local.z * 5f % 360f, 1.2f, false);
            if (g == null) { g = new GameObject("Find"); g.transform.SetParent(parent, false); g.transform.localPosition = local; }
            g.name = "Find " + id;
            g.layer = interactLayer;
            var c = g.AddComponent<SphereCollider>(); c.radius = 0.8f; c.center = Vector3.up * 0.4f;
            var f = g.AddComponent<JungleFind>();
            f.id = id; f.items = items; f.counts = counts; f.message = message; f.chest = chest;
        }

        /// <summary>The Three as walkers: each a NavMesh agent wearing their model, standing at the first region's camp.</summary>
        static JungleWalker[] JungleWalkers(Transform parent, JungleRegion first)
        {
            (JungleWalker.Who who, string look, float side)[] three = { (JungleWalker.Who.Vaelor, "V5_c1_aldric", 0f), (JungleWalker.Who.Ezra, "C4_Ezra", -2.2f), (JungleWalker.Who.Nyx, "V5_nyx", 2.2f) };
            var list = new JungleWalker[3];
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject(three[i].who.ToString());
                go.transform.SetParent(parent, false);
                go.transform.position = first.campSpots[i] != null ? first.campSpots[i].position : first.transform.position;
                var agent = go.AddComponent<NavMeshAgent>();
                agent.radius = 0.4f; agent.height = 1.8f; agent.speed = JungleWalker.Speed;
                var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/" + three[i].look + ".prefab");
                if (src != null) { var v = (GameObject)PrefabUtility.InstantiatePrefab(src, go.transform); v.transform.localPosition = Vector3.zero; }
                go.AddComponent<Player.CharacterAnimator>();
                var w = go.AddComponent<JungleWalker>();
                w.who = three[i].who; w.talkLeader = i == 0; w.side = three[i].side;
                list[i] = w;
            }
            return list;
        }

        // ================================================================= the green

        /// <summary>The jungle's trees: kapok giants (a buttressed trunk, a crown on top, lianas down it) among strangler figs,
        /// rubber trees, cecropias and palms; thick, but off the trail, the camps and the ruins. Each trunk blocks the way.</summary>
        static void JungleTrees(Transform parent, int index, List<Vector3[]> paths, List<Vector4> keepClear)
        {
            var f = new GameObject("Trees").transform; f.SetParent(parent, false);
            var rng = new System.Random(11000 + index);
            var trunkSrc = AssetDatabase.LoadAssetAtPath<GameObject>(AssaultKitSetup.Dir + "/AK_GiantTrunk.fbx");
            var crownSrc = AssetDatabase.LoadAssetAtPath<GameObject>(AssaultKitSetup.Dir + "/" + (index == AssaultStory.Lowlands ? "AK_GiantCrownDark" : "AK_GiantCrown") + ".fbx");
            var vineSrc = AssetDatabase.LoadAssetAtPath<GameObject>(AssaultKitSetup.Dir + "/AK_Lianas.fbx");
            float trunkH = Height(trunkSrc);
            int want = index == AssaultStory.Lowlands ? 1300 : 1500, n = 0, giants = 0;
            for (int i = 0; i < want * 6 && n < want; i++)
            {
                var p = new Vector3((float)(rng.NextDouble() * 2 - 1) * (JHalf - 4f), 0f, (float)(rng.NextDouble() * 2 - 1) * (JHalf - 4f));
                bool giant = rng.NextDouble() < 0.28;
                if (Blocked(p, paths, keepClear, giant ? 6f : 3.5f) || InPool(p)) continue;
                GameObject tree;
                if (giant && trunkSrc != null && trunkH > 0.1f)
                {
                    float h = 26f + (float)rng.NextDouble() * 14f, girth = 1.1f + (float)rng.NextDouble() * 0.6f;
                    tree = new GameObject("Jungle Giant"); tree.transform.SetParent(f, false); tree.transform.localPosition = p; tree.isStatic = true;
                    var trunk = (GameObject)PrefabUtility.InstantiatePrefab(trunkSrc, tree.transform);
                    trunk.transform.localScale = new Vector3(girth, h / trunkH, girth); trunk.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f); trunk.isStatic = true;
                    if (crownSrc != null)
                    {
                        var crown = (GameObject)PrefabUtility.InstantiatePrefab(crownSrc, tree.transform);
                        crown.transform.localPosition = new Vector3(0f, h - 1.5f, 0f); crown.transform.localScale = Vector3.one * (0.55f + (float)rng.NextDouble() * 0.35f);
                        crown.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f); crown.isStatic = true;
                    }
                    if (vineSrc != null && rng.NextDouble() < 0.5)
                    {
                        var vine = (GameObject)PrefabUtility.InstantiatePrefab(vineSrc, tree.transform);
                        vine.transform.localPosition = new Vector3(0.9f * girth, h * 0.45f, 0f); vine.transform.localScale = Vector3.one * 1.4f; vine.isStatic = true;
                    }
                    var col = new GameObject("Trunk"); col.transform.SetParent(tree.transform, false); col.transform.localPosition = Vector3.up * 3f;
                    col.layer = wallLayer; col.isStatic = true;
                    var cap = col.AddComponent<CapsuleCollider>(); cap.radius = 1.1f * girth; cap.height = 6f;
                    giants++;
                }
                else
                {
                    string kind = rng.NextDouble() < 0.35 ? "AK_StranglerFig" : rng.NextDouble() < 0.5 ? "AK_RubberTree" : rng.NextDouble() < 0.5 ? "AK_Cecropia" : "AK_Palm";
                    tree = AKit(kind, f, p, (float)rng.NextDouble() * 360f, 0.9f + (float)rng.NextDouble() * 0.5f);
                    if (tree == null) continue;
                    var col = new GameObject("Trunk"); col.transform.SetParent(tree.transform, false); col.transform.localPosition = Vector3.up * 1.5f;
                    col.layer = wallLayer; col.isStatic = true;
                    var cap = col.AddComponent<CapsuleCollider>(); cap.radius = kind == "AK_StranglerFig" ? 1.6f : kind == "AK_RubberTree" ? 0.4f : 0.25f; cap.height = 3f;
                    Canopy(tree, kind);
                }
                n++;
            }
            Debug.Log("[Jungle] region " + index + ": " + n + " trees (" + giants + " giants)");
        }

        static float Height(GameObject src)
        {
            if (src == null) return 0f;
            var b = new Bounds(); bool any = false;
            foreach (var mf in src.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                var s = mf.transform.lossyScale;
                var size = Vector3.Scale(mb.size, s);
                if (!any) { b = new Bounds(mb.center, size); any = true; } else b.Encapsulate(new Bounds(mb.center, size));
            }
            return any ? b.size.y : 0f;
        }

        /// <summary>Big-leaf undergrowth as whole models (ferns, thick bushes, reeds by water): no colliders, decoration.</summary>
        static void JungleUndergrowth(Transform parent, int index, List<Vector3[]> paths, List<Vector4> keepClear)
        {
            var f = new GameObject("Undergrowth").transform; f.SetParent(parent, false);
            var rng = new System.Random(12000 + index);
            string[] kinds = index == AssaultStory.Lowlands ? new[] { "AK_Monstera", "AK_ElephantEar", "AK_BananaPlant", "AK_Heliconia", "AK_Papyrus", "AK_ElephantEar", "AK_RotLog", "AK_BracketFungus" }
                                                            : new[] { "AK_Monstera", "AK_Monstera", "AK_BananaPlant", "AK_ElephantEar", "AK_Heliconia", "AK_FallenTrunk", "AK_MossRock", "AK_BracketFungus" };
            int want = 1400, n = 0;
            for (int i = 0; i < want * 4 && n < want; i++)
            {
                var p = new Vector3((float)(rng.NextDouble() * 2 - 1) * (JHalf - 3f), 0f, (float)(rng.NextDouble() * 2 - 1) * (JHalf - 3f));
                if (Blocked(p, paths, keepClear, 2.2f) || InPool(p)) continue;
                var k = kinds[rng.Next(kinds.Length)];
                if (AKit(k, f, p, (float)rng.NextDouble() * 360f, 1f + (float)rng.NextDouble() * 1.2f) != null) n++;
            }
        }

        /// <summary>The ground growth (GPU-instanced, <see cref="GroundGrowth"/>) over the whole of a jungle region: thick
        /// ground ferns, swamp grass, jungle grass and leaf litter; off the trail, the camps and the water.</summary>
        static void JungleGrowth(Transform parent, int index, List<Vector3[]> paths, List<Vector4> keepClear)
        {
            string[] names = { "AK_GroundFern", "AK_SwampGrass", "AK_JungleGrass", "AK_LeafLitter", "AK_Seedling", "AK_PalmSapling", "AK_Tuft" };
            int[] mix = index == AssaultStory.Lowlands ? new[] { 18, 26, 14, 12, 6, 3, 10 } : new[] { 26, 6, 12, 18, 10, 6, 8 };
            var kinds = new List<GroundGrowth.Kind>(); var map = new int[names.Length];
            for (int k = 0; k < names.Length; k++)
            {
                map[k] = -1;
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(AssaultKitSetup.Dir + "/" + names[k] + ".fbx");
                var mf = src != null ? src.GetComponentInChildren<MeshFilter>() : null; var mr = src != null ? src.GetComponentInChildren<MeshRenderer>() : null;
                if (mf == null || mr == null) continue;
                map[k] = kinds.Count;
                kinds.Add(new GroundGrowth.Kind { name = names[k], mesh = mf.sharedMesh, materials = mr.sharedMaterials, shadows = names[k] == "AK_GroundFern" || names[k] == "AK_Seedling" || names[k] == "AK_PalmSapling" });
            }
            if (kinds.Count == 0) { growthClear.Clear(); return; }
            int sum = 0; foreach (var w in mix) sum += w;
            var rng = new System.Random(13000 + index);
            float ox = (float)rng.NextDouble() * 100f, oz = (float)rng.NextDouble() * 100f;
            var data = new List<float>(400000);
            int patches = 16000;
            for (int i = 0; i < patches * 3 && data.Count < 70000 * GroundGrowth.Stride; i++)
            {
                var c = new Vector3((float)(rng.NextDouble() * 2 - 1) * (JHalf - 2f), 0f, (float)(rng.NextDouble() * 2 - 1) * (JHalf - 2f));
                if (rng.NextDouble() > 0.35 + 0.65 * Mathf.PerlinNoise(ox + c.x * 0.03f, oz + c.z * 0.03f)) continue;
                int r = rng.Next(sum), kind = 0;
                for (; kind < mix.Length - 1; kind++) { if (r < mix[kind]) break; r -= mix[kind]; }
                if (map[kind] < 0) continue;
                int count = rng.Next(2, 7);
                for (int j = 0; j < count; j++)
                {
                    var p = c + new Vector3((float)(rng.NextDouble() * 2 - 1) * 2f, 0f, (float)(rng.NextDouble() * 2 - 1) * 2f);
                    if (Mathf.Abs(p.x) > JHalf - 1f || Mathf.Abs(p.z) > JHalf - 1f) continue;
                    if (Blocked(p, paths, keepClear, 1.6f) || InPool(p)) continue;
                    data.Add(p.x); data.Add(p.z); data.Add((float)rng.NextDouble() * 360f); data.Add(0.9f + (float)rng.NextDouble() * 0.7f); data.Add(map[kind]);
                }
            }
            var g = new GameObject("Ground Growth").AddComponent<GroundGrowth>();
            g.transform.SetParent(parent, false);
            g.kinds = kinds.ToArray();
            // the plants in their own asset (70,000 a region would swell the scene file)
            string path = JungleDir + "/Jungle-Growth-" + index + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<GrowthPlants>(path);
            if (asset == null) { asset = ScriptableObject.CreateInstance<GrowthPlants>(); AssetDatabase.CreateAsset(asset, path); }
            asset.plants = data.ToArray();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            g.source = asset;
            growthClear.Clear();
        }
    }
}
