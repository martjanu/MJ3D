using System.Collections;
using Ashvale.AI;
using Ashvale.Combat;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Sir Otto Grell, rank A, the shield knight of the High Ward (Ruler's Day, round 1). His shield is up and
    /// blocks blows from the front: most of a weapon hit from in front of him is turned aside (go round him, or use
    /// spells), and a hit on the shield can earn a quick counter-cut. Shield bash: a short blue ring in front of him,
    /// a stun, then a heavy overhead blow in a red circle. Charge: a long strip, then he runs down it shield-first.
    /// Bulwark (his support skill, below 40 %): the shield glows gold and he takes almost nothing for a few seconds.
    /// Faster at 66 % and 33 % health. Every move has a tell.
    /// </summary>
    public class OttoSkills : EnemySkillSet
    {
        static readonly Color Shield = new Color(0.55f, 0.75f, 1f), Heavy = new Color(1f, 0.45f, 0.3f), Gold = new Color(1f, 0.85f, 0.35f);
        protected override float FirstDelay => 2.2f;
        float bulwarkReadyAt, bulwarkUntil, nextCounter;
        int phase = 1;

        float Pace => phase == 1 ? 1f : phase == 2 ? 0.85f : 0.7f;
        float HealthRatio => ai.Damageable.Health.Ratio;

        protected override void Start()
        {
            base.Start();
            ai.Damageable.Damaged += OnDamaged;
        }

        void OnDestroy() { if (ai != null) ai.Damageable.Damaged -= OnDamaged; }

        /// <summary>The shield: a weapon blow from in front of him is mostly turned aside (given back as health);
        /// in Bulwark almost everything is.</summary>
        void OnDamaged(DamageResult r, DamageInfo info)
        {
            if (ai == null || r.final <= 0f) return;
            if (Time.time < bulwarkUntil) { ai.Damageable.Heal(r.final * 0.85f); VFX.SpellVfx.Burst(transform.position + Vector3.up * 1.2f, 0.6f, Gold); return; }
            if (info.type != DamageType.Physical || info.source == null) return;
            Vector3 from = info.source.transform.position - transform.position; from.y = 0f;
            if (from.sqrMagnitude < 0.01f || Vector3.Dot(transform.forward, from.normalized) < 0.35f) return;   // from the side or behind: it lands
            ai.Damageable.Heal(r.final * 0.75f);
            VFX.SpellVfx.Burst(transform.position + Vector3.up * 1.2f + transform.forward * 0.6f, 0.5f, Shield);
            Audio.AudioDirector.Play(Audio.SfxKind.HitPhysical, 0.8f, 1.4f, transform.position);
            if (Time.time >= nextCounter && hero != null && HeroWithin(transform.position, 2.6f)) { nextCounter = Time.time + 3f; StartCoroutine(Counter()); }
        }

        protected override IEnumerator Pick(float distance)
        {
            UpdatePhase();
            if (HealthRatio < 0.4f && Time.time >= bulwarkReadyAt) { bulwarkReadyAt = Time.time + 26f; nextSkill = Time.time + 3f; return Bulwark(); }
            if (distance > 5f && distance < 14f) { nextSkill = Time.time + Random.Range(4.5f, 6f) * Pace; return Charge(); }
            if (distance <= 2.8f) { nextSkill = Time.time + Random.Range(3.5f, 5f) * Pace; return BashThenOverhead(); }
            return null;
        }

        void UpdatePhase()
        {
            int p = HealthRatio <= 0.33f ? 3 : HealthRatio <= 0.66f ? 2 : 1;
            if (p == phase) return;
            phase = p;
            DuelController.Say(phase == 2 ? "You found the edge of my shield. There are not many who do." : "Very well! The High Ward does not yield to a rank A from nowhere!");
        }

        /// <summary>A blow caught on the shield: a quick cut back.</summary>
        IEnumerator Counter()
        {
            yield return Wait(0.15f);
            if (ai == null || hero == null) yield break;
            Vector3 dir = ToHero.normalized; Face(dir);
            BossTelegraphs.Circle(transform.position + dir * 1.1f, 1.1f, 0.3f, Shield);
            yield return Wait(0.3f);
            if (HeroWithin(transform.position + dir * 1.1f, 1.2f)) hero.Damageable.ApplyDamage(Hit(ai.Definition.attackDamage * 0.9f, DamageType.Physical));
        }

        IEnumerator BashThenOverhead()
        {
            Vector3 dir = ToHero.normalized; Face(dir);
            BossTelegraphs.Circle(transform.position + dir * 1.2f, 1.2f, 0.4f * Pace + 0.15f, Shield);
            yield return Wait(0.4f * Pace + 0.15f);
            bool stunned = false;
            if (HeroWithin(transform.position + dir * 1.2f, 1.3f))
            {
                var bash = Hit(ai.Definition.attackDamage * 0.5f, DamageType.Physical); bash.stunSeconds = 0.9f; bash.knockback = 1.5f;
                hero.Damageable.ApplyDamage(bash); stunned = true;
            }
            yield return Wait(0.15f);
            dir = ToHero.normalized; Face(dir);
            Vector3 at = transform.position + dir * 1.6f;
            BossTelegraphs.Circle(at, 1.5f, stunned ? 0.55f : 0.75f * Pace, Heavy);
            yield return Wait(stunned ? 0.55f : 0.75f * Pace);
            if (HeroWithin(at, 1.5f)) hero.Damageable.ApplyDamage(Hit(ai.Definition.attackDamage * 2.2f, DamageType.Physical));
            yield return Wait(0.5f);
        }

        IEnumerator Charge()
        {
            Vector3 dir = ToHero.normalized; Face(dir);
            float length = Mathf.Min(12f, ToHero.magnitude + 2f);
            BossTelegraphs.Strip(transform.position, dir, length, 1.6f, 0.65f * Pace + 0.15f, Shield);
            DuelController.Say("For the High Ward!");
            yield return Wait(0.65f * Pace + 0.15f);
            bool hit = false; float moved = 0f, speed = length / 0.6f;
            while (moved < length)
            {
                float step = Mathf.Min(speed * Time.deltaTime, length - moved);
                Slide(dir * step); moved += step;
                if (!hit && HeroWithin(transform.position, 1.4f))
                {
                    hit = true;
                    var info = Hit(ai.Definition.attackDamage * 1.4f, DamageType.Physical); info.knockback = 4f; info.stunSeconds = 0.4f;
                    hero.Damageable.ApplyDamage(info);
                }
                yield return null;
            }
            yield return Wait(0.6f);   // a moment to punish him after a charge
        }

        /// <summary>Bulwark: the shield blazes gold and he takes almost nothing for four seconds. Walk away from it.</summary>
        IEnumerator Bulwark()
        {
            DuelController.Say("Bulwark!");
            bulwarkUntil = Time.time + 4f;
            for (float t = 0f; t < 4f; t += 0.25f)
            {
                VFX.SpellVfx.Burst(transform.position + Vector3.up * 1.1f, 1.1f, Gold);
                yield return Wait(0.25f);
            }
        }
    }
}
