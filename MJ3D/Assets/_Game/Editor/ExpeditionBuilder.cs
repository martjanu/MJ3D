using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Dungeon;
using Ashvale.Items;
using Ashvale.Quests;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter II expeditions: the Temple of the Sun (3 floors, warm, hidden spike / arrow / statue traps,
    /// lever and pressure-plate doors, the Mummy Priest at the top) and the Weeping Canyon (3 levels down, cold
    /// and wet, rockfall and water-burst traps, the Giant Snake at the bottom). Both reuse the cave generator
    /// with their own config, materials and dressing; the layout comes from the world seed (once per new game).
    /// Menu: Ashvale/Build Expeditions (after Build Desert Data; then re-run Build Desert Scene for the doors).
    /// </summary>
    public static partial class DesertBuilder
    {
        public const string TempleScene = "Temple", CanyonScene = "Canyon", ArriveExpedition = "expedition";
        const string ScenesDir = "Assets/_Game/Scenes";

        static void ExitSpawn(Transform parent, string id, Vector3 pos, float yaw)
        {
            var sp = new GameObject("Spawn - " + id).AddComponent<SpawnPoint>();
            sp.id = id; sp.transform.SetParent(parent, true);
            sp.transform.position = pos; sp.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        [MenuItem("Ashvale/Build Expeditions (Temple + Canyon)")]
        public static void BuildExpeditions()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var gear = new List<ItemDefinition>();
            var cap = AssetDatabase.LoadAssetAtPath<LootTable>(LootDir + "/Loot_SkeletonCaptain.asset");
            if (cap != null && cap.gearPool != null) gear.AddRange(cap.gearPool);
            foreach (var id in new[] { "item_desert_robe", "item_sun_hat", "item_furlined_boots", "item_sand_veil", "item_wool_wrap" }) { var g = Item(id, false); if (g != null) gear.Add(g); }

            LootTable Loot(string name, int gmin, int gmax, float gearChance, params LootEntry[] e)
            {
                string p = LootDir + "/" + name + ".asset";
                var t = AssetDatabase.LoadAssetAtPath<LootTable>(p);
                if (t == null) { t = ScriptableObject.CreateInstance<LootTable>(); AssetDatabase.CreateAsset(t, p); }
                t.goldMin = gmin; t.goldMax = gmax; t.entries = e; t.gearChance = gearChance; t.gearPool = gear.ToArray();
                EditorUtility.SetDirty(t); return t;
            }
            LootEntry E(string itemId, float ch, int mn = 1, int mx = 1) => new LootEntry { item = Item(itemId, false), chance = ch, min = mn, max = mx };
            EnemyDefinition Clone(string protoAsset, string asset, string id, string name, Color tint, float hp, float armor, float speed, float dmg, float scale, int xp, LootTable loot, CreatureTag tags)
            {
                var proto = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyDir + "/" + protoAsset + ".asset");
                string p = EnemyDir + "/" + asset + ".asset";
                var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(p);
                if (d == null) { d = Object.Instantiate(proto); AssetDatabase.CreateAsset(d, p); }
                else EditorUtility.CopySerialized(proto, d);
                d.name = asset; d.id = id; d.displayName = name; d.tags = tags;
                d.visualTint = tint; d.color = tint;
                d.maxHealth = hp; d.armor = armor; d.moveSpeed = speed; d.attackDamage = dmg; d.scale = scale; d.xp = xp; d.lootTable = loot;
                d.relentless = false; d.role = EnemyRole.None; d.leashRange = 40f;
                EditorUtility.SetDirty(d); return d;
            }

            // ---- temple dwellers
            var lMummy = Loot("Loot_Mummy", 6, 18, 0.1f, E("item_dried_dates", 0.2f), E("item_minor_health_potion", 0.12f));
            var lSkel = Loot("Loot_CursedSkeleton", 8, 20, 0.12f, E("item_minor_mana_potion", 0.12f));
            var lSpirit = Loot("Loot_SandSpirit", 4, 14, 0.04f, E("item_cactus_pulp", 0.3f));
            var lPriest = Loot("Loot_MummyPriest", 220, 380, 1f, E("item_book_skill_radiance", 1f), E("item_book_skill_inferno", 0.5f), E("item_minor_health_potion", 1f, 4, 5), E("item_regen_draught", 1f, 1, 2), E("item_waterskin", 1f, 2, 2));
            var mummy = Clone("SkeletonWarrior", "Mummy", "enemy_mummy", "Mummy", new Color(0.86f, 0.78f, 0.6f), 190f, 8f, 2.6f, 22f, 1.15f, 55, lMummy, CreatureTag.Undead);
            mummy.attackType = DamageType.Necrotic; mummy.poisonPerSecond = 3f; mummy.poisonSeconds = 4f;
            var cursed = Clone("SkeletonArcher", "CursedSkeleton", "enemy_cursed_skeleton", "Cursed Skeleton", new Color(0.95f, 0.75f, 0.4f), 120f, 4f, 3.4f, 18f, 1.05f, 45, lSkel, CreatureTag.Undead);
            var spirit = Clone("Ghost", "SandSpirit", "enemy_sand_spirit", "Sand Spirit", new Color(0.95f, 0.78f, 0.45f), 90f, 0f, 4.2f, 16f, 1.1f, 50, lSpirit, CreatureTag.Ghost | CreatureTag.Undead);
            spirit.attackType = DamageType.Spirit;
            var priest = Clone("SkeletonCaptain", "MummyPriest", "enemy_mummy_priest", "The Mummy Priest", new Color(1f, 0.82f, 0.45f), 2600f, 18f, 3f, 42f, 1.9f, 900, lPriest, CreatureTag.Undead | CreatureTag.Boss);
            priest.attackType = DamageType.Fire; priest.knockback = 2.5f; priest.aggroRange = 14f; priest.relentless = true; priest.auraRadius = 12f; EditorUtility.SetDirty(priest);

            // ---- canyon dwellers
            var lCrawler = Loot("Loot_CanyonCrawler", 4, 12, 0.06f, E("item_minor_health_potion", 0.1f));
            var lSnake = Loot("Loot_GiantSnake", 300, 480, 1f, E("item_book_skill_glacial_burst", 1f), E("item_book_skill_storm_chain", 0.6f), E("item_snake_skin", 1f, 4, 6), E("item_minor_health_potion", 1f, 4, 5), E("item_regen_draught", 1f, 1, 2));
            var crawler = Clone("CaveSpider", "CanyonCrawler", "enemy_canyon_crawler", "Canyon Crawler", new Color(0.55f, 0.62f, 0.66f), 130f, 6f, 4f, 19f, 1.3f, 48, lCrawler, CreatureTag.Beast);
            crawler.attackType = DamageType.Ice;
            var snake = Clone("Cobra", "GiantSnake", "enemy_giant_snake", "The Giant Snake", new Color(0.32f, 0.42f, 0.3f), 3400f, 22f, 3.6f, 50f, 3.4f, 1200, lSnake, CreatureTag.Beast | CreatureTag.Boss);
            snake.attackRange = 3.6f; snake.knockback = 4f; snake.poisonPerSecond = 9f; snake.poisonSeconds = 6f; snake.aggroRange = 15f; snake.relentless = true; EditorUtility.SetDirty(snake);
            var cobra = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyDir + "/Cobra.asset");
            var gscorp = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyDir + "/GiantScorpion.asset");
            var scarab = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyDir + "/Scarab.asset");

            // ---- quests (started on entering, handed in when the boss falls)
            var quests = new List<QuestDefinition>
            {
                Quest("q_ch2_mummy_priest", "The Mummy Priest", true, "Elder Oshane",
                    "Something still keeps the Temple of the Sun. Climb its three floors and put the Mummy Priest to rest.",
                    "Handed in when he falls.", null, null, Rw(250, 900, 40, null, 0),
                    Obj(ObjectiveKind.Flag, "temple_cleared", 1, "Defeat the Mummy Priest at the top of the temple")),
                Quest("q_ch2_giant_snake", "The Serpent Below", true, "Talo",
                    "The water of the Weeping Canyon comes from deep below — and so does whatever eats the goats. Descend three levels and kill the Giant Snake.",
                    "Handed in when it dies.", null, null, Rw(300, 1200, 45, null, 0),
                    Obj(ObjectiveKind.Flag, "canyon_cleared", 1, "Kill the Giant Snake at the bottom of the canyon")),
            };

            // ---- configs + materials
            var baseCfg = AssetDatabase.LoadAssetAtPath<DungeonConfig>("Assets/_Game/Data/Dungeon/DungeonConfig.asset");
            var chest = AssetDatabase.LoadAssetAtPath<LootTable>(LootDir + "/Loot_GiantScorpion.asset");
            PackTemplate P(string name, int minF, int maxF, float w, params PackMember[] m) => new PackTemplate { name = name, members = m, minFloor = minF, maxFloor = maxF, weight = w, extraPerFloor = 0.5f };
            PackMember M(EnemyDefinition e, int mn, int mx) => new PackMember { enemy = e, min = mn, max = mx };
            FloorSettings F(int pmin, int pmax) => new FloorSettings { packsMin = pmin, packsMax = pmax, chestsMin = 1, chestsMax = 3, chestLoot = chest };

            var sandFloor = Mat("Temple Floor", new Color(0.95f, 0.88f, 0.74f), "Sandstone", 0.25f);
            var sandWall = Mat("Temple Wall", new Color(0.88f, 0.74f, 0.55f), "Sandstone", 0.1f);
            var templeCfg = Config("DungeonConfig_Temple", baseCfg, sandFloor, sandWall, new Color(0.16f, 0.12f, 0.08f), c =>
            {
                c.wallHeight = 3.4f; c.roughness = 0.05f; c.smoothingPasses = 2; c.chambersMin = 7; c.chambersMax = 9;
                c.trapsMin = 4; c.trapsMax = 7; c.spikeDamage = 26f;
                c.packs = new[] { P("Mummies", 1, 3, 2f, M(mummy, 2, 3)), P("Cursed patrol", 1, 3, 1.6f, M(cursed, 2, 3), M(mummy, 0, 1)), P("Sand spirits", 2, 3, 1.2f, M(spirit, 1, 3)), P("Scarabs", 1, 2, 0.8f, M(scarab, 4, 6)) };
                c.floors = new[] { F(5, 6), F(6, 7), F(6, 8) };
            });
            var wetRock = Wet("Canyon Wall", baseCfg.wallMaterial, new Color(0.72f, 0.55f, 0.46f), 0.62f);
            var wetFloor = Wet("Canyon Floor", baseCfg.groundMaterial, new Color(0.62f, 0.52f, 0.46f), 0.7f);
            var puddle = Mat("Canyon Puddle", new Color(0.05f, 0.09f, 0.1f), null, 0.97f);
            puddle.SetFloat("_Metallic", 0.3f); EditorUtility.SetDirty(puddle);
            var canyonCfg = Config("DungeonConfig_Canyon", baseCfg, wetFloor, wetRock, new Color(0.07f, 0.09f, 0.12f), c =>
            {
                c.wallHeight = 5f; c.roughness = 0.35f; c.smoothingPasses = 5; c.chambersMin = 8; c.chambersMax = 11;
                c.trapsMin = 4; c.trapsMax = 7; c.spikeDamage = 30f;
                c.packs = new[] { P("Crawlers", 1, 3, 2f, M(crawler, 2, 4)), P("Cobras", 1, 3, 1.4f, M(cobra, 2, 3)), P("Giant scorpion", 2, 3, 1f, M(gscorp, 1, 2)), P("Scarab swarm", 1, 3, 1f, M(scarab, 5, 8)) };
                c.floors = new[] { F(6, 7), F(7, 8), F(7, 9) };
            });

            // ---- scenes
            GameObject Model(string n) => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Kenney/Desert/" + n + ".fbx");
            var templeDecor = new List<GameObject>();
            foreach (var n in new[] { "statue_head", "statue_column", "statue_columnDamaged", "statue_obelisk", "statue_block", "pot_large", "pot_small", "statue_ring" }) { var g = Model(n); if (g != null) templeDecor.Add(g); }
            var canyonDecor = new List<GameObject>();
            foreach (var n in new[] { "rock_tallA", "rock_tallC", "rock_tallF", "stone_tallB", "stone_tallE", "rock_largeB", "rock_smallFlatA", "rock_smallG" }) { var g = Model(n); if (g != null) canyonDecor.Add(g); }

            AssetDatabase.SaveAssets();
            Scene(TempleScene, templeCfg, m =>
            {
                m.dungeonId = "temple"; m.regionName = "Temple of the Sun"; m.floorCount = 3;
                m.exitScene = GameSession.DesertScene; m.exitArrival = "temple_exit"; m.finalBoss = priest;
                m.ambientTemperature = 0.75f; m.leverDoors = true; m.trapStyle = DungeonManager.TrapStyle.Temple;
                m.expeditionQuest = "q_ch2_mummy_priest"; m.styleDecor = templeDecor.ToArray(); m.styleDecorScale = 1.6f;
                m.puddleMaterial = null; m.styleLight = new Color(1f, 0.62f, 0.3f);
            });
            Scene(CanyonScene, canyonCfg, m =>
            {
                m.dungeonId = "canyon"; m.regionName = "The Weeping Canyon"; m.floorCount = 3;
                m.exitScene = GameSession.DesertScene; m.exitArrival = "canyon_exit"; m.finalBoss = snake;
                m.ambientTemperature = -0.8f; m.leverDoors = false; m.trapStyle = DungeonManager.TrapStyle.Canyon;
                m.expeditionQuest = "q_ch2_giant_snake"; m.styleDecor = canyonDecor.ToArray(); m.styleDecorScale = 1.3f;
                m.puddleMaterial = puddle; m.styleLight = new Color(0.45f, 0.7f, 0.9f);
            });

            db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");   // opening scenes unloads it
            var qs = new List<Object>();
            foreach (var q in new[] { "q_ch2_mummy_priest", "q_ch2_giant_snake" }) qs.Add(AssetDatabase.LoadAssetAtPath<QuestDefinition>(QuestDir + "/" + q + ".asset"));
            var so = new SerializedObject(db);
            Append(so.FindProperty("quests"), qs.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            Debug.Log("[Desert] expeditions built: Temple + Canyon scenes, 7 enemies, 2 quests.");
        }

        /// <summary>A damp copy of a cave material: tinted red-brown and glossy, as if water runs down it.</summary>
        static Material Wet(string name, Material src, Color tint, float smooth)
        {
            if (src == null) return Mat(name, tint, "DesertRock", smooth);
            string p = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, p); }
            else m.CopyPropertiesFromMaterial(src);
            m.SetColor("_BaseColor", tint); m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
        }

        static DungeonConfig Config(string name, DungeonConfig src, Material ground, Material wall, Color ambient, System.Action<DungeonConfig> tweak)
        {
            string p = "Assets/_Game/Data/Dungeon/" + name + ".asset";
            var c = AssetDatabase.LoadAssetAtPath<DungeonConfig>(p);
            if (c == null) { c = Object.Instantiate(src); AssetDatabase.CreateAsset(c, p); }
            else EditorUtility.CopySerialized(src, c);
            c.name = name; c.groundMaterial = ground; c.wallMaterial = wall; c.ambientLight = ambient; c.safeZoneCount = 3;
            tweak(c);
            EditorUtility.SetDirty(c);
            return c;
        }

        static void Scene(string sceneName, DungeonConfig cfg, System.Action<DungeonManager> setup)
        {
            string src = ScenesDir + "/Chapter1 Ashvale/Dungeon.unity", dst = ScenesDir + "/Chapter2 Sunscar/" + sceneName + ".unity";
            string cfgPath = "Assets/_Game/Data/Dungeon/DungeonConfig_" + sceneName + ".asset";   // the cfg reference may be unloaded by the previous scene switch
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(dst) != null) AssetDatabase.DeleteAsset(dst);
            AssetDatabase.CopyAsset(src, dst);
            var scene = EditorSceneManager.OpenScene(dst, OpenSceneMode.Single);
            var dm = Object.FindAnyObjectByType<DungeonManager>();
            cfg = AssetDatabase.LoadAssetAtPath<DungeonConfig>(cfgPath);
            var so = new SerializedObject(dm);
            so.FindProperty("config").objectReferenceValue = cfg;
            so.FindProperty("startFloor").intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
            setup(dm);
            EditorUtility.SetDirty(dm);
            EditorSceneManager.SaveScene(scene);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == dst)) scenes.Add(new EditorBuildSettingsScene(dst, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
