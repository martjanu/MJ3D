using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Dungeon;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The old mine's own things on each level (Chapter VIII), put in once a level is built: ore veins against the walls
    /// (iron and glowstone up top, silver and the crystal's last shards deeper down), seeded so a level always has the
    /// same ones; pockets of bad air deeper down (<see cref="GasPocket"/>), and the roof that comes down now and then
    /// (<see cref="RockFalls"/>). Lives in the mine scene beside the <see cref="DungeonManager"/>.
    /// </summary>
    public class MineFeatures : MonoBehaviour
    {
        const string Prefix = "Mountain/Vein_";

        readonly List<GameObject> placed = new List<GameObject>();

        void Awake() { if (GetComponent<RockFalls>() == null) gameObject.AddComponent<RockFalls>(); }   // the rotten roof

        void OnEnable() => EventBus.Subscribe<FloorEnteredEvent>(OnFloor);
        void OnDisable() => EventBus.Unsubscribe<FloorEnteredEvent>(OnFloor);

        /// <summary>What each level's veins are: (kind, how many).</summary>
        public static (string kind, int count)[] VeinsFor(int floor)
        {
            switch (floor)
            {
                case 1: return new[] { ("Iron", 11), ("Glowstone", 6) };   // (the levels are big: 2026-10-29)
                case 2: return new[] { ("Iron", 9), ("Silver", 4), ("Glowstone", 6) };
                case 3: return new[] { ("Iron", 7), ("Silver", 6), ("Crystal", 4), ("Glowstone", 7) };
                case 4: return new[] { ("Silver", 8), ("Crystal", 6), ("Glowstone", 7) };
                default: return new[] { ("Silver", 6), ("Crystal", 7), ("Glowstone", 6) };
            }
        }

        public static int GasPocketsFor(int floor) => floor <= 1 ? 0 : (floor - 1) * 2;

        void OnFloor(FloorEnteredEvent e)
        {
            foreach (var g in placed) if (g != null) Destroy(g);
            placed.Clear();
            var dm = DungeonManager.Current;
            if (dm == null || dm.Layout == null) return;
            var L = dm.Layout;
            var rng = new System.Random(dm.State != null ? dm.State.MasterSeed ^ (e.floor * 7919) : e.floor);
            // open cells against a wall, away from the stairs
            var spots = new List<(Vector2Int cell, Vector2Int wall)>();
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            for (int y = 1; y < L.height - 1; y++)
                for (int x = 1; x < L.width - 1; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (!L.IsOpen(c) || (c - L.stairsUp).sqrMagnitude < 16 || (c - L.stairsDown).sqrMagnitude < 16) continue;
                    foreach (var d in dirs) if (!L.IsOpen(c + d)) { spots.Add((c, d)); break; }
                }
            foreach (var (kind, count) in VeinsFor(e.floor))
            {
                var prefab = Resources.Load<GameObject>(Prefix + kind);
                if (prefab == null) continue;
                for (int i = 0; i < count && spots.Count > 0; i++)
                {
                    int k = rng.Next(spots.Count);
                    var (cell, wall) = spots[k];
                    spots.RemoveAt(k);
                    // no two veins side by side
                    spots.RemoveAll(s => (s.cell - cell).sqrMagnitude < 9);
                    Vector3 p = L.CellToWorld(cell) + new Vector3(wall.x, 0f, wall.y) * (L.cellSize * 0.35f);
                    var go = Instantiate(prefab, p, Quaternion.LookRotation(new Vector3(-wall.x, 0f, -wall.y)), transform);
                    placed.Add(go);
                }
            }
            // each level's own character: the prisoners' barracks (2), the poisoned pools (4), in the chambers' open middles
            string piece = e.floor == 2 ? "Mountain/Mine_Barracks" : e.floor == 4 ? "Mountain/Mine_PoisonPool" : null;
            var prefabP = piece != null ? Resources.Load<GameObject>(piece) : null;
            if (prefabP != null)
            {
                var open = new List<Vector2Int>();
                for (int y = 4; y < L.height - 4; y++)
                    for (int x = 4; x < L.width - 4; x++)
                    {
                        var c = new Vector2Int(x, y);
                        if ((c - L.stairsUp).sqrMagnitude < 64 || (c - L.stairsDown).sqrMagnitude < 64) continue;
                        bool clear = true;
                        for (int dy = -3; dy <= 3 && clear; dy++) for (int dx = -3; dx <= 3; dx++) if (!L.IsOpen(new Vector2Int(x + dx, y + dy))) { clear = false; break; }
                        if (clear) open.Add(c);
                    }
                for (int i = 0; i < 6 && open.Count > 0; i++)
                {
                    var c = open[rng.Next(open.Count)];
                    open.RemoveAll(o => (o - c).sqrMagnitude < 144);
                    var go = Instantiate(prefabP, L.CellToWorld(c), Quaternion.Euler(0f, rng.Next(4) * 90f, 0f), transform);
                    placed.Add(go);
                }
            }
            // bad air on the deeper levels: 2, 4, 6, 8 pockets (the gas mask keeps it out)
            for (int i = 0; i < GasPocketsFor(e.floor) && spots.Count > 0; i++)
            {
                int k = rng.Next(spots.Count);
                var (cell, _) = spots[k];
                spots.RemoveAll(s => (s.cell - cell).sqrMagnitude < 36);
                var gas = new GameObject("Bad Air");
                gas.transform.SetParent(transform, false);
                gas.transform.position = L.CellToWorld(cell);
                gas.AddComponent<GasPocket>();
                placed.Add(gas);
            }
        }
    }
}
