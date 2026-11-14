using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// Chapter VII's title backdrop (backlog 67), shared by its builder and the title: where the camera is and looks,
    /// the road's line, the night's fog and the sky behind it. The camera rides low over the great road itself
    /// (<see cref="Height"/>), between the trees, looking along it toward the Greyspine (the user, 2026-11-13: "closer to
    /// the ground, from up there the quality is rubbish"; it had hung 40 m over the forest, looking 20° down).
    /// </summary>
    public static class WildwoodTitleView
    {
        /// <summary>How high over the road the camera rides, how far ahead along the road it looks, and how much above
        /// its own height that point is (a little: the mountains stand over the road's end).</summary>
        public const float Height = 5f, Ahead = 45f, LookRise = 1.2f, StartZ = -110f;
        /// <summary>Turned this much left of the road's line (degrees), so the road and its end sit in the middle of the
        /// part of the screen the menu leaves free, not at the menu's edge.</summary>
        public const float Turn = -15f;
        public static Vector3 Eye => At(StartZ);
        public static Vector3 Look => LookFrom(StartZ);
        public const float FieldOfView = 62f;

        /// <summary>Where the road is across at depth <paramref name="z"/> (its winding line).</summary>
        public static float RoadX(float z) => Mathf.Sin(z * 0.009f) * 9f + Mathf.Sin(z * 0.023f + 1.3f) * 4f;
        static Vector3 At(float z) => new Vector3(RoadX(z), Height, z);
        static Vector3 LookFrom(float z) => At(z) + Quaternion.Euler(0f, Turn, 0f) * (new Vector3(RoadX(z + Ahead), Height + LookRise, z + Ahead) - At(z));
        /// <summary>The camera drifts on over the forest toward the mountains (the user, 2026-11-10: "the title's camera
        /// must move a little, through the forest to the mountains"): this fast (m/s), this far, easing to a stop at the
        /// end of the near forest, the Greyspine by then filling more of the sky. Some ten minutes of travel.</summary>
        public const float DriftSpeed = 1.5f, DriftLength = 900f;

        /// <summary>Where the camera is and what it looks at after <paramref name="seconds"/> on the title: on along the
        /// road, over its middle, turning with it.</summary>
        public static void Drift(float seconds, out Vector3 eye, out Vector3 look)
        {
            // constant speed, then the last 60 m ease out (never past the end)
            float d = Mathf.Max(0f, seconds) * DriftSpeed, slow = 60f;
            if (d > DriftLength - slow) d = DriftLength - slow * Mathf.Exp(-(d - (DriftLength - slow)) / slow);
            float z = StartZ + d;
            eye = At(z);
            look = LookFrom(z);
        }
        /// <summary>The sky the stars come from (the night HDRI is blended in by the hour).</summary>
        public const string Sky = "kloofendal_48d_partly_cloudy_puresky_2k";
        public const float FogStart = 70f, FogEnd = 3600f;
        public static readonly Color Fog = new Color(0.035f, 0.05f, 0.085f);

        /// <summary>The great road's line from under the camera toward the mountains, winding gently.</summary>
        public static Vector3[] Road()
        {
            var pts = new Vector3[28];
            for (int i = 0; i < pts.Length; i++)
            {
                float z = -150f + i * 50f;
                pts[i] = new Vector3(RoadX(z), 0f, z);
            }
            return pts;
        }
    }
}
