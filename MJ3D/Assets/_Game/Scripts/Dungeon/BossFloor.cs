using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>
    /// Floor 5: the same handmade layout for everyone. An entry corridor from the stairs, an antechamber
    /// with the last campfire, a web-choked throat, and the round arena where the Giant Spider Queen
    /// waits in front of the sealed gate deeper. Built on the normal FloorLayout grid so the mesh builder,
    /// NavMesh and props work unchanged.
    /// </summary>
    public static class BossFloor
    {
        public const int Floor = 5;
        public const int Size = 44;

        public static readonly Vector2Int Stairs = new Vector2Int(22, 3);
        public static readonly Vector2Int Campfire = new Vector2Int(22, 12);
        public static readonly Vector2Int ArenaCenter = new Vector2Int(22, 30);
        public const float ArenaRadius = 9.5f;
        public static readonly Vector2Int QueenCell = new Vector2Int(22, 34);
        public static readonly Vector2Int GateCell = new Vector2Int(22, 40);
        /// <summary>Where the arena throat opens: crossing this line (y) wakes the queen and seals the way back.</summary>
        public const int ArenaThreshold = 21;

        /// <summary>Cells with web decoration (slow patches) in the arena.</summary>
        public static readonly Vector2Int[] WebCells =
        {
            new Vector2Int(16, 27), new Vector2Int(28, 27), new Vector2Int(15, 32), new Vector2Int(29, 32),
            new Vector2Int(19, 36), new Vector2Int(25, 36), new Vector2Int(22, 25)
        };

        /// <summary>Phase 2: the Queen's two egg sacs swell here.</summary>
        public static readonly Vector2Int[] EggSacCells = { new Vector2Int(16, 34), new Vector2Int(28, 34) };

        /// <summary>Where spiderlings crawl out (arena edge nooks).</summary>
        public static readonly Vector2Int[] SpawnNooks =
        {
            new Vector2Int(13, 30), new Vector2Int(31, 30), new Vector2Int(17, 37), new Vector2Int(27, 37)
        };

        public static FloorLayout Build(DungeonConfig cfg)
        {
            var L = new FloorLayout
            {
                floor = Floor, seed = 5, attempts = 1, width = Size, height = Size, cellSize = cfg.cellSize,
                open = new bool[Size * Size]
            };
            // Entry pocket around the stairs
            Disc(L, Stairs, 3.2f);
            // Corridor to the antechamber
            Rect(L, 20, 3, 24, 12);
            // Antechamber (campfire)
            Disc(L, Campfire, 5.2f);
            // Throat to the arena (narrow, webbed)
            Rect(L, 21, 15, 23, ArenaThreshold + 1);
            // Arena
            Disc(L, ArenaCenter, ArenaRadius);
            foreach (var n in SpawnNooks) Disc(L, n, 1.6f);
            // Gate alcove
            Rect(L, 20, 38, 24, 41);

            L.stairsUp = Stairs;
            L.stairsDown = GateCell;        // the gate deeper (closed in Chapter 1)
            L.safeZoneCell = Campfire;
            var entry = new Chamber { center = Stairs, radius = 3f };
            var ante = new Chamber { center = Campfire, radius = 5f };
            var arena = new Chamber { center = ArenaCenter, radius = ArenaRadius };
            L.chambers.Add(entry); L.chambers.Add(ante); L.chambers.Add(arena);
            entry.links.Add(1); ante.links.Add(0); ante.links.Add(2); arena.links.Add(1);
            L.arrivalChamber = 0; L.departureChamber = 2; L.safeZoneChamber = 1;
            L.distance = CaveGenerator.Bfs(L, Stairs);
            return L;
        }

        static void Disc(FloorLayout L, Vector2Int c, float r)
        {
            int ri = Mathf.CeilToInt(r);
            for (int y = c.y - ri; y <= c.y + ri; y++)
                for (int x = c.x - ri; x <= c.x + ri; x++)
                    if (L.InBounds(x, y) && (x - c.x) * (x - c.x) + (y - c.y) * (y - c.y) <= r * r) L.open[y * L.width + x] = true;
        }

        static void Rect(FloorLayout L, int x0, int y0, int x1, int y1)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (L.InBounds(x, y)) L.open[y * L.width + x] = true;
        }

        public static bool InArena(FloorLayout L, Vector3 world)
        {
            var c = L.CellToWorld(ArenaCenter);
            float dx = world.x - c.x, dz = world.z - c.z;
            return Mathf.Sqrt(dx * dx + dz * dz) <= (ArenaRadius + 1f) * L.cellSize;
        }
    }
}
