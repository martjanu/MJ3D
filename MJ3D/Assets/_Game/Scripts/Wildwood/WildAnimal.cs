using Ashvale.AI;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// A Wildwood animal (wolf, bear, boar, snake, spider): it goes for whoever living is nearest within its range, the
    /// hero or a hunter (design: "wolves and the bear attack everyone, hunters included, and you can use that"). On a
    /// hunter it sets its <see cref="EnemyAI.AltTarget"/>; the hunter fights back at it (<see cref="HunterSenses"/>).
    /// Animals never raise the search level.
    /// </summary>
    [RequireComponent(typeof(EnemyAI))]
    public class WildAnimal : MonoBehaviour
    {
        EnemyAI ai;
        float next;

        void Awake() { ai = GetComponent<EnemyAI>(); next = Random.value * 0.5f; }

        void Update()
        {
            if (ai == null || ai.IsDead || Time.time < next) return;
            next = Time.time + 0.5f;
            float range = ai.Definition != null ? ai.Definition.aggroRange : 10f;
            var hero = Hero.Current;
            float best = range * range;
            Combat.Damageable pick = null;
            bool heroNearest = false;
            if (hero != null && hero.IsAlive)
            {
                float d = (hero.transform.position - transform.position).sqrMagnitude;
                if (d < best) { best = d; heroNearest = true; }
            }
            foreach (var h in HunterSenses.All)
            {
                if (h == null || h.IsBody || h.Ai == null || h.Ai.IsDead || h.GetComponent<WildAnimal>() != null) continue;
                float d = (h.transform.position - transform.position).sqrMagnitude;
                if (d < best) { best = d; pick = h.Ai.Damageable; heroNearest = false; }
            }
            if (heroNearest) { if (ai.AltTarget != null) ai.AltTarget = null; return; }   // the AI's own sight takes the hero
            if (pick == null) return;
            if (ai.AltTarget != pick) ai.AltTarget = pick;
            ai.Notice(false);
        }
    }
}
