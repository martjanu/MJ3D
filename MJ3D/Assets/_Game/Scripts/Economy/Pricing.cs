using Ashvale.Items;
using UnityEngine;

namespace Ashvale.Economy
{
    /// <summary>Price math (pure, unit-tested). Charisma above the start lowers buy prices and raises sell prices.</summary>
    public static class Pricing
    {
        /// <summary>Multiplier on buy prices (1 at the starting Charisma).</summary>
        public static float CharismaFactor(EconomyConfig cfg, float charisma, float startingCharisma)
            => Mathf.Clamp(1f - cfg.charismaPerPoint * (charisma - startingCharisma), cfg.bestPriceFactor, cfg.worstPriceFactor);

        public static int BuyPrice(EconomyConfig cfg, ItemInstance it, float charismaFactor)
            => Mathf.Max(1, Mathf.RoundToInt(it.UnitValue * cfg.buyMarkup * charismaFactor));

        /// <summary>Spell books cost a fortune to buy but traders pay little for them (a quarter of the usual rate).</summary>
        public const float BookSellShare = 0.25f;

        public static int SellPrice(EconomyConfig cfg, ItemInstance it, float charismaFactor)
            => Mathf.Max(0, Mathf.RoundToInt(it.UnitValue * cfg.sellRate / charismaFactor * (it.Definition != null && it.Definition.category == ItemCategory.SkillBook ? BookSellShare : 1f)));

        /// <summary>0 when undamaged or unbreakable.</summary>
        public static int RepairCost(EconomyConfig cfg, ItemInstance it, float charismaFactor)
        {
            if (!it.Definition.Breakable || it.Definition.refillable || it.Durability01 >= 0.999f) return 0;
            float missing = 1f - it.Durability01;
            float full = it.Definition.value * RarityInfo.ValueScale(it.Rarity) * (1f + it.Upgrade * 0.5f);
            return Mathf.Max(1, Mathf.CeilToInt(full * missing * cfg.repairRate * charismaFactor));
        }

        /// <summary>Tier for the next upgrade, or false if the item is at the maximum or can't be upgraded.</summary>
        public static bool NextUpgrade(EconomyConfig cfg, ItemInstance it, out UpgradeTier tier, out int gold, float charismaFactor)
        {
            tier = default; gold = 0;
            if (!CanUpgrade(it) || it.Upgrade >= cfg.MaxUpgrade) return false;
            tier = cfg.upgradeTiers[it.Upgrade];
            gold = Mathf.Max(1, Mathf.RoundToInt((tier.goldBase + tier.goldPerValue * it.Definition.value) * charismaFactor));
            return true;
        }

        /// <summary>Weapons and armor with a damage or armor value can be upgraded.</summary>
        public static bool CanUpgrade(ItemInstance it)
            => it != null && (it.Definition.category == ItemCategory.Weapon || it.Definition.category == ItemCategory.Armor) &&
               (it.Definition.damage > 0f || it.Definition.armor > 0f);
    }
}
