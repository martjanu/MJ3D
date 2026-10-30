using System.Collections;
using Ashvale.Audio;
using Ashvale.Combat;
using Ashvale.Core;
using UnityEngine;

namespace Ashvale.AI
{
    /// <summary>
    /// Her, as the government's battle mage (Chapter IX; Elin or Lira): plain spells at first — bolts (her ranged
    /// attack) and a blast on the ground — then, once she has lost <see cref="ChainsFrom"/> of her health, the chain
    /// magic she kept from everyone: golden chains along the ground that bind whoever they catch, a lash of chains, and
    /// a shield of light. The hero never gets this book.
    /// </summary>
    public class HerSkills : EnemySkillSet
    {
        public const float ChainsFrom = 0.4f;
        public const float ShieldStrength = 2500f, ShieldSeconds = 6f;
        static readonly Color Gold = new Color(1f, 0.85f, 0.35f), White = new Color(1f, 0.97f, 0.88f);
        float nextBlast, nextBind, nextLash, nextShield, shieldLeft, shieldUntil;
        bool chainsAnnounced;
        Damageable body;
        protected override bool Unstoppable => true;

        /// <summary>Her chain magic is out (she's lost 40 % of her health).</summary>
        public bool Chains => body != null && body.Health.Current <= body.Health.Max * (1f - ChainsFrom);
        public float Shield => Time.time < shieldUntil ? shieldLeft : 0f;

        protected override void Start()
        {
            base.Start();
            body = GetComponent<Damageable>();
            nextBlast = Time.time + 3f; nextBind = nextLash = nextShield = Time.time + 2f;
        }

        protected override IEnumerator Pick(float d)
        {
            if (Chains)
            {
                if (!chainsAnnounced)
                {
                    chainsAnnounced = true;
                    UIMessageEvent.Warn("Golden chains of light uncoil from her arms.");
                    AudioDirector.Play(SfxKind.Sting, 0.9f, 1.3f, transform.position);
                }
                if (Time.time >= nextShield && Shield <= 0f) { nextShield = Time.time + 18f; nextSkill = Time.time + 1f; return RaiseShield(); }
                if (Time.time >= nextBind) { nextBind = Time.time + 7f; nextSkill = Time.time + 2f; return Bind(); }
                if (d <= 10f && Time.time >= nextLash) { nextLash = Time.time + 5f; nextSkill = Time.time + 1.6f; return Lash(); }
            }
            if (Time.time >= nextBlast) { nextBlast = Time.time + (Chains ? 6f : 4.5f); nextSkill = Time.time + 1.8f; return Blast(); }
            return null;
        }

        IEnumerator Blast()
        {
            Vector3 at = hero.transform.position;
            BossTelegraphs.Circle(at, 2.6f, 1.1f, White);
            VFX.SpellVfx.CastCharge(transform, DamageType.Holy, 1.1f);
            yield return Wait(1.1f);
            VFX.SpellVfx.HolyLight(at, 2.6f);
            if (HeroWithin(at, 2.6f)) hero.Damageable.ApplyDamage(Hit(ai.Definition.attackDamage * 3f, DamageType.Holy));
        }

        /// <summary>Golden chains along the ground toward him: caught, he's bound in place for a few seconds.</summary>
        IEnumerator Bind()
        {
            Vector3 from = transform.position, dir = ToHero.normalized;
            float len = Mathf.Min(16f, ToHero.magnitude + 3f);
            Face(dir);
            BossTelegraphs.Strip(from, dir, len, 1.2f, 0.9f, Gold);
            yield return Wait(0.9f);
            VFX.SpellVfx.Bolt(from + Vector3.up * 0.4f, from + dir * len + Vector3.up * 0.4f, Gold, false);
            AudioDirector.Play(SfxKind.Creak, 1f, 1.6f, hero.transform.position);
            if (HeroOnStrip(from, dir, len, 1.2f))
            {
                var info = Hit(ai.Definition.attackDamage * 1.5f, DamageType.Holy);
                info.rootSeconds = 2.6f;
                hero.Damageable.ApplyDamage(info);
                UIMessageEvent.Warn("Chains of light pin you where you stand!");
            }
        }

        /// <summary>A lash of chains in an arc in front of her.</summary>
        IEnumerator Lash()
        {
            Face(ToHero);
            Vector3 at = transform.position + ToHero.normalized * 3f;
            BossTelegraphs.Circle(at, 3.4f, 0.75f, Gold);
            yield return Wait(0.75f);
            VFX.SpellVfx.Burst(at + Vector3.up * 0.3f, 3.4f, Gold);
            if (HeroWithin(at, 3.4f))
            {
                var info = Hit(ai.Definition.attackDamage * 2.6f, DamageType.Holy);
                info.knockback = 3f;
                hero.Damageable.ApplyDamage(info);
            }
        }

        IEnumerator RaiseShield()
        {
            shieldLeft = ShieldStrength; shieldUntil = Time.time + ShieldSeconds;
            if (body != null) body.Intercept = Soak;
            VFX.SpellVfx.HolyLight(transform.position, 2f);
            yield return Wait(0.4f);
        }

        bool Soak(DamageInfo info)
        {
            if (Time.time >= shieldUntil || shieldLeft <= 0f) { if (body != null) body.Intercept = null; return false; }
            shieldLeft -= Mathf.Max(0f, info.amount);
            VFX.SpellVfx.Impact(transform.position + Vector3.up * 1.2f, DamageType.Holy, 0.6f, Gold);
            if (shieldLeft <= 0f && body != null) body.Intercept = null;
            return true;
        }

        protected override void Cleanup() { }
    }
}
