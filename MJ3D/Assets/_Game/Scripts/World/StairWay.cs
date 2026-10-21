using System.Collections;
using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.World
{
    /// <summary>
    /// A staircase you click to use: from below the hero goes up, from above the hero goes down.
    /// House stairs are walked on the NavMesh (the click simply sends the hero to the other end). A long
    /// <see cref="path"/> (the lighthouse's spiral) is climbed in one go: the hero walks to the foot, then follows the
    /// steps all the way to the top (or down), and is set back on the NavMesh at the other end.
    /// </summary>
    public class StairWay : MonoBehaviour, IInteractable
    {
        [Tooltip("Where the hero stands at the foot / at the top (world, on the NavMesh).")]
        public Vector3 bottom, top;
        [Tooltip("Optional: the steps from the foot to the top (world). Set = climbed in one go, off the NavMesh.")]
        public Vector3[] path = new Vector3[0];
        public float climbSpeed = 6.5f;

        static StairWay climbing;
        public static bool Climbing => climbing != null;

        bool Scripted => path != null && path.Length >= 2;

        bool Below(Hero h) => h.transform.position.y < (bottom.y + top.y) * 0.5f;

        public float InteractRange => Scripted ? 1.5f : 500f;   // house stairs: go at once (the NavMesh walks you up)
        public Vector3 InteractPoint { get { var h = Hero.Current; return h != null && !Below(h) ? top : bottom; } }
        public bool CanInteract => climbing == null;

        public void Interact(Hero hero)
        {
            if (hero == null || climbing != null) return;
            bool up = Below(hero);
            if (!Scripted) { hero.Movement.MoveTo(up ? top : bottom); return; }
            StartCoroutine(Climb(hero, up));
        }

        IEnumerator Climb(Hero hero, bool up)
        {
            climbing = this;
            var agent = hero.GetComponent<NavMeshAgent>();
            hero.Movement.Stop();
            hero.Movement.AcceptInput = false;
            GameInput.GameplayBlocked = true;
            if (agent != null) agent.enabled = false;

            var pts = new List<Vector3> { hero.transform.position };
            if (up) pts.AddRange(path); else for (int i = path.Length - 1; i >= 0; i--) pts.Add(path[i]);
            pts.Add(up ? top : bottom);

            var t = hero.transform;
            for (int i = 1; i < pts.Count; i++)
            {
                Vector3 target = pts[i];
                while ((t.position - target).sqrMagnitude > 0.0004f)
                {
                    if (hero == null || !hero.IsAlive) { Finish(hero, agent, up); yield break; }
                    Vector3 step = Vector3.MoveTowards(t.position, target, climbSpeed * Time.deltaTime);
                    Vector3 flat = step - t.position; flat.y = 0f;
                    if (flat.sqrMagnitude > 0.000001f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(flat), Time.deltaTime * 12f);
                    t.position = step;
                    yield return null;
                }
            }
            Finish(hero, agent, up);
        }

        /// <summary>The lighthouse stair (the one climbed in one go), if this scene has one.</summary>
        public static StairWay Spiral { get { foreach (var s in FindObjectsByType<StairWay>(FindObjectsSortMode.None)) if (s.Scripted) return s; return null; } }

        /// <summary>Someone else (an NPC) goes up or down the whole flight: off the NavMesh, then set down at the other end.</summary>
        public IEnumerator CarryUp(Transform who, bool up, float speed, System.Action<bool> done = null)
        {
            var agent = who.GetComponent<NavMeshAgent>();
            if (agent != null) agent.enabled = false;
            var pts = new List<Vector3> { who.position };
            if (up) pts.AddRange(path); else for (int i = path.Length - 1; i >= 0; i--) pts.Add(path[i]);
            pts.Add(up ? top : bottom);
            for (int i = 1; i < pts.Count; i++)
            {
                while (who != null && (who.position - pts[i]).sqrMagnitude > 0.0004f)
                {
                    Vector3 step = Vector3.MoveTowards(who.position, pts[i], speed * Time.deltaTime);
                    Vector3 flat = step - who.position; flat.y = 0f;
                    if (flat.sqrMagnitude > 0.000001f) who.rotation = Quaternion.Slerp(who.rotation, Quaternion.LookRotation(flat), Time.deltaTime * 10f);
                    who.position = step;
                    yield return null;
                }
                if (who == null) { done?.Invoke(false); yield break; }
            }
            if (agent != null) { agent.enabled = true; agent.Warp(up ? top : bottom); }
            done?.Invoke(true);
        }

        void Finish(Hero hero, NavMeshAgent agent, bool up)
        {
            if (hero != null)
            {
                if (agent != null) { agent.enabled = true; agent.Warp(up ? top : bottom); }
                hero.Movement.AcceptInput = true;
            }
            GameInput.GameplayBlocked = false;
            climbing = null;
        }

        void OnDisable()
        {
            if (climbing != this) return;
            climbing = null;
            GameInput.GameplayBlocked = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => climbing = null;
    }
}
