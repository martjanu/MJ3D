using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>Materials for dressing the galleon's hold (set by the Chapter IV builder).</summary>
    [CreateAssetMenu(fileName = "ShipHoldLook", menuName = "Ashvale/Ship Hold Look")]
    public class ShipHoldLook : ScriptableObject
    {
        public Material darkWood, wood, iron, rope, sack, linen, brass, water, lanternGlass, salt;
    }
}
