using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>
    /// The old mine's five levels (Chapter VIII), drawn by hand: every chamber and every drift is where it is on purpose,
    /// the same in every save. They are as big as the generated mazes were (120 x 120 cells, 240 m), branching, with long
    /// empty walks (the user, 2026-10-29), but each level is one place with its own story (ashvale-chapter8-design.md):
    /// <list type="number">
    /// <item>the old works: the shaft foot, the haulage road, timber yard, pony stables, the first faces;</item>
    /// <item>the prisoners' barracks: the parade drift, three barrack blocks, mess, punishment cells, the burial pit,
    /// and the escape tunnel the prisoners dug into it;</item>
    /// <item>the crystal shafts: the government's main works, the crystal cathedral, the blasting store;</item>
    /// <item>the poisoned lakes: the leak, the green and black lakes, the dead garden, the pipes and valves;</item>
    /// <item>the deep shaft: scaffolds over the drop, the miners' last camp, the charge store, and the crystal golem's
    /// great hall at the bottom (the hall is the level's way down, where the boss stands).</item>
    /// </list>
    /// Only the rock is drawn here: the monsters, chests, safe zone, veins, gas and rock falls are placed on it as on any
    /// level (seeded per save), and <see cref="Mountain.MineFeatures"/> dresses each level's story places.
    /// Worked rooms are square-cut; natural caverns get a fixed, gentle unevenness (the same every time).
    /// Drifts are straight, 3 cells wide, with right-angle turns: first along x, then along y, unless a bend is given.
    /// </summary>
    public static class MineFloors
    {
        public const int Levels = 5;

        /// <summary>A chamber: a square-cut room (w x h cells) or a natural cavern (w = h = the diameter).</summary>
        public struct Room
        {
            public string name; public int x, y, w, h; public bool cut;
            public Vector2Int Centre => new Vector2Int(x, y);
            public float Radius => Mathf.Min(w, h) * 0.5f;
        }

        /// <summary>A drift between two chambers, through the given bends.</summary>
        public struct Drift { public int a, b; public Vector2Int[] via; }

        public class Plan
        {
            public string name;
            public Room[] rooms;
            public Drift[] drifts;
            public int up, down;
        }

        static Room R(string name, int x, int y, int w, int h) => new Room { name = name, x = x, y = y, w = w, h = h, cut = true };
        static Room C(string name, int x, int y, float r) { int d = Mathf.RoundToInt(r * 2f); return new Room { name = name, x = x, y = y, w = d, h = d, cut = false }; }
        static Drift D(int a, int b, params int[] via)
        {
            var v = new Vector2Int[via.Length / 2];
            for (int i = 0; i < v.Length; i++) v[i] = new Vector2Int(via[i * 2], via[i * 2 + 1]);
            return new Drift { a = a, b = b, via = v };
        }

        public static readonly Plan[] Plans =
        {
            new Plan   // 1: the old works
            {
                name = "The Old Works", up = 0, down = 18,
                rooms = new[]
                {
                    R("Shaft Foot", 12, 104, 10, 8), R("Lamp Room", 28, 110, 6, 5), C("Haulage Junction", 12, 84, 4f),
                    R("Timber Yard", 32, 84, 10, 7), C("First Face", 12, 62, 3.5f), R("Pony Stables", 50, 100, 8, 6),
                    C("Main Drift Junction", 54, 84, 3f), C("North Iron Face", 72, 104, 4f), C("Collapsed Gallery", 92, 108, 3f),
                    R("Weighing Room", 74, 84, 7, 6), C("South Cross-cut", 54, 62, 3.5f), C("Flooded Sump", 34, 46, 5f),
                    C("Old Workings", 74, 58, 4.5f), R("Foreman's Office", 94, 84, 6, 5), C("Glowstone Grotto", 102, 62, 5f),
                    C("Ore Chute", 82, 36, 3.5f), C("Long Drift", 54, 30, 3f), C("Abandoned Face", 24, 20, 4f), R("The Winze", 104, 16, 8, 7),
                },
                drifts = new[]
                {
                    D(0, 1), D(0, 2), D(2, 3), D(2, 4), D(3, 6), D(6, 5), D(6, 7), D(7, 8), D(6, 9), D(9, 13), D(13, 14),
                    D(9, 12), D(6, 10), D(10, 11), D(10, 12), D(12, 15), D(10, 16), D(16, 17), D(15, 18), D(15, 16), D(14, 18, 102, 40),
                },
            },
            new Plan   // 2: the prisoners' barracks
            {
                name = "The Prisoners' Barracks", up = 0, down = 17,
                rooms = new[]
                {
                    R("Winze Landing", 16, 14, 8, 7), R("Guard Post", 16, 32, 6, 5), C("Parade Drift", 16, 52, 3f),
                    R("Barracks A", 38, 52, 14, 8), R("Barracks B", 38, 72, 14, 8), R("Mess Hall", 62, 60, 12, 9),
                    R("Kitchen", 62, 42, 6, 5), R("Punishment Cells", 16, 76, 10, 5), R("Infirmary", 62, 84, 8, 6),
                    C("Burial Pit", 40, 98, 5f), R("Warden's Quarters", 86, 44, 9, 7), R("Chain Store", 86, 26, 6, 6),
                    C("Muster Junction", 86, 66, 3.5f), R("Barracks C", 102, 66, 14, 8), C("Escape Tunnel", 66, 102, 3f),
                    C("Work Face", 88, 90, 4.5f), C("Silver Face", 106, 96, 4f), R("Lift Cage", 106, 110, 7, 6),
                },
                drifts = new[]
                {
                    D(0, 1), D(1, 2), D(2, 3), D(2, 7), D(3, 4), D(3, 5), D(5, 6), D(5, 8), D(4, 9, 38, 98), D(8, 14, 62, 102),
                    D(5, 12), D(12, 10), D(10, 11), D(12, 13), D(8, 15, 88, 84), D(15, 16), D(16, 17), D(13, 16), D(9, 14),
                },
            },
            new Plan   // 3: the crystal shafts
            {
                name = "The Crystal Shafts", up = 0, down = 17,
                rooms = new[]
                {
                    R("Lift Bottom", 106, 108, 8, 7), R("Sorting Hall", 84, 104, 12, 8), C("Main Incline", 84, 84, 3f),
                    C("The Crystal Cathedral", 58, 78, 9f), C("Shard Gallery", 58, 104, 4f), R("Guard Gallery", 106, 84, 8, 5),
                    C("The Vein", 106, 60, 4f), R("Blasting Store", 108, 40, 6, 5), R("Drill Hall", 82, 52, 10, 8),
                    C("Crystal Shaft A", 34, 96, 5f), R("Survey Room", 14, 106, 6, 5), C("Crystal Shaft B", 34, 58, 6f),
                    C("Collapsed Shaft", 12, 74, 4f), C("Washing Pits", 60, 40, 5f), C("Spoil Heap", 38, 28, 4f),
                    C("The Echoing Drift", 82, 24, 3f), C("Dead Crystal Grove", 104, 14, 5f), R("Incline Down", 16, 14, 8, 7),
                },
                drifts = new[]
                {
                    D(0, 1), D(0, 5), D(1, 2), D(3, 4), D(2, 3), D(5, 6), D(6, 7), D(6, 8), D(2, 8), D(3, 9), D(9, 10),
                    D(3, 11), D(11, 12), D(8, 13), D(11, 13), D(13, 14), D(13, 15), D(15, 16), D(14, 17),
                },
            },
            new Plan   // 4: the poisoned lakes
            {
                name = "The Poisoned Lakes", up = 0, down = 16,
                rooms = new[]
                {
                    R("Incline Foot", 16, 14, 8, 7), R("Pump House", 38, 16, 9, 7), C("Settling Pond", 62, 22, 6f),
                    C("The Dead Garden", 38, 40, 5f), C("Overflow Drift", 84, 18, 3f), C("The Green Lake", 88, 48, 10f),
                    C("The Leak", 108, 22, 4f), C("Drowned Face", 108, 74, 4f), C("Causeway", 68, 58, 3f),
                    C("The Black Lake", 48, 72, 9f), R("Rotting Stores", 20, 60, 8, 6), C("Fungus Hollow", 76, 84, 4f),
                    R("Pipe Gallery", 98, 96, 10, 5), R("Valve Room", 108, 108, 6, 5), C("Still Pool", 48, 100, 5f),
                    C("Mist Drift", 26, 86, 3f), R("Shaft Head", 14, 106, 8, 7),
                },
                drifts = new[]
                {
                    D(0, 1), D(1, 2), D(1, 3), D(2, 4), D(4, 6), D(4, 5), D(5, 7), D(5, 8), D(8, 9), D(3, 9), D(9, 10),
                    D(8, 11), D(11, 12), D(12, 13), D(11, 14), D(9, 15), D(14, 15), D(15, 16),
                },
            },
            new Plan   // 5: the deep shaft and the golem's hall
            {
                name = "The Deep Shaft", up = 0, down = 15,
                rooms = new[]
                {
                    R("Shaft Bottom", 14, 106, 8, 7), R("Scaffold Gallery", 36, 106, 12, 5), R("Rope Store", 36, 90, 6, 5),
                    C("The Long Drop", 60, 106, 3f), C("Hanging Platforms", 84, 104, 5f), C("The Crack", 106, 96, 4f),
                    C("The Last Camp", 60, 82, 4f), R("Charge Store", 38, 70, 6, 5), C("Deep Drift", 84, 78, 3f),
                    C("Crystal Throat", 104, 62, 5f), C("Shades' Gallery", 60, 58, 5f), C("Bone Gallery", 30, 46, 4f),
                    R("Last Survey Room", 84, 44, 6, 5), C("Descent Ramp", 60, 36, 3f), R("Antechamber", 58, 18, 10, 7),
                    C("The Great Hall", 92, 22, 12.5f),
                },
                drifts = new[]
                {
                    D(0, 1), D(1, 2), D(1, 3), D(3, 4), D(4, 5), D(3, 6), D(6, 7), D(4, 8), D(8, 9), D(6, 10), D(8, 10),
                    D(10, 11), D(9, 12), D(10, 13), D(9, 13, 104, 36), D(13, 14), D(14, 15),
                },
            },
        };

        public static Plan PlanOf(int floor) => Plans[Mathf.Clamp(floor, 1, Levels) - 1];

        /// <summary>The level's name (the HUD and the miner's chart).</summary>
        public static string Label(int floor) => "Mine " + floor + " · " + PlanOf(floor).name;

        /// <summary>The level as drawn, with the save's monsters, chests and safe zone placed on it.</summary>
        public static FloorLayout Build(DungeonConfig cfg, int masterSeed, int floor, bool hasSafeZone)
        {
            FloorLayout last = null;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                var L = Rock(cfg, floor);
                L.attempts = attempt + 1;
                L.seed = StableHash.Derive(masterSeed, "mine:" + floor + "/attempt:" + attempt);
                CaveGenerator.PlaceContent(cfg, L, new SeededRandom(masterSeed, "mine:" + floor + "/attempt:" + attempt + "/content"), hasSafeZone);
                if (floor == Levels) ClearHall(L);
                if (CaveGenerator.Validate(cfg, L, hasSafeZone, out _)) { AddTraps(cfg, L, masterSeed, floor); return L; }
                last = L;
            }
            Debug.LogError("[Dungeon] Mine level " + floor + " failed validation; using the last attempt.");
            if (last != null) AddTraps(cfg, last, masterSeed, floor);
            return last;
        }

        /// <summary>The level's hidden traps (none in the golem's level: its hall is the fight). From the save's seed, so the
        /// same each time the level is built.</summary>
        static void AddTraps(DungeonConfig cfg, FloorLayout L, int masterSeed, int floor)
        {
            if (floor >= Levels) return;
            FloorFeatures.PlaceTrapsOnly(cfg, L, new SeededRandom(masterSeed, "mine:" + floor + "/traps"));
        }

        /// <summary>Only the rock: chambers, drifts, the stairs and the walking distances (no content).</summary>
        public static FloorLayout Rock(DungeonConfig cfg, int floor)
        {
            var plan = PlanOf(floor);
            var L = new FloorLayout { floor = floor, width = cfg.width, height = cfg.height, cellSize = cfg.cellSize, open = new bool[cfg.width * cfg.height] };
            var rng = new SeededRandom(7919 * floor + 31);   // the caverns' unevenness: fixed, the same in every save
            foreach (var r in plan.rooms)
            {
                L.chambers.Add(new Chamber { center = r.Centre, radius = r.Radius });
                if (r.cut) CutRoom(L, r); else Cavern(L, r, rng);
            }
            foreach (var d in plan.drifts)
            {
                if (!L.chambers[d.a].links.Contains(d.b)) { L.chambers[d.a].links.Add(d.b); L.chambers[d.b].links.Add(d.a); }
                var pts = new List<Vector2Int> { plan.rooms[d.a].Centre };
                if (d.via != null) pts.AddRange(d.via);
                pts.Add(plan.rooms[d.b].Centre);
                for (int i = 0; i + 1 < pts.Count; i++) Road(L, pts[i], pts[i + 1]);
            }
            L.arrivalChamber = plan.up; L.departureChamber = plan.down;
            L.stairsUp = plan.rooms[plan.up].Centre; L.stairsDown = plan.rooms[plan.down].Centre;
            L.distance = CaveGenerator.Bfs(L, L.stairsUp);
            return L;
        }

        /// <summary>The golem's hall holds the golem alone: no packs or chests in it.</summary>
        static void ClearHall(FloorLayout L)
        {
            var hall = L.chambers[L.departureChamber];
            float r = hall.radius + 1.5f;
            L.enemies.RemoveAll(e => Vector2.Distance(e.cell, hall.center) <= r);
            L.chests.RemoveAll(c => Vector2.Distance(c.cell, hall.center) <= r);
        }

        const int Border = 2;

        static void Open(FloorLayout L, int x, int y)
        {
            if (x < Border || y < Border || x >= L.width - Border || y >= L.height - Border) return;
            L.open[y * L.width + x] = true;
        }

        static void CutRoom(FloorLayout L, Room r)
        {
            int x0 = r.x - r.w / 2, y0 = r.y - r.h / 2;
            for (int y = y0; y < y0 + r.h; y++) for (int x = x0; x < x0 + r.w; x++) Open(L, x, y);
        }

        static void Cavern(FloorLayout L, Room r, SeededRandom rng)
        {
            const int Spokes = 12;
            var spokes = new float[Spokes];
            for (int i = 0; i < Spokes; i++) spokes[i] = rng.Range(0.85f, 1.15f);
            float rad = r.Radius;
            int ext = Mathf.CeilToInt(rad * 1.2f);
            for (int dy = -ext; dy <= ext; dy++)
                for (int dx = -ext; dx <= ext; dx++)
                {
                    float a = (Mathf.Atan2(dy, dx) / (2f * Mathf.PI) + 1f) % 1f * Spokes;
                    int s0 = (int)a % Spokes, s1 = (s0 + 1) % Spokes;
                    float mult = Mathf.Lerp(spokes[s0], spokes[s1], a - Mathf.Floor(a));
                    if (Mathf.Sqrt(dx * dx + dy * dy) / rad > mult) continue;
                    Open(L, r.x + dx, r.y + dy);
                }
        }

        /// <summary>A straight drift, 3 cells wide: along x first, then along y.</summary>
        static void Road(FloorLayout L, Vector2Int a, Vector2Int b)
        {
            int sx = System.Math.Sign(b.x - a.x), sy = System.Math.Sign(b.y - a.y);
            for (int x = a.x; ; x += sx) { Brush(L, x, a.y); if (x == b.x) break; }
            for (int y = a.y; ; y += sy) { Brush(L, b.x, y); if (y == b.y) break; }
        }

        static void Brush(FloorLayout L, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) Open(L, x + dx, y + dy);
        }
    }
}
