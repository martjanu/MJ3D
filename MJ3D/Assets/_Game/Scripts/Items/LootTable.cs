using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Items
{
    [Serializable]
    public struct LootEntry
    {
        public ItemDefinition item;
        [Range(0f, 1f)] public float chance;
        [Min(1)] public int min;
        [Min(1)] public int max;
    }

    /// <summary>
    /// What one enemy (or chest) can drop: gold, independent item rolls, and a chance at one random piece
    /// of gear from a pool, which rolls a rarity from <see cref="LootSettings"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "LootTable", menuName = "Ashvale/Loot Table")]
    public class LootTable : ScriptableObject
    {
        [Header("Gold")]
        [Min(0)] public int goldMin;
        [Min(0)] public int goldMax;

        [Header("Items (each rolled on its own)")]
        public LootEntry[] entries;

        [Header("Gear")]
        [Range(0f, 1f)] public float gearChance = 0.1f;
        public ItemDefinition[] gearPool;
        [Tooltip("Shifts rarity toward Rare/Epic (elites and rare monsters).")]
        [Range(0f, 1f)] public float luck;

        public int RollGold(System.Random rng) => goldMax <= 0 ? 0 : rng.Next(goldMin, goldMax + 1);

        public List<ItemInstance> RollItems(System.Random rng, LootSettings settings)
        {
            var result = new List<ItemInstance>();
            if (entries != null)
                foreach (var e in entries)
                {
                    if (e.item == null || rng.NextDouble() >= e.chance) continue;
                    int n = rng.Next(Mathf.Max(1, e.min), Mathf.Max(e.min, e.max) + 1);
                    result.Add(new ItemInstance(e.item, Mathf.Min(n, e.item.maxStack)));
                }
            if (gearPool != null && gearPool.Length > 0 && rng.NextDouble() < gearChance)
            {
                var def = gearPool[rng.Next(gearPool.Length)];
                if (def != null)
                {
                    var rarity = settings != null ? settings.RollRarity(rng, luck) : Rarity.Common;
                    result.Add(settings != null ? settings.Roll(def, rng, rarity) : new ItemInstance(def));
                }
            }
            return result;
        }
    }
}
