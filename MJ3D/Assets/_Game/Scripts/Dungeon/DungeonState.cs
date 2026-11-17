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
        /// <summary>The old mine's veins dug out on this floor (by their place in the floor's list): they don't grow back (2026-11-17).</summary>
        public readonly HashSet<int> dugVeins = new HashSet<int>();
        /// <summary>The old mine's woodwork smashed for firewood on this floor (by its number there): it stays smashed (2026-11-18).</summary>
        public readonly HashSet<int> smashedWood = new HashSet<int>();
        /// <summary>Lights the hero set down on this floor (item id + world position).</summary>
        public readonly List<KeyValuePair<string, Vector3>> lanterns = new List<KeyValuePair<string, Vector3>>();
        /// <summary>Cell indices (y * width + x) seen while carrying the map.</summary>
        public readonly HashSet<int> explored = new HashSet<int>();
        public int visits;
        public int totalEnemies;
        public bool cleared;   // 100 % killed: empty until it repopulates (see DungeonState.Regrow)
        /// <summary>Game day the floor was cleared (-1 = unknown / old save).</summary>
        public int clearedDay = -1;
        /// <summary>Last game day the dead were topped up (-1 = never / old save).</summary>
        public int refillDay = -1;
        /// <summary>Game day of the latest kill on this floor (-1 = none / old save): the old mine's dead come back over the
        /// days after it (<see cref="DungeonState.RegrowOver"/>).</summary>
        public int lastKillDay = -1;
        /// <summary>Game day each node was gathered (missing = unknown / old save → regrows on the next visit).</summary>
        public readonly Dictionary<int, int> gatheredDay = new Dictionary<int, int>();
        /// <summary>What's left in chests you've opened but not emptied (chest id → its items as JSON), so a chest
        /// keeps exactly what you left in it from visit to visit.</summary>
        public readonly Dictionary<int, string> chestLeft = new Dictionary<int, string>();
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
        /// Called when entering a floor: records the visit and the enemy total. Creatures come back once a
        /// day in <see cref="Regrow"/>, not per visit, so running up and down the stairs refills nothing.
        /// </summary>
        public void OnEnter(int floor, int totalEnemies, float regrowth = 0f)
        {
            var d = Floor(floor);
            d.totalEnemies = totalEnemies;
            d.visits++;
            if (d.cleared && d.killed.Count < totalEnemies) d.cleared = false;
        }

        public void MarkKilled(int floor, int spawnId, int today = -1)
        {
            var d = Floor(floor);
            d.killed.Add(spawnId);
            if (today >= 0) d.lastKillDay = today;
            if (d.totalEnemies > 0 && d.killed.Count >= d.totalEnemies && !d.cleared) { d.cleared = true; d.clearedDay = today; }
        }

        public void MarkGathered(int floor, int nodeId, int today)
        {
            var d = Floor(floor);
            d.gatheredNodes.Add(nodeId);
            d.gatheredDay[nodeId] = today;
        }

        /// <summary>
        /// The old mine's way (Chapter VIII; the user, 2026-11-17: "going into the mine again the monsters aren't all
        /// back; they come back with time, all of them over 3 days"): nothing returns just because he came down again.
        /// The floor's dead come back evenly over <paramref name="fullDays"/> game days after the latest kill there, and
        /// each visit brings back what the days since the last count are owed (all of them once the days are up).
        /// Resources grow back as in <see cref="Regrow"/>.
        /// </summary>
        public void RegrowOver(int floor, int today, int fullDays)
        {
            Regrow(floor, today, false);   // (the nodes only)
            var d = Floor(floor);
            if (d.killed.Count == 0) { d.refillDay = today; return; }
            int start = d.lastKillDay >= 0 ? d.lastKillDay : d.refillDay >= 0 ? d.refillDay : today - 1;   // old saves: as if killed yesterday
            int from = Mathf.Max(start, d.refillDay);
            if (today <= from) return;
            int fullAt = start + Mathf.Max(1, fullDays), remaining = fullAt - from;
            var dead = new List<int>(d.killed);
            dead.Sort();
            new SeededRandom(MasterSeed, "floor:" + floor + "/refill:" + today).Shuffle(dead);
            int revive = today >= fullAt || remaining <= 0 ? dead.Count : Mathf.Min(dead.Count, Mathf.CeilToInt(dead.Count * (today - from) / (float)remaining));
            for (int k = 0; k < revive; k++) d.killed.Remove(dead[k]);
            d.refillDay = today;
            if (revive > 0) { d.cleared = false; d.clearedDay = -1; }
        }

        /// <summary>Herb patches, ore veins and crystals grow back after this many game days.</summary>
        public const int NodeRegrowDays = 2;
        /// <summary>Each new game day, this share of the missing creatures comes back (cleared 100 % → 50 % → 75 % → 87 %...).</summary>
        public const float DailyRefill = 0.5f;

        /// <summary>
        /// Called before <see cref="OnEnter"/> on a new visit: gathered resources older than
        /// <see cref="NodeRegrowDays"/> grow back, and for every game day since the last top-up half of the
        /// dead creatures return (rounded up, so a floor never stays empty). The boss floor never refills.
        /// </summary>
        public void Regrow(int floor, int today, bool canRepopulate)
        {
            var d = Floor(floor);
            if (d.gatheredNodes.Count > 0)
            {
                var back = new List<int>();
                foreach (var id in d.gatheredNodes)
                    if (!d.gatheredDay.TryGetValue(id, out int day) || day < 0 || today - day >= NodeRegrowDays) back.Add(id);
                foreach (var id in back) { d.gatheredNodes.Remove(id); d.gatheredDay.Remove(id); }
            }
            if (!canRepopulate) return;
            int from = d.refillDay >= 0 ? d.refillDay : d.clearedDay >= 0 ? d.clearedDay : today - 1;   // old saves: one top-up
            int days = Mathf.Clamp(today - from, 0, 10);
            d.refillDay = Mathf.Max(from, today);
            if (days <= 0 || d.killed.Count == 0) return;
            var dead = new List<int>(d.killed);
            dead.Sort();
            var rng = new SeededRandom(MasterSeed, "floor:" + floor + "/refill:" + today);
            rng.Shuffle(dead);
            int left = dead.Count, at = 0;
            for (int i = 0; i < days && left > 0; i++)
            {
                int revive = Mathf.Min(left, Mathf.Max(1, Mathf.CeilToInt(left * DailyRefill)));
                for (int k = 0; k < revive; k++) d.killed.Remove(dead[at++]);
                left -= revive;
            }
            d.cleared = false;
            d.clearedDay = -1;
        }

        /// <summary>Bring one dead creature back right now (quest guarantee).</summary>
        public void Revive(int floor, int spawnId)
        {
            var d = Floor(floor);
            if (d.killed.Remove(spawnId)) { d.cleared = false; d.clearedDay = -1; }
        }
    }
}
