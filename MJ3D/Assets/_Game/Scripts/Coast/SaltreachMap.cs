using UnityEngine;

namespace Ashvale.Coast
{
    /// <summary>
    /// The layout of Saltreach (Chapter III), shared by the scene builder, the manager and the cutscenes.
    /// x runs along the coast (west = cove, east = lighthouse), z north toward the sea. World y 0 = the street level
    /// of the harbour; the old town climbs the slope to the south, the dune you arrive from is beyond it.
    /// </summary>
    public static class SaltreachMap
    {
        /// <summary>Height of the sea surface.</summary>
        public const float SeaLevel = -1.1f;
        /// <summary>Height of one lighthouse storey, and the lamp room's floor (three storeys up): high over the sea.</summary>
        public const float LighthouseStorey = 7f, LighthouseTop = 3f * LighthouseStorey;
        /// <summary>The quay edge: streets end here, water beyond.</summary>
        public const float QuayZ = 52f;

        /// <summary>The walled town-hall square: fountain, fire, the town hall to the north. Fishmen never get in.</summary>
        public static readonly Vector3 SquareCenter = new Vector3(0f, 0f, 6f);
        public static readonly Vector2 SquareHalf = new Vector2(19f, 15f);
        public static readonly Vector3 Fountain = new Vector3(0f, 0f, 4f);
        public static readonly Vector3 FirePit = new Vector3(8f, 0f, 0f);
        /// <summary>The town hall on the north side of the square (door facing south, onto it).</summary>
        public static readonly Vector3 TownHall = new Vector3(0f, 0f, 27f);
        public static readonly Vector2 TownHallHalf = new Vector2(8f, 6f);
        public static readonly Vector3 TentSpot = new Vector3(-3f, 0f, 28.5f);
        /// <summary>Where the hero wakes in the square.</summary>
        public static readonly Vector3 WakeSpot = new Vector3(-4f, 0f, 2f);

        /// <summary>The dune south of town where Chapter III starts, looking north at the bay.</summary>
        public static readonly Vector3 DuneCrest = new Vector3(3f, 0f, -64f);
        /// <summary>Behind the crest (cutscene only: the walkable world ends at the crest).</summary>
        public static readonly Vector3 DuneBelow = new Vector3(2f, 0f, -78f);

        public static readonly Vector3 Lighthouse = new Vector3(138f, 0f, 104f);
        public static readonly Vector3 Chapel = new Vector3(-112f, 0f, -26f);
        public static readonly Vector3 Cove = new Vector3(-172f, 0f, 60f);

        /// <summary>Piers: the walkable deck runs from the quay north to <see cref="PierEndZ"/>.</summary>
        public static readonly float[] PierX = { -48f, 22f, 76f };
        public const float PierEndZ = 76f, PierDeckY = 0.35f;

        /// <summary>Wrecks in the bay (centre, yaw, tilt).</summary>
        public static readonly Vector3 WreckA = new Vector3(-14f, 0f, 96f), WreckB = new Vector3(52f, 0f, 88f), WreckBow = new Vector3(-98f, 0f, 74f);
        /// <summary>The ship still tied at the quay (boardable).</summary>
        public static readonly Vector3 QuayShip = new Vector3(-84f, 0f, 61f);

        /// <summary>The breakwater and the lighthouse rock: fishmen never wander out there (they only follow you there).</summary>
        public static bool FishmenAvoid(Vector3 p) => p.x > 125f && p.z > 42f;

        public static bool InSquare(Vector3 p)
        {
            Vector3 d = p - SquareCenter;
            return Mathf.Abs(d.x) <= SquareHalf.x && Mathf.Abs(d.z) <= SquareHalf.y + 2f || InTownHall(p);
        }

        public static bool InTownHall(Vector3 p)
        {
            Vector3 d = p - TownHall;
            return Mathf.Abs(d.x) <= TownHallHalf.x && Mathf.Abs(d.z) <= TownHallHalf.y && p.y < 6f;
        }
    }
}
