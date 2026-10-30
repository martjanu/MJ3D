using System.Collections;
using Ashvale.Audio;
using Ashvale.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.AI
{
    /// <summary>
    /// The Traveller on the Hollow's collapsed fifth level (Chapter IX; the user's spec, 2026-10-29). Four moves on top
    /// of his fire bolts:
    /// <list type="bullet">
    /// <item><b>Fire geysers:</b> five circles at once (one under the hero); two seconds later fire bursts out of each.</item>
    /// <item><b>"Closer!":</b> while the circles burn, he drags the hero into one just before it bursts (jump out, or
    /// Shadowstep).</item>
    /// <item><b>His shield:</b> ten seconds of a ward worth <see cref="ShieldStrength"/>; nothing gets through it.</item>
    /// <item><b>Teleport:</b> a second's charge and he's somewhere else, away from the hero; he keeps his distance.</item>
    /// </list>
    /// Attached by <see cref="Homecoming.TravellerFight"/>; <see cref="Shield"/> and <see cref="ShieldMax"/> feed the boss bar.
    /// </summary>
    public class TravellerSkills : EnemySkillSet
    {
        public const float ShieldStrength = 16000f, ShieldSeconds = 10f;
        public const int GeyserCount = 5;
        public const float GeyserRadius = 2.2f, GeyserDelay = 2f, PullAt = 1.15f;
        /// <summary>A geyser's hit, in his bolts' damage (balance, 2026-10-30: 6 left a level-90 hero no room).</summary>
        public const float GeyserShare = 4.5f;
        static readonly Color Fire = new Color(1f, 0.45f, 0.15f), Violet = new Color(0.72f, 0.45f, 1f);

        public float Shield { get; private set; }
        public float ShieldMax => ShieldStrength;
        public bool Shielded => Shield > 0f && Time.time < shieldUntil;
        /// <summary>Center of the arena (teleports land within <see cref="arenaRadius"/> of it).</summary>
        public Vector3 arenaCenter;
        public float arenaRadius = 14f;

        float nextGeysers, nextShield, nextBlink, shieldUntil, nextShieldFx;
        Damageable body;
        protected override bool Unstoppable => true;
        protected override float FirstDelay => 1.5f;

        protected override void Start()
        {
            base.Start();
            body = GetComponent<Damageable>();
            nextGeysers = Time.time + 3f; nextShield = Time.time + 14f; nextBlink = Time.time + 5f;
        }

        protected override IEnumerator Pick(float d)
        {
            if (Time.time >= nextShield && !Shielded) { nextShield = Time.time + 24f; nextSkill = Time.time + 1f; return RaiseShield(); }
            if (d < 4.5f && Time.time >= nextBlink) { nextBlink = Time.time + 6f; nextSkill = Time.time + 1.5f; return Blink(); }
            if (Time.time >= nextGeysers) { nextGeysers = Time.time + 9f; nextSkill = Time.time + 2.5f; return Geysers(Random.value < 0.55f); }
            if (Time.time >= nextBlink + 5f) { nextBlink = Time.time + 6f; nextSkill = Time.time + 1.5f; return Blink(); }
            return null;
        }

        // ---------------- fire geysers (and the pull)

        IEnumerator Geysers(bool pull)
        {
            Face(ToHero);
            var circles = new Vector3[GeyserCount];
            circles[0] = hero.transform.position;
            for (int i = 1; i < GeyserCount; i++)
            {
                Vector3 p = hero.transform.position + Quaternion.Euler(0f, i * 72f + Random.Range(-20f, 20f), 0f) * Vector3.forward * Random.Range(3.5f, 7.5f);
                circles[i] = NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas) ? hit.position : p;
            }
            foreach (var c in circles) BossTelegraphs.Circle(c, GeyserRadius, GeyserDelay, Fire);
            VFX.SpellVfx.CastCharge(transform, DamageType.Fire, GeyserDelay);
            AudioDirector.Play(SfxKind.HitMagic, 0.7f, 0.6f, transform.position);
            float t = 0f;
            bool pulled = false;
            while (t < GeyserDelay)
            {
                t += Time.deltaTime;
                if (pull && !pulled && t >= PullAt && hero != null && hero.IsAlive)
                {
                    pulled = true;
                    // "Closer!": the nearest circle he isn't standing in
                    int best = -1; float bd = float.MaxValue;
                    for (int i = 0; i < circles.Length; i++)
                    {
                        float dd = (circles[i] - hero.transform.position).sqrMagnitude;
                        if (dd > GeyserRadius * GeyserRadius && dd < bd) { bd = dd; best = i; }
                    }
                    if (best >= 0)
                    {
                        Vector3 from = hero.transform.position;
                        hero.Movement.Stop();
                        hero.Movement.Warp(circles[best]);
                        VFX.SpellVfx.Bolt(from + Vector3.up, circles[best] + Vector3.up, Violet, false);
                        AudioDirector.Play(SfxKind.Whisper, 0.8f, 0.8f, circles[best]);
                        Core.UIMessageEvent.Warn("“Closer!”");
                    }
                }
                yield return null;
            }
            foreach (var c in circles)
            {
                VFX.SpellVfx.Burst(c + Vector3.up * 0.2f, GeyserRadius, Fire);
                VFX.SpellVfx.Impact(c + Vector3.up * 1.2f, DamageType.Fire, 1.4f);
            }
            AudioDirector.Play(SfxKind.Fire, 1f, 0.8f, hero.transform.position);
            foreach (var c in circles)
                if (HeroWithin(c, GeyserRadius))
                {
                    var info = Hit(ai.Definition.attackDamage * GeyserShare, DamageType.Fire);
                    info.knockback = 3f;
                    hero.Damageable.ApplyDamage(info);
                    break;   // one geyser's worth, however many overlap
                }
            yield return Wait(0.3f);
        }

        // ---------------- the shield

        IEnumerator RaiseShield()
        {
            Shield = ShieldStrength;
            shieldUntil = Time.time + ShieldSeconds;
            if (body != null) body.Intercept = Soak;
            VFX.SpellVfx.HolyLight(transform.position, 2.2f);
            AudioDirector.Play(SfxKind.Sting, 0.7f, 1.2f, transform.position);
            yield return Wait(0.6f);
        }

        bool Soak(DamageInfo info)
        {
            if (!Shielded) { DropShield(); return false; }
            Shield -= Mathf.Max(0f, info.amount);
            Core.EventBus.Publish(new DamageEvent { position = transform.position + Vector3.up * 2f, amount = 0f, immune = true, type = info.type });
            if (Shield <= 0f) DropShield();
            return true;
        }

        void DropShield()
        {
            Shield = 0f;
            if (body != null && body.Intercept == (System.Func<DamageInfo, bool>)Soak) body.Intercept = null;
        }

        void LateUpdate()
        {
            if (Shield > 0f && !Shielded) DropShield();
            if (Shielded && Time.time >= nextShieldFx) { nextShieldFx = Time.time + 0.3f; VFX.SpellVfx.Burst(transform.position + Vector3.up * 0.2f, 1.3f, Violet); }
        }

        // ---------------- the teleport

        IEnumerator Blink()
        {
            VFX.SpellVfx.CastCharge(transform, DamageType.Spirit, 1f);
            yield return Wait(1f);
            Vector3 from = transform.position;
            Vector3 away = transform.position - hero.transform.position; away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = transform.forward;
            Vector3 to = from;
            for (int tries = 0; tries < 12; tries++)
            {
                Vector3 dir = Quaternion.Euler(0f, Random.Range(-110f, 110f), 0f) * away.normalized;
                Vector3 p = hero.transform.position + dir * Random.Range(9f, 13f);
                if ((p - arenaCenter).sqrMagnitude > arenaRadius * arenaRadius) continue;
                if (!NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas)) continue;
                to = hit.position; break;
            }
            if (ai.Agent != null && ai.Agent.isOnNavMesh) ai.Agent.Warp(to); else transform.position = to;
            VFX.SpellVfx.Blink(from, to);
            AudioDirector.Play(SfxKind.HitMagic, 0.6f, 1.3f, to);
            Face(ToHero);
        }

        protected override void Cleanup() { }


        /// <summary>The fight stops (the medallion, a restart): the shield goes, nothing left burning.</summary>
        public void Stand()
        {
            DropShield();
            StopAllCoroutines();
            if (ai != null) ai.SkillBusy = false;
            nextGeysers = Time.time + 3f; nextShield = Time.time + 14f; nextBlink = Time.time + 5f;
        }
    }
}
