using System.Collections;
using Ashvale.AI;
using Ashvale.Audio;
using Ashvale.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Assault
{
    /// <summary>
    /// The three wardens of the Golden Gate (design §8; each as strong as a chapter boss, each best answered by a
    /// different one of the four). Every move is telegraphed on the ground first (<see cref="BossTelegraphs"/>):
    /// <list type="bullet">
    /// <item><b>The knight</b> (tower shield, halberd): a sweeping arc in front of him; a shield charge down a line.</item>
    /// <item><b>The mage</b> (light and chains): three lances of light; chains that root whoever stands in their circle;
    /// a blinding flare round her; she steps between her two balconies.</item>
    /// <item><b>The archer</b> (crossbow, on the gatehouse): a pinning bolt down a line; a volley over an area; smoke,
    /// and he's on the other side of the gatehouse.</item>
    /// </list>
    /// </summary>
    public class WardenSkills : EnemySkillSet
    {
        public enum Kind { Knight, Mage, Archer }
        public Kind kind;
        /// <summary>The mage's balconies / the archer's two posts on the gatehouse.</summary>
        public Vector3[] posts = new Vector3[0];
        public float hitDamage = 900f;

        static readonly Color Gold = new Color(1f, 0.85f, 0.4f), Light_ = new Color(1f, 0.95f, 0.7f), Steel = new Color(0.8f, 0.85f, 0.95f);
        float nextA, nextB, nextC;
        int post;

        protected override bool Unstoppable => true;
        protected override float FirstDelay => 2f;

        protected override void Start()
        {
            base.Start();
            nextA = Time.time + 2f; nextB = Time.time + 6f; nextC = Time.time + 10f;
        }

        protected override IEnumerator Pick(float d)
        {
            switch (kind)
            {
                case Kind.Knight:
                    if (d < 6f && Time.time >= nextA) { nextA = Time.time + 5f; nextSkill = Time.time + 2f; return Sweep(); }
                    if (Time.time >= nextB) { nextB = Time.time + 9f; nextSkill = Time.time + 2.5f; return Charge(); }
                    return null;
                case Kind.Mage:
                    if (Time.time >= nextC && posts.Length > 1) { nextC = Time.time + 14f; nextSkill = Time.time + 1.5f; return Step(); }
                    if (Time.time >= nextB) { nextB = Time.time + 8f; nextSkill = Time.time + 2f; return Chains(); }
                    if (d < 5f && Time.time >= nextA) { nextA = Time.time + 9f; nextSkill = Time.time + 2f; return Flare(); }
                    if (Time.time >= nextA - 4f) { nextA = Time.time + 5f; nextSkill = Time.time + 2f; return Lances(); }
                    return null;
                default:
                    if (Time.time >= nextC && posts.Length > 1 && d < 7f) { nextC = Time.time + 12f; nextSkill = Time.time + 1.5f; return Step(); }
                    if (Time.time >= nextB) { nextB = Time.time + 10f; nextSkill = Time.time + 2.5f; return Volley(); }
                    if (Time.time >= nextA) { nextA = Time.time + 4f; nextSkill = Time.time + 1.6f; return Pin(); }
                    return null;
            }
        }

        Vector3 HeroAt => hero != null ? hero.transform.position : transform.position;

        bool HeroIn(Vector3 c, float r) { var p = HeroAt; p.y = c.y; return (p - c).sqrMagnitude <= r * r; }

        void Hit(float share, float root = 0f, float stun = 0f)
        {
            if (hero == null || !hero.IsAlive) return;
            var info = DamageInfo.Simple(hitDamage * share, kind == Kind.Mage ? DamageType.Holy : DamageType.Physical, gameObject);
            info.rootSeconds = root; info.stunSeconds = stun;
            hero.Damageable.ApplyDamage(info);
        }

        // ---------------- the knight

        IEnumerator Sweep()
        {
            Face(ToHero);
            Vector3 c = transform.position + transform.forward * 2.5f;
            BossTelegraphs.Circle(c, 3.6f, 1.1f, Steel);
            AudioDirector.Play(SfxKind.Swing, 0.8f, 0.7f, transform.position);
            yield return new WaitForSeconds(1.1f);
            AudioDirector.Play(SfxKind.HitPhysical, 1f, 0.8f, c);
            if (HeroIn(c, 3.6f)) Hit(1.2f, 0f, 0.5f);
        }

        IEnumerator Charge()
        {
            Face(ToHero);
            Vector3 from = transform.position, dir = ToHero.normalized;
            BossTelegraphs.Strip(from, dir, 14f, 3f, 1.3f, Gold);
            AudioDirector.Play(SfxKind.BossRoar, 0.6f, 1.4f, from);
            yield return new WaitForSeconds(1.3f);
            Vector3 to = from + dir * 14f;
            if (NavMesh.SamplePosition(to, out var hit, 3f, NavMesh.AllAreas)) to = hit.position;
            bool struck = HeroOnStrip(from, dir, 14f, 1.5f);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime) { if (ai.Agent != null && ai.Agent.isOnNavMesh) ai.Agent.Warp(Vector3.Lerp(from, to, t / 0.35f)); yield return null; }
            if (struck) { Hit(1.5f, 0f, 1f); AudioDirector.Play(SfxKind.Thud, 1f, 0.7f, HeroAt); }
        }

        // ---------------- the mage

        IEnumerator Lances()
        {
            Face(ToHero);
            Vector3 from = transform.position, dir = ToHero.normalized;
            for (int i = -1; i <= 1; i++) BossTelegraphs.Strip(from, Quaternion.Euler(0f, i * 18f, 0f) * dir, 18f, 1.6f, 1f, Light_);
            VFX.SpellVfx.CastCharge(transform, DamageType.Holy, 1f);
            yield return new WaitForSeconds(1f);
            AudioDirector.Play(SfxKind.HitMagic, 0.9f, 1.3f, from);
            for (int i = -1; i <= 1; i++) if (HeroOnStrip(from, Quaternion.Euler(0f, i * 18f, 0f) * dir, 18f, 0.8f)) { Hit(0.9f); break; }
        }

        IEnumerator Chains()
        {
            Vector3 c = HeroAt;
            BossTelegraphs.Circle(c, 2.6f, 1.4f, Gold);
            AudioDirector.Play(SfxKind.ChainRattle, 0.8f, 1.2f, c);
            yield return new WaitForSeconds(1.4f);
            if (HeroIn(c, 2.6f)) { Hit(0.6f, 2.2f); Core.UIMessageEvent.Show("Chains of light pin you where you stand!", new Color(1f, 0.9f, 0.55f)); }
        }

        IEnumerator Flare()
        {
            BossTelegraphs.Circle(transform.position, 6f, 1.2f, Light_);
            yield return new WaitForSeconds(1.2f);
            AudioDirector.Play(SfxKind.Sting, 0.8f, 1.5f, transform.position);
            if (HeroIn(transform.position, 6f)) Hit(0.7f, 0f, 1.4f);
        }

        IEnumerator Step()
        {
            post = (post + 1) % posts.Length;
            Vector3 to = posts[post];
            BossTelegraphs.Patch(transform.position, 1.6f, kind == Kind.Mage ? Light_ : new Color(0.4f, 0.4f, 0.45f), 0.6f);
            AudioDirector.Play(kind == Kind.Mage ? SfxKind.Whisper : SfxKind.TrapGas, 0.7f, 1.2f, transform.position);
            yield return new WaitForSeconds(0.6f);
            if (ai.Agent != null) ai.Agent.Warp(to); else transform.position = to;
        }

        // ---------------- the archer

        IEnumerator Pin()
        {
            Face(ToHero);
            Vector3 from = transform.position, dir = ToHero.normalized;
            BossTelegraphs.Strip(from, dir, 26f, 1.2f, 0.9f, Steel);
            yield return new WaitForSeconds(0.9f);
            AudioDirector.Play(SfxKind.Musket, 0.5f, 1.8f, from);
            if (HeroOnStrip(from, dir, 26f, 0.6f)) { Hit(0.8f, 1.6f); Core.UIMessageEvent.Show("A bolt pins your cloak to the stones!", new Color(0.85f, 0.9f, 1f)); }
        }

        IEnumerator Volley()
        {
            Vector3 c = HeroAt;
            var spots = new Vector3[5];
            for (int i = 0; i < spots.Length; i++) spots[i] = c + (i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 3.2f);
            foreach (var s in spots) BossTelegraphs.Circle(s, 1.8f, 1.6f, Steel);
            AudioDirector.Play(SfxKind.Swing, 0.6f, 1.6f, transform.position);
            yield return new WaitForSeconds(1.6f);
            AudioDirector.Play(SfxKind.HitPhysical, 0.8f, 1.4f, c);
            foreach (var s in spots) if (HeroIn(s, 1.8f)) { Hit(0.9f); break; }
        }

    }
}
