using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Canopy;
using Ashvale.Items;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter X's creatures (design: "Creatures in the branches", for a hero of about level 90–95) and the Three as
    /// sparring partners. Until the Blender batch, stand-in looks from existing models: the boar is the Wildwood's,
    /// the viper Chapter II's cobra, the ape a small brown yeti, the bird the vulture grown, the bat the Pit's (approved
    /// for reuse), the spider Chapter I's (approved for reuse), the moth a pale bat.
    /// </summary>
    public static partial class CanopyBuilder
    {
        const string EnemyDir = "Assets/_Game/Data/Enemies/Canopy", LootDir = "Assets/_Game/Data/Loot/Canopy";

        static EnemyDefinition Creature(string id, string from, string name, float hp, float dmg, int xp, Color tint, float scale, LootTable loot, string model = null, float poison = 0f)
        {
            string path = EnemyDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            var src = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Game/Data/Enemies/" + from + ".asset");
            if (d == null) { d = src != null ? Object.Instantiate(src) : ScriptableObject.CreateInstance<EnemyDefinition>(); AssetDatabase.CreateAsset(d, path); }
            d.name = id; d.id = id; d.displayName = name; d.maxHealth = hp; d.attackDamage = dmg; d.xp = xp;
            d.visualTint = tint; d.color = tint; d.scale = scale; d.lootTable = loot;
            if (model != null) d.creatureModel = model;
            d.poisonPerSecond = poison; d.poisonSeconds = poison > 0f ? 5f : 0f;
            EditorUtility.SetDirty(d);
            return d;
        }

        static LootTable Loot(string id, int gold, params (string item, float chance, int min, int max)[] entries)
        {
            var t = Asset<LootTable>(LootDir + "/" + id + ".asset");
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DataDir + "/GameDatabase.asset");
            var list = new List<LootEntry>();
            foreach (var e in entries) { var it = db.FindItem(e.item); if (it != null) list.Add(new LootEntry { item = it, chance = e.chance, min = e.min, max = e.max }); }
            t.entries = list.ToArray(); t.goldMin = 0; t.goldMax = gold; t.gearChance = 0f;
            EditorUtility.SetDirty(t);
            return t;
        }

        static EnemyDefinition boar, viper, ape, bird, bat, spider, moth, sparEzra, sparNyx, sparVaelor;

        static void Creatures()
        {
            if (!AssetDatabase.IsValidFolder(EnemyDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Enemies", "Canopy");
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Data/Loot")) AssetDatabase.CreateFolder("Assets/_Game/Data", "Loot");
            if (!AssetDatabase.IsValidFolder(LootDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Loot", "Canopy");
            boar = Creature("c10_climbing_boar", "Wildwood/ww_boar", "Climbing Boar", 470f, 40f, 140, new Color(0.45f, 0.33f, 0.25f), 1f,
                Loot("Loot_c10_boar", 0, (CanopyStory.BoarMeat, 1f, 1, 1)));
            viper = Creature("c10_tree_viper", "Wildwood/ww_snake", "Tree Viper", 280f, 34f, 110, new Color(0.35f, 0.6f, 0.25f), 1.1f,
                Loot("Loot_c10_viper", 0, (CanopyStory.ViperSkin, 0.9f, 1, 1), (CanopyStory.ViperFang, 0.3f, 1, 1)), null, 14f);
            ape = Creature("c10_howler_ape", "Wildwood/ww_bear", "Howler Ape", 520f, 38f, 170, new Color(0.38f, 0.26f, 0.18f), 0.75f,
                Loot("Loot_c10_ape", 0, (CanopyStory.HowlerPelt, 0.9f, 1, 1), (CanopyStory.ApeTusk, 0.3f, 1, 2)), "HowlerApe");
            ape.isRanged = true; ape.attackRange = 9f; ape.projectileSpeed = 16f; ape.projectileColor = new Color(0.9f, 0.6f, 0.2f);
            ape.attackCooldown = 1.8f; ape.packAlertRadius = 18f; EditorUtility.SetDirty(ape);
            bird = Creature("c10_giant_bird", "Vulture", "Giant Bird", 380f, 44f, 150, new Color(0.7f, 0.6f, 0.45f), 1.8f, Loot("Loot_c10_bird", 0, (CanopyStory.Feather, 0.8f, 1, 2)));
            bird.moveSpeed = 7f; EditorUtility.SetDirty(bird);
            bat = Creature("c10_giant_bat", "Pit/pit_bat", "Giant Bat", 300f, 36f, 120, new Color(0.35f, 0.28f, 0.32f), 2.5f,
                Loot("Loot_c10_bat", 0, (CanopyStory.BatWing, 0.9f, 1, 1)));
            bat.moveSpeed = 6.5f; EditorUtility.SetDirty(bat);
            spider = Creature("c10_web_spider", "Wildwood/ww_spider", "Web Spider", 430f, 40f, 160, new Color(0.25f, 0.22f, 0.2f), 1.6f,
                Loot("Loot_c10_spider", 0, (CanopyStory.Silk, 0.8f, 1, 2)), "Spider", 10f);
            moth = Creature("c10_giant_moth", "Pit/pit_bat", "Giant Moth", 280f, 30f, 110, new Color(0.85f, 0.82f, 0.65f), 2.2f,
                Loot("Loot_c10_moth", 0, (CanopyStory.GlowDust, 0.8f, 1, 2)));
            moth.creatureModel = "GiantMoth";
            moth.aggroRange = 22f; EditorUtility.SetDirty(moth);   // drawn to light from further off

            // the Three as sparring partners: Ezra hits hard and slow, Nyx fast with a poisoned blade, Vaelor his duel self
            // the user: stronger than you, a real challenge; measured (2026-10-30 play test: at 14,000 / 125 a level-90 hero in
            // Chapter IX gear was at half health in 25 s with Ezra still at 88 %): about a 40–60 s fight a good player wins
            sparEzra = Creature("c10_spar_ezra", "Hollow9/c9_vaelor_duel", "Ezra", 7000f, 55f, 0, Color.white, 1f, null);
            sparEzra.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Visuals + "C4_Ezra.prefab");
            sparEzra.isRanged = false; sparEzra.attackType = 0; sparEzra.attackRange = 2.4f; sparEzra.attackCooldown = 1.5f; sparEzra.knockback = 2f; sparEzra.moveSpeed = 4.4f;
            EditorUtility.SetDirty(sparEzra);
            sparNyx = Creature("c10_spar_nyx", "Hollow9/c9_vaelor_duel", "Nyx", 5500f, 42f, 0, Color.white, 1f, null, null, 9f);
            sparNyx.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Visuals + "V5_nyx.prefab");
            sparNyx.isRanged = false; sparNyx.attackType = 0; sparNyx.attackRange = 2f; sparNyx.attackCooldown = 0.95f; sparNyx.moveSpeed = 5.8f;
            EditorUtility.SetDirty(sparNyx);
            sparVaelor = Creature("c10_spar_vaelor", "Hollow9/c9_vaelor_duel", "Vaelor", 5000f, 38f, 0, Color.white, 1f, null);
        }

        /// <summary>Where they live (the middle band by day; the bats after dark; the deep band's spiders and moths).</summary>
        static CanopyCreatures.Den[] Dens()
        {
            float mid = CanopyMap.MidY, deep = CanopyMap.DeepY;
            var fA = CanopyMap.GlowRoots;
            var fB = CanopyMap.WebbedFork;
            CanopyCreatures.Den D(string id, EnemyDefinition k, Vector3 at, int n, bool night = false) => new CanopyCreatures.Den { id = id, kind = k, at = at, count = n, nightOnly = night, flies = k == bird };
            return new[]
            {
                D("boars_fig", boar, CanopyMap.BoarTree.Point(90f, 6f, mid - 2f), 3),
                D("boars_armoury", boar, CanopyMap.Armoury.Point(200f, 4.5f, mid - 1f), 2),
                D("vipers_command", viper, CanopyMap.Command.Point(300f, 5f, mid - 3f), 2),
                D("apes", ape, CanopyMap.ApeTree.Point(60f, 6f, mid + 4f), 4),
                D("birds", bird, CanopyMap.ApeTree.Point(240f, 6f, mid + 4f), 2),
                D("bats", bat, CanopyMap.BatTree.Point(90f, 5f, mid - 6f), 4, true),
                D("spiders_hollow", spider, CanopyMap.Hollow.Point(120f, 5.5f, deep), 2),
                D("spiders_roots", spider, fA.Point(150f, 4.5f, deep - 2f), 2),
                D("moths_fork", moth, fB.Point(300f, 4.5f, deep + 1f), 3),
            };
        }

        static void WireManager(GameObject root)
        {
            var mgr = root.GetComponent<CanopyManager>();
            var so = new SerializedObject(mgr);
            so.FindProperty("enemyPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyAI>("Assets/_Game/Prefabs/Enemy.prefab");
            so.FindProperty("sparEzra").objectReferenceValue = sparEzra;
            so.FindProperty("sparNyx").objectReferenceValue = sparNyx;
            so.FindProperty("sparVaelor").objectReferenceValue = sparVaelor;
            so.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<CanopyCreatures>().SetDens(Dens());
        }
    }
}
