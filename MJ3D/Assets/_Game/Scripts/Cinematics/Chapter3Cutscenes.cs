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

        protected static void ShowNpcs(bool on)
        {
            if (!on) { foreach (var n in Npc.NpcBrain.All.ToArray()) if (n != null) n.gameObject.SetActive(false); return; }
            foreach (var n in Object.FindObjectsByType<Npc.NpcBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None)) n.gameObject.SetActive(true);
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
            AudioDirector.Play(SfxKind.Gather, 0.7f, 0.5f, lamp);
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
                AudioDirector.Play(SfxKind.Gather, 0.4f, 1.4f, at);
                yield return Cutscene.Wait(0.35f);
            }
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
            yield return cs.Shot(() => L(3.6f, 190f, Top + 2.0f), () => L(3.4f, 200f, Top + 1.9f), () => lamp, () => lamp, 40f, 36f, 3f, 0.004f);
            yield return cs.Say(Keeper, "Twenty flasks. Every last drop. Now — the match.", KeeperPitch, 1.2f);
            AudioDirector.Play(SfxKind.Gather, 0.8f, 0.6f, lamp);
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
            SeaFog.Forced = 1f;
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

        protected override void Finish()
        {
            ShowNpcs(true);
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
    /// <summary>The morning after: a ship out in the bay, coming in to the quay. She saw the light.</summary>
    public class ShipArrivesCutscene : SaltreachScene
    {
        public static void Play() => Launch<ShipArrivesCutscene>("The Ship");
        GameObject temp;

        protected override IEnumerator Run()
        {
            yield return null;
            cs.Letterbox(true);
            DayNightLighting.OverrideHour = 7.2f;
            var model = ShipModel;
            StartCoroutine(cs.Fade(Color.black, 0f, 1.2f));
            if (model != null)
            {
                var rig = ShipRig.Spawn(model, actors, new Vector3(40f, 0.6f, 150f), -95f, false, false, "Arriving Ship");
                rig.Sails(ShipRig.SailSet.Set);
                temp = rig.gameObject;
                StartCoroutine(Sail(temp.transform, new Vector3(40f, 0.6f, 150f), new Vector3(-60f, 0.6f, 128f), 14f));
            }
            Vector3 eye = new Vector3(-30f, 6f, 46f);
            yield return cs.Shot(() => eye, () => eye + new Vector3(-8f, 1f, 0f), () => new Vector3(20f, 14f, 146f), () => new Vector3(-30f, 14f, 132f), 36f, 32f, 7f, 0.002f);
            yield return cs.Say(heroName, "A ship... A ship!", HeroPitch, 1.2f);
            yield return cs.Fade(Color.black, 1f, 1f);
            // later: alongside the west quay, sails coming in, a gangway going down
            if (temp != null) Destroy(temp);
            if (RescueShip.Current != null) RescueShip.Current.Moor(true);
            var ship = RescueShip.Current != null ? RescueShip.Current.Ship : null;
            Vector3 berth = RescueShip.Berth;
            var hero = HeroActor(RescueShip.Current != null ? RescueShip.Current.GangwayFoot + new Vector3(-1.5f, 0f, -3f) : berth + new Vector3(0f, -1f, -14f));
            Transform captain = null;
            if (ship != null)
            {
                captain = Sailor("Captain Maren Holt", RescueShip.Current.GangwayFoot + new Vector3(0.5f, 0f, -1.2f), new Color(0.15f, 0.2f, 0.42f));
                Face(captain, hero.position); Face(hero, captain.position);
            }
            yield return cs.Fade(Color.black, 0f, 1f);
            Vector3 cam = berth + new Vector3(18f, 9f, -26f);
            yield return cs.Shot(() => cam, () => cam + new Vector3(-6f, -1f, 2f), () => berth + Vector3.up * 8f, () => berth + Vector3.up * 5f, 42f, 38f, 4f, 0.002f);
            if (captain != null)
            {
                Vector3 two = (captain.position + hero.position) * 0.5f + Vector3.up * 1.5f;
                yield return cs.Shot(() => two + new Vector3(3.5f, 1f, -3f), () => two + new Vector3(3f, 0.8f, -2.6f), () => two, () => two, 40f, 36f, 0.1f, 0f);
                yield return cs.Say("Captain Maren Holt", "We saw your light last night — the first light on this coast in a year. Is anyone alive here?", Pitch("npc_crew_captain"), 1.6f);
                yield return cs.Say(heroName, "Two of us. The keeper and me. The rest... the rest of them come up out of the water at night.", HeroPitch, 1.4f);
                yield return cs.Say("Captain Maren Holt", "Then the stories are true. We'll have a look about the town today — and we sail before dark. Five days across to Port Vell. Be aboard by then, if you're coming.", Pitch("npc_crew_captain"), 1.8f);
            }
            yield return cs.Fade(Color.black, 1f, 1f);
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
            if (temp != null) Destroy(temp);
            if (RescueShip.Current != null && RescueShip.Current.Ship == null) RescueShip.Current.Moor(true);
            Chapter3Story.ShipArrived();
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
            // Tobias out on the lighthouse gallery, waving (seen from outside, off to one side so the great lamp isn't behind him)
            var keeper = KeeperActor(L(7.0f, 248f, Top));
            Face(keeper, start);
            var fill = new GameObject("Keeper Fill").AddComponent<Light>();
            fill.transform.SetParent(actors, false);
            fill.type = LightType.Point; fill.range = 6f; fill.intensity = 2.5f; fill.color = new Color(1f, 0.85f, 0.65f); fill.shadows = LightShadows.None;
            fill.transform.position = L(9.0f, 244f, Top + 2.4f);
            StartCoroutine(Wave(keeper, 9f));
            yield return cs.Shot(() => L(14f, 236f, Top + 2.6f), () => L(13f, 240f, Top + 2.4f), () => Head(keeper), () => Head(keeper), 30f, 27f, 0.1f, 0f);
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
            ShowNpcs(true);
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
