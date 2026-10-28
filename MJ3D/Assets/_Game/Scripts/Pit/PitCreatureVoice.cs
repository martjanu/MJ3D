using Ashvale.AI;
using Ashvale.Audio;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// A Pit creature's sounds (rat, centipede, bat): a squeak or a chitter now and then, its attack on the wind-up, its
    /// hurt and its death; a bat's wings while it flies. Added by <see cref="PitManager"/> when it spawns one.
    /// </summary>
    public class PitCreatureVoice : MonoBehaviour
    {
        PitSounds.Creature creature;
        EnemyAI ai;
        float nextIdle;
        bool dead;

        public static void Attach(EnemyAI e, PitSounds.Creature c)
        {
            var v = e.gameObject.AddComponent<PitCreatureVoice>();
            v.creature = c; v.ai = e;
            v.nextIdle = Time.time + Random.Range(1f, 4f);
            e.WindUpStarted += v.OnWindUp;
            e.Damageable.Damaged += v.OnDamaged;
            e.Damageable.Died += v.OnDied;
        }

        void OnDestroy()
        {
            if (ai == null) return;
            ai.WindUpStarted -= OnWindUp;
            if (ai.Damageable != null) { ai.Damageable.Damaged -= OnDamaged; ai.Damageable.Died -= OnDied; }
        }

        void OnWindUp() => PitSounds.CreatureSound(creature, PitSounds.Moment.Attack, transform.position);

        void OnDamaged(Combat.DamageResult r, Combat.DamageInfo info)
        {
            if (!dead && !r.killed && r.final > 0f) PitSounds.CreatureSound(creature, PitSounds.Moment.Hurt, transform.position);
        }

        void OnDied() { dead = true; PitSounds.CreatureSound(creature, PitSounds.Moment.Die, transform.position); }

        void Update()
        {
            if (dead) return;
            if (creature == PitSounds.Creature.Bat) PitSounds.BatFlying(transform.position);
            if (Time.time < nextIdle) return;
            nextIdle = Time.time + Random.Range(3f, 6f);
            PitSounds.CreatureSound(creature, PitSounds.Moment.Idle, transform.position);
        }
    }
}
