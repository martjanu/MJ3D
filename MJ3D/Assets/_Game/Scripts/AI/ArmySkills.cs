using System.Collections;
using Ashvale.Audio;
using Ashvale.Combat;
using Ashvale.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.AI
{
    /// <summary>
    /// The government's battle mages (Chapter IX; the user's spec, 2026-10-29): their fire hurts their own side too, so
    /// they mind it. While soldiers are on the hero they hold their fire (the archers shoot) and tend their own instead
    /// (a heal on the worst hurt); when the soldiers pull back or he's alone, down comes a fireball. A fireball that
    /// lands on a house sets it alight (<see cref="Homecoming.BurningHouse"/>).
    /// </summary>
    public class BattleMageSkills : EnemySkillSet
    {
        public const float FireballRadius = 3f, FireballDelay = 1.3f, FireballShare = 4f, SoldierClear = 4.5f;
        static readonly Color Fire = new Color(1f, 0.45f, 0.15f), Mend = new Color(1f, 0.9f, 0.55f);
        protected override float FirstDelay => 3f;

        /// <summary>Melee soldiers of the army within <paramref name="radius"/> of a point (the commander counts).</summary>
        public static int SoldiersNear(Vector3 at, float radius)
        {
            int n = 0;
            foreach (var e in EnemyAI.All)
            {
                if (e == null || e.IsDead || e.Definition == null || e.Definition.isRanged) continue;
                if (e.Definition.id != "c9_soldier" && e.Definition.id != "c9_commander") continue;
                if ((e.transform.position - at).sqrMagnitude <= radius * radius) n++;
            }
            return n;
        }

        protected override IEnumerator Pick(float d)
        {
            if (d > 22f) return null;
            nextSkill = Time.time + Random.Range(4.5f, 6.5f);
            if (SoldiersNear(hero.transform.position, SoldierClear) == 0) return Fireball();
            return Tend();
        }

        IEnumerator Fireball()
        {
            Vector3 at = hero.transform.position;
            Face(at - transform.position);
            BossTelegraphs.Circle(at, FireballRadius, FireballDelay, Fire);
            VFX.SpellVfx.CastCharge(transform, DamageType.Fire, FireballDelay);
            yield return Wait(FireballDelay);
            Burst(at, FireballRadius, ai.Definition.attackDamage * FireballShare, gameObject);
        }

        /// <summary>Fire bursting at a point: everyone inside burns — the hero, Vaelor, and the army's own men.</summary>
        public static void Burst(Vector3 at, float radius, float damage, GameObject source)
        {
            VFX.SpellVfx.Explosion(at + Vector3.up * 0.3f, radius);
            AudioDirector.Play(SfxKind.Fire, 1f, 0.9f, at);
            var hero = Player.Hero.Current;
            if (hero != null && hero.IsAlive && Flat(hero.transform.position - at) <= radius + 0.3f)
                hero.Damageable.ApplyDamage(DamageInfo.Simple(damage * EnemyAI.GlobalDamageMultiplier, DamageType.Fire, source));
            foreach (var e in EnemyAI.All.ToArray())
                if (e != null && !e.IsDead && e.gameObject != source && Flat(e.transform.position - at) <= radius)
                    e.Damageable.ApplyDamage(DamageInfo.Simple(damage * 0.6f, DamageType.Fire, source));
            var v = Homecoming.VaelorCompanion.Current;
            if (v != null && Flat(v.transform.position - at) <= radius) v.Hurt(damage * 0.5f);
            Homecoming.BurningHouse.FireballAt(at);
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        /// <summary>Tend their own: the worst hurt nearby gets a quarter of their health back.</summary>
        IEnumerator Tend()
        {
            EnemyAI worst = null; float share = 0.8f;
            foreach (var e in EnemyAI.All)
            {
                if (e == null || e.IsDead || e == ai || (e.transform.position - transform.position).sqrMagnitude > 14f * 14f) continue;
                float s = e.Damageable.Health.Current / Mathf.Max(1f, e.Damageable.Health.Max);
                if (s < share) { share = s; worst = e; }
            }
            if (worst == null) yield break;
            VFX.SpellVfx.CastCharge(transform, DamageType.Holy, 0.6f);
            yield return Wait(0.6f);
            if (worst == null || worst.IsDead) yield break;
            worst.Damageable.Heal(worst.Damageable.Health.Max * 0.25f);
            VFX.SpellVfx.HolyLight(worst.transform.position, 1.2f);
            VFX.SpellVfx.Bolt(transform.position + Vector3.up * 1.4f, worst.transform.position + Vector3.up * 1.2f, Mend, false);
        }
    }

    /// <summary>
    /// The army's commander at Ashvale (Chapter IX): a leap and a slam that stuns; his horn (his men nearby are healed and
    /// hit harder — the rally aura of his role does the rest while he lives); and a shield wall: for a few seconds
    /// nothing from in front of him gets through.
    /// </summary>
    public class CommanderSkills : EnemySkillSet
    {
        static readonly Color Gold = new Color(1f, 0.85f, 0.4f);
        float nextLeap, nextHorn, nextWall, wallUntil;
        Damageable body;
        protected override bool Unstoppable => true;

        protected override void Start()
        {
            base.Start();
            body = GetComponent<Damageable>();
            nextLeap = Time.time + 4f; nextHorn = Time.time + 2f; nextWall = Time.time + 10f;
            if (body != null) body.Intercept = Wall;
        }

        protected override IEnumerator Pick(float d)
        {
            if (Time.time >= nextHorn) { nextHorn = Time.time + 20f; nextSkill = Time.time + 1.5f; return Horn(); }
            if (d >= 5f && d <= 15f && Time.time >= nextLeap) { nextLeap = Time.time + 9f; nextSkill = Time.time + 2f; return Leap(); }
            if (Time.time >= nextWall) { nextWall = Time.time + 16f; nextSkill = Time.time + 1f; return RaiseWall(); }
            return null;
        }

        IEnumerator Horn()
        {
            AudioDirector.Play(SfxKind.BossRoar, 0.9f, 0.7f, transform.position);
            UIMessageEvent.Warn("The commander sounds his horn! His men take heart.");
            foreach (var e in EnemyAI.All)
                if (e != null && !e.IsDead && e != ai && (e.transform.position - transform.position).sqrMagnitude < 16f * 16f)
                    e.Damageable.Heal(e.Damageable.Health.Max * 0.2f);
            VFX.SpellVfx.HolyLight(transform.position, 3f);
            yield return Wait(0.8f);
        }

        IEnumerator Leap()
        {
            Vector3 at = hero.transform.position;
            if (NavMesh.SamplePosition(at, out var hit, 2f, NavMesh.AllAreas)) at = hit.position;
            Face(at - transform.position);
            BossTelegraphs.Circle(at, 3.2f, 1.0f, Gold);
            yield return Wait(0.55f);
            if (ai.Agent != null && ai.Agent.isOnNavMesh) ai.Agent.Warp(at); else transform.position = at;
            yield return Wait(0.45f);
            VFX.SpellVfx.Burst(at + Vector3.up * 0.2f, 3.2f, Gold);
            AudioDirector.Play(SfxKind.Thud, 1f, 0.6f, at);
            if (HeroWithin(at, 3.2f))
            {
                var info = Hit(ai.Definition.attackDamage * 3.5f, DamageType.Physical);
                info.stunSeconds = 1.2f; info.knockback = 2f;
                hero.Damageable.ApplyDamage(info);
            }
        }

        IEnumerator RaiseWall()
        {
            wallUntil = Time.time + 6f;
            UIMessageEvent.Show("Shields up before the commander — strike from the side!", new Color(1f, 0.9f, 0.6f));
            yield return Wait(0.3f);
        }

        /// <summary>The shield wall: a blow or a spell from in front of him while it stands does nothing.</summary>
        bool Wall(DamageInfo info)
        {
            if (Time.time >= wallUntil || info.source == null) return false;
            Vector3 from = info.source.transform.position - transform.position; from.y = 0f;
            if (from.sqrMagnitude < 0.01f || Vector3.Dot(from.normalized, transform.forward) < 0.25f) return false;
            VFX.SpellVfx.Impact(transform.position + transform.forward * 0.8f + Vector3.up * 1.2f, DamageType.Physical, 0.7f, Gold);
            return true;
        }

        protected override void Cleanup() { }
    }
}
