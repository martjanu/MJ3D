using System;
using System.Collections.Generic;
using Ashvale.Stats;
using UnityEngine;

namespace Ashvale.Items
{
    /// <summary>One possible random bonus and which slots can roll it.</summary>
    [Serializable]
    public struct AffixDefinition
    {
        public Stat stat;
        public float minFlat, maxFlat;
        [Tooltip("0.05 = 5%.")]
        public float minPercent, maxPercent;
        [Tooltip("Empty = any equippable slot.")]
        public EquipSlot[] slots;

        public bool Allows(EquipSlot s)
        {
            if (slots == null || slots.Length == 0) return true;
            for (int i = 0; i < slots.Length; i++) if (slots[i] == s) return true;
            return false;
        }
    }

    /// <summary>Global rules for rolling item rarity and random bonuses.</summary>
    [CreateAssetMenu(fileName = "LootSettings", menuName = "Ashvale/Loot Settings")]
    public class LootSettings : ScriptableObject
    {
        [Tooltip("Relative chance of each rarity for normal drops: Common, Uncommon, Rare, Epic, Legendary.")]
        public float[] rarityWeights = { 60f, 28f, 10f, 2f, 0.3f };
        public AffixDefinition[] affixes;

        /// <summary>Pick a rarity. <paramref name="luck"/> shifts weight from Common toward the rarer tiers; the hero's own
        /// Luck adds to that and caps the result (<see cref="Luck"/>): with Luck 5, Rare at best.</summary>
        public Rarity RollRarity(System.Random rng, float luck = 0f)
        {
            luck += Luck.Tilt;
            int top = Mathf.Min(rarityWeights.Length - 1, (int)Luck.Cap);
            float total = 0f;
            for (int i = 0; i <= top; i++) total += Weight(i, luck);
            double roll = rng.NextDouble() * total;
            for (int i = 0; i <= top; i++)
            {
                roll -= Weight(i, luck);
                if (roll <= 0) return (Rarity)i;
            }
            return Rarity.Common;
        }

        float Weight(int i, float luck) => i == 0 ? Mathf.Max(0f, rarityWeights[0] * (1f - luck)) : rarityWeights[i] * (1f + luck * i);

        /// <summary>Create an item: rarity, rolled affixes (no duplicate stats), full durability.</summary>
        public ItemInstance Roll(ItemDefinition def, System.Random rng, Rarity rarity, int count = 1)
        {
            if (!def.canRollRarity || !def.IsEquippable) return new ItemInstance(def, count);
            if (rarity > def.maxRarity) rarity = def.maxRarity;   // a copper ring can be a fine copper ring, never a legendary one
            int wanted = RarityInfo.AffixCount(rarity);
            var picked = new List<StatBonus>(wanted);
            if (wanted > 0 && affixes != null)
            {
                var pool = new List<AffixDefinition>();
                for (int i = 0; i < affixes.Length; i++) if (affixes[i].Allows(def.slot)) pool.Add(affixes[i]);
                while (picked.Count < wanted && pool.Count > 0)
                {
                    int idx = rng.Next(pool.Count);
                    var a = pool[idx];
                    pool.RemoveAt(idx);
                    float t = (float)rng.NextDouble();
                    float flat = Mathf.Lerp(a.minFlat, a.maxFlat, t);
                    float pct = Mathf.Lerp(a.minPercent, a.maxPercent, t);
                    if (!StatInfo.IsPercentStat(a.stat) && Mathf.Abs(flat) >= 1f) flat = Mathf.Round(flat);
                    else flat = Mathf.Round(flat * 100f) / 100f;
                    pct = Mathf.Round(pct * 100f) / 100f;
                    picked.Add(new StatBonus(a.stat, flat, pct));
                }
            }
            return new ItemInstance(def, count, rarity, picked);
        }
    }
}
