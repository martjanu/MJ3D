using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// A <see cref="GroundGrowth"/>'s plant list kept in its own asset instead of the scene file (Chapter XI's jungle:
    /// 70,000 plants a region would otherwise keep the scene past the repository's size limit). Same layout as
    /// <see cref="GroundGrowth.plants"/>.
    /// </summary>
    public class GrowthPlants : ScriptableObject
    {
        public float[] plants = new float[0];
    }
}
