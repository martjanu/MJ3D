using System.Collections;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Mira Vesk, the B-rank examiner (Chapter V trial "Prove It"): a quick swordswoman. Feint — a fake lunge that
    /// stops short — then the real one; hit and jump back; and Second Wind, a heal while she backs off (below 40 %,
    /// long cooldown, a green glow you can punish). Faster at 66 % and 33 % health. Every move has a tell.
    /// </summary>
    public class MiraSkills : EnemySkillSet
    {
        static readonly Color Steel = new Color(0.85f, 0.9f, 1f), Heal = new Color(0.4f, 1f, 0.5f);
        protected override float FirstDelay => 2f;
        float nextHeal, healReadyAt;
        int phase = 1;

        float Pace => phase == 1 ? 1f : phase == 2 ? 0.8f : 0.65f;
        float HealthRatio => ai.Damageable.Health.Ratio;

        protected override IEnumerator Pick(float distance)
        {
            UpdatePhase();
            if (HealthRatio < 0.4f && Time.time >= healReadyAt) { healReadyAt = Time.time + 28f; nextSkill = Time.time + 2f; return SecondWind(); }
            if (distance > 3.2f && distance < 10f) { nextSkill = Time.time + Random.Range(3.5f, 5f) * Pace; return Random.value < 0.55f ? FeintThenLunge() : Lunge(1f); }
            if (distance <= 2.4f) { nextSkill = Time.time + Random.Range(3f, 4.5f) * Pace; return HitAndJumpBack(); }
            return null;
        }

        void UpdatePhase()
        {
            int p = HealthRatio <= 0.33f ? 3 : HealthRatio <= 0.66f ? 2 : 1;
            if (p == phase) return;
            phase = p;
            DuelController.Say(phase == 2 ? "Not bad, newcomer. Now keep up." : "Alright — no more holding back!");
        }

        IEnumerator FeintThenLunge()
        {
            // the fake: the tell (a short line) and a half step, then she stops and resets
            Vector3 dir = ToHero.normalized; Face(dir);
            BossTelegraphs.Strip(transform.position, dir, 4f, 1.1f, 0.3f, Steel * 0.7f);
            for (float t = 0f; t < 0.3f; t += Time.deltaTime) { Slide(dir * 3f * Time.deltaTime); yield return null; }
            yield return Wait(0.25f);
            yield return Lunge(1.15f);
        }

        IEnumerator Lunge(float power)
        {
            Vector3 dir = ToHero.normalized; Face(dir);
            float length = Mathf.Min(9f, ToHero.magnitude + 1.5f);
            BossTelegraphs.Strip(transform.position, dir, length, 1.3f, 0.45f * Pace + 0.15f, Steel);
            yield return Wait(0.45f * Pace + 0.15f);
            bool hit = false; float moved = 0f, speed = length / 0.28f;
            while (moved < length)
            {
                float step = Mathf.Min(speed * Time.deltaTime, length - moved);
                Slide(dir * step); moved += step;
                if (!hit && HeroWithin(transform.position, 1.3f))
                {
                    hit = true;
                    var info = Hit(ai.Definition.attackDamage * 1.5f * power, DamageType.Physical); info.knockback = 2.5f;
                    hero.Damageable.ApplyDamage(info);
                }
                yield return null;
            }
            yield return Wait(0.35f);
        }

        IEnumerator HitAndJumpBack()
        {
            Vector3 dir = ToHero.normalized; Face(dir);
            BossTelegraphs.Circle(transform.position + dir * 1.2f, 1.2f, 0.35f * Pace + 0.1f, Steel);
            yield return Wait(0.35f * Pace + 0.1f);
            if (HeroWithin(transform.position + dir * 1.2f, 1.3f)) hero.Damageable.ApplyDamage(Hit(ai.Definition.attackDamage * 1.2f, DamageType.Physical));
            for (float t = 0f; t < 0.25f; t += Time.deltaTime) { Slide(-dir * 12f * Time.deltaTime); yield return null; }
        }

        /// <summary>Second Wind: she backs off and heals a fifth of her health over four seconds. Hitting her hard
        /// enough during it breaks it off.</summary>
        IEnumerator SecondWind()
        {
            DuelController.Say("Hold on — let me catch my breath. You can wait.");
            Vector3 away = -ToHero.normalized;
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) { Slide(away * 9f * Time.deltaTime); yield return null; }
            float start = ai.Damageable.Health.Current, total = ai.Damageable.Health.Max * 0.2f, healed = 0f;
            VFX.SpellVfx.Burst(transform.position + Vector3.up, 1.2f, Heal);
            for (float t = 0f; t < 4f && healed < total; t += Time.deltaTime)
            {
                if (ai.Damageable.Health.Current < start + healed - ai.Damageable.Health.Max * 0.06f) { DuelController.Say("Tch —"); yield break; }
                float h = total * Time.deltaTime / 4f; healed += h; ai.Damageable.Health.Restore(h);
                if (Random.value < 0.15f) VFX.SpellVfx.Burst(transform.position + Vector3.up * 1.2f, 0.5f, Heal);
                yield return null;
            }
        }
    }
}
