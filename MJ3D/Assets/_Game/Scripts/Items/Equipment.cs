using System;

namespace Ashvale.Items
{
    /// <summary>The nine worn positions. Rings have two.</summary>
    /// <summary>Worn slots. Saves store the index: only ever append new slots at the end.</summary>
    // (Legs at the end, 2026-11-19: the user, "the slot must be trousers, and make some item for it"; saves keep the slot numbers)
    public enum WornSlot { Weapon, OffHand, Helmet, Chest, Gloves, Boots, Ring1, Ring2, Amulet, Face, Legs }

    /// <summary>
    /// What the hero wears. Pure data and slot rules (two-handed weapons block the off-hand);
    /// stat requirements and inventory space are checked by the owner before calling <see cref="Equip"/>.
    /// </summary>
    public class Equipment
    {
        public const int SlotCount = 11;
        readonly ItemInstance[] worn = new ItemInstance[SlotCount];

        public event Action Changed;

        public ItemInstance this[WornSlot s] => worn[(int)s];

        public ItemInstance Weapon => worn[(int)WornSlot.Weapon];

        public static string Label(WornSlot s)
        {
            switch (s)
            {
                case WornSlot.OffHand: return "Off-hand";
                case WornSlot.Ring1: return "Ring";
                case WornSlot.Ring2: return "Ring";
                case WornSlot.Legs: return "Trousers";
                default: return s.ToString();
            }
        }

        /// <summary>The worn slot an item would go into (free ring slot preferred).</summary>
        public WornSlot? TargetSlot(ItemDefinition def)
        {
            switch (def.slot)
            {
                case EquipSlot.Weapon: return WornSlot.Weapon;
                case EquipSlot.OffHand: return WornSlot.OffHand;
                case EquipSlot.Helmet: return WornSlot.Helmet;
                case EquipSlot.Chest: return WornSlot.Chest;
                case EquipSlot.Gloves: return WornSlot.Gloves;
                case EquipSlot.Boots: return WornSlot.Boots;
                case EquipSlot.Amulet: return WornSlot.Amulet;
                case EquipSlot.Face: return WornSlot.Face;
                case EquipSlot.Legs: return WornSlot.Legs;
                case EquipSlot.Ring: return worn[(int)WornSlot.Ring1] == null || worn[(int)WornSlot.Ring2] != null ? WornSlot.Ring1 : WornSlot.Ring2;
                default: return null;
            }
        }

        /// <summary>How many items equipping this would take off (to check inventory space first).</summary>
        /// <summary>Something worn that can't come off stands in the way of wearing <paramref name="def"/> (it would be pushed off).</summary>
        public ItemInstance StuckFor(ItemDefinition def)
        {
            var target = def != null ? TargetSlot(def) : null;
            if (target == null) return null;
            var w = worn[(int)target.Value];
            return w != null && w.Definition.StuckOn ? w : null;
        }

                public int DisplacedCount(ItemDefinition def)
        {
            var target = TargetSlot(def);
            if (target == null) return 0;
            int n = worn[(int)target.Value] != null ? 1 : 0;
            if (def.twoHanded && worn[(int)WornSlot.OffHand] != null && !KeepsLight(def, worn[(int)WornSlot.OffHand].Definition)) n++;
            if (def.slot == EquipSlot.OffHand && Weapon != null && Weapon.Definition.twoHanded && !KeepsLight(Weapon.Definition, def)) n++;
            return n;
        }

        /// <summary>Wear <paramref name="item"/>; writes whatever had to come off into <paramref name="removedA"/>/<paramref name="removedB"/>.</summary>
        public bool Equip(ItemInstance item, out ItemInstance removedA, out ItemInstance removedB)
        {
            removedA = removedB = null;
            var target = item != null ? TargetSlot(item.Definition) : null;
            if (target == null) return false;
            int t = (int)target.Value;
            removedA = worn[t];
            // a two-handed weapon empties the other hand, whatever it held (a shield, a torch)
            var off = worn[(int)WornSlot.OffHand];
            if (item.Definition.twoHanded && off != null && !KeepsLight(item.Definition, off.Definition)) { removedB = off; worn[(int)WornSlot.OffHand] = null; }
            else if (item.Definition.slot == EquipSlot.OffHand && Weapon != null && Weapon.Definition.twoHanded && !KeepsLight(Weapon.Definition, item.Definition))
            { removedB = Weapon; worn[(int)WornSlot.Weapon] = null; }
            worn[t] = item;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Nothing is held beside a two-handed weapon: it takes both hands, and the other hand's slot is gone
        /// while it's held (the user, 2026-11-17, for every two-handed weapon in the game). Until then a torch or a lantern
        /// could be held beside a staff or a great sword, though not beside a pickaxe. Light with both hands full: the
        /// miner's hat, or a light set down.</summary>
        public static bool KeepsLight(ItemDefinition twoHander, ItemDefinition off) => false;

        /// <summary>Both hands are on the weapon: the off-hand slot holds nothing and isn't shown.</summary>
        public bool TwoHandsFull => Weapon != null && Weapon.Definition.twoHanded;

        public ItemInstance Unequip(WornSlot s)
        {
            var it = worn[(int)s];
            if (it == null) return null;
            worn[(int)s] = null;
            Changed?.Invoke();
            return it;
        }

        /// <summary>Remove a specific instance (it broke). Returns the slot it was in, or null.</summary>
        public WornSlot? Remove(ItemInstance item)
        {
            for (int i = 0; i < SlotCount; i++)
                if (ReferenceEquals(worn[i], item)) { worn[i] = null; Changed?.Invoke(); return (WornSlot)i; }
            return null;
        }
    }
}
