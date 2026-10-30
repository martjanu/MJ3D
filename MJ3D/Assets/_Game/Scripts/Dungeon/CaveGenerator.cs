using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>
    /// Generates one cave floor as pure data: organic chambers, tunnels along a spanning tree plus a few
    /// loops, cellular-automata smoothing, connectivity cleanup, stairs on a long path, then enemy packs,
    /// chests and an optional safe zone. Deterministic for (master seed, floor); retries with a derived
    /// seed if validation fails.
    /// </summary>
    public static class CaveGenerator
    {
        const int Border = 2;
        const int MaxAttempts = 10;

        /// <summary>Which floors (1-4) get the safe zones. Decided once for the whole dungeon.</summary>
        public static HashSet<int> SafeZoneFloors(int masterSeed, int count, int floors = DungeonConfig.GeneratedFloors)
        {
            var rng = new SeededRandom(masterSeed, "safezones");
            var list = new List<int>();
            for (int f = 1; f <= floors; f++) list.Add(f);
            rng.Shuffle(list);
            var set = new HashSet<int>();
            for (int i = 0; i < count && i < list.Count; i++) set.Add(list[i]);
            return set;
        }

        public static FloorLayout Generate(DungeonConfig cfg, int masterSeed, int floor, bool hasSafeZone) => Generate(cfg, masterSeed, floor, hasSafeZone, true);

        /// <param name="lookAbove">Place the key to the vault on the floor above (off when that floor is generated only to
        /// see whether its vault came out).</param>
        static FloorLayout Generate(DungeonConfig cfg, int masterSeed, int floor, bool hasSafeZone, bool lookAbove)
        {
            FloorLayout last = null;
            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                string key = "floor:" + floor + "/attempt:" + attempt;
                var layout = new FloorLayout
                {
                    floor = floor, attempts = attempt + 1, seed = StableHash.Derive(masterSeed, key),
                    width = cfg.width, height = cfg.height, cellSize = cfg.cellSize
                };
                var layoutRng = new SeededRandom(masterSeed, key + "/layout");
                var contentRng = new SeededRandom(masterSeed, key + "/content");
                if (!(cfg.shipHold ? ShipHoldGenerator.Build(cfg, layout, layoutRng) : BuildCave(cfg, layout, layoutRng))) { last = layout; continue; }
                PlaceContent(cfg, layout, contentRng, hasSafeZone);
                FloorFeatures.Place(cfg, layout, new SeededRandom(masterSeed, key + "/features"));
                if (Validate(cfg, layout, hasSafeZone, out _) && FloorFeatures.ValidateKeys(layout, out _))
                {
                    // the extras come after the floor is accepted: they never change which attempt is kept
                    if (cfg.hollowExtras)
                    {
                        bool vaultAbove = lookAbove && floor >= 2 && FloorFeatures.VaultPlanned(masterSeed, floor - 1)
                            && FloorFeatures.HasVault(Generate(cfg, masterSeed, floor - 1, SafeZoneFloors(masterSeed, cfg.safeZoneCount).Contains(floor - 1), false));
                        FloorFeatures.PlaceExtras(layout, masterSeed, vaultAbove);
                    }
                    return layout;
                }
                last = layout;
            }
            // should not happen (tests sweep many seeds); if it does, say so — the floor may lack stairs or a key path
            Debug.LogError($"[Dungeon] Floor {floor} (seed {masterSeed}) failed validation {MaxAttempts} times; using the last attempt.");
            return last;
        }

        // ------------------------------------------------------------------ layout

        static bool BuildCave(DungeonConfig cfg, FloorLayout L, SeededRandom rng)
        {
            int w = L.width, h = L.height;
            L.open = new bool[w * h];
            var keep = new bool[w * h];   // carved cells smoothing may not close

            // 1) chambers
            int wanted = rng.RangeInclusive(cfg.chambersMin, cfg.chambersMax);
            for (int tries = 0; tries < wanted * 40 && L.chambers.Count < wanted; tries++)
            {
                float r = rng.Range(cfg.chamberRadiusMin, cfg.chamberRadiusMax);
                int m = Border + Mathf.CeilToInt(r * 1.3f) + 1;
                if (w - m <= m || h - m <= m) break;
                var c = new Vector2Int(rng.Range(m, w - m), rng.Range(m, h - m));
                bool ok = true;
                foreach (var o in L.chambers)
                    if (Vector2.Distance(c, o.center) < r + o.radius + cfg.chamberSpacing) { ok = false; break; }
                if (!ok) continue;
                L.chambers.Add(new Chamber { center = c, radius = r });
            }
            if (L.chambers.Count < 3) return false;
            foreach (var ch in L.chambers) CarveBlob(L, keep, ch, rng);

            // 2) tunnels: minimum spanning tree (Prim) + loops between near chambers
            int n = L.chambers.Count;
            var inTree = new bool[n];
            inTree[0] = true;
            for (int added = 1; added < n; added++)
            {
                int bi = -1, bj = -1; float best = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    if (!inTree[i]) continue;
                    for (int j = 0; j < n; j++)
                    {
                        if (inTree[j]) continue;
                        float d = (L.chambers[i].center - L.chambers[j].center).sqrMagnitude;
                        if (d < best) { best = d; bi = i; bj = j; }
                    }
                }
                inTree[bj] = true;
                Link(L, keep, bi, bj, rng);
            }
            for (int i = 0; i < n; i++)
            {
                // nearest two non-linked chambers may get a loop tunnel
                var order = new List<int>();
                for (int j = 0; j < n; j++) if (j != i && !L.chambers[i].links.Contains(j)) order.Add(j);
                order.Sort((a, b) => (L.chambers[i].center - L.chambers[a].center).sqrMagnitude
                                     .CompareTo((L.chambers[i].center - L.chambers[b].center).sqrMagnitude));
                for (int k = 0; k < order.Count && k < 2; k++)
                    if (rng.Chance(cfg.loopChance * 0.5f)) Link(L, keep, i, order[k], rng);
            }

            // 3) roughen the edges, then smooth with cellular automata (carved cells stay open)
            var next = new bool[w * h];
            for (int y = Border; y < h - Border; y++)
                for (int x = Border; x < w - Border; x++)
                {
                    int i = y * w + x;
                    if (!L.open[i] && !keep[i] && NearOpen(L, x, y, 1) && rng.Chance(cfg.roughness)) next[i] = true;
                    else next[i] = L.open[i];
                }
            System.Array.Copy(next, L.open, next.Length);
            for (int pass = 0; pass < cfg.smoothingPasses; pass++)
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        if (x < Border || y < Border || x >= w - Border || y >= h - Border) { next[i] = false; continue; }
                        if (keep[i]) { next[i] = true; continue; }
                        next[i] = WallsAround(L, x, y) < 5;
                    }
                System.Array.Copy(next, L.open, next.Length);
            }

            // 4) arrival chamber, connectivity cleanup, distances
            L.arrivalChamber = rng.Range(0, n);
            L.stairsUp = L.chambers[L.arrivalChamber].center;
            L.distance = Bfs(L, L.stairsUp);
            for (int i = 0; i < L.open.Length; i++) if (L.distance[i] < 0) L.open[i] = false;

            // 5) departure stairs: a chamber in the farthest quarter (by walking distance)
            var byDist = new List<int>();
            for (int i = 0; i < n; i++) if (i != L.arrivalChamber && L.Distance(L.chambers[i].center) > 0) byDist.Add(i);
            if (byDist.Count == 0) return false;
            byDist.Sort((a, b) => L.Distance(L.chambers[b].center).CompareTo(L.Distance(L.chambers[a].center)));
            int top = Mathf.Max(1, Mathf.CeilToInt(byDist.Count * 0.25f));
            L.departureChamber = byDist[rng.Range(0, top)];
            L.stairsDown = L.chambers[L.departureChamber].center;
            return true;
        }

        static void CarveBlob(FloorLayout L, bool[] keep, Chamber ch, SeededRandom rng)
        {
            // Noise-perturbed ellipse: 12 radial multipliers interpolated by angle.
            const int Spokes = 12;
            var spokes = new float[Spokes];
            for (int i = 0; i < Spokes; i++) spokes[i] = rng.Range(0.8f, 1.2f);
            float sx = rng.Range(0.8f, 1.25f), sy = rng.Range(0.8f, 1.25f);
            int ext = Mathf.CeilToInt(ch.radius * 1.5f);
            for (int dy = -ext; dy <= ext; dy++)
                for (int dx = -ext; dx <= ext; dx++)
                {
                    int x = ch.center.x + dx, y = ch.center.y + dy;
                    if (!Inner(L, x, y)) continue;
                    float a = (Mathf.Atan2(dy, dx) / (2f * Mathf.PI) + 1f) % 1f * Spokes;
                    int s0 = (int)a % Spokes, s1 = (s0 + 1) % Spokes;
                    float mult = Mathf.Lerp(spokes[s0], spokes[s1], a - Mathf.Floor(a));
                    float nx = dx / (ch.radius * sx), ny = dy / (ch.radius * sy);
                    float d = Mathf.Sqrt(nx * nx + ny * ny) / mult;
                    if (d > 1f) continue;
                    int i = y * L.width + x;
                    L.open[i] = true;
                    if (d < 0.7f) keep[i] = true;
                }
        }

        static void Link(FloorLayout L, bool[] keep, int a, int b, SeededRandom rng)
        {
            if (L.chambers[a].links.Contains(b)) return;
            L.chambers[a].links.Add(b);
            L.chambers[b].links.Add(a);
            Vector2Int p = L.chambers[a].center, t = L.chambers[b].center;
            int brush = 1;   // 3 cells wide: tunnels stay clearly narrower than chambers
            int maxSteps = (L.width + L.height) * 3;
            for (int step = 0; step < maxSteps && p != t; step++)
            {
                Carve(L, keep, p, brush);
                int dx = t.x - p.x, dy = t.y - p.y;
                if (rng.Chance(0.22f))   // wander sideways a little
                {
                    if (Mathf.Abs(dx) > Mathf.Abs(dy)) p.y += rng.Chance(0.5f) ? 1 : -1;
                    else p.x += rng.Chance(0.5f) ? 1 : -1;
                }
                else if (rng.Float01() * (Mathf.Abs(dx) + Mathf.Abs(dy)) < Mathf.Abs(dx)) p.x += System.Math.Sign(dx);
                else p.y += System.Math.Sign(dy);
                p.x = Mathf.Clamp(p.x, Border + 1, L.width - Border - 2);
                p.y = Mathf.Clamp(p.y, Border + 1, L.height - Border - 2);
            }
            Carve(L, keep, t, brush);
        }

        static void Carve(FloorLayout L, bool[] keep, Vector2Int c, int r)
        {
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dy * dy > r * r + 1) continue;
                    int x = c.x + dx, y = c.y + dy;
                    if (!Inner(L, x, y)) continue;
                    int i = y * L.width + x;
                    L.open[i] = true;
                    keep[i] = true;
                }
        }

        static bool Inner(FloorLayout L, int x, int y) => x >= Border && y >= Border && x < L.width - Border && y < L.height - Border;

        static bool NearOpen(FloorLayout L, int x, int y, int r)
        {
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (L.IsOpen(x + dx, y + dy)) return true;
            return false;
        }

        static int WallsAround(FloorLayout L, int x, int y)
        {
            int n = 0;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (!L.IsOpen(x + dx, y + dy)) n++;
            return n;
        }

        /// <summary>4-neighbour BFS steps from a cell over open cells (-1 = unreachable).</summary>
        public static int[] Bfs(FloorLayout L, Vector2Int start)
        {
            var dist = new int[L.width * L.height];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;
            if (!L.IsOpen(start)) return dist;
            var q = new Queue<Vector2Int>();
            dist[start.y * L.width + start.x] = 0;
            q.Enqueue(start);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                int d = dist[c.y * L.width + c.x] + 1;
                Visit(L, dist, q, c.x + 1, c.y, d); Visit(L, dist, q, c.x - 1, c.y, d);
                Visit(L, dist, q, c.x, c.y + 1, d); Visit(L, dist, q, c.x, c.y - 1, d);
            }
            return dist;
        }

        static void Visit(FloorLayout L, int[] dist, Queue<Vector2Int> q, int x, int y, int d)
        {
            if (!L.IsOpen(x, y)) return;
            int i = y * L.width + x;
            if (dist[i] >= 0) return;
            dist[i] = d;
            q.Enqueue(new Vector2Int(x, y));
        }

        // ------------------------------------------------------------------ content

        internal static void PlaceContent(DungeonConfig cfg, FloorLayout L, SeededRandom rng, bool hasSafeZone)
        {
            float safeCells = cfg.safeRadius / cfg.cellSize;
            int n = L.chambers.Count;

            // Safe zone: prefer a dead end, never the stairs chambers.
            if (hasSafeZone)
            {
                var options = new List<int>();
                for (int i = 0; i < n; i++)
                    if (i != L.arrivalChamber && i != L.departureChamber && L.chambers[i].IsDeadEnd) options.Add(i);
                if (options.Count == 0)
                    for (int i = 0; i < n; i++) if (i != L.arrivalChamber && i != L.departureChamber) options.Add(i);
                if (options.Count > 0)
                {
                    L.safeZoneChamber = rng.Pick(options);
                    L.safeZoneCell = L.chambers[L.safeZoneChamber].center;
                }
            }

            System.Func<Vector2Int, bool> farFromSafe = c =>
                Vector2.Distance(c, L.stairsUp) >= safeCells &&
                (!L.HasSafeZone || Vector2.Distance(c, L.safeZoneCell) >= safeCells);

            // Enemy packs: one slot per eligible chamber, a second slot in big chambers.
            var slots = new List<int>();
            for (int i = 0; i < n; i++)
            {
                if (i == L.arrivalChamber || i == L.safeZoneChamber || !farFromSafe(L.chambers[i].center)) continue;
                slots.Add(i);
                if (L.chambers[i].radius >= 5f) slots.Add(i);
            }
            rng.Shuffle(slots);
            var fs = cfg.Floor(L.floor);
            int packs = Mathf.Min(rng.RangeInclusive(fs.packsMin, Mathf.Max(fs.packsMin, fs.packsMax)), slots.Count);

            var templates = new List<PackTemplate>();
            var weights = new List<float>();
            if (cfg.packs != null)
                foreach (var t in cfg.packs)
                    if (L.floor >= t.minFloor && L.floor <= Mathf.Max(t.minFloor, t.maxFloor) && t.weight > 0f && t.members != null)
                    { templates.Add(t); weights.Add(t.weight); }

            var used = new HashSet<Vector2Int>();
            int nextId = 0;
            for (int p = 0; p < packs && templates.Count > 0; p++)
            {
                var ch = L.chambers[slots[p]];
                var t = templates[rng.WeightedIndex(weights)];
                // Pack centre somewhere inside the chamber.
                Vector2Int centre = RandomCellNear(L, rng, ch.center, Mathf.Max(1f, ch.radius * 0.5f), used, farFromSafe) ?? ch.center;
                foreach (var m in t.members)
                {
                    if (m.enemy == null) continue;
                    int count = rng.RangeInclusive(m.min, Mathf.Max(m.min, m.max));
                    count += Mathf.FloorToInt(t.extraPerFloor * (L.floor - t.minFloor) + rng.Float01());
                    for (int k = 0; k < count; k++)
                    {
                        var cell = RandomCellNear(L, rng, centre, 3f, used, farFromSafe);
                        if (cell == null) break;
                        used.Add(cell.Value);
                        L.enemies.Add(new EnemySpawn { id = nextId++, pack = p, enemy = m.enemy, cell = cell.Value });
                    }
                }
            }

            // Chests: dead ends first (rewards for exploring), never in the arrival chamber.
            var chestRooms = new List<int>();
            var others = new List<int>();
            for (int i = 0; i < n; i++)
            {
                if (i == L.arrivalChamber) continue;
                if (L.chambers[i].IsDeadEnd && i != L.departureChamber) chestRooms.Add(i); else others.Add(i);
            }
            rng.Shuffle(chestRooms);
            rng.Shuffle(others);
            chestRooms.AddRange(others);
            int chests = Mathf.Min(rng.RangeInclusive(fs.chestsMin, Mathf.Max(fs.chestsMin, fs.chestsMax)), chestRooms.Count);
            for (int i = 0; i < chests; i++)
            {
                var ch = L.chambers[chestRooms[i]];
                var cell = RandomCellNear(L, rng, ch.center, Mathf.Max(1f, ch.radius * 0.6f), used, null);
                if (cell == null) continue;
                used.Add(cell.Value);
                L.chests.Add(new ChestSpawn { id = i, cell = cell.Value });
            }
        }

        static Vector2Int? RandomCellNear(FloorLayout L, SeededRandom rng, Vector2Int c, float radius, HashSet<Vector2Int> used, System.Func<Vector2Int, bool> extra)
        {
            int r = Mathf.CeilToInt(radius);
            for (int attempt = 0; attempt < 30; attempt++)
            {
                var p = new Vector2Int(c.x + rng.RangeInclusive(-r, r), c.y + rng.RangeInclusive(-r, r));
                if (!L.IsOpen(p) || used.Contains(p) || (p - c).sqrMagnitude > radius * radius + 0.5f) continue;
                // keep one open cell around it so nothing spawns jammed into a wall
                if (!L.IsOpen(p.x + 1, p.y) || !L.IsOpen(p.x - 1, p.y) || !L.IsOpen(p.x, p.y + 1) || !L.IsOpen(p.x, p.y - 1)) continue;
                if (extra != null && !extra(p)) continue;
                return p;
            }
            return null;
        }

        // ------------------------------------------------------------------ validation

        public static bool Validate(DungeonConfig cfg, FloorLayout L, bool wantedSafeZone, out string error)
        {
            error = null;
            if (L.Distance(L.stairsUp) != 0) { error = "arrival stairs not open"; return false; }
            if (L.Distance(L.stairsDown) <= 0) { error = "departure stairs unreachable"; return false; }
            if (L.Distance(L.stairsDown) < (L.width + L.height) / 6) { error = "stairs too close"; return false; }
            if (wantedSafeZone && !L.HasSafeZone) { error = "missing safe zone"; return false; }
            float safeCells = cfg.safeRadius / cfg.cellSize;
            foreach (var e in L.enemies)
            {
                if (L.Distance(e.cell) < 0) { error = "enemy on unreachable cell"; return false; }
                if (Vector2.Distance(e.cell, L.stairsUp) < safeCells - 0.01f) { error = "enemy near arrival"; return false; }
                if (L.HasSafeZone && Vector2.Distance(e.cell, L.safeZoneCell) < safeCells - 0.01f) { error = "enemy near safe zone"; return false; }
            }
            foreach (var c in L.chests) if (L.Distance(c.cell) < 0) { error = "chest unreachable"; return false; }
            var fs = cfg.Floor(L.floor);
            if (L.PackCount < Mathf.Min(fs.packsMin, 3)) { error = "too few packs"; return false; }
            return true;
        }
    }
}
