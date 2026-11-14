using Ashvale.AI;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// A Wildwood animal (wolf, bear, boar, snake, spider; the deer, which only runs): it goes for whoever living is nearest within its range, the
    /// hero or a hunter (design: "wolves and the bear attack everyone, hunters included, and you can use that"). On a
    /// hunter it sets its <see cref="EnemyAI.AltTarget"/>; the hunter fights back at it (<see cref="HunterSenses"/>).
    /// Animals never raise the search level.
    /// </summary>
    [RequireComponent(typeof(EnemyAI))]
    public class WildAnimal : MonoBehaviour
    {
        /// <summary>Game (an animal with no aggro range: the deer) bolts when the hero is this near.</summary>
        public const float ShyWithin = 9f;

        EnemyAI ai;
        float next, nextFlee;

        void Awake() { ai = GetComponent<EnemyAI>(); next = Random.value * 0.5f; }

        void Update()
        {
            if (ai == null || ai.IsDead || Time.time < next) return;
            next = Time.time + 0.5f + Random.value * 0.12f;   // (not all of them in the same frame)
            // the fen fire: every animal runs from it and attacks nothing
            var fire = FenFire.Current;
            if (fire != null && FenFire.Burning && fire.Threatens(transform.position, HunterSenses.FleeFireWithin, out Vector3 flame))
            {
                ai.AltTarget = null;
                if (ai.IsAggro) ai.GiveUp();
                if (Time.time >= nextFlee && TryGetComponent(out HunterPatrol pat)) { nextFlee = Time.time + 2f; pat.FleeFrom(flame, 6f); }
                return;
            }
            float range = ai.Definition != null ? ai.Definition.aggroRange : 10f;
            var hero = Hero.Current;
            if (range <= 0f)
            {
                // game (the deer): it goes for nobody, and bolts from the hero when he comes near
                if (hero != null && hero.IsAlive && !ai.IsAggro && Time.time >= nextFlee
                    && (hero.transform.position - transform.position).sqrMagnitude < ShyWithin * ShyWithin && TryGetComponent(out HunterPatrol shy))
                { nextFlee = Time.time + 2f; shy.FleeFrom(hero.transform.position, 5f); }
                return;
            }
            float best = range * range;
            Combat.Damageable pick = null;
            bool heroNearest = false;
            if (hero != null && hero.IsAlive && HidingPlace.Inside == null && !EelDoor.HeroInside)   // (lying in a hiding place he's nobody's prey)
            {
                float d = (hero.transform.position - transform.position).sqrMagnitude;
                if (d < best) { best = d; heroNearest = true; }
            }
            foreach (var h in HunterSenses.All)
            {
                // (the distance first: with 180 people about, asking each what he is cost more than everything else it does)
                if (h == null) continue;
                float d = (h.transform.position - transform.position).sqrMagnitude;
                if (d >= best || h.Animal || h.IsBody || h.Ai == null || h.Ai.IsDead) continue;
                best = d; pick = h.Ai.Damageable; heroNearest = false;
            }
            if (heroNearest) { if (ai.AltTarget != null) ai.AltTarget = null; return; }   // the AI's own sight takes the hero
            if (pick == null) return;
            if (ai.AltTarget != pick) ai.AltTarget = pick;
            ai.Notice(false);
        }
    }
}
