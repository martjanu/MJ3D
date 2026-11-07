using System.Collections;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.UI;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// A prisoner's trick in a fight (2026-11-07, the user: "people should have some skills"), one each at most
    /// (<see cref="PitWorld.SkillOf"/>), every move shown on the ground first like the other enemies':
    /// <list type="bullet">
    /// <item><b>Brawler</b> — RUSH: a head-down charge along a red strip; it knocks him back.</item>
    /// <item><b>Chain</b> — SWEEP: the chain swung round in a wide ring.</item>
    /// <item><b>Poisoner</b> — SPIT: a gob of rot lobbed where he stands; it poisons.</item>
    /// <item><b>Thief</b> — SNATCH: close in, a thing from his off hand or a pocket (never the weapon), and away. Killing
    /// them gets it back (it falls where they fall).</item>
    /// <item><b>Mad</b> — a dark bolt muttered at him; half of them leave a scroll when they die.</item>
    /// </list>
    /// </summary>
    public class PrisonerSkills : EnemySkillSet
    {
        public PrisonerSkill kind;
        public PitPrisoner prisoner;
        float nextMove;
        bool stole;

        static readonly Color Red = new Color(0.85f, 0.25f, 0.2f), Rot = new Color(0.55f, 0.75f, 0.25f), Dark = new Color(0.35f, 0.2f, 0.5f);

        protected override float FirstDelay => Random.Range(2f, 4f);

        protected override void Start()
        {
            base.Start();
            nextMove = Time.time + Random.Range(2f, 4f);
        }

        protected override IEnumerator Pick(float d)
        {
            if (Time.time < nextMove) return null;
            switch (kind)
            {
                case PrisonerSkill.Brawler: if (d >= 2.5f && d <= 8f) return Next(7f, Rush()); break;
                case PrisonerSkill.Chain: if (d <= 2.8f) return Next(5.5f, Sweep()); break;
                case PrisonerSkill.Poisoner: if (d <= 9f) return Next(8f, Spit()); break;
                case PrisonerSkill.Thief: if (!stole && d <= 2.5f) return Next(20f, Snatch()); break;
                case PrisonerSkill.Mad: if (d >= 2f && d <= 10f) return Next(6.5f, Bolt()); break;
            }
            return null;
        }

        IEnumerator Next(float cooldown, IEnumerator move)
        {
            nextMove = Time.time + cooldown * Random.Range(0.85f, 1.2f);
            nextSkill = Time.time + 1.2f;
            return move;
        }

        float Blow => ai.Definition != null ? ai.Definition.attackDamage : 6f;

        IEnumerator Rush()
        {
            Vector3 dir = ToHero.normalized;
            Face(dir);
            float length = Mathf.Min(8f, ToHero.magnitude + 1.5f);
            BossTelegraphs.Strip(transform.position, dir, length, 1.3f, 0.55f, Red);
            if (prisoner != null && Random.value < 0.5f) prisoner.Bark("Hrraah!");
            yield return Wait(0.55f);
            bool hit = false; float moved = 0f, speed = length / 0.35f;
            while (moved < length)
            {
                float step = Mathf.Min(speed * Time.deltaTime, length - moved);
                Slide(dir * step); moved += step;
                if (!hit && HeroWithin(transform.position, 1.3f))
                {
                    hit = true;
                    var info = Hit(Blow * 1.5f, DamageType.Physical); info.knockback = 3f;
                    hero.Damageable.ApplyDamage(info);
                }
                yield return null;
            }
            yield return Wait(0.4f);
        }

        IEnumerator Sweep()
        {
            const float R = 2.8f;
            BossTelegraphs.Circle(transform.position, R, 0.5f, Red);
            Audio.AudioDirector.Play(Audio.SfxKind.ChainRattle, 0.6f, 1.1f, transform.position);
            yield return Wait(0.5f);
            for (float a = 0f; a < 360f; a += 720f * Time.deltaTime) { transform.Rotate(0f, 720f * Time.deltaTime, 0f); yield return null; }
            if (HeroWithin(transform.position, R)) { var info = Hit(Blow * 1.25f, DamageType.Physical); info.knockback = 1.5f; hero.Damageable.ApplyDamage(info); }
            yield return Wait(0.3f);
        }

        IEnumerator Spit()
        {
            Vector3 at = hero.transform.position;
            Face(at - transform.position);
            BossTelegraphs.Circle(at, 1.4f, 0.8f, Rot);
            yield return Wait(0.8f);
            VFX.SpellVfx.Burst(at + Vector3.up * 0.2f, 0.8f, Rot);
            if (HeroWithin(at, 1.4f))
            {
                hero.Damageable.ApplyDamage(Hit(Blow * 0.6f, DamageType.Physical));
                if (Survival.HeroPoison.Current != null) Survival.HeroPoison.Current.Add(0.06f);
                UIMessageEvent.Warn("Rot in the wound. You feel sick.");
            }
        }

        IEnumerator Snatch()
        {
            var m = PitManager.Current;
            if (m == null || prisoner == null || prisoner.Data == null) yield break;
            var d = m.World.Data;
            HandPlace? from = null;
            foreach (var p in new[] { HandPlace.Pocket1, HandPlace.Pocket2, HandPlace.Off })
                if (!PitItems.IsEmpty(PitItems.At(d, p)) && !PitItems.IsWeapon(PitItems.At(d, p).id)) { from = p; break; }
            if (from == null || !string.IsNullOrEmpty(prisoner.Data.offHand)) yield break;
            yield return Wait(0.25f);
            if (!HeroWithin(transform.position, 2.7f)) yield break;
            var h = PitItems.At(d, from.Value);
            string id = h.id;
            h.portions -= PitItems.TakeAmount(h);
            if (h.portions <= 0.001f) PitItems.Drop(d, from.Value);
            if (id == PitItems.Rope && !prisoner.Data.rope) prisoner.Data.rope = true;   // a rope is a rope: they keep it as their own
            else PitWorld.AddOff(prisoner.Data, id);
            prisoner.Data.favour -= 2;
            stole = true;
            m.HandsChanged();
            UIMessageEvent.Warn("They snatched your " + PitItems.Name(id) + "!");
            prisoner.Bark("Mine now!");
            // and away, as fast as they can
            Vector3 away = transform.position - ToHero.normalized * 7f;
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                Vector3 step = (away - transform.position); step.y = 0f;
                if (step.magnitude < 0.3f) break;
                Slide(step.normalized * 5.5f * Time.deltaTime);
                Face(step);
                yield return null;
            }
        }

        IEnumerator Bolt()
        {
            Vector3 dir = ToHero.normalized;
            Face(dir);
            if (prisoner != null && Random.value < 0.4f) prisoner.Bark(Random.value < 0.5f ? "The dark listens to me!" : "Shhh. Shhh. SHHH!");
            VFX.SpellVfx.Burst(transform.position + Vector3.up * 1.4f, 0.5f, Dark);
            yield return Wait(0.5f);
            Arrow(ToHero.normalized, Blow * 1.1f, 9f, 12f, Dark, 0.5f, DamageType.Necrotic);
            yield return Wait(0.3f);
        }
    }
}
