using System.Collections;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Kael Draven, rank A, "the Unbeaten" (Chapter V, Act 2): a rogue who circles and waits for an opening.
    /// Smoke — a grey burst, he vanishes and steps out behind the hero for a backstab (move when the smoke bursts).
    /// Dagger fan — a green glint, then five poisoned knives in a fan; while the hero is poisoned he dashes in.
    /// Smoke Veil (his support skill) — hurt below 45 %, he vanishes and comes back far away to start over (long cooldown).
    /// Faster at 66 % and 33 % health. Every move has a tell.
    /// </summary>
    public class KaelSkills : EnemySkillSet
    {
        protected static readonly Color Smoke = new Color(0.6f, 0.6f, 0.66f), Venom = new Color(0.45f, 1f, 0.35f), Steel = new Color(0.85f, 0.9f, 1f);
        const float ArenaReach = 7.5f;
        protected override float FirstDelay => 1.8f;
        protected float veilReadyAt;
        protected int phase = 1;
        bool hidden;
        Renderer[] bodies;

        protected float Pace => phase == 1 ? 1f : phase == 2 ? 0.82f : 0.68f;
        protected float HealthRatio => ai.Damageable.Health.Ratio;

        protected override IEnumerator Pick(float distance)
        {
            UpdatePhase();
            if (HealthRatio < 0.45f && Time.time >= veilReadyAt) { veilReadyAt = Time.time + 24f; nextSkill = Time.time + 2.5f; return SmokeVeil(); }
            if (hero.Status != null && hero.Status.IsPoisoned && distance > 2.5f && distance < 11f) { nextSkill = Time.time + 2.6f * Pace; return Dash(); }
            if (distance > 4f && distance < 12f && Random.value < 0.6f) { nextSkill = Time.time + Random.Range(4f, 5.5f) * Pace; return DaggerFan(); }
            if (distance < 8f) { nextSkill = Time.time + Random.Range(4.5f, 6f) * Pace; return Random.value < 0.6f ? Backstab() : Circle(); }
            return null;
        }

        protected virtual void UpdatePhase()
        {
            int p = HealthRatio <= 0.33f ? 3 : HealthRatio <= 0.66f ? 2 : 1;
            if (p == phase) return;
            phase = p;
            DuelController.Say(phase == 2 ? "Ha! First blood to the newcomer. Don't get used to it." : "Fine. No more playing to the stands.");
        }

        /// <summary>He circles the hero, sideways, and waits.</summary>
        protected IEnumerator Circle()
        {
            float side = Random.value < 0.5f ? -1f : 1f;
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                Vector3 to = ToHero.normalized; Face(to);
                Slide(Vector3.Cross(Vector3.up, to) * side * 5f * Time.deltaTime);
                yield return null;
            }
        }

        /// <summary>Smoke → gone → out behind the hero → a backstab. The tell: a grey burst and a ring where he stood.</summary>
        protected IEnumerator Backstab()
        {
            VFX.SpellVfx.Burst(transform.position + Vector3.up, 1.4f, Smoke);
            BossTelegraphs.Circle(transform.position, 1.4f, 0.45f, Smoke);
            yield return Wait(0.45f);
            Hide();
            yield return Wait(0.7f * Pace);
            Vector3 behind = hero.transform.position - hero.transform.forward * 1.8f;
            Appear(behind);
            Vector3 dir = ToHero.normalized; Face(dir);
            Vector3 at = transform.position + dir * 1.1f;
            BossTelegraphs.Circle(at, 1.3f, 0.4f * Pace + 0.15f, Steel);
            yield return Wait(0.4f * Pace + 0.15f);
            if (HeroWithin(at, 1.3f)) hero.Damageable.ApplyDamage(Hit(ai.Definition.attackDamage * 1.7f, DamageType.Physical));
            yield return Wait(0.3f);
        }

        /// <summary>Five poisoned knives in a fan. The tell: a green glint and five lines on the ground.</summary>
        protected IEnumerator DaggerFan()
        {
            Vector3 dir = ToHero.normalized; Face(dir);
            float tell = 0.5f * Pace + 0.2f;
            VFX.SpellVfx.Burst(transform.position + Vector3.up * 1.2f + dir * 0.5f, 0.6f, Venom);
            for (int i = -2; i <= 2; i++) BossTelegraphs.Strip(transform.position, Rotate(dir, i * 12f), 12f, 0.5f, tell, Venom * 0.8f);
            yield return Wait(tell);
            for (int i = -2; i <= 2; i++)
            {
                var info = Hit(ai.Definition.attackDamage * 0.6f, DamageType.Physical);
                info.poisonPerSecond = ai.Definition.attackDamage * 0.3f; info.poisonSeconds = 5f;
                CombatFx.LaunchProjectile(new ProjectileSpec
                {
                    origin = transform.position + Vector3.up * 1.2f + dir * 0.7f, direction = Rotate(dir, i * 12f), speed = 18f, maxDistance = 13f,
                    radius = 0.3f, targetMask = 1 << Layers.Player, damage = info, color = Venom, visualScale = 0.35f
                });
            }
            yield return Wait(0.4f);
        }

        /// <summary>The hero is poisoned: he dashes straight in. The tell: a line to the hero.</summary>
        protected IEnumerator Dash()
        {
            Vector3 dir = ToHero.normalized; Face(dir);
            float length = Mathf.Min(10f, ToHero.magnitude + 1f);
            BossTelegraphs.Strip(transform.position, dir, length, 1.2f, 0.35f * Pace + 0.15f, Steel);
            yield return Wait(0.35f * Pace + 0.15f);
            bool hit = false; float moved = 0f, speed = length / 0.25f;
            while (moved < length)
            {
                float step = Mathf.Min(speed * Time.deltaTime, length - moved);
                Slide(dir * step); moved += step;
                if (!hit && HeroWithin(transform.position, 1.3f)) { hit = true; hero.Damageable.ApplyDamage(Hit(ai.Definition.attackDamage * 1.3f, DamageType.Physical)); }
                yield return null;
            }
            yield return Wait(0.3f);
        }

        /// <summary>Smoke Veil: he vanishes and comes back far from the hero, to start the fight over.</summary>
        protected IEnumerator SmokeVeil()
        {
            DuelController.Say("Now you see me —");
            VFX.SpellVfx.Burst(transform.position + Vector3.up, 2f, Smoke);
            yield return Wait(0.35f);
            Hide();
            yield return Wait(1.2f);
            Vector3 away = transform.position - hero.transform.position; away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
            Appear(hero.transform.position + away.normalized * 11f);
            VFX.SpellVfx.Burst(transform.position + Vector3.up, 1.2f, Smoke);
            DuelController.Say("— and now you don't. Where were we?");
        }

        protected void Hide()
        {
            if (hidden) return;
            // only what shows now: the stand-in body and helpers stay as they were
            var shown = new System.Collections.Generic.List<Renderer>();
            foreach (var r in GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; shown.Add(r); }
            bodies = shown.ToArray();
            ai.Damageable.Invulnerable = true;
            hidden = true;
        }

        /// <summary>Back into sight at a point (kept on the arena sand and on the NavMesh).</summary>
        protected void Appear(Vector3 at)
        {
            Vector3 c = Duels.ArenaCenter; Vector3 off = at - c; off.y = 0f;
            if (off.magnitude > ArenaReach) at = c + off.normalized * ArenaReach;
            if (UnityEngine.AI.NavMesh.SamplePosition(at + Vector3.up, out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            if (ai.Agent != null && ai.Agent.enabled && ai.Agent.isOnNavMesh) ai.Agent.Warp(at); else transform.position = at;
            Show();
        }

        protected void Show()
        {
            if (!hidden) return;
            if (bodies != null) foreach (var r in bodies) if (r != null) r.enabled = true;
            bodies = null;
            if (ai != null) ai.Damageable.Invulnerable = false;
            hidden = false;
        }

        protected override void Cleanup() => Show();
    }
}
