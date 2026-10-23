using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>
    /// Chapter IV: one deck of the ghost galleon's hold as a <see cref="FloorLayout"/> — long and narrow like a ship
    /// (stern at low x, bow at high x, the hull tapering to the bow). A gangway runs the length of it; across it,
    /// bulkheads with doorways split the deck into sections, and each section is either an open bay (gun deck,
    /// cargo hold, the bilge) or a row of cabins and store rooms off the gangway. Here and there a crawl-way
    /// between the ribs runs along the hull behind the cabins (a loop). Chambers = sections and cabins, linked
    /// along the ship, so the usual content passes (packs, chests, safe corner, doors and keys, traps) just work.
    /// Floors: 1 the gun deck (mostly open bays), 2 the orlop (store rooms), 3 the bilge (open and flooded).
    /// </summary>
    public static class ShipHoldGenerator
    {
        const int Border = 2;

        struct Section { public int x0, x1; public bool open; public int chamber; }

        public static bool Build(DungeonConfig cfg, FloorLayout L, SeededRandom rng)
        {
            int w = L.width, h = L.height;
            L.open = new bool[w * h];
            float cy = h * 0.5f;   // the keel line runs between rows
            int yc = Mathf.FloorToInt(cy);
            float openChance = HoldFloors.OpenChance(L.floor);

            // 1) the hull: everything inside the hull outline is the deck; walls are carved back in afterwards
            var hull = new bool[w * h];
            int xs = Border + 1, xe = w - Border - 2;
            for (int x = xs; x <= xe; x++)
            {
                float hw = HalfWidth(x, xs, xe, h);
                for (int y = Border; y < h - Border; y++)
                    if (Mathf.Abs(y + 0.5f - cy) <= hw) hull[y * w + x] = true;
            }

            // 2) sections from stern to bow, split by bulkheads (one cell thick)
            var sections = new List<Section>();
            int cur = xs;
            while (cur < xe - 6)
            {
                int len = rng.RangeInclusive(8, 13);
                if (xe - (cur + len) < 7) len = xe - cur + 1;   // the last one runs to the bow
                bool open = sections.Count == 0 || rng.Chance(openChance);   // the stern bay is always open (the ladder down lands there)
                sections.Add(new Section { x0 = cur, x1 = Mathf.Min(xe, cur + len - 1), open = open });
                cur += len + 1;   // +1: the bulkhead
            }
            if (sections.Count < 4) return false;
            // the bow is always an open bay (the hatch further down sits there)
            var last = sections[sections.Count - 1]; last.open = true; sections[sections.Count - 1] = last;

            // 3) carve: open bays are the whole hull width; cabin sections are a gangway with rooms off it
            for (int si = 0; si < sections.Count; si++)
            {
                var sc = sections[si];
                int centreX = (sc.x0 + sc.x1) / 2;
                if (sc.open)
                {
                    for (int x = sc.x0; x <= sc.x1; x++)
                        for (int y = 0; y < h; y++) if (hull[y * w + x]) L.open[y * w + x] = true;
                    sc.chamber = AddChamber(L, new Vector2Int(centreX, yc), Mathf.Min(3.2f, (sc.x1 - sc.x0) * 0.3f));
                }
                else
                {
                    // the gangway (3 cells)
                    for (int x = sc.x0; x <= sc.x1; x++)
                        for (int y = yc - 1; y <= yc + 1; y++) if (hull[y * w + x]) L.open[y * w + x] = true;
                    sc.chamber = AddChamber(L, new Vector2Int(centreX, yc), 1.8f);
                    // cabins on both sides: walls between them one cell thick, a two-cell doorway onto the gangway
                    foreach (int side in new[] { -1, 1 })
                    {
                        int x = sc.x0;
                        while (x <= sc.x1 - 2)
                        {
                            int clen = Mathf.Min(rng.RangeInclusive(3, 5), sc.x1 - x + 1);
                            if (sc.x1 - (x + clen) < 3) clen = sc.x1 - x + 1;
                            int yIn = side < 0 ? yc - 3 : yc + 3;       // first cabin row (a wall row between at yc±2)
                            int any = 0;
                            for (int cx = x; cx < x + clen; cx++)
                                for (int y = yIn; side < 0 ? y >= 0 : y < h; y += side)
                                    if (hull[y * w + cx]) { L.open[y * w + cx] = true; any++; }
                            if (any >= 4)
                            {
                                int door = x + Mathf.Min(1, clen - 2);
                                L.open[(yc + 2 * side) * w + door] = true;
                                if (clen >= 3) L.open[(yc + 2 * side) * w + door + 1] = true;
                                int depth = 0;
                                for (int y = yIn; side < 0 ? y >= 0 : y < h; y += side) if (hull[y * w + x + clen / 2]) depth++;
                                var cc = new Vector2Int(x + clen / 2, yIn + side * Mathf.Max(0, depth / 2 - (depth > 2 ? 1 : 0)));
                                int ch = AddChamber(L, cc, 1.6f);
                                Link(L, ch, sc.chamber);
                            }
                            x += clen + 1;
                        }
                    }
                }
                sections[si] = sc;
            }

            // 4) bulkheads: a doorway on the keel line (3 wide), sometimes a second narrow one at the hull (a loop)
            for (int si = 0; si < sections.Count - 1; si++)
            {
                int bx = sections[si].x1 + 1;
                for (int y = yc - 1; y <= yc + 1; y++) L.open[y * w + bx] = true;
                Link(L, sections[si].chamber, sections[si + 1].chamber);
            }

            // 5) crawl-ways between the ribs: along the hull past a cabin section, joining the bays either side
            for (int si = 1; si < sections.Count - 1; si++)
            {
                if (sections[si].open || !rng.Chance(0.55f)) continue;
                int side = rng.Chance(0.5f) ? -1 : 1;
                int a = sections[si - 1].x1 - 1, b = sections[si + 1].x0 + 1;
                bool ok = true;
                var cells = new List<Vector2Int>();
                for (int x = a; x <= b && ok; x++)
                {
                    // the outermost hull row at this x on that side
                    int y = side < 0 ? 0 : h - 1;
                    while (y >= 0 && y < h && !hull[y * w + x]) y -= side;
                    if (y < 0 || y >= h) { ok = false; break; }
                    cells.Add(new Vector2Int(x, y));
                }
                if (!ok) continue;
                // the cabins on that side lose their outer row to the crawl-way: wall them off from it again
                foreach (var c in cells) L.open[c.y * w + c.x] = true;
                foreach (var c in cells)
                {
                    int inner = c.y - side;
                    if (c.x > sections[si].x0 - 1 && c.x < sections[si].x1 + 1 && inner >= 0 && inner < h) L.open[inner * w + c.x] = false;
                }
                int mid = AddChamber(L, cells[cells.Count / 2], 0.8f);
                Link(L, mid, sections[si - 1].chamber);
                Link(L, mid, sections[si + 1].chamber);
            }

            // 7) stairs: the ladder up in the stern bay, the hatch down in the bow bay
            L.arrivalChamber = sections[0].chamber;
            L.departureChamber = sections[sections.Count - 1].chamber;
            L.stairsUp = new Vector2Int(sections[0].x0 + 2, yc);
            L.stairsDown = new Vector2Int(sections[sections.Count - 1].x0 + Mathf.Min(4, (sections[sections.Count - 1].x1 - sections[sections.Count - 1].x0) / 2), yc);
            L.chambers[L.arrivalChamber].center = new Vector2Int(sections[0].x0 + 4, yc);
            L.chambers[L.departureChamber].center = L.stairsDown;
            L.distance = CaveGenerator.Bfs(L, L.stairsUp);
            for (int i = 0; i < L.open.Length; i++) if (L.distance[i] < 0) L.open[i] = false;
            return L.Distance(L.stairsDown) > 0;
        }

        /// <summary>Half the hull's width (cells) at x: full amidships, narrowing hard to the bow and a little to the stern.</summary>
        static float HalfWidth(int x, int xs, int xe, int h)
        {
            float full = h * 0.5f - Border;
            float t = (x - xs) / (float)Mathf.Max(1, xe - xs);
            float bow = Mathf.Clamp01((t - 0.78f) / 0.22f);
            float stern = Mathf.Clamp01((0.06f - t) / 0.06f);
            float k = 1f - 0.62f * bow * bow - 0.18f * stern;
            return Mathf.Max(1.6f, full * k);
        }

        static int AddChamber(FloorLayout L, Vector2Int c, float r)
        {
            L.chambers.Add(new Chamber { center = c, radius = r });
            return L.chambers.Count - 1;
        }

        static void Link(FloorLayout L, int a, int b)
        {
            if (a == b || L.chambers[a].links.Contains(b)) return;
            L.chambers[a].links.Add(b);
            L.chambers[b].links.Add(a);
        }
    }
}
