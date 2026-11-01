using Ashvale.Core;
using Ashvale.Interaction;
using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>
    /// Forgiving mouse picking for enemies, corpses, NPCs and other interactables. An exact ray hit wins;
    /// otherwise a sphere cast of <see cref="Tolerance"/> metres around the cursor ray picks the target
    /// closest to the ray (living enemies and non-empty corpses preferred), so a near miss still counts.
    /// </summary>
    public static class CursorPick
    {
        public const float Tolerance = 0.85f;
        static readonly RaycastHit[] hits = new RaycastHit[32];
        static int targetMask;

        static int TargetMask => targetMask != 0 ? targetMask : (targetMask = LayerMask.GetMask("Enemy", "Interactable", "Corpse"));

        /// <summary>The thing under (or right next to) the cursor ray, or null when only ground is there.</summary>
        public static Collider Target(Ray ray, float maxDistance)
        {
            if (Physics.Raycast(ray, out var exact, maxDistance, Layers.PickMask, QueryTriggerInteraction.Ignore) &&
                exact.collider.gameObject.layer != Layers.Ground)
                return exact.collider;

            int n = Physics.SphereCastNonAlloc(ray, Tolerance, hits, maxDistance, TargetMask, QueryTriggerInteraction.Ignore);
            Collider best = null; float bestScore = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (c == null) continue;
                if (c.TryGetComponent(out World.Doorway door) && door.exactClickOnly) continue;   // a way out: a near miss is a click on the floor
                Vector3 centre = c.bounds.center;
                float perp = Vector3.Cross(ray.direction, centre - ray.origin).magnitude;
                float score = perp;
                var corpse = c.GetComponentInParent<Corpse>();
                if (corpse != null && corpse.IsEmpty) score += 1f;          // looted bodies last
                if (c.gameObject.layer == Layers.Enemy) score -= 0.15f;    // fighting first
                if (score < bestScore) { bestScore = score; best = c; }
            }
            return best;
        }
    }
}
