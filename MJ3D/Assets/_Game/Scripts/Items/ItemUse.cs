using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Items
{
    /// <summary>
    /// What clicking a special item in the bag does (a map opens, a tent is pitched, a whistle calls the horse).
    /// The feature that owns the item registers its use here, so the inventory doesn't need to know every chapter.
    /// Ordinary kinds (gear, bags, potions, books, scrolls) are handled by the inventory itself.
    /// </summary>
    public static class ItemUse
    {
        /// <summary>A use: the hero's inventory and the bag slot clicked.</summary>
        public delegate void Use(Player.HeroInventory inventory, int bagIndex);

        static readonly Dictionary<string, Use> byId = new Dictionary<string, Use>();
        static readonly List<(Func<ItemDefinition, bool> match, Use use)> byRule = new List<(Func<ItemDefinition, bool>, Use)>();

        /// <summary>Register at <see cref="RuntimeInitializeLoadType.AfterAssembliesLoaded"/> (after the reset).</summary>
        public static void Register(string itemId, Use use) { if (!string.IsNullOrEmpty(itemId) && use != null) byId[itemId] = use; }
        public static void Register(Func<ItemDefinition, bool> match, Use use) { if (match != null && use != null) byRule.Add((match, use)); }

        /// <summary>Run the item's registered use. False if it has none.</summary>
        public static bool TryUse(Player.HeroInventory inventory, int bagIndex, ItemDefinition d)
        {
            if (d == null) return false;
            if (byId.TryGetValue(d.id, out var use)) { use(inventory, bagIndex); return true; }
            foreach (var r in byRule) if (r.match(d)) { r.use(inventory, bagIndex); return true; }
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { byId.Clear(); byRule.Clear(); }
    }
}
