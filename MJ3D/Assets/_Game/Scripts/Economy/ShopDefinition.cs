using System;
using Ashvale.Items;
using UnityEngine;

namespace Ashvale.Economy
{
    [Serializable]
    public struct StockEntry
    {
        public ItemDefinition item;
        [Min(1)] public int min;
        [Min(1)] public int max;
        [Tooltip("Chance the item is in stock after a refresh.")]
        [Range(0f, 1f)] public float chance;
        [Tooltip("Always on the shelf after every refresh (listed first, never squeezed out).")]
        public bool always;
    }

    /// <summary>
    /// One shop: who runs it, what it sells (rolled again every few days), what it buys, and whether the
    /// blacksmith services (repair, upgrade) are offered.
    /// </summary>
    [CreateAssetMenu(fileName = "Shop", menuName = "Ashvale/Shop")]
    public class ShopDefinition : ScriptableObject
    {
        [Tooltip("Stable id used by counters and saves (shop_blacksmith...).")]
        public string id = "shop_id";
        public string shopName = "Shop";
        public string keeper = "Keeper";
        [TextArea(2, 4)] public string greeting;
        [Tooltip("Categories this shop buys. Empty = buys anything (general trader).")]
        public ItemCategory[] buys;
        [Tooltip("Also buys Mage weapons and clothes (staffs, robes) even if Weapon/Armor isn't in 'buys' — the alchemist.")]
        public bool buysMageGear;
        public StockEntry[] stock;
        [Tooltip("In-game days between stock refreshes.")]
        [Range(1, 14)] public int refreshDays = 3;
        public bool repairs;

        public bool Buys(ItemDefinition def)
        {
            if (def == null || def.category == ItemCategory.Quest || def.IsBoundQuestItem) return false;
            if (buys == null || buys.Length == 0) return true;
            if (buysMageGear && def.role == GearRole.Mage && (def.category == ItemCategory.Weapon || def.category == ItemCategory.Armor)) return true;
            foreach (var c in buys) if (c == def.category) return true;
            return false;
        }
    }
}
