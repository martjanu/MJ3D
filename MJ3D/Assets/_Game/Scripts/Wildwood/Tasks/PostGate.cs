using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The bar across the north end of the Cleft's bridge (region 1): chained on the far side, where its warden stands.
    /// He lifts it for his own: a hero in a road warden's cap, tabard, gloves and boots (<see cref="WildTasks.DisguisedNow"/>),
    /// walking, with nobody after him. For anyone else it stays down.
    /// </summary>
    [RequireComponent(typeof(NavMeshObstacle))]
    public class PostGate : MonoBehaviour
    {
        /// <summary>The bar itself: it swings up about its own end.</summary>
        public Transform bar;
        NavMeshObstacle block;
        float next, openUntil, lift, said;

        void Awake() { block = GetComponent<NavMeshObstacle>(); block.carving = true; }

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
            bool hunted = false;
            foreach (var h in HunterSenses.All) if (h != null && !h.IsBody && h.Ai.IsAggro) { hunted = true; break; }
            if (WildTasks.DisguisedNow && !hunted && !hero.IsRunning)
            {
                if (!open && Time.time > said)
                {
                    said = Time.time + 20f;
                    Audio.AudioDirector.Play(Audio.SfxKind.ChainRattle, 0.6f, 1.1f, transform.position);   // the chain off, then the bar
                    Audio.AudioDirector.Play(Audio.SfxKind.Creak, 0.7f, 0.9f, transform.position);
                    UIMessageEvent.Show("Gate warden: “Late for the east road, are you? Go on, then. Mind the Cleft.”", new Color(0.85f, 0.9f, 0.75f));
                }
                openUntil = Time.time + 4f;
            }
            else if (!open && Time.time > said && d.magnitude < 5f)
            {
                said = Time.time + 12f;
                UIMessageEvent.Show(hunted ? "The bar stays down. Not with the whole road shouting your name."
                                  : WildTasks.DisguisedNow ? "Gate warden: “What's the hurry? Walk up like a man with nothing to hide.”"
                                  : "The bar is down, and chained on the far side. Its warden lifts it for his own, and for nobody else.", new Color(0.9f, 0.88f, 0.75f));
            }
        }
    }
}
