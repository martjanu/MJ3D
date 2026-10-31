using System.Collections.Generic;
using Ashvale.Items;
using Ashvale.Save;
using Ashvale.Stats;

namespace Ashvale.Assault
{
    /// <summary>Who the player is in a Chapter XI mission (the hero, or one of the Three).</summary>
    public enum PartyMember { Hero, Nyx, Ezra, Vaelor }

    /// <summary>
    /// The Three's fixed kits (Chapter XI, design §4: "their own fixed kits"): one weapon, four skills on Q W E R, three
    /// healing potions, no bag, no gear to change, and attributes of their own at the hero's level, so a mission plays
    /// the same whatever the hero carries. The kit is written as a <see cref="SaveData"/> and put on the hero's body
    /// with the same code that loads a save (<see cref="GameStateMapper.ApplyHero"/>), so nothing of it is new or
    /// untested; taking it off is loading the hero's own state back.
    /// </summary>
    public static class PartyKit
    {
        public const int Potions = 3;
        public const string Potion = "item_minor_health_potion";

        /// <summary>The npc id whose model the body wears.</summary>
        public static string NpcId(PartyMember m) => m == PartyMember.Nyx ? Canopy.CanopyStory.Nyx
                                                   : m == PartyMember.Ezra ? Canopy.CanopyStory.Ezra
                                                   : m == PartyMember.Vaelor ? Canopy.CanopyStory.Vaelor : null;

        /// <summary>The member's model in Resources/Visuals (the same ones the Chapter X cutscenes use).</summary>
        public static string Visual(PartyMember m) => m == PartyMember.Nyx ? "V5_nyx" : m == PartyMember.Ezra ? "C4_Ezra"
                                                    : m == PartyMember.Vaelor ? "V5_c1_aldric" : null;

        public static string DisplayName(PartyMember m) => m == PartyMember.Hero ? "You" : m.ToString();

        /// <summary>The weapon each carries (stand-ins from the existing tiers until Chapter XI's own are made).</summary>
        public static string Weapon(PartyMember m) => m == PartyMember.Nyx ? "item_rondel_dagger"
                                                    : m == PartyMember.Ezra ? "item_champions_greatsword"
                                                    : m == PartyMember.Vaelor ? "item_c9_rootheart_staff" : null;

        /// <summary>The Three's own skills (Chapter XI's kit assets).</summary>
        public const string Charge = "skill_c11_charge", WarCry = "skill_c11_war_cry", GroundSlam = "skill_c11_ground_slam",
                            PoisonCut = "skill_c11_poison_cut", Smoke = "skill_c11_smoke", PortalShield = "skill_c11_portal_shield";

        /// <summary>The skills on Q W E R ("" an empty slot): Ezra charge, war cry, ground slam; Nyx shadowstep, poison
        /// cut, smoke; Vaelor fire bolt, geyser, fold, his portal shield.</summary>
        public static string[] Skills(PartyMember m)
        {
            switch (m)
            {
                case PartyMember.Nyx: return new[] { "skill_pit_shadowstep", PoisonCut, Smoke, "" };
                case PartyMember.Ezra: return new[] { Charge, WarCry, GroundSlam, "" };
                case PartyMember.Vaelor: return new[] { "skill_fireball_2", "skill_geyser", "skill_c9_fold", PortalShield };
                default: return new[] { "", "", "", "" };
            }
        }

        /// <summary>The attribute spread (Strength, Dexterity, Intelligence, Vitality, Endurance, Luck) as shares of the
        /// points a hero of that level has: Ezra strength and vitality, Nyx dexterity, Vaelor intelligence.</summary>
        public static float[] Shares(PartyMember m)
        {
            switch (m)
            {
                case PartyMember.Nyx: return new[] { 0.15f, 0.45f, 0.05f, 0.15f, 0.15f, 0.05f };
                case PartyMember.Ezra: return new[] { 0.45f, 0.05f, 0.0f, 0.30f, 0.20f, 0.0f };
                case PartyMember.Vaelor: return new[] { 0.0f, 0.10f, 0.50f, 0.20f, 0.15f, 0.05f };
                default: return new[] { 1f / 6, 1f / 6, 1f / 6, 1f / 6, 1f / 6, 1f / 6 };
            }
        }

        /// <summary>The base attributes for <paramref name="m"/> at <paramref name="level"/>: every attribute starts at
        /// <paramref name="start"/>, and the level's points are shared out by <see cref="Shares"/>.</summary>
        public static float[] Attributes(PartyMember m, int level, int pointsPerLevel, float start)
        {
            var shares = Shares(m);
            float points = System.Math.Max(0, level - 1) * pointsPerLevel;
            var a = new float[StatInfo.AttributeCount];
            for (int i = 0; i < a.Length; i++) a[i] = start + (float)System.Math.Round(points * shares[i]);
            return a;
        }

        /// <summary>
        /// The kit as a save state on top of the hero's own (<paramref name="own"/>): level and XP kept (they come back
        /// anyway), attributes replaced, no unspent points, the weapon worn, the potions on quick slot 1, the skills
        /// slotted, survival as it was, no gold. Health, mana and stamina full (huge values: clamped to the new maxima).
        /// </summary>
        public static SaveData Build(PartyMember m, SaveData own, int pointsPerLevel, float start)
        {
            var d = new SaveData();
            int level = own != null ? own.hero.level : 1;
            d.hero.level = level;
            d.hero.xp = own != null ? own.hero.xp : 0;
            d.hero.unspentPoints = 0;
            d.hero.attributes = Attributes(m, level, pointsPerLevel, start);
            d.hero.health = d.hero.mana = d.hero.stamina = 1e6f;
            if (own != null) { d.hero.killIds = new List<string>(own.hero.killIds); d.hero.killCounts = new List<int>(own.hero.killCounts); }
            foreach (var s in Skills(m)) d.hero.skillSlots.Add(s ?? "");
            foreach (var s in Skills(m)) if (!string.IsNullOrEmpty(s)) d.hero.learnedSkills.Add(s);

            var w = Weapon(m);
            if (w != null) d.inventory.worn.Add(new SlotItemData { slot = (int)WornSlot.Weapon, item = new ItemData { id = w } });
            d.inventory.quick = new[] { Potion, "" };   // (the quick slot holds the stack itself: the bag stays empty)
            d.inventory.quickCounts = new[] { Potions, 0 };
            if (own != null) d.survival = own.survival;
            return d;
        }
    }
}
