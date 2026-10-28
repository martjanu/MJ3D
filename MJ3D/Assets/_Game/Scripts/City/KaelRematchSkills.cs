using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Combat;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Kael Draven's rematch (Ruler's Day, the semi-final): all his tricks from "The Unbeaten" (<see cref="KaelSkills"/>),
    /// and three new ones. Decoys: a puff of smoke and two copies of him dart out; they're harmless and melt when hit,
    /// so find the real one. Caltrops: a green spatter of rings on the sand; stepping in one slows and poisons. Cleanse:
    /// once, hurt and poisoned by nothing, he drinks something green and heals a little (a long tell to punish).
    /// He reads your dodges: he waits a beat longer before his backstab when you've just moved.
    /// </summary>
    public class KaelRematchSkills : KaelSkills
    {
        float decoyReadyAt, caltropReadyAt;
        bool cleansed;
        readonly List<GameObject> decoys = new List<GameObject>();

        protected override IEnumerator Pick(float distance)
        {
            UpdatePhase();
            if (!cleansed && HealthRatio < 0.3f) { cleansed = true; nextSkill = Time.time + 2f; return Cleanse(); }
            if (Time.time >= decoyReadyAt && distance < 12f && Random.value < 0.4f) { decoyReadyAt = Time.time + 12f; nextSkill = Time.time + 3f * Pace; return Decoys(); }
            if (Time.time >= caltropReadyAt && distance < 10f && Random.value < 0.45f) { caltropReadyAt = Time.time + 9f; nextSkill = Time.time + 2.5f * Pace; return Caltrops(); }
            return base.Pick(distance);
        }

        protected override void UpdatePhase()
        {
            int p = HealthRatio <= 0.33f ? 3 : HealthRatio <= 0.66f ? 2 : 1;
            if (p == phase) return;
            phase = p;
            DuelController.Say(phase == 2 ? "I've been practising, rookie. Just for you." : "Not again. NOT in front of them!");
        }

        /// <summary>Two copies of him dart out of a puff of smoke; they melt at a touch.</summary>
        IEnumerator Decoys()
        {
            VFX.SpellVfx.Burst(transform.position + Vector3.up, 1.8f, Smoke);
            yield return Wait(0.3f);
            var visual = FindVisual();
            for (int i = 0; i < 2 && visual != null; i++)
            {
                var copy = Instantiate(visual, transform.parent);
                copy.name = "Kael (decoy)";
                copy.transform.SetPositionAndRotation(visual.transform.position, visual.transform.rotation);
                foreach (var c in copy.GetComponentsInChildren<Collider>()) Destroy(c);
                decoys.Add(copy);
                StartCoroutine(Dart(copy, i == 0 ? -1f : 1f));
            }
            yield return Circle();
        }

        GameObject FindVisual()
        {
            foreach (var a in GetComponentsInChildren<Animator>()) if (a.transform != transform) return a.gameObject;
            return null;
        }

        IEnumerator Dart(GameObject copy, float side)
        {
            Vector3 dir = Rotate(ToHero.normalized, side * 60f);
            for (float t = 0f; t < 4f && copy != null && hero != null; t += Time.deltaTime)
            {
                if (t < 0.5f) copy.transform.position += dir * 9f * Time.deltaTime;
                else
                {
                    Vector3 to = hero.transform.position - copy.transform.position; to.y = 0f;
                    if (to.sqrMagnitude > 0.01f) copy.transform.rotation = Quaternion.LookRotation(to.normalized);
                    copy.transform.position += Vector3.Cross(Vector3.up, to.normalized) * side * 3f * Time.deltaTime;
                    if (to.magnitude < 1.4f) break;   // touched: it melts
                }
                yield return null;
            }
            if (copy != null) { VFX.SpellVfx.Burst(copy.transform.position + Vector3.up, 1f, Smoke); decoys.Remove(copy); Destroy(copy); }
        }

        /// <summary>Caltrops: a spatter of green rings on the sand round the hero, each slowing and poisoning.</summary>
        IEnumerator Caltrops()
        {
            Vector3 c = hero.transform.position;
            var spots = new List<Vector3>();
            for (int i = 0; i < 5; i++) spots.Add(c + Rotate(Vector3.forward, i * 72f + Random.Range(-20f, 20f)) * Random.Range(1.5f, 4f));
            foreach (var p in spots) BossTelegraphs.Circle(p, 0.9f, 0.5f, Venom);
            yield return Wait(0.5f);
            foreach (var p in spots) BossTelegraphs.Patch(p, 0.9f, Venom * 0.6f, 6f);
            for (float t = 0f; t < 6f; t += 0.25f)
            {
                if (hero != null) foreach (var p in spots)
                    if (HeroWithin(p, 0.9f))
                    {
                        if (hero.Status != null) hero.Status.ApplySlow(0.5f, 0.5f);
                        var info = Hit(ai.Definition.attackDamage * 0.05f, DamageType.Physical); info.poisonPerSecond = ai.Definition.attackDamage * 0.2f; info.poisonSeconds = 3f;
                        hero.Damageable.ApplyDamage(info);
                        break;
                    }
                yield return Wait(0.25f);
            }
        }

        /// <summary>Once: he backs off and drinks something green. A long tell — punish it.</summary>
        IEnumerator Cleanse()
        {
            DuelController.Say("One moment — just one —");
            Vector3 away = -ToHero.normalized;
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) { Slide(away * 8f * Time.deltaTime); yield return null; }
            float start = ai.Damageable.Health.Current;
            for (float t = 0f; t < 1.4f; t += Time.deltaTime)
            {
                if (ai.Damageable.Health.Current < start - ai.Damageable.Health.Max * 0.05f) { DuelController.Say("Ugh —"); yield break; }
                if (Random.value < 0.2f) VFX.SpellVfx.Burst(transform.position + Vector3.up * 1.3f, 0.5f, Venom);
                yield return null;
            }
            ai.Damageable.Heal(ai.Damageable.Health.Max * 0.12f);
            VFX.SpellVfx.Burst(transform.position + Vector3.up, 1.2f, Venom);
        }

        protected override void Cleanup()
        {
            base.Cleanup();
            foreach (var d in decoys) if (d != null) Destroy(d);
            decoys.Clear();
        }
    }
}
