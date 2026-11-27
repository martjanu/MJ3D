using System.Collections;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Skills
{
    /// <summary>
    /// Vaelor's teleport, "Fold the Air" (Chapter IX; the user's spec, 2026-10-29): activate it and a second later the
    /// hero stands where the mouse cursor was. Only onto ground he could walk to (the NavMesh, connected to where he
    /// stands); it costs a lot of mana. A ring shows where he'll come out; the air folds shut behind him.
    /// Pure rules in <see cref="Target"/> (tested); the effect in <see cref="Cast"/>.
    /// </summary>
    public static class FoldSpell
    {
        /// <summary>Where and when the last fold set him down (Vaelor's course counts a mark only when a fold lands on it).</summary>
        public static Vector3 LastLanding { get; private set; }
        public static float LastLandingTime { get; private set; } = -99f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetLanding() { LastLandingTime = -99f; }

        /// <summary>How far from the clicked point the landing may be found (a click on a wall's foot still lands).</summary>
        public const float Snap = 1.2f;

        /// <summary>Where he would land for a click at <paramref name="aim"/>, or null when there's nowhere he could walk to
        /// (off the NavMesh, out of range, or ground not joined to where he stands: a roof, an island, behind a wall).</summary>
        public static Vector3? Target(Vector3 from, Vector3 aim, float range)
        {
            Vector3 d = aim - from; d.y = 0f;
            if (d.magnitude > range + Snap) return null;
            if (!NavMesh.SamplePosition(aim, out var hit, Snap, NavMesh.AllAreas)) return null;
            if (!NavMesh.SamplePosition(from, out var start, 2f, NavMesh.AllAreas)) return null;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(start.position, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return null;
            return hit.position;
        }

        public static string CantCast(SkillDefinition s, Hero hero, Vector3 aim) =>
            Target(hero.transform.position, aim, s.range).HasValue ? null : "The air won't fold to there. Somewhere you could walk to.";

        public static IEnumerator Cast(SkillDefinition s, Hero hero, Vector3 aim)
        {
            var target = Target(hero.transform.position, aim, s.range);
            if (!target.HasValue) yield break;
            Vector3 to = target.Value;
            float delay = s.delay > 0f ? s.delay : 1f;
            AI.BossTelegraphs.Circle(to, 1.1f, delay, s.color);
            VFX.SpellVfx.CastCharge(hero.transform, Combat.DamageType.Spirit, delay);
            Audio.AudioDirector.Play(Audio.SfxKind.HitMagic, 0.6f, 0.5f, hero.transform.position);
            yield return new WaitForSeconds(delay);
            if (hero == null || !hero.IsAlive) yield break;
            Vector3 from = hero.transform.position;
            hero.Movement.Stop();
            hero.Movement.Warp(to);
            Vector3 dir = to - from; dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) hero.transform.rotation = Quaternion.LookRotation(dir);
            VFX.SpellLooks.FoldAir(from, to);   // the air folds shut behind him and open in front (its own look, 2026-11-24)
            LastLanding = to; LastLandingTime = Time.time;
            Audio.AudioDirector.Play(Audio.SfxKind.HitMagic, 0.8f, 0.7f, to);
        }
    }
}
