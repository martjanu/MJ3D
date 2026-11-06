using System.Collections;
using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Player;
using Ashvale.Throne;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// The world prologue (2026-11-02; Docs/Ashvale/ashvale-prologue-plan.md), ~87 s before Chapter 0's opening, every
    /// beat on the "Prologue" music (Tools/render_prologue_music.py, played once from the scene's first frame):
    ///   0–3     cold open: shadows pour through the Keep, a violet flare, cut to black
    ///   3–25    the world at dawn, a short cut a place: the lake, the Greyspine, the Sunscar, the Pale Sea, Vellmark, the
    ///           jungle, the Capital on the Crown Mere ("Aldane. A land of sea and stone, sand and forest.")
    ///   25–43   the four councillors each in his own land; the Throne Hall's four high chairs round an empty throne; a
    ///           village and the tax collector at its door
    ///   43–61   violet crystal cut from the rock; the workshop's failures; the three artefacts on a cloth, and Gravesong
    ///           flaring at the hand that reaches for it
    ///   61–73   the coup by night: the artefacts taken, shadows through the halls, the councillors falling one by one
    ///   73–79.5 the hooded figure climbs to the throne and sits; a violet gleam under the hood; the music stops
    ///   81–87   ASHVALE
    /// The figure's face is never shown and never named. Skippable; in the Cutscene Gallery (Chapter 0's page).
    /// </summary>
    public class PrologueScene : StoryScene
    {
        public const string Name = "Aldane";
        public static void Play(System.Action then = null) { var s = Launch<PrologueScene>("Aldane"); s.then = then; }

        System.Action then;
        AudioSource music;
        Hero hidden;
        float t0;
        Light flare;

        static PrologueStage St => PrologueStage.Current;
        static Vector3 At(Transform t, Vector3 fallback) => t != null ? t.position : fallback;

        /// <summary>Wait until this many seconds into the prologue (its music's clock).</summary>
        IEnumerator Until(float t) { while (Time.unscaledTime - t0 < t) yield return null; }

        /// <summary>A camera move that has to be over by <paramref name="end"/> (it starts now).</summary>
        IEnumerator ShotTo(float end, Vector3 from, Vector3 to, Vector3 lookFrom, Vector3 lookTo, float fovFrom, float fovTo)
        {
            float secs = Mathf.Max(0.2f, end - (Time.unscaledTime - t0));
            StartCoroutine(cs.Shot(() => from, () => to, () => lookFrom, () => lookTo, fovFrom, fovTo, secs + 0.1f, 0.01f));
            yield return Until(end);
        }

        Transform Councillor(int i, Vector3 at) => Actor(Looks[i], LookNames[i], at, Color.white);
        static readonly string[] Looks = { "V5_c0p_councillor_plains", "V5_c0p_councillor_mountains", "V5_c0p_councillor_sands", "V5_c0p_councillor_sea" };
        static readonly string[] LookNames = { "The Councillor of the Plains", "The Councillor of the Mountains", "The Councillor of the Sands", "The Councillor of the Sea" };

        /// <summary>The hooded figure, its gleam off until the throne.</summary>
        Transform Figure(Vector3 at)
        {
            var f = Actor("V5_c0p_hooded", "A Hooded Figure", at, Color.white);
            Gleam(f, false);
            return f;
        }

        static void Gleam(Transform figure, bool on)
        {
            if (figure == null) return;
            foreach (var t in figure.GetComponentsInChildren<Transform>(true)) if (t.name.Contains("gleam")) t.gameObject.SetActive(on);
        }

        static void Trigger(Transform a, string trigger) { var an = a != null ? a.GetComponentInChildren<Animator>() : null; if (an != null) an.SetTrigger(trigger); }

        void Flare(Vector3 at, float intensity, float range)
        {
            if (flare == null) { flare = new GameObject("Violet Flare").AddComponent<Light>(); flare.transform.SetParent(actors, false); flare.type = LightType.Point; flare.color = new Color(0.62f, 0.35f, 1f); }
            flare.transform.position = at; flare.range = range; flare.intensity = intensity; flare.enabled = intensity > 0f;
        }

        IEnumerator FadeFlare(float seconds)
        {
            if (flare == null) yield break;
            float from = flare.intensity;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) { flare.intensity = Mathf.Lerp(from, 0f, t / seconds); yield return null; }
            flare.enabled = false;
        }

        protected override IEnumerator Run()
        {
            yield return null;
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.None;
            AudioDirector.AmbienceOverride = AmbienceKind.None;
            hidden = Hero.Current; if (hidden != null) hidden.gameObject.SetActive(false);
            var clip = Resources.Load<AudioClip>("Audio/Music/Prologue/music_prologue");
            music = gameObject.AddComponent<AudioSource>();
            music.clip = clip; music.loop = false; music.spatialBlend = 0f; music.volume = Core.GameSettings.MasterVolume * Core.GameSettings.MusicVolume; music.ignoreListenerPause = true;
            var st = St;
            Vector3 hallC = At(st != null ? st.throne : null, new Vector3(2000f, 0f, 0f));
            Vector3 door = At(st != null ? st.hallDoor : null, hallC - Vector3.forward * 26f);
            Vector3 table = At(st != null ? st.clothTable : null, new Vector3(2600f, 0f, 0f));
            Vector3 hallAxis = (hallC - door); hallAxis.y = 0f; hallAxis = hallAxis.sqrMagnitude > 0.01f ? hallAxis.normalized : Vector3.forward;
            Vector3 hallSide = Vector3.Cross(Vector3.up, hallAxis);
            if (music.clip != null) music.Play();
            t0 = Time.unscaledTime;

            // ---------------- 0. cold open: the coup, a flash of it
            cs.DarkSet(true);
            var cold = Figure(hallC - hallAxis * 10f);
            Face(cold, hallC);
            StartCoroutine(cs.Shot(() => door + hallAxis * 4f + Vector3.up * 1.2f, () => door + hallAxis * 7f + Vector3.up * 1.4f, () => hallC + Vector3.up * 2f, () => hallC + Vector3.up * 2.4f, 52f, 46f, 3.2f, 0.02f));
            cs.SetVeil(Color.black, 0f);
            for (int i = 0; i < 4; i++) ShadowForm.Burst(hallC - hallAxis * (14f - i * 3f) + hallSide * (i % 2 == 0 ? 2.5f : -2.5f), 2.2f);
            AudioDirector.Play(SfxKind.FireRoar, 0.7f, 0.6f); AudioDirector.Play(SfxKind.Whisper, 0.6f, 0.7f);
            yield return Until(1.6f);
            Flare(cold.position + Vector3.up * 1.4f + hallAxis * 0.6f, 9f, 18f); AudioDirector.Play(SfxKind.HitMagic, 0.9f, 0.6f);
            cs.Shake(0.3f);
            yield return Until(3.0f);
            cs.SetVeil(Color.black, 1f);   // hard cut
            if (flare != null) flare.enabled = false;
            cold.gameObject.SetActive(false);
            cs.DarkSet(false);

            // ---------------- 1. the world at dawn
            DawnSky(true);
            AudioDirector.AmbienceOverride = AmbienceKind.DesertWind;
            var places = new[] { "Lake", "Greyspine", "Sunscar", "PaleSea", "Vellmark", "Jungle", "Capital" };
            Vector3 east = st != null ? (st.Place("Vellmark") - st.Place("Ashvale")) : Vector3.right;
            east.y = 0f; east = east.sqrMagnitude > 0.01f ? east.normalized : Vector3.right;
            Vector3 north = Quaternion.Euler(0f, -90f, 0f) * east;
            StartCoroutine(SailShips(22f));
            for (int i = 0; i < places.Length; i++)
            {
                float start = 3f + i * 22f / places.Length, end = 3f + (i + 1) * 22f / places.Length;
                Vector3 p = st != null ? st.Place(places[i]) : Vector3.zero;
                // each shot from the south, a different side and height, always moving
                Vector3 side = (i % 2 == 0 ? -east : east);
                float dist = places[i] == "Greyspine" ? 120f : places[i] == "Lake" ? 60f : 75f, h = places[i] == "Greyspine" ? 60f : places[i] == "PaleSea" ? 26f : 38f;
                Vector3 from = p - north * dist + side * dist * 0.5f + Vector3.up * h;
                Vector3 to = p - north * dist * 0.75f + side * dist * 0.2f + Vector3.up * h * 0.85f;
                if (i == 0) cs.SetVeil(Color.black, 0f);
                if (places[i] == "PaleSea") AudioDirector.AmbienceOverride = AmbienceKind.Sea;
                else if (places[i] == "Vellmark") { AudioDirector.AmbienceOverride = AmbienceKind.DesertWind; AudioDirector.Play(SfxKind.Bell, 0.6f, 0.8f); }
                else if (places[i] == "Jungle") { AudioDirector.Play(SfxKind.Birdcall, 0.6f, 1f); AudioDirector.Play(SfxKind.MonkeyCall, 0.35f, 1f); }
                else if (places[i] == "Lake") AudioDirector.Play(SfxKind.WingFlap, 0.5f, 1.1f);
                else if (places[i] == "Capital") AudioDirector.Play(SfxKind.Bell, 0.5f, 0.6f);
                if (i == 3) StartCoroutine(cs.Card("Aldane. A land of sea and stone, sand and forest.", 6.2f));
                yield return ShotTo(end, from, to, p + north * 10f, p + north * 4f, 42f, 38f);
            }

            // ---------------- 2. four councillors, the empty throne, the hungry villages (the dawn sky still over the land)
            AudioDirector.AmbienceOverride = AmbienceKind.None;
            var council = new List<Transform>();
            StartCoroutine(cs.Card("Four councillors shared it, each to his own.", 4.4f));
            for (int i = 0; i < 4; i++)
            {
                float end = 25f + (i + 1) * 1.5f;
                var land = st != null && st.lands != null && i < st.lands.Length ? st.lands[i] : null;
                Vector3 c = At(land, new Vector3(2800f + i * 120f, 0f, 0f)); Vector3 fw = land != null ? land.forward : Vector3.forward;
                var who = Councillor(i, c); Face(who, c + fw * 5f); council.Add(who);
                AudioDirector.Play(i == 3 ? SfxKind.Splash : SfxKind.StepGrass, 0.3f, 1f);
                yield return ShotTo(end, c + fw * 4.2f + Vector3.up * 1.7f + Vector3.Cross(Vector3.up, fw) * 1.4f, c + fw * 3.4f + Vector3.up * 1.6f + Vector3.Cross(Vector3.up, fw) * 0.8f, c + Vector3.up * 1.45f, c + Vector3.up * 1.45f, 34f, 30f);
            }
            foreach (var c in council) c.gameObject.SetActive(false);
            // the hall: four high chairs round an empty throne, dust on its steps
            StartCoroutine(cs.Card("And the throne stood empty.", 3.4f));
            AudioDirector.Play(SfxKind.DoorOpen, 0.4f, 0.7f);
            yield return ShotTo(36f, door + hallAxis * 2f + Vector3.up * 5f, hallC - hallAxis * 9f + Vector3.up * 3.2f, hallC + Vector3.up * 1.5f, hallC + Vector3.up * 1.6f, 48f, 42f);
            // the village: a tax collector at a door, thin faces
            Vector3 vil = At(st != null ? st.village : null, new Vector3(2200f, 0f, 0f)), vdoor = At(st != null ? st.villageDoor : null, vil + Vector3.forward * 5f);
            var taxman = Actor("V5_official", "Tax Collector", vdoor - Vector3.forward * 1.4f, Color.white);
            var farmer = Actor("V5_commoner_m", "Farmer", vdoor - Vector3.forward * 0.1f, Color.white);
            var wife = Actor("V5_commoner_f", "Farmer's Wife", vdoor + Vector3.right * 1.1f, Color.white);
            var child = Actor("V5_commoner_f", "Child", vdoor + Vector3.right * 1.6f - Vector3.forward * 0.4f, Color.white, 0.7f);
            Face(taxman, farmer.position); Face(farmer, taxman.position); Face(wife, taxman.position); Face(child, taxman.position);
            StartCoroutine(cs.Card("And between their borders, the people went hungry.", 4.8f));
            AudioDirector.Play(SfxKind.Place, 0.5f, 0.8f); Trigger(taxman, "Interact");
            yield return ShotTo(43f, vdoor + new Vector3(-6f, 2.2f, -5f), vdoor + new Vector3(-4.6f, 1.9f, -3.8f), vdoor + Vector3.up * 1.2f, vdoor + Vector3.up * 1.3f, 40f, 36f);
            taxman.gameObject.SetActive(false); farmer.gameObject.SetActive(false); wife.gameObject.SetActive(false); child.gameObject.SetActive(false);

            // ---------------- 3. the experiments
            DawnSky(false);
            cs.DarkSet(true);
            Vector3 mine = At(st != null ? st.mine : null, new Vector3(2400f, 0f, 0f));
            var digger = Figure(mine + Vector3.forward * 1.2f);
            Face(digger, mine + Vector3.forward * 4f);
            StartCoroutine(Pickaxe(digger, mine + Vector3.forward * 3f, 48f));
            yield return ShotTo(48f, mine + new Vector3(3.4f, 1.7f, 1.2f), mine + new Vector3(2.7f, 1.5f, 1.5f), digger.position + Vector3.up * 1.1f, digger.position + Vector3.up * 1.2f + Vector3.forward * 0.8f, 44f, 40f);
            digger.gameObject.SetActive(false);
            Vector3 bench = At(st != null ? st.bench : null, new Vector3(2600f, 0f, 6f)), burnt = At(st != null ? st.burntBench : null, bench + Vector3.right * 5f);
            var maker = Figure(bench - Vector3.forward * 1.1f); Face(maker, bench);
            StartCoroutine(cs.Card("Deep in the rock, someone found a power that should have stayed buried.", 5.6f));
            Trigger(maker, "Interact"); AudioDirector.Play(SfxKind.Repair, 0.4f, 1.2f, bench);
            StartCoroutine(Fail(bench + Vector3.up * 1.15f + Vector3.right * 0.6f, 50.6f));
            yield return ShotTo(53f, bench + new Vector3(1.8f, 1.9f, 1.7f), bench + new Vector3(1.1f, 1.7f, 1.2f), bench + Vector3.up * 1.0f - Vector3.forward * 0.4f, bench + Vector3.up * 1.05f - Vector3.forward * 0.5f, 42f, 36f);
            maker.gameObject.SetActive(false);
            yield return ShotTo(55f, burnt + new Vector3(-2.6f, 1.4f, -2.6f), burnt + new Vector3(-2f, 1.0f, -2f), burnt + Vector3.up * 0.3f, burnt + Vector3.up * 0.3f, 40f, 38f);
            // the three on the cloth; a hand reaches for the sword, the blade flares, the hand jerks back
            var art = Artefacts(table);
            var reach = Figure(table - Vector3.forward * 1.25f); Face(reach, table);
            StartCoroutine(Reach(reach, art[2], 58.4f));
            yield return ShotTo(61f, table + new Vector3(1.5f, 1.6f, 1.7f), table + new Vector3(0.9f, 1.3f, 1.1f), table + Vector3.up * 0.75f, table + Vector3.up * 0.8f, 38f, 32f);
            reach.gameObject.SetActive(false);

            // ---------------- 4. the coup, by night
            var thief = Figure(table - Vector3.forward * 1.25f); Face(thief, table);
            Trigger(thief, "Interact"); AudioDirector.Play(SfxKind.Pickup, 0.6f, 0.7f, table);
            StartCoroutine(TakeAll(art, 62.6f));
            yield return ShotTo(64f, table + new Vector3(-1.9f, 1.4f, 1.9f), table + new Vector3(-1.4f, 1.5f, 1.5f), thief.position + Vector3.up * 1.1f, thief.position + Vector3.up * 1.3f, 42f, 38f);
            thief.gameObject.SetActive(false);
            // shadows pour through the Keep's halls
            AudioDirector.Play(SfxKind.DoorOpen, 0.8f, 0.6f); AudioDirector.Play(SfxKind.Wail, 0.5f, 0.7f);
            StartCoroutine(Pour(door, hallAxis, hallSide, 64f, 67f));
            yield return ShotTo(67f, door + hallAxis * 1f + Vector3.up * 2.4f, door + hallAxis * 5f + Vector3.up * 2.2f, door + hallAxis * 14f + Vector3.up * 1.2f, door + hallAxis * 16f + Vector3.up * 1.2f, 50f, 46f);
            // the councillors fall one by one, at their chairs, in silhouette
            for (int i = 0; i < 4; i++)
            {
                var ch = st != null && st.chairs != null && i < st.chairs.Length ? st.chairs[i] : null;
                Vector3 cp = At(ch, hallC + hallSide * (i < 2 ? -4f : 4f) - hallAxis * (i % 2 == 0 ? 3f : 6f));
                council[i].gameObject.SetActive(true);
                council[i].position = cp + (ch != null ? ch.forward : -hallAxis) * 1.2f; Face(council[i], hallC - hallAxis * 12f);
            }
            StartCoroutine(cs.Card("In a single night, the council fell.", 4.2f));
            StartCoroutine(Fall(council, 67.6f, 1.25f));
            Flare(hallC + Vector3.up * 6f - hallAxis * 4f, 2.2f, 30f);
            yield return ShotTo(73f, hallC - hallAxis * 18f + Vector3.up * 3.6f + hallSide * 4f, hallC - hallAxis * 15f + Vector3.up * 3f + hallSide * 2.5f, hallC - hallAxis * 4f + Vector3.up * 1.2f, hallC - hallAxis * 3f + Vector3.up * 1.2f, 46f, 42f);
            foreach (var c in council) c.gameObject.SetActive(false);

            // ---------------- 5. the new ruler
            Vector3 seat = At(st != null ? st.throneSeat : null, hallC + Vector3.up * 0.6f);
            var ruler = Figure(hallC - hallAxis * 6f);
            Face(ruler, hallC);
            StartCoroutine(Climb(ruler, hallC - hallAxis * 6f, seat, -hallAxis, 73.2f, 77.2f));
            StartCoroutine(cs.Card("Aldane had a ruler at last.", 3.6f));
            StartCoroutine(cs.Shot(() => hallC - hallAxis * 13f + Vector3.up * 1.0f, () => hallC - hallAxis * 7.5f + Vector3.up * 1.4f, () => hallC + Vector3.up * 1.5f, () => seat + Vector3.up * 1.4f, 44f, 34f, 6.4f, 0.01f));
            yield return Until(78.6f);
            Gleam(ruler, true); Flare(seat + Vector3.up * 1.6f - hallAxis * 0.6f, 1.6f, 3f);
            AudioDirector.Play(SfxKind.Whisper, 0.5f, 0.6f);
            yield return Until(79.5f);
            cs.SetVeil(Color.black, 1f);   // the music stops with the picture
            if (flare != null) flare.enabled = false;
            ruler.gameObject.SetActive(false);
            cs.DarkSet(false);
            yield return Until(81f);
            // the title over black: no veil over it (the veil is drawn above the title), the camera on nothing
            cs.DarkSet(true);
            StartCoroutine(cs.Shot(() => new Vector3(0f, 5000f, 0f), () => new Vector3(0f, 5000f, 0f), () => new Vector3(0f, 6000f, 0f), () => new Vector3(0f, 6000f, 0f), 40f, 40f, 6f, 0f));
            yield return null;
            cs.SetVeil(Color.black, 0f);
            yield return cs.Title("ASHVALE", "", 3.6f);
            yield return Until(86.8f);
        }

        Material skyWas, sky;
        CameraClearFlags clearWas;

        /// <summary>The dawn sky over the land (the HDRIs World.SkyDome uses; the Prologue scene has no day/night of its own).</summary>
        void DawnSky(bool on)
        {
            var cam = Camera.main;
            if (on)
            {
                var src = Resources.Load<Material>("Sky/Ashvale Sky");
                var day = Resources.Load<Cubemap>("Sky/kloofendal_48d_partly_cloudy_puresky_2k"); var dawn = Resources.Load<Cubemap>("Sky/qwantani_dawn_puresky_2k"); var night = Resources.Load<Cubemap>("Sky/qwantani_night_puresky_2k");
                if (src == null || day == null || dawn == null || night == null || cam == null) return;
                sky = new Material(src) { name = "Prologue Dawn" };
                sky.SetTexture("_Day", day); sky.SetTexture("_Dusk", dawn); sky.SetTexture("_Night", night);
                sky.SetVector("_Weights", new Vector4(0.45f * 0.85f, 0.55f * 0.35f, 0f, 0f));
                sky.SetColor("_Tint", Color.white); sky.SetFloat("_Exposure", 1f); sky.SetColor("_Horizon", RenderSettings.fogColor); sky.SetFloat("_Band", 0.14f);
                skyWas = RenderSettings.skybox; clearWas = cam.clearFlags;
                RenderSettings.skybox = sky; cam.clearFlags = CameraClearFlags.Skybox;
            }
            else if (sky != null)
            {
                RenderSettings.skybox = skyWas; if (cam != null) cam.clearFlags = clearWas;
                Destroy(sky); sky = null;
            }
        }

        IEnumerator SailShips(float seconds)
        {
            var st = St; if (st == null || st.ships == null) yield break;
            var from = new Vector3[st.ships.Length];
            for (int i = 0; i < from.Length; i++) if (st.ships[i] != null) from[i] = st.ships[i].position;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < from.Length; i++)
                    if (st.ships[i] != null) { var s = st.ships[i]; s.position = from[i] + s.forward * t * 3.2f + Vector3.up * Mathf.Sin(t * 1.3f + i) * 0.15f; s.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.1f + i) * 3f, s.localEulerAngles.y, 0f); }
                yield return null;
            }
            for (int i = 0; i < from.Length; i++) if (st.ships[i] != null) st.ships[i].position = from[i];
        }

        IEnumerator Pickaxe(Transform who, Vector3 rock, float until)
        {
            while (Time.unscaledTime - t0 < until - 0.4f)
            {
                Player.AnimCue.Fire(who, "Chop", "Interact");
                yield return Cutscene.Wait(0.35f);
                AudioDirector.Play(SfxKind.HitPhysical, 0.55f, 1.5f, rock); AudioDirector.Play(SfxKind.Repair, 0.3f, 1.8f, rock);
                yield return Cutscene.Wait(0.75f);
            }
        }

        /// <summary>A failure on the bench: the crystal cracks, a burst of shadow, a scorch.</summary>
        IEnumerator Fail(Vector3 at, float when)
        {
            yield return Until(when);
            AudioDirector.Play(SfxKind.WoodSnap, 0.8f, 1.7f, at); Flare(at, 3.5f, 6f);
            yield return Cutscene.Wait(0.35f);
            ShadowForm.Burst(at, 1.2f); AudioDirector.Play(SfxKind.FireRoar, 0.6f, 0.9f, at); cs.Shake(0.2f);
            StartCoroutine(FadeFlare(1.2f));
        }

        Transform[] Artefacts(Vector3 table)
        {
            Transform Put(string res, string name, Vector3 at, Vector3 euler)
            {
                var prefab = Resources.Load<GameObject>(res);
                var t = prefab != null ? Instantiate(prefab, actors).transform : new GameObject(name).transform;
                t.name = name; t.SetParent(actors, true); t.position = at; t.rotation = Quaternion.Euler(euler);
                return t;
            }
            float top = 0.73f;
            return new[]
            {
                Put("HeldWeapons/item_c12_sceptre", "The Sceptre of Shades", table + new Vector3(-0.6f, top + 0.03f, 0f), new Vector3(0f, 0f, 90f)),
                Put("ThroneProps/TP_EmberOfNight", "The Ember of Night", table + new Vector3(0f, top + 0.02f, 0f), new Vector3(90f, 0f, 0f)),
                Put("HeldWeapons/item_c12_gravesong", "Gravesong", table + new Vector3(0.55f, top + 0.03f, 0.05f), new Vector3(0f, 20f, 90f)),
            };
        }

        /// <summary>A hand reaches for the sword: the blade flares violet and the hand jerks back.</summary>
        IEnumerator Reach(Transform who, Transform sword, float when)
        {
            yield return Until(when - 1.2f);
            Trigger(who, "Interact");
            yield return Until(when);
            Vector3 p = sword != null ? sword.position : who.position + who.forward;
            Flare(p + Vector3.up * 0.2f, 6f, 6f); AudioDirector.Play(SfxKind.HitMagic, 0.9f, 0.7f, p); cs.Shake(0.15f);
            Player.AnimCue.Fire(who, Player.CutsceneMoves.HitHead, "Hit");
            StartCoroutine(Walk(who, who.position, who.position - who.forward * 0.5f, 0.3f));
            StartCoroutine(FadeFlare(1.1f));
        }

        IEnumerator TakeAll(Transform[] art, float when)
        {
            yield return Until(when);
            foreach (var a in art) if (a != null) a.gameObject.SetActive(false);
        }

        IEnumerator Pour(Vector3 door, Vector3 axis, Vector3 side, float from, float to)
        {
            int k = 0;
            while (Time.unscaledTime - t0 < to)
            {
                ShadowForm.Burst(door + axis * (3f + k * 2.2f) + side * ((k % 3) - 1) * 2.4f, 1.8f);
                if (k % 2 == 0) AudioDirector.Play(SfxKind.Whisper, 0.4f, 0.6f + 0.1f * (k % 3));
                k++;
                yield return Cutscene.Wait(0.4f);
            }
        }

        IEnumerator Fall(List<Transform> council, float start, float gap)
        {
            for (int i = 0; i < council.Count; i++)
            {
                yield return Until(start + i * gap);
                var c = council[i];
                ShadowForm.Burst(c.position + Vector3.up * 0.8f, 1.3f);
                Player.AnimCue.Fire(c, Player.CutsceneMoves.Death(i), "Die");
                AudioDirector.Play(SfxKind.Wail, 0.35f, 0.8f + 0.08f * i, c.position);
                yield return Cutscene.Wait(0.5f);
                AudioDirector.Play(SfxKind.Thud, 0.6f, 0.9f, c.position);
            }
        }

        /// <summary>Up the dais and onto the throne: steps on the stone, the seat creaks.</summary>
        IEnumerator Climb(Transform who, Vector3 from, Vector3 seat, Vector3 facing, float start, float sit)
        {
            yield return Until(start);
            float walk = sit - start - 0.4f;
            Vector3 stand = seat + facing * 0.9f; stand.y = from.y;
            StartCoroutine(Walk(who, from, stand, walk));
            for (float t = 0f; t < walk; t += 0.55f) { AudioDirector.Play(SfxKind.StepStone, 0.45f, 0.9f, who.position); yield return Cutscene.Wait(0.55f); }
            yield return Until(sit);
            if (!SitPose.Sit(who, seat, facing)) { who.position = seat; who.rotation = Quaternion.LookRotation(facing); }
            AudioDirector.Play(SfxKind.Creak, 0.6f, 0.8f, seat);
        }

        protected override void Finish()
        {
            DawnSky(false);
            if (music != null) music.Stop();
            AudioDirector.MusicOverride = null; AudioDirector.AmbienceOverride = null;
            if (hidden != null) hidden.gameObject.SetActive(true);
            var t = then; then = null;
            t?.Invoke();
        }
    }
}
