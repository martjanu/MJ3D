using System;
using UnityEngine;

namespace Ashvale.Stats
{
    /// <summary>
    /// Every number a modifier can touch. The first six are the attributes the player spends points on;
    /// the rest are derived values (computed from attributes, then adjusted by gear, buffs and penalties).
    /// Append new entries at the end: saved modifiers store the enum as an int.
    /// </summary>
    public enum Stat
    {
        Strength, Dexterity, Intelligence, Vitality, Endurance, Charisma,
        MaxHealth, HealthRegen, MaxMana, ManaRegen, MaxStamina, StaminaRegen,
        Armor, AttackDamage, AttackSpeed, CritChance, SpellPower, MoveSpeed, CarryWeight
    }

    public static class StatInfo
    {
        public const int AttributeCount = 6;
        public static readonly int Count = Enum.GetValues(typeof(Stat)).Length;

        public static bool IsAttribute(Stat s) => (int)s < AttributeCount;

        /// <summary>Stats whose value is a fraction and reads best as a percentage.</summary>
        public static bool IsPercentStat(Stat s) => s == Stat.CritChance;

        public static string Label(Stat s)
        {
            switch (s)
            {
                case Stat.MaxHealth: return "Max HP";
                case Stat.HealthRegen: return "HP regen";
                case Stat.MaxMana: return "Max mana";
                case Stat.ManaRegen: return "Mana regen";
                case Stat.MaxStamina: return "Max stamina";
                case Stat.StaminaRegen: return "Stamina regen";
                case Stat.AttackDamage: return "Attack damage";
                case Stat.AttackSpeed: return "Attack speed";
                case Stat.CritChance: return "Crit chance";
                case Stat.SpellPower: return "Spell power";
                case Stat.MoveSpeed: return "Move speed";
                case Stat.CarryWeight: return "Carry weight";
                default: return s.ToString();
            }
        }

        /// <summary>"+3 Strength", "+10% Spell power", "+2% Crit chance".</summary>
        public static string Describe(Stat s, float flat, float percent)
        {
            var sb = new System.Text.StringBuilder();
            if (Mathf.Abs(flat) > 0.0001f)
            {
                string v = IsPercentStat(s) ? (flat * 100f).ToString("0.#") + "%" : flat.ToString(Mathf.Abs(flat) < 1f ? "0.0#" : "0.#");
                sb.Append(flat > 0 ? "+" : "").Append(v).Append(' ').Append(Label(s));
            }
            if (Mathf.Abs(percent) > 0.0001f)
            {
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(percent > 0 ? "+" : "").Append((percent * 100f).ToString("0.#")).Append("% ").Append(Label(s));
            }
            return sb.ToString();
        }
    }

    /// <summary>Serialized bonus on an item definition or rolled affix.</summary>
    [Serializable]
    public struct StatBonus
    {
        public Stat stat;
        [Tooltip("Added before percentages. Crit chance is a fraction (0.02 = 2%).")]
        public float flat;
        [Tooltip("0.1 = +10%.")]
        public float percent;

        public StatBonus(Stat stat, float flat, float percent = 0f) { this.stat = stat; this.flat = flat; this.percent = percent; }
        public override string ToString() => StatInfo.Describe(stat, flat, percent);
    }

    /// <summary>Minimum attribute needed to equip an item.</summary>
    [Serializable]
    public struct StatRequirement
    {
        public Stat stat;
        [Min(0)] public int minimum;
        public StatRequirement(Stat stat, int minimum) { this.stat = stat; this.minimum = minimum; }
    }

    /// <summary>A live modifier pushed by a source (item, buff, penalty). Remove by source.</summary>
    public readonly struct StatModifier
    {
        public readonly Stat stat;
        public readonly float flat;
        public readonly float percent;
        public readonly object source;

        public StatModifier(Stat stat, float flat, float percent, object source)
        { this.stat = stat; this.flat = flat; this.percent = percent; this.source = source; }

        public StatModifier(StatBonus b, object source) : this(b.stat, b.flat, b.percent, source) { }
    }
}
