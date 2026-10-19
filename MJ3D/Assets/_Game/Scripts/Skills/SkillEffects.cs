using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Skills
{
    /// <summary>Executes a skill's effect once its cast time has finished.</summary>
    public static class SkillEffects
    {
        static readonly HashSet<Damageable> chainHit = new HashSet<Damageable>();

        public static void Execute(SkillDefinition s, Hero hero, Vector3 aim)
        {
            switch (s.kind)
            {
                case SkillKind.Projectile: Projectile(s, hero, aim); break;
                case SkillKind.Nova: Nova(s, hero); break;
                case SkillKind.Chain: Chain(s, hero, aim); break;
                case SkillKind.Blink: Blink(s, hero, aim); break;
                case SkillKind.HolyLight: HolyLight(s, hero); break;
                case SkillKind.Meteor: hero.StartCoroutine(Meteor(s, hero, aim)); break;
                case SkillKind.Drain: Drain(s, hero, aim); break;
                case SkillKind.Lance: Lance(s, hero, aim); break;
            }
        }

        static DamageInfo Damage(SkillDefinition s, Hero hero, float multiplier = 1f)
        {
            var info = DamageInfo.Simple(s.baseDamage * hero.SpellPower * multiplier, s.element, hero.gameObject);
            info.critChance = s.critChance;
            info.critMultiplier = 1.5f;
            info.knockback = s.knockback;
            info.stunSeconds = s.stunSeconds;
            info.rootSeconds = s.rootSeconds;
            info.slowFactor = s.slowFactor;
            info.slowSeconds = s.slowSeconds;
            return info;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        static void Projectile(SkillDefinition s, Hero hero, Vector3 aim)
        {
            Vector3 dir = Flat(aim - hero.transform.position);
            if (dir.sqrMagnitude < 0.01f) dir = hero.transform.forward;
            dir.Normalize();
            CombatFx.LaunchProjectile(new ProjectileSpec
            {
                origin = hero.transform.position + Vector3.up * 1.2f + dir * 0.7f,
                direction = dir,
                speed = s.projectileSpeed,
                maxDistance = s.range,
                radius = s.projectileRadius,
                targetMask = Layers.EnemyMask,
                explodeRadius = s.radius,
                damage = Damage(s, hero),
                color = s.color,
                visualScale = s.projectileScale
            });
        }

        static void Nova(SkillDefinition s, Hero hero)
        {
            Vector3 c = hero.transform.position;
            var targets = CombatQuery.InSphere(c, s.radius, Layers.EnemyMask);
            var info = Damage(s, hero);
            for (int i = 0; i < targets.Count; i++) targets[i].ApplyDamage(info);
            if (s.element == DamageType.Ice || s.element == DamageType.Water) VFX.SpellVfx.FrostNova(c, s.radius);
            else CombatFx.Burst(c + Vector3.up * 0.3f, s.radius, s.color, 0.35f);
        }

        static void Chain(SkillDefinition s, Hero hero, Vector3 aim)
        {
            chainHit.Clear();
            Vector3 origin = hero.transform.position;
            // first target: enemy nearest the cursor, must be within range of the hero
            var first = CombatQuery.Closest(aim, 3f, Layers.EnemyMask);
            if (first == null || Flat(first.transform.position - origin).magnitude > s.range)
                first = CombatQuery.Closest(origin, s.range, Layers.EnemyMask);
            if (first == null) { CombatFx.Line(origin + Vector3.up * 1.2f, aim + Vector3.up * 0.5f, s.color, 0.15f); return; }

            Vector3 from = origin + Vector3.up * 1.2f;
            var current = first;
            float mult = 1f;
            for (int jump = 0; jump <= s.chainJumps && current != null; jump++)
            {
                chainHit.Add(current);
                Vector3 to = current.transform.position + Vector3.up * 1f;
                CombatFx.Line(from, to, s.color, 0.2f);
                current.ApplyDamage(Damage(s, hero, mult));
                mult *= s.chainFalloff;
                from = to;
                current = CombatQuery.Closest(current.transform.position, s.chainRange, Layers.EnemyMask, chainHit);
            }
        }

        static void Blink(SkillDefinition s, Hero hero, Vector3 aim)
        {
            Vector3 start = hero.transform.position;
            Vector3 dir = Flat(aim - start);
            if (dir.sqrMagnitude < 0.01f) dir = hero.transform.forward;
            Vector3 target = start + Vector3.ClampMagnitude(dir, s.range);
            // stop at the edge of walkable space (walls, cliffs)
            if (NavMesh.Raycast(start, target, out var navHit, NavMesh.AllAreas)) target = navHit.position;
            else if (NavMesh.SamplePosition(target, out var sample, 1.5f, NavMesh.AllAreas)) target = sample.position;
            hero.Movement.Warp(target);
            if (dir.sqrMagnitude > 0.01f) hero.transform.rotation = Quaternion.LookRotation(dir);
            VFX.SpellVfx.Blink(start, target);
        }

        /// <summary>A burning circle at the cursor (within range), then the meteor: big area damage and a short stun.</summary>
        static System.Collections.IEnumerator Meteor(SkillDefinition s, Hero hero, Vector3 aim)
        {
            Vector3 origin = hero.transform.position;
            Vector3 d = Flat(aim - origin);
            Vector3 at = origin + Vector3.ClampMagnitude(d, s.range);
            if (NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas)) at = hit.position;
            var info = Damage(s, hero);   // spell power at the moment of casting
            AI.BossTelegraphs.Circle(at, s.radius, s.delay, new Color(1f, 0.45f, 0.1f));
            // the rock falls in from high up during the delay
            var rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(rock.GetComponent<Collider>());
            rock.name = "Meteor";
            rock.transform.localScale = Vector3.one * Mathf.Max(0.8f, s.radius * 0.35f);
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", new Color(0.25f, 0.12f, 0.06f));
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", s.color * 3f);
            rock.GetComponent<Renderer>().sharedMaterial = m;
            var trail = VFX.SpellVfx.Trail(rock.transform, DamageType.Fire, s.color, 1.6f);
            Vector3 sky = at + new Vector3(-6f, 22f, -4f);
            float t0 = Time.time, dur = Mathf.Max(0.2f, s.delay);
            while (Time.time - t0 < dur)
            {
                float k = (Time.time - t0) / dur;
                rock.transform.position = Vector3.Lerp(sky, at, k * k);
                yield return null;
            }
            if (trail != null) trail.Detach(0.5f);
            Object.Destroy(rock);
            Object.Destroy(m, 0.1f);
            VFX.SpellVfx.Explosion(at, s.radius);
            var targets = CombatQuery.InSphere(at, s.radius, Layers.EnemyMask);
            for (int i = 0; i < targets.Count; i++) targets[i].ApplyDamage(info);
            Audio.AudioDirector.Play(Audio.SfxKind.HitMagic, 1f, 0.55f);
        }

        /// <summary>A dark red thread to the enemy nearest the cursor: it takes damage and the hero heals a share.</summary>
        static void Drain(SkillDefinition s, Hero hero, Vector3 aim)
        {
            Vector3 origin = hero.transform.position;
            var target = CombatQuery.Closest(aim, 3f, Layers.EnemyMask);
            if (target == null || Flat(target.transform.position - origin).magnitude > s.range)
                target = CombatQuery.Closest(origin, s.range, Layers.EnemyMask);
            if (target == null) { CombatFx.Line(origin + Vector3.up * 1.2f, aim + Vector3.up * 0.5f, s.color, 0.15f); return; }
            var r = target.ApplyDamage(Damage(s, hero));
            float healed = Mathf.Max(0f, r.final) * s.drainShare;
            if (healed > 0f) hero.Damageable.Heal(healed);
            Vector3 a = target.transform.position + Vector3.up * 1f, b = origin + Vector3.up * 1.2f;
            VFX.SpellVfx.Bolt(a, b, s.color, false);
            CombatFx.Line(a, b, new Color(0.9f, 0.1f, 0.2f), 0.35f);
            VFX.SpellVfx.Impact(b, DamageType.Necrotic, 0.6f, s.color);
        }

        /// <summary>A lance of ice straight toward the cursor: every enemy on the line is hit and slowed.</summary>
        static void Lance(SkillDefinition s, Hero hero, Vector3 aim)
        {
            Vector3 origin = hero.transform.position;
            Vector3 dir = Flat(aim - origin);
            if (dir.sqrMagnitude < 0.01f) dir = hero.transform.forward;
            dir.Normalize();
            float length = s.range;
            // walls stop the lance
            if (Physics.Raycast(origin + Vector3.up * 1f, dir, out var wall, s.range, Layers.WallMask, QueryTriggerInteraction.Ignore)) length = wall.distance;
            Vector3 end = origin + dir * length;
            var info = Damage(s, hero);
            var all = CombatQuery.InSphere(origin + dir * (length * 0.5f), length * 0.5f + s.projectileRadius, Layers.EnemyMask);
            for (int i = 0; i < all.Count; i++)
            {
                Vector3 p = Flat(all[i].transform.position - origin);
                float along = Vector3.Dot(p, dir);
                if (along < 0f || along > length) continue;
                float side = (p - dir * along).magnitude;
                if (side > s.projectileRadius + all[i].Radius) continue;
                all[i].ApplyDamage(info);
                VFX.SpellVfx.Impact(all[i].transform.position + Vector3.up * 1f, s.element, 0.8f, s.color);
            }
            CombatFx.StraightLine(origin + Vector3.up * 1.1f + dir * 0.6f, end + Vector3.up * 1.1f, s.color, 0.3f);
            VFX.SpellVfx.Bolt(origin + Vector3.up * 1.1f + dir * 0.6f, end + Vector3.up * 1.1f, s.color, false);
        }

        static void HolyLight(SkillDefinition s, Hero hero)
        {
            hero.Damageable.Heal(s.healAmount * hero.SpellPower);
            Vector3 c = hero.transform.position;
            var targets = CombatQuery.InSphere(c, s.radius, Layers.EnemyMask);
            var info = Damage(s, hero);
            for (int i = 0; i < targets.Count; i++)
                if ((targets[i].Tags & s.damagesTags) != 0) targets[i].ApplyDamage(info);
            VFX.SpellVfx.HolyLight(c, s.radius);
        }
    }
}
