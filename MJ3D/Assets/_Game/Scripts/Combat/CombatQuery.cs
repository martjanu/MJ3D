using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Combat
{
    /// <summary>Allocation-free area queries that return each <see cref="Damageable"/> once.</summary>
    public static class CombatQuery
    {
        static readonly Collider[] buffer = new Collider[64];
        static readonly List<Damageable> results = new List<Damageable>(32);
        static readonly HashSet<Damageable> seen = new HashSet<Damageable>();

        /// <summary>
        /// Living damageables inside a sphere. The returned list is reused: copy it if you need to keep it.
        /// </summary>
        public static List<Damageable> InSphere(Vector3 center, float radius, int layerMask, Damageable exclude = null)
        {
            results.Clear(); seen.Clear();
            int count = Physics.OverlapSphereNonAlloc(center, radius, buffer, layerMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var d = buffer[i].GetComponentInParent<Damageable>();
                if (d == null || d == exclude || !d.IsAlive || !seen.Add(d)) continue;
                results.Add(d);
            }
            return results;
        }

        /// <summary>Closest living damageable to a point within a radius, skipping the given set.</summary>
        public static Damageable Closest(Vector3 point, float radius, int layerMask, HashSet<Damageable> skip = null)
        {
            var list = InSphere(point, radius, layerMask);
            Damageable best = null; float bestSq = float.MaxValue;
            for (int i = 0; i < list.Count; i++)
            {
                if (skip != null && skip.Contains(list[i])) continue;
                float sq = (list[i].transform.position - point).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = list[i]; }
            }
            return best;
        }

        /// <summary>True if nothing on the wall layer blocks the line between two points.</summary>
        public static bool HasLineOfSight(Vector3 from, Vector3 to, int wallMask)
        {
            return !Physics.Linecast(from + Vector3.up * 1.2f, to + Vector3.up * 1.2f, wallMask, QueryTriggerInteraction.Ignore);
        }
    }
}
