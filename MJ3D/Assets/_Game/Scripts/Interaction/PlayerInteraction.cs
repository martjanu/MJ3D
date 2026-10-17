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
            if (d <= pending.InteractRange)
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
