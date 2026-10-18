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
            var target = CursorPick.Target(ray, pickDistance);   // forgiving: near misses on enemies/corpses/NPCs count
            if (target != null)
            {
                if (pressed) OnTargetClicked?.Invoke(target);
                return;
            }
            if (!Physics.Raycast(ray, out var hit, pickDistance, Layers.GroundMask, QueryTriggerInteraction.Ignore))
                return;


            if (pressed) OnGroundClicked?.Invoke(hit.point);
            if (MoveTo(hit.point) && pressed && clickMarker != null)
                clickMarker.Show(hit.point);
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
