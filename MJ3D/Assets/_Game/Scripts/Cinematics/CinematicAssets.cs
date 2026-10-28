using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>Asset references cutscenes need at runtime (Resources/Cinematics/CinematicAssets).</summary>
    [CreateAssetMenu(fileName = "CinematicAssets", menuName = "Ashvale/Cinematic Assets")]
    public class CinematicAssets : ScriptableObject
    {
        public Material caveWall;
        public Material caveGround;
        /// <summary>The KayKit rig's chair-sitting loop (<see cref="SitPose"/>), and the furniture a meeting sits at.</summary>
        public AnimationClip sitChair;
        public GameObject table, bench;

        static CinematicAssets cached;
        public static CinematicAssets Get() => cached != null ? cached : (cached = Resources.Load<CinematicAssets>("Cinematics/CinematicAssets"));
    }
}
