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

        /// <summary>Set by a story stretch where nothing may be used (Chapter V's chase: no talking, no job board, no
        /// doors): the message to show instead, or null to let it through.</summary>
        public static System.Func<IInteractable, string> Refuse;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRefuse() => Refuse = null;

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
            // something on another floor (a crate downstairs, seen from the floor above): not reachable from here — ignore it
            // rather than walk off to that floor
            if (InsideBuilding(transform.position) && !SameFloor(transform.position, it)) { Cancel(); return; }
            pending = it;
            pendingComponent = it as Component;
            nextRepath = 0f;
        }

        public void Cancel() { pending = null; pendingComponent = null; }

        /// <summary>In a house or the lighthouse — somewhere with floors one above another.</summary>
        public static bool InsideBuilding(Vector3 p)
        {
            if (World.TowerLevels.HeroInside) return true;
            foreach (var b in World.BuildingInterior.All) if (b != null && b.HeroInside) return true;
            return false;
        }

        /// <summary>Walk to this and use it (as if it had been clicked).</summary>
        public void Begin(IInteractable it)
        {
            if (it == null || !it.CanInteract) { Cancel(); return; }
            pending = it; pendingComponent = it as Component; nextRepath = 0f;
        }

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
                string no = Refuse != null ? Refuse(target) : null;
                if (no != null) { Core.UIMessageEvent.Warn(no); return; }
                if (TryGetComponent(out CharacterAnimator anim)) anim.UseThing(target);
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
