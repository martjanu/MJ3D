using UnityEngine;

namespace Ashvale.Core
{
    /// <summary>
    /// Layer indices and masks used by gameplay queries. Masks are built once and cached.
    /// (LayerMask.GetMask already returns a bitmask; NameToLayer returns an index.)
    /// </summary>
    public static class Layers
    {
        public static readonly int Ground = LayerMask.NameToLayer("Ground");
        public static readonly int Wall = LayerMask.NameToLayer("Wall");
        public static readonly int Player = LayerMask.NameToLayer("Player");
        public static readonly int Enemy = LayerMask.NameToLayer("Enemy");
        public static readonly int Interactable = LayerMask.NameToLayer("Interactable");
        public static readonly int Corpse = LayerMask.NameToLayer("Corpse");
        public static readonly int Projectile = LayerMask.NameToLayer("Projectile");
        public static readonly int Trigger = LayerMask.NameToLayer("Trigger");

        public static readonly int GroundMask = LayerMask.GetMask("Ground");
        public static readonly int WallMask = LayerMask.GetMask("Wall");
        public static readonly int EnemyMask = LayerMask.GetMask("Enemy");

        /// <summary>Everything the mouse cursor can point at in the world.</summary>
        public static readonly int PickMask = LayerMask.GetMask("Ground", "Enemy", "Interactable", "Corpse");
    }
}
