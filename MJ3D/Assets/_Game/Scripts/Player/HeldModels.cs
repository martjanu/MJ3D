using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>Kit models used for held gear (Resources/HeldModels).</summary>
    [CreateAssetMenu(fileName = "HeldModels", menuName = "Ashvale/Held Models")]
    public class HeldModels : ScriptableObject
    {
        public GameObject sword, spear, shieldRound, shieldRect, lantern;
        /// <summary>The KayKit two-handed stance (the first frame of 2H_Melee_Idle, baked by bone name so it fits every
        /// V-rig body whatever its rig is called): laid over the arms while a two-hander is held (<see cref="TwoHandPose"/>).</summary>
        public string[] twoHandBones;
        public Quaternion[] twoHandRotations;
        static HeldModels cached;
        public static HeldModels Get() => cached != null ? cached : (cached = Resources.Load<HeldModels>("HeldModels"));
    }

}
