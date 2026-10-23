using System;
using Ashvale.Items;
using Ashvale.Stats;
using UnityEngine;

namespace Ashvale.Player
{
    [Serializable]
    public struct StartingItem
    {
        public ItemDefinition item;
        [Min(1)] public int count;
        [Tooltip("Put it on instead of into the bag.")]
        public bool equipped;
    }

    /// <summary>
    /// Everything that defines the hero before play: stat formulas, XP curve, basic attack, inventory
    /// size and the starting kit. Tunable here without touching code.
    /// </summary>
    [CreateAssetMenu(fileName = "HeroConfig", menuName = "Ashvale/Hero Config")]
    public class HeroConfig : ScriptableObject
    {
        [Header("Attributes & leveling")]
        [Tooltip("Every attribute starts at this value.")]
        [Min(1)] public int startingAttribute = 5;
        [Min(0)] public int pointsPerLevel = 3;
        public XpCurve xpCurve = new XpCurve();
        [Tooltip("XP multiplier for the first kill of an enemy type (\"anything new gives XP\").")]
        [Range(1f, 10f)] public float firstKillMultiplier = 3f;
        public StatFormulas formulas = new StatFormulas();

        [Header("Basic attack")]
        [Tooltip("Used when no weapon is equipped.")]
        [Min(0)] public float unarmedDamage = 3f;
        [Range(0.2f, 3f)] public float unarmedInterval = 1f;
        [Range(0.5f, 4f)] public float unarmedRange = 1.2f;
        [Tooltip("Swing time before the hit lands (can be interrupted).")]
        [Range(0f, 1f)] public float attackWindup = 0.25f;
        [Min(0)] public float attackStaminaCost = 6f;
        [Range(1f, 4f)] public float critMultiplier = 1.5f;
        [Range(0f, 5f)] public float attackKnockback = 1.5f;

        [Header("Inventory")]
        [Range(5, 100)] public int inventorySlots = 30;
        [Min(0)] public int startingGold = 60;
        public StartingItem[] startingItems;

        [Header("Wear")]
        [Tooltip("Durability a weapon loses per hit it lands.")]
        [Min(0)] public float weaponWearPerHit = 0.5f;
        [Tooltip("Durability one random armor piece loses per hit taken.")]
        [Min(0)] public float armorWearPerHit = 0.5f;
        [Tooltip("Mana the hero must spend for a worn mage piece to lose all its durability (mage gear wears by spellcasting, not by hits). 0 = never.")]
        [Min(0)] public float magicWearManaLife = 4000f;
        [Tooltip("Clothes (no armor, only sun / cold / sand protection) wear this much slower from hits than armor.")]
        [Range(0f, 1f)] public float clothWearFactor = 0.12f;
        [Tooltip("Spells a worn magic piece survives at an average magic bonus (stronger magic burns out sooner). 0 = never.")]
        [Min(0)] public float magicWearCasts = 450f;
        [Tooltip("In-game hours of wearing before clothes (hats, coats, wraps, soft boots) wear through on their own.")]
        [Min(0)] public float clothLifeHours = 240f;
        [Tooltip("In-game hours before armour, jewellery and magic gear wear through from time alone (on top of hits / spells).")]
        [Min(0)] public float armorLifeHours = 1200f, jewelLifeHours = 900f, magicLifeHours = 1500f;
        [Tooltip("Durability every worn piece of clothing loses per physical hit, times (1 + damage / 40).")]
        [Min(0)] public float clothHitWear = 0.8f;

        [Header("Weight")]
        [Tooltip("Slowest speed multiplier when far over the weight limit.")]
        [Range(0.1f, 1f)] public float minOverweightSpeed = 0.4f;
    }
}
