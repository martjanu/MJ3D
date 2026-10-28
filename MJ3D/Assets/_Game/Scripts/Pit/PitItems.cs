namespace Ashvale.Pit
{
    /// <summary>What a Pit thing does when used (eaten, drunk, read, held as a weapon).</summary>
    public enum PitUse { None, Eat, Drink, Antidote, Heal, Read, Weapon }

    /// <summary>
    /// The things of the Pit and the hero's two hands (no inventory there), as plain rules:
    /// <list type="bullet">
    /// <item>From the platform you take one portion of a dish, a whole water jug (its drinks), one potion or scroll; a
    /// weapon always goes to the main hand, anything else to the off-hand first, then the main hand.</item>
    /// <item>A hand holds one thing; using it takes a portion (or a drink) and empties the hand when nothing is left.</item>
    /// </list>
    /// Ids are permanent (saves).
    /// </summary>
    public static class PitItems
    {
        /// <summary>One drink from a jug (share of the water need).</summary>
        public const float DrinkWater = 0.35f;
        public const string Corpse = "pit_corpse_meat";
        /// <summary>A blind fish caught in a pool at the Bottom (raw: a little off). The id is permanent (saves).</summary>
        public const string BlindFish = "pit_blind_fish";
        /// <summary>The prisoner's rags: worn from the moment he's thrown in, and they don't come off.</summary>
        public const string Rags = "item_prisoner_rags";

        public static string Name(string id)
        {
            switch (id)
            {
                case "pit_stew": return "Grey stew";
                case "pit_porridge": return "Cold porridge";
                case "pit_bread": return "Black bread";
                case "pit_meat": return "Boiled meat";
                case "pit_fish": return "Salt fish";
                case BlindFish: return "Blind fish";
                case "pit_cheese": return "Hard cheese";
                case "pit_fruit": return "Wrinkled apples";
                case PitWorld.Water: return "Water jug";
                case PitWorld.Antidote: return "Antidote";
                case PitWorld.HealPotion: return "Healing potion";
                case "pit_scroll_ember": return "Scroll: Ember";
                case "pit_scroll_purge": return "Scroll: Purge";
                case "pit_scroll_stillness": return "Scroll: Stillness";
                case "pit_scroll_ratsense": return "Scroll: Rat Sense";
                case "pit_shiv": return "Shiv";
                case "pit_bone_club": return "Bone club";
                case "pit_chain": return "Length of chain";
                case Corpse: return "Meat from the dead";
                default: return string.IsNullOrEmpty(id) ? "" : id;
            }
        }

        public static PitUse UseOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return PitUse.None;
            if (id == PitWorld.Water) return PitUse.Drink;
            if (id == PitWorld.Antidote) return PitUse.Antidote;
            if (id == PitWorld.HealPotion) return PitUse.Heal;
            if (id.StartsWith("pit_scroll_")) return PitUse.Read;
            if (IsWeapon(id)) return PitUse.Weapon;
            if (id == Corpse || id == BlindFish || PitWorld.IsFood(id)) return PitUse.Eat;
            return PitUse.None;
        }

        public static bool IsWeapon(string id)
        {
            foreach (var w in PitWorld.Weapons) if (w == id) return true;
            return false;
        }

        public static bool IsEmpty(DishData hand) => hand == null || string.IsNullOrEmpty(hand.id) || hand.portions <= 0.001f;

        /// <summary>How much of a dish one take carries: a portion of food, the whole jug, one of anything else.</summary>
        public static float TakeAmount(DishData from) => from.id == PitWorld.Water ? from.portions : 1f;

        /// <summary>Take from the platform (or the floor) into a free hand. Returns which hand took it ("main"/"off"), or
        /// null when the hands are full (or nothing is left).</summary>
        public static string Take(PitData d, DishData from)
        {
            if (from == null || from.portions <= 0.001f) return null;
            bool weapon = IsWeapon(from.id);
            DishData hand;
            string which;
            if (weapon) { if (!IsEmpty(d.heroMain)) return null; hand = d.heroMain = new DishData(); which = "main"; }
            else if (IsEmpty(d.heroOff)) { hand = d.heroOff = new DishData(); which = "off"; }
            else if (IsEmpty(d.heroMain)) { hand = d.heroMain = new DishData(); which = "main"; }
            else return null;
            float amount = UnityEngine.Mathf.Min(TakeAmount(from), from.portions);
            hand.id = from.id; hand.portions = amount; hand.poison = from.poison; hand.sector = -1;
            from.portions -= amount;
            return which;
        }

        /// <summary>Put a hand's thing down (onto the floor or back on the platform): the hand empties; the thing is returned.</summary>
        public static DishData Drop(PitData d, bool main)
        {
            var h = main ? d.heroMain : d.heroOff;
            if (IsEmpty(h)) return null;
            var copy = new DishData { id = h.id, portions = h.portions, poison = h.poison, sector = -1 };
            if (main) d.heroMain = new DishData(); else d.heroOff = new DishData();
            return copy;
        }

        /// <summary>One use of a hand's thing (a portion, a drink, the potion, the scroll): what it was and its poison.
        /// Weapons aren't used up. Returns None when there's nothing to use.</summary>
        public static PitUse UseOne(PitData d, bool main, out string id, out float poison)
        {
            var h = main ? d.heroMain : d.heroOff;
            id = null; poison = 0f;
            if (IsEmpty(h)) return PitUse.None;
            var use = UseOf(h.id);
            if (use == PitUse.Weapon || use == PitUse.None) return use;
            id = h.id; poison = h.poison;
            h.portions -= 1f;
            if (h.portions <= 0.001f) { if (main) d.heroMain = new DishData(); else d.heroOff = new DishData(); }
            return use;
        }
    }
}
