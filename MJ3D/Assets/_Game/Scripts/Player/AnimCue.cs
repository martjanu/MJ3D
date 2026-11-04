using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>
    /// Fires an animator trigger only where the controller has it, with a fallback for the older controllers (the
    /// Chapter IV rigs, the Kenney mini-figures) that lack the newer moves (2026-11-04): an unknown trigger would log a
    /// warning and do nothing. Cutscenes use this for SitFloor, LieDown, DieB, PickUp, UseItem, Chop, Dodge…
    /// </summary>
    public static class AnimCue
    {
        public static bool Has(Animator a, string parameter)
        {
            if (a == null || a.runtimeAnimatorController == null) return false;
            foreach (var p in a.parameters) if (p.name == parameter) return true;
            return false;
        }

        /// <summary>Trigger <paramref name="trigger"/>, or <paramref name="fallback"/> when the controller lacks it.</summary>
        public static void Fire(Animator a, string trigger, string fallback = null)
        {
            if (a == null) return;
            if (Has(a, trigger)) a.SetTrigger(trigger);
            else if (!string.IsNullOrEmpty(fallback) && Has(a, fallback)) a.SetTrigger(fallback);
        }

        /// <summary>Same, on the animator under an actor.</summary>
        public static void Fire(Transform actor, string trigger, string fallback = null)
        {
            if (actor != null) Fire(actor.GetComponentInChildren<Animator>(), trigger, fallback);
        }
    }
}
