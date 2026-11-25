using System.Collections;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The bar across the north end of the Cleft's bridge (region 1): chained on the far side, where its warden stands.
    /// He lifts it for his own: a hero in a road warden's cap, tabard, gloves and boots (<see cref="WildTasks.DisguisedNow"/>),
    /// walking, with nobody after him. The warden does it with his own hands (the user, 2026-11-10: "the bar must be
    /// lifted by the warden himself, not by itself"): he walks to its end, throws the chain off and heaves it up, holds it
    /// while the hero passes, lets it down and goes back to his place. For anyone else it stays down. With no warden
    /// left standing at it (dead, or out cold) the hero can lift it himself (click the bar).
    /// </summary>
    [RequireComponent(typeof(NavMeshObstacle))]
    public class PostGate : MonoBehaviour, IInteractable
    {
        /// <summary>The bar itself: it swings up about its own end.</summary>
        public Transform bar;
        NavMeshObstacle block;
        float next, openUntil, lift, said;
        bool lifting;

        /// <summary>A warden within this far of the bar is "at it" (m); he keeps it up this long after the hero is last seen
        /// wanting through (s).</summary>
        public const float WardenWithin = 16f, HoldSeconds = 5f;

        public float InteractRange => 2.6f;
        /// <summary>The bridge's side of the bar's pivot end: where a hand reaches the chain.</summary>
        public Vector3 InteractPoint => transform.TransformPoint(new Vector3(-1.2f, 0f, -1.1f));
        public bool CanInteract => Time.time >= openUntil && !lifting;

        void Awake() { block = GetComponent<NavMeshObstacle>(); block.carving = true; }

        /// <summary>The warden who keeps this bar: the nearest road warden on his feet near it (null: nobody).</summary>
        HunterSenses Warden()
        {
            HunterSenses best = null; float bd = WardenWithin * WardenWithin;
            foreach (var h in HunterSenses.All)
            {
                if (h == null || h.Kind != HunterKind.Guard || h.IsBody || h.Asleep) continue;
                Vector3 local = transform.InverseTransformPoint(h.transform.position);
                if (local.z < -0.5f) continue;   // (the two at the bridge's south end keep the post, not the bar)
                float d = (h.transform.position - transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = h; }
            }
            return best;
        }

        static bool Hunted()
        {
            foreach (var h in HunterSenses.All) if (h != null && !h.IsBody && h.Ai.IsAggro) return true;
            return false;
        }

        /// <summary>The hero's own hand on the bar: only with no warden standing at it.</summary>
        public void Interact(Hero hero)
        {
            if (hero == null || !hero.IsAlive || !CanInteract) return;
            if (Warden() != null)
            {
                UIMessageEvent.Show("Its warden is standing right there. He lifts it for his own, and for nobody else.", new Color(0.9f, 0.88f, 0.75f));
                return;
            }
            if (Hunted()) { UIMessageEvent.Warn("Not with them on your heels!"); return; }
            Audio.AudioDirector.Play(Audio.SfxKind.ChainRattle, 0.6f, 1.1f, transform.position);
            Audio.AudioDirector.Play(Audio.SfxKind.Creak, 0.7f, 0.9f, transform.position);
            UIMessageEvent.Show("Nobody at the bar. You throw the chain off its hook and heave the bar up.", new Color(0.8f, 0.9f, 1f));
            openUntil = Time.time + 20f;
        }

        void Update()
        {
            bool open = Time.time < openUntil;
            lift = Mathf.MoveTowards(lift, open ? 1f : 0f, Time.deltaTime * 1.2f);
            if (bar != null) bar.localRotation = Quaternion.Euler(0f, 0f, lift * 78f);
            if (block.enabled == open) block.enabled = !open;
            if (Time.time < next) return;
            next = Time.time + 0.25f;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive) return;
            Vector3 d = hero.transform.position - transform.position; d.y = 0f;
            if (d.magnitude > 11f) return;
            bool hunted = Hunted();
            if (WildTasks.DisguisedNow && !hunted && !hero.IsRunning)
            {
                var warden = Warden();
                if (open) { if (warden != null) openUntil = Mathf.Max(openUntil, Time.time + HoldSeconds); }   // he holds it while the hero's still coming through
                else if (!lifting && warden != null) StartCoroutine(WardenLifts(warden));
                else if (!lifting && warden == null && Time.time > said && d.magnitude < 5f)
                {
                    said = Time.time + 15f;
                    UIMessageEvent.Show("The bar is down and nobody's at it. You could lift it yourself.", new Color(0.9f, 0.88f, 0.75f));
                }
            }
            else if (!open && !lifting && Time.time > said && d.magnitude < 5f)
            {
                said = Time.time + 12f;
                UIMessageEvent.Show(hunted ? "The bar stays down. Not with the whole road shouting your name."
                                  : WildTasks.DisguisedNow ? World.HeroPronouns.Fill("Gate warden: “What's the hurry? Walk up like a {man} with nothing to hide.”")
                                  : Warden() != null ? "The bar is down, and chained on the far side. Its warden lifts it for his own, and for nobody else."
                                  : "The bar is down and nobody's at it. You could lift it yourself.", new Color(0.9f, 0.88f, 0.75f));
            }
        }

        /// <summary>The warden walks to the bar's end, lifts it, holds it, lets it down and goes back to where he stood.</summary>
        IEnumerator WardenLifts(HunterSenses warden)
        {
            lifting = true;
            Vector3 home = warden.transform.position, facing = warden.transform.forward;
            Vector3 atBar = transform.TransformPoint(new Vector3(-1.9f, 0f, 1.7f));
            if (NavMesh.SamplePosition(atBar, out var hit, 2f, NavMesh.AllAreas)) atBar = hit.position;
            UIMessageEvent.Show("Gate warden: “Late for the east road, are you? Hold on, I'll get the bar.”", new Color(0.85f, 0.9f, 0.75f));
            var pat = warden.GetComponent<HunterPatrol>();
            if (pat != null) pat.Walk(new[] { atBar, transform.position }, true);
            for (float t = 0f; t < 6f; t += Time.deltaTime)
            {
                if (warden == null || warden.IsBody || warden.Ai.IsAggro) { lifting = false; yield break; }   // something went wrong on his way
                Vector3 to = warden.transform.position - atBar; to.y = 0f;
                if (to.magnitude < 1.0f) break;
                // he's walked there step by step (his patrol alone left him standing: it stops a man to stare at whoever has
                // caught his eye, and the newcomer has)
                var agent = warden.Ai.Agent;
                if (agent != null && agent.enabled && agent.isOnNavMesh)
                {
                    agent.Move(-to.normalized * Mathf.Min(to.magnitude, 1.9f * Time.deltaTime));
                    warden.transform.rotation = Quaternion.RotateTowards(warden.transform.rotation, Quaternion.LookRotation(-to), 420f * Time.deltaTime);
                }
                yield return null;
            }
            if (warden != null)
            {
                Vector3 look = transform.position - warden.transform.position; look.y = 0f;
                if (look.sqrMagnitude > 0.01f) warden.transform.rotation = Quaternion.LookRotation(look);
                var anim = warden.GetComponentInChildren<Animator>();
                if (anim != null) anim.SetTrigger("Interact");
            }
            Audio.AudioDirector.Play(Audio.SfxKind.ChainRattle, 0.6f, 1.1f, transform.position);   // the chain off, then the bar
            yield return new WaitForSeconds(0.5f);
            Audio.AudioDirector.Play(Audio.SfxKind.Creak, 0.7f, 0.9f, transform.position);
            openUntil = Time.time + HoldSeconds + 2f;
            lifting = false;
            // he stays at the bar while it's up, lets it down, and walks back to his place
            while (Time.time < openUntil) yield return null;
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, 0.5f, 0.9f, transform.position);
            if (warden != null && !warden.IsBody && !warden.Ai.IsAggro && pat != null) pat.Walk(new[] { home, home + facing * 10f }, true);
        }
    }
}
