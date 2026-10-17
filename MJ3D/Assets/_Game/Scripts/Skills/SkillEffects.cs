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
            CombatFx.Burst(c + Vector3.up * 0.3f, s.radius, s.color, 0.35f);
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
            CombatFx.Burst(start + Vector3.up, 0.9f, s.color, 0.25f);
            hero.Movement.Warp(target);
            if (dir.sqrMagnitude > 0.01f) hero.transform.rotation = Quaternion.LookRotation(dir);
            CombatFx.Burst(target + Vector3.up, 0.9f, s.color, 0.25f);
        }

        static void HolyLight(SkillDefinition s, Hero hero)
        {
            hero.Damageable.Heal(s.healAmount * hero.SpellPower);
            Vector3 c = hero.transform.position;
            var targets = CombatQuery.InSphere(c, s.radius, Layers.EnemyMask);
            var info = Damage(s, hero);
            for (int i = 0; i < targets.Count; i++)
                if ((targets[i].Tags & s.damagesTags) != 0) targets[i].ApplyDamage(info);
            CombatFx.Burst(c + Vector3.up, Mathf.Max(1.5f, s.radius), s.color, 0.45f);
        }
    }
}
