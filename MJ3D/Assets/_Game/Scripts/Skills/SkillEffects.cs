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
                case SkillKind.Ember: PitSpells.Ember(s, hero); break;
                case SkillKind.Purge: PitSpells.Purge(s, hero); break;
                case SkillKind.Stillness: PitSpells.Stillness(s, hero, aim); break;
                case SkillKind.RatSense: PitSpells.RatSense(s, hero); break;
                case SkillKind.Shadowstep: PitSpells.Shadowstep(s, hero, aim); break;
                case SkillKind.MendingRain: hero.StartCoroutine(WildSpells.MendingRain(s, hero)); break;
                case SkillKind.WardOfThorns: WildSpells.WardOfThorns(s, hero); break;
                case SkillKind.Hailstorm: hero.StartCoroutine(WildSpells.Hailstorm(s, hero, aim)); break;
                case SkillKind.WarmthAura: WarmthAura(s, hero); break;
                case SkillKind.Fold: hero.StartCoroutine(FoldSpell.Cast(s, hero, aim)); break;
            }
        }

        static void WarmthAura(SkillDefinition s, Hero hero)
        {
            var aura = hero.GetComponent<Mountain.WarmthAura>();
            if (aura == null) aura = hero.gameObject.AddComponent<Mountain.WarmthAura>();
            aura.Raise(Mathf.Max(5f, s.duration), s.color);
            VFX.SpellVfx.Burst(hero.transform.position + Vector3.up, 1.2f, s.color);
            Audio.AudioDirector.Play(Audio.SfxKind.HitMagic, 0.5f, 0.6f, hero.transform.position);
        }

        /// <summary>Why this can't be cast right now (said, and no mana is spent), or null.</summary>
        public static string CantCast(SkillDefinition s, Hero hero, Vector3 aim) => s.kind == SkillKind.Fold ? FoldSpell.CantCast(s, hero, aim) : PitSpells.CantCast(s, hero, aim);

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
            float toAim = dir.magnitude;
            dir.Normalize();
            // exploding spells fly to the exact point under the cursor (within range) and burst there
            float travel = s.radius > 0f ? Mathf.Clamp(toAim - 0.7f, 0.8f, s.range) : s.range;
            bool lob = s.style == SpellStyle.Lob;
            if (lob && Physics.Raycast(hero.transform.position + Vector3.up, dir, out var wall, travel + 0.7f, Layers.WallMask, QueryTriggerInteraction.Ignore))
                travel = Mathf.Max(0.8f, wall.distance - 1.2f);   // a lob still can't land beyond a wall
            CombatFx.LaunchProjectile(new ProjectileSpec
            {
                origin = hero.transform.position + Vector3.up * 1.2f + dir * 0.7f,
                direction = dir,
                speed = lob ? s.projectileSpeed * 0.8f : s.projectileSpeed,
                maxDistance = travel,
                arcHeight = lob ? Mathf.Clamp(travel * 0.45f, 2.5f, 6f) : 0f,
                twin = s.style == SpellStyle.Twin,
                blueFire = lob,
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
            if (s.style == SpellStyle.Whirlpool)
            {
                VFX.WaterVfx.Whirlpool(c, s.radius, 1.1f);
                hero.StartCoroutine(PullIn(targets, c, 1.6f, 0.45f));
            }
            else if (VFX.SpellLooks.Nova(s.id, c, s.radius)) { }   // its own look (2026-11-24)
            else if (s.element == DamageType.Ice || s.element == DamageType.Water) VFX.SpellVfx.FrostNova(c, s.radius);
            else CombatFx.Burst(c + Vector3.up * 0.3f, s.radius, s.color, 0.35f);
            if (s.style == SpellStyle.ShardRing) hero.StartCoroutine(ShardRing(c, s.radius, s.color));
        }

        /// <summary>Whirlpool: the water drags every enemy it caught a little way toward the caster.</summary>
        static System.Collections.IEnumerator PullIn(List<Damageable> caught, Vector3 c, float metres, float seconds)
        {
            var list = new List<Damageable>(caught);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                foreach (var d in list)
                {
                    if (d == null || !d.IsAlive) continue;
                    Vector3 to = Flat(c - d.transform.position);
                    if (to.magnitude < 1.4f) continue;
                    Vector3 step = to.normalized * (metres / seconds) * Time.deltaTime;
                    var agent = d.GetComponent<NavMeshAgent>();
                    if (agent != null && agent.isOnNavMesh) agent.Move(step);
                }
                yield return null;
            }
        }

        /// <summary>Glacial Burst: rings of ice shards race outward to the edge of the blast.</summary>
        static System.Collections.IEnumerator ShardRing(Vector3 c, float radius, Color color)
        {
            Color deep = Color.Lerp(color, new Color(0.3f, 0.55f, 1f), 0.6f);
            for (int ring = 1; ring <= 3; ring++)
            {
                float r = radius * ring / 3f;
                int n = 6 + ring * 4;
                for (int i = 0; i < n; i++)
                {
                    float a = (i + ring * 0.37f) / n * Mathf.PI * 2f;
                    Vector3 p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r + Vector3.up * 0.4f;
                    VFX.SpellVfx.Impact(p, DamageType.Ice, 0.7f + ring * 0.15f, deep);
                }
                yield return new WaitForSeconds(0.09f);
            }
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
                if (VFX.SpellLooks.ChainHop(s.id, from, to)) { }   // its own look (2026-11-24)
                else if (s.style == SpellStyle.WhiteArc)
                {
                    VFX.SpellVfx.Bolt(from, to, Color.Lerp(s.color, Color.white, 0.7f), true);
                    CombatFx.Line(from, to, Color.white, 0.25f);
                }
                else CombatFx.Line(from, to, s.color, 0.2f);
                if (s.style == SpellStyle.SkyStrike)
                {
                    // the storm answers: a bolt straight down from the sky onto every target
                    VFX.SpellVfx.Bolt(to + new Vector3(0.6f, 14f, -0.4f), current.transform.position, new Color(1f, 0.85f, 0.45f), true);
                    VFX.SpellVfx.Burst(current.transform.position + Vector3.up * 0.2f, 1.2f, new Color(1f, 0.85f, 0.45f));
                }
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
            if (!VFX.SpellLooks.Dash(s.id, start, target)) VFX.SpellVfx.Blink(start, target);   // its own look, or the blink (2026-11-24)
        }

        /// <summary>A burning circle at the cursor (within range), then the meteor: big area damage and a short stun.</summary>
        static System.Collections.IEnumerator Meteor(SkillDefinition s, Hero hero, Vector3 aim)
        {
            Vector3 origin = hero.transform.position;
            Vector3 d = Flat(aim - origin);
            Vector3 at = origin + Vector3.ClampMagnitude(d, s.range);
            if (NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas)) at = hit.position;
            var info = Damage(s, hero);   // spell power at the moment of casting
            if (s.style == SpellStyle.Geyser)
            {
                AI.BossTelegraphs.Circle(at, s.radius, s.delay, new Color(0.35f, 0.7f, 1f));
                VFX.WaterVfx.Geyser(at, s.radius, s.delay);
                yield return new WaitForSeconds(Mathf.Max(0.1f, s.delay));
                var caught = CombatQuery.InSphere(at, s.radius, Layers.EnemyMask);
                for (int i = 0; i < caught.Count; i++) caught[i].ApplyDamage(info);
                Audio.AudioDirector.Play(Audio.SfxKind.HitMagic, 0.9f, 0.8f);
                yield break;
            }
            AI.BossTelegraphs.Circle(at, s.radius, s.delay, new Color(1f, 0.45f, 0.1f));
            if (VFX.SpellLooks.NoRock(s.id))
            {
                // no burning rock: the roof comes down, the bell tolls (its own look, 2026-11-24)
                yield return new WaitForSeconds(Mathf.Max(0.1f, s.delay));
                VFX.SpellLooks.MeteorLanding(s.id, at, s.radius);
                var hitNow = CombatQuery.InSphere(at, s.radius, Layers.EnemyMask);
                for (int i = 0; i < hitNow.Count; i++) hitNow[i].ApplyDamage(info);
                yield break;
            }
            // the rock falls in from high up during the delay
            var rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(rock.GetComponent<Collider>());
            rock.name = "Meteor";
            rock.transform.localScale = Vector3.one * Mathf.Max(0.8f, s.radius * 0.35f);
            var m = new Material(Core.ShaderLibrary.Lit);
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
            // a dark, smoky thread: almost black with a dull blood-red glow
            Color dark = new Color(0.28f, 0.02f, 0.1f);
            if (VFX.SpellLooks.Drain(s.id, a, b, hero)) return;   // its own look (2026-11-24)
            VFX.ShadowThread.Play(target.transform, hero.transform, a, b, 0.75f);
            VFX.SpellVfx.Burst(a, 1.1f, new Color(0.1f, 0.09f, 0.1f));          // black smoke torn out of the victim
            VFX.SpellVfx.Impact(a, DamageType.Necrotic, 0.9f, dark);
            VFX.SpellVfx.Impact(b, DamageType.Necrotic, 0.6f, dark);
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
            if (s.style == SpellStyle.Riptide) { VFX.WaterVfx.Wave(origin + dir * 0.8f, end, s.projectileRadius * 2f); return; }
            if (VFX.SpellLooks.Lance(s.id, origin + Vector3.up * 1.1f + dir * 0.6f, end + Vector3.up * 1.1f, s.color, hero)) return;   // its own look (2026-11-24)
            CombatFx.StraightLine(origin + Vector3.up * 1.1f + dir * 0.6f, end + Vector3.up * 1.1f, s.color, 0.3f);
            VFX.SpellVfx.Bolt(origin + Vector3.up * 1.1f + dir * 0.6f, end + Vector3.up * 1.1f, s.color, false);
        }

        /// <summary>A holy light's <c>damagesTags</c> with every bit set: it burns every enemy in reach, not only the dead.</summary>
        public const CreatureTag AllCreatures = (CreatureTag)(-1);

        static void HolyLight(SkillDefinition s, Hero hero)
        {
            hero.Damageable.Heal(s.healAmount * hero.SpellPower);
            Vector3 c = hero.transform.position;
            var targets = CombatQuery.InSphere(c, s.radius, Layers.EnemyMask);
            var info = Damage(s, hero);
            for (int i = 0; i < targets.Count; i++)
                if (s.damagesTags == AllCreatures || (targets[i].Tags & s.damagesTags) != 0) targets[i].ApplyDamage(info);   // (every bit set: whatever stands in it)
            if (!VFX.SpellLooks.Holy(s.id, c, s.radius)) VFX.SpellVfx.HolyLight(c, s.radius);   // its own look, or the holy light (2026-11-24)
            if (s.style == SpellStyle.SunPillar) hero.StartCoroutine(SunPillar(c, s.radius));
        }

        /// <summary>Radiance: a column of sunlight drops on the caster and rays race out across the ground.</summary>
        static System.Collections.IEnumerator SunPillar(Vector3 c, float radius)
        {
            Color gold = new Color(1f, 0.82f, 0.35f);
            VFX.SpellLooks.SunShaft(c, radius);   // a shaft of sunlight (it was a lightning bolt, 2026-11-24)
            VFX.SpellVfx.Burst(c + Vector3.up * 0.3f, radius * 0.5f, gold);
            const int Rays = 8;
            for (int step = 1; step <= 4; step++)
            {
                float r = radius * step / 4f;
                for (int i = 0; i < Rays; i++)
                {
                    float a = i / (float)Rays * Mathf.PI * 2f + step * 0.12f;
                    VFX.SpellVfx.Burst(c + new Vector3(Mathf.Cos(a), 0.15f, Mathf.Sin(a)) * r, 0.6f, gold);
                }
                yield return new WaitForSeconds(0.07f);
            }
        }
    }
}
