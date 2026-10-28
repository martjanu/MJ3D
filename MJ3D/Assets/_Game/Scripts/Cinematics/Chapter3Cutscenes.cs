using System.Collections;
using Ashvale.Audio;
using Ashvale.Coast;
using Ashvale.Core;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>Shared bits for the Saltreach cutscenes: the lamp room, the keeper actor, hiding the live NPCs.</summary>
    public abstract class SaltreachScene : StoryScene
    {
        protected const float Top = Coast.SaltreachMap.LighthouseTop;
        protected const string Keeper = "Tobias Wren";
        protected static readonly Color KeeperCloth = new Color(0.25f, 0.3f, 0.4f);
        protected float KeeperPitch => Pitch("npc_keeper");

        /// <summary>A point in the lighthouse: radius from its axis, compass degrees (0 = north/+z), height.</summary>
        protected static Vector3 L(float r, float deg, float y)
        {
            var c = SaltreachMap.Lighthouse;
            return c + new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * r, y, Mathf.Cos(deg * Mathf.Deg2Rad) * r);
        }

        /// <summary>The live people the scene hid, to bring back after it. Switching on every NpcBrain in the scene also
        /// woke ones that were off on purpose — the Kittiwake's crew on her deck after "Farewell" sailed her out, with
        /// no NavMesh under them ("Failed to create agent").</summary>
        static readonly System.Collections.Generic.List<GameObject> hiddenNpcs = new System.Collections.Generic.List<GameObject>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() => hiddenNpcs.Clear();

        /// <param name="leaveOff">People under this stay off (the crew of a ship that has sailed away with her deck).</param>
        protected static void ShowNpcs(bool on, Transform leaveOff = null)
        {
            if (!on)
            {
                foreach (var n in Npc.NpcBrain.All.ToArray()) if (n != null && n.gameObject.activeSelf) { hiddenNpcs.Add(n.gameObject); n.gameObject.SetActive(false); }
                return;
            }
            foreach (var g in hiddenNpcs) if (g != null && (leaveOff == null || !g.transform.IsChildOf(leaveOff))) g.SetActive(true);
            hiddenNpcs.Clear();
        }

        protected Transform KeeperActor(Vector3 at) => Villager(Keeper, at, KeeperCloth, 0.95f);

        protected static GameObject ShipModel => RescueShip.Current != null ? RescueShip.Current.shipModel : null;
        /// <summary>The ghost galleon (falls back to the Kittiwake, ghosted, if the model is missing).</summary>
        protected static GameObject GhostModel => RescueShip.Current != null && RescueShip.Current.ghostModel != null ? RescueShip.Current.ghostModel : null;

        /// <summary>A sailor-ish actor (crew).</summary>
        protected Transform Sailor(string name, Vector3 at, Color cloth) => Villager(name, at, cloth, 1f);

        /// <summary>A small raised arm that waves (the keeper at his window).</summary>
        protected IEnumerator Wave(Transform t, float seconds)
        {
            // a KayKit body waves with its own arms (the Cheer clip, again and again); the old mini-character got a stick arm
            var an = t.GetComponentInChildren<Animator>();
            if (an != null && an.runtimeAnimatorController != null && System.Array.Exists(an.parameters, pr => pr.name == "Cheer"))
            {
                for (float x = 0f; x < seconds; x += 1.6f) { if (t == null) yield break; an.SetTrigger("Cheer"); yield return new WaitForSecondsRealtime(1.6f); }
                yield break;
            }
            var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(arm.GetComponent<Collider>());
            arm.transform.SetParent(t, false);
            arm.transform.localScale = new Vector3(0.14f, 0.7f, 0.14f);
            arm.GetComponent<Renderer>().material.color = KeeperCloth;
            for (float x = 0f; x < seconds; x += Time.deltaTime)
            {
                if (arm == null) yield break;
                float a = Mathf.Sin(x * 7f) * 28f;
                arm.transform.localRotation = Quaternion.Euler(0f, 0f, 155f + a);
                arm.transform.localPosition = new Vector3(0.32f, 1.75f, 0.05f) + arm.transform.localRotation * new Vector3(0f, -0.3f, 0f);
                yield return null;
            }
            if (arm != null) Object.Destroy(arm);
        }
    }

    // =====================================================================================================
    /// <summary>Mending the great lamp: the five parts go in, the clockwork turns. Then: oil.</summary>
    public class LampRepairCutscene : SaltreachScene
    {
        public static void Play() => Launch<LampRepairCutscene>("The Lamp");

        protected override IEnumerator Run()
        {
            yield return null;
            ShowNpcs(false);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.None;
            var keeper = KeeperActor(L(1.6f, 180f, Top));
            var hero = HeroActor(L(2.4f, 120f, Top));
            Vector3 lamp = L(0f, 0f, Top + 1.3f);
            Face(keeper, lamp); Face(hero, lamp);
            StartCoroutine(cs.Fade(Color.black, 0f, 1f));
            yield return cs.Shot(() => L(4.6f, 150f, Top + 2.4f), () => L(4.4f, 165f, Top + 2.1f), () => lamp, () => lamp, 46f, 40f, 3f, 0.005f);
            yield return cs.Say(Keeper, "The prism first. Gently — gently! That glass is older than both of us put together.", KeeperPitch, 1.4f);
            StartCoroutine(Sparks(lamp, 3f));
            yield return cs.Shot(() => L(2.6f, 210f, Top + 1.9f), () => L(2.4f, 230f, Top + 1.8f), () => lamp, () => lamp + Vector3.up * 0.3f, 38f, 34f, 3.6f, 0.004f);
            yield return cs.Say(Keeper, "Burner seated. Chimney glass... the reflector behind it... there. Now the clockwork.", KeeperPitch, 1.4f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
            yield return Cutscene.Wait(0.4f);
            yield return cs.Fade(Color.black, 0f, 0.8f);
            StartCoroutine(Winding(lamp));   // the clockwork wound up, click by click, and the lens turning
            yield return cs.Shot(() => L(5.2f, 100f, Top + 2.8f), () => L(5.0f, 80f, Top + 2.6f), () => lamp, () => lamp, 44f, 40f, 4f, 0.004f);
            yield return cs.Say(Keeper, "Wind it — listen to that. Hear her? She turns! Forty years, and she turns again!", KeeperPitch, 1.4f);
            yield return cs.Say(heroName, "Will it light?", HeroPitch, 1.0f);
            yield return cs.Say(Keeper, "Not on what I've got. She drinks like a sailor. Twenty flasks of oil to fill her reservoir — find me oil, and we'll light her.", KeeperPitch, 1.8f);
            yield return cs.Fade(Color.black, 1f, 1f);
        }

        IEnumerator Sparks(Vector3 at, float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.35f)
            {
                VFX.SpellVfx.Burst(at + Random.insideUnitSphere * 0.4f, 0.25f, new Color(1f, 0.8f, 0.4f));
                AudioDirector.Play(SfxKind.Repair, 0.75f, Random.Range(0.9f, 1.2f), at);   // tools on brass and iron
                yield return Cutscene.Wait(0.35f);
            }
        }

        IEnumerator Winding(Vector3 at)
        {
            for (int i = 0; i < 7; i++) { AudioDirector.Play(SfxKind.Lever, 0.6f, 1.35f + i * 0.03f, at); yield return Cutscene.Wait(0.22f); }
            AudioDirector.Play(SfxKind.Creak, 0.5f, 1.6f, at);   // the heavy lens starting to turn
        }

        protected override void Finish()
        {
            ShowNpcs(true);
            var s = GameSession.Current;
            if (s == null) return;
            s.Flags.Set("ch3_lamp_mended", true);
            if (s.Quests.StateOf(Chapter3Story.OilQuest) == Quests.QuestState.Unavailable) s.StartQuest(Chapter3Story.OilQuest);
        }
    }

    // =====================================================================================================
    /// <summary>Lighting the lamp: oil in, a match, and the beam goes out over the sea — seen from far out on the water.</summary>
    public class LampLitCutscene : SaltreachScene
    {
        public static void Play() => Launch<LampLitCutscene>("The Light");

        protected override IEnumerator Run()
        {
            yield return null;
            ShowNpcs(false);
            cs.Letterbox(true);
            DayNightLighting.OverrideHour = 21.5f;
            AudioDirector.MusicOverride = MusicKind.None;
            AudioDirector.AmbienceOverride = AmbienceKind.SeaNight;
            LighthouseLamp.ForceLit = false;
            var keeper = KeeperActor(L(1.5f, 200f, Top));
            var hero = HeroActor(L(2.3f, 150f, Top));
            Vector3 lamp = L(0f, 0f, Top + 1.3f);
            Face(keeper, lamp); Face(hero, lamp);
            StartCoroutine(cs.Fade(Color.black, 0f, 1f));
            // from round the far side of the lamp (Tobias at 200°, you at 150°): both of them and the lamp, nobody in front of it
            yield return cs.Shot(() => L(3.6f, 285f, Top + 2.1f), () => L(3.4f, 275f, Top + 2.0f), () => lamp, () => lamp, 44f, 40f, 3f, 0.004f);
            yield return cs.Say(Keeper, "Twenty flasks. Every last drop. Now — the match.", KeeperPitch, 1.2f);
            AudioDirector.Play(SfxKind.Swing, 0.5f, 1.8f, lamp);      // the match struck
            AudioDirector.Play(SfxKind.TrapGas, 0.8f, 1.3f, lamp);    // the oil catching: a soft whoomph
            VFX.SpellVfx.Burst(lamp, 0.8f, new Color(1f, 0.85f, 0.5f));
            LighthouseLamp.ForceLit = true;
            yield return Cutscene.Wait(1.2f);
            // out on the water, looking back: the beam sweeps over the sea
            Vector3 sea = SaltreachMap.Lighthouse + new Vector3(-70f, 7f, 120f);
            yield return cs.Shot(() => sea, () => sea + new Vector3(10f, 2f, -10f), () => L(0f, 0f, Top + 1f), () => L(0f, 0f, Top + 1f), 30f, 26f, 7f, 0.002f);
            // back inside: the two of them in the lamp's glare
            Face(keeper, hero.position); Face(hero, keeper.position);
            Vector3 two = (Head(keeper) + Head(hero)) * 0.5f;
            yield return cs.Shot(() => L(4.6f, 172f, Top + 2.1f), () => L(4.4f, 178f, Top + 2.0f), () => two, () => two, 44f, 40f, 0.1f, 0f);
            yield return cs.Say(Keeper, "There. There she is. Forty years I've waited to see her burn like that.", KeeperPitch, 1.4f);
            yield return cs.Say(Keeper, "Any ship within twenty miles will see her now. Let's hope someone's out there to see.", KeeperPitch, 1.6f);
            yield return cs.Fade(Color.black, 1f, 1f);
        }

        protected override void Finish()
        {
            ShowNpcs(true);
            DayNightLighting.OverrideHour = -1f;
            LighthouseLamp.ForceLit = false;
            var s = GameSession.Current;
            if (s != null) s.Flags.Set(LighthouseLamp.LitFlag, true);
        }
    }

    // =====================================================================================================
    /// <summary>The full moon by the tent: fog on the sea, and a great wreck of a ship gliding past far out.</summary>
    public class FullMoonCutscene : SaltreachScene
    {
        public static void Play() => Launch<FullMoonCutscene>("The Full Moon");
        GameObject ghost;

        protected override IEnumerator Run()
        {
            yield return null;
            ShowNpcs(false);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.None;
            AudioDirector.AmbienceOverride = AmbienceKind.SeaNight;
            DayNightLighting.FullMoon = 1f;
            DayNightLighting.OverrideHour = 23.5f;   // night, whenever it's played (the gallery included)
            SeaFog.Forced = 1f;
            // and the moon itself, big and pale above the sea where she passes
            moon = Ghost.MoonDisc.Make(actors);
            StartCoroutine(KeepMoon(moon.transform));
            Vector3 camp = Coast.KeeperEscort.CampSpot();
            var keeper = KeeperActor(camp);
            var hero = HeroActor(camp + new Vector3(-1.6f, 0f, 0.4f));
            Vector3 north = camp + new Vector3(0f, 0f, 30f);
            Face(keeper, north); Face(hero, Head(keeper));
            StartCoroutine(cs.Fade(Color.black, 0f, 1.2f));
            yield return cs.Shot(() => camp + new Vector3(3.4f, 2.4f, 4.6f), () => camp + new Vector3(2.8f, 2.2f, 3.9f), () => Head(keeper), () => Head(keeper), 42f, 38f, 3.5f, 0.004f);
            yield return cs.Say(Keeper, "Look at that moon. ...Full. Of course it is. Come up on the wall with me — look at the sea.", KeeperPitch, 1.6f);
            // the ghost: far out in the fog, gliding west
            var model = GhostModel ?? ShipModel;
            if (model != null)
            {
                var rig = ShipRig.Spawn(model, actors, new Vector3(40f, 0f, 175f), -90f, false, GhostModel == null, "Ghost Ship");
                ghost = rig.gameObject;
                StartCoroutine(Glide(ghost.transform, new Vector3(40f, 0f, 175f), new Vector3(-90f, -0.4f, 175f), 16f));
            }
            Vector3 eye = new Vector3(-4f, 9f, 50f);
            yield return cs.Shot(() => eye, () => eye + new Vector3(-6f, 1f, 2f), () => new Vector3(30f, 8f, 175f), () => new Vector3(-30f, 9f, 175f), 34f, 30f, 7.5f, 0.002f);
            yield return cs.Say(Keeper, "There. You see her? Every full moon the sea goes white with fog, and she comes by. Big as a church. Not a light aboard.", KeeperPitch, 1.8f);
            yield return cs.Say(heroName, "A ship? Out there — like that?", HeroPitch, 1.0f);
            yield return cs.Shot(() => camp + new Vector3(2.2f, 2.0f, 3.4f), () => camp + new Vector3(1.8f, 1.9f, 3.0f), () => Head(keeper), () => Head(keeper), 38f, 34f, 0.1f, 0f);
            yield return cs.Say(Keeper, "I've a feeling it's all one thing — her and the ones that crawl up out of the harbour.", KeeperPitch, 1.6f);
            yield return cs.Say(Keeper, "Every boat that put out from here on a full moon... none of them ever came back. Not one.", KeeperPitch, 1.8f);
            yield return cs.Fade(Color.black, 1f, 1.2f);
        }

        IEnumerator Glide(Transform t, Vector3 from, Vector3 to, float seconds)
        {
            for (float x = 0f; x < 1f && t != null; x += Time.deltaTime / seconds)
            {
                t.position = Vector3.Lerp(from, to, x) + Vector3.up * Mathf.Sin(Time.time * 0.6f) * 0.15f;
                t.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 0.4f) * 1.5f, -90f, Mathf.Sin(Time.time * 0.5f) * 2f);
                yield return null;
            }
        }

        Ghost.MoonDisc moon;

        /// <summary>High over the sea to the north, in the frame of the shot out over the water, always facing the lens.</summary>
        IEnumerator KeepMoon(Transform m)
        {
            while (m != null)
            {
                m.position = new Vector3(-12f, 88f, 450f);
                var cam = Camera.main;
                if (cam != null) m.rotation = Quaternion.LookRotation(m.position - cam.transform.position);
                yield return null;
            }
        }

        protected override void Finish()
        {
            ShowNpcs(true);
            DayNightLighting.FullMoon = 0f;          // (it was left on: every Saltreach night after this one was moonlit)
            DayNightLighting.OverrideHour = -1f;
            if (moon != null) Destroy(moon.gameObject);
            SeaFog.Forced = -1f;
            if (ghost != null) Destroy(ghost);
            Chapter3Story.Mark(Chapter3Story.MoonSeen);
        }
    }

    // =====================================================================================================
    /// <summary>The afternoon after the camp night: Tobias suddenly remembers his lamp and sets off for home, alone.</summary>
    public class KeeperHomewardCutscene : SaltreachScene
    {
        public static void Play() => Launch<KeeperHomewardCutscene>("Homeward");

        protected override IEnumerator Run()
        {
            yield return null;
            ShowNpcs(false);
            cs.Letterbox(true);
            DayNightLighting.OverrideHour = Chapter3Story.HomewardHour;   // the late afternoon (wherever the clock really is)
            Vector3 camp = Coast.KeeperEscort.CampSpot();
            var keeper = KeeperActor(camp);
            var hero = HeroActor(camp + new Vector3(1.4f, 0f, 1.9f));
            Face(hero, Head(keeper));
            Vector3 west = camp + new Vector3(-20f, 6f, -4f);
            Face(keeper, west);
            StartCoroutine(cs.Fade(Color.black, 0f, 1f));
            Vector3 two = (Head(keeper) + Head(hero)) * 0.5f;
            yield return cs.Shot(() => camp + new Vector3(-3.6f, 2.3f, -2.4f), () => camp + new Vector3(-3.1f, 2.1f, -2.0f), () => two, () => two, 42f, 38f, 3f, 0.004f);
            yield return cs.Say(Keeper, "...The sun. Look how low the sun is.", KeeperPitch, 1.2f);
            yield return cs.Say(Keeper, "The lamp! Who's going to light the lamp? Ships out there — and the Teeth — I have to go. Now!", KeeperPitch, 1.4f);
            yield return TurnTo(keeper, SaltreachMap.Lighthouse, 0.6f);
            yield return cs.Say(heroName, "You'll never make it before dark!", HeroPitch, 1.0f);
            yield return cs.Say(Keeper, "Then you'd better walk with me, hadn't you? Keep those things off an old man!", KeeperPitch, 1.4f);
            StartCoroutine(Walk(keeper, camp, camp + (SaltreachMap.Lighthouse - camp).normalized * 4f, 3f));
            yield return cs.Fade(Color.black, 1f, 1.2f);
        }

        protected override void Finish()
        {
            ShowNpcs(true);
            DayNightLighting.OverrideHour = -1f;
            Chapter3Story.BeginHomeward();
            UIMessageEvent.Warn("Tobias is heading home to his lighthouse — get him there alive!");
        }
    }

    // =====================================================================================================
    /// <summary>
    /// Before dawn: the Kittiwake lies off the coast and her crew see the Saltreach light turning — a light that has been
    /// dead a year. They take her in. Then the morning: the hero sees her come round into the bay, and she moors at the
    /// west quay. (The captain's greeting is its own scene, played when you walk up to the gangway.)
    /// </summary>
    public class ShipArrivesCutscene : SaltreachScene
    {
        public static void Play() => Launch<ShipArrivesCutscene>("The Ship");
        GameObject temp;

        protected override IEnumerator Run()
        {
            yield return null;
            cs.Letterbox(true);
            cs.SpeakersKeepFacing = true;   // the crew look at the shore, not at the hero asleep in his tent
            var model = ShipModel;
            var lamp = LighthouseLamp.Current;
            Vector3 light = lamp != null ? lamp.transform.position : L(0f, 0f, Top);
            LighthouseLamp.ForceLit = true;
            DayNightLighting.OverrideHour = 5.2f;   // the last of the night: the beam shows

            // 1 — at anchor out in the bay, the crew at the rail: the light turns over the water
            Vector3 anchor = new Vector3(70f, 0.6f, 190f);
            Transform rigT = null; Transform cap = null, mate = null, hal = null;
            if (model != null)
            {
                var rig = ShipRig.Spawn(model, actors, anchor, -95f, false, false, "Arriving Ship");
                rig.Sails(ShipRig.SailSet.Furled);
                temp = rig.gameObject; rigT = temp.transform;
                cap = Sailor("Captain Maren Holt", rigT.TransformPoint(ShipRig.B(-5.5f, 30f, 3.2f)), Color.white);
                mate = Sailor("Edda Strand", rigT.TransformPoint(ShipRig.B(-5.5f, 33f, 3.2f)), Color.white);
                hal = Sailor("Hal", rigT.TransformPoint(ShipRig.B(-5.5f, 27f, 3.2f)), Color.white);
                foreach (var t in new[] { cap, mate, hal }) { t.SetParent(rigT, true); Face(t, light); }
            }
            StartCoroutine(cs.Fade(Color.black, 0f, 1.4f));
            if (rigT != null)
            {
                StartCoroutine(Ride(rigT, anchor, 0.8f));
                // a deck lantern by the rail so the three of them read in the dark
                var lantern = new GameObject("Deck Lantern"); lantern.transform.SetParent(rigT, false);
                lantern.transform.position = rigT.TransformPoint(ShipRig.B(-4.9f, 31.6f, 5.4f));   // hung above and between them, not in a face
                var ll = lantern.AddComponent<Light>(); ll.type = LightType.Point; ll.color = new Color(1f, 0.78f, 0.5f); ll.intensity = 5.5f; ll.range = 11f;
                // 1a — from out on the water, the light side: the three faces at the rail, lantern-lit, looking past the camera
                Vector3 mid = rigT.TransformPoint(ShipRig.B(-5.5f, 30f, 3.2f));
                Vector3 toLight = (light - mid); toLight.y = 0f; toLight = toLight.normalized;
                Vector3 away = -toLight, side = Vector3.Cross(Vector3.up, toLight);
                // 0 — wide, from the water on the far side of her: the dark ship, the one lantern, and the beam sweeping beyond
                yield return cs.Shot(() => mid + away * 26f + side * 6f + Vector3.up * 7f, () => mid + away * 24f + side * 4f + Vector3.up * 6.5f,
                                     () => Vector3.Lerp(mid + Vector3.up * 4f, light, 0.25f), () => Vector3.Lerp(mid + Vector3.up * 4f, light, 0.3f), 48f, 44f, 4.5f, 0.003f);
                yield return cs.Shot(() => mid + toLight * 7f + side * 2.5f + Vector3.up * 2.4f, () => mid + toLight * 5.5f + side * 1.5f + Vector3.up * 2.1f,
                                     () => mid + Vector3.up * 1.3f, () => mid + Vector3.up * 1.3f, 44f, 38f, 4f, 0.005f);
                // 1b — the talk, from the same side (inboard is the bow chaser and the rigging): three-quarter faces, lantern-lit
                StartCoroutine(cs.Shot(() => mid + toLight * 5f + side * 3f + Vector3.up * 2f, () => mid + toLight * 4.2f + side * 2.2f + Vector3.up * 1.9f,
                                       () => Head(hal), () => Head(cap), 40f, 36f, 14f, 0.01f));
                yield return cs.Say("Hal", "Captain — the Saltreach light. It's turning.", Pitch("npc_crew_hal"), 1.2f);
                yield return cs.Say("Edda Strand", "That light's been dead a year. Every chart says so.", Pitch("npc_crew_mate"), 1.3f);
                yield return cs.Say("Captain Maren Holt", "Dead lights don't turn, Edda. Someone's up there, and they want to be found.", Pitch("npc_crew_captain"), 1.5f);
                yield return cs.Say("Captain Maren Holt", "Weigh anchor. We go in at first light.", Pitch("npc_crew_captain"), 1.1f);
            }
            yield return cs.Fade(Color.black, 1f, 1f);
            LighthouseLamp.ForceLit = false;

            // 2 — morning: from the shore, she comes round into the bay under sail
            DayNightLighting.OverrideHour = 7.2f;
            if (rigT != null)
            {
                foreach (var t in new[] { cap, mate, hal }) if (t != null) Destroy(t.gameObject);
                rigT.GetComponent<ShipRig>()?.Sails(ShipRig.SailSet.Set);
                StartCoroutine(Sail(rigT, new Vector3(40f, 0.6f, 150f), new Vector3(-60f, 0.6f, 128f), 14f));
            }
            StartCoroutine(cs.Fade(Color.black, 0f, 1.2f));
            Vector3 eye = new Vector3(-30f, 6f, 46f);
            yield return cs.Shot(() => eye, () => eye + new Vector3(-8f, 1f, 0f), () => new Vector3(20f, 14f, 146f), () => new Vector3(-30f, 14f, 132f), 36f, 32f, 7f, 0.002f);
            yield return cs.Say(heroName, "A ship... A ship!", HeroPitch, 1.2f);
            yield return cs.Fade(Color.black, 1f, 1f);

            // 3 — later: alongside the west quay, sails coming in, a gangway going down
            if (temp != null) Destroy(temp);
            if (RescueShip.Current != null) RescueShip.Current.Moor(true);
            Vector3 berth = RescueShip.Berth;
            yield return cs.Fade(Color.black, 0f, 1f);
            Vector3 cam = berth + new Vector3(18f, 9f, -26f);
            yield return cs.Shot(() => cam, () => cam + new Vector3(-6f, -1f, 2f), () => berth + Vector3.up * 8f, () => berth + Vector3.up * 5f, 42f, 38f, 4.5f, 0.002f);
            yield return cs.Fade(Color.black, 1f, 1f);
        }

        /// <summary>At anchor: a slow heave and roll.</summary>
        IEnumerator Ride(Transform t, Vector3 at, float amount)
        {
            while (t != null)
            {
                t.position = at + Vector3.up * Mathf.Sin(Time.time * 0.6f) * 0.25f * amount;
                t.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 0.7f) * 1.2f * amount, -95f, Mathf.Sin(Time.time * 0.5f) * 1.8f * amount);
                yield return null;
            }
        }

        IEnumerator Sail(Transform t, Vector3 from, Vector3 to, float seconds)
        {
            for (float x = 0f; x < 1f && t != null; x += Time.deltaTime / seconds)
            {
                t.position = Vector3.Lerp(from, to, x);
                t.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 0.7f) * 1.2f, -95f, Mathf.Sin(Time.time * 0.5f) * 1.6f);
                yield return null;
            }
        }

        protected override void Finish()
        {
            DayNightLighting.OverrideHour = -1f;
            LighthouseLamp.ForceLit = false;
            if (temp != null) Destroy(temp);
            if (RescueShip.Current != null && RescueShip.Current.Ship == null) RescueShip.Current.Moor(true);
            Chapter3Story.ShipArrived();
        }
    }

    // =====================================================================================================
    /// <summary>You walk up to the gangway: the captain comes down to meet you. (Played once, by <see cref="RescueShip"/>.)</summary>
    public class ShipGreetingCutscene : SaltreachScene
    {
        public static void Play() => Launch<ShipGreetingCutscene>("The Captain");
        public const string Flag = "ch3_ship_greeted";

        protected override IEnumerator Run()
        {
            yield return null;
            cs.Letterbox(true);
            var rs = RescueShip.Current;
            Vector3 foot = rs != null && rs.Ship != null ? rs.GangwayFoot : RescueShip.Berth + new Vector3(0f, -1f, -14f);
            Vector3 heroAt = Player.Hero.Current != null ? Player.Hero.Current.transform.position : foot + new Vector3(-1.5f, 0f, -3f);
            if (Vector3.Distance(heroAt, foot) > 5f) heroAt = foot + (heroAt - foot).normalized * 4f;
            var hero = HeroActor(heroAt);
            // the real captain stands aside for her actor, and the crew about the quay keep out of the shot
            foreach (var n in Npc.NpcBrain.All.ToArray())
                if (n != null && n.gameObject.activeSelf && (n.name == "Captain Maren Holt" || Vector3.Distance(n.transform.position, foot) < 14f)) { n.gameObject.SetActive(false); hiddenCrew.Add(n.gameObject); }
            var captain = Sailor("Captain Maren Holt", foot + new Vector3(0.5f, 0f, -1.2f), Color.white);
            Face(captain, hero.position); Face(hero, captain.position);
            Vector3 two = (captain.position + hero.position) * 0.5f + Vector3.up * 1.4f;
            StartCoroutine(cs.Shot(() => two + new Vector3(3.5f, 1f, -3f), () => two + new Vector3(3f, 0.8f, -2.6f), () => two, () => two, 40f, 36f, 12f, 0.01f));
            StartCoroutine(cs.Fade(Color.black, 0f, 0.7f));   // the veil starts black: lift it, this plays straight out of gameplay
            yield return cs.Say("Captain Maren Holt", "We saw your light last night — the first light on this coast in a year. Is anyone alive here?", Pitch("npc_crew_captain"), 1.6f);
            yield return cs.Say(heroName, "Two of us. The keeper and me. The rest... the rest of them come up out of the water at night.", HeroPitch, 1.4f);
            yield return cs.Say("Captain Maren Holt", "Then the stories are true. We'll have a look about the town today — and we sail before dark. Five days across to Port Vell. Be aboard by then, if you're coming.", Pitch("npc_crew_captain"), 1.8f);
        }

        readonly System.Collections.Generic.List<GameObject> hiddenCrew = new System.Collections.Generic.List<GameObject>();

        protected override void Finish()
        {
            foreach (var n in hiddenCrew) if (n != null) n.SetActive(true);
            hiddenCrew.Clear();
            Chapter3Story.Mark(Flag);
        }
    }

    // =====================================================================================================
    /// <summary>Aboard at last: she casts off and stands out to sea; Tobias waves from his lamp room.</summary>
    public class SailAwayCutscene : SaltreachScene
    {
        public static void Play() => Launch<SailAwayCutscene>("Farewell");
        Player.Hero hiddenHero;

        protected override IEnumerator Run()
        {
            yield return null;
            ShowNpcs(false);
            cs.Letterbox(true);
            DayNightLighting.OverrideHour = 17.6f;
            AudioDirector.MusicOverride = MusicKind.None;
            var rs = RescueShip.Current;
            var ship = rs != null ? rs.Ship : null;
            if (ship == null) yield break;
            hiddenHero = Player.Hero.Current;
            if (hiddenHero != null) hiddenHero.gameObject.SetActive(false);
            ship.Gangway(false);
            ship.Sails(ShipRig.SailSet.Furled);
            // the hero and the captain at the rail on the quarterdeck
            var hero = HeroActor(ship.transform.TransformPoint(ShipRig.B(-6.4f, 30f, 3.2f)));
            hero.SetParent(ship.transform, true);
            var captain = Sailor("Captain Maren Holt", ship.transform.TransformPoint(ShipRig.B(1.2f, 34f, 3.2f)), new Color(0.15f, 0.2f, 0.42f));
            captain.SetParent(ship.transform, true);
            Face(hero, SaltreachMap.Lighthouse); Face(captain, hero.position);
            StartCoroutine(cs.Fade(Color.black, 0f, 1f));
            Vector3 deck = hero.position + Vector3.up * 1.4f;
            yield return cs.Shot(() => deck + new Vector3(4f, 2f, -5f), () => deck + new Vector3(3.5f, 1.8f, -4.4f), () => deck, () => deck, 42f, 38f, 3f, 0.003f);
            yield return cs.Say("Captain Maren Holt", "All hands! Let fall — sheet home — cast off forward!", Pitch("npc_crew_captain"), 1.2f);
            yield return cs.Say("Captain Maren Holt", "Five days to Port Vell. Get your sea legs — it's a long way across.", Pitch("npc_crew_captain"), 1.2f);
            ship.Sails(ShipRig.SailSet.Set);
            Vector3 start = ship.transform.position;
            StartCoroutine(Away(ship.transform, start, 26f));
            // Tobias at his window in the lamp room, waving through the glass (the camera outside, looking in; he faces the
            // ship, which is the window — not the camera)
            // (the west pane centred on 277.5° — iron posts stand at every 15°, bookcases at 240°–256°, the rocking chair at 286°)
            var keeper = KeeperActor(L(3.4f, 277.5f, Top));
            Face(keeper, L(30f, 278f, Top));
            cs.SpeakersKeepFacing = true;
            var fill = new GameObject("Keeper Fill").AddComponent<Light>();
            fill.transform.SetParent(actors, false);
            fill.type = LightType.Point; fill.range = 6f; fill.intensity = 2.5f; fill.color = new Color(1f, 0.85f, 0.65f); fill.shadows = LightShadows.None;
            fill.transform.position = L(1.8f, 282f, Top + 2.4f);
            StartCoroutine(Wave(keeper, 9f));
            // (square on through the pane: the posts at 270° and 285° fall either side of him)
            yield return cs.Shot(() => L(10f, 277.5f, Top + 2.0f), () => L(9.2f, 277.8f, Top + 1.9f), () => Head(keeper), () => Head(keeper), 32f, 29f, 0.1f, 0f);
            yield return cs.Say(Keeper, "Go on! Go — and don't look back! Someone has to keep the light!", KeeperPitch, 1.6f);
            // on deck, looking back at the tower
            yield return cs.Shot(() => hero.position + hero.rotation * new Vector3(-1.4f, 1.9f, -2.6f), () => hero.position + hero.rotation * new Vector3(-1.2f, 1.8f, -2.2f),
                () => Head(hero) + hero.forward * 4f, () => Head(hero) + hero.forward * 4f, 46f, 42f, 0.1f, 0f);
            yield return cs.Say(heroName, "Goodbye, Tobias!", HeroPitch, 1.0f);
            // alongside her as she stands out to sea, sails full
            var T = ship.transform;
            yield return cs.Shot(() => T.TransformPoint(ShipRig.B(-34f, 22f, 16f)), () => T.TransformPoint(ShipRig.B(-38f, 8f, 20f)),
                () => T.position + Vector3.up * 14f, () => T.position + Vector3.up * 16f, 46f, 42f, 7f, 0.002f);
            yield return cs.Fade(Color.black, 1f, 2f);
        }

        IEnumerator Away(Transform t, Vector3 from, float seconds)
        {
            Vector3 a = from, b = from + new Vector3(-60f, -0.4f, 30f), c = from + new Vector3(-90f, -0.6f, 140f);
            for (float x = 0f; x < 1f && t != null; x += Time.deltaTime / seconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, x);
                Vector3 p = Vector3.Lerp(Vector3.Lerp(a, b, k), Vector3.Lerp(b, c, k), k);
                Vector3 nxt = Vector3.Lerp(Vector3.Lerp(a, b, k + 0.01f), Vector3.Lerp(b, c, k + 0.01f), k + 0.01f);
                Vector3 d = nxt - p; d.y = 0f;
                t.position = p;
                if (d.sqrMagnitude > 0.0001f) t.rotation = Quaternion.LookRotation(d) * Quaternion.Euler(Mathf.Sin(Time.time * 0.7f) * 1.5f, 0f, Mathf.Sin(Time.time * 0.5f) * 2f);
                yield return null;
            }
        }

        protected override void Finish()
        {
            DayNightLighting.OverrideHour = -1f;
            ShowNpcs(true, RescueShip.Current != null ? RescueShip.Current.transform : null);   // her crew left with her
            var s = GameSession.Current;
            // out to sea: the crossing (the Voyage scene), or — in builds without it — the old "to be continued" card
            if (s != null && !CutsceneGallery.Active && Application.CanStreamedLevelBeLoaded(GameSession.VoyageScene))
            {
                foreach (var h in Object.FindObjectsByType<Player.Hero>(FindObjectsInactive.Include, FindObjectsSortMode.None)) h.gameObject.SetActive(true);
                s.Travel(GameSession.VoyageScene, GameSession.ArriveVoyage);
            }
            else UI.StoryScreen.ShowChapterThreeSoFar();
        }
    }
}
