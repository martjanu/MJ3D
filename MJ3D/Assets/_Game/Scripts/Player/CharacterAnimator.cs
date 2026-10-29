using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Player
{
    /// <summary>
    /// Drives a Kenney mini-character Animator (Speed / Attack / Die / Revive / Interact) from the
    /// NavMeshAgent and the owner's combat events. Works for the hero, villagers and humanoid enemies.
    /// </summary>
    public class CharacterAnimator : MonoBehaviour
    {
        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int AttackId = Animator.StringToHash("Attack");
        static readonly int DieId = Animator.StringToHash("Die");
        static readonly int ReviveId = Animator.StringToHash("Revive");
        static readonly int InteractId = Animator.StringToHash("Interact");

        Animator animator;
        NavMeshAgent agent;
        Hero hero;
        PlayerCombat combat;
        AI.EnemyAI enemy;
        bool wasDead;
        float lastPos;
        Vector3 prevPosition;
        Transform prevParent;

        public Animator Animator => animator;

        void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            agent = GetComponent<NavMeshAgent>();
            hero = GetComponent<Hero>();
            combat = GetComponent<PlayerCombat>();
            enemy = GetComponent<AI.EnemyAI>();
            prevParent = transform.parent;
            prevPosition = prevParent != null ? prevParent.InverseTransformPoint(transform.position) : transform.position;
        }

        void OnEnable()
        {
            if (hero != null) { hero.Died += OnDied; hero.Revived += OnRevived; }
            if (combat != null) combat.Swung += OnSwung;
            if (enemy != null) { enemy.Damageable.Died += OnDied; enemy.WindUpStarted += OnSwung; }
        }

        void OnDisable()
        {
            if (hero != null) { hero.Died -= OnDied; hero.Revived -= OnRevived; }
            if (combat != null) combat.Swung -= OnSwung;
            if (enemy != null) { enemy.Damageable.Died -= OnDied; enemy.WindUpStarted -= OnSwung; }
        }

        public void Bind(Animator a) => animator = a;

        void Update()
        {
            if (animator == null) return;
            float speed;
            if (agent != null && agent.enabled && agent.isOnNavMesh) { speed = agent.velocity.magnitude; prevParent = transform.parent; prevPosition = prevParent != null ? prevParent.InverseTransformPoint(transform.position) : transform.position; }
            else
            {
                // measured against whatever carries it (an actor standing on a ship that sails on is standing still)
                var par = transform.parent;
                Vector3 now = par != null ? par.InverseTransformPoint(transform.position) : transform.position;
                if (par != prevParent) { prevParent = par; prevPosition = now; }
                Vector3 moved = now - prevPosition;
                if (par != null) moved = par.TransformVector(moved);
                speed = moved.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
                prevPosition = now;
            }
            animator.SetFloat(SpeedId, speed);
        }

        void OnSwung() { if (animator != null) animator.SetTrigger(AttackId); }
        public void Interact() { if (animator != null) animator.SetTrigger(InteractId); }
        /// <summary>Knocked out (Chapter VII): down as if dead, still alive; <see cref="GetUp"/> brings him back up.</summary>
        public void KnockDown() { if (animator != null) { animator.ResetTrigger(ReviveId); animator.SetTrigger(DieId); } }
        public void GetUp() { if (animator != null) { animator.ResetTrigger(DieId); animator.SetTrigger(ReviveId); } }

        void OnDied()
        {
            if (animator == null) return;
            wasDead = true;
            animator.SetTrigger(DieId);
        }

        void OnRevived()
        {
            if (animator == null || !wasDead) return;
            wasDead = false;
            animator.SetTrigger(ReviveId);
        }
    }
}
