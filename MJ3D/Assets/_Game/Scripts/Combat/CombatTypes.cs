using System;
using UnityEngine;

namespace Ashvale.Combat
{
    public enum DamageType { Physical, Fire, Water, Ice, Lightning, Necrotic, Spirit, Holy }

    [Flags]
    public enum CreatureTag { None = 0, Undead = 1, Ghost = 2, Beast = 4, Boss = 8, Hero = 16 }

    /// <summary>Per-element damage multiplier. 0 = immune, 0.5 = resists, 1 = normal, 1.5 = weak.</summary>
    [Serializable]
    public struct Resistance
    {
        public DamageType type;
        [Tooltip("Damage multiplier: 0 = immune, 0.5 = resists, 1 = normal, 1.5 = weak")]
        [Range(0f, 3f)] public float multiplier;

        public Resistance(DamageType type, float multiplier) { this.type = type; this.multiplier = multiplier; }
    }

    /// <summary>Everything needed to resolve one hit.</summary>
    public struct DamageInfo
    {
        public float amount;
        public DamageType type;
        public GameObject source;
        public Vector3 hitPoint;
        public float critChance;
        public float critMultiplier;
        public float knockback;
        public float stunSeconds;
        public float rootSeconds;
        public float slowFactor;
        public float slowSeconds;
        /// <summary>Poison: this much damage per second for poisonSeconds (stacks refresh, strongest wins).</summary>
        public float poisonPerSecond;
        public float poisonSeconds;

        public static DamageInfo Simple(float amount, DamageType type, GameObject source) => new DamageInfo
        {
            amount = amount, type = type, source = source, critMultiplier = 1.5f,
            hitPoint = source != null ? source.transform.position : Vector3.zero
        };
    }

    public struct DamageResult
    {
        public float final;
        public bool crit;
        public bool immune;
        public bool killed;
    }

    // ---- EventBus events (structs = no allocation) ----

    public struct DamageEvent
    {
        public Vector3 position;
        public float amount;
        public bool crit;
        public bool immune;
        public DamageType type;
        public bool targetIsPlayer;
    }

    public struct HealEvent
    {
        public Vector3 position;
        public float amount;
    }

    public struct EnemyKilledEvent
    {
        public string enemyId;
        public string displayName;
        public Vector3 position;
        public int xp;
        /// <summary>Kills of this type after which it gives no more XP.</summary>
        public int masteryKills;
    }

    public struct PlayerDiedEvent { }
}
