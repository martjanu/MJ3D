using System.Collections;
using Ashvale.AI;
using Ashvale.Combat;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Old Mordecai Venn, rank A, the ancient ice mage (Ruler's Day, the quarter-final). He keeps his distance: come
    /// close and he blinks away, leaving a patch of frost that slows. Icefall: a pale ring under the hero, then ice
    /// crashes down and roots them; an Ice Lance follows down a line from him (step off the line). Frost Floor: a wide
    /// ring round the hero that slows. Ice Armour (his support skill, below 40 %): blue frost on his robe; it soaks
    /// up blows and slows anyone who hits him. Faster at 66 % and 33 % health. Every move has a tell.
    /// </summary>
    public class MordecaiSkills : EnemySkillSet
    {
        static readonly Color Frost = new Color(0.6f, 0.85f, 1f), Lance = new Color(0.8f, 0.95f, 1f), Armour = new Color(0.45f, 0.7f, 1f);
        protected override float FirstDelay => 1.5f;
        float armourReadyAt, armourUntil, nextBlink;
        int phase = 1;

        float Pace => phase == 1 ? 1f : phase == 2 ? 0.85f : 0.7f;
        float HealthRatio => ai.Damageable.Health.Ratio;

        protected override void Start()
        {
            base.Start();
            ai.Damageable.Damaged += OnDamaged;
        }

        void OnDestroy() { if (ai != null) ai.Damageable.Damaged -= OnDamaged; }

        void OnDamaged(DamageResult r, DamageInfo info)
        {
            if (ai == null || r.final <= 0f || Time.time >= armourUntil) return;
            ai.Damageable.Heal(r.final * 0.6f);
            if (hero != null && info.source != null && info.source == hero.gameObject && hero.Status != null) hero.Status.ApplySlow(0.55f, 1.5f);
            VFX.SpellVfx.Burst(transform.position + Vector3.up * 1.2f, 0.6f, Armour);
        }

        protected override IEnumerator Pick(float distance)
        {
            UpdatePhase();
            if (HealthRatio < 0.4f && Time.time >= armourReadyAt) { armourReadyAt = Time.time + 25f; nextSkill = Time.time + 1.5f; return IceArmour(); }
            if (distance < 5f && Time.time >= nextBlink) { nextBlink = Time.time + 6f * Pace; nextSkill = Time.time + 1.2f; return Blink(); }
            if (distance < 16f && Random.value < 0.6f) { nextSkill = Time.time + Random.Range(4f, 5.5f) * Pace; return IcefallThenLance(); }
            if (distance < 14f) { nextSkill = Time.time + Random.Range(3.5f, 5f) * Pace; return FrostFloor(); }
            return null;
        }

        void UpdatePhase()
        {
            int p = HealthRatio <= 0.33f ? 3 : HealthRatio <= 0.66f ? 2 : 1;
            if (p == phase) return;
            phase = p;
            DuelController.Say(phase == 2 ? "Hm. You have more fire in you than I thought." : "Then winter, child. All of it.");
        }

        /// <summary>He steps back through the air: gone, and back eight paces away, with frost where he stood.</summary>
        IEnumerator Blink()
        {
            Vector3 was = transform.position;
            VFX.SpellVfx.Burst(was + Vector3.up, 1.2f, Frost);
            yield return Wait(0.2f);
            Vector3 away = transform.position - hero.transform.position; away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = -transform.forward;
            Vector3 to = Keep(transform.position + away.normalized * 8f);
            if (ai.Agent != null && ai.Agent.enabled && ai.Agent.isOnNavMesh) ai.Agent.Warp(to); else transform.position = to;
            VFX.SpellVfx.Burst(to + Vector3.up, 1f, Frost);
            StartCoroutine(FrostPatch(was, 2.4f, 3.5f));
        }

        /// <summary>Icefall roots the hero; the Ice Lance follows down the line from him.</summary>
        IEnumerator IcefallThenLance()
        {
            Vector3 at = hero.transform.position;
            Face(ToHero);
            BossTelegraphs.Circle(at, 1.7f, 0.9f * Pace + 0.2f, Frost);
            yield return Wait(0.9f * Pace + 0.2f);
            VFX.SpellVfx.Burst(at + Vector3.up * 0.5f, 1.8f, Frost);
            bool rooted = false;
            if (HeroWithin(at, 1.7f))
            {
                var info = Hit(ai.Definition.attackDamage * 0.7f, DamageType.Ice); info.rootSeconds = 1.6f;
                hero.Damageable.ApplyDamage(info); rooted = true;
            }
            yield return Wait(0.2f);
            Vector3 dir = ToHero.normalized; Face(dir);
            float tell = rooted ? 0.7f : 0.55f * Pace + 0.15f;
            BossTelegraphs.Strip(transform.position, dir, 16f, 1.1f, tell, Lance);
            yield return Wait(tell);
            ArrowFrom(transform.position + Vector3.up * 1.3f + dir * 0.7f, dir, ai.Definition.attackDamage * 2.0f, 26f, 17f, Lance, 0.6f, DamageType.Ice);
            yield return Wait(0.4f);
        }

        IEnumerator FrostFloor()
        {
            Vector3 at = hero.transform.position;
            BossTelegraphs.Circle(at, 4f, 0.7f * Pace + 0.2f, Frost * 0.8f);
            yield return Wait(0.7f * Pace + 0.2f);
            yield return FrostPatch(at, 4f, 3f);
        }

        /// <summary>Frost on the sand: anyone standing in it is slowed while it lasts.</summary>
        IEnumerator FrostPatch(Vector3 at, float radius, float seconds)
        {
            BossTelegraphs.Patch(at, radius, Frost * 0.6f, seconds);
            for (float t = 0f; t < seconds; t += 0.2f)
            {
                if (hero != null && hero.Status != null && HeroWithin(at, radius)) hero.Status.ApplySlow(0.5f, 0.4f);
                yield return Wait(0.2f);
            }
        }

        IEnumerator IceArmour()
        {
            DuelController.Say("Winter keeps what it holds.");
            armourUntil = Time.time + 6f;
            for (float t = 0f; t < 6f; t += 0.4f)
            {
                VFX.SpellVfx.Burst(transform.position + Vector3.up * 1.1f, 1f, Armour);
                yield return Wait(0.4f);
            }
        }

        /// <summary>Kept on the arena's sand and on the NavMesh.</summary>
        static Vector3 Keep(Vector3 at)
        {
            Vector3 c = Duels.ArenaCenter; Vector3 off = at - c; off.y = 0f;
            if (off.magnitude > 7.5f) at = c + off.normalized * 7.5f;
            return UnityEngine.AI.NavMesh.SamplePosition(at + Vector3.up, out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : at;
        }
    }
}
