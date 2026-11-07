using Ashvale.UI;

namespace Ashvale.Pit
{
    /// <summary>What a Pit thing does when used (eaten, drunk, read, held as a weapon).</summary>
    public enum PitUse { None, Eat, Drink, Antidote, Heal, Read, Weapon, Rope }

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
        /// <summary>Corvin's rope and hook (2026-11-06, the user): hooked over the hole's edge, climbed down a floor, tugged
        /// down after. The id is permanent (saves).</summary>
        public const string Rope = "pit_rope";
        /// <summary>The rest of the prisoner's set (2026-11-06, the user: every slot he can wear, prisoner-themed, none of
        /// them coming off in the Pit). The hands stay free for the Pit's two hands.</summary>
        public const string HeadRag = "item_prisoner_head_rag", MouthRag = "item_prisoner_mouth_rag", Manacles = "item_prisoner_manacles",
            FootWraps = "item_prisoner_foot_wraps", NumberTag = "item_prisoner_tag", TwineRing = "item_prisoner_twine_ring", NailRing = "item_prisoner_nail_ring";
        /// <summary>Every piece he's put in when he's thrown in (one a slot; the two rings fill both ring slots).</summary>
        public static readonly string[] PrisonerSet = { HeadRag, MouthRag, Rags, Manacles, FootWraps, NumberTag, TwineRing, NailRing };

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
                case PitWorld.PureAntidote: return "Pure antidote";
                case PitWorld.BitterMoss: return "Bitter moss";
                case PitWorld.HealPotion: return "Healing potion";
                case "pit_scroll_ember": return "Scroll: Ember";
                case "pit_scroll_purge": return "Scroll: Purge";
                case "pit_scroll_stillness": return "Scroll: Stillness";
                case "pit_scroll_ratsense": return "Scroll: Rat Sense";
                case "pit_shiv": return "Shiv";
                case "pit_bone_club": return "Bone club";
                case "pit_chain": return "Length of chain";
                case "pit_glass_knife": return "Glass knife";
                case "pit_bone_spear": return "Bone spear";
                case "pit_chain_flail": return "Chain flail";
                case PitWorld.PotLid: return "Pot lid";
                case Corpse: return "Meat from the dead";
                case Rope: return "Rope and hook";
                default: return string.IsNullOrEmpty(id) ? "" : id;
            }
        }

        public static PitUse UseOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return PitUse.None;
            if (id == PitWorld.Water) return PitUse.Drink;
            if (id == Rope) return PitUse.Rope;
            if (PitWorld.IsCure(id)) return PitUse.Antidote;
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

        // ---------------- his hands and pockets (UI.HandPlace) ----------------

        public static DishData At(PitData d, HandPlace p)
        {
            switch (p)
            {
                case HandPlace.Main: return d.heroMain ?? (d.heroMain = new DishData());
                case HandPlace.Off: return d.heroOff ?? (d.heroOff = new DishData());
                case HandPlace.Pocket1: return d.heroPocket1 ?? (d.heroPocket1 = new DishData());
                default: return d.heroPocket2 ?? (d.heroPocket2 = new DishData());
            }
        }

        static void Put(PitData d, HandPlace p, DishData v)
        {
            v = v ?? new DishData();
            switch (p)
            {
                case HandPlace.Main: d.heroMain = v; break;
                case HandPlace.Off: d.heroOff = v; break;
                case HandPlace.Pocket1: d.heroPocket1 = v; break;
                default: d.heroPocket2 = v; break;
            }
        }

        public static bool IsPocket(HandPlace p) => p == HandPlace.Pocket1 || p == HandPlace.Pocket2;

        /// <summary>A weapon is held in the main hand only (it's the hero's weapon); anything else goes anywhere.</summary>
        public static bool Fits(string id, HandPlace p) => !IsWeapon(id) || p == HandPlace.Main;

        public static string PlaceName(HandPlace p) => p == HandPlace.Main ? "main hand" : p == HandPlace.Off ? "off hand" : "pocket";

        /// <summary>Take from the platform (or the floor), the user's order (2026-11-06): a weapon into the main hand; anything
        /// else into a free pocket, then the off hand, then the main hand. Returns where it went, or null when there's no
        /// room (or nothing is left).</summary>
        public static HandPlace? Take(PitData d, DishData from, bool whole = false) =>
            Take(d, from, IsWeapon(from != null ? from.id : null) ? new[] { HandPlace.Main } : new[] { HandPlace.Pocket1, HandPlace.Pocket2, HandPlace.Off, HandPlace.Main }, whole);

        /// <summary>A thing handed to him (Corvin's rope, 2026-11-07): into a free hand first, then a pocket.</summary>
        public static readonly HandPlace[] HandsFirst = { HandPlace.Main, HandPlace.Off, HandPlace.Pocket1, HandPlace.Pocket2 };

        /// <summary>How many of one thing a hand or pocket holds (2026-11-07, the user): four, a weapon one, a jug one jug.</summary>
        public const float MaxStack = 4f;
        public static bool Stacks(string id) => !string.IsNullOrEmpty(id) && !IsWeapon(id) && id != PitWorld.Water;

        /// <summary>Take onto a place already holding the same thing (same spoilt or clean, room left), else into the first free
        /// place of <paramref name="order"/> that fits it. <paramref name="whole"/>: all of it (a deal undone), not one.</summary>
        public static HandPlace? Take(PitData d, DishData from, HandPlace[] order, bool whole = false)
        {
            if (from == null || from.portions <= 0.001f) return null;
            float want = UnityEngine.Mathf.Min(whole ? from.portions : TakeAmount(from), from.portions);
            HandPlace? to = null;
            if (Stacks(from.id))
                foreach (var p in order)
                {
                    var h = At(d, p);
                    if (!IsEmpty(h) && h.id == from.id && (h.poison > 0.001f) == (from.poison > 0.001f) && h.portions < MaxStack - 0.001f)
                    {
                        float add = UnityEngine.Mathf.Min(want, MaxStack - h.portions);
                        h.portions += add; h.poison = UnityEngine.Mathf.Max(h.poison, from.poison);
                        from.portions -= add;
                        return p;
                    }
                }
            foreach (var p in order)
                if (Fits(from.id, p) && IsEmpty(At(d, p))) { to = p; break; }
            if (to == null) return null;
            float amount = Stacks(from.id) ? UnityEngine.Mathf.Min(want, MaxStack) : want;
            Put(d, to.Value, new DishData { id = from.id, portions = amount, poison = from.poison, sector = -1 });
            from.portions -= amount;
            return to;
        }

        /// <summary>Put a place's thing down (onto the floor or back on the platform): the place empties; the thing is returned.</summary>
        public static DishData Drop(PitData d, HandPlace p)
        {
            var h = At(d, p);
            if (IsEmpty(h)) return null;
            var copy = new DishData { id = h.id, portions = h.portions, poison = h.poison, sector = -1 };
            Put(d, p, null);
            return copy;
        }

        /// <summary>One of a place's things goes (a rope hooked, from a stack of them): the place empties when it was the last.</summary>
        public static void UseUpOne(PitData d, HandPlace p)
        {
            var h = At(d, p);
            if (IsEmpty(h)) return;
            h.portions -= 1f;
            if (h.portions <= 0.001f) Put(d, p, null);
        }

        public static DishData Drop(PitData d, bool main) => Drop(d, main ? HandPlace.Main : HandPlace.Off);

        /// <summary>Move a thing from one place to another, swapping with what's there. False when either thing wouldn't fit
        /// where it would end up (a weapon out of the main hand).</summary>
        public static bool Move(PitData d, HandPlace from, HandPlace to)
        {
            if (from == to) return false;
            var a = At(d, from); var b = At(d, to);
            if (IsEmpty(a)) return false;
            if (!Fits(a.id, to) || (!IsEmpty(b) && !Fits(b.id, from))) return false;
            Put(d, to, a); Put(d, from, IsEmpty(b) ? null : b);
            return true;
        }

        /// <summary>One use of a place's thing (a portion, a drink, the potion, the scroll): what it was and its poison.
        /// Weapons aren't used up. Returns None when there's nothing to use.</summary>
        public static PitUse UseOne(PitData d, HandPlace p, out string id, out float poison)
        {
            var h = At(d, p);
            id = null; poison = 0f;
            if (IsEmpty(h)) return PitUse.None;
            var use = UseOf(h.id);
            if (use == PitUse.Weapon || use == PitUse.None) return use;
            id = h.id; poison = h.poison;
            h.portions -= 1f;
            if (h.portions <= 0.001f) Put(d, p, null);
            return use;
        }

        public static PitUse UseOne(PitData d, bool main, out string id, out float poison) => UseOne(d, main ? HandPlace.Main : HandPlace.Off, out id, out poison);
    }
}
