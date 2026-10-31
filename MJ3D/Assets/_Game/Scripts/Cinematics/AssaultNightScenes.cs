using System.Collections;
using Ashvale.Assault;
using Ashvale.Audio;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>Where the night's scenes stand in the Capital scene (its manager's marks).</summary>
    static class NightSpots
    {
        public static Vector3 Outfall => CapitalManager.Current != null ? CapitalManager.Current.OutfallAt : CapitalLayout.Polar(CapitalLayout.HarbourR + 22f, 196f);
        public static Vector3 Reeds => CapitalLayout.Polar(CapitalLayout.HarbourR + 16f, 172f);
    }

    /// <summary>
    /// The split at the outfall (design §4; the user: it always begins the same way, then shifts slightly to follow the
    /// one who leaves): in the rain at dusk, on the island's shore under the Harbour Wall, they lower the hero into the
    /// pipe's shaft; then Nyx slips off along the shore / Ezra goes into the reeds / Vaelor folds up onto a roof / the hero
    /// climbs down into the dark — whichever mission is next.
    /// </summary>
    public class TheSplitScene : WildScene
    {
        static PartyMember who;
        public static void Play(PartyMember next) { who = next; Chain = false; Launch<TheSplitScene>("The Split"); }

        public static IEnumerator For(PartyMember next)
        {
            Play(next);
            yield return null;
            while (Cutscene.Active) yield return null;
        }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            Vector3 pipe = NightSpots.Outfall;
            Vector3 wall = CapitalLayout.Polar(CapitalLayout.HarbourR, 196f);
            Vector3 fwd = wall - pipe; fwd.y = 0f; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            var hero = HeroActor(pipe + right * 0.6f);
            var vae = Actor(JungleSpots.Vaelor, "Vaelor", pipe - fwd * 1.6f + right * 1.8f, Color.white);
            var ezra = Actor(JungleSpots.Ezra, "Ezra", pipe - fwd * 1.4f - right * 1.4f, Color.white);
            var nyx = Actor(JungleSpots.Nyx, "Nyx", pipe - fwd * 2.4f + right * 3.2f, Color.white);
            foreach (var a in new[] { vae, ezra, nyx }) Face(a, hero.position);
            Face(hero, pipe + fwd);
            yield return null;
            // always the same: the shaft, the hero lowered into it
            StartCoroutine(cs.Shot(() => pipe - fwd * 6f + right * 3f + Up(2.6f), () => pipe - fwd * 5f + right * 2.4f + Up(2.2f), () => pipe + Up(1f), () => pipe + Up(0.6f), 42f, 38f, 6f, 0.002f));
            yield return cs.Say("Ezra", "Down you go, farm boy. Try not to swallow any.", 0.82f, 0.4f);
            for (float t = 0f; t < 1.4f; t += Time.deltaTime) { hero.position = pipe + right * 0.6f + Vector3.down * (t * 1.2f); yield return null; }
            AudioDirector.Play(SfxKind.Splash, 0.6f, 1f, pipe);
            yield return cs.Say("Vaelor", "The Iron Gate. We'll meet you there.", 0.95f, 0.6f);
            // then whoever goes next
            switch (who)
            {
                case PartyMember.Nyx:
                    StartCoroutine(cs.Shot(() => nyx.position - right * 3f + Up(1.8f), () => nyx.position - right * 2f + fwd * 2f + Up(1.8f), () => nyx.position + Up(1.3f), () => nyx.position + right * 8f + Up(1.2f), 40f, 38f, 4f, 0.002f));
                    yield return cs.Say("Nyx", "The bell's mine. Don't keep me waiting at the gate.", 1.1f, 0.3f);
                    yield return Walk(nyx, nyx.position, nyx.position + right * 9f, 2.4f);
                    break;
                case PartyMember.Ezra:
                    StartCoroutine(cs.Shot(() => ezra.position + right * 3f + Up(1.8f), () => ezra.position + right * 2f - fwd * 1f + Up(1.7f), () => ezra.position + Up(1.4f), () => NightSpots.Reeds + Up(1f), 40f, 38f, 4f, 0.002f));
                    yield return cs.Say("Ezra", "Reeds. Wonderful. Wake me when the bell doesn't ring.", 0.82f, 0.3f);
                    yield return Walk(ezra, ezra.position, ezra.position - right * 9f, 3f);
                    break;
                case PartyMember.Vaelor:
                    StartCoroutine(cs.Shot(() => vae.position - fwd * 3f + Up(1.8f), () => vae.position - fwd * 2.4f + Up(1.8f), () => vae.position + Up(1.5f), () => vae.position + Up(1.5f), 36f, 34f, 4f, 0.002f));
                    yield return cs.Say("Vaelor", "Watch for the flash.", 0.95f, 0.3f);
                    var p = PortalCast.Open(vae.position + Up(1f), fwd, PortalCast.Fold, 1.6f);
                    yield return Cutscene.Wait(0.6f);
                    vae.gameObject.SetActive(false);
                    PortalCast.Close(p);
                    yield return Cutscene.Wait(0.8f);
                    break;
                default:
                    StartCoroutine(cs.Shot(() => pipe + Up(2.4f) + right * 1.2f, () => pipe + Up(1.6f) + right * 0.8f, () => pipe + Vector3.down * 1.5f, () => pipe + Vector3.down * 3f, 50f, 46f, 3f, 0.004f));
                    AudioDirector.Play(SfxKind.WaterFlow, 0.6f, 0.8f, pipe);
                    yield return Cutscene.Wait(2.2f);
                    break;
            }
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }

        protected override void Finish() { }
    }

    /// <summary>
    /// All four through the Iron Gate (design §8 and the user's words): the gate rises; Ezra stands in the wreck, bodies
    /// behind him; Nyx drops from the wall; Vaelor folds in from far off; Ezra pulls the gate down behind them, and every
    /// knight between the gates is shut outside. Ahead: the Golden Wall. Then the governors' bell, and three figures come
    /// out of the Golden Gate.
    /// </summary>
    public class ThroughTheIronGateScene : WildScene
    {
        static System.Action then;
        public static void Play(System.Action next = null) { then = next; Chain = false; Launch<ThroughTheIronGateScene>("Through the Iron Gate"); }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            Vector3 gate = CapitalLayout.IronGate, golden = CapitalLayout.GoldenGate;
            Vector3 inside = gate + Vector3.forward * 6f, outside = gate - Vector3.forward * 7f;
            var hero = HeroActor(inside + Vector3.right * 1.5f);
            var ezra = Actor(JungleSpots.Ezra, "Ezra", outside, Color.white);
            for (int i = 0; i < 5; i++)
            {
                var body = Actor(CapitalLooks.Of(CapitalLooks.Knight), "Knight", outside - Vector3.forward * (3f + i * 1.7f) + Vector3.right * ((i % 2) * 3f - 1.5f), new Color(0.75f, 0.75f, 0.8f));
                var a = Anim(body); if (a != null) a.SetTrigger("Die");
            }
            Face(hero, outside); Face(ezra, inside);
            yield return null;
            StartCoroutine(cs.Shot(() => inside + new Vector3(-3f, 2.2f, 4f), () => inside + new Vector3(-2.4f, 2f, 3.2f), () => gate + Up(3f), () => outside + Up(1.4f), 44f, 38f, 6f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1.2f);
            AudioDirector.Play(SfxKind.ChainRattle, 1f, 0.7f, gate);
            yield return Cutscene.Wait(2.4f);
            yield return cs.Say("Ezra", "...Took your time.", 0.82f, 0.6f);
            yield return cs.Say(heroName, "You made a mess.", HeroPitch, 0.5f);
            yield return cs.Say("Ezra", "I made a point.", 0.82f, 0.6f);
            var nyx = Actor(JungleSpots.Nyx, "Nyx", gate + Vector3.right * 6f + Up(12f), Color.white);
            for (float t = 0f; t < 0.7f; t += Time.deltaTime) { nyx.position = gate + Vector3.right * 6f + Up(12f * (1f - (t / 0.7f) * (t / 0.7f))); yield return null; }
            nyx.position = gate + Vector3.right * 6f + Vector3.forward * 4f;
            AudioDirector.Play(SfxKind.Thud, 0.6f, 1.3f, nyx.position);
            Face(nyx, hero.position);
            yield return cs.Say("Nyx", "The bell's quiet. I'd like it to stay that way.", 1.1f, 0.5f);
            var portal = PortalCast.Open(inside + Vector3.left * 4f + Up(1f), Vector3.forward, PortalCast.Fold, 1.6f);
            yield return Cutscene.Wait(0.5f);
            var vae = Actor(JungleSpots.Vaelor, "Vaelor", inside + Vector3.left * 4f, Color.white);
            Face(vae, hero.position);
            PortalCast.Close(portal);
            yield return cs.Say("Vaelor", "Everyone whole? Good. Ezra — the gate.", 0.95f, 0.5f);
            yield return Walk(ezra, ezra.position, inside - Vector3.forward * 2f, 1.6f);
            AudioDirector.Play(SfxKind.ChainSnap, 1f, 0.8f, gate);
            AudioDirector.Play(SfxKind.Collapse, 0.8f, 0.6f, gate);
            cs.Shake(0.4f);
            yield return cs.Say("Ezra", "Let the rest of them knock.", 0.82f, 0.8f);
            // ahead: the last wall
            foreach (var a in new[] { hero, ezra, nyx, vae }) StartCoroutine(TurnTo(a, golden, 0.8f));
            StartCoroutine(cs.Shot(() => inside + Up(2.4f) - Vector3.forward * 2f, () => inside + Up(3f), () => golden + Up(6f), () => golden + Up(8f), 40f, 34f, 6f, 0.002f));
            yield return Cutscene.Wait(1.6f);
            yield return cs.Say("Vaelor", "The Golden Wall. One more gate, and then the gardens.", 0.95f, 1.0f);
            yield return cs.Fade(Color.black, 1f, 1.2f);
        }

        protected override void Finish()
        {
            var t = then; then = null;
            if (!CutsceneGallery.Active) t?.Invoke();
        }
    }

    /// <summary>The three wardens come out of the Golden Gate to meet them, in the pouring rain.</summary>
    public class TheWardensScene : WildScene
    {
        static System.Action then;
        public static void Play(System.Action next = null) { then = next; Chain = false; Launch<TheWardensScene>("The Wardens"); }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            Vector3 golden = CapitalLayout.GoldenGate, square = golden - Vector3.forward * 22f;
            var knight = Actor(CapitalLooks.Of(CapitalLooks.WardenKnight), "The Golden Knight", golden - Vector3.forward * 2f, new Color(1f, 0.9f, 0.6f), 1.3f);
            var mage = Actor(CapitalLooks.Of(CapitalLooks.WardenMage), "The Lightbinder", golden - Vector3.forward * 2f + Vector3.right * 4f, Color.white, 1.1f);
            var archer = Actor(CapitalLooks.Of(CapitalLooks.WardenArcher), "The Gatewatch", golden + Up(12f) + Vector3.left * 6f, Color.white, 1.1f);
            var hero = HeroActor(square);
            foreach (var a in new[] { knight, mage, archer }) Face(a, square);
            Face(hero, golden);
            yield return null;
            StartCoroutine(cs.Shot(() => square + new Vector3(4f, 2.2f, -4f), () => square + new Vector3(3f, 2.4f, -2f), () => golden + Up(4f), () => golden + Up(3f), 44f, 36f, 7f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1.4f);
            AudioDirector.Play(SfxKind.DoorOpen, 1f, 0.5f, golden);
            StartCoroutine(Walk(knight, knight.position, golden - Vector3.forward * 10f, 3f));
            StartCoroutine(Walk(mage, mage.position, golden - Vector3.forward * 9f + Vector3.right * 5f, 3f));
            yield return Cutscene.Wait(2.6f);
            yield return cs.Say("The Golden Knight", "Four rats in the rain. The lady said you'd come.", 0.7f, 0.6f);
            yield return cs.Say("The Lightbinder", "And that you'd go no further.", 1.05f, 0.6f);
            yield return cs.Say("The Gatewatch", "Pick one. You won't get to pick a second.", 0.9f, 0.6f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }

        protected override void Finish()
        {
            var t = then; then = null;
            if (!CutsceneGallery.Active) t?.Invoke();
        }
    }

    /// <summary>
    /// The end of Chapter XI (design: the third warden falls, the four push the Golden Gate open onto the gardens, the
    /// Keep ahead in the night; a last shot of the ruler at a high window of the Keep, watching them, rain on the glass).
    /// </summary>
    public class TheGoldenGateScene : WildScene
    {
        static System.Action then;
        public static void Play(System.Action next = null) { then = next; Chain = false; Launch<TheGoldenGateScene>("The Golden Gate"); }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            Vector3 golden = CapitalLayout.GoldenGate, square = golden - Vector3.forward * 8f, keep = Vector3.zero;
            var hero = HeroActor(square);
            var ezra = Actor(JungleSpots.Ezra, "Ezra", square + Vector3.left * 1.8f, Color.white);
            var nyx = Actor(JungleSpots.Nyx, "Nyx", square + Vector3.right * 1.8f, Color.white);
            var vae = Actor(JungleSpots.Vaelor, "Vaelor", square - Vector3.forward * 1.6f + Vector3.right * 0.8f, Color.white);
            foreach (var a in new[] { hero, ezra, nyx, vae }) Face(a, golden);
            yield return null;
            StartCoroutine(cs.Shot(() => square - Vector3.forward * 6f + Up(2.6f), () => square - Vector3.forward * 4f + Up(2.2f), () => golden + Up(4f), () => golden + Up(3f), 44f, 40f, 6f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1.4f);
            yield return cs.Say("Ezra", "Together, then. On three.", 0.82f, 0.4f);
            foreach (var a in new[] { hero, ezra, nyx, vae }) StartCoroutine(Walk(a, a.position, a.position + Vector3.forward * 6f, 1.6f));
            yield return Cutscene.Wait(1.8f);
            AudioDirector.Play(SfxKind.DoorOpen, 1f, 0.4f, golden);
            AudioDirector.Play(SfxKind.Creak, 0.8f, 0.6f, golden);
            cs.Shake(0.25f);
            // the gardens, the Keep ahead in the night
            StartCoroutine(cs.Shot(() => golden + Up(2.4f) - Vector3.forward * 2f, () => golden + Up(3.4f) + Vector3.forward * 4f, () => keep + Up(20f), () => keep + Up(30f), 42f, 34f, 7f, 0.002f));
            yield return Cutscene.Wait(2.4f);
            yield return cs.Say("Vaelor", "The gardens. And the Keep.", 0.95f, 1.0f);
            // the window
            Vector3 win = keep + new Vector3(0f, 26f, -12f);
            var her = Actor(GovernmentLooks.Ruler, "My Lady", win, Color.white, 1.04f);
            Face(her, golden);
            StartCoroutine(cs.Shot(() => win + new Vector3(0.6f, 1.6f, 2.4f), () => win + new Vector3(0.4f, 1.6f, 2f), () => golden + Up(2f), () => golden + Up(2f), 30f, 26f, 6f, 0.001f));
            yield return Cutscene.Wait(3.2f);
            yield return cs.Fade(Color.black, 1f, 1.8f);
        }

        protected override void Finish()
        {
            if (!CutsceneGallery.Active) { AssaultStory.Mark(AssaultStory.Done); }
            var t = then; then = null;
            if (!CutsceneGallery.Active) t?.Invoke();
        }
    }
}
