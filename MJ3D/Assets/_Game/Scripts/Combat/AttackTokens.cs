using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Combat
{
    /// <summary>
    /// Lives on the hero. Limits how many enemies may attack at the same time so packs feel dangerous
    /// but fair: an enemy must hold a token to start an attack and releases it after recovering.
    /// </summary>
    public class AttackTokens : MonoBehaviour
    {
        [SerializeField, Range(1, 8)] int maxMelee = 3;
        [SerializeField, Range(0, 8)] int maxRanged = 2;

        readonly HashSet<Object> melee = new HashSet<Object>();
        readonly HashSet<Object> ranged = new HashSet<Object>();

        public bool TryAcquire(Object owner, bool isRanged)
        {
            var set = isRanged ? ranged : melee;
            if (set.Contains(owner)) return true;
            if (set.Count >= (isRanged ? maxRanged : maxMelee)) return false;
            set.Add(owner);
            return true;
        }

        public void Release(Object owner)
        {
            melee.Remove(owner);
            ranged.Remove(owner);
        }

        public void ReleaseAll() { melee.Clear(); ranged.Clear(); }
    }
}
