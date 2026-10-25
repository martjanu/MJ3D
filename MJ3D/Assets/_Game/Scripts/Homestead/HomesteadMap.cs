using UnityEngine;

namespace Ashvale.Homestead
{
    /// <summary>
    /// Chapter 0's clearing in the forest, in metres from the house door. One place for every position the builder
    /// and the tutorial share: the house and its yard, the cellar under the yard, the stable and the horse meadow,
    /// the pond and its pier, the fire pit, the wolf den and the road out to Ashvale.
    /// </summary>
    public static class HomesteadMap
    {
        /// <summary>The clearing: the forest closes in past this radius, and a hidden ring keeps the hero inside it.</summary>
        public const float ClearingRadius = 52f, ForestOuter = 115f;

        // ---- the house (door on the south side, -z) and the fenced yard round it
        public static readonly Vector3 House = Vector3.zero;
        public const float HouseW = 9f, HouseD = 7f, HouseH = 3.4f, WallT = 0.3f;
        public static readonly Vector3 Door = new Vector3(0f, 0f, -HouseD / 2f);
        public static readonly Rect Yard = Rect.MinMaxRect(-11f, -10f, 11f, 9f);
        public static readonly Vector3 YardGate = new Vector3(2.5f, 0f, -10f);
        public static readonly Vector3 Bed = new Vector3(-2.6f, 0f, 2.0f), Pantry = new Vector3(3.0f, 0f, 2.6f), Stove = new Vector3(3.2f, 0f, 0.2f), Table = new Vector3(0f, 0f, 0.4f);
        public static readonly Vector3 Hatch = new Vector3(-7f, 0f, 2f);
        /// <summary>The cellar: a small room reached through the hatch. It is built out in the forest (the camera can't look
        /// through the ground plane into a room dug under the yard); the hatch and the ladder teleport, the lighting goes dark there.</summary>
        public static readonly Vector3 Cellar = new Vector3(-7f, 0f, 95f);
        public const float CellarW = 5f, CellarD = 6f, CellarH = 2.6f;
        public static readonly Vector3 CellarLadder = Cellar + new Vector3(0f, 0f, -2.2f), CellarChest = Cellar + new Vector3(0f, 0f, 2.3f);
        public static readonly Vector3 Well = new Vector3(5.5f, 0f, -6f), Woodpile = new Vector3(-8f, 0f, -6f), Dummy = new Vector3(8f, 0f, 4.5f), Garden = new Vector3(-7.5f, 0f, 7f);
        public static readonly Vector3 Cart = new Vector3(7f, 0f, -14f);

        // ---- the stable and the horse meadow to the north-east
        public static readonly Vector3 Stable = new Vector3(26f, 0f, 24f);
        public const float StableW = 9f, StableD = 10f, StableH = 4.2f, StableYaw = 225f;
        public static readonly Rect Meadow = Rect.MinMaxRect(30f, 0f, 50f, 20f);
        public static readonly Vector3 MeadowGate = new Vector3(30f, 0f, 8f), Trough = new Vector3(47f, 0f, 16f), Horse = new Vector3(40f, 0f, 9f);
        public static readonly Vector3 Harness = Stable + new Vector3(0f, 0f, 2.5f);

        // ---- the pond, the pier and the fire pit to the south-west
        public static readonly Vector3 Pond = new Vector3(-30f, 0f, -28f);
        public const float PondRadius = 12f;
        public static readonly Vector3 PierRoot = new Vector3(-21.5f, 0f, -19.5f), PierEnd = new Vector3(-26f, 0f, -24f);
        public static readonly Vector3 FirePit = new Vector3(-15f, 0f, -15f);
        public static readonly Vector3 AppleTree = new Vector3(-15f, 0f, 11f), BerryBush = new Vector3(-19f, 0f, 3f);

        // ---- the wolves and the road
        public static readonly Vector3 WolfDen = new Vector3(42f, 0f, -38f);
        public static readonly Vector3 RoadOut = new Vector3(14f, 0f, -22f), RoadBend = new Vector3(30f, 0f, -36f), RoadForest = new Vector3(60f, 0f, -70f);
        public static readonly Vector3 FallenLog = new Vector3(44f, 0f, -50f);

        public static bool InYard(Vector3 p) => Yard.Contains(new Vector2(p.x, p.z));
        public static bool InMeadow(Vector3 p) => Meadow.Contains(new Vector2(p.x, p.z));
        public static bool InCellar(Vector3 p) { Vector3 d = p - Cellar; d.y = 0f; return d.sqrMagnitude < 8f * 8f; }
    }
}
