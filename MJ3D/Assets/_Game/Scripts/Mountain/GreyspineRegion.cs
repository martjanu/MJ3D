using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// One of the Greyspine's regions (1 the foothills … 4 the high crossing): a root in the scene with its own terrain,
    /// baked NavMesh and <see cref="MountainClimate"/>. Only the hero's region is active (<see cref="GreyspineManager"/>).
    /// Unlike the Wildwood the way runs both ways: <see cref="RegionPass"/>es lead up and back down.
    /// </summary>
    public class GreyspineRegion : MonoBehaviour
    {
        [Range(1, 4)] public int index = 1;
        /// <summary>Where he arrives: [0] coming up from below (or the chapter's start), [1] coming back down from above;
        /// the Snowfields also [2] out of the mine's mouth, [3] out of the lake below the waterfall
        /// (the Foothills' own [3] since 2026-11-24).</summary>
        public Transform[] entries = new Transform[2];
        public float[] entryYaws = new float[2];
    }
}
