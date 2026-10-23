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

        float stunUntil, rootUntil, slowUntil, stunImmuneUntil, poisonUntil, fearUntil;
        float slowFactor = 1f;
        float poisonPerSecond;
        GameObject poisonSource;
        Damageable damageable;
        float poisonAccumulated;

        public bool IsStunned => Time.time < stunUntil;
        public bool IsRooted => IsStunned || Time.time < rootUntil;
        /// <summary>Feared (a ghost chest): running away, beyond control — no attacks, no spells.</summary>
        public bool IsFeared => Time.time < fearUntil;
        /// <summary>Can't attack or cast: stunned or feared.</summary>
        public bool CantAct => IsStunned || IsFeared;
        public float SpeedMultiplier => Time.time < slowUntil ? slowFactor : 1f;
        public bool IsPoisoned => Time.time < poisonUntil && poisonPerSecond > 0f;
        public float PoisonSecondsLeft => Mathf.Max(0f, poisonUntil - Time.time);

        void Awake() => damageable = GetComponent<Damageable>();

        /// <summary>Damage over time. Poison never stacks: there's only ever one; a new poisoned hit refreshes its
        /// duration (and a stronger poison replaces a weaker one).</summary>
        public void ApplyPoison(float perSecond, float seconds, GameObject source)
        {
            if (perSecond <= 0f || seconds <= 0f) return;
            if (perSecond >= poisonPerSecond || !IsPoisoned) { poisonPerSecond = perSecond; poisonSource = source; }
            poisonUntil = Mathf.Max(poisonUntil, Time.time + seconds);
        }

        void Update()
        {
            if (!IsPoisoned || damageable == null || !damageable.IsAlive) { poisonAccumulated = 0f; return; }
            // One poison, one tick a second: a single readable number, however many poisoned hits landed.
            poisonAccumulated += Time.deltaTime;
            if (poisonAccumulated >= 1f)
            {
                poisonAccumulated -= 1f;
                int whole = Mathf.Max(1, Mathf.RoundToInt(poisonPerSecond));
                damageable.ApplyDamage(new DamageInfo { amount = whole, type = DamageType.Necrotic, source = poisonSource, critMultiplier = 1f, hitPoint = transform.position });
            }
        }

        /// <summary>Raised when an action in progress should be cancelled (stun).</summary>
        public event Action Interrupted;

        public void ApplyStun(float seconds)
        {
            if (seconds <= 0f || Time.time < stunImmuneUntil) return;
            stunUntil = Mathf.Max(stunUntil, Time.time + seconds);
            stunImmuneUntil = stunUntil + stunImmunity;
            Interrupted?.Invoke();
        }

        public void ApplyFear(float seconds)
        {
            if (seconds <= 0f) return;
            fearUntil = Mathf.Max(fearUntil, Time.time + seconds);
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

        public void ClearAll() { fearUntil = stunUntil = rootUntil = slowUntil = stunImmuneUntil = poisonUntil = 0f; slowFactor = 1f; poisonPerSecond = 0f; poisonAccumulated = 0f; }

        void OnDisable() => ClearAll();
    }
}
