using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>What changed on one floor since it was generated. Geometry is never saved: seed + diff.</summary>
    public class FloorDiff
    {
        /// <summary>Spawn ids currently dead (revived ones are removed again by regrowth).</summary>
        public readonly HashSet<int> killed = new HashSet<int>();
        public readonly HashSet<int> lootedChests = new HashSet<int>();
        public readonly HashSet<int> openedDoors = new HashSet<int>();
        public readonly HashSet<int> takenKeys = new HashSet<int>();
        public readonly HashSet<int> gatheredNodes = new HashSet<int>();
        public readonly HashSet<int> revealedSecrets = new HashSet<int>();
        /// <summary>Lights the hero set down on this floor (item id + world position).</summary>
        public readonly List<KeyValuePair<string, Vector3>> lanterns = new List<KeyValuePair<string, Vector3>>();
        /// <summary>Cell indices (y * width + x) seen while carrying the map.</summary>
        public readonly HashSet<int> explored = new HashSet<int>();
        public int visits;
        public int totalEnemies;
        public bool cleared;   // once 100%, the floor stays empty for good
    }

    /// <summary>
    /// Runtime state of Mossfang Hollow for the current game: the master seed, which floors got safe
    /// zones, and a <see cref="FloorDiff"/> per floor. Plain C# so the save system (step 5) can store it
    /// and the death reset can snapshot it.
    /// </summary>
    public class DungeonState
    {
        public int MasterSeed { get; }
        public HashSet<int> SafeZoneFloors { get; }
        readonly Dictionary<int, FloorDiff> floors = new Dictionary<int, FloorDiff>();

        public DungeonState(int masterSeed, int safeZones)
        {
            MasterSeed = masterSeed;
            SafeZoneFloors = CaveGenerator.SafeZoneFloors(masterSeed, safeZones);
        }

        /// <summary>Restore from a save: same seed, the saved safe-zone floors.</summary>
        public DungeonState(int masterSeed, IEnumerable<int> safeZoneFloors)
        {
            MasterSeed = masterSeed;
            SafeZoneFloors = new HashSet<int>(safeZoneFloors);
        }

        /// <summary>Every floor that has a diff (for saving).</summary>
        public IReadOnlyDictionary<int, FloorDiff> Floors => floors;

        /// <summary>Same dungeon, no progress (death reset of a first dungeon run).</summary>
        public DungeonState Fresh() => new DungeonState(MasterSeed, SafeZoneFloors);

        public FloorDiff Floor(int floor)
        {
            if (!floors.TryGetValue(floor, out var d)) floors[floor] = d = new FloorDiff();
            return d;
        }

        public float ClearedPercent(int floor)
        {
            var d = Floor(floor);
            if (d.cleared) return 100f;
            return d.totalEnemies <= 0 ? 0f : 100f * d.killed.Count / d.totalEnemies;
        }

        /// <summary>
        /// Called when entering a floor. A fully cleared floor stays empty; otherwise some of the dead return
        /// (survivors x regrowth, at least one), so a half-cleared floor slowly fills up again.
        /// Deterministic per (seed, floor, visit).
        /// </summary>
        public void OnEnter(int floor, int totalEnemies, float regrowth)
        {
            var d = Floor(floor);
            d.totalEnemies = totalEnemies;
            d.visits++;
            if (d.visits == 1 || d.cleared || d.killed.Count == 0) return;
            int alive = totalEnemies - d.killed.Count;
            int back = Mathf.Min(d.killed.Count, Mathf.Max(1, Mathf.CeilToInt(alive * regrowth)));
            var dead = new List<int>(d.killed);
            dead.Sort();
            var rng = new SeededRandom(MasterSeed, "floor:" + floor + "/regrow:" + d.visits);
            rng.Shuffle(dead);
            for (int i = 0; i < back; i++) d.killed.Remove(dead[i]);
        }

        public void MarkKilled(int floor, int spawnId)
        {
            var d = Floor(floor);
            d.killed.Add(spawnId);
            if (d.totalEnemies > 0 && d.killed.Count >= d.totalEnemies) d.cleared = true;
        }
    }
}
