using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>Handmade grids shared by the branch halls (long rooms with cover blocks).</summary>
    static class HallGrid
    {
        public static FloorLayout New(DungeonConfig cfg, int floor, int w, int h)
        {
            var L = new FloorLayout { floor = floor, seed = floor, attempts = 1, width = w, height = h, cellSize = cfg.cellSize, open = new bool[w * h] };
            return L;
        }

        public static void Rect(FloorLayout L, int x0, int y0, int x1, int y1, bool open)
        {
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (L.InBounds(x, y)) L.open[y * L.width + x] = open;
        }

        public static void Finish(FloorLayout L, Vector2Int up, Vector2Int down, Vector2Int centre, float r)
        {
            L.stairsUp = up; L.stairsDown = down;
            L.chambers.Add(new Chamber { center = centre, radius = r });
            L.arrivalChamber = 0; L.departureChamber = 0;
            L.distance = CaveGenerator.Bfs(L, L.stairsUp);
        }
    }

    /// <summary>
    /// The Still Hall (hold floor 8): the bottom of the Silent Stair. A long, low cargo deck, stacks of crates and
    /// bales standing in it like islands — cover to creep between — and at the far end a raised dais where the great
    /// ghost rests when it isn't drifting its rounds. The Chaplain's Rosary lies on the dais.
    /// </summary>
    public static class StillHall
    {
        public const int W = 64, H = 18;
        public static readonly Vector2Int StairsUp = new Vector2Int(3, 9);
        public static readonly Vector2Int Dais = new Vector2Int(59, 9);
        /// <summary>Cover blocks: lower-left cell and size.</summary>
        public static readonly RectInt[] Cover =
        {
            new RectInt(10, 3, 3, 3), new RectInt(11, 12, 3, 2), new RectInt(17, 7, 2, 4), new RectInt(22, 2, 4, 2), new RectInt(23, 13, 3, 3),
            new RectInt(28, 6, 3, 2), new RectInt(29, 10, 2, 3), new RectInt(34, 3, 2, 4), new RectInt(35, 12, 4, 2), new RectInt(40, 7, 3, 3),
            new RectInt(45, 2, 3, 3), new RectInt(45, 13, 2, 3), new RectInt(50, 6, 2, 2), new RectInt(51, 10, 3, 2), new RectInt(55, 3, 2, 3), new RectInt(55, 12, 2, 3),
        };
        /// <summary>The great ghost's rounds: a loop down one side of the hall and back up the other.</summary>
        public static readonly Vector2Int[] Rounds =
        {
            new Vector2Int(56, 9), new Vector2Int(48, 5), new Vector2Int(38, 8), new Vector2Int(31, 4), new Vector2Int(20, 5), new Vector2Int(14, 9),
            new Vector2Int(20, 13), new Vector2Int(32, 12), new Vector2Int(43, 12), new Vector2Int(52, 13),
        };

        public static FloorLayout Build(DungeonConfig cfg)
        {
            var L = HallGrid.New(cfg, HoldFloors.GreatGhostHall, W, H);
            HallGrid.Rect(L, 2, 2, 61, 15, true);
            foreach (var c in Cover) HallGrid.Rect(L, c.xMin, c.yMin, c.xMax - 1, c.yMax - 1, false);
            HallGrid.Finish(L, StairsUp, Dais, new Vector2Int(30, 9), 6f);
            return L;
        }
    }

    /// <summary>
    /// The Captain's Hall (hold floor 11): the lich's long hall, a whole deck with the ribs showing, you at one end
    /// and the Captain at the other, coffins and bone-heaps along the walls that his dead crawl out of.
    /// </summary>
    public static class CaptainsHall
    {
        public const int W = 70, H = 16;
        public static readonly Vector2Int StairsUp = new Vector2Int(3, 8);
        public static readonly Vector2Int Throne = new Vector2Int(65, 8);
        /// <summary>Where the dead rise from (along both walls).</summary>
        public static readonly Vector2Int[] Graves =
        {
            new Vector2Int(14, 3), new Vector2Int(14, 13), new Vector2Int(24, 3), new Vector2Int(24, 13), new Vector2Int(34, 3), new Vector2Int(34, 13),
            new Vector2Int(44, 3), new Vector2Int(44, 13), new Vector2Int(54, 3), new Vector2Int(54, 13), new Vector2Int(60, 5), new Vector2Int(60, 11),
        };
        /// <summary>Broken masts and capstans standing in the hall: cover from his bolts.</summary>
        public static readonly RectInt[] Cover = { new RectInt(18, 7, 2, 2), new RectInt(30, 5, 2, 2), new RectInt(30, 10, 2, 2), new RectInt(42, 7, 2, 2), new RectInt(52, 5, 2, 2), new RectInt(52, 10, 2, 2) };

        public static FloorLayout Build(DungeonConfig cfg)
        {
            var L = HallGrid.New(cfg, HoldFloors.LichHall, W, H);
            HallGrid.Rect(L, 2, 2, 67, 13, true);
            foreach (var c in Cover) HallGrid.Rect(L, c.xMin, c.yMin, c.xMax - 1, c.yMax - 1, false);
            HallGrid.Finish(L, StairsUp, Throne, new Vector2Int(35, 8), 6f);
            return L;
        }
    }

    /// <summary>
    /// The Chapel (hold floor 12): the ship's chapel, a round-ended room with the four statues of the old crew against
    /// its walls (Helmsman, Lookout, Gunner, Chaplain), a round rope carpet with a brass compass rose in the middle,
    /// four braziers round it, and three small side rooms off it where the letters are.
    /// </summary>
    public static class Chapel
    {
        public const int W = 30, H = 26;
        public static readonly Vector2Int StairsUp = new Vector2Int(3, 13);
        public static readonly Vector2Int Centre = new Vector2Int(17, 13);
        /// <summary>Statues: N (Lookout), E (Gunner), S (Helmsman), W (Chaplain) — their cells against the walls.</summary>
        public static readonly Vector2Int[] Statues = { new Vector2Int(17, 21), new Vector2Int(25, 13), new Vector2Int(17, 5), new Vector2Int(9, 13) };
        public static readonly string[] StatueNames = { "The Lookout", "The Gunner", "The Helmsman", "The Chaplain" };
        /// <summary>Braziers between the carpet and each statue.</summary>
        public static readonly Vector2Int[] Braziers = { new Vector2Int(17, 18), new Vector2Int(22, 13), new Vector2Int(17, 8), new Vector2Int(12, 13) };
        /// <summary>Floor plates at the compass points on the carpet's edge.</summary>
        public static readonly Vector2Int[] Plates = { new Vector2Int(17, 16), new Vector2Int(20, 13), new Vector2Int(17, 10), new Vector2Int(14, 13) };
        /// <summary>The three side rooms (lower-left and size) and the door cell into each.</summary>
        public static readonly RectInt[] Rooms = { new RectInt(4, 2, 5, 5), new RectInt(4, 19, 5, 5), new RectInt(23, 20, 5, 4) };
        public static readonly Vector2Int[] Doors = { new Vector2Int(9, 4), new Vector2Int(9, 21), new Vector2Int(25, 19) };

        public static FloorLayout Build(DungeonConfig cfg)
        {
            var L = HallGrid.New(cfg, HoldFloors.Chapel, W, H);
            // the nave: an oval
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float nx = (x + 0.5f - 17f) / 10.5f, ny = (y + 0.5f - 13f) / 10.5f;
                    if (nx * nx + ny * ny <= 1f) L.open[y * W + x] = true;
                }
            HallGrid.Rect(L, 2, 12, 7, 14, true);   // the way in from the stairs
            foreach (var r in Rooms) HallGrid.Rect(L, r.xMin, r.yMin, r.xMax - 1, r.yMax - 1, true);
            foreach (var d in Doors) L.open[d.y * W + d.x] = true;
            HallGrid.Finish(L, StairsUp, Centre, Centre, 8f);
            return L;
        }
    }
}
