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
    /// steps all the way to the top (or down), and is set back on the NavMesh at the other end. A click above or below
    /// on the way turns the hero round.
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
        public Vector3 InteractPoint { get { var h = Hero.Current; return h != null && !GoesUp(h) ? top : bottom; } }

        /// <summary>Set by a click on a step: up if the step was above the hero, down if below (null = by where the hero is).</summary>
        bool? nextUp;
        bool GoesUp(Hero h) => nextUp ?? Below(h);
        public bool CanInteract => climbing == null;

        public void Interact(Hero hero)
        {
            if (hero == null || climbing != null) return;
            bool up = GoesUp(hero);
            nextUp = null;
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

            // the whole flight, foot to top
            var pts = new List<Vector3> { bottom };
            pts.AddRange(path);
            pts.Add(top);
            int last = pts.Count - 1;
            int dir = up ? 1 : -1;
            int target = up ? 1 : last - 1;
            var cam = Camera.main;
            var t = hero.transform;
            while (true)
            {
                if (hero == null || !hero.IsAlive) { Finish(hero, agent, dir > 0); yield break; }
                // a click above or below you on the way: turn round and go back the way you came
                var m = UnityEngine.InputSystem.Mouse.current;
                if (m != null && (m.rightButton.wasPressedThisFrame || m.leftButton.wasPressedThisFrame) && !OverUI && cam != null)
                {
                    // a step clicked above where you are: on up; below: back down (anything else is ignored)
                    int clicked = StepUnder(GameInput.MouseRay(cam), pts);
                    int here = dir > 0 ? target - 1 : target + 1;
                    if (clicked >= 0 && clicked != here)
                    {
                        int want = clicked > here ? 1 : -1;
                        if (want != dir) { dir = want; target = Mathf.Clamp(target + dir, 0, last); }
                    }
                }
                Vector3 goal = pts[target];
                Vector3 step = Vector3.MoveTowards(t.position, goal, climbSpeed * Time.deltaTime);
                Vector3 flat = step - t.position; flat.y = 0f;
                if (flat.sqrMagnitude > 0.000001f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(flat), Time.deltaTime * 12f);
                t.position = step;
                if ((t.position - goal).sqrMagnitude <= 0.0004f)
                {
                    if (target == last || target == 0) { Finish(hero, agent, target == last); yield break; }
                    target += dir;
                }
                yield return null;
            }
        }

        static bool OverUI => UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();

        List<Vector3> Steps() { var l = new List<Vector3> { bottom }; l.AddRange(path); l.Add(top); return l; }

        /// <summary>The step under the cursor (index in foot→top order), the first one along the ray that you can see; -1 if none.</summary>
        int StepUnder(Ray ray, List<Vector3> pts)
        {
            var tower = FindFirstObjectByType<TowerLevels>();
            int best = -1; float bestT = float.MaxValue;
            // a step behind a floor or a wall can't be what you clicked: only steps in front of the first surface the
            // ray meets count (the steps themselves have no colliders, so a visible step always comes first)
            float surface = FirstSurface(ray);
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 p = pts[i] + Vector3.up * 0.2f;
                if (tower != null && tower.Hides(pts[i].y)) continue;   // steps on a floor that's hidden can't be what you clicked
                float along = Vector3.Dot(p - ray.origin, ray.direction);
                if (along < 0f || along > surface + 0.35f) continue;
                float off = Vector3.Cross(ray.direction, p - ray.origin).magnitude;
                if (off > 1.3f) continue;
                if (along < bestT) { bestT = along; best = i; }
            }
            return best;
        }

        /// <summary>
        /// Distance to the first thing the ray really meets: visible geometry, or an invisible floor no higher than
        /// the hero stands (hidden walls facing the camera and hidden upper floors are looked through).
        /// </summary>
        static float FirstSurface(Ray ray)
        {
            var hits = Physics.RaycastAll(ray, 500f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
            float heroY = Hero.Current != null ? Hero.Current.transform.position.y : float.MaxValue;
            foreach (var h in hits)
            {
                if (Hero.Current != null && h.collider.transform.IsChildOf(Hero.Current.transform)) continue;
                if (h.collider.GetComponentInParent<Npc.NpcBrain>() != null || h.collider.GetComponentInParent<AI.EnemyAI>() != null) continue;
                var r = h.collider.GetComponent<Renderer>();
                bool seen = r != null && r.enabled;
                if (seen && h.point.y > heroY + 1.2f && h.normal.y > 0.7f && FindFirstObjectByType<TowerLevels>() is TowerLevels tl && tl.Hides(h.point.y)) seen = false;
                if (seen || (h.normal.y > 0.7f && h.point.y <= heroY + 1.2f)) return h.distance;
            }
            return float.MaxValue;
        }

        /// <summary>
        /// A click on the spiral's steps (wherever, not just its foot): the hero goes up if the step is above where they
        /// stand, down if below — walking to the foot (or the top) first if they're not on it. True if it was a step.
        /// </summary>
        public static bool HandleClick(Hero hero, Ray ray)
        {
            if (hero == null || climbing != null) return false;
            var s = Spiral;
            if (s == null) return false;
            var pts = s.Steps();
            Vector3 mid = (s.bottom + s.top) * 0.5f;
            if (new Vector2(hero.transform.position.x - mid.x, hero.transform.position.z - mid.z).magnitude > 14f) return false;
            int clicked = s.StepUnder(ray, pts);
            if (clicked < 0) return false;
            // where the hero is on the flight: the nearest step if they're on it, else the foot or the top
            int here = s.Below(hero) ? 0 : pts.Count - 1;
            if (clicked == here) return false;
            s.nextUp = clicked > here;
            var pi = hero.GetComponent<PlayerInteraction>();
            if (pi != null) pi.Begin(s);
            return true;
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
