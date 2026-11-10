using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// One of the Wildwood's regions (1 the road … 4 the old forest, 5 the hidden hamlet): a root in the scene with its own
    /// baked NavMesh. Only the hero's region is active (<see cref="WildwoodManager"/>); regions only go forward.
    /// </summary>
    public class WildwoodRegion : MonoBehaviour
    {
        [Range(1, 5)] public int index = 1;
        /// <summary>Where the hero stands when the region begins (and its story save is made).</summary>
        public Transform start;
        /// <summary>The way the hero first faces there.</summary>
        public float startYaw;
        /// <summary>Always foggy (the marsh).</summary>
        public bool fog;
        /// <summary>The region's hills (the rebuild of 2026-11-10); none on the old flat floors (the hamlet, Chapter IX).</summary>
        public Terrain terrain;
    }
}
