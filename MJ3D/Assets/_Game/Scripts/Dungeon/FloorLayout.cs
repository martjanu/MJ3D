using System.Collections.Generic;
using Ashvale.AI;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>One organic cave room.</summary>
    public class Chamber
    {
        public Vector2Int center;
        public float radius;
        public readonly List<int> links = new List<int>();
        public bool IsDeadEnd => links.Count == 1;
    }

    public struct EnemySpawn
    {
        /// <summary>Stable per floor: the same seed always gives the same ids (kills are saved by id).</summary>
        public int id;
        public int pack;
        public EnemyDefinition enemy;
        public Vector2Int cell;
    }

    public struct ChestSpawn { public int id; public Vector2Int cell; }

    /// <summary>
    /// Pure data result of generating one floor: the walkable grid, chambers and their links, stairs and
    /// content placements. No Unity scene objects, so it can be generated and validated in EditMode tests.
    /// </summary>
    public class FloorLayout
    {
        public int floor;
        public int seed;
        public int attempts;
        public int width, height;
        public float cellSize;
        public bool[] open;
        public int[] distance;   // BFS steps from the arrival stairs (-1 = unreachable)
        public readonly List<Chamber> chambers = new List<Chamber>();
        public int arrivalChamber, departureChamber, safeZoneChamber = -1;
        public Vector2Int stairsUp, stairsDown, safeZoneCell;
        public readonly List<EnemySpawn> enemies = new List<EnemySpawn>();
        public readonly List<ChestSpawn> chests = new List<ChestSpawn>();
        public readonly List<DoorSpawn> doors = new List<DoorSpawn>();
        public readonly List<KeySpawn> keys = new List<KeySpawn>();
        public readonly List<TrapSpawn> traps = new List<TrapSpawn>();
        public readonly List<NodeSpawn> nodes = new List<NodeSpawn>();
        public readonly List<SecretSpawn> secrets = new List<SecretSpawn>();

        /// <summary>The stairs set into a wall (<see cref="StairNiche"/>): the wall cell that holds the stairway and the open
        /// cell in front of it where you stand. <see cref="NoCell"/> = none (the stairs stand at <see cref="stairsUp"/> /
        /// <see cref="stairsDown"/> as before).</summary>
        public Vector2Int upNiche = NoCell, upLanding = NoCell, downNiche = NoCell, downLanding = NoCell;
        public static readonly Vector2Int NoCell = new Vector2Int(-1, -1);
        public bool HasUpNiche => upNiche.x >= 0;
        public bool HasDownNiche => downNiche.x >= 0;
        public bool IsNiche(int x, int y) => (upNiche.x == x && upNiche.y == y) || (downNiche.x == x && downNiche.y == y);
        /// <summary>Where you stand to use the stairs up / down (in front of the niche, or the stairs cell itself).</summary>
        public Vector2Int UpStand => HasUpNiche ? upLanding : stairsUp;
        public Vector2Int DownStand => HasDownNiche ? downLanding : stairsDown;

        public bool HasSafeZone => safeZoneChamber >= 0;
        public int PackCount { get { int n = 0; foreach (var e in enemies) n = Mathf.Max(n, e.pack + 1); return n; } }

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < width && y < height;
        public bool IsOpen(int x, int y) => InBounds(x, y) && open[y * width + x];
        public bool IsOpen(Vector2Int c) => IsOpen(c.x, c.y);
        public int Distance(Vector2Int c) => InBounds(c.x, c.y) ? distance[c.y * width + c.x] : -1;

        /// <summary>World position of a cell centre (floor height 0). The grid's (0,0) corner is at the world origin.</summary>
        public Vector3 CellToWorld(Vector2Int c) => new Vector3((c.x + 0.5f) * cellSize, 0f, (c.y + 0.5f) * cellSize);

        public int OpenCount { get { int n = 0; for (int i = 0; i < open.Length; i++) if (open[i]) n++; return n; } }

        /// <summary>A compact fingerprint for determinism tests.</summary>
        public string Fingerprint()
        {
            unchecked
            {
                int h = 17;
                for (int i = 0; i < open.Length; i++) h = h * 31 + (open[i] ? 1 : 0);
                h = h * 31 + stairsUp.GetHashCode(); h = h * 31 + stairsDown.GetHashCode();
                foreach (var e in enemies) h = h * 31 + e.cell.GetHashCode() + e.id;
                foreach (var c in chests) h = h * 31 + c.cell.GetHashCode();
                h = h * 31 + safeZoneChamber;
                foreach (var d in doors) h = h * 31 + d.cell.GetHashCode();
                foreach (var k in keys) h = h * 31 + k.cell.GetHashCode();
                foreach (var t in traps) h = h * 31 + t.cell.GetHashCode();
                foreach (var nd in nodes) h = h * 31 + nd.cell.GetHashCode();
                return h.ToString("X8");
            }
        }
    }
}
