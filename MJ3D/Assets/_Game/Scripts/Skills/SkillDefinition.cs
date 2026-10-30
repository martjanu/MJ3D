using Ashvale.Combat;
using UnityEngine;

namespace Ashvale.Skills
{
    public enum SkillKind
    {
        /// <summary>Flies toward the cursor; optional explosion radius.</summary>
        Projectile,
        /// <summary>Burst around the caster (damage + crowd control).</summary>
        Nova,
        /// <summary>Hits the enemy nearest the cursor, then jumps between nearby enemies.</summary>
        Chain,
        /// <summary>Short teleport toward the cursor.</summary>
        Blink,
        /// <summary>Heals the caster; damages enemies with the bonus tags around them.</summary>
        HolyLight,
        /// <summary>Marks a spot at the cursor; after <c>delay</c> seconds a meteor crashes down on it (area damage + stun).</summary>
        Meteor,
        /// <summary>Drains the enemy nearest the cursor: damage, and the hero heals a share of it.</summary>
        Drain,
        /// <summary>A lance that pierces every enemy in a straight line toward the cursor (damage + slow).</summary>
        Lance,
        /// <summary>Chapter VI: a small flame kept burning on the hand — switched on and off; while on it lights the dark,
        /// singes whoever is close and costs <c>manaPerSecond</c>.</summary>
        Ember,
        /// <summary>Chapter VI: drives poison out of the body (<c>poisonCure</c>) at a cost in hunger (<c>hungerCost</c>).</summary>
        Purge,
        /// <summary>Chapter VI: the enemy nearest the cursor can't move for <c>rootSeconds</c>.</summary>
        Stillness,
        /// <summary>Chapter VI: for <c>duration</c> seconds, food and things nearby show clean (green) or poisoned (red).</summary>
        RatSense,
        /// <summary>Chapter VI (Nyx teaches it): in the dark, vanish and come out behind the enemy nearest the cursor
        /// with a strike.</summary>
        Shadowstep,
        // Chapter VII (append only): the rogues' hamlet's spellbooks (WildSpells)
        /// <summary>A glowing rain on the caster: heals <c>healAmount</c> over <c>duration</c> seconds.</summary>
        MendingRain,
        /// <summary>A shield of thorns for <c>duration</c> seconds: soaks blows up to <c>healAmount</c>, pricks melee attackers for <c>baseDamage</c>.</summary>
        WardOfThorns,
        /// <summary>Hail on the spot under the cursor for <c>duration</c> seconds: damage and slow in <c>radius</c>.</summary>
        Hailstorm,
        /// <summary>Chapter VIII (Emberfall's mages): a glow round the caster that keeps the cold off and dries wet clothes, like a campfire, for <c>duration</c> seconds.</summary>
        WarmthAura,
        /// <summary>Chapter IX (Vaelor's teleport): after <c>delay</c> seconds the caster stands at the cursor, within <c>range</c>, only on walkable ground he could reach.</summary>
        Fold
    }

    /// <summary>How an advanced spell looks different from its basic form (appended values only: saved in assets).</summary>
    public enum SpellStyle
    {
        Plain,
        /// <summary>Projectile: a second flame spirals around it.</summary>
        Twin,
        /// <summary>Projectile: a white-blue spectral fireball lobbed high, bursting into wildfire where it lands.</summary>
        Lob,
        /// <summary>Chain: every target is also struck by lightning from the sky.</summary>
        SkyStrike,
        /// <summary>Nova: a ring of ice shards bursts outward to the edge.</summary>
        ShardRing,
        /// <summary>Holy light: a pillar of sunlight and rays racing out across the ground.</summary>
        SunPillar,
        /// <summary>Drain: a dark, smoky shadow thread.</summary>
        Shadow,
        /// <summary>Chain: brighter, white-hot arcs.</summary>
        WhiteArc,
        /// <summary>Water (Saltreach): a bolt of sea water that bursts in a splash and shoves enemies back.</summary>
        Tide,
        /// <summary>Water nova: a whirlpool around the caster that drags enemies in and slows them.</summary>
        Whirlpool,
        /// <summary>Water meteor: the ground bubbles at the cursor, then a geyser erupts and throws enemies up (stun).</summary>
        Geyser,
        /// <summary>Water lance: a wave rolls out in a line, hitting and slowing everything on it.</summary>
        Riptide
    }

