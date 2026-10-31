using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// The Capital on its island, in metres, from the approved hand-drawn map (Docs/Ashvale/Maps/capital_island_map.png,
    /// capital_map.py: 910 px = 600 m). The island's centre is the Keep; +Z north, +X east; map angles are 0° north,
    /// clockwise. Three ring walls: the Harbour Wall (Ring I, the city), the Iron Wall (Ring II, the garrison), the
    /// Golden Wall (Ring III, the gardens and the Keep). Every gate faces south, to the harbour; the Supply Gate east.
    /// </summary>
    public static class CapitalLayout
    {
        public const float PxPerM = 910f / 600f;
        public const float HarbourR = 345f / PxPerM, IronR = 222f / PxPerM, GoldenR = 132f / PxPerM;   // ≈ 227, 146, 87 m
        public const float IslandR = 300f;
        public const float WaterGateDeg = 180f, SupplyGateDeg = 90f, IronGateDeg = 180f, GoldenGateDeg = 180f;
        /// <summary>The Harbour Wall's bell tower, just east of the Water Gate (the alarm Nyx silences).</summary>
        public const float BellTowerDeg = 162f;
        /// <summary>The Mage Towers, Ring II's north-east (Vaelor breaks the ward on the Iron Gate from the nearer one).</summary>
        public const float MageTowerDeg = 49f, MageTowerR = 180f / PxPerM;

        /// <summary>A point on the island at map angle <paramref name="deg"/> and radius <paramref name="r"/> (y 0).</summary>
        public static Vector3 Polar(float r, float deg)
        {
            float a = deg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
        }

        public static Vector3 WaterGate => Polar(HarbourR, WaterGateDeg);
        public static Vector3 IronGate => Polar(IronR, IronGateDeg);
        public static Vector3 GoldenGate => Polar(GoldenR, GoldenGateDeg);
        public static Vector3 BellTower => Polar(HarbourR, BellTowerDeg);
        public static Vector3 MageTower => Polar(MageTowerR, MageTowerDeg);

        /// <summary>Which ring a point is in: 3 the gardens, 2 the garrison, 1 the city, 0 outside the walls.</summary>
        public static int RingOf(Vector3 p)
        {
            float r = new Vector2(p.x, p.z).magnitude;
            return r < GoldenR ? 3 : r < IronR ? 2 : r < HarbourR ? 1 : 0;
        }
    }
}
