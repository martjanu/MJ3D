using System.Collections.Generic;
using Ashvale.Stats;

namespace Ashvale.Items
{
    /// <summary>
    /// Names for special (non-common) gear, built from the rolled bonuses so the same item always gets the same
    /// name (nothing extra to save). Uncommon: prefix + base (Nimble Leather Boots). Rare: prefix + base + suffix
    /// (Nimble Leather Boots of the Bear). Epic: a proper name (Emberfang). Legendary: proper name + epithet.
    /// </summary>
    public static class ItemNames
    {
        static string Prefix(Stat s)
        {
            switch (s)
            {
                case Stat.Strength: return "Mighty";
                case Stat.Dexterity: return "Nimble";
                case Stat.Intelligence: return "Wise";
                case Stat.Vitality: return "Hale";
                case Stat.Endurance: return "Tireless";
                case Stat.Charisma: return "Gilded";
                case Stat.MaxHealth: return "Stalwart";
                case Stat.MaxMana: return "Arcane";
                case Stat.ManaRegen: return "Humming";
                case Stat.Armor: return "Sturdy";
                case Stat.AttackDamage: return "Keen";
                case Stat.CritChance: return "Deadly";
                case Stat.SpellPower: return "Runed";
                case Stat.MoveSpeed: return "Swift";
                default: return "Fine";
            }
        }

        static string Suffix(Stat s)
        {
            switch (s)
            {
                case Stat.Strength: return "of the Bear";
                case Stat.Dexterity: return "of the Fox";
                case Stat.Intelligence: return "of the Owl";
                case Stat.Vitality: return "of the Oak";
                case Stat.Endurance: return "of the Wolf";
                case Stat.Charisma: return "of the Swan";
                case Stat.MaxHealth: return "of Life";
                case Stat.MaxMana: return "of the Moon";
                case Stat.ManaRegen: return "of the Spring";
                case Stat.Armor: return "of the Wall";
                case Stat.AttackDamage: return "of Slaying";
                case Stat.CritChance: return "of Precision";
                case Stat.SpellPower: return "of Sorcery";
                case Stat.MoveSpeed: return "of the Wind";
                default: return "of Ashvale";
            }
        }

        static readonly string[] Heads = { "Ember", "Gloom", "Thorn", "Ash", "Moon", "Raven", "Wyrm", "Dusk", "Frost", "Grave", "Storm", "Hollow", "Silver", "Blood", "Star", "Mire" };
        static readonly string[] Tails = { "fang", "bane", "song", "ward", "shard", "heart", "whisper", "oath", "grasp", "veil", "brand", "call", "thorn", "crown", "tide", "mark" };
        static readonly string[] Epithets = { "the Unbroken", "of the Deep Queen", "the Last Light", "of Mossfang", "the Oathkeeper", "of the Old Kings", "the Nightwalker", "of Forgotten Ash" };

        /// <summary>Display name for an item of a rarity with these bonuses.</summary>
        public static string For(ItemDefinition def, Rarity rarity, IReadOnlyList<StatBonus> affixes)
        {
            string baseName = def.displayName;
            if (rarity == Rarity.Common || affixes == null || affixes.Count == 0) return baseName;
            if (rarity == Rarity.Uncommon) return Prefix(affixes[0].stat) + " " + baseName;
            if (rarity == Rarity.Rare)
            {
                string pre = affixes.Count > 1 ? Prefix(affixes[1].stat) + " " : "";
                return pre + baseName + " " + Suffix(affixes[0].stat);
            }
            int h = Seed(def, affixes);
            string proper = Heads[(h & 0x7fffffff) % Heads.Length] + Tails[((h >> 8) & 0x7fffffff) % Tails.Length];
            if (rarity != Rarity.Legendary) return proper;
            string ep = Epithets[((h >> 16) & 0x7fffffff) % Epithets.Length];
            return proper + (ep.StartsWith("of ") ? " " : ", ") + ep;
        }

        static int Seed(ItemDefinition def, IReadOnlyList<StatBonus> affixes)
        {
            unchecked
            {
                int h = (int)2166136261;
                foreach (char ch in def.name) h = (h ^ ch) * 16777619;
                foreach (var a in affixes)
                {
                    h = (h ^ (int)a.stat) * 16777619;
                    h = (h ^ (int)(a.flat * 100f)) * 16777619;
                    h = (h ^ (int)(a.percent * 1000f)) * 16777619;
                }
                return h;
            }
        }
    }
}
