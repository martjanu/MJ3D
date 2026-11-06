using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// Sleeping in a Pit bed (2026-11-06, the user; <see cref="PitBed"/>): through the night to dawn, or six hours by day.
    /// If the platform comes down (or goes up) while he sleeps, there's a chance a floor-mate comes for him in his sleep:
    /// the first blow wakes him, a second later he's out of the bed and can fight, and the sleep is spoiled.
    /// </summary>
    public partial class PitManager
    {
        /// <summary>The chance he's set on when the platform passes while he sleeps.</summary>
        public const float SleepAmbushChance = 0.4f;
        bool sleeping;

        public void SleepInBed(PitBed bed)
        {
            var hero = Hero.Current;
            var s = GameSession.Current;
            if (bed == null || hero == null || !hero.IsAlive || s == null || Aboard || hopping || roping || sleeping || PitHero.Busy) return;
            if (!hero.TryGetComponent(out Survival.HeroRest rest)) return;
            float now = s.Clock.Hour;
            float hours = Survival.HeroRest.IsNightHour(now) ? Mathf.Min(10f, Survival.HeroRest.HoursUntil(now, 6f)) : 6f;
            var attacker = PlatformDuring(now, hours) && Random.value < SleepAmbushChance ? PickSleeper(hero) : null;
            float slept = attacker != null ? hours * Random.Range(0.3f, 0.7f) : hours;   // woken part of the way through
            if (!rest.SleepInPit(slept, "You lie down on the bed. Straw, and a blanket that almost keeps the cold out...",
                                 attacker != null ? "A blow wakes you!" : "You wake on a real bed, rested. Almost like before.")) return;
            StartCoroutine(InBed(hero, rest, bed, attacker));
        }

        /// <summary>The platform runs (or is running) at some point while he'd sleep.</summary>
        bool PlatformDuring(float now, float hours)
        {
            if (run != Run.Idle) return true;
            float end = now + hours;
            if (World.Data.lastRunDay != World.Data.day && now < 22f && end > PlatformHour) return true;   // today's run, still to come
            return end > 24f + PlatformHour;                                                             // tomorrow morning's
        }

        /// <summary>Who comes for a sleeper: the cruel, the ones who'd attack anyway, the starving; else anyone (never Corvin).</summary>
        static PitPrisoner PickSleeper(Hero hero)
        {
            var bad = new List<PitPrisoner>(); var any = new List<PitPrisoner>();
            foreach (var pp in PitPrisoner.Present)
            {
                if (pp == null || pp.Data == null || !pp.Data.alive || pp.Data.id == PitWorld.CorvinId) continue;
                any.Add(pp);
                if (pp.Data.temper == 2 || pp.Data.reaction == (int)Reaction.Attacks || pp.Data.satiety < 0.35f) bad.Add(pp);
            }
            var from = bad.Count > 0 ? bad : any;
            return from.Count > 0 ? from[Random.Range(0, from.Count)] : null;
        }

        IEnumerator InBed(Hero hero, Survival.HeroRest rest, PitBed bed, PitPrisoner attacker)
        {
            sleeping = true;
            var t = hero.transform;
            hero.Movement.Stop();
            hero.Movement.Agent.enabled = false;
            t.position = bed.LiePoint; t.rotation = bed.transform.rotation;
            var anim = Anim(hero);
            AnimCue.Fire(anim, "LieDown", null);
            yield return null;
            while (rest.IsBusy) yield return null;
            if (attacker != null && attacker.Data != null && attacker.Data.alive && hero.IsAlive)
            {
                // he's over the bed when it lands: the first blow wakes him
                var ai = attacker.GetComponent<EnemyAI>();
                var stand = bed.Beside + bed.transform.forward * 0.4f;
                attacker.transform.position = stand;
                if (ai != null)
                {
                    ai.Passive = false;
                    float dmg = ai.Definition != null ? ai.Definition.attackDamage : 6f;
                    hero.Damageable.ApplyDamage(new DamageInfo { amount = dmg, type = DamageType.Physical, source = attacker.gameObject, hitPoint = t.position + Vector3.up * 0.4f });
                }
                Audio.AudioDirector.Play(Audio.SfxKind.HitPhysical, 1f, 1f, t.position);
                UIMessageEvent.Warn("Someone's on you in the dark!");
                yield return new WaitForSeconds(1f);   // a second to come to
            }
            AnimCue.Fire(anim, "Stand", null);
            // out of the bed
            Vector3 a = t.position, b = bed.Beside;
            for (float x = 0f; x < 1f; x += Time.deltaTime / 0.4f) { var p = Vector3.Lerp(a, b, x); p.y += Mathf.Sin(x * Mathf.PI) * 0.25f; t.position = p; yield return null; }
            GameSession.PlaceHero(b, t.eulerAngles.y);
            sleeping = false;
        }
    }
}
