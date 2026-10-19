using System.Collections.Generic;
using Ashvale.AI;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Harder enemies (batch 13). Each chapter opens dangerous for the hero's level at that point and gets easier
    /// only as the hero grows. Chapter I is tuned around a level 1-10 hero (the deep floors much tougher than
    /// before); Chapter II around the level ~14 hero who arrives in the Sunscar (HP ~300, ~18 per hit, ~12 armor):
    /// a lone jackal now takes ~10 hits and hurts. Absolute values — running it again changes nothing.
    /// The Great Sandworm is defined in code and is not touched. BalanceTests keep Chapter I winnable
    /// (level-1 skeleton patrol, level-5 warband with potions, level-8 Queen) — values sit near those limits.
    /// </summary>
    public static class EnemyRebalancePass
    {
        // id: hp, armor, damage, xp
        static readonly Dictionary<string, float[]> Table = new Dictionary<string, float[]>
        {
            // ---- Chapter I: Mossfang Hollow ----
            { "enemy_giant_rat",          new[] {   32f,  0f,  4f,    4f } },
            { "enemy_goblin_scavenger",   new[] {   40f,  1f,  6f,   10f } },
            { "enemy_spiderling",         new[] {   20f,  0f,  4f,    2f } },
            { "enemy_cave_spider",        new[] {   60f,  2f,  8f,   13f } },
            { "enemy_skeleton_warrior",   new[] {   62f, 10f, 10f,   12f } },
            { "enemy_skeleton_archer",    new[] {   40f,  0f,  9f,   11f } },
            { "enemy_ghost",              new[] {   70f,  0f, 13f,   18f } },
            { "enemy_skeleton_captain",   new[] {  180f, 10f, 16f,   60f } },
            { "enemy_bone_golem",         new[] {  520f, 16f, 34f,  170f } },
            { "enemy_spider_queen",       new[] {  920f,  8f, 19f,  400f } },
            // ---- Chapter II: the Sunscar, the Temple, the Canyon ----
            { "enemy_scarab",           new[] {    45f,  6f,  9f,   10f } },
            { "enemy_jackal",           new[] {   130f,  4f, 19f,   28f } },
            { "enemy_vulture",          new[] {   120f,  2f, 18f,   24f } },
            { "enemy_cobra",            new[] {   170f,  4f, 28f,   42f } },
            { "enemy_scorpion",         new[] {   200f, 10f, 24f,   46f } },
            { "enemy_sand_spirit",      new[] {   200f,  0f, 30f,   75f } },
            { "enemy_cursed_skeleton",  new[] {   240f,  8f, 32f,   66f } },
            { "enemy_canyon_crawler",   new[] {   280f, 12f, 34f,   70f } },
            { "enemy_mummy",            new[] {   360f, 14f, 38f,   80f } },
            { "enemy_giant_scorpion",   new[] {   650f, 20f, 50f,  140f } },
            { "enemy_mummy_priest",       new[] { 4200f, 22f, 65f, 1300f } },
            { "enemy_giant_snake",        new[] { 5200f, 26f, 75f, 1600f } },
        };

        [MenuItem("Ashvale/Rebalance Enemies (harder chapter starts)")]
        public static void Run()
        {
            int n = 0;
            var missing = new List<string>(Table.Keys);
            foreach (var g in AssetDatabase.FindAssets("t:Ashvale.AI.EnemyDefinition"))
            {
                var e = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(g));
                if (e == null || !Table.TryGetValue(e.id, out var v)) continue;
                e.maxHealth = v[0]; e.armor = v[1]; e.attackDamage = v[2]; e.xp = Mathf.RoundToInt(v[3]);
                EditorUtility.SetDirty(e);
                missing.Remove(e.id);
                n++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[EnemyRebalance] updated " + n + " enemies" + (missing.Count > 0 ? ", not found: " + string.Join(", ", missing) : ""));
        }
    }
}
