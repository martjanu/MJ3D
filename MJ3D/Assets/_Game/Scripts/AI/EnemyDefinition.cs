using Ashvale.Combat;
using UnityEngine;

namespace Ashvale.AI
{
    /// <summary>Special behaviours layered on top of the standard brain.</summary>
    public enum EnemyRole { None, Scavenger, Captain, Golem }

    /// <summary>Chapter IV: how a haunting of the ghost galleon behaves on top of (or instead of) the normal brain.</summary>
    public enum SpookKind
    {
        None,
        /// <summary>Drifts straight at you through walls and floors; wails now and then (a burst of fright).</summary>
        Shade,
        /// <summary>The scarecrow: stock-still while you're looking at it in the light; creeps when you aren't.</summary>
        RagMan,
        /// <summary>Waits under the bilge water and lunges out when you come close.</summary>
        Lurker,
        /// <summary>Born of a broken mind: comes through the walls, worth nothing, gone when you pull yourself together.</summary>
        Phantom,
        /// <summary>Lies under the deck planks and claws up through them when you come close.</summary>
        Riser,
        /// <summary>Bloated with rot: bursts when it dies into a cloud that eats at your mind.</summary>
        Plague,
        /// <summary>A shadow of your own fear: only there while your sanity is low, gone when it climbs.</summary>
        Shadow,
    }

    /// <summary>All tunable data for one enemy type. One asset per type (Giant Rat, Skeleton Warrior...).</summary>
    [CreateAssetMenu(fileName = "Enemy", menuName = "Ashvale/Enemy")]
    public class EnemyDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id used by quests and saves.")]
        public string id = "enemy_id";
        public string displayName = "Enemy";
        public CreatureTag tags;

        [Header("Defense")]
        [Min(1)] public float maxHealth = 40f;
        [Min(0)] public float armor = 0f;
        [Tooltip("Element multipliers: 0 immune, 0.5 resist, 1.5 weak.")]
        public Resistance[] resistances;

        [Header("Movement")]
        [Range(0.5f, 10f)] public float moveSpeed = 3.5f;
        [Tooltip("Distance at which the enemy notices the hero (needs line of sight).")]
        [Range(1f, 40f)] public float aggroRange = 9f;
        [Tooltip("How far from home it will chase before giving up.")]
        [Range(5f, 80f)] public float leashRange = 25f;
        [Tooltip("Once it has seen the hero it never gives up the chase (ghosts).")]
        public bool relentless;
        [Tooltip("Nearby idle allies within this radius join the fight.")]
        [Range(0f, 30f)] public float packAlertRadius = 8f;

        [Header("Attack")]
        public bool isRanged;
        public DamageType attackType = DamageType.Physical;
        [Min(0)] public float attackDamage = 6f;
        [Tooltip("Distance from body edge at which it can attack.")]
        [Range(0.3f, 25f)] public float attackRange = 1.2f;
        [Tooltip("Telegraph time before the hit lands. Interrupted by stun.")]
        [Range(0.05f, 3f)] public float windup = 0.6f;
        [Tooltip("Pause after attacking.")]
        [Range(0f, 3f)] public float recovery = 0.5f;
        [Tooltip("Minimum time between attacks.")]
        [Range(0.2f, 10f)] public float attackCooldown = 1.2f;
        [Range(0f, 5f)] public float knockback = 0.5f;
        [Tooltip("Poison on hit: damage per second and duration (0 = none).")]
        [Min(0)] public float poisonPerSecond;
        [Min(0)] public float poisonSeconds;

        [Header("Ranged")]
        [Range(2f, 40f)] public float projectileSpeed = 14f;
        public Color projectileColor = new Color(0.9f, 0.85f, 0.7f);

        [Header("Special role")]
        public EnemyRole role = EnemyRole.None;
        [Tooltip("Captain: allies within this radius get the bonuses below while the captain lives.")]
        [Range(0f, 20f)] public float auraRadius = 8f;
        [Range(0f, 1f)] public float auraDamageBonus = 0.25f;
        [Range(0f, 1f)] public float auraSpeedBonus = 0.15f;
        [Tooltip("Scavenger: speed multiplier while fleeing with loot.")]
        [Range(1f, 3f)] public float fleeSpeedMultiplier = 1.6f;
        [Tooltip("Scavenger: how long it runs before it settles down (seconds).")]
        [Range(1f, 20f)] public float fleeSeconds = 7f;

        [Header("Chapter IV: fear")]
        [Tooltip("Sanity drained per second while the hero is inside the aura (0 = no aura).")]
        [Min(0)] public float fearAura;
        [Range(0f, 20f)] public float fearRadius = 6f;
        public SpookKind spook = SpookKind.None;
        [Header("Rewards")]
        [Min(0)] public int xp = 5;
        [Tooltip("After this many kills the type is mastered and gives no more XP (loot still drops).")]
        [Min(1)] public int masteryKills = 30;
        public Ashvale.Items.LootTable lootTable;

        [Header("Look")]
        [Tooltip("Optional character visual (Resources/Visuals/...). When set, the graybox body is hidden.")]
        public GameObject visualPrefab;
        public Color visualTint = Color.white;
        [Tooltip("Built-in primitive creature used when no visual prefab is set.")]
        public CreatureKind creature = CreatureKind.None;
        [Tooltip("A model under Resources/Creatures to use instead of the kind's own (e.g. BoneHound for a Jackal-kind hound).")]
        public string creatureModel;
        [Header("Placeholder look")]
        public Color color = Color.gray;
        [Tooltip("Optional body material (e.g. transparent for ghosts). Used by spawners.")]
        public Material bodyMaterial;
        [Range(0.3f, 3f)] public float scale = 1f;
    }
}
