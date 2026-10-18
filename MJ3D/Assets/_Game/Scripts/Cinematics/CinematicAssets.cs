using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>Asset references cutscenes need at runtime (Resources/Cinematics/CinematicAssets).</summary>
    [CreateAssetMenu(fileName = "CinematicAssets", menuName = "Ashvale/Cinematic Assets")]
    public class CinematicAssets : ScriptableObject
    {
        public Material caveWall;
        public Material caveGround;

        static CinematicAssets cached;
        public static CinematicAssets Get() => cached != null ? cached : (cached = Resources.Load<CinematicAssets>("Cinematics/CinematicAssets"));
    }
}
