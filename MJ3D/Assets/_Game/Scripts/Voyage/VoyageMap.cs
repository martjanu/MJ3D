using Ashvale.Coast;
using UnityEngine;

namespace Ashvale.Voyage
{
    /// <summary>
    /// Where things are on the crossing. The Kittiwake lies at the origin, bow to +z, and stays put: the sea slides
    /// past her (<see cref="World.SeaSurface.Flow"/>). Points on the ship are given in the Blender coordinates of the
    /// model (see <see cref="ShipRig.B"/>): x across (+x = Unity -x), y along (bow at -y), z up (main deck at 0).
    /// </summary>
    public static class VoyageMap
    {
        public static readonly Vector3 ShipPos = new Vector3(0f, 1.0f, 0f);
        /// <summary>The model's bow (Blender -y) comes out at Unity +z: she sails toward +z, the water runs to -z.</summary>
        public const float ShipYaw = 0f;
        public const float SeaLevel = SaltreachMap.SeaLevel;
        /// <summary>How fast the water runs past her hull (m/s) while she sails.</summary>
        public const float Speed = 4.5f;

        /// <summary>Where the ghost galleon lies alongside, a long plank's length off the Kittiwake's starboard rail (world):
        /// enough black water between the hulls for something to fall into.</summary>
        public static readonly Vector3 GhostPos = new Vector3(21.5f, SaltreachMap.SeaLevel, 2.0f);
        /// <summary>Out in the fog where she first appears (world), sliding in from astern.</summary>
        public static readonly Vector3 GhostFar = new Vector3(60f, SaltreachMap.SeaLevel - 0.6f, -150f);

        // ---- Kittiwake (Blender coordinates of the model)
        public static readonly Vector3 Helm = new Vector3(0f, 36.9f, 3.0f);        // behind the wheel on the quarterdeck
        public static readonly Vector3 HelmLamp = new Vector3(0f, 34.6f, 5.6f);
        public static readonly Vector3 Bunk = new Vector3(-5.4f, 24.5f, 0f);       // the guest cabin, port side aft
        public static readonly Vector3 Galley = new Vector3(-2.6f, -30.0f, 0f);    // the stove in the forward cabin
        public static readonly Vector3 Hold = new Vector3(0.0f, -11.0f, 0f);       // the main hatch
        public static readonly Vector3 Bell = new Vector3(0f, -26.4f, 2.8f);
        public static readonly Vector3 Arrival = new Vector3(-4.0f, 10.0f, 0f);    // on the main deck by the mainmast
        public static readonly Vector3 PlankFoot = new Vector3(-7.4f, -1.0f, 0f);  // where the boarding plank lands (starboard rail)

        /// <summary>Spots where the crew stand by day (index = crew order: captain, mate, bosun, Jory, Tamsin, Wick, Hal, Bram, Pim, Nell).</summary>
        public static readonly Vector3[] DayPost =
        {
            new Vector3(0f, 36.9f, 3.0f), new Vector3(2.4f, 31.0f, 3.0f), new Vector3(1.5f, 6.0f, 0f), new Vector3(-5.6f, -14.0f, 0f),
            new Vector3(5.6f, -4.0f, 0f), new Vector3(-2.0f, -34.0f, 2.8f), new Vector3(4.6f, 14.0f, 0f), new Vector3(-5.2f, 2.0f, 0f),
            new Vector3(-2.2f, -28.6f, 0f), new Vector3(1.8f, -22.0f, 0f),
        };
        /// <summary>A second place each one drifts to now and then.</summary>
        public static readonly Vector3[] DayPost2 =
        {
            new Vector3(-2.2f, 33.0f, 3.0f), new Vector3(-3.0f, 12.0f, 0f), new Vector3(-1.5f, -8.0f, 0f), new Vector3(5.8f, -18.0f, 0f),
            new Vector3(-5.0f, -6.0f, 0f), new Vector3(3.0f, -30.0f, 2.8f), new Vector3(-4.0f, 16.0f, 0f), new Vector3(5.0f, 9.0f, 0f),
            new Vector3(2.4f, -26.4f, 0f), new Vector3(-4.0f, -2.0f, 0f),
        };
        /// <summary>The night watch walks between these (the rest sleep below).</summary>
        public static readonly Vector3[] Watch =
        {
            new Vector3(5.6f, 14.0f, 0f), new Vector3(5.8f, -16.0f, 0f), new Vector3(-5.8f, -16.0f, 0f), new Vector3(-5.6f, 14.0f, 0f),
            new Vector3(3.0f, -32.0f, 2.8f), new Vector3(-3.0f, -32.0f, 2.8f),
        };
        /// <summary>Hammocks and bunks forward, where the off-watch sleep.</summary>
        public static readonly Vector3[] Berth =
        {
            new Vector3(3.6f, -26.4f, 0f), new Vector3(-3.6f, -26.4f, 0f), new Vector3(3.0f, -28.5f, 0f), new Vector3(-3.0f, -28.5f, 0f),
            new Vector3(2.4f, -30.6f, 0f), new Vector3(-2.4f, -30.6f, 0f), new Vector3(0.0f, -27.4f, 0f), new Vector3(0.0f, -29.6f, 0f),
        };

        /// <summary>The galleon's deck (Blender coordinates of the ghost model): where her crew of fishmen wait and come from.</summary>
        public static readonly Vector3[] GhostDeck =
        {
            new Vector3(4.0f, -6.0f, 1.7f), new Vector3(2.0f, 0.0f, 1.6f), new Vector3(5.0f, 4.0f, 1.65f), new Vector3(1.0f, 8.0f, 1.7f),
            new Vector3(3.0f, -12.0f, 1.8f), new Vector3(-2.0f, -3.0f, 1.6f), new Vector3(-1.0f, 6.0f, 1.65f), new Vector3(4.5f, 11.0f, 1.75f),
        };
        /// <summary>Where the plank rests on the galleon's rail (Blender coordinates of the ghost model, port side).</summary>
        public static readonly Vector3 GhostPlankFoot = new Vector3(6.6f, 0.0f, 1.65f);
        /// <summary>The top of the galleon's stern castle, where her captain shows himself.</summary>
        public static readonly Vector3 GhostPoop = new Vector3(2.0f, 33.0f, 8.0f);
    }
}
