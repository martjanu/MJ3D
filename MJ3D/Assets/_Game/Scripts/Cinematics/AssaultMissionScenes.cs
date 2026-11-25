using System.Collections;
using Ashvale.Assault;
using Ashvale.Audio;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// The short scenes inside Chapter XI's missions (design §4: crossings — one moment seen from two sides): the bell
    /// guard's death, Ezra in the reeds (the tremor, Nyx's wave), Vaelor's pull at the drain and the hero pulled out of
    /// the water. Each plays where the mission is and returns when it's over.
    /// </summary>
    public static class AssaultMissionScenes
    {
        static IEnumerator Wait()
        {
            yield return null;
            while (Cutscene.Active) yield return null;
        }

        public static IEnumerator BellGuard(Transform guard) { BellGuardScene.At = guard != null ? guard.position : Spot(); BellGuardScene.Play(); yield return Wait(); }
        public static IEnumerator InTheReeds() { InTheReedsScene.Play(); yield return Wait(); }
        public static IEnumerator ThePull(Transform drain) { ThePullScene.At = drain != null ? drain.position : Spot(); ThePullScene.Play(); yield return Wait(); }
        public static IEnumerator PulledOut(Transform street)
        {
            PulledOutScene.At = Spot(); PulledOutScene.To = street;
            PulledOutScene.Play();
            yield return Wait();
            if (street != null) World.GameSession.PlaceHero(street.position, street.eulerAngles.y);
        }

        static Vector3 Spot() => Hero.Current != null ? Hero.Current.transform.position : Vector3.zero;
    }

    /// <summary>Nyx's stage 3 (agreed: a short scene): her hand over the bell guard's mouth, the dagger, and she catches
    /// the bell rope before it can sway.</summary>
    public class BellGuardScene : WildScene
    {
        public static Vector3 At;
        public static void Play() { Chain = false; Launch<BellGuardScene>("The Bell Guard"); }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            Vector3 at = At;
            var guard = Actor(CapitalLooks.Of(CapitalLooks.BellGuard), "Bell guard", at, Color.white);
            var nyx = Actor(JungleSpots.Nyx, "Nyx", at - Vector3.forward * 1.4f, Color.white);
            Face(guard, at + Vector3.forward * 3f); Face(nyx, at);
            yield return null;
            StartCoroutine(cs.Shot(() => at + new Vector3(4f, 2.4f, 2.8f), () => at + new Vector3(3.4f, 2.2f, 2.4f), () => at + Up(1.2f), () => at + Up(1.1f), 40f, 36f, 5f, 0.002f));
            yield return Cutscene.Wait(1.2f);
            StartCoroutine(Walk(nyx, nyx.position, at - Vector3.forward * 0.5f, 0.4f));
            yield return Cutscene.Wait(0.4f);
            var a = Anim(nyx); if (a != null) a.SetTrigger("Attack");
            AudioDirector.Play(SfxKind.Thud, 0.4f, 1.3f, at);
            yield return Cutscene.Wait(0.5f);
            Player.AnimCue.Fire(guard, Player.CutsceneMoves.DeathKnees, "Die");   // he sinks to his knees and over, without a sound
            AudioDirector.Play(SfxKind.Bell, 0.08f, 0.42f, at + Up(3f));   // the rope shivers; the bell barely speaks
            yield return cs.Say("Nyx", "Shh. Not tonight.", 1.1f, 1.2f);
            yield return Cutscene.Wait(1f);
        }

        protected override void Finish() { }
    }

    /// <summary>Ezra's mission opens (agreed: a short scene): crouched in the reeds by the Water Gate, the water shivers
    /// under him — the tremor from below; then on the wall a strip of cloth waves. His turn.</summary>
    public class InTheReedsScene : WildScene
    {
        public static void Play() { Chain = false; Launch<InTheReedsScene>("In the Reeds"); }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            var h = Hero.Current;
            Vector3 at = h != null ? h.transform.position : Vector3.zero;
            Vector3 gate = CapitalLayout.WaterGate;
            var ezra = Actor(JungleSpots.Ezra, "Ezra", at, Color.white);
            Face(ezra, gate);
            var nyx = Actor(JungleSpots.Nyx, "Nyx", CapitalLayout.BellTower + Up(22.5f), Color.white);
            Face(nyx, at);
            yield return null;
            StartCoroutine(cs.Shot(() => at + new Vector3(-2.2f, 1.2f, -2.4f), () => at + new Vector3(-1.8f, 1.3f, -2f), () => at + Up(1.1f), () => gate + Up(5f), 40f, 36f, 9f, 0.002f));
            yield return Cutscene.Wait(1.6f);
            AudioDirector.Play(SfxKind.Rumble, 0.6f, 1.1f, at + Vector3.down * 10f);
            cs.Shake(0.25f);
            yield return cs.Say("Ezra", N("...That's {him}. Under the street. Noisy little farm {boy}."), 0.82f, 0.8f);
            StartCoroutine(cs.Shot(() => at + Up(1.6f), () => at + Up(1.7f), () => nyx.position + Up(1.4f), () => nyx.position + Up(1.4f), 22f, 14f, 5f, 0.001f));
            yield return Cutscene.Wait(1.4f);
            var a = Anim(nyx); if (a != null) a.SetTrigger("Interact");
            yield return Cutscene.Wait(1.2f);
            yield return cs.Say("Ezra", "And there's the wave. The bell's quiet. My turn.", 0.82f, 1.0f);
        }

        protected override void Finish() { }
    }

    /// <summary>Vaelor's stage 2 (a crossing): at the drain, a portal opens down into the flooded tunnel, and he hauls
    /// the hero up out of it, half drowned.</summary>
    public class ThePullScene : WildScene
    {
        public static Vector3 At;
        public static void Play() { Chain = false; Launch<ThePullScene>("The Pull"); }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            Vector3 at = At;
            var vae = Actor(JungleSpots.Vaelor, "Vaelor", at - Vector3.forward * 1.6f, Color.white);
            Face(vae, at);
            yield return null;
            StartCoroutine(cs.Shot(() => at + new Vector3(2.6f, 2.2f, 2.2f), () => at + new Vector3(2.2f, 2f, 1.8f), () => at + Up(0.6f), () => at + Up(0.9f), 40f, 36f, 6f, 0.002f));
            var portal = PortalCast.Open(at + Up(0.1f), Vector3.up, PortalCast.Fold, 1.6f);
            AudioDirector.Play(SfxKind.Splash, 0.9f, 0.8f, at);
            yield return Cutscene.Wait(1f);
            var hero = HeroActor(at + Vector3.down * 1.6f);
            for (float t = 0f; t < 1f; t += Time.deltaTime) { hero.position = at + Vector3.down * (1.6f * (1f - t)); yield return null; }
            hero.position = at;
            AudioDirector.Play(SfxKind.Cough, 0.7f, 1f, at);
            PortalCast.Close(portal);
            yield return cs.Say("Vaelor", "Breathe. You're out. Now go — the winch house.", 0.95f, 1.0f);
        }

        protected override void Finish() { }
    }

    /// <summary>The hero's stage 2's end (the same crossing from below): the water over his head, a violet light above
    /// it, a hand, and the street in the rain.</summary>
    public class PulledOutScene : WildScene
    {
        public static Vector3 At;
        public static Transform To;
        public static void Play() { Chain = false; Launch<PulledOutScene>("Pulled Out"); }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            Vector3 at = At;
            var hero = HeroActor(at);
            yield return null;
            StartCoroutine(cs.Shot(() => at + new Vector3(1.6f, 1.2f, 1.6f), () => at + new Vector3(1.4f, 1.4f, 1.4f), () => at + Up(1.4f), () => at + Up(3f), 44f, 40f, 3.5f, 0.003f));
            var portal = PortalCast.Open(at + Up(2.6f), Vector3.down, PortalCast.Fold, 1.6f);
            yield return Cutscene.Wait(1.6f);
            for (float t = 0f; t < 0.6f; t += Time.deltaTime) { hero.position = at + Up(t * 4f); yield return null; }
            PortalCast.Close(portal);
            yield return cs.Fade(Color.black, 1f, 0.4f);
            if (To != null)
            {
                hero.position = To.position;
                StartCoroutine(cs.Shot(() => To.position + new Vector3(2.4f, 1.6f, 2.4f), () => To.position + new Vector3(2.2f, 1.5f, 2.2f), () => To.position + Up(0.8f), () => To.position + Up(1f), 44f, 42f, 3f, 0.002f));
                yield return cs.Fade(Color.black, 0f, 0.6f);
                AudioDirector.Play(SfxKind.Cough, 0.8f, 0.9f, To.position);
                yield return cs.Say("Vaelor", "Breathe. You're out. Now go — the winch house.", 0.95f, 1.2f);
            }
        }

        protected override void Finish() { }
    }
}
