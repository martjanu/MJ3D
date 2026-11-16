using System.Collections.Generic;
using Ashvale.Stats;
using UnityEngine;

namespace Ashvale.Items
{
    /// <summary>Per-rarity look and scaling.</summary>
    public static class RarityInfo
    {
        static readonly Color[] colors =
        {
            new Color(0.85f, 0.85f, 0.85f),   // Common
            new Color(0.35f, 0.9f, 0.35f),    // Uncommon
            new Color(0.35f, 0.6f, 1f),       // Rare
            new Color(0.75f, 0.4f, 1f),       // Epic
            new Color(1f, 0.6f, 0.15f),       // Legendary
        };
        static readonly float[] statScale = { 1f, 1.1f, 1.2f, 1.35f, 1.5f };
        static readonly float[] valueScale = { 1f, 1.6f, 2.5f, 4f, 7f };
        static readonly int[] affixes = { 0, 1, 2, 3, 4 };

        public static Color Color(Rarity r) => colors[(int)r];
        /// <summary>Multiplier on base damage and armor.</summary>
        public static float StatScale(Rarity r) => statScale[(int)r];
        public static float ValueScale(Rarity r) => valueScale[(int)r];
        public static int AffixCount(Rarity r) => affixes[(int)r];
    }

    /// <summary>
    /// One item (or stack) the player owns. Holds only runtime state; everything static comes from
    /// <see cref="Definition"/>. Saved as definition id + rarity + affixes + durability + count.
    /// </summary>
    public class ItemInstance
    {
        public ItemDefinition Definition { get; }
        public Rarity Rarity { get; }
        /// <summary>Random bonuses rolled when the item dropped.</summary>
        public IReadOnlyList<StatBonus> Affixes => affixes;
        public int Count { get; set; }
        public float Durability { get; private set; }
        /// <summary>Blacksmith upgrades (+1, +2...). Each level adds <see cref="UpgradeStep"/> to damage and armor.</summary>
        public int Upgrade { get; private set; }
        /// <summary>Instance tag (dungeon keys: which door this opens). Saved.</summary>
        public string Tag { get; set; }
        /// <summary>A waterskin filled at a poisoned spring (Chapter VIII): its <see cref="Tag"/>, saved with it.</summary>
        public const string PoisonedTag = "poisoned";
        public bool PoisonedWater => Definition.refillable && Tag == PoisonedTag;

        /// <summary>Damage/armor gained per upgrade level (10%).</summary>
        public const float UpgradeStep = 0.1f;

        readonly List<StatBonus> affixes;

        /// <summary>A copy of this item with its own count (this stack is left as it is).</summary>
        public ItemInstance Copy(int count) => new ItemInstance(Definition, count, Rarity, new List<StatBonus>(affixes), Durability, Upgrade) { Tag = Tag };

        public ItemInstance(ItemDefinition def, int count = 1, Rarity rarity = Rarity.Common, List<StatBonus> rolledAffixes = null, float durability = -1f, int upgrade = 0)
        {
            Definition = def;
            Rarity = def.canRollRarity ? rarity : Rarity.Common;
            Count = Mathf.Clamp(count, 1, def.maxStack);
            affixes = rolledAffixes ?? new List<StatBonus>();
            Durability = durability < 0f ? MaxDurability : Mathf.Min(durability, MaxDurability);
            Upgrade = Mathf.Max(0, upgrade);
        }

        public string Name => PoisonedWater ? Definition.displayName + " (violet water)" : !string.IsNullOrEmpty(Tag) && Definition.category == ItemCategory.Quest ? Definition.displayName + " (" + KeyLabel(Tag) + ")" : (!Definition.canRollRarity ? Definition.displayName : ItemNames.For(Definition, Rarity, affixes)) + (Upgrade > 0 ? " +" + Upgrade : "");
        public Color NameColor => RarityInfo.Color(Rarity);

        static string KeyLabel(string tag)
        {
            var parts = tag.Split(':');
            if (parts.Length == 3 && parts[0] == "vault") return "the vault on floor " + parts[1];
            return parts.Length == 3 && parts[0] == "key" ? "floor " + parts[1] : tag;
        }

        public float Damage => Definition.damage * RarityInfo.StatScale(Rarity) * (1f + Upgrade * UpgradeStep);
        public float Armor => Definition.armor * RarityInfo.StatScale(Rarity) * (1f + Upgrade * UpgradeStep);
        public float MaxDurability => Definition.maxDurability;
        public float Durability01 => MaxDurability > 0f ? Durability / MaxDurability : 1f;
        public bool IsBroken => Definition.Breakable && Durability <= 0f;

        public float UnitWeight => Definition.weight;
        public float TotalWeight => Definition.weight * Count;
        public int UnitValue => Mathf.Max(0, Mathf.RoundToInt(Definition.value * RarityInfo.ValueScale(Rarity) * (1f + Upgrade * 0.5f) * (Definition.Breakable ? Mathf.Lerp(0.3f, 1f, Durability01) : 1f)));

        /// <summary>Fixed bonuses + rolled affixes (+ armor as a bonus), for applying when equipped.</summary>
        public IEnumerable<StatBonus> AllBonuses()
        {
            var b = Definition.bonuses;
            if (b != null) for (int i = 0; i < b.Length; i++) yield return b[i];
            for (int i = 0; i < affixes.Count; i++) yield return affixes[i];
            if (Armor > 0f) yield return new StatBonus(Stat.Armor, Armor);
        }

        /// <summary>Only plain, unrolled, undamaged copies of the same definition stack.</summary>
        public bool CanStackWith(ItemInstance other) =>
            other != null && other.Definition == Definition && Definition.IsStackable &&
            other.Rarity == Rarity && affixes.Count == 0 && other.affixes.Count == 0 && (other.Tag ?? "") == (Tag ?? "");   // (a loaded item's empty tag is "", a new one's null)

        /// <summary>Reduce durability; returns true if this made it break.</summary>
        public bool Wear(float amount)
        {
            if (!Definition.Breakable || amount <= 0f || Durability <= 0f) return false;
            Durability = Mathf.Max(0f, Durability - amount);
            return Durability <= 0f;
        }

        public void Repair() => Durability = MaxDurability;
        /// <summary>Add charges / fuel back (waterskin refill, lantern oil), capped at the maximum.</summary>
        public void Refill(float amount) { if (amount > 0f) Durability = Mathf.Min(MaxDurability, Durability + amount); }

        /// <summary>One blacksmith upgrade level (cost checks are the caller's).</summary>
        public void AddUpgrade() => Upgrade++;

        /// <summary>Split <paramref name="amount"/> off this stack into a new instance.</summary>
        public ItemInstance Split(int amount)
        {
            amount = Mathf.Clamp(amount, 1, Count);
            Count -= amount;
            return new ItemInstance(Definition, amount, Rarity, new List<StatBonus>(affixes), Durability, Upgrade);
        }
    }
}
