using UnityEngine;

namespace Ashvale.Items
{
    /// <summary>
    /// The hero's Luck (the attribute that used to be Charisma). It lowers prices and fees (see Economy.Fees and
    /// HeroTrading), tilts random gear toward the rarer tiers, and caps how rare it can come at all — found, dropped
    /// or on a trader's shelf (the rarer things are always snapped up by someone luckier before you get there):
    /// Luck below 10 = Rare at best, below 15 = Epic at best, 15 and up = Legendary.
    /// </summary>
    public static class Luck
    {
        public const float Start = 5f, EpicFrom = 10f, LegendaryFrom = 15f;
        /// <summary>Extra rarity tilt per Luck point above the start (on top of a loot table's own luck).</summary>
        public const float TiltPerPoint = 0.03f;

        /// <summary>The hero's Luck, set by the hero whenever the stats change (-1 = no hero: no cap, no tilt).</summary>
        public static float Points = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Points = -1f;

        public static Rarity MaxRarityFor(float luck) => luck >= LegendaryFrom ? Rarity.Legendary : luck >= EpicFrom ? Rarity.Epic : Rarity.Rare;

        /// <summary>The rarest thing the hero can come by now.</summary>
        public static Rarity Cap => Points < 0f ? Rarity.Legendary : MaxRarityFor(Points);

        public static float Tilt => Points < 0f ? 0f : Mathf.Max(0f, Points - Start) * TiltPerPoint;

        /// <summary>Too rare for the hero's luck?</summary>
        public static bool BeyondReach(ItemInstance it) => it != null && it.Definition != null && it.Definition.canRollRarity && it.Rarity > Cap;
    }
}
