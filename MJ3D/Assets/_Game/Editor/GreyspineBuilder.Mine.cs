using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Dungeon;
using Ashvale.Items;
using Ashvale.Mountain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The old mine (Chapter VIII, build plan step 7), on the expedition dungeon (as the temple, the canyon and the
    /// catacombs): five levels going deeper and worse, dressed with the Greyspine kit's timbers, rails, carts, bunks and
    /// chains; crystal beetles, cave spiders, poisoned rats and the shades of prisoners; the crystal golem at the bottom.
    /// Its mouth stands in a cliff of the Snowfields. Menu "Ashvale/Chapter 8/Build the Old Mine (scene)".
    /// (The design asks for hand-built levels; these are generated from the world seed for now — the handmade
    /// layouts, ore veins, gas, the incident and level 6 come next.)
    /// </summary>
    public static partial class GreyspineBuilder
    {
        public const string MinePath = SceneDir + "/GreyspineMine.unity";
        const string EnemyDir = "Assets/_Game/Data/Enemies/Greyspine", LootDir = "Assets/_Game/Data/Loot";

        /// <summary>Where the mine's mouth stands in the Snowfields (local), and the way it faces (towards the village).</summary>
        public static Vector3 MineMouthLocal(Shape sh)
        {
            float x = 78f, z = 46f;
            return new Vector3(x, sh.HeightAt(x, z), z);
        }

        static void MineMouth(Transform region, Shape sh, GreyspineRegion reg)
        {
            var at = MineMouthLocal(sh);
            float yaw = Face(at, VillageCenter(sh));
            var go = Kit("GK_MineMouth", region, at - new Vector3(0f, 0.2f, 0f), yaw, 1.3f);
            if (go == null) return;
            go.name = "The Old Mine";
            wallLayer = LayerMask.NameToLayer("Wall"); interactLayer = LayerMask.NameToLayer("Interactable");
            MouthBlocks(go);
            // the way out of the mine lands here
            var exit = new GameObject("Entry From The Mine").transform; exit.SetParent(region, false);
            exit.position = go.transform.TransformPoint(new Vector3(0f, 0.3f, 5.5f));
            var list = new List<Transform>(reg.entries); while (list.Count < 4) list.Add(null);
            list[2] = exit; reg.entries = list.ToArray();
            var yaws = new List<float>(reg.entryYaws); while (yaws.Count < 4) yaws.Add(0f);
            yaws[2] = yaw; reg.entryYaws = yaws.ToArray();
        }

        /// <summary>
        /// The mouth's rock and its way in (2026-11-17, the user: "I can't get into the mine"; "the opening must show"):
        /// the rock masses either side and the tunnel's far end are solid, and the opening is open: he walks in under
        /// the portal and a click on the dark of it takes him down. (The block used to stand in front of the portal,
        /// over the rails, where the kit's front is: Blender's -Y is Unity's +Z, and the door was out of his reach.)
        /// Local to the mouth (scale 1.3): the portal at z 0.9, the tunnel back to z -4.1.
        /// </summary>
        static void MouthBlocks(GameObject go)
        {
            wallLayer = LayerMask.NameToLayer("Wall"); interactLayer = LayerMask.NameToLayer("Interactable");
            foreach (float sx in new[] { -1f, 1f }) Solid(go, new Vector3(sx * 4.4f, 3f, -2f), new Vector3(5.6f, 6f, 6f));   // the rock either side
            Solid(go, new Vector3(0f, 4.6f, -2f), new Vector3(3.4f, 2.8f, 6f));                                            // over the opening
            Solid(go, new Vector3(0f, 3f, -3.1f), new Vector3(3.4f, 6f, 2.2f));                                            // the tunnel's far end
            var door = new GameObject("Mine Door"); door.transform.SetParent(go.transform, false); door.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            door.layer = interactLayer;
            var c = door.AddComponent<BoxCollider>(); c.size = new Vector3(2.9f, 3.1f, 1.6f); c.isTrigger = false;
            door.AddComponent<MineEntrance>();
        }

        /// <summary>The mouth's blocks and door made again in the scene as it stands, and the Snowfields' walking mesh
        /// baked again ("Ashvale/Chapter 8/Open the mine's mouth (scene)").</summary>
        [MenuItem("Ashvale/Chapter 8/Open the mine's mouth (scene)")]
        public static void OpenMineMouth()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Greyspine] stop play mode first"); return; }
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            GreyspineRegion region = null;
            foreach (var r in scene.GetRootGameObjects()) foreach (var g in r.GetComponentsInChildren<GreyspineRegion>(true)) if (g.index == GreyspineStory.Plateau) region = g;
            if (region == null) { Debug.LogWarning("[Greyspine] the Snowfields aren't in the scene"); return; }
            Transform mouth = null;
            foreach (var t in region.GetComponentsInChildren<Transform>(true)) if (t.name == "The Old Mine") mouth = t;
            if (mouth == null) { Debug.LogWarning("[Greyspine] no mine mouth"); return; }
            bool was = region.gameObject.activeSelf; region.gameObject.SetActive(true);
            for (int i = mouth.childCount - 1; i >= 0; i--) { var ch = mouth.GetChild(i); if (ch.name == "Block" || ch.name == "Mine Door") Object.DestroyImmediate(ch.gameObject); }
            MouthBlocks(mouth.gameObject);
            Physics.SyncTransforms();
            var surf = region.GetComponent<Unity.AI.Navigation.NavMeshSurface>();
            if (surf != null)
            {
                surf.BuildNavMesh();
                string nav = SceneDir + "/NavMesh-Greyspine-" + GreyspineStory.Plateau + ".asset";
                AssetDatabase.DeleteAsset(nav);
                AssetDatabase.CreateAsset(surf.navMeshData, nav);
            }
            region.gameObject.SetActive(was);
            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            Debug.Log("[Greyspine] the mine's mouth opened, walking mesh " + (surf != null ? "baked" : "MISSING"));
        }

        /// <summary>The numbers below were tuned in fights with a level-45 hero; the hero reaches Chapter VIII at about
        /// level 90 (the user, 2026-10-29), who has ×1.9 the HP and ×2.1 the damage (measured with the same weapons).</summary>
        const float HeroLevelHp = 2.1f, HeroLevelDamage = 1.9f;

        static EnemyDefinition Enemy(string id, string from, string name, float hp, float dmg, int xp, CreatureKind kind, Color color, float scale, LootTable loot, float poison = 0f)
        {
            if (!AssetDatabase.IsValidFolder(EnemyDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Enemies", "Greyspine");
            string path = EnemyDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            var src = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Game/Data/Enemies/" + from + ".asset");
            if (d == null) { d = src != null ? Object.Instantiate(src) : ScriptableObject.CreateInstance<EnemyDefinition>(); AssetDatabase.CreateAsset(d, path); }
            d.name = id; d.id = id; d.displayName = name; d.maxHealth = Mathf.Round(hp * HeroLevelHp); d.attackDamage = Mathf.Round(dmg * HeroLevelDamage); d.xp = xp;
            d.creature = kind; d.color = color; d.scale = scale; d.lootTable = loot;
            d.poisonPerSecond = poison; d.poisonSeconds = poison > 0f ? 5f : 0f;
            EditorUtility.SetDirty(d);
            return d;
        }

        static LootTable Loot(string id, int gold, params (string item, float chance, int min, int max)[] entries)
        {
            string path = LootDir + "/" + id + ".asset";
            var t = AssetDatabase.LoadAssetAtPath<LootTable>(path);
            if (t == null) { t = ScriptableObject.CreateInstance<LootTable>(); AssetDatabase.CreateAsset(t, path); }
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var list = new List<LootEntry>();
            foreach (var e in entries) { var it = db.FindItem(e.item); if (it != null) list.Add(new LootEntry { item = it, chance = e.chance, min = e.min, max = e.max }); }
            t.entries = list.ToArray(); t.goldMin = 0; t.goldMax = gold; t.gearChance = 0f;
            EditorUtility.SetDirty(t);
            return t;
        }

        /// <summary>Resources/Mountain/Vein_*: a kit ore vein with a collider and <see cref="OreVein"/>; glowstone glows.</summary>
        static void MakeVeinPrefabs()
        {
            const string dir = "Assets/_Game/Art/Resources/Mountain";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/_Game/Art/Resources", "Mountain");
            (string kind, string model, string ore, int tier, int amount)[] veins =
            {
                ("Iron", "GK_OreIron", EmberfallCrafts.IronOre, 1, 2), ("Silver", "GK_OreSilver", EmberfallCrafts.SilverOre, 2, 2),
                ("Crystal", "GK_OreCrystal", EmberfallCrafts.CrystalShard, 2, 1), ("Glowstone", "GK_Glowstone", EmberfallCrafts.Glowstone, 1, 1),
            };
            foreach (var v in veins)
            {
                var root = new GameObject("Vein_" + v.kind);
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(GreyspineKitSetup.Dir + "/" + v.model + ".fbx");
                if (src != null) { var m = (GameObject)PrefabUtility.InstantiatePrefab(src, root.transform); PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); }
                root.layer = LayerMask.NameToLayer("Interactable");
                var col = root.AddComponent<SphereCollider>(); col.radius = 0.9f; col.center = Vector3.up * 0.6f; col.isTrigger = false;
                var vein = root.AddComponent<OreVein>(); vein.ore = v.ore; vein.tier = v.tier; vein.amount = v.amount;
                if (v.kind == "Glowstone" || v.kind == "Crystal")
                {
                    var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(root.transform, false); l.transform.localPosition = new Vector3(0f, 0.7f, -0.6f);
                    l.type = LightType.Point; l.range = v.kind == "Glowstone" ? 7f : 4f; l.intensity = v.kind == "Glowstone" ? 1.6f : 0.8f;
                    l.color = v.kind == "Glowstone" ? new Color(0.55f, 0.85f, 1f) : new Color(0.65f, 0.3f, 0.95f); l.shadows = LightShadows.None;
                }
                PrefabUtility.SaveAsPrefabAsset(root, dir + "/Vein_" + v.kind + ".prefab");
                Object.DestroyImmediate(root);
            }
            MakeLevelPieces(dir);
        }

        /// <summary>Resources/Mountain: what gives the levels their own character (<see cref="MineFeatures"/>): the
        /// prisoners' barracks on level 2 (bunks, chains, crates, a dead lamp), and level 4's poisoned pools.</summary>
        static void MakeLevelPieces(string dir)
        {
            GameObject Piece(string model, Transform parent, Vector3 at, float yaw, float scale = 1f)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(GreyspineKitSetup.Dir + "/" + model + ".fbx");
                if (src == null) return null;
                var m = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
                PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                m.transform.localPosition = at; m.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); m.transform.localScale = Vector3.one * scale;
                return m;
            }
            var barracks = new GameObject("Mine_Barracks");
            Piece("GK_Bunk", barracks.transform, new Vector3(-1.6f, 0f, 0f), 90f);
            Piece("GK_Bunk", barracks.transform, new Vector3(1.6f, 0f, 0.3f), 90f);
            Piece("GK_Bunk", barracks.transform, new Vector3(0f, 0f, 2.4f), 0f);
            Piece("GK_Chains", barracks.transform, new Vector3(-0.4f, 0f, -1.6f), 30f);
            Piece("GK_Crates", barracks.transform, new Vector3(2.2f, 0f, -1.8f), 15f, 0.9f);
            Piece("GK_HangingLamp", barracks.transform, new Vector3(0f, 0f, 0.6f), 0f);
            PrefabUtility.SaveAsPrefabAsset(barracks, dir + "/Mine_Barracks.prefab");
            Object.DestroyImmediate(barracks);

            var pool = new GameObject("Mine_PoisonPool");
            var water = AssetDatabase.LoadAssetAtPath<GameObject>(ForestKitSetup.Dir + "/FK_MarshPool.fbx");
            if (water != null)
            {
                var w = (GameObject)PrefabUtility.InstantiatePrefab(water, pool.transform);
                PrefabUtility.UnpackPrefabInstance(w, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                w.transform.localPosition = new Vector3(0f, 0.04f, 0f); w.transform.localScale = new Vector3(1.1f, 1f, 1.1f);
                string mp = SceneDir + "/PoisonWater.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
                if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, mp); }
                mat.SetColor("_BaseColor", new Color(0.32f, 0.16f, 0.42f)); mat.SetFloat("_Smoothness", 0.9f);
                mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", new Color(0.25f, 0.08f, 0.4f) * 0.6f);
                EditorUtility.SetDirty(mat);
                foreach (var r in w.GetComponentsInChildren<Renderer>())
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].name.Contains("Water")) mats[i] = mat;
                    r.sharedMaterials = mats;
                }
            }
            var ww = pool.AddComponent<Wildwood.WildwoodWater>(); ww.halfSize = new Vector2(4.4f, 3.2f);
            pool.AddComponent<PoisonWater>().radius = 4f;
            var glow = new GameObject("Glow").AddComponent<Light>(); glow.transform.SetParent(pool.transform, false); glow.transform.localPosition = Vector3.up * 0.6f;
            glow.type = LightType.Point; glow.range = 6f; glow.intensity = 1f; glow.color = new Color(0.6f, 0.3f, 0.9f); glow.shadows = LightShadows.None;
            PrefabUtility.SaveAsPrefabAsset(pool, dir + "/Mine_PoisonPool.prefab");
            Object.DestroyImmediate(pool);
        }

        static EnemyDefinition Animal(string id, string from, string name, float hp, float dmg, int xp, Color tint, float scale, LootTable loot, float poison = 0f)
        {
            if (!AssetDatabase.IsValidFolder(EnemyDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Enemies", "Greyspine");
            string path = EnemyDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            var src = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Game/Data/Enemies/" + from + ".asset");
            if (d == null) { d = src != null ? Object.Instantiate(src) : ScriptableObject.CreateInstance<EnemyDefinition>(); AssetDatabase.CreateAsset(d, path); }
            d.name = id; d.id = id; d.displayName = name; d.maxHealth = Mathf.Round(hp * HeroLevelHp); d.attackDamage = Mathf.Round(dmg * HeroLevelDamage); d.xp = xp;
            d.visualTint = tint; d.color = tint; d.scale = scale; d.lootTable = loot;
            d.poisonPerSecond = poison; d.poisonSeconds = poison > 0f ? 5f : 0f;
            EditorUtility.SetDirty(d);
            return d;
        }

        /// <summary>The mountain's animals (the ram, the cat and the yeti on their own models; the wolf, bear and mouse the
        /// Wildwood's and the rats', recoloured): what each region's <see cref="MountainSpawner"/> brings.</summary>
        static MountainSpawner.Pack[] AnimalsFor(int region)
        {
            var wolf = Animal("c8_snow_wolf", "Wildwood/ww_wolf", "Snow Wolf", 95f, 13f, 32, new Color(0.92f, 0.93f, 0.96f), 1.05f,
                Loot("Loot_c8_wolf", 0, (EmberfallCrafts.WolfPelt, 0.85f, 1, 1)));
            var ram = Animal("c8_mountain_ram", "Wildwood/ww_boar", "Mountain Ram", 110f, 14f, 30, new Color(1f, 0.98f, 0.94f), 1f,
                Loot("Loot_c8_ram", 0, (EmberfallCrafts.RamFleece, 0.9f, 1, 2)));
            var cat = Animal("c8_mountain_cat", "Jackal", "Mountain Cat", 85f, 15f, 30, Color.white, 1.1f,
                Loot("Loot_c8_cat", 0, (EmberfallCrafts.CatPelt, 0.85f, 1, 1)));
            var bear = Animal("c8_grey_bear", "Wildwood/ww_bear", "Grey Bear", 420f, 28f, 95, new Color(0.55f, 0.52f, 0.5f), 1.1f,
                Loot("Loot_c8_bear", 0, (EmberfallCrafts.BearPelt, 1f, 1, 1), ("item_raw_meat", 1f, 2, 4)));   // a bear is a lot of meat
            var mouse = Animal("c8_poisoned_mouse", "GiantRat", "Poisoned Mountain Mouse", 30f, 7f, 8, new Color(0.5f, 0.42f, 0.55f), 0.7f,
                Loot("Loot_c8_mouse", 0, ("item_bones", 0.5f, 1, 1)), 1f);
            var yeti = Animal("c8_yeti", "Wildwood/ww_bear", "The Yeti", 1300f, 36f, 600, Color.white, 1.35f,
                Loot("Loot_c8_yeti", 0, (EmberfallCrafts.YetiFur, 1f, 2, 3)));
            yeti.relentless = true;
            // their own models (Blender/tools/ch8_animals.py)
            ram.creatureModel = "Ram"; cat.creatureModel = "MountainCat"; yeti.creatureModel = "Yeti";
            foreach (var d in new[] { ram, cat, yeti }) EditorUtility.SetDirty(d);
            MountainSpawner.Pack P(EnemyDefinition e, int mn, int mx, float w, bool night = false) => new MountainSpawner.Pack { enemy = e, min = mn, max = mx, weight = w, nightOnly = night };
            switch (region)
            {
                case GreyspineStory.Foothills: return new[] { P(wolf, 2, 3, 0.9f), P(ram, 1, 2, 1.4f), P(mouse, 3, 5, 1f), P(cat, 1, 1, 0.5f, true) };
                case GreyspineStory.HighPass: return new[] { P(wolf, 2, 3, 1.1f), P(ram, 1, 2, 1f), P(cat, 1, 2, 0.8f), P(bear, 1, 1, 0.4f), P(mouse, 3, 4, 0.5f) };
                case GreyspineStory.Plateau: return new[] { P(wolf, 2, 3, 1.1f), P(cat, 1, 2, 1f), P(bear, 1, 1, 0.6f), P(ram, 2, 3, 0.8f) };
                default: return new[] { P(wolf, 2, 4, 1f), P(cat, 1, 2, 0.8f) };   // (the yeti lives in its lair now, always: YetiLair, 2026-11-24)
            }
        }

        [MenuItem("Ashvale/Chapter 8/Build the Old Mine (scene)")]
        public static void BuildMine()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Greyspine] stop play mode first"); return; }
            var violet = new Color(0.55f, 0.25f, 0.8f);
            var beetle = Enemy("c8_crystal_beetle", "Scarab", "Crystal Beetle", 90f, 12f, 30, CreatureKind.Scarab, violet, 1.2f,
                Loot("Loot_c8_beetle", 0, (EmberfallCrafts.CrystalShard, 0.4f, 1, 1), ("item_crawler_chitin", 0.6f, 1, 2)));   // (every monster leaves something, the user 2026-11-17)
            var spider = Enemy("c8_cave_spider", "CaveSpider", "Mine Spider", 70f, 12f, 24, CreatureKind.Spider, new Color(0.3f, 0.28f, 0.3f), 1.1f,
                Loot("Loot_c8_spider", 0, ("item_spider_silk", 0.8f, 1, 2), ("item_crawler_chitin", 0.3f, 1, 1)), 1.5f);
            var rat = Enemy("c8_poisoned_rat", "GiantRat", "Poisoned Rat", 40f, 9f, 12, CreatureKind.Rat, new Color(0.45f, 0.35f, 0.5f), 1f,
                Loot("Loot_c8_rat", 0, ("item_bones", 0.7f, 1, 1), (EmberfallCrafts.IronOre, 0.15f, 1, 1)), 1.2f);   // (rats nest in the spoil)
            var shade = Enemy("c8_prisoner_shade", "WailingShade", "Shade of a Prisoner", 110f, 16f, 40, CreatureKind.Ghost, new Color(0.6f, 0.55f, 0.75f), 1f,
                Loot("Loot_c8_shade", 12, ("item_ectoplasm", 0.7f, 1, 1), ("item_spirit_dust", 0.5f, 1, 2), ("item_lantern_oil", 0.25f, 1, 1)));   // (a prisoner's few coins)
            var golem = Enemy("c8_crystal_golem", "BoneGolem", "The Crystal Golem", 2000f, 38f, 1200, CreatureKind.Golem, violet, 2.4f,
                Loot("Loot_c8_golem", 0, (EmberfallCrafts.CrystalShard, 1f, 3, 5), (EmberfallCrafts.SilverOre, 1f, 2, 4)));
            golem.relentless = true; EditorUtility.SetDirty(golem);

            var baseCfg = AssetDatabase.LoadAssetAtPath<DungeonConfig>("Assets/_Game/Data/Dungeon/DungeonConfig.asset");
            string cfgPath = "Assets/_Game/Data/Dungeon/DungeonConfig_Mine.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<DungeonConfig>(cfgPath);
            if (cfg == null) { cfg = Object.Instantiate(baseCfg); AssetDatabase.CreateAsset(cfg, cfgPath); } else EditorUtility.CopySerialized(baseCfg, cfg);
            cfg.name = "DungeonConfig_Mine";
            cfg.ambientLight = new Color(0.05f, 0.05f, 0.07f); cfg.safeZoneCount = 3;
            cfg.wallHeight = 3.6f; cfg.roughness = 0.12f; cfg.smoothingPasses = 2;
            // big, branching levels (the user: "like real mines, a maze you can walk a long time in"): many small
            // chambers far apart, joined by long three-cell tunnels along a tree with a few loops and dead ends
            cfg.width = 120; cfg.height = 120; cfg.chambersMin = 17; cfg.chambersMax = 20; cfg.chamberSpacing = 11f;
            cfg.chamberRadiusMin = 2.5f; cfg.chamberRadiusMax = 5f; cfg.loopChance = 0.3f;
            PackMember Mb(EnemyDefinition e, int mn, int mx) => new PackMember { enemy = e, min = mn, max = mx };
            cfg.packs = new[]
            {
                new PackTemplate { name = "Rats", members = new[] { Mb(rat, 3, 5) }, minFloor = 1, maxFloor = 3, weight = 1.5f, extraPerFloor = 0.4f },
                new PackTemplate { name = "Spiders", members = new[] { Mb(spider, 2, 3) }, minFloor = 1, maxFloor = 5, weight = 1.2f, extraPerFloor = 0.4f },
                new PackTemplate { name = "Beetles", members = new[] { Mb(beetle, 2, 3) }, minFloor = 2, maxFloor = 5, weight = 1.4f, extraPerFloor = 0.5f },
                new PackTemplate { name = "Shades", members = new[] { Mb(shade, 1, 2), Mb(rat, 1, 2) }, minFloor = 2, maxFloor = 5, weight = 1f, extraPerFloor = 0.4f },
            };
            // the miners' crates: what a working man kept by him underground (the user, 2026-11-19: "oil, food, water; now and
            // then something better, a skill book"): the book is MineBooks' (one crate in six)
            var chest = Loot("Loot_c8_mine_chest", 30, ("item_lantern_oil", 0.55f, 1, 2), ("item_bread", 0.5f, 1, 2), ("item_cooked_meat", 0.3f, 1, 1), ("item_waterskin", 0.5f, 1, 2));
            var fl = new List<FloorSettings>();
            for (int i = 0; i < 5; i++) fl.Add(new FloorSettings { packsMin = 6 + i, packsMax = 8 + i, chestsMin = 2, chestsMax = 4, chestLoot = chest });   // big levels, still long quiet stretches
            cfg.floors = fl.ToArray();
            EditorUtility.SetDirty(cfg);
            var decor = new List<GameObject>();
            // (no ore or glowstone among the decorations: they looked just like the veins and couldn't be dug, the user 2026-11-17)
            foreach (var n in new[] { "GK_MineSupport", "GK_MineCart", "GK_Crates", "GK_Bunk", "GK_Chains", "GK_Rail" })
            { var g = AssetDatabase.LoadAssetAtPath<GameObject>(GreyspineKitSetup.Dir + "/" + n + ".fbx"); if (g != null) decor.Add(g); }
            MakeVeinPrefabs();
            AssetDatabase.SaveAssets();

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MinePath) != null) AssetDatabase.DeleteAsset(MinePath);
            AssetDatabase.CopyAsset("Assets/_Game/Scenes/Chapter1 Ashvale/Dungeon.unity", MinePath);
            var scene = EditorSceneManager.OpenScene(MinePath, OpenSceneMode.Single);
            // (opening a scene unloads assets nothing in it refers to yet: load them again)
            cfg = AssetDatabase.LoadAssetAtPath<DungeonConfig>(cfgPath);
            golem = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyDir + "/c8_crystal_golem.asset");
            for (int i = 0; i < decor.Count; i++) decor[i] = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(decor[i]));
            var dm = Object.FindAnyObjectByType<DungeonManager>();
            var so = new SerializedObject(dm);
            so.FindProperty("config").objectReferenceValue = cfg;
            so.FindProperty("startFloor").intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
            dm.dungeonId = "mine"; dm.regionName = "The Old Mine"; dm.floorCount = 5;
            dm.exitScene = World.GameSession.GreyspineScene; dm.exitArrival = MineEntrance.ExitArrival; dm.finalBoss = golem; dm.miniBoss = null;
            dm.ambientTemperature = -0.3f; dm.climate = true;
            dm.arrivalPrompt = "Timber, rails and old chains. Somewhere below, water drips onto stone.";
            dm.arrivalLine = "The government dug violet crystal here for twenty years. Keep a light burning. Mind the air.";
            dm.leverDoors = false; dm.trapStyle = DungeonManager.TrapStyle.Canyon;
            dm.expeditionQuest = GreyspineStory.QuestMine; dm.guildJob = false; dm.lastFloorFind = null;
            dm.styleDecor = decor.ToArray(); dm.styleDecorScale = 1f; dm.puddleMaterial = null; dm.styleLight = new Color(1f, 0.72f, 0.42f);
            EditorUtility.SetDirty(dm);
            if (dm.GetComponent<MineFeatures>() == null) dm.gameObject.AddComponent<MineFeatures>();
            if (dm.GetComponent<MineIncident>() == null) dm.gameObject.AddComponent<MineIncident>();
            EditorSceneManager.SaveScene(scene);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == MinePath)) scenes.Add(new EditorBuildSettingsScene(MinePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Greyspine] the old mine built: 5 levels, the crystal golem at the bottom");
        }
    }
}
