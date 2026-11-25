using System.Collections;
using Ashvale.Audio;
using Ashvale.Pit;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Chapter VI's opening (backlog 57, 2026-11-08), before he comes to on the stone (<see cref="PitArrivalScene"/>):
    /// <list type="number">
    /// <item><b>The Crown Council</b>, in shadow — the same four seats as Chapter VII's: the governor of Vellmark dead on
    /// Ruler's Day, the Sword gone through a circle (the Traveller's work), how to take him again — at least the one who
    /// freed him is put away.</item>
    /// <item><b>The ride in</b> — Captain Hask walks the cart up the road; the Pit from outside is one small stone house,
    /// and he says so; Hask tells him not to judge it by its lid; at the door a guard's cudgel, and black.</item>
    /// </list>
    /// Both played in turn on a new Chapter VI, and from the Gallery each on its own. Their sets are built by
    /// <c>PitOpeningSets</c> (Editor) in the Pit scene, far off and switched off.
    /// </summary>
    public static class PitOpening
    {
        public const string SeenOpening = "ch6_seen_opening";
        /// <summary>One of the opening's sets in the Pit scene ("Council Hall", "Prison Road").</summary>
        public static GameObject Set(string name)
        {
            var root = GameObject.Find("Opening Sets");
            var t = root != null ? root.transform.Find(name) : null;
            return t != null ? t.gameObject : null;
        }
        /// <summary>The chain is under way (a new chapter): each scene starts the next.</summary>
        public static bool Chain;

        /// <summary>The next scene of the chain, once this one has fully ended (a scene can't start inside another's end).</summary>
        public static void Then(System.Action next)
        {
            var pm = PitManager.Current;
            if (pm == null) { Chain = false; return; }
            pm.StartCoroutine(After(next));
        }
        static IEnumerator After(System.Action next)
        {
            yield return null;
            while (Cutscene.Active) yield return null;
            next();
        }
    }

    /// <summary>6.0a The Crown Council, in shadow (the same hall and four seats as Chapter VII's council).</summary>
    public class PitCouncilScene : PitScene
    {
        public static void Play(bool chain = false) { PitOpening.Chain = chain; Launch<PitCouncilScene>("The Crown Council"); }
        protected override float FillLight => 0f;   // the hall's own candles and moon
        GameObject hall;
        static readonly Color Shadow = new Color(0.13f, 0.12f, 0.14f);
        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            hall = PitOpening.Set("Council Hall");
            if (hall == null) yield break;
            hall.SetActive(true);
            cs.DarkSet(true);
            yield return null;
            Vector3 c = hall.transform.position;
            var rulers = new Transform[4];
            Vector3[] at = { new Vector3(0f, 0f, 3.2f), new Vector3(-1.6f, 0f, 1.2f), new Vector3(1.6f, 0f, 1.2f), new Vector3(-1.6f, 0f, -1.2f) };
            for (int i = 0; i < 4; i++)
            {
                rulers[i] = Actor("V5_council", "Ruler", c + at[i], Shadow, i == 0 ? 1.06f : 1f);
                CouncilScene.Silhouette(rulers[i]);   // "only silhouettes, never faces": the one look of every council
                Face(rulers[i], c + new Vector3(0f, 0f, 0.4f));
            }
            Transform head = rulers[0];
            float deep = 0.72f, cold = 0.86f, dry = 0.95f, sharp = 1.05f;

            StartCoroutine(cs.Shot(() => c + new Vector3(0f, 5.5f, -9f), () => c + new Vector3(0f, 3.4f, -6f), () => c + Up(1f), () => c + Up(1.2f), 40f, 36f, 7f, 0.004f));
            yield return cs.Fade(Color.black, 0f, 2.5f);
            yield return cs.Say("A voice in the dark", "Ruler's Day. The governor of Vellmark, dead in her own box, in front of half the city.", cold, 1.0f);
            yield return cs.Say("Another", "The Sword. In front of every guard we had. And then gone, out of the middle of them.", sharp, 0.8f);
            StartCoroutine(cs.Shot(() => c + new Vector3(2.8f, 2.2f, -2.4f), () => c + new Vector3(2.4f, 2.0f, -2.0f), () => rulers[2].position + Up(1.4f), () => rulers[2].position + Up(1.4f), 34f, 32f, 5f, 0.003f));
            yield return cs.Say("A third", "A circle on the floor of her box. The Traveller's work.", dry, 1.0f);
            yield return cs.Say("The fourth", "Then how do we take him a second time? He knows our faces now. He won't walk into a cell again.", sharp * 0.95f, 0.8f);
            yield return cs.Say("A voice in the dark", N("We have the one who freed him, at least. {Epithet}. Hask's men took {him} in the alleys."), cold, 1.0f);
            StartCoroutine(cs.Shot(() => c + new Vector3(1.1f, 2.1f, -1.3f), () => c + new Vector3(0.9f, 2.0f, -0.9f), () => head.position + Up(1.4f), () => head.position + Up(1.4f), 34f, 32f, 4f, 0.003f));
            yield return cs.Say("At the head of the table", N("Then put {him} where nobody comes back from. The Pit."), deep, 0.8f);
            yield return cs.Say("At the head of the table", N("If the Sword cares for {him}, let the Sword come and look for {him} there."), deep, 1.4f);
            yield return cs.Fade(Color.black, 1f, 1.5f);
        }

        protected override void Finish()
        {
            if (hall != null) hall.SetActive(false);
            if (cs != null) cs.DarkSet(false);
            if (PitOpening.Chain && !CutsceneGallery.Active) PitOpening.Then(() => PitRideScene.Play(true)); else PitOpening.Chain = false;
        }
    }

    /// <summary>6.0b The ride in, the same night Chapter V's "Taken" sends the cart out (the Chapter V session, 2026-11-08):
    /// in the dark, chained wrists and ankles, his gear gone to the Watch. Hask, the small stone house, a joke, a cudgel, black.</summary>
    public class PitRideScene : PitScene
    {
        public static void Play(bool chain = false) { PitOpening.Chain = chain; Launch<PitRideScene>("The Ride In"); }
        protected override float FillLight => 0.45f;   // night outside, not the depth's dark: enough to read faces
        GameObject road;

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            road = PitOpening.Set("Prison Road");
            if (road == null) yield break;
            // the open air at night, for the length of the scene: the Pit's own lights muted (DarkSet, put back after),
            // then the road's own moon, a night sky and a cold ambient; the lamp at the door the one warm light
            cs.DarkSet(true);
            road.SetActive(true);
            RenderSettings.ambientLight = new Color(0.11f, 0.12f, 0.17f);
            if (cs.Cam != null) cs.Cam.backgroundColor = new Color(0.03f, 0.04f, 0.07f);
            yield return null;
            Vector3 o = road.transform.position;
            Vector3 door = o + new Vector3(0f, 0f, 64f - 2.6f);

            // the cart, him in it in his irons, Hask walking beside, a guard behind
            // (as Chapter V's "Taken" sends it out of the north gate: the same cart, him sat in the back)
            var w = Resources.Load<GameObject>("Visuals/PrisonCart");
            if (w == null) w = Resources.Load<GameObject>("Visuals/Wagon");
            if (w == null) yield break;
            var cart = Instantiate(w, o + new Vector3(0f, 0f, 4f), Quaternion.LookRotation(Vector3.forward)).transform;
            cart.SetParent(actors, true);
            WagonGait.On(cart.gameObject);
            var hero = Actor("HeroVisual", heroName, cart.position, Color.white);   // as he was taken: nothing in his hands, nothing worn
            StartCoroutine(Irons(cart));
            hero.SetParent(cart, true); hero.localPosition = new Vector3(0f, 0.9f, -1.0f); hero.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var hask = Actor(Resources.Load<GameObject>("Visuals/V5_hask") != null ? "V5_hask" : "V5_guard", CaptureCutscene.Hask, o + new Vector3(1.6f, 0f, 4.4f), Color.white);
            var guard = Actor("V5_guard", "Guard", o + new Vector3(-1.4f, 0f, 2.4f), Color.white);
            float rideSeconds = 14f;
            StartCoroutine(Roll(cart, cart.position, o + new Vector3(0f, 0f, 56f), rideSeconds));
            StartCoroutine(Walk(hask, hask.position, o + new Vector3(1.6f, 0f, 56.4f), rideSeconds));
            StartCoroutine(Walk(guard, guard.position, o + new Vector3(-1.4f, 0f, 54.4f), rideSeconds));

            // the road, from the side and above
            StartCoroutine(cs.Shot(() => cart.position + new Vector3(7f, 3.2f, -3f), () => cart.position + new Vector3(6f, 2.6f, 1f), () => cart.position + Up(1.2f), () => cart.position + Up(1.2f), 44f, 42f, 6f, 0.004f));
            yield return cs.Fade(Color.black, 0f, 1.6f);
            yield return cs.Say(CaptureCutscene.Hask, "Not long now. Sit still.", 0.85f, 0.8f);
            // ahead, over his shoulder: the house on its bare hill
            StartCoroutine(cs.Shot(() => cart.position + new Vector3(0.6f, 3.8f, -4.5f), () => cart.position + new Vector3(0.4f, 3.4f, -3.6f), () => door + Up(1.6f), () => door + Up(1.4f), 42f, 38f, 5f, 0.003f));   // high, from behind the cart: the road, the house at its end
            yield return Cutscene.Wait(1.4f);
            yield return cs.Say(heroName, "That's it? That's the great Pit? I've seen bigger privies.", HeroPitch, 0.6f);
            StartCoroutine(cs.Shot(() => hask.position + hask.forward * 3.4f + hask.right * 1.4f + Up(1.7f), () => hask.position + hask.forward * 3.0f + hask.right * 1.2f + Up(1.6f), () => hask.position + Up(1.2f), () => hask.position + Up(1.2f), 36f, 34f, 4f, 0.003f));   // ahead of him as he walks: his face, the cart behind
            yield return cs.Say(CaptureCutscene.Hask, "Don't judge it by the house. The house is only the lid. Everything else goes down.", 0.85f, 0.6f);
            yield return cs.Say(CaptureCutscene.Hask, "Eighty floors, they say. Nobody's come up to tell us if that's true.", 0.85f, 1.0f);
            // the door: the cart stops, a guard steps up behind him
            for (float t = 0f; t < rideSeconds && (cart.position - (o + new Vector3(0f, 0f, 56f))).sqrMagnitude > 0.05f; t += Time.deltaTime) yield return null;
            Vector3 stop = cart.position;
            StartCoroutine(cs.Shot(() => stop + new Vector3(-4.8f, 2.2f, 0.4f), () => stop + new Vector3(-4.2f, 2.0f, 0.8f), () => door + Up(1.2f), () => stop + Up(1.3f), 42f, 40f, 3f, 0.003f));   // the guard's side, clear of Hask
            yield return cs.Say(heroName, "So this is where you leave me, Captain?", HeroPitch, 0.5f);
            yield return cs.Say(CaptureCutscene.Hask, "This is where everybody leaves you.", 0.85f, 0.4f);
            yield return Walk(guard, guard.position, stop + new Vector3(-0.5f, 0f, -0.9f), 0.8f);
            Face(guard, hero.position);
            yield return cs.Say("Guard", "Mind your head.", 0.9f, 0.1f);
            var ganim = guard.GetComponentInChildren<Animator>();
            AnimCue.Fire(ganim, "Attack", null);
            yield return Cutscene.Wait(0.3f);
            AudioDirector.Play(SfxKind.HitPhysical, 1f, 0.7f, hero.position);
            cs.SetVeil(Color.black, 1f);   // the blow: black at once
            AudioDirector.Play(SfxKind.Thud, 0.8f, 0.8f, hero.position);
            yield return Cutscene.Wait(1.6f);
        }

        /// <summary>His chains, rattling with the cart's every jolt while it rolls.</summary>
        IEnumerator Irons(Transform cart)
        {
            Vector3 last = cart.position;
            while (cart != null)
            {
                yield return Cutscene.Wait(Random.Range(0.6f, 1.1f));
                if (cart == null) yield break;
                if ((cart.position - last).sqrMagnitude > 0.01f) AudioDirector.Play(SfxKind.ChainRattle, 0.35f, Random.Range(1.2f, 1.4f), cart.position);
                last = cart.position;
            }
        }

        IEnumerator Roll(Transform t, Vector3 from, Vector3 to, float seconds)
        {
            for (float x = 0f; x < 1f; x += Time.deltaTime / seconds)
            {
                if (t == null) yield break;
                t.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, x));
                yield return null;
            }
            if (t != null) t.position = to;
        }

        protected override void Finish()
        {
            if (road != null) road.SetActive(false);
            if (cs != null) cs.DarkSet(false);
            if (!CutsceneGallery.Active) PitStory.Mark(PitOpening.SeenOpening);
            bool next = PitOpening.Chain && !CutsceneGallery.Active;
            PitOpening.Chain = false;
            if (next) PitOpening.Then(() => { if (!PitStory.Has(PitScenes.SeenArrival)) PitArrivalScene.Play(); });
        }
    }
}
