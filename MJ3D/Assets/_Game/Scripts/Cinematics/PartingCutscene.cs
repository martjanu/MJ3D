using System.Collections;
using Ashvale.Audio;
using Ashvale.Ghost;
using Ashvale.Npc;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Chapter V opens (2026-10-31): the morning you tie up at Vellmark's arrival pier, the three of you part. You step out
    /// onto the planks; your crewmate is done with the sea (a desk, a stamp, dry feet: a clerk, a civil servant), Ezra has
    /// business of his own a hundred years unfinished and means to enjoy being free first. They keep the boat — your
    /// crewmate rows Ezra on round the coast, means to sell it after — and you stand on the pier and watch them go.
    /// Once per game (<see cref="PartedFlag"/>), only for a game that came through Chapter IV (they were in the boat).
    /// </summary>
    public class PartingCutscene : StoryScene
    {
        public const string PartedFlag = "ch5_parted";

        public static void Play() => Launch<PartingCutscene>("Separate Ways");

        /// <summary>Arriving for the first time from the galleon, not yet parted.</summary>
        public static bool Wanted(GameSession s) => s != null && s.Flags.Has(Escape.EscapedFlag) && !s.Flags.Has(PartedFlag);

        Player.Hero hidden;
        readonly System.Collections.Generic.List<GameObject> hiddenNpcs = new System.Collections.Generic.List<GameObject>();

        protected override IEnumerator Run()
        {
            yield return null;
            hidden = Player.Hero.Current;
            if (hidden != null) hidden.gameObject.SetActive(false);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.TitleVellmark;
            StartCoroutine(cs.Fade(Color.black, 0f, 1.6f));
            var s = GameSession.Current;

            // the arrival pier: the boat tied up off its end, you on the planks beside it
            var pierEnd = City.VellmarkMap.Piers[City.VellmarkMap.ArrivalPier];
            Vector3 berth = new Vector3(City.VellmarkMap.Bay[2].x - 0.5f - 34f - 4.5f, -0.5f, pierEnd.y);
            Vector3 stand = hidden != null ? hidden.transform.position : berth + Vector3.right * 6f;
            if (UnityEngine.AI.NavMesh.SamplePosition(berth + Vector3.right * 3f, out var onPier, 12f, UnityEngine.AI.NavMesh.AllAreas)) stand = onPier.position;
            Vector3 west = Vector3.left, south = Vector3.back;
            berth.z = stand.z + 2.2f;   // alongside the planks, a step out
            // the quay stays quiet for this (a copy: disabling one takes it out of All)
            foreach (var n in NpcBrain.All.ToArray()) if (n != null && n.gameObject.activeSelf && Vector3.Distance(n.transform.position, stand) < 14f) { n.gameObject.SetActive(false); hiddenNpcs.Add(n.gameObject); }

            var boat = new GameObject("Boat (scene)").transform; boat.SetParent(actors, false);
            boat.position = berth; boat.rotation = Quaternion.LookRotation(west);
            ShipsBoat.MakeBoat(boat, new Color(0.45f, 0.34f, 0.22f)).localScale = Ch4End.BoatScale;
            var ezra = Ch4End.Stand(Ch4End.EzraDef, actors, berth, berth + west);
            if (ezra != null) { ezra.SetParent(boat, false); ezra.localPosition = new Vector3(0f, Ch4End.SitDepth, 1.15f); ezra.localRotation = Quaternion.Euler(0f, 180f, 0f); }
            var bdef = HarbourCutscene.FindBuddy(HarbourCutscene.SavedBuddyId(s) ?? HarbourCutscene.BuddyId);
            var mate = bdef != null ? Ch4End.Stand(bdef, actors, berth, berth) : null;
            if (mate != null) { mate.SetParent(boat, false); mate.localPosition = new Vector3(0f, Ch4End.SitDepth, -0.2f); mate.localRotation = Quaternion.Euler(0f, 180f, 0f); }
            var rowing = RowingPose.Attach(boat);
            rowing.rowing = 0f;
            string mn = bdef != null ? bdef.displayName : "Jory";
            float mp = Pitch(bdef != null ? bdef.id : "npc_voy_jory"), ep = Pitch(Ch4End.EzraId);
            var hero = HeroActor(stand);
            Face(hero, berth);
            cs.SpeakersKeepFacing = true;   // they sit in a boat; you stand facing them

            // 1 — the pier in the morning: you on the planks, the two of them still in the boat
            Vector3 mid = (stand + berth) * 0.5f + Vector3.up * 0.8f;
            Vector3 wideA = mid + south * 9f + Vector3.right * 4f + Vector3.up * 4.5f, wideB = mid + south * 7.5f + Vector3.right * 3f + Vector3.up * 3.6f;
            yield return cs.Shot(() => wideA, () => wideB, () => mid, () => mid, 44f, 40f, 3.2f, 0.002f);
            yield return cs.Say(heroName, "Solid ground. It feels like it's still rolling under me.", HeroPitch, 1.0f);

            // 2 — your crewmate: done with the sea
            System.Func<Vector3> boatEye = () => boat.position + south * 4.2f + Vector3.right * 2.4f + Vector3.up * 1.7f;
            System.Func<Vector3> boatLook = () => boat.position + Vector3.up * 0.9f;
            yield return cs.Shot(boatEye, boatEye, boatLook, boatLook, 36f, 34f, 0.6f, 0.002f);
            if (mate != null)
            {
                yield return cs.Say(mn, N("Go on, {name}, you first. I'll sit a minute longer — it's the last boat I'm ever getting into."), mp, 1.1f);
                yield return cs.Say(mn, "A wreck, a ghost ship and a hundred-year fog. That's me done with the sea. It's going to kill me one of these days, and I'd rather it didn't.", mp, 1.4f);
                yield return cs.Say(mn, "I'm going to find a desk. Ink, stamps, a roof, dry feet. A clerk at the customs house, a civil servant — they must need someone who can count fish.", mp, 1.4f);
                yield return cs.Say(heroName, "You? Behind a desk?", HeroPitch, 0.8f);
                yield return cs.Say(mn, "Watch me. First I'll row this one round the point and sell the boat. Then nobody ever puts me on a deck again.", mp, 1.2f);
            }

            // 3 — Ezra: business of his own
            System.Func<Vector3> ezraEye = () => ezra != null ? Head(ezra) + ezra.forward * 1.6f + south * 2.4f + Vector3.up * 0.2f : boatEye();   // in front of him and off to the side: your crewmate sits between him and the pier
            System.Func<Vector3> ezraLook = () => ezra != null ? Head(ezra) : boatLook();
            yield return cs.Shot(ezraEye, ezraEye, ezraLook, ezraLook, 34f, 32f, 0.6f, 0.002f);
            yield return cs.Say(Ch4End.Ezra, "And I have business of my own. A hundred years of it, left unfinished.", ep, 1.3f);
            yield return cs.Say(Ch4End.Ezra, "But not today. Today I'm going to sit in the sun and eat something hot and remember what it is to be free.", ep, 1.4f);
            yield return cs.Say(heroName, "Will I see you again?", HeroPitch, 0.8f);
            yield return cs.Say(Ch4End.Ezra, N("You will. I don't forget who cut me loose. Look after yourself in this city, {name} — it eats people."), ep, 1.4f);

            // 4 — they push off and row away down the basin; you stay on the pier
            System.Func<Vector3> heroEye = () => Head(hero) + hero.forward * 2.8f + Vector3.right * 0.8f + Vector3.up * 0.1f;
            System.Func<Vector3> heroLook = () => Head(hero);
            yield return cs.Shot(heroEye, heroEye, heroLook, heroLook, 34f, 32f, 0.5f, 0.002f);
            yield return cs.Say(heroName, "...Good luck. Both of you.", HeroPitch, 1.0f);
            if (mate != null) yield return cs.Say(mn, "And you. Stay off the boats!", mp, 0.8f);
            AudioDirector.Play(SfxKind.Plank, 0.6f, 1.1f, berth);   // the painter cast off, the boat shoved clear
            StartCoroutine(RowAway(boat, rowing, berth, berth + west * 70f, 16f));
            Vector3 behind = stand + Vector3.right * 5f + south * 2.5f + Vector3.up * 2.4f;
            StartCoroutine(cs.Shot(() => behind, () => behind + Vector3.up * 1.5f + Vector3.right * 2f, () => Head(hero), () => boat.position + Vector3.up * 0.6f, 42f, 46f, 7.5f, 0.001f));
            yield return Cutscene.Wait(4.5f);
            yield return cs.Say(heroName, "And just like that, I'm on my own again. In a city I don't know.", HeroPitch, 1.6f);
            yield return cs.Fade(Color.black, 1f, 1.4f);
        }

        static IEnumerator RowAway(Transform boat, RowingPose rowing, Vector3 from, Vector3 to, float seconds)
        {
            Vector3 dir = (to - from).normalized;
            for (float t = 0f; t < seconds && boat != null; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / seconds); k = k * k * (3f - 2f * k);
                rowing.rowing = Mathf.Clamp01(t / 1.2f);
                boat.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(t * 1.3f) * 0.04f;
                boat.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(Mathf.Sin(t * 1.1f) * 1.5f, 0f, Mathf.Sin(t * 1.6f) * 2f);
                yield return null;
            }
        }

        protected override void Finish()
        {
            AudioDirector.MusicOverride = null;
            foreach (var n in hiddenNpcs) if (n != null) n.SetActive(true);
            hiddenNpcs.Clear();
            if (hidden != null) hidden.gameObject.SetActive(true);
            var s = GameSession.Current;
            if (s != null && !CutsceneGallery.Testing) s.Flags.Set(PartedFlag, true);
        }
    }
}
