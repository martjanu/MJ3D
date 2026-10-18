using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>Kit models used for held gear (Resources/HeldModels).</summary>
    [CreateAssetMenu(fileName = "HeldModels", menuName = "Ashvale/Held Models")]
    public class HeldModels : ScriptableObject
    {
        public GameObject sword, spear, shieldRound, shieldRect, lantern;
        static HeldModels cached;
        public static HeldModels Get() => cached != null ? cached : (cached = Resources.Load<HeldModels>("HeldModels"));
    }

}
