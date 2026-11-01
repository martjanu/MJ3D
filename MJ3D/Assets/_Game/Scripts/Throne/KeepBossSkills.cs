using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Audio;
using Ashvale.Combat;
using Ashvale.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Throne
{
    /// <summary>Moves shared by the Keep's bosses: a circle under the hero, a strip at him, and hitting whoever stands there.</summary>
    public abstract class KeepSkillSet : EnemySkillSet
    {
        protected override bool Unstoppable => true;
        protected float Damage => ai != null && ai.Definition != null ? ai.Definition.attackDamage : 150f;
        protected Vector3 HeroAt => hero != null ? hero.transform.position : transform.position;

        protected DamageInfo Info(float share, DamageType type, float knock = 0f)
        {
            var i = DamageInfo.Simple(Damage * share * EnemyAI.GlobalDamageMultiplier, type, gameObject);
            i.knockback = knock;
            return i;
        }

        protected IEnumerator Slam(Vector3 c, float radius, float delay, float share, Color col, DamageType type = DamageType.Physical, float knock = 2f)
        {
            BossTelegraphs.Circle(c + Vector3.up * 0.03f, radius, delay, col);
            yield return Wait(delay);
            ShadowBoss.HitInfo(c, radius, Info(share, type, knock));
            VFX.SpellVfx.Burst(c + Vector3.up * 0.3f, radius * 0.6f, col);
            AudioDirector.Play(SfxKind.Collapse, 0.6f, 1.1f, c);
            if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.12f);
        }

        protected IEnumerator Charge(float length, float width, float delay, float share, Color col)
        {
            Vector3 from = transform.position, dir = ToHero.normalized;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            Face(dir);
            BossTelegraphs.Strip(from + Vector3.up * 0.03f, dir, length, width, delay, col);
            yield return Wait(delay);
            bool hit = false;
            for (float went = 0f, speed = length / 0.4f; went < length; went += speed * Time.deltaTime)
            {
                Slide(dir * speed * Time.deltaTime);
                if (!hit && HeroOnStrip(from, dir, went + 1f, width * 0.5f) && (HeroAt - transform.position).magnitude < 2f + width * 0.5f)
                { hit = true; hero.Damageable.ApplyDamage(Info(share, DamageType.Physical, 3f)); }
                yield return null;
            }
            AudioDirector.Play(SfxKind.Thud, 0.7f, 0.7f, transform.position);
        }

        protected static KeepManager Keep => KeepManager.Current;
    }

    /// <summary>The Royal Guard's captain at the Great Doors (a mini-boss; design part 4): a halberd sweep, a shield
    /// bash, and a call to the crossbows on the balconies.</summary>
    public class GuardCaptainSkills : KeepSkillSet
    {
        static readonly Color Gold = new Color(1f, 0.85f, 0.45f);
        float nextSweep, nextBash, nextCall;
        protected override void Start() { base.Start(); nextSweep = Time.time + 3f; nextBash = Time.time + 6f; nextCall = Time.time + 12f; }

        protected override IEnumerator Pick(float d)
        {
            if (Time.time >= nextCall) { nextCall = Time.time + 18f; nextSkill = Time.time + 1.5f; return Call(); }
            if (d < 6f && Time.time >= nextSweep) { nextSweep = Time.time + 5f; nextSkill = Time.time + 1.8f; return Slam(transform.position + ToHero.normalized * 2.4f, 3.2f, 0.9f, 1.3f, Gold); }
            if (d < 12f && Time.time >= nextBash) { nextBash = Time.time + 8f; nextSkill = Time.time + 2f; return Charge(9f, 2.4f, 0.9f, 1.4f, Gold); }
            return null;
        }

        IEnumerator Call()
        {
            AudioDirector.Play(SfxKind.Horn, 0.7f, 1.1f, transform.position);
            UIMessageEvent.Warn("The captain bellows at the balconies — crossbows!");
            for (int i = 0; i < 4; i++)
            {
                Vector3 c = HeroAt + (i == 0 ? Vector3.zero : Random.insideUnitSphere.normalized * 3f); c.y = HeroAt.y;
                StartCoroutine(Slam(c, 2f, 1.1f, 0.7f, Gold, DamageType.Physical, 0f));
                yield return Wait(0.25f);
            }
        }
    }

    /// <summary>
    /// Marshal Garran Stroud (design part 4): heavy plate and a war-hammer. Hammer blows that crack the floor, a charge,
    /// a battle-cry that hardens him and his men (telegraphed; a blow to his back breaks it), and the Elite Barracks'
    /// soldiers called in at two marks.
    /// </summary>
    public class StroudSkills : KeepSkillSet
    {
        static readonly Color Red = new Color(1f, 0.45f, 0.3f);
        float nextHammer, nextCharge, nextCry, cryUntil;
        int called;
        protected override void Start()
        {
            base.Start();
            nextHammer = Time.time + 3f; nextCharge = Time.time + 7f; nextCry = Time.time + 14f;
            if (ai != null) ai.Damageable.Intercept = info => Time.time < cryUntil && info.source != null && !FromBehind(info.source.transform.position) && Random.value < 0.5f;
        }

        bool FromBehind(Vector3 p) { var d = p - transform.position; d.y = 0f; return Vector3.Dot(d.normalized, transform.forward) < -0.3f; }

        protected override IEnumerator Pick(float d)
        {
            float hp = ai.Damageable.Health.Ratio;
            if ((called == 0 && hp < 0.66f) || (called == 1 && hp < 0.33f)) { called++; nextSkill = Time.time + 1.5f; return CallMen(); }
            if (Time.time >= nextCry) { nextCry = Time.time + 22f; nextSkill = Time.time + 2f; return Cry(); }
            if (d < 7f && Time.time >= nextHammer) { nextHammer = Time.time + 4.5f; nextSkill = Time.time + 1.6f; return Hammer(); }
            if (d > 5f && d < 16f && Time.time >= nextCharge) { nextCharge = Time.time + 9f; nextSkill = Time.time + 2f; return Charge(13f, 2.6f, 1.0f, 1.5f, Red); }
            return null;
        }

        IEnumerator Hammer()
        {
            Face(ToHero);
            var a = GetComponentInChildren<Animator>(); if (a != null) a.SetTrigger("Attack");
            yield return Slam(transform.position + ToHero.normalized * 2.6f, 3.4f, 1.0f, 1.6f, Red, DamageType.Physical, 3f);
            // the cracks run on: two more blows down the line
            Vector3 dir = transform.forward;
            for (int i = 1; i <= 2; i++) StartCoroutine(Slam(transform.position + dir * (2.6f + i * 3.4f), 2.4f, 0.5f + i * 0.2f, 0.9f, Red));
        }

        IEnumerator Cry()
        {
            AudioDirector.Play(SfxKind.BossRoar, 1f, 0.7f, transform.position);
            UIMessageEvent.Warn("Stroud roars a battle-cry: his plate rings like a bell. Hit him from behind!");
            BossTelegraphs.Circle(transform.position + Vector3.up * 0.03f, 6f, 0.8f, Red);
            yield return Wait(0.8f);
            cryUntil = Time.time + 8f;
            foreach (var e in EnemyAI.All) if (e != null && !e.IsDead && e != ai && (e.transform.position - transform.position).sqrMagnitude < 18f * 18f) e.Damageable.Heal(e.Damageable.Health.Max * 0.15f);
            VFX.SpellVfx.Burst(transform.position + Vector3.up * 1f, 3f, Red);
        }

        IEnumerator CallMen()
        {
            AudioDirector.Play(SfxKind.Horn, 1f, 0.8f, transform.position);
            UIMessageEvent.Warn("\"Barracks! To me!\" Doors bang open at the end of the hall.");
            if (Keep != null) Keep.StroudCallsMen(called);
            yield return Wait(1f);
        }
    }

    /// <summary>
    /// Lord Chancellor Cassius Graive (design part 4): no weapon; law magic. "Verdict" marks close on the hero and chain him
    /// if he's still inside; he summons a court of spectral jurors and hides behind the bench while they stand (his shield
    /// holds while any juror is up).
    /// </summary>
    public class GraiveSkills : KeepSkillSet
    {
        static readonly Color Law = new Color(0.85f, 0.9f, 1f);
        float nextVerdict, nextCourt;
        readonly List<EnemyAI> jurors = new List<EnemyAI>();
        GameObject shield;

        protected override void Start()
        {
            base.Start();
            nextVerdict = Time.time + 3f; nextCourt = Time.time + 6f;
            if (ai != null) ai.Damageable.Intercept = info => Shielded;
        }

        bool Shielded { get { jurors.RemoveAll(j => j == null || j.IsDead); bool on = jurors.Count > 0; if (shield != null) shield.SetActive(on); return on; } }


        protected override IEnumerator Pick(float d)
        {
            if (!Shielded && Time.time >= nextCourt) { nextCourt = Time.time + 26f; nextSkill = Time.time + 2f; return Court(); }
            if (Time.time >= nextVerdict) { nextVerdict = Time.time + (Shielded ? 4.5f : 3.2f); nextSkill = Time.time + 1.6f; return Verdict(); }
            return null;
        }

        IEnumerator Verdict()
        {
            Vector3 c = HeroAt;
            AudioDirector.Play(SfxKind.Bell, 0.6f, 0.7f, c);
            UIMessageEvent.Show("\"Guilty.\"", Law);
            BossTelegraphs.Circle(c + Vector3.up * 0.03f, 3f, 1.5f, Law);
            yield return Wait(1.5f);
            var info = Info(1.1f, DamageType.Holy); info.rootSeconds = 2f;
            ShadowBoss.HitInfo(c, 3f, info);
            VFX.SpellVfx.Bolt(c + Vector3.up * 6f, c, Law);
            AudioDirector.Play(SfxKind.ChainRattle, 0.8f, 0.9f, c);
        }

        IEnumerator Court()
        {
            UIMessageEvent.Warn("\"The court will rise.\" Grey jurors gather out of the air — while they sit, he can't be touched.");
            AudioDirector.Play(SfxKind.Whisper, 0.9f, 0.7f, transform.position);
            if (Keep != null) jurors.AddRange(Keep.GraiveSummonsCourt());
            if (shield == null) shield = ThroneProps.Shield(transform, 1.4f);
            shield.SetActive(true);
            yield return Wait(1f);
        }

        void OnDestroy() { foreach (var j in jurors) if (j != null && !j.IsDead) j.Damageable.Kill(); }
    }

    /// <summary>Kestrel Dunne (design: the hero's own fight on the Magic floor): young, fast, violet lightning, blinks.
    /// The Crystal Chamber's crystals shield her until they are broken.</summary>
    public class KestrelSkills : KeepSkillSet
    {
        float nextBolt, nextBlink, nextStorm;
        protected override void Start()
        {
            base.Start();
            nextBolt = Time.time + 2f; nextBlink = Time.time + 6f; nextStorm = Time.time + 10f;
            if (ai != null) ai.Damageable.Intercept = info => Keep != null && Keep.KestrelShielded;
        }

        protected override IEnumerator Pick(float d)
        {
            if (Time.time >= nextBlink && d < 5f) { nextBlink = Time.time + 7f; nextSkill = Time.time + 0.8f; return Blink(); }
            if (Time.time >= nextStorm) { nextStorm = Time.time + 12f; nextSkill = Time.time + 2f; return Storm(); }
            if (Time.time >= nextBolt) { nextBolt = Time.time + 3f; nextSkill = Time.time + 1.2f; return Bolt(); }
            return null;
        }

        IEnumerator Bolt()
        {
            Vector3 from = transform.position, dir = ToHero.normalized;
            Face(dir);
            BossTelegraphs.Strip(from + Vector3.up * 0.03f, dir, 16f, 1.8f, 0.7f, ShadowForm.Rim);
            yield return Wait(0.7f);
            VFX.SpellVfx.Bolt(from + Vector3.up * 1.4f, from + dir * 16f + Vector3.up * 1f, ShadowForm.Rim);
            AudioDirector.Play(SfxKind.HitMagic, 0.8f, 1.4f, from);
            if (HeroOnStrip(from, dir, 16f, 0.9f)) hero.Damageable.ApplyDamage(Info(1.1f, DamageType.Lightning));
        }

        IEnumerator Storm()
        {
            UIMessageEvent.Warn("Kestrel throws her hands up: the air crackles violet.");
            for (int i = 0; i < 5; i++)
            {
                Vector3 c = HeroAt + (i == 0 ? Vector3.zero : Random.insideUnitSphere * 4f); c.y = HeroAt.y;
                BossTelegraphs.Circle(c + Vector3.up * 0.03f, 2f, 1f, ShadowForm.Rim);
                var cc = c;
                StartCoroutine(Strike(cc));
                yield return Wait(0.3f);
            }
        }

        IEnumerator Strike(Vector3 c)
        {
            yield return Wait(1f);
            ShadowBoss.HitInfo(c, 2f, Info(0.8f, DamageType.Lightning));
            VFX.SpellVfx.Bolt(c + Vector3.up * 10f, c, ShadowForm.Rim);
            AudioDirector.Play(SfxKind.HitMagic, 0.6f, 1.6f, c);
        }

        IEnumerator Blink()
        {
            Vector3 from = transform.position;
            Vector3 to = from - ToHero.normalized * 9f;
            if (NavMesh.SamplePosition(to, out var hit, 4f, NavMesh.AllAreas)) to = hit.position; else yield break;
            VFX.SpellVfx.Blink(from, to);
            if (ai.Agent != null && ai.Agent.isOnNavMesh) ai.Agent.Warp(to); else transform.position = to;
            AudioDirector.Play(SfxKind.HitMagic, 0.5f, 1.8f, to);
            yield return Wait(0.3f);
        }
    }

    /// <summary>Archmagister Lucan Mire (design part 4): violet crystal spells. Crystals grow out of the floor and fire at
    /// the hero; he hides behind them (shielded while two or more stand), so they have to be broken to reach him.</summary>
    public class MireSkills : KeepSkillSet
    {
        float nextGrow, nextShards;
        readonly List<EnemyAI> crystals = new List<EnemyAI>();
        GameObject shield;

        protected override void Start()
        {
            base.Start();
            nextGrow = Time.time + 2f; nextShards = Time.time + 6f;
            if (ai != null) ai.Damageable.Intercept = info => Hidden;
        }

        bool Hidden { get { crystals.RemoveAll(c => c == null || c.IsDead); bool on = crystals.Count >= 2; if (shield != null) shield.SetActive(on); return on; } }

        protected override IEnumerator Pick(float d)
        {
            if (crystals.Count < 2 && Time.time >= nextGrow) { nextGrow = Time.time + 14f; nextSkill = Time.time + 2f; return Grow(); }
            if (Time.time >= nextShards) { nextShards = Time.time + 4f; nextSkill = Time.time + 1.4f; return Shards(); }
            return null;
        }

        IEnumerator Grow()
        {
            UIMessageEvent.Warn("Mire spreads his violet-veined hands. Crystals push up out of the floor around him.");
            AudioDirector.Play(SfxKind.Rumble, 0.7f, 1.4f, transform.position);
            if (Keep != null) crystals.AddRange(Keep.MireGrowsCrystals(transform.position));
            if (shield == null) shield = ThroneProps.Shield(transform, 1.3f);
            shield.SetActive(true);
            yield return Wait(1.2f);
        }

        IEnumerator Shards()
        {
            for (int i = 0; i < 3; i++)
            {
                Vector3 c = HeroAt + (i == 0 ? Vector3.zero : Random.insideUnitSphere * 3f); c.y = HeroAt.y;
                StartCoroutine(Spike(c));
                yield return Wait(0.35f);
            }
        }

        IEnumerator Spike(Vector3 c)
        {
            BossTelegraphs.Circle(c + Vector3.up * 0.03f, 1.8f, 1.1f, ShadowForm.Rim);
            yield return Wait(1.1f);
            ShadowBoss.HitInfo(c, 1.8f, Info(0.9f, DamageType.Physical));
            ThroneProps.CrystalSpike(c, 2.2f);
            AudioDirector.Play(SfxKind.Collapse, 0.4f, 1.8f, c);
        }

        void OnDestroy() { foreach (var c in crystals) if (c != null && !c.IsDead) c.Damageable.Kill(); }
    }

    /// <summary>Aurelian Vane (design: weak; he hides behind the Royal Guard and falls fast): he keeps away and throws a
    /// little gold light, and calls for his guard.</summary>
    public class VaneSkills : KeepSkillSet
    {
        float nextBolt, nextRun;
        protected override void Start() { base.Start(); nextBolt = Time.time + 3f; nextRun = Time.time + 1f; }

        protected override IEnumerator Pick(float d)
        {
            if (d < 5f && Time.time >= nextRun) { nextRun = Time.time + 6f; nextSkill = Time.time + 1f; return Run(); }
            if (Time.time >= nextBolt) { nextBolt = Time.time + 4f; nextSkill = Time.time + 1.2f; return Slam(HeroAt, 1.8f, 1.2f, 0.8f, new Color(1f, 0.85f, 0.45f), DamageType.Holy, 0f); }
            return null;
        }

        IEnumerator Run()
        {
            UIMessageEvent.Show("Vane scrambles back behind his guard. \"Hold them! HOLD them!\"", new Color(1f, 0.9f, 0.6f));
            Vector3 to = transform.position - ToHero.normalized * 7f;
            if (NavMesh.SamplePosition(to, out var hit, 4f, NavMesh.AllAreas) && ai.Agent != null && ai.Agent.isOnNavMesh) ai.Agent.SetDestination(hit.position);
            yield return Wait(1.2f);
        }
    }
}
