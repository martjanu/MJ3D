using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>
    /// Stairs set into a wall instead of standing loose in the middle of a room (2026-10-27): near each stairs cell,
    /// the closest straight stretch of wall with solid rock behind it gets a niche — the wall cell holds the stairway
    /// (DungeonManager.SpawnProps), its face toward the room is left open (FloorMeshBuilder), and you stand on the
    /// open cell in front of it. Pure data on the <see cref="FloorLayout"/>, so it is the same for a seed every time.
    /// A floor with no fitting wall near its stairs keeps them where they were.
    /// </summary>
    public static class StairNiche
    {
        /// <summary>How far (in steps over open cells) from the stairs cell a niche may be.</summary>
        public const int MaxSteps = 10;
        static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        /// <summary>Give the floor its niches (either can be left out: the end of a branch has no way down).</summary>
        public static void Assign(FloorLayout L, bool up, bool down)
        {
            L.upNiche = L.upLanding = L.downNiche = L.downLanding = FloorLayout.NoCell;
            var taken = Occupied(L);
            if (up && Find(L, L.stairsUp, taken, out var w, out var c)) { L.upNiche = w; L.upLanding = c; Reserve(taken, w, c); }
            if (down && L.stairsDown != L.stairsUp && Find(L, L.stairsDown, taken, out w, out c)) { L.downNiche = w; L.downLanding = c; }
        }

        /// <summary>The nearest wall cell (by walking) from <paramref name="from"/> that can hold a stairway, and the open
        /// cell in front of it. Strict first (a wide landing), then with a narrower landing.</summary>
        public static bool Find(FloorLayout L, Vector2Int from, HashSet<Vector2Int> taken, out Vector2Int wall, out Vector2Int landing)
        {
            var order = Reach(L, from);
            for (int pass = 0; pass < 2; pass++)
                foreach (var c in order)
                    foreach (var d in Dirs)
                        if (Fits(L, c, d, taken, pass == 0)) { wall = c + d; landing = c; return true; }
            wall = landing = FloorLayout.NoCell;
            return false;
        }

        /// <summary>Can the wall at <paramref name="c"/> + <paramref name="d"/> hold a stairway opening onto <paramref name="c"/>?</summary>
        public static bool Fits(FloorLayout L, Vector2Int c, Vector2Int d, HashSet<Vector2Int> taken, bool wideLanding)
        {
            var w = c + d; var p = new Vector2Int(d.y, d.x);       // p: along the wall
            if (!L.InBounds(w.x, w.y) || L.IsOpen(w)) return false;
            // a straight wall three cells wide, and solid rock two cells deep behind it (the stairs go in there)
            if (L.IsOpen(w + p) || L.IsOpen(w - p) || L.IsOpen(w + d) || L.IsOpen(w + 2 * d) || L.IsOpen(w + d + p) || L.IsOpen(w + d - p)) return false;
            // room to stand: the landing and the cell behind it open; with a wide landing, its sides too
            if (!L.IsOpen(c) || !L.IsOpen(c - d)) return false;
            if (wideLanding && (!L.IsOpen(c + p) || !L.IsOpen(c - p))) return false;
            if (taken.Contains(w) || taken.Contains(c)) return false;
            return true;
        }

        /// <summary>Open cells reachable from <paramref name="from"/> within <see cref="MaxSteps"/>, nearest first.</summary>
        static List<Vector2Int> Reach(FloorLayout L, Vector2Int from)
        {
            var order = new List<Vector2Int>();
            if (!L.IsOpen(from)) return order;
            var seen = new HashSet<Vector2Int> { from };
            var q = new Queue<(Vector2Int c, int n)>(); q.Enqueue((from, 0));
            while (q.Count > 0)
            {
                var (c, n) = q.Dequeue(); order.Add(c);
                if (n >= MaxSteps) continue;
                foreach (var d in Dirs) { var o = c + d; if (L.IsOpen(o) && seen.Add(o)) q.Enqueue((o, n + 1)); }
            }
            return order;
        }

        /// <summary>Cells already used by the floor's things (and the walls a secret opens): no niche on or in front of them.</summary>
        static HashSet<Vector2Int> Occupied(FloorLayout L)
        {
            var s = new HashSet<Vector2Int>();
            foreach (var e in L.enemies) s.Add(e.cell);
            foreach (var x in L.chests) s.Add(x.cell);
            foreach (var x in L.doors) s.Add(x.cell);
            foreach (var x in L.keys) s.Add(x.cell);
            foreach (var x in L.traps) s.Add(x.cell);
            foreach (var x in L.nodes) s.Add(x.cell);
            foreach (var x in L.secrets) { s.Add(x.wallCell); foreach (var d in Dirs) s.Add(x.wallCell + d); }
            if (L.HasSafeZone) s.Add(L.safeZoneCell);
            return s;
        }

        static void Reserve(HashSet<Vector2Int> taken, Vector2Int w, Vector2Int c)
        {
            taken.Add(w); taken.Add(c);
            foreach (var d in Dirs) { taken.Add(w + d); taken.Add(c + d); }
        }
    }
}
