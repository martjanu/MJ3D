using System;
using Ashvale.Items;
using UnityEngine;

namespace Ashvale.Economy
{
    [Serializable]
    public struct MaterialCost
    {
        public ItemDefinition item;
        [Min(1)] public int count;
    }

    /// <summary>What one blacksmith upgrade level costs: gold (flat + share of the item's value) and materials.</summary>
    [Serializable]
    public struct UpgradeTier
    {
        [Min(0)] public int goldBase;
        [Tooltip("Extra gold as a multiple of the item's base value.")]
        [Min(0)] public float goldPerValue;
        public MaterialCost[] materials;
    }

    /// <summary>Prices, Luck effect, repairs and upgrades (design doc: Items, inventory, loot &amp; economy).</summary>
    [CreateAssetMenu(fileName = "EconomyConfig", menuName = "Ashvale/Economy Config")]
    public class EconomyConfig : ScriptableObject
    {
        [Header("Trading")]
        [Tooltip("Shop price = item value x this.")]
        [Min(0.1f)] public float buyMarkup = 1f;
        [Tooltip("What a shop pays = item value x this.")]
        [Range(0f, 1f)] public float sellRate = 0.4f;
        [Tooltip("Each Luck point above the start makes buying and fees this much cheaper (and selling better).")]
        [Range(0f, 0.1f)] public float charismaPerPoint = 0.02f;   // (Luck now; the field keeps its old name for the saved asset)
        [Range(0.5f, 1f)] public float bestPriceFactor = 0.75f;
        [Range(1f, 1.5f)] public float worstPriceFactor = 1.25f;
        [Tooltip("Items a shop holds at most (stock + things sold to it).")]
        [Range(6, 48)] public int maxShopStock = 24;

        [Header("Blacksmith")]
        [Tooltip("Repair cost = missing durability share x item value x this.")]
        [Min(0)] public float repairRate = 0.5f;
        [Tooltip("Level 1, 2, 3... (the list length is the maximum level).")]
        public UpgradeTier[] upgradeTiers;

        public int MaxUpgrade => upgradeTiers != null ? upgradeTiers.Length : 0;
    }
}
