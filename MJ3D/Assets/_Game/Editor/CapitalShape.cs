using System.Collections.Generic;
using Ashvale.Assault;
using Ashvale.City;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The Capital as built geometry (Chapter XI), in Vellmark's approved city style (<see cref="CityKit"/>), laid out by
    /// <see cref="CapitalLayout"/> from the approved map: the island, the three ring walls with their towers and gates,
    /// the Harbour Wall's bell tower, the Mage Towers, the garrison's halls in Ring II, the houses of Ring I, the gardens
    /// and the Keep. <see cref="Build"/> with <c>full</c> false is the far view (the jungle's ridge, the shore, the title):
    /// fewer houses, no lamps. The Capital scene builds the full one and its streets around it.
    /// </summary>
    public static class CapitalShape
    {
        /// <summary>Where the kits' combined meshes go while a scene is being built (set by the builder; null: into the
        /// scene, as before). Keeps the scene files small (<see cref="MeshBank"/>).</summary>
        public static MeshBank Bank;

        /// <summary>Vellmark's kit, its stone warmed for the Golden Wall (gold and white over the gardens).</summary>
        public static CityKit Kit(out CityKit golden)
        {
            var k = VellmarkBuilder.MakeKit();
            golden = VellmarkBuilder.MakeKit();
            if (Bank != null) { var bank = Bank; k.keepMesh = bank.Keep; golden.keepMesh = bank.Keep; }
            var gold = BuilderUtil.LitMaterial("Assets/_Game/Materials/Jungle/CP Golden Stone.mat", new Color(0.93f, 0.84f, 0.6f), 0.2f);
            BuilderUtil.ApplyTextures(gold, "Assets/_Game/Art/Textures/Town/StoneWall");
            var goldDark = BuilderUtil.LitMaterial("Assets/_Game/Materials/Jungle/CP Golden Trim.mat", new Color(0.78f, 0.62f, 0.3f), 0.35f);
            golden.stone = gold; golden.stoneDark = goldDark;
            return k;
        }

        /// <summary>Build the Capital under <paramref name="parent"/>, its centre (the Keep) at <paramref name="origin"/>.</summary>
        public static Transform Build(Transform parent, Vector3 origin, bool full, System.Func<Vector3, bool> keepClear = null, System.Func<float, float, bool> noTower = null)
        {
            var root = new GameObject(full ? "Capital" : "Capital (far)").transform;
            root.SetParent(parent, false);
            root.position = origin;
            var kit = Kit(out var golden);
            var rng = new System.Random(1111);
            // the three walls, their towers and gates (all the gates face the harbour, south; the Supply Gate east)
            Ring(kit, root, origin, CapitalLayout.HarbourR, 10f, 3.2f, new[] { CapitalLayout.WaterGateDeg, CapitalLayout.SupplyGateDeg }, "Harbour Wall", noTower);
            Ring(kit, root, origin, CapitalLayout.IronR, 12f, 3.4f, new[] { CapitalLayout.IronGateDeg }, "Iron Wall", noTower);
            Ring(golden, root, origin, CapitalLayout.GoldenR, 11f, 3f, new[] { CapitalLayout.GoldenGateDeg }, "Golden Wall", noTower);
            // the bell tower on the Harbour Wall, just east of the Water Gate
            var bell = kit.Tower(root, origin + CapitalLayout.Polar(CapitalLayout.HarbourR - 3f, CapitalLayout.BellTowerDeg), 3.4f, 22f, true);
            bell.name = "Bell Tower";
            // the Mage Towers (Ring II, north-east): the nearer one with the ward stones on its roof
            var mage = kit.Tower(root, origin + CapitalLayout.MageTower, 7f, 40f, false); mage.name = "Mage Tower";   // a flat roof: the ward stones stand on it
            var mage2 = kit.Tower(root, origin + CapitalLayout.Polar(CapitalLayout.MageTowerR + 4f, CapitalLayout.MageTowerDeg + 14f), 5.5f, 34f, true); mage2.name = "Mage Tower (east)";
            // the garrison's halls in Ring II: barracks north, arsenal east, stables north-west, prison south-west, the guard hall by the Iron Gate
            float r2 = (CapitalLayout.IronR + CapitalLayout.GoldenR) / 2f;
            foreach (var (deg, w, d, h, name) in new[] { (0f, 36f, 13f, 9f, "Barracks"), (20f, 30f, 12f, 9f, "Barracks"), (340f, 30f, 12f, 9f, "Barracks"), (90f, 26f, 16f, 10f, "Arsenal"), (312f, 28f, 13f, 7f, "Stables"), (222f, 28f, 26f, 11f, "Prison"), (140f, 24f, 12f, 8f, "Guard Hall") })
            {
                var at = origin + CapitalLayout.Polar(r2, deg);
                if (keepClear != null && keepClear(at)) continue;
                kit.StoneHall(root, at, deg + 90f, w, d, h, name == "Arsenal" || name == "Prison", name);
            }
            // Ring I: the city's houses, rows along the ring road (thinned where the scene keeps the streets clear)
            int houses = full ? 260 : 140;
            for (int i = 0, n = 0; i < houses * 4 && n < houses; i++)
            {
                float deg = (float)rng.NextDouble() * 360f;
                if (Mathf.Abs(Mathf.DeltaAngle(deg, CapitalLayout.WaterGateDeg)) < 9f || Mathf.Abs(Mathf.DeltaAngle(deg, CapitalLayout.SupplyGateDeg)) < 6f) continue;   // the gates' streets
                float r = CapitalLayout.IronR + 14f + (float)rng.NextDouble() * (CapitalLayout.HarbourR - CapitalLayout.IronR - 28f);
                if (Mathf.Abs(r - (CapitalLayout.IronR + CapitalLayout.HarbourR) / 2f) < 5f) continue;   // the ring road
                var at = origin + CapitalLayout.Polar(r, deg);
                if (keepClear != null && keepClear(at)) continue;
                float w = 6f + (float)rng.NextDouble() * 4f, dd = 6f + (float)rng.NextDouble() * 3f;
                int floors = 2 + rng.Next(2);
                if (rng.NextDouble() < 0.5) kit.BrickHouse(root, at, deg + 180f, w, dd, floors); else kit.FlatHouse(root, at, deg + 180f, w, dd, floors);
                n++;
            }
            // the gardens and the Keep
            for (int i = 0; i < (full ? 40 : 20); i++)
            {
                float deg = i * 360f / (full ? 40 : 20) + 4f, r = CapitalLayout.GoldenR - 12f - (i % 3) * 9f;
                if (Mathf.Abs(Mathf.DeltaAngle(deg, CapitalLayout.GoldenGateDeg)) < 10f) continue;
                golden.Tree(root, origin + CapitalLayout.Polar(r, deg), 1.3f);
            }
            var keep = golden.StoneHall(root, origin + new Vector3(0f, 0f, 6f), 0f, 34f, 30f, 22f, true, "The Keep");
            golden.Tower(root, origin + new Vector3(-16f, 0f, 20f), 6f, 46f, true).name = "Keep Tower";
            golden.Tower(root, origin + new Vector3(16f, 0f, 20f), 6f, 42f, true).name = "Keep Tower";
            golden.Tower(root, origin + new Vector3(0f, 0f, 26f), 8f, 58f, true).name = "Keep Spire";
            return root;
        }

        /// <summary>A ring wall: segments round the circle, a tower at every other joint, a gatehouse in each gate's gap.</summary>
        static void Ring(CityKit kit, Transform root, Vector3 o, float r, float h, float t, float[] gates, string name, System.Func<float, float, bool> noTower = null)
        {
            var ring = new GameObject(name).transform; ring.SetParent(root, false);
            int n = Mathf.Max(12, Mathf.RoundToInt(2f * Mathf.PI * r / 20f));
            float step = 360f / n, gap = Mathf.Rad2Deg * 9f / r;   // a gatehouse's half-width
            for (int i = 0; i < n; i++)
            {
                float a0 = i * step, a1 = (i + 1) * step;
                bool blocked = false;
                foreach (var g in gates) if (Mathf.Abs(Mathf.DeltaAngle((a0 + a1) / 2f, g)) < step / 2f + gap) blocked = true;
                if (!blocked) kit.WallSegment(ring, o + CapitalLayout.Polar(r, a0), o + CapitalLayout.Polar(r, a1), h, t);
                if (i % 2 == 0 && !blocked && (noTower == null || !noTower(r, a0))) kit.Tower(ring, o + CapitalLayout.Polar(r, a0), t * 0.95f, h + 4f, false);
            }
            foreach (var g in gates)
            {
                var gate = kit.Gate(ring, o + CapitalLayout.Polar(r, g), g, 6f, h + 1f);   // (the gatehouse lies along the wall: its X is the ring's tangent)
                gate.name = name + " Gate";
                // the walls either side of the gatehouse close the ring to it
                float side = Mathf.Rad2Deg * 8f / r;
                kit.WallSegment(ring, o + CapitalLayout.Polar(r, g + side), o + CapitalLayout.Polar(r, g + step / 2f + gap + side), h, t);
                kit.WallSegment(ring, o + CapitalLayout.Polar(r, g - step / 2f - gap - side), o + CapitalLayout.Polar(r, g - side), h, t);
            }
        }
    }
}
