using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// Chapter VII's title backdrop (backlog 67), shared by its builder and the title: where the fixed camera stands and
    /// looks (high over the forest, about 20° down the great road, the Greyspine on the horizon), the road's line, the
    /// night's fog and the sky behind it. The camera is turned a little left, so the road and its vanishing point sit in
    /// the middle of the part of the screen the menu leaves free; the wide lens keeps the horizon in view at this tilt.
    /// </summary>
    public static class WildwoodTitleView
    {
        public static readonly Vector3 Eye = new Vector3(14f, 40f, -110f);
        public static readonly Vector3 Look = Eye + Quaternion.Euler(20f, -20f, 0f) * Vector3.forward * 100f;
        public const float FieldOfView = 62f;
        /// <summary>The camera drifts on over the forest toward the mountains (the user, 2026-11-10: "the title's camera
        /// must move a little, through the forest to the mountains"): this fast (m/s), this far, easing to a stop at the
        /// end of the near forest, the Greyspine by then filling more of the sky. Some ten minutes of travel.</summary>
        public const float DriftSpeed = 1.5f, DriftLength = 900f;

        /// <summary>Where the camera is and what it looks at after <paramref name="seconds"/> on the title: straight on
        /// along the road's line, the same tilt, swaying a little with the road under it.</summary>
        public static void Drift(float seconds, out Vector3 eye, out Vector3 look)
        {
            // constant speed, then the last 60 m ease out (never past the end)
            float d = Mathf.Max(0f, seconds) * DriftSpeed, slow = 60f;
            if (d > DriftLength - slow) d = DriftLength - slow * Mathf.Exp(-(d - (DriftLength - slow)) / slow);
            float z = Eye.z + d;
            float sway = Mathf.Sin(z * 0.009f) * 9f + Mathf.Sin(z * 0.023f + 1.3f) * 4f;      // the road's own line (Road)
            float sway0 = Mathf.Sin(Eye.z * 0.009f) * 9f + Mathf.Sin(Eye.z * 0.023f + 1.3f) * 4f;
            eye = new Vector3(Eye.x + (sway - sway0) * 0.6f, Eye.y, z);
            look = eye + (Look - Eye);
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
                pts[i] = new Vector3(Mathf.Sin(z * 0.009f) * 9f + Mathf.Sin(z * 0.023f + 1.3f) * 4f, 0f, z);
            }
            return pts;
        }
    }
}
