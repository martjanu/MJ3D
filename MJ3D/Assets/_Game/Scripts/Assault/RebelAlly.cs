using Ashvale.AI;
using Ashvale.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Assault
{
    /// <summary>
    /// A rebel holding the Water Gate with Ezra (design: the Water Gate leader picked in X and a handful of survivors
    /// come out of the reeds): fights the nearest of the garrison, stays near the gate, can't fall (they hold it after
    /// Ezra goes on, and their fate is told in XII).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class RebelAlly : MonoBehaviour
    {
        public Vector3 post;
        public float hold = 10f;
        NavMeshAgent agent;
        float next;

        void Awake() { agent = GetComponent<NavMeshAgent>(); agent.speed = 4f; agent.stoppingDistance = 1.6f; }

        void Update()
        {
            if (!agent.enabled || !agent.isOnNavMesh || Cinematics.Cutscene.Active) return;
            EnemyAI best = null; float bd = 14f * 14f;
            foreach (var e in EnemyAI.All)
            {
                if (e == null || e.IsDead) continue;
                float d = (e.transform.position - transform.position).sqrMagnitude;
                if (d < bd && (e.transform.position - post).sqrMagnitude < (hold + 6f) * (hold + 6f)) { bd = d; best = e; }
            }
            if (best == null) { if ((transform.position - post).sqrMagnitude > 4f) agent.SetDestination(post); return; }
            if (bd > 2.2f * 2.2f) { agent.SetDestination(best.transform.position); return; }
            if (Time.time < next) return;
            next = Time.time + 1.4f;
            var a = GetComponentInChildren<Animator>(); if (a != null) a.SetTrigger("Attack");
            best.Damageable.ApplyDamage(DamageInfo.Simple(best.Damageable.Health.Max * 0.12f, DamageType.Physical, gameObject));
            Audio.AudioDirector.Play(Audio.SfxKind.Swing, 0.4f, 1.05f, transform.position);
        }
    }
}
