using Ashvale.Items;

namespace Ashvale.Audio
{
    /// <summary>
    /// The sound of what you did in a shop or a service window (the user, 2026-11-01): buying food rustles its paper, a
    /// drink clinks, steel rings, leather and mail creak and jingle, a bottle's cork pops, a book's pages turn; sleep,
    /// a hot meal, feeding someone, salt scraped, a whetstone, water poured each have their own.
    /// </summary>
    public static class WindowSounds
    {
        /// <summary>What buying this item sounds like.</summary>
        public static SfxKind ForItem(ItemDefinition d)
        {
            if (d == null) return SfxKind.Coin;
            switch (d.category)
            {
                case ItemCategory.Weapon: return SfxKind.ShopSteel;
                case ItemCategory.Armor: case ItemCategory.Accessory: return SfxKind.ShopArmour;
                case ItemCategory.SkillBook: return SfxKind.ShopBook;
            }
            if (d.restoreWater > 0f && d.restoreHunger <= 0f) return SfxKind.ShopDrink;
            if (d.restoreHunger > 0f) return SfxKind.ShopFood;
            if (d.restoreHealth > 0f || d.restoreHealthShare > 0f || (d.id != null && (d.id.Contains("potion") || d.id.Contains("draught") || d.id.Contains("tonic")))) return SfxKind.ShopPotion;
            return SfxKind.Coin;
        }

        /// <summary>A service window's action, by what it says it does.</summary>
        public static SfxKind ForAction(string label)
        {
            string l = label != null ? label.ToLowerInvariant() : "";
            if (l.Contains("% food")) return SfxKind.Feed;                                           // feeding Hal or Ezra
            if (l.Contains("sleep") || l.Contains("rent a room") || l.Contains("free night") || l.Contains("wait until")) return SfxKind.Sleep;
            if (l.Contains("hot meal") || l.Contains("cook")) return SfxKind.HotFood;
            if (l.Contains("bread")) return SfxKind.ShopFood;
            if (l.Contains("salt")) return SfxKind.Salts;
            if (l.Contains("sharpen")) return SfxKind.Whetstone;
            if (l.Contains("pour") || l.Contains("fill") || l.Contains("haul up")) return SfxKind.Pour;
            if (l.Contains("drink")) return SfxKind.ShopDrink;
            if (l.Contains("brew")) return SfxKind.ShopPotion;
            if (l.Contains("scroll")) return SfxKind.ShopBook;
            return SfxKind.UiConfirm;
        }
    }
}
