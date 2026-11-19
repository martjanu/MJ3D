using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.Stats;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The skill books of the old mine (Chapter VIII; the user, 2026-11-16: "in the dungeon you should sometimes get skill
    /// books of several kinds, new ones"): six skills found nowhere else, two for a fighter, two for a mage, two for a
    /// rogue. A chest in the mine has a <see cref="ChestChance"/> chance of one, and every ten points of Luck add
    /// <see cref="PerTenLuck"/>; the crystal golem always gives one. The same book can turn up again: a spare sells in
    /// the village. A seventh, the healing <see cref="HealSkill"/>, is never found below: Gerd sells it, dear.
    /// Ids permanent (saves).
    /// </summary>
    public static class MineBooks
    {
        public const string Rockbreaker = "skill_c8m_rockbreaker", TunnelRush = "skill_c8m_tunnel_rush";       // the fighter's
        public const string CrystalLance = "skill_c8m_crystal_lance", CaveIn = "skill_c8m_cave_in";           // the mage's
        public const string Chokedust = "skill_c8m_chokedust", Bloodletter = "skill_c8m_bloodletter";          // the rogue's
        /// <summary>Sold in Emberfall, never found in the mine: a healing spell.</summary>
        public const string HealSkill = "skill_c8m_hearthglow";

        public static readonly string[] Skills = { Rockbreaker, TunnelRush, CrystalLance, CaveIn, Chokedust, Bloodletter };

        // one crate in six (the user, 2026-11-19; it was one in ten)
        public const float ChestChance = 1f / 6f, PerTenLuck = 0.02f;

        /// <summary>A mine chest's chance of a book for a hero with this much Luck: one in six, and 2 % more for every full ten points.</summary>
        public static float Chance(float luck) => Mathf.Clamp01(ChestChance + Mathf.Floor(Mathf.Max(0f, luck) / 10f) * PerTenLuck);

        /// <summary>The book for a roll (any whole number): one of the six, each as likely as another.</summary>
        public static string BookFor(int roll) => EmberfallCrafts.BookOf(Skills[(roll % Skills.Length + Skills.Length) % Skills.Length]);

        static float HeroLuck()
        {
            var hero = Hero.Current;
            return hero != null && hero.Stats != null ? hero.Stats.Get(Stat.Luck) : 0f;
        }

        /// <summary>A mine chest being filled: perhaps a book goes in with the rest (from the chest's own seed, so the
        /// same chest holds the same thing until it's looted).</summary>
        public static void MaybeAdd(Corpse chest, System.Random rng)
        {
            if (chest == null || rng == null || !Services.TryGet(out Items.GameDatabase db)) return;
            double roll = rng.NextDouble(); int which = rng.Next(Skills.Length);
            if (roll >= Chance(HeroLuck())) return;
            var book = db.FindItem(BookFor(which));
            if (book != null) chest.AddItem(new Items.ItemInstance(book, 1));
        }

        /// <summary>A mine chest being filled: now and then a scroll back to Emberfall lies in it (from the chest's own
        /// seed, like the books).</summary>
        public static void MaybeAddScroll(Corpse chest, System.Random rng)
        {
            if (chest == null || rng == null || !Services.TryGet(out Items.GameDatabase db)) return;
            if (rng.NextDouble() >= EmberfallCrafts.ScrollChestChance) return;
            var scroll = db.FindItem(EmberfallCrafts.HearthScroll);
            if (scroll != null) chest.AddItem(new Items.ItemInstance(scroll, 1));
        }

        /// <summary>The golem's book: one of the six, straight into the pack (the cave-in must not cost him it).</summary>
        public static void GiveGolemBook()
        {
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null || !Services.TryGet(out Items.GameDatabase db)) return;
            var book = db.FindItem(BookFor(Random.Range(0, Skills.Length)));
            if (book == null || inv.Add(new Items.ItemInstance(book, 1)) <= 0) return;
            UIMessageEvent.Show("Under the golem's broken shoulder lies a miner's book, its cover crusted with crystal: " + book.displayName + ".", new Color(0.8f, 0.7f, 0.95f));
        }
    }
}
