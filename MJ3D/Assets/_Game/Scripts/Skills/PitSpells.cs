using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.Survival;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Skills
{
    /// <summary>
    /// Chapter VI's spells, learned in the Pit from scrolls, writing on the walls, and Nyx:
    /// <list type="bullet">
    /// <item>Ember: a flame kept on the hand (<see cref="HeroEmber"/>).</item>
    /// <item>Purge: poison out, hunger in.</item>
    /// <item>Stillness: one enemy can't move for a moment.</item>
    /// <item>Rat Sense: clean or poisoned, at a glance (in the Pit).</item>
    /// <item>Shadowstep: in the dark, out behind an enemy with a strike.</item>
    /// </list>
    /// </summary>
    public static class PitSpells
    {
        public static string CantCast(SkillDefinition s, Hero hero, Vector3 aim)
        {
            switch (s.kind)
            {
                case SkillKind.Purge:
                    return !hero.TryGetComponent(out HeroPoison p) || p.Value <= 0.001f ? "There's no poison in you to drive out." : null;
                case SkillKind.Stillness:
                    return Target(hero, aim, s.range) == null ? "There's nobody there to hold still." : null;
                case SkillKind.Shadowstep:
                    if (!InDark(hero)) return "You need the dark. Put out your light and step away from the lamps.";
                    var near = Target(hero, aim, s.range);
                    if (near == null) return "There's nobody in reach to step behind.";
                    return StepBlocked(hero, near, s.range) ? "There's no way through to him. The step takes you where your feet could, not through a bar or over a drop." : null;
                default:
                    return null;
            }
        }

        /// <summary>The enemy nearest the cursor, within <paramref name="range"/> of the hero.</summary>
        static Damageable Target(Hero hero, Vector3 aim, float range)
        {
            var t = CombatQuery.Closest(aim, 3f, Layers.EnemyMask);
            if (t == null || !t.IsAlive) return null;
            return (t.transform.position - hero.transform.position).magnitude <= range ? t : null;
        }

        /// <summary>No light on him: his own Ember out, no lamp reaching him (in the Pit); elsewhere, below ground or night.</summary>
        public static bool InDark(Hero hero) => !HeroEmber.IsLit(hero) && InDarkAt(hero.transform.position, hero.transform);

        /// <summary>No lamp reaching this spot (in the Pit; a light carried by <paramref name="ignore"/> doesn't count);
        /// elsewhere, below ground or at night.</summary>
        public static bool InDarkAt(Vector3 pos, Transform ignore = null)
        {
            if (Pit.PitManager.Current != null)
            {
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    if (!l.isActiveAndEnabled || l.type != LightType.Point || (ignore != null && l.transform.IsChildOf(ignore))) continue;
                    if ((l.transform.position - pos).sqrMagnitude < l.range * l.range * 0.5f) return false;
                }
                return true;
            }
            var s = World.GameSession.Current;
            return Dungeon.DungeonManager.Current != null || (s != null && s.Clock != null && s.Clock.IsNight);
        }

        public static void Ember(SkillDefinition s, Hero hero) => HeroEmber.Toggle(hero, s);

        public static void Purge(SkillDefinition s, Hero hero)
        {
            if (hero.TryGetComponent(out HeroPoison p)) p.Cure(s.poisonCure);
            if (hero.TryGetComponent(out HeroSurvival sv)) sv.Needs.SetSatiety(sv.Needs.Satiety - s.hungerCost);
            CombatFx.Burst(hero.transform.position + Vector3.up, 1.2f, new Color(0.5f, 0.9f, 0.35f), 0.4f);
            UIMessageEvent.Show("You sweat it out. Your stomach knots with hunger.", new Color(0.6f, 0.85f, 0.5f));
        }

        public static void Stillness(SkillDefinition s, Hero hero, Vector3 aim)
        {
            var t = Target(hero, aim, s.range);
            if (t == null) return;
            var info = DamageInfo.Simple(0.01f, DamageType.Physical, hero.gameObject);
            info.rootSeconds = s.rootSeconds;
            t.ApplyDamage(info);
            CombatFx.Burst(t.transform.position + Vector3.up * 0.2f, 0.9f, new Color(0.65f, 0.75f, 0.9f), 0.5f);
        }

        public static void RatSense(SkillDefinition s, Hero hero)
        {
            if (Pit.PitManager.Current != null) Pit.PitManager.Current.RevealPoison(s.duration);
            else UIMessageEvent.Show("Your nose finds nothing worth knowing here.", new Color(0.75f, 0.7f, 0.6f));
        }

        /// <summary>In the Wildwood the step only goes where he could have walked (the user, 2026-11-10: "couldn't I just
        /// step past the bar, behind its warden?"): a walkable way to the man, and not a long way round. Elsewhere (the
        /// Pit, where Nyx taught it) it is as it was.</summary>
        public static bool StepBlocked(Hero hero, Damageable t, float range)
        {
            if (Wildwood.WildwoodManager.Current == null || hero == null || t == null) return false;
            if (!NavMesh.SamplePosition(hero.transform.position, out var a, 2f, NavMesh.AllAreas) || !NavMesh.SamplePosition(t.transform.position, out var b, 2.5f, NavMesh.AllAreas)) return true;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return true;
            float len = 0f;
            for (int i = 1; i < path.corners.Length; i++) len += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return len > Mathf.Max(range * 1.6f, Vector3.Distance(a.position, b.position) * 2f);
        }

        /// <summary>Shadowstep's strike into an enemy not yet fighting (balance, 2026-10-28: it had killed anything in one blow).</summary>
        public const float UnawareBonus = 1.5f;

        public static void Shadowstep(SkillDefinition s, Hero hero, Vector3 aim)
        {
            var t = Target(hero, aim, s.range);
            if (t == null || StepBlocked(hero, t, s.range)) return;
            var from = hero.transform.position;
            var behind = t.transform.position - t.transform.forward * 1.2f;
            if (NavMesh.SamplePosition(behind, out var hit, 1.5f, NavMesh.AllAreas)) behind = hit.position;
            else if (NavMesh.SamplePosition(t.transform.position, out hit, 2f, NavMesh.AllAreas)) behind = hit.position;
            hero.Movement.Warp(behind);
            var d = t.transform.position - behind; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) hero.transform.rotation = Quaternion.LookRotation(d);
            // an assassin's opener: half again as hard into someone who never saw it coming (not yet in a fight)
            bool unaware = t.TryGetComponent(out AI.EnemyAI ai) && !ai.IsAggro;
            var info = DamageInfo.Simple(s.baseDamage * hero.SpellPower * (unaware ? UnawareBonus : 1f), DamageType.Physical, hero.gameObject);
            info.critChance = s.critChance; info.critMultiplier = 2f;
            t.ApplyDamage(info);
            CombatFx.Burst(from + Vector3.up * 0.8f, 1f, new Color(0.15f, 0.1f, 0.2f), 0.35f);
            CombatFx.Burst(behind + Vector3.up * 0.8f, 1f, new Color(0.25f, 0.15f, 0.35f), 0.35f);
        }
    }
}
