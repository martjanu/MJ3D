using System.Collections;
using Ashvale.Audio;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Ghost;
using Ashvale.Npc;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>Helpers shared by the scenes that end Chapter IV.</summary>
    static class Ch4End
    {
        public const string Ezra = "Ezra Holloway", EzraId = "npc_c4_ezra";
        /// <summary>The boat in the scenes: wide and deep enough for three sitting.</summary>
        public static readonly Vector3 BoatScale = new Vector3(1.7f, 1.35f, 1.35f);
        /// <summary>How far a sitting actor sinks below the boat's floor line (legs inside the hull).</summary>
        public const float SitDepth = -0.5f;

        /// <summary>A stand-in for an NPC (his own look) under the scene's actors: no brain, no walking.</summary>
        public static Transform Stand(NpcDefinition def, Transform actors, Vector3 pos, Vector3 face)
        {
            if (def == null) return null;
            var root = new GameObject(def.displayName + " (actor)").transform; root.SetParent(actors, false);
            var npc = NpcSpawner.Spawn(def, root, pos, walks: false);   // an actor: never walks, no agent to place
            if (npc == null) return null;
            npc.Direct(true, walk: false);   // (Direct used to switch the agent on wherever he stood — in the boat, at sea)
            if (npc.Agent != null) npc.Agent.enabled = false;
            var t = npc.transform;
            t.position = pos;
            Vector3 d = face - pos; d.y = 0f;
            if (d.sqrMagnitude > 0.001f) t.rotation = Quaternion.LookRotation(d);
            return t;
        }

        public static NpcDefinition EzraDef { get { var c = AI.Chapter4Content.Get(); return c != null ? c.ezra : null; } }
    }

    // ---------------------------------------------------------------- 1. the last chain falls

    /// <summary>
    /// The fourth seal broken: the frost runs off Ezra, he drops to his knees out of the slack chains and gets up. He
    /// thanks you — and he doesn't know the way up any more; the ship changed around him. He can't fight yet. Keep them
    /// off him. (Quest: bring him up to the deck; he walks with you from here.)
    /// </summary>
    public class EzraFreedCutscene : StoryScene
    {
        static bool record;
        public static void Play(bool keep) { record = keep; Launch<EzraFreedCutscene>("Free"); }

        protected override IEnumerator Run()
        {
            yield return null;
            var st = ChainedHallStage.Current;
            if (st == null || st.Ezra == null) yield break;
            cs.Letterbox(true);
            StartCoroutine(cs.Fade(Color.black, 0f, 0.8f));
            var ez = st.Ezra.transform;
            Vector3 e = st.EzraPos;
            var hero = Player.Hero.Current;
            Vector3 hp = hero != null ? hero.transform.position : e + Vector3.left * 4f;
            Vector3 toHero = hp - e; toHero.y = 0f; if (toHero.sqrMagnitude < 0.01f) toHero = Vector3.left; toHero.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toHero);
            float pitch = Pitch(Ch4End.EzraId);
            var vis = ez.Find("Visual");
            // one chain still holds him: in the game the seal just broken, in the gallery any one
            int last = st.LastBroken >= 0 ? st.LastBroken : Random.Range(0, Seals.All.Length);
            st.OnlyChainLeft(last);
            // a cold light on him so the hall's gloom doesn't swallow the scene
            var key = new GameObject("Key Light").AddComponent<Light>(); key.transform.SetParent(actors, false);
            key.transform.position = e + toHero * 2.5f + Vector3.up * 3f; key.type = LightType.Point; key.range = 10f; key.intensity = 2.2f;
            key.color = new Color(0.75f, 0.85f, 1f); key.shadows = LightShadows.None;
            var fill = new GameObject("Fill Light").AddComponent<Light>(); fill.transform.SetParent(actors, false);
            fill.transform.position = hp + Vector3.up * 2.5f; fill.type = LightType.Point; fill.range = 7f; fill.intensity = 1.4f;
            fill.color = new Color(1f, 0.8f, 0.6f); fill.shadows = LightShadows.None;

            // he hangs there, head down; the frost is going
            Vector3 c1 = e + toHero * 4.6f + side * 1.8f + Vector3.up * 1.9f;
            yield return cs.Shot(() => c1, () => c1 - toHero * 1.2f, () => e + Vector3.up * 1.4f, () => e + Vector3.up * 1.4f, 38f, 32f, 1.8f, 0.002f);
            // the last chain snaps and falls: he drops to his knees...
            st.SnapChain(last);
            yield return Cutscene.Wait(0.35f);
            AudioDirector.Play(SfxKind.Thud, 0.8f, 0.7f, e);
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime) { ez.position = e + Vector3.down * Mathf.Lerp(0f, 0.55f, t / 0.5f); yield return null; }
            yield return Cutscene.Wait(0.6f);
            // ...and stands, slowly, head up
            Vector3 c2 = e + toHero * 4.6f - side * 1.8f + Vector3.up * 1.3f;
            StartCoroutine(cs.Shot(() => c2, () => c2 + Vector3.up * 0.6f, () => e + Vector3.up * 1.0f, () => e + Vector3.up * 1.55f, 36f, 32f, 2.2f, 0.002f));
            for (float t = 0f; t < 1.8f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 1.8f);
                ez.position = e + Vector3.down * Mathf.Lerp(0.55f, 0f, k);
                if (vis != null) vis.localRotation = Quaternion.Euler(Mathf.Lerp(12f, 0f, k), 0f, 0f);
                yield return null;
            }
            Face(ez, hp);
            yield return cs.Say(Ch4End.Ezra, "...I can move. I can move my hands.", pitch, 1.0f);
            Vector3 two = e + toHero * 1.5f + side * 6.5f + Vector3.up * 2.2f;
            StartCoroutine(cs.Shot(() => two, () => two - side * 1.0f + toHero * 0.6f, () => e + toHero * 1.5f + Vector3.up * 1.3f, () => e + toHero * 2f + Vector3.up * 1.3f, 46f, 42f, 8f, 0.001f));
            yield return cs.Say(Ch4End.Ezra, "A hundred years in those chains. Thank you. I mean it — I'll not forget what you did here.", pitch, 1.2f);
            yield return cs.Say(Ch4End.Ezra, "But I don't know the way up any more. She's grown round me down here — new walls, new stairs. I'd be lost in an hour.", pitch, 1.3f);
            yield return cs.Say(heroName, "Stay close. I'll get you up to the deck.", HeroPitch, 0.8f);
            Vector3 c3 = e + toHero * 4.2f + side * 1.4f + Vector3.up * 1.9f;
            StartCoroutine(cs.Shot(() => c3, () => c3 + toHero * 0.5f, () => e + Vector3.up * 1.5f, () => e + Vector3.up * 1.5f, 34f, 30f, 6f, 0.001f));
            yield return cs.Say(Ch4End.Ezra, "I can't fight — not yet. There's nothing left in these arms. Keep them off me, and I'll keep up with you.", pitch, 1.3f);
            yield return cs.Fade(Color.black, 1f, 0.6f);
        }

        protected override void Finish()
        {
            var st = ChainedHallStage.Current;
            if (st != null && st.Ezra != null)
            {
                st.Ezra.transform.position = st.EzraPos;
                var vis = st.Ezra.transform.Find("Visual");
                if (vis != null) vis.localRotation = Quaternion.identity;
                var a = st.Ezra.Agent;
                // onto the floor first, then the agent: switched on where he hung in the chains (off the NavMesh) Unity
                // logged "Failed to create agent because it is not close enough to the NavMesh"
                if (a != null && UnityEngine.AI.NavMesh.SamplePosition(st.EzraPos, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas))
                {
                    st.Ezra.transform.position = hit.position;
                    a.enabled = true;
                    a.Warp(hit.position);
                }
            }
            var s = GameSession.Current;
            if (record && s != null)
            {
                s.Flags.Set(Escape.FreeFlag, true);
                s.Flags.Set(Escape.EscortFlag, true);
                if (s.Quests.StateOf(Escape.EscortQuest) == Quests.QuestState.Unavailable) s.StartQuest(Escape.EscortQuest);
            }
            if (st != null && st.Ezra != null) EzraEscort.Take(st.Ezra);
            if (record) UIMessageEvent.Show("New quest: Up Into the Air — bring Ezra up to the galleon's deck. He can't fight; if he falls, you'll both wake in the hall.", new Color(1f, 0.85f, 0.55f));
        }
    }

    // ---------------------------------------------------------------- 2. no fog

    /// <summary>
    /// Up on deck with Ezra: the fog is gone, the sea runs clear to the horizon. Your crewmate can't make it out; Ezra
    /// says the seals were drawing him to make the fog, and with them broken there's nothing left to make it with. She's
    /// just an old dead ship now — but she won't sail. A boat: planks off her deck, sailcloth, pitch. And only under a full
    /// moon: that's how she took you aboard, and that's the only way she'll let you go.
    /// </summary>
    public class DeckClearCutscene : StoryScene
    {
        public static void Play() => Launch<DeckClearCutscene>("Clear Water");

        Player.Hero hidden;

        protected override IEnumerator Run()
        {
            yield return null;
            var m = GhostShipManager.Current;
            if (m == null || m.Ship == null) yield break;
            hidden = Player.Hero.Current;
            if (hidden != null) hidden.gameObject.SetActive(false);
            cs.Letterbox(true);
            DayNightLighting.OverrideHour = 10.5f;   // the fog gone in broad daylight: the clear sea must be seen (the black hours showed nothing)
            StartCoroutine(cs.Fade(Color.black, 0f, 1.2f));
            var ship = m.Ship.transform;
            Vector3 mid = m.OnDeck(new Vector2(0.5f, 4.5f));
            Vector3 fwd = ship.forward, right = ship.right;
            var hero = HeroActor(mid - right * 1.4f);
            var ezra = Ch4End.Stand(Ch4End.EzraDef, actors, mid + fwd * 1.6f + right * 0.4f, mid);
            var jory = m.BuddyDef != null ? Ch4End.Stand(m.BuddyDef, actors, mid - fwd * 1.4f + right * 0.8f, mid) : null;
            Face(hero, mid + right);
            string jn = m.BuddyName; float jp = Pitch(m.BuddyDef != null ? m.BuddyDef.id : "npc_voy_jory"), ep = Pitch(Ch4End.EzraId);
            if (m.Buddy != null) m.Buddy.gameObject.SetActive(false);
            if (m.Ezra != null) m.Ezra.gameObject.SetActive(false);

            // the sea, clear to the edge of the world
            Vector3 far = mid + right * 160f + Vector3.up * 2f;
            Vector3 c0 = mid - right * 3f + Vector3.up * 3.2f;
            yield return cs.Shot(() => c0, () => c0 + Vector3.up * 1.5f, () => mid + right * 30f + Vector3.up * 1f, () => far, 46f, 52f, 3.2f, 0.002f);
            if (jory != null) { Face(jory, far); yield return cs.Say(jn, "...Where's the fog? Where's the fog gone? I can see the edge of the sea!", jp, 1.1f); }
            var jh = jory != null ? jory : hero;
            Vector3 c1 = Head(jh) + right * 2.6f - fwd * 1.2f;
            StartCoroutine(cs.Shot(() => c1, () => c1 + fwd * 0.6f, () => Head(jh), () => Head(jh), 34f, 30f, 6f, 0.001f));
            if (jory != null) { Face(jory, ezra != null ? ezra.position : mid); yield return cs.Say(jn, "A hundred days of it and it's just — gone. And who's this?", jp, 1.0f); }
            if (ezra != null)
            {
                Vector3 c2 = Head(ezra) - fwd * 2.4f + right * 1.6f;
                StartCoroutine(cs.Shot(() => c2, () => c2 + right * 0.7f, () => Head(ezra), () => Head(ezra), 34f, 30f, 12f, 0.001f));
            }
            yield return cs.Say(Ch4End.Ezra, "Ezra Holloway. I was in her hold. The seals your friend broke drank from me — every day, a hundred years — and what they drank they made into fog.", ep, 1.4f);
            yield return cs.Say(Ch4End.Ezra, "No seals, nothing to make it with. She's no ghost any more. Just an old dead ship.", ep, 1.2f);
            Vector3 c3 = (mid) + right * 6f + fwd * 4f + Vector3.up * 3f;
            StartCoroutine(cs.Shot(() => c3, () => c3 - fwd * 2f, () => mid + Vector3.up * 1.2f, () => mid + Vector3.up * 1.2f, 42f, 40f, 16f, 0.001f));
            yield return cs.Say(heroName, "Then we can leave her.", HeroPitch, 0.7f);
            yield return cs.Say(Ch4End.Ezra, "Not in her. She'd go down under us in the first swell. A boat — something three of us can row.", ep, 1.2f);
            if (jory != null) yield return cs.Say(jn, "Planks. Her deck's half rotten, but some of it's sound — pry me up ten good ones. Sailcloth for the seams, pitch to caulk her. I'll build you a boat, oars and all.", jp, 1.4f);
            yield return cs.Say(Ch4End.Ezra, "And we go at night. Under a full moon.", ep, 1.0f);
            if (jory != null) yield return cs.Say(jn, "...The moon was full the night she came for the Kittiwake.", jp, 1.0f);
            yield return cs.Say(Ch4End.Ezra, "She takes you aboard by a full moon, and only a full moon lets you go. It'll be full every night now — she's got nothing left to hide it with.", ep, 1.6f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }

        protected override void Finish()
        {
            DayNightLighting.OverrideHour = -1f;
            if (hidden != null) hidden.gameObject.SetActive(true);
            var m = GhostShipManager.Current;
            if (m != null) { if (m.Buddy != null) m.Buddy.gameObject.SetActive(!(m.BuddyAsleep)); if (m.Ezra != null) m.Ezra.gameObject.SetActive(true); }
            var s = GameSession.Current;
            if (s != null && !CutsceneGallery.Testing)
            {
                s.Flags.Set(Escape.FogSceneFlag, true);
                if (s.Quests.StateOf(Escape.BoatQuest) == Quests.QuestState.Unavailable) s.StartQuest(Escape.BoatQuest);
                UIMessageEvent.Show("New quest: A Boat by Moonlight — pry ten planks off the deck, bring your crewmate sailcloth and pitch, and leave on a moonlit night.", new Color(1f, 0.85f, 0.55f));
            }
            if (m != null && !CutsceneGallery.Testing) m.BuildEndgameProps();
        }
    }

    // ---------------------------------------------------------------- 3. away

    /// <summary>
    /// Night, the moon full: the boat goes down on its ropes, the three of you climb in, push off from her black side and
    /// row. The galleon falls away behind you — an old dead ship in the moonlight, nothing more. Then the harbour.
    /// </summary>
    public class LowerBoatCutscene : StoryScene
    {
        public static void Play() => Launch<LowerBoatCutscene>("By Moonlight");

        Player.Hero hidden;

        protected override IEnumerator Run()
        {
            yield return null;
            var m = GhostShipManager.Current;
            if (m == null || m.Ship == null) yield break;
            hidden = Player.Hero.Current;   // kept: a disabled hero clears Hero.Current
            if (hidden != null) hidden.gameObject.SetActive(false);
            if (m.Buddy != null) m.Buddy.gameObject.SetActive(false);
            if (m.Ezra != null) m.Ezra.gameObject.SetActive(false);
            foreach (var b in Object.FindObjectsByType<ShipsBoat>(FindObjectsSortMode.None)) b.gameObject.SetActive(false);
            cs.Letterbox(true);
            StartCoroutine(cs.Fade(Color.black, 0f, 1.4f));
            AudioDirector.MusicOverride = MusicKind.GhostShip;
            GhostShipManager.FogCleared = true;   // every seal is broken by now: not a wisp of fog left, the moon on open water
            DayNightLighting.FullMoon = 1f;
            DayNightLighting.MoonBright = 1.9f;   // a bright moonlit night: the boat, the faces and the black hull all read
            var ship = m.Ship.transform;
            Vector3 rail = m.OnDeck(GhostShipManager.BoatSpot);
            Vector3 outb = m.Outboard(GhostShipManager.BoatSpot);
            float sea = Coast.SaltreachMap.SeaLevel;
            Vector3 hang = rail + outb * 1.7f + Vector3.up * 0.6f;
            Vector3 water = new Vector3(hang.x, sea - 0.05f, hang.z) + outb * 0.6f;

            var boatRoot = new GameObject("Boat (scene)").transform; boatRoot.SetParent(actors, false);
            boatRoot.position = hang; boatRoot.rotation = Quaternion.LookRotation(ship.forward);
            ShipsBoat.MakeBoat(boatRoot, new Color(0.45f, 0.34f, 0.22f)).localScale = Ch4End.BoatScale;   // roomy enough that nobody's legs hang over the side
            // a lantern in the bow: from high above, the boat is the one warm light on the black water
            var bl = new GameObject("Boat Lantern").AddComponent<Light>(); bl.transform.SetParent(boatRoot, false);
            bl.transform.localPosition = new Vector3(0f, 0.9f, 1.3f); bl.type = LightType.Point; bl.range = 7f; bl.intensity = 2.4f;
            bl.color = new Color(1f, 0.75f, 0.4f); bl.shadows = LightShadows.None;
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.Destroy(glow.GetComponent<Collider>());
            glow.transform.SetParent(boatRoot, false); glow.transform.localPosition = new Vector3(0f, 0.75f, 1.3f); glow.transform.localScale = Vector3.one * 0.22f;
            var gm = new Material(Core.ShaderLibrary.Unlit); gm.SetColor("_BaseColor", new Color(1f, 0.85f, 0.55f)); glow.GetComponent<Renderer>().sharedMaterial = gm;
            // the three on deck by the rail
            var hero = HeroActor(rail - outb * 1.2f);
            var ezra = Ch4End.Stand(Ch4End.EzraDef, actors, rail - outb * 1.0f + ship.forward * 1.3f, hang);
            var jory = m.BuddyDef != null ? Ch4End.Stand(m.BuddyDef, actors, rail - outb * 1.0f - ship.forward * 1.3f, hang) : null;
            Face(hero, hang);
            string jn = m.BuddyName; float jp = Pitch(m.BuddyDef != null ? m.BuddyDef.id : "npc_voy_jory"), ep = Pitch(Ch4End.EzraId);

            // the moon over her
            Vector3 c0 = rail + outb * 9f + ship.forward * 7f + Vector3.up * 2.5f;
            yield return cs.Shot(() => c0, () => c0 + Vector3.up * 1f, () => rail + Vector3.up * 2f, () => rail + Vector3.up * 1.2f, 50f, 46f, 3f, 0.002f);
            if (jory != null) yield return cs.Say(jn, "Full moon. Clear sky. Never thought I'd be glad to see either.", jp, 0.9f);
            // down she goes on her ropes
            Vector3 c1 = (hang + water) * 0.5f + outb * 6f - ship.forward * 3f + Vector3.up * 1.5f;
            StartCoroutine(cs.Shot(() => c1, () => c1 + Vector3.down * 1f, () => boatRoot.position, () => boatRoot.position, 44f, 42f, 3f, 0.002f));
            AudioDirector.Play(SfxKind.Creak, 0.9f, 0.8f, hang);
            for (float t = 0f; t < 2.6f; t += Time.unscaledDeltaTime) { boatRoot.position = Vector3.Lerp(hang, water, Mathf.SmoothStep(0f, 1f, t / 2.6f)); yield return null; }
            AudioDirector.Play(SfxKind.Splash, 0.9f, 0.9f, water);
            yield return Cutscene.Wait(0.3f);
            // all three climb down into her
            yield return cs.Fade(Color.black, 1f, 0.5f);
            Sit(hero, boatRoot, new Vector3(0f, 0f, -1.15f), true);
            if (ezra != null) Sit(ezra, boatRoot, new Vector3(0f, 0f, 1.15f), false);
            if (jory != null) Sit(jory, boatRoot, new Vector3(0f, 0f, 0f), true);
            RowingPose.Attach(boatRoot);   // and they row — arms, backs and oars on one stroke
            StartCoroutine(cs.Fade(Color.black, 0f, 0.8f));
            // push off and row: away from her black side
            Vector3 c2 = water + outb * 4f + ship.forward * 5f + Vector3.up * 2.2f;
            Vector3 away = (outb * 0.9f - ship.forward * 0.45f).normalized;
            var rowing = StartCoroutine(Row(boatRoot, away, 16f, 1.6f));
            StartCoroutine(cs.Shot(() => c2, () => c2 + away * 6f, () => boatRoot.position + Vector3.up * 0.6f, () => boatRoot.position + Vector3.up * 0.6f, 40f, 44f, 6f, 0.002f));
            yield return cs.Say(Ch4End.Ezra, "Pull. Don't look back at her — pull.", ep, 0.9f);
            if (jory != null) yield return cs.Say(jn, "Goodbye, you old cow. I'll not miss your fish.", jp, 1.0f);
            // a bird's-eye view: high over the water, the little boat pulling away from her long black hull
            if (rowing != null) StopCoroutine(rowing);
            StartCoroutine(Row(boatRoot, away, 22f, 1.6f, true));
            StartCoroutine(cs.Shot(() => Vector3.Lerp(boatRoot.position, ship.position, 0.35f) + Vector3.up * 22f - away * 2f,
                                   () => Vector3.Lerp(boatRoot.position, ship.position, 0.5f) + Vector3.up * 70f - away * 4f,
                                   () => boatRoot.position, () => Vector3.Lerp(boatRoot.position, ship.position, 0.45f), 50f, 55f, 11f, 0.0005f));
            yield return Cutscene.Wait(2.5f);
            yield return cs.Say(heroName, "...She's just a ship. A dead ship in the moonlight.", HeroPitch, 1.6f);
            yield return Cutscene.Wait(4f);
            yield return cs.Fade(Color.black, 1f, 1.4f);
        }

        /// <summary>Put an actor in the boat, sitting (sunk to the thwarts), facing aft (rowing) or forward.</summary>
        static void Sit(Transform a, Transform boat, Vector3 local, bool facingAft)
        {
            if (a == null) return;
            a.SetParent(boat, false);
            a.localPosition = local + Vector3.up * Ch4End.SitDepth;
            a.localRotation = Quaternion.Euler(0f, facingAft ? 180f : 0f, 0f);
        }

        /// <summary>The boat moving off, rocking a little, oars sweeping.</summary>
        static IEnumerator Row(Transform boat, Vector3 dir, float seconds, float speed, bool keepGoing = false)
        {
            if (keepGoing) yield return null;   // (carries on from wherever the first stretch left her)
            Vector3 start = boat.position;
            Quaternion face = Quaternion.LookRotation(dir);
            Quaternion from = boat.rotation;
            for (float t = 0f; t < seconds && boat != null; t += Time.unscaledDeltaTime)
            {
                float stroke = Mathf.Sin(t * 2.4f);
                boat.position = start + dir * speed * t * (0.75f + 0.25f * Mathf.Max(0f, stroke)) + Vector3.up * Mathf.Sin(t * 1.3f) * 0.05f;
                boat.rotation = Quaternion.Slerp(from, face, Mathf.Clamp01(t / 2.5f)) * Quaternion.Euler(Mathf.Sin(t * 1.1f) * 2f, 0f, Mathf.Sin(t * 1.7f) * 2.5f);
                yield return null;
            }
        }

        protected override void Finish()
        {
            // straight on to the harbour (the chapter's last scene): the real Vellmark, so the city you row into is the
            // city you'll walk. The buddy's identity rides along; VellmarkManager starts the scene on arrival.
            DayNightLighting.MoonBright = 1f;
            var m = GhostShipManager.Current;
            HarbourCutscene.BuddyId = m != null && m.BuddyDef != null ? m.BuddyDef.id : "npc_c4_jory";
            if (CutsceneGallery.Testing)   // in the gallery 4-8 ends here; 4-9 is its own entry
            {
                GhostShipManager.FogCleared = false;
                if (hidden != null) hidden.gameObject.SetActive(true);
                return;
            }
            var s = GameSession.Current;
            if (s != null && Application.CanStreamedLevelBeLoaded(GameSession.VellmarkScene)) s.Travel(GameSession.VellmarkScene, HarbourCutscene.Arrival);
            else if (m != null) m.StartCoroutine(Next());
        }

        static IEnumerator Next()
        {
            yield return null; yield return null;
            HarbourCutscene.Play();
        }
    }

    // ---------------------------------------------------------------- 4. the City of Adventurers

    /// <summary>
    /// Days of rowing later, in the morning: a harbour opens ahead — the City of Adventurers on its hills, walls and towers
    /// and a great hall with spires, ships at anchor, a lighthouse. You row in past the mole and tie up at the quay. End of
    /// Chapter IV.
    /// </summary>
    public class HarbourCutscene : StoryScene
    {
        public static void Play() => Launch<HarbourCutscene>("The City of Adventurers");
        /// <summary>The arrival id the galleon's last scene travels to Vellmark with; the city's manager starts this scene for it.</summary>
        public const string Arrival = "harbour_arrival";
        public static string BuddyId = "npc_c4_jory";

        GameObject city;   // the old stand-in, only when Vellmark isn't the scene we're in
        Player.Hero hidden;   // may arrive already hidden by "By Moonlight", so found inactive too
        Vector3 berth; bool hasBerth;   // where the boat ties up: the hero steps out onto the pier there
        readonly System.Collections.Generic.List<GameObject> hiddenNpcs = new System.Collections.Generic.List<GameObject>();   // (a disabled NpcBrain leaves All)

        protected override IEnumerator Run()
        {
            yield return null;
            hidden = Player.Hero.Current != null ? Player.Hero.Current : Object.FindFirstObjectByType<Player.Hero>(FindObjectsInactive.Include);
            if (hidden != null) hidden.gameObject.SetActive(false);
            cs.Letterbox(true);
            cs.SetVeil(Color.black, 1f);
            // a few days later, a bright morning: no fog, no ghost ship in sight
            var s = GameSession.Current;
            if (s != null && s.Clock != null && !CutsceneGallery.Testing) s.Clock.SetTotalMinutes((System.Math.Floor(s.Clock.TotalMinutes / Survival.GameClock.MinutesPerDay) + 3) * Survival.GameClock.MinutesPerDay + 8.5 * 60.0);
            DayNightLighting.OverrideHour = 8.5f;
            AudioDirector.MusicOverride = MusicKind.TitleVellmark;
            DayNightLighting.StormFog = 0f;
            DayNightLighting.FullMoon = 0f;
            Escape.HarbourScene = true;
            bool real = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameSession.VellmarkScene;
            Vector3 start, quay, lookCity, lookHigh;
            if (real)
            {
                // the real city: in through the sea gate, across the basin, to the middle pier
                var m2 = City.VellmarkMap.Piers[City.VellmarkMap.ArrivalPier];
                var gate = City.VellmarkMap.SeaGate;
                start = new Vector3(gate.x - 70f, -0.5f, m2.y);
                quay = new Vector3(City.VellmarkMap.Bay[2].x - 0.5f - 34f - 4.5f, -0.5f, m2.y);   // just off the pier's end
                lookCity = new Vector3(City.VellmarkMap.Statue.x, 22f, City.VellmarkMap.Statue.y + 30f);   // the cathedral over the square
                lookHigh = new Vector3(City.VellmarkMap.HillTop.x, 30f, City.VellmarkMap.HillTop.y);
                // the quay is quiet this early (a copy: disabling one takes it out of All)
                foreach (var n in Npc.NpcBrain.All.ToArray()) if (n != null && n.gameObject.activeSelf && Vector3.Distance(n.transform.position, quay) < 45f) { n.gameObject.SetActive(false); hiddenNpcs.Add(n.gameObject); }
            }
            else
            {
                var m = GhostShipManager.Current;
                if (m != null && m.Ship != null) m.Ship.gameObject.SetActive(false);
                float sea = Coast.SaltreachMap.SeaLevel;
                Vector3 origin = new Vector3(0f, sea, 2600f);
                city = AdventurerCityBuilder.Build(origin);
                quay = AdventurerCityBuilder.QuayBerth(origin);
                start = quay + new Vector3(0f, 0f, -180f);
                lookCity = origin + new Vector3(0f, 40f, 120f); lookHigh = origin + new Vector3(0f, 38f, 140f);
            }
            Vector3 dir = (quay - start).normalized;
            berth = quay; hasBerth = real;
            var boat = new GameObject("Boat (scene)").transform; boat.SetParent(actors, false);
            boat.position = start; boat.rotation = Quaternion.LookRotation(dir);
            ShipsBoat.MakeBoat(boat, new Color(0.45f, 0.34f, 0.22f)).localScale = Ch4End.BoatScale;
            var hero = HeroActor(start); hero.SetParent(boat, false); hero.localPosition = new Vector3(0f, Ch4End.SitDepth, -1.15f); hero.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var ezra = Ch4End.Stand(Ch4End.EzraDef, actors, start, start + dir);
            if (ezra != null) { ezra.SetParent(boat, false); ezra.localPosition = new Vector3(0f, Ch4End.SitDepth, 1.15f); ezra.localRotation = Quaternion.identity; }
            var gm = GhostShipManager.Current;
            var jdef = gm != null && gm.BuddyDef != null ? gm.BuddyDef : FindBuddy(SavedBuddyId(s) ?? BuddyId);
            var jory = jdef != null ? Ch4End.Stand(jdef, actors, start, start) : null;
            if (jory != null) { jory.SetParent(boat, false); jory.localPosition = new Vector3(0f, Ch4End.SitDepth, 0f); jory.localRotation = Quaternion.Euler(0f, 180f, 0f); }
            var rowing = RowingPose.Attach(boat);   // the two facing aft pull the oars; Ezra rides in the bow
            string jn = jdef != null ? jdef.displayName : "Jory"; float jp = Pitch(jdef != null ? jdef.id : "npc_voy_jory"), ep = Pitch(Ch4End.EzraId);
            cs.SpeakersKeepFacing = true;   // they sit in a boat
            Vector3 right = Vector3.Cross(Vector3.up, dir);

            yield return cs.Title("Three days later", "", 2.2f);
            StartCoroutine(cs.Fade(Color.black, 0f, 2f));
            StartCoroutine(Glide(boat, start, quay, 30f, dir));
            // the first sight of it: the city across the water, high and pale in the morning
            yield return cs.Shot(() => boat.position - dir * 9f - right * 5f + Vector3.up * 2.6f, () => boat.position - dir * 7f - right * 3f + Vector3.up * 3.2f,
                                 () => lookCity, () => lookCity + Vector3.down * 8f, 46f, 40f, 4.5f, 0.002f);
            if (jory != null) yield return cs.Say(jn, "Land... that's land! And a town — no, look at it. That's a city!", jp, 1.0f);
            // wide: the whole harbour, walls and towers and the cathedral over everything
            Vector3 wideFrom = real ? new Vector3(City.VellmarkMap.SeaGate.x + 10f, 34f, City.VellmarkMap.SeaGate.y - 70f) : start + new Vector3(70f, 26f, 120f);
            StartCoroutine(cs.Shot(() => wideFrom, () => wideFrom + dir * 25f + Vector3.up * 4f, () => lookCity, () => lookHigh, 50f, 46f, 7f, 0.001f));
            yield return cs.Say(Ch4End.Ezra, "The City of Adventurers. Every sword for hire in the world ends up on these quays sooner or later.", ep, 1.4f);
            yield return cs.Say(heroName, "...We made it.", HeroPitch, 1.2f);
            // close on the three in the boat, coming in past the breakwater
            StartCoroutine(cs.Shot(() => boat.position + right * 3.2f + dir * 3.4f + Vector3.up * 1.6f, () => boat.position + right * 2.6f + dir * 2.6f + Vector3.up * 1.4f,
                                   () => boat.position + Vector3.up * 0.7f, () => boat.position + Vector3.up * 0.7f, 38f, 34f, 6f, 0.002f));
            if (jory != null) yield return cs.Say(jn, "Hot food. A bed that doesn't creak. Somebody else's fish.", jp, 1.0f);
            yield return cs.Say(Ch4End.Ezra, "After a hundred years in the dark... I'd almost forgotten the sun.", ep, 1.4f);
            // tie up at the pier: the oars come in and she glides the last of the way
            StartCoroutine(cs.Shot(() => quay - right * 9f + Vector3.up * 6f - dir * 6f, () => quay - right * 7f + Vector3.up * 5f - dir * 3f, () => quay + Vector3.up * 1f, () => quay + dir * 30f + Vector3.up * 6f, 44f, 48f, 8f, 0.001f));
            for (float t = 0f; t < 5.5f; t += Time.unscaledDeltaTime) { rowing.rowing = Mathf.Clamp01(1f - t / 2.5f); yield return null; }
            yield return cs.Fade(Color.black, 1f, 1.6f);
        }

        /// <summary>The sailor who came across, as the Chapter III flag records him (npc_voy_x → npc_c4_x), or null.</summary>
        internal static string SavedBuddyId(GameSession s)
        {
            if (s == null) return null;
            foreach (var f in s.Flags.ToList())
                if (f.StartsWith(GhostShipManager.BuddyPrefix))
                {
                    string voy = f.Substring(GhostShipManager.BuddyPrefix.Length);
                    return voy.StartsWith("npc_voy_") ? "npc_c4_" + voy.Substring("npc_voy_".Length) : voy;
                }
            return null;
        }

        internal static NpcDefinition FindBuddy(string id)
        {
            var c = AI.Chapter4Content.Get();
            if (c == null) return null;
            foreach (var f in c.GetType().GetFields()) if (f.FieldType == typeof(NpcDefinition) && f.GetValue(c) is NpcDefinition d && d != null && d.id == id) return d;
            foreach (var f in c.GetType().GetFields()) if (f.FieldType == typeof(NpcDefinition[]) && f.GetValue(c) is NpcDefinition[] arr) foreach (var d in arr) if (d != null && d.id == id) return d;
            return null;
        }

        static IEnumerator Glide(Transform boat, Vector3 from, Vector3 to, float seconds, Vector3 dir)
        {
            for (float t = 0f; t < seconds && boat != null; t += Time.unscaledDeltaTime)
            {
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / seconds), 2f);
                boat.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(t * 1.3f) * 0.04f;
                boat.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(Mathf.Sin(t * 1.1f) * 1.5f, 0f, Mathf.Sin(t * 1.6f) * 2f);
                yield return null;   // (the oars and the rowers' arms: RowingPose)
            }
        }

        protected override void Finish()
        {
            DayNightLighting.OverrideHour = -1f;
            Escape.HarbourScene = false;
            AudioDirector.MusicOverride = null;
            var m = GhostShipManager.Current;
            if (m != null && m.Ship != null && CutsceneGallery.Testing) m.Ship.gameObject.SetActive(true);
            if (city != null) Object.Destroy(city);
            foreach (var n in hiddenNpcs) if (n != null) n.SetActive(true);
            hiddenNpcs.Clear();
            if (hidden != null && !hidden.gameObject.activeSelf)
            {
                // out of the boat and onto the pier before he's switched back on: he was still where the galleon left
                // him (off Vellmark's NavMesh — "Failed to create agent because it is not close enough to the NavMesh")
                Vector3 at = hidden.transform.position; float yaw = hidden.transform.eulerAngles.y;
                if (hasBerth && UnityEngine.AI.NavMesh.SamplePosition(berth, out var pier, 12f, UnityEngine.AI.NavMesh.AllAreas)) { at = pier.position; yaw = 90f; }   // facing the city (east)
                hidden.transform.position = at;
                hidden.gameObject.SetActive(true);
                GameSession.PlaceHero(at, yaw);
            }
            var s = GameSession.Current;
            if (s != null && !CutsceneGallery.Testing) s.Flags.Set(Escape.EscapedFlag, true);
            UI.StoryScreen.ShowChapterFourEnding();
        }
    }
    /// <summary>
    /// Chapter IV: Ezra has had nothing to eat — by the deckhouse he sways, the knees go and he falls back onto the deck
    /// (or, if it happened while you were below, you find him lying there). Then: feed him in time, or he dies. Played
    /// once each time he goes down (<see cref="EzraLife.FaintSeenKey"/>), with an autosave after it like your crewmate's.
    /// </summary>
    public class EzraFaintCutscene : StoryScene
    {
        bool live; int minutes;
        /// <summary>While it plays, the deck leaves his live body alone (it's hidden; the actor falls).</summary>
        public static bool Playing { get; private set; }

        public static void Play(bool live, int minutesLeft)
        {
            var c = Launch<EzraFaintCutscene>("Ezra Collapses");
            c.live = live; c.minutes = minutesLeft;
            Playing = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Playing = false;

        Player.Hero hidden;
        GameObject hiddenEzra;

        protected override IEnumerator Run()
        {
            yield return null;
            var m = GhostShipManager.Current;
            if (m == null || m.Ship == null) yield break;
            var ship = m.Ship.transform;
            hidden = Player.Hero.Current;
            if (hidden != null) hidden.gameObject.SetActive(false);
            Vector3 at = m.OnDeck(GhostShipManager.EzraDeckSpot);
            Vector3 face = at + ship.TransformDirection(Vector3.right) * 4f;
            if (m.Ezra != null) { at = m.Ezra.transform.position; face = at + m.Ezra.transform.forward * 4f; hiddenEzra = m.Ezra.gameObject; hiddenEzra.SetActive(false); }
            var ezra = Ch4End.Stand(Ch4End.EzraDef, actors, at, face);
            if (ezra == null) yield break;
            Carry(ezra, ship);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.GhostShip;
            StartCoroutine(cs.Fade(Color.black, 0f, 1.2f));
            float ep = Pitch(Ch4End.EzraId);
            Vector3 head = Head(ezra);
            Vector3 side = ezra.right * 3.4f + ezra.forward * 1.6f + Vector3.up * 0.9f;
            Quaternion up = ezra.localRotation, lying = up * Quaternion.Euler(-80f, 0f, 0f);
            bool moves = Player.AnimCue.HasState(ezra, Player.CutsceneMoves.Faint);
            if (live)
            {
                yield return cs.Shot(() => head + side, () => head + side * 0.85f, () => head, () => head, 38f, 34f, 1.4f, 0.003f);
                yield return cs.Say(Ch4End.Ezra, "A hundred years with nothing in me, and it never mattered. Now my legs... they've remembered they're legs.", ep, 1.1f);
                Vector3 body = ezra.position + Vector3.up * 0.8f;
                StartCoroutine(cs.Shot(() => head + side, () => body + side * 1.25f + Vector3.up * 0.6f, () => head, () => body, 34f, 40f, 1.9f, 0.003f));
                // he sways, then goes over backwards onto the boards: the cutscene moves (dizzy, then out cold), or
                // the whole body tipped on an older controller
                if (moves)
                {
                    Player.AnimCue.Fire(ezra, Player.CutsceneMoves.Dizzy);
                    yield return Cutscene.Wait(1.2f);
                    Player.AnimCue.Fire(ezra, Player.CutsceneMoves.Faint);
                    yield return Cutscene.Wait(1.55f);
                }
                else
                {
                    for (float t = 0f; t < 0.9f; t += Time.deltaTime)
                    {
                        ezra.localRotation = up * Quaternion.Euler(Mathf.Sin(t * 9f) * 6f * (1f - t), 0f, Mathf.Sin(t * 6f) * 5f);
                        yield return null;
                    }
                    for (float t = 0f; t < 1f; t += Time.deltaTime / 0.55f)
                    {
                        ezra.localRotation = Quaternion.Slerp(up, lying, t * t);
                        yield return null;
                    }
                    ezra.localRotation = lying;
                }
                AudioDirector.Play(SfxKind.Thud, 0.9f, 0.8f, ezra.position);
                Vector3 low = Body(ezra) + Vector3.up * 0.3f;
                yield return cs.Shot(() => low + side * 0.9f + Vector3.up * 1.6f, () => low + side * 0.7f + Vector3.up * 1.2f, () => low, () => low, 40f, 36f, 2.2f, 0.004f);
            }
            else
            {
                if (moves) Player.AnimCue.Pose(ezra, Player.CutsceneMoves.Faint); else ezra.localRotation = lying;
                Vector3 low = Body(ezra) + Vector3.up * 0.3f;
                yield return cs.Shot(() => low + side + Vector3.up * 2.4f, () => low + side * 0.8f + Vector3.up * 1.6f, () => low, () => low, 42f, 36f, 2.6f, 0.003f);
            }
            int h = Mathf.Max(1, Mathf.CeilToInt(minutes / 60f));
            yield return cs.Say(heroName, live ? "Ezra! ...Out cold. There's nothing left of him under that coat." : "Ezra? He's lying by the deckhouse, barely breathing.", HeroPitch, 1.0f);
            yield return cs.Say(heroName, "He hasn't eaten. If I don't get food into him in the next " + (h == 1 ? "hour" : h + " hours") + ", he won't get up again — and nobody else knows the way off her.", HeroPitch, 1.5f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }

        protected override void Finish()
        {
            Playing = false;
            AudioDirector.MusicOverride = null;
            if (hiddenEzra != null) hiddenEzra.SetActive(true);
            if (hidden != null) hidden.gameObject.SetActive(true);
            UIMessageEvent.Warn("Ezra has collapsed by the deckhouse. Feed him — talk to him with food in your bag.");
            if (!CutsceneGallery.Testing && hidden != null) hidden.StartCoroutine(SaveHere());
        }

        static IEnumerator SaveHere()
        {
            yield return null;
            var s = World.GameSession.Current;
            if (s == null) yield break;
            if (s.SaveGame()) UIMessageEvent.Show("Game saved.", new Color(0.8f, 0.85f, 0.9f));
            else Debug.LogWarning("[Ashvale] The autosave after Ezra's collapse didn't happen: " + s.SaveBlockedReason());
        }
    }
}
