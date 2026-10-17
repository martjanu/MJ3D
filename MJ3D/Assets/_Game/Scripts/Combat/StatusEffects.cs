using System;
using UnityEngine;

namespace Ashvale.Combat
{
    /// <summary>
    /// Timed crowd-control: stun (no actions), root (no movement), slow. After a stun ends the target is
    /// briefly immune to new stuns so it can't be chain-locked.
    /// </summary>
    public class StatusEffects : MonoBehaviour
    {
        [Tooltip("Seconds of stun immunity after a stun ends.")]
        [SerializeField, Range(0f, 3f)] float stunImmunity = 1f;

        float stunUntil, rootUntil, slowUntil, stunImmuneUntil;
        float slowFactor = 1f;

        public bool IsStunned => Time.time < stunUntil;
        public bool IsRooted => IsStunned || Time.time < rootUntil;
        public float SpeedMultiplier => Time.time < slowUntil ? slowFactor : 1f;

        /// <summary>Raised when an action in progress should be cancelled (stun).</summary>
        public event Action Interrupted;

        public void ApplyStun(float seconds)
        {
            if (seconds <= 0f || Time.time < stunImmuneUntil) return;
            stunUntil = Mathf.Max(stunUntil, Time.time + seconds);
            stunImmuneUntil = stunUntil + stunImmunity;
            Interrupted?.Invoke();
        }

        public void ApplyRoot(float seconds)
        {
            if (seconds > 0f) rootUntil = Mathf.Max(rootUntil, Time.time + seconds);
        }

        public void ApplySlow(float factor, float seconds)
        {
            if (seconds <= 0f) return;
            slowFactor = Mathf.Clamp(factor, 0.1f, 1f);
            slowUntil = Mathf.Max(slowUntil, Time.time + seconds);
        }

        public void ClearAll() { stunUntil = rootUntil = slowUntil = stunImmuneUntil = 0f; slowFactor = 1f; }

        void OnDisable() => ClearAll();
    }
}
