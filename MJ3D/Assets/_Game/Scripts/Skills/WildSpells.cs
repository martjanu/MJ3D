using System.Collections;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Skills
{
    /// <summary>
    /// Chapter VII's four spellbooks from the rogues' hamlet (two are picked; meant for the mountains):
    /// <list type="bullet">
    /// <item>Mending Rain (heal): a glowing rain falls on the hero for <c>duration</c> seconds, healing
    /// <c>healAmount</c> (× spell power) in all.</item>
    /// <item>Ward of Thorns (support): for <c>duration</c> seconds a shield soaks blows up to <c>healAmount</c>
    /// (× spell power); whoever strikes him in melee takes <c>baseDamage</c> back.</item>
    /// <item>Shadow Lance (single target): the Lance kind, dark and heavy (data only).</item>
    /// <item>Hailstorm (area): hail beats down on the spot under the cursor for <c>duration</c> seconds, hurting and
    /// slowing everything in <c>radius</c> each half second.</item>
    /// </list>
    /// </summary>
    public static class WildSpells
    {
        public static IEnumerator MendingRain(SkillDefinition s, Hero hero)
        {
            float total = s.healAmount * hero.SpellPower, dur = Mathf.Max(0.5f, s.duration);
            const float Tick = 0.5f;
            int ticks = Mathf.Max(1, Mathf.RoundToInt(dur / Tick));
            Audio.AudioDirector.Play(Audio.SfxKind.Splash, 0.5f, 1.4f, hero.transform.position);
            for (int i = 0; i < ticks && hero != null && hero.IsAlive; i++)
            {
                hero.Damageable.Heal(total / ticks);
                Vector3 c = hero.transform.position;
                for (int k = 0; k < 3; k++)
                {
                    Vector2 r = Random.insideUnitCircle * 1.1f;
                    VFX.SpellVfx.Bolt(c + new Vector3(r.x, 3.2f, r.y), c + new Vector3(r.x, 0.1f, r.y), s.color, false);
                }
                VFX.SpellVfx.Burst(c + Vector3.up * 0.1f, 1.2f, s.color);
                yield return new WaitForSeconds(Tick);
            }
        }

        public static void WardOfThorns(SkillDefinition s, Hero hero)
        {
            var ward = hero.GetComponent<ThornWard>();
            if (ward == null) ward = hero.gameObject.AddComponent<ThornWard>();
            ward.Raise(s.healAmount * hero.SpellPower, Mathf.Max(1f, s.duration), s.baseDamage * hero.SpellPower, s.color);
            VFX.SpellVfx.Burst(hero.transform.position + Vector3.up, 1.4f, s.color);
            Audio.AudioDirector.Play(Audio.SfxKind.HitMagic, 0.6f, 0.7f, hero.transform.position);
        }

        public static IEnumerator Hailstorm(SkillDefinition s, Hero hero, Vector3 aim)
        {
            Vector3 origin = hero.transform.position;
            Vector3 d = aim - origin; d.y = 0f;
            Vector3 at = origin + Vector3.ClampMagnitude(d, s.range);
            if (NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas)) at = hit.position;
            float dur = Mathf.Max(0.5f, s.duration);
            AI.BossTelegraphs.Circle(at, s.radius, dur, s.color);
            const float Tick = 0.5f;
            int ticks = Mathf.Max(1, Mathf.RoundToInt(dur / Tick));
            for (int i = 0; i < ticks; i++)
            {
                for (int k = 0; k < 6; k++)
                {
                    Vector2 r = Random.insideUnitCircle * s.radius;
                    Vector3 p = at + new Vector3(r.x, 0f, r.y);
                    VFX.SpellVfx.Bolt(p + new Vector3(-0.6f, 6f, -0.4f), p + Vector3.up * 0.05f, s.color, false);
                }
                var info = DamageInfo.Simple(s.baseDamage * (hero != null ? hero.SpellPower : 1f) / ticks, s.element, hero != null ? hero.gameObject : null);
                info.critChance = s.critChance; info.critMultiplier = 1.5f; info.slowFactor = s.slowFactor; info.slowSeconds = s.slowSeconds;
                var caught = CombatQuery.InSphere(at, s.radius, Layers.EnemyMask);
                for (int j = 0; j < caught.Count; j++) caught[j].ApplyDamage(info);
                Audio.AudioDirector.Play(Audio.SfxKind.HitPhysical, 0.5f, 1.6f, at);   // hailstones on the ground
                yield return new WaitForSeconds(Tick);
            }
        }
    }
}
