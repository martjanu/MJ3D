using System.Collections;
using Ashvale.AI;
using Ashvale.Combat;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Rennick Hale, the city's champion, Corwin Hale's son (Ruler's Day, the final): a warrior who fights like his
    /// father, with his father's sword. War cry: a roar and a red glow; for a few seconds he's quicker and hits harder.
    /// Then the leap slam: a ring where you stand, he lands in it and stuns. Spinning cut: a ring round him, two turns.
    /// Rally (his support skill, below 45 %): a war cry that heals him a little and staggers you if you're close.
    /// He rolls out of spells (his dodge). Faster at 66 % and 33 % health. Every move has a tell.
    /// </summary>
    public class RennickSkills : EnemySkillSet
    {
        static readonly Color Rage = new Color(1f, 0.35f, 0.25f), Steel = new Color(0.9f, 0.9f, 1f), Rally = new Color(1f, 0.8f, 0.4f);
        protected override float FirstDelay => 2f;
        float rallyReadyAt, fervourUntil;
        int phase = 1;

        float Pace => (phase == 1 ? 1f : phase == 2 ? 0.85f : 0.72f) * (Time.time < fervourUntil ? 0.8f : 1f);
        float Power => Time.time < fervourUntil ? 1.3f : 1f;
        float HealthRatio => ai.Damageable.Health.Ratio;

        protected override IEnumerator Pick(float distance)
        {
            UpdatePhase();
            if (HealthRatio < 0.45f && Time.time >= rallyReadyAt) { rallyReadyAt = Time.time + 30f; nextSkill = Time.time + 2f; return RallyCry(); }
            if (distance > 4f && distance < 13f) { nextSkill = Time.time + Random.Range(4.5f, 6f) * Pace; return Time.time >= fervourUntil && Random.value < 0.6f ? WarCryThenLeap() : LeapSlam(); }
            if (distance <= 3f) { nextSkill = Time.time + Random.Range(3.5f, 5f) * Pace; return SpinningCut(); }
            return null;
        }

        void UpdatePhase()
        {
            int p = HealthRatio <= 0.33f ? 3 : HealthRatio <= 0.66f ? 2 : 1;
            if (p == phase) return;
            phase = p;
            DuelController.Say(phase == 2 ? "My father taught me this one. He said to save it for someone worth it." : "Come on, then! For the old man!");
        }

        IEnumerator WarCryThenLeap()
        {
            DuelController.Say("HALE!");
            VFX.SpellVfx.Burst(transform.position + Vector3.up * 1.3f, 1.6f, Rage);
            yield return Wait(0.5f);
            fervourUntil = Time.time + 7f;
            yield return LeapSlam();
        }

        /// <summary>A ring where the hero stands; he leaps and lands in it.</summary>
        IEnumerator LeapSlam()
        {
            Vector3 at = hero.transform.position;
            Face(at - transform.position);
            float tell = 0.75f * Pace + 0.2f;
            BossTelegraphs.Circle(at, 2f, tell, Rage);
            yield return Wait(tell * 0.5f);
            Vector3 from = transform.position;
            for (float t = 0f; t < tell * 0.5f; t += Time.deltaTime)
            {
                float k = t / (tell * 0.5f);
                Vector3 p = Vector3.Lerp(from, at, k); p.y += Mathf.Sin(k * Mathf.PI) * 2.5f;
                if (ai.Agent != null && ai.Agent.enabled) ai.Agent.enabled = false;
                transform.position = p;
                yield return null;
            }
            if (UnityEngine.AI.NavMesh.SamplePosition(at + Vector3.up, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            transform.position = at;
            if (ai.Agent != null) { ai.Agent.enabled = true; if (ai.Agent.isOnNavMesh) ai.Agent.Warp(at); }
            VFX.SpellVfx.Burst(at + Vector3.up * 0.3f, 2.2f, Rage);
            Audio.AudioDirector.Play(Audio.SfxKind.Thud, 1f, 0.8f, at);
            if (HeroWithin(at, 2f))
            {
                var info = Hit(ai.Definition.attackDamage * 1.8f * Power, DamageType.Physical); info.stunSeconds = 0.6f; info.knockback = 2f;
                hero.Damageable.ApplyDamage(info);
            }
            yield return Wait(0.45f);
        }

        /// <summary>Two turns of the blade, all round him.</summary>
        IEnumerator SpinningCut()
        {
            float tell = 0.5f * Pace + 0.15f;
            BossTelegraphs.Circle(transform.position, 2.6f, tell, Steel);
            yield return Wait(tell);
            for (int turn = 0; turn < 2; turn++)
            {
                for (float t = 0f; t < 0.3f; t += Time.deltaTime) { transform.Rotate(0f, 1200f * Time.deltaTime, 0f); yield return null; }
                if (HeroWithin(transform.position, 2.6f)) hero.Damageable.ApplyDamage(Hit(ai.Definition.attackDamage * 1.0f * Power, DamageType.Physical));
                Audio.AudioDirector.Play(Audio.SfxKind.Swing, 0.9f, 0.9f, transform.position);
            }
            yield return Wait(0.4f);
        }

        /// <summary>Rally: a war cry that heals him a little and staggers the hero if close.</summary>
        IEnumerator RallyCry()
        {
            DuelController.Say("Not yet — not in front of all of them!");
            BossTelegraphs.Circle(transform.position, 4f, 0.6f, Rally);
            yield return Wait(0.6f);
            VFX.SpellVfx.Burst(transform.position + Vector3.up * 1.2f, 2.5f, Rally);
            ai.Damageable.Heal(ai.Damageable.Health.Max * 0.1f);
            if (HeroWithin(transform.position, 4f)) { var info = Hit(ai.Definition.attackDamage * 0.3f, DamageType.Physical); info.stunSeconds = 1f; hero.Damageable.ApplyDamage(info); }
            yield return Wait(0.3f);
        }
    }
}
