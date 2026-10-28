using System;
using Ashvale.AI;
using Ashvale.Items;
using UnityEngine;

namespace Ashvale.Dungeon
{
    [Serializable]
    public struct PackMember
    {
        public EnemyDefinition enemy;
        [Min(0)] public int min;
        [Min(0)] public int max;
    }

    /// <summary>A kind of enemy group ("rat swarm", "skeleton patrol") and the floors it appears on.</summary>
    [Serializable]
    public struct PackTemplate
    {
        public string name;
        public PackMember[] members;
        [Min(1)] public int minFloor;
        [Min(1)] public int maxFloor;
        [Min(0)] public float weight;
        [Tooltip("Extra members added per floor below minFloor (deeper = bigger groups).")]
        [Min(0)] public float extraPerFloor;
    }

    /// <summary>Content budget for one floor (packs, chests).</summary>
    [Serializable]
    public struct FloorSettings
    {
        [Min(0)] public int packsMin;
        [Min(0)] public int packsMax;
        [Min(0)] public int chestsMin;
        [Min(0)] public int chestsMax;
        public LootTable chestLoot;
        [Tooltip("Share of chests that are locked (need a key item, spent on opening) and roll from the locked table instead.")]
        [Range(0f, 1f)] public float lockedChance;
        public LootTable lockedChestLoot;
        public ItemDefinition chestKey;
        [Tooltip("Share of the unlocked chests that are traps: empty, and ghosts pour out when the lid comes up.")]
        [Range(0f, 1f)] public float trapChance;
        public EnemyDefinition trapEnemy;
        [Min(0)] public int trapCount;
    }

    /// <summary>All numbers for generating Mossfang Hollow floors 1-4. Tune here, not in code.</summary>
    [CreateAssetMenu(fileName = "DungeonConfig", menuName = "Ashvale/Dungeon Config")]
    public class DungeonConfig : ScriptableObject
    {
        [Header("Layout (cells)")]
        [Tooltip("Metres per grid cell.")]
        [Range(1f, 4f)] public float cellSize = 2f;
        [Range(30, 120)] public int width = 60;
        [Range(30, 120)] public int height = 60;
        [Range(3, 20)] public int chambersMin = 8;
        [Range(3, 20)] public int chambersMax = 11;
        [Tooltip("Minimum wall gap between chambers in cells (longer = more tunnels, more distinct rooms).")]
        [Range(1f, 15f)] public float chamberSpacing = 6f;
        [Range(2f, 10f)] public float chamberRadiusMin = 3f;
        [Range(2f, 12f)] public float chamberRadiusMax = 6f;
        [Tooltip("Chance to add a non-tree tunnel between near chambers (loops).")]
        [Range(0f, 1f)] public float loopChance = 0.25f;
        [Range(0, 8)] public int smoothingPasses = 4;
        [Tooltip("Share of wall cells near open space that start open before smoothing (rougher caves).")]
        [Range(0f, 0.8f)] public float roughness = 0.2f;

        [Tooltip("Chapter IV: lay the floors out as the decks of a ship (long and narrow, bulkheads and cabins) instead of a cave.")]
        public bool shipHold;

        [Header("Look")]
        [Range(1f, 5f)] public float wallHeight = 2.2f;
        public Material groundMaterial;
        public Material wallMaterial;

        [Header("Content")]
        [Tooltip("No enemies within this many metres of the arrival stairs or a safe zone.")]
        [Range(4f, 30f)] public float safeRadius = 12f;
        public PackTemplate[] packs;
        [Tooltip("Index 0 = floor 1.")]
        public FloorSettings[] floors;
        [Tooltip("Exactly this many safe zones across floors 1-4.")]
        [Range(0, 4)] public int safeZoneCount = 4;   // one campfire on every generated floor

        [Header("Features")]
        [Range(0, 8)] public int trapsMin = 2;
        [Range(0, 12)] public int trapsMax = 4;
        [Range(0, 12)] public int nodesMin = 3;
        [Range(0, 16)] public int nodesMax = 6;
        [Tooltip("Spike trap damage / gas poison per second.")]
        [Min(0)] public float spikeDamage = 18f;
        [Min(0)] public float gasPoisonPerSecond = 3f;
        [Min(0)] public float gasSeconds = 6f;
        [Tooltip("Seconds a trap stays harmless after it fires.")]
        [Range(1f, 30f)] public float trapRearm = 6f;
        [Tooltip("Night in the dungeon: enemy damage and regrowth multipliers.")]
        [Range(1f, 2f)] public float nightDamageMultiplier = 1.25f;
        [Range(1f, 3f)] public float nightRegrowthMultiplier = 2f;
        public Items.ItemDefinition keyItem;
        public Items.ItemDefinition oreItem, herbItem, crystalItem;
        [Tooltip("Mossfang Hollow's extras: some secret rooms open with a pressure plate further off, and vaults whose key lies one floor deeper (FloorFeatures.PlaceExtras).")]
        public bool hollowExtras;

        [Header("Light & map")]
        [Tooltip("Cells around the hero revealed on the map each tick (while owning a map).")]
        [Range(2, 12)] public int exploreRadius = 6;
        public Color ambientLight = new Color(0.07f, 0.075f, 0.09f);
        [Range(0f, 1f)] public float sunIntensity = 0.04f;

        [Header("Respawn")]
        [Tooltip("Each time you come back to a floor that isn't fully cleared, this share of the survivors' number returns.")]
        [Range(0f, 1f)] public float regrowth = 0.1f;

        public const int GeneratedFloors = 4;

        public FloorSettings Floor(int floor) =>
            floors != null && floors.Length > 0 ? floors[Mathf.Clamp(floor - 1, 0, floors.Length - 1)] : new FloorSettings { packsMin = 4, packsMax = 6, chestsMin = 1, chestsMax = 2 };
    }
}
