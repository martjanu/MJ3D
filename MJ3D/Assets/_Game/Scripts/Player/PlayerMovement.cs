using Ashvale.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Player
{
    /// <summary>
    /// Diablo-style movement: press or hold the right mouse button and the hero walks toward the
    /// cursor along the NavMesh. Enemies/interactables under the cursor are reported through
    /// <see cref="OnTargetClicked"/> so combat and interaction systems can take over.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [Tooltip("How often the destination is refreshed while the button is held (seconds).")]
        [SerializeField, Range(0.02f, 0.5f)] float repathInterval = 0.08f;
        [Tooltip("Max distance of the mouse pick ray.")]
        [SerializeField, Min(10f)] float pickDistance = 200f;
        [SerializeField] ClickMarker clickMarker;

        public NavMeshAgent Agent { get; private set; }

        /// <summary>When false, mouse movement input is ignored (dialogue, menus, casting...).</summary>
        public bool AcceptInput { get; set; } = true;

        /// <summary>Movement blocked by crowd control (root/stun). Separate from AcceptInput (menus, death).</summary>
        public bool Rooted
        {
            get => rooted;
            set { if (value && !rooted) Stop(); rooted = value; }
        }

        /// <summary>Agent speed before slows and modifiers.</summary>
        public float BaseSpeed { get; private set; }

        /// <summary>Raised when the right button is pressed on something that is not ground.</summary>
        public event System.Action<Collider> OnTargetClicked;

        /// <summary>Raised when the right button is pressed on walkable ground.</summary>
        public event System.Action<Vector3> OnGroundClicked;

        bool rooted;

        public bool HasArrived =>
            !Agent.pathPending && Agent.remainingDistance <= Agent.stoppingDistance &&
            (!Agent.hasPath || Agent.velocity.sqrMagnitude < 0.01f);

        float nextRepath;

        void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            BaseSpeed = Agent.speed;
            if (cam == null) cam = Camera.main;
        }

        void Update()
        {
            if (!AcceptInput || rooted || cam == null) return;

            bool pressed = GameInput.MovePressed;
            if (!pressed && !(GameInput.MoveHeld && Time.time >= nextRepath)) return;
            nextRepath = Time.time + repathInterval;

            var ray = GameInput.MouseRay(cam);
            // a step of the lighthouse spiral: up if it's above you, down if below
            if (pressed && World.StairWay.HandleClick(GetComponent<Hero>(), ray)) return;
            var target = CursorPick.Target(ray, pickDistance);   // forgiving: near misses on enemies/corpses/NPCs count
            if (target != null)
            {
                if (pressed) OnTargetClicked?.Invoke(target);
                return;
            }
            if (!PickGround(ray, pickDistance, out var hit, transform.position.y))
                return;
            // indoors, a floor below the one you're on (seen past the stairwell) isn't somewhere a click takes you
            if (hit.point.y < transform.position.y - Interaction.PlayerInteraction.MaxRise && Interaction.PlayerInteraction.InsideBuilding(transform.position))
                return;


            // the rule: a click is a short walk. If the only way there is a long way round (the far bank of a river,
            // the other side of a wall) the click is refused rather than sending you across half the town
            if (!ClickReachable(hit.point, out var refusal))
            {
                if (pressed) { Stop(); UIMessageEvent.Show(refusal, new Color(1f, 0.75f, 0.55f)); }
                return;
            }
            if (pressed) OnGroundClicked?.Invoke(hit.point);
            if (MoveTo(hit.point) && pressed && clickMarker != null)
                clickMarker.Show(hit.point);
        }

        /// <summary>A click is refused when the route is a big detour: more than <see cref="DetourFactor"/> × the straight
        /// distance and more than <see cref="DetourSlack"/> m longer than it — or when there is no way there at all.</summary>
        public const float DetourFactor = 2f, DetourSlack = 15f;
        public static bool IsBigDetour(float pathLength, float straight) => pathLength > straight * DetourFactor && pathLength - straight > DetourSlack;
        static NavMeshPath clickPath;
        public bool ClickReachable(Vector3 point, out string refusal)
        {
            refusal = null;
            if (!Agent.enabled || !Agent.isOnNavMesh) return true;   // nothing to judge with: let MoveTo decide
            if (!NavMesh.SamplePosition(point, out var navHit, 2f, NavMesh.AllAreas)) return true;
            if (clickPath == null) clickPath = new NavMeshPath();
            var from = Agent.nextPosition;
            // a straight walk there: nothing to work out (the usual case while the button is held and he follows the cursor)
            if (!NavMesh.Raycast(from, navHit.position, out _, NavMesh.AllAreas)) return true;
            // the same question about the same spot from the same place, asked again within a moment: the same answer. With
            // the button held on somewhere he can't get to (the far side of the Cleft's bar), the whole of a big region's
            // NavMesh was searched a dozen times a second: the game stuttered whenever he walked there (the user, 2026-11-10)
            if (Time.unscaledTime - askedAt < 0.5f && (navHit.position - askedPoint).sqrMagnitude < 1f && (from - askedFrom).sqrMagnitude < 1f)
            { refusal = askedRefusal; return askedRefusal == null; }
            bool ok = Judge(from, navHit.position, out refusal);
            askedAt = Time.unscaledTime; askedPoint = navHit.position; askedFrom = from; askedRefusal = refusal;
            return ok;
        }

        static float askedAt = -99f;
        static Vector3 askedPoint, askedFrom;
        static string askedRefusal;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetAsked() { askedAt = -99f; askedRefusal = null; }

        static bool Judge(Vector3 from, Vector3 to, out string refusal)
        {
            refusal = null;
            var navHit = new NavMeshHit { position = to };
            if (!NavMesh.CalculatePath(from, navHit.position, NavMesh.AllAreas, clickPath) || clickPath.corners.Length == 0) { refusal = "You can't get there from here."; return false; }
            var corners = clickPath.corners;
            float len = 0f; for (int i = 1; i < corners.Length; i++) len += Vector3.Distance(corners[i - 1], corners[i]);
            var end = corners[corners.Length - 1];
            if (clickPath.status != NavMeshPathStatus.PathComplete && Vector3.Distance(end, navHit.position) > 2f) { refusal = "You can't get there from here."; return false; }
            var d = navHit.position - from; d.y = 0f; float straight = d.magnitude;
            if (IsBigDetour(len, straight)) { refusal = "Too far round — find a closer way across."; return false; }
            return true;
        }

        static readonly RaycastHit[] groundHits = new RaycastHit[16];

        /// <summary>
        /// The ground under the cursor that the player can actually see. Invisible helper surfaces — the ramps hidden
        /// under a ship's stairs, a floor hidden while you're in the room below it — are looked through, so a click on
        /// the deck or floor you're standing on doesn't send you up the stairs. (If nothing visible is hit, the first
        /// surface counts. A hidden surface at the height you're standing on is fine: it's your own floor.)
        /// </summary>
        public static bool PickGround(Ray ray, float distance, out RaycastHit best, float standingY = float.NaN)
        {
            int n = Physics.RaycastNonAlloc(ray, groundHits, distance, Layers.GroundMask, QueryTriggerInteraction.Ignore);
            best = default;
            if (n <= 0) return false;
            System.Array.Sort(groundHits, 0, n, HitOrder);
            for (int i = 0; i < n; i++)
                if (Seen(groundHits[i].collider) || (!float.IsNaN(standingY) && Mathf.Abs(groundHits[i].point.y - standingY) < 1.0f)) { best = groundHits[i]; return true; }
            best = groundHits[0];
            return true;
        }

        static readonly System.Collections.Generic.IComparer<RaycastHit> HitOrder =
            System.Collections.Generic.Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));

        /// <summary>Is this surface something you can see (no renderer at all — terrain and the like — counts as seen)?</summary>
        static bool Seen(Collider c)
        {
            if (c == null) return false;
            if (c.name.Contains("Hidden")) return false;
            var r = c.GetComponent<Renderer>();
            return r == null || (r.enabled && r.gameObject.activeInHierarchy);
        }

        /// <summary>Walk to a world point (snapped to the NavMesh). Returns false if not possible.</summary>
        public bool MoveTo(Vector3 point)
        {
            if (rooted || !Agent.enabled || !Agent.isOnNavMesh) return false;
            if (!NavMesh.SamplePosition(point, out var navHit, 2f, NavMesh.AllAreas)) return false;
            Agent.isStopped = false;
            return Agent.SetDestination(navHit.position);
        }

        public void Stop()
        {
            if (!Agent.enabled || !Agent.isOnNavMesh) return;
            Agent.isStopped = true;
            Agent.ResetPath();
        }

        /// <summary>Teleport (spawning, stairs, teleport scrolls).</summary>
        public void Warp(Vector3 position)
        {
            Agent.Warp(position);
            Agent.ResetPath();
        }
    }
}
