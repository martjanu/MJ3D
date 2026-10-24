using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;

namespace Ashvale.UI
{
    /// <summary>
    /// Moving things between your bags and someone else's (the crewmate, a sea-chest, the guild storage):
    /// a click moves one, Shift+click the whole stack.
    /// </summary>
    public static class StackMove
    {
        public const string Hint = "Click moves one; Shift+click moves the whole stack.";

        static bool Whole => GameInput.ShiftHeld;

        /// <summary>Take one (or, with Shift, all) out of a bag slot. Null if the slot is empty.</summary>
        public static ItemInstance FromBag(Inventory bag, int index)
        {
            var it = bag[index];
            if (it == null) return null;
            if (Whole || it.Count <= 1) return bag.TakeAt(index);
            var one = it.Copy(1);
            bag.RemoveAt(index, 1);
            return one;
        }

        /// <summary>Move one (or, with Shift, all) of list[i] into the hero's bags. Returns how many moved (0 = no room).</summary>
        public static int ToHero(List<ItemInstance> list, int i, HeroInventory inv)
        {
            if (i < 0 || i >= list.Count || inv == null) return 0;
            var it = list[i];
            int want = Whole ? it.Count : 1;
            var part = it.Copy(want);
            int added = inv.Add(part);
            if (added <= 0) return 0;
            if (added >= it.Count) list.RemoveAt(i); else it.Count -= added;
            return added;
        }
    }
}
