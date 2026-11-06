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

        /// <summary>Put <paramref name="actor"/> straight into the last frame of <paramref name="state"/> (a body already
        /// lying where it fell when the scene opens), or fire <paramref name="fallback"/> when the controller has no such state.</summary>
        public static void Pose(Transform actor, string state, string fallback = null)
        {
            var a = actor != null ? actor.GetComponentInChildren<Animator>() : null;
            if (a == null || a.runtimeAnimatorController == null) return;
            // rebound first: an actor spawned this frame has an animator that would otherwise start in its idle
            if (a.HasState(0, Animator.StringToHash(state))) { a.Rebind(); a.Play(state, 0, 1f); a.Update(0f); }
            else Fire(a, fallback);
        }

        /// <summary>Whether the animator under <paramref name="actor"/> has the state <paramref name="state"/>.</summary>
        public static bool HasState(Transform actor, string state)
        {
            var a = actor != null ? actor.GetComponentInChildren<Animator>() : null;
            return a != null && a.runtimeAnimatorController != null && a.HasState(0, Animator.StringToHash(state));
        }

        /// <summary>True when the animator stands in its plain idle (not walking, sitting, lying or in a scripted move).</summary>
        public static bool Idle(Animator a)
        {
            if (a == null || a.runtimeAnimatorController == null || a.IsInTransition(0)) return false;
            return a.GetCurrentAnimatorStateInfo(0).IsName("Idle");
        }
    }
}
