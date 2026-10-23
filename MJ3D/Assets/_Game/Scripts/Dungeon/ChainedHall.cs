using System.Collections.Generic;
using Ashvale.Core;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>
    /// Chapter IV: the Chained Hall, below the hold's third deck (floor 4, handmade). You come in on a gallery at the
    /// stern end, high up, and a grand staircase sweeps down to the hall floor. Four great pillars stand round the
    /// middle, and in the middle of them a man hangs in four chains. The near end of the hall (the foot of the stairs)
    /// is a safe zone; three stairways go down out of the far end — the three branches.
    /// </summary>
    public static class ChainedHall
    {
        public const int Floor = 4;
        public const int W = 40, H = 30;
        public const float Gallery = 3f;        // the gallery's height above the hall floor
        public const float WallHeight = 6f;

        public static readonly Vector2Int StairsUp = new Vector2Int(3, 15);
        public static readonly Vector2Int SafeCell = new Vector2Int(16, 15);
        public static readonly Vector2Int Centre = new Vector2Int(26, 15);
        /// <summary>Lower-left cells of the four 2x2 pillars.</summary>
        public static readonly Vector2Int[] Pillars = { new Vector2Int(20, 8), new Vector2Int(31, 8), new Vector2Int(20, 21), new Vector2Int(31, 21) };
        /// <summary>The three stairways down (branches): undead, stealth, chapel.</summary>
        public static readonly Vector2Int[] Branches = { new Vector2Int(38, 6), new Vector2Int(38, 15), new Vector2Int(38, 24) };
        public static readonly string[] BranchNames = { "The Dead Men's Stair", "The Silent Stair", "The Chapel Stair" };

        /// <summary>Where you stand when you come down (on the gallery, by the hatch).</summary>
        public static Vector3 Arrival(FloorLayout L) => L.CellToWorld(new Vector2Int(6, 15)) + Vector3.up * Gallery;
        public static Vector3 PillarCentre(FloorLayout L, int i) => L.CellToWorld(Pillars[i]) + new Vector3(L.cellSize * 0.5f, 0f, L.cellSize * 0.5f);
        public static Vector3 CentreWorld(FloorLayout L) => L.CellToWorld(Centre) + new Vector3(-L.cellSize * 0.5f, 0f, L.cellSize * 0.5f);

        public static FloorLayout Build(DungeonConfig cfg)
        {
            var L = new FloorLayout { floor = Floor, seed = 4, attempts = 1, width = W, height = H, cellSize = cfg.cellSize, open = new bool[W * H] };
            Rect(L, 2, 11, 8, 18, true);     // the gallery
            Rect(L, 9, 3, 36, 26, true);     // the hall
            foreach (var b in Branches) Rect(L, 37, b.y - 1, 38, b.y + 1, true);   // the three stairways' mouths
            L.stairsUp = StairsUp;
            L.stairsDown = Branches[1];
            L.chambers.Add(new Chamber { center = Centre, radius = 8f });
            L.arrivalChamber = 0; L.departureChamber = 0;
            L.safeZoneChamber = 0; L.safeZoneCell = SafeCell;
            L.distance = CaveGenerator.Bfs(L, L.stairsUp);
            return L;
        }

        static void Rect(FloorLayout L, int x0, int y0, int x1, int y1, bool open)
        {
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (L.InBounds(x, y)) L.open[y * L.width + x] = open;
        }

        /// <summary>
        /// The solid parts that walk: the raised gallery and the grand staircase (in the NavMesh's root, so the bake
        /// sees them). Plus what doesn't: the pillars' carved shafts and the gallery balustrade.
        /// </summary>
        public static void Geometry(FloorLayout L, ShipHoldLook look, Transform navRoot, Transform decor)
        {
            float cs = L.cellSize;
            var wood = look != null ? look.darkWood : null;
            var plank = look != null ? look.wood : null;
            var iron = look != null ? look.iron : null;
            // the gallery: a timber platform over the stern end
            Solid("Gallery", navRoot, new Vector3(2 * cs, 0f, 11 * cs), new Vector3(9 * cs, Gallery, 19 * cs), plank);
            // the grand staircase: ten broad steps from the gallery down to the hall floor
            const int Steps = 10;
            float x0 = 9 * cs, run = 5 * cs / Steps;
            for (int i = 0; i < Steps; i++)
            {
                float top = Gallery * (1f - (i + 1f) / (Steps + 1f));
                Solid("Step " + i, navRoot, new Vector3(x0 + i * run, 0f, 12 * cs), new Vector3(x0 + (i + 1) * run, top, 18 * cs), plank);
            }
            // newel posts and handrails down both sides of the staircase
            foreach (float z in new[] { 12 * cs - 0.1f, 18 * cs + 0.1f })
            {
                for (int i = 0; i <= 5; i++)
                {
                    float x = x0 + i * cs, h = Gallery * (1f - i / 5f);
                    Box("Baluster", decor, new Vector3(x, h + 0.55f, z), new Vector3(0.22f, 1.1f, 0.22f), wood, Quaternion.identity);
                }
                var a = new Vector3(x0, Gallery + 1.1f, z); var b = new Vector3(x0 + 5 * cs, 1.1f, z);
                Box("Handrail", decor, (a + b) * 0.5f, new Vector3(Vector3.Distance(a, b), 0.12f, 0.16f), wood, Quaternion.FromToRotation(Vector3.right, b - a));
            }
            // the gallery's rail along its open edge
            foreach (var seg in new[] { (11f, 12f), (18f, 19f) })
            {
                var p = new Vector3(9 * cs, Gallery + 0.55f, (seg.Item1 + seg.Item2) * 0.5f * cs);
                Box("Gallery Rail", decor, p, new Vector3(0.14f, 1.1f, cs), wood, Quaternion.identity);
            }
            // the four pillars: black timber bound in iron, rings of runes round them that glow with their seal
            for (int i = 0; i < Pillars.Length; i++)
            {
                Vector3 c = PillarCentre(L, i);
                // the shaft is solid (in the NavMesh root, on the wall layer): the bake carves round it
                var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                shaft.name = "Pillar Shaft " + i;
                shaft.layer = Layers.Wall;
                shaft.transform.SetParent(navRoot, false);
                shaft.transform.position = c + Vector3.up * WallHeight * 0.5f;
                shaft.transform.localScale = new Vector3(3.4f, WallHeight * 0.5f, 3.4f);
                if (wood != null) shaft.GetComponent<Renderer>().sharedMaterial = wood;
                for (int k = 0; k < 4; k++)
                    Prim(PrimitiveType.Cylinder, "Iron Band", decor, c + Vector3.up * (0.6f + k * 1.5f), new Vector3(3.55f, 0.08f, 3.55f), iron);
                Prim(PrimitiveType.Cylinder, "Pillar Foot", decor, c + Vector3.up * 0.25f, new Vector3(4.2f, 0.25f, 4.2f), wood);
            }
        }

        static GameObject Solid(string name, Transform parent, Vector3 min, Vector3 max, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.layer = Layers.Ground;
            g.transform.SetParent(parent, false);
            g.transform.position = (min + max) * 0.5f;
            g.transform.localScale = max - min;
            if (m != null) g.GetComponent<Renderer>().sharedMaterial = m;
            g.isStatic = true;
            return g;
        }

        static GameObject Box(string n, Transform p, Vector3 pos, Vector3 s, Material m, Quaternion rot)
        {
            var g = Prim(PrimitiveType.Cube, n, p, pos, s, m);
            g.transform.rotation = rot;
            return g;
        }

        static GameObject Prim(PrimitiveType t, string n, Transform p, Vector3 pos, Vector3 s, Material m)
        {
            var g = PropFactory.Primitive(t, n, p, Vector3.zero, s, new Color(0.2f, 0.16f, 0.12f));
            g.transform.position = pos;
            if (m != null) { var r = g.GetComponent<Renderer>(); r.SetPropertyBlock(null); r.sharedMaterial = m; }
            return g;
        }
    }
}