    /// <summary>
    /// One skill (= one skill book). Fireball Lv1 and Fireball Lv2 are separate assets.
    /// Damage and healing scale with the hero's spell power.
    /// </summary>
    [CreateAssetMenu(fileName = "Skill", menuName = "Ashvale/Skill")]
    public class SkillDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id used in saves (never change once shipped).")]
        public string id = "skill_id";
        public string displayName = "Skill";
        [TextArea(2, 4)] public string description;
        [Tooltip("Short label for the skill bar until icons exist.")]
        public string shortLabel = "SK";
        public Color color = Color.white;

        /// <summary>Spell icon: Resources/SkillIcons/&lt;id&gt; (game-icons.net glyphs, styled per element). Null if missing.</summary>
        public Sprite Icon
        {
            get
            {
                if (!iconLooked) { iconLooked = true; icon = Resources.Load<Sprite>("SkillIcons/" + id); }
                return icon;
            }
        }
        [System.NonSerialized] Sprite icon;
        [System.NonSerialized] bool iconLooked;

        [Header("Type")]
        public SkillKind kind = SkillKind.Projectile;
        public DamageType element = DamageType.Fire;

        [Header("Cost")]
        [Min(0)] public float manaCost = 10f;
        [Tooltip("Seconds before the skill can be used again.")]
        [Min(0)] public float cooldown = 1f;
        [Tooltip("Cast time before release; interrupted by stun.")]
        [Range(0f, 3f)] public float castTime = 0.2f;

        [Header("Effect")]
        [Min(0)] public float baseDamage = 20f;
        [Tooltip("Max distance from the caster (projectile travel, blink, chain first target).")]
        [Min(0)] public float range = 12f;
        [Tooltip("Nova / explosion / holy light radius. 0 = single target.")]
        [Min(0)] public float radius = 0f;
        [Range(0f, 1f)] public float critChance = 0.05f;
        [Range(0f, 10f)] public float knockback = 0f;

        [Header("Projectile")]
        [Min(1)] public float projectileSpeed = 16f;
        [Range(0.05f, 1.5f)] public float projectileRadius = 0.3f;
        [Range(0.1f, 2f)] public float projectileScale = 0.45f;

        [Header("Chain")]
        [Range(0, 10)] public int chainJumps = 0;
        [Min(0)] public float chainRange = 6f;
        [Tooltip("Damage multiplier per jump.")]
        [Range(0.1f, 1f)] public float chainFalloff = 0.75f;

        [Header("Crowd control")]
        [Min(0)] public float stunSeconds = 0f;
        [Min(0)] public float rootSeconds = 0f;
        [Range(0.1f, 1f)] public float slowFactor = 1f;
        [Min(0)] public float slowSeconds = 0f;

        [Header("Holy Light")]
        [Min(0)] public float healAmount = 0f;
        [Tooltip("Only enemies with these tags take damage from Holy Light.")]
        public CreatureTag damagesTags = CreatureTag.Undead | CreatureTag.Ghost;

        [Header("Meteor / Drain")]
        [Tooltip("Meteor: seconds between marking the spot and the impact.")]
        [Min(0)] public float delay = 1f;
        [Tooltip("Drain: share of the damage dealt that heals the hero.")]
        [Range(0f, 2f)] public float drainShare = 0.5f;

        [Header("Look")]
        [Tooltip("Advanced spells look different from the basic ones: flight, colour, animation.")]
        public SpellStyle style = SpellStyle.Plain;

        [Header("Chapter VI spells")]
        [Tooltip("Ember: mana spent each second while it burns.")]
        [Min(0)] public float manaPerSecond;
        [Tooltip("Purge: poison driven out (0..1).")]
        [Range(0f, 1f)] public float poisonCure;
        [Tooltip("Purge: food it burns (0..1 of the stomach).")]
        [Range(0f, 1f)] public float hungerCost;
        [Tooltip("Rat Sense: how long the colours last (seconds).")]
        [Min(0)] public float duration;
    }
}
