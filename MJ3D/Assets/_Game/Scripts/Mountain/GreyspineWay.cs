using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The line of the way up through each of the Greyspine's regions (its x for a region-local z): a winding track from
    /// the region's south end to its north. The scene builder shapes the ground from it (Editor/GreyspineBuilder
    /// <c>Shapes()</c>), and the map of the Greyspine draws it (<see cref="UI.GreyspineMap"/>): one table for both.
    /// </summary>
    public static class GreyspineWay
    {
        /// <summary>Half a region's side, in metres.</summary>
        public const float RegionHalf = 160f;

        public struct Line { public float x, amp, freq, phase; }

        static readonly Line[] lines =
        {
            new Line { x = -10f, amp = 38f, freq = 0.016f, phase = 0.3f },   // 1 the Grey Foothills
            new Line { x = 5f, amp = 46f, freq = 0.02f, phase = 1.9f },      // 2 the High Pass
            new Line { x = -15f, amp = 20f, freq = 0.018f, phase = 0.9f },   // 3 the Snowfields
            new Line { x = 0f, amp = 30f, freq = 0.022f, phase = 2.6f },     // 4 the High Crossing
        };

        public static Line Of(int region) => lines[Mathf.Clamp(region, GreyspineStory.Foothills, GreyspineStory.Crossing) - 1];

        /// <summary>The way's x at a region-local z.</summary>
        public static float X(int region, float z) { var l = Of(region); return l.x + Mathf.Sin(z * l.freq + l.phase) * l.amp; }
    }
}
