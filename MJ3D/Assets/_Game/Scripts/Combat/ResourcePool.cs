using System;
using UnityEngine;

namespace Ashvale.Combat
{
    /// <summary>A refilling value with a maximum: HP, mana, stamina. Plain C#, testable.</summary>
    public class ResourcePool
    {
        public float Current { get; private set; }
        public float Max { get; private set; }
        public float RegenPerSecond { get; set; }
        public float Ratio => Max > 0f ? Current / Max : 0f;
        public bool IsEmpty => Current <= 0f;
        /// <summary>False for health (the dead don't regenerate); true for mana and stamina.</summary>
        public bool RegenWhenEmpty { get; set; } = true;

        /// <summary>(current, max)</summary>
        public event Action<float, float> Changed;

        public ResourcePool(float max, float regenPerSecond = 0f)
        {
            Max = Mathf.Max(1f, max);
            Current = Max;
            RegenPerSecond = regenPerSecond;
        }

        public void SetMax(float max, bool keepRatio = true)
        {
            float ratio = Ratio;
            Max = Mathf.Max(1f, max);
            Current = keepRatio ? Max * ratio : Mathf.Min(Current, Max);
            Changed?.Invoke(Current, Max);
        }

        public bool CanSpend(float amount) => Current >= amount;

        /// <summary>Spend if enough is available. Returns false (and spends nothing) otherwise.</summary>
        public bool Spend(float amount)
        {
            if (amount <= 0f) return true;
            if (Current < amount) return false;
            Current -= amount;
            Changed?.Invoke(Current, Max);
            return true;
        }

        /// <summary>Remove up to <paramref name="amount"/>; returns how much was actually removed.</summary>
        public float Drain(float amount)
        {
            if (amount <= 0f || Current <= 0f) return 0f;
            float applied = Mathf.Min(Current, amount);
            Current -= applied;
            Changed?.Invoke(Current, Max);
            return applied;
        }

        /// <summary>Add up to the maximum; returns how much was actually added.</summary>
        public float Restore(float amount)
        {
            if (amount <= 0f || Current >= Max) return 0f;
            float applied = Mathf.Min(Max - Current, amount);
            Current += applied;
            Changed?.Invoke(Current, Max);
            return applied;
        }

        public void Fill() { Current = Max; Changed?.Invoke(Current, Max); }

        /// <summary>Set the current value directly (loading a save).</summary>
        public void SetCurrent(float value) { Current = Mathf.Clamp(value, 0f, Max); Changed?.Invoke(Current, Max); }

        public void Tick(float deltaTime, float regenMultiplier = 1f)
        {
            if (RegenPerSecond > 0f && Current < Max && (Current > 0f || RegenWhenEmpty))
                Restore(RegenPerSecond * regenMultiplier * deltaTime);
        }
    }
}
