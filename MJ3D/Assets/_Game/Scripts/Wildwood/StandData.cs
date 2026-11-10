using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// A <see cref="ForestStand"/>'s trees, bushes and rocks, kept beside the scene instead of in it: <see cref="Stride"/>
    /// floats each (x, y, z in the region's own space, yaw in degrees, scale, kind).
    /// </summary>
    public class StandData : ScriptableObject
    {
        public const int Stride = 6;
        public float[] items = new float[0];
    }
}
