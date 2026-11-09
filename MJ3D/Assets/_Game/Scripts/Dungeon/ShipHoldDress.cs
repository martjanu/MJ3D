using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>
    /// Dresses a generated deck of the hold (Chapter IV) so it reads as the inside of a ship: ribs standing along the
    /// hull every couple of metres, lanterns on the bulkheads (a few still burning weakly, most long dead), and per
    /// deck its own clutter against the walls — the gun deck's cannons and hammocks and powder kegs, the orlop's
    /// crates, barrels, sacks and coiled rope, the bilge's black water over everything with broken timbers and bones
    /// in it. Seeded from the floor, so a deck looks the same each visit. Visual only (no colliders): the NavMesh is
    /// already built from the floor grid. The pieces are the galleon's own Blender models (Galleon/*, through
    /// <see cref="World.PropModels"/>); the primitive shapes only stand in when one is missing.
    /// </summary>
    public static class ShipHoldDress
    {
        public static void Build(FloorLayout L, ShipHoldLook look, Transform root, SeededRandom rng, HashSet<Vector2Int> used, float wallHeight)
        {
            var parent = new GameObject("Hold Dressing").transform;
            parent.SetParent(root, false);
            float cs = L.cellSize;
            int yc = Mathf.FloorToInt(L.height * 0.5f);
            Ribs(L, look, parent, wallHeight);
            Lanterns(L, look, parent, rng, wallHeight);
            if (HoldFloors.Flooded(L.floor)) Water(L, look, parent);
            // clutter in cells along the walls, away from the gangway and from whatever's placed there already
            for (int y = 1; y < L.height - 1; y++)
                for (int x = 1; x < L.width - 1; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (!L.IsOpen(c) || used.Contains(c) || Mathf.Abs(y - yc) <= 1) continue;
                    if (Near(used, c, 1)) continue;
                    Vector3 wall = WallSide(L, c);
                    if (wall == Vector3.zero) continue;
                    if (Vector2.Distance(c, L.stairsUp) < 3f || Vector2.Distance(c, L.stairsDown) < 3f) continue;
                    if (L.HasSafeZone && Vector2.Distance(c, L.safeZoneCell) < 2.5f) continue;
                    Vector3 p = L.CellToWorld(c) + wall * (cs * 0.22f);
                    float roll = rng.Float01();
                    var kind = HoldFloors.Of(L.floor);
                    if (L.floor == 1) GunDeck(look, parent, rng, p, wall, roll, x);
                    else if (L.floor == 2 || kind == HoldFloors.Kind.Silent) Orlop(look, parent, rng, p, wall, roll);
                    else if (L.floor == 3) Bilge(look, parent, rng, p, wall, roll);
                    else if (kind == HoldFloors.Kind.Dead) { if (roll < 0.3f) Bilge(look, parent, rng, p, wall, roll * 1.2f + 0.1f); else Orlop(look, parent, rng, p, wall, roll); }
                    else Orlop(look, parent, rng, p, wall, roll);
                }
        }

        static bool Near(HashSet<Vector2Int> used, Vector2Int c, int r)
        {
            for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++) if (used.Contains(new Vector2Int(c.x + dx, c.y + dy))) return true;
            return false;
        }

        /// <summary>Unit direction to an adjacent wall (zero if the cell has open space all round).</summary>
        static Vector3 WallSide(FloorLayout L, Vector2Int c)
        {
            if (!L.IsOpen(c.x, c.y - 1)) return Vector3.back;
            if (!L.IsOpen(c.x, c.y + 1)) return Vector3.forward;
            if (!L.IsOpen(c.x - 1, c.y)) return Vector3.left;
            if (!L.IsOpen(c.x + 1, c.y)) return Vector3.right;
            return Vector3.zero;
        }

        static GameObject Part(PrimitiveType t, string n, Transform p, Vector3 worldPos, Vector3 scale, Material m, Color fallback, Quaternion rot)
        {
            var g = PropFactory.Primitive(t, n, p, Vector3.zero, scale, fallback);
            g.transform.position = worldPos;
            g.transform.rotation = rot;
            if (m != null) { var r = g.GetComponent<Renderer>(); r.SetPropertyBlock(null); r.sharedMaterial = m; }
            return g;
        }

        /// <summary>A galleon model at a world position and turn (and scale); false when it's missing.</summary>
        static bool Model(string name, Transform p, Vector3 worldPos, Quaternion rot, Vector3 scale) =>
            World.PropModels.Place("Galleon/" + name, p, worldPos, rot, scale) != null;

        static bool Model(string name, Transform p, Vector3 worldPos, Quaternion rot) => Model(name, p, worldPos, rot, Vector3.one);

        static readonly Color DarkWood = new Color(0.16f, 0.11f, 0.08f), Wood = new Color(0.32f, 0.24f, 0.16f), Iron = new Color(0.16f, 0.16f, 0.17f),
            Rope = new Color(0.46f, 0.38f, 0.25f), Sack = new Color(0.48f, 0.42f, 0.32f), Linen = new Color(0.55f, 0.52f, 0.45f), Bone = new Color(0.72f, 0.7f, 0.62f);

        // ---------------- ribs ----------------

        static void Ribs(FloorLayout L, ShipHoldLook look, Transform parent, float h)
        {
            float cs = L.cellSize;
            for (int x = 1; x < L.width - 1; x += 1)
                foreach (int side in new[] { -1, 1 })
                {
                    // the outermost open cell on this side, with nothing open beyond it: that's the hull
                    int yc = Mathf.FloorToInt(L.height * 0.5f), y = -1;
                    for (int yy = side < 0 ? 0 : L.height - 1; side < 0 ? yy < yc : yy > yc; yy -= side) if (L.IsOpen(x, yy)) { y = yy; break; }
                    if (y < 0 || x % 2 != 0) continue;
                    if (L.IsNiche(x, side < 0 ? y - 1 : y + 1)) continue;   // a stairway is set into the hull here: no rib across its mouth
                    float z = side < 0 ? y * cs : (y + 1) * cs;
                    var basePos = new Vector3((x + 0.5f) * cs, 0f, z);
                    var rot = Quaternion.LookRotation(new Vector3(0f, 0f, -side));
                    Vector3 inboard = new Vector3(0f, 0f, -side);
                    if (Model("GL_Rib", parent, basePos + inboard * 0.14f, rot, new Vector3(1f, h + 0.5f, 1f)))
                    {
                        Model("GL_Knee", parent, basePos + inboard * 0.28f, rot);
                        Model("GL_BeamStub", parent, basePos + Vector3.up * (h + 0.15f) + inboard * 0.6f, rot);
                        continue;
                    }
                    Part(PrimitiveType.Cube, "Rib", parent, basePos + Vector3.up * (h * 0.5f + 0.25f) + new Vector3(0f, 0f, -side * 0.14f), new Vector3(0.32f, h + 0.5f, 0.28f), look ? look.darkWood : null, DarkWood, rot);
                    // the knee where the rib meets the deck, and the deck beam it carries (just the stub)
                    Part(PrimitiveType.Cube, "Knee", parent, basePos + Vector3.up * 0.35f + new Vector3(0f, 0f, -side * 0.38f), new Vector3(0.3f, 0.7f, 0.5f), look ? look.darkWood : null, DarkWood, rot * Quaternion.Euler(-35f, 0f, 0f));
                    Part(PrimitiveType.Cube, "Beam Stub", parent, basePos + Vector3.up * (h + 0.15f) + new Vector3(0f, 0f, -side * 0.6f), new Vector3(0.3f, 0.3f, 1.2f), look ? look.darkWood : null, DarkWood, rot);
                }
        }

        // ---------------- lanterns ----------------

        static void Lanterns(FloorLayout L, ShipHoldLook look, Transform parent, SeededRandom rng, float h)
        {
            float cs = L.cellSize;
            int n = 0;
            foreach (var ch in L.chambers)
            {
                if (ch.radius < 1.7f) continue;
                // the nearest wall from the chamber centre, straight up or down the beam
                Vector2Int c = ch.center; int dir = rng.Chance(0.5f) ? 1 : -1;
                int steps = 0;
                while (L.IsOpen(c.x, c.y + dir) && steps++ < 12) c.y += dir;
                // not in a stairway's mouth: hang it on the plain hull beside it
                if (L.IsNiche(c.x, c.y + dir)) c.x += L.IsOpen(c.x + 1, c.y) && !L.IsOpen(c.x + 1, c.y + dir) ? 1 : -1;
                Vector3 wall = new Vector3(0f, 0f, dir);
                Vector3 p = L.CellToWorld(c) + wall * (cs * 0.5f - 0.18f) + Vector3.up * (h * 0.72f);
                bool lit = n == 0 || rng.Chance(0.45f);   // the one by the ladder always burns, a few others still do
                n++;
                Lantern(look, parent, p, wall, lit);
            }
        }

        public static Light Lantern(ShipHoldLook look, Transform parent, Vector3 p, Vector3 wall, bool lit)
        {
            var rot = Quaternion.LookRotation(-wall);
            var model = World.PropModels.Place(lit ? "Galleon/GL_WallLantern" : "Galleon/GL_WallLanternDead", parent, p, rot);
            if (model != null)
            {
                if (!lit) return null;
                var ml = new GameObject("Lantern Light").AddComponent<Light>();
                ml.transform.SetParent(model.transform, false);
                ml.transform.position = p - wall * 0.35f;
                ml.type = LightType.Point; ml.color = new Color(1f, 0.62f, 0.32f); ml.intensity = 1.25f; ml.range = 7.5f; ml.shadows = LightShadows.None;
                ml.gameObject.AddComponent<LanternFlicker>();
                return ml;
            }
            Part(PrimitiveType.Cube, "Bracket", parent, p + Vector3.up * 0.32f + wall * 0.12f, new Vector3(0.05f, 0.05f, 0.3f), look ? look.iron : null, Iron, rot);
            var glass = Part(PrimitiveType.Cube, "Lantern", parent, p, new Vector3(0.22f, 0.3f, 0.22f), lit && look ? look.lanternGlass : null, lit ? new Color(1f, 0.7f, 0.35f) : new Color(0.08f, 0.08f, 0.07f), rot);
            Part(PrimitiveType.Cube, "Cap", parent, p + Vector3.up * 0.19f, new Vector3(0.26f, 0.06f, 0.26f), look ? look.iron : null, Iron, rot);
            Part(PrimitiveType.Cube, "Base", parent, p - Vector3.up * 0.17f, new Vector3(0.26f, 0.04f, 0.26f), look ? look.iron : null, Iron, rot);
            if (!lit) return null;
            var l = new GameObject("Lantern Light").AddComponent<Light>();
            l.transform.SetParent(glass.transform, false);
            l.transform.position = p - wall * 0.35f;
            l.type = LightType.Point; l.color = new Color(1f, 0.62f, 0.32f); l.intensity = 1.25f; l.range = 7.5f; l.shadows = LightShadows.None;
            l.gameObject.AddComponent<LanternFlicker>();
            return l;
        }

        // ---------------- the bilge water ----------------

        static void Water(FloorLayout L, ShipHoldLook look, Transform parent)
        {
            float cs = L.cellSize;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = "Bilge Water";
            q.transform.SetParent(parent, false);
            q.transform.position = new Vector3(L.width * cs * 0.5f, 0.14f, L.height * cs * 0.5f);
            q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            q.transform.localScale = new Vector3(L.width * cs, L.height * cs, 1f);
            var r = q.GetComponent<Renderer>();
            if (look != null && look.water != null) r.sharedMaterial = look.water;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ---------------- per-deck clutter ----------------

        static void GunDeck(ShipHoldLook look, Transform p, SeededRandom rng, Vector3 at, Vector3 wall, float roll, int x)
        {
            var face = Quaternion.LookRotation(wall);
            bool hull = Mathf.Abs(wall.z) > 0.5f;   // against the ship's side (not a bulkhead)
            if (hull && x % 3 == 0 && roll < 0.85f)
            {
                // a cannon on its carriage, run out at a closed gun port
                if (Model("GL_Cannon", p, at, face)) return;
                Part(PrimitiveType.Cube, "Carriage", p, at + Vector3.up * 0.25f - wall * 0.15f, new Vector3(0.75f, 0.4f, 1.1f), look ? look.wood : null, Wood, face);
                foreach (int s in new[] { -1, 1 })
                    Part(PrimitiveType.Cylinder, "Truck", p, at + Vector3.up * 0.17f + face * new Vector3(s * 0.42f, 0f, 0.3f), new Vector3(0.32f, 0.04f, 0.32f), look ? look.wood : null, Wood, face * Quaternion.Euler(0f, 0f, 90f));
                Part(PrimitiveType.Cylinder, "Gun", p, at + Vector3.up * 0.62f + wall * 0.15f, new Vector3(0.36f, 0.85f, 0.36f), look ? look.iron : null, Iron, face * Quaternion.Euler(84f, 0f, 0f));
                Part(PrimitiveType.Cube, "Gun Port", p, at + Vector3.up * 0.75f + wall * 0.62f, new Vector3(0.9f, 0.8f, 0.06f), look ? look.darkWood : null, DarkWood, face);
            }
            else if (roll < 0.2f)
            {
                if (!Model("GL_PowderKeg", p, at, Quaternion.identity))
                    Part(PrimitiveType.Cylinder, "Powder Keg", p, at + Vector3.up * 0.3f, new Vector3(0.5f, 0.3f, 0.5f), look ? look.wood : null, Wood, Quaternion.identity);
                if (rng.Chance(0.5f))
                {
                    Vector3 by = at + Quaternion.Euler(0f, rng.Range(0f, 360f), 0f) * Vector3.forward * 0.55f;
                    bool lying = rng.Chance(0.3f);
                    if (!Model("GL_PowderKeg", p, by + Vector3.up * (lying ? 0.2f : 0f), Quaternion.Euler(0f, 0f, lying ? 90f : 0f), Vector3.one * 0.9f))
                        Part(PrimitiveType.Cylinder, "Powder Keg", p, by + Vector3.up * 0.3f, new Vector3(0.45f, 0.28f, 0.45f), look ? look.wood : null, Wood, Quaternion.Euler(0f, 0f, lying ? 90f : 0f));
                }
            }
            else if (roll < 0.34f && hull)
            {
                // a hammock slung between two ribs, sagging, something still in it
                if (!Model("GL_Hammock", p, at + Vector3.up * 1.35f - wall * 0.25f, face))
                    Part(PrimitiveType.Capsule, "Hammock", p, at + Vector3.up * 1.35f - wall * 0.25f, new Vector3(0.6f, 0.95f, 0.22f), look ? look.linen : null, Linen, face * Quaternion.Euler(0f, 90f, 90f));
            }
            else if (roll < 0.42f && !Model("GL_ShotPile", p, at, Quaternion.identity))
                for (int i = 0; i < 4; i++)   // round shot in a little pyramid
                    Part(PrimitiveType.Sphere, "Shot", p, at + Vector3.up * (i == 3 ? 0.32f : 0.13f) + (i == 3 ? Vector3.zero : Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 0.15f), Vector3.one * 0.26f, look ? look.iron : null, Iron, Quaternion.identity);
        }

        static void Orlop(ShipHoldLook look, Transform p, SeededRandom rng, Vector3 at, Vector3 wall, float roll)
        {
            if (roll < 0.34f)
            {
                int n = rng.RangeInclusive(1, 3);
                for (int i = 0; i < n; i++)
                {
                    float s = rng.Range(0.7f, 1f);
                    Vector3 c = at + Vector3.up * (s * 0.5f + i * 0.85f) + new Vector3(rng.Range(-0.1f, 0.1f), 0f, rng.Range(-0.1f, 0.1f));
                    var turn = Quaternion.Euler(0f, rng.Range(-15f, 15f), 0f);
                    if (!Model("GL_Crate", p, c - Vector3.up * s * 0.5f, turn, Vector3.one * s))
                        Part(PrimitiveType.Cube, "Crate", p, c, Vector3.one * s, look ? look.wood : null, Wood, turn);
                    if (i >= 1 && rng.Chance(0.4f)) break;
                }
            }
            else if (roll < 0.52f)
            {
                bool lying = rng.Chance(0.25f);
                Vector3 c = at + Vector3.up * (lying ? 0.38f : 0.5f);
                var turn = lying ? Quaternion.Euler(0f, rng.Range(0f, 360f), 90f) : Quaternion.identity;
                if (!Model("GL_Barrel", p, c, turn)) Part(PrimitiveType.Cylinder, "Barrel", p, c, new Vector3(0.7f, 0.5f, 0.7f), look ? look.wood : null, Wood, turn);
            }
            else if (roll < 0.62f)
            {
                var turn = Quaternion.Euler(0f, rng.Range(0f, 360f), 0f);
                if (!Model("GL_Sack", p, at, turn)) Part(PrimitiveType.Sphere, "Sack", p, at + Vector3.up * 0.3f, new Vector3(0.65f, 0.55f, 0.5f), look ? look.sack : null, Sack, turn);
            }
            else if (roll < 0.67f && !Model("GL_RopeCoil", p, at, Quaternion.identity))
                for (int i = 0; i < 3; i++)   // a coil of rope
                    Part(PrimitiveType.Cylinder, "Coil", p, at + Vector3.up * (0.05f + i * 0.08f), new Vector3(0.75f - i * 0.12f, 0.04f, 0.75f - i * 0.12f), look ? look.rope : null, Rope, Quaternion.identity);
            else if (roll < 0.71f && !Model("GL_HangingChain", p, at + wall * 0.35f + Vector3.up * 2.5f, Quaternion.LookRotation(-wall)))
                for (int i = 0; i < 8; i++)   // a chain hanging down the bulkhead
                    Part(PrimitiveType.Cylinder, "Link", p, at + wall * 0.35f + Vector3.up * (2.4f - i * 0.17f), new Vector3(0.12f, 0.03f, 0.12f), look ? look.iron : null, Iron, Quaternion.Euler(90f, i % 2 == 0 ? 0f : 90f, 0f));
        }

        static void Bilge(ShipHoldLook look, Transform p, SeededRandom rng, Vector3 at, Vector3 wall, float roll)
        {
            if (roll < 0.2f)
            {
                float len = rng.Range(1.4f, 2.6f);
                var turn = Quaternion.Euler(rng.Range(-10f, 10f), rng.Range(0f, 360f), rng.Range(-15f, 15f));
                if (!Model("GL_RottenTimber", p, at + Vector3.up * 0.15f, turn, new Vector3(1f, 1f, len / 1.9f)))
                    Part(PrimitiveType.Cube, "Rotten Timber", p, at + Vector3.up * 0.15f, new Vector3(0.3f, 0.25f, len), look ? look.darkWood : null, DarkWood, turn);
            }
            else if (roll < 0.3f)
            {
                float size = rng.Range(0.6f, 0.9f);
                var turn = Quaternion.Euler(rng.Range(-20f, 20f), rng.Range(0f, 360f), rng.Range(-25f, 25f));
                if (!Model("GL_SunkenCrate", p, at + Vector3.up * 0.18f, turn, Vector3.one * size))
                    Part(PrimitiveType.Cube, "Sunken Crate", p, at + Vector3.up * 0.18f, Vector3.one * size, look ? look.wood : null, Wood, turn);
            }
            else if (roll < 0.37f && Model("GL_SkullBones", p, at, Quaternion.identity)) { }
            else if (roll < 0.37f)
            {
                // bones: a skull and a few long bones just breaking the surface
                Part(PrimitiveType.Sphere, "Skull", p, at + Vector3.up * 0.16f, new Vector3(0.24f, 0.22f, 0.28f), null, Bone, Quaternion.Euler(0f, rng.Range(0f, 360f), 0f));
                for (int i = 0; i < 3; i++)
                    Part(PrimitiveType.Capsule, "Bone", p, at + Vector3.up * 0.12f + Quaternion.Euler(0f, rng.Range(0f, 360f), 0f) * Vector3.forward * rng.Range(0.3f, 0.6f), new Vector3(0.07f, 0.25f, 0.07f), null, Bone, Quaternion.Euler(90f, rng.Range(0f, 360f), 0f));
            }
            else if (roll < 0.46f && !Model("GL_Weed", p, at + wall * 0.3f + Vector3.up * 1.8f, Quaternion.LookRotation(-wall)))
                for (int i = 0; i < 4; i++)   // weed hanging off the rib
                    Part(PrimitiveType.Cube, "Weed", p, at + wall * 0.3f + Vector3.up * rng.Range(0.6f, 1.8f) + new Vector3(rng.Range(-0.3f, 0.3f), 0f, 0f), new Vector3(0.06f, rng.Range(0.5f, 1f), 0.02f), null, new Color(0.13f, 0.22f, 0.13f), Quaternion.Euler(0f, rng.Range(0f, 360f), rng.Range(-8f, 8f)));
        }
    }
}
