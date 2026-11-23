using System.Collections;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The crystal golem's moves (Chapter VIII; the user, 2026-11-19: "the golem is like any monster now, it has no skills
    /// and no ranged attacks, you just kill it; it must have some changing behaviour"). Every move is telegraphed on the
    /// ground first. Three moods, by the health it has left:
    /// <list type="bullet">
    /// <item>whole (over 60 %): a two-fisted <b>crystal slam</b> round itself when he's close, and <b>shard spikes</b>
    /// bursting up under him from afar (one ring, then two);</item>
    /// <item>cracked (60 % to 25 %): it roars, the violet light in it flares and its gas breath spreads wider; it adds a
    /// <b>charge</b> across the hall, and the spikes come three at a time, one where he's heading;</item>
    /// <item>breaking (under 25 %): everything faster; after each slam a ring of shards flies out (step out of the ring).</item>
    /// </list>
    /// </summary>
    public class GolemSkills : EnemySkillSet
    {
        public const float CrackedAt = 0.6f, BreakingAt = 0.25f;
        static readonly Color Violet = new Color(0.7f, 0.35f, 1f), Pale = new Color(0.85f, 0.75f, 1f);

        float nextSlam, nextSpikes, nextCharge;
        int mood;   // 0 whole, 1 cracked, 2 breaking

        protected override bool Unstoppable => true;
        protected override float FirstDelay => 2f;

        /// <summary>Its mood for this much health left (0 whole, 1 cracked, 2 breaking).</summary>
        public static int MoodFor(float ratio) => ratio <= BreakingAt ? 2 : ratio <= CrackedAt ? 1 : 0;

        protected override void Start()
        {
            base.Start();
            nextSlam = Time.time + 1.5f; nextSpikes = Time.time + 3f; nextCharge = Time.time + 6f;
        }

        float Speed => mood == 2 ? 0.6f : mood == 1 ? 0.8f : 1f;   // cooldown multiplier

        protected override IEnumerator Pick(float d)
        {
            var hp = ai.Damageable.Health;
            int m = MoodFor(hp.Max > 0f ? hp.Current / hp.Max : 1f);
            if (m > mood) { mood = m; nextSkill = Time.time + 2.2f; return Crack(); }
            if (d <= 5f && Time.time >= nextSlam) { nextSlam = Time.time + 6f * Speed; nextSkill = Time.time + 1.6f * Speed; return Slam(); }
            if (mood >= 1 && d >= 6f && d <= 16f && Time.time >= nextCharge) { nextCharge = Time.time + 10f * Speed; nextSkill = Time.time + 1.8f * Speed; return Charge(); }
            if (d >= 4f && d <= 22f && Time.time >= nextSpikes) { nextSpikes = Time.time + 7f * Speed; nextSkill = Time.time + 1.4f * Speed; return Spikes(); }
            return null;
        }

        /// <summary>A mood darker: it stands and roars, the crystal flares, its breath spreads.</summary>
        IEnumerator Crack()
        {
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 1f, mood == 2 ? 0.55f : 0.7f, transform.position);
            Audio.AudioDirector.Play(Audio.SfxKind.Collapse, 0.6f, 1.4f, transform.position);
            CombatFx.Burst(transform.position + Vector3.up * 1.5f, 3.5f, Violet, 0.8f);
            UIMessageEvent.Warn(mood == 2 ? "The golem's chest splits wide. Violet light pours out of it. It's breaking, and it's angry!"
                                          : "Crystal cracks across the golem's back with a sound like ice. Its light flares, and its breath spreads.");
            var breath = GetComponentInChildren<GasPocket>();
            if (breath != null) breath.radius = MineIncident.GolemGasRadius * (mood == 2 ? 1.6f : 1.3f);
            float t = 0f;
            while (t < 1.6f) { t += Time.deltaTime; yield return null; }
        }

        /// <summary>Both fists into the ground: a ring round it, then a blow and a shove.</summary>
        IEnumerator Slam()
        {
            Face(ToHero);
            float r = mood == 2 ? 5f : 4.2f, warn = mood == 2 ? 0.8f : 1f;
            BossTelegraphs.Circle(transform.position, r, warn, Violet);
            float t = 0f;
            while (t < warn) { t += Time.deltaTime; yield return null; }
            Audio.AudioDirector.Play(Audio.SfxKind.Rumble, 1f, 0.8f, transform.position);
            CombatFx.Burst(transform.position, r, Pale, 0.6f);
            if (HeroWithin(transform.position, r))
            {
                var info = Hit(ai.Definition.attackDamage * 1.8f, DamageType.Physical);
                info.knockback = 4f;
                hero.Damageable.ApplyDamage(info);
            }
            if (mood == 2) StartCoroutine(ShardRing(transform.position, r));
            t = 0f;
            while (t < 0.5f) { t += Time.deltaTime; yield return null; }
        }

        /// <summary>After a breaking slam: shards fly out in a ring beyond the slam (stand close, or well clear).</summary>
        IEnumerator ShardRing(Vector3 at, float inner)
        {
            float outer = inner + 3.5f;
            BossTelegraphs.Circle(at, outer, 0.7f, Pale);
            float t = 0f;
            while (t < 0.7f) { t += Time.deltaTime; yield return null; }
            if (OwnerGone) yield break;
            CombatFx.Burst(at, outer, Violet, 0.5f);
            Vector3 p = hero.transform.position - at; p.y = 0f;
            if (p.magnitude > inner && p.magnitude <= outer && hero.IsAlive)
                hero.Damageable.ApplyDamage(Hit(ai.Definition.attackDamage * 1.1f, DamageType.Spirit));
        }

        /// <summary>Crystal spikes up through the floor where he stands (and, cracked, where he's going).</summary>
        IEnumerator Spikes()
        {
            Face(ToHero);
            Audio.AudioDirector.Play(Audio.SfxKind.Rumble, 0.7f, 1.3f, transform.position);
            int n = mood == 0 ? 1 : mood == 1 ? 3 : 4;
            var at = new Vector3[n];
            Vector3 heading = hero.Movement != null && hero.Movement.Agent != null ? hero.Movement.Agent.velocity : Vector3.zero; heading.y = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 off = i == 0 ? Vector3.zero : i == 1 ? heading.normalized * 3.5f : Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 3f;
                at[i] = hero.transform.position + off;
                BossTelegraphs.Circle(at[i], 2f, 1.1f, Violet);
            }
            float t = 0f;
            while (t < 1.1f) { t += Time.deltaTime; yield return null; }
            Audio.AudioDirector.Play(Audio.SfxKind.TrapSpikes, 1f, 0.75f, at[0]);
            bool hit = false;
            foreach (var p in at)
            {
                CombatFx.Burst(p + Vector3.up * 0.4f, 2f, Violet, 0.45f);
                if (!hit && HeroWithin(p, 2f)) { hit = true; hero.Damageable.ApplyDamage(Hit(ai.Definition.attackDamage * 1.3f, DamageType.Spirit)); }
            }
        }

        /// <summary>Head down across the hall: a strip on the floor, then it comes like a rockslide.</summary>
        IEnumerator Charge()
        {
            Vector3 dir = ToHero.normalized;
            Face(dir);
            float length = Mathf.Min(16f, ToHero.magnitude + 3f);
            Vector3 from = transform.position;
            BossTelegraphs.Strip(from, dir, length, 3f, 0.9f, Violet);
            Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.8f, 0.8f, transform.position);
            float t = 0f;
            while (t < 0.9f) { t += Time.deltaTime; yield return null; }
            bool hit = false;
            float moved = 0f, speed = length / 0.6f;
            while (moved < length)
            {
                float step = Mathf.Min(speed * Time.deltaTime, length - moved);
                Slide(dir * step);
                moved += step;
                if (!hit && HeroWithin(transform.position, 2.2f))
                {
                    hit = true;
                    var info = Hit(ai.Definition.attackDamage * 2f, DamageType.Physical);
                    info.knockback = 5f;
                    hero.Damageable.ApplyDamage(info);
                }
                yield return null;
            }
            Audio.AudioDirector.Play(Audio.SfxKind.Collapse, 0.5f, 1.2f, transform.position);
            t = 0f;
            while (t < 0.8f) { t += Time.deltaTime; yield return null; }   // it staggers, a moment to hit back
        }
    }
}
