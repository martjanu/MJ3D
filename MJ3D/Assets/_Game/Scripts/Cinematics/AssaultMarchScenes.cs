using System.Collections;
using Ashvale.Assault;
using Ashvale.Audio;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>Where the jungle's scenes stand: the hero's region (its sandbank, its ridge), or around the hero.</summary>
    static class JungleSpots
    {
        public static JungleRegion Region => JungleManager.Current != null ? JungleManager.Current.ActiveRegion : null;
        public static Vector3 Hero => Player.Hero.Current != null ? Player.Hero.Current.transform.position : Vector3.zero;
        public const string Vaelor = "V5_c1_aldric", Ezra = "C4_Ezra", Nyx = "V5_nyx";
    }

    /// <summary>
    /// Chapter XI's opening, after the governors (design §12): night; downstream of the fall the four come up out of the
    /// river one by one and drag themselves onto a sandbank; far upstream the canopy is still burning. Then play: walk
    /// them to a dry spot and make camp.
    /// </summary>
    public class OutOfTheRiverScene : WildScene
    {
        static System.Action then;
        public static void Play(System.Action next = null) { then = next; Chain = false; Launch<OutOfTheRiverScene>("Out of the River"); }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            var r = JungleSpots.Region;
            Vector3 bank = r != null && r.sandbank != null ? r.sandbank.position : JungleSpots.Hero;
            Quaternion look = r != null && r.sandbank != null ? r.sandbank.rotation : Quaternion.identity;
            Vector3 fwd = look * Vector3.forward, right = look * Vector3.right;
            Vector3 water = bank - fwd * 6f;
            // the canopy, still burning far upstream
            var far = new GameObject("Burning canopy (far)").transform; far.SetParent(actors, false);
            for (int i = 0; i < 5; i++)
                Canopy.CanopyFire.Add(far, water - fwd * 140f + right * (-40f + i * 20f) + Vector3.up * (40f + (i % 2) * 15f), 6f, 4f, true, false);
            var hero = HeroActor(water + right * 0.5f - Vector3.up * 1.4f);
            var ezra = Actor(JungleSpots.Ezra, "Ezra", water + right * 2.5f - fwd * 1.5f - Vector3.up * 1.6f, Color.white);
            var nyx = Actor(JungleSpots.Nyx, "Nyx", water - right * 2f - fwd * 2f - Vector3.up * 1.6f, Color.white);
            var vae = Actor(JungleSpots.Vaelor, "Vaelor", water + right * 4.5f - fwd * 3f - Vector3.up * 1.6f, Color.white);
            foreach (var a in new[] { hero, ezra, nyx, vae }) Face(a, bank);
            yield return null;

            StartCoroutine(cs.Shot(() => bank + Up(3f) + right * 6f + fwd * 2f, () => bank + Up(2.4f) + right * 4f, () => water + Up(0.5f), () => water + Up(0.6f), 50f, 46f, 9f, 0.004f));
            yield return cs.Fade(Color.black, 0f, 2.5f);
            AudioDirector.Play(SfxKind.Splash, 1f, 0.8f, hero.position);
            yield return Rise(hero, water + right * 0.5f, 1.2f);
            yield return cs.Say(heroName, "...", HeroPitch, 0.4f);
            AudioDirector.Play(SfxKind.Splash, 1f, 0.7f, ezra.position);
            yield return Rise(ezra, water + right * 2.5f - fwd * 1.5f, 1.0f);
            yield return cs.Say("Ezra", "Everyone? Shout if you're alive. Shout if you're dead, too, I'd like to know.", 0.82f, 0.3f);
            AudioDirector.Play(SfxKind.Splash, 0.9f, 1.1f, nyx.position);
            yield return Rise(nyx, water - right * 2f - fwd * 2f, 0.8f);
            yield return cs.Say("Nyx", "Here.", 1.1f, 0.3f);
            AudioDirector.Play(SfxKind.Splash, 1f, 0.9f, vae.position);
            yield return Rise(vae, water + right * 4.5f - fwd * 3f, 1.0f);
            yield return cs.Say("Vaelor", "Here. Get out of the water. Now.", 0.95f, 0.4f);

            // they drag themselves up onto the sand
            StartCoroutine(Walk(hero, hero.position, bank + right * 0.5f, 3.2f));
            StartCoroutine(Walk(ezra, ezra.position, bank + right * 2.2f + fwd * 0.6f, 3.6f));
            StartCoroutine(Walk(nyx, nyx.position, bank - right * 1.6f + fwd * 0.4f, 3.0f));
            StartCoroutine(Walk(vae, vae.position, bank + right * 3.8f - fwd * 0.2f, 3.8f));
            StartCoroutine(cs.Shot(() => bank + fwd * 7f + Up(2.6f), () => bank + fwd * 6f + Up(2.2f), () => bank + Up(0.8f), () => bank + Up(1f), 46f, 44f, 4f, 0.003f));
            yield return Cutscene.Wait(3.8f);

            // they look back upstream
            foreach (var a in new[] { hero, ezra, nyx, vae }) StartCoroutine(TurnTo(a, water - fwd * 100f, 1.2f));
            StartCoroutine(cs.Shot(() => bank + fwd * 2.5f + Up(2f) + right * 1.5f, () => bank + fwd * 2f + Up(1.8f), () => water - fwd * 140f + Up(45f), () => water - fwd * 140f + Up(40f), 40f, 34f, 7f, 0.002f));
            yield return Cutscene.Wait(1.6f);
            yield return cs.Say("Ezra", "...It's still burning.", 0.82f, 1.0f);
            yield return cs.Say("Nyx", "Everything we had was up there.", 1.1f, 0.8f);
            yield return cs.Say("Vaelor", "Not everything. We're here.", 0.95f, 0.8f);
            yield return cs.Say("Vaelor", "Find dry ground away from the river. We make camp, and we think.", 0.95f, 1.0f);
            yield return cs.Fade(Color.black, 1f, 1.4f);
        }

        IEnumerator Rise(Transform t, Vector3 to, float seconds)
        {
            Vector3 from = t.position;
            for (float k = 0f; k < seconds; k += Time.deltaTime) { t.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, k / seconds)); yield return null; }
            t.position = to;
        }

        protected override void Finish()
        {
            var t = then; then = null;
            if (!CutsceneGallery.Active) t?.Invoke();
        }
    }

    /// <summary>
    /// Day 2, the ridge over the lake (design §8): the jungle opens, the Crown Mere below, the Capital on its island,
    /// three rings of walls and the Keep on top. The Three name the walls; Vaelor points out the sewer outfall; the maps
    /// book is handed over.
    /// </summary>
    public class RidgeScene : WildScene
    {
        static System.Action then;
        public static void Play(System.Action next = null) { then = next; Chain = false; Launch<RidgeScene>("The Ridge"); }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            var r = JungleSpots.Region;
            Vector3 at = r != null && r.ridge != null ? r.ridge.position : JungleSpots.Hero;
            Quaternion look = r != null && r.ridge != null ? r.ridge.rotation : Quaternion.identity;
            Vector3 fwd = look * Vector3.forward, right = look * Vector3.right;
            Vector3 city = JungleManager.Current != null ? JungleManager.Current.CapitalView : at + fwd * 600f;
            fogWas = RenderSettings.fog;
            RenderSettings.fog = false;   // the jungle's haze lifts on the ridge: the whole lake to the far shore
            World.DayNightLighting.FogOff = true;   // (and stays lifted: the lighting turned it back on every frame, 2026-11-04)
            var cam = Camera.main;
            if (cam != null) { farWas = cam.farClipPlane; cam.farClipPlane = Mathf.Max(farWas, 2400f); }
            var hero = HeroActor(at);
            var vae = Actor(JungleSpots.Vaelor, "Vaelor", at + right * 1.6f + fwd * 0.4f, Color.white);
            var ezra = Actor(JungleSpots.Ezra, "Ezra", at - right * 1.5f - fwd * 0.3f, Color.white);
            var nyx = Actor(JungleSpots.Nyx, "Nyx", at + right * 3f - fwd * 0.6f, Color.white);
            foreach (var a in new[] { hero, vae, ezra, nyx }) Face(a, city);
            yield return null;

            // behind them, then over their shoulders: the lake, the island, the walls
            StartCoroutine(cs.Shot(() => at - fwd * 4f + Up(2.2f), () => at - fwd * 2f + Up(2.6f), () => at + fwd * 10f + Up(1.5f), () => city + Up(40f), 44f, 38f, 8f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 2f);
            yield return Cutscene.Wait(3.5f);
            yield return cs.Say("Ezra", "...Oh.", 0.82f, 0.8f);
            StartCoroutine(cs.Shot(() => at + Up(3f) + fwd * 1f, () => at + Up(3.4f) + fwd * 2f, () => city + Up(40f), () => city + Up(60f), 30f, 24f, 14f, 0.001f));
            yield return cs.Say("Vaelor", "The Capital. Three walls, one inside the other.", 0.95f, 0.6f);
            yield return cs.Say("Vaelor", "The Harbour Wall, on the water. The Water Gate's in it.", 0.95f, 0.6f);
            yield return cs.Say("Vaelor", "The Iron Wall behind it, and its gate, warded from the Mage Tower.", 0.95f, 0.6f);
            yield return cs.Say("Vaelor", "And the Golden Wall round the gardens. The Keep on top of it all.", 0.95f, 0.8f);
            yield return cs.Say("Nyx", "And the bell tower. On the Harbour Wall, by the Water Gate. That's where the alarm rings.", 1.1f, 0.6f);
            yield return cs.Say("Ezra", "Lovely. Where do we go in?", 0.82f, 0.4f);
            StartCoroutine(cs.Shot(() => at + Up(2.6f) + right * 2f, () => at + Up(2.4f) + right * 2.4f + fwd * 0.6f, () => city - fwd * 200f + Up(5f), () => city - fwd * 180f + Up(3f), 34f, 30f, 8f, 0.002f));
            yield return TurnTo(vae, city - fwd * 200f - right * 40f, 0.8f);
            yield return cs.Say("Vaelor", "There. Under the Harbour Wall, west of the docks: the outfall. The city's drains empty into the lake there.", 0.95f, 0.8f);
            yield return cs.Say("Vaelor", "One of us goes in under the walls. The rest of us go over, and through.", 0.95f, 1.0f);
            StartCoroutine(cs.Shot(() => hero.position - right * 0.6f + fwd * 2.6f + Up(1.7f), () => hero.position - right * 0.4f + fwd * 2.3f + Up(1.65f), () => vae.position + Up(1.3f), () => (vae.position + hero.position) * 0.5f + Up(1.3f), 40f, 38f, 6f, 0.002f));   // in front of the two (it stood in Vaelor; 2026-11-04)
            yield return TurnTo(vae, hero.position, 0.6f);
            yield return cs.Say("Vaelor", "Copies of the plans. The island, the walls, the Keep. Keep them dry, and keep them close.", 0.95f, 1.0f);
            yield return cs.Say("Ezra", "He drew them himself. Don't ask him about the margins.", 0.82f, 0.8f);
            yield return cs.Fade(Color.black, 1f, 1.4f);
        }

        bool fogWas = true;
        float farWas = -1f;

        protected override void Finish()
        {
            World.DayNightLighting.FogOff = false;
            RenderSettings.fog = fogWas;
            if (farWas > 0f && Camera.main != null) Camera.main.farClipPlane = farWas;
            if (!CutsceneGallery.Active) AssaultStory.Mark(AssaultStory.RidgeSeen);
            var t = then; then = null;
            if (!CutsceneGallery.Active) t?.Invoke();
        }
    }

    /// <summary>
    /// Day 3's dusk on the shore (design §5, §9): the first drops, then the rain comes in over the lake; the four at the
    /// outfall pipe, the walls dim through it. Vaelor: that's our cover. They go.
    /// </summary>
    public class TheRainScene : WildScene
    {
        static System.Action then;
        public static void Play(System.Action next = null) { then = next; Chain = false; Launch<TheRainScene>("The Rain"); }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            var sm = ShoreManager.Current;
            Vector3 pipe = sm != null ? sm.Outfall : JungleSpots.Hero;
            Vector3 city = sm != null ? sm.CapitalView : pipe + Vector3.forward * 600f;
            Vector3 fwd = city - pipe; fwd.y = 0f; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            var weather = Object.FindFirstObjectByType<AssaultWeather>();
            var hero = HeroActor(pipe - fwd * 3f);
            var vae = Actor(JungleSpots.Vaelor, "Vaelor", pipe - fwd * 3.5f + right * 1.6f, Color.white);
            var ezra = Actor(JungleSpots.Ezra, "Ezra", pipe - fwd * 4.2f - right * 1.5f, Color.white);
            var nyx = Actor(JungleSpots.Nyx, "Nyx", pipe - fwd * 2.4f + right * 3f, Color.white);
            foreach (var a in new[] { hero, vae, ezra, nyx }) Face(a, city);
            yield return null;
            StartCoroutine(cs.Shot(() => pipe - fwd * 9f + Up(2.2f) + right * 3f, () => pipe - fwd * 7f + Up(2f) + right * 2f, () => city + Up(30f), () => city + Up(30f), 40f, 34f, 9f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 2f);
            yield return Cutscene.Wait(1.5f);
            if (weather != null) { weather.riseSeconds = 7f; weather.target = 0.85f; }
            yield return cs.Say("Nyx", "There. Feel it?", 1.1f, 1.2f);
            yield return Cutscene.Wait(2f);
            yield return cs.Say("Ezra", "Rain. Of course it's rain. I was just drying out.", 0.82f, 0.6f);
            StartCoroutine(cs.Shot(() => vae.position + right * -1.6f + fwd * 1.8f + Up(1.7f), () => vae.position + right * -1.4f + fwd * 1.6f + Up(1.65f), () => vae.position + Up(1.5f), () => vae.position + Up(1.5f), 36f, 33f, 8f, 0.002f));
            yield return cs.Say("Vaelor", "It's our cover. They'll see less, and hear less. Their fires will burn low.", 0.95f, 0.6f);
            yield return cs.Say("Vaelor", "There's a fisherman's boat at the old pier. We cross under the rain, to the outfall.", 0.95f, 0.6f);
            yield return cs.Say("Vaelor", "We each know our part. When it's done, we meet at the Iron Gate.", 0.95f, 0.8f);
            StartCoroutine(cs.Shot(() => pipe + right * 4f + Up(1.4f), () => pipe + right * 3.4f + Up(1.5f), () => pipe + Up(0.6f), () => pipe + Up(0.6f), 42f, 40f, 6f, 0.002f));
            yield return cs.Say(heroName, "...Let's go.", HeroPitch, 1.0f);
            yield return cs.Fade(Color.black, 1f, 1.6f);
        }

        protected override void Finish()
        {
            var w = Object.FindFirstObjectByType<AssaultWeather>();
            if (w != null) w.target = 0.85f;
            var t = then; then = null;
            if (!CutsceneGallery.Active) t?.Invoke();
        }
    }

    /// <summary>
    /// Dusk on the march, and the camp not reached (design §15): Vaelor said it before they set off. A portal opens over
    /// the hero's head, and a stone drops out of it. Then, as any death on the march: the last camp, the day again.
    /// </summary>
    public class VaelorKeepsHisWordScene : WildScene
    {
        public static void Play() { Chain = false; Launch<VaelorKeepsHisWordScene>("Vaelor Keeps His Word"); }

        /// <summary>Play it and wait for it to end (the march's clock runs it).</summary>
        public static IEnumerator PlayAndWait(Hero hero)
        {
            Play();
            yield return null;
            while (Cutscene.Active) yield return null;
        }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            Vector3 at = JungleSpots.Hero;
            var h = Player.Hero.Current;
            Vector3 fwd = h != null ? h.transform.forward : Vector3.forward;
            var hero = HeroHere();
            var w = JungleWalker.Find("Vaelor");
            Vector3 vAt = w != null && (w.transform.position - at).sqrMagnitude < 60f * 60f ? w.transform.position : at + fwd * 9f;
            var vae = Actor(JungleSpots.Vaelor, "Vaelor", vAt, Color.white);
            Face(vae, at); Face(hero, vAt);
            yield return null;
            StartCoroutine(cs.Shot(() => at + (vAt - at).normalized * -4f + Up(2.4f) + Vector3.Cross(Vector3.up, (vAt - at).normalized) * 2f,
                () => at + (vAt - at).normalized * -3.6f + Up(2.2f) + Vector3.Cross(Vector3.up, (vAt - at).normalized) * 1.6f,
                () => vae.position + Up(1.4f), () => vae.position + Up(1.4f), 40f, 36f, 5f, 0.002f));
            yield return cs.Say("Vaelor", N("Dusk, {name}. And no camp."), 0.95f, 0.5f);
            yield return cs.Say("Vaelor", "I did tell you.", 0.95f, 0.4f);
            // the portal, over his head
            Vector3 over = at + Up(7f);
            var portal = PortalCast.Open(over, Vector3.down, PortalCast.Fold, 2.2f);
            StartCoroutine(cs.Shot(() => at + fwd * 5f + Up(1.2f), () => at + fwd * 4.6f + Up(1.4f), () => at + Up(1.4f), () => over, 50f, 48f, 2.5f, 0.004f));
            yield return Cutscene.Wait(1.2f);
            yield return TurnTo(hero, over, 0.4f);
            var stoneSrc = Resources.Load<GameObject>("CutsceneProps/CP_Stone");
            var stone = stoneSrc != null ? Object.Instantiate(stoneSrc, actors) : new GameObject("Stone");
            stone.transform.position = over; stone.transform.localScale = Vector3.one * 1.6f;
            foreach (var c in stone.GetComponentsInChildren<Collider>()) Destroy(c);
            for (float t = 0f; t < 0.55f; t += Time.deltaTime)
            {
                stone.transform.position = Vector3.Lerp(over, at + Up(0.8f), (t / 0.55f) * (t / 0.55f));
                stone.transform.Rotate(Vector3.right, 400f * Time.deltaTime);
                yield return null;
            }
            AudioDirector.Play(SfxKind.Thud, 1f, 0.6f, at);
            AudioDirector.Play(SfxKind.Rumble, 0.8f, 1.2f, at);
            cs.Shake(0.6f);
            PortalCast.Close(portal);
            yield return cs.Fade(Color.black, 1f, 0.25f);
            yield return Cutscene.Wait(0.8f);
        }

        protected override void Finish() { }
    }
}
