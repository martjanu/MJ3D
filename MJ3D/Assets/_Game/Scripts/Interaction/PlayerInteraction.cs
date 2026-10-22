using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Interaction
{
    /// <summary>
    /// Right-click on a corpse/chest/NPC: walk there and use it when in range.
    /// A ground click or a new target cancels the pending interaction.
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public class PlayerInteraction : MonoBehaviour
    {
        [SerializeField, Range(0.05f, 0.5f)] float repathInterval = 0.2f;

        Hero hero;
        IInteractable pending;
        Component pendingComponent;   // for Unity null checks (destroyed objects)
        float nextRepath;

        public static float Distance(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }

        /// <summary>Reachable from here, not through a floor or ceiling (stairs, used from anywhere, are the exception).</summary>
        public static bool SameFloor(Vector3 hero, IInteractable it)
            => it.InteractRange > 50f || Mathf.Abs(it.InteractPoint.y - hero.y) < MaxRise;
        /// <summary>The most an interactable may sit above or below the hero's feet: well under one storey.</summary>
        public const float MaxRise = 2.4f;

        void Awake() => hero = GetComponent<Hero>();

        void OnEnable()
        {
            hero.Movement.OnTargetClicked += HandleTargetClicked;
            hero.Movement.OnGroundClicked += HandleGroundClicked;
        }

        void OnDisable()
        {
            hero.Movement.OnTargetClicked -= HandleTargetClicked;
            hero.Movement.OnGroundClicked -= HandleGroundClicked;
        }

        void HandleGroundClicked(Vector3 _) => Cancel();

        void HandleTargetClicked(Collider c)
        {
            var it = c.GetComponentInParent<IInteractable>();
            if (it == null || !it.CanInteract) { Cancel(); return; }
            pending = it;
            pendingComponent = it as Component;
            nextRepath = 0f;
        }

        public void Cancel() { pending = null; pendingComponent = null; }

        void Update()
        {
            if (pending == null) return;
            if (pendingComponent == null || !hero.IsAlive || !pending.CanInteract) { Cancel(); return; }

            float d = Distance(transform.position, pending.InteractPoint);
            if (d <= pending.InteractRange && SameFloor(transform.position, pending))
            {
                hero.Movement.Stop();
                var target = pending;
                Cancel();
                target.Interact(hero);
                return;
            }
            if (Time.time >= nextRepath)
            {
                nextRepath = Time.time + repathInterval;
                if (!hero.Movement.MoveTo(pending.InteractPoint)) Cancel();
            }
        }
    }
}
