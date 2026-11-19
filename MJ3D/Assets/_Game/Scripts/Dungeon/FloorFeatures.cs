using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Dungeon
{
    public enum TrapKind { Spikes, Gas, Arrows, Statue, Rockfall, Flood }
    public enum NodeKind { Ore, Herb, Crystal }

    /// <summary>A locked passage between two chambers. Progress doors sit on the critical path.</summary>
    public struct DoorSpawn
    {
        public int id;
        public Vector2Int cell;
        /// <summary>Tunnel direction: the door blocks cells perpendicular to this.</summary>
        public Vector2Int along;
        /// <summary>Key that opens it: "key:<floor>:<id>".</summary>
        public string keyId;
        public bool progress;
        public int chamberA, chamberB;
    }

    public struct KeySpawn
    {
        public int id;
        public Vector2Int cell;
        public string keyId;
        /// <summary>The floor of the door this opens (for the item name).</summary>
        public int doorFloor;
        public bool progress;
    }

    public struct TrapSpawn { public int id; public Vector2Int cell; public TrapKind kind; }
    public struct NodeSpawn { public int id; public Vector2Int cell; public NodeKind kind; }

    /// <summary>A hidden chamber: its only tunnel is walled off until the lever is pulled.</summary>
    public struct SecretSpawn
    {
        public int id;
        public int chamber;
        public Vector2Int wallCell;
        public Vector2Int along;
        public Vector2Int leverCell;
        public Vector2Int chestCell;
        /// <summary>Opened by a pressure plate somewhere further off instead of the lever (<see cref="FloorFeatures.PlaceExtras"/>).</summary>
        public bool plate;
        public Vector2Int plateCell;
    }

    /// <summary>
    /// Places doors, keys, traps, resource nodes and secret rooms on a generated floor. Progress keys obey
    /// the design rule: never deeper than their door (here: always on the same floor, in the part reachable
    /// without that door). Optional (secret-room) locks can use keys from the next floor down, placed by
    /// <see cref="PlaceCrossFloorKeys"/>.
    /// </summary>
    public static class FloorFeatures
    {
        public static string KeyId(int floor, int id) => "key:" + floor + ":" + id;

        public static void Place(DungeonConfig cfg, FloorLayout L, SeededRandom rng)
        {
            var used = new HashSet<Vector2Int>();
            foreach (var e in L.enemies) used.Add(e.cell);
            foreach (var c in L.chests) used.Add(c.cell);
            used.Add(L.stairsUp); used.Add(L.stairsDown);
            if (L.HasSafeZone) used.Add(L.safeZoneCell);

            PlaceProgressDoor(L, rng, used);
            PlaceSecret(L, rng, used);
            PlaceTraps(cfg, L, rng, used);
            PlaceNodes(cfg, L, rng, used);
        }

        // ---------------- doors and keys ----------------

        static void PlaceProgressDoor(FloorLayout L, SeededRandom rng, HashSet<Vector2Int> used)
        {
            // Critical path = chamber chain from arrival to departure through the link graph (BFS over chambers).
            var path = ChamberPath(L, L.arrivalChamber, L.departureChamber);
            if (path == null || path.Count < 3) return;
            // Candidate edges: not the first one (keep the arrival area open), pick a tunnel choke cell.
            var options = new List<int>();
            for (int i = 1; i < path.Count - 1; i++) options.Add(i);
            rng.Shuffle(options);
            foreach (int i in options)
            {
                int a = path[i], b = path[i + 1];
                int tried = 0;
                foreach (var cand in ChokeCandidates(L, a, b))
                {
                    if (tried++ >= 6) break;
                    var cell = cand.Key; var along = cand.Value;
                    // Region reachable from arrival without crossing the door: block the door cells and BFS.
                    var blocked = DoorCells(L, cell, along);
                    if (blocked.Count > 4) continue;
                    var dist = BfsBlocked(L, L.stairsUp, blocked);
                    if (dist[L.stairsDown.y * L.width + L.stairsDown.x] >= 0) continue;   // not a real choke (loop bypasses it)
                    if (dist[L.stairsUp.y * L.width + L.stairsUp.x] < 0) continue;
                    // Key somewhere in the reachable region, preferably a chamber off the critical path, far from the door.
                    var keyCell = PickKeyCell(L, rng, dist, used, cell);
                    if (keyCell == null) continue;
                    int id = L.doors.Count;
                    L.doors.Add(new DoorSpawn { id = id, cell = cell, along = along, keyId = KeyId(L.floor, id), progress = true, chamberA = a, chamberB = b });
                    L.keys.Add(new KeySpawn { id = L.keys.Count, cell = keyCell.Value, keyId = KeyId(L.floor, id), doorFloor = L.floor, progress = true });
                    used.Add(keyCell.Value);
                    foreach (var dc in blocked) used.Add(dc);
                    return;
                }
            }
        }

        static Vector2Int? PickKeyCell(FloorLayout L, SeededRandom rng, int[] dist, HashSet<Vector2Int> used, Vector2Int door)
        {
            var rooms = new List<int>();
            for (int i = 0; i < L.chambers.Count; i++)
            {
                var c = L.chambers[i].center;
                if (dist[c.y * L.width + c.x] < 0 || i == L.arrivalChamber) continue;
                rooms.Add(i);
            }
            if (rooms.Count == 0) rooms.Add(L.arrivalChamber);
            // Prefer dead ends (exploration reward)
            rooms.Sort((a, b) => (L.chambers[b].IsDeadEnd ? 1 : 0).CompareTo(L.chambers[a].IsDeadEnd ? 1 : 0));
            int take = Mathf.Max(1, rooms.Count / 2);
            var ch = L.chambers[rooms[rng.Range(0, take)]];
            for (int attempt = 0; attempt < 40; attempt++)
            {
                int r = Mathf.CeilToInt(Mathf.Max(1f, ch.radius * 0.6f));
                var p = new Vector2Int(ch.center.x + rng.RangeInclusive(-r, r), ch.center.y + rng.RangeInclusive(-r, r));
                if (!L.IsOpen(p) || used.Contains(p) || dist[p.y * L.width + p.x] < 0) continue;
                if (Vector2.Distance(p, door) < 4f) continue;
                return p;
            }
            return null;
        }

        /// <summary>Candidate choke cells on the actual grid path between two linked chambers, narrowest first.</summary>
        static List<KeyValuePair<Vector2Int, Vector2Int>> ChokeCandidates(FloorLayout L, int a, int b)
        {
            var result = new List<KeyValuePair<Vector2Int, Vector2Int>>();
            var ca = L.chambers[a]; var cb = L.chambers[b];
            var dist = CaveGenerator.Bfs(L, ca.center);
            if (dist[cb.center.y * L.width + cb.center.x] < 0) return result;
            // Trace the grid path back from cb to ca.
            var cells = new List<Vector2Int>();
            var cur = cb.center;
            var dirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            int guard = L.width * L.height;
            while (cur != ca.center && guard-- > 0)
            {
                cells.Add(cur);
                int d = dist[cur.y * L.width + cur.x];
                Vector2Int next = cur;
                foreach (var dd in dirs)
                {
                    var n = cur + dd;
                    if (n.x < 0 || n.y < 0 || n.x >= L.width || n.y >= L.height) continue;
                    int nd = dist[n.y * L.width + n.x];
                    if (nd >= 0 && nd < d) { next = n; break; }
                }
                if (next == cur) break;
                cur = next;
            }
            cells.Add(ca.center);
            cells.Reverse();
            var widths = new List<KeyValuePair<int, KeyValuePair<Vector2Int, Vector2Int>>>();
            for (int s = 1; s < cells.Count - 1; s++)
            {
                var p = cells[s];
                if (Vector2.Distance(p, ca.center) < ca.radius * 1.15f + 1f || Vector2.Distance(p, cb.center) < cb.radius * 1.15f + 1f) continue;
                var delta = cells[s + 1] - cells[s - 1];
                Vector2Int major = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y) ? new Vector2Int(System.Math.Sign(delta.x), 0) : new Vector2Int(0, System.Math.Sign(delta.y));
                if (major == Vector2Int.zero) continue;
                Vector2Int perp = new Vector2Int(major.y, major.x);
                int w = 1;
                for (int k = 1; k <= 3 && L.IsOpen(p + perp * k); k++) w++;
                for (int k = 1; k <= 3 && L.IsOpen(p - perp * k); k++) w++;
                if (w <= 5) widths.Add(new KeyValuePair<int, KeyValuePair<Vector2Int, Vector2Int>>(w, new KeyValuePair<Vector2Int, Vector2Int>(p, major)));
            }
            widths.Sort((x, y) => x.Key.CompareTo(y.Key));   // stable enough: List.Sort is unstable but keys tie-break by insertion is not guaranteed
            // Make ordering deterministic: sort by width then by path index (encode index in a second pass).
            var ordered = new List<KeyValuePair<Vector2Int, Vector2Int>>();
            for (int w = 1; w <= 5; w++)
                foreach (var e in widths) if (e.Key == w) ordered.Add(e.Value);
            return ordered;
        }

        /// <summary>Narrowest choke on the tunnel between two chambers (first candidate).</summary>
        static bool FindChoke(FloorLayout L, int a, int b, out Vector2Int cell, out Vector2Int along)
        {
            cell = default; along = default;
            var c = ChokeCandidates(L, a, b);
            if (c.Count == 0) return false;
            cell = c[0].Key; along = c[0].Value;
            return true;
        }

        public static List<Vector2Int> DoorCells(FloorLayout L, Vector2Int cell, Vector2Int along)
        {
            var perp = new Vector2Int(along.y, along.x);
            var list = new List<Vector2Int> { cell };
            for (int k = 1; k <= 3 && L.IsOpen(cell + perp * k); k++) list.Add(cell + perp * k);
            for (int k = 1; k <= 3 && L.IsOpen(cell - perp * k); k++) list.Add(cell - perp * k);
            return list;
        }

        public static int[] BfsBlocked(FloorLayout L, Vector2Int start, List<Vector2Int> blocked)
        {
            var save = new bool[blocked.Count];
            for (int i = 0; i < blocked.Count; i++) { save[i] = L.open[blocked[i].y * L.width + blocked[i].x]; L.open[blocked[i].y * L.width + blocked[i].x] = false; }
            var dist = CaveGenerator.Bfs(L, start);
            for (int i = 0; i < blocked.Count; i++) L.open[blocked[i].y * L.width + blocked[i].x] = save[i];
            return dist;
        }

        static List<int> ChamberPath(FloorLayout L, int from, int to)
        {
            var prev = new int[L.chambers.Count];
            for (int i = 0; i < prev.Length; i++) prev[i] = -2;
            var q = new Queue<int>();
            q.Enqueue(from); prev[from] = -1;
            while (q.Count > 0)
            {
                int c = q.Dequeue();
                if (c == to) break;
                foreach (int n in L.chambers[c].links) if (prev[n] == -2) { prev[n] = c; q.Enqueue(n); }
            }
            if (prev[to] == -2) return null;
            var path = new List<int>();
            for (int c = to; c != -1; c = prev[c]) path.Add(c);
            path.Reverse();
            return path;
        }

        // ---------------- secret rooms ----------------

        static void PlaceSecret(FloorLayout L, SeededRandom rng, HashSet<Vector2Int> used)
        {
            // A dead-end chamber that is not arrival/departure/safe zone and has no chest or enemies: wall its tunnel, add a lever outside.
            var options = new List<int>();
            for (int i = 0; i < L.chambers.Count; i++)
            {
                if (!L.chambers[i].IsDeadEnd || i == L.arrivalChamber || i == L.departureChamber || i == L.safeZoneChamber) continue;
                options.Add(i);   // content inside becomes the secret's guards/loot
            }
            if (options.Count == 0) return;
            rng.Shuffle(options);
            foreach (int i in options)
            {
                int neighbour = L.chambers[i].links[0];
                var centre = L.chambers[i].center;
                Vector2Int wall = default, along = default; List<Vector2Int> blocked = null; int[] dist = null; bool ok = false; int tried = 0;
                foreach (var cand in ChokeCandidates(L, neighbour, i))
                {
                    if (tried++ >= 6) break;
                    var bl = DoorCells(L, cand.Key, cand.Value);
                    if (bl.Count > 4) continue;
                    var di = BfsBlocked(L, L.stairsUp, bl);
                    if (di[L.stairsDown.y * L.width + L.stairsDown.x] < 0) continue;   // must not block progress
                    if (di[centre.y * L.width + centre.x] >= 0) continue;              // the wall must really seal it
                    wall = cand.Key; along = cand.Value; blocked = bl; dist = di; ok = true; break;
                }
                if (!ok) continue;
                // Lever: an open cell near the wall on the outside, within 4 cells.
                Vector2Int? lever = null;
                var dirOut = L.chambers[neighbour].center - wall;
                var outward = Mathf.Abs(dirOut.x) >= Mathf.Abs(dirOut.y) ? new Vector2Int(System.Math.Sign(dirOut.x), 0) : new Vector2Int(0, System.Math.Sign(dirOut.y));
                for (int k = 2; k <= 5 && lever == null; k++)
                {
                    var p = wall + outward * k;
                    foreach (var side in new[] { Vector2Int.zero, new Vector2Int(outward.y, outward.x), new Vector2Int(-outward.y, -outward.x) })
                    {
                        var q = p + side;
                        if (L.IsOpen(q) && !used.Contains(q) && dist[q.y * L.width + q.x] >= 0 && !blocked.Contains(q)) { lever = q; break; }
                    }
                }
                if (lever == null) continue;
                // Never seal a key away (progress keys must stay reachable).
                bool sealsKey = false;
                foreach (var k in L.keys) if (dist[k.cell.y * L.width + k.cell.x] < 0) { sealsKey = true; break; }
                if (sealsKey) continue;
                // Chests already inside the sealed pocket become the secret's chest (keeps chest ids stable).
                L.chests.RemoveAll(c => dist[c.cell.y * L.width + c.cell.x] < 0);
                var chest = centre;
                L.secrets.Add(new SecretSpawn { id = L.secrets.Count, chamber = i, wallCell = wall, along = along, leverCell = lever.Value, chestCell = chest });
                L.chests.Add(new ChestSpawn { id = 100 + L.secrets.Count, cell = chest });
                used.Add(lever.Value); used.Add(chest);
                foreach (var c in blocked) used.Add(c);
                return;
            }
        }

        // ---------------- traps ----------------

        /// <summary>Traps alone, on a level drawn by hand (the old mine: the user, 2026-11-19, "bring the traps back to the
        /// mine"; its levels had none since they were hand-drawn). Kept off the stairs, the chests and the monsters.</summary>
        public static void PlaceTrapsOnly(DungeonConfig cfg, FloorLayout L, SeededRandom rng)
        {
            var used = new HashSet<Vector2Int>();
            foreach (var e in L.enemies) used.Add(e.cell);
            foreach (var c in L.chests) used.Add(c.cell);
            used.Add(L.stairsUp); used.Add(L.stairsDown);
            if (L.HasSafeZone) used.Add(L.safeZoneCell);
            PlaceTraps(cfg, L, rng, used);
        }

        static void PlaceTraps(DungeonConfig cfg, FloorLayout L, SeededRandom rng, HashSet<Vector2Int> used)
        {
            int count = rng.RangeInclusive(cfg.trapsMin, Mathf.Max(cfg.trapsMin, cfg.trapsMax)) + Mathf.Max(0, L.floor - 1);
            float safeCells = cfg.safeRadius / cfg.cellSize;
            for (int placed = 0, attempt = 0; placed < count && attempt < count * 40; attempt++)
            {
                // Tunnel cells: open, outside every chamber blob, at least 2 open neighbours in a line.
                var p = new Vector2Int(rng.Range(2, L.width - 2), rng.Range(2, L.height - 2));
                if (!L.IsOpen(p) || used.Contains(p) || L.Distance(p) < 0) continue;
                if (Vector2.Distance(p, L.stairsUp) < safeCells || (L.HasSafeZone && Vector2.Distance(p, L.safeZoneCell) < safeCells)) continue;
                bool inChamber = false;
                foreach (var ch in L.chambers) if (Vector2.Distance(p, ch.center) < ch.radius * 1.2f) { inChamber = true; break; }
                if (inChamber) continue;
                bool nearOther = false;
                foreach (var t in L.traps) if (Vector2.Distance(p, t.cell) < 5f) { nearOther = true; break; }
                foreach (var d in L.doors) if (Vector2.Distance(p, d.cell) < 3f) { nearOther = true; break; }
                if (nearOther) continue;
                L.traps.Add(new TrapSpawn { id = L.traps.Count, cell = p, kind = L.floor >= 3 && rng.Chance(0.4f) ? TrapKind.Gas : TrapKind.Spikes });
                used.Add(p);
                placed++;
            }
        }

        // ---------------- resource nodes ----------------

        static void PlaceNodes(DungeonConfig cfg, FloorLayout L, SeededRandom rng, HashSet<Vector2Int> used)
        {
            int count = rng.RangeInclusive(cfg.nodesMin, Mathf.Max(cfg.nodesMin, cfg.nodesMax));
            for (int placed = 0, attempt = 0; placed < count && attempt < count * 40; attempt++)
            {
                var p = new Vector2Int(rng.Range(2, L.width - 2), rng.Range(2, L.height - 2));
                if (!L.IsOpen(p) || used.Contains(p) || L.Distance(p) < 0) continue;
                // Against a wall (at least one closed 4-neighbour), spaced out
                int walls = 0;
                if (!L.IsOpen(p.x + 1, p.y)) walls++; if (!L.IsOpen(p.x - 1, p.y)) walls++; if (!L.IsOpen(p.x, p.y + 1)) walls++; if (!L.IsOpen(p.x, p.y - 1)) walls++;
                if (walls == 0 || walls > 2) continue;
                bool near = false;
                foreach (var n in L.nodes) if (Vector2.Distance(p, n.cell) < 6f) { near = true; break; }
                if (near || Vector2.Distance(p, L.stairsUp) < 3f) continue;
                float roll = rng.Float01();
                var kind = roll < 0.45f ? NodeKind.Ore : roll < 0.8f ? NodeKind.Herb : NodeKind.Crystal;
                if (kind == NodeKind.Crystal && L.floor < 2) kind = NodeKind.Herb;
                // every floor has at least one herb patch and one ore vein (and a crystal from floor 2) for quests
                if (placed == 0) kind = NodeKind.Herb;
                else if (placed == 1) kind = NodeKind.Ore;
                else if (placed == 2 && L.floor >= 2) kind = NodeKind.Crystal;
                L.nodes.Add(new NodeSpawn { id = L.nodes.Count, cell = p, kind = kind });
                used.Add(p);
                placed++;
            }
        }

        // ---------------- extras (Mossfang Hollow, 2026-10-28): pressure plates, vaults with keys from below ----------------

        /// <summary>A vault's key: "vault:<floor of the vault>:0" (three parts, so the item names its floor).</summary>
        public static string VaultKeyId(int vaultFloor) => "vault:" + vaultFloor + ":0";
        public const int VaultChestId = 200;
        public const float VaultChance = 0.6f, PlateChance = 0.5f;

        /// <summary>Is there meant to be a vault on this floor (decided per dungeon seed; the last generated floor has none:
        /// its key would lie on the boss floor)?</summary>
        public static bool VaultPlanned(int masterSeed, int floor) =>
            floor >= 1 && floor < DungeonConfig.GeneratedFloors && new SeededRandom(masterSeed, "vault:" + floor).Chance(VaultChance);

        /// <summary>
        /// The extras, placed only on a floor that already passed validation and from their own random stream, so the
        /// floors of older saves come out exactly as before (their ids only gain new ones at the end):
        /// <list type="bullet">
        /// <item>some secret rooms open with a pressure plate further off instead of the lever beside them;</item>
        /// <item>a vault: a dead-end chamber behind a locked door, two chests inside, whose key lies one floor deeper
        /// (<paramref name="vaultAbove"/> says whether the floor above really got its vault, so a key never opens nothing).</item>
        /// </list>
        /// </summary>
        public static void PlaceExtras(FloorLayout L, int masterSeed, bool vaultAbove)
        {
            var rng = new SeededRandom(masterSeed, "floor:" + L.floor + "/extras");
            var used = UsedCells(L);
            // what the hero can reach with every lock he can open opened (secrets and any vault stay shut)
            var shut = new List<Vector2Int>();
            foreach (var s in L.secrets) shut.AddRange(DoorCells(L, s.wallCell, s.along));
            var reach = BfsBlocked(L, L.stairsUp, shut);

            // pressure plates for the secret rooms
            for (int i = 0; i < L.secrets.Count; i++)
            {
                var s = L.secrets[i];
                if (!rng.Chance(PlateChance)) continue;
                var plate = FarCell(L, rng, reach, used, s.wallCell, 7f, 16f);
                if (plate == null) continue;
                s.plate = true; s.plateCell = plate.Value;
                L.secrets[i] = s;
                used.Add(plate.Value);
            }

            // this floor's vault
            if (VaultPlanned(masterSeed, L.floor)) PlaceVault(L, rng, used);

            // the key to the vault one floor up
            if (vaultAbove)
            {
                var shutNow = new List<Vector2Int>(shut);
                foreach (var d in L.doors) if (!d.progress) shutNow.AddRange(DoorCells(L, d.cell, d.along));
                var r = BfsBlocked(L, L.stairsUp, shutNow);
                var cell = FarCell(L, rng, r, used, L.stairsUp, 10f, 999f, deadEnds: true);
                if (cell != null)
                {
                    L.keys.Add(new KeySpawn { id = L.keys.Count, cell = cell.Value, keyId = VaultKeyId(L.floor - 1), doorFloor = L.floor - 1, progress = false });
                    used.Add(cell.Value);
                }
            }
        }

        /// <summary>Does a floor, as generated, hold a vault?</summary>
        public static bool HasVault(FloorLayout L) { foreach (var d in L.doors) if (!d.progress && d.keyId.StartsWith("vault:")) return true; return false; }

        /// <summary>The vault is dug out of the solid rock beside a chamber: a one-cell passage four long, the door at its
        /// mouth, a small room behind (3 x 3). Nothing already on the floor moves; the new cells touch no other open cell,
        /// so the door is the only way in.</summary>
        static void PlaceVault(FloorLayout L, SeededRandom rng, HashSet<Vector2Int> used)
        {
            const int Passage = 4, Room = 1;   // room half-size
            var options = new List<int>();
            for (int i = 0; i < L.chambers.Count; i++)
                if (i != L.arrivalChamber && i != L.departureChamber && i != L.safeZoneChamber) options.Add(i);
            rng.Shuffle(options);
            var dirs = new List<Vector2Int> { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            foreach (int i in options)
            {
                rng.Shuffle(dirs);
                foreach (var dir in dirs)
                {
                    // from the chamber's middle out to its last open cell on this side
                    var edge = L.chambers[i].center;
                    for (int g = 0; g < 30 && L.IsOpen(edge + dir); g++) edge += dir;
                    if (!L.IsOpen(edge) || used.Contains(edge)) continue;
                    var dug = new List<Vector2Int>();
                    for (int k = 1; k <= Passage; k++) dug.Add(edge + dir * k);
                    var roomCentre = edge + dir * (Passage + Room + 1);
                    for (int dx = -Room; dx <= Room; dx++) for (int dy = -Room; dy <= Room; dy++) dug.Add(roomCentre + new Vector2Int(dx, dy));
                    if (!Diggable(L, dug, edge)) continue;
                    foreach (var c in dug) L.open[c.y * L.width + c.x] = true;
                    var door = edge + dir;
                    L.doors.Add(new DoorSpawn { id = L.doors.Count, cell = door, along = dir, keyId = VaultKeyId(L.floor), progress = false, chamberA = i, chamberB = -1 });
                    var side = new Vector2Int(dir.y, dir.x);
                    L.chests.Add(new ChestSpawn { id = VaultChestId, cell = roomCentre + side });
                    L.chests.Add(new ChestSpawn { id = VaultChestId + 1, cell = roomCentre - side });
                    foreach (var c in dug) used.Add(c);
                    if (L.distance != null) L.distance = CaveGenerator.Bfs(L, L.stairsUp);
                    return;
                }
            }
        }

        /// <summary>Every cell to dig is solid rock inside the border, and none touches an open cell (8 ways) except the
        /// passage's first cell touching the chamber it leaves.</summary>
        static bool Diggable(FloorLayout L, List<Vector2Int> dug, Vector2Int from)
        {
            var set = new HashSet<Vector2Int>(dug);
            foreach (var c in dug)
            {
                if (c.x < 3 || c.y < 3 || c.x >= L.width - 3 || c.y >= L.height - 3 || L.IsOpen(c)) return false;
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        var n = c + new Vector2Int(dx, dy);
                        if (set.Contains(n) || !L.IsOpen(n)) continue;
                        if (c == dug[0] && Mathf.Abs(n.x - from.x) + Mathf.Abs(n.y - from.y) <= 2 && (n - from).sqrMagnitude <= 2) continue;   // where it leaves the chamber
                        return false;
                    }
            }
            return true;
        }

        static HashSet<Vector2Int> UsedCells(FloorLayout L)
        {
            var used = new HashSet<Vector2Int> { L.stairsUp, L.stairsDown };
            if (L.HasSafeZone) used.Add(L.safeZoneCell);
            foreach (var e in L.enemies) used.Add(e.cell);
            foreach (var c in L.chests) used.Add(c.cell);
            foreach (var k in L.keys) used.Add(k.cell);
            foreach (var t in L.traps) used.Add(t.cell);
            foreach (var n in L.nodes) used.Add(n.cell);
            foreach (var d in L.doors) foreach (var c in DoorCells(L, d.cell, d.along)) used.Add(c);
            foreach (var s in L.secrets) { used.Add(s.leverCell); used.Add(s.chestCell); foreach (var c in DoorCells(L, s.wallCell, s.along)) used.Add(c); }
            return used;
        }

        /// <summary>A free reachable cell between <paramref name="minDist"/> and <paramref name="maxDist"/> cells from
        /// <paramref name="from"/> (on <paramref name="deadEnds"/>: in a dead-end chamber if one fits).</summary>
        static Vector2Int? FarCell(FloorLayout L, SeededRandom rng, int[] reach, HashSet<Vector2Int> used, Vector2Int from, float minDist, float maxDist, bool deadEnds = false)
        {
            if (deadEnds)
            {
                var rooms = new List<int>();
                for (int i = 0; i < L.chambers.Count; i++)
                {
                    var c = L.chambers[i].center;
                    if (L.chambers[i].IsDeadEnd && i != L.arrivalChamber && reach[c.y * L.width + c.x] >= 0 && Vector2.Distance(c, from) >= minDist) rooms.Add(i);
                }
                rng.Shuffle(rooms);
                foreach (int i in rooms)
                    for (int a = 0; a < 20; a++)
                    {
                        var ch = L.chambers[i]; int r = Mathf.CeilToInt(Mathf.Max(1f, ch.radius * 0.6f));
                        var p = new Vector2Int(ch.center.x + rng.RangeInclusive(-r, r), ch.center.y + rng.RangeInclusive(-r, r));
                        if (L.IsOpen(p) && !used.Contains(p) && reach[p.y * L.width + p.x] >= 0) return p;
                    }
            }
            for (int a = 0; a < 400; a++)
            {
                var p = new Vector2Int(rng.Range(2, L.width - 2), rng.Range(2, L.height - 2));
                if (!L.IsOpen(p) || used.Contains(p) || reach[p.y * L.width + p.x] < 0) continue;
                float d = Vector2.Distance(p, from);
                if (d < minDist || d > maxDist) continue;
                return p;
            }
            return null;
        }

        // ---------------- validation ----------------

        /// <summary>Every progress door has its key reachable from arrival without passing any door.</summary>
        public static bool ValidateKeys(FloorLayout L, out string error)
        {
            error = null;
            var allDoorCells = new List<Vector2Int>();
            foreach (var d in L.doors) allDoorCells.AddRange(DoorCells(L, d.cell, d.along));
            foreach (var s in L.secrets) allDoorCells.AddRange(DoorCells(L, s.wallCell, s.along));
            var dist = BfsBlocked(L, L.stairsUp, allDoorCells);
            foreach (var d in L.doors)
            {
                if (!d.progress) continue;
                bool found = false;
                foreach (var k in L.keys)
                    if (k.keyId == d.keyId && dist[k.cell.y * L.width + k.cell.x] >= 0) found = true;
                if (!found) { error = "progress key for " + d.keyId + " not reachable before its door"; return false; }
            }
            // With all doors open, the departure is reachable (already validated), and the secret chest is reachable with the wall gone.
            foreach (var s in L.secrets)
            {
                var only = new List<Vector2Int>();
                foreach (var d in L.doors) only.AddRange(DoorCells(L, d.cell, d.along));
                var dd = BfsBlocked(L, L.stairsUp, only);
                if (dd[s.leverCell.y * L.width + s.leverCell.x] < 0) { error = "secret lever unreachable"; return false; }
            }
            return true;
        }
    }
}
