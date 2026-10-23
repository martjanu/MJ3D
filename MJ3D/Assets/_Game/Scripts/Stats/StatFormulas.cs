using System;
using UnityEngine;

namespace Ashvale.Stats
{
    /// <summary>
    /// How attributes turn into derived values (before gear/buff modifiers). Plain serializable class so it
    /// lives inside <c>HeroConfig</c> and is testable without a scene. All attributes start at 5, so the
    /// "per point" terms use (attribute - 5) where a value should equal its base at the start.
    /// </summary>
    [Serializable]
    public class StatFormulas
    {
        [Header("Health (Vitality)")]
        public float healthBase = 70f;
        public float healthPerVitality = 10f;
        public float healthPerLevel = 8f;
        public float healthRegenBase = 0.25f;
        public float healthRegenPerVitality = 0.05f;

        [Header("Mana (Intelligence)")]
        public float manaBase = 35f;
        public float manaPerIntelligence = 5f;
        public float manaPerLevel = 3f;
        public float manaRegenBase = 1f;
        public float manaRegenPerIntelligence = 0.1f;
        [Tooltip("Spell power = 1 + this x (Int - 5).")]
        public float spellPowerPerIntelligence = 0.05f;
        [Tooltip("Extra spell power per Intelligence above 5 while a Mage weapon (staff) is equipped.")]
        public float staffSpellPowerPerIntelligence = 0.03f;
        [Tooltip("Extra crit chance per Dexterity above 5 while a Rogue weapon is equipped (0.004 = 0.4%).")]
        public float bladeCritPerDexterity = 0.004f;

        [Header("Caps (however high the attributes and gear go)")]
        [Tooltip("Mana regenerated per second can never go above this.")]
        public float maxManaRegen = 4f;
        public float maxHealthRegen = 5f;
        public float maxStaminaRegen = 15f;

        [Header("Stamina (Endurance)")]
        public float staminaBase = 50f;
        public float staminaPerEndurance = 10f;
        public float staminaPerLevel = 2f;
        public float staminaRegenBase = 2f;
        public float staminaRegenPerEndurance = 0f;

        [Header("Physical (Strength / Dexterity)")]
        [Tooltip("Weapon damage x (1 + this x (Str - 5)).")]
        public float damagePerStrength = 0.04f;
        public float carryBase = 30f;
        public float carryPerStrength = 3f;
        [Tooltip("Attack speed = 1 + this x (Dex - 5).")]
        public float attackSpeedPerDexterity = 0.02f;
        public float critBase = 0.05f;
        public float critPerDexterity = 0.005f;

        /// <summary>Multiplier on weapon (physical) damage from Strength.</summary>
        public float PhysicalMultiplier(float strength) => Mathf.Max(0.2f, 1f + damagePerStrength * (strength - 5f));

        /// <summary>Base value of a derived stat for the given attributes and level (attributes return themselves).</summary>
        public float Base(Stat s, Func<Stat, float> attribute, int level)
        {
            int l = Mathf.Max(0, level - 1);
            switch (s)
            {
                case Stat.MaxHealth: return healthBase + healthPerVitality * attribute(Stat.Vitality) + healthPerLevel * l;
                case Stat.HealthRegen: return healthRegenBase + healthRegenPerVitality * attribute(Stat.Vitality);
                case Stat.MaxMana: return manaBase + manaPerIntelligence * attribute(Stat.Intelligence) + manaPerLevel * l;
                case Stat.ManaRegen: return manaRegenBase + manaRegenPerIntelligence * attribute(Stat.Intelligence);
                case Stat.MaxStamina: return staminaBase + staminaPerEndurance * attribute(Stat.Endurance) + staminaPerLevel * l;
                case Stat.StaminaRegen: return staminaRegenBase + staminaRegenPerEndurance * attribute(Stat.Endurance);
                case Stat.SpellPower: return 1f + spellPowerPerIntelligence * (attribute(Stat.Intelligence) - 5f);
                case Stat.AttackDamage: return 0f;   // flat bonus damage from gear; Strength scales via PhysicalMultiplier
                case Stat.AttackSpeed: return 1f + attackSpeedPerDexterity * (attribute(Stat.Dexterity) - 5f);
                case Stat.CritChance: return critBase + critPerDexterity * (attribute(Stat.Dexterity) - 5f);
                case Stat.CarryWeight: return carryBase + carryPerStrength * attribute(Stat.Strength);
                case Stat.MoveSpeed: return 1f;
                case Stat.Armor: return 0f;
                default: return attribute(s);
            }
        }
    }

    /// <summary>XP needed per level: round(baseXp x level^exponent). Level 1 -> 2 needs baseXp.</summary>
    [Serializable]
    public class XpCurve
    {
        [Min(1)] public float baseXp = 20f;
        [Range(1f, 3f)] public float exponent = 1.5f;

        public int ToNext(int level) => Mathf.Max(1, Mathf.RoundToInt(baseXp * Mathf.Pow(Mathf.Max(1, level), exponent)));
    }
}
