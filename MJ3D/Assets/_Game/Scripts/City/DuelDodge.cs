using System.Collections.Generic;
using Ashvale.Combat;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// A duellist steps out of the way of the hero's projectiles: when one is coming at them, a roll against the dodge
    /// chance (after a short reaction delay, with a cooldown, so not everything is dodged). They learn: every hit of the
    /// same element raises the chance against it — the hero has to vary their spells (design: Duel AI 2 and 5).
    /// </summary>
    public class DuelDodge : MonoBehaviour
    {
        public float baseChance = 0.2f;
        const float Reaction = 0.3f, Cooldown = 2.2f, Look = 8f, Lane = 1.4f, LearnStep = 0.06f, LearnMax = 0.3f;

        Damageable self;
        AI.EnemyAI ai;
        float nextScan, readyAt;
        readonly Dictionary<DamageType, int> hitsBy = new Dictionary<DamageType, int>();
        readonly HashSet<Projectile> judged = new HashSet<Projectile>();

        void Awake() { self = GetComponent<Damageable>(); ai = GetComponent<AI.EnemyAI>(); }
        void OnEnable() { if (self != null) self.Damaged += OnHit; }
        void OnDisable() { if (self != null) self.Damaged -= OnHit; }

        void OnHit(DamageResult r, DamageInfo info)
        {
            hitsBy.TryGetValue(info.type, out int n);
            hitsBy[info.type] = n + 1;
        }

        float ChanceAgainst(DamageType t) => baseChance + Mathf.Min(LearnMax, (hitsBy.TryGetValue(t, out int n) ? n : 0) * LearnStep);

        void Update()
        {
            if (Time.time < nextScan || Time.time < readyAt || ai == null || ai.IsDead || ai.SkillBusy) return;
            nextScan = Time.time + 0.1f;
            foreach (var p in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                if (p == null || !p.HitsEnemies || judged.Contains(p)) continue;
                Vector3 to = transform.position - p.transform.position; to.y = 0f;
                Vector3 dir = p.transform.forward; dir.y = 0f;
                if (to.magnitude > Look || Vector3.Dot(to.normalized, dir.normalized) < 0.85f) continue;
                Vector3 lateral = to - Vector3.Project(to, dir);
                if (lateral.magnitude > Lane) continue;
                judged.Add(p);
                if (Random.value > ChanceAgainst(p.DamageType)) continue;
                readyAt = Time.time + Cooldown;
                StartCoroutine(Sidestep(Vector3.Cross(Vector3.up, dir).normalized * (Random.value < 0.5f ? -1f : 1f)));
                break;
            }
            judged.RemoveWhere(x => x == null);
        }

        System.Collections.IEnumerator Sidestep(Vector3 side)
        {
            for (float t = 0f; t < Reaction; t += Time.deltaTime) yield return null;
            ai.SkillBusy = true;
            const float dist = 2.6f, time = 0.22f;
            for (float t = 0f; t < time && ai != null && !ai.IsDead; t += Time.deltaTime)
            {
                Vector3 step = side * dist * Time.deltaTime / time;
                if (UnityEngine.AI.NavMesh.SamplePosition(transform.position + step, out var hit, 0.6f, UnityEngine.AI.NavMesh.AllAreas)) transform.position = hit.position;
                yield return null;
            }
            if (ai != null) ai.SkillBusy = false;
        }
    }
}
