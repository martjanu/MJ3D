using System.Collections;
using Ashvale.Audio;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// "The Irons" (Chapter V, Act 4; backlog 55, the user's go-ahead 2026-11-08): right after Ezra's attack, before the
    /// chase. The guards come over the barrier and get the irons on the hero's wrists — he twists free with the chain
    /// still on them, puts a guard down with it and runs for the great gate. So the player sees why the city is after
    /// him, and why his hands are no use in the chase: no spells, no bag, only running. The chase starts from its end
    /// (<see cref="City.RulersDay.ChaseBegins"/>).
    /// </summary>
    public class ArenaIronsCutscene : RulersDayScene
    {
        public static void Play() => Launch<ArenaIronsCutscene>("The Irons");
        const string Captain = "Captain of the Watch";

        protected override IEnumerator Run()
        {
            yield return null;
            Vector3 c = City.Duels.ArenaCenter;
            Vector3 gateDir = ArenaGateDir;
            Vector3 side = Vector3.Cross(Vector3.up, gateDir);
            Vector3 heroAt = Ground(c - side * 3f), gate = Ground(c + gateDir * 8.5f);
            ClearStage(c, 0f);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.Siege;
            var hero = HeroActor(heroAt); Face(hero, gate);
            float cp = 0.8f;

            // 1 — over the barrier: guards from every side of the ring
            var guards = new System.Collections.Generic.List<Transform>();
            Vector3[] from = { c - gateDir * 9f, c - side * 9f, c + side * 9f - gateDir * 3f, c - side * 8f + gateDir * 4f };
            for (int i = 0; i < from.Length; i++) { var g = Actor("V5_guard", "City Guard " + i, Ground(from[i]), Color.white); Face(g, heroAt); guards.Add(g); }
            var captain = Actor("V5_guard", Captain, Ground(c - gateDir * 9.5f + side * 1.2f), Color.white); Face(captain, heroAt);
            StartCoroutine(cs.Shot(() => c + Vector3.up * 7f - gateDir * 11f, () => c + Vector3.up * 6f - gateDir * 10f, () => heroAt + Vector3.up, () => heroAt + Vector3.up, 50f, 46f, 3f, 0.004f));
            for (int i = 0; i < guards.Count; i++)
            {
                Vector3 close = Ground(heroAt + (guards[i].position - heroAt).normalized * (i < 2 ? 0.75f : 1.8f));
                StartCoroutine(Walk(guards[i], guards[i].position, close, 1.6f + i * 0.15f));
                AudioDirector.Play(SfxKind.StepStone, 0.8f, 0.9f + i * 0.06f, guards[i].position);
            }
            yield return cs.Say(Captain, N("Irons! Get the irons on {him} — alive, the Governor's orders!"), cp, 0.4f);
            yield return Cutscene.Wait(0.6f);

            // 2 — the irons go on
            StartCoroutine(cs.Shot(() => heroAt + side * 3.4f + gateDir * 2.2f + Vector3.up * 3.0f, () => heroAt + side * 3.0f + gateDir * 1.9f + Vector3.up * 2.8f,
                                   () => heroAt + Vector3.up * 0.9f, () => heroAt + Vector3.up * 0.9f, 42f, 38f, 3f, 0.002f));   // above the scrum: big heads crowd a low camera
            Player.AnimCue.Fire(guards[0], "Interact"); Player.AnimCue.Fire(guards[1], "Interact");
            AudioDirector.Play(SfxKind.ChainRattle, 0.8f, 1.2f, heroAt);
            yield return Cutscene.Wait(0.4f);
            AudioDirector.Play(SfxKind.ChainSnap, 0.7f, 1.6f, heroAt);   // one wrist
            yield return Cutscene.Wait(0.35f);
            AudioDirector.Play(SfxKind.ChainSnap, 0.7f, 1.5f, heroAt);   // the other
            yield return cs.Say("City Guard", N("Got {his} wrists — hold {him}, hold {him}!"), 1.0f, 0.3f);
            yield return cs.Say(heroName, "I didn't know what he was — let go!", HeroPitch, 0.3f);

            // 3 — he twists free, the chain still on his wrists, and swings it
            cs.Shake(0.35f);
            Player.AnimCue.Fire(hero, "Attack");
            AudioDirector.Play(SfxKind.Swing, 0.9f, 0.8f, heroAt);
            yield return Cutscene.Wait(0.25f);
            AudioDirector.Play(SfxKind.HitPhysical, 1f, 0.75f, heroAt);
            AudioDirector.Play(SfxKind.ChainRattle, 0.9f, 1.0f, heroAt);
            Player.AnimCue.Fire(guards[0], "Die");
            guards[1].position += (guards[1].position - heroAt).normalized * 0.8f;   // shoved back
            Player.AnimCue.Fire(guards[1], "Hit");
            yield return Cutscene.Wait(0.5f);
            yield return cs.Say(Captain, N("{He}'s loose! The irons are still on {him} — after {him}!"), cp, 0.2f);

            // 4 — out through the broken gate
            StartCoroutine(cs.Shot(() => gate + gateDir * 4f + side * 1.6f + Vector3.up * 2.2f, () => gate + gateDir * 4.5f + side * 1.4f + Vector3.up * 2f,
                                   () => heroAt + Vector3.up, () => gate + Vector3.up, 46f, 42f, 2.6f, 0.004f));
            Face(hero, gate);
            for (int i = 2; i < guards.Count; i++) StartCoroutine(Walk(guards[i], guards[i].position, Ground(Vector3.Lerp(guards[i].position, gate, 0.5f)), 1.6f));
            StartCoroutine(RunSteps(hero.position, 2.4f));
            yield return Walk(hero, heroAt, gate + gateDir * 2f, 2.4f);
            yield return cs.Fade(Color.black, 1f, 0.6f);
        }

        IEnumerator RunSteps(Vector3 at, float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.28f) { AudioDirector.Play(SfxKind.StepStone, 0.6f, Random.Range(1.0f, 1.15f), at); AudioDirector.Play(SfxKind.ChainRattle, 0.25f, 1.4f, at); yield return Cutscene.Wait(0.28f); }
        }

        protected override void Finish()
        {
            AudioDirector.MusicOverride = null;
            RestoreStage();
            if (!CutsceneGallery.Testing) City.RulersDay.ChaseBegins();
        }
    }
}
