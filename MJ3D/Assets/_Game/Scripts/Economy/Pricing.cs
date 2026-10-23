using Ashvale.Items;
using UnityEngine;

namespace Ashvale.Economy
{
    /// <summary>Price math (pure, unit-tested). Luck above the start lowers buy prices and fees and raises sell prices.</summary>
    public static class Pricing
    {
        /// <summary>Multiplier on buy prices (1 at the starting Luck).</summary>
        public static float LuckFactor(EconomyConfig cfg, float luck, float startingLuck)
            => Mathf.Clamp(1f - cfg.charismaPerPoint * (luck - startingLuck), cfg.bestPriceFactor, cfg.worstPriceFactor);

        public static int BuyPrice(EconomyConfig cfg, ItemInstance it, float priceFactor)
            => Mathf.Max(1, Mathf.RoundToInt(it.UnitValue * cfg.buyMarkup * priceFactor));

        /// <summary>Spell books cost a fortune to buy but traders pay little for them (a quarter of the usual rate).</summary>
        public const float BookSellShare = 0.25f;

        public static int SellPrice(EconomyConfig cfg, ItemInstance it, float priceFactor)
            => Mathf.Max(0, Mathf.RoundToInt(it.UnitValue * cfg.sellRate / priceFactor * (it.Definition != null && it.Definition.category == ItemCategory.SkillBook ? BookSellShare : 1f)));

        /// <summary>0 when undamaged or unbreakable.</summary>
        public static int RepairCost(EconomyConfig cfg, ItemInstance it, float priceFactor)
        {
            if (!it.Definition.Breakable || it.Definition.refillable || it.Durability01 >= 0.999f) return 0;
            float missing = 1f - it.Durability01;
            float full = it.Definition.value * RarityInfo.ValueScale(it.Rarity) * (1f + it.Upgrade * 0.5f);
            return Mathf.Max(1, Mathf.CeilToInt(full * missing * cfg.repairRate * priceFactor));
        }

        /// <summary>Tier for the next upgrade, or false if the item is at the maximum or can't be upgraded.</summary>
        public static bool NextUpgrade(EconomyConfig cfg, ItemInstance it, out UpgradeTier tier, out int gold, float priceFactor)
        {
            tier = default; gold = 0;
            if (!CanUpgrade(it) || it.Upgrade >= cfg.MaxUpgrade) return false;
            tier = cfg.upgradeTiers[it.Upgrade];
            gold = Mathf.Max(1, Mathf.RoundToInt((tier.goldBase + tier.goldPerValue * it.Definition.value) * priceFactor));
            return true;
        }

        /// <summary>Weapons and armor with a damage or armor value can be upgraded.</summary>
        public static bool CanUpgrade(ItemInstance it)
            => it != null && (it.Definition.category == ItemCategory.Weapon || it.Definition.category == ItemCategory.Armor) &&
               (it.Definition.damage > 0f || it.Definition.armor > 0f);
    }
}
